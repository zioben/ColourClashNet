using ColourClashNet.Log;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace ColourClashProcessing.Blob
{
    /// <summary>
    /// Settings of <see cref="RectanglePacker"/>.
    /// </summary>
    public sealed record PackOptions
    {
        /// <summary>Pixels between the pieces and around the border.</summary>
        public int Padding { get; init; } = 1;

        /// <summary>The sheet width is a multiple of this value (1 = any width; 8 or 16 for machine data later).</summary>
        public int WidthAlign { get; init; } = 1;

        /// <summary>Maximum sheet width (0 = no limit).</summary>
        public int MaxWidth { get; init; } = 0;

        /// <summary>
        /// Returns the validation errors (empty when valid).
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (Padding < 0)
                yield return $"{nameof(Padding)} must not be negative (is {Padding})";
            if (WidthAlign < 1)
                yield return $"{nameof(WidthAlign)} must be at least 1 (is {WidthAlign})";
            if (MaxWidth < 0)
                yield return $"{nameof(MaxWidth)} must not be negative (is {MaxWidth})";
        }
    }

    /// <summary>
    /// Packs rectangles in the smallest sheet: MaxRects with the bottom-left rule, no rotation.
    /// <para/>
    /// Several sheet widths are tried, from the widest piece up to about twice the square root of the total area;
    /// the sheet with the least area wins, the most square one on equal area. The cost is O(n²) per width.
    /// </summary>
    public static class RectanglePacker
    {
        static readonly string sC = nameof(RectanglePacker);

        /// <summary>Sheet widths tried in each of the two searches (coarse and fine).</summary>
        const int WidthTries = 32;

        /// <summary>
        /// Result of a packing: the position of every piece (same order as the input) and the sheet size.
        /// </summary>
        public sealed record PackResult(IReadOnlyList<RoiRect> Rects, int Width, int Height)
        {
            /// <summary>Sheet area in pixels.</summary>
            public long Area => (long)Width * Height;
        }

        readonly record struct Free(int X, int Y, int W, int H);

        /// <summary>
        /// Places the pieces of the given sizes.
        /// </summary>
        /// <param name="sizes">Width and height of every piece (both at least 1).</param>
        /// <param name="options">Padding, width alignment and maximum width.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The positions in input order and the sheet size.</returns>
        /// <exception cref="ArgumentException">Invalid sizes or options, or a piece wider than the maximum width.</exception>
        public static PackResult Pack(IReadOnlyList<(int Width, int Height)> sizes, PackOptions options, CancellationToken token = default)
        {
            string sM = nameof(Pack);
            ArgumentNullException.ThrowIfNull(sizes);
            ArgumentNullException.ThrowIfNull(options);
            var errors = options.Validate().ToList();
            if (errors.Count > 0)
                throw new ArgumentException($"invalid pack options : {string.Join("; ", errors)}", nameof(options));
            if (sizes.Any(s => s.Width < 1 || s.Height < 1))
                throw new ArgumentException("every piece must be at least 1x1", nameof(sizes));
            if (sizes.Count == 0)
                return new PackResult(Array.Empty<RoiRect>(), 0, 0);

            int pad = options.Padding;
            int align = options.WidthAlign;
            // Every piece takes its size plus the padding on the right and below; the sheet adds the padding on the left and top
            long totalArea = sizes.Sum(s => (long)(s.Width + pad) * (s.Height + pad));
            int minWidth = AlignUp(sizes.Max(s => s.Width) + 2 * pad, align);
            int maxWidth = Math.Max(minWidth, AlignUp((int)Math.Ceiling(2.0 * Math.Sqrt(totalArea)) + pad, align));
            if (options.MaxWidth > 0)
            {
                if (minWidth > options.MaxWidth)
                    throw new ArgumentException($"the widest piece needs a sheet of {minWidth} pixels, more than {nameof(options.MaxWidth)} {options.MaxWidth}", nameof(options));
                maxWidth = Math.Min(maxWidth, options.MaxWidth - options.MaxWidth % align);
                maxWidth = Math.Max(maxWidth, minWidth);
            }
            // Order: taller first, then wider (stable on the input index)
            var order = Enumerable.Range(0, sizes.Count)
                .OrderByDescending(i => sizes[i].Height)
                .ThenByDescending(i => sizes[i].Width)
                .ToArray();

            // Coarse search over the whole width range, then a fine search around the best width
            PackResult? best = null;
            int bestWidth = minWidth, tries = 0;
            void Try(int width)
            {
                token.ThrowIfCancellationRequested();
                var result = PackWidth(sizes, order, width, pad, align);
                tries++;
                if (best == null || result.Area < best.Area
                    || (result.Area == best.Area && Math.Abs(result.Width - result.Height) < Math.Abs(best.Width - best.Height)))
                {
                    best = result;
                    bestWidth = width;
                }
            }
            int coarse = align * Math.Max(1, (maxWidth - minWidth) / align / WidthTries + 1);
            for (int width = minWidth; width <= maxWidth; width += coarse)
                Try(width);
            if (coarse > align)
            {
                int from = Math.Max(minWidth, bestWidth - coarse + align), to = Math.Min(maxWidth, bestWidth + coarse - align);
                int fine = align * Math.Max(1, (to - from) / align / WidthTries + 1);
                for (int width = from; width <= to; width += fine)
                    if (width != bestWidth)
                        Try(width);
            }
            LogMan.Debug(sC, sM, $"{sizes.Count} pieces packed in {best!.Width}x{best.Height} ({tries} widths tried from {minWidth} to {maxWidth}, fill {100.0 * sizes.Sum(s => (long)s.Width * s.Height) / best.Area:F1}%)");
            return best;
        }

        static int AlignUp(int value, int align) => (value + align - 1) / align * align;

        /// <summary>
        /// MaxRects on a sheet of the given width and unbounded height.
        /// </summary>
        static PackResult PackWidth(IReadOnlyList<(int Width, int Height)> sizes, int[] order, int width, int pad, int align)
        {
            int innerWidth = width - pad;
            int unbounded = sizes.Sum(s => s.Height + pad) + pad;
            var free = new List<Free> { new(pad, pad, innerWidth, unbounded) };
            var rects = new RoiRect[sizes.Count];
            int usedHeight = 0;

            foreach (int i in order)
            {
                int w = sizes[i].Width + pad;
                int h = sizes[i].Height + pad;
                // Bottom-left rule: the lowest bottom edge, then the leftmost position
                int bestIndex = -1, bestBottom = int.MaxValue, bestX = int.MaxValue;
                for (int f = 0; f < free.Count; f++)
                {
                    var fr = free[f];
                    if (fr.W < w || fr.H < h)
                        continue;
                    int bottom = fr.Y + h;
                    if (bottom < bestBottom || (bottom == bestBottom && fr.X < bestX))
                    {
                        bestIndex = f;
                        bestBottom = bottom;
                        bestX = fr.X;
                    }
                }
                // The bottom free rectangle always fits (the sheet is as wide as the widest piece), so bestIndex >= 0
                var placed = new Free(free[bestIndex].X, free[bestIndex].Y, w, h);
                rects[i] = new RoiRect(placed.X, placed.Y, sizes[i].Width, sizes[i].Height);
                usedHeight = Math.Max(usedHeight, placed.Y + h);
                SplitFree(free, placed);
            }
            // A sheet wider than needed is trimmed to the rightmost piece
            int usedWidth = Math.Min(width, AlignUp(rects.Max(r => r.Right) + pad, align));
            return new PackResult(rects, usedWidth, usedHeight);
        }

        /// <summary>
        /// Splits every free rectangle that the placed one overlaps into up to four maximal rectangles, then drops the
        /// free rectangles contained in others.
        /// </summary>
        static void SplitFree(List<Free> free, Free used)
        {
            var added = new List<Free>();
            for (int f = free.Count - 1; f >= 0; f--)
            {
                var fr = free[f];
                if (used.X >= fr.X + fr.W || used.X + used.W <= fr.X || used.Y >= fr.Y + fr.H || used.Y + used.H <= fr.Y)
                    continue;
                free.RemoveAt(f);
                if (used.X > fr.X)
                    added.Add(new Free(fr.X, fr.Y, used.X - fr.X, fr.H));
                if (used.X + used.W < fr.X + fr.W)
                    added.Add(new Free(used.X + used.W, fr.Y, fr.X + fr.W - used.X - used.W, fr.H));
                if (used.Y > fr.Y)
                    added.Add(new Free(fr.X, fr.Y, fr.W, used.Y - fr.Y));
                if (used.Y + used.H < fr.Y + fr.H)
                    added.Add(new Free(fr.X, used.Y + used.H, fr.W, fr.Y + fr.H - used.Y - used.H));
            }
            free.AddRange(added);
            // Prune the rectangles contained in another one: only pairs with a new rectangle can be new containments
            int firstNew = free.Count - added.Count;
            for (int i = free.Count - 1; i >= 0; i--)
            {
                int jStart = i >= firstNew ? 0 : firstNew;
                for (int j = jStart; j < free.Count; j++)
                {
                    if (i == j)
                        continue;
                    var a = free[i];
                    var b = free[j];
                    if (a.X >= b.X && a.Y >= b.Y && a.X + a.W <= b.X + b.W && a.Y + a.H <= b.Y + b.H
                        && (a != b || i > j))
                    {
                        free.RemoveAt(i);
                        if (i < firstNew)
                            firstNew--;
                        break;
                    }
                }
            }
        }
    }
}
