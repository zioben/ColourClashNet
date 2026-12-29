using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using System.ComponentModel;
using System.Text;

namespace ColourClashNet.Export.Viewers
{
    /// <summary>
    /// Settings of the viewers.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed record ViewerOptions
    {
        /// <summary>
        /// Data file the viewer reads or includes (written by the export format of the viewer);
        /// empty = the viewer file name without "-viewer" and with the extension of the data format.
        /// </summary>
        [Category("Viewer"), Description("Data file read or included by the viewer; empty = from the viewer file name")]
        public string DataFile { get; init; } = "";

        /// <summary>Labels of the data source; empty = from the data file name (as the export does).</summary>
        [Category("Viewer"), Description("Labels of the data source; empty = data file name")]
        public string Name { get; init; } = "";

        /// <summary>Border color number of the platform, -1 = black (CPC: the background ink).</summary>
        [Category("Viewer"), Description("Border color number, -1 = black (CPC: background ink)")]
        public int Border { get; init; } = -1;

        /// <summary>Returns the validation errors (empty when valid).</summary>
        public IEnumerable<string> Validate()
        {
            if (Border < -1 || Border > 26)
                yield return $"{nameof(Border)} must be between -1 and 26 (is {Border})";
        }
    }

    /// <summary>
    /// One viewer: a program, in assembly or BASIC, that shows the data written by an export format.
    /// </summary>
    /// <param name="Id">Identifier used by pipelines and the command line (e.g. <c>C64.Basic</c>)</param>
    /// <param name="Name">Name shown in the UI</param>
    /// <param name="Extension">Extension of the main viewer file</param>
    /// <param name="ModelType">Machine data model needed (the viewer adapts to it: mode, palette, size)</param>
    /// <param name="DataFormatId">Export format of the data the viewer reads, or null when the viewer holds the data</param>
    /// <param name="Language">Assembly dialect or BASIC</param>
    /// <param name="Description">What the viewer does and how to run it</param>
    /// <param name="Write">Builds the files from the model, the options, the viewer file and the data file names</param>
    public sealed record ViewerFormat(string Id, string Name, string Extension, Type ModelType, string? DataFormatId, string Language, string Description,
        Func<object, ViewerOptions, string, string, IReadOnlyList<ExportFile>> Write)
    {
        /// <summary>Platform group of the viewer.</summary>
        public string Group => Id.Split('.')[0];

        /// <inheritdoc/>
        public override string ToString() => $"{Id} ({Language}) - {Name}";
    }

    /// <summary>
    /// The viewers, kept apart from the exports: an export writes the data, a viewer writes the program that shows it.
    /// Assembly viewers for every platform, BASIC viewers for the 8 bit machines.
    /// </summary>
    public static class ViewerRegistry
    {
        static readonly string sC = nameof(ViewerRegistry);

        static byte[] Text(string text) => new UTF8Encoding(false).GetBytes(text.Replace("\r\n", "\n"));

        static string FileNameOf(string fileName) => Path.GetFileName(fileName);

        static string Label(ViewerOptions options, string dataFile) => ExportOptions.MakeIdentifier(options.Name, dataFile);

        static int BorderOr(ViewerOptions options, int fallback) => options.Border >= 0 ? options.Border : fallback;

