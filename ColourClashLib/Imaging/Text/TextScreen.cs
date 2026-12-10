using ColourClashNet.Color;
using System.Text;

namespace ColourClashNet.Imaging.Text
{
    /// <summary>
    /// Text export formats of a <see cref="TextScreen"/>.
    /// </summary>
    public enum TextExportFormat
    {
        /// <summary>From the file extension: .txt Text, .ans Ansi, .bin C64Screen.</summary>
        Auto,
        /// <summary>UTF-8 text, one line per row, through the Unicode text of the glyphs.</summary>
        Text,
        /// <summary>ANSI escape codes with 16 colors; code page 437 bytes for the CP437 set, UTF-8 otherwise.</summary>
        Ansi,
        /// <summary>Screen codes, then foreground palette indexes, then background index (C64 screen and color RAM).</summary>
        C64Screen,
    }

    /// <summary>
    /// A screen of characters: the code and the two colors of every cell, with the set and the palette they refer to.
    /// <para/>
    /// Produced by <see cref="TextArtConverter"/>; renders back to an image and exports to text, ANSI or C64 screen data.
    /// </summary>
    public sealed class TextScreen
    {
        /// <summary>
        /// Creates an empty screen (every cell code 0, colors index 0).
        /// </summary>
        public TextScreen(CharacterSet characterSet, IReadOnlyList<int> palette, int columns, int rows)
        {
            ArgumentNullException.ThrowIfNull(characterSet);
            ArgumentNullException.ThrowIfNull(palette);
            if (columns < 1 || rows < 1)
                throw new ArgumentOutOfRangeException(nameof(columns), $"screen size {columns}x{rows} not valid");
            CharacterSet = characterSet;
            Palette = palette;
            Columns = columns;
            Rows = rows;
            Codes = new int[rows, columns];
            Foreground = new int[rows, columns];
            Background = new int[rows, columns];
            Multicolor = new bool[rows, columns];
        }

        /// <summary>Character set of the codes.</summary>
        public CharacterSet CharacterSet { get; }

        /// <summary>Palette of the color indexes.</summary>
        public IReadOnlyList<int> Palette { get; }

        /// <summary>Cells per row.</summary>
        public int Columns { get; }

        /// <summary>Rows of cells.</summary>
        public int Rows { get; }

        /// <summary>Character code of every cell [row, column].</summary>
        public int[,] Codes { get; }

        /// <summary>Foreground palette index of every cell [row, column].</summary>
        public int[,] Foreground { get; }

        /// <summary>Background palette index of every cell [row, column].</summary>
        public int[,] Background { get; }

        /// <summary>
        /// Commodore multicolor characters, per cell: pixel pairs 00 background, 01 <see cref="MulticolorColor1"/>,
        /// 10 <see cref="MulticolorColor2"/>, 11 foreground.
        /// </summary>
        public bool[,] Multicolor { get; }

        /// <summary>First shared multicolor color ($D022 on the C64), or -1.</summary>
        public int MulticolorColor1 { get; set; } = -1;

        /// <summary>Second shared multicolor color ($D023 on the C64), or -1.</summary>
        public int MulticolorColor2 { get; set; } = -1;

        /// <summary>True when the screen uses the multicolor character mode.</summary>
        public bool HasMulticolor => MulticolorColor1 >= 0 && MulticolorColor2 >= 0;

        /// <summary>Background index shared by every cell, or -1 when the cells have their own.</summary>
        public int SharedBackground { get; set; } = -1;

        /// <summary>Total conversion error (sum over the pixels of the color distances).</summary>
        public double Error { get; set; }

        /// <summary>Width of the rendered screen in pixels.</summary>
        public int PixelWidth => Columns * CharacterSet.GlyphWidth;

        /// <summary>Height of the rendered screen in pixels.</summary>
        public int PixelHeight => Rows * CharacterSet.GlyphHeight;

        /// <summary>
        /// Draws the screen: <paramref name="width"/> x <paramref name="height"/> pixels (default: the whole screen),
        /// cut or padded with the background of the last cells.
        /// </summary>
        public ImageData Render(int width = 0, int height = 0)
        {
            width = width > 0 ? width : PixelWidth;
            height = height > 0 ? height : PixelHeight;
            int gw = CharacterSet.GlyphWidth, gh = CharacterSet.GlyphHeight;
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
            {
                int row = Math.Min(Rows - 1, y / gh), gy = y - row * gh;
                for (int x = 0; x < width; x++)
                {
                    int column = Math.Min(Columns - 1, x / gw), gx = x - column * gw;
                    var glyph = CharacterSet.Find(Codes[row, column]);
                    if (glyph != null && Multicolor[row, column] && HasMulticolor && gx < gw && gy < gh)
                    {
                        int px = gx & ~1;
                        int value = (glyph[px, gy] ? 2 : 0) | (px + 1 < gw && glyph[px + 1, gy] ? 1 : 0);
                        matrix[y, x] = Palette[value switch { 0 => Background[row, column], 1 => MulticolorColor1, 2 => MulticolorColor2, _ => Foreground[row, column] }];
                        continue;
                    }
                    bool on = glyph != null && gx < gw && gy < gh && glyph[gx, gy];
                    matrix[y, x] = Palette[on ? Foreground[row, column] : Background[row, column]];
                }
            }
            return new ImageData().Create(matrix);
        }

