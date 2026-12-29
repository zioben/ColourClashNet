using ColourClashNet.Color;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ColourClashProcessing.BackgroundTiles
{
    /// <summary>
    /// A tile of the tile sheet. Tile 0 is always the empty tile (only transparent pixels).
    /// </summary>
    public sealed record BackgroundTile
    {
        /// <summary>0-based tile id; 0 is the empty tile.</summary>
        public int Id { get; init; }

        /// <summary>Rectangle of the tile in the tile sheet.</summary>
        public RoiRect Rect { get; init; } = new(0, 0, 0, 0);

        /// <summary>Opaque pixels of the tile.</summary>
        public int Area { get; init; }

        /// <summary>Number of placements of the tile.</summary>
        public int Uses { get; init; }
    }

    /// <summary>
    /// A tile drawn in the input image. The stored tile is rotated clockwise by <see cref="Rotation"/> degrees, then
    /// mirrored (<see cref="FlipX"/> left to right, <see cref="FlipY"/> top to bottom), and drawn with its top left
    /// corner at (<see cref="X"/>, <see cref="Y"/>); its transparent pixels are not drawn.
    /// </summary>
    /// <param name="Tile">Tile id.</param>
    /// <param name="X">Left column in the input image (may be negative or outside: the tile is clipped).</param>
    /// <param name="Y">Top row in the input image.</param>
    /// <param name="Rotation">Clockwise rotation: 0, 90, 180 or 270.</param>
    /// <param name="FlipX">Mirrored left to right (after the rotation).</param>
    /// <param name="FlipY">Mirrored top to bottom (after the rotation).</param>
    /// <param name="Blob">Index of the background in <see cref="BackgroundTilesMap.Blobs"/>.</param>
    public sealed record TilePlacement(int Tile, int X, int Y, int Rotation, bool FlipX, bool FlipY, int Blob);

    /// <summary>
    /// A background (a blob of the input image) and the grid of its tiles.
    /// </summary>
    public sealed record BackgroundBlob
    {
        /// <summary>0-based index.</summary>
        public int Index { get; init; }

        /// <summary>Id of the blob in the input image.</summary>
        public int BlobId { get; init; }

        /// <summary>Bounding rectangle of the blob in the input image.</summary>
        public RoiRect Rect { get; init; } = new(0, 0, 0, 0);

        /// <summary>Rectangle of the blob in the original sheet, when the ROI map of the input is known.</summary>
        public RoiRect? Original { get; init; }

        /// <summary>Opaque pixels of the blob.</summary>
        public int Area { get; init; }

        /// <summary>Top left corner of the tile grid in the input image (at or before the corner of the blob).</summary>
        public int GridX { get; init; }

        /// <summary>Top row of the tile grid in the input image.</summary>
        public int GridY { get; init; }

        /// <summary>Columns of the grid (<see cref="TileOffsetMode.Blob"/>: the placements of the blob are its cells, row by row).</summary>
        public int Columns { get; init; }

        /// <summary>Rows of the grid.</summary>
        public int Rows { get; init; }

        /// <summary>Pixels of the rebuilt blob that differ from the source (0 when lossless).</summary>
        public int Error { get; init; }
    }

    /// <summary>
    /// JSON descriptor of a background tiles decomposition: the tiles in the tile sheet and the placements that rebuild
    /// the input image; through <see cref="BackgroundBlob.Original"/> it leads back to the original sheet.
    /// </summary>
    public sealed record BackgroundTilesMap
    {
        static readonly string sC = nameof(BackgroundTilesMap);

        static readonly JsonSerializerOptions jsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>Format version.</summary>
        public int Version { get; init; } = 1;

        /// <summary>File name of the tile sheet (may be empty).</summary>
        public string Image { get; init; } = string.Empty;

        /// <summary>Tile sheet width.</summary>
        public int Width { get; init; }

        /// <summary>Tile sheet height.</summary>
        public int Height { get; init; }

        /// <summary>File name of the input image (may be empty).</summary>
        public string Source { get; init; } = string.Empty;

        /// <summary>Input image width.</summary>
        public int SourceWidth { get; init; }

        /// <summary>Input image height.</summary>
        public int SourceHeight { get; init; }

        /// <summary>Tile width.</summary>
        public int TileWidth { get; init; }

        /// <summary>Tile height.</summary>
        public int TileHeight { get; init; }

        /// <summary>Transparent color, in the tile sheet and in the rebuilt image.</summary>
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; }

        /// <summary>The tiles, by id; tile 0 is the empty tile.</summary>
        public IReadOnlyList<BackgroundTile> Tiles { get; init; } = Array.Empty<BackgroundTile>();

        /// <summary>The backgrounds, in input order.</summary>
        public IReadOnlyList<BackgroundBlob> Blobs { get; init; } = Array.Empty<BackgroundBlob>();

        /// <summary>The tiles drawn, blob by blob and row by row, in drawing order.</summary>
        public IReadOnlyList<TilePlacement> Placements { get; init; } = Array.Empty<TilePlacement>();

        /// <summary>Placements that draw a tile other than the empty tile.</summary>
        [JsonIgnore]
        public int UsedCells => Placements.Count(p => p.Tile != 0);

        /// <summary>
        /// Returns the validation errors (empty when valid): tiles outside the sheet, unknown tiles or blobs, bad transforms.
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (Width <= 0 || Height <= 0)
                yield return $"invalid tile sheet size {Width}x{Height}";
            if (SourceWidth <= 0 || SourceHeight <= 0)
                yield return $"invalid source size {SourceWidth}x{SourceHeight}";
            if (TileWidth <= 0 || TileHeight <= 0)
                yield return $"invalid tile size {TileWidth}x{TileHeight}";
            if (Tiles == null || Blobs == null || Placements == null)
            {
                yield return "tiles, blobs or placements are missing";
                yield break;
            }
            for (int i = 0; i < Tiles.Count; i++)
            {
                var r = Tiles[i].Rect;
                if (Tiles[i].Id != i)
                    yield return $"tile {i} has id {Tiles[i].Id}";
                if (r == null || r.Width != TileWidth || r.Height != TileHeight || r.X < 0 || r.Y < 0 || r.Right > Width || r.Bottom > Height)
                    yield return $"tile {i} is outside the {Width}x{Height} sheet or not {TileWidth}x{TileHeight}";
            }
            foreach (var p in Placements)
            {
                if (p.Tile < 0 || p.Tile >= Tiles.Count)
                    yield return $"a placement uses the unknown tile {p.Tile}";
                if (p.Blob < 0 || p.Blob >= Blobs.Count)
                    yield return $"a placement uses the unknown blob {p.Blob}";
                if (p.Rotation is not (0 or 90 or 180 or 270) || (p.Rotation % 180 != 0 && TileWidth != TileHeight))
                    yield return $"tile {p.Tile} at {p.X},{p.Y} has the invalid rotation {p.Rotation}";
            }
        }

        /// <summary>
        /// Index (y * TileWidth + x) of the stored tile pixel drawn at (<paramref name="x"/>, <paramref name="y"/>) of a
        /// placement with the given transform.
        /// </summary>
        public static int SourceIndex(int tileWidth, int tileHeight, int rotation, bool flipX, bool flipY, int x, int y)
        {
            // The placed tile is tileWidth x tileHeight (90 and 270 only for square tiles): undo the flips, then the rotation
            if (flipX)
                x = tileWidth - 1 - x;
            if (flipY)
                y = tileHeight - 1 - y;
            return rotation switch
            {
                90 => (tileHeight - 1 - x) * tileWidth + y,
                180 => (tileHeight - 1 - y) * tileWidth + tileWidth - 1 - x,
                270 => x * tileWidth + tileWidth - 1 - y,
                _ => y * tileWidth + x,
            };
        }

        /// <summary>Serializes the map as indented JSON.</summary>
        public string ToJson() => JsonSerializer.Serialize(this, jsonOptions);

        /// <summary>Reads a map from JSON text.</summary>
        /// <exception cref="JsonException">Invalid JSON.</exception>
        public static BackgroundTilesMap FromJson(string json)
            => JsonSerializer.Deserialize<BackgroundTilesMap>(json, jsonOptions) ?? throw new JsonException("empty background tiles map");

        /// <summary>
        /// Saves the map as a JSON file, creating the folder if needed.
        /// </summary>
        /// <returns>True on success.</returns>
        public bool Save(string fileName)
        {
            string sM = nameof(Save);
            try
            {
                var directory = Path.GetDirectoryName(Path.GetFullPath(fileName));
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                File.WriteAllText(fileName, ToJson());
                LogMan.Debug(sC, sM, $"{Tiles.Count} tiles and {Placements.Count} placements saved to {fileName}");
                return true;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot save the background tiles map to {fileName}", ex);
                return false;
            }
        }

        /// <summary>
        /// Loads a map from a JSON file.
        /// </summary>
        /// <returns>The map, or null on error.</returns>
        public static BackgroundTilesMap? Load(string fileName)
        {
            string sM = nameof(Load);
            try
            {
                return FromJson(File.ReadAllText(fileName));
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot load the background tiles map {fileName}", ex);
                return null;
            }
        }
    }
}
