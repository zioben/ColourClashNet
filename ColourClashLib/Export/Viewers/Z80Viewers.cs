using System.Text;

namespace ColourClashNet.Export.Viewers
{
    /// <summary>
    /// ZX Spectrum and Amstrad CPC viewers: sjasmplus sources that include the data sources, and BASIC loaders.
    /// </summary>
    public static class Z80Viewers
    {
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

        /// <summary>
        /// ZX BASIC loader as text: <c>LOAD "name" SCREEN$</c> of the screen saved with <see cref="Z80Export.ToTap"/>.
        /// <para/>An empty name loads the next screen on the tape, whatever its name.
        /// </summary>
        public static string ToBasicLoader(this ZxScreen screen, string tapeName, int border)
            => $"10 BORDER {Math.Max(0, border) & 7}: LOAD \"{tapeName}\" SCREEN$ : PAUSE 0\n";

        /// <summary>
        /// The same loader as a tape (<c>.tap</c>): a BASIC program that starts at line 10.
        /// <para/>The screen must follow it on the tape; with a name, the loader skips every file with another name or
        /// type, so a loader with the same name as the screen, alone on the tape, keeps printing its own header.
        /// </summary>
        public static byte[] ToBasicLoaderTap(this ZxScreen screen, string loaderName, string tapeName, int border)
        {
            // Tokens: BORDER, LOAD, SCREEN$, PAUSE; every number is followed by 0x0E and its 5 byte integer form
            static IEnumerable<byte> Number(int value) => Encoding.ASCII.GetBytes(value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Concat(new byte[] { 0x0E, 0x00, 0x00, (byte)value, (byte)(value >> 8), 0x00 });
            var line = new List<byte> { 0xE7 };
            line.AddRange(Number(Math.Max(0, border) & 7));
            line.Add((byte)':');
            line.Add(0xEF);
            line.AddRange(Encoding.ASCII.GetBytes($"\"{tapeName}\""));
            line.Add(0xAA);
            line.Add((byte)':');
            line.Add(0xF2);
            line.AddRange(Number(0));
            line.Add(0x0D);
            var program = new List<byte> { 0x00, 10, (byte)line.Count, (byte)(line.Count >> 8) };
            program.AddRange(line);
            return Z80Export.TapFile(loaderName, 0, program.ToArray(), 10, program.Count);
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

        /// <summary>Name of the BASIC loader on the disk of the CPC BASIC viewer: <c>RUN"DISC</c> starts it.</summary>
        public const string CpcLoaderFile = "DISC.BAS";

        /// <summary>Name of the screen file on the disk of the CPC BASIC viewer.</summary>
        public const string CpcScreenFile = "SCREEN.SCR";

        /// <summary>
        /// Disk image (<c>.dsk</c>) of the CPC BASIC viewer: the loader as an ASCII file <see cref="CpcLoaderFile"/>
        /// (started by <c>RUN"DISC</c>), then the screen with its AMSDOS header as <see cref="CpcScreenFile"/>.
        /// </summary>
        /// <param name="border">Border firmware color, -1 = the border of the screen</param>
        public static byte[] ToBasicViewerDisk(this CpcScreen screen, int border = -1)
        {
            var listing = screen.ToBasicLoader(CpcScreenFile, border).Replace("\n", "\r\n");
            var loader = Encoding.ASCII.GetBytes(listing).Append((byte)0x1A).ToArray();
            return CpcDisk.Build(new[] { (CpcLoaderFile, loader), (CpcScreenFile, screen.ToAmsdosScr(CpcScreenFile)) });
        }

        /// <summary>
        /// Locomotive BASIC loader of the <c>.scr</c> file: mode, inks, border, then <c>LOAD</c> at &amp;C000.
        /// </summary>
        /// <param name="border">Border firmware color, -1 = the border of the screen</param>
        public static string ToBasicLoader(this CpcScreen screen, string scrFile, int border = -1)
        {
            var sb = new StringBuilder();
            sb.Append($"10 MODE {screen.Mode}:BORDER {(border >= 0 ? border : screen.Border)}\n");
            sb.Append("20 ").Append(string.Join(":", screen.Inks.Select((ink, pen) => $"INK {pen},{ink}"))).Append('\n');
            sb.Append($"30 LOAD\"{Path.GetFileName(scrFile).ToUpperInvariant()}\",&C000\n");
            sb.Append("40 CALL &BB18\n");
            return sb.ToString();
        }
    }
}
