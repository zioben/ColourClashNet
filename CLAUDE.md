# CLAUDE.md

Guidance for Claude Code when working on this repository. Keep it short: rules here apply to every session.

## Project
ColourClashNet converts images for retro computers and consoles (.NET 10, C#): color reductions and platform modes,
text art, blob extraction, JSON pipelines with a command line tool (`ColourClashNetCli`), a WinForms application,
and exports of machine data and source code with separate viewers. See `README.md` for the full description and
`docs/` for the work plans.

| Project | Target | Role |
|-|-|-|
| `ColourClashLib` | net10.0 | transformations, palettes, text art, export and viewers (`Export/`, `Export/Viewers/`) |
| `ColourClashProcessing` | net10.0 | blobs, JSON pipelines (`Pipeline/`) |
| `ColourClashSupport` | net10.0 | logging (`LogMan`) |
| `ColourClashDrawings` | net10.0-windows | WinForms controls (`BitmapRender`, `ColorAnalyzer`) |
| `ColourClashNet` | net10.0-windows | main application |
| `ModuleTester` | net10.0-windows | manual test bench for every transformation |
| `ColourClash` | net10.0 | command line tool, example pipelines in `PipelineExamples/` |
| `XUnitTester` | net10.0-windows | xUnit v3 tests (self-hosted executable) |

## Language
- The owner writes in Italian: answer in Italian.
- Everything in the repository is in English (code, comments, XML docs, logs, commit messages, docs), except
  `README.it.md`, the Italian translation of `README.md`.

## Coding conventions
- Local variables, parameters and fields: camelCase, the name only, no type prefixes (`val`, not `sVal`).
- Properties: PascalCase.
- Never touch the `sClass`, `sMethod`, `sC`, `sM` variables taken from `nameof()` and used in the logs.
- Logs through `LogMan`, in English, with class and method (`sC`, `sM`), starting with the transformation type when
  available (`{Type} : ...`). Debug / trace for heavy steps; no logs inside pixel or nested loops; errors and
  exceptions logged with their details.
- XML docs on public types and members: short but precise, `<para/>` where needed.
- Option records are immutable (`init`) and JSON serializable (polymorphic `$type`); a browsable property must never
  return its own type (the PropertyGrid would recurse without end; `TestOptionRecords` checks it): use a method instead.
- Keep `README.md` and `README.it.md` up to date, in step, with every user visible change; plans go in `docs/` and get a progress note when done.

## WinForms pitfalls
- Do not split a UserControl or Form into extra partial files: the Visual Studio designer opens them and adds a
  `.resx` with the same resource name (build error MSB3577). Keep the code in the main file, in `#region`s.
- Designer files: keep the designer layout style; controls added at run time are fine.
- New designer properties of type `Color` and similar need a `DefaultValue` (error WFO1000).

## Build and test
```bash
dotnet build ColourClashNetSolution.sln
```
```bash
dotnet run --project XUnitTester/XUnitTester.csproj
```
- On Linux build with `-p:EnableWindowsTargeting=true`; the UI and `XUnitTester` run on Windows only, SkiaSharp cannot
  load images in the Linux container (the example pipelines are run by the CI).
- Assembler tests (`TestAssemblers`) need vasm (`VASM_M68K`) and ACME (`ACME`); they are skipped without them.
- The CI (`.github/workflows/ci.yml`, Windows) builds, builds ACME and vasm (vasm only when its release can be
  downloaded: the author changed its distribution in December 2026), runs the tests and every example pipeline.
  A change is done only when the CI is green.

## Workflow
- Work on a branch `claude/<topic>` from an up to date `master`; never commit to `master` directly.
- Commit and push the branch; open a pull request and merge it **only when the owner writes "unisci a master"**.
- The owner tests the UI on Windows: say clearly what could not be tried (UI, emulators, real machines).
- For large requests write a plan in `docs/` first, with numbered open questions; the owner answers them by number.
- Before working, `git pull` and check `git status`: the owner may have committed on the same branch.
- Hardware facts (palettes, file formats, memory layouts) written from memory must be marked "to verify" until
  checked against a reference; prefer files and documents attached by the owner.
- Machine exports write data only; viewers (assembly for every platform, BASIC for the 8 bit machines) are separate.
- Set aside: sprites, sprite overlays. The tile console mode (`TilePalettes`) is in master.
