using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Encoders: build the machine data models from an image, checking the limits of the platform.
    /// <para/>
    /// An image that breaks a limit (e.g. 5 colors in a C64 hires cell) is still encoded: the extra colors are replaced
    /// by the nearest allowed one and the problem is listed in <see cref="MachineDataModel.Warnings"/>.
    /// Images too large or of the wrong size throw <see cref="ArgumentException"/> with the size expected.
    /// </summary>
    public static class MachineEncoders
    {
        /// <summary>Color of a pixel, black for the non-color pixels (masks, invalid).</summary>
        static int PixelColor(int[,] matrix, int x, int y)
        {
            int rgb = matrix[y, x];
            return rgb.IsColor() ? rgb : 0;
        }

        /// <summary>Index of the color of <paramref name="palette"/> nearest to <paramref name="rgb"/> (RGB distance).</summary>
        static int Nearest(IReadOnlyList<int> palette, int rgb, IEnumerable<int>? allowed = null)
        {
            int best = -1;
            double bestDistance = double.MaxValue;
            foreach (int i in allowed ?? Enumerable.Range(0, palette.Count))
            {
                double distance = rgb.Distance(palette[i], ColorDistanceEvaluationMode.RGB);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// Colors of the image in order of first appearance (row by row).
        /// </summary>
        static List<int> ColorsInOrder(int[,] matrix, int x0, int y0, int width, int height)
        {
            var seen = new HashSet<int>();
            var colors = new List<int>();
            for (int y = y0; y < y0 + height; y++)
                for (int x = x0; x < x0 + width; x++)
                {
                    int rgb = PixelColor(matrix, x, y);
                    if (seen.Add(rgb))
                        colors.Add(rgb);
                }
            return colors;
        }

        #region Generic

        /// <summary>
        /// Palette indexes of the image (at most 256 colors), palette in order of first appearance.
        /// </summary>
        /// <exception cref="ArgumentException">More than 256 colors: reduce the colors first.</exception>
        public static IndexedImage ToIndexedImage(this ImageData image)
        {
            ImageData.AssertValid(image);
            var matrix = image.GetMatrix();
            var colors = ColorsInOrder(matrix, 0, 0, image.Width, image.Height);
            if (colors.Count > 256)
                throw new ArgumentException($"the image has {colors.Count} colors: at most 256 can be exported as indexes, reduce the colors first");
            var index = colors.Select((c, i) => (c, i)).ToDictionary(p => p.c, p => (byte)p.i);
            var indexes = new byte[image.Width * image.Height];
            for (int y = 0; y < image.Height; y++)
                for (int x = 0; x < image.Width; x++)
                    indexes[y * image.Width + x] = index[PixelColor(matrix, x, y)];
            return new IndexedImage(image.Width, image.Height, colors, indexes);
        }

        #endregion

        #region Amiga

        /// <summary>
        /// Amiga planar image.
        /// <list type="bullet">
        /// <item><see cref="AmigaScreenMode.Normal"/>: up to 256 colors, depth from the number of colors;
        /// with <paramref name="linesPerPalette"/> > 0 every group of lines has its own palette (copper).</item>
        /// <item><see cref="AmigaScreenMode.ExtraHalfBright"/>: 32 base colors found in the image, the other colors must be their half-bright copies.</item>
        /// <item><see cref="AmigaScreenMode.Ham6"/> / <see cref="AmigaScreenMode.Ham8"/>: needs the base palette of the transformation
        /// (16 / 64 colors); every pixel becomes a base color or a modify code of the previous pixel.</item>
        /// </list>
        /// </summary>
        /// <exception cref="ArgumentException">Too many colors, or HAM without base palette.</exception>
        public static AmigaPlanarImage ToAmigaPlanar(this ImageData image, AmigaScreenMode mode = AmigaScreenMode.Normal,
            IReadOnlyList<int>? basePalette = null, int linesPerPalette = 0)
        {
            ImageData.AssertValid(image);
            var matrix = image.GetMatrix();
            int width = image.Width, height = image.Height;
            return mode switch
            {
                AmigaScreenMode.Ham6 or AmigaScreenMode.Ham8 => EncodeHam(matrix, width, height, mode == AmigaScreenMode.Ham8,
                    basePalette ?? throw new ArgumentException("HAM needs the base palette computed by the Amiga transformation")),
                AmigaScreenMode.ExtraHalfBright => EncodeEhb(matrix, width, height),
                _ when linesPerPalette > 0 => EncodeLinePalettes(matrix, width, height, linesPerPalette),
                _ => EncodeIndexed(matrix, width, height),
            };
        }

        static int DepthFor(int colors)
        {
            int depth = 1;
            while ((1 << depth) < colors)
                depth++;
            return depth;
        }

        static AmigaPlanarImage EncodeIndexed(int[,] matrix, int width, int height)
        {
            var colors = ColorsInOrder(matrix, 0, 0, width, height);
            if (colors.Count > 256)
                throw new ArgumentException($"the image has {colors.Count} colors: an Amiga planar image has at most 256, reduce the colors first");
            var index = colors.Select((c, i) => (c, i)).ToDictionary(p => p.c, p => (byte)p.i);
            var pixels = new byte[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = index[PixelColor(matrix, x, y)];
            return new AmigaPlanarImage(width, height, DepthFor(colors.Count), AmigaScreenMode.Normal, colors, pixels);
        }

        static AmigaPlanarImage EncodeLinePalettes(int[,] matrix, int width, int height, int linesPerPalette)
        {
            var palettes = new List<IReadOnlyList<int>>();
            var pixels = new byte[width * height];
            int maxColors = 1;
            for (int y0 = 0; y0 < height; y0 += linesPerPalette)
            {
                int lines = Math.Min(linesPerPalette, height - y0);
                var colors = ColorsInOrder(matrix, 0, y0, width, lines);
                if (colors.Count > 256)
                    throw new ArgumentException($"lines {y0}-{y0 + lines - 1} have {colors.Count} colors: at most 256 per palette");
                maxColors = Math.Max(maxColors, colors.Count);
                var index = colors.Select((c, i) => (c, i)).ToDictionary(p => p.c, p => (byte)p.i);
                for (int y = y0; y < y0 + lines; y++)
                    for (int x = 0; x < width; x++)
                        pixels[y * width + x] = index[PixelColor(matrix, x, y)];
                palettes.Add(colors);
            }
            return new AmigaPlanarImage(width, height, DepthFor(maxColors), AmigaScreenMode.Normal, palettes[0], pixels, palettes, linesPerPalette);
        }

        static AmigaPlanarImage EncodeEhb(int[,] matrix, int width, int height)
        {
            var colors = ColorsInOrder(matrix, 0, 0, width, height);
            // Base colors: from the brightest, a color is a base unless it is the half-bright copy of a base already chosen.
            // A chain c, c/2, c/4 ... then takes the fewest bases (c, c/4 ...), and every color is a base or the half of one.
            var baseColors = new List<int>();
            var halves = new HashSet<int>();
            foreach (var color in colors.OrderByDescending(c => c.ToR() + c.ToG() + c.ToB()).ThenBy(c => c))
            {
                if (halves.Contains(color))
                    continue;
                baseColors.Add(color);
                halves.Add(AmigaPlanarImage.HalfBright(color));
            }
            var warnings = new List<string>();
            if (baseColors.Count > 32)
            {
                warnings.Add($"{baseColors.Count} base colors: only 32 fit in EHB, the others are replaced by the nearest");
                baseColors = baseColors.Take(32).ToList();
            }
            var palette = baseColors.Concat(Enumerable.Repeat(0, 32 - baseColors.Count)).ToList();
            var full = palette.Concat(palette.Select(AmigaPlanarImage.HalfBright)).ToList();
            var lookup = new Dictionary<int, byte>();
            for (int i = full.Count - 1; i >= 0; i--)
                lookup[full[i]] = (byte)i;
            var pixels = new byte[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int rgb = PixelColor(matrix, x, y);
                    if (!lookup.TryGetValue(rgb, out byte value))
                        lookup[rgb] = value = (byte)Nearest(full, rgb);
                    pixels[y * width + x] = value;
                }
            var model = new AmigaPlanarImage(width, height, 6, AmigaScreenMode.ExtraHalfBright, palette, pixels);
            warnings.ForEach(model.AddWarning);
            return model;
        }

        static AmigaPlanarImage EncodeHam(int[,] matrix, int width, int height, bool ham8, IReadOnlyList<int> basePalette)
        {
            int baseCount = ham8 ? 64 : 16;
            if (basePalette.Count > baseCount)
                throw new ArgumentException($"{(ham8 ? "HAM8" : "HAM6")} has {baseCount} base colors, the palette has {basePalette.Count}");
            var palette = basePalette.Concat(Enumerable.Repeat(0, baseCount - basePalette.Count)).ToList();
            var baseIndex = new Dictionary<int, int>();
            for (int i = palette.Count - 1; i >= 0; i--)
                baseIndex[palette[i]] = i;
            int shift = ham8 ? 2 : 4;
            var pixels = new byte[width * height];
            int unreachable = 0;
            for (int y = 0; y < height; y++)
            {
                int previous = palette[0];
                for (int x = 0; x < width; x++)
                {
                    int target = PixelColor(matrix, x, y);
                    int r = target.ToR() >> shift, g = target.ToG() >> shift, b = target.ToB() >> shift;
                    int pr = previous.ToR() >> shift, pg = previous.ToG() >> shift, pb = previous.ToB() >> shift;
                    int control, data;
                    if (baseIndex.TryGetValue(target, out int index))
                    {
                        control = 0;
                        data = index;
                    }
                    else if (g == pg && b == pb)
                    {
                        control = 2;
                        data = r;
                    }
                    else if (r == pr && b == pb)
                    {
                        control = 3;
                        data = g;
                    }
                    else if (r == pr && g == pg)
                    {
                        control = 1;
                        data = b;
                    }
                    else
                    {
                        // Two channels changed: not a HAM pixel, the nearest base color is used
                        control = 0;
                        data = Nearest(palette, target);
                        unreachable++;
                    }
                    pixels[y * width + x] = (byte)(ham8 ? (data << 2) | control : (control << 4) | data);
                    int channel = AmigaPlanarImage.HamChannel(data, ham8);
                    previous = control switch
                    {
                        0 => palette[data],
                        1 => ColorIntExt.FromRGB(previous.ToR(), previous.ToG(), channel),
                        2 => ColorIntExt.FromRGB(channel, previous.ToG(), previous.ToB()),
                        _ => ColorIntExt.FromRGB(previous.ToR(), channel, previous.ToB()),
                    };
                }
            }
            var model = new AmigaPlanarImage(width, height, ham8 ? 8 : 6, ham8 ? AmigaScreenMode.Ham8 : AmigaScreenMode.Ham6, palette, pixels);
            if (unreachable > 0)
                model.AddWarning($"{unreachable} pixels are neither a base color nor one channel away from the previous pixel: nearest base color used");
            return model;
        }

        #endregion

        #region C64

        /// <summary>
        /// C64 bitmap with the C64 palette. Multicolor reads the left pixel of every pair (the image keeps the source width).
        /// </summary>
        /// <param name="image">Image of 8 x columns by 8 x rows pixels (320x200 for the full screen)</param>
        /// <param name="mode">Hires or multicolor</param>
        /// <param name="background">Multicolor background (0-15), or -1 to choose the color that fits every cell</param>
        /// <param name="palette">The 16 C64 colors of the image (a reference palette); default: the default reference palette</param>
        /// <exception cref="ArgumentException">Size not a multiple of 8.</exception>
        public static C64Bitmap ToC64Bitmap(this ImageData image, C64BitmapMode mode, int background = -1, IReadOnlyList<int>? palette = null)
        {
            ImageData.AssertValid(image);
            if (image.Width % 8 != 0 || image.Height % 8 != 0)
                throw new ArgumentException($"a C64 bitmap needs a size multiple of 8 (320x200 for the full screen), the image is {image.Width}x{image.Height}");
            palette ??= ColorTransformCbm64.HardwarePalette;
            var matrix = image.GetMatrix();
            int columns = image.Width / 8, rows = image.Height / 8;
            var model = new C64Bitmap(mode, columns, rows, palette);
            var cache = new Dictionary<int, int>();
            int IndexOf(int x, int y)
            {
                int rgb = PixelColor(matrix, x, y);
                if (!cache.TryGetValue(rgb, out int index))
                    cache[rgb] = index = Nearest(palette, rgb);
                return index;
            }
            int step = mode == C64BitmapMode.Multicolor ? 2 : 1;
            // Color index of every (wide) pixel of every cell
            var cells = new int[columns * rows][];
            for (int cell = 0; cell < cells.Length; cell++)
            {
                int x0 = (cell % columns) * 8, y0 = (cell / columns) * 8;
                cells[cell] = new int[64 / step];
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8 / step; x++)
                        cells[cell][y * (8 / step) + x] = IndexOf(x0 + x * step, y0 + y);
            }

            if (mode == C64BitmapMode.Multicolor)
                model.Background = (byte)(background >= 0 ? background & 15 : ChooseBackground(cells));
            int replaced = 0;
            for (int cell = 0; cell < cells.Length; cell++)
            {
                var counts = cells[cell].GroupBy(i => i).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).ToList();
                if (mode == C64BitmapMode.Hires)
                {
                    int c0 = counts[0], c1 = counts.Count > 1 ? counts[1] : counts[0];
                    model.Screen[cell] = (byte)((c1 << 4) | c0);
                    for (int y = 0; y < 8; y++)
                    {
                        int bits = 0;
                        for (int x = 0; x < 8; x++)
                        {
                            int index = cells[cell][y * 8 + x];
                            if (index != c0 && index != c1)
                            {
                                index = palette[index].Distance(palette[c1], ColorDistanceEvaluationMode.RGB) < palette[index].Distance(palette[c0], ColorDistanceEvaluationMode.RGB) ? c1 : c0;
                                replaced++;
                            }
                            if (index == c1 && c1 != c0)
                                bits |= 0x80 >> x;
                        }
                        model.Bitmap[cell * 8 + y] = (byte)bits;
                    }
                }
                else
                {
                    var others = counts.Where(c => c != model.Background).Take(3).ToList();
                    while (others.Count < 3)
                        others.Add(others.Count > 0 ? others[0] : model.Background);
                    model.Screen[cell] = (byte)((others[0] << 4) | others[1]);
                    model.Color[cell] = (byte)others[2];
                    var choices = new[] { model.Background, others[0], others[1], others[2] };
                    for (int y = 0; y < 8; y++)
                    {
                        int bits = 0;
                        for (int x = 0; x < 4; x++)
                        {
                            int index = cells[cell][y * 4 + x];
                            int pair = Array.IndexOf(choices, index);
                            if (pair < 0)
                            {
                                pair = Nearest(choices.Select(c => palette[c]).ToList(), palette[index]);
                                replaced++;
                            }
                            bits |= pair << (6 - x * 2);
                        }
                        model.Bitmap[cell * 8 + y] = (byte)bits;
                    }
                }
            }
            if (replaced > 0)
                model.AddWarning($"{replaced} pixels exceed the colors of their cell ({(mode == C64BitmapMode.Hires ? "2" : "background + 3")}): nearest cell color used");
            return model;
        }

        /// <summary>
        /// Multicolor background: the most frequent color that leaves at most 3 other colors in every cell
        /// (or, when none does, the one with the fewest cells over the limit).
        /// </summary>
        static int ChooseBackground(int[][] cells)
        {
            var frequency = new int[16];
            foreach (var cell in cells)
                foreach (var index in cell)
                    frequency[index]++;
            var sets = cells.Select(c => c.Distinct().ToList()).ToList();
            int best = 0, bestViolations = int.MaxValue;
            foreach (int candidate in Enumerable.Range(0, 16).OrderByDescending(i => frequency[i]))
            {
                int violations = sets.Count(s => s.Count(i => i != candidate) > 3);
                if (violations < bestViolations)
                {
                    best = candidate;
                    bestViolations = violations;
                    if (violations == 0)
                        break;
                }
            }
            return best;
        }

        #endregion

        #region ZX Spectrum

        /// <summary>
        /// ZX Spectrum screen (256x192): 2 colors per 8x8 cell, both normal or both bright.
        /// </summary>
        /// <param name="normalIntensity">Channel value of the normal colors in the image</param>
        /// <param name="brightIntensity">Channel value of the bright colors in the image</param>
        /// <exception cref="ArgumentException">The image is not 256x192.</exception>
        public static ZxScreen ToZxScreen(this ImageData image, int normalIntensity = 0xD8, int brightIntensity = 0xFF)
        {
            ImageData.AssertValid(image);
            if (image.Width != 256 || image.Height != 192)
                throw new ArgumentException($"a ZX Spectrum screen is 256x192, the image is {image.Width}x{image.Height}");
            var model = new ZxScreen(normalIntensity, brightIntensity);
            var matrix = image.GetMatrix();
            // The 15 colors: index 0-7 normal, 8-15 bright (8 = bright black, same as black)
            var colors = Enumerable.Range(0, 16).Select(i => model.ColorOf(i & 7, i >= 8)).ToList();
            var cache = new Dictionary<int, int>();
            int replaced = 0, mixed = 0;
            for (int cy = 0; cy < 24; cy++)
                for (int cx = 0; cx < 32; cx++)
                {
                    var cell = new int[64];
                    for (int y = 0; y < 8; y++)
                        for (int x = 0; x < 8; x++)
                        {
                            int rgb = PixelColor(matrix, cx * 8 + x, cy * 8 + y);
                            if (!cache.TryGetValue(rgb, out int index))
                                cache[rgb] = index = Nearest(colors, rgb);
                            cell[y * 8 + x] = index;
                        }
                    // Bright when most of the non black pixels are bright
                    int brightCount = cell.Count(i => i > 8), normalCount = cell.Count(i => i is > 0 and < 8);
                    bool bright = brightCount > normalCount;
                    if (brightCount > 0 && normalCount > 0)
                        mixed++;
                    var indexes = cell.Select(i => i & 7).ToArray();
                    var order = indexes.GroupBy(i => i).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).ToList();
                    int paper = order[0], ink = order.Count > 1 ? order[1] : order[0];
                    model.Attributes[cy * 32 + cx] = (byte)((bright ? 0x40 : 0) | (paper << 3) | ink);
                    for (int y = 0; y < 8; y++)
                    {
                        int bits = 0;
                        for (int x = 0; x < 8; x++)
                        {
                            int index = indexes[y * 8 + x];
                            if (index != paper && index != ink)
                            {
                                int rgb = colors[index];
                                index = rgb.Distance(model.ColorOf(ink, bright), ColorDistanceEvaluationMode.RGB) < rgb.Distance(model.ColorOf(paper, bright), ColorDistanceEvaluationMode.RGB) ? ink : paper;
                                replaced++;
                            }
                            if (index == ink && ink != paper)
                                bits |= 0x80 >> x;
                        }
                        model.Bitmap[ZxScreen.BitmapOffset(cx, cy * 8 + y)] = (byte)bits;
                    }
                }
            if (replaced > 0)
                model.AddWarning($"{replaced} pixels exceed the 2 colors of their cell: nearest cell color used");
            if (mixed > 0)
                model.AddWarning($"{mixed} cells mix normal and bright colors: one brightness used per cell");
            return model;
        }

        #endregion

        #region Amstrad CPC

        /// <summary>
        /// Amstrad CPC screen with the 27 color palette.
        /// </summary>
        /// <param name="image">Image whose width is the width of the mode (160, 320, 640) times 1, 2 or 4; at most 200 lines</param>
        /// <param name="mode">Screen mode 0, 1 or 2</param>
        /// <exception cref="ArgumentException">Width or height not valid for the mode.</exception>
        public static CpcScreen ToCpcScreen(this ImageData image, int mode)
        {
            ImageData.AssertValid(image);
            var model = new CpcScreen(mode, Math.Min(image.Height, 200));
            if (image.Height > 200)
                throw new ArgumentException($"a CPC screen has at most 200 lines, the image has {image.Height}");
            int step = image.Width / model.Width;
            if (step < 1 || step > 4 || image.Width != model.Width * step)
                throw new ArgumentException($"CPC mode {mode} is {model.Width} pixels wide: the image must be {model.Width}, {model.Width * 2} or {model.Width * 4} wide, it is {image.Width}");
            var palette = Enumerable.Range(0, 27).Select(CpcScreen.FirmwareColor).ToList();
            var matrix = image.GetMatrix();
            var cache = new Dictionary<int, int>();
            var numbers = new int[model.Height, model.Width];
            var frequency = new int[27];
            for (int y = 0; y < model.Height; y++)
                for (int x = 0; x < model.Width; x++)
                {
                    int rgb = PixelColor(matrix, x * step, y);
                    if (!cache.TryGetValue(rgb, out int number))
                        cache[rgb] = number = Nearest(palette, rgb);
                    numbers[y, x] = number;
                    frequency[number]++;
                }
            var used = Enumerable.Range(0, 27).Where(n => frequency[n] > 0).OrderByDescending(n => frequency[n]).ThenBy(n => n).ToList();
            if (used.Count > model.PenCount)
                model.AddWarning($"{used.Count} colors: mode {mode} has {model.PenCount} pens, the others are replaced by the nearest");
            var inks = used.Take(model.PenCount).ToList();
            for (int pen = 0; pen < model.PenCount; pen++)
                model.Inks[pen] = pen < inks.Count ? inks[pen] : 0;
            model.Border = model.Inks[0];
            var penOf = new Dictionary<int, int>();
            for (int i = 0; i < inks.Count; i++)
                penOf[inks[i]] = i;
            var inkColors = inks.Select(n => palette[n]).ToList();
            int pixelsPerByte = mode switch { 0 => 2, 1 => 4, _ => 8 };
            for (int y = 0; y < model.Height; y++)
                for (int x = 0; x < model.Width; x++)
                {
                    int number = numbers[y, x];
                    if (!penOf.TryGetValue(number, out int pen))
                        penOf[number] = pen = Nearest(inkColors, palette[number]);
                    model.Data[CpcScreen.LineOffset(y) + x / pixelsPerByte] |= CpcScreen.EncodePixel(mode, pen, x % pixelsPerByte);
                }
            return model;
        }

        #endregion

        #region Atari ST

        /// <summary>
        /// Atari ST screen: 320x200 (low, 16 colors), 640x200 (medium, 4 colors) or 640x400 (high, 2 colors).
        /// </summary>
        /// <param name="resolution">Resolution, or null to choose it from the image size</param>
        /// <exception cref="ArgumentException">The image size is not an ST resolution.</exception>
        public static AtariStScreen ToAtariStScreen(this ImageData image, AtariStResolution? resolution = null)
        {
            ImageData.AssertValid(image);
            var rez = resolution ?? (image.Width, image.Height) switch
            {
                (320, 200) => AtariStResolution.Low,
                (640, 200) => AtariStResolution.Medium,
                (640, 400) => AtariStResolution.High,
                _ => throw new ArgumentException($"an Atari ST screen is 320x200, 640x200 or 640x400, the image is {image.Width}x{image.Height}"),
            };
            var model = new AtariStScreen(rez);
            if (image.Width != model.Width || image.Height != model.Height)
                throw new ArgumentException($"Atari ST {rez} resolution is {model.Width}x{model.Height}, the image is {image.Width}x{image.Height}");
            var matrix = image.GetMatrix();
            var frequency = new Dictionary<int, int>();
            for (int y = 0; y < model.Height; y++)
                for (int x = 0; x < model.Width; x++)
                {
                    int rgb = PixelColor(matrix, x, y);
                    frequency[rgb] = frequency.GetValueOrDefault(rgb) + 1;
                }
            var colors = frequency.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).Select(kv => kv.Key).ToList();
            if (colors.Count > model.Colors)
                model.AddWarning($"{colors.Count} colors: the {rez} resolution has {model.Colors}, the others are replaced by the nearest");
            var palette = colors.Take(model.Colors).ToList();
            for (int i = 0; i < palette.Count; i++)
                model.Palette[i] = palette[i];
            var indexOf = new Dictionary<int, int>();
            for (int i = 0; i < palette.Count; i++)
                indexOf[palette[i]] = i;
            for (int y = 0; y < model.Height; y++)
                for (int x = 0; x < model.Width; x++)
                {
                    int rgb = PixelColor(matrix, x, y);
                    if (!indexOf.TryGetValue(rgb, out int index))
                        indexOf[rgb] = index = Nearest(palette, rgb);
                    model.SetPixel(x, y, index);
                }
            return model;
        }

        #endregion
    }

    /// <summary>
    /// Finds the machine data model an export needs: the data kept by the transformation when it has it,
    /// otherwise the encoder of the model applied to the image, with the settings of the transformation.
    /// </summary>
    public static class MachineDataResolver
    {
        /// <summary>
        /// Machine data kept by a transformation: <see cref="IMachineDataSource.MachineData"/> and the text screen.
        /// </summary>
        public static IReadOnlyList<object> Collect(object? transform)
        {
            var data = new List<object>();
            if (transform is IMachineDataSource source)
                data.AddRange(source.MachineData);
            if (transform is ITextScreenSource text && text.Screen != null)
                data.Add(text.Screen);
            return data;
        }

        /// <summary>
        /// Returns the model of type <paramref name="modelType"/> for the image.
        /// </summary>
        /// <param name="modelType">Model needed by the export</param>
        /// <param name="image">Image to export (the output of the transformation)</param>
        /// <param name="options">Options of the transformation that produced the image, or null</param>
        /// <param name="sourceData">Machine data kept by the transformation (<see cref="Collect"/>), or null</param>
        /// <param name="exportOptions">Export settings (modes forced by the user)</param>
        /// <exception cref="ArgumentException">The model cannot be built from this image.</exception>
        public static object Resolve(Type modelType, ImageData? image, TransformOptions? options, IReadOnlyList<object>? sourceData, ExportOptions? exportOptions = null)
        {
            var kept = sourceData?.FirstOrDefault(modelType.IsInstanceOfType);
            if (kept != null)
                return kept;
            if (modelType == typeof(TextScreen))
                throw new ArgumentException("there is no text screen: run the AsciiArt transformation or a C64 text mode first");
            if (modelType == typeof(TileMap))
                throw new ArgumentException("there are no tiles: run the TilePalettes transformation first");
            if (image == null)
                throw new ArgumentException("there is no image to export");
            exportOptions ??= new ExportOptions();

            if (modelType == typeof(IndexedImage))
                return image.ToIndexedImage();
            if (modelType == typeof(AmigaPlanarImage))
            {
                return options switch
                {
                    AmigaOptions { VideoMode: ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham6 or ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham8 }
                        => throw new ArgumentException("HAM data come from the Amiga transformation: export the result of the transformation itself"),
                    AmigaOptions { VideoMode: ColorTransformCbmAmiga.EnumAmigaVideoMode.ExtraHalfBright } => image.ToAmigaPlanar(AmigaScreenMode.ExtraHalfBright),
                    ScanlineOptions scanline => image.ToAmigaPlanar(AmigaScreenMode.Normal, null, scanline.ChunkHeight),
                    _ => image.ToAmigaPlanar(),
                };
            }
            if (modelType == typeof(C64Bitmap))
            {
                var mode = exportOptions.C64Mode switch
                {
                    C64ExportMode.Hires => C64BitmapMode.Hires,
                    C64ExportMode.Multicolor => C64BitmapMode.Multicolor,
                    _ => options is C64Options c64 ? C64ModeOf(c64.VideoMode) : C64BitmapMode.Hires,
                };
                // The colors are read with the reference palette of the transformation
                var palette = options is C64Options c64Options
                    ? ColorTransformCbm64.ReferencePalette(c64Options.ReferencePalette, c64Options.UserPalette)
                    : ColorTransformCbm64.HardwarePalette;
                return image.ToC64Bitmap(mode, -1, palette);
            }
            if (modelType == typeof(ZxScreen))
                return options is ZxOptions zx ? image.ToZxScreen(zx.OutputLow, zx.OutputHigh) : image.ToZxScreen();
            if (modelType == typeof(AtariStScreen))
                return image.ToAtariStScreen();
            if (modelType == typeof(CpcScreen))
            {
                int mode = exportOptions.CpcMode >= 0
                    ? exportOptions.CpcMode
                    : options is CpcOptions cpc
                        ? cpc.VideoMode switch
                        {
                            ColorTransformAmstradCPC.CPCVideoMode.Mode0 => 0,
                            ColorTransformAmstradCPC.CPCVideoMode.Mode1 => 1,
                            ColorTransformAmstradCPC.CPCVideoMode.Mode2 => 2,
                            _ => throw new ArgumentException($"CPC {cpc.VideoMode} cannot be exported (modes 0, 1, 2)"),
                        }
                        : image.Width >= 640 ? 2 : 1;
                return image.ToCpcScreen(mode);
            }
            throw new ArgumentException($"no encoder for {modelType.Name}");
        }

        /// <summary>
        /// Bitmap mode of a C64 video mode.
        /// </summary>
        static C64BitmapMode C64ModeOf(ColorTransformCbm64.C64VideoMode mode) => mode switch
        {
            ColorTransformCbm64.C64VideoMode.HiRes or ColorTransformCbm64.C64VideoMode.HiResEnhanced => C64BitmapMode.Hires,
            ColorTransformCbm64.C64VideoMode.Multicolor or ColorTransformCbm64.C64VideoMode.MulticolorEnhanced => C64BitmapMode.Multicolor,
            _ => throw new ArgumentException($"C64 {mode} cannot be exported as a bitmap (hires and multicolor only)"),
        };
    }
}
