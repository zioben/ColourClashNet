using ColourClashNet.Color;
using System.Text;
using System.Text.Json;

namespace ColourClashNet.Imaging.Text
{
    /// <summary>
    /// Character sets shipped with the library.
    /// <para/>
    /// The 8x8 sets come from the Unscii font sources (public domain); the block sets are generated.
    /// Codes are the ones the machine stores in its screen memory (screen codes for Commodore, internal codes for Atari).
    /// </summary>
    public enum BuiltInCharacterSet
    {
        /// <summary>ASCII 7 bit, codes 32-126.</summary>
        Ascii,
        /// <summary>IBM PC code page 437 (8 bit), CGA 8x8 font.</summary>
        Cp437,
        /// <summary>Commodore 64 upper case and graphics; 128-255 reverse.</summary>
        PetsciiUpper,
        /// <summary>Commodore 64 lower and upper case; 128-255 reverse.</summary>
        PetsciiLower,
        /// <summary>Commodore PET / VIC-20 upper case and graphics; 128-255 reverse.</summary>
        PetUpper,
        /// <summary>Commodore PET / VIC-20 lower and upper case; 128-255 reverse.</summary>
        PetLower,
        /// <summary>Atari 8 bit ATASCII, internal codes; 128-255 inverse.</summary>
        Atascii,
        /// <summary>BBC Micro graphics modes font, ASCII codes.</summary>
        BbcMicro,
        /// <summary>Sinclair ZX81: 64 characters with 2x2 block graphics; 128-191 inverse.</summary>
        Zx81,
        /// <summary>2x2 blocks in an 8x8 cell (16 glyphs, Unicode quadrants).</summary>
        Quadrants,
        /// <summary>2x3 blocks in a 6x9 cell (64 glyphs, teletext style mosaics, Unicode sextants).</summary>
        Sextants,
        /// <summary>2x4 dots in an 8x16 cell (256 glyphs, Unicode braille).</summary>
        Braille,
    }

    /// <summary>
    /// One character of a <see cref="CharacterSet"/>: its code, its bitmap and its Unicode text.
    /// </summary>
    public sealed class Glyph
    {
        readonly bool[] pixels;

        internal Glyph(int code, int width, int height, bool[] pixels, string text, bool isReverse)
        {
            Code = code;
            Width = width;
            Height = height;
            this.pixels = pixels;
            Text = text;
            IsReverse = isReverse;
            ForegroundPixels = Enumerable.Range(0, pixels.Length).Where(i => pixels[i]).ToArray();
        }

        /// <summary>Code of the character in the set (screen memory value).</summary>
        public int Code { get; }

        /// <summary>Glyph width in pixels.</summary>
        public int Width { get; }

        /// <summary>Glyph height in pixels.</summary>
        public int Height { get; }

        /// <summary>Unicode text used by the text export ("?" when unknown).</summary>
        public string Text { get; }

        /// <summary>True for the reverse (inverse video) copy of another character.</summary>
        public bool IsReverse { get; }

        /// <summary>Indexes (y * <see cref="Width"/> + x) of the foreground pixels.</summary>
        public IReadOnlyList<int> ForegroundPixels { get; }

        /// <summary>True when the pixel (<paramref name="x"/>, <paramref name="y"/>) is foreground.</summary>
        public bool this[int x, int y] => pixels[y * Width + x];

        /// <summary>Bitmap as a string of '#' and '.' rows, for tests and logs.</summary>
        public string ToPattern()
        {
            var sb = new StringBuilder();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                    sb.Append(this[x, y] ? '#' : '.');
                if (y < Height - 1)
                    sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>True when the two glyphs have the same bitmap.</summary>
        internal bool SameBitmap(Glyph other) => pixels.AsSpan().SequenceEqual(other.pixels);

        /// <inheritdoc/>
        public override string ToString() => $"{Code} '{Text}'{(IsReverse ? " reverse" : "")}";
    }

    /// <summary>
    /// Description of a character set stored as a tile sheet image (JSON file next to the image).
    /// </summary>
    public sealed record CharacterSetDescriptor
    {
        /// <summary>Name of the set.</summary>
        public string Name { get; init; } = "Custom";

        /// <summary>Tile sheet image, relative to the descriptor file.</summary>
        public string Image { get; init; } = "";

