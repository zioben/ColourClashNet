using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Pipeline;
using System.Text;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Tests of the machine data models, the encoders and the export formats.
    /// </summary>
    public class TestExport
    {
        // ---------------------------------------------------------------- Helpers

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

        /// <summary>Image with <paramref name="colors"/> random colors from a fixed set.</summary>
        static ImageData RandomImage(int width, int height, int colors, int seed)
        {
            var random = new Random(seed);
            var palette = Enumerable.Range(0, colors).Select(i => ColorIntExt.FromRGB((i * 37) % 256, (i * 91) % 256, (i * 151) % 256)).ToArray();
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    matrix[y, x] = palette[random.Next(colors)];
            return new ImageData().Create(matrix);
        }

        /// <summary>Smooth color image, many colors.</summary>
        static ImageData Gradient(int width, int height)
        {
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    matrix[y, x] = ColorIntExt.FromRGB(x * 255 / width, y * 255 / height, (x + y) * 255 / (width + height));
            return new ImageData().Create(matrix);
        }

        static string TempFolder() => Path.Combine(Path.GetTempPath(), $"cc_export_{Guid.NewGuid():N}");

        // ---------------------------------------------------------------- Generic

        [Fact]
        public void IndexedImage_RoundTrip_AndLimit()
        {
            var image = RandomImage(17, 9, 5, 1);
            var indexed = image.ToIndexedImage();
            Assert.Equal(5, indexed.Palette.Count);
            Assert.Equal(4, indexed.BitsPerPixel);
            AssertSameImage(image, indexed.Render());
            Assert.Throws<ArgumentException>(() => Gradient(64, 64).ToIndexedImage());
        }

        [Fact]
        public void Code_PackedPixels_AndArrays()
        {
            var image = RandomImage(10, 2, 2, 3).ToIndexedImage();
            var (values, bits, perRow) = image.PixelValues(new ExportOptions { PackPixels = true });
            Assert.Equal(8, bits);
            Assert.Equal(2, perRow);
            Assert.Equal(4, values.Length);
            // First pixel in the highest bit
            Assert.Equal(image.Indexes[0], values[0] >> 7);

            var c = image.ToSourceCode(CodeLanguage.C, new ExportOptions(), "logo");
            Assert.Contains("#define LOGO_WIDTH 10", c);
            Assert.Contains("static const uint8_t logo_pixels[20]", c);
            var cpp = image.ToSourceCode(CodeLanguage.Cpp, new ExportOptions { Rows = true }, "logo");
            Assert.Contains("std::array<std::array<std::uint8_t, 10>, 2> logo_pixels", cpp);
            var cs = image.ToSourceCode(CodeLanguage.CSharp, new ExportOptions { PixelFormat = ExportPixelFormat.Rgb565 }, "logo");
            Assert.Contains("public static readonly ushort[] Pixels", cs);
            var py = image.ToSourceCode(CodeLanguage.Python, new ExportOptions { Python = PythonContainer.Bytes }, "logo");
            Assert.Contains("logo_pixels = bytes((", py);
            Assert.Equal(20, py.Split("logo_pixels")[1].Split("0x").Length - 1);
        }

        [Fact]
        public void Text_Formats()
        {
            var image = RandomImage(3, 2, 3, 4).ToIndexedImage();
            Assert.Equal(2, image.ToCsv().Trim().Split('\n').Length);
            Assert.StartsWith("P3\n", image.ToPpm());
            var xpm = image.ToXpm("img");
            Assert.Contains("\"3 2 3 1\"", xpm);
            Assert.Contains("\"width\": 3", image.ToJson());
        }

        // ---------------------------------------------------------------- Amiga

        [Fact]
        public void Amiga_Planes_SequentialAndInterleaved()
        {
            var image = RandomImage(20, 3, 6, 5);
            var planar = image.ToAmigaPlanar();
            Assert.Equal(3, planar.Depth);
            Assert.Equal(4, planar.BytesPerRow(16));
            Assert.Equal(8, planar.BytesPerRow(64));
            AssertSameImage(image, planar.Render());

            var planes = planar.GetPlanes();
            var sequential = planar.ToRawPlanes(false);
            var interleaved = planar.ToRawPlanes(true);
            Assert.Equal(3 * 4 * 3, sequential.Length);
            Assert.Equal(planes[1][4], sequential[12 + 4]);      // plane 1, row 1
            Assert.Equal(planes[1][4], interleaved[(1 * 3 + 1) * 4]); // row 1, plane 1
            // Bit of pixel (0,0) in plane 0
            Assert.Equal(planar.Pixels[0] & 1, planes[0][0] >> 7);
        }

        [Fact]
        public void Amiga_Palette_12And24Bit()
        {
            var planar = new ImageData().Create(new[,] { { 0x12AB34, 0xFFFFFF } }).ToAmigaPlanar();
            Assert.Equal(new byte[] { 0x01, 0xA3, 0x0F, 0xFF }, planar.ToPaletteFile(12));
            Assert.Equal(new byte[] { 0x12, 0xAB, 0x34, 0xFF, 0xFF, 0xFF }, planar.ToPaletteFile(24));
        }

        [Fact]
        public void ByteRun1_RoundTrip()
        {
            var random = new Random(9);
            foreach (int length in new[] { 1, 2, 3, 40, 129, 300, 1000 })
            {
                var data = new byte[length];
                for (int i = 0; i < length; i++)
                    data[i] = (byte)(random.Next(4) == 0 ? random.Next(256) : (i / 7) % 3);
                var packed = AmigaExport.ByteRun1(data);
                Assert.Equal(data, AmigaExport.UnByteRun1(packed, length));
            }
            Assert.Equal(new byte[] { 0x81, 0x00 }, AmigaExport.ByteRun1(new byte[128]));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Ilbm_CanBeReadBack(bool compress)
        {
            var image = RandomImage(37, 5, 9, 6);
            var planar = image.ToAmigaPlanar();
            var file = planar.ToIlbm(compress);
            Assert.Equal("FORM", Encoding.ASCII.GetString(file, 0, 4));
            Assert.Equal(file.Length - 8, (file[4] << 24) | (file[5] << 16) | (file[6] << 8) | file[7]);
            Assert.Equal("ILBM", Encoding.ASCII.GetString(file, 8, 4));
            var chunks = new Dictionary<string, byte[]>();
            int offset = 12;
            while (offset < file.Length)
            {
                var id = Encoding.ASCII.GetString(file, offset, 4);
                int length = (file[offset + 4] << 24) | (file[offset + 5] << 16) | (file[offset + 6] << 8) | file[offset + 7];
                chunks[id] = file[(offset + 8)..(offset + 8 + length)];
                offset += 8 + length + (length % 2);
            }
            Assert.Equal(new[] { "BMHD", "CMAP", "CAMG", "BODY" }, chunks.Keys.ToArray());
            var bmhd = chunks["BMHD"];
            Assert.Equal(37, (bmhd[0] << 8) | bmhd[1]);
            Assert.Equal(5, (bmhd[2] << 8) | bmhd[3]);
            Assert.Equal(4, bmhd[8]);
            Assert.Equal(compress ? 1 : 0, bmhd[10]);
            Assert.Equal(27, chunks["CMAP"].Length);
            int bytesPerRow = 6;
            var body = compress ? AmigaExport.UnByteRun1(chunks["BODY"], bytesPerRow * 4 * 5) : chunks["BODY"];
            Assert.Equal(planar.ToRawPlanes(true), body);
        }

        [Theory]
        [InlineData(ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham6, AmigaScreenMode.Ham6)]
        [InlineData(ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham8, AmigaScreenMode.Ham8)]
        [InlineData(ColorTransformCbmAmiga.EnumAmigaVideoMode.ExtraHalfBright, AmigaScreenMode.ExtraHalfBright)]
        public void Amiga_Transformation_KeepsExactMachineData(ColorTransformCbmAmiga.EnumAmigaVideoMode videoMode, AmigaScreenMode expected)
        {
            using var transform = new ColorTransformCbmAmiga { Options = new AmigaOptions { VideoMode = videoMode } };
            var result = transform.Process(Gradient(48, 16));
            Assert.True(result.IsSuccess, result.Message);
            var planar = Assert.IsType<AmigaPlanarImage>(Assert.Single(transform.MachineData));
            Assert.Equal(expected, planar.Mode);
            Assert.Empty(planar.Warnings);
            AssertSameImage(result.DataOut!, planar.Render());
            // HAM needs the base palette kept by the transformation; EHB can be encoded from the image alone
            if (expected == AmigaScreenMode.ExtraHalfBright)
                AssertSameImage(result.DataOut!, ((AmigaPlanarImage)MachineDataResolver.Resolve(typeof(AmigaPlanarImage), result.DataOut, transform.Options, null)).Render());
            else
                Assert.Throws<ArgumentException>(() => MachineDataResolver.Resolve(typeof(AmigaPlanarImage), result.DataOut, transform.Options, null));
        }

        [Fact]
        public void Amiga_LinePalettes()
        {
            // Two groups of 2 lines with different colors
            var image = new ImageData().Create(new[,]
            {
                { 0x000000, 0xFF0000 }, { 0xFF0000, 0x000000 },
                { 0x00FF00, 0x0000FF }, { 0x0000FF, 0x00FF00 },
            });
            var planar = image.ToAmigaPlanar(AmigaScreenMode.Normal, null, 2);
            Assert.Equal(1, planar.Depth);
            Assert.Equal(2, planar.LinePalettes!.Count);
            AssertSameImage(image, planar.Render());
            var viewer = planar.ToAsmOneViewer("pic", "pic.s");
            Assert.Contains("dc.w\t$2e07,$fffe", viewer);
        }

        [Fact]
        public void AsmOne_Source_AlignmentAndViewer()
        {
            var planar = RandomImage(64, 4, 16, 7).ToAmigaPlanar();
            var source = planar.ToAsmOne(new ExportOptions { Fetch = AgaFetchMode.X4, PaletteBits = 24 }, "pic");
            Assert.Contains("\tCNOP\t0,8\n", source);
            Assert.Contains("PIC_BPR\tEQU\t8", source);
            Assert.Contains("pic_plane3:", source);
            Assert.Contains("pic_palette_hi:", source);
            Assert.Contains("\tdc.l\t", source);
            var viewer = planar.ToAsmOneViewer("pic", "pic.s");
            Assert.Contains("INCLUDE\t\"pic.s\"", viewer);
            Assert.Contains("$0100,$4200", viewer);
            // AGA, 7 planes (100 colors): BPU 7, ECSENA, 24 bit palette in 4 banks
            var agaImage = RandomImage(64, 16, 100, 8).ToAmigaPlanar();
            Assert.Equal(7, agaImage.Depth);
            var aga = agaImage.ToAsmOneViewer("x", "x.s");
            Assert.Contains("$0100,$7201", aga);
            Assert.Contains("BPLCON3: bank 3, low nibbles", aga);
            Assert.Throws<ArgumentException>(() => RandomImage(336, 2, 4, 8).ToAmigaPlanar().ToAsmOneViewer("x", "x.s"));
        }

        // ---------------------------------------------------------------- C64

        static C64Bitmap RandomC64(C64BitmapMode mode, int seed)
        {
            var random = new Random(seed);
            var bitmap = new C64Bitmap(mode);
            random.NextBytes(bitmap.Bitmap);
            random.NextBytes(bitmap.Screen);
            for (int i = 0; i < bitmap.Color.Length; i++)
                bitmap.Color[i] = (byte)random.Next(16);
            bitmap.Background = 6;
            return bitmap;
        }

        [Theory]
        [InlineData(C64BitmapMode.Hires)]
        [InlineData(C64BitmapMode.Multicolor)]
        public void C64_Bitmap_RoundTrip(C64BitmapMode mode)
        {
            var image = RandomC64(mode, 11).Render();
            var encoded = image.ToC64Bitmap(mode);
            Assert.Empty(encoded.Warnings);
            AssertSameImage(image, encoded.Render());
        }

        [Fact]
        public void C64_Koala_AndLoaderLayout()
        {
            var bitmap = RandomC64(C64BitmapMode.Multicolor, 12);
            var koala = bitmap.ToKoala();
            Assert.Equal(10003, koala.Length);
            Assert.Equal(new byte[] { 0x00, 0x60 }, koala[..2]);
            Assert.Equal(bitmap.Screen[0], koala[2 + 8000]);
            Assert.Equal(bitmap.Background, koala[^1]);
            Assert.Throws<ArgumentException>(() => RandomC64(C64BitmapMode.Hires, 1).ToKoala());

            var loader = bitmap.ToLoaderBinary();
            Assert.Equal(new byte[] { 0x00, 0x5C }, loader[..2]);
            Assert.Equal(bitmap.Bitmap[5], loader[2 + 0x400 + 5]);
            Assert.Equal(bitmap.Color[7], loader[2 + 0x7F40 - 0x5C00 + 7]);
            Assert.Equal(bitmap.Background, loader[^1]);
        }

        [Fact]
        public void C64_Basic_Tokenizer()
        {
            var program = C64Basic.Tokenize("10 PRINT\"HI\":GOTO 10\n20 DATA 1,TO\n");
            Assert.Equal(new byte[]
            {
                0x01, 0x08,
                0x10, 0x08, 0x0A, 0x00, 0x99, 0x22, 0x48, 0x49, 0x22, 0x3A, 0x89, 0x20, 0x31, 0x30, 0x00,
                0x1B, 0x08, 0x14, 0x00, 0x83, 0x20, 0x31, 0x2C, 0x54, 0x4F, 0x00,
                0x00, 0x00,
            }, program);
            var listing = RandomC64(C64BitmapMode.Multicolor, 1).ToBasicLoader("pic", 0);
            Assert.Contains("LOAD\"PIC\",8,1", listing);
            Assert.Contains("POKE 53270,216", listing);
            Assert.NotEmpty(C64Basic.Tokenize(listing));
        }

        [Fact]
        public void C64_Sources()
        {
            var bitmap = RandomC64(C64BitmapMode.Hires, 2);
            var data = bitmap.ToAcme(new ExportOptions(), "pic");
            Assert.Contains("pic_bitmap", data);
            Assert.Equal(8000 / 16 + 1000 / 16 + 1 + 1000 / 16 + 1 + 1, data.Split("!byte").Length - 1);
            var viewer = bitmap.ToAcmeViewer("pic", "pic.asm", "pic-viewer.prg", 0);
            Assert.Contains("!source \"pic.asm\"", viewer);
            Assert.Contains("lda #$08\n\tsta $d016", viewer);

            var screen = new TextScreen(CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiLower), ColorTransformCbm64.HardwarePalette, 40, 25) { SharedBackground = 6 };
            Assert.Contains("lda #$17", screen.ToAcmeViewer("t", "t.asm", "t.prg", 0));
            var basic = screen.ToBasicData(0);
            Assert.Contains("POKE 53272,23", basic);
            Assert.Equal(125, basic.Split("DATA").Length - 1);
        }

        // ---------------------------------------------------------------- ZX Spectrum and CPC

        [Fact]
        public void Zx_Screen_RoundTrip()
        {
            Assert.Equal(256, ZxScreen.BitmapOffset(0, 1));
            Assert.Equal(32, ZxScreen.BitmapOffset(0, 8));
            Assert.Equal(2048, ZxScreen.BitmapOffset(0, 64));
            var random = new Random(13);
            var screen = new ZxScreen();
            random.NextBytes(screen.Bitmap);
            for (int i = 0; i < 768; i++)
                screen.Attributes[i] = (byte)random.Next(128);
            var image = screen.Render();
            var encoded = image.ToZxScreen();
            Assert.Empty(encoded.Warnings);
            AssertSameImage(image, encoded.Render());
            Assert.Equal(6912, encoded.ToScr().Length);
            Assert.Throws<ArgumentException>(() => RandomImage(10, 10, 2, 1).ToZxScreen());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Cpc_Screen_RoundTrip(int mode)
        {
            var random = new Random(mode + 20);
            var screen = new CpcScreen(mode);
            for (int y = 0; y < 200; y++)
                for (int b = 0; b < 80; b++)
                    screen.Data[CpcScreen.LineOffset(y) + b] = (byte)random.Next(256);
            for (int pen = 0; pen < screen.PenCount; pen++)
                screen.Inks[pen] = (pen * 5 + 3) % 27;
            var image = screen.Render();
            var encoded = image.ToCpcScreen(mode);
            Assert.Empty(encoded.Warnings);
            AssertSameImage(image, encoded.Render());
            // Wide pixels: the doubled image gives the same screen
            if (mode == 0)
                AssertSameImage(image, ImageTools.DoubleXResolution(image).ToCpcScreen(0).Render());
        }

        [Fact]
        public void Cpc_PixelEncoding_AndAmsdosHeader()
        {
            Assert.Equal(0x88, CpcScreen.EncodePixel(1, 3, 0));
            Assert.Equal(0x80, CpcScreen.EncodePixel(0, 1, 0));
            Assert.Equal(0x08, CpcScreen.EncodePixel(0, 2, 0));
            Assert.Equal(0x40, CpcScreen.EncodePixel(0, 1, 1));
            Assert.Equal(0x01, CpcScreen.EncodePixel(2, 1, 7));
            Assert.Equal(0x54, CpcScreen.HardwareColor(0));
            Assert.Equal(ColorIntExt.FromRGB(0x00, 0x80, 0x00), CpcScreen.FirmwareColor(9));

            var header = Z80Export.AmsdosHeader("pic.scr", 0xC000, 0x4000, 0);
            Assert.Equal("PIC     SCR", Encoding.ASCII.GetString(header, 1, 11));
            Assert.Equal(2, header[18]);
            Assert.Equal(0xC0, header[22]);
            Assert.Equal(0x40, header[25]);
            int checksum = header.Take(67).Sum(b => b);
            Assert.Equal(checksum, header[67] | (header[68] << 8));
        }

        // ---------------------------------------------------------------- Registry and pipeline

        [Fact]
        public void Registry_WritesFilesAndDescriptions()
        {
            var folder = TempFolder();
            try
            {
                var image = RandomC64(C64BitmapMode.Multicolor, 3).Render();
                var options = new C64Options { VideoMode = ColorTransformCbm64.C64VideoMode.Multicolor };
                var formats = ExportRegistry.ForData(image, options, null).Select(f => f.Id).ToList();
                Assert.Contains("C64.Koala", formats);
                Assert.Contains("Amiga.Ilbm", formats);
                Assert.DoesNotContain("Zx.Scr", formats);
                Assert.DoesNotContain("C64Text.Acme", formats);

                var (files, warnings) = ExportRegistry.Export("C64.Raw", Path.Combine(folder, "pic.bitmap"), image, options, null);
                Assert.Empty(warnings);
                Assert.Equal(new[] { "pic.bitmap", "pic.screen", "pic.color", "pic.bitmap.txt" }, files.Select(Path.GetFileName).ToArray());
                var description = File.ReadAllText(Path.Combine(folder, "pic.bitmap.txt"));
                Assert.Contains("multicolor bitmap", description);

                (files, _) = ExportRegistry.Export("Amiga.Bpl", Path.Combine(folder, "pic.bpl"), image, null, null, new ExportOptions { PaletteBits = 12 });
                Assert.Contains(files, f => f.EndsWith("pic.pal"));
                Assert.Contains("12 bit", File.ReadAllText(Path.Combine(folder, "pic.bpl.txt")));
                Assert.Throws<ArgumentException>(() => ExportRegistry.Export("Nope", Path.Combine(folder, "x"), image, null, null));
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Pipeline_ExportStep()
        {
            var folder = TempFolder();
            try
            {
                var pipeline = new PipelineDefinition
                {
                    Steps = new PipelineStep[]
                    {
                        new TransformStep { Options = new AmigaOptions { VideoMode = ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham6 } },
                        new ExportStep { Format = "Amiga.Ilbm", File = "ham.iff" },
                        new ExportStep { Format = "Code.Python", File = "ham.py", Options = new ExportOptions { Name = "ham" } },
                    },
                };
                var json = PipelineSerializer.Serialize(pipeline);
                Assert.Contains("\"$type\": \"Export\"", json);
                var result = new PipelineRunner { BaseDirectory = folder }.Run(PipelineSerializer.Deserialize(json), Gradient(32, 8));
                Assert.True(result.IsSuccess, result.Message);
                var iff = File.ReadAllBytes(Path.Combine(folder, "ham.iff"));
                Assert.Equal("ILBM", Encoding.ASCII.GetString(iff, 8, 4));
                Assert.Contains("ham_pixels", File.ReadAllText(Path.Combine(folder, "ham.py")));

                var invalid = new PipelineDefinition { Steps = new PipelineStep[] { new ExportStep { Format = "Nope", File = "x" } } };
                Assert.NotEmpty(invalid.Validate());
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }
    }
}