        /// <summary>Every viewer.</summary>
        public static IReadOnlyList<ViewerFormat> Viewers { get; } = new ViewerFormat[]
        {
            new("Amiga.AsmOne", "Amiga viewer", ".s", typeof(AmigaPlanarImage), "Amiga.AsmOne", "AsmOne",
                "Includes the AsmOne data source; copper list with palette and line palettes; lores up to 320x256: OCS/ECS (32 colors, EHB, HAM6) and AGA (256 colors, HAM8, 24 bit palette); left mouse button quits",
                (m, o, f, d) => new[] { new ExportFile("", Text(((AmigaPlanarImage)m).ToAsmOneViewer(Label(o, d), FileNameOf(d)))) }),
            new("Amiga.Adf", "Amiga boot disk", ".adf", typeof(AmigaPlanarImage), null, "68000 boot block",
                "Self-contained 880 KB disk for DF0: (no assembler needed): the boot block shows the image with a copper list; lores up to 320x256: OCS/ECS (32 colors, EHB, HAM6) and AGA (256 colors, HAM8, 24 bit palette); left mouse button goes on with the boot",
                (m, o, f, d) => new[] { new ExportFile("", ((AmigaPlanarImage)m).ToBootDisk(AmigaDisk.VolumeName(f))) }),

            new("AtariSt.Devpac", "Atari ST viewer", ".s", typeof(AtariStScreen), "AtariSt.Devpac", "Devpac / vasm",
                "Includes the Devpac data source; GEMDOS program that sets resolution and palette, a key quits",
                (m, o, f, d) => new[] { new ExportFile("", Text(((AtariStScreen)m).ToDevpacViewer(Label(o, d), FileNameOf(d)))) }),

            new("C64.Acme", "C64 bitmap viewer", ".asm", typeof(C64Bitmap), "C64.Acme", "ACME",
                "Includes the ACME data source at $2000; BASIC stub (SYS 2061), the assembled program starts with RUN",
                (m, o, f, d) => new[] { new ExportFile("", Text(((C64Bitmap)m).ToAcmeViewer(Label(o, d), FileNameOf(d), Path.GetFileNameWithoutExtension(f) + ".prg", BorderOr(o, 0)))) }),
            new("C64.Basic", "C64 bitmap BASIC loader", ".d64", typeof(C64Bitmap), null, "BASIC V2",
                "Disk ready for LOAD\"*\",8 and RUN (or the autostart of the emulators): the BASIC loader, then the picture, "
                + "loaded with LOAD\"PIC\",8,1; VIC bank 1, waits for a key (.d64, .bas listing)",
                (m, o, f, d) =>
                {
                    var bitmap = (C64Bitmap)m;
                    var listing = bitmap.ToBasicLoader(C64Viewers.BitmapDiskFile, BorderOr(o, 0));
                    return new[]
                    {
                        new ExportFile("", C64Viewers.ToViewerDisk(f, C64Basic.Tokenize(listing), C64Viewers.BitmapDiskFile, bitmap.ToLoaderBinary())),
                        new ExportFile(".bas", Text(listing)),
                    };
                }),
            new("C64Text.Acme", "C64 text screen viewer", ".asm", typeof(TextScreen), "C64Text.Acme", "ACME",
                "Includes the ACME data source, copies screen codes and colors, selects the character set",
                (m, o, f, d) => new[] { new ExportFile("", Text(((TextScreen)m).ToAcmeViewer(Label(o, d), FileNameOf(d), Path.GetFileNameWithoutExtension(f) + ".prg", BorderOr(o, 0)))) }),
            new("C64Text.Basic", "C64 text screen BASIC loader", ".d64", typeof(TextScreen), null, "BASIC V2",
                "Disk ready for LOAD\"*\",8 and RUN: the BASIC loader, then the screen binary loaded at $C000 and copied (.d64, .bas listing)",
                (m, o, f, d) =>
                {
                    var screen = (TextScreen)m;
                    var listing = screen.ToBasicLoader(C64Viewers.TextDiskFile, BorderOr(o, 0));
                    return new[]
                    {
                        new ExportFile("", C64Viewers.ToViewerDisk(f, C64Basic.Tokenize(listing), C64Viewers.TextDiskFile, screen.ToTextBinary())),
                        new ExportFile(".bas", Text(listing)),
                    };
                }),
            new("C64Text.BasicData", "C64 text screen BASIC with DATA", ".prg", typeof(TextScreen), null, "BASIC V2",
                "Self-contained: the screen in DATA lines, READ and POKE (.prg tokenized, .bas listing)",
                (m, o, f, d) =>
                {
                    var listing = ((TextScreen)m).ToBasicData(BorderOr(o, 0));
                    return new[] { new ExportFile("", C64Basic.Tokenize(listing)), new ExportFile(".bas", Text(listing)) };
                }),

            new("Zx.Sjasm", "ZX Spectrum viewer", ".asm", typeof(ZxScreen), "Zx.Sjasm", "sjasmplus",
                "Includes the sjasmplus data source, copies it to $4000 and writes a .sna snapshot",
                (m, o, f, d) => new[] { new ExportFile("", Text(((ZxScreen)m).ToSjasmViewer(Label(o, d), FileNameOf(d), Path.GetFileNameWithoutExtension(f) + ".sna", BorderOr(o, 0)))) }),
            new("Zx.Basic", "ZX Spectrum BASIC loader", ".tap", typeof(ZxScreen), null, "Sinclair BASIC",
                "Tape ready for LOAD \"\": a BASIC program that runs LOAD \"\" SCREEN$, then the screen (.tap, .bas listing)",
                (m, o, f, d) =>
                {
                    var screen = (ZxScreen)m;
                    var tapeName = Z80Export.TapeName(f);
                    return new[]
                    {
                        new ExportFile("", screen.ToBasicLoaderTap(tapeName, "", BorderOr(o, 0)).Concat(screen.ToTap(tapeName)).ToArray()),
                        new ExportFile(".bas", Text(screen.ToBasicLoader("", BorderOr(o, 0)))),
                    };
                }),

            new("Cpc.Sjasm", "Amstrad CPC viewer", ".asm", typeof(CpcScreen), "Cpc.Sjasm", "sjasmplus",
                "Includes the sjasmplus data source; firmware calls for mode, inks and border; SAVEBIN of a binary for &4000",
                (m, o, f, d) => new[] { new ExportFile("", Text(((CpcScreen)m).ToSjasmViewer(Label(o, d), FileNameOf(d), Path.GetFileNameWithoutExtension(f) + ".bin"))) }),
            new("Cpc.Basic", "Amstrad CPC BASIC loader", ".dsk", typeof(CpcScreen), null, "Locomotive BASIC",
                "Disk ready for RUN\"DISC: the BASIC loader sets mode, inks and border, loads SCREEN.SCR at &C000 "
                + "and waits for a key (.dsk, .bas listing)",
                (m, o, f, d) =>
                {
                    var screen = (CpcScreen)m;
                    return new[]
                    {
                        new ExportFile("", screen.ToBasicViewerDisk(o.Border)),
                        new ExportFile(".bas", Text(screen.ToBasicLoader(Z80Viewers.CpcScreenFile, o.Border))),
                    };
                }),
        };

