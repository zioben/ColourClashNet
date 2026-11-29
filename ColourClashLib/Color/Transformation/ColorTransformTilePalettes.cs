using ColourClashNet.Export;
using ColourClashNet.Imaging;
using ColourClashNet.Log;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// Tile based consoles: every tile (or attribute area) uses one of P global palettes of K colors.
    /// <list type="number">
    /// <item>The image is reduced to the color depth of the hardware (or to its fixed palette).</item>
    /// <item>The palettes are fitted with a k-means whose centroids are palettes: every area is assigned to the palette
    /// that draws it with the smallest error, then every palette is refitted to the colors of its areas.</item>
    /// <item>Every pixel takes the nearest color of the palette of its area (and of the shared color).</item>
    /// <item>The tiles are deduplicated (flipped copies too, when the hardware flips) and, above the tile limit,
    /// the most similar ones are merged.</item>
    /// </list>
    /// The result keeps a <see cref="TileMap"/> (tiles, map, palettes) for the exports. Dithering is not used.
    /// </summary>
    public class ColorTransformTilePalettes : ColorTransformBase<TilePalettesOptions>, IMachineDataSource
    {
        static readonly string sC = nameof(ColorTransformTilePalettes);

        TileMap? tileMap;

        /// <summary>Creates the transformation.</summary>
        public ColorTransformTilePalettes()
        {
            Description = "Tiles with a palette chosen among a few global palettes (consoles)";
        }

        /// <inheritdoc/>
        public IReadOnlyList<object> MachineData => tileMap == null ? Array.Empty<object>() : new object[] { tileMap };

        /// <summary>The tile map of the last run, or null.</summary>
        public TileMap? TileMap => tileMap;

        /// <inheritdoc/>
        protected override ColorTransformResult ExecuteTransform(CancellationToken token)
        {
            string sM = nameof(ExecuteTransform);
            BypassDithering = true;
            tileMap = null;
            var o = Options.GetEffective();
            var solver = new Solver(o, Options.DistanceMode, Options.TrainingLoops);
            LogDebug(sC, sM, $"{Type} : {Options.System} : tiles {o.TileWidth}x{o.TileHeight}, areas {o.AreaWidth}x{o.AreaHeight}, {o.Palettes} palettes of {o.ColorsPerPalette}{(o.SharedColor ? " (shared color)" : "")}, {(o.FixedPalette ? $"fixed palette of {o.UserPalette.Count}" : o.ColorDepth.ToString())}, max tiles {o.MaxTiles}");
            tileMap = solver.Run(ImageSource, Options.System, token);
            LogDebug(sC, sM, $"{Type} : {tileMap.Tiles.Count} tiles, {tileMap.Palettes.Count} palettes{(tileMap.Warnings.Count > 0 ? $", {tileMap.Warnings[0]}" : "")}");
            return ColorTransformResult.CreateValidResult(ImageSource, tileMap.Render());
        }

        /// <summary>
        /// The palette fitting and the tile building of one run.
        /// </summary>
        sealed class Solver
        {
            readonly TilePalettesOptions o;
            readonly ColorDistanceEvaluationMode mode;
            readonly int loops;
            readonly int freeColors;
            readonly Dictionary<int, int> hardwareCache = new();

            public Solver(TilePalettesOptions options, ColorDistanceEvaluationMode mode, int loops)
            {
                o = options;
                this.mode = mode;
                this.loops = loops;
                freeColors = Math.Max(1, o.ColorsPerPalette - (o.SharedColor ? 1 : 0));
            }

            /// <summary>Nearest color the hardware can show.</summary>
            int ToHardware(int rgb)
            {
                if (!rgb.IsColor())
                    rgb = 0;
                if (hardwareCache.TryGetValue(rgb, out int result))
                    return result;
                if (o.FixedPalette)
                {
                    double best = double.MaxValue;
                    result = o.UserPalette[0];
                    foreach (int c in o.UserPalette)
                    {
                        double d = rgb.Distance(c, mode);
                        if (d < best)
                        {
                            best = d;
                            result = c;
                        }
                    }
                }
                else
                {
                    result = ColorTransformQuantization.QuantizeColor(o.ColorDepth, rgb) & 0xFFFFFF;
                }
                hardwareCache[rgb] = result;
                return result;
            }

            double Distance(int a, int b) => a.Distance(b, mode);

            /// <summary>Error of an area (color histogram) drawn with <paramref name="palette"/> plus the shared color.</summary>
            double AreaError(Dictionary<int, int> histogram, IReadOnlyList<int> palette, int shared)
            {
                double error = 0;
                foreach (var (color, count) in histogram)
                {
                    double best = shared >= 0 ? Distance(color, shared) : double.MaxValue;
                    foreach (int c in palette)
                    {
                        double d = Distance(color, c);
                        if (d < best)
                            best = d;
                    }
                    error += best * count;
                }
                return error;
            }

            /// <summary>
            /// The best <paramref name="k"/> colors of a histogram: weighted k-means (farthest point seeds), centers
            /// moved to the nearest hardware color.
            /// </summary>
            List<int> Fit(Dictionary<int, int> histogram, int k)
            {
                var colors = histogram.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).ToList();
                if (colors.Count <= k)
                    return colors.Select(kv => kv.Key).ToList();
                var centers = new List<int> { colors[0].Key };
                while (centers.Count < k)
                {
                    int next = colors.OrderByDescending(kv => kv.Value * centers.Min(c => Distance(kv.Key, c))).ThenBy(kv => kv.Key).First().Key;
                    if (centers.Contains(next))
                        break;
                    centers.Add(next);
                }
                for (int iteration = 0; iteration < 10; iteration++)
                {
                    var sums = new double[centers.Count, 4];
                    foreach (var (color, count) in colors)
                    {
                        int nearest = 0;
                        double best = double.MaxValue;
                        for (int i = 0; i < centers.Count; i++)
                        {
                            double d = Distance(color, centers[i]);
                            if (d < best)
                            {
                                best = d;
                                nearest = i;
                            }
                        }
                        sums[nearest, 0] += color.ToR() * (double)count;
                        sums[nearest, 1] += color.ToG() * (double)count;
                        sums[nearest, 2] += color.ToB() * (double)count;
                        sums[nearest, 3] += count;
                    }
                    bool changed = false;
                    for (int i = 0; i < centers.Count; i++)
                    {
                        if (sums[i, 3] == 0)
                            continue;
                        int moved = ToHardware(ColorIntExt.FromRGB(
                            (int)Math.Round(sums[i, 0] / sums[i, 3]), (int)Math.Round(sums[i, 1] / sums[i, 3]), (int)Math.Round(sums[i, 2] / sums[i, 3])));
                        if (moved != centers[i])
                        {
                            centers[i] = moved;
                            changed = true;
                        }
                    }
                    if (!changed)
                        break;
                }
                // Two centers may land on the same hardware color: fill with the most frequent colors left
                var result = centers.Distinct().ToList();
                foreach (var (color, _) in colors)
                {
                    if (result.Count >= k)
                        break;
                    if (!result.Contains(color))
                        result.Add(color);
                }
                return result;
            }

            public TileMap Run(ImageData image, TileSystem system, CancellationToken token)
            {
                int width = image.Width, height = image.Height;
                var source = image.GetMatrix();
                var colors = new int[height, width];
                var frequency = new Dictionary<int, int>();
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int c = ToHardware(source[y, x]);
                        colors[y, x] = c;
                        frequency[c] = frequency.GetValueOrDefault(c) + 1;
                    }
                token.ThrowIfCancellationRequested();

                // The shared color: the most frequent one
                int shared = o.SharedColor ? frequency.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key : -1;

                // Histogram of every area
                int areaColumns = (width + o.AreaWidth - 1) / o.AreaWidth, areaRows = (height + o.AreaHeight - 1) / o.AreaHeight;
                var areas = new Dictionary<int, int>[areaColumns * areaRows];
                for (int a = 0; a < areas.Length; a++)
                {
                    var histogram = new Dictionary<int, int>();
                    int x0 = (a % areaColumns) * o.AreaWidth, y0 = (a / areaColumns) * o.AreaHeight;
                    for (int y = y0; y < Math.Min(height, y0 + o.AreaHeight); y++)
                        for (int x = x0; x < Math.Min(width, x0 + o.AreaWidth); x++)
                            histogram[colors[y, x]] = histogram.GetValueOrDefault(colors[y, x]) + 1;
                    areas[a] = histogram;
                }

                var palettes = FitPalettes(areas, shared, token, out var assignment);

                // Full palettes: shared color first, padded to the palette size
                var full = palettes.Select(p =>
                {
                    var list = new List<int>();
                    if (o.SharedColor)
                        list.Add(shared);
                    list.AddRange(p);
                    while (list.Count < o.ColorsPerPalette)
                        list.Add(list.Count > 0 ? list[0] : 0);
                    return list.Take(o.ColorsPerPalette).ToArray();
                }).ToList();

                return BuildTiles(colors, width, height, areaColumns, assignment, full, system, token);
            }

            /// <summary>Fits the palettes to the areas; returns the free colors of every palette and the palette of every area.</summary>
            List<List<int>> FitPalettes(Dictionary<int, int>[] areas, int shared, CancellationToken token, out int[] assignment)
            {
                Dictionary<int, int> WithoutShared(Dictionary<int, int> histogram)
                    => shared < 0 ? histogram : histogram.Where(kv => kv.Key != shared).ToDictionary(kv => kv.Key, kv => kv.Value);

                int count = Math.Min(o.Palettes, areas.Length);
                // Seeds: the area with most colors, then the area worst drawn by the palettes chosen so far
                var palettes = new List<List<int>>();
                var seed = areas.Select((h, i) => (h, i)).OrderByDescending(p => p.h.Count).ThenBy(p => p.i).First().i;
                palettes.Add(Fit(WithoutShared(areas[seed]), freeColors));
                var bestError = areas.Select(h => AreaError(h, palettes[0], shared)).ToArray();
                while (palettes.Count < count)
                {
                    int worst = Array.IndexOf(bestError, bestError.Max());
                    if (bestError[worst] <= 0)
                        break;
                    var palette = Fit(WithoutShared(areas[worst]), freeColors);
                    palettes.Add(palette);
                    for (int a = 0; a < areas.Length; a++)
                        bestError[a] = Math.Min(bestError[a], AreaError(areas[a], palette, shared));
                }

                assignment = new int[areas.Length];
                var previous = Array.Empty<int>();
                for (int loop = 0; loop <= loops; loop++)
                {
                    token.ThrowIfCancellationRequested();
                    var current = new int[areas.Length];
                    var errors = new double[areas.Length];
                    Parallel.For(0, areas.Length, new ParallelOptions { CancellationToken = token }, a =>
                    {
                        double best = double.MaxValue;
                        for (int p = 0; p < palettes.Count; p++)
                        {
                            double error = AreaError(areas[a], palettes[p], shared);
                            if (error < best)
                            {
                                best = error;
                                current[a] = p;
                            }
                        }
                        errors[a] = best;
                    });
                    assignment = current;
                    if (loop == loops || current.SequenceEqual(previous))
                        break;
                    previous = current;
                    for (int p = 0; p < palettes.Count; p++)
                    {
                        var merged = new Dictionary<int, int>();
                        for (int a = 0; a < areas.Length; a++)
                            if (current[a] == p)
                                foreach (var (color, n) in areas[a])
                                    if (color != shared)
                                        merged[color] = merged.GetValueOrDefault(color) + n;
                        if (merged.Count > 0)
                            palettes[p] = Fit(merged, freeColors);
                        else
                        {
                            // Unused palette: moved to the area drawn worst
                            int worst = Array.IndexOf(errors, errors.Max());
                            palettes[p] = Fit(WithoutShared(areas[worst]), freeColors);
                        }
                    }
                }
                return palettes;
            }

            TileMap BuildTiles(int[,] colors, int width, int height, int areaColumns, int[] assignment, List<int[]> palettes, TileSystem system, CancellationToken token)
            {
                int tw = o.TileWidth, th = o.TileHeight;
                int columns = (width + tw - 1) / tw, rows = (height + th - 1) / th;
                var tiles = new List<byte[]>();
                var index = new Dictionary<string, int>();
                var cells = new TileCell[columns * rows];
                var usage = new List<int>();
                // Palette usage of every tile: a tile is compared in the colors of the palette it is used with most
                var paletteUsage = new List<Dictionary<int, int>>();
                for (int cy = 0; cy < rows; cy++)
                {
                    token.ThrowIfCancellationRequested();
                    for (int cx = 0; cx < columns; cx++)
                    {
                        int area = (cy * th / o.AreaHeight) * areaColumns + cx * tw / o.AreaWidth;
                        int paletteIndex = assignment[area];
                        var palette = palettes[paletteIndex];
                        var pattern = new byte[tw * th];
                        for (int y = 0; y < th; y++)
                            for (int x = 0; x < tw; x++)
                            {
                                int px = cx * tw + x, py = cy * th + y;
                                if (px >= width || py >= height)
                                    continue;
                                pattern[y * tw + x] = (byte)NearestIndex(palette, colors[py, px]);
                            }
                        // Canonical form: the smallest of the allowed flipped copies
                        var (key, canonical, flipX, flipY) = Canonical(pattern, tw, th);
                        if (!index.TryGetValue(key, out int tile))
                        {
                            tile = tiles.Count;
                            index[key] = tile;
                            tiles.Add(canonical);
                            usage.Add(0);
                            paletteUsage.Add(new Dictionary<int, int>());
                        }
                        usage[tile]++;
                        paletteUsage[tile][paletteIndex] = paletteUsage[tile].GetValueOrDefault(paletteIndex) + 1;
                        cells[cy * columns + cx] = new TileCell(tile, paletteIndex, flipX, flipY);
                    }
                }
                var map = new TileMap(system, tw, th, columns, rows, width, height, palettes, tiles, cells, o.SharedColor);
                if (o.MaxTiles <= 0 || tiles.Count <= o.MaxTiles)
                    return map;
                var dominant = paletteUsage.Select(u => u.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key).ToArray();
                return MergeTiles(map, usage, dominant, token);
            }

            int NearestIndex(int[] palette, int color)
            {
                int best = 0;
                double bestDistance = double.MaxValue;
                for (int i = 0; i < palette.Length; i++)
                {
                    double d = Distance(color, palette[i]);
                    if (d < bestDistance)
                    {
                        bestDistance = d;
                        best = i;
                    }
                }
                return best;
            }

            (string Key, byte[] Pattern, bool FlipX, bool FlipY) Canonical(byte[] pattern, int tw, int th)
            {
                var best = (Key: Convert.ToBase64String(pattern), Pattern: pattern, FlipX: false, FlipY: false);
                if (!o.AllowFlip)
                    return best;
                foreach (var (fx, fy) in new[] { (true, false), (false, true), (true, true) })
                {
                    var flipped = new byte[pattern.Length];
                    for (int y = 0; y < th; y++)
                        for (int x = 0; x < tw; x++)
                            flipped[y * tw + x] = pattern[(fy ? th - 1 - y : y) * tw + (fx ? tw - 1 - x : x)];
                    var key = Convert.ToBase64String(flipped);
                    if (string.CompareOrdinal(key, best.Key) < 0)
                        best = (key, flipped, fx, fy);
                }
                return best;
            }

            /// <summary>
            /// Reduces the tiles to the limit with a k-medoids: the representatives start from the most used tile and the
            /// tiles farthest from the chosen ones; every tile goes to the representative that draws it best (in the colors
            /// of the palette the tile is used with most); every group then keeps the member that draws the group best.
            /// </summary>
            TileMap MergeTiles(TileMap map, List<int> usage, int[] dominant, CancellationToken token)
            {
                int n = map.Tiles.Count, k = o.MaxTiles, size = map.TileWidth * map.TileHeight;
                // Distance between two indexes in every palette
                var indexDistance = map.Palettes.Select(p =>
                {
                    var m = new double[p.Length, p.Length];
                    for (int a = 0; a < p.Length; a++)
                        for (int b = 0; b < p.Length; b++)
                            m[a, b] = Distance(p[a], p[b]);
                    return m;
                }).ToArray();
                // Cost of drawing tile i with the pattern of tile r, weighted by the uses of i
                double Cost(int i, int r)
                {
                    var m = indexDistance[dominant[i]];
                    var a = map.Tiles[i];
                    var b = map.Tiles[r];
                    double sum = 0;
                    for (int p = 0; p < size; p++)
                        sum += m[a[p], b[p]];
                    return sum * usage[i];
                }

                // Seeds: farthest point from the most used tile
                var representatives = new List<int> { Enumerable.Range(0, n).OrderByDescending(i => usage[i]).ThenBy(i => i).First() };
                var nearest = Enumerable.Range(0, n).Select(i => Cost(i, representatives[0])).ToArray();
                while (representatives.Count < k)
                {
                    token.ThrowIfCancellationRequested();
                    int far = Array.IndexOf(nearest, nearest.Max());
                    if (nearest[far] <= 0)
                        break;
                    representatives.Add(far);
                    for (int i = 0; i < n; i++)
                        nearest[i] = Math.Min(nearest[i], Cost(i, far));
                }

                var group = new int[n];
                for (int iteration = 0; iteration < 3; iteration++)
                {
                    token.ThrowIfCancellationRequested();
                    var reps = representatives.ToArray();
                    Parallel.For(0, n, new ParallelOptions { CancellationToken = token }, i =>
                    {
                        double best = double.MaxValue;
                        for (int g = 0; g < reps.Length; g++)
                        {
                            double c = Cost(i, reps[g]);
                            if (c < best)
                            {
                                best = c;
                                group[i] = g;
                            }
                        }
                    });
                    bool changed = false;
                    for (int g = 0; g < representatives.Count; g++)
                    {
                        var members = Enumerable.Range(0, n).Where(i => group[i] == g).ToList();
                        if (members.Count < 2)
                            continue;
                        int medoid = members.OrderBy(r => members.Sum(i => Cost(i, r))).ThenBy(r => r).First();
                        if (medoid != representatives[g])
                        {
                            representatives[g] = medoid;
                            changed = true;
                        }
                    }
                    if (!changed)
                        break;
                }

                var newIndex = new Dictionary<int, int>();
                var tiles = new List<byte[]>();
                var cells = map.Cells.Select(cell =>
                {
                    int representative = representatives[group[cell.Tile]];
                    if (!newIndex.TryGetValue(representative, out int id))
                    {
                        id = tiles.Count;
                        newIndex[representative] = id;
                        tiles.Add(map.Tiles[representative]);
                    }
                    // A tile replaced by its representative keeps the flips of the cell
                    return cell with { Tile = id };
                }).ToArray();
                var merged = new TileMap(map.System, map.TileWidth, map.TileHeight, map.Columns, map.Rows, map.Width, map.Height, map.Palettes, tiles, cells, map.SharedColor);
                merged.AddWarning($"{n} different tiles, limit {k}: similar tiles merged into {tiles.Count}");
                return merged;
            }
        }
    }
}
