using ColourClashProcessing.Threshold;
using ColourClashNet.Color.Dithering;
using ColourClashLib;
using ColourClashLib.Color.Transformation;
using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Drawing;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using ColourClashProcessing.Blob;
using ColourClashProcessing.BackgroundTiles;
using ColourClashProcessing.FrameParts;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlTypes;
using System.Diagnostics.Eventing.Reader;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ColourClashNet.Pipeline;

namespace ColourClashNet.Controls
{
    /// <summary>
    /// Main working control: shows the source and the processed image side by side and exposes
    /// the settings and the commands of every color transformation and of the blob extraction.
    /// </summary>
    public partial class ColorAnalyzer : UserControl
    {
        static readonly string sC = nameof(ColorAnalyzer);





        /// <summary>
        /// Event data raised when the current result is copied to a new container.
        /// </summary>
        public class CopyDataEventArgs : EventArgs
        {
            /// <summary>Image name.</summary>
            public string Name { get; set; }
            /// <summary>Source image.</summary>
            public Image SourceBitmap { get; set; }
            /// <summary>
            /// Processed image.
            /// </summary>
            public Image DestBitmap { get; set; }
            /// <summary>
            /// Area of the processed image to copy.
            /// </summary>
            public Rectangle DestBitmapRoi { get; set; }
        }

        /// <summary>
        /// Event data raised when a new source image is loaded.
        /// </summary>
        public class DataSourceEventArgs : EventArgs
        {
            /// <summary>Image name.</summary>
            public String Name { get; set; }
            /// <summary>Loaded image.</summary>
            public Image SourceBitmap { get; set; }
            /// <summary>
            /// Source file, if any.
            /// </summary>
            public FileInfo SourceFile { get; set; }
        }


        /// <summary>
        /// Raised when the user copies the current result to a new container.
        /// </summary>
        public event EventHandler<CopyDataEventArgs> ImageCopied;
        /// <summary>
        /// Raised when a new source image is loaded.
        /// </summary>
        public event EventHandler<DataSourceEventArgs> ImageCreated;

        int panel1MaxWidth = 400;
        int panel3MaxWidth = 400;

        FileInfo currentFileInfo = null;
        String currentName = "";
        // Short name of the last transformation applied, used to name the copies (e.g. "photo [CBM64]")
        String lastTransformName = "";

        /// <summary>
        /// Name shown for the loaded image: the file name without extension, or the name given to a copy.
        /// </summary>
        public string DisplayName => string.IsNullOrWhiteSpace(currentName) ? "" : Path.GetFileNameWithoutExtension(currentName.Trim());

        /// <summary>
        /// Short name of a transformation type for titles: the "ColorReduction" prefix is removed
        /// (e.g. <c>ColorReductionCBM64</c> becomes <c>CBM64</c>).
        /// </summary>
        public static string ShortTransformName(ColorTransformType type)
        {
            var name = type.ToString();
            const string prefix = "ColorReduction";
            return name.StartsWith(prefix) && name.Length > prefix.Length ? name[prefix.Length..] : name;
        }

        /// <summary>
        /// Target resolution: the source image is resized to it when loaded (null = keep the original size).
        /// </summary>
        [DefaultValue(null)]
        public GraphicsResolution WantedRes { get; set; } = null;

        /// <summary>
        /// Quantization applied in the pre-processing.
        /// </summary>
        [DefaultValue(ColorQuantizationMode.RGB888)]
        public ColorQuantizationMode QuantizationMode { get; set; } = ColorQuantizationMode.RGB888;

        /// <summary>
        /// Dithering algorithm.
        /// </summary>
        [DefaultValue(ColorDithering.FloydSteinberg)]
        public ColorDithering DitheringType { get; set; } = ColorDithering.FloydSteinberg;

        /// <summary>
        /// Post-dithering effect.
        /// </summary>
        [DefaultValue(ColorDitheringFx.None)]
        public ColorDitheringFx DitheringFx { get; set; } = ColorDitheringFx.None;

        /// <summary>
        /// Color distance metric.
        /// </summary>
        [DefaultValue(ColorDistanceEvaluationMode.RGB)]
        public ColorDistanceEvaluationMode ColorDistanceEvaluationMode { get; set; } = ColorDistanceEvaluationMode.RGB;

        /// <summary>
        /// Blob detector.
        /// </summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Blob BlobAnalysis { get; set; } = new Blob();


        /// <summary>
        /// Processing pipeline of this control.
        /// </summary>
        public Components.ColorTransformManager ColorManager => colorManager;

        /// <summary>
        /// Creates the control and initializes combo boxes and event wiring.
        /// </summary>
        public ColorAnalyzer()
        {
            InitializeComponent();
            ApplyPreprocessingSettings();
            // The hue is a rotation: the control wraps around instead of stopping at 0 or 360
            nudHue.Minimum = -nudHue.Increment;
            nudHue.Maximum = 360;
            nudHue.ValueChanged += (s, e) => WrapHueControl();
            CreateComboBox(cbC64VideoMode, Enum.GetNames(typeof(ColorTransformCbm64.C64VideoMode)).ToList());
            // Custom needs the 16 colors in UserPalette: not offered here
            CreateComboBox(cbC64Palette, Enum.GetNames(typeof(C64ReferencePalette)).Where(n => n != nameof(C64ReferencePalette.Custom)).ToList());
            CreateComboBox(cbCpcVideoMode, Enum.GetNames(typeof(ColorTransformAmstradCPC.CPCVideoMode)).ToList());
            CreateComboBox(cbAmigaVideoMode, Enum.GetNames(typeof(ColorTransformCbmAmiga.EnumAmigaVideoMode)).ToList());
            CreateComboBox(cbZxPaletteMode, Enum.GetNames(typeof(ColorTransformZxSpectrum.ZxPaletteMode)).ToList());
            CreateComboBox(cbZxAutotuneMode, Enum.GetNames(typeof(ColorTransformZxSpectrum.ZxAutotuneMode)).ToList());
            CreateComboBox(cbCgaVideoMode, Enum.GetNames(typeof(ColorTransformCGA.CGAVideoMode)).ToList());
            CreateComboBox(cbCgaVideoOutput, Enum.GetNames(typeof(ColorTransformCGA.CGACompositeOutputMode)).ToList());
            CreateComboBox(cbAsciiPalette, AsciiPalettes.Keys.ToList());
            CreateComboBox(cbAsciiMetric, Enum.GetNames(typeof(TextErrorMetric)).ToList());
            CreateComboBox(cbBlobConnectionMode, Enum.GetNames(typeof(BlobConnectionModes)).ToList());
            CreateComboBox(cbTileOffset, Enum.GetNames(typeof(TileOffsetMode)).ToList());
            pbBkgColor.BackColor = System.Drawing.Color.FromArgb(255, ColorDefaults.DefaultBkgColorInt.ToR(), ColorDefaults.DefaultBkgColorInt.ToG(), ColorDefaults.DefaultBkgColorInt.ToB());
            CreateShapeTools();
            CreateTextTools();
            CreateConsoleTools();
            bitmapRenderSource.ColorAdded += (s, e) => { BuildBkgPalette(); };
            bitmapRenderSource.ColorRemoved += (s, e) => { BuildBkgPalette(); };
            colorManager.OnQuantize += (s, e) => { Invoke(() => RefreshData()); };
            colorManager.OnProcess += (s, e) => { Invoke(() => { lastTransformName = e.Transformation == null ? "" : ShortTransformName(e.Transformation.Type); RefreshData(); RebuildParams(e.Transformation); }); };
        }

