# Frame parts – work plan

Status: **design**, second draft after the owner's answers (section 10). No code yet.

## 1. Goal

Sprite sheets ripped from screen captures hold every frame of every character or object (fighters, spaceships,
cars) as a full picture. Stored like that the frames take far more memory than the original machines had, because
the original games drew many frames as **overlapping parts** (torso plus legs, a car body plus wheels).

This stage works on **single frames, at image level**: it finds the pieces of graphics that several frames have in
common, stores each piece once in a **part sheet** and describes every frame as a list of placed parts. Animations,
platforms, flips and pre-shifted copies are later stages:

```
Blob  ->  ReshapeVertical (stack)  ->  FrameParts (this stage)  ->  part sheet + JSON
                                                         later:  ->  animations, platform data, flips
```

The JSON descriptor must allow the way back: from the part sheet and the JSON, every original blob is rebuilt
(exactly, or within the lossy level chosen).

## 2. Terms

| Term | Meaning |
|-|-|
| Stack | the input: blobs stacked vertically by `BlobTools.ReshapeVertical`, one frame below the other |
| Frame | one blob of the stack, with its rectangle in the stack and its original blob id |
| Anchor | the reference point of a frame: its **bottom row** (decision 8), x = left of the bounding box |
| Part | a rectangle of graphics with a transparency mask, stored once in the part sheet |
| Placement | `(PartId, X, Y, Order)` relative to the frame anchor; `Order` is the drawing order (parts overlap) |
| Residual | the pixels of a frame that no shared part covers; stored as one more part used once |
| Lossy level | `Tolerance`: number of pixels that may differ between a part and a frame where it is placed |

## 3. The proposed algorithm (owner) and its cost

Input: stack of `W × H` pixels, `F` frames of average height `h` (`H ≈ F·h`), `N = W·H` pixels.

1. For every row, shift the pixels left until the first foreground pixel touches the left edge (horizontal shifts
   inside a frame cancel out).
2. Compare rows with rows and build the chains of identical / different pixels: long identical chains are likely
   parts in common.
3. Optionally check the chains on the real images.

### 3.1 Time order

| Step | Cost | Example: 160 frames of 55 × 50 (`N` = 440 000) |
|-|-|-|
| 1. left alignment | `O(N)`: one pass over each row | 440 000 pixel reads, under 1 ms |
| 2a. every row against every row | `O(H² · W) = O(N · H)` | 8000² / 2 × 55 ≈ 1.8 · 10⁹ comparisons, seconds; at 30 000 rows (bigger sheets) ≈ 2.5 · 10¹⁰, minutes |
| 2b. only rows at the same height from the anchor, ±k rows | `O(F² · h · (2k+1) · W) = O(N · F · k)` | k = 4: 160² / 2 × 50 × 9 × 55 ≈ 3 · 10⁸, under a second |
| 2c. rows / chains through a hash table (exact match) | `O(N)` expected, plus the matches found `M` | ≈ 10⁶ operations, milliseconds |
| 3. check on the images | `O(area)` of every candidate part | linear in the pixels checked |

The comparison of a pair of rows is `O(W)` and gives at most `W / 2` chains. The quadratic term is the choice of
**which pairs** to compare: comparing everything with everything (2a) is the simplest and still workable on the
sheets attached (tens of thousands of rows), but it grows with the square of the sheet. The anchor (2b) and the
hashing (2c) bring it down to almost linear.

### 3.2 Limits of the left alignment

- The shift of a row depends on its **leftmost pixel**. When something sticks out on the left only in some frames
  (an arm, a weapon, the other leg), the whole row moves and the common piece on its right is no longer aligned:
  the match is lost. Remedy: align every **run** (horizontal segment between background pixels, the `RunLength`
  of the blob code) on its own instead of the whole row.
- Each row gets its own shift: a piece found on rows `y..y+n` is a real rigid part only if the **relative shift**
  between the two frames is the same on all its rows. This is the "check on the real images" of step 3, and it is
  also what separates true parts from rows that are equal by chance (flat colors, outlines).
- Short runs of one color (outlines, shadows) are equal everywhere and produce huge numbers of false matches:
  runs shorter than `MinRunLength` and keys that occur in too many frames are ignored as candidates.
- With a lossy level, equal no longer means "same hash": the hash finds the candidates, a pixel compare with early
  exit after `Tolerance` differences confirms them.

## 4. Refined algorithm (proposal)

It keeps the owner's idea (normalized rows, chains of identical pixels, check on the images) and makes it linear:

1. **Frames**: find the frames in the stack (blob detection again on the stack, or the rows of background between
   them); record each frame rectangle, its original blob id, its anchor.
