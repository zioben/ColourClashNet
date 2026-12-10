# New platforms – analysis and work plan

Status: **approved**; work in progress (phase 3 first).

Decisions: start with `TilePalettes` (phase 3); consoles get graphics data only (tiles, maps, palettes), no ROM viewers;
Apple II: hires, double hires and lores.
Status: **approved**, work in progress.

Decisions: consoles get graphics data only (tiles, maps, palettes), no ROM viewers; Apple II: hires, double hires and lores.

**Phase 3 (`TilePalettes`) is set aside**: a first version was written (branch `claude/tile-palettes`, kept on GitHub)
but it did not meet the expectations and is not in master. It will be reconsidered later; the other phases go on.

Platforms requested: Acorn BBC Micro, Acorn Archimedes, Texas Instruments TI-99/4A, Commodore VIC-20,
Commodore 16 / Plus/4, NEC PC-88 / PC-98, Fujitsu FM Towns, Sharp X68000, Sega Master System, Game Gear, Mega Drive,
NES, SNES, Game Boy (and Color), Atari Lynx, PC Engine, Neo Geo, Apple II, Apple Lisa, Apple Macintosh.

The hardware figures below come from general knowledge; the ones marked *(to verify)* must be checked against a
reference before the code is written.

## 1. What the library already has

| Building block | Use |
|-|-|
| `Quantization` RGB111 / 222 / 333 / 444 / 555 / 565 / 666 | color depth of the platform (e.g. RGB222 Master System, RGB333 Mega Drive / PC Engine, RGB444 Game Gear / Lynx / Archimedes, RGB555 SNES / GBC / X68000) |
| `Clustering`, `MedianCut`, `Fast` | best N colors of the image |
| `FixedPalette` + `UserPalette` | fixed hardware palettes (NES, TMS9918, Game Boy, Apple II) |
| `TileManager` (C64, ZX) | per-cell color limits, any cell size (8x8, 8x1, 4x8) |
| `Scanline` | palette per group of lines |
| Wide pixels (halve / double width) | CPC, C64 multicolor, CGA composite |
| CGA composite (pixel pairs to artifact colors) | base for the Apple II artifact colors |
| `AsciiArt` (character sets, shared background, foreground limit, sextants) | text modes, VIC-20, teletext |
| Export layer (machine data models, registry, viewers) | new models and formats plug in the same way |

## 2. Categories

### A. Palette per pixel (no cell limits): ready with presets

Any pixel can use any color of a small palette. Quantization to the color depth plus a reduction to N colors does the job;
what is missing is a ready preset and the export formats.

| System | Graphics (main modes) | Today | Missing |
|-|-|-|-|
| Acorn Archimedes | 16 colors from 4096 (RGB444); 256 color modes with a partly fixed palette *(to verify)* | 16 colors: RGB444 + clustering | preset; dedicated reduction for the 256 color modes (16 programmable entries + fixed bits); RISC OS Sprite export |
| NEC PC-88 | 640x200, 8 colors (digital); SR: 8 of 512 (RGB333) | RGB111 or RGB333 + clustering 8 | preset (non square pixels: 640x200 shown 4:3); plane export |
| NEC PC-98 | 640x400, 16 of 4096 (RGB444) | RGB444 + clustering 16 | preset; plane export (4 separate planes) |
| Fujitsu FM Towns | 640x480 or 320x240, 256 of 16.7M, 32768 direct (RGB555) | clustering 256 / RGB555 | presets |
| Sharp X68000 | 512x512 65536 colors (RGB555 + I), 256 of 65536, 16 colors | RGB555 / clustering 256 | presets (graphic planes) |
| Atari Lynx | 160x102, 16 of 4096 (RGB444) | RGB444 + clustering 16 + resize | preset; Lynx sprite export |
| Apple Macintosh II | 256 of 16.7M | clustering 256 | preset; PICT export |
| SNES mode 3 / mode 7 | 256 colors (RGB555) | RGB555 + clustering 256 | preset (mode 1 is in category E) |

