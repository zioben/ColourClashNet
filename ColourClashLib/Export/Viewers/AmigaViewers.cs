using System.Text;

namespace ColourClashNet.Export.Viewers
{
    /// <summary>
    /// Amiga viewers: AsmOne / AsmPro / Devpac source that includes the data source of <see cref="AmigaExport.ToAsmOne"/>,
    /// and the copper list shared with the boot disk of <see cref="AmigaDisk"/>.
    /// </summary>
    public static class AmigaViewers
    {
        /// <summary>
        /// Display registers of a lores PAL image: window stop, data fetch stop, <c>BPLCON0</c>, <c>BPLCON2</c>,
        /// the number of palette registers to load and whether the image needs AGA.
        /// <para/>
        /// OCS/ECS: up to 32 colors, EHB, HAM6. AGA: 64, 128 or 256 colors (<c>BPLCON0</c> BPU3, <c>BPLCON2</c> KILLEHB
        /// for 64 colors) and HAM8. The data fetch is always 1x (<c>FMODE</c> = 0, see <see cref="ResetMoves"/>).
        /// </summary>
        /// <param name="viewer">Name of the viewer, for the error messages</param>
        /// <exception cref="ArgumentException">The image is wider than 320 pixels, taller than 256 lines, or has AGA line palettes.</exception>
        public static (int DiwStop, int DdfStop, int Bplcon0, int Bplcon2, int Colors, bool Aga) LoresDisplay(this AmigaPlanarImage image, string viewer)
        {
            if (image.Width > 320 || image.Height > 256)
                throw new ArgumentException($"the {viewer} shows lores PAL images up to 320x256, the image is {image.Width}x{image.Height}");
            bool aga = image.NeedsAga;
            if (aga && image.LinePalettes != null)
                throw new ArgumentException($"the {viewer} shows line palettes on OCS/ECS images only (up to 32 colors)");
            int fetchWords = (image.Width + 15) / 16;
            int ddfStop = 0x38 + (fetchWords - 1) * 8;
            int diwStop = (((0x2C + image.Height) & 0xFF) << 8) | ((0x81 + fetchWords * 16) & 0xFF);
            // BPU2-0 in bits 14-12, BPU3 in bit 4 (AGA, 8 planes); COLOR; HAM; ECSENA on AGA
            int bplcon0 = ((image.Depth & 7) << 12) | ((image.Depth & 8) << 1) | 0x0200
                | (image.Mode is AmigaScreenMode.Ham6 or AmigaScreenMode.Ham8 ? 0x0800 : 0) | (aga ? 0x0001 : 0);
            // KILLEHB: 6 planes as 64 colors instead of EHB
            int bplcon2 = image.Depth == 6 && image.Mode == AmigaScreenMode.Normal ? 0x0200 : 0;
            int colors = image.Mode switch
            {
                AmigaScreenMode.Ham6 => 16,
                AmigaScreenMode.Ham8 => 64,
                AmigaScreenMode.ExtraHalfBright => 32,
                _ => 1 << image.Depth,
            };
            return (diwStop, ddfStop, bplcon0, bplcon2, colors, aga);
        }

        /// <summary>
        /// <c>BPLCON3</c> with the palette bank (32 colors each) and the LOCT bit (low nibbles of the 24 bit colors), AGA.
        /// <para/>
        /// <c>$0C00</c> is the value set by the system (PF2OF = 3).
        /// </summary>
        static int Bplcon3(int bank, bool low) => 0x0C00 | (bank << 13) | (low ? 0x0200 : 0);

        /// <summary>
        /// Moves of the registers that AGA adds, at the values of an OCS/ECS display: <c>BPLCON3</c> (bank 0),
        /// <c>BPLCON4</c> (no XOR of the bitplanes, sprite colors 16-31) and <c>FMODE</c> (1x fetch).
        /// <para/>
        /// The viewers write them for every image: OCS ignores them, and on AGA a Workbench screen may leave a 2x or 4x
        /// fetch that would mix up a 1x fetch image.
        /// </summary>
        public static IReadOnlyList<(int Register, int Value, string Comment)> ResetMoves { get; } = new[]
        {
            (0x0106, Bplcon3(0, false), "BPLCON3"),
            (0x010C, 0x0011, "BPLCON4"),
            (0x01FC, 0x0000, "FMODE: 1x fetch"),
        };

