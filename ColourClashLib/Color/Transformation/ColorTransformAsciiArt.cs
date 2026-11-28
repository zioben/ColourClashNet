using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// Text art: every cell of the glyph size becomes the character of a character set, with the two palette colors,
    /// that approximates it best (see <see cref="TextArtConverter"/>).
    /// <para/>
    /// The output image is the rendered screen, cut to the source size; <see cref="Screen"/> holds the codes and colors
    /// for the text, ANSI and C64 exports. Dithering is bypassed: use <see cref="AsciiArtOptions.ErrorDiffusion"/>.
    /// </summary>
    public class ColorTransformAsciiArt : ColorTransformBase<AsciiArtOptions>, ITextScreenSource
    {
        static readonly string sC = nameof(ColorTransformAsciiArt);

        /// <summary>
        /// Creates the transformation.
        /// </summary>
        public ColorTransformAsciiArt()
        {
            Description = "Replace the image with the characters of a character set";
        }

        /// <inheritdoc/>
        public TextScreen? Screen { get; private set; }

        /// <summary>
        /// Converts the source image into characters.
        /// </summary>
        protected override ColorTransformResult ExecuteTransform(CancellationToken token)
        {
            string sM = nameof(ExecuteTransform);
            BypassDithering = true;
            Screen = null;
            CharacterSet characterSet;
            try
            {
                characterSet = Options.LoadCharacterSet();
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                LogMan.Error(sC, sM, $"{Type} : character set {Options.CharacterSetFile} not loaded : {ex.Message}", ex);
                return ColorTransformResult.CreateErrorResult(sC, sM, ImageSource, null, $"{Type} : character set not loaded : {ex.Message}", ex);
            }
            var palette = Options.GetPaletteColors();
            LogDebug(sC, sM, $"{Type} : {characterSet}, {Options.Palette} palette ({palette.Count} colors), {Options.ColorMode}, {Options.ErrorMetric}");
            try
            {
                var screen = TextArtConverter.Convert(ImageSource, characterSet, palette, Options, token);
                Screen = screen;
                return ColorTransformResult.CreateValidResult(ImageSource, screen.Render(ImageSource.Width, ImageSource.Height));
            }
            catch (ArgumentException ex)
            {
                LogMan.Error(sC, sM, $"{Type} : {ex.Message}", ex);
                return ColorTransformResult.CreateErrorResult(sC, sM, ImageSource, null, $"{Type} : {ex.Message}", ex);
            }
        }
    }
}
