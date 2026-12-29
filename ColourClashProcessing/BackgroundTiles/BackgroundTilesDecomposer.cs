using ColourClashNet.Imaging;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ColourClashProcessing.BackgroundTiles
{
    /// <summary>
    /// Result of <see cref="BackgroundTilesDecomposer.Process"/>.
    /// </summary>
    public sealed class BackgroundTilesResult
    {
        /// <summary>The different tiles, tile 0 (empty) first.</summary>
        public required ImageData TileSheet { get; init; }

        /// <summary>The descriptor: tiles, backgrounds and placements.</summary>
        public required BackgroundTilesMap Map { get; init; }

        /// <summary>The input image rebuilt from the tiles (the check of the decomposition).</summary>
        public required ImageData Rebuilt { get; init; }

        /// <summary>Processing time in milliseconds.</summary>
        public double ProcessingTime { get; init; }

        /// <summary>Tiles stored (the empty tile excluded) as a share of the placements that draw a tile.</summary>
        public double StoredRatio => Map.UsedCells == 0 ? 0 : (double)(Map.Tiles.Count - 1) / Map.UsedCells;

        /// <summary>Pixels of all the rebuilt backgrounds that differ from the source.</summary>
        public long Error => Map.Blobs.Sum(b => (long)b.Error);
    }

    /// <summary>
    /// Cuts the backgrounds of an image (its blobs) into tiles of a fixed size and stores every different tile once,
    /// so that the backgrounds take less memory; flips, rotations and a pixel tolerance let more tiles match.
    /// <para/>
    /// Steps (see docs/BackgroundTiles-plan.md):
    /// 1. backgrounds = the blobs of the input image of at least <see cref="BackgroundTilesOptions.MinBlobArea"/> pixels;
    ///    the pixels outside them are irrelevant (they match anything); without background colors the whole image is
    ///    one background;
    /// 2. for every blob, the grid offset that needs the fewest new tiles is chosen;
    /// 3. every cell is matched with the stored tiles in all the allowed transforms (exact matches through a hash,
    ///    border cells and tolerant matches by comparison); a cell that matches no tile becomes a new tile;
    /// 4. with <see cref="TileOffsetMode.Tile"/> the tiles of a row are shifted one by one to reuse stored tiles;
    /// 5. the tiles go in the tile sheet, tile 0 (empty) first, and the image is rebuilt and checked.
    /// </summary>
    public static class BackgroundTilesDecomposer
    {
        static readonly string sC = nameof(BackgroundTilesDecomposer);

        #region internal model

        sealed class Background
        {
            public int Index, BlobId, X0, Y0, X1, Y1, Area;
            public int GridX, GridY, Columns, Rows;
        }

        sealed class Tile
        {
            public int[] Pix = Array.Empty<int>();
            public bool[] Mask = Array.Empty<bool>();
            public int Area;
            public int Uses;
            public bool Full;
        }

        /// <summary>An allowed transform: for every pixel of the placed tile, the index of the stored pixel.</summary>
        sealed record Transform(int Rotation, bool FlipX, bool FlipY, int[] Map);

        const ulong FnvOffset = 14695981039346656037UL;
        const ulong FnvPrime = 1099511628211UL;

        /// <summary>Hash of a cell: the colors of its opaque pixels and the positions of the transparent ones.</summary>
        static ulong Hash(int[] pix, bool[] mask, int[]? map = null)
        {
            ulong h = FnvOffset;
            for (int i = 0; i < pix.Length; i++)
            {
                int j = map == null ? i : map[i];
                h = (h ^ (mask[j] ? (uint)pix[j] : 0x1_0000_0000UL)) * FnvPrime;
            }
            return h;
        }

        /// <summary>The working state: source, masks, stored tiles and their indexes.</summary>
        sealed class State
        {
            public required BackgroundTilesOptions Options;
            public required int[,] Src;
            public required int[] Label;
            public required int W, H, Tw, Th;
            public required List<Transform> Transforms;
            public readonly List<Tile> Tiles = new();
            // Full tiles by the hash of every transform
            public readonly Dictionary<ulong, List<(int Tile, int T)>> FullIndex = new();
            public readonly List<int> Partial = new();
            // Hashes of every transform of every tile, for the offset search
            public readonly HashSet<ulong> Known = new();
            // Tile offsets: full cells chosen by the previous pass (hash, uses) and by this pass
            public Dictionary<ulong, int>? Prior;
            public readonly Dictionary<ulong, int> Chosen = new();

            public int N => Tw * Th;

            /// <summary>Reads the cell at (x0, y0): returns the pixels of blob <paramref name="own"/> in it; the mask is every kept pixel.</summary>
            public int Cell(int x0, int y0, int own, int[] pix, bool[] mask, out int opaque)
            {
                int ownCount = 0;
                opaque = 0;
                for (int y = 0; y < Th; y++)
                {
                    int sy = y0 + y;
                    for (int x = 0; x < Tw; x++)
                    {
                        int sx = x0 + x, i = y * Tw + x;
                        if (sy < 0 || sx < 0 || sy >= H || sx >= W || Label[sy * W + sx] < 0)
                        {
                            mask[i] = false;
                            pix[i] = 0;
                            continue;
                        }
                        mask[i] = true;
                        pix[i] = Src[sy, sx];
                        opaque++;
                        if (Label[sy * W + sx] == own)
                            ownCount++;
                    }
                }
                return ownCount;
            }

            public void Register(int id)
            {
                var t = Tiles[id];
                for (int k = 0; k < Transforms.Count; k++)
                {
                    ulong h = Hash(t.Pix, t.Mask, Transforms[k].Map);
                    Known.Add(h);
                    if (t.Full)
                    {
                        if (!FullIndex.TryGetValue(h, out var list))
                            FullIndex[h] = list = new List<(int, int)>();
                        list.Add((id, k));
                    }
                }
            }

            /// <summary>Finds (or stores) the tile that draws the cell: tile id and transform index.</summary>
            public (int Tile, int T) Match(int[] pix, bool[] mask, int opaque)
            {
                int n = N, maxError = Options.MaxTileError;
                if (opaque == 0)
                    return (0, 0);
                bool full = opaque == n;
                if (full && FullIndex.TryGetValue(Hash(pix, mask), out var hits))
                    foreach (var (id, k) in hits)
                    {
                        var t = Tiles[id];
                        var map = Transforms[k].Map;
                        int i = 0;
                        while (i < n && t.Pix[map[i]] == pix[i])
                            i++;
                        if (i == n)
                        {
                            t.Uses++;
                            return (id, k);
                        }
                    }

                // Comparison: border cells with every tile, full cells with the border tiles (and every tile when tolerant)
                IEnumerable<int> candidates = full && maxError == 0 ? Partial : Enumerable.Range(1, Tiles.Count - 1);
                int bestId = -1, bestK = 0, bestError = int.MaxValue, bestFill = int.MaxValue;
                foreach (int id in candidates)
                {
                    var t = Tiles[id];
                    for (int k = 0; k < Transforms.Count; k++)
                    {
                        var map = Transforms[k].Map;
                        int error = 0, fill = 0, i = 0;
                        for (; i < n; i++)
                        {
                            if (!mask[i])
                                continue;
                            int j = map[i];
                            if (!t.Mask[j])
                                fill++;
                            else if (t.Pix[j] != pix[i] && ++error > maxError)
                                break;
                        }
                        if (i < n || error > bestError || (error == bestError && fill >= bestFill))
                            continue;
                        (bestId, bestK, bestError, bestFill) = (id, k, error, fill);
                        if (error == 0 && fill == 0)
                            break;
                    }
                    if (bestError == 0 && bestFill == 0)
                        break;
                }
                if (bestId > 0)
                {
                    var t = Tiles[bestId];
                    if (bestFill > 0)
                    {
                        // The pixels of the cell that the tile leaves transparent fill the tile
                        var map = Transforms[bestK].Map;
                        for (int i = 0; i < n; i++)
                            if (mask[i] && !t.Mask[map[i]])
                            {
                                t.Mask[map[i]] = true;
                                t.Pix[map[i]] = pix[i];
                                t.Area++;
                            }
                        if (t.Area == n)
                        {
                            t.Full = true;
                            Partial.Remove(bestId);
                        }
                        Register(bestId);
                    }
                    t.Uses++;
                    return (bestId, bestK);
                }

                var tile = new Tile { Pix = (int[])pix.Clone(), Mask = (bool[])mask.Clone(), Area = opaque, Full = full, Uses = 1 };
                Tiles.Add(tile);
                int newId = Tiles.Count - 1;
                if (!full)
                    Partial.Add(newId);
                Register(newId);
                return (newId, 0);
            }
        }

        #endregion

        /// <summary>
        /// Cuts the backgrounds of <paramref name="image"/> into tiles.
        /// </summary>
        /// <param name="image">Image with the backgrounds (blobs) on the background color.</param>
        /// <param name="options">Settings.</param>
        /// <param name="imageRois">ROI map of <paramref name="image"/> (from a blob stacking), to lead back to the original sheet; optional.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tile sheet, the descriptor and the rebuilt image, or null on error.</returns>
        public static BackgroundTilesResult? Process(ImageData image, BackgroundTilesOptions options, RoiMap? imageRois = null, CancellationToken token = default)
        {
            string sM = nameof(Process);
            var timer = Stopwatch.StartNew();
            try
            {
                ImageData.AssertValid(image);
                ArgumentNullException.ThrowIfNull(options);
                var errors = options.Validate().ToList();
                if (errors.Count > 0)
                {
                    LogMan.Error(sC, sM, $"invalid options : {string.Join("; ", errors)}");
                    return null;
                }

                int w = image.Width, h = image.Height;
                var label = new int[w * h];
                var backgrounds = new List<Background>();
                if (options.IsWholeImage())
                {
                    // No background color: the whole image is one background
                    backgrounds.Add(new Background { Index = 0, BlobId = 0, X0 = 0, Y0 = 0, X1 = w - 1, Y1 = h - 1, Area = w * h });
                    LogMan.Debug(sC, sM, $"no background color: the whole {w}x{h} image is one background");
                }
                else if (!FindBackgrounds(image, options, label, backgrounds, token))
                    return null;

                var src = image.GetMatrix();
                var transforms = CreateTransforms(options);
                State? state = null;
                List<TilePlacement>? placements = null;
                Dictionary<ulong, int>? prior = null;
                // Tile offsets: every pass after the first knows the cells the previous solution used, and how often,
                // so a row can prefer the cells used elsewhere; the solution with the fewest tiles is kept
                int passes = options.OffsetMode == TileOffsetMode.Tile ? MaxShiftPasses : 1;
                for (int pass = 0; pass < passes; pass++)
                {
                    var current = new State
                    {
                        Options = options,
                        Src = src,
                        Label = label,
                        W = w,
                        H = h,
                        Tw = options.TileWidth,
                        Th = options.TileHeight,
                        Transforms = transforms,
                        Prior = prior,
                    };
                    // Tile 0: the empty tile
                    current.Tiles.Add(new Tile { Pix = new int[current.N], Mask = new bool[current.N] });
                    var currentPlacements = new List<TilePlacement>();
                    foreach (var b in backgrounds)
                    {
                        token.ThrowIfCancellationRequested();
                        ChooseOffset(current, b, token);
                        if (options.OffsetMode == TileOffsetMode.Blob)
                            PlaceGrid(current, b, currentPlacements);
                        else
                            PlaceShifted(current, b, currentPlacements);
                    }
                    LogMan.Trace(sC, sM, $"{options.OffsetMode} offsets, pass {pass + 1} : {currentPlacements.Count} placements, {current.Tiles.Count - 1} tiles");
                    if (state != null && current.Tiles.Count >= state.Tiles.Count)
                        break;
                    (state, placements, prior) = (current, currentPlacements, current.Chosen);
                }
                LogMan.Debug(sC, sM, $"{options.OffsetMode} offsets : {placements!.Count} placements, {state!.Tiles.Count - 1} tiles ({state.Transforms.Count} transforms)");

                var result = BuildResult(image, state, backgrounds, placements, imageRois);
                timer.Stop();
                var final = new BackgroundTilesResult
                {
                    TileSheet = result.Sheet,
                    Map = result.Map,
                    Rebuilt = result.Rebuilt,
                    ProcessingTime = timer.Elapsed.TotalMilliseconds,
                };
                LogMan.Debug(sC, sM, $"{final.Map.UsedCells} cells from {final.Map.Tiles.Count - 1} tiles ({100 * final.StoredRatio:F1}%), error {final.Error}, {final.ProcessingTime:F0} ms");
                return final;
            }
            catch (OperationCanceledException)
            {
                LogMan.Warning(sC, sM, "Operation cancelled");
                return null;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "background tiles decomposition failed", ex);
                return null;
            }
        }

        #region tiling

        /// <summary>
        /// Finds the backgrounds: the blobs of at least <see cref="BackgroundTilesOptions.MinBlobArea"/> pixels;
        /// <paramref name="label"/> gets the background of every pixel (-1 outside).
        /// </summary>
        /// <returns>False when no background is found.</returns>
        static bool FindBackgrounds(ImageData image, BackgroundTilesOptions options, int[] label, List<Background> backgrounds, CancellationToken token)
        {
            string sM = nameof(FindBackgrounds);
            var blob = new Blob.Blob
            {
                Options = new BlobOptions
                {
                    Threshold = options.Threshold,
                    ConnectionMode = options.ConnectionMode,
                    BackgroundColor = options.BackgroundColor,
                },
            };
            var detection = blob.Process(image, token);
            if (!detection.IsSuccess)
            {
                LogMan.Error(sC, sM, $"blob detection failed : {detection.Message}");
                return false;
            }
            int w = image.Width;
            Array.Fill(label, -1);
            foreach (var item in blob.BlobList.Where(b => b.Area >= options.MinBlobArea))
            {
                var b = new Background
                {
                    Index = backgrounds.Count,
                    BlobId = item.BlobId,
                    X0 = item.XMin,
                    Y0 = item.YMin,
                    X1 = item.XMin + item.Width - 1,
                    Y1 = item.YMin + item.Height - 1,
                    Area = item.Area,
                };
                foreach (var rl in item.RunLengths)
                    for (int x = rl.XS; x <= rl.XE; x++)
                        label[rl.Y * w + x] = b.Index;
                backgrounds.Add(b);
            }
            if (backgrounds.Count == 0)
            {
                LogMan.Error(sC, sM, $"no blob of at least {options.MinBlobArea} pixels: check the background colors");
                return false;
            }
            LogMan.Debug(sC, sM, $"{backgrounds.Count} backgrounds ({blob.BlobList.Count - backgrounds.Count} small blobs ignored), {backgrounds.Sum(b => (long)b.Area)} pixels");
            return true;
        }

        static List<Transform> CreateTransforms(BackgroundTilesOptions o)
        {
            int tw = o.TileWidth, th = o.TileHeight;
            var rotations = !o.AllowRotate ? new[] { 0 } : tw == th ? new[] { 0, 90, 180, 270 } : new[] { 0, 180 };
            var list = new List<Transform>();
            foreach (int r in rotations)
                foreach (bool fx in o.AllowFlipX ? new[] { false, true } : new[] { false })
                    foreach (bool fy in o.AllowFlipY ? new[] { false, true } : new[] { false })
                    {
                        var map = new int[tw * th];
                        for (int y = 0; y < th; y++)
                            for (int x = 0; x < tw; x++)
                                map[y * tw + x] = BackgroundTilesMap.SourceIndex(tw, th, r, fx, fy, x, y);
                        // Some combinations are the same (180 degrees = both flips): keep the first
                        if (!list.Any(t => t.Map.AsSpan().SequenceEqual(map)))
                            list.Add(new Transform(r, fx, fy, map));
                    }
            return list;
        }

        /// <summary>
        /// Tries every grid offset of the blob and keeps the one with the fewest cells that match no known tile.
        /// </summary>
        static void ChooseOffset(State s, Background b, CancellationToken token)
        {
            int tw = s.Tw, th = s.Th;
            var scores = new int[tw * th];
            Parallel.For(0, tw * th, new ParallelOptions { CancellationToken = token }, o =>
            {
                int ox = o % tw, oy = o / tw;
                int gx = b.X0 - ox, gy = b.Y0 - oy;
                var pix = new int[s.N];
                var mask = new bool[s.N];
                var seen = new HashSet<ulong>();
                int score = 0;
                for (int y = gy; y <= b.Y1; y += th)
                    for (int x = gx; x <= b.X1; x += tw)
                    {
                        if (s.Cell(x, y, b.Index, pix, mask, out _) == 0)
                            continue;
                        ulong h = Hash(pix, mask);
                        if (!s.Known.Contains(h) && seen.Add(h))
                            score++;
                    }
                scores[o] = score;
            });
            int best = 0;
            for (int o = 1; o < scores.Length; o++)
                if (scores[o] < scores[best])
                    best = o;
            b.GridX = b.X0 - best % tw;
            b.GridY = b.Y0 - best / tw;
            b.Columns = (b.X1 - b.GridX) / tw + 1;
            b.Rows = (b.Y1 - b.GridY) / th + 1;
        }

        static TilePlacement Place(State s, int x, int y, (int Tile, int T) m, Background b)
        {
            var t = s.Transforms[m.T];
            return new TilePlacement(m.Tile, x, y, t.Rotation, t.FlipX, t.FlipY, b.Index);
        }

        /// <summary>Regular grid: every cell of the blob's grid, the empty tile where the blob has no pixel.</summary>
        static void PlaceGrid(State s, Background b, List<TilePlacement> placements)
        {
            var pix = new int[s.N];
            var mask = new bool[s.N];
            for (int r = 0; r < b.Rows; r++)
                for (int c = 0; c < b.Columns; c++)
                {
                    int x = b.GridX + c * s.Tw, y = b.GridY + r * s.Th;
                    var m = s.Cell(x, y, b.Index, pix, mask, out int opaque) == 0 ? (0, 0) : s.Match(pix, mask, opaque);
                    if (m.Item1 == 0)
                        s.Tiles[0].Uses++;
                    placements.Add(Place(s, x, y, m, b));
                }
        }

        /// <summary>
        /// Shifted tiles: in every row of the grid, the start columns of the tiles are chosen (dynamic programming) to
        /// cover the pixels of the blob with the fewest new tiles. A known cell costs nothing; the cost of a new cell is
        /// shared by its copies, first among all the cells of the row, then among the cells of the previous solution.
        /// </summary>
        // Most cells dropped and solved again in a row of shifted tiles
        const int MaxShiftRounds = 64;

        // Most passes over the whole image with tile offsets
        const int MaxShiftPasses = 4;

        static void PlaceShifted(State s, Background b, List<TilePlacement> placements)
        {
            int tw = s.Tw, th = s.Th, n = s.N;
            var pix = new int[n];
            var mask = new bool[n];
            int first = b.X0 - tw + 1, count = b.X1 - first + 1;
            var valid = new bool[count];
            var hashes = new ulong[count];
            var baseCost = new double[count];
            var cost = new double[count];
            var f = new double[count + tw + 1];
            var choice = new int[count];
            var columns = new bool[b.X1 - b.X0 + 1];

            int Next(int p)
            {
                int q = Math.Max(p, b.X0);
                while (q <= b.X1 && !columns[q - b.X0])
                    q++;
                return q;
            }

            // f[p - first] = cheapest cover of the blob columns from p on; the tile covering column q starts in [q - tw + 1, q]
            List<int> Solve()
            {
                for (int p = b.X1 + tw; p >= first; p--)
                {
                    int q = Next(p);
                    if (q > b.X1)
                        f[p - first] = 0;
                    else if (q > p)
                        f[p - first] = f[q - first];
                    else
                    {
                        double best = double.PositiveInfinity;
                        int bestStart = q;
                        for (int start = q - tw + 1; start <= q; start++)
                        {
                            double c = cost[start - first] + f[start + tw - first];
                            if (c < best)
                                (best, bestStart) = (c, start);
                        }
                        f[p - first] = best;
                        choice[q - first] = bestStart;
                    }
                }
                var starts = new List<int>();
                for (int q = Next(first); q <= b.X1; q = Next(starts[^1] + tw))
                    starts.Add(choice[q - first]);
                return starts;
            }

            // New tiles of a solution: the different unknown full cells, and every border cell
            double NewTiles(List<int> starts)
            {
                var distinct = new HashSet<ulong>();
                double total = 0.001 * starts.Count;
                foreach (int x in starts)
                {
                    ulong h = hashes[x - first];
                    if (h == 0)
                        total++;
                    else if (!s.FullIndex.ContainsKey(h) && distinct.Add(h))
                        total++;
                }
                return total;
            }

            for (int r = 0; r < b.Rows; r++)
            {
                int y = b.GridY + r * th;
                Array.Clear(columns);
                for (int yy = Math.Max(y, b.Y0); yy < Math.Min(y + th, b.Y1 + 1); yy++)
                    for (int x = b.X0; x <= b.X1; x++)
                        if (s.Label[yy * s.W + x] == b.Index)
                            columns[x - b.X0] = true;
                if (!columns.Contains(true))
                    continue;
                var repeats = new Dictionary<ulong, int>();
                for (int i = 0; i < count; i++)
                {
                    int x = first + i;
                    hashes[i] = 0;
                    valid[i] = s.Cell(x, y, b.Index, pix, mask, out int opaque) > 0;
                    if (valid[i] && opaque == n)
                    {
                        hashes[i] = Hash(pix, mask);
                        repeats[hashes[i]] = repeats.GetValueOrDefault(hashes[i]) + 1;
                    }
                    baseCost[i] = valid[i] ? 0.001 + ((x - b.GridX) % tw == 0 ? 0 : 0.0001) : double.PositiveInfinity;
                }

                // First solution: the cost of a new cell is shared by all its copies in the row
                for (int i = 0; i < count; i++)
                {
                    ulong h = hashes[i];
                    cost[i] = baseCost[i] + (!valid[i] ? 0 : h == 0 ? 1 : s.FullIndex.ContainsKey(h) ? 0
                        : s.Prior == null ? 1.0 / repeats[h] : 1.0 / s.Prior.GetValueOrDefault(h, 1));
                }
                var bestStarts = Solve();
                double bestTiles = NewTiles(bestStarts);
                // Improvement: the cells of the solution are paid; drop a cell used once and see if the row needs fewer tiles
                var tried = new HashSet<ulong>();
                for (int round = 0; round < MaxShiftRounds; round++)
                {
                    var used = new Dictionary<ulong, int>();
                    foreach (int x in bestStarts)
                        if (hashes[x - first] != 0 && !s.FullIndex.ContainsKey(hashes[x - first]))
                            used[hashes[x - first]] = used.GetValueOrDefault(hashes[x - first]) + 1;
                    ulong drop = used.Where(u => u.Value == 1 && !tried.Contains(u.Key)).Select(u => u.Key).FirstOrDefault();
                    if (drop == 0)
                        break;
                    tried.Add(drop);
                    for (int i = 0; i < count; i++)
                    {
                        ulong h = hashes[i];
                        cost[i] = baseCost[i] + (!valid[i] ? 0 : h == 0 ? 1 : s.FullIndex.ContainsKey(h) || (h != drop && used.ContainsKey(h)) ? 0 : 1);
                    }
                    var starts = Solve();
                    double tiles = NewTiles(starts);
                    if (tiles < bestTiles)
                        (bestStarts, bestTiles) = (starts, tiles);
                }
                foreach (int x in bestStarts)
                {
                    if (hashes[x - first] != 0)
                        s.Chosen[hashes[x - first]] = s.Chosen.GetValueOrDefault(hashes[x - first]) + 1;
                    s.Cell(x, y, b.Index, pix, mask, out int opaque);
                    placements.Add(Place(s, x, y, s.Match(pix, mask, opaque), b));
                }
            }
        }

        #endregion

        #region sheet and rebuild

        static (ImageData Sheet, BackgroundTilesMap Map, ImageData Rebuilt) BuildResult(ImageData image, State s, List<Background> backgrounds,
            List<TilePlacement> placements, RoiMap? imageRois)
        {
            string sM = nameof(BuildResult);
            var o = s.Options;
            int bg = o.BackgroundColor, tw = s.Tw, th = s.Th, pad = o.Padding, count = s.Tiles.Count;
            int columns = Math.Min(o.TilesPerRow, count), rows = (count + columns - 1) / columns;
            int width = columns * tw + (columns - 1) * pad, height = rows * th + (rows - 1) * pad;
            var m = MatrixTools.CreateMatrix(width, height, bg);
            var tiles = new List<BackgroundTile>(count);
            bool lost = false;
            for (int id = 0; id < count; id++)
            {
                var t = s.Tiles[id];
                int x0 = id % columns * (tw + pad), y0 = id / columns * (th + pad);
                for (int y = 0; y < th; y++)
                    for (int x = 0; x < tw; x++)
                        if (t.Mask[y * tw + x])
                        {
                            m[y0 + y, x0 + x] = t.Pix[y * tw + x];
                            lost |= t.Pix[y * tw + x] == bg;
                        }
                tiles.Add(new BackgroundTile { Id = id, Rect = new RoiRect(x0, y0, tw, th), Area = t.Area, Uses = t.Uses });
            }
            if (lost)
                LogMan.Warning(sC, sM, "some background pixels have the transparent color: they are lost in the tile sheet");
            var sheet = new ImageData().Create(m);

            var blobs = backgrounds.Select(b =>
            {
                var rect = new RoiRect(b.X0, b.Y0, b.X1 - b.X0 + 1, b.Y1 - b.Y0 + 1);
                return new BackgroundBlob
                {
                    Index = b.Index,
                    BlobId = b.BlobId,
                    Rect = rect,
                    Original = imageRois?.Rois.FirstOrDefault(r => r.Rect == rect)?.Source,
                    Area = b.Area,
                    GridX = b.GridX,
                    GridY = b.GridY,
                    Columns = o.OffsetMode == TileOffsetMode.Blob ? b.Columns : 0,
                    Rows = b.Rows,
                };
            }).ToList();
            var map = new BackgroundTilesMap
            {
                Width = width,
                Height = height,
                SourceWidth = image.Width,
                SourceHeight = image.Height,
                TileWidth = tw,
                TileHeight = th,
                BackgroundColor = bg,
                Tiles = tiles,
                Blobs = blobs,
                Placements = placements,
            };

            // Check: rebuild and count the different pixels of every blob
            var rebuilt = Rebuild(map, sheet) ?? throw new InvalidOperationException("rebuild failed");
            var rm = rebuilt.GetMatrix();
            var error = new int[backgrounds.Count];
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    int l = s.Label[y * s.W + x];
                    if (l >= 0 && rm[y, x] != s.Src[y, x])
                        error[l]++;
                }
            map = map with { Blobs = blobs.Select(b => b with { Error = error[b.Index] }).ToList() };
            return (sheet, map, rebuilt);
        }

        /// <summary>
        /// Rebuilds the input image from the tile sheet: every placement draws its tile, transformed, in order.
        /// <para/>
        /// Pixels of the tile sheet with <see cref="BackgroundTilesMap.BackgroundColor"/> are transparent.
        /// </summary>
        /// <returns>The rebuilt image, or null on error.</returns>
        public static ImageData? Rebuild(BackgroundTilesMap map, ImageData tileSheet)
        {
            string sM = nameof(Rebuild);
            try
            {
                ArgumentNullException.ThrowIfNull(map);
                ImageData.AssertValid(tileSheet);
                var errors = map.Validate().ToList();
                if (errors.Count > 0)
                    throw new ArgumentException($"invalid background tiles map : {string.Join("; ", errors)}", nameof(map));
                if (tileSheet.Width != map.Width || tileSheet.Height != map.Height)
                    throw new ArgumentException($"the tile sheet is {tileSheet.Width}x{tileSheet.Height}, the map expects {map.Width}x{map.Height}", nameof(tileSheet));
                var sheet = tileSheet.GetMatrix();
                int tw = map.TileWidth, th = map.TileHeight;
                var m = MatrixTools.CreateMatrix(map.SourceWidth, map.SourceHeight, map.BackgroundColor);
                foreach (var p in map.Placements)
                {
                    if (p.Tile == 0)
                        continue;
                    var r = map.Tiles[p.Tile].Rect;
                    for (int y = 0; y < th; y++)
                    {
                        int ty = p.Y + y;
                        if (ty < 0 || ty >= map.SourceHeight)
                            continue;
                        for (int x = 0; x < tw; x++)
                        {
                            int tx = p.X + x;
                            if (tx < 0 || tx >= map.SourceWidth)
                                continue;
                            int j = BackgroundTilesMap.SourceIndex(tw, th, p.Rotation, p.FlipX, p.FlipY, x, y);
                            int v = sheet[r.Y + j / tw, r.X + j % tw];
                            if (v != map.BackgroundColor)
                                m[ty, tx] = v;
                        }
                    }
                }
                return new ImageData().Create(m);
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "background tiles rebuild failed", ex);
                return null;
            }
        }

        #endregion
    }
}
