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
    /// Exports write data only; the programs that show the data are in <see cref="Viewers.ViewerRegistry"/>.
    /// <para/>
    /// The extension methods (<see cref="CodeExport"/>, <see cref="AmigaExport"/>, <see cref="AtariExport"/>, <see cref="C64Export"/>, <see cref="Z80Export"/>)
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

            // Tile based consoles (TilePalettes transformation)
            new("Console.Binary", "Console tiles, map and palettes", ".chr", typeof(TileMap), "Tiles (.chr), map (.map) and palettes (.pal) in the layout of the console, and description",
                (m, o, f) =>
                {
                    var map = (TileMap)m;
                    return new[] { new ExportFile("", map.ToTileData()), new ExportFile(".map", map.ToMapData()), new ExportFile(".pal", map.ToPaletteData()) };
                }),
            new("Console.C", "Console tiles, map and palettes (C)", ".h", typeof(TileMap), "C header with the tiles, the map and the palettes in the layout of the console",
                (m, o, f) => new[] { new ExportFile("", Text(((TileMap)m).ToCHeader(o, Id(o, f)))) }),

            // Atari ST
            new("AtariSt.Degas", "Degas", ".pi1", typeof(AtariStScreen), "Degas picture (.pi1 low, .pi2 medium, .pi3 high), 32034 bytes",
                (m, o, f) => new[] { new ExportFile("", ((AtariStScreen)m).ToDegas(o.AtariSte)) }),
            new("AtariSt.DegasElite", "Degas Elite compressed", ".pc1", typeof(AtariStScreen), "Degas Elite picture compressed line by line (.pc1 / .pc2 / .pc3)",
                (m, o, f) => new[] { new ExportFile("", ((AtariStScreen)m).ToDegasElite(o.AtariSte)) }),
            new("AtariSt.Neo", "NEOchrome", ".neo", typeof(AtariStScreen), "NEOchrome picture, 32128 bytes",
                (m, o, f) => new[] { new ExportFile("", ((AtariStScreen)m).ToNeo(o.AtariSte, f)) }),
            new("AtariSt.Raw", "Atari ST raw screen", ".raw", typeof(AtariStScreen), "32000 bytes of screen, palette (.pal, 16 words) and description",
                (m, o, f) => new[] { new ExportFile("", (byte[])((AtariStScreen)m).Data.Clone()), new ExportFile(".pal", ((AtariStScreen)m).ToPaletteFile(o.AtariSte)) }),
            new("AtariSt.Devpac", "Atari ST Devpac source", ".s", typeof(AtariStScreen), "Palette and screen as dc.w / dc.l data",
                (m, o, f) => new[] { new ExportFile("", Text(((AtariStScreen)m).ToDevpac(o, Id(o, f), ((AtariStScreen)m).Describe(o, "Devpac source")))) }),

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
            new("C64.Prg", "C64 binary", ".prg", typeof(C64Bitmap), "Binary loaded at $5C00 (screen, bitmap at $6000, color RAM, background), for the BASIC viewer",
                (m, o, f) => new[] { new ExportFile("", ((C64Bitmap)m).ToLoaderBinary()) }),
            new("C64.Acme", "C64 ACME source", ".asm", typeof(C64Bitmap), "Bitmap, screen and color RAM as !byte data",
                (m, o, f) => new[] { new ExportFile("", Text(((C64Bitmap)m).ToAcme(o, Id(o, f), ((C64Bitmap)m).Describe(o, "ACME source")))) }),
            new("C64Text.Prg", "C64 text screen binary", ".prg", typeof(TextScreen), "Binary loaded at $C000: screen codes, colors, background, for the BASIC viewer",
                (m, o, f) => new[] { new ExportFile("", ((TextScreen)m).ToTextBinary()) }),
            new("C64Text.Acme", "C64 text screen, ACME source", ".asm", typeof(TextScreen), "Screen codes, colors and background as !byte data",
                (m, o, f) => new[] { new ExportFile("", Text(((TextScreen)m).ToAcme(o, Id(o, f), ((TextScreen)m).DescribeText(o, "ACME source")))) }),

            // ZX Spectrum
            new("Zx.Scr", "ZX Spectrum screen", ".scr", typeof(ZxScreen), "6912 bytes: bitmap and attributes",
                (m, o, f) => new[] { new ExportFile("", ((ZxScreen)m).ToScr()) }),
            new("Zx.Tap", "ZX Spectrum tape", ".tap", typeof(ZxScreen), "The screen as a CODE block on a tape, for LOAD \"name\" SCREEN$",
                (m, o, f) => new[] { new ExportFile("", ((ZxScreen)m).ToTap(Z80Export.TapeName(f))) }),
            new("Zx.Sjasm", "ZX sjasmplus source", ".asm", typeof(ZxScreen), "Bitmap and attributes as db data",
                (m, o, f) => new[] { new ExportFile("", Text(((ZxScreen)m).ToSjasm(o, Id(o, f), ((ZxScreen)m).Describe(o, "sjasmplus source")))) }),

            // Amstrad CPC
            new("Cpc.Scr", "CPC screen with AMSDOS header", ".scr", typeof(CpcScreen), "16 KB screen for &C000 with the AMSDOS header",
                (m, o, f) => new[] { new ExportFile("", ((CpcScreen)m).ToAmsdosScr(FileNameOf(f))) }),
            new("Cpc.Raw", "CPC raw screen", ".bin", typeof(CpcScreen), "16 KB screen memory without header",
                (m, o, f) => new[] { new ExportFile("", ((CpcScreen)m).ToRaw()) }),
            new("Cpc.Sjasm", "CPC sjasmplus source", ".asm", typeof(CpcScreen), "Mode, border, inks and screen as db data",
                (m, o, f) => new[] { new ExportFile("", Text(((CpcScreen)m).ToSjasm(o, Id(o, f), ((CpcScreen)m).Describe(o, "sjasmplus source")))) }),
        };

        // Raw formats: their files get a .txt description
        static readonly HashSet<string> rawFormats = new() { "Amiga.Bpl", "Amiga.Ibpl", "Amiga.Palette", "AtariSt.Raw", "C64.Raw", "C64.Prg", "C64Text.Prg", "Zx.Scr", "Zx.Tap", "Cpc.Scr", "Cpc.Raw", "Console.Binary" };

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
                    AtariStScreen atari => atari.Describe(options, format.Name),
                    TileMap tiles => tiles.Describe(options, format.Name),
                    TextScreen text => text.DescribeText(options, format.Name),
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
