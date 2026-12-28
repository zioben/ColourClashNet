using ColourClashNet.Imaging;
using ColourClashNet.Pipeline;
using ColourClashProcessing.Blob;
using ColourClashProcessing.FrameParts;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Frame parts: frames split into parts stored once, rebuilt exactly from the part sheet and the JSON descriptor.
    /// </summary>
    public class TestFrameParts
    {
        const int Magenta = 0xFF00FF;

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

        /// <summary>
        /// Frames made of a torso on top of legs, each frame placed below the previous one with one row of background.
        /// </summary>
        /// <param name="frames">For every frame: torso, legs, legs horizontal shift, optional arm on the left of the torso.</param>
        static ImageData Stack(IReadOnlyList<(int[,] Torso, int[,] Legs, int LegsShift, int[,]? Arm)> frames)
        {
            const int width = 40, pad = 1;
            int height = frames.Sum(f => f.Torso.GetLength(0) + f.Legs.GetLength(0) + pad) + pad;
            var m = MatrixTools.CreateMatrix(width, height, Magenta);
            int y = pad;
            foreach (var (torso, legs, shift, arm) in frames)
            {
                int x0 = 8;
                Blit(torso, m, x0, y);
                if (arm != null)
                    Blit(arm, m, x0 - arm.GetLength(1), y + 2);
                y += torso.GetLength(0);
                Blit(legs, m, x0 + shift, y);
                y += legs.GetLength(0) + pad;
            }
            return new ImageData().Create(m);
        }

        static void Blit(int[,] src, int[,] dst, int x0, int y0)
        {
            for (int y = 0; y < src.GetLength(0); y++)
                for (int x = 0; x < src.GetLength(1); x++)
                    dst[y0 + y, x0 + x] = src[y, x];
        }

        static void AssertSameFrames(ImageData source, ImageData rebuilt)
        {
            Assert.Equal(source.Width, rebuilt.Width);
            Assert.Equal(source.Height, rebuilt.Height);
            var a = source.GetMatrix();
            var b = rebuilt.GetMatrix();
            for (int y = 0; y < source.Height; y++)
                for (int x = 0; x < source.Width; x++)
                    Assert.Equal(a[y, x], b[y, x]);
        }

        static readonly FramePartsOptions options = new() { BackgroundColor = Magenta };

        [Theory]
        [InlineData(FramePartsStrategy.Bands)]
        [InlineData(FramePartsStrategy.Regions)]
        public void TorsoAndLegs_AreStoredOnce_AndEveryFrameIsRebuilt(FramePartsStrategy strategy)
        {
            var torsos = new[] { Block(20, 16, 1), Block(20, 16, 2) };
            var legs = new[] { Block(20, 14, 3), Block(20, 14, 4), Block(20, 14, 5), Block(20, 14, 6) };
            var frames = (from t in torsos from l in legs select (t, l, 0, (int[,]?)null)).ToList();
            var stack = Stack(frames);

            var result = FramePartsDecomposer.Process(stack, options with { Strategy = strategy }, token: TestContext.Current.CancellationToken);

            Assert.NotNull(result);
            Assert.Equal(8, result!.Map.Frames.Count);
            Assert.Equal(0, result.Error);
            AssertSameFrames(stack, result.Rebuilt);
            Assert.Equal(8 * 20 * 30, result.Map.FramePixels);
            // Ideal: 2 torsos and 4 legs; allow a little for the greedy cover
            long ideal = 2 * 20 * 16 + 4 * 20 * 14;
            Assert.True(result.Map.PartPixels <= ideal * 1.25, $"stored {result.Map.PartPixels} pixels, ideal {ideal}");
        }

        [Theory]
        [InlineData(FramePartsStrategy.Bands)]
        [InlineData(FramePartsStrategy.Regions)]
        public void MovedLegs_AndArmOnTheLeft_StillShareTheParts(FramePartsStrategy strategy)
        {
            var torso = Block(20, 16, 11);
            var legs = Block(20, 14, 12);
            var arm = Block(5, 4, 13);
            var frames = new List<(int[,], int[,], int, int[,]?)>
            {
                (torso, legs, 0, null),
                (torso, legs, 3, null),
                (torso, legs, -2, arm),
                (torso, legs, 1, arm),
            };
            var stack = Stack(frames);

            var result = FramePartsDecomposer.Process(stack, options with { Strategy = strategy }, token: TestContext.Current.CancellationToken);

            Assert.NotNull(result);
            Assert.Equal(0, result!.Error);
            AssertSameFrames(stack, result.Rebuilt);
            // Bands: the torso with the arm is a second torso (its rows above and below the arm are thinner than MinBandHeight)
            long ideal = 20 * 16 + 20 * 14 + 5 * 4 + (strategy == FramePartsStrategy.Bands ? 20 * 16 : 0);
            Assert.True(result.Map.PartPixels <= ideal * 1.25, $"stored {result.Map.PartPixels} pixels, ideal {ideal}");
        }

        [Fact]
        public void Bands_AreWholeRows_StackedFromTheTop()
        {
            var torsos = new[] { Block(20, 16, 41), Block(20, 16, 42) };
            var legs = new[] { Block(20, 14, 43), Block(20, 14, 44) };
            var stack = Stack((from t in torsos from l in legs select (t, l, 0, (int[,]?)null)).ToList());

            var result = FramePartsDecomposer.Process(stack, options, token: TestContext.Current.CancellationToken)!;

            Assert.Equal(0, result.Error);
            var parts = result.Map.Parts.ToDictionary(p => p.Id);
            foreach (var frame in result.Map.Frames)
            {
                // Every frame is its bands one below the other: no overlap, no gap, all as wide as the frame
                int y = -frame.Stack.Height;
                foreach (var placement in frame.Placements.OrderBy(p => p.Order))
                {
                    Assert.Equal(y, placement.Y);
                    Assert.Equal(frame.Stack.Width, parts[placement.Part].Rect.Width);
                    y += parts[placement.Part].Rect.Height;
                }
                Assert.Equal(0, y);
            }
            // 2 torsos and 2 legs
            Assert.Equal(4, result.Map.Parts.Count);
            // No band is thinner than MinBandHeight
            Assert.All(result.Map.Parts, p => Assert.True(p.Rect.Height >= options.MinBandHeight));
        }

        [Theory]
        [InlineData(FramePartsStrategy.Bands)]
        [InlineData(FramePartsStrategy.Regions)]
        public void IdenticalFrames_ReuseTheFirst(FramePartsStrategy strategy)
        {
            var a = (Block(20, 16, 61), Block(20, 14, 62));
            var b = (Block(20, 16, 63), Block(20, 14, 64));
            var stack = Stack(new List<(int[,], int[,], int, int[,]?)>
            {
                (a.Item1, a.Item2, 0, null), (b.Item1, b.Item2, 0, null), (a.Item1, a.Item2, 0, null), (a.Item1, a.Item2, 0, null),
            });
            var result = FramePartsDecomposer.Process(stack, options with { Strategy = strategy }, token: TestContext.Current.CancellationToken)!;

            var frames = result.Map.Frames;
            Assert.Equal(new int?[] { null, null, 0, 0 }, frames.Select(f => f.SameAs).ToArray());
            // The copies have the placements of the first frame and add no pixels
            Assert.Equal(frames[0].Placements, frames[2].Placements);
            Assert.Equal(frames[0].Placements, frames[3].Placements);
            Assert.Equal(2 * (20 * 16 + 20 * 14), result.Map.PartPixels);
            Assert.All(result.Map.Parts, p => Assert.Equal(p.Uses, frames.Sum(f => f.Placements.Count(q => q.Part == p.Id))));
            Assert.Equal(0, result.Error);
            AssertSameFrames(stack, result.Rebuilt);
        }

        [Fact]
        public void MinBandSize_KeepsThinBandsOut()
        {
            var torsos = new[] { Block(20, 16, 51), Block(20, 16, 52) };
            var legs = new[] { Block(20, 14, 53), Block(20, 14, 54) };
            var stack = Stack((from t in torsos from l in legs select (t, l, 0, (int[,]?)null)).ToList());

            // Torso and legs are 20 columns wide: with MinBandWidth 21 nothing is shared, every frame is one residual band
            var narrow = FramePartsDecomposer.Process(stack, options with { MinBandWidth = 21 }, token: TestContext.Current.CancellationToken)!;
            Assert.All(narrow.Map.Parts, p => Assert.True(p.Residual));
            Assert.Equal(4, narrow.Map.Parts.Count);
            // The legs are 14 rows high: with MinBandHeight 15 only bands of 15 rows or more are shared
            var tall = FramePartsDecomposer.Process(stack, options with { MinBandHeight = 15 }, token: TestContext.Current.CancellationToken)!;
            Assert.All(tall.Map.Parts.Where(p => !p.Residual), p => Assert.True(p.Rect.Height >= 15));
            Assert.Equal(0, tall.Error);
            AssertSameFrames(stack, tall.Rebuilt);
        }

        [Theory]
        [InlineData(BlobLayout.Vertical)]
        [InlineData(BlobLayout.Packed)]
        public void Map_RoundTripsThroughJson_AndRebuildsTheStack(BlobLayout layout)
        {
            var frames = Enumerable.Range(0, 6).Select(i => (Block(18, 12, i % 2), Block(18, 10, 20 + i % 3), 0, (int[,]?)null)).ToList();
            var stack = Stack(frames);

            var result = FramePartsDecomposer.Process(stack, options with { Layout = layout }, token: TestContext.Current.CancellationToken);

            Assert.NotNull(result);
            var map = FramePartsMap.FromJson(result!.Map.ToJson());
            Assert.Empty(map.Validate());
            Assert.Equal(result.PartSheet.Width, map.Width);
            Assert.All(map.Frames, f => Assert.All(f.Placements, p => Assert.True(p.Y < 0)));
            var rebuilt = FramePartsDecomposer.Rebuild(map, result.PartSheet);
            Assert.NotNull(rebuilt);
            AssertSameFrames(stack, rebuilt!);
        }

        [Fact]
        public void SmallResiduals_StayInOnePart_LargeOnesAreSplit()
        {
            // Two unrelated frames: nothing is shared, each frame is its residual
            var frames = new List<(int[,], int[,], int, int[,]?)> { (Block(10, 5, 1), Block(10, 5, 2), 0, null), (Block(10, 5, 3), Block(10, 5, 4), 0, null) };
            var stack = Stack(frames);

            var whole = FramePartsDecomposer.Process(stack, options with { MinResidualPart = 256 }, token: TestContext.Current.CancellationToken)!;
            Assert.Equal(2, whole.Map.Parts.Count);
            Assert.All(whole.Map.Parts, p => Assert.True(p.Residual));

            var split = FramePartsDecomposer.Process(stack, options with { MinResidualPart = 10 }, token: TestContext.Current.CancellationToken)!;
            Assert.Equal(2, split.Map.Parts.Count);   // each frame is one connected piece
            AssertSameFrames(stack, split.Rebuilt);
        }

        [Fact]
        public void Options_AreValidated()
        {
            Assert.NotEmpty(new FramePartsOptions { MinPartArea = 0 }.Validate());
            Assert.NotEmpty(new FramePartsOptions { MinBandHeight = 0 }.Validate());
            Assert.NotEmpty(new FramePartsOptions { MinBandWidth = 0 }.Validate());
            Assert.NotEmpty(new FramePartsOptions { Passes = 0 }.Validate());
            Assert.NotEmpty(new FramePartsOptions { MaxKeyOccurrences = 1 }.Validate());
            Assert.Empty(new FramePartsOptions().Validate());
            Assert.Null(FramePartsDecomposer.Process(new ImageData().Create(MatrixTools.CreateMatrix(8, 8, Magenta)), options, token: TestContext.Current.CancellationToken));
        }

        [Fact]
        public void Pipeline_SplitsTheBlobs_AndRebuildsThemFromTheMap()
        {
            // A sprite sheet with the frames side by side: Blob stacks them, FrameParts splits them, FramePartsRebuild rebuilds the stack
            var torsos = new[] { Block(20, 16, 31), Block(20, 16, 32) };
            var legs = new[] { Block(20, 14, 33), Block(20, 14, 34) };
            var sheet = MatrixTools.CreateMatrix(4 * 30, 40, Magenta);
            int i = 0;
            foreach (var t in torsos)
                foreach (var l in legs)
                {
                    Blit(t, sheet, 5 + 30 * i, 4);
                    Blit(l, sheet, 5 + 30 * i, 20);
                    i++;
                }
            var mapFile = Path.Combine(Path.GetTempPath(), $"parts-{Guid.NewGuid():N}.json");
            var pipeline = new PipelineDefinition
            {
                Steps = new PipelineStep[]
                {
                    new BlobStep { Options = new BlobOptions { BackgroundColor = Magenta }, Padding = 1 },
                    new FramePartsStep { Options = options, MapFile = mapFile },
                    new FramePartsRebuildStep { MapFile = mapFile },
                },
            };
            try
            {
                var result = new PipelineRunner().Run(pipeline, new ImageData().Create(sheet), TestContext.Current.CancellationToken);

                Assert.True(result.IsSuccess, result.Message);
                Assert.StartsWith("4 frames from", result.Steps[1].Message);
                var map = FramePartsMap.Load(mapFile)!;
                Assert.All(map.Frames, f => Assert.NotNull(f.Original));   // the way back to the sprite sheet
                Assert.Equal(new[] { 5, 35, 65, 95 }, map.Frames.Select(f => f.Original!.X).OrderBy(x => x));
                Assert.Equal(0, map.Frames.Sum(f => f.Error));
            }
            finally
            {
                File.Delete(mapFile);
            }
            Assert.NotEmpty(new FramePartsRebuildStep().Validate());
        }
    }
}