        /// <summary>Glyph width in pixels.</summary>
        public int GlyphWidth { get; init; } = 8;

        /// <summary>Glyph height in pixels.</summary>
        public int GlyphHeight { get; init; } = 8;

        /// <summary>Glyphs per row of the sheet.</summary>
        public int Columns { get; init; } = 16;

        /// <summary>Pixels between two glyphs, horizontally and vertically.</summary>
        public int Spacing { get; init; }

        /// <summary>Code of the first glyph.</summary>
        public int FirstCode { get; init; }

        /// <summary>Number of glyphs (0 = every cell of the sheet).</summary>
        public int Count { get; init; }

        /// <summary>Luminance (0-255) above which a pixel is foreground.</summary>
        public int Threshold { get; init; } = 128;

        /// <summary>Codes from this value on are the reverse of the codes 128 lower (0 = no reverse characters).</summary>
        public int ReverseFrom { get; init; }

        /// <summary>Optional Unicode text of every glyph, in code order, for the text export.</summary>
        public string Unicode { get; init; } = "";
    }

    /// <summary>
    /// A set of equally sized character bitmaps (glyphs), each with its code.
    /// <para/>
    /// Load one with <see cref="BuiltIn"/>, <see cref="FromRawRom"/>, <see cref="FromTileSheet"/> or <see cref="Load"/>.
    /// </summary>
    public sealed class CharacterSet
    {
        static readonly Dictionary<BuiltInCharacterSet, CharacterSet> builtInCache = new();
        static readonly object cacheLocker = new();

        readonly Dictionary<int, Glyph> byCode;

        /// <summary>
        /// Creates a set from its glyphs (all of the same size).
        /// </summary>
        /// <exception cref="ArgumentException">No glyphs, glyphs of different sizes or duplicated codes.</exception>
        public CharacterSet(string name, string description, IEnumerable<Glyph> glyphs)
        {
            Name = name;
            Description = description;
            Glyphs = glyphs.OrderBy(g => g.Code).ToList();
            if (Glyphs.Count == 0)
                throw new ArgumentException($"character set {name} has no glyphs", nameof(glyphs));
            GlyphWidth = Glyphs[0].Width;
            GlyphHeight = Glyphs[0].Height;
            if (Glyphs.Any(g => g.Width != GlyphWidth || g.Height != GlyphHeight))
                throw new ArgumentException($"character set {name} has glyphs of different sizes", nameof(glyphs));
            byCode = new Dictionary<int, Glyph>();
            foreach (var glyph in Glyphs)
            {
                if (!byCode.TryAdd(glyph.Code, glyph))
                    throw new ArgumentException($"character set {name} has the code {glyph.Code} twice", nameof(glyphs));
            }
        }

        /// <summary>Name of the set.</summary>
        public string Name { get; }

        /// <summary>Short description.</summary>
        public string Description { get; }

        /// <summary>Glyph width in pixels.</summary>
        public int GlyphWidth { get; }

        /// <summary>Glyph height in pixels.</summary>
        public int GlyphHeight { get; }

        /// <summary>Glyphs ordered by code.</summary>
        public IReadOnlyList<Glyph> Glyphs { get; }

        /// <summary>Glyph of <paramref name="code"/>, or null.</summary>
        public Glyph? Find(int code) => byCode.TryGetValue(code, out var glyph) ? glyph : null;

        /// <inheritdoc/>
        public override string ToString() => $"{Name} ({Glyphs.Count} glyphs {GlyphWidth}x{GlyphHeight})";

        #region Loading

        /// <summary>
        /// Returns a built-in set (created once and cached).
        /// </summary>
        public static CharacterSet BuiltIn(BuiltInCharacterSet set)
        {
            lock (cacheLocker)
            {
                if (!builtInCache.TryGetValue(set, out var characterSet))
                {
                    characterSet = set switch
                    {
                        BuiltInCharacterSet.Quadrants => CreateBlocks("Quadrants", "2x2 blocks in an 8x8 cell", 2, 2, 4, 4, QuadrantText),
                        BuiltInCharacterSet.Sextants => CreateBlocks("Sextants", "2x3 blocks in a 6x9 cell (teletext style mosaics)", 2, 3, 3, 3, SextantText),
                        BuiltInCharacterSet.Braille => CreateBraille(),
                        _ => FromData(set.ToString()),
                    };
                    builtInCache[set] = characterSet;
                }
                return characterSet;
            }
        }

