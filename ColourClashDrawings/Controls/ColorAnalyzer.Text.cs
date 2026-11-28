using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ColourClashNet.Controls
{
    /// <summary>
    /// "Text" tab: text art conversion (AsciiArt transformation) and export of the text screen.
    /// </summary>
    public partial class ColorAnalyzer
    {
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
    }
}
