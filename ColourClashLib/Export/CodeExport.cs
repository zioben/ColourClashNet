using ColourClashNet.Color;
using System.Globalization;
using System.Text;

namespace ColourClashNet.Export
{
    /// <summary>Languages of the source code exports.</summary>
    public enum CodeLanguage
    {
        /// <summary>C header.</summary>
        C,
        /// <summary>C++ header (constexpr std::array).</summary>
        Cpp,
        /// <summary>C# static class.</summary>
        CSharp,
        /// <summary>Python module.</summary>
        Python,
    }

    /// <summary>
    /// Generic exports of an <see cref="IndexedImage"/>: source code (C, C++, C#, Python) and text formats
    /// (hex dump, CSV, JSON, PPM, XPM).
    /// </summary>
    public static class CodeExport
    {
        #region Pixel data

        /// <summary>
        /// Pixel data in the format of <paramref name="options"/>: indexes (packed or not), RGB888 bytes or RGB565 values.
        /// </summary>
        /// <returns>The values, the bit size of a value (8 or 16) and the values per row.</returns>
        public static (int[] Values, int Bits, int PerRow) PixelValues(this IndexedImage image, ExportOptions options)
        {
            switch (options.PixelFormat)
            {
                case ExportPixelFormat.Rgb888:
                    {
                        var values = new int[image.Width * image.Height * 3];
                        for (int i = 0; i < image.Indexes.Length; i++)
                        {
                            int rgb = image.Palette[image.Indexes[i]];
                            values[i * 3] = rgb.ToR();
                            values[i * 3 + 1] = rgb.ToG();
                            values[i * 3 + 2] = rgb.ToB();
                        }
                        return (values, 8, image.Width * 3);
                    }
                case ExportPixelFormat.Rgb565:
                    return (image.Indexes.Select(i => Rgb565(image.Palette[i])).ToArray(), 16, image.Width);
                default:
                    {
                        int bits = options.PackPixels ? image.BitsPerPixel : 8;
                        if (bits == 8)
                            return (image.Indexes.Select(i => (int)i).ToArray(), 8, image.Width);
                        int perByte = 8 / bits;
                        int bytesPerRow = (image.Width + perByte - 1) / perByte;
                        var values = new int[bytesPerRow * image.Height];
                        for (int y = 0; y < image.Height; y++)
                            for (int x = 0; x < image.Width; x++)
                            {
                                // Leftmost pixel in the highest bits
                                int shift = 8 - bits * (x % perByte + 1);
                                values[y * bytesPerRow + x / perByte] |= image.Indexes[y * image.Width + x] << shift;
                            }
                        return (values, 8, bytesPerRow);
                    }
            }
        }

        /// <summary>RGB565 value of a color.</summary>
        public static int Rgb565(int rgb) => ((rgb.ToR() >> 3) << 11) | ((rgb.ToG() >> 2) << 5) | (rgb.ToB() >> 3);

        /// <summary>Description of the pixel data, for the comments.</summary>
        static string PixelDescription(IndexedImage image, ExportOptions options) => options.PixelFormat switch
        {
            ExportPixelFormat.Rgb888 => "3 bytes per pixel: red, green, blue",
            ExportPixelFormat.Rgb565 => "16 bits per pixel: RGB565",
            _ when options.PackPixels && image.BitsPerPixel < 8 => $"palette indexes packed to {image.BitsPerPixel} bits per pixel, leftmost pixel in the highest bits, rows start on a byte",
            _ => "one palette index per byte",
        };

        #endregion

        #region Source code

