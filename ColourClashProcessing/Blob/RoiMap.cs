using ColourClashNet.Color;
using ColourClashNet.Imaging;
using ColourClashNet.Log;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ColourClashProcessing.Blob
{
    /// <summary>
    /// A rectangle in pixel coordinates (left, top, width, height).
    /// </summary>
    public sealed record RoiRect(int X, int Y, int Width, int Height)
    {
        /// <summary>Right column, exclusive.</summary>
        [JsonIgnore]
        public int Right => X + Width;

        /// <summary>Bottom row, exclusive.</summary>
        [JsonIgnore]
        public int Bottom => Y + Height;

        /// <summary>True if the two rectangles share at least one pixel.</summary>
        public bool Overlaps(RoiRect other)
            => other != null && X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;
    }

    /// <summary>
    /// One region of interest of an image made of pieces (blobs stacked or packed, blobs found in a sprite sheet).
    /// </summary>
    public sealed record RoiEntry
    {
        /// <summary>1-based position of the region in the map.</summary>
        public int Id { get; init; }

        /// <summary>Id of the blob the region comes from (0 when unknown).</summary>
        public int BlobId { get; init; }

        /// <summary>Rectangle of the region in the image described by the map.</summary>
        public RoiRect Rect { get; init; } = new(0, 0, 0, 0);

        /// <summary>Rectangle of the same pixels in the source image, when known (the way back to the original blob).</summary>
        public RoiRect? Source { get; init; }

        /// <summary>Number of foreground pixels (0 when unknown).</summary>
        public int Area { get; init; }
    }

    /// <summary>
    /// JSON descriptor of the regions of interest of an image: where every piece is, and where it came from.
    /// <para/>
    /// Written by the blob analysis (regions in the source image) and by the stacking and packing of the blobs
    /// (regions in the new image, with the source rectangle of each blob).
    /// </summary>
    public sealed record RoiMap
    {
        static readonly string sC = nameof(RoiMap);

        static readonly JsonSerializerOptions jsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>Format version.</summary>
        public int Version { get; init; } = 1;

        /// <summary>File name of the image the regions refer to (may be empty).</summary>
        public string Image { get; init; } = string.Empty;

        /// <summary>Width of the image the regions refer to.</summary>
        public int Width { get; init; }

        /// <summary>Height of the image the regions refer to.</summary>
        public int Height { get; init; }

        /// <summary>File name of the source image the blobs were found in (may be empty).</summary>
        public string Source { get; init; } = string.Empty;

        /// <summary>Background color, outside the regions.</summary>
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; }

        /// <summary>The regions, in the order they were placed.</summary>
        public IReadOnlyList<RoiEntry> Rois { get; init; } = Array.Empty<RoiEntry>();

        /// <summary>
        /// Returns the validation errors (empty when valid): regions outside the image or overlapping.
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (Width <= 0 || Height <= 0)
                yield return $"invalid image size {Width}x{Height}";
            if (Rois == null)
            {
                yield return $"{nameof(Rois)} is missing";
                yield break;
            }
            for (int i = 0; i < Rois.Count; i++)
            {
                var r = Rois[i].Rect;
                if (r == null || r.Width <= 0 || r.Height <= 0)
                    yield return $"region {Rois[i].Id} has no size";
                else if (r.X < 0 || r.Y < 0 || r.Right > Width || r.Bottom > Height)
                    yield return $"region {Rois[i].Id} is outside the {Width}x{Height} image";
            }
        }

        /// <summary>
        /// Cuts the pixels of one region out of <paramref name="image"/>; the image is named after the blob id.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static ImageData Cut(ImageData image, RoiEntry roi)
        {
            ArgumentNullException.ThrowIfNull(image);
            ArgumentNullException.ThrowIfNull(roi);
            var cut = image.Extract(roi.Rect.X, roi.Rect.Y, roi.Rect.Width, roi.Rect.Height);
            cut.Name = $"{roi.BlobId}";
            return cut;
        }

        /// <summary>
        /// Cuts all the regions out of <paramref name="image"/>, in map order.
        /// </summary>
        public List<ImageData> CutAll(ImageData image)
            => Rois.Select(r => Cut(image, r)).ToList();

        /// <summary>Serializes the map as indented JSON.</summary>
        public string ToJson() => JsonSerializer.Serialize(this, jsonOptions);

        /// <summary>Reads a map from JSON text.</summary>
        /// <exception cref="JsonException">Invalid JSON.</exception>
        public static RoiMap FromJson(string json)
            => JsonSerializer.Deserialize<RoiMap>(json, jsonOptions) ?? throw new JsonException("empty ROI map");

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
                LogMan.Debug(sC, sM, $"{Rois.Count} regions saved to {fileName}");
                return true;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot save the ROI map to {fileName}", ex);
                return false;
            }
        }

        /// <summary>
        /// Loads a map from a JSON file.
        /// </summary>
        /// <returns>The map, or null on error.</returns>
        public static RoiMap? Load(string fileName)
        {
            string sM = nameof(Load);
            try
            {
                return FromJson(File.ReadAllText(fileName));
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot load the ROI map {fileName}", ex);
                return null;
            }
        }
    }
}