### B. Monochrome: ready with presets

| System | Graphics | Today | Missing |
|-|-|-|-|
| Apple Macintosh (classic) | 512x342, 1 bit | black and white + dithering | preset; MacPaint export (576x720, PackBits) |
| Apple Lisa | 720x364, 1 bit, non square pixels | black and white + dithering | preset with the pixel aspect; raw export |
| Game Boy (DMG) | 160x144, 4 shades | fixed 4 color palette (`gameboy-palette.json`) | tile export (2 bits per pixel); 256 / 384 tile limit (category E) |

### C. Color limits per cell: ready blocks, thin dedicated transformations

| System | Graphics | Reuse | New |
|-|-|-|-|
| TI-99/4A (TMS9918, also MSX1, ColecoVision, SG-1000) | 256x192, 15 fixed colors, Graphics II: 2 colors per 8x1 line of a cell | `TileManager` with 8x1 cells and 2 colors (like C64 hires FLI) | TMS9918 palette, small `Tms9918` transformation, pattern / color table export |
| Commodore 16 / Plus/4 (TED) | 121 colors (16 hues x 8 luminances); hires 320x200 2 colors per 8x8; multicolor 160x200 with 2 shared colors + 2 per cell *(to verify)* | the C64 transformation logic | TED palette; generalize the C64 transformation to "VIC-II / TED cell bitmap" with the palette and the shared colors as parameters |
| Acorn BBC Micro | modes 0/1/2/4/5: 2, 4 or 8 colors of the 8 digital ones, wide pixels in modes 2 and 5 | `FixedPalette` (`Digital8`), wide pixels, CPC-like reduction | small `BbcMicro` transformation (choose N of the 8 physical colors per mode); screen memory export (character cell layout) |

### D. Character based: partly ready (AsciiArt)

| System | Graphics | Today | New |
|-|-|-|-|
| VIC-20 | 22x23 characters, user defined character set; 8 foreground colors per character, shared background / border / auxiliary (16 colors), multicolor characters | `AsciiArt` with the PET set, `ForegroundColorCount = 8` | VIC-20 palette (differs from the C64 one); **charset bitmap**: build up to 256 user defined characters from the image (cell clustering), also useful for the C64 charset modes |
| BBC Micro mode 7 (teletext) | 40x25, 2x3 mosaics, colors changed by control characters that take a cell | `AsciiArt` sextants without the control code limit | dedicated teletext transformation (serial attributes: a color change costs one cell) |
| TI-99/4A text modes, Apple II lores | blocks | `AsciiArt` quadrants / blocks | presets |

### E. Tiles with several palettes: one new generic transformation

All the consoles share the same problem: the image is cut into tiles (8x8, 16x16), every tile picks **one of P palettes**
of K colors (often with a shared or transparent color), the palettes are global and the colors come from a hardware color depth.
Some systems also limit the number of different tiles.

| System | Colors | Palettes | Tiles | Notes |
|-|-|-|-|-|
| Sega Master System | RGB222 (64) | 2 x 16 (backgrounds can use both) | 8x8, 4 bit, about 448 | 256x192 |
| Game Gear | RGB444 (4096) | 2 x 16 | 8x8, 4 bit | 160x144 visible |
| Mega Drive | RGB333 with non linear levels *(to verify)* | 4 x 16 (color 0 transparent) | 8x8, 4 bit | 320x224; shadow / highlight optional |
| NES | fixed palette of about 54 colors | 4 x 3 + 1 shared background color | 8x8, 2 bit; **one palette per 16x16 area**, 256 tiles per table | 256x240 |
| SNES mode 1 | RGB555 | 8 x 16 (color 0 transparent) | 8x8, 4 bit | 256x224 |
| Game Boy Color | RGB555 | 8 x 4 | 8x8, 2 bit | 160x144 |
| PC Engine | RGB333 (512) | 16 x 16 (color 0 shared) | 8x8, 4 bit | 256x224 and wider |
| Neo Geo | RGB555 + dark bit *(to verify)* | 256 x 16 (sprites only) | 16x16, 4 bit | 320x224 |
| X68000 backgrounds | RGB555 | 16 x 16 | 8x8 / 16x16 | besides the graphic planes (category A) |