        /// <summary>
        /// Copper moves and waits of the palette: the first palette at the top, then a wait and the next palette every
        /// <see cref="AmigaPlanarImage.LinesPerPalette"/> lines (with the wait past line 255 when needed).
        /// <para/>
        /// With <paramref name="aga"/> the colors are 24 bit: for every bank of 32 colors, <c>BPLCON3</c> with the bank,
        /// the high nibbles, <c>BPLCON3</c> with LOCT, the low nibbles; then <c>BPLCON3</c> back to bank 0.
        /// <para/>
        /// Every entry is a pair of copper words; <c>Comment</c> is set on the waits and on the <c>BPLCON3</c> moves.
        /// </summary>
        public static IReadOnlyList<(int First, int Second, string? Comment)> CopperPalettes(this AmigaPlanarImage image, int colors, bool aga = false)
        {
            var moves = new List<(int, int, string?)>();
            var palettes = image.LinePalettes ?? new[] { image.Palette };
            bool wrapped = false;
            for (int g = 0; g < palettes.Count; g++)
            {
                if (g > 0)
                {
                    int line = 0x2C + g * image.LinesPerPalette;
                    if (line >= 256 && !wrapped)
                    {
                        moves.Add((0xFFDF, 0xFFFE, "past line 255"));
                        wrapped = true;
                    }
                    moves.Add((((line & 0xFF) << 8) | 0x07, 0xFFFE, $"wait line {g * image.LinesPerPalette}"));
                }
                var palette = palettes[g];
                int count = Math.Min(colors, palette.Count);
                if (!aga)
                {
                    for (int i = 0; i < count; i++)
                        moves.Add((0x180 + i * 2, AmigaExport.Color12(palette[i]), null));
                    continue;
                }
                for (int bank = 0; bank * 32 < count; bank++)
                {
                    int last = Math.Min(count, bank * 32 + 32);
                    moves.Add((0x0106, Bplcon3(bank, false), $"BPLCON3: bank {bank}, high nibbles"));
                    for (int i = bank * 32; i < last; i++)
                        moves.Add((0x180 + (i % 32) * 2, AmigaExport.Color12(palette[i]), null));
                    moves.Add((0x0106, Bplcon3(bank, true), $"BPLCON3: bank {bank}, low nibbles"));
                    for (int i = bank * 32; i < last; i++)
                        moves.Add((0x180 + (i % 32) * 2, AmigaExport.Color12Low(palette[i]), null));
                }
                moves.Add((0x0106, Bplcon3(0, false), "BPLCON3: bank 0"));
            }
            return moves;
        }

