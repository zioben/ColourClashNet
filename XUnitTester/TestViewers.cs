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

        // ---------------------------------------------------------------- Amiga boot disk

        static int Word(byte[] data, int offset) => (data[offset] << 8) | data[offset + 1];

        static int Long(byte[] data, int offset) => (Word(data, offset) << 16) | Word(data, offset + 2);

        [Fact]
        public void Amiga_BootDisk()
        {
            var planar = RandomImage(304, 200, 32, 7).ToAmigaPlanar();
            var viewer = ViewerRegistry.Find("Amiga.Adf")!;
            Assert.Null(viewer.DataFormatId);
            var disk = Assert.Single(viewer.Write(planar, new ViewerOptions(), "out/my photo!.adf", "")).Content;
            Assert.Equal(AmigaDisk.Blocks * AmigaDisk.BlockSize, disk.Length);

            // Boot block: DOS type, checksum, root block, the code with the parameters filled in
            Assert.Equal("DOS\0", Encoding.ASCII.GetString(disk, 0, 4));
            Assert.Equal(AmigaDisk.BootChecksum(disk), (uint)Long(disk, 4));
            Assert.Equal(AmigaDisk.RootBlock, Long(disk, 8));
            Assert.Equal(AmigaDisk.BootCode[30..].ToArray(), disk[30..AmigaDisk.BootCode.Length]);
            int dataSize = Long(disk, 14), planesOffset = Long(disk, 18), planeStep = Long(disk, 22);
            int bytesPerRow = planar.BytesPerRow(16);
            Assert.Equal(0, dataSize % AmigaDisk.BlockSize);
            Assert.Equal(bytesPerRow * 200, planeStep);
            Assert.Equal(4, Word(disk, 26));             // 5 planes

            // Data from block 2: the copper list (bitplane moves at the offset of the parameter), then the planes
            const int data = 1024;
            Assert.Equal(new[] { 0x008E, 0x2C81, 0x0090, ((0x2C + 200) << 8) | (0x81 + 304) & 0xFF }, Enumerable.Range(0, 4).Select(i => Word(disk, data + i * 2)));
            Assert.Equal(0x5200, Word(disk, data + 18)); // BPLCON0: 5 planes, color
            // AGA registers at their OCS/ECS values: BPLCON3, BPLCON4, FMODE (1x fetch)
            Assert.Equal(new[] { 0x0106, 0x0C00, 0x010C, 0x0011, 0x01FC, 0x0000 }, Enumerable.Range(0, 6).Select(i => Word(disk, data + 36 + i * 2)));
            int copperPlanes = Word(disk, 28);
            for (int p = 0; p < 5; p++)
                Assert.Equal(new[] { 0xE0 + p * 4, 0, 0xE2 + p * 4, 0 }, Enumerable.Range(0, 4).Select(i => Word(disk, data + copperPlanes + p * 8 + i * 2)));
            Assert.Equal(0x0180, Word(disk, data + copperPlanes + 40));
            Assert.Equal(AmigaExport.Color12(planar.Palette[0]), Word(disk, data + copperPlanes + 42));
            var planes = planar.ToRawPlanes(false, 16);
            Assert.True(planesOffset + planes.Length <= dataSize);
            Assert.Equal(planes, disk[(data + planesOffset)..(data + planesOffset + planes.Length)]);

            // Empty OFS volume named after the file, the data blocks used in the bitmap
            int root = AmigaDisk.RootBlock * AmigaDisk.BlockSize;
            Assert.Equal(2, Long(disk, root));
            Assert.Equal(1, Long(disk, root + 0x1FC));
            Assert.Equal(-1, Long(disk, root + 0x138));
            Assert.Equal("my photo", Encoding.ASCII.GetString(disk, root + 0x1B1, disk[root + 0x1B0]));
            Assert.Equal(0u, Enumerable.Range(0, 128).Aggregate(0u, (sum, i) => unchecked(sum + (uint)Long(disk, root + i * 4))));
            int bitmap = root + AmigaDisk.BlockSize;
            Assert.Equal(0u, Enumerable.Range(0, 128).Aggregate(0u, (sum, i) => unchecked(sum + (uint)Long(disk, bitmap + i * 4))));
            bool Free(int block) => (Long(disk, bitmap + 4 + (block - 2) / 32 * 4) & (1 << ((block - 2) % 32))) != 0;
            int lastData = 2 + dataSize / AmigaDisk.BlockSize - 1;
            Assert.False(Free(2));
            Assert.False(Free(lastData));
            Assert.True(Free(lastData + 1));
            Assert.False(Free(AmigaDisk.RootBlock));
            Assert.False(Free(AmigaDisk.RootBlock + 1));
            Assert.True(Free(AmigaDisk.Blocks - 1));
            Assert.Equal("ColourClash", AmigaDisk.VolumeName("..."));
        }

        [Fact]
        public void Amiga_BootDisk_LinePalettesAndLimits()
        {
            // A palette every 16 lines on 256 lines: the copper list waits past line 255
            var planar = RandomImage(320, 256, 16, 3).ToAmigaPlanar();
            var lines = new AmigaPlanarImage(320, 256, 4, AmigaScreenMode.Normal, planar.Palette, planar.Pixels,
                Enumerable.Range(0, 16).Select(_ => planar.Palette).ToArray(), 16);
            var disk = lines.ToBootDisk("lines");
            var copper = Enumerable.Range(0, 1000).Select(i => Word(disk, 1024 + i * 2)).ToList();
            int wrap = copper.IndexOf(0xFFDF);
            Assert.True(wrap > 0 && copper[wrap + 1] == 0xFFFE);
            Assert.Equal(0x0C07, copper[wrap + 2]);      // line 0x2C + 14 * 16 = 268
            Assert.Throws<ArgumentException>(() => RandomImage(320, 257, 4, 1).ToAmigaPlanar().ToBootDisk("tall"));
            Assert.Throws<ArgumentException>(() => RandomImage(336, 16, 4, 1).ToAmigaPlanar().ToBootDisk("wide"));
            // Line palettes only on OCS/ECS images
            var aga = RandomImage(320, 32, 256, 2).ToAmigaPlanar();
            var agaLines = new AmigaPlanarImage(320, 32, 8, AmigaScreenMode.Normal, aga.Palette, aga.Pixels, new[] { aga.Palette, aga.Palette }, 16);
            Assert.Throws<ArgumentException>(() => agaLines.ToBootDisk("aga lines"));
        }

        /// <summary>Copper list of a boot disk, from block 2 up to the end word.</summary>
        static List<int> BootCopper(byte[] disk)
        {
            var copper = new List<int>();
            for (int offset = 1024; ; offset += 4)
            {
                copper.Add(Word(disk, offset));
                copper.Add(Word(disk, offset + 2));
                if (copper[^2] == 0xFFFF && copper[^1] == 0xFFFE)
                    return copper;
            }
        }

        [Fact]
        public void Amiga_BootDisk_Aga256()
        {
            var planar = RandomImage(320, 64, 256, 4).ToAmigaPlanar();
            Assert.Equal(8, planar.Depth);
            Assert.True(planar.NeedsAga);
            var disk = planar.ToBootDisk("aga");
            var copper = BootCopper(disk);
            Assert.Equal(0x0211, copper[9]);             // BPLCON0: BPU3 (8 planes), color, ECSENA
            Assert.Equal(0x0000, copper[13]);            // BPLCON2
            Assert.Equal(7, Word(disk, 26));             // 8 planes
            int copperPlanes = Word(disk, 28) / 2;
            Assert.Equal(0xFC, copper[copperPlanes + 7 * 4]); // BPL8PTH

            // Palette: for every bank of 32 colors BPLCON3 with the bank, high nibbles, BPLCON3 with LOCT, low nibbles
            int palette = copperPlanes + 8 * 4;
            for (int bank = 0; bank < 8; bank++)
            {
                int start = palette + bank * 132;
                Assert.Equal(new[] { 0x0106, 0x0C00 | (bank << 13) }, copper.GetRange(start, 2));
                Assert.Equal(new[] { 0x0106, 0x0E00 | (bank << 13) }, copper.GetRange(start + 66, 2));
                for (int i = 0; i < 32; i++)
                {
                    int rgb = planar.Palette[bank * 32 + i];
                    Assert.Equal(new[] { 0x0180 + i * 2, AmigaExport.Color12(rgb) }, copper.GetRange(start + 2 + i * 2, 2));
                    Assert.Equal(new[] { 0x0180 + i * 2, AmigaExport.Color12Low(rgb) }, copper.GetRange(start + 68 + i * 2, 2));
                }
            }
            Assert.Equal(new[] { 0x0106, 0x0C00, 0xFFFF, 0xFFFE }, copper.GetRange(palette + 8 * 132, 4));
            var planes = planar.ToRawPlanes(false, 16);
            int planesOffset = Long(disk, 18);
            Assert.Equal(planes, disk[(1024 + planesOffset)..(1024 + planesOffset + planes.Length)]);
        }

        [Fact]
        public void Amiga_BootDisk_Aga64AndHam8()
        {
            // Palette moves of a boot disk: from the end of the bitplane moves to the end of the copper list
            static List<int> Palette(AmigaPlanarImage image)
            {
                var disk = image.ToBootDisk("test");
                var copper = BootCopper(disk);
                int start = Word(disk, 28) / 2 + image.Depth * 4;
                return copper.GetRange(start, copper.Count - start - 2);
            }

            // 64 colors: 6 planes with KILLEHB, 2 banks of 32 colors
            var colors64 = RandomImage(320, 16, 64, 5).ToAmigaPlanar();
            Assert.Equal(6, colors64.Depth);
            Assert.True(colors64.NeedsAga);
            var copper = BootCopper(colors64.ToBootDisk("64"));
            Assert.Equal(0x6201, copper[9]);
            Assert.Equal(0x0200, copper[13]);
            var palette = Palette(colors64);
            Assert.Equal(2 * 132 + 2, palette.Count);
            Assert.Equal(new[] { 0x0106, 0x2E00 }, palette.GetRange(132 + 66, 2));

            // HAM8: 8 planes with HAM, the 64 base colors
            var ham8 = new AmigaPlanarImage(320, 16, 8, AmigaScreenMode.Ham8, colors64.Palette, new byte[320 * 16]);
            copper = BootCopper(ham8.ToBootDisk("ham8"));
            Assert.Equal(0x0A11, copper[9]);
            Assert.Equal(0x0000, copper[13]);
            Assert.Equal(palette, Palette(ham8));

            // 32 colors stay OCS/ECS: 12 bit color moves only
            var colors32 = RandomImage(320, 16, 32, 6).ToAmigaPlanar();
            Assert.False(colors32.NeedsAga);
            Assert.Equal(0x5200, BootCopper(colors32.ToBootDisk("32"))[9]);
            palette = Palette(colors32);
            Assert.Equal(64, palette.Count);
            Assert.Equal(Enumerable.Range(0, 32).Select(i => 0x0180 + i * 2), Enumerable.Range(0, 32).Select(i => palette[i * 2]));
        }

        [Fact]
        public void Amiga_AsmOneViewer_Aga()
        {
            var planar = RandomImage(320, 64, 256, 7).ToAmigaPlanar();
            var source = planar.ToAsmOneViewer("pic", "pic.s");
            Assert.Contains("; AGA, lores PAL, 320x64, 8 planes, Normal, 1x fetch", source);
            Assert.Contains("$0100,$0211,$0102,$0000,$0104,$0000", source);
            Assert.Contains("$01fc,$0000", source);
            Assert.Contains("BPLCON3: bank 7, low nibbles", source);
            Assert.Contains("LoadView(NULL)", source);
            Assert.Contains("LoadView: the saved view", source);
            // OCS/ECS: 12 bit palette only
            var ocs = RandomImage(320, 64, 16, 8).ToAmigaPlanar().ToAsmOneViewer("pic", "pic.s");
            Assert.Contains("; OCS/ECS, lores PAL", ocs);
            Assert.DoesNotContain("BPLCON3: bank", ocs);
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
