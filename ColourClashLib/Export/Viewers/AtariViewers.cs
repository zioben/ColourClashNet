using System.Text;

namespace ColourClashNet.Export.Viewers
{
    /// <summary>
    /// Atari ST viewer: Devpac / vasm source that includes the data source of <see cref="AtariExport.ToDevpac"/>.
    /// </summary>
    public static class AtariViewers
    {
        /// <summary>
        /// GEMDOS program: saves resolution and palette, sets the resolution and palette of the picture, copies it to the
        /// screen, waits for a key, restores resolution and palette.
        /// <para/>
        /// Low and medium resolution need a color monitor, high resolution a monochrome one.
        /// </summary>
        /// <param name="name">Label base of the data source</param>
        /// <param name="dataFile">File name of the data source</param>
        public static string ToDevpacViewer(this AtariStScreen screen, string name, string dataFile)
        {
            string upper = name.ToUpperInvariant();
            var sb = new StringBuilder();
            sb.Append($"; ColourClashNet viewer for {dataFile}: {screen.Width}x{screen.Height}, {screen.Colors} colors\n");
            sb.Append("; Assemble with Devpac, or  vasmm68k_mot -Ftos -devpac -o viewer.prg viewer.s\n");
            sb.Append($"; {(screen.Resolution == AtariStResolution.High ? "Needs a monochrome monitor." : "Needs a color monitor.")} A key quits.\n\n");
            sb.Append("\tSECTION TEXT\n");
            sb.Append("start:\n");
            sb.Append("\tdc.w\t$a00a\t\t\t; line A: hide the mouse\n");
            sb.Append("\tmove.w\t#4,-(sp)\t\t; Getrez\n\ttrap\t#14\n\taddq.l\t#2,sp\n\tmove.w\td0,oldrez\n");
            sb.Append("\tlea\toldpal,a3\t\t; save the palette with Setcolor(n, -1)\n\tmoveq\t#0,d3\n");
            sb.Append(".save:\n\tmove.w\t#-1,-(sp)\n\tmove.w\td3,-(sp)\n\tmove.w\t#7,-(sp)\t\t; Setcolor\n\ttrap\t#14\n\taddq.l\t#6,sp\n");
            sb.Append("\tmove.w\td0,(a3)+\n\taddq.w\t#1,d3\n\tcmp.w\t#16,d3\n\tbne.s\t.save\n");
            sb.Append($"\tmove.w\t#{upper}_REZ,-(sp)\t; Setscreen(-1, -1, resolution)\n\tmove.l\t#-1,-(sp)\n\tmove.l\t#-1,-(sp)\n\tmove.w\t#5,-(sp)\n\ttrap\t#14\n\tlea\t12(sp),sp\n");
            sb.Append($"\tpea\t{name}_palette\t; Setpalette\n\tmove.w\t#6,-(sp)\n\ttrap\t#14\n\taddq.l\t#6,sp\n");
            sb.Append("\tmove.w\t#2,-(sp)\t\t; Physbase\n\ttrap\t#14\n\taddq.l\t#2,sp\n\tmove.l\td0,a1\n");
            sb.Append($"\tlea\t{name}_screen,a0\n\tmove.w\t#32000/4-1,d0\n.copy:\n\tmove.l\t(a0)+,(a1)+\n\tdbf\td0,.copy\n");
            sb.Append("\tmove.w\t#8,-(sp)\t\t; Cnecin: wait for a key\n\ttrap\t#1\n\taddq.l\t#2,sp\n");
            sb.Append("\tmove.w\toldrez,-(sp)\t\t; restore the resolution\n\tmove.l\t#-1,-(sp)\n\tmove.l\t#-1,-(sp)\n\tmove.w\t#5,-(sp)\n\ttrap\t#14\n\tlea\t12(sp),sp\n");
            sb.Append("\tpea\toldpal\t\t\t; restore the palette\n\tmove.w\t#6,-(sp)\n\ttrap\t#14\n\taddq.l\t#6,sp\n");
            sb.Append("\tmove.w\t#37,-(sp)\t\t; Vsync: the palette is set at the vertical blank\n\ttrap\t#14\n\taddq.l\t#2,sp\n");
            sb.Append("\tdc.w\t$a009\t\t\t; line A: show the mouse\n");
            sb.Append("\tclr.w\t-(sp)\t\t\t; Pterm0\n\ttrap\t#1\n\n");
            sb.Append($"\tINCLUDE \"{dataFile}\"\n\n");
            sb.Append("\tSECTION BSS\noldrez:\tds.w\t1\noldpal:\tds.w\t16\n");
            return sb.ToString();
        }
    }
}
