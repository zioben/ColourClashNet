using ColourClashNet.Color;
using ColourClashNet.Components;
using ColourClashNet.Controls;
using ColourClashNet.Drawing;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using ColourClashNet.Log;
using ColourClashNet.Pipeline;
using System.Text.Json;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;


namespace ColourClashNet
{
    /// <summary>
    /// Main window: hosts one <see cref="ColorAnalyzer"/> per tab and the global menus (file, settings, resolution, export).
    /// </summary>
    public partial class FormCClash : Form
    {


        // Resolutions offered in the "Resolution" menu (common retro video modes)
        List<GraphicsResolution> gfxRes = new List<GraphicsResolution>()
        {
            new GraphicsResolution { Width=160, Height = 144 },
            new GraphicsResolution { Width=176, Height = 184 },
            new GraphicsResolution { Width=240, Height = 160 },
            new GraphicsResolution { Width=256, Height = 160 },
            new GraphicsResolution { Width=256, Height = 192 },
            new GraphicsResolution { Width=256, Height = 200 },
            new GraphicsResolution { Width=256, Height = 224 },
            new GraphicsResolution { Width=256, Height = 240 },
            new GraphicsResolution { Width=320, Height = 200 },
            new GraphicsResolution { Width=320, Height = 240 },
            new GraphicsResolution { Width=320, Height = 256 },
            new GraphicsResolution { Width=320, Height = 200 },
            new GraphicsResolution { Width=320, Height = 224 },
            new GraphicsResolution { Width=320, Height = 240 },
            new GraphicsResolution { Width=320, Height = 256 },
            new GraphicsResolution { Width=336, Height = 224 },
            new GraphicsResolution { Width=512, Height = 242 },
            new GraphicsResolution { Width=512, Height = 448 },
            new GraphicsResolution { Width=640, Height = 200 },
            new GraphicsResolution { Width=640, Height = 224 },
            new GraphicsResolution { Width=640, Height = 240 },
            new GraphicsResolution { Width=640, Height = 256 },
            new GraphicsResolution { Width=640, Height = 400 },
            new GraphicsResolution { Width=640, Height = 448 },
            new GraphicsResolution { Width=640, Height = 480 },
            new GraphicsResolution { Width=640, Height = 512 },
            new GraphicsResolution { Width=800, Height = 600 },
            new GraphicsResolution { Width=1024, Height = 768 },
        };

        /// <summary>
        /// Checkable setting menu items (quantization, distance, dithering).
        /// </summary>
        List<ToolStripMenuItem> tsItemsSetup = new List<ToolStripMenuItem>();
        /// <summary>
        /// Checkable resolution menu items.
        /// </summary>
        List<ToolStripMenuItem> tsItemsResolution = new List<ToolStripMenuItem>();

        /// <summary>
        /// Analyzer of the selected tab.
        /// </summary>
        ColorAnalyzer? SelectedColorAnalyzer => tabManager?.SelectedTab?.Tag as ColorAnalyzer;

        /// <summary>
        /// Creates the main window.
        /// </summary>
        public FormCClash()
        {
            InitializeComponent();
        }

        private void FormCClash_Load(object sender, EventArgs e)
        {
            InitMenu();
            CreateScaleMenuItems();
            CreatePipelineMenu();
            CreateExportMenu();
            CreateTabManager();
        }

        #region Tab Management

        TabControlExt tabManager;
        /// <summary>
        /// Creates the tab control and the first tab.
        /// </summary>
        void CreateTabManager()
        {
            tabManager = new TabControlExt();
            tabManager.SuspendLayout();
            tabManager.Dock = DockStyle.Fill;
            tabManager.Location = new Point(0, 0);
            tabManager.Name = "tabControl1";
            tabManager.SelectedIndex = 0;
            tabManager.Size = new Size(1184, 793);
            tabManager.TabIndex = 0;

            toolStripContainer1.ContentPanel.Controls.Add(tabManager);

            tabManager.TabPages.Clear();
            tabManager.ControlAdded += ((s, e)
                => MenuRebuildSetChecks());
            tabManager.SelectedIndexChanged += ((s, e)
                => MenuRebuildSetChecks());
            tabManager.TabClosing += TabManager_TabClosing;
            tabManager.TabClosed += TabManager_TabClosed;
            tabManager.ResumeLayout();

            CreateTab();
        }



