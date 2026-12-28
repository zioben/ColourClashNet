using ColourClashNet;
using ColourClashNet.Color;
using ColourClashProcessing.Blob;
using ColourClashProcessing.Threshold;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ColourClashProcessing.FrameParts
{
    /// <summary>
    /// Immutable settings of <see cref="FramePartsDecomposer"/>.
    /// <para/>
    /// The frames are the blobs of the input image (usually the blobs stacked by <see cref="BlobTools.ReshapeVertical(Blob.Blob, int, int, int, int, int)"/>):
    /// they are found with <see cref="Threshold"/> and <see cref="ConnectionMode"/>, as in <see cref="BlobOptions"/>.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed record FramePartsOptions
    {
        /// <summary>How the frames are split: horizontal bands (slices) or free regions.</summary>
        [Category("Parts"), Description("Horizontal bands (slices) or free regions")]
        public FramePartsStrategy Strategy { get; init; } = FramePartsStrategy.Bands;

        /// <summary>Bands strategy: fewest rows of a band; no band leaves a thinner gap above or below it.</summary>
        [Category("Parts"), Description("Fewest rows of a band")]
        public int MinBandHeight { get; init; } = 8;

        /// <summary>Bands strategy: fewest columns of a shared band; narrower bands stay in the residuals.</summary>
        [Category("Parts"), Description("Fewest columns of a shared band")]
        public int MinBandWidth { get; init; } = 8;

        /// <summary>Foreground / background split of the frames.</summary>
        [Category("Frames"), Description("Foreground / background split of the frames")]
        public ThresholdOptions Threshold { get; init; } = new();

        /// <summary>Pixel connectivity of the frames.</summary>
        [Category("Frames"), Description("Pixel connectivity of the frames")]
        public BlobConnectionModes ConnectionMode { get; init; } = BlobConnectionModes.EightConnected;

        /// <summary>Smallest shared part, in pixels: smaller pieces stay in the residuals.</summary>
        [Category("Parts"), Description("Smallest shared part, in pixels")]
        public int MinPartArea { get; init; } = 16;

        /// <summary>
        /// The pixels of a frame that no shared part covers form one residual part when they are at most this many,
        /// otherwise one part per connected piece.
        /// </summary>
        [Category("Parts"), Description("Residual pixels kept in one part up to this count, split above")]
        public int MinResidualPart { get; init; } = 256;

        /// <summary>Shortest run of pixels used to find the matches between frames.</summary>
        [Category("Search"), Description("Shortest run of pixels used to find the matches between frames")]
        public int MinRunLength { get; init; } = 4;

        /// <summary>Best offsets to other frames examined for every frame.</summary>
        [Category("Search"), Description("Best offsets to other frames examined for every frame")]
        public int OffsetsPerFrame { get; init; } = 8;

        /// <summary>Runs that occur more often than this are ignored when voting (flat colors, outlines).</summary>
        [Category("Search"), Description("Runs occurring more often than this are ignored when voting")]
        public int MaxKeyOccurrences { get; init; } = 512;

        /// <summary>Search passes: every pass after the first looks for parts among the pixels still uncovered.</summary>
        [Category("Search"), Description("Search passes; later passes look at the pixels still uncovered")]
        public int Passes { get; init; } = 3;

        /// <summary>Layout of the part sheet.</summary>
        [Category("Part sheet"), Description("Layout of the part sheet")]
        public BlobLayout Layout { get; init; } = BlobLayout.Vertical;

        /// <summary>Pixels between the parts of the part sheet.</summary>
        [Category("Part sheet"), Description("Pixels between the parts")]
        public int Padding { get; init; } = 1;

        /// <summary>Color of the part sheet outside the parts, and of the rebuilt frames outside the parts.</summary>
        [Category("Part sheet"), Description("Background color of the part sheet and of the rebuilt frames")]
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; } = ColorDefaults.DefaultBkgColorInt;

        /// <summary>
        /// Returns the validation errors of the settings (empty when valid).
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (Threshold == null)
                yield return $"{nameof(Threshold)} is missing";
            else
                foreach (var error in Threshold.Validate())
                    yield return $"{nameof(Threshold)} : {error}";
            if (!System.Enum.IsDefined(ConnectionMode))
                yield return $"{nameof(ConnectionMode)} {ConnectionMode} is not valid";
            if (!System.Enum.IsDefined(Strategy))
                yield return $"{nameof(Strategy)} {Strategy} is not valid";
            if (MinBandHeight < 1)
                yield return $"{nameof(MinBandHeight)} must be at least 1 (is {MinBandHeight})";
            if (MinBandWidth < 1)
                yield return $"{nameof(MinBandWidth)} must be at least 1 (is {MinBandWidth})";
            if (MinPartArea < 1)
                yield return $"{nameof(MinPartArea)} must be at least 1 (is {MinPartArea})";
            if (MinResidualPart < 0)
                yield return $"{nameof(MinResidualPart)} must not be negative (is {MinResidualPart})";
            if (MinRunLength < 1)
                yield return $"{nameof(MinRunLength)} must be at least 1 (is {MinRunLength})";
            if (OffsetsPerFrame < 1)
                yield return $"{nameof(OffsetsPerFrame)} must be at least 1 (is {OffsetsPerFrame})";
            if (MaxKeyOccurrences < 2)
                yield return $"{nameof(MaxKeyOccurrences)} must be at least 2 (is {MaxKeyOccurrences})";
            if (Passes < 1)
                yield return $"{nameof(Passes)} must be at least 1 (is {Passes})";
            if (!System.Enum.IsDefined(Layout))
                yield return $"{nameof(Layout)} {Layout} is not valid";
            if (Padding < 0)
                yield return $"{nameof(Padding)} must not be negative (is {Padding})";
        }
    }

    /// <summary>
    /// How <see cref="FramePartsDecomposer"/> splits the frames.
    /// </summary>
    public enum FramePartsStrategy
    {
        /// <summary>Horizontal bands: every frame is a stack of slices of whole rows; equal slices are stored once.</summary>
        Bands,
        /// <summary>Free regions: parts of any shape, which may overlap.</summary>
        Regions,
    }
}
