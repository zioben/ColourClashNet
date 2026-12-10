using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Log;

namespace ColourClashNet.Imaging.Text
{
    /// <summary>
    /// Converts an image into a <see cref="TextScreen"/>: every cell of the glyph size gets the character and the two
    /// palette colors that approximate it best.
    /// <para/>
    /// For a glyph the error is <c>Σ d(pixel, glyph(p) ? fg : bg)</c>: the foreground and background terms are independent,
    /// so per glyph the best foreground is the color with the smallest error on the glyph pixels, and the best background
    /// the one with the smallest error on the other pixels. Per cell the distances pixel x palette are computed once.
    /// The <see cref="TextErrorMetric.Blurred"/> metric compares blurred cells instead, and tries the pairs of the
    /// most frequent colors of the cell.
    /// </summary>
    public static class TextArtConverter
    {
        static readonly string sC = nameof(TextArtConverter);

        // Colors of a cell tried by the blurred metric
        const int BlurredCandidates = 4;

        // Background colors tried by the automatic shared background
        const int SharedBackgroundCandidates = 3;

        /// <summary>
        /// Converts <paramref name="image"/>; the screen covers the image, the last row and column may be partial.
        /// </summary>
        /// <param name="image">Source image</param>
        /// <param name="characterSet">Characters to use</param>
        /// <param name="palette">Colors of the cells</param>
        /// <param name="options">Color mode, metric and character filters</param>
        /// <param name="token">Cancellation token</param>
        /// <exception cref="ArgumentException">No usable character or empty palette.</exception>
        public static TextScreen Convert(ImageData image, CharacterSet characterSet, IReadOnlyList<int> palette, AsciiArtOptions options, CancellationToken token = default)
        {
            string sM = nameof(Convert);
            ArgumentNullException.ThrowIfNull(image);
            ArgumentNullException.ThrowIfNull(characterSet);
            ArgumentNullException.ThrowIfNull(palette);
            ArgumentNullException.ThrowIfNull(options);
            ImageData.AssertValid(image);
            if (palette.Count == 0)
                throw new ArgumentException("the palette is empty", nameof(palette));

            var excluded = new HashSet<int>(options.ExcludedCodes ?? Array.Empty<int>());
            var glyphs = new List<Glyph>();
            foreach (var glyph in characterSet.Glyphs)
            {
                if ((glyph.IsReverse && !options.AllowReverse) || excluded.Contains(glyph.Code))
                    continue;
                // Identical bitmaps give identical results: only the lowest code is tried
                if (!glyphs.Any(g => g.SameBitmap(glyph)))
                    glyphs.Add(glyph);
            }
            if (glyphs.Count == 0)
                throw new ArgumentException($"no usable character in {characterSet.Name}", nameof(options));

            var context = new Context(image, characterSet, glyphs, palette, options);
            LogMan.Debug(sC, sM, $"{characterSet.Name} : {context.Columns}x{context.Rows} cells, {glyphs.Count} glyphs, {palette.Count} colors, {options.ColorMode}, {options.ErrorMetric}");

            TextScreen screen;
            if (context.Multicolor)
            {
                screen = ConvertMulticolor(context, token);
            }
            else if (options.ColorMode == TextColorMode.SharedBackground && options.AutoBackground)
            {
                // The background is shared by the whole screen: the most frequent colors are tried, the best total wins
                screen = null!;
                foreach (var background in context.FrequentColors(SharedBackgroundCandidates))
                {
                    var candidate = context.Run(background, token);
                    LogMan.Trace(sC, sM, $"shared background {background} : error {candidate.Error:f0}");
                    if (screen == null || candidate.Error < screen.Error)
                        screen = candidate;
                }
            }
            else
            {
                screen = context.Run(options.ColorMode == TextColorMode.SharedBackground ? context.FixedBackground : -1, token);
            }
            LogMan.Debug(sC, sM, $"{characterSet.Name} : error {screen.Error:f0}{(screen.SharedBackground >= 0 ? $", background {screen.SharedBackground}" : "")}");
            return screen;
        }