        /// <summary>
        /// Applies the UI settings and runs the pre-processing again.
        /// </summary>
        public void Preprocess()
        {
            ApplyPreprocessingSettings();
            colorManager.PreProcess();
        }

        /// <summary>
        /// Keeps the hue control in [0, 360): stepping up from the last value goes back to 0, stepping down from 0 goes to the last value.
        /// </summary>
        void WrapHueControl()
        {
            if (nudHue.Value >= 360)
                nudHue.Value -= 360;
            else if (nudHue.Value < 0)
                nudHue.Value += 360;
        }

        #region Pipelines

        /// <summary>
        /// Builds a pipeline from the current settings: resize (when a resolution is set), background removal
        /// (when background colors are picked), quantization (when not RGB888) and the last transformation run.
        /// <para/>
        /// It has no load and save steps: the image comes from the tab, or from <c>--input</c> on the command line.
        /// </summary>
        /// <param name="name">Pipeline name</param>
        public PipelineDefinition CreatePipeline(string name)
        {
            ApplyPreprocessingSettings();
            var pipeline = colorManager.Pipeline;
            var steps = new List<PipelineStep>();
            if (WantedRes != null && (WantedRes.Width > 0 || WantedRes.Height > 0))
                steps.Add(new ResizeStep { Width = Math.Max(0, WantedRes.Width), Height = Math.Max(0, WantedRes.Height), Mode = ResizeMode.Average });
            if (pipeline.Background.BackgroundColors.Count > 0)
                steps.Add(new TransformStep { Options = pipeline.Background with { Dithering = DitherOptions.None }, Label = "background removal" });
            if (pipeline.Quantization != ColorQuantizationMode.RGB888)
                steps.Add(new TransformStep { Options = new QuantizationOptions { Mode = pipeline.Quantization }, Label = "quantization" });
            steps.Add(new TransformStep { Options = colorManager.LastProcessedOptions ?? pipeline.Transform });
            return new PipelineDefinition
            {
                Name = name,
                Description = $"Saved from ColourClashNet on {DateTime.Now:yyyy-MM-dd HH:mm}" + (string.IsNullOrEmpty(DisplayName) ? "" : $", image '{DisplayName}'"),
                Steps = steps,
            };
        }

        /// <summary>
        /// Runs <paramref name="pipeline"/> on the source image of the tab and shows the result as the processed image.
        /// <para/>
        /// A load step replaces the source image; when the tab is empty, the result becomes its source image.
        /// The progress is shown in the status bar.
        /// </summary>
        /// <param name="pipeline">Pipeline to run</param>
        /// <param name="baseDirectory">Folder of the pipeline file, for its relative paths</param>
        /// <returns>The result of the run.</returns>
        public async Task<PipelineResult> RunPipelineAsync(PipelineDefinition pipeline, string baseDirectory)
        {
            string sM = nameof(RunPipelineAsync);
            var runner = new PipelineRunner { BaseDirectory = baseDirectory };
            tsProcessingProgress.Maximum = Math.Max(1, pipeline.Steps.Count);
            tsProcessingProgress.Value = 0;
            runner.StepCompleted += (s, e) => BeginInvoke(() =>
            {
                tsProcessingProgress.Value = Math.Min(tsProcessingProgress.Maximum, e.Number);
                tsProcessingProgress.ToolTipText = $"{e.Number}/{e.Count} {e.Step} : {e.Result?.Message}";
            });

            var result = await runner.RunAsync(pipeline, colorManager.DataSourceX);
            if (result.IsSuccess && result.Image != null)
            {
                if (colorManager.DataSourceX == null)
                {
                    // Empty tab: the result becomes the source image
                    Create(result.Image, string.IsNullOrEmpty(pipeline.Name) ? "pipeline" : pipeline.Name);
                }
                else
                {
                    colorManager.InjectOutput(result.Image);
                    lastTransformName = string.IsNullOrEmpty(pipeline.Name) ? "pipeline" : pipeline.Name;
                    RefreshData();
                }
                LogMan.Message(sC, sM, $"pipeline '{pipeline.Name}' : {result.Message} in {result.ProcessingTimeMilliseconds:f0} ms");
            }
            tsProcessingProgress.Value = 0;
            return result;
        }

        #endregion

        #region Shapes (regions of interest)

        // True while a shape or a tool is copied from one image view to the other (prevents the echo)
        bool syncingShapes;