        /// <summary>
        /// Builds a set from the generated glyph data.
        /// </summary>
        static CharacterSet FromData(string name)
        {
            var data = CharacterSetData.Sets.First(s => s.Name == name);
            var texts = data.Text.EnumerateRunes().Select(r => r.ToString()).ToList();
            if (texts.Count != data.Codes.Length || data.Glyphs.Length != data.Codes.Length * 16)
                throw new InvalidOperationException($"built-in character set {name} has inconsistent data");
            // The sets with 256 codes (or 192 for the ZX81) store the reverse characters from code 128
            bool hasReverse = name is not ("Ascii" or "Cp437" or "BbcMicro");
            var glyphs = new List<Glyph>();
            for (int i = 0; i < data.Codes.Length; i++)
            {
                var rows = new byte[8];
                for (int r = 0; r < 8; r++)
                    rows[r] = Convert.ToByte(data.Glyphs.Substring(i * 16 + r * 2, 2), 16);
                glyphs.Add(FromRows(data.Codes[i], rows, 8, texts[i], hasReverse && data.Codes[i] >= 128));
            }
            return new CharacterSet(name, data.Description, glyphs);
        }

        /// <summary>
        /// Creates a glyph from one byte per row (bit 7 the leftmost pixel).
        /// </summary>
        static Glyph FromRows(int code, ReadOnlySpan<byte> rows, int width, string text, bool isReverse)
        {
            var pixels = new bool[width * rows.Length];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = (rows[y] & (0x80 >> x)) != 0;
            return new Glyph(code, width, rows.Length, pixels, text, isReverse);
        }

        /// <summary>
        /// Loads a raw character ROM: <paramref name="glyphHeight"/> bytes per glyph, 8 pixels wide, bit 7 the leftmost pixel
        /// (e.g. the 4 KB C64 <c>chargen</c>, a 2 KB PC BIOS 8x8 font, a 4 KB 8x16 VGA font).
        /// </summary>
        /// <param name="data">ROM content</param>
        /// <param name="name">Name of the set</param>
        /// <param name="glyphHeight">Bytes per glyph</param>
        /// <param name="offset">First byte to read (e.g. 2048 for the second C64 set)</param>
        /// <param name="count">Glyphs to read (0 = up to 256, or the end of the data)</param>
        /// <param name="reverseFrom">Codes from this value on are reverse characters (0 = none)</param>
        /// <exception cref="ArgumentException">Not enough data for one glyph.</exception>
        public static CharacterSet FromRawRom(byte[] data, string name, int glyphHeight = 8, int offset = 0, int count = 0, int reverseFrom = 0)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (glyphHeight < 1 || offset < 0 || data.Length - offset < glyphHeight)
                throw new ArgumentException($"{name} : not enough data for a {glyphHeight} byte glyph", nameof(data));
            int available = (data.Length - offset) / glyphHeight;
            count = count <= 0 ? Math.Min(256, available) : Math.Min(count, available);
            var glyphs = new List<Glyph>();
            for (int code = 0; code < count; code++)
            {
                var rows = data.AsSpan(offset + code * glyphHeight, glyphHeight);
                glyphs.Add(FromRows(code, rows, 8, "?", reverseFrom > 0 && code >= reverseFrom));
            }
            return new CharacterSet(name, $"Raw ROM, {count} glyphs 8x{glyphHeight}", glyphs);
        }

