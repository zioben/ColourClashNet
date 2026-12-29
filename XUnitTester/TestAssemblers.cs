using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using System.Diagnostics;
using Xunit;

namespace XUnitTester
{
    /// <summary>
    /// Assembles the generated sources with the real assemblers and checks that the programs hold the exported data.
    /// <para/>
    /// vasm (68000, Motorola syntax) is found through the <c>VASM_M68K</c> environment variable or <c>vasmm68k_mot</c> on the
    /// PATH; ACME through <c>ACME</c> or <c>acme</c> on the PATH. Without the assembler the test is skipped
    /// (the CI builds both, see <c>.github/workflows/ci.yml</c>).
    /// </summary>
    public class TestAssemblers
    {
        static ImageData Gradient(int width, int height)
        {
            var matrix = new int[height, width];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    matrix[y, x] = ColorIntExt.FromRGB(x * 255 / width, y * 255 / height, (x + y) * 255 / (width + height));
            return new ImageData().Create(matrix);
        }

        /// <summary>Path of a tool: the environment variable, or the executable found on the PATH; null when missing.</summary>
        static string? FindTool(string variable, string executable)
        {
            var path = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                return path;
            foreach (var folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                foreach (var name in new[] { executable, executable + ".exe" })
                {
                    var candidate = Path.Combine(folder.Trim(), name);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            return null;
        }

        /// <summary>Runs a tool in <paramref name="folder"/>; fails the test with its output when the exit code is not 0.</summary>
        static void Run(string tool, string folder, params string[] arguments)
        {
            var info = new ProcessStartInfo(tool) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in arguments)
                info.ArgumentList.Add(argument);
            using var process = Process.Start(info)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            Assert.True(process.WaitForExit(60000), $"{Path.GetFileName(tool)} did not finish");
            Assert.True(process.ExitCode == 0, $"{Path.GetFileName(tool)} {string.Join(" ", arguments)} failed:\n{output.Result}\n{error.Result}");
        }

        /// <summary>True when <paramref name="data"/> appears in <paramref name="program"/>.</summary>
        static bool Contains(byte[] program, byte[] data) => program.AsSpan().IndexOf(data) >= 0;

        static string TempFolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"cc_asm_{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            return folder;
        }

        /// <summary>Runs a transformation and returns the image and its machine data.</summary>
        static (ImageData Image, TransformOptions Options, IReadOnlyList<object> Data) Transform(ImageData source, TransformOptions options)
        {
            using var transform = ColorTransformBase.CreateTransform(options);
            var result = transform.Process(source);
            Assert.True(result.IsSuccess, result.Message);
            return (result.DataOut!, options, MachineDataResolver.Collect(transform));
        }

