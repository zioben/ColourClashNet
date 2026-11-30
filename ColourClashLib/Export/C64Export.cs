using ColourClashNet.Imaging.Text;
using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// C64 exports: Koala Painter, raw bitmap / screen / color files, a binary for the BASIC loader, ACME data sources
    /// with separate viewers, and BASIC programs (DATA for small data, loader for bitmaps).
    /// </summary>
    public static class C64Export
    {
        /// <summary>Load address of the binary read by the BASIC loader ($5C00: screen, then the bitmap at $6000).</summary>
        public const int LoaderAddress = 0x5C00;

        #region Files

        /// <summary>
        /// Koala Painter: load address $6000, bitmap (8000), screen RAM (1000), color RAM (1000), background: 10003 bytes.
        /// </summary>
        /// <exception cref="ArgumentException">Not a 40x25 multicolor bitmap.</exception>
        public static byte[] ToKoala(this C64Bitmap bitmap)
        {
            if (bitmap.Mode != C64BitmapMode.Multicolor || !bitmap.IsFullScreen)
                throw new ArgumentException("Koala Painter files hold a 320x200 multicolor bitmap");
            var bytes = new List<byte> { 0x00, 0x60 };
            bytes.AddRange(bitmap.Bitmap);
            bytes.AddRange(bitmap.Screen);
            bytes.AddRange(bitmap.Color);
            bytes.Add(bitmap.Background);
            return bytes.ToArray();
        }

        /// <summary>
        /// Binary for the BASIC loader (<c>LOAD "NAME",8,1</c>): load address $5C00, screen RAM at $5C00, bitmap at $6000,
        /// color RAM at $7F40, background at $8328. The VIC bank 1 ($4000) shows it after the register changes.
        /// </summary>
        public static byte[] ToLoaderBinary(this C64Bitmap bitmap)
        {
            if (!bitmap.IsFullScreen)
                throw new ArgumentException("the C64 loader needs a 320x200 bitmap");
            var bytes = new byte[2 + 0x8329 - LoaderAddress];
            bytes[0] = LoaderAddress & 0xFF;
            bytes[1] = LoaderAddress >> 8;
            bitmap.Screen.CopyTo(bytes, 2);
            bitmap.Bitmap.CopyTo(bytes, 2 + 0x6000 - LoaderAddress);
            bitmap.Color.CopyTo(bytes, 2 + 0x7F40 - LoaderAddress);
            bytes[2 + 0x8328 - LoaderAddress] = bitmap.Background;
            return bytes;
        }

        /// <summary>
        /// Load address of the text screen binary ($C000: screen codes, colors at $C3E8, background at $C7D0,
        /// multicolor colors at $C7D1 and $C7D2).
        /// </summary>
        public const int TextAddress = 0xC000;

        /// <summary>
        /// Binary of a 40x25 text screen for the BASIC loader: load address $C000, 1000 screen codes, 1000 colors, background,
        /// then the two multicolor colors (0 when the screen is not multicolor).
        /// </summary>
        public static byte[] ToTextBinary(this TextScreen screen)
        {
            if (screen.Columns != 40 || screen.Rows != 25)
                throw new ArgumentException("the C64 text binary holds a 40x25 screen");
            var (codes, colors, background) = TextBytes(screen);
            var (first, second) = MulticolorBytes(screen);
            return new byte[] { TextAddress & 0xFF, TextAddress >> 8 }.Concat(codes).Concat(colors).Append(background).Append(first).Append(second).ToArray();
        }

        /// <summary>Description of a bitmap, for the <c>.txt</c> files and the source headers.</summary>
        public static ExportMetadata Describe(this C64Bitmap bitmap, ExportOptions options, string format)
        {
            var metadata = Common(options, "Commodore 64", format)
                .Add("mode", bitmap.Mode == C64BitmapMode.Hires ? "hires bitmap, 2 colors per 8x8 cell" : "multicolor bitmap, background + 3 colors per 4x8 cell")
                .Add("width", bitmap.Columns * 8)
                .Add("height", bitmap.Rows * 8)
                .Add("cells", $"{bitmap.Columns}x{bitmap.Rows}")
                .Add("bitmap", $"{bitmap.Bitmap.Length} bytes, 8 per cell, cells row by row")
                .Add("screenRam", bitmap.Mode == C64BitmapMode.Hires ? $"{bitmap.Screen.Length} bytes: high nibble = pixel bit 1, low nibble = bit 0" : $"{bitmap.Screen.Length} bytes: high nibble = %01, low nibble = %10")
                .Add("colorRam", bitmap.Mode == C64BitmapMode.Hires ? "not used" : $"{bitmap.Color.Length} bytes: low nibble = %11");
            if (bitmap.Mode == C64BitmapMode.Multicolor)
                metadata.Add("background", $"{bitmap.Background} (%00)");
            metadata.Add("palette", "C64 colors 0-15 (VIC-II)");
            foreach (var warning in bitmap.Warnings)
                metadata.Add("warning", warning);
            return metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        /// <summary>Description of a text screen.</summary>
        public static ExportMetadata DescribeText(this TextScreen screen, ExportOptions options, string format)
            => Common(options, "Commodore 64", format)
                .Add("mode", $"text, {screen.CharacterSet.Name}")
                .Add("cells", $"{screen.Columns}x{screen.Rows}")
                .Add("screenRam", $"{screen.Columns * screen.Rows} screen codes")
                .Add("colorRam", $"{screen.Columns * screen.Rows} foreground colors")
                .Add("background", screen.SharedBackground >= 0 ? screen.SharedBackground : screen.Background[0, 0])
                .Add("multicolor", screen.HasMulticolor ? $"on: shared colors {screen.MulticolorColor1} ($D022) and {screen.MulticolorColor2} ($D023), color RAM bit 3 = multicolor character" : "off")
                .Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

        internal static ExportMetadata Common(ExportOptions options, string platform, string format)
        {
            var metadata = new ExportMetadata();
            if (!string.IsNullOrEmpty(options.Source))
                metadata.Add("source", options.Source);
            if (!string.IsNullOrEmpty(options.Transformation))
                metadata.Add("transformation", options.Transformation);
            return metadata.Add("platform", platform).Add("format", format);
        }

        #endregion

        #region ACME

        /// <summary>Lines of <c>!byte</c> (ACME) or <paramref name="directive"/> with hexadecimal values.</summary>
        internal static void AppendBytes(StringBuilder sb, IReadOnlyList<byte> data, int perLine, string directive)
        {
            for (int i = 0; i < data.Count; i += perLine)
                sb.Append('\t').Append(directive).Append(' ')
                    .Append(string.Join(",", Enumerable.Range(i, Math.Min(perLine, data.Count - i)).Select(k => $"${data[k]:x2}")))
                    .Append('\n');
        }

        /// <summary>
        /// ACME data source: labels <c>name_bitmap</c>, <c>name_screen</c>, <c>name_color</c>, <c>name_background</c>, in this order.
        /// </summary>
        public static string ToAcme(this C64Bitmap bitmap, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var sb = new StringBuilder(metadata?.ToText("; ") ?? "");
            sb.Append($"\n{name}_bitmap\t; {bitmap.Bitmap.Length} bytes\n");
            AppendBytes(sb, bitmap.Bitmap, options.ValuesPerLine, "!byte");
            sb.Append($"{name}_screen\t; screen RAM\n");
            AppendBytes(sb, bitmap.Screen, options.ValuesPerLine, "!byte");
            sb.Append($"{name}_color\t; color RAM\n");
            AppendBytes(sb, bitmap.Color, options.ValuesPerLine, "!byte");
            sb.Append($"{name}_background\n\t!byte ${bitmap.Background:x2}\n");
            return sb.ToString();
        }

        /// <summary>
        /// ACME data source of a text screen: <c>name_screen</c> (screen codes), <c>name_color</c>, <c>name_background</c>,
        /// <c>name_multicolor</c> (the two shared multicolor colors).
        /// </summary>
        public static string ToAcme(this TextScreen screen, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var (codes, colors, background) = TextBytes(screen);
            var sb = new StringBuilder(metadata?.ToText("; ") ?? "");
            sb.Append($"\n{name}_screen\t; screen codes\n");
            AppendBytes(sb, codes, options.ValuesPerLine, "!byte");
            sb.Append($"{name}_color\t; color RAM\n");
            AppendBytes(sb, colors, options.ValuesPerLine, "!byte");
            sb.Append($"{name}_background\n\t!byte ${background:x2}\n");
            var (first, second) = MulticolorBytes(screen);
            sb.Append($"{name}_multicolor\t; $D022, $D023{(screen.HasMulticolor ? "" : " (not used)")}\n\t!byte ${first:x2},${second:x2}\n");
            return sb.ToString();
        }

        /// <summary>Screen codes, colors and background of a text screen.</summary>
        internal static (byte[] Codes, byte[] Colors, byte Background) TextBytes(TextScreen screen)
        {
            var data = screen.ToC64Screen();
            int n = screen.Columns * screen.Rows;
            return (data[..n], data[n..(2 * n)], data[2 * n]);
        }

        /// <summary>The two shared multicolor colors of a text screen ($D022, $D023), 0 when not multicolor.</summary>
        internal static (byte First, byte Second) MulticolorBytes(TextScreen screen)
            => screen.HasMulticolor ? ((byte)(screen.MulticolorColor1 & 15), (byte)(screen.MulticolorColor2 & 15)) : ((byte)0, (byte)0);

        #endregion

    }
}
