using ColourClashNet.Color.Transformation;
using ColourClashNet.Imaging;

namespace ColourClashNet.Export
{
    /// <summary>
    /// One cell of a <see cref="TileMap"/>: the tile, the palette and the flips.
    /// </summary>
    public readonly record struct TileCell(int Tile, int Palette, bool FlipX, bool FlipY);

    /// <summary>
    /// Tile based picture: the different tiles (palette indexes), the map of the cells and the palettes.
    /// <para/>
    /// With a shared color, index 0 of every palette is the shared color (backdrop / universal background).
    /// </summary>
    public sealed class TileMap : MachineDataModel
    {
        /// <summary>Creates the tile map.</summary>
        public TileMap(TileSystem system, int tileWidth, int tileHeight, int columns, int rows, int width, int height,
            IReadOnlyList<int[]> palettes, IReadOnlyList<byte[]> tiles, TileCell[] cells, bool sharedColor)
        {
            if (cells.Length != columns * rows)
                throw new ArgumentException($"tile map {columns}x{rows} with {cells.Length} cells");
            System = system;
            TileWidth = tileWidth;
            TileHeight = tileHeight;
            Columns = columns;
            Rows = rows;
            Width = width;
            Height = height;
            Palettes = palettes;
            Tiles = tiles;
            Cells = cells;
            SharedColor = sharedColor;
        }

        /// <summary>System the data were made for (selects the export layout).</summary>
        public TileSystem System { get; }

        /// <summary>Tile width in pixels.</summary>
        public int TileWidth { get; }

        /// <summary>Tile height in pixels.</summary>
        public int TileHeight { get; }

        /// <summary>Cells per row.</summary>
        public int Columns { get; }

        /// <summary>Rows of cells.</summary>
        public int Rows { get; }

        /// <summary>Width of the picture (the last column of cells may be partial).</summary>
        public int Width { get; }

        /// <summary>Height of the picture.</summary>
        public int Height { get; }

        /// <summary>Palettes; all of the same size.</summary>
        public IReadOnlyList<int[]> Palettes { get; }

        /// <summary>Different tiles: TileWidth x TileHeight palette indexes, row by row.</summary>
        public IReadOnlyList<byte[]> Tiles { get; }

        /// <summary>Cells, row by row.</summary>
        public TileCell[] Cells { get; }

        /// <summary>True when index 0 of every palette is the shared color.</summary>
        public bool SharedColor { get; }

        /// <summary>Colors of a palette.</summary>
        public int ColorsPerPalette => Palettes.Count == 0 ? 0 : Palettes[0].Length;

        /// <summary>Bits of a pixel index (1, 2, 4 or 8).</summary>
        public int BitsPerPixel => ColorsPerPalette <= 2 ? 1 : ColorsPerPalette <= 4 ? 2 : ColorsPerPalette <= 16 ? 4 : 8;

        /// <summary>Index of the pixel (<paramref name="x"/>, <paramref name="y"/>) of a cell, flips applied.</summary>
        public int IndexAt(TileCell cell, int x, int y)
        {
            int tx = cell.FlipX ? TileWidth - 1 - x : x;
            int ty = cell.FlipY ? TileHeight - 1 - y : y;
            return Tiles[cell.Tile][ty * TileWidth + tx];
        }

        /// <inheritdoc/>
        public override ImageData Render()
        {
            var matrix = new int[Height, Width];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    var cell = Cells[(y / TileHeight) * Columns + x / TileWidth];
                    matrix[y, x] = Palettes[cell.Palette][IndexAt(cell, x % TileWidth, y % TileHeight)];
                }
            return new ImageData().Create(matrix);
        }
    }
}