        [Theory]
        [InlineData("ham6", false)]
        [InlineData("ehb", true)]
        [InlineData("scanline", false)]
        public void Amiga_AsmOneViewer_Assembles(string kind, bool interleaved)
        {
            var vasm = FindTool("VASM_M68K", "vasmm68k_mot");
            Assert.SkipWhen(vasm == null, "vasm (vasmm68k_mot) not found: set VASM_M68K");
            TransformOptions options = kind switch
            {
                "ham6" => new AmigaOptions { VideoMode = ColorTransformCbmAmiga.EnumAmigaVideoMode.Ham6 },
                "ehb" => new AmigaOptions { VideoMode = ColorTransformCbmAmiga.EnumAmigaVideoMode.ExtraHalfBright },
                _ => new ScanlineOptions { ChunkHeight = 16 },
            };
            var (image, transformOptions, data) = Transform(Gradient(320, kind == "scanline" ? 200 : 256), options);
            var folder = TempFolder();
            try
            {
                var exportOptions = new ExportOptions { PaletteBits = 12, Interleaved = interleaved };
                ExportRegistry.Export("Amiga.AsmOne", Path.Combine(folder, "pic.s"), image, transformOptions, data, exportOptions);
                ViewerRegistry.Write("Amiga.AsmOne", Path.Combine(folder, "pic-viewer.s"), image, transformOptions, data);
                ExportRegistry.Export(interleaved ? "Amiga.Ibpl" : "Amiga.Bpl", Path.Combine(folder, interleaved ? "pic.ibpl" : "pic.bpl"), image, transformOptions, data, exportOptions);

                Run(vasm!, folder, "-Fhunkexe", "-kick1hunks", "-nosym", "-quiet", "-o", "pic.exe", "pic-viewer.s");
                var program = File.ReadAllBytes(Path.Combine(folder, "pic.exe"));
                Assert.Equal(new byte[] { 0x00, 0x00, 0x03, 0xF3 }, program[..4]); // HUNK_HEADER
                Assert.True(Contains(program, File.ReadAllBytes(Path.Combine(folder, interleaved ? "pic.ibpl" : "pic.bpl"))), "the bitplanes are not in the program");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Amiga_BootBlock_MatchesSource()
        {
            var vasm = FindTool("VASM_M68K", "vasmm68k_mot");
            Assert.SkipWhen(vasm == null, "vasm (vasmm68k_mot) not found: set VASM_M68K");
            var folder = TempFolder();
            try
            {
                File.WriteAllText(Path.Combine(folder, "boot.s"), AmigaDisk.BootSource.Replace("\r\n", "\n"));
                Run(vasm!, folder, "-Fbin", "-no-opt", "-quiet", "-o", "boot.bin", "boot.s");
                Assert.Equal(AmigaDisk.BootCode.ToArray(), File.ReadAllBytes(Path.Combine(folder, "boot.bin")));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void Amiga_AgaData_Assembles()
        {
            var vasm = FindTool("VASM_M68K", "vasmm68k_mot");
            Assert.SkipWhen(vasm == null, "vasm (vasmm68k_mot) not found: set VASM_M68K");
            var (image, options, data) = Transform(Gradient(320, 64), new ClusteringOptions { MaxColors = 256, TrainingLoops = 1 });
            var folder = TempFolder();
            try
            {
                ExportRegistry.Export("Amiga.AsmOne", Path.Combine(folder, "aga.s"), image, options, data, new ExportOptions { Fetch = AgaFetchMode.X4, Interleaved = true });
                Run(vasm!, folder, "-Fhunk", "-quiet", "-o", "aga.o", "aga.s");
                // At least one 320x64 plane (64 bytes per row with the 4x fetch alignment)
                Assert.True(new FileInfo(Path.Combine(folder, "aga.o")).Length > 40 * 64);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Fact]
        public void AtariSt_DevpacViewer_Assembles()
        {
            var vasm = FindTool("VASM_M68K", "vasmm68k_mot");
            Assert.SkipWhen(vasm == null, "vasm (vasmm68k_mot) not found: set VASM_M68K");
            var (image, options, data) = Transform(Gradient(320, 200), new ClusteringOptions { MaxColors = 16 });
            var folder = TempFolder();
            try
            {
                ExportRegistry.Export("AtariSt.Devpac", Path.Combine(folder, "pic.s"), image, options, data);
                ExportRegistry.Export("AtariSt.Raw", Path.Combine(folder, "pic.raw"), image, options, data);
                ViewerRegistry.Write("AtariSt.Devpac", Path.Combine(folder, "pic-viewer.s"), image, options, data);

                Run(vasm!, folder, "-Ftos", "-devpac", "-quiet", "-o", "pic.tos", "pic-viewer.s");
                var program = File.ReadAllBytes(Path.Combine(folder, "pic.tos"));
                Assert.Equal(new byte[] { 0x60, 0x1A }, program[..2]); // GEMDOS program header
                Assert.True(Contains(program, File.ReadAllBytes(Path.Combine(folder, "pic.raw"))), "the screen is not in the program");
                Assert.True(Contains(program, File.ReadAllBytes(Path.Combine(folder, "pic.pal"))), "the palette is not in the program");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void C64_AcmeViewers_Assemble(bool text, bool multicolorText)
        {
            var acme = FindTool("ACME", "acme");
            Assert.SkipWhen(acme == null, "ACME not found: set ACME or put acme on the PATH");
            var options = new C64Options
            {
                VideoMode = !text ? ColorTransformCbm64.C64VideoMode.Multicolor
                    : multicolorText ? ColorTransformCbm64.C64VideoMode.TextPetsciiUpperMulticolor : ColorTransformCbm64.C64VideoMode.TextPetsciiUpper,
            };
            var (image, transformOptions, data) = Transform(Gradient(320, 200), options);
            var folder = TempFolder();
            try
            {
                string group = text ? "C64Text" : "C64";
                ExportRegistry.Export($"{group}.Acme", Path.Combine(folder, "pic.asm"), image, transformOptions, data);
                ExportRegistry.Export($"{group}.Prg", Path.Combine(folder, "pic.prg"), image, transformOptions, data);
                ViewerRegistry.Write($"{group}.Acme", Path.Combine(folder, "viewer.asm"), image, transformOptions, data, new ViewerOptions { DataFile = "pic.asm" });

                Run(acme!, folder, "viewer.asm");
                var program = File.ReadAllBytes(Path.Combine(folder, "viewer.prg"));
                Assert.Equal(new byte[] { 0x01, 0x08 }, program[..2]);
                // The binary for the BASIC viewer holds the same screen RAM bytes
                var binary = File.ReadAllBytes(Path.Combine(folder, "pic.prg"));
                Assert.True(Contains(program, binary[2..1002]), "the screen RAM is not in the program");
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
