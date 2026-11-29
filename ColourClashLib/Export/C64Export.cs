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
        /// ACME data source of a text screen: <c>name_screen</c> (screen codes), <c>name_color</c>, <c>name_background</c>.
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
            return sb.ToString();
        }

        /// <summary>Screen codes, colors and background of a text screen.</summary>
        static (byte[] Codes, byte[] Colors, byte Background) TextBytes(TextScreen screen)
        {
            var data = screen.ToC64Screen();
            int n = screen.Columns * screen.Rows;
            return (data[..n], data[n..(2 * n)], data[^1]);
        }

        // BASIC line "10 SYS2061" at $0801: the viewer code starts at $080D
        const string BasicStub = "\t!byte $0b,$08,$0a,$00,$9e,$32,$30,$36,$31,$00,$00,$00\t; 10 SYS2061\n";

        /// <summary>
        /// Separate ACME viewer of a bitmap: BASIC stub, copy of screen and color RAM, VIC registers, endless loop;
        /// the data source is included at $2000 so the bitmap is already in place.
        /// </summary>
        public static string ToAcmeViewer(this C64Bitmap bitmap, string name, string dataFile, string prgFile, int border)
        {
            if (!bitmap.IsFullScreen)
                throw new ArgumentException("the C64 viewer shows a 320x200 bitmap");
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}: assemble with  acme {Path.GetFileNameWithoutExtension(prgFile)}.asm\n");
            sb.Append("; then LOAD and RUN the program.\n\n");
            sb.Append($"\t!to \"{prgFile}\", cbm\n\n\t* = $0801\n").Append(BasicStub).Append("\n\t* = $080d\n");
            sb.Append($"start\tlda #{Math.Max(0, border) & 15}\n\tsta $d020\t; border\n");
            sb.Append($"\tlda {name}_background\n\tsta $d021\t; background\n");
            sb.Append("\tldx #0\ncopy");
            for (int page = 0; page < 4; page++)
                sb.Append($"\tlda {name}_screen+${page * 0x100:x3},x\n\tsta ${0x0400 + page * 0x100:x4},x\n");
            for (int page = 0; page < 4; page++)
                sb.Append($"\tlda {name}_color+${page * 0x100:x3},x\n\tsta ${0xD800 + page * 0x100:x4},x\n");
            sb.Append("\tinx\n\tbne copy\n");
            sb.Append("\tlda #$3b\n\tsta $d011\t; bitmap mode on\n");
            sb.Append($"\tlda #${(bitmap.Mode == C64BitmapMode.Multicolor ? 0x18 : 0x08):x2}\n\tsta $d016\t; {(bitmap.Mode == C64BitmapMode.Multicolor ? "multicolor" : "hires")}\n");
            sb.Append("\tlda #$18\n\tsta $d018\t; screen $0400, bitmap $2000\n");
            sb.Append("loop\tjmp loop\n\n\t* = $2000\n");
            sb.Append($"\t!source \"{dataFile}\"\n");
            return sb.ToString();
        }

        /// <summary>
        /// Separate ACME viewer of a text screen: copies the screen codes and colors, selects the character set.
        /// </summary>
        public static string ToAcmeViewer(this TextScreen screen, string name, string dataFile, string prgFile, int border)
        {
            if (screen.Columns != 40 || screen.Rows != 25)
                throw new ArgumentException("the C64 viewer shows a 40x25 text screen");
            bool lower = screen.CharacterSet.Name == nameof(BuiltInCharacterSet.PetsciiLower);
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}: assemble with  acme {Path.GetFileNameWithoutExtension(prgFile)}.asm\n\n");
            sb.Append($"\t!to \"{prgFile}\", cbm\n\n\t* = $0801\n").Append(BasicStub).Append("\n\t* = $080d\n");
            sb.Append($"start\tlda #{Math.Max(0, border) & 15}\n\tsta $d020\t; border\n");
            sb.Append($"\tlda {name}_background\n\tsta $d021\t; background\n");
            sb.Append("\tldx #0\ncopy");
            for (int page = 0; page < 4; page++)
                sb.Append($"\tlda {name}_screen+${page * 0x100:x3},x\n\tsta ${0x0400 + page * 0x100:x4},x\n");
            for (int page = 0; page < 4; page++)
                sb.Append($"\tlda {name}_color+${page * 0x100:x3},x\n\tsta ${0xD800 + page * 0x100:x4},x\n");
            sb.Append("\tinx\n\tbne copy\n");
            sb.Append($"\tlda #${(lower ? 0x17 : 0x15):x2}\n\tsta $d018\t; {(lower ? "lower / upper case" : "upper case / graphics")} characters\n");
            sb.Append("loop\tjmp loop\n\n");
            sb.Append($"\t!source \"{dataFile}\"\n");
            return sb.ToString();
        }

        #endregion

        #region BASIC

        /// <summary>
        /// BASIC loader of the binary made by <see cref="ToLoaderBinary"/>: loads it, switches the VIC to bank 1,
        /// copies the color RAM, waits for a key and restores the text screen.
        /// </summary>
        /// <param name="fileName">Name of the binary on the disk (<c>LOAD "NAME",8,1</c>)</param>
        public static string ToBasicLoader(this C64Bitmap bitmap, string fileName, int border)
        {
            bool multicolor = bitmap.Mode == C64BitmapMode.Multicolor;
            var lines = new List<string>
            {
                $"10 IF A=0 THEN A=1:LOAD\"{fileName.ToUpperInvariant()}\",8,1",
                $"20 POKE 53280,{Math.Max(0, border) & 15}:POKE 53281,PEEK(33576)",
                "30 POKE 56576,(PEEK(56576)AND252)OR2",
                $"40 POKE 53272,120:POKE 53265,59:POKE 53270,{(multicolor ? 216 : 200)}",
            };
            if (multicolor)
                lines.Add("50 FOR I=0 TO 999:POKE 55296+I,PEEK(32576+I):NEXT");
            lines.Add("60 GET K$:IF K$=\"\" THEN 60");
            lines.Add("70 POKE 53265,27:POKE 53270,200:POKE 53272,21:POKE 56576,(PEEK(56576)AND252)OR3");
            return string.Join("\n", lines) + "\n";
        }

        /// <summary>
        /// BASIC program with the text screen in DATA lines: READ / POKE into the screen and color RAM.
        /// </summary>
        public static string ToBasicData(this TextScreen screen, int border)
        {
            if (screen.Columns != 40 || screen.Rows != 25)
                throw new ArgumentException("the C64 BASIC program shows a 40x25 text screen");
            var (codes, colors, background) = TextBytes(screen);
            bool lower = screen.CharacterSet.Name == nameof(BuiltInCharacterSet.PetsciiLower);
            var lines = new List<string>
            {
                $"10 POKE 53280,{Math.Max(0, border) & 15}:POKE 53281,{background}:POKE 53272,{(lower ? 23 : 21)}",
                "20 FOR I=0 TO 999:READ A:POKE 1024+I,A:NEXT",
                "30 FOR I=0 TO 999:READ A:POKE 55296+I,A:NEXT",
                "40 GET K$:IF K$=\"\" THEN 40",
                "50 END",
            };
            var data = codes.Concat(colors).ToArray();
            int line = 100;
            for (int i = 0; i < data.Length; i += 16, line += 10)
                lines.Add($"{line} DATA " + string.Join(",", data.Skip(i).Take(16)));
            return string.Join("\n", lines) + "\n";
        }

        #endregion
    }

    /// <summary>
    /// Commodore BASIC V2 tokenizer: turns a listing into a <c>.prg</c> loadable at $0801.
    /// </summary>
    public static class C64Basic
    {
        // Keywords and their tokens; longer keywords first where one is the start of another
        static readonly (string Keyword, byte Token)[] keywords =
        {
            ("END", 0x80), ("FOR", 0x81), ("NEXT", 0x82), ("DATA", 0x83), ("INPUT#", 0x84), ("INPUT", 0x85), ("DIM", 0x86),
            ("READ", 0x87), ("LET", 0x88), ("GOTO", 0x89), ("RUN", 0x8A), ("IF", 0x8B), ("RESTORE", 0x8C), ("GOSUB", 0x8D),
            ("RETURN", 0x8E), ("REM", 0x8F), ("STOP", 0x90), ("ON", 0x91), ("WAIT", 0x92), ("LOAD", 0x93), ("SAVE", 0x94),
            ("VERIFY", 0x95), ("DEF", 0x96), ("POKE", 0x97), ("PRINT#", 0x98), ("PRINT", 0x99), ("CONT", 0x9A), ("LIST", 0x9B),
            ("CLR", 0x9C), ("CMD", 0x9D), ("SYS", 0x9E), ("OPEN", 0x9F), ("CLOSE", 0xA0), ("GET", 0xA1), ("NEW", 0xA2),
            ("TAB(", 0xA3), ("TO", 0xA4), ("FN", 0xA5), ("SPC(", 0xA6), ("THEN", 0xA7), ("NOT", 0xA8), ("STEP", 0xA9),
            ("+", 0xAA), ("-", 0xAB), ("*", 0xAC), ("/", 0xAD), ("^", 0xAE), ("AND", 0xAF), ("OR", 0xB0), (">", 0xB1),
            ("=", 0xB2), ("<", 0xB3), ("SGN", 0xB4), ("INT", 0xB5), ("ABS", 0xB6), ("USR", 0xB7), ("FRE", 0xB8), ("POS", 0xB9),
            ("SQR", 0xBA), ("RND", 0xBB), ("LOG", 0xBC), ("EXP", 0xBD), ("COS", 0xBE), ("SIN", 0xBF), ("TAN", 0xC0),
            ("ATN", 0xC1), ("PEEK", 0xC2), ("LEN", 0xC3), ("STR$", 0xC4), ("VAL", 0xC5), ("ASC", 0xC6), ("CHR$", 0xC7),
            ("LEFT$", 0xC8), ("RIGHT$", 0xC9), ("MID$", 0xCA), ("GO", 0xCB),
        };

        /// <summary>
        /// Tokenizes a listing (one numbered line per text line, upper case keywords) into a program at $0801.
        /// Text inside quotes and after DATA / REM is not tokenized, as the C64 editor does.
        /// </summary>
        /// <exception cref="ArgumentException">A line without number.</exception>
        public static byte[] Tokenize(string listing)
        {
            const int start = 0x0801;
            var program = new List<byte> { start & 0xFF, start >> 8 };
            foreach (var rawLine in listing.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var line = rawLine.Trim();
                int digits = 0;
                while (digits < line.Length && char.IsAsciiDigit(line[digits]))
                    digits++;
                if (digits == 0)
                    throw new ArgumentException($"BASIC line without number: {line}");
                int number = int.Parse(line[..digits], CultureInfo.InvariantCulture);
                var body = Encode(line[digits..].TrimStart());
                int next = start + program.Count - 2 + 4 + body.Count + 1;
                program.Add((byte)(next & 0xFF));
                program.Add((byte)(next >> 8));
                program.Add((byte)(number & 0xFF));
                program.Add((byte)(number >> 8));
                program.AddRange(body);
                program.Add(0);
            }
            program.Add(0);
            program.Add(0);
            return program.ToArray();
        }

        static List<byte> Encode(string text)
        {
            var bytes = new List<byte>();
            // After DATA the text stays as typed up to the next ':' (outside quotes), after REM up to the end of the line
            bool quote = false, data = false, remark = false;
            int i = 0;
            while (i < text.Length)
            {
                char c = text[i];
                if (c == '"')
                    quote = !quote;
                if (!quote && !data && !remark)
                {
                    var match = keywords.FirstOrDefault(k => string.CompareOrdinal(text, i, k.Keyword, 0, k.Keyword.Length) == 0);
                    if (match.Keyword != null)
                    {
                        bytes.Add(match.Token);
                        i += match.Keyword.Length;
                        data = match.Keyword == "DATA";
                        remark = match.Keyword == "REM";
                        continue;
                    }
                }
                if (data && c == ':' && !quote)
                    data = false;
                bytes.Add((byte)c);
                i++;
            }
            return bytes;
        }
    }
}
