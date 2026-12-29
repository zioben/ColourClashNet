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
        /// Low nibbles of a 24 bit color, <c>$0rgb</c>: the word AGA loads with <c>BPLCON3</c> LOCT = 1 after <see cref="Color12"/>.
        /// </summary>
        public static int Color12Low(int rgb) => ((rgb.ToR() & 15) << 8) | ((rgb.ToG() & 15) << 4) | (rgb.ToB() & 15);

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
                    AppendWords(sb, palettes[p].Select(Color12Low), options.ValuesPerLine);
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

        #endregion
    }
}
