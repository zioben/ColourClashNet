# Pipeline examples

Ready to run pipelines for the `ColourClashNetCli` command line tool and for the **Pipeline** menu of the application.
The folder is self-contained (images included, relative paths) and is copied next to the executables at every build,
so the examples work both from the repository (`ColourClash/PipelineExamples`) and from the program folder.
Every pipeline writes its results in an `output` folder next to it (ignored by git).

The commands below are run from the folder of the executable.

```bash
ColourClashNetCli run PipelineExamples/Transformations/zx-autotune.json
```
```bash
ColourClashNetCli run PipelineExamples/Transformations/zx-autotune.json --input photo.png --output photo-zx.png
```
```bash
ColourClashNetCli run PipelineExamples
```
```bash
ColourClashNetCli validate PipelineExamples
```

The continuous integration validates and runs all of them on every push; the results can be downloaded
from the run page (artifact `sample-pipeline-results`).

## Images
| File | Content |
|-|-|
| `Images/sprite-sheet.png` | 10 sprites on a magenta background, plus two 1-2 pixel specks (removed by the size filters) |
| `Images/photo.png` | Photo used by the transformation, region and combo examples |
| `Images/tiled-background.png` | Background made of repeated pieces, used by the background tiles example |

## Pipelines

### Transformations
| File | Result |
|-|-|
| `clustering-16.json` | K-means, 16 colors, Floyd-Steinberg |
| `median-cut-8.json` | Median cut, 8 colors, ordered 4x4 |
| `atari-st-rgb333.json` | Atari ST: RGB333 color space, 16 colors, 320x200 |
| `ega.json` | IBM EGA 16 color palette |
| `cga-composite.json` | IBM CGA composite artifact colors |
| `vga-256.json` | IBM VGA: RGB666, 256 colors |
| `cpc-mode0.json` | Amstrad CPC mode 0, wide pixels |
| `c64-hires.json` | C64 hires bitmap, 2 colors per 8x8 cell |
| `c64-multicolor.json` | C64 multicolor bitmap, Floyd-Steinberg |
| `zx-autotune.json` | ZX Spectrum attributes, fast seed search |
| `amiga-ham6.json` | Amiga HAM6 with fringe reduction |
| `amiga-ehb.json` | Amiga Extra Half-Brite |
| `amiga-copper-scanline.json` | Amiga OCS, 16 colors per group of 4 lines (copper) |
| `gameboy-palette.json` | Fixed 4 color palette (Game Boy greens) |
| `hsv-boost.json` | Hue rotation and saturation boost |

### Text art (`AsciiArt`)
| File | Result |
|-|-|
| `c64-petscii.json` | C64 PETSCII text mode, 40x25; also the C64 screen data (`.bin`) and the text |
| `c64-petscii-multicolor.json` | C64 multicolor PETSCII text with the VICE palette, ACME data and viewer |
| `vic20-petscii.json` | VIC-20, 22x23 characters, 8 foreground colors |
| `pc-ansi.json` | PC ANSI art, 80 columns of CP437, 16 colors, blurred metric; ANSI art file (`.ans`) |
| `ascii-mono.json` | 7 bit ASCII art, white on black, text file |
| `zx81.json` | ZX81, 32x24, block graphics and inverse characters, error diffusion |
| `teletext-sextants.json` | Teletext style 2x3 mosaics, 8 colors |
| `braille-terminal.json` | Braille dots, 80 columns, for terminals |
| `atari-atascii.json` | Atari 8 bit ATASCII, two blues |
| `custom-shades.json` | Custom character set from a tile sheet: `Charsets/shades.png` + `Charsets/shades.charset.json` |

### Consoles (`TilePalettes`)
Every file converts the photo for one console and exports the tiles, the map and the palettes (binary and C header):
`mega-drive.json`, `master-system.json`, `game-gear.json`, `nes.json`, `snes-mode1.json`, `game-boy.json`,
`game-boy-color.json`, `pc-engine.json`, `neo-geo.json`.

### Export (`Export` and `Viewer` steps)
The `Export` steps write the data, the `Viewer` steps the programs that show them.

| File | Result |
|-|-|
| `c64-koala.json` | C64 multicolor: Koala, raw files, ACME data, binary; ACME viewer and BASIC loader |
| `c64-petscii.json` | C64 PETSCII screen: ACME data, binary; ACME viewer, BASIC loader, BASIC with DATA lines |
| `amiga-ham6.json` | Amiga HAM6: IFF ILBM, AsmOne data, bitplanes with 12 bit palette; AsmOne viewer and bootable `.adf` disk |
| `amiga-aga-256.json` | Amiga AGA 256 colors: IFF ILBM, interleaved bitplanes, AsmOne data for the 4x fetch mode; AsmOne viewer and bootable `.adf` disk |
| `atari-st.json` | Atari ST low resolution: Degas, Degas Elite, NEOchrome, raw, Devpac data; Devpac viewer |
| `zx-spectrum.json` | ZX Spectrum: `.scr`, tape, sjasmplus data; sjasmplus viewer and BASIC loader tape |
| `cpc-mode0.json` | Amstrad CPC mode 0: `.scr` with AMSDOS header, sjasmplus data; BASIC viewer on a `.dsk` (`RUN"DISC`), sjasmplus viewer |
| `source-code.json` | C (packed pixels), C++ (rows), C# (RGB565), Python (rows of bytes), XPM |

### Blob processing
| File | Result |
|-|-|
| `extract-sprites.json` | Every sprite saved as a PNG in `output/sprites`, plus all sprites stacked |
| `big-sprites-only.json` | Only the sprites of at least 24x24 pixels (size filters) |
| `pack-sprites.json` | Sprites packed on the smallest sheet, saved as PNG with the ROI maps of the source and of the sheet |

### Frame parts (`FrameParts` and `FramePartsRebuild` steps)
| File | Result |
|-|-|
| `frame-parts.json` | Sprites stacked, split into parts stored once (packed part sheet and JSON descriptor), then rebuilt from them as a check |

### Background tiles (`BackgroundTiles` and `BackgroundTilesRebuild` steps)
| File | Result |
|-|-|
| `background-tiles.json` | Background cut into 16x16 tiles stored once (flips allowed): tile sheet and JSON descriptor, then rebuilt as a check |

### Regions of interest
| File | Result |
|-|-|
| `rectangle.json` | Rectangular region (every pixel kept) |
| `ellipse-portrait.json` | Elliptic region, black outside |
| `polygon.json` | Pentagon, magenta outside (ready for a background removal) |

### Combos
| File | Result |
|-|-|
| `multi-platform.json` | One photo converted for ZX Spectrum, C64, Amstrad CPC and Amiga in a single run |
| `portrait-cpc.json` | Ellipse portrait, background replaced with black, then CPC mode 0 |
| `sprites-gameboy.json` | Sprites extracted from the sheet, then mapped to the Game Boy palette |
| `retro-poster.json` | Saturation boost, RGB222, 8 colors with ordered dithering, 4x pixels |

## Writing a pipeline
- Start from a template: `ColourClashNetCli template C64 > my-pipeline.json` (`ColourClashNetCli list` shows the names).
- Steps: `Load`, `Crop`, `Resize`, `Roi`, `Transform`, `Blob`, `FrameParts`, `FramePartsRebuild`, `BackgroundTiles`,
  `BackgroundTilesRebuild`, `Save`, `ExportText`, `Export`, `Viewer`; see the main README for their settings.
- Colors are written as `"#RRGGBB"`; comments (`//`) and trailing commas are allowed.
- Relative paths are relative to the folder of the pipeline file.