**New transformation `TilePalettes`** (options record, presets per console):
- tile size, attribute area (NES 16x16), number of palettes, colors per palette, shared color (background or transparent);
- color depth (quantization mode) or fixed hardware palette (NES);
- algorithm: colors of every tile → cluster the tiles into P groups (k-means on tile color histograms) → a palette per
  group → every tile remapped to its best palette (dithering per tile optional);
- optional tile limit: identical and near identical tiles merged until the limit (count reported);
- machine data model `TileMap` (tiles, map with palette per cell, palettes) for the exports: planar / packed tile formats
  of every console, tile map, palette, C and assembly data, and viewers (ROM test programs are a later step).

### F. NTSC artifact colors: dedicated transformation

| System | Graphics | Reuse | New |
|-|-|-|-|
| Apple II hires | 280x192: 7 pixels per byte plus a palette bit per byte; 6 colors from pixel pairs (black, white, violet, green, blue, orange) | CGA composite idea (pixel pairs → artifact colors, half resolution then doubled) | `AppleII` transformation: per byte palette choice (violet/green or blue/orange), artifact color rules, hires memory layout (8 KB, interleaved lines) |
| Apple II double hires | 560x192, 16 colors per 4 pixels | same | second mode of the same transformation |
| Apple II lores | 40x48, 16 colors | `FixedPalette` with the 16 lores colors | preset |

## 3. Summary

| Category | Systems | Work |
|-|-|-|
| A, B: palette per pixel, monochrome | Archimedes (16 colors), PC-88, PC-98, FM Towns, X68000 graphics, Lynx, Mac, Lisa, SNES mode 3/7, Game Boy shades | **presets only** (pipeline examples, palettes) + export formats |
| C: cell limits | TI-99/4A, C16 / Plus/4, BBC Micro | **thin transformations** on existing blocks (`TileManager`, C64 logic, CPC-like reduction) |
| D: characters | VIC-20, BBC mode 7 | **charset bitmap** transformation (also C64), **teletext** transformation |
| E: tiles with palettes | Master System, Game Gear, Mega Drive, NES, SNES, GBC, PC Engine, Neo Geo, X68000 BG | **one generic `TilePalettes` transformation** + presets; the biggest piece of work and the most reused |
| F: artifact colors | Apple II | **dedicated transformation** |

New hardware palettes to add: TMS9918, VIC-20, TED (121), NES, Mega Drive levels, Apple II (lores and hires), BBC (`Digital8` exists).

## 4. Phases

1. **Presets** (category A and B): palettes and color depths as pipeline examples and UI entries; non square pixels noted.
2. **Cell systems** (C): TMS9918, TED (generalized C64), BBC Micro.
3. **`TilePalettes`** (E) with presets for every console, `TileMap` model, tile / map / palette exports.
4. **Charset bitmap and teletext** (D).
5. **Apple II** (F).
6. **Exports and viewers** of the new platforms (RISC OS Sprite, MacPaint, PC-98 planes, Lynx sprites, console tiles,
   Apple II hires, TI pattern tables, BBC screen), in the export / viewer layers.

## Progress

- **Phase 3 done**: `ColorTransformTilePalettes` with presets for Mega Drive, Master System, Game Gear, NES, SNES mode 1,
  Game Boy, Game Boy Color, PC Engine, Neo Geo and Custom; `TileMap` model; exports `Console.Binary` and `Console.C`;
  tab **Consoles**; examples in `PipelineExamples/Consoles`. Above the tile limit the tiles are grouped with a k-medoids
  in the colors of their palettes (the first version, single linkage on the indexes, left large blocks on the NES).