2. **Runs**: extract the runs of every row with their colors (existing `Shape` / `RunLength`); each run is
   normalized to x = 0 (owner's step 1, per run) and hashed. Long runs are also indexed by windows of fixed
   length `L` (rolling hash), so a run partly covered by another part can still match.
3. **Matches**: a hash table maps each key to its occurrences `(frame, y from anchor, x)`. Two occurrences in
   different frames give an offset `(dx, dy)` between the frames: owner's step 2, without comparing all pairs.
4. **Voting**: matches are counted per `(frameA, frameB, dx, dy)`. A rigid common part produces many matches with
   the same offset on consecutive rows: the peaks are the candidate parts.
5. **Regions**: the matching pixels of one peak are joined into connected regions (`BlobBuilder` union-find,
   already in the code); a region below `MinPartArea` is dropped.
6. **Check**: every region is compared pixel by pixel on the real frames, within `Tolerance` pixels (owner's
   step 3). A region found between A and B is also tried on the other frames that voted the same key.
7. **Selection**: greedy cover: the part that saves the most pixels (area × (uses − 1)) is taken first, its pixels
   are marked covered in every frame that uses it, the gains of the others are updated; repeat until no part saves
   at least `MinPartArea` pixels. Parts may overlap (decision 4): a later placement draws over an earlier one.
8. **Residual**: the uncovered pixels of each frame become its residual part.
9. **Rebuild check**: every frame is drawn again from its placements and compared with the source; the report
   lists each frame with the number of different pixels (0 when lossless).

Cost: `O(N)` for steps 1-3, `O(M)` for the votes (`M` matches, kept near linear by `MinRunLength` and the cut on
frequent keys), `O(P log P + area)` for the selection with `P` candidates. Exact optimum is a set cover problem
(NP hard): the greedy cover is the usual approximation.

## 5. Data model (namespace `ColourClashProcessing.FrameParts`)

| Type | Content |
|-|-|
| `FramePartsOptions` | immutable record, JSON serializable: background color(s), `Tolerance` (pixels), `MinRunLength`, `MinPartArea`, `MaxKeyFrequency`, `WindowLength`, part sheet padding |
| `SourceFrame` | index in the stack, rectangle in the stack, original blob id and rectangle in the original image, anchor |
| `FramePart` | id, rectangle in the part sheet, width, height, mask, number of uses |
| `PartPlacement` | readonly record struct `(PartId, X, Y, Order)`, relative to the frame anchor |
| `FrameComposition` | frame plus its placements (residual included) and its rebuild error in pixels |
| `FramePartsResult` | part sheet image, compositions, statistics (pixels before / after, saving %) |
| `FramePartsDecomposer` | `Process(ImageData stack, options, token)` and `Rebuild(result)` |

## 6. JSON descriptor

```json
{
  "Version": 1,
  "Source": { "Image": "ryu.png", "Stack": "ryu_stack.png", "BackgroundColor": "#FF00FF" },
  "PartSheet": { "Image": "ryu_parts.png", "Width": 55, "Height": 1830 },
  "Parts": [ { "Id": 1, "X": 0, "Y": 0, "Width": 40, "Height": 28, "Uses": 37 } ],
  "Frames": [
    {
      "Index": 0, "BlobId": 12,
      "Stack": { "X": 1, "Y": 1, "Width": 48, "Height": 52 },
      "Original": { "X": 310, "Y": 96, "Width": 48, "Height": 52 },
      "Placements": [ { "Part": 1, "X": 4, "Y": -52, "Order": 0 }, { "Part": 77, "X": 0, "Y": -24, "Order": 1 } ],
      "Error": 0
    }
  ]
}
```

`Original` keeps the way back to the blob in the source image; `Y` of a placement is negative because the anchor is
the bottom row.

## 7. Integration

- Pipeline step `FrameParts` after `Blob`: the current image (the stack) becomes the part sheet; `ExportFolder` /
  `ExportPrefix` for the JSON, the rebuilt frames and the report. A second step `FramePartsRebuild` reads a JSON and
  gives back the stack (the way back).
- Example pipeline in `ColourClash/PipelineExamples/FrameParts` on a small sheet, so the CI runs it.
- UI later: frames on the left, parts colored by id, rebuilt frame and difference.

## 8. Tests

- synthetic frames built in code from known parts (two torsos, four leg poses, overlap): the parts must be found and
  all frames rebuilt exactly;
- a part moved by a few pixels between frames: found with the same id and a different placement;
- an arm sticking out on the left of some rows (case of section 3.2): the common part must still be found;
- lossy level: two parts that differ by 2 pixels are merged with `Tolerance = 2`, kept apart with 0;
- round trip: JSON → stack equal to the input.

## 9. Phases

1. Frames in the stack, runs and hashing, voting, regions, check, greedy cover, residuals, rebuild check, JSON,
   part sheet (vertical stack), pipeline steps and example, tests.
2. Lossy level beyond exact matches, packed part sheet (also the missing `BlobTools.RepackImages`), UI tab.
3. Later stages: animations from the JSON, flips, platform cost models and data, pre-shift.

## 10. Owner's answers (first round)

1. Still design; the example is a walk but the same applies to spaceships, cars and so on.
2. Input: the extracted blobs stacked vertically (`BlobTools.ReshapeVertical`).
3. Lossy level settable, as a number of pixels.
4. Parts may overlap.
5. Generic model: blobs separated and repacked as an image; the platform is a later stage.
6. Work at image level.
7. No flip for now (sheets usually face one side); later stage.
8. Bottom pixel as reference: fine.
9. No pre-shift for now.
10. JSON descriptor; it must allow the way back from the JSON to the original blob.

## 11. Open questions (second round)

11. The attached sheets arrived resampled (8000 rows high, 50 000 to 77 000 colors, blurred edges, no clean
    background rows between the frames): can you put the originals in the repository (for example
    `Images/Test/FrameParts/`) or attach them zipped?
12. Is the background always one exact color (magenta in the sheets), or do I keep the threshold with tolerance of
    `BlobOptions`?
13. Minimum part size (`MinPartArea`): a part of a few pixels saves nothing once the placement data is counted.
    Proposal: 16 pixels by default.
14. Residual: is "one residual part per frame with its unique pixels" fine, or should the residual also be split
    into smaller pieces?
15. Lossy level: is the tolerance counted per placement (pixels wrong where one part is drawn) or per whole frame?
    Proposal: per frame, which is what you see.
16. Part sheet: vertical stack like the input for phase 1, packed later: fine?
