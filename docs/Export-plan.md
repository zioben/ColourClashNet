# Export – work plan

Status: **implemented** (phases 1-4); see the README section "Export". Notes at the end.

## 0. Decisions

| Topic | Decision |
|-|-|
| Amiga raw extensions | `.bpl` sequential planes, `.ibpl` interleaved planes |
| Assembler dialects | AsmOne (68000), ACME (6502), sjasmplus (Z80); the others later |
| BASIC | small data (characters, text screens) in `DATA` lines; large data (bitmaps): a short BASIC loader for the binary file |
| Amiga palette | selectable 24 bit (AGA) or 12 bit (OCS/ECS); converting 24 to 12 bit drops the low bits |
| Viewers | separate source files that include the data file (`INCBIN` / `!binary` / `incbin`), not mixed with the data |
| Metadata | every raw file gets a `.txt` description next to it (section 3.0) |
| Sprites | **paused**: Amiga and C64 sprites are left out until resumed |
| Machine data | kept by the transformations as machine data models (section 2.2), not as raw bytes |


Goal: write the result of a transformation in the formats that programmers and the real machines use:
source code, text, platform files and assembly sources.

## 1. Requested formats

| Group | Format | Content |
|-|-|-|
| Generic | C, C++, C#, Python source | pixel data (palette indexes or colors) and palette as arrays / tuples |
| Generic | Text formats | hex dump, CSV, JSON, PPM P3, XPM (an image format that is C source too) |
| Amiga | IFF ILBM | `FORM ILBM` with `BMHD`, `CMAP`, `CAMG` (HAM, EHB, hires, lace), `BODY` raw or ByteRun1 |
| Amiga | AsmOne source | `SECTION ...,DATA_C`, `CNOP 0,2/4/8` for the AGA fetch modes 1x/2x/4x, bitplanes, palette, sprites |
| Amiga | Raw files | bitplanes (sequential and interleaved), palette, hardware sprites |
| C64 | Koala Painter | multicolor bitmap, `$6000` load address, 10003 bytes |
| C64 | Raw files | bitmap, screen RAM, color RAM; sprites (64 bytes each) |
| C64 | 6502 (6510) assembly source | the data plus a small viewer |
| C64 | BASIC program | `DATA` lines read with `READ` / `POKE` |
| ZX Spectrum, Amstrad CPC | Z80 assembly source | the screen data in the machine layout plus a small viewer |

### Notes on the requested specifications

- **Extensions**: `.bmp` is the Windows bitmap that the program already writes, and some systems open any `.bmp` file
  with an image viewer. Proposed names, consistent with the existing `.bpl`, `.rgb12`, `.rgb24`:

  | Content | Proposed | Requested |
  |-|-|-|
  | Amiga bitplanes, sequential | `.bpl` (already used) **chosen** | `.bmp` |
  | Amiga bitplanes, interleaved | `.ibpl` **chosen** | `.bmpi` |
  | Amiga palette | `.pal` (12 bit words for OCS/ECS, 24 bit for AGA) plus the existing `.rgb12` / `.rgb24` | `.pal` |
  | Amiga sprites | `.sprt` | `.sprt` |
  | C64 bitmap, screen, color | `.bitmap`, `.screen`, `.color`, or one `.bin` with a fixed layout | `.bmp` |
  | C64 sprites | `.spr` (64 bytes per sprite, the most common layout) | `.sprt` |

  The names stay configurable: the export options take the file name.
- **CPU**: the C64 CPU is the 6510 (a 6502 with an I/O port); the source is 6502 assembly. "6810" is probably a typo.
- **BASIC limits**: C64 BASIC has about 38 KB free and `DATA` lines take about 4 bytes of text per byte of data.
  A 10 KB bitmap does not fit, and `READ`/`POKE` loads about 300 bytes a second.
  BASIC is practical for sprites, a character set, a text screen (2 KB) and small blocks. For a bitmap the BASIC
  program would load a binary file (`LOAD "PIC",8,1`) instead of carrying the data.
- **Viewers** are separate sources: `viewer.s` / `viewer.asm` include the exported data file, so the data can be used
  in any other program unchanged.
- **Assembler dialects** differ in their directives (`dc.b` / `.byte` / `!byte` / `defb` / `db`):

  | CPU | Proposed dialects |
  |-|-|
  | 68000 | AsmOne / AsmPro / Devpac (same syntax), vasm |
  | 6502 | ACME, KickAssembler, 64tass, ca65 |
  | Z80 | sjasmplus, Pasmo, z80asm (`defb` / `db`) |