        /// <summary>
        /// Commodore multicolor characters: the background is chosen first (normal characters only), then the two shared
        /// multicolor colors are tried in pairs among the most frequent colors; the best total wins.
        /// </summary>
        static TextScreen ConvertMulticolor(Context context, CancellationToken token)
        {
            string sM = nameof(ConvertMulticolor);
            var options = context.Options;
            int background = context.FixedBackground;
            TextScreen? best = null;
            if (options.AutoBackground)
            {
                foreach (var candidate in context.FrequentColors(SharedBackgroundCandidates))
                {
                    var screen = context.Run(candidate, token);
                    if (best == null || screen.Error < best.Error)
                    {
                        best = screen;
                        background = candidate;
                    }
                }
            }
            var colors = context.FrequentColors(MulticolorCandidates + 1).Where(c => c != background).Take(MulticolorCandidates).ToList();
            for (int i = 0; i < colors.Count; i++)
                for (int j = i + 1; j < colors.Count; j++)
                {
                    var screen = context.Run(background, token, colors[i], colors[j]);
                    LogMan.Trace(sC, sM, $"multicolor {colors[i]} {colors[j]} : error {screen.Error:f0}");
                    if (best == null || screen.Error < best.Error)
                        best = screen;
                }
            return best ?? context.Run(background, token);
        }

        // Colors tried as the two shared multicolor colors (in pairs)
        const int MulticolorCandidates = 4;

