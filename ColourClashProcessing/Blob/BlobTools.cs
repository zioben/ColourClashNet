using ColourClashNet.Imaging;
using ColourClashNet.Log;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Reflection.Metadata.Ecma335;
using System.Text;

namespace ColourClashProcessing.Blob
{
    /// <summary>
    /// Export and layout helpers for detected blobs.
    /// </summary>
    public static class BlobTools
    {
        static string sC = nameof(BlobTools);
        /// <summary>
        /// Saves every blob as a separate image file named <c>{prefix}Blob_{id}</c> in <paramref name="path"/>.
        /// </summary>
        /// <returns>True if all images were saved.</returns>
        public static bool ExportImages(Blob blob, string path, string prefix, ImageSaveFormat format, int imageQuality)
        {
            string sM = nameof(ExportImages);
            try
            {
                Directory.CreateDirectory(path);
                var imageList = blob.ToImageList();
                LogMan.Debug(sC, sM, $"exporting {imageList.Count} blob images to {path} as {format}");
                var result = true;
                foreach (var image in imageList)
                {
                    result &= ImageTools.SaveImage(image, Path.Combine(path, $"{prefix}Blob_{Convert.ToInt32(image.Name):D3}"), format, imageQuality);
                }
                if (!result)
                    LogMan.Error(sC, sM, $"some blob images could not be saved to {path}");
                return result;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"blob image export to {path} failed", ex);
                return false;
            }
        }

        /// <summary>
        /// Saves every blob as a PNG file.
        /// </summary>
        public static bool ExportImages(Blob blob, string path, string prefix)
            => ExportImages(blob, path, prefix, ImageSaveFormat.Png, 80);