- **Machine data, not only images**: some formats need data that cannot be read back from the output image.
  HAM control bits, the choice of the C64 multicolor background and the CGA composite pixel pairs are examples.
  The transformation must provide that data.

## 2. Architecture

The proposal to use extension methods works well, on one condition: the methods extend the **machine data models**,
not the image. In that case the compiler matches the formats to the transformations:
`c64Bitmap.ToKoala()` exists only for C64 data, `planar.ToIlbm()` only for Amiga planes.
A small registry adds the runtime matching needed by the UI menu and by the pipeline, which only know the transformation.

```
Transformation ──► machine data model ──► export extension methods ──► bytes / text / files
   (C64, Amiga,      (C64Bitmap,             (ToKoala, ToIlbm,
    ZX, CPC, ...)     AmigaPlanar, ...)        ToAsmOne, ToCode, ...)
        ▲                                              │
        └── encoder: image + platform settings ────────┘ registry: formats available for a model
```

### 2.1 Machine data models (`ColourClashLib/Export/Models`)

| Model | Content | Produced by |
|-|-|-|
| `IndexedImage` | width, height, indexes per pixel, palette | every transformation (generic) |
| `AmigaPlanarImage` | width (word aligned), height, depth 1-8, plane data, palette, mode (lores/hires/lace, HAM6, HAM8, EHB), palette per line (copper) | Amiga, scanline transformations, any image with ≤ 256 colors |
| `AmigaSprite` | 16 pixels wide (32/64 on AGA), height, 2 planes, 3 colors + transparent, attached pairs for 15 colors | blobs, small images |
| `C64Bitmap` | mode (hires / multicolor), bitmap 8000 bytes, screen RAM 1000, color RAM 1000, background | C64 transformation |
| `C64Sprite` | 24x21 hires or 12x21 multicolor, 63 bytes, sprite color, the two shared multicolors | blobs, small images |
| `TextScreen` | already exists: codes and colors per cell | AsciiArt, C64 text modes |
| `ZxScreen` | 6144 bytes bitmap in the Spectrum line order, 768 attributes (ink, paper, bright, flash) | ZX transformation |
| `CpcScreen` | mode 0/1/2, 16 KB screen in the CPC line order, inks (hardware and firmware numbers) | CPC transformation |

The models are immutable classes with a `Validate()` method, like the option records.

### 2.2 Model sources

- An interface `IMachineDataSource { IReadOnlyList<object> MachineData { get; } }` generalizes `ITextScreenSource`.
  Every platform transformation fills it with the data it computed: exact, including HAM codes and background choices.
- **Machine data kept by the transformations**: yes, as models, not as raw bytes. A model holds what the transformation
  decided (palette, pixel indexes or codes, per cell colors) and costs about one byte per pixel; the bytes of every
  format are computed on export, so one model serves ILBM, raw, AsmOne and code without keeping several copies.
  Reconstructing everything from the output image is not reliable: a HAM pixel can often be produced by more than one
  code, and the C64 background or the order of the cell colors are choices that the image does not show.
  The transformations need these changes:

  | Transformation | Kept | Change |
  |-|-|-|
  | Amiga HAM6 / HAM8 | base palette (16 / 64 colors) and the code of every pixel (base index, or modify R/G/B + value) | `ToHam` records the chosen code next to the displayed color |
  | Amiga EHB | 32 base colors and the index (0-63) of every pixel | index map from the EHB clustering |
  | Scanline (copper) | palette of every line group and the indexes | the chunk palettes are already computed: keep them |
  | C64 hires / multicolor | background, the colors of every cell (screen and color RAM order) and the pixel bit patterns | the tile manager keeps the palette of every tile; the multicolor background is already chosen |
  | ZX Spectrum | ink, paper and bright of every cell, the pixel bits | the merged best cell keeps its two colors and palette |
  | Amstrad CPC | inks (hardware colors) and the pen of every pixel | the reduced palette and the indexes |
  | Generic reductions | palette and indexes | built from the output image (exact: the output has at most N colors) |

- **Encoders** build a model from any image: `image.ToC64Bitmap(C64BitmapMode.Multicolor)`, `image.ToAmigaPlanar(depth)`,
  `image.ToZxScreen()`. They are used for loaded images or results of generic transformations.
  An encoder checks the platform limits (for example at most 4 colors per C64 multicolor cell) and returns the errors
  with the cell positions instead of writing a wrong file.
- Every model gets a decoder (`model.Render()`) back to an image. This is used by the tests and by the preview.

### 2.3 Export extension methods (`ColourClashLib/Export`)

One static class per family, each method returning bytes or text, plus `Save(path)` helpers:

