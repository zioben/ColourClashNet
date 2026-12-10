using ColourClashNet.Imaging.Text;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// How the two colors of every text cell are chosen.
    /// </summary>
    public enum TextColorMode
    {
        /// <summary>Any foreground and background per cell (PC text mode, ANSI art).</summary>
        Free,
        /// <summary>The same foreground and background everywhere (classic ASCII art, ZX81, monochrome terminals).</summary>
        FixedColors,
        /// <summary>One background for the whole screen, a free foreground per cell (C64 and VIC-20 text mode).</summary>
        SharedBackground,
    }

    /// <summary>
    /// Error used to compare a cell with a character.
    /// </summary>
    public enum TextErrorMetric
    {
        /// <summary>Color distance of every pixel (<see cref="TransformOptions.DistanceMode"/>): the most faithful colors.</summary>
        Pixel,
        /// <summary>Luminance difference of every pixel: monochrome sets and shapes.</summary>
        Luminance,
        /// <summary>Blurred cell against blurred character: the shape counts more, gives the typical text art look.</summary>
        Blurred,
    }

    /// <summary>
    /// Palette of the text cells.
    /// </summary>
    public enum TextPalette
    {
        /// <summary>IBM CGA / EGA 16 colors (PC text mode).</summary>
        Cga16,
        /// <summary>Commodore 64 16 colors (the first 8 are the VIC-20 foreground colors).</summary>
        C64,
        /// <summary>8 digital colors (teletext, BBC Micro, Sharp MZ).</summary>
        Digital8,
        /// <summary>Black and white.</summary>
        Mono,
        /// <summary>Atari 8 bit text mode: dark and light blue (approximation of the default colors).</summary>
        Atari,
        /// <summary>The colors of <see cref="TransformOptions.UserPalette"/>.</summary>
        Custom,
    }

    /// <summary>
    /// Options of <see cref="ColorTransformAsciiArt"/>: every cell of the image becomes the character of
    /// <see cref="CharacterSet"/> and the two colors of <see cref="Palette"/> that approximate it best.
    /// <para/>
    /// The image is not resized: resize it first to columns x rows cells (e.g. 320 x 200 for a 40 x 25 C64 screen).
    /// Dithering is not used: see <see cref="ErrorDiffusion"/>.
    /// </summary>
    public sealed record AsciiArtOptions : TransformOptions
    {
        /// <inheritdoc/>
        public override ColorTransformType TransformType => ColorTransformType.ColorReductionAsciiArt;

        /// <summary>
        /// Built-in character set, used when <see cref="CharacterSetFile"/> is empty.
        /// </summary>
        [Category("Text"), Description("Built-in character set (used when CharacterSetFile is empty)")]
        public BuiltInCharacterSet CharacterSet { get; init; } = BuiltInCharacterSet.Cp437;

        /// <summary>
        /// Character set file: a <c>.json</c> tile sheet descriptor or a raw 8x8 ROM (e.g. your own C64 <c>chargen</c>).
        /// </summary>
        [Category("Text"), Description("Character set file: .json tile sheet descriptor, or raw 8x8 ROM; empty = built-in set")]
        public string CharacterSetFile { get; init; } = "";

        /// <summary>
        /// Palette of the cells.
        /// </summary>
        [Category("Text"), Description("Palette of the cells (Custom = UserPalette)")]
        public TextPalette Palette { get; init; } = TextPalette.Cga16;

        /// <summary>
        /// How the colors of the cells are chosen.
        /// </summary>
        [Category("Text"), Description("Free colors, fixed colors, or one background for the whole screen")]
        public TextColorMode ColorMode { get; init; } = TextColorMode.Free;

        /// <summary>
        /// Foreground of <see cref="TextColorMode.FixedColors"/> (the nearest palette color is used).
        /// </summary>
        [Category("Text"), Description("Foreground color of the FixedColors mode")]
        [JsonConverter(typeof(ColorJsonConverter))]
        public int ForegroundColor { get; init; } = ColorIntExt.FromRGB(255, 255, 255);

        /// <summary>
        /// Background of <see cref="TextColorMode.FixedColors"/>, and of <see cref="TextColorMode.SharedBackground"/>
        /// when <see cref="AutoBackground"/> is off.
        /// </summary>
        [Category("Text"), Description("Background color of FixedColors, and of SharedBackground without AutoBackground")]
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; } = ColorIntExt.FromRGB(0, 0, 0);

        /// <summary>
        /// <see cref="TextColorMode.SharedBackground"/>: tries the most frequent colors as background and keeps the best.
        /// </summary>
        [Category("Text"), Description("SharedBackground: chooses the background automatically")]
        public bool AutoBackground { get; init; } = true;

        /// <summary>
        /// Foreground limited to the first colors of the palette (0 = all; 8 for the VIC-20).
        /// </summary>
        [Category("Text"), Description("Foreground limited to the first N palette colors (0 = all)")]
        public int ForegroundColorCount { get; init; }

        /// <summary>
        /// Error used to compare a cell with a character.
        /// </summary>
        [Category("Text"), Description("Pixel colors, luminance, or blurred shapes")]
        public TextErrorMetric ErrorMetric { get; init; } = TextErrorMetric.Pixel;

        /// <summary>
        /// Allows the reverse characters of the sets that have them (PETSCII, ATASCII, ZX81).
        /// </summary>
        [Category("Text"), Description("Allows the reverse characters (PETSCII, ATASCII, ZX81)")]
        public bool AllowReverse { get; init; } = true;

        /// <summary>
        /// Codes never used.
        /// </summary>
        [Category("Text"), Description("Character codes never used")]
        public IReadOnlyList<int> ExcludedCodes { get; init; } = Array.Empty<int>();

        /// <summary>
        /// Commodore multicolor characters: a cell is either a normal character (foreground 0-7) or a multicolor one,
        /// whose pixel pairs show the background (00), two colors shared by the screen (01, 10) or the cell color 0-7 (11).
        /// Needs <see cref="TextColorMode.SharedBackground"/> and at least 8 palette colors; the blurred metric is used as pixel metric.
        /// </summary>
        [Category("Text"), Description("Commodore multicolor characters (shared background, 2 shared colors, cell color 0-7)")]
        public bool MulticolorCharacters { get; init; }

        /// <summary>
        /// Part (0-1) of the error of every cell spread to the next cells (Floyd-Steinberg weights);
        /// 0 disables it and lets the cells run in parallel.
        /// </summary>
        [Category("Text"), Description("Error spread to the next cells, 0-1 (0 = off)")]
        public double ErrorDiffusion { get; init; }

        /// <summary>
        /// Colors of <see cref="Palette"/>.
        /// </summary>
        public IReadOnlyList<int> GetPaletteColors() => Palette switch
        {
            TextPalette.C64 => ColorTransformCbm64.HardwarePalette,
            TextPalette.Digital8 => new[] { 0x000000, 0x0000FF, 0xFF0000, 0xFF00FF, 0x00FF00, 0x00FFFF, 0xFFFF00, 0xFFFFFF },
            TextPalette.Mono => new[] { 0x000000, 0xFFFFFF },
            TextPalette.Atari => new[] { 0x004A8E, 0x6CA0DC },
            TextPalette.Custom => UserPalette,
            _ => ColorTransformEGA.HardwarePalette,
        };

        /// <summary>
        /// Character set: <see cref="CharacterSetFile"/> when given, otherwise the built-in <see cref="CharacterSet"/>.
        /// </summary>
        /// <exception cref="IOException">The file cannot be read.</exception>
        public CharacterSet LoadCharacterSet()
            => string.IsNullOrWhiteSpace(CharacterSetFile)
                ? Imaging.Text.CharacterSet.BuiltIn(CharacterSet)
                : Imaging.Text.CharacterSet.Load(CharacterSetFile);

        /// <inheritdoc/>
        public override IEnumerable<string> Validate()
        {
            foreach (var error in base.Validate())
                yield return error;
            if (!Enum.IsDefined(CharacterSet))
                yield return $"{nameof(CharacterSet)} {CharacterSet} is not valid";
            if (!Enum.IsDefined(Palette))
                yield return $"{nameof(Palette)} {Palette} is not valid";
            if (!Enum.IsDefined(ColorMode))
                yield return $"{nameof(ColorMode)} {ColorMode} is not valid";
            if (!Enum.IsDefined(ErrorMetric))
                yield return $"{nameof(ErrorMetric)} {ErrorMetric} is not valid";
            if (Palette == TextPalette.Custom && (UserPalette == null || UserPalette.Count == 0))
                yield return $"{nameof(Palette)} {Palette} needs the colors in {nameof(UserPalette)}";
            if (ForegroundColorCount < 0)
                yield return $"{nameof(ForegroundColorCount)} must not be negative (is {ForegroundColorCount})";
            if (ErrorDiffusion is < 0 or > 1 || double.IsNaN(ErrorDiffusion))
                yield return $"{nameof(ErrorDiffusion)} must be between 0 and 1 (is {ErrorDiffusion})";
            if (MulticolorCharacters && ColorMode != TextColorMode.SharedBackground)
                yield return $"{nameof(MulticolorCharacters)} needs {nameof(ColorMode)} SharedBackground";
            if (MulticolorCharacters && Palette == TextPalette.Custom && (UserPalette?.Count ?? 0) < 8)
                yield return $"{nameof(MulticolorCharacters)} needs at least 8 palette colors";
            if (ExcludedCodes == null)
                yield return $"{nameof(ExcludedCodes)} is missing (use an empty list)";
        }
    }
}