        /// <summary>
        /// Source code with the palette (0xRRGGBB values) and the pixel data.
        /// </summary>
        public static string ToSourceCode(this IndexedImage image, CodeLanguage language, ExportOptions options, string name, ExportMetadata? metadata = null)
        {
            var (values, bits, perRow) = image.PixelValues(options);
            var palette = image.Palette.Select(c => c & 0xFFFFFF).ToArray();
            int perLine = Math.Max(1, options.ValuesPerLine);
            string upper = name.ToUpperInvariant();
            var description = PixelDescription(image, options);
            var sb = new StringBuilder();
            string Values(IEnumerable<int> list, int digits, string indent)
            {
                var items = list.Select(v => $"0x{v.ToString($"X{digits}", CultureInfo.InvariantCulture)}").ToList();
                var lines = new List<string>();
                for (int i = 0; i < items.Count; i += perLine)
                    lines.Add(indent + string.Join(", ", items.Skip(i).Take(perLine)));
                return string.Join(",\n", lines);
            }
            IEnumerable<int[]> RowsOf() => Enumerable.Range(0, values.Length / perRow).Select(r => values.Skip(r * perRow).Take(perRow).ToArray());
            int digits = bits / 4;
            int rows = values.Length / perRow;

            switch (language)
            {
                case CodeLanguage.C:
                case CodeLanguage.Cpp:
                    {
                        bool cpp = language == CodeLanguage.Cpp;
                        string type = bits == 16 ? (cpp ? "std::uint16_t" : "uint16_t") : (cpp ? "std::uint8_t" : "uint8_t");
                        string paletteType = cpp ? "std::uint32_t" : "uint32_t";
                        sb.Append("/*\n").Append(metadata?.ToText(" * ") ?? "").Append($" * pixels: {description}\n */\n");
                        if (cpp)
                            sb.Append("#pragma once\n\n#include <array>\n#include <cstdint>\n\n");
                        else
                            sb.Append($"#ifndef {upper}_H\n#define {upper}_H\n\n#include <stdint.h>\n\n");
                        sb.Append($"#define {upper}_WIDTH {image.Width}\n#define {upper}_HEIGHT {image.Height}\n#define {upper}_COLORS {palette.Length}\n\n");
                        if (cpp)
                        {
                            sb.Append($"inline constexpr std::array<{paletteType}, {palette.Length}> {name}_palette = {{\n{Values(palette, 6, "    ")}\n}};\n\n");
                            if (options.Rows)
                            {
                                sb.Append($"inline constexpr std::array<std::array<{type}, {perRow}>, {rows}> {name}_pixels = {{{{\n");
                                sb.Append(string.Join(",\n", RowsOf().Select(r => $"    {{{{\n{Values(r, digits, "        ")}\n    }}}}")));
                                sb.Append("\n}};\n");
                            }
                            else
                                sb.Append($"inline constexpr std::array<{type}, {values.Length}> {name}_pixels = {{\n{Values(values, digits, "    ")}\n}};\n");
                        }
                        else
                        {
                            sb.Append($"static const {paletteType} {name}_palette[{palette.Length}] = {{\n{Values(palette, 6, "    ")}\n}};\n\n");
                            if (options.Rows)
                            {
                                sb.Append($"static const {type} {name}_pixels[{rows}][{perRow}] = {{\n");
                                sb.Append(string.Join(",\n", RowsOf().Select(r => $"    {{\n{Values(r, digits, "        ")}\n    }}")));
                                sb.Append("\n};\n");
                            }
                            else
                                sb.Append($"static const {type} {name}_pixels[{values.Length}] = {{\n{Values(values, digits, "    ")}\n}};\n");
                            sb.Append($"\n#endif /* {upper}_H */\n");
                        }
                        break;
                    }
                case CodeLanguage.CSharp:
                    {
                        string className = char.ToUpperInvariant(name[0]) + name[1..];
                        string type = bits == 16 ? "ushort" : "byte";
                        sb.Append(metadata?.ToText("// ") ?? "").Append($"// pixels: {description}\n\n");
                        sb.Append($"public static class {className}\n{{\n");
                        sb.Append($"    public const int Width = {image.Width};\n    public const int Height = {image.Height};\n    public const int Colors = {palette.Length};\n\n");
                        sb.Append($"    public static readonly uint[] Palette =\n    {{\n{Values(palette, 6, "        ")}\n    }};\n\n");
                        if (options.Rows)
                        {
                            sb.Append($"    public static readonly {type}[,] Pixels =\n    {{\n");
                            sb.Append(string.Join(",\n", RowsOf().Select(r => $"        {{\n{Values(r, digits, "            ")}\n        }}")));
                            sb.Append("\n    };\n");
                        }
                        else
                            sb.Append($"    public static readonly {type}[] Pixels =\n    {{\n{Values(values, digits, "        ")}\n    }};\n");
                        sb.Append("}\n");
                        break;
                    }
                case CodeLanguage.Python:
                    {
                        sb.Append(metadata?.ToText("# ") ?? "").Append($"# pixels: {description}\n\n");
                        sb.Append($"{upper}_WIDTH = {image.Width}\n{upper}_HEIGHT = {image.Height}\n{upper}_COLORS = {palette.Length}\n\n");
                        string open = options.Python == PythonContainer.Tuple ? "(" : "[", close = options.Python == PythonContainer.Tuple ? ")" : "]";
                        sb.Append($"{name}_palette = {open}\n{Values(palette, 6, "    ")},\n{close}\n\n");
                        bool asBytes = options.Python == PythonContainer.Bytes && bits == 8;
                        string Container(string content, string indent) => asBytes
                            ? $"bytes((\n{content},\n{indent}))"
                            : $"{open}\n{content},\n{indent}{close}";
                        if (options.Rows)
                        {
                            string outerOpen = options.Python == PythonContainer.Tuple ? "(" : "[", outerClose = options.Python == PythonContainer.Tuple ? ")" : "]";
                            sb.Append($"{name}_pixels = {outerOpen}\n");
                            foreach (var row in RowsOf())
                                sb.Append("    ").Append(Container(Values(row, digits, "        "), "    ")).Append(",\n");
                            sb.Append($"{outerClose}\n");
                        }
                        else
                            sb.Append($"{name}_pixels = ").Append(Container(Values(values, digits, "    "), "")).Append('\n');
                        break;
                    }
            }
            return sb.ToString();
        }