```csharp
// Generic
string code   = indexed.ToSourceCode(new CodeExportOptions { Language = CodeLanguage.C, Name = "logo", BytesPerLine = 16 });
string xpm    = indexed.ToXpm("logo");
// Amiga
byte[] ilbm   = planar.ToIlbm(compress: true);
string asm    = planar.ToAsmOne(new AmigaAsmOptions { Fetch = AgaFetchMode.X4, Interleaved = true });
byte[] planes = planar.ToRawPlanes(interleaved: false);
byte[] sprite = sprites.ToHardwareSprites();
// C64
byte[] koala  = c64.ToKoala();
string asm64  = c64.ToAssembly(AsmDialect.Acme, withViewer: true);
string basic  = c64Sprites.ToBasic(startLine: 10);
// ZX / CPC
string z80    = zx.ToAssembly(Z80Dialect.Sjasmplus, withViewer: true);
```

The options are immutable records (JSON serializable like the transformation options), so they work in a pipeline.

### 2.4 Registry, pipeline and UI

- `ExportRegistry`: one descriptor per format, with id (`C64.Koala`, `Amiga.Ilbm`, `Code.C` ...), name, default
  extension, model type, options type and a delegate to the extension method.
  `ExportRegistry.For(model)` lists the formats available for a model. This is the runtime match between
  transformations and formats.
- Pipeline step `Export { Format, File, Options }`, the generalization of `ExportText`: it uses the machine data of the
  last transformation, or the encoder of the format applied to the current image.
- UI: an **Export...** menu that shows only the formats available for the current result, with an options grid.
- CLI: `formats` lists the formats; a pipeline can export several formats in one run.

## 3. Format details

### 3.0 Metadata file of the raw exports

Every raw file (`.bpl`, `.ibpl`, `.pal`, C64 `.bitmap` / `.screen` / `.color` / `.bin`, ZX and CPC `.scr`) gets a text file
with the same name plus `.txt` (`logo.bpl.txt`), readable by people and by programs (`key = value`, one per line):

```
# ColourClashNet export
source        = photo.png
transformation= ColorReductionHam (HAM6, lookahead 2)
platform      = Amiga OCS
format        = bitplanes, sequential (.bpl)
width         = 320
height        = 256
depth         = 6
bytesPerRow   = 40
planeSize     = 10240
fileSize      = 61440
palette       = 16 colors, 12 bit, file logo.pal
palette.0     = $000
palette.1     = $FFF
...
created       = 2026-11-29 10:15
```

The code and assembly exports carry the same information as comments at the top of the source.

### Generic code and text

- Data: palette indexes (8 bit), or packed pixels (1/2/4 bits per pixel), or colors (RGB888, RGB565, ARGB8888).
  Optionally the machine data (planes, bitmap) instead of pixels.
- C: `const uint8_t name[] = {...};` plus `#define NAME_WIDTH`; C++: `constexpr std::array<uint8_t, N>`;
  C#: `public static readonly byte[] Name = {...};` in a static class; Python: list, tuple or `bytes`,
  one inner list/tuple per row on request (2D).
- Text: hex dump, CSV (one row per line), JSON (`width`, `height`, `palette`, `pixels`), PPM P3, XPM.

### Amiga

- **ILBM**: `BMHD` (width, height, depth, masking 0, compression 0/1, transparent color, aspect, page size),
  `CMAP` (24 bit triplets; OCS values repeated in both nibbles), `CAMG` (`HAM` $0800, `EHB` $0080, `HIRES` $8000,
  `LACE` $0004), `BODY` rows interleaved per plane, every row padded to 16 bits, ByteRun1 optional.
  Even chunk lengths, big endian. HAM6/HAM8 and EHB come from the Amiga transformation.
- **AsmOne**: `SECTION gfx,DATA_C` (chip RAM), labels for every plane and the palette, `CNOP 0,2` / `CNOP 0,4` /
  `CNOP 0,8` before the planes for fetch mode 1x / 2x / 4x, plane width rounded to 16 / 32 / 64 pixels (modulos written
  as `EQU`), palette as `dc.w $0RGB` for OCS/ECS, high and low nibbles for AGA (`LOCT`), optional copper list
  (`BPLxPT`, `BPLCON0/1/2`, `COLORxx`, line palettes of the scanline transformation), sprites with their control words.
- **Raw**: sequential (`.bpl`) or interleaved (`.ibpl`) planes, palette `.pal` in 24 bit (AGA, 3 bytes per color) or
  12 bit (OCS/ECS, one big endian word `$0RGB` per color, low bits dropped), chosen in the options.
  The existing `ImageToolsCbmAmiga.BitplaneWriteFile*` moves into this layer.

