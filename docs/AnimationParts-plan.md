# Animation parts – work plan

Status: **proposal**, waiting for the answers to the open questions (section 9).

## 1. Goal

Sprite sheets ripped from screen captures hold every animation frame of every character as a full picture.
Stored like that, the frames take far more memory than the original machines had: the original games drew many
frames as **overlapping partial animations** (a walking character is often a torso, with few variants, plus legs,
with many). This feature starts from the blobs extracted by `ColourClashProcessing.Blob`, finds the reusable parts
and rebuilds every frame from them, minimizing the graphics memory for a target platform.

Input: the frames (blobs) of one or more animations. Output:

- a **part library**: the unique pieces of graphics, each with its transparency mask;
- a **composition** for every frame: list of `(part, x, y, flip, layer order)`;
- the **animations**: ordered lists of frames;
- a **report**: memory before and after, per platform cost model, and a pixel exact check of every rebuilt frame.

## 2. Terms

| Term | Meaning |
|-|-|
| Frame | one blob image: a full picture of a character at one instant |
| Animation | ordered frames of the same character / action (walk, jump) |
| Part | a rectangle of graphics with a mask, stored once, drawn at an offset |
| Placement | `(PartId, X, Y, FlipX, FlipY, Order)` relative to the frame anchor |
| Anchor | the frame reference point (by default bottom center, the "feet") |
| Cost model | bytes a part and a placement take on a target platform |

## 3. Pipeline of the algorithm

### 3.1 Frame grouping

The blobs come in scan order (top, then left). Frames are grouped into animations by:

1. **sheet rows** (default): blobs whose vertical ranges overlap form a row; one row = one animation;
2. **explicit lists** in the JSON options (`Animations: [{ Name: "walk", Frames: [3,4,5,6] }]`), which override 1;
3. optional automatic clustering by size and color histogram (later phase).

Dropped frames (unique, no animation) are still kept: they get a single part.

### 3.2 Normalization

- Run after the color reduction to the target palette: two pixels are equal only if their palette index is equal.
  A `Tolerance` (0 by default) allows near colors when the source is a raw capture.
- Every frame becomes an index matrix plus a mask (background = transparent, from the blob mask).

### 3.3 Alignment (registration)

Ripped frames have no common origin. Each frame of an animation gets an offset `(dx, dy)` relative to the first one:

- default anchor: bottom center of the bounding box;
- refinement: search in a window (`±AlignRadius`, 4 px by default) for the offset that maximizes the number of equal
  opaque pixels with the previous frame (or with the medoid frame of the animation).
- The offsets go into the result so that the rebuilt animation does not "jump".

### 3.4 Decomposition (the core)

The exact minimum (a set of parts covering all frames) is a set cover problem, NP hard. Three strategies, chosen by
option, from the simplest to the most general; all of them are lossless.

**A. Horizontal bands (default)** — fits the torso / legs case.
After alignment, cut every frame of the animation at the same rows `y1 < y2 < ... < yk`. For each band count the
distinct band images (with the masks) and their cost. The cost of a band does not depend on the other bands, so a
dynamic programming over the cut rows finds the **exact optimum** for horizontal bands in `O(H² · F)` band
comparisons (H height, F frames), with hashing of the band rows. Extensions:

- a band may also be equal **up to a shift** of ±1..2 px (the torso that bobs while walking): it is stored once and
  the shift goes into the placement;
- a band equal to a mirrored band is stored once if the platform can flip (option `AllowFlip`);
- vertical bands, with the same DP, for side by side parts (weapon arm, shield), as an option.

**B. Common layer plus delta** — fits small changes (blinking eyes, mouth, flame).
The pixels equal in all frames (or in a subset) form a base part; every frame stores only the bounding rectangle of
its differing pixels. Variant: delta from the previous frame (dirty rectangles), useful for software sprites
redrawn over the previous frame (Spectrum, C64 characters).

**C. Tiles** — fits consoles and character modes.
Cut the aligned frames into the platform tile grid (8×8, 8×16, 16×16), deduplicate the tiles with flips, and build
every frame as a metasprite (list of tiles). This reuses the tile canonicalization of `ColorTransformTilePalettes`
(`Canonical`, flips) and the `TileMap` model.

**D. Greedy rectangles** (later phase, the most general): repeatedly find the largest rectangle (with offset) that
occurs in two or more frames, extract it as a part, mask it out of the frames, repeat until nothing repeated larger
than `MinPartArea` remains. Slower; useful when parts move independently (head turning, arms).

The strategy `Auto` runs A, B and C and keeps the cheapest result under the selected cost model.

### 3.5 Cost model

The optimizer minimizes **platform bytes**, not pixels: on many machines a split does not save anything because a
part is rounded up to a hardware size. Proposed models (all hardware facts **to verify** against references):

| Model | Part cost | Placement cost | Notes |
|-|-|-|-|
| `Pixels` | opaque pixels × bits per pixel | 0 | platform neutral, for comparisons |
| `AmigaBob` | width rounded up to 16 px words × height × (planes + 1 mask plane) / 8 | ~6 bytes | blitter objects; extra word of shift for non aligned X (to verify) |
| `C64Sprite` | 63 bytes per 24×21 hardware sprite (64 with padding) | pointer byte | parts must fit sprite sizes; multicolor 12×21 (to verify) |
| `C64Chars` / `SpectrumSoft` | 8 bytes per 8×8 cell (+ attribute / color byte) | 2..4 bytes | software sprites drawn in cells; pre-shifted copies optional (to verify) |
| `ConsoleTiles` | tile bytes (NES 16, SMS / Mega Drive 32 at 4 bpp) | 4..8 bytes per metasprite entry | hardware flip free (to verify per console) |