        /// <summary>
        /// Adds a new tab with an empty analyzer and selects it.
        /// </summary>
        ColorAnalyzer CreateTab()
        {
            var analyzer = new ColorAnalyzer();
            analyzer.Dock = caTemplate.Dock;
            analyzer.Location = caTemplate.Location;
            analyzer.Name = $"ca.{DateTime.Now.Ticks}";
            analyzer.Size = caTemplate.Size;
            analyzer.ImageCopied += ((s, e) => CreateTab(e.DestBitmap, e.Name));
            analyzer.ImageCreated += ((s, e) => tabManager.SetPageText(analyzer, e.Name));
            var page = tabManager.CreatePage(analyzer);
            tabManager.SelectedTab = page;

            return analyzer;
        }

        /// <summary>
        /// Adds a new tab and loads <paramref name="srcImage"/> into it.
        /// </summary>
        void CreateTab(Image srcImage, string name) => CreateTab().Create(srcImage, name);

        #endregion


        #region Populating Menu

        /// <summary>
        /// Adds a checkable setting item; enum values ending with "Unknown" are skipped.
        /// </summary>
        void CreateMenuItem(ToolStripMenuItem parentItem, string text, object? tag)
        {
            if (tag == null)
                return;
            if (tag.ToString().ToLower().EndsWith(".unknown"))
                return;
            var menuItem = new System.Windows.Forms.ToolStripMenuItem();
            menuItem.Name = $"Menu.{tag}";
            menuItem.Size = new System.Drawing.Size(180, 22);
            menuItem.Text = text;
            menuItem.CheckOnClick = true;
            menuItem.Tag = tag;
            menuItem.Click += TsItem_ClickSetup;
            parentItem.DropDownItems.Add(menuItem);
            tsItemsSetup.Add(menuItem);
        }

        /// <summary>
        /// Adds one menu item for each value of the enum <typeparamref name="T"/>.
        /// </summary>
        void InitMenu<T>(ToolStripMenuItem parentItem) where T : System.Enum
        {
            var values = Enum.GetValues(typeof(T));
            foreach (var value in values)
            {
                var text = value.ToString() ?? "null";
                CreateMenuItem(parentItem, text, value);
            }
        }

        /// <summary>
        /// Builds the setting menus.
        /// </summary>
        void InitMenu()
        {
            InitMenu<ColorQuantizationMode>(colorModeToolStripMenuItem);
            InitMenu<ColorDistanceEvaluationMode>(colorDistanceToolStripMenuItem);
            InitMenu<ColorDithering>(ditheringToolStripMenuItem);
            InitMenu<ColorDitheringFx>(ditherFXToolStripMenuItem);
            MenuRebuildSetChecks();
        }

        /// <summary>
        /// Checks the menu item of type <typeparamref name="T"/> whose value is <paramref name="value"/>.
        /// </summary>
        void MenuRebuildSetCheck<T>(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            var tagList = tsItemsSetup.Where(x => x.Tag != null).ToList();
            var typeList = tagList.Where(x => typeof(T) == x.Tag.GetType()).ToList();
            var tsSelected = typeList.Where(x => x.Tag.ToString() == value).ToList();
            foreach (var item in tsSelected)
            {
                item.Checked = true;
            }
        }

