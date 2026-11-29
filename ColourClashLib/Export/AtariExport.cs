using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Atari ST exports of an <see cref="AtariStScreen"/>: Degas (<c>.pi1</c>/<c>.pi2</c>/<c>.pi3</c>), Degas Elite compressed
    /// (<c>.pc1</c>/<c>.pc2</c>/<c>.pc3</c>), NEOchrome (<c>.neo</c>), raw screen with palette, Devpac data source.
    /// <para/>
    /// All the values are big endian; the palette words are ST (3 bits per channel) or STE (4 bits) words.
    /// </summary>
    public static class AtariExport
    {
        static void Word(List<byte> bytes, int value)
        {
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }

        static int ResolutionCode(AtariStScreen screen) => (int)screen.Resolution;

        /// <summary>The 16 palette words.</summary>
        public static byte[] ToPaletteFile(this AtariStScreen screen, bool ste)
        {
            var bytes = new List<byte>();
            foreach (int rgb in screen.Palette)
                Word(bytes, AtariStScreen.PaletteWord(rgb, ste));
            return bytes.ToArray();
        }

        /// <summary>Degas: resolution word, 16 palette words, 32000 bytes of screen (32034 bytes).</summary>
        public static byte[] ToDegas(this AtariStScreen screen, bool ste)
        {
            var bytes = new List<byte>();
            Word(bytes, ResolutionCode(screen));
            bytes.AddRange(screen.ToPaletteFile(ste));
            bytes.AddRange(screen.Data);
            return bytes.ToArray();
        }

        /// <summary>
        /// Degas Elite compressed: resolution word with bit 15 set, 16 palette words, every line compressed plane by plane
        /// (PackBits, the same as ByteRun1), then the 32 bytes of the color animation tables (empty).
        /// </summary>
        public static byte[] ToDegasElite(this AtariStScreen screen, bool ste)
        {
            var bytes = new List<byte>();
            Word(bytes, 0x8000 | ResolutionCode(screen));
            bytes.AddRange(screen.ToPaletteFile(ste));
            int planeBytes = screen.BytesPerLine / screen.Planes;
            var row = new byte[planeBytes];
            for (int y = 0; y < screen.Height; y++)
                for (int p = 0; p < screen.Planes; p++)
                {
                    // The words of plane p in line y, one after the other
                    for (int w = 0; w < planeBytes / 2; w++)
                    {
                        int offset = y * screen.BytesPerLine + w * screen.Planes * 2 + p * 2;
                        row[w * 2] = screen.Data[offset];
                        row[w * 2 + 1] = screen.Data[offset + 1];
                    }
                    bytes.AddRange(AmigaExport.ByteRun1(row));
                }
            bytes.AddRange(new byte[32]);
            return bytes.ToArray();
        }

        /// <summary>
        /// NEOchrome: 128 byte header (flag, resolution, palette, file name, animation, offsets, size), then 32000 bytes.
        /// </summary>
        public static byte[] ToNeo(this AtariStScreen screen, bool ste, string fileName)
        {
            var bytes = new List<byte>();
            Word(bytes, 0);
            Word(bytes, ResolutionCode(screen));
            bytes.AddRange(screen.ToPaletteFile(ste));
            var name = Path.GetFileNameWithoutExtension(fileName).ToUpperInvariant();
            name = (name.Length > 8 ? name[..8] : name).PadRight(8) + ".NEO";
            bytes.AddRange(name.Select(c => c < 128 ? (byte)c : (byte)' '));
            Word(bytes, 0);     // color animation limits
            Word(bytes, 0);     // animation speed and direction
            Word(bytes, 0);     // animation steps
            Word(bytes, 0);     // x offset
            Word(bytes, 0);     // y offset
            Word(bytes, screen.Width);
            Word(bytes, screen.Height);
            bytes.AddRange(new byte[128 - bytes.Count]);
            bytes.AddRange(screen.Data);
            return bytes.ToArray();
        }

        /// <summary>Description of an ST screen.</summary>
        public static ExportMetadata Describe(this AtariStScreen screen, ExportOptions options, string format)
        {
            var metadata = C64Export.Common(options, options.AtariSte ? "Atari STE" : "Atari ST", format)
                .Add("resolution", $"{screen.Resolution} ({(int)screen.Resolution}): {screen.Width}x{screen.Height}, {screen.Colors} colors")
                .Add("screen", $"32000 bytes, {screen.BytesPerLine} per line; every 16 pixels {screen.Planes} words, one per plane, bit 15 the leftmost pixel")
                .Add("paletteFormat", options.AtariSte ? "16 words, STE: 4 bits per channel, lowest bit of each channel in bit 3" : "16 words $0RGB, ST: 3 bits per channel");
            for (int i = 0; i < screen.Colors; i++)
                metadata.Add($"palette.{i}", $"${AtariStScreen.PaletteWord(screen.Palette[i], options.AtariSte):X3}");
            foreach (var warning in screen.Warnings)
                metadata.Add("warning", warning);
            return metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Devpac / vasm data source: EQU of the resolution, <c>name_palette</c> (16 words) and <c>name_screen</c> (32000 bytes).
        /// </summary>
        public static string ToDevpac(this AtariStScreen screen, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var sb = new StringBuilder(metadata?.ToText("; ") ?? "");
            string upper = name.ToUpperInvariant();
            sb.Append($"\n{upper}_REZ\tEQU\t{(int)screen.Resolution}\t; 0 low, 1 medium, 2 high\n\n");
            sb.Append("\tSECTION DATA\n\tEVEN\n");
            sb.Append($"{name}_palette:\n");
            var words = screen.Palette.Select(c => $"${AtariStScreen.PaletteWord(c, options.AtariSte):X3}").ToList();
            sb.Append("\tdc.w\t").Append(string.Join(",", words.Take(8))).Append('\n');
            sb.Append("\tdc.w\t").Append(string.Join(",", words.Skip(8))).Append('\n');
            sb.Append($"{name}_screen:\t; 32000 bytes\n");
            for (int offset = 0; offset < screen.Data.Length; offset += 4 * options.ValuesPerLine)
            {
                int count = Math.Min(options.ValuesPerLine, (screen.Data.Length - offset) / 4);
                sb.Append("\tdc.l\t").Append(string.Join(",", Enumerable.Range(0, count).Select(k =>
                {
                    int o = offset + k * 4;
                    return $"${screen.Data[o]:X2}{screen.Data[o + 1]:X2}{screen.Data[o + 2]:X2}{screen.Data[o + 3]:X2}";
                }))).Append('\n');
            }
            return sb.ToString();
        }
    }
}
