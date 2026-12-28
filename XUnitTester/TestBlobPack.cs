using ColourClashNet.Imaging;
using ColourClashProcessing.Blob;
using ColourClashNet.Pipeline;
using ColourClashProcessing.Threshold;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Packing of the blobs on the smallest sheet and the ROI maps (JSON) of the blob analysis, the stack and the sheet.
    /// </summary>
    public class TestBlobPack
    {
        const int Magenta = 0xFF00FF;

        /// <summary>
        /// A magenta sheet with rectangular sprites of random colors (no magenta) at the given places.
        /// </summary>
        static ImageData CreateSheet(int width, int height, IEnumerable<RoiRect> sprites, int seed = 1)
        {
            var rnd = new Random(seed);
            var matrix = MatrixTools.CreateMatrix(width, height, Magenta);
            foreach (var s in sprites)
                for (int y = 0; y < s.Height; y++)
                    for (int x = 0; x < s.Width; x++)
                        matrix[s.Y + y, s.X + x] = rnd.Next(0x80) << 16 | rnd.Next(0x100) << 8 | rnd.Next(0x100);
            return new ImageData().Create(matrix);
        }

        static readonly RoiRect[] sprites =
        {
            new(5, 5, 30, 20), new(50, 10, 12, 40), new(80, 5, 60, 25),
            new(10, 60, 25, 25), new(100, 70, 40, 30), new(160, 40, 20, 60),
        };

        static Blob Detect(ImageData sheet)
        {
            var blob = new Blob
            {
                Options = new BlobOptions
                {
                    Threshold = new ThresholdOptions { BackgroundColors = new[] { Magenta } },
                    BackgroundColor = Magenta,
                },
            };
            Assert.True(blob.Process(sheet).IsSuccess);
            return blob;
        }

        static void AssertSamePixels(ImageData a, ImageData b)
        {
            Assert.Equal(a.Width, b.Width);
            Assert.Equal(a.Height, b.Height);
            var ma = a.GetMatrix();
            var mb = b.GetMatrix();
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                    Assert.Equal(ma[y, x], mb[y, x]);
        }

        [Theory]
        [InlineData(0, 1, 0)]
        [InlineData(1, 1, 0)]
        [InlineData(2, 16, 0)]
        [InlineData(1, 8, 64)]
        public void Pack_PlacesEveryPiece_InsideTheSheet_WithoutOverlaps(int padding, int widthAlign, int maxWidth)
        {
            var rnd = new Random(7);
            var sizes = Enumerable.Range(0, 120).Select(_ => (rnd.Next(4, 40), rnd.Next(4, 60))).ToList();

            var result = RectanglePacker.Pack(sizes, new PackOptions { Padding = padding, WidthAlign = widthAlign, MaxWidth = maxWidth });

            Assert.Equal(sizes.Count, result.Rects.Count);
            Assert.Equal(0, result.Width % widthAlign);
            if (maxWidth > 0)
                Assert.True(result.Width <= maxWidth);
            for (int i = 0; i < sizes.Count; i++)
            {
                var r = result.Rects[i];
                Assert.Equal(sizes[i], (r.Width, r.Height));
                Assert.True(r.X >= padding && r.Y >= padding && r.Right + padding <= result.Width && r.Bottom + padding <= result.Height,
                    $"piece {i} at {r} is outside the {result.Width}x{result.Height} sheet");
                for (int j = i + 1; j < sizes.Count; j++)
                {
                    var o = result.Rects[j];
                    Assert.True(Separated(r, o, padding),
                        $"pieces {i} and {j} are closer than the padding");
                }
            }
        }

        /// <summary>True when two rectangles are separated by at least <paramref name="padding"/> pixels on one axis.</summary>
        static bool Separated(RoiRect a, RoiRect b, int padding)
            => a.Right + padding <= b.X || b.Right + padding <= a.X || a.Bottom + padding <= b.Y || b.Bottom + padding <= a.Y;

        [Fact]
        public void Pack_IsSmallerThanTheVerticalStack()
        {
            var rnd = new Random(3);
            var sizes = Enumerable.Range(0, 150).Select(_ => (rnd.Next(30, 90), rnd.Next(50, 100))).ToList();

            var result = RectanglePacker.Pack(sizes, new PackOptions { Padding = 1 });

            long stack = (long)(sizes.Max(s => s.Item1) + 2) * sizes.Sum(s => s.Item2 + 1);
            long used = sizes.Sum(s => (long)s.Item1 * s.Item2);
            Assert.True(result.Area < stack, $"packed {result.Area} pixels, stacked {stack}");
            Assert.True(used >= result.Area * 0.75, $"fill {100.0 * used / result.Area:F1}% is below 75%");
        }

        [Fact]
        public void Pack_RejectsInvalidInput()
        {
            Assert.Throws<ArgumentException>(() => RectanglePacker.Pack(new[] { (0, 5) }, new PackOptions()));
            Assert.Throws<ArgumentException>(() => RectanglePacker.Pack(new[] { (5, 5) }, new PackOptions { WidthAlign = 0 }));
            Assert.Throws<ArgumentException>(() => RectanglePacker.Pack(new[] { (50, 5) }, new PackOptions { MaxWidth = 20 }));
            Assert.Empty(RectanglePacker.Pack(Array.Empty<(int, int)>(), new PackOptions()).Rects);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void StackAndPack_CutBackToTheSourceBlobs(bool packed)
        {
            var sheet = CreateSheet(200, 120, sprites);
            var blob = Detect(sheet);
            Assert.Equal(sprites.Length, blob.BlobList.Count);

            var image = packed
                ? BlobTools.PackImages(blob, new PackOptions { Padding = 2 }, out var map)
                : BlobTools.ReshapeVertical(blob, 0, 1, 1, 0, 1, out map);

            Assert.NotNull(image);
            Assert.NotNull(map);
            Assert.Empty(map!.Validate());
            Assert.Equal(image!.Width, map.Width);
            Assert.Equal(image.Height, map.Height);
            // Through the JSON and back: every region cut from the new image equals the blob in the source
            var back = RoiMap.FromJson(map.ToJson());
            Assert.Equal(blob.BlobList.Select(b => b.BlobId), back.Rois.Select(r => r.BlobId));
            foreach (var roi in back.Rois)
            {
                Assert.NotNull(roi.Source);
                AssertSamePixels(sheet.Extract(roi.Source!.X, roi.Source.Y, roi.Source.Width, roi.Source.Height), RoiMap.Cut(image, roi));
            }
        }

        [Fact]
        public void PackedSheet_IsSmallerThanTheStack()
        {
            var blob = Detect(CreateSheet(200, 120, sprites));

            var stacked = BlobTools.ReshapeVertical(blob, 0, 1, 1, 0, 1)!;
            var packed = BlobTools.PackImages(blob, new PackOptions { Padding = 1 }, out _)!;

            Assert.True((long)packed.Width * packed.Height < (long)stacked.Width * stacked.Height);
        }

        [Fact]
        public void BlobRoiMap_DescribesTheSourceRegions()
        {
            var sheet = CreateSheet(200, 120, sprites);
            var blob = Detect(sheet);

            var map = blob.ToRoiMap();

            Assert.Equal(200, map.Width);
            Assert.Equal(120, map.Height);
            Assert.Equal(Magenta, map.BackgroundColor);
            Assert.Equal(sprites.OrderBy(s => s.Y).ThenBy(s => s.X), map.Rois.Select(r => r.Rect).OrderBy(r => r.Y).ThenBy(r => r.X));
            Assert.All(map.Rois, r => Assert.Equal(r.Rect.Width * r.Rect.Height, r.Area));
            Assert.Contains("\"#FF00FF\"", map.ToJson());
        }

        [Fact]
        public void RoiMap_SavesAndLoads()
        {
            var map = new RoiMap
            {
                Image = "stack.png", Width = 10, Height = 20, BackgroundColor = Magenta,
                Rois = new[] { new RoiEntry { Id = 1, BlobId = 4, Rect = new RoiRect(1, 2, 3, 4), Source = new RoiRect(5, 6, 3, 4), Area = 9 } },
            };
            var file = Path.Combine(Path.GetTempPath(), $"roimap-{Guid.NewGuid():N}.json");
            try
            {
                Assert.True(map.Save(file));
                var loaded = RoiMap.Load(file);
                Assert.NotNull(loaded);
                Assert.Equal(map.Image, loaded!.Image);
                Assert.Equal(map.Rois.Single(), loaded.Rois.Single());
            }
            finally
            {
                File.Delete(file);
            }
            Assert.Null(RoiMap.Load(file));
            Assert.NotEmpty(new RoiMap { Width = 4, Height = 4, Rois = new[] { new RoiEntry { Id = 1, Rect = new RoiRect(2, 2, 4, 4) } } }.Validate());
        }

        [Fact]
        public void BlobStep_PacksTheSprites_AndWritesTheRoiMap()
        {
            var sheet = CreateSheet(200, 120, sprites);
            var file = Path.Combine(Path.GetTempPath(), $"rois-{Guid.NewGuid():N}.json");
            var pipeline = new PipelineDefinition
            {
                Steps = new PipelineStep[]
                {
                    new BlobStep
                    {
                        Options = new BlobOptions { BackgroundColor = Magenta },
                        Layout = BlobLayout.Packed,
                        RoiFile = file,
                    },
                },
            };
            try
            {
                var result = new PipelineRunner().Run(pipeline, sheet);

                Assert.True(result.IsSuccess, result.Message);
                Assert.StartsWith($"{sprites.Length} blobs packed", result.Steps[0].Message);
                var map = RoiMap.Load(file);
                Assert.NotNull(map);
                Assert.Equal(result.Image!.Width, map!.Width);
                Assert.Equal(sprites.Length, map.Rois.Count);
            }
            finally
            {
                File.Delete(file);
            }
            Assert.NotEmpty(new BlobStep { WidthAlign = 0 }.Validate());
        }
    }
}