        /// <summary>
        /// Checks the menu item of the given resolution ("Original" when null).
        /// </summary>
        void MenuRebuildSetCheck(GraphicsResolution? res)
        {
            if (res == null)
            {
                originalToolStripMenuItem.Checked = true;
            }
            else
            {
                var item = tsItemsResolution.FirstOrDefault(x => x.Tag == res);
                if (item != null)
                    item.Checked = true;
            }
        }

        /// <summary>
        /// Synchronizes the menu checks with the settings of the selected analyzer.
        /// </summary>
        void MenuRebuildSetChecks()
        {
            tsItemsSetup.ForEach(x => x.Checked = false);
            MenuRebuildSetCheck<ColorQuantizationMode>(SelectedColorAnalyzer?.QuantizationMode.ToString());
            MenuRebuildSetCheck<ColorDistanceEvaluationMode>(SelectedColorAnalyzer?.ColorDistanceEvaluationMode.ToString());
            MenuRebuildSetCheck<ColorDithering>(SelectedColorAnalyzer?.DitheringType.ToString());
            MenuRebuildSetCheck<ColorDitheringFx>(SelectedColorAnalyzer?.DitheringFx.ToString());
            tsItemsResolution.ForEach(x => x.Checked = false);
            MenuRebuildSetCheck(SelectedColorAnalyzer?.WantedRes);
        }


        /// <summary>
        /// Applies the clicked setting to the selected analyzer.
        /// </summary>
        private void TsItem_ClickSetup(object? sender, EventArgs e)
        {
            var menuItem = sender as ToolStripMenuItem;
            var tag = menuItem.Tag;
            if (tag is ColorQuantizationMode)
            {
                SelectedColorAnalyzer.QuantizationMode = (ColorQuantizationMode)tag;
                SelectedColorAnalyzer.Preprocess();
            }
            else if (tag is ColorDistanceEvaluationMode)
            {
                SelectedColorAnalyzer.ColorDistanceEvaluationMode = (ColorDistanceEvaluationMode)tag;
            }
            else if (tag is ColorDithering)
            {
                SelectedColorAnalyzer.DitheringType = (ColorDithering)tag;
            }
            else if (tag is ColorDitheringFx)
            {
                SelectedColorAnalyzer.DitheringFx = (ColorDitheringFx)tag;
            }

            MenuRebuildSetChecks();
        }

        /// <summary>
        /// Applies the clicked resolution to the selected analyzer and reloads its image.
        /// </summary>
        private void TsItem_ClickResolution(object? sender, EventArgs e)
        {
            var menuItem = sender as ToolStripMenuItem;
            var tag = menuItem.Tag;
            if (tag is GraphicsResolution resolution && SelectedColorAnalyzer != null)
            {
                SelectedColorAnalyzer.WantedRes = resolution;
            }
            MenuRebuildSetChecks();
            SelectedColorAnalyzer?.Create();
        }

        /// <summary>
        /// Builds the resolution menu.
        /// </summary>
        void CreateScaleMenuItems()
        {
            originalToolStripMenuItem.Click += TsItem_ClickResolution;
            tsItemsResolution.Add(originalToolStripMenuItem);
            foreach (var res in gfxRes)
            {
                var menuItem = new System.Windows.Forms.ToolStripMenuItem();
                menuItem.Name = "tsi" + res.Name;
                menuItem.Size = new System.Drawing.Size(180, 22);
                menuItem.Text = res.Name;
                menuItem.CheckOnClick = true;
                menuItem.Tag = res;
                menuItem.Click += TsItem_ClickResolution;
                tsmiResolution.DropDownItems.Add(menuItem);
                tsItemsResolution.Add(menuItem);
            }
        }







        #endregion




        #region Pipelines

        /// <summary>
        /// File filter of the pipeline dialogs.
        /// </summary>
        const string PipelineFileFilter = "Pipeline (*.json)|*.json|All files (*.*)|*.*";

        #region Machine and source code exports

        // Settings of the exports, kept between two exports (edited in the export dialog)
        ExportOptions exportOptions = new();

