using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// Maps the image to the 16 color IBM EGA default palette.
    /// </summary>
    public class ColorTransformEGA : ColorTransformPaletteMapping<EgaOptions>
    {
        /// <summary>
        /// Creates the EGA transformation.
        /// </summary>
        public ColorTransformEGA()
        {
            Description = "Reduce color to EGA palette";
        }


        // IBM EGA default 16 color palette
        static readonly Palette egaPalette = new Palette().Create(new[]
        {
            0x00_00_00_00,
            0x00_00_00_AA,
            0x00_00_AA_00,
            0x00_00_AA_AA,
            0x00_AA_00_00,
            0x00_AA_00_AA,
            0x00_AA_55_00,
            0x00_AA_AA_AA,
            0x00_55_55_55,
            0x00_55_55_FF,
            0x00_55_FF_55,
            0x00_55_FF_FF,
            0x00_FF_55_55,
            0x00_FF_55_FF,
            0x00_FF_FF_55,
            0x00_FF_FF_FF,
        });

        /// <summary>
        /// The 16 colors of the EGA default palette (the CGA colors), in CGA order.
        /// </summary>
        public static IReadOnlyList<int> HardwarePalette { get; } = egaPalette.ToList();

        /// <summary>
        /// Returns the EGA palette.
        /// </summary>
        protected override Palette GetTargetPalette() => egaPalette;
    }
}