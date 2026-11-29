using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// ZX Spectrum and Amstrad CPC exports: screen files (<c>.scr</c>), sjasmplus data sources and separate viewers.
    /// </summary>
    public static class Z80Export
    {
        #region ZX Spectrum

        /// <summary>The standard 6912 byte <c>.scr</c> file: bitmap then attributes.</summary>
        public static byte[] ToScr(this ZxScreen screen) => screen.Bitmap.Concat(screen.Attributes).ToArray();

        /// <summary>
        /// Tape file (<c>.tap</c>) with the screen as a CODE block (16384, 6912), loadable with <c>LOAD "name" SCREEN$</c>.
        /// </summary>
        /// <param name="tapeName">Name of the block on the tape (at most 10 characters)</param>
        public static byte[] ToTap(this ZxScreen screen, string tapeName)
            => TapFile(tapeName, 3, screen.ToScr(), 16384, 32768);

        /// <summary>
        /// One file on a tape: header block (type, name, length, two parameters) and data block, each with its checksum.
        /// </summary>
        /// <param name="tapeName">Name, padded or cut to 10 characters</param>
        /// <param name="type">0 program, 3 code</param>
        /// <param name="data">Content</param>
        /// <param name="parameter1">Code: start address; program: autostart line</param>
        /// <param name="parameter2">Code: 32768; program: length of the program without variables</param>
        public static byte[] TapFile(string tapeName, byte type, byte[] data, int parameter1, int parameter2)
        {
            var header = new List<byte> { 0x00, type };
            var name = (tapeName.Length > 10 ? tapeName[..10] : tapeName).PadRight(10);
            header.AddRange(name.Select(c => c < 128 ? (byte)c : (byte)'?'));
            header.AddRange(new[] { (byte)data.Length, (byte)(data.Length >> 8), (byte)parameter1, (byte)(parameter1 >> 8), (byte)parameter2, (byte)(parameter2 >> 8) });
            var body = new List<byte> { 0xFF };
            body.AddRange(data);
            var tape = new List<byte>();
            foreach (var block in new[] { header, body })
            {
                byte checksum = 0;
                foreach (var b in block)
                    checksum ^= b;
                int length = block.Count + 1;
                tape.Add((byte)length);
                tape.Add((byte)(length >> 8));
                tape.AddRange(block);
                tape.Add(checksum);
            }
            return tape.ToArray();
        }

        /// <summary>Tape name of a file: the file name without extension, at most 10 characters.</summary>
        public static string TapeName(string fileName)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            return name.Length > 10 ? name[..10] : name;
        }

        /// <summary>Description of a ZX screen.</summary>
        public static ExportMetadata Describe(this ZxScreen screen, ExportOptions options, string format)
        {
            var metadata = C64Export.Common(options, "ZX Spectrum", format)
                .Add("width", 256)
                .Add("height", 192)
                .Add("bitmap", "6144 bytes at $4000, line y at ((y & $C0) << 5) | ((y & 7) << 8) | ((y & $38) << 2)")
                .Add("attributes", "768 bytes at $5800, one per 8x8 cell: flash bit 7, bright bit 6, paper bits 3-5, ink bits 0-2")
                .Add("colors", "0 black, 1 blue, 2 red, 3 magenta, 4 green, 5 cyan, 6 yellow, 7 white");
            foreach (var warning in screen.Warnings)
                metadata.Add("warning", warning);
            return metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        /// <summary>sjasmplus data source: <c>name_bitmap</c> followed by <c>name_attributes</c>.</summary>
        public static string ToSjasm(this ZxScreen screen, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var sb = new StringBuilder(metadata?.ToText("; ") ?? "");
            sb.Append($"\n{name}_bitmap:\t; 6144 bytes, Spectrum screen order\n");
            C64Export.AppendBytes(sb, screen.Bitmap, options.ValuesPerLine, "db");
            sb.Append($"{name}_attributes:\t; 768 bytes\n");
            C64Export.AppendBytes(sb, screen.Attributes, options.ValuesPerLine, "db");
            return sb.ToString();
        }

        #endregion

        #region Amstrad CPC

        /// <summary>The 16 KB screen memory, without header.</summary>
        public static byte[] ToRaw(this CpcScreen screen) => (byte[])screen.Data.Clone();

        /// <summary>
        /// The screen memory with the 128 byte AMSDOS header (binary file loaded at &amp;C000), as written by
        /// <c>SAVE "NAME.SCR",B,&amp;C000,&amp;4000</c>.
        /// </summary>
        public static byte[] ToAmsdosScr(this CpcScreen screen, string fileName)
            => AmsdosHeader(fileName, 0xC000, screen.Data.Length, 0).Concat(screen.Data).ToArray();

        /// <summary>
        /// AMSDOS header of a binary file: user 0, name 8.3, type 2, load address, lengths, entry, checksum of bytes 0-66.
        /// </summary>
        public static byte[] AmsdosHeader(string fileName, int loadAddress, int length, int entryAddress)
        {
            var header = new byte[128];
            var baseName = Path.GetFileNameWithoutExtension(fileName).ToUpperInvariant();
            var extension = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
            for (int i = 0; i < 8; i++)
                header[1 + i] = (byte)(i < baseName.Length && baseName[i] < 128 ? baseName[i] : ' ');
            for (int i = 0; i < 3; i++)
                header[9 + i] = (byte)(i < extension.Length && extension[i] < 128 ? extension[i] : ' ');
            header[18] = 2;                         // binary
            header[19] = (byte)length;              // data length
            header[20] = (byte)(length >> 8);
            header[21] = (byte)loadAddress;         // load address
            header[22] = (byte)(loadAddress >> 8);
            header[23] = 0xFF;                      // first block
            header[24] = (byte)length;              // logical length
            header[25] = (byte)(length >> 8);
            header[26] = (byte)entryAddress;        // entry address
            header[27] = (byte)(entryAddress >> 8);
            header[64] = (byte)length;              // real length, 24 bits
            header[65] = (byte)(length >> 8);
            header[66] = (byte)(length >> 16);
            int checksum = header.Take(67).Sum(b => b);
            header[67] = (byte)checksum;
            header[68] = (byte)(checksum >> 8);
            return header;
        }

        /// <summary>Description of a CPC screen.</summary>
        public static ExportMetadata Describe(this CpcScreen screen, ExportOptions options, string format)
        {
            var metadata = C64Export.Common(options, "Amstrad CPC", format)
                .Add("mode", $"{screen.Mode}: {screen.Width}x{screen.Height}, {screen.PenCount} pens")
                .Add("screen", "16384 bytes at &C000, line y at (y mod 8) * &800 + (y div 8) * 80")
                .Add("inks", string.Join(" ", screen.Inks.Select((ink, pen) => $"{pen}:{ink}")) + " (pen:firmware color)")
                .Add("hardwareInks", string.Join(" ", screen.Inks.Select(ink => $"&{CpcScreen.HardwareColor(ink):X2}")) + " (gate array values)")
                .Add("border", screen.Border);
            foreach (var warning in screen.Warnings)
                metadata.Add("warning", warning);
            return metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        /// <summary>sjasmplus data source: <c>name_inks</c> (firmware colors of the pens) and <c>name_screen</c> (16 KB).</summary>
        public static string ToSjasm(this CpcScreen screen, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var sb = new StringBuilder(metadata?.ToText("; ") ?? "");
            sb.Append($"\n{name}_mode:\tdb {screen.Mode}\n{name}_border:\tdb {screen.Border}\n");
            sb.Append($"{name}_inks:\t; firmware color of every pen\n");
            C64Export.AppendBytes(sb, screen.Inks.Select(i => (byte)i).ToArray(), options.ValuesPerLine, "db");
            sb.Append($"{name}_screen:\t; 16384 bytes for &C000\n");
            C64Export.AppendBytes(sb, screen.Data, options.ValuesPerLine, "db");
            return sb.ToString();
        }

        #endregion
    }
}