        /// <summary>
        /// Adds the export formats to the Export menu, one submenu per platform.
        /// Only the formats available for the result of the selected tab are enabled.
        /// </summary>
        void CreateExportMenu()
        {
            // The old Amiga placeholders are replaced by the format submenus
            amigaToolStripMenuItem.Visible = false;
            exportToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            var groupNames = new Dictionary<string, string>
            {
                ["Code"] = "Source code",
                ["Text"] = "Text formats",
                ["Amiga"] = "Amiga",
                ["C64"] = "Commodore 64",
                ["C64Text"] = "Commodore 64 text",
                ["Zx"] = "ZX Spectrum",
                ["Cpc"] = "Amstrad CPC",
                ["Console"] = "Consoles (tiles)",
                ["AtariSt"] = "Atari ST",
            };
            var items = new List<(ToolStripMenuItem Item, ExportFormat Format)>();
            foreach (var group in ExportRegistry.Formats.GroupBy(f => f.Group))
            {
                var groupItem = new ToolStripMenuItem(groupNames.GetValueOrDefault(group.Key, group.Key));
                foreach (var format in group)
                {
                    var item = new ToolStripMenuItem($"{format.Name} ({format.Extension})") { ToolTipText = format.Description };
                    item.Click += (s, e) => ExportResult(format);
                    groupItem.DropDownItems.Add(item);
                    items.Add((item, format));
                }
                exportToolStripMenuItem.DropDownItems.Add(groupItem);
            }
            // Viewers: a separate menu, they write the program that shows the data, not the data
            var viewersItem = new ToolStripMenuItem("Viewers");
            var viewerItems = new List<(ToolStripMenuItem Item, ViewerFormat Viewer)>();
            foreach (var group in ViewerRegistry.Viewers.GroupBy(v => v.Group))
            {
                var groupItem = new ToolStripMenuItem(groupNames.GetValueOrDefault(group.Key, group.Key));
                foreach (var viewer in group)
                {
                    var item = new ToolStripMenuItem($"{viewer.Name} ({viewer.Language})")
                    {
                        ToolTipText = viewer.Description + (viewer.DataFormatId != null ? $"\nData: export {viewer.DataFormatId}" : ""),
                    };
                    item.Click += (s, e) => WriteViewer(viewer);
                    groupItem.DropDownItems.Add(item);
                    viewerItems.Add((item, viewer));
                }
                viewersItem.DropDownItems.Add(groupItem);
            }
            exportToolStripMenuItem.DropDownItems.Add(new ToolStripSeparator());
            exportToolStripMenuItem.DropDownItems.Add(viewersItem);

            exportToolStripMenuItem.DropDownOpening += (s, e) =>
            {
                var manager = SelectedColorAnalyzer?.ColorManager;
                var formats = ExportRegistry.ForData(manager?.DataProcessed, manager?.LastProcessedOptions, manager?.LastMachineData, exportOptions);
                var available = formats.Select(f => f.Id).ToHashSet();
                foreach (var (item, format) in items)
                    item.Enabled = available.Contains(format.Id);
                var models = formats.Select(f => f.ModelType).ToHashSet();
                foreach (var (item, viewer) in viewerItems)
                    item.Enabled = models.Contains(viewer.ModelType);
            };
        }

        // Settings of the viewers, kept between two viewers
        ViewerOptions viewerOptions = new();

