using ColourClashNet.Color.Conversion;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// Reference palettes of the C64: the 16 VIC-II colors as measured or chosen by the main emulators.
    /// <para/>
    /// The VIC-II produces analog colors: every emulator, and every monitor, shows them a little differently, and an image
    /// made with one palette is matched better with the same palette. The index is always the C64 color code (0 black,
    /// 1 white, 2 red, 3 cyan, 4 purple, 5 green, 6 blue, 7 yellow, 8 orange, 9 brown, 10 light red, 11 dark grey,
    /// 12 grey, 13 light green, 14 light blue, 15 light grey).
    /// </summary>
    public enum C64ReferencePalette
    {
        /// <summary>The palette used by ColourClashNet so far.</summary>
        Default,
        /// <summary>Pepto, PAL measurements (2001).</summary>
        Pepto,
        /// <summary>Colodore, Pepto's revised PAL model (2017).</summary>
        Colodore,
        /// <summary>VICE, the older default palette.</summary>
        Vice,
        /// <summary>C64S: saturated colors close to the IBM EGA ones.</summary>
        C64S,
        /// <summary>CCS64.</summary>
        Ccs64,
        /// <summary>Frodo.</summary>
        Frodo,
        /// <summary>The 16 colors of <see cref="TransformOptions.UserPalette"/>, in C64 color code order.</summary>
        Custom,
    }

    /// <summary>
    /// Data of the reference palettes.
    /// </summary>
    public partial class ColorTransformCbm64
    {
        // The values come from the published palette files of the emulators, as commonly reproduced;
        // they should be checked against the original files before relying on exact values.
        static readonly Dictionary<C64ReferencePalette, int[]> referencePalettes = new()
        {
            [C64ReferencePalette.Default] = new[]
            {
                0x000000, 0xFFFFFF, 0x894036, 0x7ABFC7, 0x8A46AE, 0x68A941, 0x3E31A2, 0xD0DC71,
                0x905F25, 0x5C4700, 0xBB776D, 0x555555, 0x808080, 0xACEA88, 0x7C70DA, 0xABABAB,
            },
            [C64ReferencePalette.Pepto] = new[]
            {
                0x000000, 0xFFFFFF, 0x68372B, 0x70A4B2, 0x6F3D86, 0x588D43, 0x352879, 0xB8C76F,
                0x6F4F25, 0x433900, 0x9A6759, 0x444444, 0x6C6C6C, 0x9AD284, 0x6C5EB5, 0x959595,
            },
            [C64ReferencePalette.Colodore] = new[]
            {
                0x000000, 0xFFFFFF, 0x813338, 0x75CEC8, 0x8E3C97, 0x56AC4D, 0x2E2C9B, 0xEDF171,
                0x8E5029, 0x553800, 0xC46C71, 0x4A4A4A, 0x7B7B7B, 0xA9FF9F, 0x706DEB, 0xB2B2B2,
            },
            [C64ReferencePalette.Vice] = new[]
            {
                0x000000, 0xFDFEFC, 0xBE1A24, 0x30E6C6, 0xB41AE2, 0x1FD21E, 0x211BAE, 0xDFF60A,
                0xB84104, 0x6A3304, 0xFE4A57, 0x424540, 0x70746F, 0x59FE59, 0x5F53FE, 0xA4A7A2,
            },
            [C64ReferencePalette.C64S] = new[]
            {
                0x000000, 0xFCFCFC, 0xA80000, 0x54FCFC, 0xA800A8, 0x00A800, 0x0000A8, 0xFCFC00,
                0xA85400, 0x802C00, 0xFC5454, 0x545454, 0x808080, 0x54FC54, 0x5454FC, 0xA8A8A8,
            },
            [C64ReferencePalette.Ccs64] = new[]
            {
                0x101010, 0xFFFFFF, 0xE04040, 0x60FFFF, 0xE060E0, 0x40E040, 0x4040E0, 0xFFFF40,
                0xE0A040, 0x9C7448, 0xFFA0A0, 0x545454, 0x888888, 0xA0FFA0, 0xA0A0FF, 0xC0C0C0,
            },
            [C64ReferencePalette.Frodo] = new[]
            {
                0x000000, 0xFFFFFF, 0xCC0000, 0x00FFCC, 0xFF00FF, 0x00CC00, 0x0000CC, 0xFFFF00,
                0xFF8800, 0x884400, 0xFF8888, 0x444444, 0x888888, 0x88FF88, 0x8888FF, 0xCCCCCC,
            },
        };

        /// <summary>
        /// The 16 colors of the VIC-II in the default reference palette, in hardware order (index = C64 color code).
        /// </summary>
        public static IReadOnlyList<int> HardwarePalette { get; } = referencePalettes[C64ReferencePalette.Default];

        /// <summary>
        /// The 16 colors of a reference palette, in C64 color code order.
        /// </summary>
        /// <param name="palette">Reference palette</param>
        /// <param name="custom">Colors of <see cref="C64ReferencePalette.Custom"/> (16 colors)</param>
        /// <exception cref="ArgumentException">Custom without 16 colors.</exception>
        public static IReadOnlyList<int> ReferencePalette(C64ReferencePalette palette, IReadOnlyList<int>? custom = null)
        {
            if (palette == C64ReferencePalette.Custom)
            {
                if (custom == null || custom.Count != 16)
                    throw new ArgumentException($"the Custom C64 palette needs 16 colors in UserPalette (it has {custom?.Count ?? 0})");
                return custom.Select(c => c & 0xFFFFFF).ToArray();
            }
            return referencePalettes.TryGetValue(palette, out var colors) ? colors : referencePalettes[C64ReferencePalette.Default];
        }

        /// <summary>
        /// Enhanced palette of a base palette: the base colors plus the mean of every pair with a brightness difference
        /// below 15% (the mixes that dithering or interlace show well).
        /// </summary>
        public static IReadOnlyList<int> EnhancedPalette(IReadOnlyList<int> basePalette)
        {
            var enhanced = basePalette.ToList();
            for (int i = 0; i < basePalette.Count - 1; i++)
                for (int j = i + 1; j < basePalette.Count; j++)
                {
                    var hsvA = HSV.CreateFromIntRGB(basePalette[i]);
                    var hsvB = HSV.CreateFromIntRGB(basePalette[j]);
                    if (Math.Abs(hsvA.V - hsvB.V) < 15.0)
                        enhanced.Add(ColorIntExt.GetColorMean(basePalette[i], basePalette[j]));
                }
            return enhanced.Distinct().ToList();
        }
    }
}
