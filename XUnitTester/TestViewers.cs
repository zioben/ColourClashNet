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
    /// Tests of the Atari ST exports, the ZX tape and the viewers, kept apart from the exports.
    /// </summary>
    public class TestViewers
    {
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

        static void AssertSameImage(ImageData expected, ImageData actual)
        {
            Assert.Equal(expected.Width, actual.Width);
            Assert.Equal(expected.Height, actual.Height);
            Assert.True(expected.GetMatrix().Cast<int>().SequenceEqual(actual.GetMatrix().Cast<int>()), "the images differ");
        }

        static string TempFolder() => Path.Combine(Path.GetTempPath(), $"cc_viewers_{Guid.NewGuid():N}");

        // ---------------------------------------------------------------- Atari ST

        [Theory]
        [InlineData(320, 200, 16, AtariStResolution.Low)]
        [InlineData(640, 200, 4, AtariStResolution.Medium)]
        [InlineData(640, 400, 2, AtariStResolution.High)]
        public void AtariSt_Screen_RoundTrip(int width, int height, int colors, AtariStResolution expected)
        {
            var image = RandomImage(width, height, colors, width + height);
            var screen = image.ToAtariStScreen();
            Assert.Equal(expected, screen.Resolution);
            Assert.Empty(screen.Warnings);
            AssertSameImage(image, screen.Render());
        }

        [Fact]
        public void AtariSt_Layout_AndPaletteWords()
        {
            var screen = new AtariStScreen(AtariStResolution.Low);
            screen.SetPixel(0, 0, 5);   // planes 0 and 2
            screen.SetPixel(17, 1, 8);  // plane 3 of the second group of line 1
            Assert.Equal(0x80, screen.Data[0]);
            Assert.Equal(0x00, screen.Data[2]);
            Assert.Equal(0x80, screen.Data[4]);
            Assert.Equal(0x40, screen.Data[160 + 8 + 6]);
            Assert.Equal(5, screen.GetPixel(0, 0));
            Assert.Equal(8, screen.GetPixel(17, 1));
            Assert.Equal(0x777, AtariStScreen.PaletteWord(0xFFFFFF, false));
            Assert.Equal(0xFFF, AtariStScreen.PaletteWord(0xFFFFFF, true));
            // STE: 4 bit value 0b0001 is stored as 0b1000
            Assert.Equal(0x800, AtariStScreen.PaletteWord(ColorIntExt.FromRGB(0x10, 0, 0), true));
            Assert.Throws<ArgumentException>(() => RandomImage(100, 100, 2, 1).ToAtariStScreen());
        }

        [Fact]
        public void AtariSt_Files()
        {
            var screen = RandomImage(320, 200, 16, 3).ToAtariStScreen();
            var degas = screen.ToDegas(false);
            Assert.Equal(32034, degas.Length);
            Assert.Equal(new byte[] { 0, 0 }, degas[..2]);
            Assert.Equal(screen.Data, degas[34..]);

            var neo = screen.ToNeo(false, "pic.neo");
            Assert.Equal(32128, neo.Length);
            Assert.Equal("PIC     .NEO", Encoding.ASCII.GetString(neo, 36, 12));
            Assert.Equal(320, (neo[58] << 8) | neo[59]);
            Assert.Equal(screen.Data, neo[128..]);

            // Degas Elite: decompress every plane of every line and rebuild the screen
            var elite = screen.ToDegasElite(false);
            Assert.Equal(0x80, elite[0]);
            var packed = elite.AsSpan(34, elite.Length - 34 - 32);
            var planes = AmigaExport.UnByteRun1(packed, 32000);
            var rebuilt = new byte[32000];
            for (int y = 0; y < 200; y++)
                for (int p = 0; p < 4; p++)
                    for (int w = 0; w < 20; w++)
                    {
                        int source = (y * 4 + p) * 40 + w * 2;
                        int target = y * 160 + w * 8 + p * 2;
                        rebuilt[target] = planes[source];
                        rebuilt[target + 1] = planes[source + 1];
                    }
            Assert.Equal(screen.Data, rebuilt);

            var source1 = screen.ToDevpac(new ExportOptions(), "pic");
            Assert.Contains("PIC_REZ\tEQU\t0", source1);
            Assert.Contains("pic_screen:", source1);
            Assert.Equal(32000 / 64, source1.Split("dc.l").Length - 1);
        }

        // ---------------------------------------------------------------- ZX tape

        [Fact]
        public void Zx_Tap_Blocks()
        {
            var screen = new ZxScreen();
            new Random(4).NextBytes(screen.Bitmap);
            var tap = screen.ToTap("photo");
            // Header block: length 19, flag 0, type 3 (code), name, length 6912, start 16384
            Assert.Equal(19, tap[0] | (tap[1] << 8));
            Assert.Equal(0x00, tap[2]);
            Assert.Equal(3, tap[3]);
            Assert.Equal("photo     ", Encoding.ASCII.GetString(tap, 4, 10));
            Assert.Equal(6912, tap[14] | (tap[15] << 8));
            Assert.Equal(16384, tap[16] | (tap[17] << 8));
            byte checksum = 0;
            for (int i = 2; i < 20; i++)
                checksum ^= tap[i];
            Assert.Equal(checksum, tap[20]);
            // Data block
            Assert.Equal(6914, tap[21] | (tap[22] << 8));
            Assert.Equal(0xFF, tap[23]);
            Assert.Equal(screen.ToScr(), tap[24..(24 + 6912)]);
            Assert.Equal(21 + 2 + 6914, tap.Length);

            var loader = screen.ToBasicLoaderTap("loader", "photo", 1);
            Assert.Equal(0, loader[3]);                       // program
            Assert.Equal(10, loader[16] | (loader[17] << 8)); // autostart line
            Assert.Contains((byte)0xAA, loader);              // SCREEN$

            // The viewer tape holds the loader (LOAD "" SCREEN$) and then the screen, ready for LOAD ""
            var viewer = ViewerRegistry.Find("Zx.Basic")!;
            Assert.Null(viewer.DataFormatId);
            var files = viewer.Write(screen, new ViewerOptions(), "photo-viewer.tap", "");
            var all = files.Single(f => f.Suffix.Length == 0).Content;
            var empty = screen.ToBasicLoaderTap("photo-view", "", 0);
            Assert.Equal(empty.Concat(screen.ToTap("photo-view")).ToArray(), all);
            Assert.Contains("LOAD \"\" SCREEN$", Encoding.ASCII.GetString(files.Single(f => f.Suffix == ".bas").Content));
            Assert.Equal(3, all[empty.Length + 3]);           // second file: code (the screen)
        }

        // ---------------------------------------------------------------- Amstrad CPC

        [Fact]
        public void Cpc_BasicViewer_WritesOneDisk()
        {
            var random = new Random(5);
            var screen = new CpcScreen(0);
            random.NextBytes(screen.Data);

            // The disk holds the ASCII loader DISC.BAS (RUN"DISC) and SCREEN.SCR with its AMSDOS header
            var viewer = ViewerRegistry.Find("Cpc.Basic")!;
            Assert.Null(viewer.DataFormatId);
            Assert.Equal(".dsk", viewer.Extension);
            var files = viewer.Write(screen, new ViewerOptions(), "out/photo-viewer.dsk", "");
            var disk = files.Single(f => f.Suffix.Length == 0).Content;
            Assert.Equal(CpcDisk.ImageSize, disk.Length);
            Assert.Equal("MV - CPCEMU Disk-File\r\nDisk-Info\r\n", Encoding.ASCII.GetString(disk, 0, 34));
            var listing = Encoding.ASCII.GetString(files.Single(f => f.Suffix == ".bas").Content);
            Assert.Contains("LOAD\"SCREEN.SCR\",&C000", listing);

            var content = CpcDisk.ReadFiles(disk);
            Assert.Equal(new[] { "DISC.BAS", "SCREEN.SCR" }, content.Select(f => f.Name));
            var loader = Encoding.ASCII.GetString(content[0].Content);
            Assert.StartsWith(listing.Replace("\n", "\r\n") + "\u001A", loader);
            var scr = screen.ToAmsdosScr("SCREEN.SCR");
            Assert.Equal(scr, content[1].Content.Take(scr.Length));
            Assert.Equal(17, content[1].Blocks);              // 128 + 16384 bytes in 1 KB blocks

            Assert.Equal("PHOTO-RO.SCR", CpcDisk.FileName("photo [roi].scr"));
            Assert.Equal("PICTURE", CpcDisk.FileName(""));
            Assert.Throws<ArgumentException>(() => CpcDisk.Build(Enumerable.Range(0, 12).Select(i => ($"F{i}", new byte[16384])).ToList()));
        }

        // ---------------------------------------------------------------- Viewers

        [Fact]
        public void Viewers_AreKeptApartFromTheExports()
        {
            Assert.All(ViewerRegistry.Viewers, v => Assert.Null(ExportRegistry.Find(v.Id + ".Viewer")));
            Assert.DoesNotContain(ExportRegistry.Formats, f => f.Id.Contains("Viewer", StringComparison.OrdinalIgnoreCase));
            // Every viewer reads a data format that exists and uses the same model
            foreach (var viewer in ViewerRegistry.Viewers.Where(v => v.DataFormatId != null))
                Assert.Equal(viewer.ModelType, ExportRegistry.Find(viewer.DataFormatId!)!.ModelType);
            // The 8 bit machines have an assembly and a BASIC viewer
            foreach (var group in new[] { "C64", "C64Text", "Zx", "Cpc" })
            {
                Assert.Contains(ViewerRegistry.Viewers, v => v.Group == group && v.Language.Contains("BASIC"));
                Assert.Contains(ViewerRegistry.Viewers, v => v.Group == group && !v.Language.Contains("BASIC"));
            }
            Assert.Equal("photo.asm", ViewerRegistry.DefaultDataFile(ViewerRegistry.Find("Zx.Sjasm")!, "out/photo-viewer.asm"));
            Assert.Equal("", ViewerRegistry.DefaultDataFile(ViewerRegistry.Find("Zx.Basic")!, "photo-viewer.tap"));
        }

        [Fact]
        public void C64_BasicViewers_WriteOneDisk()
        {
            var random = new Random(3);
            var bitmap = new C64Bitmap(C64BitmapMode.Multicolor);
            random.NextBytes(bitmap.Bitmap);
            random.NextBytes(bitmap.Screen);
            for (int i = 0; i < bitmap.Color.Length; i++)
                bitmap.Color[i] = (byte)random.Next(16);

            // The disk holds the loader first (LOAD"*",8 and the autostart) and then the picture read by the loader
            var viewer = ViewerRegistry.Find("C64.Basic")!;
            Assert.Null(viewer.DataFormatId);
            Assert.Equal(".d64", viewer.Extension);
            var files = viewer.Write(bitmap, new ViewerOptions(), "out/111648 [ROI]-viewer.d64", "");
            var disk = files.Single(f => f.Suffix.Length == 0).Content;
            Assert.Equal(C64Disk.ImageSize, disk.Length);
            var listing = Encoding.ASCII.GetString(files.Single(f => f.Suffix == ".bas").Content);
            Assert.Contains("LOAD\"PIC\",8,1", listing);
            var content = C64Disk.ReadFiles(disk);
            Assert.Equal(new[] { "111648 -ROI-", "PIC" }, content.Select(f => f.Name));
            Assert.Equal(C64Basic.Tokenize(listing), content[0].Content);
            Assert.Equal(bitmap.ToLoaderBinary(), content[1].Content);
            Assert.Equal((bitmap.ToLoaderBinary().Length + 253) / 254, content[1].Blocks);
            int bam = C64Disk.OffsetOf(18, 0);
            Assert.Equal("111648 -ROI-", new string(disk.Skip(bam + 0x90).Take(16).TakeWhile(b => b != 0xA0).Select(b => (char)b).ToArray()));
            // Free blocks: 664 on an empty disk, minus the files
            int free = Enumerable.Range(1, 35).Where(t => t != 18).Sum(t => disk[bam + 4 * t]);
            Assert.Equal(664 - content.Sum(f => f.Blocks), free);

            var text = new TextScreen(CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper), ColorTransformCbm64.HardwarePalette, 40, 25);
            var textFiles = ViewerRegistry.Find("C64Text.Basic")!.Write(text, new ViewerOptions(), "screen.d64", "");
            var textContent = C64Disk.ReadFiles(textFiles.Single(f => f.Suffix.Length == 0).Content);
            Assert.Equal(new[] { "VIEWER", "SCREEN" }, textContent.Select(f => f.Name));
            Assert.Equal(text.ToTextBinary(), textContent[1].Content);
            Assert.Equal("PICTURE", C64Disk.FileName(""));
        }

        [Fact]
        public void Viewers_Sources()
        {
            var screen = RandomImage(320, 200, 16, 5).ToAtariStScreen();
            var viewer = screen.ToDevpacViewer("pic", "pic.s");
            Assert.Contains("INCLUDE \"pic.s\"", viewer);
            Assert.Contains("move.w\t#PIC_REZ,-(sp)", viewer);

            var text = new TextScreen(CharacterSet.BuiltIn(BuiltInCharacterSet.PetsciiUpper), ColorTransformCbm64.HardwarePalette, 40, 25);
            var loader = text.ToBasicLoader("screen", 0);
            Assert.Contains("LOAD\"SCREEN\",8,1", loader);
            Assert.NotEmpty(C64Basic.Tokenize(loader));
            Assert.Equal(2005, text.ToTextBinary().Length);
        }

        [Fact]
        public void Pipeline_ExportAndViewerSteps()
        {
            var folder = TempFolder();
            try
            {
                var pipeline = new PipelineDefinition
                {
                    Steps = new PipelineStep[]
                    {
                        new ExportStep { Format = "AtariSt.Devpac", File = "pic.s" },
                        new ViewerStep { Format = "AtariSt.Devpac", File = "pic-viewer.s" },
                        new ExportStep { Format = "AtariSt.Degas", File = "pic.pi1" },
                    },
                };
                var json = PipelineSerializer.Serialize(pipeline);
                Assert.Contains("\"$type\": \"Viewer\"", json);
                var result = new PipelineRunner { BaseDirectory = folder }.Run(PipelineSerializer.Deserialize(json), RandomImage(320, 200, 16, 6));
                Assert.True(result.IsSuccess, result.Message);
                Assert.Contains("INCLUDE \"pic.s\"", File.ReadAllText(Path.Combine(folder, "pic-viewer.s")));
                Assert.Equal(32034, new FileInfo(Path.Combine(folder, "pic.pi1")).Length);
                Assert.NotEmpty(new PipelineDefinition { Steps = new PipelineStep[] { new ViewerStep { Format = "Nope", File = "x" } } }.Validate());
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }
    }
}
