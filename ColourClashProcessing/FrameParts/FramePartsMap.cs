using ColourClashNet.Color;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ColourClashProcessing.FrameParts
{
    /// <summary>
    /// A part of the part sheet: a rectangle of graphics stored once and drawn in one or more frames.
    /// </summary>
    public sealed record FramePart
    {
        /// <summary>1-based part id.</summary>
        public int Id { get; init; }

        /// <summary>Rectangle of the part in the part sheet.</summary>
        public RoiRect Rect { get; init; } = new(0, 0, 0, 0);

        /// <summary>Opaque pixels of the part.</summary>
        public int Area { get; init; }

        /// <summary>Number of placements of the part in all the frames.</summary>
        public int Uses { get; init; }

        /// <summary>True for a residual part (pixels no shared part covers).</summary>
        public bool Residual { get; init; }
    }

    /// <summary>
    /// A part drawn in a frame. <see cref="X"/> and <see cref="Y"/> are the top left corner of the part relative to the
    /// frame anchor: the left column and the row below the bottom row of the frame, so <see cref="Y"/> is negative.
    /// </summary>
    /// <param name="Part">Part id.</param>
    /// <param name="X">Left column of the part, from the left column of the frame.</param>
    /// <param name="Y">Top row of the part, from the row below the frame (negative).</param>
    /// <param name="Order">Drawing order in the frame: a later part draws over an earlier one.</param>
    public sealed record PartPlacement(int Part, int X, int Y, int Order);

    /// <summary>
    /// A frame rebuilt from parts.
    /// </summary>
    public sealed record FrameComposition
    {
        /// <summary>0-based frame index.</summary>
        public int Index { get; init; }

        /// <summary>Id of the blob in the input image.</summary>
        public int BlobId { get; init; }

        /// <summary>Rectangle of the frame in the input image (the stack).</summary>
        public RoiRect Stack { get; init; } = new(0, 0, 0, 0);

        /// <summary>Rectangle of the frame in the original sprite sheet, when the ROI map of the stack is known.</summary>
        public RoiRect? Original { get; init; }

        /// <summary>Opaque pixels of the frame.</summary>
        public int Area { get; init; }

        /// <summary>
        /// Index of the first frame with the same pixels, or null: a copy is not analysed again and has the same
        /// placements as that frame.
        /// </summary>
        public int? SameAs { get; init; }

        /// <summary>Parts to draw, in drawing order.</summary>
        public IReadOnlyList<PartPlacement> Placements { get; init; } = Array.Empty<PartPlacement>();

        /// <summary>Pixels of the rebuilt frame that differ from the source (0 when lossless).</summary>
        public int Error { get; init; }
    }

    /// <summary>
    /// JSON descriptor of a frame parts decomposition: the parts in the part sheet and, for every frame, the parts to
    /// draw. With the part sheet it rebuilds the input image and, through <see cref="FrameComposition.Original"/>,
    /// leads back to the original blobs.
    /// </summary>
    public sealed record FramePartsMap
    {
        static readonly string sC = nameof(FramePartsMap);

        static readonly JsonSerializerOptions jsonOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };

        /// <summary>Format version.</summary>
        public int Version { get; init; } = 1;

        /// <summary>File name of the part sheet (may be empty).</summary>
        public string Image { get; init; } = string.Empty;

        /// <summary>Part sheet width.</summary>
        public int Width { get; init; }

        /// <summary>Part sheet height.</summary>
        public int Height { get; init; }

        /// <summary>File name of the input image, the stack (may be empty).</summary>
        public string Source { get; init; } = string.Empty;

        /// <summary>Input image width.</summary>
        public int SourceWidth { get; init; }

        /// <summary>Input image height.</summary>
        public int SourceHeight { get; init; }

        /// <summary>Color outside the parts, in the part sheet and in the rebuilt image.</summary>
        [JsonConverter(typeof(ColorJsonConverter))]
        public int BackgroundColor { get; init; }

        /// <summary>The parts, by id.</summary>
        public IReadOnlyList<FramePart> Parts { get; init; } = Array.Empty<FramePart>();

        /// <summary>The frames, in input order.</summary>
        public IReadOnlyList<FrameComposition> Frames { get; init; } = Array.Empty<FrameComposition>();

        /// <summary>Opaque pixels of all the frames.</summary>
        [JsonIgnore]
        public long FramePixels => Frames.Sum(f => (long)f.Area);

        /// <summary>Opaque pixels of all the parts: the pixels stored.</summary>
        [JsonIgnore]
        public long PartPixels => Parts.Sum(p => (long)p.Area);

        /// <summary>
        /// Returns the validation errors (empty when valid): parts outside the sheet, unknown parts, frames outside the input.
        /// </summary>
        public IEnumerable<string> Validate()
        {
            if (Width <= 0 || Height <= 0)
                yield return $"invalid part sheet size {Width}x{Height}";
            if (SourceWidth <= 0 || SourceHeight <= 0)
                yield return $"invalid source size {SourceWidth}x{SourceHeight}";
            if (Parts == null || Frames == null)
            {
                yield return "parts or frames are missing";
                yield break;
            }
            var ids = new HashSet<int>();
            foreach (var part in Parts)
            {
                if (!ids.Add(part.Id))
                    yield return $"part {part.Id} is repeated";
                var r = part.Rect;
                if (r == null || r.Width <= 0 || r.Height <= 0 || r.X < 0 || r.Y < 0 || r.Right > Width || r.Bottom > Height)
                    yield return $"part {part.Id} is outside the {Width}x{Height} part sheet";
            }
            foreach (var frame in Frames)
            {
                var s = frame.Stack;
                if (s == null || s.X < 0 || s.Y < 0 || s.Right > SourceWidth || s.Bottom > SourceHeight)
                    yield return $"frame {frame.Index} is outside the {SourceWidth}x{SourceHeight} source";
                if (frame.SameAs is int same && (same < 0 || same >= frame.Index))
                    yield return $"frame {frame.Index} is a copy of frame {same}, which does not come before it";
                foreach (var placement in frame.Placements ?? Array.Empty<PartPlacement>())
                    if (!ids.Contains(placement.Part))
                        yield return $"frame {frame.Index} uses the unknown part {placement.Part}";
            }
        }

        /// <summary>Serializes the map as indented JSON.</summary>
        public string ToJson() => JsonSerializer.Serialize(this, jsonOptions);

        /// <summary>Reads a map from JSON text.</summary>
        /// <exception cref="JsonException">Invalid JSON.</exception>
        public static FramePartsMap FromJson(string json)
            => JsonSerializer.Deserialize<FramePartsMap>(json, jsonOptions) ?? throw new JsonException("empty frame parts map");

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
                LogMan.Debug(sC, sM, $"{Parts.Count} parts and {Frames.Count} frames saved to {fileName}");
                return true;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot save the frame parts map to {fileName}", ex);
                return false;
            }
        }

        /// <summary>
        /// Loads a map from a JSON file.
        /// </summary>
        /// <returns>The map, or null on error.</returns>
        public static FramePartsMap? Load(string fileName)
        {
            string sM = nameof(Load);
            try
            {
                return FromJson(File.ReadAllText(fileName));
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"cannot load the frame parts map {fileName}", ex);
                return null;
            }
        }
    }
}
