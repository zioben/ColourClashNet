using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>
    /// Graphics data of the tile based consoles (<see cref="TileMap"/>): tiles, map and palettes in the layout of every system.
    /// <list type="bullet">
    /// <item>Tiles: NES 2 bit planes (8 bytes per plane), Game Boy 2 bit rows, Master System / Game Gear 4 planes per row,
    /// SNES / PC Engine planes 0-1 then 2-3, Mega Drive packed 4 bit pixels; Neo Geo and Custom packed (generic).</item>
    /// <item>Map: the name table entry of every system (tile, palette, flips); NES name table plus attribute table;
    /// Game Boy Color tile numbers then attributes.</item>
    /// <item>Palettes: the color words of every system; NES color numbers; Game Boy BGP register.</item>
    /// </list>
    /// The layouts follow the public hardware documentation; they are not checked against the real machines.
    /// </summary>
    public static class ConsoleExport
    {
        static void WordLittle(List<byte> bytes, int value)
        {
            bytes.Add((byte)value);
            bytes.Add((byte)(value >> 8));
        }

        static void WordBig(List<byte> bytes, int value)
        {
            bytes.Add((byte)(value >> 8));
            bytes.Add((byte)value);
        }

        /// <summary>One bit plane of one row of a tile (8 pixels per byte, leftmost pixel in bit 7).</summary>
        static IEnumerable<byte> PlaneRow(byte[] tile, int width, int row, int plane)
        {
            for (int x0 = 0; x0 < width; x0 += 8)
            {
                int value = 0;
                for (int x = 0; x < 8 && x0 + x < width; x++)
                    if ((tile[row * width + x0 + x] & (1 << plane)) != 0)
                        value |= 0x80 >> x;
                yield return (byte)value;
            }
        }

        /// <summary>The tiles in the layout of the system.</summary>
        public static byte[] ToTileData(this TileMap map)
        {
            var bytes = new List<byte>();
            int w = map.TileWidth, h = map.TileHeight, bpp = map.BitsPerPixel;
            foreach (var tile in map.Tiles)
            {
                switch (map.System)
                {
                    case TileSystem.Nes:
                        for (int plane = 0; plane < 2; plane++)
                            for (int y = 0; y < h; y++)
                                bytes.AddRange(PlaneRow(tile, w, y, plane));
                        break;
                    case TileSystem.GameBoy:
                    case TileSystem.GameBoyColor:
                        for (int y = 0; y < h; y++)
                            for (int plane = 0; plane < 2; plane++)
                                bytes.AddRange(PlaneRow(tile, w, y, plane));
                        break;
                    case TileSystem.MasterSystem:
                    case TileSystem.GameGear:
                        for (int y = 0; y < h; y++)
                            for (int plane = 0; plane < 4; plane++)
                                bytes.AddRange(PlaneRow(tile, w, y, plane));
                        break;
                    case TileSystem.SnesMode1:
                    case TileSystem.PcEngine:
                        for (int pair = 0; pair < 4; pair += 2)
                            for (int y = 0; y < h; y++)
                            {
                                bytes.AddRange(PlaneRow(tile, w, y, pair));
                                bytes.AddRange(PlaneRow(tile, w, y, pair + 1));
                            }
                        break;
                    default:
                        // Packed pixels, leftmost pixel in the highest bits (Mega Drive: 4 bits, 2 pixels per byte)
                        for (int y = 0; y < h; y++)
                        {
                            int value = 0, bits = 0;
                            for (int x = 0; x < w; x++)
                            {
                                value = (value << bpp) | tile[y * w + x];
                                bits += bpp;
                                if (bits == 8)
                                {
                                    bytes.Add((byte)value);
                                    value = bits = 0;
                                }
                            }
                            if (bits > 0)
                                bytes.Add((byte)(value << (8 - bits)));
                        }
                        break;
                }
            }
            return bytes.ToArray();
        }

        /// <summary>Index of the NES color nearest to <paramref name="rgb"/>.</summary>
        public static int NesColorNumber(int rgb)
        {
            var palette = TilePalettesOptions.NesPalette;
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                double d = rgb.Distance(palette[i], ColorDistanceEvaluationMode.RGB);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>The palettes in the format of the system.</summary>
        public static byte[] ToPaletteData(this TileMap map)
        {
            var bytes = new List<byte>();
            if (map.System == TileSystem.GameBoy)
            {
                // BGP register: shade of every color index, 2 bits each
                var shades = TilePalettesOptions.GameBoyShades;
                int bgp = 0;
                var palette = map.Palettes[0];
                for (int i = 0; i < Math.Min(4, palette.Length); i++)
                {
                    int shade = Enumerable.Range(0, shades.Count).OrderBy(s => palette[i].Distance(shades[s], ColorDistanceEvaluationMode.RGB)).First();
                    bgp |= shade << (2 * i);
                }
                return new[] { (byte)bgp };
            }
            foreach (var palette in map.Palettes)
                foreach (int rgb in palette)
                {
                    int r = rgb.ToR(), g = rgb.ToG(), b = rgb.ToB();
                    switch (map.System)
                    {
                        case TileSystem.MegaDrive:
                            WordBig(bytes, ((b >> 5) << 9) | ((g >> 5) << 5) | ((r >> 5) << 1));
                            break;
                        case TileSystem.MasterSystem:
                            bytes.Add((byte)(((b >> 6) << 4) | ((g >> 6) << 2) | (r >> 6)));
                            break;
                        case TileSystem.GameGear:
                            WordLittle(bytes, ((b >> 4) << 8) | ((g >> 4) << 4) | (r >> 4));
                            break;
                        case TileSystem.SnesMode1:
                        case TileSystem.GameBoyColor:
                            WordLittle(bytes, ((b >> 3) << 10) | ((g >> 3) << 5) | (r >> 3));
                            break;
                        case TileSystem.PcEngine:
                            WordLittle(bytes, ((g >> 5) << 6) | ((r >> 5) << 3) | (b >> 5));
                            break;
                        case TileSystem.Nes:
                            bytes.Add((byte)NesColorNumber(rgb));
                            break;
                        default:
                            // Generic 15 bit word 0RRRRRGGGGGBBBBB (Neo Geo: the real word also has a dark bit)
                            WordBig(bytes, ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3));
                            break;
                    }
                }
            return bytes.ToArray();
        }

        /// <summary>The map in the format of the system.</summary>
        /// <exception cref="ArgumentException">A tile or palette number does not fit the entry of the system.</exception>
        public static byte[] ToMapData(this TileMap map)
        {
            int maxTile = map.System switch
            {
                TileSystem.MegaDrive => 2047,
                TileSystem.SnesMode1 => 1023,
                TileSystem.MasterSystem or TileSystem.GameGear => 511,
                TileSystem.PcEngine => 4095,
                TileSystem.Nes or TileSystem.GameBoy => 255,
                TileSystem.GameBoyColor => 511,
                _ => 65535,
            };
            if (map.Tiles.Count - 1 > maxTile)
                throw new ArgumentException($"{map.Tiles.Count} tiles: a {map.System} map entry holds tile numbers up to {maxTile}");
            var bytes = new List<byte>();
            switch (map.System)
            {
                case TileSystem.Nes:
                    {
                        foreach (var cell in map.Cells)
                            bytes.Add((byte)cell.Tile);
                        // Attribute table: one byte per 32x32 pixels, 2 bits per 16x16 area (top left, top right, bottom left, bottom right)
                        for (int by = 0; by < (map.Rows + 3) / 4; by++)
                            for (int bx = 0; bx < (map.Columns + 3) / 4; bx++)
                            {
                                int value = 0;
                                for (int q = 0; q < 4; q++)
                                {
                                    int cx = bx * 4 + (q % 2) * 2, cy = by * 4 + (q / 2) * 2;
                                    if (cx < map.Columns && cy < map.Rows)
                                        value |= (map.Cells[cy * map.Columns + cx].Palette & 3) << (2 * q);
                                }
                                bytes.Add((byte)value);
                            }
                        break;
                    }
                case TileSystem.GameBoy:
                    foreach (var cell in map.Cells)
                        bytes.Add((byte)cell.Tile);
                    break;
                case TileSystem.GameBoyColor:
                    foreach (var cell in map.Cells)
                        bytes.Add((byte)cell.Tile);
                    foreach (var cell in map.Cells)
                        bytes.Add((byte)((cell.Palette & 7) | (cell.Tile > 255 ? 0x08 : 0) | (cell.FlipX ? 0x20 : 0) | (cell.FlipY ? 0x40 : 0)));
                    break;
                default:
                    foreach (var cell in map.Cells)
                    {
                        int x = cell.FlipX ? 1 : 0, y = cell.FlipY ? 1 : 0;
                        switch (map.System)
                        {
                            case TileSystem.MegaDrive:
                                WordBig(bytes, cell.Tile | (x << 11) | (y << 12) | ((cell.Palette & 3) << 13));
                                break;
                            case TileSystem.SnesMode1:
                                WordLittle(bytes, cell.Tile | ((cell.Palette & 7) << 10) | (x << 14) | (y << 15));
                                break;
                            case TileSystem.MasterSystem:
                            case TileSystem.GameGear:
                                WordLittle(bytes, cell.Tile | (x << 9) | (y << 10) | ((cell.Palette & 1) << 11));
                                break;
                            case TileSystem.PcEngine:
                                WordLittle(bytes, cell.Tile | ((cell.Palette & 15) << 12));
                                break;
                            default:
                                // Generic 32 bit entry: tile, palette, flips
                                WordLittle(bytes, cell.Tile);
                                WordLittle(bytes, (cell.Palette & 0xFF) | (x << 8) | (y << 9));
                                break;
                        }
                    }
                    break;
            }
            return bytes.ToArray();
        }

        /// <summary>Description of the tile data, for the <c>.txt</c> files and the source headers.</summary>
        public static ExportMetadata Describe(this TileMap map, ExportOptions options, string format)
        {
            string tiles = map.System switch
            {
                TileSystem.Nes => "2 bit: 8 bytes of plane 0, then 8 bytes of plane 1 (16 bytes per tile)",
                TileSystem.GameBoy or TileSystem.GameBoyColor => "2 bit: every row plane 0 then plane 1 (16 bytes per tile)",
                TileSystem.MasterSystem or TileSystem.GameGear => "4 bit: every row planes 0, 1, 2, 3 (32 bytes per tile)",
                TileSystem.SnesMode1 or TileSystem.PcEngine => "4 bit: rows of planes 0 and 1, then rows of planes 2 and 3 (32 bytes per tile)",
                TileSystem.MegaDrive => "4 bit packed, 2 pixels per byte, left pixel in the high nibble (32 bytes per tile)",
                _ => $"{map.BitsPerPixel} bit packed, leftmost pixel in the highest bits",
            };
            string entries = map.System switch
            {
                TileSystem.MegaDrive => "big endian words: tile (bits 0-10), flip x (11), flip y (12), palette (13-14)",
                TileSystem.SnesMode1 => "little endian words: tile (bits 0-9), palette (10-12), flip x (14), flip y (15)",
                TileSystem.MasterSystem or TileSystem.GameGear => "little endian words: tile (bits 0-8), flip x (9), flip y (10), palette (11)",
                TileSystem.PcEngine => "little endian words: tile (bits 0-11), palette (12-15)",
                TileSystem.Nes => "name table bytes (tile numbers), then the attribute table (2 bits per 16x16 area)",
                TileSystem.GameBoy => "tile number bytes",
                TileSystem.GameBoyColor => "tile number bytes, then attribute bytes: palette (bits 0-2), bank (3), flip x (5), flip y (6)",
                _ => "32 bit little endian entries: tile (16 bits), palette (8), flip x (bit 24), flip y (bit 25)",
            };
            string palette = map.System switch
            {
                TileSystem.MegaDrive => "big endian words 0000BBB0GGG0RRR0",
                TileSystem.MasterSystem => "bytes 00BBGGRR",
                TileSystem.GameGear => "little endian words 0000BBBBGGGGRRRR",
                TileSystem.SnesMode1 or TileSystem.GameBoyColor => "little endian words 0BBBBBGGGGGRRRRR",
                TileSystem.PcEngine => "little endian words 0000000GGGRRRBBB",
                TileSystem.Nes => "NES color numbers ($00-$3F), 4 per palette",
                TileSystem.GameBoy => "BGP register byte (shade of every color index)",
                _ => "big endian words 0RRRRRGGGGGBBBBB",
            };
            var metadata = C64Export.Common(options, map.System.ToString(), format)
                .Add("size", $"{map.Width}x{map.Height}, {map.Columns}x{map.Rows} cells of {map.TileWidth}x{map.TileHeight}")
                .Add("tiles", $"{map.Tiles.Count} tiles, {tiles}")
                .Add("map", $"{map.Cells.Length} entries, {entries}")
                .Add("palettes", $"{map.Palettes.Count} palettes of {map.ColorsPerPalette} colors{(map.SharedColor ? ", color 0 shared" : "")}, {palette}");
            foreach (var warning in map.Warnings)
                metadata.Add("warning", warning);
            return metadata.Add("created", DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        /// <summary>C header with the tiles, the map and the palettes as byte arrays in the format of the system.</summary>
        public static string ToCHeader(this TileMap map, ExportOptions options, string name)
        {
            string upper = name.ToUpperInvariant();
            var sb = new StringBuilder("/*\n").Append(map.Describe(options, "C header").ToText(" * ")).Append(" */\n");
            sb.Append($"#ifndef {upper}_H\n#define {upper}_H\n\n#include <stdint.h>\n\n");
            sb.Append($"#define {upper}_COLUMNS {map.Columns}\n#define {upper}_ROWS {map.Rows}\n#define {upper}_TILES {map.Tiles.Count}\n#define {upper}_PALETTES {map.Palettes.Count}\n\n");
            void Array(string label, byte[] data)
            {
                sb.Append($"static const uint8_t {name}_{label}[{data.Length}] = {{\n");
                for (int i = 0; i < data.Length; i += options.ValuesPerLine)
                    sb.Append("    ").Append(string.Join(", ", data.Skip(i).Take(options.ValuesPerLine).Select(b => $"0x{b:X2}"))).Append(i + options.ValuesPerLine < data.Length ? ",\n" : "\n");
                sb.Append("};\n\n");
            }
            Array("tiles", map.ToTileData());
            Array("map", map.ToMapData());
            Array("palettes", map.ToPaletteData());
            sb.Append($"#endif /* {upper}_H */\n");
            return sb.ToString();
        }
    }
}