        /// <summary>
        /// Writes a viewer for the processed image of the selected tab: viewer settings, file name, then a summary that
        /// names the data file to export with the data format of the viewer.
        /// </summary>
        void WriteViewer(ViewerFormat viewer)
        {
            string sM = nameof(WriteViewer);
            var analyzer = SelectedColorAnalyzer;
            var manager = analyzer?.ColorManager;
            if (manager?.DataProcessed == null)
            {
                MessageBox.Show(this, "There is no processed image.", "Viewer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var options = EditOptions($"Viewer: {viewer.Name}", viewer.Description, viewerOptions with { });
            if (options == null)
                return;
            var errors = options.Validate().ToList();
            if (errors.Count > 0)
            {
                MessageBox.Show(this, string.Join("\n", errors), "Viewer settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            viewerOptions = options;
            using var dialog = new SaveFileDialog
            {
                Title = $"Viewer: {viewer.Name}",
                Filter = $"{viewer.Name} (*{viewer.Extension})|*{viewer.Extension}|All files (*.*)|*.*",
                FileName = (string.IsNullOrEmpty(analyzer!.DisplayName) ? "image" : analyzer.DisplayName) + "-viewer" + viewer.Extension,
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                var (files, _) = ViewerRegistry.Write(viewer.Id, dialog.FileName, manager.DataProcessed, manager.LastProcessedOptions, manager.LastMachineData, options, exportOptions);
                LogMan.Message(nameof(FormCClash), sM, $"{viewer.Id} : {string.Join(", ", files)}");
                var dataFile = string.IsNullOrWhiteSpace(options.DataFile) ? ViewerRegistry.DefaultDataFile(viewer, dialog.FileName) : options.DataFile;
                var text = $"Written:\n{string.Join("\n", files.Select(Path.GetFileName))}";
                if (viewer.DataFormatId != null)
                    text += $"\n\nThe viewer reads {dataFile}: export it with \"{ExportRegistry.Find(viewer.DataFormatId)?.Name}\" in the same folder.";
                MessageBox.Show(this, text, $"Viewer: {viewer.Name}", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                LogMan.Error(nameof(FormCClash), sM, $"{viewer.Id} viewer failed : {ex.Message}", ex);
                MessageBox.Show(this, ex.Message, $"Viewer: {viewer.Name}", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Exports the processed image of the selected tab: export settings, file name, then the files and a summary.
        /// </summary>
        void ExportResult(ExportFormat format)
        {
            string sM = nameof(ExportResult);
            var analyzer = SelectedColorAnalyzer;
            var manager = analyzer?.ColorManager;
            if (manager?.DataProcessed == null)
            {
                MessageBox.Show(this, "There is no processed image to export.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var options = EditExportOptions(format);
            if (options == null)
                return;
            exportOptions = options;
            using var dialog = new SaveFileDialog
            {
                Title = $"Export {format.Name}",
                Filter = $"{format.Name} (*{format.Extension})|*{format.Extension}|All files (*.*)|*.*",
                FileName = (string.IsNullOrEmpty(analyzer!.DisplayName) ? "image" : analyzer.DisplayName) + format.Extension,
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                var (files, warnings) = ExportRegistry.Export(format.Id, dialog.FileName, manager.DataProcessed, manager.LastProcessedOptions, manager.LastMachineData,
                    options with { Source = analyzer.DisplayName, Transformation = manager.LastProcessedOptions?.TransformType.ToString() ?? "" });
                LogMan.Message(nameof(FormCClash), sM, $"{format.Id} : {string.Join(", ", files)}");
                var text = $"Written:\n{string.Join("\n", files.Select(Path.GetFileName))}";
                if (warnings.Count > 0)
                    text += $"\n\nThe image does not respect every limit of the platform:\n{string.Join("\n", warnings)}";
                MessageBox.Show(this, text, $"Export {format.Name}", MessageBoxButtons.OK, warnings.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                LogMan.Error(nameof(FormCClash), sM, $"{format.Id} export failed : {ex.Message}", ex);
                MessageBox.Show(this, ex.Message, $"Export {format.Name}", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Dialog with the export settings in a property grid; returns null when cancelled.
        /// </summary>
        ExportOptions? EditExportOptions(ExportFormat format)
        {
            // The grid edits the record in place through its init setters: work on a copy
            var options = EditOptions($"Export {format.Name}", format.Description, exportOptions with { });
            if (options == null)
                return null;
            var errors = options.Validate().ToList();
            if (errors.Count > 0)
            {
                MessageBox.Show(this, string.Join("\n", errors), "Export settings", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            return options;
        }

        /// <summary>
        /// Dialog that edits <paramref name="options"/> in a property grid; returns them, or null when cancelled.
        /// </summary>
        T? EditOptions<T>(string title, string descriptionText, T options) where T : class
        {
            using var form = new Form
            {
                Text = title,
                Size = new Size(460, 520),
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
            };
            var description = new Label { Dock = DockStyle.Top, Height = 44, Padding = new Padding(6), Text = descriptionText };
            var grid = new PropertyGrid { Dock = DockStyle.Fill, SelectedObject = options, ToolbarVisible = false };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(4) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 90 };
            var ok = new Button { Text = "Export...", DialogResult = DialogResult.OK, Width = 90 };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            form.Controls.Add(grid);
            form.Controls.Add(description);
            form.Controls.Add(buttons);
            form.AcceptButton = ok;
            form.CancelButton = cancel;
            return form.ShowDialog(this) == DialogResult.OK ? options : null;
        }

        #endregion

        /// <summary>
        /// Adds the Pipeline menu: save the current settings, run a pipeline on the current image or in a new tab.
        /// </summary>
        void CreatePipelineMenu()
        {
            var pipelineMenu = new ToolStripMenuItem("&Pipeline");
            var save = new ToolStripMenuItem("&Save current settings as pipeline...");
            save.Click += (s, e) => SavePipeline();
            var run = new ToolStripMenuItem("&Run pipeline on current image...");
            run.Click += async (s, e) => await RunPipeline(newTab: false);
            var runNewTab = new ToolStripMenuItem("Run pipeline in a &new tab...");
            runNewTab.ToolTipText = "The pipeline must load its image (Load step)";
            runNewTab.Click += async (s, e) => await RunPipeline(newTab: true);
            pipelineMenu.DropDownItems.AddRange(new ToolStripItem[] { save, new ToolStripSeparator(), run, runNewTab });
            menuStripMain.Items.Add(pipelineMenu);
        }

        /// <summary>
        /// Saves the settings of the selected tab as a pipeline file.
        /// </summary>
        void SavePipeline()
        {
            string sM = nameof(SavePipeline);
            var analyzer = SelectedColorAnalyzer;
            if (analyzer == null)
                return;
            using var dialog = new SaveFileDialog { Filter = PipelineFileFilter, DefaultExt = "json", FileName = "pipeline.json" };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                var pipeline = analyzer.CreatePipeline(Path.GetFileNameWithoutExtension(dialog.FileName));
                PipelineSerializer.Save(pipeline, dialog.FileName);
                LogMan.Message(nameof(FormCClash), sM, $"pipeline saved : {dialog.FileName} ({pipeline.Steps.Count} steps)");
            }
            catch (Exception ex)
            {
                LogMan.Exception(nameof(FormCClash), sM, "cannot save the pipeline", ex);
                MessageBox.Show(this, $"Cannot save the pipeline:\n{ex.Message}", "Save pipeline", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Loads a pipeline file and runs it on the selected tab, or in a new tab.
        /// </summary>
        async Task RunPipeline(bool newTab)
        {
            string sM = nameof(RunPipeline);
            using var dialog = new OpenFileDialog { Filter = PipelineFileFilter };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            PipelineDefinition pipeline;
            try
            {
                pipeline = PipelineSerializer.Load(dialog.FileName);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                MessageBox.Show(this, $"Cannot read the pipeline:\n{ex.Message}", "Run pipeline", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var errors = pipeline.Validate().ToList();
            if (errors.Count > 0)
            {
                MessageBox.Show(this, $"The pipeline is not valid:\n- {string.Join("\n- ", errors)}", "Run pipeline", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var analyzer = newTab ? CreateTab() : SelectedColorAnalyzer;
            if (analyzer == null)
                return;
            try
            {
                Cursor = Cursors.WaitCursor;
                var result = await analyzer.RunPipelineAsync(pipeline, Path.GetDirectoryName(dialog.FileName) ?? string.Empty);
                if (!result.IsSuccess)
                    MessageBox.Show(this, $"The pipeline failed:\n{result.Message}", "Run pipeline", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                LogMan.Exception(nameof(FormCClash), sM, "pipeline run failed", ex);
                MessageBox.Show(this, $"The pipeline failed:\n{ex.Message}", "Run pipeline", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        #endregion

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            CreateTab();
        }

        /// <summary>
        /// Asks for confirmation before closing a tab that contains an image.
        /// </summary>
        private void TabManager_TabClosing(object sender, ColourClashNet.Controls.TabControlExt.TabEventArgs e)
        {
            if (e.Content is ColorAnalyzer analyzer && analyzer.HasImage)
            {
                var answer = MessageBox.Show(
                    $"The tab \"{e.TabText}\" contains an image.\nClose it? Unsaved results will be lost.",
                    "Close tab",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    e.Canceled = true;
                }
            }
        }

        /// <summary>
        /// Keeps at least one tab open: an empty one is created when the last tab is closed.
        /// </summary>
        private void TabManager_TabClosed(object sender, ColourClashNet.Controls.TabControlExt.TabEventArgs e)
        {
            if (tabManager.TabCount == 0)
            {
                CreateTab();
            }
            MenuRebuildSetChecks();
        }

        private void toolStripMenuItemNew_Click(object sender, EventArgs e)
        {
            CreateTab();
        }

        private void toolStripMenuItemOpen_Click(object sender, EventArgs e)
        {
            if (ofdSelectImage.ShowDialog() == DialogResult.OK)
            {
                var fileInfo = new FileInfo(ofdSelectImage.FileName);
                SelectedColorAnalyzer?.Create(fileInfo);
            }
        }

        /// <summary>
        /// Returns the processed image of the selected analyzer.
        /// </summary>
        ImageData GetProcessedImageData() => ImageToolsGDI.GdiImageToImageData(SelectedColorAnalyzer?.ColorManager?.ImageProcessed);

        private void toolStripMenuItemSave_Click(object sender, EventArgs e)
        {
            if (sfdExportImage.ShowDialog() == DialogResult.OK)
            {
                ImageTools.SaveImage(GetProcessedImageData(), sfdExportImage.FileName, ImageSaveFormat.Png);
            }
        }

        private void newContainerToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var image = SelectedColorAnalyzer?.ColorManager?.ImageProcessed?.Clone() as Bitmap;
            var name = SelectedColorAnalyzer.Name;
            if (image == null)
                return;
            CreateTab();
            SelectedColorAnalyzer?.Create(image, name + "_out");

        }

        private void bitmapIndexedToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var image = SelectedColorAnalyzer?.ColorManager?.ImageProcessed?.Clone() as Bitmap;
            if (sfdExportImage.ShowDialog() == DialogResult.OK)
            {
                ImageTools.SaveImageAsIndexedBitmap(GetProcessedImageData(), sfdExportImage.FileName);
            }
        }

        private void indexedPNGToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void bitmapToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (sfdExportImage.ShowDialog() == DialogResult.OK)
            {
                ImageTools.SaveImage(GetProcessedImageData(), sfdExportImage.FileName, ImageSaveFormat.Bmp);
            }
        }

        private void pngToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (sfdExportImage.ShowDialog() == DialogResult.OK)
            {
                ImageTools.SaveImage(GetProcessedImageData(), sfdExportImage.FileName, ImageSaveFormat.Png);
            }
        }

        private void originalToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SelectedColorAnalyzer?.WantedRes = new GraphicsResolution();
        }
    }
}