        /// <summary>
        /// Reads the glyphs of a tile sheet image, row by row, binarizing every pixel on its luminance.
        /// </summary>
        /// <exception cref="ArgumentException">Glyph size or columns not valid, or the sheet holds no glyph.</exception>
        public static CharacterSet FromTileSheet(ImageData sheet, CharacterSetDescriptor descriptor)
        {
            ArgumentNullException.ThrowIfNull(sheet);
            ArgumentNullException.ThrowIfNull(descriptor);
            ImageData.AssertValid(sheet);
            int w = descriptor.GlyphWidth, h = descriptor.GlyphHeight, columns = descriptor.Columns, spacing = descriptor.Spacing;
            if (w < 1 || h < 1 || columns < 1 || spacing < 0)
                throw new ArgumentException($"{descriptor.Name} : glyph size, columns or spacing not valid", nameof(descriptor));
            columns = Math.Min(columns, (sheet.Width + spacing) / (w + spacing));
            int rows = (sheet.Height + spacing) / (h + spacing);
            int count = descriptor.Count > 0 ? Math.Min(descriptor.Count, columns * rows) : columns * rows;
            if (count <= 0)
                throw new ArgumentException($"{descriptor.Name} : the sheet {sheet.Width}x{sheet.Height} holds no {w}x{h} glyph", nameof(sheet));
            var texts = descriptor.Unicode.EnumerateRunes().Select(r => r.ToString()).ToList();
            var matrix = sheet.GetMatrix();
            var glyphs = new List<Glyph>();
            for (int i = 0; i < count; i++)
            {
                int x0 = (i % columns) * (w + spacing), y0 = (i / columns) * (h + spacing);
                var pixels = new bool[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        pixels[y * w + x] = Luminance(matrix[y0 + y, x0 + x]) >= descriptor.Threshold;
                int code = descriptor.FirstCode + i;
                glyphs.Add(new Glyph(code, w, h, pixels, i < texts.Count ? texts[i] : "?", descriptor.ReverseFrom > 0 && code >= descriptor.ReverseFrom));
            }
            return new CharacterSet(descriptor.Name, $"Tile sheet, {count} glyphs {w}x{h}", glyphs);
        }

        /// <summary>
        /// Loads a set from a file: a <c>.json</c> descriptor (with its tile sheet image), or any other file as a raw 8x8 ROM.
        /// </summary>
        /// <exception cref="IOException">The file or its image cannot be read.</exception>
        public static CharacterSet Load(string fileName)
        {
            if (!File.Exists(fileName))
                throw new FileNotFoundException($"character set file {fileName} not found", fileName);
            if (!Path.GetExtension(fileName).Equals(".json", StringComparison.OrdinalIgnoreCase))
                return FromRawRom(File.ReadAllBytes(fileName), Path.GetFileNameWithoutExtension(fileName));
            var descriptor = JsonSerializer.Deserialize<CharacterSetDescriptor>(File.ReadAllText(fileName), new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            }) ?? throw new IOException($"{fileName} is not a character set descriptor");
            var imageFile = Path.IsPathRooted(descriptor.Image)
                ? descriptor.Image
                : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(fileName)) ?? "", descriptor.Image);
            var sheet = ImageTools.LoadImage(imageFile) ?? throw new IOException($"tile sheet {imageFile} cannot be loaded");
            return FromTileSheet(sheet, descriptor);
        }

        /// <summary>
        /// Draws the set as a tile sheet, readable back with <see cref="FromTileSheet"/> (white glyphs on black, no spacing).
        /// </summary>
        /// <param name="columns">Glyphs per row</param>
        public ImageData ToTileSheet(int columns = 16)
        {
            columns = Math.Max(1, columns);
            int rows = (Glyphs.Count + columns - 1) / columns;
            var matrix = new int[rows * GlyphHeight, columns * GlyphWidth];
            int white = ColorIntExt.FromRGB(255, 255, 255), black = ColorIntExt.FromRGB(0, 0, 0);
            for (int i = 0; i < Glyphs.Count; i++)
            {
                int x0 = (i % columns) * GlyphWidth, y0 = (i / columns) * GlyphHeight;
                for (int y = 0; y < GlyphHeight; y++)
                    for (int x = 0; x < GlyphWidth; x++)
                        matrix[y0 + y, x0 + x] = Glyphs[i][x, y] ? white : black;
            }
            for (int i = Glyphs.Count; i < rows * columns; i++)
            {
                int x0 = (i % columns) * GlyphWidth, y0 = (i / columns) * GlyphHeight;
                for (int y = 0; y < GlyphHeight; y++)
                    for (int x = 0; x < GlyphWidth; x++)
                        matrix[y0 + y, x0 + x] = black;
            }
            return new ImageData().Create(matrix);
        }

        /// <summary>
        /// Descriptor that reads back the sheet made by <see cref="ToTileSheet"/>.
        /// </summary>
        public CharacterSetDescriptor ToDescriptor(string imageFile, int columns = 16) => new()
        {
            Name = Name,
            Image = imageFile,
            GlyphWidth = GlyphWidth,
            GlyphHeight = GlyphHeight,
            Columns = columns,
            FirstCode = Glyphs[0].Code,
            Count = Glyphs.Count,
            ReverseFrom = Glyphs.FirstOrDefault(g => g.IsReverse)?.Code ?? 0,
            // Only when the codes are contiguous the text can be matched by position
            Unicode = Glyphs[^1].Code - Glyphs[0].Code + 1 == Glyphs.Count ? string.Concat(Glyphs.Select(g => g.Text)) : "",
        };

        /// <summary>
        /// Luminance (0-255) of a packed color.
        /// </summary>
        static int Luminance(int rgb) => (rgb.ToR() * 299 + rgb.ToG() * 587 + rgb.ToB() * 114) / 1000;

        #endregion

        #region Block sets

        // Unicode quadrants, index = bits TL 1, TR 2, BL 4, BR 8
        const string QuadrantText = " ▘▝▀▖▌▞▛▗▚▐▜▄▙▟█";

        /// <summary>
        /// Unicode of a sextant (bits TL 1, TR 2, ML 4, MR 8, BL 16, BR 32): U+1FB00 block, skipping the two half blocks.
        /// </summary>
        static string SextantText(int code) => code switch
        {
            0 => " ",
            21 => "▌",
            42 => "▐",
            63 => "█",
            _ => char.ConvertFromUtf32(0x1FB00 + code - 1 - (code > 21 ? 1 : 0) - (code > 42 ? 1 : 0)),
        };

        /// <summary>
        /// Generates every glyph of a <paramref name="blocksX"/> x <paramref name="blocksY"/> block mosaic
        /// (bit <c>row * blocksX + column</c> of the code set = block filled).
        /// </summary>
        static CharacterSet CreateBlocks(string name, string description, int blocksX, int blocksY, int blockWidth, int blockHeight, Func<int, string> text)
        {
            int w = blocksX * blockWidth, h = blocksY * blockHeight;
            var glyphs = new List<Glyph>();
            for (int code = 0; code < 1 << (blocksX * blocksY); code++)
            {
                var pixels = new bool[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        pixels[y * w + x] = (code & (1 << ((y / blockHeight) * blocksX + x / blockWidth))) != 0;
                glyphs.Add(new Glyph(code, w, h, pixels, text(code), false));
            }
            return new CharacterSet(name, description, glyphs);
        }

        /// <summary>
        /// Same as the other overload, with the Unicode text of every code in a string.
        /// </summary>
        static CharacterSet CreateBlocks(string name, string description, int blocksX, int blocksY, int blockWidth, int blockHeight, string text)
            => CreateBlocks(name, description, blocksX, blocksY, blockWidth, blockHeight, code => text[code].ToString());

        /// <summary>
        /// Braille: 2x4 dots of 3x3 pixels in an 8x16 cell (the shape of a terminal character);
        /// the code is the Unicode dot mask (U+2800 + code).
        /// </summary>
        static CharacterSet CreateBraille()
        {
            // Unicode dot bits: 1 2 3 7 down the left column, 4 5 6 8 down the right one
            int[,] dotBit = { { 0, 3 }, { 1, 4 }, { 2, 5 }, { 6, 7 } };
            const int width = 8, height = 16;
            var glyphs = new List<Glyph>();
            for (int code = 0; code < 256; code++)
            {
                var pixels = new bool[width * height];
                for (int row = 0; row < 4; row++)
                    for (int column = 0; column < 2; column++)
                    {
                        if ((code & (1 << dotBit[row, column])) == 0)
                            continue;
                        // 3x3 dot in its 4x4 sub cell, one pixel of space right and below
                        for (int dy = 0; dy < 3; dy++)
                            for (int dx = 0; dx < 3; dx++)
                                pixels[(row * 4 + dy) * width + column * 4 + dx] = true;
                    }
                glyphs.Add(new Glyph(code, width, height, pixels, char.ConvertFromUtf32(0x2800 + code), false));
            }
            return new CharacterSet("Braille", "2x4 dots in an 8x16 cell", glyphs);
        }

        #endregion
    }
}