### C64

- **Bitmap layout**: 8x8 cells in row order, 8 consecutive bytes per cell.
  Hires: 1 = screen RAM high nibble, 0 = low nibble. Multicolor: 00 background, 01 screen high, 10 screen low, 11 color RAM.
- **Koala**: `$00 $60`, 8000 bitmap, 1000 screen, 1000 color, 1 background (10003 bytes); multicolor only.
  Hires: **Art Studio** (`.art`, at `$2000`; the exact layout is checked against a reference file before shipping it).
- **Sprites**: 63 bytes plus 1 padding byte; hires 24x21, multicolor 12x21 (01 shared color 1, 10 sprite color, 11 shared color 2).
  The source is the blob extraction (sprites cut from a sheet), so the blob tool feeds the sprite export.
- **6502 source** (ACME): the data with labels. The separate viewer (bitmap at `$2000`, screen at `$0400`, copy of the
  color RAM, `$D011` / `$D016` / `$D018` set for the mode, `$D020` / `$D021` colors, endless loop) includes the data
  file and starts with a `*= $0801` BASIC stub `SYS 2061`, so the assembled `.prg` starts with `RUN`.
- **BASIC**: text listing (petcat compatible) and tokenized `.prg`.
  Small data (character sets, text screens, up to a few KB): `DATA` with 16 values per line and a `FOR` loop with `READ`/`POKE`.
  Large data (bitmaps): a short loader, `LOAD "PIC",8,1` of the binary file (with load address), then the `POKE`s of the
  video registers to show it.

### ZX Spectrum and Amstrad CPC (Z80)

- **ZX**: screen at `$4000`, the line order `y7 y6 y2 y1 y0 y5 y4 y3`, attributes at `$5800` (flash, bright, paper, ink);
  also the standard `.scr` file (6912 bytes), which is the same data. Viewer: `LDIR` to `$4000`, border, loop.
- **CPC**: screen at `&C000`, line `n` at `&C000 + (n mod 8) * &800 + (n div 8) * 80`; mode 0/1/2 pixel bits are interleaved
  inside the byte; inks as hardware colors for the gate array and as firmware numbers.
  Also a `.scr` file with the AMSDOS header and the palette, loadable on the real machine.
  Viewer: set the mode and the inks, copy to `&C000`.

## 4. Matching transformations and formats

