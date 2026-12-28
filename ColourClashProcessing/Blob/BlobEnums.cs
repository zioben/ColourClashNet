using System;
using System.Collections.Generic;
using System.Text;

namespace ColourClashProcessing.Blob
{
    /// <summary>
    /// Pixel connectivity used to group pixels into blobs.
    /// </summary>
    public enum BlobConnectionModes
    {
        /// <summary>
        /// Pixels touch horizontally or vertically.
        /// </summary>
        FourConnected,
        /// <summary>
        /// Pixels touch horizontally, vertically or diagonally.
        /// </summary>
        EightConnected,
    }

    /// <summary>
    /// Placement of pieces (blobs, parts) in an image made of them.
    /// </summary>
    public enum BlobLayout
    {
        /// <summary>One below the other, left aligned.</summary>
        Vertical,
        /// <summary>Packed on the sheet with the smallest area (MaxRects, no rotation).</summary>
        Packed,
    }
}