        /// <summary>
        /// Packs the blob images on the smallest sheet and saves it as <c>{prefix}Pack</c> plus its ROI map
        /// <c>{prefix}Pack.json</c> in <paramref name="path"/>.
        /// </summary>
        /// <returns>True if the image and the map were saved.</returns>
        public static bool RepackImages(Blob blob, string path, string prefix, ImageSaveFormat format, int imageQuality)
        {
            string sM = nameof(RepackImages);
            try
            {
                var packed = PackImages(blob, new PackOptions(), out var roiMap);
                if (packed == null || roiMap == null)
                    return false;
                Directory.CreateDirectory(path);
                var name = $"{prefix}Pack";
                var saved = ImageTools.SaveImage(packed, Path.Combine(path, name), format, imageQuality);
                saved &= (roiMap with { Image = name }).Save(Path.Combine(path, $"{name}.json"));
                if (!saved)
                    LogMan.Error(sC, sM, $"the packed blobs could not be saved to {path}");
                return saved;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"packed blob export to {path} failed", ex);
                return false;
            }
        }

        /// <summary>
        /// Packs the blob images on the sheet with the smallest area (<see cref="RectanglePacker"/>).
        /// </summary>
        /// <param name="blob">Detected blobs</param>
        /// <param name="options">Padding, width alignment and maximum width</param>
        /// <param name="roiMap">Rectangle of every blob in the sheet and in the source image; null on error.</param>
        /// <returns>The packed image, or null on error.</returns>
        public static ImageData? PackImages(Blob blob, PackOptions options, out RoiMap? roiMap)
        {
            string sM = nameof(PackImages);
            roiMap = null;
            try
            {
                ArgumentNullException.ThrowIfNull(blob);
                var items = blob.BlobList.ToList();
                var images = items.Select(blob.GetBlobImage).ToList();
                return PackImages(images, items, blob.Options.BackgroundColor, options, out roiMap);
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "blob packing failed", ex);
                return null;
            }
        }

        /// <summary>
        /// Packs images on the sheet with the smallest area (<see cref="RectanglePacker"/>).
        /// </summary>
        /// <param name="images">Images to pack.</param>
        /// <param name="items">Blob of every image, for the ids and the source rectangles; null when not known.</param>
        /// <param name="backgroundColor">Color of the sheet outside the images.</param>
        /// <param name="options">Padding, width alignment and maximum width</param>
        /// <param name="roiMap">Rectangle of every image in the sheet; null on error.</param>
        /// <returns>The packed image, or null on error.</returns>
        public static ImageData? PackImages(IReadOnlyList<ImageData> images, IReadOnlyList<BlobItem>? items, int backgroundColor, PackOptions options, out RoiMap? roiMap)
        {
            string sM = nameof(PackImages);
            roiMap = null;
            try
            {
                ArgumentNullException.ThrowIfNull(images);
                ArgumentNullException.ThrowIfNull(options);
                if (images.Count == 0)
                {
                    LogMan.Error(sC, sM, "there are no images to pack");
                    return null;
                }
                if (items != null && items.Count != images.Count)
                    throw new ArgumentException($"{images.Count} images but {items.Count} blobs", nameof(items));
                var pack = RectanglePacker.Pack(images.Select(i => (i.Width, i.Height)).ToList(), options);
                var matrix = MatrixTools.CreateMatrix(pack.Width, pack.Height, backgroundColor);
                var rois = new List<RoiEntry>(images.Count);
                for (int i = 0; i < images.Count; i++)
                {
                    var rect = pack.Rects[i];
                    if (!MatrixTools.Blit(images[i], matrix, 0, 0, rect.X, rect.Y, rect.Width, rect.Height))
                    {
                        LogMan.Error(sC, sM, $"Blit failed for image {images[i].Name} at ({rect.X},{rect.Y})");
                        return null;
                    }
                    rois.Add(CreateEntry(i + 1, rect, items?[i]));
                }
                roiMap = new RoiMap { Width = pack.Width, Height = pack.Height, BackgroundColor = backgroundColor, Rois = rois };
                return new ImageData().Create(matrix);
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "image packing failed", ex);
                return null;
            }
        }

        /// <summary>
        /// Stacks the blob images vertically into a single image, with optional padding.
        /// </summary>
        /// <param name="blob">Detected blobs</param>
        /// <param name="maxWidth">Skips blobs wider than this value (0 = no limit)</param>
        /// <param name="xPaddingL">Left padding</param>
        /// <param name="xPaddingR">Right padding</param>
        /// <param name="yPaddingT">Top padding of each blob</param>
        /// <param name="yPaddingB">Bottom padding of each blob</param>
        /// <returns>The stacked image, or null on error.</returns>
        public static ImageData? ReshapeVertical(Blob blob, int maxWidth, int xPaddingL, int xPaddingR, int yPaddingT, int yPaddingB)
            => ReshapeVertical(blob, maxWidth, xPaddingL, xPaddingR, yPaddingT, yPaddingB, out _);

        /// <summary>
        /// Stacks the blob images vertically into a single image, with optional padding, and describes where every
        /// blob went.
        /// </summary>
        /// <param name="blob">Detected blobs</param>
        /// <param name="maxWidth">Skips blobs wider than this value (0 = no limit)</param>
        /// <param name="xPaddingL">Left padding</param>
        /// <param name="xPaddingR">Right padding</param>
        /// <param name="yPaddingT">Top padding of each blob</param>
        /// <param name="yPaddingB">Bottom padding of each blob</param>
        /// <param name="roiMap">Rectangle of every blob in the stack and in the source image; null on error.</param>
        /// <returns>The stacked image, or null on error.</returns>
        public static ImageData? ReshapeVertical(Blob blob, int maxWidth, int xPaddingL, int xPaddingR, int yPaddingT, int yPaddingB, out RoiMap? roiMap)
        {
            string sM = nameof(ReshapeVertical);
            roiMap = null;
            try
            {
                if (blob == null) throw new ArgumentNullException(nameof(blob));
                // Get all blobs, with their items for the ROI map
                var items = blob.BlobList.Where(b => maxWidth <= 0 || b.Width <= maxWidth).ToList();
                var list = items.Select(blob.GetBlobImage).ToList();
                var count = list.Count;
                if (count == 0)
                {
                    LogMan.Error(sC, sM, "there are no blobs to stack");
                    return null;
                }
                // evaluates the maximum width of the images and the total height of the images
                var maxWidthFound = list.Max(x => x.Width);
                var imageW = maxWidthFound + xPaddingL + xPaddingR;
                var imageH = list.Sum(x => x.Height) + (yPaddingT + yPaddingB) * (count);
                var matrix = MatrixTools.CreateMatrix(imageW, imageH, blob.Options.BackgroundColor);
                var rois = new List<RoiEntry>(count);
                // starting point for the first image
                int xStart = xPaddingL;
                int yStart = yPaddingT;
                for (int i = 0; i < count; i++)
                {
                    var image = list[i];
                    if (!MatrixTools.Blit(image, matrix, 0, 0, xStart, yStart, image.Width, image.Height))
                    {
                        LogMan.Error(sC, sM, $"Blit failed for image {image.Name} at position ({xStart},{yStart})");
                        return null;
                    }
                    rois.Add(CreateEntry(i + 1, new RoiRect(xStart, yStart, image.Width, image.Height), items[i]));
                    yStart += image.Height + yPaddingT + yPaddingB;
                }
                roiMap = new RoiMap { Width = imageW, Height = imageH, BackgroundColor = blob.Options.BackgroundColor, Rois = rois };
                var outImage = new ImageData().Create(matrix);
                return outImage;
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "vertical reshape failed", ex);
                return null;
            }
        }

        /// <summary>
        /// ROI entry of a piece placed at <paramref name="rect"/>, with the source rectangle of its blob when known.
        /// </summary>
        static RoiEntry CreateEntry(int id, RoiRect rect, BlobItem? item) => new()
        {
            Id = id,
            BlobId = item?.BlobId ?? 0,
            Rect = rect,
            Source = item == null ? null : new RoiRect(item.XMin, item.YMin, item.Width, item.Height),
            Area = item?.Area ?? 0,
        };
    }
}