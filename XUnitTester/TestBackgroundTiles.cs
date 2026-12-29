using ColourClashNet.Imaging;
using ColourClashProcessing.BackgroundTiles;
using System;
using System.Linq;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Background tiles: backgrounds cut into tiles stored once, with flips, rotations, offsets and tolerance,
    /// rebuilt from the tile sheet and the JSON descriptor.
    /// </summary>
    public class TestBackgroundTiles
    {
        const int Magenta = 0xFF00FF;

        static readonly BackgroundTilesOptions options = new()
        {
            BackgroundColor = Magenta,
            MinBlobArea = 16,
            Threshold = new ColourClashProcessing.Threshold.ThresholdOptions { BackgroundColors = new[] { Magenta } },
        };

        /// <summary>A block of random colors (never magenta).</summary>
        static int[,] Block(int width, int height, int seed)
        {
            var rnd = new Random(seed);
            var m = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    m[y, x] = rnd.Next(0x80) << 16 | rnd.Next(0x100) << 8 | rnd.Next(0x100);
            return m;
        }

        static int[,] FlipX(int[,] t)
        {
            int h = t.GetLength(0), w = t.GetLength(1);
            var m = new int[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    m[y, x] = t[y, w - 1 - x];
            return m;
        }

        static int[,] FlipY(int[,] t)
        {
            int h = t.GetLength(0), w = t.GetLength(1);
            var m = new int[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    m[y, x] = t[h - 1 - y, x];
            return m;
        }

        /// <summary>Clockwise rotation by 90 degrees.</summary>
        static int[,] Rotate(int[,] t)
        {
            int h = t.GetLength(0), w = t.GetLength(1);
            var m = new int[w, h];
            for (int y = 0; y < w; y++)
                for (int x = 0; x < h; x++)
                    m[y, x] = t[h - 1 - x, y];
            return m;
        }

        static void Blit(int[,] src, int[,] dst, int x0, int y0)
        {
            for (int y = 0; y < src.GetLength(0); y++)
                for (int x = 0; x < src.GetLength(1); x++)
                    dst[y0 + y, x0 + x] = src[y, x];
        }

        static int[,] Canvas(int width, int height) => MatrixTools.CreateMatrix(width, height, Magenta);

        static ImageData Image(int[,] m) => new ImageData().Create(m);

        static void AssertSame(ImageData source, ImageData rebuilt)
        {
            var a = source.GetMatrix();
            var b = rebuilt.GetMatrix();
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    if (a[y, x] != Magenta)
                        Assert.Equal(a[y, x], b[y, x]);
        }

        static BackgroundTilesResult Run(ImageData image, BackgroundTilesOptions o)
        {
            var result = BackgroundTilesDecomposer.Process(image, o, token: TestContext.Current.CancellationToken);
            Assert.NotNull(result);
            Assert.Empty(result.Map.Validate());
            return result;
        }

        [Fact]
        public void RepeatedTiles_AreStoredOnce_EmptyTileFirst()
        {
            var tiles = Enumerable.Range(0, 4).Select(i => Block(16, 16, i)).ToArray();
            var m = Canvas(120, 80);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 6; c++)
                    Blit(tiles[(r + c) % 4], m, 3 + c * 16, 5 + r * 16);
            var image = Image(m);
            var result = Run(image, options);

            Assert.Equal(5, result.Map.Tiles.Count);
            Assert.Equal(0, result.Map.Tiles[0].Area);
            Assert.Equal(new RoiRectCheck(0, 0), new RoiRectCheck(result.Map.Tiles[0].Rect.X, result.Map.Tiles[0].Rect.Y));
            Assert.Equal(24, result.Map.UsedCells);
            Assert.Equal(0, result.Error);
            AssertSame(image, result.Rebuilt);
            // The tile sheet is a grid of 16x16 tiles with no padding
            Assert.Equal(5 * 16, result.TileSheet.Width);
            Assert.Equal(16, result.TileSheet.Height);
        }

        readonly record struct RoiRectCheck(int X, int Y);

        [Theory]
        [InlineData(false, false, false, 4)]
        [InlineData(true, false, false, 3)]
        [InlineData(true, true, false, 2)]
        [InlineData(true, true, true, 1)]
        [InlineData(false, false, true, 2)]
        public void FlipsAndRotations_MatchTransformedTiles(bool flipX, bool flipY, bool rotate, int expected)
        {
            var a = Block(16, 16, 7);
            var m = Canvas(80, 24);
            Blit(a, m, 4, 4);
            Blit(FlipX(a), m, 20, 4);
            Blit(FlipY(a), m, 36, 4);
            Blit(Rotate(a), m, 52, 4);
            var image = Image(m);
            var result = Run(image, options with { AllowFlipX = flipX, AllowFlipY = flipY, AllowRotate = rotate });

            Assert.Equal(expected, result.Map.Tiles.Count - 1);
            Assert.Equal(0, result.Error);
            AssertSame(image, result.Rebuilt);
        }

        [Fact]
        public void BlobOffset_AlignsTheGridOnKnownTiles()
        {
            var t = Enumerable.Range(0, 4).Select(i => Block(16, 16, 20 + i)).ToArray();
            var m = Canvas(140, 40);
            Blit(t[0], m, 2, 2); Blit(t[1], m, 18, 2); Blit(t[2], m, 2, 18); Blit(t[3], m, 18, 18);
            // The same tiles 5 columns to the right of a strip of other pixels
            Blit(Block(5, 32, 99), m, 60, 2);
            Blit(t[0], m, 65, 2); Blit(t[1], m, 81, 2); Blit(t[2], m, 65, 18); Blit(t[3], m, 81, 18);
            var image = Image(m);
            var result = Run(image, options);

            // 4 tiles and at most 2 for the strip (its two cells may share a tile: their pixels do not overlap)
            Assert.InRange(result.Map.Tiles.Count - 1, 5, 6);
            Assert.Equal(65 - 16, result.Map.Blobs[1].GridX);
            Assert.Equal(0, result.Error);
            AssertSame(image, result.Rebuilt);
        }

        [Fact]
        public void PixelsOutsideTheBlobs_AreIrrelevant()
        {
            var a = Block(16, 16, 3);
            var b = Block(16, 16, 4);
            var m = Canvas(100, 40);
            Blit(a, m, 2, 2);
            Blit(b, m, 18, 2);
            // A second background with only the left half of a: its border cell matches a
            var half = new int[16, 8];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 8; x++)
                    half[y, x] = a[y, x];
            Blit(half, m, 60, 20);
            var image = Image(m);
            var result = Run(image, options with { AllowFlipX = false, AllowFlipY = false });

            Assert.Equal(2, result.Map.Tiles.Count - 1);
            Assert.Equal(0, result.Error);
            AssertSame(image, result.Rebuilt);
        }

        [Fact]
        public void MaxTileError_SharesSimilarTiles()
        {
            var a = Block(16, 16, 5);
            var a2 = (int[,])a.Clone();
            a2[3, 3] ^= 0x10; a2[8, 9] ^= 0x10; a2[12, 1] ^= 0x10;
            var m = Canvas(60, 24);
            Blit(a, m, 4, 4);
            Blit(a2, m, 20, 4);
            var image = Image(m);

            var exact = Run(image, options);
            Assert.Equal(2, exact.Map.Tiles.Count - 1);
            Assert.Equal(0, exact.Error);

            var lossy = Run(image, options with { MaxTileError = 3 });
            Assert.Equal(1, lossy.Map.Tiles.Count - 1);
            Assert.Equal(3, lossy.Error);
        }

        [Fact]
        public void TileOffset_ShiftsTilesAlongTheRows()
        {
            var a = Block(16, 16, 11);
            var b = Block(16, 16, 12);
            var m = Canvas(120, 24);
            // a, b, a 5 pixels of other colors, a, b: no regular grid finds both copies
            Blit(a, m, 4, 4); Blit(b, m, 20, 4);
            Blit(Block(5, 16, 13), m, 36, 4);
            Blit(a, m, 41, 4); Blit(b, m, 57, 4);
            var image = Image(m);
            var grid = Run(image, options with { AllowFlipX = false, AllowFlipY = false });
            var shifted = Run(image, options with { AllowFlipX = false, AllowFlipY = false, OffsetMode = TileOffsetMode.Tile });

            Assert.Equal(3, shifted.Map.Tiles.Count - 1);
            Assert.True(grid.Map.Tiles.Count > shifted.Map.Tiles.Count);
            Assert.Equal(0, shifted.Error);
            AssertSame(image, shifted.Rebuilt);
        }

        [Fact]
        public void NonSquareTiles_RotateBy180()
        {
            var a = Block(8, 16, 30);
            var m = Canvas(40, 24);
            Blit(a, m, 4, 4);
            Blit(FlipY(FlipX(a)), m, 12, 4);
            var image = Image(m);
            var result = Run(image, options with { TileWidth = 8, TileHeight = 16, AllowFlipX = false, AllowFlipY = false, AllowRotate = true });

            Assert.Equal(1, result.Map.Tiles.Count - 1);
            Assert.Contains(result.Map.Placements, p => p.Rotation == 180);
            Assert.Equal(0, result.Error);
            AssertSame(image, result.Rebuilt);
        }

        [Fact]
        public void Map_RoundTripsAndRebuilds()
        {
            var tiles = Enumerable.Range(0, 3).Select(i => Block(16, 16, 40 + i)).ToArray();
            var m = Canvas(90, 60);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    Blit(r == 1 ? FlipX(tiles[c % 3]) : tiles[(r + c) % 3], m, 5 + c * 16, 3 + r * 16);
            var image = Image(m);
            var result = Run(image, options with { Padding = 2, TilesPerRow = 2 });

            var map = BackgroundTilesMap.FromJson(result.Map.ToJson());
            Assert.Equal(result.Map.Placements, map.Placements);
            Assert.Equal(result.Map.Tiles, map.Tiles);
            var rebuilt = BackgroundTilesDecomposer.Rebuild(map, result.TileSheet);
            Assert.NotNull(rebuilt);
            AssertSame(image, rebuilt);
            // Padding between the tiles only
            int count = map.Tiles.Count;
            Assert.Equal(2 * 16 + 2, result.TileSheet.Width);
            Assert.Equal((count + 1) / 2 * 18 - 2, result.TileSheet.Height);
            // A wrong sheet size is refused
            Assert.Null(BackgroundTilesDecomposer.Rebuild(map, Image(Canvas(10, 10))));
        }

        [Fact]
        public void NoBackgroundColor_TilesTheWholeImage()
        {
            var tiles = Enumerable.Range(0, 3).Select(i => Block(16, 16, 50 + i)).ToArray();
            // A full screen: the magenta tile in the middle is a picture tile like the others
            var m = Canvas(64, 48);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                    if (r != 1 || c != 1)
                        Blit(tiles[(r + c) % 3], m, c * 16, r * 16);
            for (int y = 16; y < 32; y++)
                for (int x = 16; x < 32; x++)
                    m[y, x] = 0x102030;
            var image = Image(m);
            // No background color (the default): the whole image is one background
            var whole = options with { Threshold = new BackgroundTilesOptions().Threshold };
            Assert.Empty(whole.Validate());
            var result = Run(image, whole);

            Assert.Single(result.Map.Blobs);
            Assert.Equal(64, result.Map.Blobs[0].Rect.Width);
            Assert.Equal(12, result.Map.Placements.Count);
            // 3 picture tiles and the flat one
            Assert.Equal(4, result.Map.Tiles.Count - 1);
            Assert.Equal(0, result.Error);
            Assert.Equal(m.Cast<int>(), result.Rebuilt.GetMatrix().Cast<int>());
        }

        [Fact]
        public void Options_AreValidated()
        {
            Assert.Empty(new BackgroundTilesOptions().Validate());
            Assert.NotEmpty(new BackgroundTilesOptions { TileWidth = 0 }.Validate());
            Assert.NotEmpty(new BackgroundTilesOptions { MaxTileError = -1 }.Validate());
            Assert.NotEmpty(new BackgroundTilesOptions { MinBlobArea = 0 }.Validate());
            Assert.NotEmpty(new BackgroundTilesOptions { TilesPerRow = 0 }.Validate());
            Assert.NotEmpty(new BackgroundTilesOptions { Padding = -1 }.Validate());
            Assert.Null(BackgroundTilesDecomposer.Process(Image(Canvas(20, 20)), options, token: TestContext.Current.CancellationToken));
            Assert.True(new BackgroundTilesOptions().IsWholeImage());
            Assert.False(options.IsWholeImage());
        }
    }
}