        /// <summary>
        /// Index of the palette color nearest to <paramref name="rgb"/>.
        /// </summary>
        public static int NearestIndex(IReadOnlyList<int> palette, int rgb, ColorDistanceEvaluationMode mode)
        {
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                double distance = rgb.Distance(palette[i], mode);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Data shared by the cells of one conversion.
        /// </summary>
        sealed class Context
        {
            readonly int[,] matrix;
            readonly int width, height, gw, gh, cellPixels;
            readonly CharacterSet characterSet;
            readonly List<Glyph> glyphs;
            readonly IReadOnlyList<int> palette;
            readonly AsciiArtOptions options;
            readonly bool[] foregroundAllowed;
            readonly int fixedForeground;
            // Blurred metric: blurred image (RGB per pixel) and blurred glyphs (coverage 0-1 per pixel)
            readonly double[]? blurredImage;
            readonly double[][]? blurredGlyphs;

            // Multicolor characters: the pixel indexes of every pair value (00 background, 01 and 10 shared colors, 11 cell color)
            readonly int[][][]? multicolorClasses;

            public int Columns { get; }
            public int Rows { get; }
            public int FixedBackground { get; }
            public bool Multicolor => multicolorClasses != null;
            public AsciiArtOptions Options => options;

            public Context(ImageData image, CharacterSet characterSet, List<Glyph> glyphs, IReadOnlyList<int> palette, AsciiArtOptions options)
            {
                matrix = image.GetMatrix();
                width = image.Width;
                height = image.Height;
                this.characterSet = characterSet;
                this.glyphs = glyphs;
                this.palette = palette;
                this.options = options;
                gw = characterSet.GlyphWidth;
                gh = characterSet.GlyphHeight;
                cellPixels = gw * gh;
                Columns = (width + gw - 1) / gw;
                Rows = (height + gh - 1) / gh;
                int count = options.ForegroundColorCount > 0 ? Math.Min(options.ForegroundColorCount, palette.Count) : palette.Count;
                if (options.MulticolorCharacters && gw % 2 == 0)
                {
                    // Bit 3 of the color RAM selects multicolor: every cell color is 0-7
                    count = Math.Min(count, 8);
                    multicolorClasses = glyphs.Select(g =>
                    {
                        var classes = Enumerable.Range(0, 4).Select(_ => new List<int>()).ToArray();
                        for (int y = 0; y < gh; y++)
                            for (int x = 0; x < gw; x += 2)
                            {
                                int value = (g[x, y] ? 2 : 0) | (g[x + 1, y] ? 1 : 0);
                                classes[value].Add(y * gw + x);
                                classes[value].Add(y * gw + x + 1);
                            }
                        return classes.Select(c => c.ToArray()).ToArray();
                    }).ToArray();
                }
                foregroundAllowed = Enumerable.Range(0, palette.Count).Select(i => i < count).ToArray();
                fixedForeground = NearestIndex(palette, options.ForegroundColor, options.DistanceMode);
                FixedBackground = NearestIndex(palette, options.BackgroundColor, options.DistanceMode);
                if (options.ErrorMetric == TextErrorMetric.Blurred && !Multicolor)
                {
                    blurredImage = BlurImage();
                    blurredGlyphs = glyphs.Select(BlurGlyph).ToArray();
                }
            }

            /// <summary>
            /// The <paramref name="count"/> palette colors nearest to most pixels.
            /// </summary>
            public IEnumerable<int> FrequentColors(int count)
            {
                var histogram = new int[palette.Count];
                var cache = new Dictionary<int, int>();
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int rgb = matrix[y, x];
                        if (!rgb.IsColor())
                            continue;
                        if (!cache.TryGetValue(rgb, out int index))
                            cache[rgb] = index = NearestIndex(palette, rgb, options.DistanceMode);
                        histogram[index]++;
                    }
                return Enumerable.Range(0, palette.Count).OrderByDescending(i => histogram[i]).Take(count).ToList();
            }

            /// <summary>
            /// Converts every cell; <paramref name="sharedBackground"/> >= 0 forces the background of every cell;
            /// with <paramref name="multicolor1"/> and <paramref name="multicolor2"/> >= 0 the cells can also be multicolor characters.
            /// </summary>
            public TextScreen Run(int sharedBackground, CancellationToken token, int multicolor1 = -1, int multicolor2 = -1)
            {
                var screen = new TextScreen(characterSet, palette, Columns, Rows)
                {
                    SharedBackground = sharedBackground,
                    MulticolorColor1 = multicolor1,
                    MulticolorColor2 = multicolor2,
                };
                var errors = new double[Rows];
                double strength = Math.Clamp(options.ErrorDiffusion, 0, 1);
                if (strength > 0)
                {
                    // Error diffusion between cells: the cells depend on each other, they run in order
                    var carried = new double[Rows + 1, Columns + 2, 3];
                    for (int row = 0; row < Rows; row++)
                    {
                        token.ThrowIfCancellationRequested();
                        for (int column = 0; column < Columns; column++)
                        {
                            var offset = new[] { carried[row, column + 1, 0], carried[row, column + 1, 1], carried[row, column + 1, 2] };
                            var cell = ConvertCell(row, column, sharedBackground, multicolor1, multicolor2, offset, out var residual);
                            Store(screen, row, column, cell);
                            errors[row] += cell.Error;
                            // Floyd-Steinberg weights on the mean error of the cell
                            for (int k = 0; k < 3; k++)
                            {
                                double e = residual[k] * strength;
                                carried[row, column + 2, k] += e * 7 / 16;
                                carried[row + 1, column, k] += e * 3 / 16;
                                carried[row + 1, column + 1, k] += e * 5 / 16;
                                carried[row + 1, column + 2, k] += e * 1 / 16;
                            }
                        }
                    }
                }
                else
                {
                    Parallel.For(0, Rows, new ParallelOptions { CancellationToken = token }, row =>
                    {
                        for (int column = 0; column < Columns; column++)
                        {
                            var cell = ConvertCell(row, column, sharedBackground, multicolor1, multicolor2, null, out _);
                            Store(screen, row, column, cell);
                            errors[row] += cell.Error;
                        }
                    });
                }
                screen.Error = errors.Sum();
                return screen;
            }

            static void Store(TextScreen screen, int row, int column, (int Code, int Foreground, int Background, double Error, bool Multicolor) cell)
            {
                screen.Codes[row, column] = cell.Code;
                screen.Foreground[row, column] = cell.Foreground;
                screen.Background[row, column] = cell.Background;
                screen.Multicolor[row, column] = cell.Multicolor;
            }

            /// <summary>
            /// Colors of the cell pixels (invalid outside the image), shifted by <paramref name="offset"/> when given.
            /// </summary>
            int[] CellColors(int row, int column, double[]? offset)
            {
                var colors = new int[cellPixels];
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                    {
                        int px = column * gw + x, py = row * gh + y;
                        int rgb = px < width && py < height ? matrix[py, px] : -1;
                        if (offset != null && rgb.IsColor())
                            rgb = ColorIntExt.FromRGB(
                                Math.Clamp(rgb.ToR() + (int)Math.Round(offset[0]), 0, 255),
                                Math.Clamp(rgb.ToG() + (int)Math.Round(offset[1]), 0, 255),
                                Math.Clamp(rgb.ToB() + (int)Math.Round(offset[2]), 0, 255));
                        colors[y * gw + x] = rgb.IsColor() ? rgb : -1;
                    }
                return colors;
            }

            /// <summary>
            /// Distance between a pixel and a palette color with the metric of the options.
            /// </summary>
            double Distance(int rgb, int paletteColor)
            {
                if (options.ErrorMetric == TextErrorMetric.Luminance)
                {
                    double d = Luma(rgb) - Luma(paletteColor);
                    return d * d;
                }
                return rgb.Distance(paletteColor, options.DistanceMode);
            }

            static double Luma(int rgb) => 0.299 * rgb.ToR() + 0.587 * rgb.ToG() + 0.114 * rgb.ToB();

            /// <summary>
            /// Chooses the glyph and the colors of a cell.
            /// </summary>
            /// <param name="residual">Mean RGB error of the chosen cell (target minus rendered), for the error diffusion</param>
            (int Code, int Foreground, int Background, double Error, bool Multicolor) ConvertCell(int row, int column, int sharedBackground,
                int multicolor1, int multicolor2, double[]? offset, out double[] residual)
            {
                var colors = CellColors(row, column, offset);
                (int Glyph, int Foreground, int Background, double Error) best;
                bool multicolor = false;
                if (options.ErrorMetric == TextErrorMetric.Blurred && !Multicolor)
                {
                    best = BestBlurred(row, column, colors, sharedBackground, offset);
                }
                else
                {
                    var (distances, totals) = Distances(colors);
                    best = BestPixel(distances, totals, sharedBackground);
                    if (Multicolor && multicolor1 >= 0 && multicolor2 >= 0 && sharedBackground >= 0)
                    {
                        var candidate = BestMulticolor(distances, sharedBackground, multicolor1, multicolor2);
                        if (candidate.Error < best.Error - 1e-9)
                        {
                            best = candidate;
                            multicolor = true;
                        }
                    }
                }
                residual = Residual(colors, best, multicolor, multicolor1, multicolor2);
                return (glyphs[best.Glyph].Code, best.Foreground, best.Background, best.Error, multicolor);
            }

            /// <summary>
            /// Distances pixel x palette color of a cell (<c>distances[p * C + c]</c>) and their totals per color.
            /// </summary>
            (double[] Distances, double[] Totals) Distances(int[] colors)
            {
                int paletteCount = palette.Count;
                var distances = new double[cellPixels * paletteCount];
                var totals = new double[paletteCount];
                for (int p = 0; p < cellPixels; p++)
                {
                    if (colors[p] < 0)
                        continue;
                    for (int c = 0; c < paletteCount; c++)
                    {
                        double d = Distance(colors[p], palette[c]);
                        distances[p * paletteCount + c] = d;
                        totals[c] += d;
                    }
                }
                return (distances, totals);
            }

            /// <summary>
            /// Multicolor characters: pair 00 background, 01 and 10 the shared colors, 11 the best cell color (0-7).
            /// </summary>
            (int Glyph, int Foreground, int Background, double Error) BestMulticolor(double[] distances, int background, int multicolor1, int multicolor2)
            {
                int paletteCount = palette.Count;
                var shared = new[] { background, multicolor1, multicolor2 };
                (int Glyph, int Foreground, int Background, double Error) best = (0, 0, background, double.MaxValue);
                for (int g = 0; g < glyphs.Count; g++)
                {
                    var classes = multicolorClasses![g];
                    double error = 0;
                    for (int k = 0; k < 3; k++)
                        foreach (int p in classes[k])
                            error += distances[p * paletteCount + shared[k]];
                    if (error >= best.Error)
                        continue;
                    int fg = 0;
                    double bestOn = double.MaxValue;
                    for (int c = 0; c < paletteCount; c++)
                    {
                        if (!foregroundAllowed[c])
                            continue;
                        double on = 0;
                        foreach (int p in classes[3])
                            on += distances[p * paletteCount + c];
                        if (on < bestOn)
                        {
                            bestOn = on;
                            fg = c;
                        }
                    }
                    error += bestOn;
                    if (error < best.Error - 1e-9)
                        best = (g, fg, background, error);
                }
                return best;
            }

            /// <summary>
            /// Pixel and luminance metrics: exact search over glyphs and colors.
            /// </summary>
            (int Glyph, int Foreground, int Background, double Error) BestPixel(double[] distances, double[] totals, int sharedBackground)
            {
                int paletteCount = palette.Count;

                bool fixedColors = options.ColorMode == TextColorMode.FixedColors;
                int forcedBackground = fixedColors ? FixedBackground : sharedBackground;
                var onSum = new double[paletteCount];
                (int Glyph, int Foreground, int Background, double Error) best = (0, 0, 0, double.MaxValue);
                for (int g = 0; g < glyphs.Count; g++)
                {
                    Array.Clear(onSum);
                    foreach (int p in glyphs[g].ForegroundPixels)
                    {
                        int baseIndex = p * paletteCount;
                        for (int c = 0; c < paletteCount; c++)
                            onSum[c] += distances[baseIndex + c];
                    }
                    int fg = fixedForeground;
                    if (!fixedColors)
                    {
                        double bestOn = double.MaxValue;
                        for (int c = 0; c < paletteCount; c++)
                            if (foregroundAllowed[c] && onSum[c] < bestOn)
                            {
                                bestOn = onSum[c];
                                fg = c;
                            }
                    }
                    int bg = forcedBackground;
                    if (bg < 0)
                    {
                        double bestOff = double.MaxValue;
                        for (int c = 0; c < paletteCount; c++)
                            if (totals[c] - onSum[c] < bestOff)
                            {
                                bestOff = totals[c] - onSum[c];
                                bg = c;
                            }
                    }
                    double error = onSum[fg] + totals[bg] - onSum[bg];
                    if (error < best.Error - 1e-9)
                        best = (g, fg, bg, error);
                }
                return best;
            }

            /// <summary>
            /// Blurred metric: blurred cell against blurred glyph, over the pairs of the most frequent colors of the cell.
            /// </summary>
            (int Glyph, int Foreground, int Background, double Error) BestBlurred(int row, int column, int[] colors, int sharedBackground, double[]? offset)
            {
                // Candidate colors: the palette colors nearest to most pixels of the cell
                var counts = new Dictionary<int, int>();
                foreach (int rgb in colors)
                {
                    if (rgb < 0)
                        continue;
                    int index = NearestIndex(palette, rgb, options.DistanceMode);
                    counts[index] = counts.GetValueOrDefault(index) + 1;
                }
                var candidates = counts.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).Take(BlurredCandidates).ToList();
                if (candidates.Count == 0)
                    candidates.Add(0);
                bool fixedColors = options.ColorMode == TextColorMode.FixedColors;
                var foregrounds = fixedColors ? new List<int> { fixedForeground } : candidates.Where(c => foregroundAllowed[c]).ToList();
                if (foregrounds.Count == 0)
                    foregrounds = Enumerable.Range(0, palette.Count).Where(c => foregroundAllowed[c]).ToList();
                int forcedBackground = fixedColors ? FixedBackground : sharedBackground;
                var backgrounds = forcedBackground >= 0 ? new List<int> { forcedBackground } : candidates;

                // Blurred target of the cell
                var target = new double[cellPixels * 3];
                var valid = new bool[cellPixels];
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                    {
                        int px = column * gw + x, py = row * gh + y, p = y * gw + x;
                        if (px >= width || py >= height || colors[p] < 0)
                            continue;
                        valid[p] = true;
                        int i = (py * width + px) * 3;
                        for (int k = 0; k < 3; k++)
                            target[p * 3 + k] = blurredImage![i + k] + (offset?[k] ?? 0);
                    }

                (int Glyph, int Foreground, int Background, double Error) best = (0, 0, 0, double.MaxValue);
                for (int g = 0; g < glyphs.Count; g++)
                {
                    var coverage = blurredGlyphs![g];
                    foreach (int fg in foregrounds)
                    {
                        int f = palette[fg];
                        double fr = f.ToR(), fgr = f.ToG(), fb = f.ToB();
                        foreach (int bg in backgrounds)
                        {
                            int b = palette[bg];
                            double br = b.ToR(), bgr = b.ToG(), bb = b.ToB();
                            double error = 0;
                            for (int p = 0; p < cellPixels && error < best.Error; p++)
                            {
                                if (!valid[p])
                                    continue;
                                double w = coverage[p];
                                double dr = target[p * 3] - (br + w * (fr - br));
                                double dg = target[p * 3 + 1] - (bgr + w * (fgr - bgr));
                                double db = target[p * 3 + 2] - (bb + w * (fb - bb));
                                error += dr * dr + dg * dg + db * db;
                            }
                            if (error < best.Error - 1e-9)
                                best = (g, fg, bg, error);
                        }
                    }
                }
                return best;
            }

