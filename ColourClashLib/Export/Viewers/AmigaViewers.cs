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
        /// Display registers of an OCS/ECS lores PAL image: window stop, data fetch stop, <c>BPLCON0</c>
        /// and the number of palette registers to load.
        /// </summary>
        /// <param name="viewer">Name of the viewer, for the error messages</param>
        /// <exception cref="ArgumentException">The image needs AGA, hires or more than 256 lines.</exception>
        public static (int DiwStop, int DdfStop, int Bplcon0, int Colors) LoresDisplay(this AmigaPlanarImage image, string viewer)
        {
            if (image.NeedsAga || (image.Depth > 5 && image.Mode == AmigaScreenMode.Normal))
                throw new ArgumentException($"the {viewer} supports OCS/ECS images only (up to 32 colors, EHB, HAM6)");
            if (image.Width > 320 || image.Height > 256)
                throw new ArgumentException($"the {viewer} shows lores PAL images up to 320x256, the image is {image.Width}x{image.Height}");
            int fetchWords = (image.Width + 15) / 16;
            int ddfStop = 0x38 + (fetchWords - 1) * 8;
            int diwStop = (((0x2C + image.Height) & 0xFF) << 8) | ((0x81 + fetchWords * 16) & 0xFF);
            int bplcon0 = (image.Depth << 12) | 0x0200 | (image.Mode == AmigaScreenMode.Ham6 ? 0x0800 : 0);
            int colors = image.Mode switch { AmigaScreenMode.Ham6 => 16, AmigaScreenMode.ExtraHalfBright => 32, _ => 1 << image.Depth };
            return (diwStop, ddfStop, bplcon0, colors);
        }

        /// <summary>
        /// Copper moves and waits of the palette: the first palette at the top, then a wait and the next palette every
        /// <see cref="AmigaPlanarImage.LinesPerPalette"/> lines (with the wait past line 255 when needed).
        /// <para/>
        /// Every entry is a pair of copper words; <c>Comment</c> is set on the waits.
        /// </summary>
        public static IReadOnlyList<(int First, int Second, string? Comment)> CopperPalettes(this AmigaPlanarImage image, int colors)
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
                for (int i = 0; i < Math.Min(colors, palette.Count); i++)
                    moves.Add((0x180 + i * 2, AmigaExport.Color12(palette[i]), null));
            }
            return moves;
        }

        /// <summary>
        /// Separate AsmOne viewer that includes the data source: takes over the display with a copper list
        /// (bitplane pointers, palette, line palettes) until the left mouse button, then restores the system copper list.
        /// <para/>
        /// OCS/ECS lores PAL only: up to 5 planes, EHB or HAM6, at most 320x256.
        /// </summary>
        /// <param name="dataFile">File name of the data source (from <see cref="AmigaExport.ToAsmOne"/>)</param>
        /// <exception cref="ArgumentException">The image needs AGA, hires or more than 256 lines.</exception>
        public static string ToAsmOneViewer(this AmigaPlanarImage image, string name, string dataFile)
        {
            var (diwStop, ddfStop, bplcon0, colors) = image.LoresDisplay("AsmOne viewer");
            string upper = name.ToUpperInvariant();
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
            // Color moves four per line, waits on their own line
            var colorMoves = new List<string>();
            void FlushColors()
            {
                if (colorMoves.Count > 0)
                    sb.Append("\tdc.w\t").Append(string.Join(",", colorMoves)).Append('\n');
                colorMoves.Clear();
            }
            foreach (var (first, second, comment) in image.CopperPalettes(colors))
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
