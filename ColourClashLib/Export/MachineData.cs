using ColourClashNet.Color;
using ColourClashNet.Imaging;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Implemented by the transformations that keep the machine data they computed (palettes, codes, cell colors),
    /// data that cannot always be read back from the output image (e.g. the HAM base palette).
    /// </summary>
    public interface IMachineDataSource
    {
        /// <summary>Machine data models of the last successful run (empty when none).</summary>
        IReadOnlyList<object> MachineData { get; }
    }

    /// <summary>
    /// Base of the machine data models: the problems found while encoding an image.
    /// </summary>
    public abstract class MachineDataModel
    {
        readonly List<string> warnings = new();

        /// <summary>
        /// Platform limits that the source image did not respect, with the fix applied (e.g. "cell 3,4: 5 colors, 2 replaced").
        /// </summary>
        public IReadOnlyList<string> Warnings => warnings;

        internal void AddWarning(string warning)
        {
            // A broken image may report one problem per cell: the first ones are enough
            if (warnings.Count < 50)
                warnings.Add(warning);
            else if (warnings.Count == 50)
                warnings.Add("more problems not listed");
        }

        /// <summary>Draws the data back as an image (what the machine shows).</summary>
        public abstract ImageData Render();
    }

    /// <summary>
    /// Image as palette indexes: the generic model of the code and text exports.
    /// </summary>
    public sealed class IndexedImage : MachineDataModel
    {
        /// <summary>Creates an indexed image; <paramref name="indexes"/> holds width x height values, row by row.</summary>
        public IndexedImage(int width, int height, IReadOnlyList<int> palette, byte[] indexes)
        {
            if (width < 1 || height < 1 || indexes.Length != width * height)
                throw new ArgumentException($"indexed image {width}x{height} with {indexes.Length} indexes");
            Width = width;
            Height = height;
            Palette = palette;
            Indexes = indexes;
        }

        /// <summary>Width in pixels.</summary>
        public int Width { get; }

        /// <summary>Height in pixels.</summary>
        public int Height { get; }

        /// <summary>Colors (at most 256).</summary>
        public IReadOnlyList<int> Palette { get; }

        /// <summary>Palette index of every pixel, row by row.</summary>
        public byte[] Indexes { get; }

        /// <summary>Bits needed by an index (1, 2, 4 or 8).</summary>
        public int BitsPerPixel => Palette.Count <= 2 ? 1 : Palette.Count <= 4 ? 2 : Palette.Count <= 16 ? 4 : 8;

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var matrix = new int[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    matrix[y, x] = Palette[Indexes[y * Width + x]];
            return new ImageData().Create(matrix);
        }
    }

    /// <summary>
    /// Amiga display modes of <see cref="AmigaPlanarImage"/>.
    /// </summary>
    public enum AmigaScreenMode
    {
        /// <summary>Palette indexes, up to 32 colors (OCS/ECS) or 256 (AGA).</summary>
        Normal,
        /// <summary>Extra Half-Brite: 6 planes, indexes 32-63 show the base colors 0-31 at half brightness.</summary>
        ExtraHalfBright,
        /// <summary>Hold And Modify, 6 planes: 16 base colors, or the previous pixel with R, G or B changed (4 bits).</summary>
        Ham6,
        /// <summary>Hold And Modify, 8 planes (AGA): 64 base colors, or the previous pixel with R, G or B changed (6 bits).</summary>
        Ham8,
    }

    /// <summary>
    /// Amiga planar image: the value of every pixel (palette index or HAM code) and the palette.
    /// The bitplanes of every export are computed from the pixel values.
    /// </summary>
    public sealed class AmigaPlanarImage : MachineDataModel
    {
        /// <summary>
        /// Creates the image.
        /// </summary>
        /// <param name="width">Width in pixels</param>
        /// <param name="height">Height in pixels</param>
        /// <param name="depth">Bitplanes (1-8)</param>
        /// <param name="mode">Display mode</param>
        /// <param name="palette">Palette (the base colors for HAM and EHB)</param>
        /// <param name="pixels">Value of every pixel, row by row (0 to 2^depth - 1)</param>
        /// <param name="linePalettes">Optional palette of every group of <paramref name="linesPerPalette"/> lines (copper)</param>
        /// <param name="linesPerPalette">Lines of every palette group</param>
        public AmigaPlanarImage(int width, int height, int depth, AmigaScreenMode mode, IReadOnlyList<int> palette, byte[] pixels,
            IReadOnlyList<IReadOnlyList<int>>? linePalettes = null, int linesPerPalette = 0)
        {
            if (width < 1 || height < 1 || depth < 1 || depth > 8 || pixels.Length != width * height)
                throw new ArgumentException($"planar image {width}x{height}x{depth} with {pixels.Length} pixels");
            Width = width;
            Height = height;
            Depth = depth;
            Mode = mode;
            Palette = palette;
            Pixels = pixels;
            LinePalettes = linePalettes;
            LinesPerPalette = linePalettes == null ? 0 : Math.Max(1, linesPerPalette);
        }

        /// <summary>Width in pixels.</summary>
        public int Width { get; }

        /// <summary>Height in pixels.</summary>
        public int Height { get; }

        /// <summary>Number of bitplanes.</summary>
        public int Depth { get; }

        /// <summary>Display mode.</summary>
        public AmigaScreenMode Mode { get; }

        /// <summary>True for hires (640 pixels wide) display, used by the IFF CAMG chunk.</summary>
        public bool Hires => Width > 400;

        /// <summary>Palette, or the base colors for HAM (16 / 64) and EHB (32).</summary>
        public IReadOnlyList<int> Palette { get; }

        /// <summary>Value of every pixel, row by row: palette index, or HAM control and data bits.</summary>
        public byte[] Pixels { get; }

        /// <summary>Palette of every group of <see cref="LinesPerPalette"/> lines (scanline / copper images), or null.</summary>
        public IReadOnlyList<IReadOnlyList<int>>? LinePalettes { get; }

        /// <summary>Lines of every palette group of <see cref="LinePalettes"/>.</summary>
        public int LinesPerPalette { get; }

        /// <summary>
        /// True when the image needs the AGA chipset: more than 6 planes, 6 planes without EHB or HAM6 (64 colors), HAM8.
        /// The 24 bit colors are not checked.
        /// </summary>
        public bool NeedsAga => Depth > 6 || Mode == AmigaScreenMode.Ham8 || (Depth == 6 && Mode == AmigaScreenMode.Normal);

        /// <summary>
        /// Bytes of a plane row, with the row rounded to <paramref name="alignmentBits"/> pixels (16 OCS, 32 / 64 AGA fetch modes).
        /// </summary>
        public int BytesPerRow(int alignmentBits = 16) => (Width + alignmentBits - 1) / alignmentBits * alignmentBits / 8;

        /// <summary>
        /// The bitplanes: <c>planes[p][row * bytesPerRow + byte]</c>, bit 7 the leftmost pixel, plane 0 the lowest bit.
        /// </summary>
        public byte[][] GetPlanes(int alignmentBits = 16)
        {
            int bytesPerRow = BytesPerRow(alignmentBits);
            var planes = new byte[Depth][];
            for (int p = 0; p < Depth; p++)
                planes[p] = new byte[bytesPerRow * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int value = Pixels[y * Width + x];
                    int offset = y * bytesPerRow + x / 8;
                    byte mask = (byte)(0x80 >> (x % 8));
                    for (int p = 0; p < Depth; p++)
                        if ((value & (1 << p)) != 0)
                            planes[p][offset] |= mask;
                }
            return planes;
        }

        /// <summary>Palette of line <paramref name="y"/>.</summary>
        public IReadOnlyList<int> PaletteOfLine(int y)
            => LinePalettes == null ? Palette : LinePalettes[Math.Min(LinePalettes.Count - 1, y / LinesPerPalette)];

        /// <summary>Half-bright copy of a color, as the EHB transformation computes it.</summary>
        public static int HalfBright(int rgb) => ColorIntExt.FromRGB(rgb.ToR() / 2, rgb.ToG() / 2, rgb.ToB() / 2);

        /// <summary>
        /// HAM: color of a channel value (4 bits for HAM6, 6 bits for HAM8), with the bits replicated to 8 bits.
        /// </summary>
        public static int HamChannel(int value, bool ham8) => ham8 ? (value << 2) | (value >> 4) : value * 17;

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var matrix = new int[Height, Width];
            bool ham8 = Mode == AmigaScreenMode.Ham8;
            for (int y = 0; y < Height; y++)
            {
                var palette = PaletteOfLine(y);
                int previous = palette.Count > 0 ? palette[0] : 0;
                for (int x = 0; x < Width; x++)
                {
                    int value = Pixels[y * Width + x];
                    int rgb;
                    switch (Mode)
                    {
                        case AmigaScreenMode.Ham6:
                        case AmigaScreenMode.Ham8:
                            {
                                // HAM6: control in bits 4-5, data in 0-3; HAM8: control in bits 0-1, data in 2-7
                                int control = ham8 ? value & 3 : value >> 4;
                                int data = ham8 ? value >> 2 : value & 15;
                                int channel = HamChannel(data, ham8);
                                rgb = control switch
                                {
                                    0 => palette[Math.Min(data, palette.Count - 1)],
                                    1 => ColorIntExt.FromRGB(previous.ToR(), previous.ToG(), channel),
                                    2 => ColorIntExt.FromRGB(channel, previous.ToG(), previous.ToB()),
                                    _ => ColorIntExt.FromRGB(previous.ToR(), channel, previous.ToB()),
                                };
                            }
                            break;
                        case AmigaScreenMode.ExtraHalfBright:
                            rgb = value < 32 ? palette[Math.Min(value, palette.Count - 1)] : HalfBright(palette[Math.Min(value - 32, palette.Count - 1)]);
                            break;
                        default:
                            rgb = palette[Math.Min(value, palette.Count - 1)];
                            break;
                    }
                    matrix[y, x] = rgb;
                    previous = rgb;
                }
            }
            return new ImageData().Create(matrix);
        }
    }

    /// <summary>
    /// C64 bitmap modes.
    /// </summary>
    public enum C64BitmapMode
    {
        /// <summary>320x200, 2 colors per 8x8 cell (both in the screen RAM).</summary>
        Hires,
        /// <summary>160x200 wide pixels, background plus 3 colors per 4x8 cell (screen RAM and color RAM).</summary>
        Multicolor,
    }

    /// <summary>
    /// C64 bitmap: bitmap memory, screen RAM, color RAM and background, in the layout of the machine.
    /// </summary>
    public sealed class C64Bitmap : MachineDataModel
    {
        /// <summary>Creates an empty bitmap of <paramref name="columns"/> x <paramref name="rows"/> cells (40x25 on the C64).</summary>
        /// <param name="mode">Hires or multicolor</param>
        /// <param name="columns">Cells per row</param>
        /// <param name="rows">Rows of cells</param>
        /// <param name="palette">The 16 colors of the C64 (a reference palette); default: the default reference palette</param>
        public C64Bitmap(C64BitmapMode mode, int columns = 40, int rows = 25, IReadOnlyList<int>? palette = null)
        {
            Mode = mode;
            Palette = palette ?? ColourClashNet.Color.Transformation.ColorTransformCbm64.HardwarePalette;
            Columns = columns;
            Rows = rows;
            Bitmap = new byte[columns * rows * 8];
            Screen = new byte[columns * rows];
            Color = new byte[columns * rows];
        }

        /// <summary>Bitmap mode.</summary>
        public C64BitmapMode Mode { get; }

        /// <summary>The 16 colors used to read and draw the color codes (a C64 reference palette).</summary>
        public IReadOnlyList<int> Palette { get; }

        /// <summary>Cells per row.</summary>
        public int Columns { get; }

        /// <summary>Rows of cells.</summary>
        public int Rows { get; }

        /// <summary>Bitmap memory: 8 bytes per cell, cells row by row (8000 bytes for 40x25).</summary>
        public byte[] Bitmap { get; }

        /// <summary>Screen RAM: two colors per cell (high and low nibble).</summary>
        public byte[] Screen { get; }

        /// <summary>Color RAM: the third color of a multicolor cell (low nibble).</summary>
        public byte[] Color { get; }

        /// <summary>Background color (multicolor), 0-15.</summary>
        public byte Background { get; set; }

        /// <summary>True for the standard 40x25 screen, required by the Koala and loader formats.</summary>
        public bool IsFullScreen => Columns == 40 && Rows == 25;

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var palette = Palette;
            var matrix = new int[Rows * 8, Columns * 8];
            for (int cell = 0; cell < Columns * Rows; cell++)
            {
                int cx = cell % Columns, cy = cell / Columns;
                for (int line = 0; line < 8; line++)
                {
                    byte bits = Bitmap[cell * 8 + line];
                    for (int x = 0; x < 8; x++)
                    {
                        int index;
                        if (Mode == C64BitmapMode.Hires)
                        {
                            index = (bits & (0x80 >> x)) != 0 ? Screen[cell] >> 4 : Screen[cell] & 15;
                        }
                        else
                        {
                            int pair = (bits >> (6 - (x / 2) * 2)) & 3;
                            index = pair switch { 0 => Background, 1 => Screen[cell] >> 4, 2 => Screen[cell] & 15, _ => Color[cell] & 15 };
                        }
                        matrix[cy * 8 + line, cx * 8 + x] = palette[index];
                    }
                }
            }
            return new ImageData().Create(matrix);
        }
    }

    /// <summary>
    /// ZX Spectrum screen: 6144 bytes of bitmap in the Spectrum line order and 768 attributes.
    /// </summary>
    public sealed class ZxScreen : MachineDataModel
    {
        /// <summary>Creates an empty screen.</summary>
        public ZxScreen(int normalIntensity = 0xD8, int brightIntensity = 0xFF)
        {
            NormalIntensity = normalIntensity;
            BrightIntensity = brightIntensity;
        }

        /// <summary>Bitmap, in the memory order of the Spectrum (thirds, character rows, pixel lines).</summary>
        public byte[] Bitmap { get; } = new byte[6144];

        /// <summary>Attributes: flash (bit 7), bright (bit 6), paper (bits 3-5), ink (bits 0-2), one per 8x8 cell.</summary>
        public byte[] Attributes { get; } = new byte[768];

        /// <summary>Border color (0-7) used by the viewers.</summary>
        public byte Border { get; set; }

        /// <summary>Channel value of the normal colors.</summary>
        public int NormalIntensity { get; }

        /// <summary>Channel value of the bright colors.</summary>
        public int BrightIntensity { get; }

        /// <summary>Offset in <see cref="Bitmap"/> of the byte at column <paramref name="column"/> (0-31) of line <paramref name="y"/>.</summary>
        public static int BitmapOffset(int column, int y) => ((y & 0xC0) << 5) | ((y & 0x07) << 8) | ((y & 0x38) << 2) | column;

        /// <summary>Color of a Spectrum color number (0-7: G R B bits) with or without bright.</summary>
        public int ColorOf(int index, bool bright)
        {
            int level = bright ? BrightIntensity : NormalIntensity;
            return ColorIntExt.FromRGB((index & 2) != 0 ? level : 0, (index & 4) != 0 ? level : 0, (index & 1) != 0 ? level : 0);
        }

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var matrix = new int[192, 256];
            for (int y = 0; y < 192; y++)
                for (int column = 0; column < 32; column++)
                {
                    byte bits = Bitmap[BitmapOffset(column, y)];
                    byte attribute = Attributes[(y / 8) * 32 + column];
                    bool bright = (attribute & 0x40) != 0;
                    int ink = ColorOf(attribute & 7, bright), paper = ColorOf((attribute >> 3) & 7, bright);
                    for (int x = 0; x < 8; x++)
                        matrix[y, column * 8 + x] = (bits & (0x80 >> x)) != 0 ? ink : paper;
                }
            return new ImageData().Create(matrix);
        }
    }

    /// <summary>
    /// Amstrad CPC screen: 16 KB in the memory layout of the CPC and the inks of the pens.
    /// </summary>
    public sealed class CpcScreen : MachineDataModel
    {
        /// <summary>Creates an empty screen of the given mode (0, 1 or 2).</summary>
        public CpcScreen(int mode, int height = 200)
        {
            if (mode is < 0 or > 2)
                throw new ArgumentOutOfRangeException(nameof(mode), $"CPC mode {mode} not supported (0, 1, 2)");
            if (height is < 1 or > 200)
                throw new ArgumentOutOfRangeException(nameof(height), $"CPC screen height {height} not supported (1-200)");
            Mode = mode;
            Height = height;
            Inks = new int[PenCount];
        }

        /// <summary>Screen mode: 0 (160 pixels, 16 pens), 1 (320, 4 pens), 2 (640, 2 pens).</summary>
        public int Mode { get; }

        /// <summary>Lines used (at most 200).</summary>
        public int Height { get; }

        /// <summary>Pixels per line of the mode.</summary>
        public int Width => Mode switch { 0 => 160, 1 => 320, _ => 640 };

        /// <summary>Pens of the mode.</summary>
        public int PenCount => Mode switch { 0 => 16, 1 => 4, _ => 2 };

        /// <summary>Screen memory (16384 bytes at &amp;C000).</summary>
        public byte[] Data { get; } = new byte[16384];

        /// <summary>Firmware color number (0-26) of every pen.</summary>
        public int[] Inks { get; }

        /// <summary>Border firmware color number.</summary>
        public int Border { get; set; }

        /// <summary>Offset of line <paramref name="y"/> in <see cref="Data"/>.</summary>
        public static int LineOffset(int y) => (y % 8) * 2048 + (y / 8) * 80;

        /// <summary>Color of a firmware color number: green, red and blue levels of 9 G + 3 R + B.</summary>
        public static int FirmwareColor(int number)
        {
            int[] levels = { 0x00, 0x80, 0xFF };
            return ColorIntExt.FromRGB(levels[(number / 3) % 3], levels[number / 9], levels[number % 3]);
        }

        // Gate array hardware numbers of the firmware colors 0-26
        static readonly byte[] hardwareColors =
        {
            0x54, 0x44, 0x55, 0x5C, 0x58, 0x5D, 0x4C, 0x45, 0x4D, 0x56, 0x46, 0x57, 0x5E, 0x40,
            0x5F, 0x4E, 0x47, 0x4F, 0x52, 0x42, 0x53, 0x5A, 0x59, 0x5B, 0x4A, 0x43, 0x4B,
        };

        /// <summary>Gate array hardware number of a firmware color (for programs that bypass the firmware).</summary>
        public static byte HardwareColor(int firmwareNumber) => hardwareColors[firmwareNumber];

        /// <summary>Byte holding pen <paramref name="pen"/> at pixel <paramref name="pixel"/> of the byte, for the mode.</summary>
        public static byte EncodePixel(int mode, int pen, int pixel)
        {
            int result = 0;
            switch (mode)
            {
                case 0:
                    // Pixel 0: pen bits 0,1,2,3 in byte bits 7,3,5,1; pixel 1: in bits 6,2,4,0
                    {
                        int[] bits = pixel == 0 ? new[] { 7, 3, 5, 1 } : new[] { 6, 2, 4, 0 };
                        for (int b = 0; b < 4; b++)
                            if ((pen & (1 << b)) != 0)
                                result |= 1 << bits[b];
                    }
                    break;
                case 1:
                    // Pixel p: pen bit 0 in byte bit 7-p, pen bit 1 in byte bit 3-p
                    if ((pen & 1) != 0) result |= 1 << (7 - pixel);
                    if ((pen & 2) != 0) result |= 1 << (3 - pixel);
                    break;
                default:
                    if ((pen & 1) != 0) result |= 1 << (7 - pixel);
                    break;
            }
            return (byte)result;
        }

        /// <summary>Pen of pixel <paramref name="pixel"/> of a screen byte.</summary>
        public static int DecodePixel(int mode, byte value, int pixel)
        {
            int pen = 0;
            int penBits = mode switch { 0 => 4, 1 => 2, _ => 1 };
            for (int b = 0; b < penBits; b++)
                if ((value & EncodePixel(mode, 1 << b, pixel)) != 0)
                    pen |= 1 << b;
            return pen;
        }

        /// <inheritdoc/>
        public override ImageData Render()
        {
            int pixelsPerByte = Mode switch { 0 => 2, 1 => 4, _ => 8 };
            var matrix = new int[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    byte value = Data[LineOffset(y) + x / pixelsPerByte];
                    matrix[y, x] = FirmwareColor(Inks[DecodePixel(Mode, value, x % pixelsPerByte)]);
                }
            return new ImageData().Create(matrix);
        }
    }

    /// <summary>
    /// Atari ST resolutions.
    /// </summary>
    public enum AtariStResolution
    {
        /// <summary>320x200, 16 colors, 4 interleaved planes.</summary>
        Low,
        /// <summary>640x200, 4 colors, 2 interleaved planes.</summary>
        Medium,
        /// <summary>640x400, monochrome.</summary>
        High,
    }

    /// <summary>
    /// Atari ST screen: 32000 bytes of interleaved bitplanes (one word per plane every 16 pixels) and 16 palette colors.
    /// </summary>
    public sealed class AtariStScreen : MachineDataModel
    {
        /// <summary>Creates an empty screen.</summary>
        public AtariStScreen(AtariStResolution resolution)
        {
            Resolution = resolution;
        }

        /// <summary>Resolution.</summary>
        public AtariStResolution Resolution { get; }

        /// <summary>Width in pixels.</summary>
        public int Width => Resolution == AtariStResolution.Low ? 320 : 640;

        /// <summary>Height in pixels.</summary>
        public int Height => Resolution == AtariStResolution.High ? 400 : 200;

        /// <summary>Bitplanes: 4, 2 or 1.</summary>
        public int Planes => Resolution switch { AtariStResolution.Low => 4, AtariStResolution.Medium => 2, _ => 1 };

        /// <summary>Colors of the resolution: 16, 4 or 2.</summary>
        public int Colors => 1 << Planes;

        /// <summary>Bytes of a screen line (160, or 80 in high resolution).</summary>
        public int BytesPerLine => Resolution == AtariStResolution.High ? 80 : 160;

        /// <summary>Screen memory: 32000 bytes.</summary>
        public byte[] Data { get; } = new byte[32000];

        /// <summary>The 16 palette colors (only the first <see cref="Colors"/> are used).</summary>
        public int[] Palette { get; } = new int[16];

        /// <summary>
        /// Palette word of a color: ST <c>$0RGB</c> with 3 bits per channel, or STE with 4 bits per channel
        /// (the lowest bit of each channel is stored in bit 3).
        /// </summary>
        public static int PaletteWord(int rgb, bool ste)
        {
            int Channel(int value)
            {
                if (!ste)
                    return value >> 5;
                int v = value >> 4;
                return (v >> 1) | ((v & 1) << 3);
            }
            return (Channel(rgb.ToR()) << 8) | (Channel(rgb.ToG()) << 4) | Channel(rgb.ToB());
        }

        /// <summary>Sets pixel (<paramref name="x"/>, <paramref name="y"/>) to palette index <paramref name="index"/>.</summary>
        public void SetPixel(int x, int y, int index)
        {
            int offset = y * BytesPerLine + (x / 16) * Planes * 2;
            int bit = 15 - (x % 16);
            for (int p = 0; p < Planes; p++)
            {
                int word = (Data[offset + p * 2] << 8) | Data[offset + p * 2 + 1];
                word = (index & (1 << p)) != 0 ? word | (1 << bit) : word & ~(1 << bit);
                Data[offset + p * 2] = (byte)(word >> 8);
                Data[offset + p * 2 + 1] = (byte)word;
            }
        }

        /// <summary>Palette index of pixel (<paramref name="x"/>, <paramref name="y"/>).</summary>
        public int GetPixel(int x, int y)
        {
            int offset = y * BytesPerLine + (x / 16) * Planes * 2;
            int bit = 15 - (x % 16);
            int index = 0;
            for (int p = 0; p < Planes; p++)
            {
                int word = (Data[offset + p * 2] << 8) | Data[offset + p * 2 + 1];
                if ((word & (1 << bit)) != 0)
                    index |= 1 << p;
            }
            return index;
        }

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var matrix = new int[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    matrix[y, x] = Palette[GetPixel(x, y)];
            return new ImageData().Create(matrix);
        }
    }
}