            /// <summary>
            /// Mean RGB difference between the cell and its rendering with the chosen glyph and colors.
            /// </summary>
            double[] Residual(int[] colors, (int Glyph, int Foreground, int Background, double Error) cell, bool multicolor, int multicolor1, int multicolor2)
            {
                var sum = new double[3];
                int count = 0;
                var glyph = glyphs[cell.Glyph];
                for (int p = 0; p < cellPixels; p++)
                {
                    if (colors[p] < 0)
                        continue;
                    int index;
                    if (multicolor)
                    {
                        int x = p % gw & ~1, y = p / gw;
                        int value = (glyph[x, y] ? 2 : 0) | (glyph[x + 1, y] ? 1 : 0);
                        index = value switch { 0 => cell.Background, 1 => multicolor1, 2 => multicolor2, _ => cell.Foreground };
                    }
                    else
                    {
                        index = glyph[p % gw, p / gw] ? cell.Foreground : cell.Background;
                    }
                    int rendered = palette[index];
                    sum[0] += colors[p].ToR() - rendered.ToR();
                    sum[1] += colors[p].ToG() - rendered.ToG();
                    sum[2] += colors[p].ToB() - rendered.ToB();
                    count++;
                }
                if (count > 0)
                    for (int k = 0; k < 3; k++)
                        sum[k] /= count;
                return sum;
            }

