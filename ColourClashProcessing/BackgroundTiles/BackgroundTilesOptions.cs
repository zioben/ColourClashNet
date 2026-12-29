using ColourClashNet;
using ColourClashNet.Color;
using ColourClashProcessing.Blob;
using ColourClashProcessing.Threshold;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ColourClashProcessing.BackgroundTiles
{
    /// <summary>
    /// Immutable settings of <see cref="BackgroundTilesDecomposer"/>.
    /// <para/>
    /// The backgrounds are the blobs of the input image, found with <see cref="Threshold"/> and
    /// <see cref="ConnectionMode"/> as in <see cref="BlobOptions"/>; the pixels outside the blobs are irrelevant.
    /// Without background colors (<see cref="ThresholdOptions.BackgroundColors"/> empty) the whole image is one
    /// background.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed record BackgroundTilesOptions
    {
        /// <summary>Tile width in pixels.</summary>
        [Category("Tiles"), Description("Tile width in pixels")]
        public int TileWidth { get; init; } = 16;

        /// <summary>Tile height in pixels.</summary>
        [Category("Tiles"), Description("Tile height in pixels")]
        public int TileHeight { get; init; } = 16;

        /// <summary>A stored tile may be drawn mirrored left to right.</summary>
        [Category("Tiles"), Description("Tiles may be drawn mirrored left to right")]
        public bool AllowFlipX { get; init; } = true;

        /// <summary>A stored tile may be drawn mirrored top to bottom.</summary>
        [Category("Tiles"), Description("Tiles may be drawn mirrored top to bottom")]
        public bool AllowFlipY { get; init; } = true;

        /// <summary>
        /// A stored tile may be drawn rotated: by 90, 180 and 270 degrees when the tiles are square, by 180 degrees otherwise.
        /// </summary>
        [Category("Tiles"), Description("Tiles may be drawn rotated (90 degree steps when square, 180 otherwise)")]
        public bool AllowRotate { get; init; } = false;

        /// <summary>Most pixels of a tile that may differ from the stored tile it is drawn with (0 = lossless).</summary>
        [Category("Tiles"), Description("Most pixels of a tile that may differ from the stored tile (0 = lossless)")]
        public int MaxTileError { get; init; } = 0;

        /// <summary>Where the tiles of a background are placed: one grid per blob, or tiles shifted one by one along the rows.</summary>
        [Category("Tiles"), Description("One grid per blob, or tiles shifted one by one along the rows")]
        public TileOffsetMode OffsetMode { get; init; } = TileOffsetMode.Blob;

        /// <summary>Foreground / background split of the backgrounds; with no background colors the whole image is one background.</summary>
        [Category("Backgrounds"), Description("Foreground / background split; no background colors = the whole image is one background")]
        public ThresholdOptions Threshold { get; init; } = new() { BackgroundColors = System.Array.Empty<int>() };

        /// <summary>Pixel connectivity of the backgrounds.</summary>
        [Category("Backgrounds"), Description("Pixel connectivity of the backgrounds")]
        public BlobConnectionModes ConnectionMode { get; init; } = BlobConnectionModes.EightConnected;

        /// <summary>Smaller blobs (labels, noise) are ignored: their pixels are irrelevant.</summary>
        [Category("Backgrounds"), Description("Smaller blobs are ignored")]
        public int MinBlobArea { get; init; } = 256;

        /// <summary>Tiles in a row of the tile sheet.</summary>
        [Category("Tile sheet"), Description("Tiles in a row of the tile sheet")]
        public int TilesPerRow { get; init; } = 16;

        /// <summary>Pixels between two tiles of the tile sheet.</summary>
        [Category("Tile sheet"), Description("Pixels between two tiles")]
        public int Padding { get; init; } = 0;

        /// <summary>Transparent color: the tile sheet and the rebuilt image outside the tiles.</summary>
        [Category("Tile sheet"), Description("Transparent color of the tile sheet and of the rebuilt image")]
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; } = ColorDefaults.DefaultBkgColorInt;

        /// <summary>True when no background color is given: the whole image is one background, cut into tiles.</summary>
        public bool IsWholeImage() => WholeImage;

        bool WholeImage => Threshold != null && (Threshold.BackgroundColors == null || Threshold.BackgroundColors.Count == 0);

        /// <summary>
        /// Returns the validation errors of the settings (empty when valid).
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (TileWidth < 1 || TileHeight < 1)
                yield return $"the tile size must be at least 1x1 (is {TileWidth}x{TileHeight})";
            if (MaxTileError < 0)
                yield return $"{nameof(MaxTileError)} must not be negative (is {MaxTileError})";
            if (!System.Enum.IsDefined(OffsetMode))
                yield return $"{nameof(OffsetMode)} {OffsetMode} is not valid";
            if (Threshold == null)
                yield return $"{nameof(Threshold)} is missing";
            else if (!WholeImage)
                foreach (var error in Threshold.Validate())
                    yield return $"{nameof(Threshold)} : {error}";
            if (!System.Enum.IsDefined(ConnectionMode))
                yield return $"{nameof(ConnectionMode)} {ConnectionMode} is not valid";
            if (MinBlobArea < 1)
                yield return $"{nameof(MinBlobArea)} must be at least 1 (is {MinBlobArea})";
            if (TilesPerRow < 1)
                yield return $"{nameof(TilesPerRow)} must be at least 1 (is {TilesPerRow})";
            if (Padding < 0)
                yield return $"{nameof(Padding)} must not be negative (is {Padding})";
        }
    }

    /// <summary>
    /// Where <see cref="BackgroundTilesDecomposer"/> places the tiles of a background.
    /// </summary>
    public enum TileOffsetMode
    {
        /// <summary>One regular grid per blob, at the offset that needs the fewest new tiles (a tile map per blob).</summary>
        Blob,
        /// <summary>
        /// Rows of tiles at the offset of the blob; along a row every tile may be shifted to reuse a stored tile,
        /// and the tiles may overlap (fewer tiles, but the placements are not a regular grid).
        /// </summary>
        Tile,
    }
}
