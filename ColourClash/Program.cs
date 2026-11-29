using ColourClashNet.Color;
using ColourClashNet.Color.Transformation;
using ColourClashNet.Export;
using ColourClashNet.Export.Viewers;
using ColourClashNet.Imaging;
using ColourClashNet.Imaging.Text;
using ColourClashNet.Log;
using ColourClashNet.Pipeline;
using System.Reflection;
using System.Text.Json;

namespace ColourClash
{
    /// <summary>
    /// Command line front-end: runs, validates and creates JSON processing pipelines.
    /// <para/>
    /// Exit codes: 0 success, 1 the pipeline failed or is invalid, 2 wrong command line or unreadable file.
    /// </summary>
    internal static class Program
    {
        const int ExitOk = 0;
        const int ExitFailed = 1;
        const int ExitUsage = 2;

        static int Main(string[] args)
        {
            if (args.Length == 0 || args[0] is "help" or "--help" or "-h" or "/?")
            {
                Help();
                return args.Length == 0 ? ExitUsage : ExitOk;
            }
            try
            {
                var command = args[0].ToLowerInvariant();
                var arguments = CommandLine.Parse(args.Skip(1).ToArray());
                if (arguments.Has("verbose"))
                    EnableConsoleLog();
                return command switch
                {
                    "run" => Run(arguments),
                    "validate" => Validate(arguments),
                    "template" => Template(arguments),
                    "list" => List(),
                    "charset" => Charset(arguments),
                    "formats" => Formats(),
                    _ => Usage($"unknown command '{args[0]}'"),
                };
            }
            catch (ArgumentException ex)
            {
                return Usage(ex.Message);
            }
        }

        /// <summary>
        /// <c>run pipeline.json|folder ... [--input file] [--output file] [--verbose]</c>
        /// <para/>
        /// Several files or folders (every <c>*.json</c> inside, recursively, except the <c>*.charset.json</c> descriptors) are run one after the other;
        /// <c>--input</c> and <c>--output</c> need a single pipeline.
        /// </summary>
        static int Run(CommandLine arguments)
        {
            var files = ExpandFiles(arguments);
            if (files.Count > 1)
            {
                if (arguments.Has("input") || arguments.Has("output"))
                    throw new ArgumentException("--input and --output need a single pipeline file");
                int failed = 0;
                foreach (var file in files)
                {
                    Console.WriteLine($"=== {file}");
                    if (RunFile(file, arguments) != ExitOk)
                        failed++;
                }
                Console.WriteLine($"{files.Count - failed} of {files.Count} pipelines completed");
                return failed == 0 ? ExitOk : ExitFailed;
            }
            return RunFile(files[0], arguments);
        }

        /// <summary>
        /// Runs one pipeline file.
        /// </summary>
        static int RunFile(string file, CommandLine arguments)
        {
            var pipeline = LoadPipeline(file);
            if (pipeline == null)
                return ExitUsage;
            if (arguments.Value("input") is string input)
                pipeline = pipeline.WithInput(Path.GetFullPath(input));
            if (arguments.Value("output") is string output)
                pipeline = pipeline.WithOutput(Path.GetFullPath(output));

            var runner = new PipelineRunner { BaseDirectory = Path.GetDirectoryName(Path.GetFullPath(file)) ?? string.Empty };
            runner.StepStarted += (s, e) => Console.WriteLine($"[{e.Number}/{e.Count}] {e.Step}");
            runner.StepCompleted += (s, e) => Console.WriteLine($"      {(e.Result!.IsSuccess ? "ok" : "FAILED")} : {e.Result.Message} ({e.Result.ProcessingTimeMilliseconds:f0} ms)");

            using var cts = new CancellationTokenSource();
            // Ctrl+C cancels the run cleanly instead of killing the process
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };
            var result = runner.Run(pipeline, null, cts.Token);
            Console.WriteLine(result.IsSuccess
                ? $"Completed in {result.ProcessingTimeMilliseconds:f0} ms"
                : $"FAILED : {result.Message}");
            return result.IsSuccess ? ExitOk : ExitFailed;
        }

        /// <summary>
        /// <c>validate pipeline.json|folder ...</c>: checks every pipeline without running it.
        /// </summary>
        static int Validate(CommandLine arguments)
        {
            int result = ExitOk;
            foreach (var file in ExpandFiles(arguments))
            {
                var pipeline = LoadPipeline(file);
                if (pipeline == null)
                {
                    result = ExitUsage;
                    continue;
                }
                var errors = pipeline.Validate().ToList();
                if (errors.Count == 0)
                {
                    Console.WriteLine($"{file} : valid, version {pipeline.Version}, {pipeline.Steps.Count} steps");
                    foreach (var step in pipeline.Steps)
                        Console.WriteLine($"  - {step}");
                    continue;
                }
                Console.Error.WriteLine($"{file} : {errors.Count} problems");
                foreach (var error in errors)
                    Console.Error.WriteLine($"  - {error}");
                if (result == ExitOk)
                    result = ExitFailed;
            }
            return result;
        }