        #region Export

        /// <summary>
        /// UTF-8 text, one line per row (colors are lost).
        /// </summary>
        public string ToText()
        {
            var sb = new StringBuilder();
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                    sb.Append(CharacterSet.Find(Codes[row, column])?.Text ?? " ");
                sb.Append('\n');
            }
            return sb.ToString();
        }

        // CGA color order (black, blue, green, cyan, red, magenta, brown, light gray, then the bright ones)
        static readonly int[] cgaColors =
        {
            0x000000, 0x0000AA, 0x00AA00, 0x00AAAA, 0xAA0000, 0xAA00AA, 0xAA5500, 0xAAAAAA,
            0x555555, 0x5555FF, 0x55FF55, 0x55FFFF, 0xFF5555, 0xFF55FF, 0xFFFF55, 0xFFFFFF,
        };

        // ANSI color number of the CGA colors 0-7
        static readonly int[] cgaToAnsi = { 0, 4, 2, 6, 1, 5, 3, 7 };

        /// <summary>
        /// Nearest of the 16 CGA colors.
        /// </summary>
        static int NearestCga(int rgb)
        {
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < cgaColors.Length; i++)
            {
                double distance = rgb.Distance(cgaColors[i], ColorDistanceEvaluationMode.RGB);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>
        /// ANSI art: every cell with its colors (mapped to the 16 CGA / ANSI colors).
        /// <para/>
        /// The CP437 set is written as code page 437 bytes, as classic <c>.ans</c> files; any other set as UTF-8.
        /// </summary>
        public byte[] ToAnsi()
        {
            bool cp437 = CharacterSet.Name == nameof(BuiltInCharacterSet.Cp437);
            var bytes = new List<byte>();
            void Write(string text) => bytes.AddRange(Encoding.UTF8.GetBytes(text));
            var ansi = Palette.Select(c => NearestCga(c)).ToArray();
            for (int row = 0; row < Rows; row++)
            {
                int lastFg = -1, lastBg = -1;
                for (int column = 0; column < Columns; column++)
                {
                    int fg = ansi[Foreground[row, column]], bg = ansi[Background[row, column]];
                    if (fg != lastFg || bg != lastBg)
                    {
                        int fgCode = (fg >= 8 ? 90 : 30) + cgaToAnsi[fg & 7];
                        int bgCode = (bg >= 8 ? 100 : 40) + cgaToAnsi[bg & 7];
                        Write($"\u001b[{fgCode};{bgCode}m");
                        lastFg = fg;
                        lastBg = bg;
                    }
                    int code = Codes[row, column];
                    if (cp437)
                        bytes.Add((byte)(code is < 32 or 127 ? ' ' : code));
                    else
                        Write(CharacterSet.Find(code)?.Text ?? " ");
                }
                Write("\u001b[0m\r\n");
            }
            return bytes.ToArray();
        }

        /// <summary>
        /// C64 screen data: <see cref="Columns"/> x <see cref="Rows"/> screen codes (screen RAM), the same number of
        /// foreground indexes (color RAM, 0-15 with the C64 palette; bit 3 set for the multicolor characters), then one byte
        /// with the background index and, in multicolor mode, the two shared multicolor colors.
        /// </summary>
        public byte[] ToC64Screen()
        {
            var bytes = new byte[Columns * Rows * 2 + (HasMulticolor ? 3 : 1)];
            int n = Columns * Rows;
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    int i = row * Columns + column;
                    bytes[i] = (byte)Codes[row, column];
                    bytes[n + i] = (byte)(Multicolor[row, column] && HasMulticolor ? (Foreground[row, column] & 7) | 8 : Foreground[row, column] & 0x0F);
                }
            bytes[2 * n] = (byte)((SharedBackground >= 0 ? SharedBackground : Background[0, 0]) & 0x0F);
            if (HasMulticolor)
            {
                bytes[2 * n + 1] = (byte)(MulticolorColor1 & 0x0F);
                bytes[2 * n + 2] = (byte)(MulticolorColor2 & 0x0F);
            }
            return bytes;
        }

        /// <summary>
        /// Writes the screen to <paramref name="fileName"/>.
        /// </summary>
        public void Save(string fileName, TextExportFormat format = TextExportFormat.Auto)
        {
            if (format == TextExportFormat.Auto)
            {
                format = Path.GetExtension(fileName).ToLowerInvariant() switch
                {
                    ".ans" => TextExportFormat.Ansi,
                    ".bin" or ".scr" => TextExportFormat.C64Screen,
                    _ => TextExportFormat.Text,
                };
            }
            var folder = Path.GetDirectoryName(Path.GetFullPath(fileName));
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);
            switch (format)
            {
                case TextExportFormat.Ansi:
                    File.WriteAllBytes(fileName, ToAnsi());
                    break;
                case TextExportFormat.C64Screen:
                    File.WriteAllBytes(fileName, ToC64Screen());
                    break;
                default:
                    File.WriteAllText(fileName, ToText(), new UTF8Encoding(false));
                    break;
            }
        }

        #endregion
    }

    /// <summary>
    /// Implemented by the transformations that produce a <see cref="TextScreen"/> besides the image.
    /// </summary>
    public interface ITextScreenSource
    {
        /// <summary>Screen of the last successful run, or null.</summary>
        TextScreen? Screen { get; }
    }
}