        /// <summary>
        /// Wires the shape toolbar and keeps the two image views in sync: the same drawing tool,
        /// and the same region of interest (drawn or edited on either view, shown on both).
        /// </summary>
        void CreateShapeTools()
        {
            // Icons drawn at run time; the button texts remain as tooltips
            tsbShapeFreehand.Image = ShapeIcons.Freehand();
            tsbShapeRectangle.Image = ShapeIcons.Rectangle();
            tsbShapeEllipse.Image = ShapeIcons.Ellipse();
            tsbShapePolygon.Image = ShapeIcons.Polygon();
            tsbShapeReset.Image = ShapeIcons.Reset();
            tsbShapeExtract.Image = ShapeIcons.Extract();

            var toolButtons = new Dictionary<ToolStripButton, Components.BitmapRender.EnumShapeTool>
            {
                [tsbShapeFreehand] = Components.BitmapRender.EnumShapeTool.Freehand,
                [tsbShapeRectangle] = Components.BitmapRender.EnumShapeTool.Rectangle,
                [tsbShapeEllipse] = Components.BitmapRender.EnumShapeTool.Ellipse,
                [tsbShapePolygon] = Components.BitmapRender.EnumShapeTool.Polygon,
            };
            // The tool buttons work as radio buttons: clicking the checked one turns the tool off
            foreach (var (button, tool) in toolButtons)
            {
                button.Click += (s, e) => SetShapeTool(button.Checked ? tool : Components.BitmapRender.EnumShapeTool.None);
            }
            tsbShapeReset.Click += (s, e) => bitmapRenderSource.ResetShape();
            // The status bar shows the ROI size in image pixels (the size of the extracted image)
            bitmapRenderSource.ShapeChanged += (s, e) =>
            {
                var size = bitmapRenderSource.ShapePixelSize;
                tsShapeSize.Text = size.IsEmpty ? "-" : $"{size.Width} x {size.Height}";
            };
            tsbShapeExtract.Click += (s, e) => ExtractShape(bitmapRenderSource);

            foreach (var render in new[] { bitmapRenderSource, bitmapRenderDest })
            {
                var other = render == bitmapRenderSource ? bitmapRenderDest : bitmapRenderSource;
                render.ShapeChanged += (s, e) => SyncShape(render, other);
                // A tool chosen from the context menu of either view updates the toolbar and the other view
                render.ShapeToolChanged += (s, e) => SetShapeTool(render.ShapeTool);
                render.ShapeExtractRequested += (s, e) => ExtractShape(render);
            }
            CreateGridTools();

            void SetShapeTool(Components.BitmapRender.EnumShapeTool tool)
            {
                if (syncingShapes)
                    return;
                syncingShapes = true;
                bitmapRenderSource.ShapeTool = tool;
                bitmapRenderDest.ShapeTool = tool;
                foreach (var (button, buttonTool) in toolButtons)
                    button.Checked = buttonTool == tool;
                syncingShapes = false;
            }
        }

        /// <summary>
        /// Adds the grid buttons to the shape toolbar: show grid, and snap to grid with the snap size in its drop down.
        /// <para/>
        /// The grid settings are the same on the two image views, whether changed from the toolbar or a context menu.
        /// </summary>
        void CreateGridTools()
        {
            var showGrid = new ToolStripButton("Show Grid")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                Image = ShapeIcons.Grid(),
                CheckOnClick = true,
                ToolTipText = "Show the 8 / 16 / 64 / 128 pixel grid (dotted, dash dot dot, dash dot, solid)",
            };
            var snapGrid = new ToolStripSplitButton("Snap to Grid")
            {
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                Image = ShapeIcons.Snap(),
            };
            var sizeItems = new Dictionary<int, ToolStripMenuItem>();
            foreach (var size in Components.BitmapRender.GridSnapSizes)
            {
                var item = new ToolStripMenuItem($"{size} x {size}");
                item.Click += (s, e) => ApplyGrid(r => r.GridSnapSize = size);
                sizeItems[size] = item;
                snapGrid.DropDownItems.Add(item);
            }
            showGrid.Click += (s, e) => ApplyGrid(r => r.GridVisible = showGrid.Checked);
            snapGrid.ButtonClick += (s, e) => ApplyGrid(r => r.GridSnap = !r.GridSnap);

            int index = tsShapes.Items.IndexOf(tssShapes);
            tsShapes.Items.Insert(index, new ToolStripSeparator());
            tsShapes.Items.Insert(index + 1, showGrid);
            tsShapes.Items.Insert(index + 2, snapGrid);

            foreach (var render in new[] { bitmapRenderSource, bitmapRenderDest })
            {
                var other = render == bitmapRenderSource ? bitmapRenderDest : bitmapRenderSource;
                render.GridChanged += (s, e) =>
                {
                    other.GridVisible = render.GridVisible;
                    other.GridSnap = render.GridSnap;
                    other.GridSnapSize = render.GridSnapSize;
                    UpdateButtons();
                };
            }
            UpdateButtons();

            void ApplyGrid(Action<Components.BitmapRender> change)
            {
                // The change is copied to the other view by GridChanged
                change(bitmapRenderSource);
                UpdateButtons();
            }

            void UpdateButtons()
            {
                var render = bitmapRenderSource;
                showGrid.Checked = render.GridVisible;
                // A split button has no checked state: the pressed look shows the snap is on
                snapGrid.BackColor = render.GridSnap ? SystemColors.GradientActiveCaption : SystemColors.Control;
                snapGrid.ToolTipText = render.GridSnap
                    ? $"Snap to grid: on, {render.GridSnapSize} x {render.GridSnapSize} (click to turn off, arrow for the size)"
                    : $"Snap to grid: off, {render.GridSnapSize} x {render.GridSnapSize} (click to turn on, arrow for the size)";
                foreach (var (size, item) in sizeItems)
                    item.Checked = size == render.GridSnapSize;
            }
        }

        /// <summary>
        /// Copies the shape of <paramref name="from"/> to <paramref name="to"/>.
        /// </summary>
        void SyncShape(Components.BitmapRender from, Components.BitmapRender to)
        {
            if (syncingShapes)
                return;
            syncingShapes = true;
            to.Shape = from.Shape;
            syncingShapes = false;
        }