A model also gives limits (max part width, max parts per frame, sprites per line) used as constraints.

### 3.6 Reconstruction and check

Every frame is redrawn from its placements (in order, with masks) and compared pixel by pixel with the source:
the result is valid only if all frames match (or the differences are below the tolerance, which the report lists).

## 4. Data model (new namespace `ColourClashProcessing.Animation`)

| Type | Content |
|-|-|
| `AnimationPartsOptions` | immutable record, JSON serializable: grouping, anchor, `AlignRadius`, `Strategy` (Bands, Delta, Tiles, Greedy, Auto), `AllowFlip`, `MaxShift`, `Tolerance`, `CostModel`, tile size |
| `AnimationFrame` | source blob id, index matrix, mask, alignment offset |
| `AnimationPart` | id, index matrix, mask, width, height, cost |
| `PartPlacement` | readonly record struct `(PartId, X, Y, FlipX, FlipY, Order)` |
| `FrameComposition` | frame id plus its placements |
| `AnimationSequence` | name, frame ids |
| `AnimationPartsResult` | parts, compositions, sequences, report (bytes before / after per model, mismatches) |
| `AnimationDecomposer` | `Process(Blob blob, options, token)` and `Process(IEnumerable<ImageData> frames, ...)` |
| `IPartCostModel` | `PartCost(part)`, `PlacementCost()`, limits |

The result is a machine independent model, like `TileMap`: the platform exports read it.

## 5. Outputs

- **JSON** description of parts, compositions and animations (the format the games / tools can read).
- **Part sheet** PNG: the parts packed (vertical stack like `ReshapeVertical`, or a shelf packer — it would also
  implement the missing `BlobTools.RepackImages`).
- **Rebuilt frames** PNG and a **difference** image when the check fails.
- **Report** text: frames, parts, bytes before / after for every cost model, saving in %.
- Later: platform data exports (Amiga BOB planes + masks, console tiles + metasprite tables, C64 / Spectrum data),
  data only, with separate viewers that play the animation, as the existing export rules ask.

## 6. Integration

- Pipeline step `AnimationParts` after `Blob` (it needs the blob list, not only the stacked image): the current image
  becomes the part sheet; options `ExportFolder` / `ExportPrefix` for JSON, PNGs and report.
- Example pipelines in `ColourClash/PipelineExamples/Animation`, with a small synthetic sprite sheet (torso + legs)
  drawn for the purpose, so the CI checks it.
- UI (later): a tab that shows the frames, the parts colored by id and the animation playing rebuilt from the parts.

## 7. Tests (`XUnitTester/TestAnimationParts.cs`)

- synthetic frames built from known parts (2 torsos × 4 legs): the band strategy must find exactly those parts;
- torso shifted by 1 px in some frames: found with `MaxShift = 1`;
- mirrored frames with `AllowFlip`;
- every strategy: all rebuilt frames equal to the sources;
- cost models: known sizes (e.g. a 17 px wide Amiga part costs 2 words per row).

The DP and the tests use index matrices built in code, so they also run without SkiaSharp.

## 8. Phases

1. Model, grouping by rows, alignment, deduplication of whole identical frames, reconstruction check, report with the
   `Pixels` cost model, JSON and PNG outputs, pipeline step and example.
2. Strategy A (bands, DP, shift and flip), strategy B (common layer and delta), cost models of the platforms.
3. Strategy C (tiles and metasprites, reusing the `TilePalettes` code) and `Auto`.
4. Strategy D (greedy rectangles), automatic grouping by clustering.
5. Platform data exports and viewers; UI tab.

## 9. Open questions

1. **Scope**: a design only for now, or the design and phase 1 in the same branch?
2. **Grouping**: is "one sheet row = one animation" right for your sprite sheets, or do the sheets mix characters on
   the same row? Can you attach one or two real sheets to test on?
3. **Lossless**: must every rebuilt frame be pixel exact, or may the tool merge nearly equal parts (e.g. a torso
   that differs by 2 pixels) to save more, with the differences listed in the report?
4. **Overlap**: may parts overlap with transparency (drawing order matters, cheap on blitter machines), or must they
   be disjoint (simpler to draw on character / tile machines)? Proposal: overlap allowed, an option forbids it.
5. **Target platforms first**: which cost models are most important to you (Amiga BOBs, C64, Spectrum, consoles)?
6. **Sprites**: the CLAUDE.md sets hardware sprites aside. Is this feature allowed to use the C64 and Amiga hardware
   sprite sizes as cost models, or only BOB / software / tile models for now?
7. **Flip**: count mirrored parts as equal by default only on platforms that flip in hardware, or always (software
   flip at run time, or a flipped copy generated at load time)?
8. **Placement**: is the bottom center anchor a good default, or do your sheets carry a marker pixel / fixed cell
   size that gives the origin?
9. **Pre-shift**: on Spectrum / C64 software sprites, should the cost model count the pre-shifted copies (8 or 4 per
   part) that fast drawing needs?
10. **Output format**: is the JSON description enough as the "exchange" format for phase 1, or do you want a
    specific engine / tool format?
