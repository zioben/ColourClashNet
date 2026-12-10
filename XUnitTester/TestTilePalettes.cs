using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Imaging;
using ColourClashNet.Pipeline;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Tests of the TilePalettes transformation (consoles) and of the console tile, map and palette exports.
    /// </summary>
    public class TestTilePalettes
    {
        static ImageData Gradient(int width, int height)
        {
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    matrix[y, x] = ColorIntExt.FromRGB(x * 255 / width, y * 255 / height, (x * y) % 256);
            return new ImageData().Create(matrix);
        }

        static (ImageData Image, TileMap Map) Run(ImageData source, TilePalettesOptions options)
        {
            using var transform = new ColorTransformTilePalettes { Options = options };
            var result = transform.Process(source);
            Assert.True(result.IsSuccess, result.Message);
            return (result.DataOut!, Assert.IsType<TileMap>(Assert.Single(transform.MachineData)));
        }

        [Theory]
        [InlineData(TileSystem.MegaDrive, 4, 16)]
        [InlineData(TileSystem.MasterSystem, 2, 16)]
        [InlineData(TileSystem.Nes, 4, 4)]
        [InlineData(TileSystem.SnesMode1, 8, 16)]
        [InlineData(TileSystem.GameBoy, 1, 4)]
        [InlineData(TileSystem.GameBoyColor, 8, 4)]
        [InlineData(TileSystem.PcEngine, 16, 16)]
        public void Presets_RespectTheHardwareLimits(TileSystem system, int palettes, int colors)
        {
            var options = new TilePalettesOptions { System = system, TrainingLoops = 4 };
            var effective = options.GetEffective();
            var (image, map) = Run(Gradient(128, 96), options);
            Assert.True(map.Palettes.Count <= palettes);
            Assert.All(map.Palettes, p => Assert.Equal(colors, p.Length));
            if (effective.SharedColor)
                Assert.Single(map.Palettes.Select(p => p[0]).Distinct());
            if (effective.MaxTiles > 0)
                Assert.True(map.Tiles.Count <= effective.MaxTiles);
            // Every area uses one palette
            for (int cy = 0; cy < map.Rows; cy++)
                for (int cx = 0; cx < map.Columns; cx++)
                {
                    int ax = cx * map.TileWidth / effective.AreaWidth * effective.AreaWidth / map.TileWidth;
                    int ay = cy * map.TileHeight / effective.AreaHeight * effective.AreaHeight / map.TileHeight;
                    Assert.Equal(map.Cells[ay * map.Columns + ax].Palette, map.Cells[cy * map.Columns + cx].Palette);
                }
            // Fixed palettes: only hardware colors
            if (effective.FixedPalette)
                Assert.All(image.GetMatrix().Cast<int>(), c => Assert.Contains(c & 0xFFFFFF, effective.UserPalette));
            Assert.True(image.GetMatrix().Cast<int>().SequenceEqual(map.Render().GetMatrix().Cast<int>()));
        }

        [Fact]
        public void TwoColorSets_AreFoundExactly()
        {
            // Left half: 4 colors, right half: 4 other colors; 2 palettes of 4 colors draw it exactly
            var left = new[] { 0x102030, 0x405060, 0x708090, 0xA0B0C0 };
            var right = new[] { 0xFF0000, 0x00FF00, 0x0000FF, 0xFFFF00 };
            var random = new Random(3);
            var matrix = new int[16, 32];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 32; x++)
                    matrix[y, x] = (x < 16 ? left : right)[random.Next(4)];
            var source = new ImageData().Create(matrix);
            var options = new TilePalettesOptions
            {
                System = TileSystem.Custom, Palettes = 2, ColorsPerPalette = 4, SharedColor = false,
                ColorDepth = ColorQuantizationMode.RGB888, MaxTiles = 0,
            };
            var (image, map) = Run(source, options);
            Assert.True(source.GetMatrix().Cast<int>().SequenceEqual(image.GetMatrix().Cast<int>()));
            Assert.Equal(2, map.Palettes.Count);
        }

        [Fact]
        public void FlippedTiles_AreOneTile_WhenTheHardwareFlips()
        {
            var tile = new int[8, 8];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    tile[y, x] = x < y ? 0xFFFFFF : x == 7 ? 0xFF0000 : 0x000000;
            var matrix = new int[8, 16];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    matrix[y, x] = tile[y, x];
                    matrix[y, 15 - x] = tile[y, x];
                }
            var source = new ImageData().Create(matrix);
            var options = new TilePalettesOptions { System = TileSystem.Custom, Palettes = 1, ColorsPerPalette = 4, ColorDepth = ColorQuantizationMode.RGB888 };
            var (image, map) = Run(source, options with { AllowFlip = true });
            Assert.Single(map.Tiles);
            Assert.True(map.Cells[0].FlipX != map.Cells[1].FlipX);
            Assert.True(source.GetMatrix().Cast<int>().SequenceEqual(image.GetMatrix().Cast<int>()));
            var (_, noFlip) = Run(source, options with { AllowFlip = false });
            Assert.Equal(2, noFlip.Tiles.Count);
        }

        [Fact]
        public void TileLimit_MergesTheMostSimilarTiles()
        {
            var options = new TilePalettesOptions { System = TileSystem.Custom, Palettes = 2, ColorsPerPalette = 4, ColorDepth = ColorQuantizationMode.RGB333, MaxTiles = 10 };
            var (image, map) = Run(Gradient(64, 64), options);
            Assert.True(map.Tiles.Count <= 10);
            Assert.Contains(map.Warnings, w => w.Contains("merged"));
            Assert.True(image.GetMatrix().Cast<int>().SequenceEqual(map.Render().GetMatrix().Cast<int>()));
        }

        static TileMap OneTile(TileSystem system, int[] palette, byte[] pattern, TileCell cell, int tileSize = 8)
            => new(system, tileSize, tileSize, 1, 1, tileSize, tileSize, new[] { palette }, new[] { pattern }, new[] { cell }, false);

        [Fact]
        public void Console_TileLayouts()
        {
            // First row: pixel 0 = color 3, pixel 1 = color 1, rest 0
            var pattern = new byte[64];
            pattern[0] = 3;
            pattern[1] = 1;
            var palette16 = Enumerable.Range(0, 16).Select(i => i * 0x111111).ToArray();
            var palette4 = palette16.Take(4).ToArray();
            var cell = new TileCell(0, 0, false, false);

            var nes = OneTile(TileSystem.Nes, palette4, pattern, cell).ToTileData();
            Assert.Equal(16, nes.Length);
            Assert.Equal(0xC0, nes[0]);  // plane 0, row 0: pixels 0 and 1
            Assert.Equal(0x80, nes[8]);  // plane 1, row 0: pixel 0
            var gb = OneTile(TileSystem.GameBoy, palette4, pattern, cell).ToTileData();
            Assert.Equal(new byte[] { 0xC0, 0x80 }, gb[..2]);
            var sms = OneTile(TileSystem.MasterSystem, palette16, pattern, cell).ToTileData();
            Assert.Equal(32, sms.Length);
            Assert.Equal(new byte[] { 0xC0, 0x80, 0x00, 0x00 }, sms[..4]);
            var snes = OneTile(TileSystem.SnesMode1, palette16, pattern, cell).ToTileData();
            Assert.Equal(new byte[] { 0xC0, 0x80 }, snes[..2]);
            Assert.Equal(0x00, snes[16]);
            var md = OneTile(TileSystem.MegaDrive, palette16, pattern, cell).ToTileData();
            Assert.Equal(32, md.Length);
            Assert.Equal(0x31, md[0]);   // two pixels per byte, left pixel in the high nibble
        }

        [Fact]
        public void Console_PalettesAndMaps()
        {
            var pattern = new byte[64];
            var white = new[] { 0xFFFFFF, 0x000000 };
            var flipped = new TileCell(5, 1, true, false);
            byte[] Palette(TileSystem system) => new TileMap(system, 8, 8, 1, 1, 8, 8, new[] { white, white }, Enumerable.Repeat(pattern, 6).ToList(), new[] { flipped }, false).ToPaletteData();
            byte[] Map(TileSystem system) => new TileMap(system, 8, 8, 1, 1, 8, 8, new[] { white, white }, Enumerable.Repeat(pattern, 6).ToList(), new[] { flipped }, false).ToMapData();

            Assert.Equal(new byte[] { 0x0E, 0xEE }, Palette(TileSystem.MegaDrive)[..2]);
            Assert.Equal(0x3F, Palette(TileSystem.MasterSystem)[0]);
            Assert.Equal(new byte[] { 0xFF, 0x0F }, Palette(TileSystem.GameGear)[..2]);
            Assert.Equal(new byte[] { 0xFF, 0x7F }, Palette(TileSystem.SnesMode1)[..2]);
            Assert.Equal(new byte[] { 0xFF, 0x01 }, Palette(TileSystem.PcEngine)[..2]);

            Assert.Equal(new byte[] { 0x28, 0x05 }, Map(TileSystem.MegaDrive));   // tile 5, flip x, palette 1
            Assert.Equal(new byte[] { 0x05, 0x44 }, Map(TileSystem.SnesMode1));   // palette 1 (bit 10), flip x (bit 14)
            Assert.Equal(new byte[] { 0x05, 0x0A }, Map(TileSystem.MasterSystem)); // flip x (bit 9), palette (bit 11)
            Assert.Equal(new byte[] { 0x05, 0x10 }, Map(TileSystem.PcEngine));    // palette 1 (bits 12-15)
            Assert.Equal(new byte[] { 0x05, 0x21 }, Map(TileSystem.GameBoyColor)); // tile, then attribute: palette 1, flip x

            // Game Boy: the 4 shades in order give BGP %11100100
            var gb = new TileMap(TileSystem.GameBoy, 8, 8, 1, 1, 8, 8, new[] { TilePalettesOptions.GameBoyShades.ToArray() }, new[] { pattern }, new[] { new TileCell(0, 0, false, false) }, false);
            Assert.Equal(new byte[] { 0xE4 }, gb.ToPaletteData());
            // NES: name table then attribute table
            var nes = new TileMap(TileSystem.Nes, 8, 8, 4, 4, 32, 32, new[] { white, white, white, white }, new[] { pattern },
                Enumerable.Range(0, 16).Select(i => new TileCell(0, (i / 4 >= 2 ? 2 : 0) + (i % 4 >= 2 ? 1 : 0), false, false)).ToArray(), false);
            var nesMap = nes.ToMapData();
            Assert.Equal(17, nesMap.Length);
            Assert.Equal(0b11_10_01_00, nesMap[16]);
        }

        [Fact]
        public void Export_And_Pipeline()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"cc_tiles_{Guid.NewGuid():N}");
            try
            {
                var pipeline = new PipelineDefinition
                {
                    Steps = new PipelineStep[]
                    {
                        new TransformStep { Options = new TilePalettesOptions { System = TileSystem.Nes } },
                        new ExportStep { Format = "Console.Binary", File = "pic.chr" },
                        new ExportStep { Format = "Console.C", File = "pic.h" },
                    },
                };
                var json = PipelineSerializer.Serialize(pipeline);
                Assert.Contains("\"System\": \"Nes\"", json);
                var result = new PipelineRunner { BaseDirectory = folder }.Run(PipelineSerializer.Deserialize(json), Gradient(256, 240));
                Assert.True(result.IsSuccess, result.Message);
                Assert.True(new FileInfo(Path.Combine(folder, "pic.chr")).Length <= 256 * 16);
                Assert.Equal(1024, new FileInfo(Path.Combine(folder, "pic.map")).Length); // name table 960 + attributes 64
                Assert.Equal(16, new FileInfo(Path.Combine(folder, "pic.pal")).Length);
                Assert.Contains("pic_tiles", File.ReadAllText(Path.Combine(folder, "pic.h")));
                Assert.Contains("attribute", File.ReadAllText(Path.Combine(folder, "pic.chr.txt")));
            }
            finally
            {
                if (Directory.Exists(folder))
                    Directory.Delete(folder, true);
            }
        }

        /// <summary>
        /// The PropertyGrid expands the option records (ExpandableObjectConverter): a property whose type contains itself
        /// (as the old Effective property did) makes it recurse until the stack is exhausted.
        /// </summary>
        [Fact]
        public void OptionRecords_HaveNoSelfContainingProperties()
        {
            var types = typeof(TransformOptions).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && (typeof(TransformOptions).IsAssignableFrom(t) || t == typeof(ExportOptions) || t == typeof(ColourClashNet.Export.Viewers.ViewerOptions)))
                .ToList();
            Assert.NotEmpty(types);
            foreach (var type in types)
                Walk(type, new List<Type>());

            static void Walk(Type type, List<Type> path)
            {
                Assert.False(path.Contains(type), $"{string.Join(" > ", path.Select(t => t.Name))} > {type.Name}: the PropertyGrid would recurse without end");
                path.Add(type);
                foreach (System.ComponentModel.PropertyDescriptor property in System.ComponentModel.TypeDescriptor.GetProperties(type))
                {
                    if (!property.IsBrowsable)
                        continue;
                    var propertyType = property.PropertyType;
                    if (typeof(TransformOptions).IsAssignableFrom(propertyType) || propertyType == typeof(ExportOptions))
                        Walk(propertyType, path);
                }
                path.RemoveAt(path.Count - 1);
            }
        }
    }
}