            /// <summary>
            /// 3x3 box blur of the image, RGB per pixel (invalid pixels are skipped).
            /// </summary>
            double[] BlurImage()
            {
                var result = new double[width * height * 3];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        double r = 0, g = 0, b = 0;
                        int n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int sx = x + dx, sy = y + dy;
                                if (sx < 0 || sy < 0 || sx >= width || sy >= height)
                                    continue;
                                int rgb = matrix[sy, sx];
                                if (!rgb.IsColor())
                                    continue;
                                r += rgb.ToR();
                                g += rgb.ToG();
                                b += rgb.ToB();
                                n++;
                            }
                        int i = (y * width + x) * 3;
                        if (n > 0)
                        {
                            result[i] = r / n;
                            result[i + 1] = g / n;
                            result[i + 2] = b / n;
                        }
                    }
                return result;
            }

            /// <summary>
            /// 3x3 box blur of a glyph inside its cell: foreground coverage (0-1) of every pixel.
            /// </summary>
            double[] BlurGlyph(Glyph glyph)
            {
                var coverage = new double[cellPixels];
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                    {
                        int on = 0, n = 0;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int sx = x + dx, sy = y + dy;
                                if (sx < 0 || sy < 0 || sx >= gw || sy >= gh)
                                    continue;
                                n++;
                                if (glyph[sx, sy])
                                    on++;
                            }
                        coverage[y * gw + x] = (double)on / n;
                    }
                return coverage;
            }
        }
    }
}
