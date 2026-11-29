using ColourClashNet.Color;
using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Amiga exports of an <see cref="AmigaPlanarImage"/>: raw bitplanes (<c>.bpl</c>, <c>.ibpl</c>), palette (<c>.pal</c>),
    /// IFF ILBM, AsmOne data source and a separate AsmOne viewer.
    /// </summary>
    public static class AmigaExport
    {
        /// <summary>Row alignment in bits of a fetch mode.</summary>
        public static int AlignmentBits(AgaFetchMode fetch) => fetch switch { AgaFetchMode.X2 => 32, AgaFetchMode.X4 => 64, _ => 16 };

        #region Raw

        /// <summary>
        /// The bitplanes as one block: sequential (plane 0, plane 1 ...) or interleaved (row 0 of every plane, row 1 ...).
        /// </summary>
        public static byte[] ToRawPlanes(this AmigaPlanarImage image, bool interleaved, int alignmentBits = 16)
        {
            var planes = image.GetPlanes(alignmentBits);
            int bytesPerRow = image.BytesPerRow(alignmentBits);
            var result = new byte[planes.Length * planes[0].Length];
            int offset = 0;
            if (interleaved)
            {
                for (int y = 0; y < image.Height; y++)
                    foreach (var plane in planes)
                    {
                        Array.Copy(plane, y * bytesPerRow, result, offset, bytesPerRow);
                        offset += bytesPerRow;
                    }
            }
            else
            {
                foreach (var plane in planes)
                {
                    plane.CopyTo(result, offset);
                    offset += plane.Length;
                }
            }
            return result;
        }

        /// <summary>
        /// 12 bit color word <c>$0RGB</c> (the low 4 bits of every channel are dropped).
        /// </summary>
        public static int Color12(int rgb) => ((rgb.ToR() >> 4) << 8) | ((rgb.ToG() >> 4) << 4) | (rgb.ToB() >> 4);

        /// <summary>
        /// Palette file: 12 bit (big endian word <c>$0RGB</c> per color) or 24 bit (3 bytes R, G, B per color).
        /// With line palettes every group follows the previous one.
        /// </summary>
        public static byte[] ToPaletteFile(this AmigaPlanarImage image, int paletteBits)
        {
            var bytes = new List<byte>();
            foreach (var palette in image.LinePalettes ?? new[] { image.Palette })
                foreach (int rgb in palette)
                {
                    if (paletteBits == 12)
                    {
                        int word = Color12(rgb);
                        bytes.Add((byte)(word >> 8));
                        bytes.Add((byte)word);
                    }
                    else
                    {
                        bytes.Add((byte)rgb.ToR());
                        bytes.Add((byte)rgb.ToG());
                        bytes.Add((byte)rgb.ToB());
                    }
                }
            return bytes.ToArray();
        }

        /// <summary>
        /// Description of the planar data, for the <c>.txt</c> files and the source headers.
        /// </summary>
        public static ExportMetadata Describe(this AmigaPlanarImage image, ExportOptions options, string format, bool interleaved, int alignmentBits)
        {
            int bytesPerRow = image.BytesPerRow(alignmentBits);
            var metadata = new ExportMetadata();
            if (!string.IsNullOrEmpty(options.Source))
                metadata.Add("source", options.Source);
            if (!string.IsNullOrEmpty(options.Transformation))
                metadata.Add("transformation", options.Transformation);
            metadata.Add("platform", image.NeedsAga ? "Amiga AGA" : "Amiga OCS/ECS")
                .Add("format", format)
                .Add("mode", image.Mode)
                .Add("width", image.Width)
                .Add("height", image.Height)
                .Add("depth", image.Depth)
                .Add("bytesPerRow", bytesPerRow)
                .Add("rowAlignment", $"{alignmentBits} pixels")
                .Add("planeSize", bytesPerRow * image.Height)
                .Add("layout", interleaved ? $"interleaved: row 0 of planes 0-{image.Depth - 1}, then row 1 ...; modulo {(image.Depth - 1) * bytesPerRow}" : $"sequential: plane 0 to {image.Depth - 1}, {bytesPerRow * image.Height} bytes each")
                .Add("dataSize", bytesPerRow * image.Height * image.Depth);
            if (image.LinePalettes != null)
                metadata.Add("palettes", $"{image.LinePalettes.Count} palettes, one every {image.LinesPerPalette} lines, {image.LinePalettes.Max(p => p.Count)} colors each");
            else
                metadata.Add("palette", $"{image.Palette.Count} colors{(image.Mode == AmigaScreenMode.ExtraHalfBright ? " (+ 32 half-bright copies)" : image.Mode is AmigaScreenMode.Ham6 or AmigaScreenMode.Ham8 ? " (HAM base colors)" : "")}");
            metadata.Add("paletteFormat", options.PaletteBits == 12 ? "12 bit: big endian word $0RGB per color" : "24 bit: bytes R, G, B per color");
            for (int i = 0; i < image.Palette.Count && image.LinePalettes == null; i++)
                metadata.Add($"palette.{i}", options.PaletteBits == 12 ? $"${Color12(image.Palette[i]):X3}" : $"${image.Palette[i] & 0xFFFFFF:X6}");
            if (image.Mode is AmigaScreenMode.Ham6)
                metadata.Add("ham", "planes 4-5 control (00 base color, 01 blue, 10 red, 11 green), planes 0-3 data");
            if (image.Mode is AmigaScreenMode.Ham8)
                metadata.Add("ham", "planes 0-1 control (00 base color, 01 blue, 10 red, 11 green), planes 2-7 data");
            metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            return metadata;
        }

        #endregion

        #region IFF ILBM

        /// <summary>
        /// IFF ILBM file: BMHD, CMAP, CAMG (HAM, EHB, hires) and BODY (raw or ByteRun1), rows of 16 pixels.
        /// </summary>
        public static byte[] ToIlbm(this AmigaPlanarImage image, bool compress)
        {
            var bmhd = new List<byte>();
            Word(bmhd, image.Width);
            Word(bmhd, image.Height);
            Word(bmhd, 0);
            Word(bmhd, 0);
            bmhd.Add((byte)image.Depth);
            bmhd.Add(0);                        // masking: none
            bmhd.Add((byte)(compress ? 1 : 0)); // compression: ByteRun1
            bmhd.Add(0);                        // pad
            Word(bmhd, 0);                      // transparent color
            bmhd.Add(image.Hires ? (byte)22 : (byte)44); // x aspect (PAL lores 44:44, hires 22:44)
            bmhd.Add(44);                       // y aspect
            Word(bmhd, Math.Max(320, image.Width));
            Word(bmhd, Math.Max(200, image.Height));

            var cmap = new List<byte>();
            foreach (int rgb in image.Palette)
            {
                cmap.Add((byte)rgb.ToR());
                cmap.Add((byte)rgb.ToG());
                cmap.Add((byte)rgb.ToB());
            }

            int camgFlags = (image.Mode is AmigaScreenMode.Ham6 or AmigaScreenMode.Ham8 ? 0x0800 : 0)
                | (image.Mode == AmigaScreenMode.ExtraHalfBright ? 0x0080 : 0)
                | (image.Hires ? 0x8000 : 0)
                | (image.Height > 256 ? 0x0004 : 0);
            var camg = new List<byte>();
            Long(camg, camgFlags);

            var planes = image.GetPlanes(16);
            int bytesPerRow = image.BytesPerRow(16);
            var body = new List<byte>();
            var row = new byte[bytesPerRow];
            for (int y = 0; y < image.Height; y++)
                foreach (var plane in planes)
                {
                    Array.Copy(plane, y * bytesPerRow, row, 0, bytesPerRow);
                    if (compress)
                        body.AddRange(ByteRun1(row));
                    else
                        body.AddRange(row);
                }

            var form = new List<byte>();
            form.AddRange(Encoding.ASCII.GetBytes("ILBM"));
            Chunk(form, "BMHD", bmhd);
            Chunk(form, "CMAP", cmap);
            Chunk(form, "CAMG", camg);
            Chunk(form, "BODY", body);
            var file = new List<byte>();
            file.AddRange(Encoding.ASCII.GetBytes("FORM"));
            Long(file, form.Count);
            file.AddRange(form);
            return file.ToArray();
        }

        static void Word(List<byte> bytes, int value)
        {
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }

        static void Long(List<byte> bytes, int value)
        {
            Word(bytes, value >> 16);
            Word(bytes, value);
        }

        /// <summary>Appends a chunk (id, big endian length, data, pad byte to an even length).</summary>
        static void Chunk(List<byte> form, string id, List<byte> data)
        {
            form.AddRange(Encoding.ASCII.GetBytes(id));
            Long(form, data.Count);
            form.AddRange(data);
            if (data.Count % 2 != 0)
                form.Add(0);
        }

        /// <summary>
        /// ByteRun1 (PackBits) compression of one row: n in 0..127 = n + 1 literal bytes, n in -127..-1 = next byte repeated 1 - n times.
        /// </summary>
        public static byte[] ByteRun1(byte[] data)
        {
            var output = new List<byte>();
            int i = 0;
            while (i < data.Length)
            {
                int run = 1;
                while (i + run < data.Length && run < 128 && data[i + run] == data[i])
                    run++;
                if (run >= 2)
                {
                    output.Add((byte)(sbyte)(1 - run));
                    output.Add(data[i]);
                    i += run;
                    continue;
                }
                // Literal block up to the next run of at least 2 equal bytes
                int start = i, length = 0;
                while (i < data.Length && length < 128 && !(i + 1 < data.Length && data[i] == data[i + 1]))
                {
                    i++;
                    length++;
                }
                output.Add((byte)(length - 1));
                for (int k = start; k < start + length; k++)
                    output.Add(data[k]);
            }
            return output.ToArray();
        }

        /// <summary>Decompresses ByteRun1 data (used by the tests and to check a file).</summary>
        public static byte[] UnByteRun1(ReadOnlySpan<byte> data, int expectedLength)
        {
            var output = new List<byte>(expectedLength);
            int i = 0;
            while (i < data.Length && output.Count < expectedLength)
            {
                sbyte n = (sbyte)data[i++];
                if (n >= 0)
                {
                    for (int k = 0; k <= n; k++)
                        output.Add(data[i++]);
                }
                else if (n != -128)
                {
                    byte value = data[i++];
                    for (int k = 0; k < 1 - n; k++)
                        output.Add(value);
                }
            }
            return output.ToArray();
        }

        #endregion

        #region AsmOne

        /// <summary>
        /// AsmOne / AsmPro / Devpac data source: EQUs, the bitplanes in chip RAM aligned with CNOP for the fetch mode,
        /// and the palette (12 bit words, or 24 bit split in high and low nibbles for AGA).
        /// </summary>
        public static string ToAsmOne(this AmigaPlanarImage image, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            int alignmentBits = AlignmentBits(options.Fetch);
            int alignmentBytes = alignmentBits / 8;
            int bytesPerRow = image.BytesPerRow(alignmentBits);
            int fetched = (image.Width + 15) / 16 * 2;
            bool interleaved = options.Interleaved;
            string upper = name.ToUpperInvariant();
            var sb = new StringBuilder();
            sb.Append(metadata?.ToText("; ") ?? "");
            sb.Append($"\n{upper}_WIDTH\tEQU\t{image.Width}\n{upper}_HEIGHT\tEQU\t{image.Height}\n{upper}_DEPTH\tEQU\t{image.Depth}\n");
            sb.Append($"{upper}_BPR\tEQU\t{bytesPerRow}\t; bytes of a plane row\n");
            sb.Append($"{upper}_PLANE_STEP\tEQU\t{(interleaved ? bytesPerRow : bytesPerRow * image.Height)}\t; from a plane to the next one\n");
            sb.Append($"{upper}_MODULO\tEQU\t{(interleaved ? (image.Depth - 1) * bytesPerRow : 0) + bytesPerRow - fetched}\t; BPL1MOD / BPL2MOD for a 16 bit fetch\n");
            sb.Append($"{upper}_INTERLEAVED\tEQU\t{(interleaved ? 1 : 0)}\n");
            sb.Append($"{upper}_HAM\tEQU\t{(image.Mode is AmigaScreenMode.Ham6 or AmigaScreenMode.Ham8 ? 1 : 0)}\n\n");

            sb.Append($"\tSECTION\t{name}_gfx,DATA_C\n\n\tCNOP\t0,{alignmentBytes}\n{name}_bitplanes:\n");
            var data = image.ToRawPlanes(interleaved, alignmentBits);
            bool longs = alignmentBytes >= 4;
            int unit = longs ? 4 : 2;
            int planeSize = bytesPerRow * image.Height;
            // Sequential planes get one label each; interleaved data is a single block
            int segmentSize = interleaved ? data.Length : planeSize;
            for (int segment = 0; segment * segmentSize < data.Length; segment++)
            {
                if (!interleaved)
                    sb.Append($"{name}_plane{segment}:\n");
                int start = segment * segmentSize;
                for (int offset = start; offset < start + segmentSize; offset += unit * options.ValuesPerLine)
                {
                    int count = Math.Min(options.ValuesPerLine, (start + segmentSize - offset) / unit);
                    var values = Enumerable.Range(0, count).Select(k =>
                    {
                        int o = offset + k * unit;
                        return longs
                            ? $"${data[o]:X2}{data[o + 1]:X2}{data[o + 2]:X2}{data[o + 3]:X2}"
                            : $"${data[o]:X2}{data[o + 1]:X2}";
                    });
                    sb.Append($"\tdc.{(longs ? "l" : "w")}\t").Append(string.Join(",", values)).Append('\n');
                }
            }

            sb.Append($"\n\tSECTION\t{name}_colors,DATA\n\n");
            var palettes = image.LinePalettes ?? new[] { image.Palette };
            for (int p = 0; p < palettes.Count; p++)
            {
                string label = image.LinePalettes == null ? $"{name}_palette" : $"{name}_palette{p}";
                if (options.PaletteBits == 12)
                {
                    sb.Append($"{label}:\t; $0RGB\n");
                    AppendWords(sb, palettes[p].Select(Color12), options.ValuesPerLine);
                }
                else
                {
                    sb.Append($"{label}_hi:\t; AGA: high nibbles $0RGB (BPLCON3 LOCT = 0)\n");
                    AppendWords(sb, palettes[p].Select(Color12), options.ValuesPerLine);
                    sb.Append($"{label}_lo:\t; AGA: low nibbles $0rgb (BPLCON3 LOCT = 1)\n");
                    AppendWords(sb, palettes[p].Select(c => ((c.ToR() & 15) << 8) | ((c.ToG() & 15) << 4) | (c.ToB() & 15)), options.ValuesPerLine);
                }
            }
            if (image.LinePalettes != null)
                sb.Append($"{upper}_LINES_PER_PALETTE\tEQU\t{image.LinesPerPalette}\n");
            return sb.ToString();
        }

        static void AppendWords(StringBuilder sb, IEnumerable<int> words, int perLine)
        {
            var list = words.ToList();
            for (int i = 0; i < list.Count; i += perLine)
                sb.Append("\tdc.w\t").Append(string.Join(",", list.Skip(i).Take(perLine).Select(w => $"${w:X3}"))).Append('\n');
        }

        /// <summary>
        /// Separate AsmOne viewer that includes the data source: takes over the display with a copper list
        /// (bitplane pointers, palette, line palettes) until the left mouse button, then restores the system copper list.
        /// <para/>
        /// OCS/ECS lores PAL only: up to 5 planes, EHB or HAM6, at most 320x256.
        /// </summary>
        /// <param name="dataFile">File name of the data source (from <see cref="ToAsmOne"/>, 16 bit fetch)</param>
        /// <exception cref="ArgumentException">The image needs AGA, hires or more than 256 lines.</exception>
        public static string ToAsmOneViewer(this AmigaPlanarImage image, string name, string dataFile)
        {
            if (image.NeedsAga || (image.Depth > 5 && image.Mode == AmigaScreenMode.Normal))
                throw new ArgumentException("the AsmOne viewer supports OCS/ECS images only (up to 32 colors, EHB, HAM6)");
            if (image.Width > 320 || image.Height > 256)
                throw new ArgumentException($"the AsmOne viewer shows lores PAL images up to 320x256, the image is {image.Width}x{image.Height}");
            string upper = name.ToUpperInvariant();
            int fetchWords = (image.Width + 15) / 16;
            int ddfStop = 0x38 + (fetchWords - 1) * 8;
            int diwStop = (((0x2C + image.Height) & 0xFF) << 8) | ((0x81 + fetchWords * 16) & 0xFF);
            int bplcon0 = (image.Depth << 12) | 0x0200 | (image.Mode == AmigaScreenMode.Ham6 ? 0x0800 : 0);
            int colors = image.Mode switch { AmigaScreenMode.Ham6 => 16, AmigaScreenMode.ExtraHalfBright => 32, _ => 1 << image.Depth };
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}\n");
            sb.Append($"; OCS/ECS, lores PAL, {image.Width}x{image.Height}, {image.Depth} planes, {image.Mode}\n");
            sb.Append("; Assemble with AsmOne / AsmPro / Devpac and run: the left mouse button quits.\n\n");
            sb.Append($"\tINCLUDE\t\"{dataFile}\"\n\n");
            sb.Append("\tSECTION\tviewer_code,CODE\n\n");
            sb.Append("start:\n");
            sb.Append("\tmovem.l\td0-d7/a0-a6,-(sp)\n");
            sb.Append("\tmove.l\t4.w,a6\n");
            sb.Append("\tjsr\t-132(a6)\t\t; Forbid\n");
            sb.Append("\tlea\t$dff000,a5\n");
            sb.Append("\tlea\tcop_planes,a0\t\t; bitplane pointers in the copper list\n");
            sb.Append($"\tmove.l\t#{name}_bitplanes,d0\n");
            sb.Append($"\tmoveq\t#{upper}_DEPTH-1,d1\n");
            sb.Append(".planes:\n\tswap\td0\n\tmove.w\td0,2(a0)\n\tswap\td0\n\tmove.w\td0,6(a0)\n");
            sb.Append($"\tadd.l\t#{upper}_PLANE_STEP,d0\n\taddq.l\t#8,a0\n\tdbf\td1,.planes\n");
            sb.Append("\tmove.w\t#$0020,$96(a5)\t\t; DMACON: sprites off\n");
            sb.Append("\tmove.l\t#copper,$80(a5)\t\t; COP1LC\n");
            sb.Append("\tmove.w\td0,$88(a5)\t\t; COPJMP1\n");
            sb.Append("\tmove.w\t#$8380,$96(a5)\t\t; DMACON: bitplanes and copper on\n");
            sb.Append(".wait:\n\tbtst\t#6,$bfe001\t\t; left mouse button\n\tbne.s\t.wait\n");
            sb.Append("\tlea\tgfxname(pc),a1\n\tmoveq\t#0,d0\n\tjsr\t-552(a6)\t\t; OpenLibrary\n");
            sb.Append("\tmove.l\td0,a1\n\tmove.l\t38(a1),$80(a5)\t\t; system copper list (gb_copinit)\n");
            sb.Append("\tmove.w\td0,$88(a5)\t\t; COPJMP1\n");
            sb.Append("\tmove.w\t#$8020,$96(a5)\t\t; sprites on\n");
            sb.Append("\tjsr\t-414(a6)\t\t; CloseLibrary\n");
            sb.Append("\tjsr\t-138(a6)\t\t; Permit\n");
            sb.Append("\tmovem.l\t(sp)+,d0-d7/a0-a6\n\tmoveq\t#0,d0\n\trts\n\n");
            sb.Append("gfxname:\tdc.b\t\"graphics.library\",0\n\tEVEN\n\n");
            sb.Append("\tSECTION\tviewer_copper,DATA_C\n\n");
            sb.Append("copper:\n");
            sb.Append($"\tdc.w\t$008e,$2c81,$0090,${diwStop:x4}\t; DIWSTRT, DIWSTOP\n");
            sb.Append($"\tdc.w\t$0092,$0038,$0094,${ddfStop:x4}\t; DDFSTRT, DDFSTOP\n");
            sb.Append($"\tdc.w\t$0100,${bplcon0:x4},$0102,$0000,$0104,$0000\t; BPLCON0-2\n");
            sb.Append($"\tdc.w\t$0108,{upper}_MODULO,$010a,{upper}_MODULO\t; BPL1MOD, BPL2MOD\n");
            sb.Append("cop_planes:\n");
            for (int p = 0; p < image.Depth; p++)
                sb.Append($"\tdc.w\t${0xE0 + p * 4:x4},0,${0xE2 + p * 4:x4},0\n");
            var palettes = image.LinePalettes ?? new[] { image.Palette };
            bool wrapped = false;
            for (int g = 0; g < palettes.Count; g++)
            {
                if (g > 0)
                {
                    int line = 0x2C + g * image.LinesPerPalette;
                    if (line >= 256 && !wrapped)
                    {
                        sb.Append("\tdc.w\t$ffdf,$fffe\t\t; past line 255\n");
                        wrapped = true;
                    }
                    sb.Append($"\tdc.w\t${((line & 0xFF) << 8) | 0x07:x4},$fffe\t\t; wait line {g * image.LinesPerPalette}\n");
                }
                var palette = palettes[g];
                var words = Enumerable.Range(0, Math.Min(colors, palette.Count)).Select(i => $"${0x180 + i * 2:x4},${Color12(palette[i]):x3}").ToList();
                for (int i = 0; i < words.Count; i += 4)
                    sb.Append("\tdc.w\t").Append(string.Join(",", words.Skip(i).Take(4))).Append('\n');
            }
            sb.Append("\tdc.w\t$ffff,$fffe\t\t; end of the copper list\n");
            return sb.ToString();
        }

        #endregion
    }
}
