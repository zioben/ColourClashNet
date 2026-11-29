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

        /// <summary>
        /// Separate sjasmplus viewer: copies the screen to $4000, sets the border and waits; writes a <c>.sna</c> snapshot.
        /// </summary>
        public static string ToSjasmViewer(this ZxScreen screen, string name, string dataFile, string snapshotFile, int border)
        {
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}: assemble with  sjasmplus {Path.GetFileNameWithoutExtension(snapshotFile)}-viewer.asm\n");
            sb.Append($"; it writes {snapshotFile}, a 48K snapshot that starts the viewer.\n\n");
            sb.Append("\tDEVICE ZXSPECTRUM48\n\n\tORG #8000\n");
            sb.Append($"start:\n\tld a,{Math.Max(0, border) & 7}\n\tout (#fe),a\t\t; border\n");
            sb.Append($"\tld hl,{name}_bitmap\n\tld de,#4000\n\tld bc,6912\n\tldir\t\t\t; bitmap and attributes\n");
            sb.Append(".loop:\n\tjr .loop\n\n");
            sb.Append($"\tINCLUDE \"{dataFile}\"\n\n");
            sb.Append($"\tSAVESNA \"{snapshotFile}\",start\n");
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

        /// <summary>
        /// Separate sjasmplus viewer (firmware calls: SCR SET MODE, SCR SET INK, SCR SET BORDER), loaded at &amp;4000;
        /// writes the binary with <c>SAVEBIN</c>, to be run with <c>MEMORY &amp;3FFF: LOAD "NAME.BIN",&amp;4000: CALL &amp;4000</c>.
        /// </summary>
        public static string ToSjasmViewer(this CpcScreen screen, string name, string dataFile, string binaryFile)
        {
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}: assemble with  sjasmplus, then put {binaryFile} on a disk\n");
            sb.Append($"; (with an AMSDOS header) and run  MEMORY &3FFF: LOAD \"{Path.GetFileName(binaryFile).ToUpperInvariant()}\",&4000: CALL &4000\n\n");
            sb.Append("\tDEVICE NOSLOT64K\n\n\tORG #4000\n");
            sb.Append($"start:\n\tld a,({name}_mode)\n\tcall #BC0E\t\t; SCR SET MODE\n");
            sb.Append($"\tld hl,{name}_inks\n\txor a\n");
            sb.Append($".inks:\n\tld b,(hl)\n\tld c,b\n\tpush af\n\tpush hl\n\tcall #BC32\t\t; SCR SET INK: pen A, colors B and C\n\tpop hl\n\tpop af\n\tinc hl\n\tinc a\n\tcp {screen.PenCount}\n\tjr nz,.inks\n");
            sb.Append($"\tld a,({name}_border)\n\tld b,a\n\tld c,a\n\tcall #BC38\t\t; SCR SET BORDER\n");
            sb.Append($"\tld hl,{name}_screen\n\tld de,#C000\n\tld bc,#4000\n\tldir\n");
            sb.Append(".loop:\n\tjr .loop\n\n");
            sb.Append($"\tINCLUDE \"{dataFile}\"\n\n");
            sb.Append($"\tSAVEBIN \"{binaryFile}\",start,$-start\n");
            return sb.ToString();
        }

        /// <summary>
        /// Locomotive BASIC loader of the <c>.scr</c> file: mode, inks, border, then <c>LOAD</c> at &amp;C000.
        /// </summary>
        public static string ToBasicLoader(this CpcScreen screen, string scrFile)
        {
            var sb = new StringBuilder();
            sb.Append($"10 MODE {screen.Mode}:BORDER {screen.Border}\n");
            sb.Append("20 ").Append(string.Join(":", screen.Inks.Select((ink, pen) => $"INK {pen},{ink}"))).Append('\n');
            sb.Append($"30 LOAD\"{Path.GetFileName(scrFile).ToUpperInvariant()}\",&C000\n");
            sb.Append("40 CALL &BB18\n");
            return sb.ToString();
        }

        #endregion
    }
}