        /// <summary>
        /// Extension of the character set descriptors, skipped when a folder is expanded.
        /// </summary>
        const string CharsetExtension = ".charset.json";

        /// <summary>
        /// Pipeline files named on the command line: files as they are, folders expanded to their <c>*.json</c> files.
        /// </summary>
        /// <exception cref="ArgumentException">No file given, or a path that does not exist.</exception>
        static List<string> ExpandFiles(CommandLine arguments)
        {
            var files = new List<string>();
            foreach (var path in arguments.AllPositional)
            {
                if (Directory.Exists(path))
                    files.AddRange(Directory.GetFiles(path, "*.json", SearchOption.AllDirectories)
                        // Character set descriptors live next to the pipelines but are not pipelines
                        .Where(f => !f.EndsWith(CharsetExtension, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
                else if (File.Exists(path))
                    files.Add(path);
                else
                    throw new ArgumentException($"'{path}' does not exist");
            }
            if (files.Count == 0)
                throw new ArgumentException("missing pipeline file or folder");
            return files;
        }

        /// <summary>
        /// <c>template TransformationType [--input file] [--output file]</c>: prints a pipeline with the default options.
        /// </summary>
        static int Template(CommandLine arguments)
        {
            var typeName = arguments.Positional(0) ?? throw new ArgumentException("template needs a transformation type (see 'list')");
            if (!Enum.TryParse<ColorTransformType>(typeName, true, out var type) &&
                !Enum.TryParse($"ColorReduction{typeName}", true, out type))
                throw new ArgumentException($"unknown transformation type '{typeName}' (see 'list')");

            var pipeline = new PipelineDefinition
            {
                Name = $"{type} template",
                Description = "Created by 'ColourClash template': edit the steps and the options as needed",
                Steps = new PipelineStep[]
                {
                    new LoadStep { File = arguments.Value("input") ?? "input.png" },
                    new ResizeStep { Width = 320, Height = 0, Mode = ResizeMode.Average, Label = "optional: remove it to keep the size" },
                    new TransformStep { Options = TransformOptions.CreateDefault(type) },
                    new SaveStep { File = arguments.Value("output") ?? "output.png" },
                },
            };
            Console.WriteLine(PipelineSerializer.Serialize(pipeline));
            return ExitOk;
        }

        /// <summary>
        /// <c>list</c>: prints the transformation types usable in a template.
        /// </summary>
        static int List()
        {
            const string prefix = "ColorReduction";
            foreach (var type in Enum.GetValues<ColorTransformType>().Where(t => t != ColorTransformType.None))
            {
                var name = type.ToString();
                Console.WriteLine(name.StartsWith(prefix) ? $"{name[prefix.Length..],-16} ({name})" : name);
            }
            return ExitOk;
        }

        /// <summary>
        /// <c>formats</c>: prints the export formats (<c>Export</c> step) and the viewers (<c>Viewer</c> step).
        /// </summary>
        static int Formats()
        {
            Console.WriteLine("Export formats (Export step):");
            foreach (var format in ExportRegistry.Formats)
                Console.WriteLine($"  {format.Id,-20} {format.Extension,-9} {format.Description}");
            Console.WriteLine();
            Console.WriteLine("Viewers (Viewer step), with the export format of the data they read:");
            foreach (var viewer in ViewerRegistry.Viewers)
                Console.WriteLine($"  {viewer.Id,-20} {viewer.Language,-17} data {viewer.DataFormatId ?? "(included)",-16} {viewer.Description}");
            return ExitOk;
        }

        /// <summary>
        /// <c>charset [name|file] [--output sheet.png]</c>: lists the built-in character sets, or writes a set as a tile sheet
        /// image plus its <c>.json</c> descriptor, ready to be edited and used as <c>CharacterSetFile</c>.
        /// </summary>
        static int Charset(CommandLine arguments)
        {
            var name = arguments.Positional(0);
            if (name == null)
            {
                foreach (var set in Enum.GetValues<BuiltInCharacterSet>().Select(CharacterSet.BuiltIn))
                    Console.WriteLine($"{set.Name,-14} {set.Glyphs.Count,3} glyphs {set.GlyphWidth}x{set.GlyphHeight}  {set.Description}");
                return ExitOk;
            }
            CharacterSet characterSet;
            if (Enum.TryParse<BuiltInCharacterSet>(name, true, out var builtIn))
                characterSet = CharacterSet.BuiltIn(builtIn);
            else if (File.Exists(name))
                characterSet = CharacterSet.Load(name);
            else
                throw new ArgumentException($"unknown character set '{name}' (run 'charset' for the list)");

            var output = Path.GetFullPath(arguments.Value("output") ?? $"{characterSet.Name}.png");
            var folder = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);
            if (!ImageTools.SaveImage(characterSet.ToTileSheet(), output, ImageSaveFormat.Png))
            {
                Console.Error.WriteLine($"cannot write {output}");
                return ExitFailed;
            }
            var descriptorFile = Path.ChangeExtension(output, CharsetExtension);
            var json = JsonSerializer.Serialize(characterSet.ToDescriptor(Path.GetFileName(output)), TransformOptionsSerializer.CreateJsonOptions());
            File.WriteAllText(descriptorFile, json);
            Console.WriteLine($"{characterSet} written to {output} and {descriptorFile}");
            return ExitOk;
        }

        /// <summary>
        /// Loads a pipeline file; prints the error and returns null when it cannot.
        /// </summary>
        static PipelineDefinition? LoadPipeline(string file)
        {
            try
            {
                return PipelineSerializer.Load(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                Console.Error.WriteLine($"{file} : {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Prints the log messages (debug and above) on the console.
        /// </summary>
        static void EnableConsoleLog()
        {
            LogMan.MinLogLevel = LogLevel.Debug;
            LogMan.OnLogMessage += (s, e) => Console.Error.WriteLine(e.Message.TrimEnd());
        }

        /// <summary>
        /// Prints an error and the help.
        /// </summary>
        static int Usage(string error)
        {
            Console.Error.WriteLine($"Error : {error}");
            Console.Error.WriteLine();
            Help();
            return ExitUsage;
        }

        /// <summary>
        /// Prints the command line syntax.
        /// </summary>
        static void Help()
        {
            var name = Assembly.GetExecutingAssembly().GetName();
            Console.WriteLine($"{name.Name} {name.Version} - retro image conversion pipelines");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine($"  {name.Name} run <pipeline.json | folder> ... [--input <image>] [--output <image>] [--verbose]");
            Console.WriteLine("      runs the pipelines (a folder: every *.json inside);");
            Console.WriteLine("      with a single pipeline, --input replaces the first load step and --output the last save step");
            Console.WriteLine($"  {name.Name} validate <pipeline.json | folder> ...");
            Console.WriteLine("      checks the pipelines without running them");
            Console.WriteLine($"  {name.Name} template <transformation> [--input <image>] [--output <image>]");
            Console.WriteLine("      prints a pipeline with the default options of a transformation (redirect it to a .json file)");
            Console.WriteLine($"  {name.Name} list");
            Console.WriteLine("      lists the transformations");
            Console.WriteLine($"  {name.Name} formats");
            Console.WriteLine("      lists the export formats and the viewers (Export and Viewer steps of a pipeline)");
            Console.WriteLine($"  {name.Name} charset [<set | file>] [--output <sheet.png>]");
            Console.WriteLine("      lists the character sets, or writes one as an editable tile sheet with its .json descriptor");
            Console.WriteLine();
            Console.WriteLine("Relative paths in a pipeline are relative to the folder of the pipeline file.");
            Console.WriteLine("Exit codes: 0 success, 1 pipeline failed or invalid, 2 wrong command line or unreadable file.");
        }
    }

    /// <summary>
    /// Minimal command line parser: positional arguments plus <c>--name value</c> options and <c>--flag</c> switches.
    /// </summary>
    sealed class CommandLine
    {
        // Options that take a value; any other --name is a switch
        static readonly HashSet<string> valueOptions = new(StringComparer.OrdinalIgnoreCase) { "input", "output" };

        readonly List<string> positional = new();
        readonly Dictionary<string, string?> options = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Parses the arguments after the command name.
        /// </summary>
        /// <exception cref="ArgumentException">An option is missing its value.</exception>
        public static CommandLine Parse(string[] args)
        {
            var commandLine = new CommandLine();
            for (int i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                if (arg.StartsWith("--"))
                {
                    var name = arg[2..];
                    if (valueOptions.Contains(name))
                    {
                        if (i + 1 >= args.Length)
                            throw new ArgumentException($"option --{name} needs a value");
                        commandLine.options[name] = args[++i];
                    }
                    else
                    {
                        commandLine.options[name] = null;
                    }
                }
                else
                {
                    commandLine.positional.Add(arg);
                }
            }
            return commandLine;
        }

        /// <summary>All the positional arguments.</summary>
        public IReadOnlyList<string> AllPositional => positional;

        /// <summary>Positional argument <paramref name="index"/>, or null.</summary>
        public string? Positional(int index) => index < positional.Count ? positional[index] : null;

        /// <summary>Value of the option <paramref name="name"/>, or null.</summary>
        public string? Value(string name) => options.TryGetValue(name, out var value) ? value : null;

        /// <summary>True when the switch or option <paramref name="name"/> is present.</summary>
        public bool Has(string name) => options.ContainsKey(name);
    }
}