| Transformation | Machine data | Formats |
|-|-|-|
| Any | `IndexedImage` (≤ 256 colors) | code (C, C++, C#, Python), text, indexed BMP, Amiga planes / ILBM / AsmOne (as a generic planar image) |
| Amiga (OCS, EHB, HAM6, HAM8), scanline | `AmigaPlanarImage` | ILBM, AsmOne, raw planes, palettes, copper list |
| Blob extraction | `AmigaSprite`, `C64Sprite` | paused: Amiga sprites (raw, AsmOne), C64 sprites (raw, 6502, BASIC) |
| C64 hires / multicolor | `C64Bitmap` | Koala (multicolor), Art Studio (hires), raw, 6502 with viewer |
| C64 text, AsciiArt | `TextScreen` | text, ANSI, C64 screen (exist), 6502, BASIC |
| ZX Spectrum | `ZxScreen` | `.scr`, Z80 with viewer, code |
| Amstrad CPC | `CpcScreen` | `.scr` with AMSDOS header, Z80 with viewer, code |
| CGA | `IndexedImage` (raw pixel pairs for composite) | code, raw (later: CGA memory layout) |

## 5. Tests

- **Round trip** for every model: image → encoder → model → `Render()` → the same image.
- **Format readers in the tests**: ILBM chunks parsed back (sizes, BMHD, ByteRun1 decoded), Koala size and layout,
  ZX `.scr` decoded back to the image.
- **Golden files**: small known images exported and compared byte by byte with checked reference files.
- **Generated code compiles**: the C# output is compiled in the tests (Roslyn) and the Python output evaluated when
  Python is available; C/C++ with the compiler of the CI runner.
- **Assembly in the CI** (optional, phase 5): assemble the sources with vasm, ACME and sjasmplus on the runner and
  compare the binary data with the raw export.

## 6. Phases

1. **Base**: models `IndexedImage`, `IMachineDataSource`, export registry, metadata `.txt` writer, pipeline step `Export`,
   UI menu **Export...**, generic code (C, C++, C#, Python) and text formats. The existing indexed BMP and bitplane
   writers move into this layer.
2. **Amiga**: machine data kept by the Amiga and scanline transformations (HAM codes, EHB indexes, line palettes);
   `AmigaPlanarImage` from them and from any image; `.bpl` / `.ibpl` and `.pal` (24 or 12 bit); ILBM (ByteRun1, HAM, EHB);
   AsmOne data with `CNOP` and fetch modes; separate AsmOne viewer with copper list.
3. **C64**: machine data kept by the C64 transformation; `C64Bitmap` (hires, multicolor); Koala, Art Studio, raw files;
   ACME data source and separate viewer with BASIC stub; BASIC: `DATA` for small data, loader for bitmaps.
4. **ZX Spectrum and Amstrad CPC**: machine data kept by their transformations, `.scr` files, sjasmplus data source and
   separate viewers.
5. **Extras**: sprites (paused), other assembler dialects, direct `.prg` (C64), `.tap` / `.sna` (ZX), `.dsk` (CPC),
   assembler checks in the CI, C64 FLI.

Each phase ends with tests, example pipelines (folder `PipelineExamples/Export`) and README updates.

## Implementation notes

- Code in `ColourClashLib/Export`: `MachineData.cs` (models), `MachineEncoders.cs` (encoders and `MachineDataResolver`),
  `CodeExport.cs`, `AmigaExport.cs`, `C64Export.cs` (with the BASIC V2 tokenizer), `Z80Export.cs`, `ExportRegistry.cs`.
- Transformations changed: the Amiga transformation keeps the HAM base palette (`IMachineDataSource`); the other
  platforms are encoded exactly from the output image with the settings of the transformation, so no other change was needed.
- EHB from an image: the base colors are chosen from the brightest color down; a color is a base unless it is the half of a
  base already chosen, so a chain c, c/2, c/4 needs the fewest bases.
- Checked: C and C++ headers compiled with gcc / g++, Python modules imported, ACME viewers assembled (the bitmap,
  screen, color and background bytes in the program are the Koala data). Not checked: AsmOne and sjasmplus sources
  (no assembler available in the build environment), real machines and emulators.
- Not done: sprites (paused), Art Studio (layout to be checked against a reference file), other assembler dialects,
  `.prg` / `.tap` / `.sna` written directly, assembler checks in the CI, AGA viewer (the AsmOne viewer is OCS/ECS).
  Several of these were done later: see "Viewers on disk and AGA" below.

## Viewers and Atari ST (second iteration)

- The viewers are kept apart from the exports: `ColourClashLib/Export/Viewers` (`ViewerRegistry`, one class per platform),
  pipeline step `Viewer`, menu **Export > Viewers**. An export writes the data only; a viewer names the export format of
  the data it reads (`DataFormatId`) and writes only the program.
- Assembly viewers for every platform (AsmOne, Devpac / vasm, ACME, sjasmplus) and BASIC viewers for the 8 bit machines
  (C64 BASIC V2, tokenized; Sinclair BASIC on a `.tap`; Locomotive BASIC as text).
- New data formats for the BASIC viewers: `C64.Prg` (bitmap at $5C00), `C64Text.Prg` (text screen at $C000),
  `Zx.Tap` (screen as a CODE block).
- Atari ST: `AtariStScreen` (low, medium, high), Degas, Degas Elite (PackBits per line and plane), NEOchrome, raw,
  Devpac data and a GEMDOS viewer; ST or STE palette words.

## Viewers on disk and AGA (third iteration)

- The BASIC viewers write one file ready for an emulator, with the program and the data: ZX Spectrum tape (`Zx.Basic`),
  C64 `.d64` disk (`C64.Basic`, `C64Text.Basic`), Amstrad CPC `.dsk` disk (`Cpc.Basic`).
- Amiga boot disk (`Amiga.Adf`): a bootable `.adf` whose 68000 boot block reads the copper list and the bitplanes and
  shows them, no assembler needed; also a valid empty OFS volume.
- AGA in the Amiga viewers (boot disk and AsmOne): 64-256 colors, HAM8, 24 bit palette in banks through `BPLCON3`, 1x
  fetch; every copper list writes `BPLCON3`, `BPLCON4` and `FMODE` with the OCS/ECS values. The AsmOne viewer uses
  `LoadView` so it also runs from an AGA Workbench.
- The CI builds vasm only when its release can be downloaded (its distribution changed in December 2026), so the vasm
  tests may be skipped there.
- Run on emulators: ZX tape, C64 bitmap disk, CPC disk (MAME), Amiga boot disk (FS-UAE A500 / A1200 with AROS, WinUAE
  A1200). Not run: the assembly viewers; not tried on real machines.
