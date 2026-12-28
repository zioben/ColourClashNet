using ColourClashNet.Imaging;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace ColourClashProcessing.FrameParts
{
    /// <summary>
    /// Result of <see cref="FramePartsDecomposer.Process"/>.
    /// </summary>
    public sealed class FramePartsResult
    {
        /// <summary>The parts, stacked or packed.</summary>
        public required ImageData PartSheet { get; init; }

        /// <summary>The descriptor: parts and frame compositions.</summary>
        public required FramePartsMap Map { get; init; }

        /// <summary>The input image rebuilt from the parts (the check of the decomposition).</summary>
        public required ImageData Rebuilt { get; init; }

        /// <summary>Processing time in milliseconds.</summary>
        public double ProcessingTime { get; init; }

        /// <summary>Opaque pixels stored in the parts, as a share of the opaque pixels of the frames.</summary>
        public double StoredRatio => Map.FramePixels == 0 ? 0 : (double)Map.PartPixels / Map.FramePixels;

        /// <summary>Pixels of all the rebuilt frames that differ from the source.</summary>
        public long Error => Map.Frames.Sum(f => (long)f.Error);
    }

    /// <summary>
    /// Splits the frames of an image (blobs, usually stacked vertically) into parts stored once and drawn in several
    /// frames, so that the frames take less memory. Lossless: every frame is rebuilt exactly.
    /// <para/>
    /// Steps (see docs/FrameParts-plan.md):
    /// 1. frames = the blobs of the input image, with their masks;
    /// 2. windows of pixels of every row are hashed; equal windows in two frames vote for the offset between the frames;
    /// 3. for the best offsets of every frame, the pixels equal in the two frames, and the pixels matching the same set
    ///    of frames, form connected regions: the candidate parts;
    /// 4. every candidate is searched in all the frames through the rarest window of pixels it contains;
    /// 5. greedy cover: the candidate that saves the most pixels is taken first, until no candidate saves
    ///    <see cref="FramePartsOptions.MinPartArea"/> pixels;
    /// 6. the uncovered pixels of each frame become residual parts;
    /// 7. the parts are stacked or packed in the part sheet and every frame is rebuilt and checked.
    /// </summary>
    public static class FramePartsDecomposer
    {
        static readonly string sC = nameof(FramePartsDecomposer);

        #region internal model

        /// <summary>A frame: its pixels and mask in a row-major array of its bounding box.</summary>
        sealed class Frame
        {
            public int Index;
            public int BlobId;
            public int X0, Y0, W, H;
            public int[] Pix = Array.Empty<int>();
            public bool[] Op = Array.Empty<bool>();
            public bool[] Covered = Array.Empty<bool>();
            public int Area;
            // Horizontal bands: key, first and last opaque column of every row (key 0 and -1 for an empty row)
            public ulong[] RowKey = Array.Empty<ulong>();
            public int[] RowLeft = Array.Empty<int>();
            public int[] RowRight = Array.Empty<int>();
            public bool[] RowCovered = Array.Empty<bool>();
            public readonly List<(Content Part, int X, int Y)> Placements = new();
            // First frame with the same pixels: this frame reuses its placements
            public Frame? SameAs;
        }

        /// <summary>The pixels of a part: bounding box, colors and mask.</summary>
        sealed class Content
        {
            public int W, H, Area;
            public int[] Pix = Array.Empty<int>();
            public bool[] Mask = Array.Empty<bool>();
            public ulong Hash;
            public bool Residual;
            public int Uses;
            // Horizontal bands: key of every row and its first opaque column, relative to the band
            public ulong[] RowKeys = Array.Empty<ulong>();
            public int[] RowLeft = Array.Empty<int>();
            public int Id;
            public readonly List<(int Frame, int X, int Y)> Places = new();

            public bool SameAs(Content other)
            {
                if (W != other.W || H != other.H || Area != other.Area)
                    return false;
                for (int i = 0; i < Pix.Length; i++)
                    if (Mask[i] != other.Mask[i] || (Mask[i] && Pix[i] != other.Pix[i]))
                        return false;
                return true;
            }
        }

        /// <summary>An occurrence of a run or a window: frame, column, row (from the top of the frame).</summary>
        readonly record struct Occ(int Frame, int X, int Y);

        const ulong FnvOffset = 14695981039346656037UL;
        const ulong FnvPrime = 1099511628211UL;

        static ulong Hash(int[] data, int start, int count)
        {
            ulong h = FnvOffset ^ (ulong)count;
            for (int i = start; i < start + count; i++)
            {
                h ^= (uint)data[i];
                h *= FnvPrime;
            }
            return h;
        }

        #endregion

        /// <summary>
        /// Splits the frames of <paramref name="image"/> into shared parts.
        /// </summary>
        /// <param name="image">Image with the frames, usually the blobs stacked vertically.</param>
        /// <param name="options">Settings.</param>
        /// <param name="imageRois">ROI map of <paramref name="image"/> (from the stacking), to lead back to the original blobs; optional.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The part sheet, the descriptor and the rebuilt image, or null on error.</returns>
        public static FramePartsResult? Process(ImageData image, FramePartsOptions options, RoiMap? imageRois = null, CancellationToken token = default)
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

                var frames = ExtractFrames(image, options, token);
                if (frames == null || frames.Count == 0)
                {
                    LogMan.Error(sC, sM, "no frames found: check the background colors");
                    return null;
                }
                LogMan.Debug(sC, sM, $"{frames.Count} frames, {frames.Sum(f => (long)f.Area)} pixels");

                // Identical frames: only the first one is analysed, the others reuse its placements
                var allFrames = frames;
                frames = FindDuplicates(allFrames);
                if (frames.Count < allFrames.Count)
                    LogMan.Debug(sC, sM, $"{allFrames.Count - frames.Count} frames are copies of earlier frames");
                for (int i = 0; i < frames.Count; i++)
                    frames[i].Index = i;

                List<Content> shared, residuals;
                if (options.Strategy == FramePartsStrategy.Bands)
                {
                    IndexRows(frames);
                    var candidates = BandCandidates(frames, options, token);
                    shared = BandCover(frames, candidates, options, token);
                    LogMan.Trace(sC, sM, $"{candidates.Count} candidate bands, {shared.Count} taken");
                    residuals = BandResiduals(frames, token);
                    // Bands are drawn from the top
                    foreach (var f in frames)
                        f.Placements.Sort((p, q) => p.Y.CompareTo(q.Y));
                }
                else
                {
                    // Every pass looks for parts among the pixels the previous passes left uncovered
                    var windows = IndexWindows(frames, options.MinRunLength, token);
                    var known = new Dictionary<ulong, List<Content>>();
                    shared = new List<Content>();
                    for (int pass = 0; pass < options.Passes; pass++)
                    {
                        var candidates = FindCandidates(frames, windows, known, options, pass > 0, token);
                        var chosen = GreedyCover(frames, candidates, options, token);
                        LogMan.Trace(sC, sM, $"pass {pass + 1} : {candidates.Count} candidate parts, {chosen.Count} taken");
                        shared.AddRange(chosen);
                        if (chosen.Count == 0)
                            break;
                    }
                    residuals = BuildResiduals(frames, options, token);
                }
                for (int i = 0; i < allFrames.Count; i++)
                    allFrames[i].Index = i;
                foreach (var f in allFrames.Where(f => f.SameAs != null))
                    foreach (var p in f.SameAs!.Placements)
                    {
                        f.Placements.Add(p);
                        p.Part.Uses++;
                    }
                frames = allFrames;
                var parts = shared.Concat(residuals).ToList();
                for (int i = 0; i < parts.Count; i++)
                    parts[i].Id = i + 1;
                LogMan.Debug(sC, sM, $"{shared.Count} shared parts, {residuals.Count} residual parts");

                var result = BuildResult(image, frames, parts, options, imageRois);
                timer.Stop();
                var final = new FramePartsResult
                {
                    PartSheet = result.Sheet,
                    Map = result.Map,
                    Rebuilt = result.Rebuilt,
                    ProcessingTime = timer.Elapsed.TotalMilliseconds,
                };
                LogMan.Debug(sC, sM, $"{frames.Count} frames from {parts.Count} parts : {final.Map.FramePixels} pixels stored as {final.Map.PartPixels} ({100 * final.StoredRatio:F1}%), error {final.Error}, {final.ProcessingTime:F0} ms");
                return final;
            }
            catch (OperationCanceledException)
            {
                LogMan.Warning(sC, sM, "Operation cancelled");
                return null;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "frame parts decomposition failed", ex);
                return null;
            }
        }

        #region frames

        static List<Frame>? ExtractFrames(ImageData image, FramePartsOptions options, CancellationToken token)
        {
            string sM = nameof(ExtractFrames);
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
                LogMan.Error(sC, sM, $"frame detection failed : {detection.Message}");
                return null;
            }
            var matrix = image.GetMatrix();
            var frames = new List<Frame>(blob.BlobList.Count);
            foreach (var item in blob.BlobList)
            {
                var f = new Frame
                {
                    Index = frames.Count,
                    BlobId = item.BlobId,
                    X0 = item.XMin,
                    Y0 = item.YMin,
                    W = item.Width,
                    H = item.Height,
                };
                f.Pix = new int[f.W * f.H];
                f.Op = new bool[f.W * f.H];
                f.Covered = new bool[f.W * f.H];
                foreach (var rl in item.RunLengths)
                {
                    int row = (rl.Y - f.Y0) * f.W;
                    for (int x = rl.XS; x <= rl.XE; x++)
                    {
                        f.Op[row + x - f.X0] = true;
                        f.Pix[row + x - f.X0] = matrix[rl.Y, x];
                    }
                }
                f.Area = item.Area;
                frames.Add(f);
            }
            return frames;
        }

        /// <summary>
        /// Links every frame to the first earlier frame with the same size and pixels (<see cref="Frame.SameAs"/>).
        /// </summary>
        /// <returns>The frames that are not copies, in their order.</returns>
        static List<Frame> FindDuplicates(List<Frame> frames)
        {
            var unique = new List<Frame>(frames.Count);
            var byHash = new Dictionary<ulong, List<Frame>>();
            foreach (var f in frames)
            {
                ulong h = Hash(f.Pix, 0, f.Pix.Length) ^ ((ulong)f.W << 32 | (uint)f.H);
                for (int i = 0; i < f.Op.Length; i++)
                    if (f.Op[i])
                        h = (h ^ (uint)i) * FnvPrime;
                if (!byHash.TryGetValue(h, out var list))
                    byHash[h] = list = new List<Frame>();
                f.SameAs = list.FirstOrDefault(g => g.W == f.W && g.H == f.H && g.Op.AsSpan().SequenceEqual(f.Op) && g.Pix.AsSpan().SequenceEqual(f.Pix));
                if (f.SameAs == null)
                {
                    list.Add(f);
                    unique.Add(f);
                }
            }
            return unique;
        }

        #endregion

        #region candidates

        /// <summary>
        /// Windows of <paramref name="runMin"/> opaque pixels at every position of every frame, to find a candidate in
        /// all the frames.
        /// </summary>
        static Dictionary<ulong, List<Occ>> IndexWindows(List<Frame> frames, int runMin, CancellationToken token)
        {
            var windows = new Dictionary<ulong, List<Occ>>();
            foreach (var f in frames)
            {
                token.ThrowIfCancellationRequested();
                for (int y = 0; y < f.H; y++)
                {
                    int row = y * f.W, run = 0;
                    for (int x = 0; x < f.W; x++)
                    {
                        run = f.Op[row + x] ? run + 1 : 0;
                        if (run >= runMin)
                            Add(windows, Hash(f.Pix, row + x - runMin + 1, runMin), new Occ(f.Index, x - runMin + 1, y));
                    }
                }
            }
            return windows;
        }

        /// <summary>
        /// Candidate parts: regions of pixels equal in two frames at the best offsets, found in all the frames.
        /// </summary>
        /// <param name="uncoveredOnly">Look only at the pixels not covered yet (passes after the first).</param>
        static List<Content> FindCandidates(List<Frame> frames, Dictionary<ulong, List<Occ>> windows, Dictionary<ulong, List<Content>> contents,
            FramePartsOptions options, bool uncoveredOnly, CancellationToken token)
        {
            int runMin = options.MinRunLength;

            // Windows of 2 x runMin pixels at every position (owner's left alignment: the key is the content only, not
            // the column); equal windows in two frames vote for the offset between the frames
            int voteLength = 2 * runMin;
            var keys = new Dictionary<ulong, List<Occ>>();
            foreach (var f in frames)
            {
                token.ThrowIfCancellationRequested();
                for (int y = 0; y < f.H; y++)
                {
                    int row = y * f.W, run = 0;
                    for (int x = 0; x < f.W; x++)
                    {
                        run = f.Op[row + x] && !(uncoveredOnly && f.Covered[row + x]) ? run + 1 : 0;
                        if (run >= voteLength)
                            Add(keys, Hash(f.Pix, row + x - voteLength + 1, voteLength), new Occ(f.Index, x - voteLength + 1, y - f.H));
                    }
                }
            }

            var votes = new Dictionary<(int A, int B, int Dx, int Dy), int>();
            foreach (var list in keys.Values)
            {
                if (list.Count < 2 || list.Count > options.MaxKeyOccurrences)
                    continue;
                for (int p = 0; p < list.Count; p++)
                    for (int q = 0; q < list.Count; q++)
                    {
                        var a = list[p];
                        var b = list[q];
                        if (a.Frame == b.Frame)
                            continue;
                        var k = (a.Frame, b.Frame, b.X - a.X, b.Y - a.Y);
                        votes[k] = votes.GetValueOrDefault(k) + 1;
                    }
            }
            token.ThrowIfCancellationRequested();

            // Best offsets of every frame
            var best = votes
                .Where(v => v.Value >= options.MinPartArea)
                .GroupBy(v => v.Key.A)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(v => v.Value).Take(options.OffsetsPerFrame).Select(v => v.Key).ToList());

            var result = new List<Content>();
            foreach (var (a, offsets) in best)
            {
                token.ThrowIfCancellationRequested();
                // Regions equal to one other frame, and regions matching the same set of other frames
                var regions = offsets.SelectMany(o => EqualRegions(frames[a], frames[o.B], o.Dx, o.Dy, options.MinPartArea, uncoveredOnly))
                    .Concat(SignatureRegions(frames, a, offsets, options.MinPartArea, uncoveredOnly));
                foreach (var region in regions)
                {
                    if (contents.TryGetValue(region.Hash, out var same) && same.Any(c => c.SameAs(region)))
                        continue;
                    if (!contents.TryGetValue(region.Hash, out same))
                        contents[region.Hash] = same = new List<Content>();
                    same.Add(region);
                    FindPlaces(region, frames, windows, runMin);
                    if (region.Places.Count >= 2)
                        result.Add(region);
                }
            }
            return result;
        }

        static void Add(Dictionary<ulong, List<Occ>> index, ulong key, Occ occ)
        {
            if (!index.TryGetValue(key, out var list))
                index[key] = list = new List<Occ>();
            list.Add(occ);
        }

        /// <summary>
        /// Connected regions of the pixels equal in <paramref name="a"/> and in <paramref name="b"/> moved by
        /// (<paramref name="dx"/>, <paramref name="dy"/>) (offset between the anchors, bottom left).
        /// </summary>
        static IEnumerable<Content> EqualRegions(Frame a, Frame b, int dx, int dy, int minArea, bool uncoveredOnly)
        {
            var eq = new bool[a.W * a.H];
            int count = 0;
            for (int y = 0; y < a.H; y++)
            {
                int yb = y - a.H + dy + b.H;
                if (yb < 0 || yb >= b.H)
                    continue;
                for (int x = 0; x < a.W; x++)
                {
                    int xb = x + dx;
                    if (xb < 0 || xb >= b.W)
                        continue;
                    int ia = y * a.W + x, ib = yb * b.W + xb;
                    if (a.Op[ia] && b.Op[ib] && a.Pix[ia] == b.Pix[ib] && !(uncoveredOnly && a.Covered[ia]))
                    {
                        eq[ia] = true;
                        count++;
                    }
                }
            }
            if (count < minArea)
                yield break;
            foreach (var (pixels, x0, y0, x1, y1) in Components(eq, a.W, a.H))
            {
                if (pixels.Count < minArea)
                    continue;
                yield return CreateContent(a, pixels, x0, y0, x1, y1);
            }
        }

        /// <summary>
        /// Regions of <paramref name="a"/> whose pixels match the same set of other frames (at the given offsets):
        /// a pixel of the torso matches many frames, a pixel of the legs only a few, so the two become separate parts.
        /// </summary>
        static IEnumerable<Content> SignatureRegions(List<Frame> frames, int ai, List<(int A, int B, int Dx, int Dy)> offsets, int minArea, bool uncoveredOnly)
        {
            var a = frames[ai];
            int count = Math.Min(offsets.Count, 64);
            var sig = new ulong[a.W * a.H];
            for (int k = 0; k < count; k++)
            {
                var (_, bi, dx, dy) = offsets[k];
                var b = frames[bi];
                for (int y = 0; y < a.H; y++)
                {
                    int yb = y - a.H + dy + b.H;
                    if (yb < 0 || yb >= b.H)
                        continue;
                    for (int x = 0; x < a.W; x++)
                    {
                        int xb = x + dx;
                        if (xb < 0 || xb >= b.W)
                            continue;
                        int ia = y * a.W + x, ib = yb * b.W + xb;
                        if (a.Op[ia] && b.Op[ib] && a.Pix[ia] == b.Pix[ib] && !(uncoveredOnly && a.Covered[ia]))
                            sig[ia] |= 1UL << k;
                    }
                }
            }
            // Connected pixels with the same signature
            var seen = new bool[sig.Length];
            var stack = new Stack<int>();
            for (int start = 0; start < sig.Length; start++)
            {
                if (sig[start] == 0 || seen[start])
                    continue;
                ulong s = sig[start];
                var pixels = new List<int>();
                int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
                seen[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int i = stack.Pop();
                    pixels.Add(i);
                    int x = i % a.W, y = i / a.W;
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                    for (int ny = Math.Max(0, y - 1); ny <= Math.Min(a.H - 1, y + 1); ny++)
                        for (int nx = Math.Max(0, x - 1); nx <= Math.Min(a.W - 1, x + 1); nx++)
                        {
                            int n = ny * a.W + nx;
                            if (!seen[n] && sig[n] == s)
                            {
                                seen[n] = true;
                                stack.Push(n);
                            }
                        }
                }
                if (pixels.Count >= minArea)
                    yield return CreateContent(a, pixels, x0, y0, x1, y1);
            }
        }

        /// <summary>
        /// 8-connected components of a mask: pixel indexes and bounding box (inclusive).
        /// </summary>
        static IEnumerable<(List<int> Pixels, int X0, int Y0, int X1, int Y1)> Components(bool[] mask, int w, int h)
        {
            var seen = new bool[mask.Length];
            var stack = new Stack<int>();
            for (int start = 0; start < mask.Length; start++)
            {
                if (!mask[start] || seen[start])
                    continue;
                var pixels = new List<int>();
                int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
                seen[start] = true;
                stack.Push(start);
                while (stack.Count > 0)
                {
                    int i = stack.Pop();
                    pixels.Add(i);
                    int x = i % w, y = i / w;
                    if (x < x0) x0 = x;
                    if (x > x1) x1 = x;
                    if (y < y0) y0 = y;
                    if (y > y1) y1 = y;
                    for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1); ny++)
                        for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                        {
                            int n = ny * w + nx;
                            if (mask[n] && !seen[n])
                            {
                                seen[n] = true;
                                stack.Push(n);
                            }
                        }
                }
                yield return (pixels, x0, y0, x1, y1);
            }
        }

        /// <summary>
        /// The content of the given pixels of a frame, cropped to their bounding box.
        /// </summary>
        static Content CreateContent(Frame f, List<int> pixels, int x0, int y0, int x1, int y1)
        {
            var c = new Content { W = x1 - x0 + 1, H = y1 - y0 + 1, Area = pixels.Count };
            c.Pix = new int[c.W * c.H];
            c.Mask = new bool[c.W * c.H];
            foreach (int i in pixels)
            {
                int x = i % f.W - x0, y = i / f.W - y0;
                c.Mask[y * c.W + x] = true;
                c.Pix[y * c.W + x] = f.Pix[i];
            }
            ulong h = FnvOffset ^ (ulong)c.W ^ ((ulong)c.H << 20);
            for (int i = 0; i < c.Pix.Length; i++)
            {
                h ^= c.Mask[i] ? (uint)c.Pix[i] : 0x5A5A5A5Au;
                h *= FnvPrime;
            }
            c.Hash = h;
            return c;
        }

        /// <summary>
        /// Finds every place where <paramref name="c"/> matches a frame exactly, through the rarest window of pixels
        /// it contains.
        /// </summary>
        static void FindPlaces(Content c, List<Frame> frames, Dictionary<ulong, List<Occ>> windows, int runMin)
        {
            List<Occ>? rarest = null;
            int kx = 0, ky = 0;
            for (int y = 0; y < c.H; y++)
            {
                int row = y * c.W, run = 0;
                for (int x = 0; x < c.W; x++)
                {
                    run = c.Mask[row + x] ? run + 1 : 0;
                    if (run < runMin)
                        continue;
                    int s = x - runMin + 1;
                    if (windows.TryGetValue(Hash(c.Pix, row + s, runMin), out var list) && (rarest == null || list.Count < rarest.Count))
                    {
                        rarest = list;
                        kx = s;
                        ky = y;
                    }
                }
            }
            if (rarest == null)
                return;
            var places = new HashSet<(int, int, int)>();
            foreach (var occ in rarest)
            {
                var f = frames[occ.Frame];
                int px = occ.X - kx, py = occ.Y - ky;
                if (px < 0 || py < 0 || px + c.W > f.W || py + c.H > f.H)
                    continue;
                if (Matches(c, f, px, py) && places.Add((occ.Frame, px, py)))
                    c.Places.Add((occ.Frame, px, py));
            }
        }

        static bool Matches(Content c, Frame f, int px, int py)
        {
            for (int y = 0; y < c.H; y++)
            {
                int row = y * c.W, frow = (py + y) * f.W + px;
                for (int x = 0; x < c.W; x++)
                {
                    if (!c.Mask[row + x])
                        continue;
                    int i = frow + x;
                    if (!f.Op[i] || f.Pix[i] != c.Pix[row + x])
                        return false;
                }
            }
            return true;
        }

        #endregion

        #region cover and residuals

        /// <summary>Pixels a placement would cover that are not covered yet.</summary>
        static int NewPixels(Content c, Frame f, int px, int py)
        {
            int n = 0;
            for (int y = 0; y < c.H; y++)
            {
                int row = y * c.W, frow = (py + y) * f.W + px;
                for (int x = 0; x < c.W; x++)
                    if (c.Mask[row + x] && !f.Covered[frow + x])
                        n++;
            }
            return n;
        }

        static int Gain(Content c, List<Frame> frames)
            => c.Places.Sum(p => NewPixels(c, frames[p.Frame], p.X, p.Y)) - c.Area;

        static void Place(Content c, Frame f, int px, int py)
        {
            for (int y = 0; y < c.H; y++)
            {
                int row = y * c.W, frow = (py + y) * f.W + px;
                for (int x = 0; x < c.W; x++)
                    if (c.Mask[row + x])
                        f.Covered[frow + x] = true;
            }
            f.Placements.Add((c, px, py));
            c.Uses++;
        }

        /// <summary>
        /// Takes the candidate that saves the most pixels first (lazy priority queue: gains only decrease).
        /// </summary>
        static List<Content> GreedyCover(List<Frame> frames, List<Content> candidates, FramePartsOptions options, CancellationToken token)
        {
            var queue = new PriorityQueue<Content, int>();
            foreach (var c in candidates)
            {
                int g = Gain(c, frames);
                if (g >= options.MinPartArea)
                    queue.Enqueue(c, -g);
            }
            var chosen = new List<Content>();
            while (queue.TryDequeue(out var c, out _))
            {
                token.ThrowIfCancellationRequested();
                int g = Gain(c, frames);
                if (g < options.MinPartArea)
                    continue;
                if (queue.TryPeek(out _, out int next) && g < -next)
                {
                    queue.Enqueue(c, -g);
                    continue;
                }
                foreach (var (fi, px, py) in c.Places)
                {
                    var f = frames[fi];
                    if (NewPixels(c, f, px, py) > 0)
                        Place(c, f, px, py);
                }
                chosen.Add(c);
            }
            return chosen;
        }

        /// <summary>
        /// The uncovered pixels of each frame: one part up to <see cref="FramePartsOptions.MinResidualPart"/> pixels,
        /// otherwise one part per connected piece; equal residuals of different frames are stored once.
        /// </summary>
        static List<Content> BuildResiduals(List<Frame> frames, FramePartsOptions options, CancellationToken token)
        {
            var result = new List<Content>();
            var known = new Dictionary<ulong, List<Content>>();
            foreach (var f in frames)
            {
                token.ThrowIfCancellationRequested();
                var left = new bool[f.Op.Length];
                int count = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
                var pixels = new List<int>();
                for (int i = 0; i < left.Length; i++)
                {
                    if (!f.Op[i] || f.Covered[i])
                        continue;
                    left[i] = true;
                    count++;
                    pixels.Add(i);
                    int x = i % f.W, y = i / f.W;
                    x0 = Math.Min(x0, x); x1 = Math.Max(x1, x);
                    y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                }
                if (count == 0)
                    continue;
                var pieces = count <= options.MinResidualPart
                    ? new List<(List<int>, int, int, int, int)> { (pixels, x0, y0, x1, y1) }
                    : Components(left, f.W, f.H).ToList();
                foreach (var (piece, px0, py0, px1, py1) in pieces)
                {
                    var c = CreateContent(f, piece, px0, py0, px1, py1);
                    c.Residual = true;
                    if (!known.TryGetValue(c.Hash, out var same))
                        known[c.Hash] = same = new List<Content>();
                    var existing = same.FirstOrDefault(s => s.SameAs(c));
                    if (existing == null)
                    {
                        same.Add(c);
                        result.Add(c);
                        existing = c;
                    }
                    Place(existing, f, px0, py0);
                }
            }
            return result;
        }

        #endregion

        #region horizontal bands

        /// <summary>
        /// Key of every row of every frame: the pixels from the first to the last opaque column (owner's left alignment:
        /// the same row content has the same key wherever it is).
        /// </summary>
        static void IndexRows(List<Frame> frames)
        {
            foreach (var f in frames)
            {
                f.RowKey = new ulong[f.H];
                f.RowLeft = new int[f.H];
                f.RowRight = new int[f.H];
                f.RowCovered = new bool[f.H];
                for (int y = 0; y < f.H; y++)
                {
                    int row = y * f.W, left = -1, right = -1;
                    for (int x = 0; x < f.W; x++)
                        if (f.Op[row + x])
                        {
                            if (left < 0) left = x;
                            right = x;
                        }
                    f.RowLeft[y] = left;
                    f.RowRight[y] = right;
                    if (left < 0)
                        continue;
                    ulong h = FnvOffset ^ (ulong)(right - left + 1);
                    for (int x = left; x <= right; x++)
                    {
                        h ^= f.Op[row + x] ? (uint)f.Pix[row + x] : 0x5A5A5A5Au;
                        h *= FnvPrime;
                    }
                    f.RowKey[y] = h == 0 ? 1 : h;
                }
            }
        }

        /// <summary>True when rows <paramref name="ya"/> of <paramref name="a"/> and <paramref name="yb"/> of <paramref name="b"/> are equal with the columns moved by <paramref name="dx"/>.</summary>
        static bool SameRow(Frame a, int ya, Frame b, int yb, int dx)
            => ya >= 0 && yb >= 0 && ya < a.H && yb < b.H && a.RowKey[ya] != 0 && a.RowKey[ya] == b.RowKey[yb] && b.RowLeft[yb] - a.RowLeft[ya] == dx;

        /// <summary>
        /// Candidate bands: the longest runs of equal rows of every pair of frames, and the runs of rows of a frame that
        /// match the same set of other frames (a torso shared by many frames, legs shared by a few).
        /// </summary>
        static List<Content> BandCandidates(List<Frame> frames, FramePartsOptions options, CancellationToken token)
        {
            var index = new Dictionary<ulong, List<(int F, int Y)>>();
            foreach (var f in frames)
                for (int y = 0; y < f.H; y++)
                    if (f.RowKey[y] != 0)
                    {
                        if (!index.TryGetValue(f.RowKey[y], out var list))
                            index[f.RowKey[y]] = list = new List<(int, int)>();
                        list.Add((f.Index, y));
                    }

            // Longest common runs of rows of every pair of frames
            var matches = frames.Select(_ => new List<(int B, int Y0, int Length, int Dy, int Dx)>()).ToList();
            foreach (var list in index.Values)
            {
                token.ThrowIfCancellationRequested();
                if (list.Count < 2 || list.Count > options.MaxKeyOccurrences)
                    continue;
                for (int p = 0; p < list.Count; p++)
                    for (int q = p + 1; q < list.Count; q++)
                    {
                        var (fa, ya) = list[p];
                        var (fb, yb) = list[q];
                        var a = frames[fa];
                        var b = frames[fb];
                        int dx = b.RowLeft[yb] - a.RowLeft[ya];
                        // Only the start of a run: the rows above must differ
                        if (SameRow(a, ya - 1, b, yb - 1, dx))
                            continue;
                        int length = 1;
                        while (SameRow(a, ya + length, b, yb + length, dx) && (fa != fb || ya + length < yb))
                            length++;
                        if (length < options.MinBandHeight)
                            continue;
                        matches[fa].Add((fb, ya, length, yb - ya, dx));
                        matches[fb].Add((fa, yb, length, ya - yb, -dx));
                    }
            }

            var known = new Dictionary<ulong, List<Content>>();
            var result = new List<Content>();
            void Candidate(Frame f, int y0, int length)
            {
                var c = CreateBand(f, y0, length);
                if (c.Area < options.MinPartArea || c.W < options.MinBandWidth)
                    return;
                if (!known.TryGetValue(c.Hash, out var same))
                    known[c.Hash] = same = new List<Content>();
                if (same.Any(s => s.SameAs(c)))
                    return;
                same.Add(c);
                FindBandPlaces(c, frames, index);
                if (c.Places.Count >= 2)
                    result.Add(c);
            }

            foreach (var a in frames)
            {
                token.ThrowIfCancellationRequested();
                var list = matches[a.Index].OrderByDescending(m => m.Length).ToList();
                // Pairwise longest runs
                foreach (var m in list.Take(options.OffsetsPerFrame))
                    Candidate(a, m.Y0, m.Length);
                // Runs of rows with the same set of matching frames
                var sig = new ulong[a.H];
                for (int k = 0; k < Math.Min(64, list.Count); k++)
                    for (int y = list[k].Y0; y < list[k].Y0 + list[k].Length; y++)
                        sig[y] |= 1UL << k;
                int start = 0;
                for (int y = 1; y <= a.H; y++)
                {
                    if (y < a.H && sig[y] == sig[start])
                        continue;
                    if (sig[start] != 0 && y - start >= options.MinBandHeight)
                        Candidate(a, start, y - start);
                    start = y;
                }
            }
            return result;
        }

        /// <summary>
        /// The band of rows <paramref name="y0"/>..<paramref name="y0"/>+<paramref name="length"/>-1 of a frame, cropped
        /// to its opaque columns.
        /// </summary>
        static Content CreateBand(Frame f, int y0, int length)
        {
            int x0 = int.MaxValue, x1 = int.MinValue;
            var pixels = new List<int>();
            for (int y = y0; y < y0 + length; y++)
            {
                if (f.RowLeft[y] < 0)
                    continue;
                x0 = Math.Min(x0, f.RowLeft[y]);
                x1 = Math.Max(x1, f.RowRight[y]);
                for (int x = f.RowLeft[y]; x <= f.RowRight[y]; x++)
                    if (f.Op[y * f.W + x])
                        pixels.Add(y * f.W + x);
            }
            if (pixels.Count == 0)
                return new Content();
            var c = CreateContent(f, pixels, x0, y0, x1, y0 + length - 1);
            c.RowKeys = new ulong[length];
            c.RowLeft = new int[length];
            for (int k = 0; k < length; k++)
            {
                c.RowKeys[k] = f.RowKey[y0 + k];
                c.RowLeft[k] = f.RowLeft[y0 + k] - x0;
            }
            return c;
        }

        /// <summary>
        /// Every place where the rows of band <paramref name="c"/> follow one another in a frame.
        /// </summary>
        static void FindBandPlaces(Content c, List<Frame> frames, Dictionary<ulong, List<(int F, int Y)>> index)
        {
            if (c.RowKeys.Length == 0 || c.RowKeys[0] == 0 || !index.TryGetValue(c.RowKeys[0], out var starts))
                return;
            foreach (var (fi, y) in starts)
            {
                var f = frames[fi];
                if (y + c.H > f.H)
                    continue;
                int px = f.RowLeft[y] - c.RowLeft[0];
                bool same = px >= 0 && px + c.W <= f.W;
                for (int k = 0; same && k < c.H; k++)
                    same = c.RowKeys[k] == 0
                        ? f.RowKey[y + k] == 0
                        : f.RowKey[y + k] == c.RowKeys[k] && f.RowLeft[y + k] - c.RowLeft[k] == px;
                if (same)
                    c.Places.Add((fi, px, y));
            }
        }

        /// <summary>
        /// True when none of the rows of the band placed at row <paramref name="y"/> is taken yet, and the free rows it
        /// leaves above and below are none or at least <paramref name="minRows"/>: no thin slivers between bands.
        /// </summary>
        static bool RowsFree(Content c, Frame f, int y, int minRows)
        {
            for (int k = 0; k < c.H; k++)
                if (f.RowCovered[y + k])
                    return false;
            int above = 0;
            for (int k = y - 1; k >= 0 && !f.RowCovered[k]; k--)
                above++;
            int below = 0;
            for (int k = y + c.H; k < f.H && !f.RowCovered[k]; k++)
                below++;
            return (above == 0 || above >= minRows) && (below == 0 || below >= minRows);
        }

        /// <summary>
        /// Greedy cover with bands: the band that saves the most pixels first; bands of a frame never overlap.
        /// </summary>
        static List<Content> BandCover(List<Frame> frames, List<Content> candidates, FramePartsOptions options, CancellationToken token)
        {
            int Gain(Content c) => c.Places.Count(p => RowsFree(c, frames[p.Frame], p.Y, options.MinBandHeight)) * c.Area - c.Area;
            var queue = new PriorityQueue<Content, int>();
            foreach (var c in candidates)
            {
                int g = Gain(c);
                if (g >= options.MinPartArea)
                    queue.Enqueue(c, -g);
            }
            var chosen = new List<Content>();
            while (queue.TryDequeue(out var c, out _))
            {
                token.ThrowIfCancellationRequested();
                int g = Gain(c);
                if (g < options.MinPartArea)
                    continue;
                if (queue.TryPeek(out _, out int next) && g < -next)
                {
                    queue.Enqueue(c, -g);
                    continue;
                }
                foreach (var (fi, px, py) in c.Places)
                {
                    var f = frames[fi];
                    if (!RowsFree(c, f, py, options.MinBandHeight))
                        continue;
                    for (int k = 0; k < c.H; k++)
                        f.RowCovered[py + k] = true;
                    Place(c, f, px, py);
                }
                chosen.Add(c);
            }
            return chosen;
        }

        /// <summary>
        /// The rows of each frame that no shared band covers: one residual band per run of rows; equal residual bands of
        /// different frames are stored once.
        /// </summary>
        static List<Content> BandResiduals(List<Frame> frames, CancellationToken token)
        {
            var result = new List<Content>();
            var known = new Dictionary<ulong, List<Content>>();
            foreach (var f in frames)
            {
                token.ThrowIfCancellationRequested();
                int y = 0;
                while (y < f.H)
                {
                    if (f.RowCovered[y] || f.RowLeft[y] < 0) { y++; continue; }
                    int start = y;
                    while (y < f.H && !f.RowCovered[y] && f.RowLeft[y] >= 0) y++;
                    var c = CreateBand(f, start, y - start);
                    c.Residual = true;
                    if (!known.TryGetValue(c.Hash, out var same))
                        known[c.Hash] = same = new List<Content>();
                    var existing = same.FirstOrDefault(s => s.SameAs(c));
                    if (existing == null)
                    {
                        same.Add(c);
                        result.Add(c);
                        existing = c;
                    }
                    int px = f.RowLeft[start] - existing.RowLeft[0];
                    for (int k = start; k < y; k++)
                        f.RowCovered[k] = true;
                    Place(existing, f, px, start);
                }
            }
            return result;
        }

        #endregion

        #region result and rebuild

        static (ImageData Sheet, FramePartsMap Map, ImageData Rebuilt) BuildResult(ImageData image, List<Frame> frames, List<Content> parts, FramePartsOptions options, RoiMap? imageRois)
        {
            string sM = nameof(BuildResult);
            int bg = options.BackgroundColor;
            var images = parts.Select(p =>
            {
                var m = MatrixTools.CreateMatrix(p.W, p.H, bg);
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                        if (p.Mask[y * p.W + x])
                            m[y, x] = p.Pix[y * p.W + x];
                return new ImageData().Create(m);
            }).ToList();
            if (parts.Any(p => p.Pix.Where((v, i) => p.Mask[i]).Contains(bg)))
                LogMan.Warning(sC, sM, "some frame pixels have the background color: they are lost in the part sheet");

            ImageData sheet;
            RoiMap sheetRois;
            if (options.Layout == BlobLayout.Packed)
            {
                sheet = BlobTools.PackImages(images, null, bg, new PackOptions { Padding = options.Padding }, out var map)
                    ?? throw new InvalidOperationException("part packing failed");
                sheetRois = map!;
            }
            else
            {
                int pad = options.Padding;
                int w = images.Max(i => i.Width) + 2 * pad, h = images.Sum(i => i.Height + pad) + pad, y = pad;
                var m = MatrixTools.CreateMatrix(w, h, bg);
                var rois = new List<RoiEntry>();
                for (int i = 0; i < images.Count; i++)
                {
                    MatrixTools.Blit(images[i], m, 0, 0, pad, y, images[i].Width, images[i].Height);
                    rois.Add(new RoiEntry { Id = i + 1, Rect = new RoiRect(pad, y, images[i].Width, images[i].Height) });
                    y += images[i].Height + pad;
                }
                sheet = new ImageData().Create(m);
                sheetRois = new RoiMap { Width = w, Height = h, Rois = rois };
            }

            var compositions = frames.Select(f =>
            {
                var stack = new RoiRect(f.X0, f.Y0, f.W, f.H);
                return new FrameComposition
                {
                    Index = f.Index,
                    BlobId = f.BlobId,
                    Stack = stack,
                    Original = imageRois?.Rois.FirstOrDefault(r => r.Rect == stack)?.Source,
                    Area = f.Area,
                    SameAs = f.SameAs?.Index,
                    Placements = f.Placements.Select((p, order) => new PartPlacement(p.Part.Id, p.X, p.Y - f.H, order)).ToList(),
                };
            }).ToList();

            var partsMap = new FramePartsMap
            {
                Width = sheet.Width,
                Height = sheet.Height,
                SourceWidth = image.Width,
                SourceHeight = image.Height,
                BackgroundColor = bg,
                Parts = parts.Select((p, i) => new FramePart { Id = p.Id, Rect = sheetRois.Rois[i].Rect, Area = p.Area, Uses = p.Uses, Residual = p.Residual }).ToList(),
                Frames = compositions,
            };

            // Check: rebuild and count the different pixels of every frame
            var rebuilt = Rebuild(partsMap, sheet) ?? throw new InvalidOperationException("rebuild failed");
            var rm = rebuilt.GetMatrix();
            partsMap = partsMap with
            {
                Frames = compositions.Select(c =>
                {
                    var f = frames[c.Index];
                    int error = 0;
                    for (int y = 0; y < f.H; y++)
                        for (int x = 0; x < f.W; x++)
                        {
                            int i = y * f.W + x, v = rm[f.Y0 + y, f.X0 + x];
                            if (f.Op[i] ? v != f.Pix[i] : v != bg)
                                error++;
                        }
                    return c with { Error = error };
                }).ToList(),
            };
            return (sheet, partsMap, rebuilt);
        }

        /// <summary>
        /// Rebuilds the input image from the part sheet: every frame at its place, the parts drawn in order.
        /// <para/>
        /// Pixels of the part sheet with <see cref="FramePartsMap.BackgroundColor"/> are transparent.
        /// </summary>
        /// <returns>The rebuilt image, or null on error.</returns>
        public static ImageData? Rebuild(FramePartsMap map, ImageData partSheet)
        {
            string sM = nameof(Rebuild);
            try
            {
                ArgumentNullException.ThrowIfNull(map);
                ImageData.AssertValid(partSheet);
                var errors = map.Validate().ToList();
                if (errors.Count > 0)
                    throw new ArgumentException($"invalid frame parts map : {string.Join("; ", errors)}", nameof(map));
                if (partSheet.Width != map.Width || partSheet.Height != map.Height)
                    throw new ArgumentException($"the part sheet is {partSheet.Width}x{partSheet.Height}, the map expects {map.Width}x{map.Height}", nameof(partSheet));
                var sheet = partSheet.GetMatrix();
                var parts = map.Parts.ToDictionary(p => p.Id);
                var m = MatrixTools.CreateMatrix(map.SourceWidth, map.SourceHeight, map.BackgroundColor);
                foreach (var frame in map.Frames)
                {
                    foreach (var placement in frame.Placements.OrderBy(p => p.Order))
                    {
                        var r = parts[placement.Part].Rect;
                        int dx = frame.Stack.X + placement.X, dy = frame.Stack.Y + frame.Stack.Height + placement.Y;
                        for (int y = 0; y < r.Height; y++)
                            for (int x = 0; x < r.Width; x++)
                            {
                                int v = sheet[r.Y + y, r.X + x];
                                int ty = dy + y, tx = dx + x;
                                if (v != map.BackgroundColor && ty >= 0 && tx >= 0 && ty < map.SourceHeight && tx < map.SourceWidth)
                                    m[ty, tx] = v;
                            }
                    }
                }
                return new ImageData().Create(m);
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "frame parts rebuild failed", ex);
                return null;
            }
        }

        #endregion
    }
}