        /// <summary>
        /// Separate AsmOne viewer that includes the data source: takes over the display with a copper list
        /// (bitplane pointers, palette, line palettes) until the left mouse button, then gives the display back to the system.
        /// <para/>
        /// Lores PAL up to 320x256: OCS/ECS (32 colors, EHB, HAM6, line palettes) and AGA (64-256 colors, HAM8,
        /// 24 bit palette), always with the 1x fetch; the data source may be aligned for any fetch mode.
        /// <para/>
        /// <c>LoadView(NULL)</c> resets the display before the copper list starts and the saved view is loaded back at
        /// the end, so the viewer also works from an AGA Workbench screen.
        /// </summary>
        /// <param name="dataFile">File name of the data source (from <see cref="AmigaExport.ToAsmOne"/>)</param>
        /// <exception cref="ArgumentException">The image is wider than 320 pixels, taller than 256 lines, or has AGA line palettes.</exception>
        public static string ToAsmOneViewer(this AmigaPlanarImage image, string name, string dataFile)
        {
            var (diwStop, ddfStop, bplcon0, bplcon2, colors, aga) = image.LoresDisplay("AsmOne viewer");
            string upper = name.ToUpperInvariant();
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}\n");
            sb.Append($"; {(aga ? "AGA" : "OCS/ECS")}, lores PAL, {image.Width}x{image.Height}, {image.Depth} planes, {image.Mode}, 1x fetch\n");
            sb.Append("; Assemble with AsmOne / AsmPro / Devpac and run: the left mouse button quits.\n\n");
            sb.Append($"\tINCLUDE\t\"{dataFile}\"\n\n");
            sb.Append("\tSECTION\tviewer_code,CODE\n\n");
            sb.Append("start:\n");
            sb.Append("\tmovem.l\td0-d7/a0-a6,-(sp)\n");
            sb.Append("\tmove.l\t4.w,a6\n");
            sb.Append("\tlea\tgfxname(pc),a1\n\tmoveq\t#0,d0\n\tjsr\t-552(a6)\t\t; OpenLibrary\n");
            sb.Append("\ttst.l\td0\n\tbeq\t.nogfx\n");
            sb.Append("\tmove.l\td0,a4\t\t\t; GfxBase\n");
            sb.Append("\tmove.l\t34(a4),a3\t\t; gb_ActiView, loaded back at the end\n");
            sb.Append("\tmove.l\ta4,a6\n");
            sb.Append("\tsub.l\ta1,a1\n\tjsr\t-222(a6)\t\t; LoadView(NULL): default display (OCS/ECS registers, 1x fetch)\n");
            sb.Append("\tjsr\t-270(a6)\t\t; WaitTOF\n\tjsr\t-270(a6)\t\t; WaitTOF\n");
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
            sb.Append("\tmove.l\t38(a4),$80(a5)\t\t; system copper list (gb_copinit)\n");
            sb.Append("\tmove.w\td0,$88(a5)\t\t; COPJMP1\n");
            sb.Append("\tmove.w\t#$8020,$96(a5)\t\t; sprites on\n");
            sb.Append("\tjsr\t-138(a6)\t\t; Permit\n");
            sb.Append("\tmove.l\ta4,a6\n");
            sb.Append("\tmove.l\ta3,a1\n\tjsr\t-222(a6)\t\t; LoadView: the saved view\n");
            sb.Append("\tjsr\t-270(a6)\t\t; WaitTOF\n\tjsr\t-270(a6)\t\t; WaitTOF\n");
            sb.Append("\tmove.l\ta6,a1\n\tmove.l\t4.w,a6\n\tjsr\t-414(a6)\t\t; CloseLibrary\n");
            sb.Append(".nogfx:\n\tmovem.l\t(sp)+,d0-d7/a0-a6\n\tmoveq\t#0,d0\n\trts\n\n");
            sb.Append("gfxname:\tdc.b\t\"graphics.library\",0\n\tEVEN\n\n");
            sb.Append("\tSECTION\tviewer_copper,DATA_C\n\n");
            sb.Append("copper:\n");
            sb.Append($"\tdc.w\t$008e,$2c81,$0090,${diwStop:x4}\t; DIWSTRT, DIWSTOP\n");
            sb.Append($"\tdc.w\t$0092,$0038,$0094,${ddfStop:x4}\t; DDFSTRT, DDFSTOP\n");
            sb.Append($"\tdc.w\t$0100,${bplcon0:x4},$0102,$0000,$0104,${bplcon2:x4}\t; BPLCON0-2\n");
            sb.Append($"\tdc.w\t$0108,{upper}_MODULO,$010a,{upper}_MODULO\t; BPL1MOD, BPL2MOD\n");
            foreach (var (register, value, comment) in ResetMoves)
                sb.Append($"\tdc.w\t${register:x4},${value:x4}\t\t; {comment}\n");
            sb.Append("cop_planes:\n");
            for (int p = 0; p < image.Depth; p++)
                sb.Append($"\tdc.w\t${0xE0 + p * 4:x4},0,${0xE2 + p * 4:x4},0\n");
            // Color moves four per line, waits and BPLCON3 on their own line
            var colorMoves = new List<string>();
            void FlushColors()
            {
                if (colorMoves.Count > 0)
                    sb.Append("\tdc.w\t").Append(string.Join(",", colorMoves)).Append('\n');
                colorMoves.Clear();
            }
            foreach (var (first, second, comment) in image.CopperPalettes(colors, aga))
            {
                if (comment != null)
                {
                    FlushColors();
                    sb.Append($"\tdc.w\t${first:x4},${second:x4}\t\t; {comment}\n");
                    continue;
                }
                colorMoves.Add($"${first:x4},${second:x3}");
                if (colorMoves.Count == 4)
                    FlushColors();
            }
            FlushColors();
            sb.Append("\tdc.w\t$ffff,$fffe\t\t; end of the copper list\n");
            return sb.ToString();
        }
    }
}
