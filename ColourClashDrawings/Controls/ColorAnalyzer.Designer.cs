namespace ColourClashNet.Controls
{
    partial class ColorAnalyzer
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(ColorAnalyzer));
            splitMainA_BC = new SplitContainer();
            layoutInput = new TableLayoutPanel();
            gbSetup = new GroupBox();
            layoutConfig = new TableLayoutPanel();
            panelSelectColors = new Panel();
            nudDitheringStrenght = new NumericUpDown();
            tbDitherStrenght = new TrackBar();
            label5 = new Label();
            chkShowTileBorders = new CheckBox();
            nudColorsWanted = new NumericUpDown();
            label2 = new Label();
            panelDithering = new Panel();
            brnResetBackground = new Button();
            label24 = new Label();
            palViewerBkg = new PaletteViewer();
            label3 = new Label();
            pbBkgColor = new PictureBox();
            btnChangeBkg = new Button();
            tabControlMain = new TabControl();
            tpMainGeneric = new TabPage();
            gbHsvTransform = new GroupBox();
            lblHue = new Label();
            nudHue = new NumericUpDown();
            lblSat = new Label();
            btnChromaAdapt = new Button();
            nudBright = new NumericUpDown();
            lblBright = new Label();
            nudSat = new NumericUpDown();
            gbClusteringTransform = new GroupBox();
            label6 = new Label();
            nudClusterLoop = new NumericUpDown();
            btnReduceColorCluster = new Button();
            gbMeanTransform = new GroupBox();
            btnReduceColors = new Button();
            tpMainIndexed = new TabPage();
            gbVgaTransform = new GroupBox();
            gbAsciiTransform = new GroupBox();
            lblAsciiPalette = new Label();
            cbAsciiPalette = new ComboBox();
            lblAsciiMetric = new Label();
            cbAsciiMetric = new ComboBox();
            lblAsciiDiffusion = new Label();
            nudAsciiDiffusion = new NumericUpDown();
            btnReduceColorsAscii = new Button();
            brnReduceColorsVGA = new Button();
            gbEgaTransform = new GroupBox();
            btnReduceColorsEga = new Button();
            gbCgaTransform = new GroupBox();
            cbCgaVideoOutput = new ComboBox();
            cbCgaVideoMode = new ComboBox();
            label23 = new Label();
            label22 = new Label();
            btnReduceColorsCGA = new Button();
            gbHerculeTransform = new GroupBox();
            btnReduceColorsHercules = new Button();
            tpMainCbm = new TabPage();
            tabCbm = new TabControl();
            tpCbm64 = new TabPage();
            cbC64VideoMode = new ComboBox();
            cbC64Palette = new ComboBox();
            lblC64Palette = new Label();
            lblC64VideoMode = new Label();
            btnReduceColorsC64v1 = new Button();
            tpCbmAmiga = new TabPage();
            gcHamTransform = new GroupBox();
            btnReduceAmiga = new Button();
            label8 = new Label();
            cbAmigaVideoMode = new ComboBox();
            gcScanlineTransform = new GroupBox();
            numLinesPerBlock = new NumericUpDown();
            label12 = new Label();
            btnReduceColorsScanline = new Button();
            chkScanlineSharedPal = new CheckBox();
            label9 = new Label();
            nudScanlineTrainEpochs = new NumericUpDown();
            label7 = new Label();
            nudScanlineLineColors = new NumericUpDown();
            tpMainSinclair = new TabPage();
            chkZxWhiteHI = new CheckBox();
            label11 = new Label();
            cbZxAutotuneMode = new ComboBox();
            cbZxPaletteMode = new ComboBox();
            label10 = new Label();
            chkZxDitherImageLo = new CheckBox();
            zxBtnReset = new Button();
            chkZxDitherHI = new CheckBox();
            btnReduceColorsZx = new Button();
            chkZxBlackHI = new CheckBox();
            label1 = new Label();
            nudZxColorHI = new NumericUpDown();
            label4 = new Label();
            nudZxColorLO = new NumericUpDown();
            tpMainAmstrad = new TabPage();
            cbCpcVideoMode = new ComboBox();
            lblCpcVideoMode = new Label();
            btnReduceColorCPC = new Button();
            tpRevEng = new TabPage();
            groupBox1 = new GroupBox();
            gbBackgroundTiles = new GroupBox();
            lblTileSize = new Label();
            numTileW = new NumericUpDown();
            numTileH = new NumericUpDown();
            chkTileFlipX = new CheckBox();
            chkTileFlipY = new CheckBox();
            chkTileRotate = new CheckBox();
            lblTileOffset = new Label();
            cbTileOffset = new ComboBox();
            lblTileMaxError = new Label();
            numTileMaxError = new NumericUpDown();
            btnBackgroundTiles = new Button();
            chkBlobInvertSelection = new CheckBox();
            chkBlobPacked = new CheckBox();
            btnBlobRepack = new Button();
            btnFrameParts = new Button();
            lblPartsMinSize = new Label();
            numPartsMinH = new NumericUpDown();
            numPartsMinW = new NumericUpDown();
            btnBlobSaveFrames = new Button();
            label21 = new Label();
            btnProcessBlob = new Button();
            cbBlobConnectionMode = new ComboBox();
            numBlobMaxA = new NumericUpDown();
            numBlobMaxH = new NumericUpDown();
            numBlobMaxW = new NumericUpDown();
            numBlobMinH = new NumericUpDown();
            numBlobMinA = new NumericUpDown();
            numBlobMinW = new NumericUpDown();
            numBlobThreshold = new NumericUpDown();
            label20 = new Label();
            label19 = new Label();
            label18 = new Label();
            label17 = new Label();
            label16 = new Label();
            label15 = new Label();
            label14 = new Label();
            label13 = new Label();
            splitMainB_C = new SplitContainer();
            layoutRender = new TableLayoutPanel();
            tsShapes = new ToolStrip();
            tsbShapeRectangle = new ToolStripButton();
            tsbShapeEllipse = new ToolStripButton();
            tsbShapePolygon = new ToolStripButton();
            tsbShapeFreehand = new ToolStripButton();
            tssShapes = new ToolStripSeparator();
            tsbShapeReset = new ToolStripButton();
            tsbShapeExtract = new ToolStripButton();
            ssImageData = new StatusStrip();
            tsLayout = new ToolStripDropDownButton();
            horizontalToolStripMenuItem = new ToolStripMenuItem();
            verticalToolStripMenuItem = new ToolStripMenuItem();
            tsImageLabel = new ToolStripStatusLabel();
            tsImageCoord = new ToolStripStatusLabel();
            tsMouseLabel = new ToolStripStatusLabel();
            tsMouseCoord = new ToolStripStatusLabel();
            tsColorLabel = new ToolStripStatusLabel();
            tsColorData = new ToolStripStatusLabel();
            tsShapeLabel = new ToolStripStatusLabel();
            tsShapeSize = new ToolStripStatusLabel();
            tsProgressLabel = new ToolStripStatusLabel();
            tsProcessingProgress = new ToolStripProgressBar();
            splitRenderLayout = new SplitContainer();
            gbImageSource = new GroupBox();
            pictureBoxSrc = new PictureBox();
            gbImageProcessed = new GroupBox();
            pictureBoxProc = new PictureBox();
            splitProcessing = new SplitContainer();
            gbColorProcessor = new GroupBox();
            tlpOutput = new TableLayoutPanel();
            pgColorProcessor = new PropertyGrid();
            palViewerOutput = new PaletteViewer();
            gbConfig = new GroupBox();
            pgColorProcessorConfig = new PropertyGrid();
            bitmapRenderSource = new ColourClashNet.Components.BitmapRender(components);
            bitmapRenderDest = new ColourClashNet.Components.BitmapRender(components);
            colorManager = new ColourClashNet.Components.ColorTransformManager(components);
            saveFileDialogBlobs = new SaveFileDialog();
            blobManager = new ColourClashNet.Components.BlobManager(components);
            colorDialog1 = new ColorDialog();
            ((System.ComponentModel.ISupportInitialize)splitMainA_BC).BeginInit();
            splitMainA_BC.Panel1.SuspendLayout();
            splitMainA_BC.Panel2.SuspendLayout();
            splitMainA_BC.SuspendLayout();
            layoutInput.SuspendLayout();
            gbSetup.SuspendLayout();
            layoutConfig.SuspendLayout();
            panelSelectColors.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudDitheringStrenght).BeginInit();
            ((System.ComponentModel.ISupportInitialize)tbDitherStrenght).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudColorsWanted).BeginInit();
            panelDithering.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pbBkgColor).BeginInit();
            tabControlMain.SuspendLayout();
            tpMainGeneric.SuspendLayout();
            gbHsvTransform.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudHue).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudBright).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudSat).BeginInit();
            gbClusteringTransform.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudClusterLoop).BeginInit();
            gbMeanTransform.SuspendLayout();
            tpMainIndexed.SuspendLayout();
            gbVgaTransform.SuspendLayout();
            gbAsciiTransform.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudAsciiDiffusion).BeginInit();
            gbEgaTransform.SuspendLayout();
            gbCgaTransform.SuspendLayout();
            gbHerculeTransform.SuspendLayout();
            tpMainCbm.SuspendLayout();
            tabCbm.SuspendLayout();
            tpCbm64.SuspendLayout();
            tpCbmAmiga.SuspendLayout();
            gcHamTransform.SuspendLayout();
            gcScanlineTransform.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numLinesPerBlock).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudScanlineTrainEpochs).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudScanlineLineColors).BeginInit();
            tpMainSinclair.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudZxColorHI).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudZxColorLO).BeginInit();
            tpMainAmstrad.SuspendLayout();
            tpRevEng.SuspendLayout();
            groupBox1.SuspendLayout();
            gbBackgroundTiles.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)numTileW).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numTileH).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numTileMaxError).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxA).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxH).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxW).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinH).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinA).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinW).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numPartsMinH).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numPartsMinW).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numBlobThreshold).BeginInit();
            ((System.ComponentModel.ISupportInitialize)splitMainB_C).BeginInit();
            splitMainB_C.Panel1.SuspendLayout();
            splitMainB_C.Panel2.SuspendLayout();
            splitMainB_C.SuspendLayout();
            layoutRender.SuspendLayout();
            tsShapes.SuspendLayout();
            ssImageData.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitRenderLayout).BeginInit();
            splitRenderLayout.Panel1.SuspendLayout();
            splitRenderLayout.Panel2.SuspendLayout();
            splitRenderLayout.SuspendLayout();
            gbImageSource.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBoxSrc).BeginInit();
            gbImageProcessed.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)pictureBoxProc).BeginInit();
            ((System.ComponentModel.ISupportInitialize)splitProcessing).BeginInit();
            splitProcessing.Panel1.SuspendLayout();
            splitProcessing.Panel2.SuspendLayout();
            splitProcessing.SuspendLayout();
            gbColorProcessor.SuspendLayout();
            tlpOutput.SuspendLayout();
            gbConfig.SuspendLayout();
            SuspendLayout();
            // 
            // splitMainA_BC
            // 
            splitMainA_BC.Dock = DockStyle.Fill;
            splitMainA_BC.Location = new Point(0, 0);
            splitMainA_BC.Name = "splitMainA_BC";
            // 
            // splitMainA_BC.Panel1
            // 
            splitMainA_BC.Panel1.Controls.Add(layoutInput);
            // 
            // splitMainA_BC.Panel2
            // 
            splitMainA_BC.Panel2.Controls.Add(splitMainB_C);
            splitMainA_BC.Size = new Size(1134, 753);
            splitMainA_BC.SplitterDistance = 337;
            splitMainA_BC.TabIndex = 1;
            splitMainA_BC.SplitterMoved += scMain_SplitterMoved;
            splitMainA_BC.SizeChanged += scMain_SizeChanged;
            // 
            // layoutInput
            // 
            layoutInput.ColumnCount = 1;
            layoutInput.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layoutInput.Controls.Add(gbSetup, 0, 0);
            layoutInput.Dock = DockStyle.Fill;
            layoutInput.Location = new Point(0, 0);
            layoutInput.Name = "layoutInput";
            layoutInput.RowCount = 1;
            layoutInput.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
            layoutInput.Size = new Size(337, 753);
            layoutInput.TabIndex = 1;
            // 
            // gbSetup
            // 
            gbSetup.Controls.Add(layoutConfig);
            gbSetup.Dock = DockStyle.Fill;
            gbSetup.Location = new Point(3, 3);
            gbSetup.Name = "gbSetup";
            gbSetup.Size = new Size(331, 747);
            gbSetup.TabIndex = 0;
            gbSetup.TabStop = false;
            gbSetup.Text = "Processing Input";
            // 
            // layoutConfig
            // 
            layoutConfig.ColumnCount = 1;
            layoutConfig.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutConfig.Controls.Add(panelSelectColors, 0, 0);
            layoutConfig.Controls.Add(panelDithering, 0, 1);
            layoutConfig.Controls.Add(tabControlMain, 0, 2);
            layoutConfig.Dock = DockStyle.Fill;
            layoutConfig.Location = new Point(3, 19);
            layoutConfig.Name = "layoutConfig";
            layoutConfig.RowCount = 3;
            layoutConfig.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            layoutConfig.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            layoutConfig.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layoutConfig.Size = new Size(325, 725);
            layoutConfig.TabIndex = 9;
            // 
            // panelSelectColors
            // 
            panelSelectColors.Controls.Add(nudDitheringStrenght);
            panelSelectColors.Controls.Add(tbDitherStrenght);
            panelSelectColors.Controls.Add(label5);
            panelSelectColors.Controls.Add(chkShowTileBorders);
            panelSelectColors.Controls.Add(nudColorsWanted);
            panelSelectColors.Controls.Add(label2);
            panelSelectColors.Dock = DockStyle.Fill;
            panelSelectColors.Location = new Point(0, 0);
            panelSelectColors.Margin = new Padding(0);
            panelSelectColors.Name = "panelSelectColors";
            panelSelectColors.Size = new Size(325, 100);
            panelSelectColors.TabIndex = 29;
            // 
            // nudDitheringStrenght
            // 
            nudDitheringStrenght.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            nudDitheringStrenght.DecimalPlaces = 2;
            nudDitheringStrenght.Increment = new decimal(new int[] { 5, 0, 0, 131072 });
            nudDitheringStrenght.Location = new Point(241, 49);
            nudDitheringStrenght.Maximum = new decimal(new int[] { 1, 0, 0, 0 });
            nudDitheringStrenght.Name = "nudDitheringStrenght";
            nudDitheringStrenght.Size = new Size(65, 23);
            nudDitheringStrenght.TabIndex = 21;
            nudDitheringStrenght.ThousandsSeparator = true;
            nudDitheringStrenght.Value = new decimal(new int[] { 1, 0, 0, 0 });
            nudDitheringStrenght.ValueChanged += nudDitheringStrenght_ValueChanged;
            // 
            // tbDitherStrenght
            // 
            tbDitherStrenght.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            tbDitherStrenght.Location = new Point(82, 40);
            tbDitherStrenght.Maximum = 100;
            tbDitherStrenght.Name = "tbDitherStrenght";
            tbDitherStrenght.Size = new Size(153, 45);
            tbDitherStrenght.TabIndex = 11;
            tbDitherStrenght.TickFrequency = 10;
            tbDitherStrenght.TickStyle = TickStyle.Both;
            tbDitherStrenght.Value = 100;
            tbDitherStrenght.Scroll += tbDitherStrenght_Scroll;
            // 
            // label5
            // 
            label5.Location = new Point(14, 42);
            label5.Name = "label5";
            label5.Size = new Size(62, 40);
            label5.TabIndex = 20;
            label5.Text = "Dithering Strenght";
            // 
            // chkShowTileBorders
            // 
            chkShowTileBorders.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            chkShowTileBorders.AutoSize = true;
            chkShowTileBorders.Location = new Point(188, 10);
            chkShowTileBorders.Name = "chkShowTileBorders";
            chkShowTileBorders.RightToLeft = RightToLeft.Yes;
            chkShowTileBorders.Size = new Size(120, 19);
            chkShowTileBorders.TabIndex = 13;
            chkShowTileBorders.Text = "Show Tile Borders";
            chkShowTileBorders.UseVisualStyleBackColor = true;
            // 
            // nudColorsWanted
            // 
            nudColorsWanted.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            nudColorsWanted.Increment = new decimal(new int[] { 4, 0, 0, 0 });
            nudColorsWanted.Location = new Point(90, 7);
            nudColorsWanted.Maximum = new decimal(new int[] { 256, 0, 0, 0 });
            nudColorsWanted.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
            nudColorsWanted.Name = "nudColorsWanted";
            nudColorsWanted.Size = new Size(90, 23);
            nudColorsWanted.TabIndex = 2;
            nudColorsWanted.Value = new decimal(new int[] { 16, 0, 0, 0 });
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(7, 9);
            label2.Name = "label2";
            label2.Size = new Size(80, 15);
            label2.TabIndex = 10;
            label2.Text = "Color Wanted";
            // 
            // panelDithering
            // 
            panelDithering.Controls.Add(brnResetBackground);
            panelDithering.Controls.Add(label24);
            panelDithering.Controls.Add(palViewerBkg);
            panelDithering.Controls.Add(label3);
            panelDithering.Controls.Add(pbBkgColor);
            panelDithering.Controls.Add(btnChangeBkg);
            panelDithering.Dock = DockStyle.Fill;
            panelDithering.Location = new Point(0, 100);
            panelDithering.Margin = new Padding(0);
            panelDithering.Name = "panelDithering";
            panelDithering.Size = new Size(325, 100);
            panelDithering.TabIndex = 31;
            // 
            // brnResetBackground
            // 
            brnResetBackground.Location = new Point(245, 64);
            brnResetBackground.Name = "brnResetBackground";
            brnResetBackground.Size = new Size(62, 24);
            brnResetBackground.TabIndex = 18;
            brnResetBackground.Text = "Reset";
            brnResetBackground.UseVisualStyleBackColor = true;
            brnResetBackground.Click += btnResetBackground_Click;
            // 
            // label24
            // 
            label24.AutoSize = true;
            label24.Location = new Point(9, 69);
            label24.Name = "label24";
            label24.Size = new Size(131, 15);
            label24.TabIndex = 16;
            label24.Text = "Replacement Bkg Color";
            // 
            // palViewerBkg
            // 
            palViewerBkg.BackColor = System.Drawing.Color.Black;
            palViewerBkg.BorderStyle = BorderStyle.FixedSingle;
            palViewerBkg.Location = new Point(155, 3);
            palViewerBkg.Name = "palViewerBkg";
            palViewerBkg.Padding = new Padding(3);
            palViewerBkg.Size = new Size(151, 55);
            palViewerBkg.TabIndex = 17;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(9, 21);
            label3.Name = "label3";
            label3.Size = new Size(142, 15);
            label3.TabIndex = 11;
            label3.Text = "Background Color Palette";
            // 
            // pbBkgColor
            // 
            pbBkgColor.BackColor = System.Drawing.Color.Black;
            pbBkgColor.Location = new Point(155, 64);
            pbBkgColor.Name = "pbBkgColor";
            pbBkgColor.Size = new Size(16, 24);
            pbBkgColor.TabIndex = 15;
            pbBkgColor.TabStop = false;
            // 
            // btnChangeBkg
            // 
            btnChangeBkg.Location = new Point(177, 64);
            btnChangeBkg.Name = "btnChangeBkg";
            btnChangeBkg.Size = new Size(62, 24);
            btnChangeBkg.TabIndex = 14;
            btnChangeBkg.Text = "Change";
            btnChangeBkg.UseVisualStyleBackColor = true;
            btnChangeBkg.Click += btnChangeBkg_Click;
            // 
            // tabControlMain
            // 
            tabControlMain.Controls.Add(tpMainGeneric);
            tabControlMain.Controls.Add(tpMainIndexed);
            tabControlMain.Controls.Add(tpMainCbm);
            tabControlMain.Controls.Add(tpMainSinclair);
            tabControlMain.Controls.Add(tpMainAmstrad);
            tabControlMain.Controls.Add(tpRevEng);
            tabControlMain.Dock = DockStyle.Fill;
            tabControlMain.Location = new Point(3, 203);
            tabControlMain.Name = "tabControlMain";
            tabControlMain.SelectedIndex = 0;
            tabControlMain.Size = new Size(319, 519);
            tabControlMain.TabIndex = 32;
            // 
            // tpMainGeneric
            // 
            tpMainGeneric.Controls.Add(gbHsvTransform);
            tpMainGeneric.Controls.Add(gbClusteringTransform);
            tpMainGeneric.Controls.Add(gbMeanTransform);
            tpMainGeneric.Location = new Point(4, 24);
            tpMainGeneric.Name = "tpMainGeneric";
            tpMainGeneric.Padding = new Padding(3);
            tpMainGeneric.Size = new Size(311, 491);
            tpMainGeneric.TabIndex = 0;
            tpMainGeneric.Text = "Base";
            tpMainGeneric.UseVisualStyleBackColor = true;
            // 
            // gbHsvTransform
            // 
            gbHsvTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbHsvTransform.Controls.Add(lblHue);
            gbHsvTransform.Controls.Add(nudHue);
            gbHsvTransform.Controls.Add(lblSat);
            gbHsvTransform.Controls.Add(btnChromaAdapt);
            gbHsvTransform.Controls.Add(nudBright);
            gbHsvTransform.Controls.Add(lblBright);
            gbHsvTransform.Controls.Add(nudSat);
            gbHsvTransform.Location = new Point(6, 228);
            gbHsvTransform.Name = "gbHsvTransform";
            gbHsvTransform.Size = new Size(299, 199);
            gbHsvTransform.TabIndex = 25;
            gbHsvTransform.TabStop = false;
            gbHsvTransform.Text = "HSV Transformation";
            // 
            // lblHue
            // 
            lblHue.AutoSize = true;
            lblHue.Location = new Point(8, 35);
            lblHue.Name = "lblHue";
            lblHue.Size = new Size(29, 15);
            lblHue.TabIndex = 22;
            lblHue.Text = "Hue";
            // 
            // nudHue
            // 
            nudHue.Increment = new decimal(new int[] { 30, 0, 0, 0 });
            nudHue.Location = new Point(87, 33);
            nudHue.Maximum = new decimal(new int[] { 360, 0, 0, 0 });
            nudHue.Name = "nudHue";
            nudHue.Size = new Size(65, 23);
            nudHue.TabIndex = 21;
            // 
            // lblSat
            // 
            lblSat.AutoSize = true;
            lblSat.Location = new Point(8, 72);
            lblSat.Name = "lblSat";
            lblSat.Size = new Size(61, 15);
            lblSat.TabIndex = 18;
            lblSat.Text = "Saturation";
            // 
            // btnChromaAdapt
            // 
            btnChromaAdapt.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnChromaAdapt.Location = new Point(6, 139);
            btnChromaAdapt.Name = "btnChromaAdapt";
            btnChromaAdapt.Size = new Size(287, 54);
            btnChromaAdapt.TabIndex = 14;
            btnChromaAdapt.Text = "Transform";
            btnChromaAdapt.UseVisualStyleBackColor = true;
            btnChromaAdapt.Click += btnChromaAdapt_Click;
            // 
            // nudBright
            // 
            nudBright.DecimalPlaces = 2;
            nudBright.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            nudBright.Location = new Point(87, 103);
            nudBright.Name = "nudBright";
            nudBright.Size = new Size(65, 23);
            nudBright.TabIndex = 20;
            nudBright.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // lblBright
            // 
            lblBright.AutoSize = true;
            lblBright.Location = new Point(8, 105);
            lblBright.Name = "lblBright";
            lblBright.Size = new Size(62, 15);
            lblBright.TabIndex = 19;
            lblBright.Text = "Brightness";
            // 
            // nudSat
            // 
            nudSat.DecimalPlaces = 2;
            nudSat.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            nudSat.Location = new Point(87, 70);
            nudSat.Name = "nudSat";
            nudSat.Size = new Size(65, 23);
            nudSat.TabIndex = 16;
            nudSat.Value = new decimal(new int[] { 15, 0, 0, 65536 });
            // 
            // gbClusteringTransform
            // 
            gbClusteringTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbClusteringTransform.Controls.Add(label6);
            gbClusteringTransform.Controls.Add(nudClusterLoop);
            gbClusteringTransform.Controls.Add(btnReduceColorCluster);
            gbClusteringTransform.Location = new Point(6, 106);
            gbClusteringTransform.Name = "gbClusteringTransform";
            gbClusteringTransform.Size = new Size(299, 116);
            gbClusteringTransform.TabIndex = 24;
            gbClusteringTransform.TabStop = false;
            gbClusteringTransform.Text = "Clustering Reduction";
            // 
            // label6
            // 
            label6.Location = new Point(8, 29);
            label6.Name = "label6";
            label6.Size = new Size(134, 23);
            label6.TabIndex = 20;
            label6.Text = "Clustering train epochs";
            // 
            // nudClusterLoop
            // 
            nudClusterLoop.Location = new Point(148, 27);
            nudClusterLoop.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            nudClusterLoop.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
            nudClusterLoop.Name = "nudClusterLoop";
            nudClusterLoop.Size = new Size(78, 23);
            nudClusterLoop.TabIndex = 6;
            nudClusterLoop.Value = new decimal(new int[] { 10, 0, 0, 0 });
            // 
            // btnReduceColorCluster
            // 
            btnReduceColorCluster.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorCluster.Location = new Point(6, 58);
            btnReduceColorCluster.Name = "btnReduceColorCluster";
            btnReduceColorCluster.Size = new Size(287, 50);
            btnReduceColorCluster.TabIndex = 5;
            btnReduceColorCluster.Text = "Process";
            btnReduceColorCluster.UseVisualStyleBackColor = true;
            btnReduceColorCluster.Click += btnReduceColorCluster_Click;
            // 
            // gbMeanTransform
            // 
            gbMeanTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbMeanTransform.Controls.Add(btnReduceColors);
            gbMeanTransform.Location = new Point(6, 6);
            gbMeanTransform.Name = "gbMeanTransform";
            gbMeanTransform.Size = new Size(299, 94);
            gbMeanTransform.TabIndex = 23;
            gbMeanTransform.TabStop = false;
            gbMeanTransform.Text = "Color Mean Reduction";
            // 
            // btnReduceColors
            // 
            btnReduceColors.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColors.Location = new Point(6, 39);
            btnReduceColors.Name = "btnReduceColors";
            btnReduceColors.Size = new Size(287, 49);
            btnReduceColors.TabIndex = 3;
            btnReduceColors.Text = "Process";
            btnReduceColors.UseVisualStyleBackColor = true;
            btnReduceColors.Click += btnReduceColors_Click;
            // 
            // tpMainIndexed
            // 
            tpMainIndexed.Controls.Add(gbAsciiTransform);
            tpMainIndexed.Controls.Add(gbVgaTransform);
            tpMainIndexed.Controls.Add(gbEgaTransform);
            tpMainIndexed.Controls.Add(gbCgaTransform);
            tpMainIndexed.Controls.Add(gbHerculeTransform);
            tpMainIndexed.AutoScroll = true;
            tpMainIndexed.Location = new Point(4, 24);
            tpMainIndexed.Name = "tpMainIndexed";
            tpMainIndexed.Padding = new Padding(3);
            tpMainIndexed.Size = new Size(311, 491);
            tpMainIndexed.TabIndex = 4;
            tpMainIndexed.Text = "IBM";
            tpMainIndexed.UseVisualStyleBackColor = true;
            // 
            // gbAsciiTransform
            // 
            gbAsciiTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbAsciiTransform.Controls.Add(lblAsciiPalette);
            gbAsciiTransform.Controls.Add(cbAsciiPalette);
            gbAsciiTransform.Controls.Add(lblAsciiMetric);
            gbAsciiTransform.Controls.Add(cbAsciiMetric);
            gbAsciiTransform.Controls.Add(lblAsciiDiffusion);
            gbAsciiTransform.Controls.Add(nudAsciiDiffusion);
            gbAsciiTransform.Controls.Add(btnReduceColorsAscii);
            gbAsciiTransform.Location = new Point(3, 497);
            gbAsciiTransform.Name = "gbAsciiTransform";
            gbAsciiTransform.Size = new Size(299, 180);
            gbAsciiTransform.TabIndex = 20;
            gbAsciiTransform.TabStop = false;
            gbAsciiTransform.Text = "ASCII";
            // 
            // lblAsciiPalette
            // 
            lblAsciiPalette.AutoSize = true;
            lblAsciiPalette.Location = new Point(12, 27);
            lblAsciiPalette.Name = "lblAsciiPalette";
            lblAsciiPalette.Size = new Size(43, 15);
            lblAsciiPalette.TabIndex = 0;
            lblAsciiPalette.Text = "Palette";
            // 
            // cbAsciiPalette
            // 
            cbAsciiPalette.DropDownStyle = ComboBoxStyle.DropDownList;
            cbAsciiPalette.FormattingEnabled = true;
            cbAsciiPalette.Location = new Point(124, 24);
            cbAsciiPalette.Name = "cbAsciiPalette";
            cbAsciiPalette.Size = new Size(166, 23);
            cbAsciiPalette.TabIndex = 1;
            // 
            // lblAsciiMetric
            // 
            lblAsciiMetric.AutoSize = true;
            lblAsciiMetric.Location = new Point(12, 56);
            lblAsciiMetric.Name = "lblAsciiMetric";
            lblAsciiMetric.Size = new Size(61, 15);
            lblAsciiMetric.TabIndex = 2;
            lblAsciiMetric.Text = "Algorithm";
            // 
            // cbAsciiMetric
            // 
            cbAsciiMetric.DropDownStyle = ComboBoxStyle.DropDownList;
            cbAsciiMetric.FormattingEnabled = true;
            cbAsciiMetric.Location = new Point(124, 53);
            cbAsciiMetric.Name = "cbAsciiMetric";
            cbAsciiMetric.Size = new Size(166, 23);
            cbAsciiMetric.TabIndex = 3;
            // 
            // lblAsciiDiffusion
            // 
            lblAsciiDiffusion.AutoSize = true;
            lblAsciiDiffusion.Location = new Point(12, 85);
            lblAsciiDiffusion.Name = "lblAsciiDiffusion";
            lblAsciiDiffusion.Size = new Size(88, 15);
            lblAsciiDiffusion.TabIndex = 4;
            lblAsciiDiffusion.Text = "Error diffusion";
            // 
            // nudAsciiDiffusion
            // 
            nudAsciiDiffusion.DecimalPlaces = 2;
            nudAsciiDiffusion.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            nudAsciiDiffusion.Location = new Point(124, 82);
            nudAsciiDiffusion.Maximum = new decimal(new int[] { 1, 0, 0, 0 });
            nudAsciiDiffusion.Name = "nudAsciiDiffusion";
            nudAsciiDiffusion.Size = new Size(65, 23);
            nudAsciiDiffusion.TabIndex = 5;
            // 
            // btnReduceColorsAscii
            // 
            btnReduceColorsAscii.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsAscii.Location = new Point(6, 117);
            btnReduceColorsAscii.Name = "btnReduceColorsAscii";
            btnReduceColorsAscii.Size = new Size(287, 48);
            btnReduceColorsAscii.TabIndex = 6;
            btnReduceColorsAscii.Text = "Process";
            btnReduceColorsAscii.UseVisualStyleBackColor = true;
            btnReduceColorsAscii.Click += btnReduceColorsAscii_Click;
            // 
            // gbVgaTransform
            // 
            gbVgaTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbVgaTransform.Controls.Add(brnReduceColorsVGA);
            gbVgaTransform.Location = new Point(3, 391);
            gbVgaTransform.Name = "gbVgaTransform";
            gbVgaTransform.Size = new Size(299, 100);
            gbVgaTransform.TabIndex = 19;
            gbVgaTransform.TabStop = false;
            gbVgaTransform.Text = "VGA Videocard";
            // 
            // brnReduceColorsVGA
            // 
            brnReduceColorsVGA.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            brnReduceColorsVGA.Location = new Point(6, 34);
            brnReduceColorsVGA.Name = "brnReduceColorsVGA";
            brnReduceColorsVGA.Size = new Size(287, 48);
            brnReduceColorsVGA.TabIndex = 16;
            brnReduceColorsVGA.Text = "Process";
            brnReduceColorsVGA.UseVisualStyleBackColor = true;
            brnReduceColorsVGA.Click += btnReduceColorsVGA_Click;
            // 
            // gbEgaTransform
            // 
            gbEgaTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbEgaTransform.Controls.Add(btnReduceColorsEga);
            gbEgaTransform.Location = new Point(6, 276);
            gbEgaTransform.Name = "gbEgaTransform";
            gbEgaTransform.Size = new Size(299, 109);
            gbEgaTransform.TabIndex = 18;
            gbEgaTransform.TabStop = false;
            gbEgaTransform.Text = "EGA Videocard";
            // 
            // btnReduceColorsEga
            // 
            btnReduceColorsEga.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsEga.Location = new Point(6, 37);
            btnReduceColorsEga.Name = "btnReduceColorsEga";
            btnReduceColorsEga.Size = new Size(287, 48);
            btnReduceColorsEga.TabIndex = 15;
            btnReduceColorsEga.Text = "Process";
            btnReduceColorsEga.UseVisualStyleBackColor = true;
            btnReduceColorsEga.Click += btnReduceColorsEga_Click;
            // 
            // gbCgaTransform
            // 
            gbCgaTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbCgaTransform.Controls.Add(cbCgaVideoOutput);
            gbCgaTransform.Controls.Add(cbCgaVideoMode);
            gbCgaTransform.Controls.Add(label23);
            gbCgaTransform.Controls.Add(label22);
            gbCgaTransform.Controls.Add(btnReduceColorsCGA);
            gbCgaTransform.Location = new Point(6, 98);
            gbCgaTransform.Name = "gbCgaTransform";
            gbCgaTransform.Size = new Size(299, 172);
            gbCgaTransform.TabIndex = 17;
            gbCgaTransform.TabStop = false;
            gbCgaTransform.Text = "CGA Videocard";
            // 
            // cbCgaVideoOutput
            // 
            cbCgaVideoOutput.FormattingEnabled = true;
            cbCgaVideoOutput.Location = new Point(124, 66);
            cbCgaVideoOutput.Name = "cbCgaVideoOutput";
            cbCgaVideoOutput.Size = new Size(166, 23);
            cbCgaVideoOutput.TabIndex = 20;
            // 
            // cbCgaVideoMode
            // 
            cbCgaVideoMode.FormattingEnabled = true;
            cbCgaVideoMode.Location = new Point(124, 24);
            cbCgaVideoMode.Name = "cbCgaVideoMode";
            cbCgaVideoMode.Size = new Size(166, 23);
            cbCgaVideoMode.TabIndex = 19;
            // 
            // label23
            // 
            label23.AutoSize = true;
            label23.Location = new Point(12, 69);
            label23.Name = "label23";
            label23.Size = new Size(106, 15);
            label23.TabIndex = 18;
            label23.Text = "Composite Output";
            // 
            // label22
            // 
            label22.AutoSize = true;
            label22.Location = new Point(12, 27);
            label22.Name = "label22";
            label22.Size = new Size(71, 15);
            label22.TabIndex = 17;
            label22.Text = "Video Mode";
            // 
            // btnReduceColorsCGA
            // 
            btnReduceColorsCGA.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsCGA.Location = new Point(6, 104);
            btnReduceColorsCGA.Name = "btnReduceColorsCGA";
            btnReduceColorsCGA.Size = new Size(287, 48);
            btnReduceColorsCGA.TabIndex = 16;
            btnReduceColorsCGA.Text = "Process";
            btnReduceColorsCGA.UseVisualStyleBackColor = true;
            btnReduceColorsCGA.Click += btnReduceColorsCGA_Click;
            // 
            // gbHerculeTransform
            // 
            gbHerculeTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gbHerculeTransform.Controls.Add(btnReduceColorsHercules);
            gbHerculeTransform.Location = new Point(6, 6);
            gbHerculeTransform.Name = "gbHerculeTransform";
            gbHerculeTransform.Size = new Size(299, 86);
            gbHerculeTransform.TabIndex = 16;
            gbHerculeTransform.TabStop = false;
            gbHerculeTransform.Text = "Hercules Videocard";
            // 
            // btnReduceColorsHercules
            // 
            btnReduceColorsHercules.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsHercules.Location = new Point(6, 22);
            btnReduceColorsHercules.Name = "btnReduceColorsHercules";
            btnReduceColorsHercules.Size = new Size(287, 48);
            btnReduceColorsHercules.TabIndex = 17;
            btnReduceColorsHercules.Text = "Process";
            btnReduceColorsHercules.UseVisualStyleBackColor = true;
            btnReduceColorsHercules.Click += btnReduceColorsHercules_Click;
            // 
            // tpMainCbm
            // 
            tpMainCbm.Controls.Add(tabCbm);
            tpMainCbm.Location = new Point(4, 24);
            tpMainCbm.Name = "tpMainCbm";
            tpMainCbm.Padding = new Padding(3);
            tpMainCbm.Size = new Size(311, 491);
            tpMainCbm.TabIndex = 1;
            tpMainCbm.Text = "Cbm";
            tpMainCbm.UseVisualStyleBackColor = true;
            // 
            // tabCbm
            // 
            tabCbm.Controls.Add(tpCbm64);
            tabCbm.Controls.Add(tpCbmAmiga);
            tabCbm.Dock = DockStyle.Fill;
            tabCbm.Location = new Point(3, 3);
            tabCbm.Name = "tabCbm";
            tabCbm.SelectedIndex = 0;
            tabCbm.Size = new Size(305, 485);
            tabCbm.TabIndex = 0;
            // 
            // tpCbm64
            // 
            tpCbm64.Controls.Add(cbC64VideoMode);
            tpCbm64.Controls.Add(lblC64VideoMode);
            tpCbm64.Controls.Add(cbC64Palette);
            tpCbm64.Controls.Add(lblC64Palette);
            tpCbm64.Controls.Add(btnReduceColorsC64v1);
            tpCbm64.Location = new Point(4, 24);
            tpCbm64.Name = "tpCbm64";
            tpCbm64.Padding = new Padding(3);
            tpCbm64.Size = new Size(297, 457);
            tpCbm64.TabIndex = 0;
            tpCbm64.Text = "C64";
            tpCbm64.UseVisualStyleBackColor = true;
            // 
            // cbC64VideoMode
            // 
            cbC64VideoMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbC64VideoMode.FormattingEnabled = true;
            cbC64VideoMode.Location = new Point(98, 22);
            cbC64VideoMode.Name = "cbC64VideoMode";
            cbC64VideoMode.Size = new Size(193, 23);
            cbC64VideoMode.TabIndex = 19;
            // 
            // cbC64Palette
            // 
            cbC64Palette.DropDownStyle = ComboBoxStyle.DropDownList;
            cbC64Palette.FormattingEnabled = true;
            cbC64Palette.Location = new Point(98, 51);
            cbC64Palette.Name = "cbC64Palette";
            cbC64Palette.Size = new Size(193, 23);
            cbC64Palette.TabIndex = 24;
            // 
            // lblC64Palette
            // 
            lblC64Palette.Location = new Point(9, 54);
            lblC64Palette.Name = "lblC64Palette";
            lblC64Palette.Size = new Size(83, 21);
            lblC64Palette.TabIndex = 25;
            lblC64Palette.Text = "Palette";
            // 
            // lblC64VideoMode
            // 
            lblC64VideoMode.Location = new Point(9, 25);
            lblC64VideoMode.Name = "lblC64VideoMode";
            lblC64VideoMode.Size = new Size(83, 21);
            lblC64VideoMode.TabIndex = 23;
            lblC64VideoMode.Text = "Video Mode";
            // 
            // btnReduceColorsC64v1
            // 
            btnReduceColorsC64v1.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsC64v1.Location = new Point(9, 86);
            btnReduceColorsC64v1.Name = "btnReduceColorsC64v1";
            btnReduceColorsC64v1.Size = new Size(282, 48);
            btnReduceColorsC64v1.TabIndex = 18;
            btnReduceColorsC64v1.Text = "Process";
            btnReduceColorsC64v1.UseVisualStyleBackColor = true;
            btnReduceColorsC64v1.Click += btnReduceColorsC64v1_Click;
            // 
            // tpCbmAmiga
            // 
            tpCbmAmiga.Controls.Add(gcHamTransform);
            tpCbmAmiga.Controls.Add(gcScanlineTransform);
            tpCbmAmiga.Location = new Point(4, 24);
            tpCbmAmiga.Name = "tpCbmAmiga";
            tpCbmAmiga.Padding = new Padding(3);
            tpCbmAmiga.Size = new Size(297, 457);
            tpCbmAmiga.TabIndex = 1;
            tpCbmAmiga.Text = "Amiga";
            tpCbmAmiga.UseVisualStyleBackColor = true;
            // 
            // gcHamTransform
            // 
            gcHamTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gcHamTransform.Controls.Add(btnReduceAmiga);
            gcHamTransform.Controls.Add(label8);
            gcHamTransform.Controls.Add(cbAmigaVideoMode);
            gcHamTransform.Location = new Point(10, 214);
            gcHamTransform.Name = "gcHamTransform";
            gcHamTransform.Size = new Size(281, 127);
            gcHamTransform.TabIndex = 27;
            gcHamTransform.TabStop = false;
            gcHamTransform.Text = "Amiga Modes Transform";
            // 
            // btnReduceAmiga
            // 
            btnReduceAmiga.Location = new Point(6, 73);
            btnReduceAmiga.Name = "btnReduceAmiga";
            btnReduceAmiga.Size = new Size(271, 48);
            btnReduceAmiga.TabIndex = 18;
            btnReduceAmiga.Text = "Process";
            btnReduceAmiga.UseVisualStyleBackColor = true;
            btnReduceAmiga.Click += btnReduceHam_Click;
            // 
            // label8
            // 
            label8.Location = new Point(6, 36);
            label8.Name = "label8";
            label8.Size = new Size(83, 21);
            label8.TabIndex = 23;
            label8.Text = "Video Mode";
            // 
            // cbAmigaVideoMode
            // 
            cbAmigaVideoMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbAmigaVideoMode.FormattingEnabled = true;
            cbAmigaVideoMode.Location = new Point(125, 33);
            cbAmigaVideoMode.Name = "cbAmigaVideoMode";
            cbAmigaVideoMode.Size = new Size(101, 23);
            cbAmigaVideoMode.TabIndex = 19;
            // 
            // gcScanlineTransform
            // 
            gcScanlineTransform.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            gcScanlineTransform.Controls.Add(numLinesPerBlock);
            gcScanlineTransform.Controls.Add(label12);
            gcScanlineTransform.Controls.Add(btnReduceColorsScanline);
            gcScanlineTransform.Controls.Add(chkScanlineSharedPal);
            gcScanlineTransform.Controls.Add(label9);
            gcScanlineTransform.Controls.Add(nudScanlineTrainEpochs);
            gcScanlineTransform.Controls.Add(label7);
            gcScanlineTransform.Controls.Add(nudScanlineLineColors);
            gcScanlineTransform.Location = new Point(10, 22);
            gcScanlineTransform.Name = "gcScanlineTransform";
            gcScanlineTransform.Size = new Size(281, 186);
            gcScanlineTransform.TabIndex = 26;
            gcScanlineTransform.TabStop = false;
            gcScanlineTransform.Text = "Scanline for Copper";
            // 
            // numLinesPerBlock
            // 
            numLinesPerBlock.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            numLinesPerBlock.Location = new Point(125, 44);
            numLinesPerBlock.Maximum = new decimal(new int[] { 768, 0, 0, 0 });
            numLinesPerBlock.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numLinesPerBlock.Name = "numLinesPerBlock";
            numLinesPerBlock.Size = new Size(65, 23);
            numLinesPerBlock.TabIndex = 27;
            numLinesPerBlock.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // label12
            // 
            label12.Location = new Point(6, 46);
            label12.Name = "label12";
            label12.Size = new Size(113, 18);
            label12.TabIndex = 26;
            label12.Text = "Lines per block";
            // 
            // btnReduceColorsScanline
            // 
            btnReduceColorsScanline.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsScanline.Location = new Point(6, 132);
            btnReduceColorsScanline.Name = "btnReduceColorsScanline";
            btnReduceColorsScanline.Size = new Size(269, 48);
            btnReduceColorsScanline.TabIndex = 9;
            btnReduceColorsScanline.Text = "Process";
            btnReduceColorsScanline.UseVisualStyleBackColor = true;
            btnReduceColorsScanline.Click += btnReduceColorsScanline_Click;
            // 
            // chkScanlineSharedPal
            // 
            chkScanlineSharedPal.Checked = true;
            chkScanlineSharedPal.CheckState = CheckState.Checked;
            chkScanlineSharedPal.Location = new Point(6, 22);
            chkScanlineSharedPal.Name = "chkScanlineSharedPal";
            chkScanlineSharedPal.Size = new Size(269, 21);
            chkScanlineSharedPal.TabIndex = 24;
            chkScanlineSharedPal.Text = "Use share palette";
            chkScanlineSharedPal.UseVisualStyleBackColor = true;
            // 
            // label9
            // 
            label9.Location = new Point(6, 77);
            label9.Name = "label9";
            label9.Size = new Size(113, 18);
            label9.TabIndex = 25;
            label9.Text = "Max Colors per line";
            // 
            // nudScanlineTrainEpochs
            // 
            nudScanlineTrainEpochs.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            nudScanlineTrainEpochs.Location = new Point(125, 104);
            nudScanlineTrainEpochs.Maximum = new decimal(new int[] { 1000, 0, 0, 0 });
            nudScanlineTrainEpochs.Minimum = new decimal(new int[] { 2, 0, 0, 0 });
            nudScanlineTrainEpochs.Name = "nudScanlineTrainEpochs";
            nudScanlineTrainEpochs.Size = new Size(65, 23);
            nudScanlineTrainEpochs.TabIndex = 21;
            nudScanlineTrainEpochs.Value = new decimal(new int[] { 10, 0, 0, 0 });
            // 
            // label7
            // 
            label7.Location = new Point(6, 106);
            label7.Name = "label7";
            label7.Size = new Size(106, 18);
            label7.TabIndex = 22;
            label7.Text = "Training Epochs";
            // 
            // nudScanlineLineColors
            // 
            nudScanlineLineColors.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            nudScanlineLineColors.Location = new Point(125, 72);
            nudScanlineLineColors.Maximum = new decimal(new int[] { 255, 0, 0, 0 });
            nudScanlineLineColors.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            nudScanlineLineColors.Name = "nudScanlineLineColors";
            nudScanlineLineColors.Size = new Size(65, 23);
            nudScanlineLineColors.TabIndex = 23;
            nudScanlineLineColors.Value = new decimal(new int[] { 8, 0, 0, 0 });
            // 
            // tpMainSinclair
            // 
            tpMainSinclair.Controls.Add(chkZxWhiteHI);
            tpMainSinclair.Controls.Add(label11);
            tpMainSinclair.Controls.Add(cbZxAutotuneMode);
            tpMainSinclair.Controls.Add(cbZxPaletteMode);
            tpMainSinclair.Controls.Add(label10);
            tpMainSinclair.Controls.Add(chkZxDitherImageLo);
            tpMainSinclair.Controls.Add(zxBtnReset);
            tpMainSinclair.Controls.Add(chkZxDitherHI);
            tpMainSinclair.Controls.Add(btnReduceColorsZx);
            tpMainSinclair.Controls.Add(chkZxBlackHI);
            tpMainSinclair.Controls.Add(label1);
            tpMainSinclair.Controls.Add(nudZxColorHI);
            tpMainSinclair.Controls.Add(label4);
            tpMainSinclair.Controls.Add(nudZxColorLO);
            tpMainSinclair.Location = new Point(4, 24);
            tpMainSinclair.Name = "tpMainSinclair";
            tpMainSinclair.Padding = new Padding(3);
            tpMainSinclair.Size = new Size(311, 491);
            tpMainSinclair.TabIndex = 2;
            tpMainSinclair.Text = "Sinclair";
            tpMainSinclair.UseVisualStyleBackColor = true;
            // 
            // chkZxWhiteHI
            // 
            chkZxWhiteHI.AutoSize = true;
            chkZxWhiteHI.Checked = true;
            chkZxWhiteHI.CheckState = CheckState.Checked;
            chkZxWhiteHI.Location = new Point(13, 273);
            chkZxWhiteHI.Name = "chkZxWhiteHI";
            chkZxWhiteHI.Size = new Size(146, 19);
            chkZxWhiteHI.TabIndex = 29;
            chkZxWhiteHI.Text = "Use White in HI palette";
            chkZxWhiteHI.UseVisualStyleBackColor = true;
            // 
            // label11
            // 
            label11.Location = new Point(13, 151);
            label11.Name = "label11";
            label11.Size = new Size(106, 21);
            label11.TabIndex = 28;
            label11.Text = "Autotune Mode";
            // 
            // cbZxAutotuneMode
            // 
            cbZxAutotuneMode.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cbZxAutotuneMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbZxAutotuneMode.FormattingEnabled = true;
            cbZxAutotuneMode.Location = new Point(125, 148);
            cbZxAutotuneMode.Name = "cbZxAutotuneMode";
            cbZxAutotuneMode.Size = new Size(174, 23);
            cbZxAutotuneMode.TabIndex = 27;
            // 
            // cbZxPaletteMode
            // 
            cbZxPaletteMode.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cbZxPaletteMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbZxPaletteMode.FormattingEnabled = true;
            cbZxPaletteMode.Location = new Point(125, 9);
            cbZxPaletteMode.Name = "cbZxPaletteMode";
            cbZxPaletteMode.Size = new Size(174, 23);
            cbZxPaletteMode.TabIndex = 25;
            // 
            // label10
            // 
            label10.Location = new Point(10, 12);
            label10.Name = "label10";
            label10.Size = new Size(83, 21);
            label10.TabIndex = 26;
            label10.Text = "Palette Mode";
            // 
            // chkZxDitherImageLo
            // 
            chkZxDitherImageLo.AutoSize = true;
            chkZxDitherImageLo.Checked = true;
            chkZxDitherImageLo.CheckState = CheckState.Checked;
            chkZxDitherImageLo.Location = new Point(13, 182);
            chkZxDitherImageLo.Name = "chkZxDitherImageLo";
            chkZxDitherImageLo.Size = new Size(112, 19);
            chkZxDitherImageLo.TabIndex = 24;
            chkZxDitherImageLo.Text = "Dither Image LO";
            chkZxDitherImageLo.UseVisualStyleBackColor = true;
            // 
            // zxBtnReset
            // 
            zxBtnReset.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            zxBtnReset.Location = new Point(13, 97);
            zxBtnReset.Name = "zxBtnReset";
            zxBtnReset.Size = new Size(286, 34);
            zxBtnReset.TabIndex = 23;
            zxBtnReset.Text = "Reset Seed Color";
            zxBtnReset.UseVisualStyleBackColor = true;
            zxBtnReset.Click += zxBtnReset_Click;
            // 
            // chkZxDitherHI
            // 
            chkZxDitherHI.AutoSize = true;
            chkZxDitherHI.Checked = true;
            chkZxDitherHI.CheckState = CheckState.Checked;
            chkZxDitherHI.Location = new Point(13, 207);
            chkZxDitherHI.Name = "chkZxDitherHI";
            chkZxDitherHI.Size = new Size(109, 19);
            chkZxDitherHI.TabIndex = 21;
            chkZxDitherHI.Text = "Dither Image HI";
            chkZxDitherHI.UseVisualStyleBackColor = true;
            // 
            // btnReduceColorsZx
            // 
            btnReduceColorsZx.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorsZx.Location = new Point(10, 312);
            btnReduceColorsZx.Name = "btnReduceColorsZx";
            btnReduceColorsZx.Size = new Size(289, 48);
            btnReduceColorsZx.TabIndex = 14;
            btnReduceColorsZx.Text = "Process";
            btnReduceColorsZx.UseVisualStyleBackColor = true;
            btnReduceColorsZx.Click += btnReduceColorsZx_Click;
            // 
            // chkZxBlackHI
            // 
            chkZxBlackHI.AutoSize = true;
            chkZxBlackHI.Checked = true;
            chkZxBlackHI.CheckState = CheckState.Checked;
            chkZxBlackHI.Location = new Point(13, 248);
            chkZxBlackHI.Name = "chkZxBlackHI";
            chkZxBlackHI.Size = new Size(143, 19);
            chkZxBlackHI.TabIndex = 20;
            chkZxBlackHI.Text = "Use Black in HI palette";
            chkZxBlackHI.UseVisualStyleBackColor = true;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(13, 40);
            label1.Name = "label1";
            label1.Size = new Size(51, 15);
            label1.TabIndex = 18;
            label1.Text = "ColorLO";
            // 
            // nudZxColorHI
            // 
            nudZxColorHI.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            nudZxColorHI.Location = new Point(125, 67);
            nudZxColorHI.Maximum = new decimal(new int[] { 255, 0, 0, 0 });
            nudZxColorHI.Name = "nudZxColorHI";
            nudZxColorHI.Size = new Size(101, 23);
            nudZxColorHI.TabIndex = 17;
            nudZxColorHI.Value = new decimal(new int[] { 255, 0, 0, 0 });
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(13, 70);
            label4.Name = "label4";
            label4.Size = new Size(48, 15);
            label4.TabIndex = 19;
            label4.Text = "ColorHI";
            // 
            // nudZxColorLO
            // 
            nudZxColorLO.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            nudZxColorLO.Location = new Point(125, 38);
            nudZxColorLO.Maximum = new decimal(new int[] { 255, 0, 0, 0 });
            nudZxColorLO.Name = "nudZxColorLO";
            nudZxColorLO.Size = new Size(100, 23);
            nudZxColorLO.TabIndex = 16;
            nudZxColorLO.Value = new decimal(new int[] { 160, 0, 0, 0 });
            // 
            // tpMainAmstrad
            // 
            tpMainAmstrad.Controls.Add(cbCpcVideoMode);
            tpMainAmstrad.Controls.Add(lblCpcVideoMode);
            tpMainAmstrad.Controls.Add(btnReduceColorCPC);
            tpMainAmstrad.Location = new Point(4, 24);
            tpMainAmstrad.Name = "tpMainAmstrad";
            tpMainAmstrad.Padding = new Padding(3);
            tpMainAmstrad.Size = new Size(311, 491);
            tpMainAmstrad.TabIndex = 3;
            tpMainAmstrad.Text = "Amstrad";
            tpMainAmstrad.UseVisualStyleBackColor = true;
            // 
            // cbCpcVideoMode
            // 
            cbCpcVideoMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCpcVideoMode.FormattingEnabled = true;
            cbCpcVideoMode.Location = new Point(100, 28);
            cbCpcVideoMode.Name = "cbCpcVideoMode";
            cbCpcVideoMode.Size = new Size(101, 23);
            cbCpcVideoMode.TabIndex = 19;
            // 
            // lblCpcVideoMode
            // 
            lblCpcVideoMode.Location = new Point(11, 31);
            lblCpcVideoMode.Name = "lblCpcVideoMode";
            lblCpcVideoMode.Size = new Size(83, 21);
            lblCpcVideoMode.TabIndex = 23;
            lblCpcVideoMode.Text = "Video Mode";
            // 
            // btnReduceColorCPC
            // 
            btnReduceColorCPC.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnReduceColorCPC.Location = new Point(8, 84);
            btnReduceColorCPC.Name = "btnReduceColorCPC";
            btnReduceColorCPC.Size = new Size(299, 48);
            btnReduceColorCPC.TabIndex = 18;
            btnReduceColorCPC.Text = "Process";
            btnReduceColorCPC.UseVisualStyleBackColor = true;
            btnReduceColorCPC.Click += btnReduceColorCPC_Click;
            // 
            // tpRevEng
            // 
            tpRevEng.AutoScroll = true;
            tpRevEng.Controls.Add(gbBackgroundTiles);
            tpRevEng.Controls.Add(groupBox1);
            tpRevEng.Location = new Point(4, 24);
            tpRevEng.Name = "tpRevEng";
            tpRevEng.Padding = new Padding(3);
            tpRevEng.Size = new Size(311, 491);
            tpRevEng.TabIndex = 5;
            tpRevEng.Text = "R.Eng.";
            tpRevEng.UseVisualStyleBackColor = true;
            // 
            // gbBackgroundTiles
            // 
            gbBackgroundTiles.Controls.Add(lblTileSize);
            gbBackgroundTiles.Controls.Add(numTileW);
            gbBackgroundTiles.Controls.Add(numTileH);
            gbBackgroundTiles.Controls.Add(chkTileFlipX);
            gbBackgroundTiles.Controls.Add(chkTileFlipY);
            gbBackgroundTiles.Controls.Add(chkTileRotate);
            gbBackgroundTiles.Controls.Add(lblTileOffset);
            gbBackgroundTiles.Controls.Add(cbTileOffset);
            gbBackgroundTiles.Controls.Add(lblTileMaxError);
            gbBackgroundTiles.Controls.Add(numTileMaxError);
            gbBackgroundTiles.Controls.Add(btnBackgroundTiles);
            gbBackgroundTiles.Location = new Point(6, 562);
            gbBackgroundTiles.Name = "gbBackgroundTiles";
            gbBackgroundTiles.Size = new Size(301, 160);
            gbBackgroundTiles.TabIndex = 1;
            gbBackgroundTiles.TabStop = false;
            gbBackgroundTiles.Text = "Background Tiles";
            // 
            // lblTileSize
            // 
            lblTileSize.AutoSize = true;
            lblTileSize.Location = new Point(6, 25);
            lblTileSize.Name = "lblTileSize";
            lblTileSize.Size = new Size(50, 15);
            lblTileSize.TabIndex = 0;
            lblTileSize.Text = "Tile W/H";
            // 
            // numTileW
            // 
            numTileW.Location = new Point(103, 22);
            numTileW.Maximum = new decimal(new int[] { 256, 0, 0, 0 });
            numTileW.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numTileW.Name = "numTileW";
            numTileW.Size = new Size(60, 23);
            numTileW.TabIndex = 1;
            numTileW.Value = new decimal(new int[] { 16, 0, 0, 0 });
            // 
            // numTileH
            // 
            numTileH.Location = new Point(169, 22);
            numTileH.Maximum = new decimal(new int[] { 256, 0, 0, 0 });
            numTileH.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numTileH.Name = "numTileH";
            numTileH.Size = new Size(60, 23);
            numTileH.TabIndex = 2;
            numTileH.Value = new decimal(new int[] { 16, 0, 0, 0 });
            // 
            // chkTileFlipX
            // 
            chkTileFlipX.AutoSize = true;
            chkTileFlipX.Checked = true;
            chkTileFlipX.CheckState = CheckState.Checked;
            chkTileFlipX.Location = new Point(10, 53);
            chkTileFlipX.Name = "chkTileFlipX";
            chkTileFlipX.Size = new Size(60, 19);
            chkTileFlipX.TabIndex = 3;
            chkTileFlipX.Text = "Flip X";
            chkTileFlipX.UseVisualStyleBackColor = true;
            // 
            // chkTileFlipY
            // 
            chkTileFlipY.AutoSize = true;
            chkTileFlipY.Checked = true;
            chkTileFlipY.CheckState = CheckState.Checked;
            chkTileFlipY.Location = new Point(80, 53);
            chkTileFlipY.Name = "chkTileFlipY";
            chkTileFlipY.Size = new Size(60, 19);
            chkTileFlipY.TabIndex = 4;
            chkTileFlipY.Text = "Flip Y";
            chkTileFlipY.UseVisualStyleBackColor = true;
            // 
            // chkTileRotate
            // 
            chkTileRotate.AutoSize = true;
            chkTileRotate.Location = new Point(150, 53);
            chkTileRotate.Name = "chkTileRotate";
            chkTileRotate.Size = new Size(65, 19);
            chkTileRotate.TabIndex = 5;
            chkTileRotate.Text = "Rotate";
            chkTileRotate.UseVisualStyleBackColor = true;
            // 
            // lblTileOffset
            // 
            lblTileOffset.AutoSize = true;
            lblTileOffset.Location = new Point(6, 83);
            lblTileOffset.Name = "lblTileOffset";
            lblTileOffset.Size = new Size(39, 15);
            lblTileOffset.TabIndex = 6;
            lblTileOffset.Text = "Offset";
            // 
            // cbTileOffset
            // 
            cbTileOffset.DropDownStyle = ComboBoxStyle.DropDownList;
            cbTileOffset.FormattingEnabled = true;
            cbTileOffset.Location = new Point(103, 80);
            cbTileOffset.Name = "cbTileOffset";
            cbTileOffset.Size = new Size(70, 23);
            cbTileOffset.TabIndex = 7;
            // 
            // lblTileMaxError
            // 
            lblTileMaxError.AutoSize = true;
            lblTileMaxError.Location = new Point(180, 83);
            lblTileMaxError.Name = "lblTileMaxError";
            lblTileMaxError.Size = new Size(54, 15);
            lblTileMaxError.TabIndex = 8;
            lblTileMaxError.Text = "Max error";
            // 
            // numTileMaxError
            // 
            numTileMaxError.Location = new Point(240, 80);
            numTileMaxError.Maximum = new decimal(new int[] { 4096, 0, 0, 0 });
            numTileMaxError.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            numTileMaxError.Name = "numTileMaxError";
            numTileMaxError.Size = new Size(50, 23);
            numTileMaxError.TabIndex = 9;
            numTileMaxError.Value = new decimal(new int[] { 0, 0, 0, 0 });
            // 
            // btnBackgroundTiles
            // 
            btnBackgroundTiles.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnBackgroundTiles.Location = new Point(10, 112);
            btnBackgroundTiles.Name = "btnBackgroundTiles";
            btnBackgroundTiles.Size = new Size(285, 38);
            btnBackgroundTiles.TabIndex = 10;
            btnBackgroundTiles.Text = "Background Tiles";
            btnBackgroundTiles.UseVisualStyleBackColor = true;
            btnBackgroundTiles.Click += btnBackgroundTiles_Click;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(chkBlobInvertSelection);
            groupBox1.Controls.Add(chkBlobPacked);
            groupBox1.Controls.Add(btnBlobRepack);
            groupBox1.Controls.Add(btnFrameParts);
            groupBox1.Controls.Add(lblPartsMinSize);
            groupBox1.Controls.Add(numPartsMinH);
            groupBox1.Controls.Add(numPartsMinW);
            groupBox1.Controls.Add(btnBlobSaveFrames);
            groupBox1.Controls.Add(label21);
            groupBox1.Controls.Add(btnProcessBlob);
            groupBox1.Controls.Add(cbBlobConnectionMode);
            groupBox1.Controls.Add(numBlobMaxA);
            groupBox1.Controls.Add(numBlobMaxH);
            groupBox1.Controls.Add(numBlobMaxW);
            groupBox1.Controls.Add(numBlobMinH);
            groupBox1.Controls.Add(numBlobMinA);
            groupBox1.Controls.Add(numBlobMinW);
            groupBox1.Controls.Add(numBlobThreshold);
            groupBox1.Controls.Add(label20);
            groupBox1.Controls.Add(label19);
            groupBox1.Controls.Add(label18);
            groupBox1.Controls.Add(label17);
            groupBox1.Controls.Add(label16);
            groupBox1.Controls.Add(label15);
            groupBox1.Controls.Add(label14);
            groupBox1.Controls.Add(label13);
            groupBox1.Location = new Point(6, 3);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(301, 553);
            groupBox1.TabIndex = 0;
            groupBox1.TabStop = false;
            groupBox1.Text = "Blob Analisys";
            // 
            // chkBlobInvertSelection
            // 
            chkBlobInvertSelection.AutoSize = true;
            chkBlobInvertSelection.Location = new Point(103, 130);
            chkBlobInvertSelection.Name = "chkBlobInvertSelection";
            chkBlobInvertSelection.Size = new Size(134, 19);
            chkBlobInvertSelection.TabIndex = 22;
            chkBlobInvertSelection.Text = "Invert Blob Selection";
            chkBlobInvertSelection.UseVisualStyleBackColor = true;
            // 
            // btnBlobRepack
            // 
            btnBlobRepack.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnBlobRepack.Location = new Point(103, 468);
            btnBlobRepack.Name = "btnBlobRepack";
            btnBlobRepack.Size = new Size(192, 38);
            btnBlobRepack.TabIndex = 20;
            btnBlobRepack.Text = "Repack Blobs";
            btnBlobRepack.UseVisualStyleBackColor = true;
            btnBlobRepack.Click += btnBlobRepack_Click;
            // 
            // btnFrameParts
            // 
            btnFrameParts.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnFrameParts.Location = new Point(158, 510);
            btnFrameParts.Name = "btnFrameParts";
            btnFrameParts.Size = new Size(137, 38);
            btnFrameParts.TabIndex = 24;
            btnFrameParts.Text = "Frame Parts";
            btnFrameParts.UseVisualStyleBackColor = true;
            btnFrameParts.Click += btnFrameParts_Click;
            // 
            // lblPartsMinSize
            // 
            lblPartsMinSize.AutoSize = true;
            lblPartsMinSize.Location = new Point(6, 520);
            lblPartsMinSize.Name = "lblPartsMinSize";
            lblPartsMinSize.Size = new Size(50, 15);
            lblPartsMinSize.TabIndex = 25;
            lblPartsMinSize.Text = "Min H/W";
            // 
            // numPartsMinH
            // 
            numPartsMinH.Location = new Point(60, 517);
            numPartsMinH.Maximum = new decimal(new int[] { 512, 0, 0, 0 });
            numPartsMinH.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numPartsMinH.Name = "numPartsMinH";
            numPartsMinH.Size = new Size(45, 23);
            numPartsMinH.TabIndex = 26;
            numPartsMinH.Value = new decimal(new int[] { 8, 0, 0, 0 });
            // 
            // numPartsMinW
            // 
            numPartsMinW.Location = new Point(108, 517);
            numPartsMinW.Maximum = new decimal(new int[] { 512, 0, 0, 0 });
            numPartsMinW.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            numPartsMinW.Name = "numPartsMinW";
            numPartsMinW.Size = new Size(45, 23);
            numPartsMinW.TabIndex = 27;
            numPartsMinW.Value = new decimal(new int[] { 8, 0, 0, 0 });
            // 
            // chkBlobPacked
            // 
            chkBlobPacked.AutoSize = true;
            chkBlobPacked.Location = new Point(10, 478);
            chkBlobPacked.Name = "chkBlobPacked";
            chkBlobPacked.Size = new Size(64, 19);
            chkBlobPacked.TabIndex = 23;
            chkBlobPacked.Text = "Packed";
            chkBlobPacked.UseVisualStyleBackColor = true;
            // 
            // btnBlobSaveFrames
            // 
            btnBlobSaveFrames.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnBlobSaveFrames.Location = new Point(10, 426);
            btnBlobSaveFrames.Name = "btnBlobSaveFrames";
            btnBlobSaveFrames.Size = new Size(285, 38);
            btnBlobSaveFrames.TabIndex = 19;
            btnBlobSaveFrames.Text = "Save Blobs";
            btnBlobSaveFrames.UseVisualStyleBackColor = true;
            btnBlobSaveFrames.Click += btnBlobSaveFrames_Click;
            // 
            // label21
            // 
            label21.AutoSize = true;
            label21.Location = new Point(6, 69);
            label21.Name = "label21";
            label21.Size = new Size(69, 15);
            label21.TabIndex = 18;
            label21.Text = "Connection";
            // 
            // btnProcessBlob
            // 
            btnProcessBlob.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnProcessBlob.Location = new Point(10, 384);
            btnProcessBlob.Name = "btnProcessBlob";
            btnProcessBlob.Size = new Size(285, 38);
            btnProcessBlob.TabIndex = 17;
            btnProcessBlob.Text = "Process";
            btnProcessBlob.UseVisualStyleBackColor = true;
            btnProcessBlob.Click += btnProcessBlob_Click;
            // 
            // cbBlobConnectionMode
            // 
            cbBlobConnectionMode.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cbBlobConnectionMode.FormattingEnabled = true;
            cbBlobConnectionMode.Location = new Point(103, 66);
            cbBlobConnectionMode.Name = "cbBlobConnectionMode";
            cbBlobConnectionMode.Size = new Size(185, 23);
            cbBlobConnectionMode.TabIndex = 16;
            // 
            // numBlobMaxA
            // 
            numBlobMaxA.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMaxA.Location = new Point(103, 345);
            numBlobMaxA.Maximum = new decimal(new int[] { 1000000000, 0, 0, 0 });
            numBlobMaxA.Name = "numBlobMaxA";
            numBlobMaxA.Size = new Size(185, 23);
            numBlobMaxA.TabIndex = 15;
            // 
            // numBlobMaxH
            // 
            numBlobMaxH.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMaxH.Location = new Point(103, 308);
            numBlobMaxH.Maximum = new decimal(new int[] { 2048, 0, 0, 0 });
            numBlobMaxH.Name = "numBlobMaxH";
            numBlobMaxH.Size = new Size(185, 23);
            numBlobMaxH.TabIndex = 14;
            // 
            // numBlobMaxW
            // 
            numBlobMaxW.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMaxW.Location = new Point(103, 272);
            numBlobMaxW.Maximum = new decimal(new int[] { 2048, 0, 0, 0 });
            numBlobMaxW.Name = "numBlobMaxW";
            numBlobMaxW.Size = new Size(185, 23);
            numBlobMaxW.TabIndex = 13;
            // 
            // numBlobMinH
            // 
            numBlobMinH.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMinH.Location = new Point(103, 197);
            numBlobMinH.Maximum = new decimal(new int[] { 2048, 0, 0, 0 });
            numBlobMinH.Name = "numBlobMinH";
            numBlobMinH.Size = new Size(185, 23);
            numBlobMinH.TabIndex = 11;
            numBlobMinH.Value = new decimal(new int[] { 4, 0, 0, 0 });
            // 
            // numBlobMinA
            // 
            numBlobMinA.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMinA.Location = new Point(103, 234);
            numBlobMinA.Maximum = new decimal(new int[] { 1000000000, 0, 0, 0 });
            numBlobMinA.Name = "numBlobMinA";
            numBlobMinA.Size = new Size(185, 23);
            numBlobMinA.TabIndex = 10;
            numBlobMinA.Value = new decimal(new int[] { 25, 0, 0, 0 });
            // 
            // numBlobMinW
            // 
            numBlobMinW.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobMinW.Location = new Point(103, 163);
            numBlobMinW.Maximum = new decimal(new int[] { 2048, 0, 0, 0 });
            numBlobMinW.Name = "numBlobMinW";
            numBlobMinW.Size = new Size(185, 23);
            numBlobMinW.TabIndex = 9;
            numBlobMinW.Value = new decimal(new int[] { 4, 0, 0, 0 });
            // 
            // numBlobThreshold
            // 
            numBlobThreshold.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            numBlobThreshold.Location = new Point(103, 95);
            numBlobThreshold.Name = "numBlobThreshold";
            numBlobThreshold.Size = new Size(185, 23);
            numBlobThreshold.TabIndex = 8;
            // 
            // label20
            // 
            label20.AutoSize = true;
            label20.Location = new Point(6, 347);
            label20.Name = "label20";
            label20.Size = new Size(53, 15);
            label20.TabIndex = 7;
            label20.Text = "MaxArea";
            // 
            // label19
            // 
            label19.AutoSize = true;
            label19.Location = new Point(6, 199);
            label19.Name = "label19";
            label19.Size = new Size(64, 15);
            label19.TabIndex = 6;
            label19.Text = "MinHeight";
            // 
            // label18
            // 
            label18.AutoSize = true;
            label18.Location = new Point(6, 310);
            label18.Name = "label18";
            label18.Size = new Size(65, 15);
            label18.TabIndex = 5;
            label18.Text = "MaxHeight";
            // 
            // label17
            // 
            label17.AutoSize = true;
            label17.Location = new Point(7, 236);
            label17.Name = "label17";
            label17.Size = new Size(52, 15);
            label17.TabIndex = 4;
            label17.Text = "MinArea";
            // 
            // label16
            // 
            label16.AutoSize = true;
            label16.Location = new Point(6, 274);
            label16.Name = "label16";
            label16.Size = new Size(61, 15);
            label16.TabIndex = 3;
            label16.Text = "MaxWidth";
            // 
            // label15
            // 
            label15.AutoSize = true;
            label15.Location = new Point(6, 163);
            label15.Name = "label15";
            label15.Size = new Size(60, 15);
            label15.TabIndex = 2;
            label15.Text = "MinWidth";
            // 
            // label14
            // 
            label14.AutoSize = true;
            label14.Location = new Point(6, 97);
            label14.Name = "label14";
            label14.Size = new Size(85, 15);
            label14.TabIndex = 1;
            label14.Text = "RGB Threshold";
            // 
            // label13
            // 
            label13.Location = new Point(10, 26);
            label13.Name = "label13";
            label13.Size = new Size(283, 47);
            label13.TabIndex = 0;
            label13.Text = "Uniform color background input image must be accomplisched before processing";
            // 
            // splitMainB_C
            // 
            splitMainB_C.Dock = DockStyle.Fill;
            splitMainB_C.Location = new Point(0, 0);
            splitMainB_C.Name = "splitMainB_C";
            // 
            // splitMainB_C.Panel1
            // 
            splitMainB_C.Panel1.Controls.Add(layoutRender);
            // 
            // splitMainB_C.Panel2
            // 
            splitMainB_C.Panel2.Controls.Add(splitProcessing);
            splitMainB_C.Size = new Size(793, 753);
            splitMainB_C.SplitterDistance = 515;
            splitMainB_C.TabIndex = 0;
            splitMainB_C.SplitterMoving += splitMainB_C_SplitterMoving;
            splitMainB_C.SplitterMoved += splitMainB_C_SplitterMoved;
            // 
            // layoutRender
            // 
            layoutRender.ColumnCount = 1;
            layoutRender.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layoutRender.Controls.Add(tsShapes, 0, 0);
            layoutRender.Controls.Add(splitRenderLayout, 0, 1);
            layoutRender.Controls.Add(ssImageData, 0, 2);
            layoutRender.Dock = DockStyle.Fill;
            layoutRender.Location = new Point(0, 0);
            layoutRender.Name = "layoutRender";
            layoutRender.RowCount = 3;
            layoutRender.RowStyles.Add(new RowStyle(SizeType.Absolute, 27F));
            layoutRender.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layoutRender.RowStyles.Add(new RowStyle(SizeType.Absolute, 25F));
            layoutRender.Size = new Size(515, 753);
            layoutRender.TabIndex = 5;
            // 
            // tsShapes
            // 
            tsShapes.Dock = DockStyle.Fill;
            tsShapes.GripStyle = ToolStripGripStyle.Hidden;
            tsShapes.Items.AddRange(new ToolStripItem[] { tsbShapeFreehand, tsbShapeRectangle, tsbShapeEllipse, tsbShapePolygon, tssShapes, tsbShapeReset, tsbShapeExtract });
            tsShapes.Location = new Point(0, 0);
            tsShapes.Name = "tsShapes";
            tsShapes.Size = new Size(515, 27);
            tsShapes.TabIndex = 2;
            tsShapes.Text = "Shapes";
            // 
            // tsbShapeRectangle
            // 
            tsbShapeRectangle.CheckOnClick = true;
            tsbShapeRectangle.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapeRectangle.Name = "tsbShapeRectangle";
            tsbShapeRectangle.Text = "Rectangle";
            tsbShapeRectangle.ToolTipText = "Left button: drag to draw a rectangular ROI";
            // 
            // tsbShapeEllipse
            // 
            tsbShapeEllipse.CheckOnClick = true;
            tsbShapeEllipse.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapeEllipse.Name = "tsbShapeEllipse";
            tsbShapeEllipse.Text = "Ellipse";
            tsbShapeEllipse.ToolTipText = "Left button: drag to draw an elliptic ROI";
            // 
            // tsbShapePolygon
            // 
            tsbShapePolygon.CheckOnClick = true;
            tsbShapePolygon.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapePolygon.Name = "tsbShapePolygon";
            tsbShapePolygon.Text = "Polygon";
            tsbShapePolygon.ToolTipText = "Left button: click to add vertices, double click or click the first vertex to close";
            // 
            // tsbShapeFreehand
            // 
            tsbShapeFreehand.CheckOnClick = true;
            tsbShapeFreehand.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapeFreehand.Name = "tsbShapeFreehand";
            tsbShapeFreehand.Text = "Freehand";
            tsbShapeFreehand.ToolTipText = "Left button: drag to draw a free hand ROI";
            // 
            // tssShapes
            // 
            tssShapes.Name = "tssShapes";
            // 
            // tsbShapeReset
            // 
            tsbShapeReset.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapeReset.Name = "tsbShapeReset";
            tsbShapeReset.Text = "Reset Shape";
            tsbShapeReset.ToolTipText = "Remove the ROI";
            // 
            // tsbShapeExtract
            // 
            tsbShapeExtract.DisplayStyle = ToolStripItemDisplayStyle.Image;
            tsbShapeExtract.Name = "tsbShapeExtract";
            tsbShapeExtract.Text = "Extract Shape";
            tsbShapeExtract.ToolTipText = "Open the ROI of the source image in a new tab";
            // 
            // ssImageData
            // 
            ssImageData.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            ssImageData.Dock = DockStyle.None;
            ssImageData.Items.AddRange(new ToolStripItem[] { tsLayout, tsImageLabel, tsImageCoord, tsMouseLabel, tsMouseCoord, tsColorLabel, tsColorData, tsShapeLabel, tsShapeSize, tsProgressLabel, tsProcessingProgress });
            ssImageData.Location = new Point(0, 728);
            ssImageData.Name = "ssImageData";
            ssImageData.Size = new Size(515, 22);
            ssImageData.TabIndex = 1;
            ssImageData.Text = "statusStrip1";
            // 
            // tsLayout
            // 
            tsLayout.DisplayStyle = ToolStripItemDisplayStyle.Text;
            tsLayout.DropDownItems.AddRange(new ToolStripItem[] { horizontalToolStripMenuItem, verticalToolStripMenuItem });
            tsLayout.Image = (Image)resources.GetObject("tsLayout.Image");
            tsLayout.ImageTransparentColor = System.Drawing.Color.Magenta;
            tsLayout.Name = "tsLayout";
            tsLayout.Size = new Size(88, 20);
            tsLayout.Text = "Panel Layout";
            // 
            // horizontalToolStripMenuItem
            // 
            horizontalToolStripMenuItem.Name = "horizontalToolStripMenuItem";
            horizontalToolStripMenuItem.Size = new Size(129, 22);
            horizontalToolStripMenuItem.Text = "Horizontal";
            horizontalToolStripMenuItem.Click += horizontalToolStripMenuItem_Click;
            // 
            // verticalToolStripMenuItem
            // 
            verticalToolStripMenuItem.Checked = true;
            verticalToolStripMenuItem.CheckState = CheckState.Checked;
            verticalToolStripMenuItem.Name = "verticalToolStripMenuItem";
            verticalToolStripMenuItem.Size = new Size(129, 22);
            verticalToolStripMenuItem.Text = "Vertical";
            verticalToolStripMenuItem.Click += verticalToolStripMenuItem_Click;
            // 
            // tsImageLabel
            // 
            tsImageLabel.Name = "tsImageLabel";
            tsImageLabel.Size = new Size(81, 17);
            tsImageLabel.Text = "Image Coords";
            // 
            // tsImageCoord
            // 
            tsImageCoord.AutoSize = false;
            tsImageCoord.Name = "tsImageCoord";
            tsImageCoord.Size = new Size(80, 17);
            tsImageCoord.Text = "(:)";
            // 
            // tsMouseLabel
            // 
            tsMouseLabel.Name = "tsMouseLabel";
            tsMouseLabel.Size = new Size(88, 17);
            tsMouseLabel.Text = "Control Coords";
            // 
            // tsMouseCoord
            // 
            tsMouseCoord.AutoSize = false;
            tsMouseCoord.Name = "tsMouseCoord";
            tsMouseCoord.Size = new Size(80, 17);
            tsMouseCoord.Text = "(:)";
            // 
            // tsColorLabel
            // 
            tsColorLabel.Name = "tsColorLabel";
            tsColorLabel.Size = new Size(36, 17);
            tsColorLabel.Text = "Color";
            // 
            // tsColorData
            // 
            tsColorData.AutoSize = false;
            tsColorData.BackColor = System.Drawing.Color.Black;
            tsColorData.Name = "tsColorData";
            tsColorData.Size = new Size(22, 17);
            // 
            // tsShapeLabel
            // 
            tsShapeLabel.Name = "tsShapeLabel";
            tsShapeLabel.Size = new Size(27, 17);
            tsShapeLabel.Text = "ROI";
            // 
            // tsShapeSize
            // 
            tsShapeSize.AutoSize = false;
            tsShapeSize.Name = "tsShapeSize";
            tsShapeSize.Size = new Size(70, 17);
            tsShapeSize.Text = "-";
            tsShapeSize.ToolTipText = "Size of the region of interest, in image pixels";
            // 
            // tsProgressLabel
            // 
            tsProgressLabel.Name = "tsProgressLabel";
            tsProgressLabel.Size = new Size(52, 15);
            tsProgressLabel.Text = "Progress";
            // 
            // tsProcessingProgress
            // 
            tsProcessingProgress.Name = "tsProcessingProgress";
            tsProcessingProgress.Size = new Size(100, 16);
            // 
            // splitRenderLayout
            // 
            splitRenderLayout.Dock = DockStyle.Fill;
            splitRenderLayout.Location = new Point(3, 3);
            splitRenderLayout.Name = "splitRenderLayout";
            // 
            // splitRenderLayout.Panel1
            // 
            splitRenderLayout.Panel1.Controls.Add(gbImageSource);
            // 
            // splitRenderLayout.Panel2
            // 
            splitRenderLayout.Panel2.Controls.Add(gbImageProcessed);
            splitRenderLayout.Size = new Size(509, 722);
            splitRenderLayout.SplitterDistance = 260;
            splitRenderLayout.TabIndex = 0;
            // 
            // gbImageSource
            // 
            gbImageSource.Controls.Add(pictureBoxSrc);
            gbImageSource.Dock = DockStyle.Fill;
            gbImageSource.Location = new Point(0, 0);
            gbImageSource.Margin = new Padding(0);
            gbImageSource.Name = "gbImageSource";
            gbImageSource.Padding = new Padding(0);
            gbImageSource.Size = new Size(260, 722);
            gbImageSource.TabIndex = 0;
            gbImageSource.TabStop = false;
            gbImageSource.Text = "Source Image";
            // 
            // pictureBoxSrc
            // 
            pictureBoxSrc.BackColor = System.Drawing.Color.Black;
            pictureBoxSrc.Dock = DockStyle.Fill;
            pictureBoxSrc.Location = new Point(0, 16);
            pictureBoxSrc.Margin = new Padding(0);
            pictureBoxSrc.Name = "pictureBoxSrc";
            pictureBoxSrc.Size = new Size(260, 706);
            pictureBoxSrc.TabIndex = 0;
            pictureBoxSrc.TabStop = false;
            // 
            // gbImageProcessed
            // 
            gbImageProcessed.Controls.Add(pictureBoxProc);
            gbImageProcessed.Dock = DockStyle.Fill;
            gbImageProcessed.Location = new Point(0, 0);
            gbImageProcessed.Margin = new Padding(0);
            gbImageProcessed.Name = "gbImageProcessed";
            gbImageProcessed.Padding = new Padding(0);
            gbImageProcessed.Size = new Size(245, 722);
            gbImageProcessed.TabIndex = 0;
            gbImageProcessed.TabStop = false;
            gbImageProcessed.Text = "Processed Image";
            // 
            // pictureBoxProc
            // 
            pictureBoxProc.BackColor = System.Drawing.Color.Black;
            pictureBoxProc.Dock = DockStyle.Fill;
            pictureBoxProc.Location = new Point(0, 16);
            pictureBoxProc.Margin = new Padding(0);
            pictureBoxProc.Name = "pictureBoxProc";
            pictureBoxProc.Size = new Size(245, 706);
            pictureBoxProc.TabIndex = 0;
            pictureBoxProc.TabStop = false;
            // 
            // splitProcessing
            // 
            splitProcessing.Dock = DockStyle.Fill;
            splitProcessing.Location = new Point(0, 0);
            splitProcessing.Name = "splitProcessing";
            splitProcessing.Orientation = Orientation.Horizontal;
            // 
            // splitProcessing.Panel1
            // 
            splitProcessing.Panel1.Controls.Add(gbColorProcessor);
            // 
            // splitProcessing.Panel2
            // 
            splitProcessing.Panel2.Controls.Add(gbConfig);
            splitProcessing.Size = new Size(274, 753);
            splitProcessing.SplitterDistance = 376;
            splitProcessing.TabIndex = 2;
            // 
            // gbColorProcessor
            // 
            gbColorProcessor.Controls.Add(tlpOutput);
            gbColorProcessor.Dock = DockStyle.Fill;
            gbColorProcessor.Location = new Point(0, 0);
            gbColorProcessor.Name = "gbColorProcessor";
            gbColorProcessor.Size = new Size(274, 376);
            gbColorProcessor.TabIndex = 0;
            gbColorProcessor.TabStop = false;
            gbColorProcessor.Text = "Results";
            // 
            // tlpOutput
            // 
            tlpOutput.ColumnCount = 1;
            tlpOutput.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
            tlpOutput.Controls.Add(pgColorProcessor, 0, 0);
            tlpOutput.Controls.Add(palViewerOutput, 0, 1);
            tlpOutput.Dock = DockStyle.Fill;
            tlpOutput.Location = new Point(3, 19);
            tlpOutput.Name = "tlpOutput";
            tlpOutput.RowCount = 2;
            tlpOutput.RowStyles.Add(new RowStyle(SizeType.Percent, 28.0898876F));
            tlpOutput.RowStyles.Add(new RowStyle(SizeType.Absolute, 80F));
            tlpOutput.Size = new Size(268, 354);
            tlpOutput.TabIndex = 0;
            // 
            // pgColorProcessor
            // 
            pgColorProcessor.BackColor = SystemColors.Control;
            pgColorProcessor.Dock = DockStyle.Fill;
            pgColorProcessor.Location = new Point(3, 3);
            pgColorProcessor.Name = "pgColorProcessor";
            pgColorProcessor.Size = new Size(262, 268);
            pgColorProcessor.TabIndex = 0;
            // 
            // palViewerOutput
            // 
            palViewerOutput.BackColor = System.Drawing.Color.Black;
            palViewerOutput.BorderStyle = BorderStyle.FixedSingle;
            palViewerOutput.Dock = DockStyle.Fill;
            palViewerOutput.Location = new Point(3, 277);
            palViewerOutput.Name = "palViewerOutput";
            palViewerOutput.Padding = new Padding(3);
            palViewerOutput.Size = new Size(262, 74);
            palViewerOutput.TabIndex = 18;
            // 
            // gbConfig
            // 
            gbConfig.Controls.Add(pgColorProcessorConfig);
            gbConfig.Dock = DockStyle.Fill;
            gbConfig.Location = new Point(0, 0);
            gbConfig.Name = "gbConfig";
            gbConfig.Size = new Size(274, 373);
            gbConfig.TabIndex = 1;
            gbConfig.TabStop = false;
            gbConfig.Text = "Configuration-Debug";
            // 
            // pgColorProcessorConfig
            // 
            pgColorProcessorConfig.BackColor = SystemColors.Control;
            pgColorProcessorConfig.Dock = DockStyle.Fill;
            pgColorProcessorConfig.Location = new Point(3, 19);
            pgColorProcessorConfig.Name = "pgColorProcessorConfig";
            pgColorProcessorConfig.Size = new Size(268, 351);
            pgColorProcessorConfig.TabIndex = 0;
            // 
            // bitmapRenderSource
            // 
            bitmapRenderSource.Control = pictureBoxSrc;
            bitmapRenderSource.ImageZoomMode = Components.BitmapRender.EnumZoom.Zoom1;
            bitmapRenderSource.MouseMove += bitmapRenderSource_MouseMove;
            // 
            // bitmapRenderDest
            // 
            bitmapRenderDest.Control = pictureBoxProc;
            bitmapRenderDest.ImageZoomMode = Components.BitmapRender.EnumZoom.Zoom1;
            // 
            // ColorAnalyzer
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Controls.Add(splitMainA_BC);
            Name = "ColorAnalyzer";
            Size = new Size(1134, 753);
            splitMainA_BC.Panel1.ResumeLayout(false);
            splitMainA_BC.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMainA_BC).EndInit();
            splitMainA_BC.ResumeLayout(false);
            layoutInput.ResumeLayout(false);
            gbSetup.ResumeLayout(false);
            layoutConfig.ResumeLayout(false);
            panelSelectColors.ResumeLayout(false);
            panelSelectColors.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudDitheringStrenght).EndInit();
            ((System.ComponentModel.ISupportInitialize)tbDitherStrenght).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudColorsWanted).EndInit();
            panelDithering.ResumeLayout(false);
            panelDithering.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)pbBkgColor).EndInit();
            tabControlMain.ResumeLayout(false);
            tpMainGeneric.ResumeLayout(false);
            gbHsvTransform.ResumeLayout(false);
            gbHsvTransform.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudHue).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudBright).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudSat).EndInit();
            gbClusteringTransform.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)nudClusterLoop).EndInit();
            gbMeanTransform.ResumeLayout(false);
            tpMainIndexed.ResumeLayout(false);
            gbVgaTransform.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)nudAsciiDiffusion).EndInit();
            gbAsciiTransform.ResumeLayout(false);
            gbAsciiTransform.PerformLayout();
            gbEgaTransform.ResumeLayout(false);
            gbCgaTransform.ResumeLayout(false);
            gbCgaTransform.PerformLayout();
            gbHerculeTransform.ResumeLayout(false);
            tpMainCbm.ResumeLayout(false);
            tabCbm.ResumeLayout(false);
            tpCbm64.ResumeLayout(false);
            tpCbmAmiga.ResumeLayout(false);
            gcHamTransform.ResumeLayout(false);
            gcScanlineTransform.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)numLinesPerBlock).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudScanlineTrainEpochs).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudScanlineLineColors).EndInit();
            tpMainSinclair.ResumeLayout(false);
            tpMainSinclair.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudZxColorHI).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudZxColorLO).EndInit();
            tpMainAmstrad.ResumeLayout(false);
            tpRevEng.ResumeLayout(false);
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            gbBackgroundTiles.ResumeLayout(false);
            gbBackgroundTiles.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)numTileW).EndInit();
            ((System.ComponentModel.ISupportInitialize)numTileH).EndInit();
            ((System.ComponentModel.ISupportInitialize)numTileMaxError).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxA).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxH).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMaxW).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinH).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinA).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobMinW).EndInit();
            ((System.ComponentModel.ISupportInitialize)numPartsMinH).EndInit();
            ((System.ComponentModel.ISupportInitialize)numPartsMinW).EndInit();
            ((System.ComponentModel.ISupportInitialize)numBlobThreshold).EndInit();
            splitMainB_C.Panel1.ResumeLayout(false);
            splitMainB_C.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMainB_C).EndInit();
            splitMainB_C.ResumeLayout(false);
            tsShapes.ResumeLayout(false);
            tsShapes.PerformLayout();
            layoutRender.ResumeLayout(false);
            layoutRender.PerformLayout();
            ssImageData.ResumeLayout(false);
            ssImageData.PerformLayout();
            splitRenderLayout.Panel1.ResumeLayout(false);
            splitRenderLayout.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitRenderLayout).EndInit();
            splitRenderLayout.ResumeLayout(false);
            gbImageSource.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)pictureBoxSrc).EndInit();
            gbImageProcessed.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)pictureBoxProc).EndInit();
            splitProcessing.Panel1.ResumeLayout(false);
            splitProcessing.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitProcessing).EndInit();
            splitProcessing.ResumeLayout(false);
            gbColorProcessor.ResumeLayout(false);
            tlpOutput.ResumeLayout(false);
            gbConfig.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
        private SplitContainer splitMainA_BC;
        private PictureBox pictureBoxSrc;
        private Components.BitmapRender bitmapRenderSource;
        private Components.ColorTransformManager colorManager;
        private SplitContainer splitRenderLayout;
        private PictureBox pictureBoxProc;
        private Components.BitmapRender bitmapRenderDest;
        private TableLayoutPanel layoutConfig;
        private Panel panelSelectColors;
        private NumericUpDown nudColorsWanted;
        private Label label2;
        private Label label3;
        private Panel panelDithering;
        private NumericUpDown nudDitheringStrenght;
        private TrackBar tbDitherStrenght;
        private Label label5;
        private StatusStrip ssImageData;
        private ToolStripStatusLabel tsImageLabel;
        private ToolStripStatusLabel tsImageCoord;
        private ToolStripStatusLabel tsMouseLabel;
        private ToolStripStatusLabel tsMouseCoord;
        private ToolStripStatusLabel tsColorLabel;
        private ToolStripStatusLabel tsColorData;
        private ToolStripStatusLabel tsShapeLabel;
        private ToolStripStatusLabel tsShapeSize;
        private CheckBox chkShowTileBorders;
        private SplitContainer splitMainB_C;
        private GroupBox gbSetup;
        private TableLayoutPanel layoutInput;
        private TableLayoutPanel layoutProcessing;
        private GroupBox gbColorProcessor;
        private PropertyGrid pgColorProcessor;
        private GroupBox gbConfig;
        private PropertyGrid pgColorProcessorConfig;
        private TableLayoutPanel layoutRender;
        private ToolStrip tsShapes;
        private ToolStripButton tsbShapeRectangle;
        private ToolStripButton tsbShapeEllipse;
        private ToolStripButton tsbShapePolygon;
        private ToolStripButton tsbShapeFreehand;
        private ToolStripSeparator tssShapes;
        private ToolStripButton tsbShapeReset;
        private ToolStripButton tsbShapeExtract;
        private TabControl tabControlMain;
        private TabPage tpMainGeneric;
        private NumericUpDown nudBright;
        private NumericUpDown nudHue;
        private Label lblBright;
        private Label lblHue;
        private NumericUpDown nudSat;
        private Label label6;
        private Label lblSat;
        private Button btnReduceColorCluster;
        private NumericUpDown nudClusterLoop;
        private Button btnReduceColors;
        private Button btnChromaAdapt;
        private TabPage tpMainIndexed;
        private Button btnReduceColorsEga;
        private TabPage tpMainCbm;
        private TabControl tabCbm;
        private TabPage tpCbm64;
        private ComboBox cbC64VideoMode;
        private ComboBox cbC64Palette;
        private Label lblC64Palette;
        private Label lblC64VideoMode;
        private Button btnReduceColorsC64v1;
        private TabPage tpCbmAmiga;
        private Button btnReduceAmiga;
        private ComboBox cbAmigaVideoMode;
        private Label label8;
        private Label label9;
        private NumericUpDown nudScanlineTrainEpochs;
        private NumericUpDown nudScanlineLineColors;
        private Label label7;
        private CheckBox chkScanlineSharedPal;
        private Button btnReduceColorsScanline;
        private TabPage tpMainSinclair;
        private Label label11;
        private ComboBox cbZxAutotuneMode;
        private ComboBox cbZxPaletteMode;
        private Label label10;
        private CheckBox chkZxDitherImageLo;
        private Button zxBtnReset;
        private CheckBox chkZxDitherHI;
        private Button btnReduceColorsZx;
        private CheckBox chkZxBlackHI;
        private Label label1;
        private NumericUpDown nudZxColorHI;
        private Label label4;
        private NumericUpDown nudZxColorLO;
        private TabPage tpMainAmstrad;
        private ComboBox cbCpcVideoMode;
        private Label lblCpcVideoMode;
        private Button btnReduceColorCPC;
        private GroupBox gbImageSource;
        private GroupBox gbImageProcessed;
        private ToolStripStatusLabel tsProgressLabel;
        private ToolStripProgressBar tsProcessingProgress;
        private ToolStripDropDownButton tsLayout;
        private ToolStripMenuItem horizontalToolStripMenuItem;
        private ToolStripMenuItem verticalToolStripMenuItem;
        private GroupBox gbClusteringTransform;
        private GroupBox gbMeanTransform;
        private GroupBox gbHsvTransform;
        private GroupBox gbVgaTransform;
        private GroupBox gbAsciiTransform;
        private Label lblAsciiPalette;
        private ComboBox cbAsciiPalette;
        private Label lblAsciiMetric;
        private ComboBox cbAsciiMetric;
        private Label lblAsciiDiffusion;
        private NumericUpDown nudAsciiDiffusion;
        private Button btnReduceColorsAscii;
        private GroupBox gbEgaTransform;
        private GroupBox gbCgaTransform;
        private GroupBox gbHerculeTransform;
        private GroupBox gcHamTransform;
        private GroupBox gcScanlineTransform;
        private SplitContainer splitProcessing;
        private NumericUpDown numLinesPerBlock;
        private Label label12;
        private TabPage tpRevEng;
        private GroupBox groupBox1;
        private Label label14;
        private Label label13;
        private Label label19;
        private Label label18;
        private Label label17;
        private Label label16;
        private Label label15;
        private Button btnProcessBlob;
        private ComboBox cbBlobConnectionMode;
        private NumericUpDown numBlobMaxA;
        private NumericUpDown numBlobMaxH;
        private NumericUpDown numBlobMaxW;
        private NumericUpDown numBlobMinH;
        private NumericUpDown numBlobMinA;
        private NumericUpDown numBlobMinW;
        private NumericUpDown numBlobThreshold;
        private Label label20;
        private Label label21;
        private Button brnReduceColorsVGA;
        private ComboBox cbCgaVideoOutput;
        private ComboBox cbCgaVideoMode;
        private Label label23;
        private Label label22;
        private Button btnReduceColorsCGA;
        private Button btnReduceColorsHercules;
        private Button btnBlobRepack;
        private Button btnFrameParts;
        private GroupBox gbBackgroundTiles;
        private Label lblTileSize;
        private NumericUpDown numTileW;
        private NumericUpDown numTileH;
        private CheckBox chkTileFlipX;
        private CheckBox chkTileFlipY;
        private CheckBox chkTileRotate;
        private Label lblTileOffset;
        private ComboBox cbTileOffset;
        private Label lblTileMaxError;
        private NumericUpDown numTileMaxError;
        private Button btnBackgroundTiles;
        private Label lblPartsMinSize;
        private NumericUpDown numPartsMinH;
        private NumericUpDown numPartsMinW;
        private Button btnBlobSaveFrames;
        private CheckBox chkBlobInvertSelection;
        private CheckBox chkBlobPacked;
        private SaveFileDialog saveFileDialogBlobs;
        private Components.BlobManager blobManager;
        private Label label24;
        private PictureBox pbBkgColor;
        private Button btnChangeBkg;
        private ColorDialog colorDialog1;
        private PaletteViewer palViewerBkg;
        private TableLayoutPanel tlpOutput;
        private PaletteViewer palViewerOutput;
        private Button brnResetBackground;
        private CheckBox chkZxWhiteHI;
    }
}
