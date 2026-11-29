using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// One export format: its id, the machine data model it needs and the function that writes the files.
    /// </summary>
    /// <param name="Id">Identifier used by pipelines and the command line (e.g. <c>Amiga.Ilbm</c>)</param>
    /// <param name="Name">Name shown in the UI</param>
    /// <param name="Extension">Extension of the main file</param>
    /// <param name="ModelType">Machine data model needed</param>
    /// <param name="Description">What the files contain</param>
    /// <param name="Write">Builds the files from the model, the options and the main file name</param>
    public sealed record ExportFormat(string Id, string Name, string Extension, Type ModelType, string Description,
        Func<object, ExportOptions, string, IReadOnlyList<ExportFile>> Write)
    {
        /// <summary>Platform group of the format (the part of the id before the dot).</summary>
        public string Group => Id.Split('.')[0];

        /// <inheritdoc/>
        public override string ToString() => $"{Id} ({Extension}) - {Name}";
    }

    /// <summary>
    /// The export formats, matched to the machine data models; writes the files of an export.
    /// <para/>
    /// The extension methods (<see cref="CodeExport"/>, <see cref="AmigaExport"/>, <see cref="C64Export"/>, <see cref="Z80Export"/>)
    /// are the typed API; the registry adds the runtime match used by pipelines, the command line and the UI:
    /// <see cref="ForData"/> lists the formats available for the result of a transformation.
    /// </summary>
    public static class ExportRegistry
    {
        static readonly string sC = nameof(ExportRegistry);

        static byte[] Text(string text) => new UTF8Encoding(false).GetBytes(text.Replace("\r\n", "\n"));

        static string Id(ExportOptions options, string fileName) => options.Identifier(fileName);

        static string FileNameOf(string fileName) => Path.GetFileName(fileName);

        /// <summary>Description of an indexed image.</summary>
        static ExportMetadata Describe(IndexedImage image, ExportOptions options, string format)
        {
            var metadata = C64Export.Common(options, "generic", format)
                .Add("width", image.Width)
                .Add("height", image.Height)
                .Add("colors", image.Palette.Count)
                .Add("pixelFormat", options.PixelFormat);
            return metadata;
        }

        static ExportFormat Code(CodeLanguage language, string id, string name, string extension) => new(
            id, name, extension, typeof(IndexedImage), $"{name}: palette (0xRRGGBB) and pixel array",
            (model, options, file) => new[] { new ExportFile("", Text(((IndexedImage)model).ToSourceCode(language, options, Id(options, file), Describe((IndexedImage)model, options, name)))) });

        /// <summary>Every format.</summary>
        public static IReadOnlyList<ExportFormat> Formats { get; } = new ExportFormat[]
        {
            // Generic
            Code(CodeLanguage.C, "Code.C", "C header", ".h"),
            Code(CodeLanguage.Cpp, "Code.Cpp", "C++ header", ".hpp"),
            Code(CodeLanguage.CSharp, "Code.CSharp", "C# class", ".cs"),
            Code(CodeLanguage.Python, "Code.Python", "Python module", ".py"),
            new("Text.Hex", "Hex dump", ".hex.txt", typeof(IndexedImage), "Offsets and bytes of the pixel data",
                (m, o, f) => new[] { new ExportFile("", Text(((IndexedImage)m).ToHexDump(o, Describe((IndexedImage)m, o, "hex dump")))) }),
            new("Text.Csv", "CSV", ".csv", typeof(IndexedImage), "One line of palette indexes per image row",
                (m, o, f) => new[] { new ExportFile("", Text(((IndexedImage)m).ToCsv())) }),
            new("Text.Json", "JSON", ".json", typeof(IndexedImage), "Width, height, palette and index rows",
                (m, o, f) => new[] { new ExportFile("", Text(((IndexedImage)m).ToJson(Describe((IndexedImage)m, o, "JSON")))) }),
            new("Text.Ppm", "PPM (P3)", ".ppm", typeof(IndexedImage), "Plain text RGB image",
                (m, o, f) => new[] { new ExportFile("", Text(((IndexedImage)m).ToPpm())) }),
            new("Text.Xpm", "XPM", ".xpm", typeof(IndexedImage), "X PixMap, an image that is also C source",
                (m, o, f) => new[] { new ExportFile("", Text(((IndexedImage)m).ToXpm(Id(o, f)))) }),

            // Amiga
            new("Amiga.Bpl", "Amiga bitplanes", ".bpl", typeof(AmigaPlanarImage), "Sequential bitplanes, palette (.pal) and description",
                (m, o, f) => AmigaRaw((AmigaPlanarImage)m, o, false)),
            new("Amiga.Ibpl", "Amiga interleaved bitplanes", ".ibpl", typeof(AmigaPlanarImage), "Interleaved bitplanes, palette (.pal) and description",
                (m, o, f) => AmigaRaw((AmigaPlanarImage)m, o, true)),
            new("Amiga.Palette", "Amiga palette", ".pal", typeof(AmigaPlanarImage), "Palette, 12 or 24 bit",
                (m, o, f) => new[] { new ExportFile("", ((AmigaPlanarImage)m).ToPaletteFile(o.PaletteBits)) }),
            new("Amiga.Ilbm", "IFF ILBM", ".iff", typeof(AmigaPlanarImage), "IFF picture (BMHD, CMAP, CAMG, BODY)",
                (m, o, f) => new[] { new ExportFile("", ((AmigaPlanarImage)m).ToIlbm(o.Compress)) }),
            new("Amiga.AsmOne", "AsmOne source", ".s", typeof(AmigaPlanarImage), "Bitplanes in chip RAM (CNOP for the fetch mode) and palette",
                (m, o, f) =>
                {
                    var image = (AmigaPlanarImage)m;
                    var metadata = image.Describe(o, "AsmOne source", o.Interleaved, AmigaExport.AlignmentBits(o.Fetch));
                    return new[] { new ExportFile("", Text(image.ToAsmOne(o, Id(o, f), metadata))) };
                }),
            new("Amiga.AsmOneViewer", "AsmOne source and viewer", ".s", typeof(AmigaPlanarImage), "Data source plus a separate viewer source (OCS/ECS)",
                (m, o, f) =>
                {
                    var image = (AmigaPlanarImage)m;
                    var dataOptions = o with { Fetch = AgaFetchMode.X1 };
                    var metadata = image.Describe(dataOptions, "AsmOne source", dataOptions.Interleaved, 16);
                    var name = Id(o, f);
                    return new[]
                    {
                        new ExportFile("", Text(image.ToAsmOne(dataOptions, name, metadata))),
                        new ExportFile("-viewer.s", Text(image.ToAsmOneViewer(name, FileNameOf(f)))),
                    };
                }),

            // C64
            new("C64.Koala", "Koala Painter", ".kla", typeof(C64Bitmap), "Multicolor bitmap, 10003 bytes",
                (m, o, f) => new[] { new ExportFile("", ((C64Bitmap)m).ToKoala()) }),
            new("C64.Raw", "C64 raw files", ".bitmap", typeof(C64Bitmap), "Bitmap, screen RAM (.screen), color RAM (.color) and description",
                (m, o, f) =>
                {
                    var bitmap = (C64Bitmap)m;
                    var files = new List<ExportFile> { new("", bitmap.Bitmap), new(".screen", bitmap.Screen) };
                    if (bitmap.Mode == C64BitmapMode.Multicolor)
                        files.Add(new(".color", bitmap.Color));
                    return files;
                }),
            new("C64.BasicLoader", "C64 binary and BASIC loader", ".prg", typeof(C64Bitmap), "Binary loaded at $5C00 plus a BASIC program that shows it (-loader.prg, -loader.bas)",
                (m, o, f) =>
                {
                    var bitmap = (C64Bitmap)m;
                    var listing = bitmap.ToBasicLoader(Path.GetFileNameWithoutExtension(f), o.Border);
                    return new[]
                    {
                        new ExportFile("", bitmap.ToLoaderBinary()),
                        new ExportFile("-loader.prg", C64Basic.Tokenize(listing)),
                        new ExportFile("-loader.bas", Text(listing)),
                    };
                }),
            new("C64.Acme", "C64 ACME source", ".asm", typeof(C64Bitmap), "Bitmap, screen and color RAM as !byte data",
                (m, o, f) => new[] { new ExportFile("", Text(((C64Bitmap)m).ToAcme(o, Id(o, f), ((C64Bitmap)m).Describe(o, "ACME source")))) }),
            new("C64.AcmeViewer", "C64 ACME source and viewer", ".asm", typeof(C64Bitmap), "Data source plus a separate viewer source (BASIC stub, SYS 2061)",
                (m, o, f) =>
                {
                    var bitmap = (C64Bitmap)m;
                    var name = Id(o, f);
                    var viewerPrg = Path.GetFileNameWithoutExtension(f) + "-viewer.prg";
                    return new[]
                    {
                        new ExportFile("", Text(bitmap.ToAcme(o, name, bitmap.Describe(o, "ACME source")))),
                        new ExportFile("-viewer.asm", Text(bitmap.ToAcmeViewer(name, FileNameOf(f), viewerPrg, o.Border))),
                    };
                }),
            new("C64Text.Acme", "C64 text screen, ACME source and viewer", ".asm", typeof(TextScreen), "Screen codes and colors plus a separate viewer source",
                (m, o, f) =>
                {
                    var screen = (TextScreen)m;
                    var name = Id(o, f);
                    var viewerPrg = Path.GetFileNameWithoutExtension(f) + "-viewer.prg";
                    return new[]
                    {
                        new ExportFile("", Text(screen.ToAcme(o, name, screen.DescribeText(o, "ACME source")))),
                        new ExportFile("-viewer.asm", Text(screen.ToAcmeViewer(name, FileNameOf(f), viewerPrg, o.Border))),
                    };
                }),
            new("C64Text.Basic", "C64 text screen, BASIC", ".prg", typeof(TextScreen), "BASIC program with the screen in DATA lines (.prg and .bas)",
                (m, o, f) =>
                {
                    var listing = ((TextScreen)m).ToBasicData(o.Border);
                    return new[] { new ExportFile("", C64Basic.Tokenize(listing)), new ExportFile(".bas", Text(listing)) };
                }),

            // ZX Spectrum
            new("Zx.Scr", "ZX Spectrum screen", ".scr", typeof(ZxScreen), "6912 bytes: bitmap and attributes",
                (m, o, f) => new[] { new ExportFile("", ((ZxScreen)m).ToScr()) }),
            new("Zx.Sjasm", "ZX sjasmplus source and viewer", ".asm", typeof(ZxScreen), "Data source plus a separate viewer source that writes a .sna",
                (m, o, f) =>
                {
                    var screen = (ZxScreen)m;
                    var name = Id(o, f);
                    var snapshot = Path.GetFileNameWithoutExtension(f) + ".sna";
                    return new[]
                    {
                        new ExportFile("", Text(screen.ToSjasm(o, name, screen.Describe(o, "sjasmplus source")))),
                        new ExportFile("-viewer.asm", Text(screen.ToSjasmViewer(name, FileNameOf(f), snapshot, o.Border))),
                    };
                }),

            // Amstrad CPC
            new("Cpc.Scr", "CPC screen with AMSDOS header", ".scr", typeof(CpcScreen), "16 KB screen for &C000 with the AMSDOS header, plus a BASIC loader (-loader.bas)",
                (m, o, f) =>
                {
                    var screen = (CpcScreen)m;
                    return new[]
                    {
                        new ExportFile("", screen.ToAmsdosScr(FileNameOf(f))),
                        new ExportFile("-loader.bas", Text(screen.ToBasicLoader(FileNameOf(f)))),
                    };
                }),
            new("Cpc.Raw", "CPC raw screen", ".bin", typeof(CpcScreen), "16 KB screen memory without header",
                (m, o, f) => new[] { new ExportFile("", ((CpcScreen)m).ToRaw()) }),
            new("Cpc.Sjasm", "CPC sjasmplus source and viewer", ".asm", typeof(CpcScreen), "Data source plus a separate viewer source (firmware calls)",
                (m, o, f) =>
                {
                    var screen = (CpcScreen)m;
                    var name = Id(o, f);
                    var binary = Path.GetFileNameWithoutExtension(f) + ".bin";
                    return new[]
                    {
                        new ExportFile("", Text(screen.ToSjasm(o, name, screen.Describe(o, "sjasmplus source")))),
                        new ExportFile("-viewer.asm", Text(screen.ToSjasmViewer(name, FileNameOf(f), binary))),
                    };
                }),
        };

        // Raw formats: their files get a .txt description
        static readonly HashSet<string> rawFormats = new() { "Amiga.Bpl", "Amiga.Ibpl", "Amiga.Palette", "C64.Raw", "C64.BasicLoader", "Zx.Scr", "Cpc.Scr", "Cpc.Raw" };

        static IReadOnlyList<ExportFile> AmigaRaw(AmigaPlanarImage image, ExportOptions options, bool interleaved)
            => new[]
            {
                new ExportFile("", image.ToRawPlanes(interleaved)),
                new ExportFile(".pal", image.ToPaletteFile(options.PaletteBits)),
            };

        /// <summary>Format with the id (case insensitive), or null.</summary>
        public static ExportFormat? Find(string id) => Formats.FirstOrDefault(f => f.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// Formats whose model can be built for the result: kept by the transformation, or encoded from the image.
        /// </summary>
        public static IReadOnlyList<ExportFormat> ForData(ImageData? image, TransformOptions? options, IReadOnlyList<object>? sourceData, ExportOptions? exportOptions = null)
        {
            var available = new List<ExportFormat>();
            var cache = new Dictionary<Type, bool>();
            foreach (var format in Formats)
            {
                if (!cache.TryGetValue(format.ModelType, out bool ok))
                {
                    try
                    {
                        MachineDataResolver.Resolve(format.ModelType, image, options, sourceData, exportOptions);
                        ok = true;
                    }
                    catch (ArgumentException)
                    {
                        ok = false;
                    }
                    cache[format.ModelType] = ok;
                }
                if (ok)
                    available.Add(format);
            }
            return available;
        }

        /// <summary>
        /// Writes an export: resolves the model, writes the main file at <paramref name="fileName"/>, the other files
        /// next to it (base name + suffix) and the <c>.txt</c> description of the raw formats.
        /// </summary>
        /// <returns>The paths written and the warnings of the encoder.</returns>
        /// <exception cref="ArgumentException">Unknown format, or a model that cannot be built for the image.</exception>
        public static (IReadOnlyList<string> Files, IReadOnlyList<string> Warnings) Export(string formatId, string fileName,
            ImageData? image, TransformOptions? transformOptions, IReadOnlyList<object>? sourceData, ExportOptions? options = null)
        {
            string sM = nameof(Export);
            options ??= new ExportOptions();
            var errors = options.Validate().ToList();
            if (errors.Count > 0)
                throw new ArgumentException($"export options not valid : {string.Join("; ", errors)}");
            var format = Find(formatId) ?? throw new ArgumentException($"unknown export format '{formatId}'");
            var model = MachineDataResolver.Resolve(format.ModelType, image, transformOptions, sourceData, options);
            var files = format.Write(model, options, fileName);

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
            if (options.Metadata && rawFormats.Contains(format.Id))
            {
                var metadata = model switch
                {
                    AmigaPlanarImage planar => planar.Describe(options, format.Name, format.Id == "Amiga.Ibpl", 16),
                    C64Bitmap bitmap => bitmap.Describe(options, format.Name),
                    ZxScreen zx => zx.Describe(options, format.Name),
                    CpcScreen cpc => cpc.Describe(options, format.Name),
                    _ => new ExportMetadata().Add("format", format.Name),
                };
                metadata.Add("files", string.Join(", ", written.Select(Path.GetFileName)));
                var path = fileName + ".txt";
                File.WriteAllText(path, metadata.ToText(), new UTF8Encoding(false));
                written.Add(path);
            }
            var warnings = (model as MachineDataModel)?.Warnings ?? Array.Empty<string>();
            LogMan.Debug(sC, sM, $"{format.Id} : {string.Join(", ", written)}{(warnings.Count > 0 ? $", {warnings.Count} warnings" : "")}");
            foreach (var warning in warnings)
                LogMan.Warning(sC, sM, $"{format.Id} : {warning}");
            return (written, warnings);
        }
    }
}
