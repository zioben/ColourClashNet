using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Tests of the C64 reference palettes and of the multicolor text mode.
    /// </summary>
    public class TestC64Palettes
    {
        static ImageData Gradient(int width, int height)
        {
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    matrix[y, x] = ColorIntExt.FromRGB(x * 255 / width, y * 255 / height, (x + y) * 255 / (width + height));
            return new ImageData().Create(matrix);
        }

        [Fact]
        public void ReferencePalettes_Have16DistinctColors()
        {
            foreach (var palette in Enum.GetValues<C64ReferencePalette>().Where(p => p != C64ReferencePalette.Custom))
            {
                var colors = ColorTransformCbm64.ReferencePalette(palette);
                Assert.Equal(16, colors.Count);
                Assert.Equal(16, colors.Distinct().Count());
            }
            Assert.Equal(ColorTransformCbm64.HardwarePalette, ColorTransformCbm64.ReferencePalette(C64ReferencePalette.Default));
            var custom = Enumerable.Range(0, 16).Select(i => i * 0x101010).ToArray();
            Assert.Equal(custom, ColorTransformCbm64.ReferencePalette(C64ReferencePalette.Custom, custom));
            Assert.Throws<ArgumentException>(() => ColorTransformCbm64.ReferencePalette(C64ReferencePalette.Custom, custom.Take(8).ToArray()));
            Assert.NotEmpty(new C64Options { ReferencePalette = C64ReferencePalette.Custom }.Validate());
        }

        [Theory]
        [InlineData(C64ReferencePalette.C64S)]
        [InlineData(C64ReferencePalette.Colodore)]
        public void Transformation_UsesTheReferencePalette(C64ReferencePalette palette)
        {
            var reference = ColorTransformCbm64.ReferencePalette(palette);
            using var hires = new ColorTransformCbm64 { Options = new C64Options { VideoMode = ColorTransformCbm64.C64VideoMode.HiRes, ReferencePalette = palette } };
            var result = hires.Process(Gradient(64, 32));
            Assert.True(result.IsSuccess, result.Message);
            Assert.All(result.DataOut!.GetMatrix().Cast<int>(), c => Assert.Contains(c & 0xFFFFFF, reference));

            // The enhanced palette is rebuilt from the reference
            var enhanced = ColorTransformCbm64.EnhancedPalette(reference);
            Assert.True(enhanced.Count > 16);
            using var debug = new ColorTransformCbm64 { Options = new C64Options { VideoMode = ColorTransformCbm64.C64VideoMode.DebugEnhancedPalette, ReferencePalette = palette } };
            var debugResult = debug.Process(Gradient(64, 32));
            Assert.All(debugResult.DataOut!.GetMatrix().Cast<int>(), c => Assert.Contains(c & 0xFFFFFF, enhanced));

            // The export reads the colors with the same palette
            var bitmap = (C64Bitmap)MachineDataResolver.Resolve(typeof(C64Bitmap), result.DataOut, hires.Options, null);
            Assert.Empty(bitmap.Warnings);
            Assert.True(result.DataOut.GetMatrix().Cast<int>().SequenceEqual(bitmap.Render().GetMatrix().Cast<int>()));
        }

        /// <summary>A screen where every cell is a multicolor character: background 0, shared colors 2 and 5, cell color 0-7.</summary>
        static TextScreen MulticolorScreen(int seed)
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper);
            var screen = new TextScreen(set, ColorTransformCbm64.HardwarePalette, 10, 6) { SharedBackground = 0, MulticolorColor1 = 2, MulticolorColor2 = 5 };
            var random = new Random(seed);
            for (int r = 0; r < 6; r++)
                for (int c = 0; c < 10; c++)
                {
                    screen.Codes[r, c] = random.Next(128);
                    screen.Foreground[r, c] = new[] { 1, 3, 4, 6, 7 }[random.Next(5)];
                    screen.Multicolor[r, c] = true;
                }
            return screen;
        }

        [Fact]
        public void MulticolorText_IsFoundExactly()
        {
            var source = MulticolorScreen(4);
            var image = source.Render();
            var options = new AsciiArtOptions
            {
                CharacterSet = BuiltInCharacterSet.PetsciiUpper,
                Palette = TextPalette.Custom,
                UserPalette = ColorTransformCbm64.HardwarePalette,
                ColorMode = TextColorMode.SharedBackground,
                AutoBackground = false,
                BackgroundColor = 0x000000,
                MulticolorCharacters = true,
            };
            var screen = TextArtConverter.Convert(image, CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper), ColorTransformCbm64.HardwarePalette, options);
            Assert.Equal(0, screen.Error, 6);
            Assert.True(screen.HasMulticolor);
            Assert.True(image.GetMatrix().Cast<int>().SequenceEqual(screen.Render().GetMatrix().Cast<int>()));
            // Every cell color of a multicolor screen is 0-7
            Assert.All(screen.Foreground.Cast<int>(), c => Assert.InRange(c, 0, 7));
        }

        [Fact]
        public void MulticolorText_FilesAndViewers()
        {
            var screen = MulticolorScreen(5);
            var full = new TextScreen(screen.CharacterSet, screen.Palette, 40, 25) { SharedBackground = 0, MulticolorColor1 = 2, MulticolorColor2 = 5 };
            full.Codes[0, 0] = 1;
            full.Foreground[0, 0] = 3;
            full.Multicolor[0, 0] = true;
            var data = full.ToC64Screen();
            Assert.Equal(2003, data.Length);
            Assert.Equal(3 | 8, data[1000]);                // color RAM bit 3: multicolor character
            Assert.Equal(new byte[] { 0, 2, 5 }, data[2000..]);
            Assert.Equal(2005, full.ToTextBinary().Length);
            Assert.Contains("sta $d022", full.ToAcmeViewer("t", "t.asm", "t.prg", 0));
            Assert.Contains("POKE 53282,PEEK(51153)", full.ToBasicLoader("t", 0));
            Assert.Contains("POKE 53282,2:POKE 53283,5:POKE 53270,216", full.ToBasicData(0));
            Assert.Contains("t_multicolor", full.ToAcme(new ExportOptions(), "t"));
        }

        [Fact]
        public void C64_MulticolorTextMode_KeepsTheLimits()
        {
            using var transform = new ColorTransformCbm64 { Options = new C64Options { VideoMode = ColorTransformCbm64.C64VideoMode.TextPetsciiUpperMulticolor } };
            var result = transform.Process(Gradient(80, 48));
            Assert.True(result.IsSuccess, result.Message);
            var screen = transform.Screen!;
            Assert.True(screen.HasMulticolor);
            Assert.All(screen.Foreground.Cast<int>(), c => Assert.InRange(c, 0, 7));
            Assert.True(result.DataOut!.GetMatrix().Cast<int>().SequenceEqual(screen.Render().GetMatrix().Cast<int>()));
        }
    }
}
