# Frame parts – work plan

Status: **phases 0 and 1 implemented** (see the progress notes at the end); phases 2-3 still design.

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
| Residual | the pixels of a frame that no shared part covers: one part if it has at most `MinResidualPart` pixels, otherwise split into its connected pieces |
| Lossy level | `MaxFrameError`: number of pixels that may differ between a rebuilt frame and its source (whole frame, decision 15) |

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
  exit confirms them within `MaxFrameError`.

### 3.3 Measurements on the owner's sheets

Throwaway Python prototype on the 16 color sheets attached by the owner (magenta background, frames split on the
background rows): left alignment of whole rows with a hash table, then runs of at least 4 pixels hashed, offset
voting between frames and a check of the equal pixels at the 40 best offsets of each frame.

| Sheet | Size | Frames | Pixels in rows equal to a row of another frame (owner's step 1-2) | Pixels covered by earlier frames | Stored |
|-|-|-|-|-|-|
| Ryu | 88 × 12897 | 175 | 54% | 65% | 35% |
| Ken | 88 × 12722 | 174 | 58% | 68% | 32% |
| Chun-Li | 88 × 14112 | 188 | 66% | 70% | 30% |
| Cammy | 100 × 13675 | 212 | 50% | 64% | 36% |
| Vega | 120 × 13179 | 164 | 76% | 70% | 30% |

- Whole row hashing (owner's algorithm with 2c): about 25 ms per sheet. All pairs of rows (2a) would be 7 to
  10 · 10⁹ comparisons on these sheets, so the hash table is needed.
- Voting and check: under 0.5 s per sheet in Python. "Stored" is an estimate: placements are not counted and the
  covered pixels are not yet split into parts of at least `MinPartArea`.
- Some sheets (Guile, Blanka, Sagat...) have no background row between the frames; the owner checked that their
  frames are still separate blobs, so frames are found by blob detection, not by background rows.

## 4. Refined algorithm (proposal)

It keeps the owner's idea (normalized rows, chains of identical pixels, check on the images) and makes it linear:

1. **Frames**: read the frame rectangles from the ROI JSON of the stack (section 7) or, without it, find them by
   blob detection on the stack with the same threshold and tolerance of `BlobOptions` (decision 12); record each
   frame rectangle, its original blob id, its anchor. The input is in palette mode, at most 256 colors (decision 11),
   so a pixel is its palette index and equal means equal index.
2. **Runs**: extract the runs of every row with their colors (existing `Shape` / `RunLength`); each run is
   normalized to x = 0 (owner's step 1, per run) and hashed. Long runs are also indexed by windows of fixed
   length `L` (rolling hash), so a run partly covered by another part can still match.
3. **Matches**: a hash table maps each key to its occurrences `(frame, y from anchor, x)`. Two occurrences in
   different frames give an offset `(dx, dy)` between the frames: owner's step 2, without comparing all pairs.
4. **Voting**: matches are counted per `(frameA, frameB, dx, dy)`. A rigid common part produces many matches with
   the same offset on consecutive rows: the peaks are the candidate parts.
5. **Regions**: the matching pixels of one peak are joined into connected regions (`BlobBuilder` union-find,
   already in the code); a region below `MinPartArea` is dropped.
6. **Check**: every region is compared pixel by pixel on the real frames (owner's step 3); with a lossy level a
   region may be accepted with some different pixels as long as every frame stays within `MaxFrameError`. A region found between A and B is also tried on the other frames that voted the same key.
7. **Selection**: greedy cover: the part that saves the most pixels (area × (uses − 1)) is taken first, its pixels
   are marked covered in every frame that uses it, the gains of the others are updated; repeat until no part saves
   at least `MinPartArea` pixels. Parts may overlap (decision 4): a later placement draws over an earlier one.
8. **Residual**: the uncovered pixels of each frame become one residual part when they are at most
   `MinResidualPart`, otherwise one part per connected piece (decision 14).
9. **Rebuild check**: every frame is drawn again from its placements and compared with the source; the report
   lists each frame with the number of different pixels (0 when lossless).

Cost: `O(N)` for steps 1-3, `O(M)` for the votes (`M` matches, kept near linear by `MinRunLength` and the cut on
frequent keys), `O(P log P + area)` for the selection with `P` candidates. Exact optimum is a set cover problem
(NP hard): the greedy cover is the usual approximation.

## 5. Data model (namespace `ColourClashProcessing.FrameParts`)

| Type | Content |
|-|-|
| `FramePartsOptions` | immutable record, JSON serializable: `Threshold` (the `ThresholdOptions` of `BlobOptions`), `MaxFrameError` (pixels, 0 = lossless), `MinPartArea` (16), `MinResidualPart`, `MinRunLength`, `MaxKeyFrequency`, `WindowLength`, part sheet layout (vertical stack or packed, section 7) |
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

## 7. Packing and ROI JSON (decisions 16, 17, 18)

These pieces are independent of the decomposition and useful on their own, so they come first (phase 0).

**ROI JSON.** Every image made of pieces gets a JSON with the rectangle of each piece:

```json
{
  "Version": 1,
  "Image": "ryu_stack.png", "Width": 88, "Height": 12897,
  "Source": "ryu.png", "BackgroundColor": "#FF00FF",
  "Rois": [ { "Id": 1, "BlobId": 12, "X": 1, "Y": 1, "Width": 48, "Height": 52,
              "Source": { "X": 310, "Y": 96, "Width": 48, "Height": 52 }, "Area": 1712 } ]
}
```

- **Blob analysis** (decision 18): `Blob` can write the ROI JSON of the blobs it kept (id, bounding box in the
  source, area); `ReshapeVertical` and the packer add the rectangle of each blob in the image they build. The
  `Blob` pipeline step gets an option `RoiFile`.
- **Frame parts**: the part sheet has its ROI JSON too; the frame JSON of section 6 refers to the part ids.

**Packing on minimum surface** (decision 17): a new `BlobTools.PackImages` (it implements the missing
`RepackImages`) places the bobs in the smallest image:

- MaxRects with the bottom-left rule, pieces sorted by height then width, no rotation (sprites have a fixed
  orientation);
- the sheet width is searched from the widest bob up to about twice the square root of the total area, 32 widths
  in a coarse pass and 32 around the best one in a fine pass; the result with the least area wins (ties: the most
  square);
- options: `Padding` between bobs, `WidthAlign` (1 by default; 8 or 16 later for the platforms), `MaxWidth`;
- cost `O(n²)` per tried width with `n` bobs: a few hundred bobs take milliseconds;
- output: the packed image plus its ROI JSON, from which every bob is cut back out.

The parts of the frame parts stage are stacked vertically like the bobs (decision 16), or packed with the same
method.

## 8. Integration

- Pipeline step `FrameParts` after `Blob`: the current image (the stack) becomes the part sheet; `ExportFolder` /
  `ExportPrefix` for the JSON, the rebuilt frames and the report. A second step `FramePartsRebuild` reads a JSON and
  gives back the stack (the way back).
- Example pipeline in `ColourClash/PipelineExamples/FrameParts` on a small sheet, so the CI runs it.
- UI later: frames on the left, parts colored by id, rebuilt frame and difference.

## 9. Tests

- synthetic frames built in code from known parts (two torsos, four leg poses, overlap): the parts must be found and
  all frames rebuilt exactly;
- a part moved by a few pixels between frames: found with the same id and a different placement;
- an arm sticking out on the left of some rows (case of section 3.2): the common part must still be found;
- lossy level: two parts that differ by 2 pixels are merged with `MaxFrameError = 2`, kept apart with 0;
- round trip: JSON → stack equal to the input.

## 10. Phases

0. ROI JSON for the blob analysis and the vertical stack, `PackImages` on minimum surface with its ROI JSON, pipeline
   options and examples, tests (pack, cut back out, compare).
1. Frames in the stack, runs and hashing, voting, regions, check, greedy cover, residuals, rebuild check, JSON,
   part sheet (vertical stack), pipeline steps and example, tests.
2. Lossy level beyond exact matches, packed part sheet (also the missing `BlobTools.RepackImages`), UI tab.
3. Later stages: animations from the JSON, flips, platform cost models and data, pre-shift.

## 11. Owner's answers (first round)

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

## 12. Open questions (second round, answered)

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

## 13. Owner's answers (second round)

11. Images arrive already reduced, in palette mode, at most 256 colors.
12. Keep the threshold with tolerance of `BlobOptions`.
13. `MinPartArea` 16 pixels, as a parameter.
14. Residual in one part if at most `MinResidualPart` pixels, otherwise split.
15. Lossy level on the whole frame.
16. Parts stacked vertically, like the bobs.
17. A method to pack the bobs on the minimum surface, with a JSON of the ROI coordinates.
18. The ROI JSON is useful for the blob analysis too.

## 14. Open questions (third round)

19. Frames made of separate pieces (a projectile, a detached hand, a shadow) become several blobs. Should the blob
    analysis merge blobs whose boxes are closer than `MergeDistance` pixels, or is one blob per frame always true on
    your sheets?
20. ROI JSON of the blob analysis: written only when `RoiFile` is set, or always next to the exported blobs?
21. `MinResidualPart`: proposal 64 pixels by default.
22. Can I start the implementation with phase 0 (ROI JSON and packing), which is small and independent?

## 15. Owner's answers (third round)

19. Do not merge near blobs: one blob is one piece.
20. The ROI JSON of the blob analysis is always written next to the exported blobs.
21. `MinResidualPart` 256 pixels by default.
22. Implement phase 0.

## Progress

- **Phase 0 done**: `RoiMap` / `RoiEntry` / `RoiRect` (JSON, `Cut`, `Validate`), `Blob.ToRoiMap()`,
  `ReshapeVertical(..., out RoiMap)`, `RectanglePacker` with `PackOptions` (`Padding`, `WidthAlign`, `MaxWidth`),
  `BlobTools.PackImages` and `RepackImages` (sheet plus `{prefix}Pack.json`); `Blob` step options `Layout`
  (`Vertical`, `Packed`), `WidthAlign`, `MaxWidth`, `RoiFile`, and with `ExportFolder` the files `{prefix}Blobs.json`
  and `{prefix}Rois.json`; the UI writes `{prefix}Blobs.json` next to the saved frames; example
  `PipelineExamples/Blob/pack-sprites.json`; tests `TestBlobPack`. On four of the owner's sheets (164-188 frames) the
  packed sheet is 87-90% full, 48-64% of the vertical stack area, in 0.1-0.16 s.
- **Phase 1 done**: `ColourClashProcessing.FrameParts`: `FramePartsOptions`, `FramePartsMap` (JSON with `FramePart`,
  `FrameComposition`, `PartPlacement`), `FramePartsDecomposer.Process` / `Rebuild`; pipeline steps `FrameParts` and
  `FramePartsRebuild` (the ROI map of the previous `Blob` step gives `Original` to every frame); example
  `PipelineExamples/FrameParts/frame-parts.json`; tests `TestFrameParts`. Lossless only: the lossy level
  (`MaxFrameError`) moves to phase 2. Changes from section 4, found on the owner's sheets:
  - voting on whole runs found few offsets: a row of a solid sprite is one long run, so any change in the row changes
    its key. Votes use windows of `2 × MinRunLength` pixels at every position (still the owner's idea: the key is the
    content, not the column);
  - besides the regions equal to one other frame, the **signature regions** are candidates too: pixels of a frame
    grouped by the set of other frames they match (the torso matches many frames, the legs a few);
  - `Passes` (3): later passes look for parts among the pixels still uncovered; they add 1-2%.
  - Results: 44-61% of the pixels stored on eight sheets (table in the README), 0.3-1.5 s per sheet, every frame
    rebuilt exactly. The prototype of section 3.3 estimated 30-36%, but it let a frame reuse any pixels of an earlier
    frame; with parts stored once and drawn whole, a piece shared by only some of the frames that share a bigger part
    must become a separate part. Placements are not counted yet: thawk needs about 7000 of them.
- **Phase 1, owner's test**: the free regions came out as odd crops (boxes cut out of boxes), while the owner expects
  the frames split into horizontal slices. New default `Strategy = Bands` (strategy A of section 3.4): rows keyed from
  their first to their last opaque column (owner's left alignment), longest common bands of every pair of frames and
  bands of rows matching the same set of frames, greedy cover without overlaps, residual bands; `MinBandHeight` (4).
  The free regions stay as `Strategy = Regions`. Bands store 48-65% of the pixels with about 300 placements per sheet
  (regions 44-61% with up to 7000); README table. UI: **Frame Parts** button in the R.Eng. tab.
- **Thin slices**: on the owner's request, `MinBandHeight` (now 8) and `MinBandWidth` (8) set the smallest shared band;
  a band is also never placed where it would leave a gap thinner than `MinBandHeight` above or below it, so the
  residual bands are not thin either. UI: **Min H/W** next to **Frame Parts**. Costs a few percent of storage
  (Blanka 61% to 70%, the others 1-5%).
- **Identical frames**: on the owner's request, frames with the same size and pixels are analysed once; the copies
  reuse the placements of the first one (`FrameComposition.SameAs`). Up to 81 copies per sheet; slightly smaller
  part sheets (Blanka 70.1% to 68.9%, Chun-Li 64.2% to 62.7%) and fewer frames to analyse.

