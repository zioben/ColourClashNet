using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using ColourClashProcessing.BackgroundTiles;
using ColourClashProcessing.FrameParts;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ColourClashNet.Pipeline
{
    /// <summary>
    /// Outcome of one pipeline step.
    /// </summary>
    public sealed class PipelineStepResult
    {
        /// <summary>Step position, from 1.</summary>
        public int Number { get; init; }
        /// <summary>The step.</summary>
        public PipelineStep Step { get; init; } = null!;
        /// <summary>True when the step completed.</summary>
        public bool IsSuccess { get; init; }
        /// <summary>Result or error message.</summary>
        public string Message { get; init; } = string.Empty;
        /// <summary>Duration, in milliseconds.</summary>
        public double ProcessingTimeMilliseconds { get; init; }
        /// <summary>Mean color error of a transformation step; NaN for the other steps.</summary>
        public double TransformationError { get; init; } = double.NaN;
    }

    /// <summary>
    /// Outcome of a pipeline run.
    /// </summary>
    public sealed class PipelineResult
    {
        /// <summary>True when every step completed.</summary>
        public bool IsSuccess { get; init; }
        /// <summary>Summary, or the error of the failed step.</summary>
        public string Message { get; init; } = string.Empty;
        /// <summary>Image after the last completed step.</summary>
        public ImageData? Image { get; init; }
        /// <summary>Results of the steps that were run.</summary>
        public IReadOnlyList<PipelineStepResult> Steps { get; init; } = Array.Empty<PipelineStepResult>();
        /// <summary>Exception that stopped the run, if any.</summary>
        public Exception? Exception { get; init; }
        /// <summary>Duration of the run, in milliseconds.</summary>
        public double ProcessingTimeMilliseconds { get; init; }
    }

    /// <summary>
    /// Event data of the step events of <see cref="PipelineRunner"/>.
    /// </summary>
    public sealed class PipelineStepEventArgs : EventArgs
    {
        /// <summary>Step position, from 1.</summary>
        public int Number { get; init; }
        /// <summary>Number of steps.</summary>
        public int Count { get; init; }
        /// <summary>The step.</summary>
        public PipelineStep Step { get; init; } = null!;
        /// <summary>Result of the step; null in <see cref="PipelineRunner.StepStarted"/>.</summary>
        public PipelineStepResult? Result { get; init; }
    }

    /// <summary>
    /// Runs a <see cref="PipelineDefinition"/>: each step works on the image produced by the previous one.
    /// <para/>
    /// The run stops at the first failing step; errors and cancellation are returned in the result, never thrown.
    /// </summary>
    public sealed class PipelineRunner
    {
        static readonly string sC = nameof(PipelineRunner);

        /// <summary>
        /// Folder used to resolve the relative paths of the load and save steps (usually the folder of the pipeline file).
        /// The current folder when empty.
        /// </summary>
        public string BaseDirectory { get; init; } = string.Empty;

        /// <summary>
        /// Raised before each step.
        /// </summary>
        public event EventHandler<PipelineStepEventArgs>? StepStarted;

        /// <summary>
        /// Raised after each step, also when it fails.
        /// </summary>
        public event EventHandler<PipelineStepEventArgs>? StepCompleted;

        /// <summary>
        /// Progress of the transformation steps (forwarded <see cref="IColorTransform.Progress"/> events).
        /// </summary>
        public event EventHandler<ColorProcessingEventArgs>? Progress;

        /// <summary>
        /// Runs <paramref name="pipeline"/>.
        /// </summary>
        /// <param name="pipeline">Pipeline to run</param>
        /// <param name="input">Starting image, used until a load step replaces it (optional when the pipeline starts with a load step)</param>
        /// <param name="token">Cancellation token</param>
        /// <returns>The result, with the last image and the result of every step.</returns>
        public PipelineResult Run(PipelineDefinition pipeline, ImageData? input = null, CancellationToken token = default)
        {
            string sM = nameof(Run);
            var chrono = Stopwatch.StartNew();
            var stepResults = new List<PipelineStepResult>();
            var image = input;
            lastScreen = null;
            lastOptions = null;
            lastData = null;
            lastSource = input?.Name ?? "";

            var errors = pipeline?.Validate().ToList() ?? new List<string> { "pipeline is missing" };
            if (errors.Count > 0)
            {
                var message = $"invalid pipeline : {string.Join("; ", errors)}";
                LogMan.Error(sC, sM, message);
                return Fail(message, null);
            }

            LogMan.Message(sC, sM, $"pipeline '{pipeline!.Name}' started : {pipeline.Steps.Count} steps");
            try
            {
                for (int i = 0; i < pipeline.Steps.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    var step = pipeline.Steps[i];
                    StepStarted?.Invoke(this, new PipelineStepEventArgs { Number = i + 1, Count = pipeline.Steps.Count, Step = step });
                    LogMan.Debug(sC, sM, $"step {i + 1}/{pipeline.Steps.Count} : {step}");

                    var stepChrono = Stopwatch.StartNew();
                    var (nextImage, stepMessage, error) = RunStep(step, image, token);
                    var stepResult = new PipelineStepResult
                    {
                        Number = i + 1,
                        Step = step,
                        IsSuccess = nextImage != null,
                        Message = stepMessage,
                        ProcessingTimeMilliseconds = stepChrono.Elapsed.TotalMilliseconds,
                        TransformationError = error,
                    };
                    stepResults.Add(stepResult);
                    StepCompleted?.Invoke(this, new PipelineStepEventArgs { Number = i + 1, Count = pipeline.Steps.Count, Step = step, Result = stepResult });

                    if (nextImage == null)
                    {
                        var message = $"step {i + 1} ({step}) failed : {stepMessage}";
                        LogMan.Error(sC, sM, message);
                        return Fail(message, null);
                    }
                    image = nextImage;
                }
            }
            catch (OperationCanceledException ex)
            {
                LogMan.Warning(sC, sM, $"pipeline '{pipeline.Name}' cancelled");
                return Fail("pipeline cancelled", ex);
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"pipeline '{pipeline.Name}' failed", ex);
                return Fail($"pipeline failed : {ex.Message}", ex);
            }

            LogMan.Message(sC, sM, $"pipeline '{pipeline.Name}' completed in {chrono.Elapsed.TotalMilliseconds:f0} ms : {image!.Width}x{image.Height}, {image.Colors} colors");
            return new PipelineResult
            {
                IsSuccess = true,
                Message = $"{stepResults.Count} steps completed",
                Image = image,
                Steps = stepResults,
                ProcessingTimeMilliseconds = chrono.Elapsed.TotalMilliseconds,
            };

            PipelineResult Fail(string message, Exception? ex) => new()
            {
                IsSuccess = false,
                Message = message,
                Image = image,
                Steps = stepResults,
                Exception = ex,
                ProcessingTimeMilliseconds = chrono.Elapsed.TotalMilliseconds,
            };
        }

        /// <summary>
        /// Runs <see cref="Run"/> on a worker thread.
        /// </summary>
        public Task<PipelineResult> RunAsync(PipelineDefinition pipeline, ImageData? input = null, CancellationToken token = default)
            => Task.Run(() => Run(pipeline, input, token), token);

        // Text screen of the last transformation that produced one, for the ExportText steps
        TextScreen? lastScreen;

        // ROI map of the image made by the last Blob step, for the FrameParts and BackgroundTiles steps
        RoiMap? lastRoiMap;

        // Options and machine data of the last transformation, for the Export steps (cleared when another step changes the image)
        TransformOptions? lastOptions;
        IReadOnlyList<object>? lastData;
        string lastSource = "";

        /// <summary>
        /// Runs one step.
        /// </summary>
        /// <returns>The new image (null on failure), a message and the transformation error (NaN when not applicable).</returns>
        (ImageData? image, string message, double error) RunStep(PipelineStep step, ImageData? image, CancellationToken token)
        {
            // A step that changes the image makes the machine data of the last transformation obsolete
            if (step is LoadStep or CropStep or ResizeStep or RoiStep or BlobStep or FramePartsStep or FramePartsRebuildStep or BackgroundTilesStep or BackgroundTilesRebuildStep)
            {
                lastOptions = null;
                lastData = null;
            }
            // The ROI map of the blobs is valid only for the image the Blob step made
            if (step is LoadStep or CropStep or ResizeStep or RoiStep or TransformStep or FramePartsRebuildStep or BackgroundTilesRebuildStep)
                lastRoiMap = null;
            if (step is LoadStep load)
            {
                var path = ResolvePath(load.File);
                lastSource = Path.GetFileName(path);
                var loaded = File.Exists(path) ? ImageTools.LoadImage(path) : null;
                return loaded == null
                    ? (null, $"cannot load {path}", double.NaN)
                    : (loaded, $"loaded {path} : {loaded.Width}x{loaded.Height}, {loaded.Colors} colors", double.NaN);
            }

            if (image == null)
                return (null, "there is no image yet: add a load step or give an input image", double.NaN);

            switch (step)
            {
                case CropStep crop:
                    {
                        var cropped = image.Extract(crop.X, crop.Y, crop.Width, crop.Height);
                        return (cropped, $"cropped to {crop.Width}x{crop.Height} at ({crop.X},{crop.Y})", double.NaN);
                    }
                case ResizeStep resize:
                    {
                        // A zero size keeps the aspect ratio from the other one
                        int width = resize.Width > 0 ? resize.Width : Math.Max(1, (int)Math.Round((double)image.Width * resize.Height / image.Height));
                        int height = resize.Height > 0 ? resize.Height : Math.Max(1, (int)Math.Round((double)image.Height * resize.Width / image.Width));
                        var resized = ImageTools.Resize(image, width, height, resize.Mode == ResizeMode.Average);
                        return (resized, $"resized to {width}x{height} ({resize.Mode})", double.NaN);
                    }
                case RoiStep roi:
                    {
                        var shape = roi.ToShape();
                        var extracted = shape.ExtractFrom(image, roi.OutsideColor);
                        return extracted == null
                            ? (null, $"the {roi.Shape} region is outside the {image.Width}x{image.Height} image", double.NaN)
                            : (extracted, $"{roi.Shape} region {extracted.Width}x{extracted.Height}", double.NaN);
                    }
                case BlobStep blobStep:
                    {
                        var blob = new ColourClashProcessing.Blob.Blob { Options = blobStep.Options };
                        var detection = blob.Process(image, token);
                        token.ThrowIfCancellationRequested();
                        if (!detection.IsSuccess)
                            return (null, detection.Message, double.NaN);
                        if (blob.BlobList.Count == 0)
                            return (null, "no blobs found: check the background colors and the size filters", double.NaN);
                        RoiMap? roiMap;
                        var placed = blobStep.Layout == BlobLayout.Packed
                            ? BlobTools.PackImages(blob, new PackOptions { Padding = blobStep.Padding, WidthAlign = blobStep.WidthAlign, MaxWidth = blobStep.MaxWidth }, out roiMap)
                            : BlobTools.ReshapeVertical(blob, 0, blobStep.Padding, blobStep.Padding, 0, blobStep.Padding, out roiMap);
                        if (placed == null || roiMap == null)
                            return (null, blobStep.Layout == BlobLayout.Packed ? "cannot pack the blobs" : "cannot stack the blobs", double.NaN);
                        roiMap = roiMap with { Source = lastSource };
                        lastRoiMap = roiMap;
                        string exported = string.Empty;
                        if (!string.IsNullOrWhiteSpace(blobStep.ExportFolder))
                        {
                            var folder = ResolvePath(blobStep.ExportFolder);
                            if (!BlobTools.ExportImages(blob, folder, blobStep.ExportPrefix))
                                return (null, $"cannot export the blobs to {folder}", double.NaN);
                            // Blob analysis (regions of the source) and output image (regions of the stack or sheet)
                            if (!(blob.ToRoiMap() with { Image = lastSource, Source = lastSource }).Save(Path.Combine(folder, $"{blobStep.ExportPrefix}Blobs.json"))
                                || !roiMap.Save(Path.Combine(folder, $"{blobStep.ExportPrefix}Rois.json")))
                                return (null, $"cannot save the ROI maps to {folder}", double.NaN);
                            exported = $", exported to {folder}";
                        }
                        if (!string.IsNullOrWhiteSpace(blobStep.RoiFile))
                        {
                            var roiPath = ResolvePath(blobStep.RoiFile);
                            if (!roiMap.Save(roiPath))
                                return (null, $"cannot save the ROI map to {roiPath}", double.NaN);
                            exported += $", ROI map {roiPath}";
                        }
                        return (placed, $"{blob.BlobList.Count} blobs {blobStep.Layout.ToString().ToLowerInvariant()} in {placed.Width}x{placed.Height}{exported}", double.NaN);
                    }
                case FramePartsStep partsStep:
                    {
                        var parts = FramePartsDecomposer.Process(image, partsStep.Options, lastRoiMap, token);
                        lastRoiMap = null;
                        token.ThrowIfCancellationRequested();
                        if (parts == null)
                            return (null, "frame parts decomposition failed: check the background colors", double.NaN);
                        var map = parts.Map with { Source = lastSource };
                        string written = string.Empty;
                        if (!string.IsNullOrWhiteSpace(partsStep.MapFile))
                        {
                            var mapPath = ResolvePath(partsStep.MapFile);
                            if (!map.Save(mapPath))
                                return (null, $"cannot save the frame parts map to {mapPath}", double.NaN);
                            written += $", map {mapPath}";
                        }
                        if (!string.IsNullOrWhiteSpace(partsStep.RebuiltFile))
                        {
                            var rebuiltPath = ResolvePath(partsStep.RebuiltFile);
                            var directory = Path.GetDirectoryName(Path.GetFullPath(rebuiltPath));
                            if (!string.IsNullOrEmpty(directory))
                                Directory.CreateDirectory(directory);
                            if (!ImageTools.SaveImage(parts.Rebuilt, rebuiltPath, FormatFromExtension(rebuiltPath), 100))
                                return (null, $"cannot save the rebuilt frames to {rebuiltPath}", double.NaN);
                            written += $", rebuilt {rebuiltPath}";
                        }
                        return (parts.PartSheet, $"{map.Frames.Count} frames from {map.Parts.Count} parts ({map.Parts.Count(p => !p.Residual)} shared) : {map.FramePixels} pixels stored as {map.PartPixels} ({100 * parts.StoredRatio:F1}%), error {parts.Error}{written}", double.NaN);
                    }
                case FramePartsRebuildStep rebuildStep:
                    {
                        var mapPath = ResolvePath(rebuildStep.MapFile);
                        var map = FramePartsMap.Load(mapPath);
                        if (map == null)
                            return (null, $"cannot load the frame parts map {mapPath}", double.NaN);
                        var rebuilt = FramePartsDecomposer.Rebuild(map, image);
                        return rebuilt == null
                            ? (null, $"cannot rebuild the frames: is the image the part sheet of {mapPath}?", double.NaN)
                            : (rebuilt, $"{map.Frames.Count} frames rebuilt from {map.Parts.Count} parts", double.NaN);
                    }
                case BackgroundTilesStep tilesStep:
                    {
                        var tiles = BackgroundTilesDecomposer.Process(image, tilesStep.Options, lastRoiMap, token);
                        lastRoiMap = null;
                        token.ThrowIfCancellationRequested();
                        if (tiles == null)
                            return (null, "background tiles decomposition failed: check the background colors", double.NaN);
                        var map = tiles.Map with { Source = lastSource };
                        string written = string.Empty;
                        if (!string.IsNullOrWhiteSpace(tilesStep.MapFile))
                        {
                            var mapPath = ResolvePath(tilesStep.MapFile);
                            if (!map.Save(mapPath))
                                return (null, $"cannot save the background tiles map to {mapPath}", double.NaN);
                            written += $", map {mapPath}";
                        }
                        if (!string.IsNullOrWhiteSpace(tilesStep.RebuiltFile))
                        {
                            var rebuiltPath = ResolvePath(tilesStep.RebuiltFile);
                            var directory = Path.GetDirectoryName(Path.GetFullPath(rebuiltPath));
                            if (!string.IsNullOrEmpty(directory))
                                Directory.CreateDirectory(directory);
                            if (!ImageTools.SaveImage(tiles.Rebuilt, rebuiltPath, FormatFromExtension(rebuiltPath), 100))
                                return (null, $"cannot save the rebuilt backgrounds to {rebuiltPath}", double.NaN);
                            written += $", rebuilt {rebuiltPath}";
                        }
                        return (tiles.TileSheet, $"{map.Blobs.Count} backgrounds, {map.UsedCells} cells from {map.Tiles.Count - 1} tiles ({100 * tiles.StoredRatio:F1}%), error {tiles.Error}{written}", double.NaN);
                    }
                case BackgroundTilesRebuildStep tilesRebuildStep:
                    {
                        var mapPath = ResolvePath(tilesRebuildStep.MapFile);
                        var map = BackgroundTilesMap.Load(mapPath);
                        if (map == null)
                            return (null, $"cannot load the background tiles map {mapPath}", double.NaN);
                        var rebuilt = BackgroundTilesDecomposer.Rebuild(map, image);
                        return rebuilt == null
                            ? (null, $"cannot rebuild the backgrounds: is the image the tile sheet of {mapPath}?", double.NaN)
                            : (rebuilt, $"{map.Blobs.Count} backgrounds rebuilt from {map.Tiles.Count - 1} tiles", double.NaN);
                    }
                case TransformStep transformStep:
                    {
                        var options = transformStep.Options!;
                        // A character set file is relative to the pipeline file, like the images
                        if (options is AsciiArtOptions text && !string.IsNullOrWhiteSpace(text.CharacterSetFile))
                            options = text with { CharacterSetFile = ResolvePath(text.CharacterSetFile) };
                        using var transform = ColorTransformBase.CreateTransform(options);
                        transform.Progress += (s, e) => Progress?.Invoke(this, e);
                        var result = transform.Process(image, null, token);
                        token.ThrowIfCancellationRequested();
                        lastScreen = result.IsSuccess && transform is ITextScreenSource source ? source.Screen : lastScreen;
                        if (result.IsSuccess)
                        {
                            lastOptions = options;
                            lastData = MachineDataResolver.Collect(transform);
                        }
                        return result.IsSuccess
                            ? (result.DataOut, $"{transform.Type} : {result.DataOut!.Colors} colors, error {result.TransformationError:g4}", result.TransformationError)
                            : (null, result.Message, double.NaN);
                    }
                case SaveStep save:
                    {
                        var path = ResolvePath(save.File);
                        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
                        if (!string.IsNullOrEmpty(directory))
                            Directory.CreateDirectory(directory);
                        bool saved = save.Format switch
                        {
                            PipelineSaveFormat.IndexedBmp => ImageTools.SaveImageAsIndexedBitmap(image, path),
                            PipelineSaveFormat.Auto => ImageTools.SaveImage(image, path, FormatFromExtension(path), save.Quality),
                            PipelineSaveFormat.Bmp => ImageTools.SaveImage(image, path, ImageSaveFormat.Bmp, save.Quality),
                            PipelineSaveFormat.Jpg => ImageTools.SaveImage(image, path, ImageSaveFormat.Jpg, save.Quality),
                            _ => ImageTools.SaveImage(image, path, ImageSaveFormat.Png, save.Quality),
                        };
                        return saved ? (image, $"saved {path}", double.NaN) : (null, $"cannot save {path}", double.NaN);
                    }
                case ExportStep export:
                    {
                        var path = ResolvePath(export.File);
                        try
                        {
                            var options = export.Options with
                            {
                                Source = string.IsNullOrEmpty(export.Options.Source) ? lastSource : export.Options.Source,
                                Transformation = string.IsNullOrEmpty(export.Options.Transformation) ? lastOptions?.TransformType.ToString() ?? "" : export.Options.Transformation,
                            };
                            var (files, warnings) = ExportRegistry.Export(export.Format, path, image, lastOptions, lastData, options);
                            return (image, $"{export.Format} : {files.Count} files written{(warnings.Count > 0 ? $", {warnings.Count} warnings: {warnings[0]}" : "")}", double.NaN);
                        }
                        catch (ArgumentException ex)
                        {
                            return (null, $"{export.Format} : {ex.Message}", double.NaN);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            return (null, $"cannot write {path} : {ex.Message}", double.NaN);
                        }
                    }
                case ViewerStep viewer:
                    {
                        var path = ResolvePath(viewer.File);
                        try
                        {
                            var (files, warnings) = ViewerRegistry.Write(viewer.Format, path, image, lastOptions, lastData, viewer.Options);
                            return (image, $"{viewer.Format} viewer : {files.Count} files written{(warnings.Count > 0 ? $", {warnings.Count} warnings: {warnings[0]}" : "")}", double.NaN);
                        }
                        catch (ArgumentException ex)
                        {
                            return (null, $"{viewer.Format} viewer : {ex.Message}", double.NaN);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            return (null, $"cannot write {path} : {ex.Message}", double.NaN);
                        }
                    }
                case ExportTextStep export:
                    {
                        if (lastScreen == null)
                            return (null, "there is no text screen: add an AsciiArt or C64 text mode transformation before", double.NaN);
                        var path = ResolvePath(export.File);
                        try
                        {
                            lastScreen.Save(path, export.Format);
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                        {
                            return (null, $"cannot write {path} : {ex.Message}", double.NaN);
                        }
                        return (image, $"text screen {lastScreen.Columns}x{lastScreen.Rows} written to {path}", double.NaN);
                    }
                default:
                    return (null, $"step {step.GetType().Name} is not supported", double.NaN);
            }
        }

        /// <summary>
        /// Resolves a relative path against <see cref="BaseDirectory"/>.
        /// </summary>
        string ResolvePath(string fileName)
            => Path.IsPathRooted(fileName) || string.IsNullOrEmpty(BaseDirectory) ? fileName : Path.Combine(BaseDirectory, fileName);

        /// <summary>
        /// File format from the extension; PNG when unknown.
        /// </summary>
        static ImageSaveFormat FormatFromExtension(string fileName)
            => Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".bmp" => ImageSaveFormat.Bmp,
                ".jpg" or ".jpeg" => ImageSaveFormat.Jpg,
                _ => ImageSaveFormat.Png,
            };
    }
}