        #endregion

        #region Text formats

        /// <summary>Hex dump of the pixel data: offset and 16 bytes per line.</summary>
        public static string ToHexDump(this IndexedImage image, ExportOptions options, ExportMetadata? metadata = null)
        {
            var (values, bits, _) = image.PixelValues(options);
            var bytes = bits == 16 ? values.SelectMany(v => new[] { v >> 8, v & 0xFF }).ToArray() : values;
            var sb = new StringBuilder(metadata?.ToText("# ") ?? "");
            sb.Append($"# pixels: {PixelDescription(image, options)}{(bits == 16 ? ", big endian" : "")}\n");
            sb.Append("# palette: ").Append(string.Join(" ", image.Palette.Select(c => (c & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture)))).Append('\n');
            for (int i = 0; i < bytes.Length; i += 16)
            {
                sb.Append(i.ToString("X8", CultureInfo.InvariantCulture)).Append(": ");
                sb.Append(string.Join(" ", bytes.Skip(i).Take(16).Select(b => b.ToString("X2", CultureInfo.InvariantCulture)))).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>CSV: one line per image row with the palette indexes.</summary>
        public static string ToCsv(this IndexedImage image)
        {
            var sb = new StringBuilder();
            for (int y = 0; y < image.Height; y++)
                sb.Append(string.Join(",", Enumerable.Range(0, image.Width).Select(x => image.Indexes[y * image.Width + x]))).Append('\n');
            return sb.ToString();
        }

        /// <summary>JSON: width, height, palette ("#RRGGBB") and the index rows.</summary>
        public static string ToJson(this IndexedImage image, ExportMetadata? metadata = null)
        {
            var sb = new StringBuilder("{\n");
            if (metadata != null)
            {
                sb.Append("  \"metadata\": {\n");
                sb.Append(string.Join(",\n", metadata.Entries.Select(e => $"    {Quote(e.Key)}: {Quote(e.Value)}")));
                sb.Append("\n  },\n");
            }
            sb.Append($"  \"width\": {image.Width},\n  \"height\": {image.Height},\n");
            sb.Append("  \"palette\": [").Append(string.Join(", ", image.Palette.Select(c => $"\"#{c & 0xFFFFFF:X6}\""))).Append("],\n");
            sb.Append("  \"pixels\": [\n");
            sb.Append(string.Join(",\n", Enumerable.Range(0, image.Height).Select(y =>
                "    [" + string.Join(", ", Enumerable.Range(0, image.Width).Select(x => image.Indexes[y * image.Width + x])) + "]")));
            sb.Append("\n  ]\n}\n");
            return sb.ToString();
        }

        static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        /// <summary>PPM P3 (plain text RGB).</summary>
        public static string ToPpm(this IndexedImage image)
        {
            var sb = new StringBuilder($"P3\n# ColourClashNet export\n{image.Width} {image.Height}\n255\n");
            for (int y = 0; y < image.Height; y++)
            {
                sb.Append(string.Join(" ", Enumerable.Range(0, image.Width).Select(x =>
                {
                    int rgb = image.Palette[image.Indexes[y * image.Width + x]];
                    return $"{rgb.ToR()} {rgb.ToG()} {rgb.ToB()}";
                })));
                sb.Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>XPM3: a text image format that is C source too.</summary>
        public static string ToXpm(this IndexedImage image, string name)
        {
            const string symbols = ".#abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789+@$%&*=-;:>,<'[]{}|^~_/()!?";
            int perPixel = image.Palette.Count <= symbols.Length ? 1 : 2;
            string Code(int index) => perPixel == 1
                ? symbols[index].ToString()
                : $"{symbols[index / symbols.Length]}{symbols[index % symbols.Length]}";
            var sb = new StringBuilder($"/* XPM */\nstatic char *{name}[] = {{\n");
            sb.Append($"\"{image.Width} {image.Height} {image.Palette.Count} {perPixel}\",\n");
            for (int i = 0; i < image.Palette.Count; i++)
                sb.Append($"\"{Code(i)} c #{image.Palette[i] & 0xFFFFFF:X6}\",\n");
            for (int y = 0; y < image.Height; y++)
            {
                sb.Append('"');
                for (int x = 0; x < image.Width; x++)
                    sb.Append(Code(image.Indexes[y * image.Width + x]));
                sb.Append(y < image.Height - 1 ? "\",\n" : "\"\n");
            }
            sb.Append("};\n");
            return sb.ToString();
        }

        #endregion
    }
}
