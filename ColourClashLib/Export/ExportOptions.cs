using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>Pixel data of the code and text exports.</summary>
    public enum ExportPixelFormat
    {
        /// <summary>Palette index of every pixel (one byte, or packed with <see cref="ExportOptions.PackPixels"/>).</summary>
        Index,
        /// <summary>Three bytes per pixel: red, green, blue.</summary>
        Rgb888,
        /// <summary>One 16 bit value per pixel: 5 bits red, 6 green, 5 blue.</summary>
        Rgb565,
    }

    /// <summary>Python container of the arrays.</summary>
    public enum PythonContainer
    {
        /// <summary>List.</summary>
        List,
        /// <summary>Tuple.</summary>
        Tuple,
        /// <summary><c>bytes</c> (byte data only; palettes stay lists).</summary>
        Bytes,
    }

    /// <summary>AGA bitplane fetch mode: alignment of the planes and of the rows.</summary>
    public enum AgaFetchMode
    {
        /// <summary>16 bit fetch (OCS/ECS): word alignment, rows of 16 pixels.</summary>
        X1,
        /// <summary>32 bit fetch: long word alignment, rows of 32 pixels.</summary>
        X2,
        /// <summary>64 bit fetch: 8 byte alignment, rows of 64 pixels.</summary>
        X4,
    }

    /// <summary>C64 bitmap mode used by the export.</summary>
    public enum C64ExportMode
    {
        /// <summary>From the C64 transformation (hires when the image comes from another transformation).</summary>
        Auto,
        /// <summary>Hires: 2 colors per 8x8 cell.</summary>
        Hires,
        /// <summary>Multicolor: background plus 3 colors per 4x8 cell of wide pixels.</summary>
        Multicolor,
    }

    /// <summary>
    /// Settings of the exports. One record for every format: each format reads only the settings it uses.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed record ExportOptions
    {
        /// <summary>Base of the labels and identifiers (letters, digits, '_'); empty = the file name.</summary>
        [Category("Common"), Description("Base of labels and identifiers; empty = file name")]
        public string Name { get; init; } = "";

        /// <summary>Writes the <c>.txt</c> description next to the raw files.</summary>
        [Category("Common"), Description("Writes a .txt description next to the raw files")]
        public bool Metadata { get; init; } = true;

        /// <summary>Values per line of the code and assembly exports.</summary>
        [Category("Code"), Description("Values per line of code and assembly data")]
        public int ValuesPerLine { get; init; } = 16;

        /// <summary>Pixel data of the code and text exports.</summary>
        [Category("Code"), Description("Pixel data: palette index, RGB888 or RGB565")]
        public ExportPixelFormat PixelFormat { get; init; } = ExportPixelFormat.Index;

        /// <summary>Index data packed to 1, 2 or 4 bits per pixel when the palette allows it (every row starts on a byte).</summary>
        [Category("Code"), Description("Packs the indexes to 1/2/4 bits per pixel (rows start on a byte)")]
        public bool PackPixels { get; init; }

        /// <summary>One inner array per image row.</summary>
        [Category("Code"), Description("One inner array per row (2D)")]
        public bool Rows { get; init; }

        /// <summary>Python container.</summary>
        [Category("Code"), Description("Python: list, tuple or bytes")]
        public PythonContainer Python { get; init; } = PythonContainer.List;

        /// <summary>Amiga palette bits: 24 (AGA) or 12 (OCS/ECS, low bits dropped).</summary>
        [Category("Amiga"), Description("Palette: 24 bit (AGA) or 12 bit (OCS/ECS)")]
        public int PaletteBits { get; init; } = 24;

        /// <summary>ILBM: ByteRun1 compression of the body.</summary>
        [Category("Amiga"), Description("IFF ILBM: ByteRun1 compression")]
        public bool Compress { get; init; } = true;

        /// <summary>AsmOne: fetch mode (plane alignment with CNOP, row width).</summary>
        [Category("Amiga"), Description("AsmOne: fetch mode 1x (OCS), 2x, 4x (AGA)")]
        public AgaFetchMode Fetch { get; init; } = AgaFetchMode.X1;

        /// <summary>AsmOne: interleaved bitplanes (one row of every plane after the other).</summary>
        [Category("Amiga"), Description("AsmOne: interleaved bitplanes")]
        public bool Interleaved { get; init; }

        /// <summary>C64 bitmap mode.</summary>
        [Category("C64"), Description("Bitmap mode: from the transformation, hires or multicolor")]
        public C64ExportMode C64Mode { get; init; } = C64ExportMode.Auto;

        /// <summary>Atari STE palette: 4 bits per channel (12 bit) instead of the 3 bits of the ST.</summary>
        [Category("Atari ST"), Description("STE palette, 4 bits per channel (ST: 3 bits)")]
        public bool AtariSte { get; init; }

        /// <summary>Amstrad CPC mode (0, 1, 2), -1 = from the transformation or the image width.</summary>
        [Category("CPC"), Description("CPC mode 0/1/2, -1 = from the transformation")]
        public int CpcMode { get; init; } = -1;

        /// <summary>Source image, written in the descriptions (set by the pipeline and the UI).</summary>
        [Browsable(false)]
        public string Source { get; init; } = "";

        /// <summary>Transformation that produced the image, written in the descriptions.</summary>
        [Browsable(false)]
        public string Transformation { get; init; } = "";

        /// <summary>Returns the validation errors (empty when valid).</summary>
        public IEnumerable<string> Validate()
        {
            if (ValuesPerLine < 1 || ValuesPerLine > 256)
                yield return $"{nameof(ValuesPerLine)} must be between 1 and 256 (is {ValuesPerLine})";
            if (PaletteBits != 12 && PaletteBits != 24)
                yield return $"{nameof(PaletteBits)} must be 12 or 24 (is {PaletteBits})";
            if (!Enum.IsDefined(PixelFormat))
                yield return $"{nameof(PixelFormat)} {PixelFormat} is not valid";
            if (!Enum.IsDefined(Python))
                yield return $"{nameof(Python)} {Python} is not valid";
            if (!Enum.IsDefined(Fetch))
                yield return $"{nameof(Fetch)} {Fetch} is not valid";
            if (!Enum.IsDefined(C64Mode))
                yield return $"{nameof(C64Mode)} {C64Mode} is not valid";
            if (CpcMode is < -1 or > 2)
                yield return $"{nameof(CpcMode)} must be -1, 0, 1 or 2 (is {CpcMode})";
        }

        /// <summary>
        /// Identifier from <see cref="Name"/> or <paramref name="fileName"/>: letters, digits and '_', not starting with a digit.
        /// </summary>
        public string Identifier(string fileName) => MakeIdentifier(Name, fileName);

        /// <summary>
        /// Identifier from <paramref name="name"/>, or from <paramref name="fileName"/> when the name is empty.
        /// </summary>
        public static string MakeIdentifier(string? name, string fileName)
        {
            var raw = string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(fileName) : name;
            var sb = new StringBuilder();
            foreach (char c in raw)
                sb.Append(char.IsAsciiLetterOrDigit(c) ? c : '_');
            if (sb.Length == 0 || char.IsAsciiDigit(sb[0]))
                sb.Insert(0, "img_");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Description of an export, written as <c>key = value</c> lines next to the raw files and as comments in the sources.
    /// </summary>
    public sealed class ExportMetadata
    {
        readonly List<(string Key, string Value)> entries = new();

        /// <summary>Entries in order.</summary>
        public IReadOnlyList<(string Key, string Value)> Entries => entries;

        /// <summary>Adds an entry (values are converted with the invariant culture).</summary>
        public ExportMetadata Add(string key, object? value)
        {
            entries.Add((key, Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""));
            return this;
        }

        /// <summary>Value of <paramref name="key"/>, or null.</summary>
        public string? this[string key] => entries.FirstOrDefault(e => e.Key == key).Value;

        /// <summary>Text with one <c>key = value</c> line per entry.</summary>
        public string ToText(string linePrefix = "")
        {
            int width = entries.Count == 0 ? 0 : entries.Max(e => e.Key.Length);
            var sb = new StringBuilder();
            sb.Append(linePrefix).Append("ColourClashNet export").Append('\n');
            foreach (var (key, value) in entries)
                sb.Append(linePrefix).Append(key.PadRight(width)).Append(" = ").Append(value).Append('\n');
            return sb.ToString();
        }
    }

    /// <summary>
    /// One file produced by an export: the suffix added to the base name (".pal") or "" for the main file, and the content.
    /// </summary>
    public sealed record ExportFile(string Suffix, byte[] Content);
}