        /// <summary>Viewer with the id (case insensitive), or null.</summary>
        public static ViewerFormat? Find(string id) => Viewers.FirstOrDefault(v => v.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

        /// <summary>Viewers whose model can be built for the result.</summary>
        public static IReadOnlyList<ViewerFormat> ForData(ImageData? image, TransformOptions? options, IReadOnlyList<object>? sourceData, ExportOptions? exportOptions = null)
        {
            var available = ExportRegistry.ForData(image, options, sourceData, exportOptions).Select(f => f.ModelType).ToHashSet();
            return Viewers.Where(v => available.Contains(v.ModelType)).ToList();
        }

        /// <summary>
        /// Default data file of a viewer: the viewer file without a final "-viewer", with the extension of the data format.
        /// </summary>
        public static string DefaultDataFile(ViewerFormat viewer, string viewerFile)
        {
            if (viewer.DataFormatId == null)
                return "";
            var baseName = Path.GetFileNameWithoutExtension(viewerFile);
            if (baseName.EndsWith("-viewer", StringComparison.OrdinalIgnoreCase))
                baseName = baseName[..^"-viewer".Length];
            return baseName + (ExportRegistry.Find(viewer.DataFormatId)?.Extension ?? "");
        }

        /// <summary>
        /// Writes a viewer at <paramref name="fileName"/> (and its other files next to it). The data file is not written:
        /// export it with the data format of the viewer.
        /// </summary>
        /// <returns>The paths written and the warnings of the encoder.</returns>
        /// <exception cref="ArgumentException">Unknown viewer, or a model that cannot be built for the image.</exception>
        public static (IReadOnlyList<string> Files, IReadOnlyList<string> Warnings) Write(string viewerId, string fileName,
            ImageData? image, TransformOptions? transformOptions, IReadOnlyList<object>? sourceData, ViewerOptions? options = null, ExportOptions? exportOptions = null)
        {
            string sM = nameof(Write);
            options ??= new ViewerOptions();
            var errors = options.Validate().ToList();
            if (errors.Count > 0)
                throw new ArgumentException($"viewer options not valid : {string.Join("; ", errors)}");
            var viewer = Find(viewerId) ?? throw new ArgumentException($"unknown viewer '{viewerId}'");
            var model = MachineDataResolver.Resolve(viewer.ModelType, image, transformOptions, sourceData, exportOptions);
            var dataFile = string.IsNullOrWhiteSpace(options.DataFile) ? DefaultDataFile(viewer, fileName) : options.DataFile;
            var files = viewer.Write(model, options, fileName, dataFile);

            var folder = Path.GetDirectoryName(Path.GetFullPath(fileName));
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);
            var basePath = Path.Combine(Path.GetDirectoryName(fileName) ?? "", Path.GetFileNameWithoutExtension(fileName));
            var written = new List<string>();
            foreach (var file in files)
            {
                var path = file.Suffix.Length == 0 ? fileName : basePath + file.Suffix;
                File.WriteAllBytes(path, file.Content);
                written.Add(path);
            }
            var warnings = (model as MachineDataModel)?.Warnings ?? Array.Empty<string>();
            LogMan.Debug(sC, sM, $"{viewer.Id} : {string.Join(", ", written)}{(viewer.DataFormatId != null ? $", data {dataFile} ({viewer.DataFormatId})" : "")}");
            return (written, warnings);
        }
    }
}
