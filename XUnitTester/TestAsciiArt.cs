using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Pipeline;
using System.Text;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Tests of the character sets, the text art conversion, the exports and the C64 text modes.
    /// </summary>
    public class TestAsciiArt
    {
        // ---------------------------------------------------------------- Helpers

        static readonly int[] mono = { 0x000000, 0xFFFFFF };

        /// <summary>
        /// A screen with random codes and colors (foreground different from background).
        /// </summary>
        static TextScreen RandomScreen(CharacterSet set, IReadOnlyList<int> palette, int columns, int rows, int seed, int sharedBackground = -1)
        {
            var random = new Random(seed);
            var screen = new TextScreen(set, palette, columns, rows) { SharedBackground = sharedBackground };
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    screen.Codes[r, c] = set.Glyphs[random.Next(set.Glyphs.Count)].Code;
                    int bg = sharedBackground >= 0 ? sharedBackground : random.Next(palette.Count);
                    int fg;
                    do fg = random.Next(palette.Count); while (fg == bg);
                    screen.Foreground[r, c] = fg;
                    screen.Background[r, c] = bg;
                }
            return screen;
        }

        static void AssertSameImage(ImageData expected, ImageData actual)
        {
            Assert.Equal(expected.Width, actual.Width);
            Assert.Equal(expected.Height, actual.Height);
            var a = expected.GetMatrix();
            var b = actual.GetMatrix();
            for (int y = 0; y < expected.Height; y++)
                for (int x = 0; x < expected.Width; x++)
                    Assert.True(a[y, x] == b[y, x], $"pixel ({x},{y}) is {b[y, x]:X6}, expected {a[y, x]:X6}");
        }

        /// <summary>
        /// Writes <paramref name="text"/> with the ASCII set, white on black.
        /// </summary>
        static TextScreen WriteText(string text)
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Ascii);
            var screen = new TextScreen(set, mono, text.Length, 1);
            for (int i = 0; i < text.Length; i++)
            {
                screen.Codes[0, i] = text[i];
                screen.Foreground[0, i] = 1;
                screen.Background[0, i] = 0;
            }
            return screen;
        }

        // ---------------------------------------------------------------- Character sets

        [Theory]
        [InlineData(BuiltInCharacterSet.Ascii, 95, 8, 8)]
        [InlineData(BuiltInCharacterSet.Cp437, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.PetsciiUpper, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.PetsciiLower, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.PetUpper, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.PetLower, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.Atascii, 256, 8, 8)]
        [InlineData(BuiltInCharacterSet.BbcMicro, 95, 8, 8)]
        [InlineData(BuiltInCharacterSet.Zx81, 128, 8, 8)]
        [InlineData(BuiltInCharacterSet.Quadrants, 16, 8, 8)]
        [InlineData(BuiltInCharacterSet.Sextants, 64, 6, 9)]
        [InlineData(BuiltInCharacterSet.Braille, 256, 8, 16)]
        public void BuiltInSets_HaveTheExpectedGlyphs(BuiltInCharacterSet name, int count, int width, int height)
        {
            var set = CharacterSet.BuiltIn(name);
            Assert.Equal(count, set.Glyphs.Count);
            Assert.Equal(width, set.GlyphWidth);
            Assert.Equal(height, set.GlyphHeight);
            Assert.All(set.Glyphs, g => Assert.False(string.IsNullOrEmpty(g.Text)));
        }

        [Fact]
        public void Petscii_UsesTheScreenCodesAndTheReverseCharacters()
        {
            var upper = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper);
            var lower = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiLower);
            Assert.Equal("A", upper.Find(1)!.Text);
            Assert.Equal("@", upper.Find(0)!.Text);
            Assert.Equal("a", lower.Find(1)!.Text);
            // Set 2: upper case letters at $41-$5A, the same bitmaps as $01-$1A of set 1
            Assert.Equal(upper.Find(1)!.ToPattern(), lower.Find(0x41)!.ToPattern());
            // 128-255: reverse of 0-127
            var a = upper.Find(1)!;
            var reverse = upper.Find(129)!;
            Assert.True(reverse.IsReverse);
            Assert.False(a.IsReverse);
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    Assert.NotEqual(a[x, y], reverse[x, y]);
        }

        [Fact]
        public void Cp437_HasTheBlockElements()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437);
            Assert.Equal("█", set.Find(0xDB)!.Text);
            Assert.Equal(64, set.Find(0xDB)!.ForegroundPixels.Count);
            Assert.Equal("▀", set.Find(0xDF)!.Text);
            Assert.Equal(32, set.Find(0xDF)!.ForegroundPixels.Count);
            Assert.Equal("░", set.Find(0xB0)!.Text);
            Assert.Equal("☺", set.Find(1)!.Text);
        }

        [Fact]
        public void BlockSets_UseTheUnicodeBlocks()
        {
            var sextants = CharacterSet.BuiltIn(BuiltInCharacterSet.Sextants);
            Assert.Equal(char.ConvertFromUtf32(0x1FB00), sextants.Find(1)!.Text);
            Assert.Equal("▌", sextants.Find(21)!.Text);
            Assert.Equal("█", sextants.Find(63)!.Text);
            Assert.Equal(char.ConvertFromUtf32(0x1FB3B), sextants.Find(62)!.Text);
            var quadrants = CharacterSet.BuiltIn(BuiltInCharacterSet.Quadrants);
            Assert.Equal("▀", quadrants.Find(3)!.Text);
            Assert.Equal(16, quadrants.Find(1)!.ForegroundPixels.Count);
            var braille = CharacterSet.BuiltIn(BuiltInCharacterSet.Braille);
            Assert.Equal("⣿", braille.Find(255)!.Text);
        }

        [Fact]
        public void RawRom_ReadsTheSameGlyphsAsTheBuiltInSet()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper);
            var rom = new byte[256 * 8];
            foreach (var glyph in set.Glyphs)
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                        if (glyph[x, y])
                            rom[glyph.Code * 8 + y] |= (byte)(0x80 >> x);
            var loaded = CharacterSet.FromRawRom(rom, "chargen", reverseFrom: 128);
            Assert.Equal(256, loaded.Glyphs.Count);
            foreach (var glyph in set.Glyphs)
            {
                Assert.Equal(glyph.ToPattern(), loaded.Find(glyph.Code)!.ToPattern());
                Assert.Equal(glyph.IsReverse, loaded.Find(glyph.Code)!.IsReverse);
            }
        }

        [Fact]
        public void TileSheet_RoundTrip()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437);
            var sheet = set.ToTileSheet(16);
            Assert.Equal(128, sheet.Width);
            Assert.Equal(128, sheet.Height);
            var loaded = CharacterSet.FromTileSheet(sheet, set.ToDescriptor("cp437.png", 16));
            Assert.Equal(set.Glyphs.Count, loaded.Glyphs.Count);
            for (int i = 0; i < set.Glyphs.Count; i++)
            {
                Assert.Equal(set.Glyphs[i].Code, loaded.Glyphs[i].Code);
                Assert.Equal(set.Glyphs[i].ToPattern(), loaded.Glyphs[i].ToPattern());
                Assert.Equal(set.Glyphs[i].Text, loaded.Glyphs[i].Text);
            }
        }

        // ---------------------------------------------------------------- Conversion

        [Theory]
        [InlineData(BuiltInCharacterSet.Cp437)]
        [InlineData(BuiltInCharacterSet.PetsciiUpper)]
        [InlineData(BuiltInCharacterSet.Sextants)]
        public void Convert_RenderedScreen_IsFoundExactly(BuiltInCharacterSet name)
        {
            var set = CharacterSet.BuiltIn(name);
            var palette = ColorTransformEGA.HardwarePalette;
            var source = RandomScreen(set, palette, 12, 7, 42);
            var image = source.Render();

            var screen = TextArtConverter.Convert(image, set, palette, new AsciiArtOptions());
            Assert.Equal(0, screen.Error, 6);
            AssertSameImage(image, screen.Render());
        }

        [Fact]
        public void Convert_FixedColors_ReadsTheText()
        {
            var image = WriteText("HELLO, WORLD 42!").Render();
            var options = new AsciiArtOptions { CharacterSet = BuiltInCharacterSet.Ascii, ColorMode = TextColorMode.FixedColors, Palette = TextPalette.Mono };
            var screen = TextArtConverter.Convert(image, CharacterSet.BuiltIn(BuiltInCharacterSet.Ascii), mono, options);
            Assert.Equal("HELLO, WORLD 42!\n", screen.ToText());
            Assert.All(Enumerable.Range(0, screen.Columns), c => Assert.Equal(1, screen.Foreground[0, c]));
        }

        [Fact]
        public void Convert_SharedBackground_FindsTheBackgroundAndUsesItEverywhere()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper);
            var palette = ColorTransformCbm64.HardwarePalette;
            var source = RandomScreen(set, palette, 10, 6, 7, sharedBackground: 6);
            var options = new AsciiArtOptions { CharacterSet = BuiltInCharacterSet.PetsciiUpper, Palette = TextPalette.C64, ColorMode = TextColorMode.SharedBackground };

            var screen = TextArtConverter.Convert(source.Render(), set, palette, options);
            Assert.Equal(6, screen.SharedBackground);
            Assert.All(Enumerable.Range(0, screen.Rows * screen.Columns), i => Assert.Equal(6, screen.Background[i / screen.Columns, i % screen.Columns]));
            Assert.Equal(0, screen.Error, 6);
        }

        [Fact]
        public void Convert_ForegroundColorCount_LimitsTheForeground()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.PetUpper);
            var palette = ColorTransformCbm64.HardwarePalette;
            var image = RandomScreen(set, palette, 8, 4, 3).Render();
            var options = new AsciiArtOptions { Palette = TextPalette.C64, ColorMode = TextColorMode.SharedBackground, ForegroundColorCount = 8 };
            var screen = TextArtConverter.Convert(image, set, palette, options);
            Assert.All(Enumerable.Range(0, screen.Rows * screen.Columns), i => Assert.InRange(screen.Foreground[i / screen.Columns, i % screen.Columns], 0, 7));
        }

        [Fact]
        public void Convert_WithoutReverse_UsesNoReverseCharacter()
        {
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper);
            var palette = ColorTransformCbm64.HardwarePalette;
            var image = RandomScreen(set, palette, 8, 4, 11).Render();
            var screen = TextArtConverter.Convert(image, set, palette, new AsciiArtOptions { AllowReverse = false, ExcludedCodes = new[] { 32 } });
            Assert.All(Enumerable.Range(0, screen.Rows * screen.Columns), i =>
            {
                int code = screen.Codes[i / screen.Columns, i % screen.Columns];
                Assert.InRange(code, 0, 127);
                Assert.NotEqual(32, code);
            });
        }

        [Fact]
        public void Convert_PartialCells_CoverTheImage()
        {
            var image = new ImageData().Create(21, 10, 0xFFFFFF);
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437);
            var screen = TextArtConverter.Convert(image, set, mono, new AsciiArtOptions());
            Assert.Equal(3, screen.Columns);
            Assert.Equal(2, screen.Rows);
            AssertSameImage(image, screen.Render(21, 10));
        }

        [Fact]
        public void Convert_Blurred_DrawsMidGrayWithHalfTheDots()
        {
            var image = new ImageData().Create(32, 32, 0x808080);
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437);
            var options = new AsciiArtOptions { ColorMode = TextColorMode.FixedColors, ErrorMetric = TextErrorMetric.Blurred };
            var screen = TextArtConverter.Convert(image, set, mono, options);
            int dots = set.Find(screen.Codes[0, 0])!.ForegroundPixels.Count;
            Assert.InRange(dots, 24, 40);
        }

        [Fact]
        public void Convert_ErrorDiffusion_KeepsTheMeanBrightness()
        {
            var image = new ImageData().Create(64, 64, 0x404040);
            var set = CharacterSet.BuiltIn(BuiltInCharacterSet.Quadrants);
            var options = new AsciiArtOptions { ColorMode = TextColorMode.FixedColors, ErrorDiffusion = 1 };
            var withoutDiffusion = TextArtConverter.Convert(image, set, mono, options with { ErrorDiffusion = 0 }).Render();
            var withDiffusion = TextArtConverter.Convert(image, set, mono, options).Render();

            static double Mean(ImageData img) => img.GetMatrix().Cast<int>().Average(c => c.ToR());
            Assert.Equal(0, Mean(withoutDiffusion), 1);
            Assert.InRange(Mean(withDiffusion), 64 - 20, 64 + 20);
        }

        // ---------------------------------------------------------------- Transformations

        [Fact]
        public void AsciiArt_Transformation_KeepsTheSourceSize()
        {
            var image = RandomScreen(CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437), ColorTransformEGA.HardwarePalette, 6, 3, 5).Render(45, 22);
            using var transform = ColorTransformBase.CreateTransform(new AsciiArtOptions());
            var result = transform.Process(image);
            Assert.True(result.IsSuccess, result.Message);
            Assert.Equal(45, result.DataOut!.Width);
            Assert.Equal(22, result.DataOut.Height);
            var screen = ((ITextScreenSource)transform).Screen;
            Assert.NotNull(screen);
            Assert.Equal(6, screen!.Columns);
            Assert.Equal(3, screen.Rows);
        }

        [Fact]
        public void AsciiArt_MissingCharacterSetFile_Fails()
        {
            using var transform = ColorTransformBase.CreateTransform(new AsciiArtOptions { CharacterSetFile = "missing-charset.json" });
            var result = transform.Process(new ImageData().Create(16, 16, 0));
            Assert.False(result.IsSuccess);
            Assert.Contains("character set", result.Message);
        }

        [Theory]
        [InlineData(ColorTransformCbm64.C64VideoMode.TextPetsciiUpper)]
        [InlineData(ColorTransformCbm64.C64VideoMode.TextPetsciiLower)]
        public void C64_TextModes_ProduceAScreen(ColorTransformCbm64.C64VideoMode mode)
        {
            var set = CharacterSet.BuiltIn(mode == ColorTransformCbm64.C64VideoMode.TextPetsciiUpper ? BuiltInCharacterSet.PetsciiUpper : BuiltInCharacterSet.PetsciiLower);
            var source = RandomScreen(set, ColorTransformCbm64.HardwarePalette, 40, 25, 9, sharedBackground: 0);
            using var transform = new ColorTransformCbm64 { Options = new C64Options { VideoMode = mode } };
            var result = transform.Process(source.Render());
            Assert.True(result.IsSuccess, result.Message);
            Assert.NotNull(transform.Screen);
            Assert.Equal(0, transform.Screen!.SharedBackground);
            Assert.Equal(0, transform.Screen.Error, 6);
            Assert.Equal(2001, transform.Screen.ToC64Screen().Length);
        }

        [Fact]
        public void AsciiArtOptions_JsonRoundTrip()
        {
            var options = new AsciiArtOptions
            {
                CharacterSet = BuiltInCharacterSet.Zx81,
                Palette = TextPalette.Custom,
                UserPalette = new[] { 0x112233, 0xFFEEDD },
                ColorMode = TextColorMode.FixedColors,
                ForegroundColor = 0xFFEEDD,
                ErrorMetric = TextErrorMetric.Blurred,
                ExcludedCodes = new[] { 8, 9 },
                ErrorDiffusion = 0.5,
            };
            var json = TransformOptionsSerializer.Serialize(options);
            Assert.Contains("\"$type\": \"AsciiArt\"", json);
            Assert.Contains("\"Zx81\"", json);
            var loaded = Assert.IsType<AsciiArtOptions>(TransformOptionsSerializer.Deserialize(json));
            Assert.Equal(options.CharacterSet, loaded.CharacterSet);
            Assert.Equal(options.UserPalette, loaded.UserPalette);
            Assert.Equal(options.ExcludedCodes, loaded.ExcludedCodes);
            Assert.Equal(options.ErrorDiffusion, loaded.ErrorDiffusion);
            Assert.Empty(loaded.Validate());
        }

        [Fact]
        public void AsciiArtOptions_Validate_FindsTheErrors()
        {
            var errors = new AsciiArtOptions { Palette = TextPalette.Custom, ErrorDiffusion = 2, ForegroundColorCount = -1 }.Validate().ToList();
            Assert.Equal(3, errors.Count);
        }

        // ---------------------------------------------------------------- Export

        [Fact]
        public void Export_TextAnsiAndC64()
        {
            var screen = WriteText("AB");
            Assert.Equal("AB\n", screen.ToText());
            var ansi = Encoding.UTF8.GetString(screen.ToAnsi());
            Assert.Equal("\u001b[97;40mAB\u001b[0m\r\n", ansi);

            var cp437 = CharacterSet.BuiltIn(BuiltInCharacterSet.Cp437);
            var blocks = new TextScreen(cp437, ColorTransformEGA.HardwarePalette, 1, 1);
            blocks.Codes[0, 0] = 0xDB;
            blocks.Foreground[0, 0] = 4;
            Assert.Equal(new byte[] { 0x1B, (byte)'[', (byte)'3', (byte)'1', (byte)';', (byte)'4', (byte)'0', (byte)'m', 0xDB }, blocks.ToAnsi().Take(9).ToArray());

            var c64 = new TextScreen(CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper), ColorTransformCbm64.HardwarePalette, 2, 1) { SharedBackground = 6 };
            c64.Codes[0, 1] = 0x81;
            c64.Foreground[0, 1] = 14;
            Assert.Equal(new byte[] { 0, 0x81, 0, 14, 6 }, c64.ToC64Screen());
        }

        [Fact]
        public void Pipeline_ExportText_WritesTheScreen()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"cc_text_{Guid.NewGuid():N}");
            try
            {
                var pipeline = new PipelineDefinition
                {
                    Name = "text",
                    Steps = new PipelineStep[]
                    {
                        new TransformStep { Options = new AsciiArtOptions { CharacterSet = BuiltInCharacterSet.Ascii, ColorMode = TextColorMode.FixedColors, Palette = TextPalette.Mono } },
                        new ExportTextStep { File = "out.txt" },
                        new ExportTextStep { File = "out.ans" },
                    },
                };
                var json = PipelineSerializer.Serialize(pipeline);
                Assert.Contains("\"ExportText\"", json);
                var runner = new PipelineRunner { BaseDirectory = folder };
                var result = runner.Run(PipelineSerializer.Deserialize(json), WriteText("HI!").Render());
                Assert.True(result.IsSuccess, result.Message);
                Assert.Equal("HI!\n", File.ReadAllText(Path.Combine(folder, "out.txt")));
                Assert.True(File.Exists(Path.Combine(folder, "out.ans")));
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Pipeline_ExportTextWithoutTextTransformation_Fails()
        {
            var pipeline = new PipelineDefinition { Steps = new PipelineStep[] { new ExportTextStep { File = "out.txt" } } };
            var result = new PipelineRunner().Run(pipeline, new ImageData().Create(8, 8, 0));
            Assert.False(result.IsSuccess);
            Assert.Contains("text screen", result.Message);
        }
    }
}