        /// <summary>
        /// Opens the region of interest of <paramref name="render"/> in a new tab.
        /// <para/>
        /// The pixels outside the shape take the background replacement color, so the background removal
        /// can drop them when the new image is processed.
        /// </summary>
        void ExtractShape(Components.BitmapRender render)
        {
            string sM = nameof(ExtractShape);
            try
            {
                var extracted = render.ExtractShape(GetBkgColorReplacement());
                if (extracted == null)
                {
                    LogMan.Warning(sC, sM, "no region of interest to extract (draw one with the left mouse button)");
                    return;
                }
                var bitmap = ImageToolsGDI.ImageDataToGdiImage(extracted);
                LogMan.Debug(sC, sM, $"extracted {render.Shape?.ShapeType} ROI of {extracted.Width}x{extracted.Height}");
                ImageCopied?.Invoke(this, new CopyDataEventArgs()
                {
                    Name = $"{DisplayName} [ROI]",
                    SourceBitmap = render.Image,
                    DestBitmap = bitmap,
                    DestBitmapRoi = new Rectangle(0, 0, extracted.Width, extracted.Height),
                });
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, "shape extraction failed", ex);
            }
        }

        #endregion

        /// <summary>
        /// Fills a combo box and selects the first item.
        /// </summary>
        void CreateComboBox(ComboBox comboBox, List<string> items)
        {
            comboBox.Items.Clear();
            items.ForEach(x => comboBox.Items.Add(x));
            comboBox.SelectedIndex = 0;
        }


        /// <summary>
        /// Updates the UI with the parameters found by a transformation (e.g. ZX autotune seeds).
        /// </summary>
        private void RebuildParams(object sender)
        {
            if (sender is ColorTransformZxSpectrum zxTransform)
            {
                // Show the seeds of the result: the best ones when the autotune is enabled
                nudZxColorLO.Value = zxTransform.BestSeedLow;
                nudZxColorHI.Value = zxTransform.BestSeedHigh;
            }
        }




        /// <summary>
        /// Rebuilds the background color swatches from the colors picked on the source image and reprocesses.
        /// </summary>
        void BuildBkgPalette()
        {
            var bkgPalette = GetBkgPalette();
            palViewerBkg.SetPalette(bkgPalette);
            ApplyPreprocessingSettings();
            colorManager.PreProcess();
        }

        void ResetBkgPalette()
        {
            palViewerBkg.ResetPalette();
            bitmapRenderSource.SelectedColors.Clear();
        }

        /// <summary>
        /// Shows copies of the source and processed images.
        /// </summary>
        void ShowImage()
        {
            bitmapRenderSource.Image = colorManager.ImageSource?.Clone() as Image;
            bitmapRenderDest.Image = colorManager.ImageProcessed?.Clone() as Image;
            Invalidate();
        }

        /// <summary>
        /// Refreshes property grids and images.
        /// </summary>
        void RefreshData()
        {
            pgColorProcessor.SelectedObject = colorManager;
            // Show only the options of the selected transformation
            pgColorProcessorConfig.SelectedObject = colorManager?.Pipeline.Transform;
            palViewerOutput.SetPalette(colorManager?.DataProcessed?.ColorPalette);
            ShowImage();
        }

        Bitmap loadedBmp;

        /// <summary>
        /// True when an image has been loaded into the control.
        /// </summary>
        public bool HasImage => loadedBmp != null;

        /// <summary>
        /// Resizes a bitmap to <see cref="WantedRes"/>.
        /// </summary>
        /// <returns>The resized bitmap, or <paramref name="srcBmp"/> when no resolution is set.</returns>
        public Bitmap ResizeBitmap(Bitmap srcBmp)
        {
            if (srcBmp == null)
            {
                return null;
            }
            if (WantedRes == null || WantedRes.Width == 0 || WantedRes.Height ==0)
            {
                return srcBmp;
            }
            else
            {
                var resizedBmp = new Bitmap(WantedRes.Width, WantedRes.Height);
                using (var graphics = Graphics.FromImage(resizedBmp))
                {
                    graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                    graphics.DrawImage(srcBmp, new Rectangle(0, 0, resizedBmp.Width, resizedBmp.Height), new Rectangle(0, 0, srcBmp.Width, srcBmp.Height), GraphicsUnit.Pixel);
                }
                return resizedBmp;
            }
        }

        /// <summary>
        /// Reloads the current bitmap into the pipeline.
        /// </summary>
        public void Create()
        {
            bitmapRenderDest.ResetMouseSelectedColors();
            bitmapRenderDest.OriginZero();
            bitmapRenderSource.ResetMouseSelectedColors();
            bitmapRenderSource.OriginZero();
            // A new image: the region of interest of the previous one is meaningless (the other view follows)
            bitmapRenderSource.ResetShape();
            //
            ApplyPreprocessingSettings();
            colorManager.Create(ResizeBitmap(loadedBmp));
            lastTransformName = "";
            ImageCreated?.Invoke(this, new DataSourceEventArgs()
            {
                Name = DisplayName,
                SourceBitmap = loadedBmp,
            });
        }

        /// <summary>
        /// Loads an image into the control.
        /// </summary>
        public void Create(ImageData image, string name)
        {
            loadedBmp = ImageToolsGDI.ImageDataToGdiImage(image) as Bitmap;
            currentName = name;
            Create();
        }

        /// <summary>
        /// Loads an image into the control.
        /// </summary>
        public void Create(Image image, string name)
        {
            loadedBmp = image as Bitmap;
            currentName = name;
            Create();
        }

        /// <summary>
        /// Loads an image file into the control.
        /// </summary>
        public void Create(FileInfo fileInfo)
        {
            var image = ImageTools.LoadImage(fileInfo.FullName);
            Create(image, fileInfo.Name);
        }



        /// <summary>
        /// Returns the background colors picked on the source image.
        /// </summary>
        Palette GetBkgPalette()
        {
            var colors = new List<int>();
            foreach (var item in bitmapRenderSource.SelectedColors)
                colors.Add(ColorIntExtGdi.FromDrawingColor(item));
            return new Palette().Create(colors);
        }

        /// <summary>
        /// Returns the color that replaces the background colors.
        /// </summary>
        int GetBkgColorReplacement()
        {
            return ColorIntExtGdi.FromDrawingColor(pbBkgColor.BackColor);
        }



        /// <summary>
        /// Copies the pre-processing settings of the UI (background colors, quantization) into the pipeline.
        /// </summary>
        private void ApplyPreprocessingSettings()
        {
            colorManager.Pipeline = colorManager.Pipeline with
            {
                Background = new BackgroundRemovalOptions
                {
                    BackgroundColors = GetBkgPalette().ToList(),
                    ReplacementColor = GetBkgColorReplacement(),
                },
                Quantization = QuantizationMode,
            };
        }

        /// <summary>
        /// Builds the options of the transformation <paramref name="type"/> from the UI controls.
        /// <para/>
        /// Common settings (metric and dithering) come from the hosting form; each transformation
        /// reads only the controls of its own section.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Transformation not available in the UI.</exception>
        private TransformOptions BuildTransformOptions(ColorTransformType type)
        {
            var dithering = new DitherOptions
            {
                DitheringType = DitheringType,
                DitheringStrength = (double)nudDitheringStrenght.Value,
                DitheringFx = DitheringFx,
            };
            int colorsWanted = (int)nudColorsWanted.Value;
            int trainingLoops = (int)nudClusterLoop.Value;
            var clustering = new ClusteringOptions
            {
                MaxColors = colorsWanted,
                TrainingLoops = trainingLoops,
                Selection = ColorSelectionMode.UseColorPalette,
            };

            TransformOptions options = type switch
            {
                ColorTransformType.ColorReductionClustering => clustering,
                ColorTransformType.ColorReductionMedianCut => new MedianCutOptions { MaxColors = colorsWanted },
                ColorTransformType.ColorReductionScanline => new ScanlineOptions
                {
                    ChunkHeight = (int)numLinesPerBlock.Value,
                    PaletteMode = chkScanlineSharedPal.Checked
                        ? ColorTransformScanLine.ScanlinePaletteMode.SharedChunksPalette
                        : ColorTransformScanLine.ScanlinePaletteMode.IndependentChunkPalette,
                    ChunkReduction = clustering with { MaxColors = (int)nudScanlineLineColors.Value },
                    SharedReduction = clustering,
                },
                ColorTransformType.ColorReductionVGA => new VgaOptions
                {
                    Reduction = clustering with { MaxColors = Math.Min(256, colorsWanted), Selection = ColorSelectionMode.EvaluateColorMean },
                },
                ColorTransformType.ColorReductionHercules => new HerculesOptions(),
                ColorTransformType.ColorReductionEGA => new EgaOptions(),
                ColorTransformType.ColorReductionCGA => new CgaOptions
                {
                    VideoMode = ParseCombo<ColorTransformCGA.CGAVideoMode>(cbCgaVideoMode),
                    OutputMode = ParseCombo<ColorTransformCGA.CGACompositeOutputMode>(cbCgaVideoOutput),
                },
                ColorTransformType.ColorReductionSaturation => new HsvOptions
                {
                    HueShift = (double)nudHue.Value,
                    SaturationFactor = (double)nudSat.Value,
                    BrightnessFactor = (double)nudBright.Value,
                },
                ColorTransformType.ColorReductionCBM64 => new C64Options
                {
                    VideoMode = ParseCombo<ColorTransformCbm64.C64VideoMode>(cbC64VideoMode),
                    ReferencePalette = ParseCombo<C64ReferencePalette>(cbC64Palette),
                    ShowTileBorders = chkShowTileBorders.Checked,
                    TileReduction = new C64Options().TileReduction with { TrainingLoops = trainingLoops },
                },
                ColorTransformType.ColorReductionCPC => new CpcOptions
                {
                    VideoMode = ParseCombo<ColorTransformAmstradCPC.CPCVideoMode>(cbCpcVideoMode),
                },
                ColorTransformType.ColorReductionZxSpectrum => new ZxOptions
                {
                    PaletteMode = ParseCombo<ColorTransformZxSpectrum.ZxPaletteMode>(cbZxPaletteMode),
                    SeedLow = (int)nudZxColorLO.Value,
                    SeedHigh = (int)nudZxColorHI.Value,
                    Autotune = ParseCombo<ColorTransformZxSpectrum.ZxAutotuneMode>(cbZxAutotuneMode),
                    DitherLowColorImage = chkZxDitherImageLo.Checked,
                    DitherHighColorImage = chkZxDitherHI.Checked,
                    IncludeBlackInHighColor = chkZxBlackHI.Checked,
                    IncludeWhiteInHighColor = chkZxWhiteHI.Checked,
                },
                ColorTransformType.ColorReductionAsciiArt => textOptions,
                ColorTransformType.ColorReductionHam => new AmigaOptions
                {
                    VideoMode = ParseCombo<ColorTransformCbmAmiga.EnumAmigaVideoMode>(cbAmigaVideoMode),
                    BasePaletteReduction = clustering,
                },
                _ => throw new ArgumentOutOfRangeException(nameof(type), $"{type} is not available in the UI"),
            };
            return options with { DistanceMode = ColorDistanceEvaluationMode, Dithering = dithering };
        }

        /// <summary>
        /// Parses the selected item of a combo box filled with the names of <typeparamref name="T"/>.
        /// </summary>
        static T ParseCombo<T>(ComboBox comboBox) where T : struct, Enum
            => Enum.Parse<T>(comboBox.SelectedItem?.ToString() ?? default(T).ToString());

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            colorManager.Reset();
        }


        private void colorManager_OnReset(object sender, EventArgs e)
        {
            RefreshData();
        }


        /// <summary>
        /// Applies the UI settings and runs the transformation <paramref name="type"/> asynchronously,
        /// with <paramref name="options"/> when given, otherwise with the options built from the UI controls.
        /// </summary>
        private async void ReduceColorsAsync(ColorTransformType type, TransformOptions? options = null)
        {
            string sM = nameof(ReduceColorsAsync);
            // async void: an unhandled exception here would terminate the application
            try
            {
                ApplyPreprocessingSettings();
                await colorManager.ProcessColorsAsync(options ?? BuildTransformOptions(type));
            }
            catch (Exception ex)
            {
                LogMan.Exception(sC, sM, $"{type} processing failed", ex);
            }
        }

        private async void btnReduceColors_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionMedianCut);

        private async void btnReduceColorsScanline_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionScanline);

        private async void btnReduceColorCluster_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionClustering);


        private async void btnReduceColorsZx_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionZxSpectrum);

        private async void btnReduceColorsHercules_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionHercules);

        private async void btnReduceColorsCGA_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionCGA);
        private async void btnReduceColorsEga_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionEGA);

        private async void btnReduceColorsVGA_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionVGA);


        private async void btnReduceColorsC64v1_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionCBM64);


        private async void btnReduceColorCPC_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionCPC);

        private async void btnChromaAdapt_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionSaturation);


        private async void btnReduceHam_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionHam);


        bool ditherStrengthUpdating = false;
        private void tbDitherStrenght_Scroll(object sender, EventArgs e)
        {
            if (ditherStrengthUpdating)
                return;
            ditherStrengthUpdating = true;
            nudDitheringStrenght.Value = (decimal)tbDitherStrenght.Value / 100.0M;
            ditherStrengthUpdating = false;
        }

        private void nudDitheringStrenght_ValueChanged(object sender, EventArgs e)
        {
            if (ditherStrengthUpdating)
                return;
            ditherStrengthUpdating = true;
            tbDitherStrenght.Value = (int)Math.Max(0, Math.Min(100, nudDitheringStrenght.Value * 100));
            ditherStrengthUpdating = false;
        }



        void FixPanelSize()
        {
            if (splitMainA_BC.Panel1.Width > panel1MaxWidth)
            {
                splitMainA_BC.SplitterDistance = panel1MaxWidth;
            }
            if (splitMainB_C.Panel2.Width > panel3MaxWidth)
            {
                splitMainB_C.SplitterDistance = splitMainB_C.Width - panel3MaxWidth;
            }
        }

        private void scMain_SplitterMoved(object sender, SplitterEventArgs e)
        {
            FixPanelSize();
        }

        private void scMain_SizeChanged(object sender, EventArgs e)
        {
            FixPanelSize();
        }

        private void splitMainB_C_SplitterMoved(object sender, SplitterEventArgs e)
        {
            FixPanelSize();
        }

        private void splitMainB_C_SplitterMoving(object sender, SplitterCancelEventArgs e)
        {
            FixPanelSize();
        }

        private void bitmapRenderSource_MouseMove(object sender, MouseEventArgs e)
        {
            var controlPoint = bitmapRenderSource.MouseControlCoordinates;
            tsMouseCoord.Text = $"X:{controlPoint.X} Y:{controlPoint.Y}";
            var imagePoint = bitmapRenderSource.MouseImageCoordinatesClip;
            tsImageCoord.Text = $"X:{imagePoint.X:f2} Y:{imagePoint.Y:f2}";
            tsColorData.BackColor = bitmapRenderSource.MouseImageColor;
        }

        private void zxBtnReset_Click(object sender, EventArgs e)
        {
            if (nudZxColorLO.Value <= 128)
                nudZxColorLO.Value = 0;
            else
                nudZxColorLO.Value = 128;
            nudZxColorHI.Value = 255;
        }

        private void newContainerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var source = this.colorManager.ImageSource;
            var processed = this.colorManager.ImageProcessed;
            if (source == null || processed == null)
            {
                return;
            }
            // The copy is named after the source image and the transformation that produced it
            var copyName = string.IsNullOrEmpty(lastTransformName) ? DisplayName : $"{DisplayName} [{lastTransformName}]";
            ImageCopied?.Invoke(this, new CopyDataEventArgs()
            {
                Name = copyName,
                SourceBitmap = source,
                DestBitmap = processed,
                DestBitmapRoi = new Rectangle(0, 0, processed.Width, processed.Height)
            });
        }

        /// <summary>
        /// Arranges the source and processed views horizontally or vertically.
        /// </summary>
        void SetRenderPanelLayout(bool horizontalLayout)
        {
            splitRenderLayout.Orientation = horizontalLayout ? Orientation.Horizontal : Orientation.Vertical;
            horizontalToolStripMenuItem.Checked = horizontalLayout;
            verticalToolStripMenuItem.Checked = !horizontalLayout;
        }

        private void horizontalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetRenderPanelLayout(true);
        }


        private void verticalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetRenderPanelLayout(false);
        }

        private async void btnProcessBlob_Click(object sender, EventArgs e)
            => await RunBlobAnalysisAsync(false);

        private async void btnBlobRepack_Click(object sender, EventArgs e)
            => await RunBlobAnalysisAsync(chkBlobPacked.Checked);

        // Output of the last blob analysis and the last frame parts decomposition, for Save Blobs
        ImageData? blobOutput;
        FramePartsResult? framePartsResult;
        BackgroundTilesResult? backgroundTilesResult;

        /// <summary>
        /// Cuts the backgrounds of the source image (its blobs, found with the settings above) into tiles stored once
        /// and shows the tile sheet.
        /// </summary>
        private async void btnBackgroundTiles_Click(object sender, EventArgs e)
        {
            string sM = nameof(btnBackgroundTiles_Click);
            var source = colorManager.DataSourceX;
            if (source == null)
            {
                LogMan.Error(sC, sM, "no source image");
                return;
            }
            var background = ColorManager.Pipeline.Background;
            var options = new BackgroundTilesOptions
            {
                TileWidth = (int)numTileW.Value,
                TileHeight = (int)numTileH.Value,
                AllowFlipX = chkTileFlipX.Checked,
                AllowFlipY = chkTileFlipY.Checked,
                AllowRotate = chkTileRotate.Checked,
                MaxTileError = (int)numTileMaxError.Value,
                OffsetMode = ParseCombo<TileOffsetMode>(cbTileOffset),
                Threshold = new ThresholdOptions
                {
                    BackgroundColors = background.BackgroundColors,
                    Tolerance = (double)numBlobThreshold.Value,
                    InvertResults = chkBlobInvertSelection.Checked,
                },
                ConnectionMode = ParseCombo<BlobConnectionModes>(cbBlobConnectionMode),
                MinBlobArea = Math.Max(1, (int)numBlobMinA.Value),
                BackgroundColor = background.ReplacementColor,
            };
            var result = await Task.Run(() => BackgroundTilesDecomposer.Process(source, options));
            if (result == null)
            {
                LogMan.Error(sC, sM, "background tiles decomposition failed");
                return;
            }
            backgroundTilesResult = result;
            var map = result.Map;
            LogMan.Message(sC, sM, $"{map.Blobs.Count} backgrounds, {map.UsedCells} cells from {map.Tiles.Count - 1} tiles ({100 * result.StoredRatio:F1}%), error {result.Error}, {result.ProcessingTime:F0} ms");
            colorManager.InjectOutput(result.TileSheet);
            RefreshData();
        }

        /// <summary>
        /// Runs the blob analysis again (blobs stacked vertically), splits the frames into shared parts and shows the
        /// part sheet, stacked or packed as <c>Packed</c> says.
        /// </summary>
        private async void btnFrameParts_Click(object sender, EventArgs e)
        {
            string sM = nameof(btnFrameParts_Click);
            await RunBlobAnalysisAsync(false);
            var stack = blobOutput;
            if (stack == null)
            {
                LogMan.Error(sC, sM, "no blobs to split: check the background colors and the size filters");
                return;
            }
            var background = ColorManager.Pipeline.Background;
            var options = new FramePartsOptions
            {
                Threshold = new ThresholdOptions { BackgroundColors = new[] { background.ReplacementColor } },
                ConnectionMode = ParseCombo<BlobConnectionModes>(cbBlobConnectionMode),
                Layout = chkBlobPacked.Checked ? BlobLayout.Packed : BlobLayout.Vertical,
                MinBandHeight = (int)numPartsMinH.Value,
                MinBandWidth = (int)numPartsMinW.Value,
                BackgroundColor = background.ReplacementColor,
            };
            var roiMap = blobManager.RoiMap;
            var result = await Task.Run(() => FramePartsDecomposer.Process(stack, options, roiMap));
            if (result == null)
            {
                LogMan.Error(sC, sM, "frame parts decomposition failed");
                return;
            }
            framePartsResult = result;
            var map = result.Map;
            LogMan.Message(sC, sM, $"{map.Frames.Count} frames from {map.Parts.Count} parts ({map.Parts.Count(p => !p.Residual)} shared) : {map.FramePixels} pixels stored as {map.PartPixels} ({100 * result.StoredRatio:F1}%), error {result.Error}, {result.ProcessingTime:F0} ms");
            colorManager.InjectOutput(result.PartSheet);
            RefreshData();
        }

        /// <summary>
        /// Runs the blob analysis with the settings of the R.Eng. tab and shows the blobs stacked vertically or packed
        /// on the smallest sheet.
        /// </summary>
        async Task RunBlobAnalysisAsync(bool packed)
        {
            // Background colors picked on the source image are the threshold reference;
            // the rebuilt images use the same replacement color as the background removal
            var background = ColorManager.Pipeline.Background;
            blobManager.BlobOptions = new BlobOptions
            {
                Threshold = new ThresholdOptions
                {
                    BackgroundColors = background.BackgroundColors,
                    Tolerance = (double)numBlobThreshold.Value,
                    InvertResults = chkBlobInvertSelection.Checked,
                },
                ConnectionMode = ParseCombo<BlobConnectionModes>(cbBlobConnectionMode),
                MinWidth = (int)numBlobMinW.Value,
                MinHeight = (int)numBlobMinH.Value,
                MinArea = (int)numBlobMinA.Value,
                MaxWidth = (int)numBlobMaxW.Value,
                MaxHeight = (int)numBlobMaxH.Value,
                MaxArea = (int)numBlobMaxA.Value,
                BackgroundColor = background.ReplacementColor,
            };
            var dataOut = await blobManager.ProcessBlobAsync(colorManager.DataSourceX, packed);
            blobOutput = dataOut;
            framePartsResult = null;
            backgroundTilesResult = null;
            colorManager.InjectOutput(dataOut);
            RefreshData();
        }

        private void btnBlobSaveFrames_Click(object sender, EventArgs e)
        {
            if (saveFileDialogBlobs.ShowDialog() == DialogResult.OK)
            {
                var path = Path.GetDirectoryName(saveFileDialogBlobs.FileName);
                var prefix = Path.GetFileNameWithoutExtension(saveFileDialogBlobs.FileName);
                BlobTools.ExportImages(blobManager.BlobAnalysis, path, prefix);
                // ROI map of the blobs in the source image, next to the images
                if (blobManager.BlobAnalysis?.Valid == true)
                    blobManager.BlobAnalysis.ToRoiMap().Save(Path.Combine(path, $"{prefix}Blobs.json"));
                // ROI map of the stacked or packed output image
                blobManager.RoiMap?.Save(Path.Combine(path, $"{prefix}Rois.json"));
                // Part sheet and descriptor of the last frame parts decomposition
                if (framePartsResult != null)
                {
                    ImageTools.SaveImage(framePartsResult.PartSheet, Path.Combine(path, $"{prefix}Parts"), ImageSaveFormat.Png);
                    (framePartsResult.Map with { Image = $"{prefix}Parts.png" }).Save(Path.Combine(path, $"{prefix}Parts.json"));
                }
                // Tile sheet and descriptor of the last background tiles decomposition
                if (backgroundTilesResult != null)
                {
                    ImageTools.SaveImage(backgroundTilesResult.TileSheet, Path.Combine(path, $"{prefix}Tiles"), ImageSaveFormat.Png);
                    (backgroundTilesResult.Map with { Image = $"{prefix}Tiles.png" }).Save(Path.Combine(path, $"{prefix}Tiles.json"));
                }
            }
        }

        private void btnChangeBkg_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = pbBkgColor.BackColor;
            if (colorDialog1.ShowDialog() == DialogResult.OK)
            {
                pbBkgColor.BackColor = colorDialog1.Color;
                Preprocess();
            }
        }

        private void btnResetBackground_Click(object sender, EventArgs e)
        {
            ResetBkgPalette();
            Preprocess();
        }

        #region Consoles (TilePalettes)

        // Options of the console conversion, edited in the PropertyGrid of the tab
        readonly TilePalettesOptions consoleOptions = new();

        /// <summary>
        /// Creates the "Consoles" tab: the TilePalettes options (console preset or custom tiles and palettes) and a Process button.
        /// The tiles, map and palettes are exported from the Export menu (Console formats).
        /// </summary>
        void CreateConsoleTools()
        {
            var grid = new PropertyGrid
            {
                Dock = DockStyle.Fill,
                ToolbarVisible = false,
                HelpVisible = true,
                PropertySort = PropertySort.Categorized,
                SelectedObject = consoleOptions,
            };
            var process = new Button { Text = "Process", Dock = DockStyle.Fill };
            // Every run works on a copy: the grid edits the record in place through its init setters
            process.Click += (s, e) => ReduceColorsAsync(ColorTransformType.ColorReductionTilePalettes,
                consoleOptions with { DistanceMode = ColorDistanceEvaluationMode });
            var help = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Text = "Resize the image to the console screen first (e.g. 320x224 Mega Drive, 256x240 NES, 160x144 Game Boy). Export > Console for tiles, map and palettes.",
            };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            layout.Controls.Add(grid, 0, 0);
            layout.Controls.Add(process, 0, 1);
            layout.Controls.Add(help, 0, 2);
            var page = new TabPage("Consoles") { Padding = new Padding(3), UseVisualStyleBackColor = true };
            page.Controls.Add(layout);
            int index = tabControlMain.TabPages.IndexOf(tpRevEng);
            tabControlMain.TabPages.Insert(index < 0 ? tabControlMain.TabPages.Count : index, page);
        }

        #endregion

        #region Text art (ASCII group of the IBM tab, Text tab, text export)
        // Kept in this file: a second partial file of a UserControl is opened by the Visual Studio designer,
        // which then adds a .resx with the same resource name and breaks the build

        /// <summary>
        /// Palettes of the ASCII group: monochrome (white on black) or the 16 CGA colors, two per character.
        /// </summary>
        static readonly Dictionary<string, AsciiArtOptions> AsciiPalettes = new()
        {
            ["Mono"] = new AsciiArtOptions { Palette = TextPalette.Mono, ColorMode = TextColorMode.FixedColors },
            ["CGA 16 colors"] = new AsciiArtOptions { Palette = TextPalette.Cga16, ColorMode = TextColorMode.Free },
        };

        /// <summary>
        /// Options of the ASCII group of the IBM tab: code page 437, the chosen palette, algorithm and error diffusion.
        /// </summary>
        AsciiArtOptions BuildAsciiOptions()
        {
            var palette = cbAsciiPalette.SelectedItem?.ToString() ?? "";
            var options = AsciiPalettes.TryGetValue(palette, out var preset) ? preset : AsciiPalettes["Mono"];
            return options with
            {
                CharacterSet = BuiltInCharacterSet.Cp437,
                ErrorMetric = ParseCombo<TextErrorMetric>(cbAsciiMetric),
                ErrorDiffusion = (double)nudAsciiDiffusion.Value,
                DistanceMode = ColorDistanceEvaluationMode,
            };
        }

        private void btnReduceColorsAscii_Click(object sender, EventArgs e)
            => ReduceColorsAsync(ColorTransformType.ColorReductionAsciiArt, BuildAsciiOptions());

        // Options of the text conversion, edited in the PropertyGrid of the tab
        readonly AsciiArtOptions textOptions = new();

        /// <summary>
        /// Creates the "Text" tab: the AsciiArt options, a button that runs the conversion and one that saves the text screen
        /// (also the screen of the C64 text modes).
        /// </summary>
        void CreateTextTools()
        {
            var grid = new PropertyGrid
            {
                Dock = DockStyle.Fill,
                ToolbarVisible = false,
                HelpVisible = true,
                PropertySort = PropertySort.Categorized,
                SelectedObject = textOptions,
            };
            // The grid edits the record in place through its init setters; every run works on a copy (BuildTransformOptions)
            var convert = new Button { Text = "Convert to text", Dock = DockStyle.Fill, Height = 30 };
            convert.Click += (s, e) => ReduceColorsAsync(ColorTransformType.ColorReductionAsciiArt);
            var save = new Button { Text = "Save text...", Dock = DockStyle.Fill, Height = 30 };
            save.Click += (s, e) => SaveTextScreen();
            var help = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                Height = 48,
                Text = "Resize the image to columns x rows cells first (e.g. 320x200 for 40x25). Save: .txt text, .ans ANSI, .bin C64 screen.",
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            layout.Controls.Add(grid, 0, 0);
            layout.SetColumnSpan(grid, 2);
            layout.Controls.Add(convert, 0, 1);
            layout.Controls.Add(save, 1, 1);
            layout.Controls.Add(help, 0, 2);
            layout.SetColumnSpan(help, 2);

            var page = new TabPage("Text") { Padding = new Padding(3), UseVisualStyleBackColor = true };
            page.Controls.Add(layout);
            int index = tabControlMain.TabPages.IndexOf(tpRevEng);
            tabControlMain.TabPages.Insert(index < 0 ? tabControlMain.TabPages.Count : index, page);
        }

        /// <summary>
        /// Saves the text screen of the last processing (AsciiArt or C64 text mode) as text, ANSI or C64 screen data.
        /// </summary>
        void SaveTextScreen()
        {
            string sM = nameof(SaveTextScreen);
            var screen = colorManager.LastTextScreen;
            if (screen == null)
            {
                MessageBox.Show(this, "There is no text screen: run the text conversion, or a C64 text mode, first.", "Save text",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using var dialog = new SaveFileDialog
            {
                Title = "Save text screen",
                Filter = "Text (*.txt)|*.txt|ANSI art (*.ans)|*.ans|C64 screen and color RAM (*.bin)|*.bin",
                FileName = Path.GetFileNameWithoutExtension(DisplayName) + ".txt",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            var format = dialog.FilterIndex switch
            {
                2 => TextExportFormat.Ansi,
                3 => TextExportFormat.C64Screen,
                _ => TextExportFormat.Text,
            };
            try
            {
                screen.Save(dialog.FileName, format);
                LogMan.Message(sC, sM, $"text screen {screen.Columns}x{screen.Rows} saved to {dialog.FileName}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogMan.Error(sC, sM, $"cannot save {dialog.FileName}", ex);
                MessageBox.Show(this, $"Cannot save {dialog.FileName}: {ex.Message}", "Save text", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    }
}
