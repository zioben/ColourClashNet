# Background tiles plan

Status: implemented (phases 1-3), see section 8.

## 1. Goal
Apply the frame parts idea to the backgrounds: cut every background (a blob of a sheet, like the frames) into tiles
of a fixed size (default 16x16), keep every different tile once, and describe every background as a map of tile
references. Flips and 90 degree rotations are options that let more tiles match.

Same rules as the frame parts: lossless by default, the JSON leads back to the original blobs, the rebuilt image is
checked pixel by pixel against the input.

## 2. Measurements on the owner's sheet
`CadillacBkg_Blob_1.png`: 1666x3272, 184 colors, magenta background, 15 blobs of at least 256 pixels (backgrounds,
pieces of backgrounds and a few small labels). Prototype in Python, exact matches only.

| Tiles | Grid | Tiles in the maps | Different | + flips | + flips and rotations |
|-|-|-|-|-|-|
| 16x16 | from the blob corner | 5024 | 2509 (49.9%) | 2437 (48.5%) | 2437 |
| 16x16 | best offset per blob | 5008 | 2285 (45.6%) | 2204 (44.0%) | 2204 |
| 8x8 | from the blob corner | 19531 | 8178 (41.9%) | 7826 (40.1%) | 7824 |
| 8x8 | best offset per blob | 19552 | 7729 (39.5%) | 7404 (37.9%) | 7401 |

- Half of the tiles are repeated (floors, walls, windows, sea).
- Flips save about 3%, rotations nothing on this sheet: arcade backgrounds are drawn for flips, rarely for rotations
  (and most consoles flip tiles but cannot rotate them).
- The grid offset matters: the same wall drawn in two backgrounds only matches when both grids fall on it the same
  way; trying the 16x16 offsets of every blob saves another 9%.

## 3. Proposed design
- `ColourClashProcessing/Tiles/`: `BackgroundTilesOptions`, `BackgroundTilesMap` (JSON), `BackgroundTilesDecomposer`
  with `Process` and `Rebuild`, like the frame parts.
- Options: `TileWidth` / `TileHeight` (16), `AllowFlip` (true), `AllowRotate` (false), `GridOffset`
  (`Origin` or `Best`), `Threshold` and `BackgroundColor` for the blobs, `MinBlobArea`, `Layout` and `Padding` of the
  tile sheet, `TilesPerRow` (16).
- Tiles: a tile is TileWidth x TileHeight pixels; the pixels of a border tile outside the blob are transparent (the
  background color) and are part of the tile, so tiles match only when their transparent pixels match too.
  A tile with no opaque pixel is not stored (empty cell).
- Matching: every tile gets a key for each allowed transform (8 with flips and rotations, square tiles only for
  rotations); the canonical key is the smallest, so a lookup finds the stored tile and the transform in one step.
- Map JSON: per background its blob, rectangle in the input and in the original sheet (ROI map), grid offset,
  columns, rows and cells `{ Tile, FlipX, FlipY, Rotate }` (`Tile` = -1 for an empty cell); tile list with the
  rectangle on the tile sheet and the number of uses.
- Tile sheet: the different tiles in a grid (`TilesPerRow`), in order of first use, like a tile bank; optional packed
  layout is not needed (all the tiles are the same size).
- Pipeline steps `BackgroundTiles` (`Options`, `MapFile`, `RebuiltFile`) and `BackgroundTilesRebuild`; example in
  `PipelineExamples/Tiles/`; tests with synthetic backgrounds (repeated, flipped, rotated, shifted tiles).
- UI, tab R.Eng.: button **Background Tiles** with tile size and the flip / rotate checkboxes; shows the tile sheet,
  **Save Blobs** also saves the tile sheet and the JSON.

## 4. Later steps (not in this plan unless asked)
- Lossy matching: tiles that differ by at most N pixels share one tile.
- Palettes per tile and the console exports (the `TilePalettes` transformation already does that on a single
  screen); a `TileMap` export of the result for one console.
- A different grid offset for parts of the same background.

## 5. Phases
1. Options, map, decomposer with flips, rotations and grid offset; rebuild and check; tests.
2. Pipeline steps and example; README.
3. R.Eng. tab.

## 6. Open questions
1. Input: the same as the frame parts, the blobs of the sheet stacked vertically (Repack -> Blob), every blob one
   background with its own map? Or the whole sheet without blob detection, one big map?
2. Grid offset: try the offsets of every blob (`Best`, 9% fewer tiles here, the offset is written in the JSON) by
   default, or always start the grid at the blob corner (`Origin`), as a hardware scroll position would need?
3. Rotations: they save nothing on this sheet and few machines can rotate a tile. Keep them as an option, off by
   default, with flips on by default?
4. Border tiles: the pixels outside the blob count as transparent and must match too (proposal), or are they "don't
   care" pixels, so a border tile can match any tile with the same opaque pixels (fewer tiles, but the rebuilt
   background shows the other tile's pixels where the source was transparent)?
5. Small blobs: the sheet has labels (a few letters, smaller than a tile). Skip blobs smaller than `MinBlobArea`
   (default 256 pixels, like the frame parts), or keep everything?
6. Colors: keep the source colors as they are (lossless, the palette is reduced later by other transformations)?
7. Tile sheet: a grid of `TilesPerRow` tiles (16), in order of first use, with no padding between tiles?
8. Empty tiles (only transparent pixels): not stored, cell `Tile = -1` in the map?
9. Lossy matching (tiles that differ by a few pixels share one tile): later, or now with a `MaxTileError` option
   (0 = lossless)?
10. Tile sizes: any `TileWidth` x `TileHeight` (rotations only when square), default 16x16?

## 7. Owner's answers
1. One map for the whole input image; partial maps are the user's job (pass partial images).
2. Offset per blob or per tile, as an option.
3. Horizontal flip, vertical flip and rotations, each a parameter.
4. The pixels outside the blobs are irrelevant.
5. Filter small blobs (`MinBlobArea`).
6. Keep the original colors.
7. Padding between the tiles, settable, default 0.
8. Always store the empty tile, as the first tile.
9. `MaxTileError` now, default 0.
10. Any `TileWidth` x `TileHeight`.

## 8. Progress
- `ColourClashProcessing/BackgroundTiles/`: `BackgroundTilesOptions` (`AllowFlipX`, `AllowFlipY`, `AllowRotate`,
  `MaxTileError`, `OffsetMode` `Blob` / `Tile`, `MinBlobArea`, `TilesPerRow`, `Padding`), `BackgroundTilesMap` (one
  JSON for the image: tiles, blobs with grid origin, placements with rotation and flips),
  `BackgroundTilesDecomposer` (`Process`, `Rebuild`).
- Matching: full cells through a hash of every transform of the full tiles; border cells (and every cell when
  `MaxTileError` > 0) by comparison with early exit; a border cell fills the transparent pixels of the tile it
  matches. Two border cells whose pixels do not overlap may share one tile.
- `Blob` offsets: the offset with the fewest cells not equal to a known tile (exact hash; border cells are not
  matched during this search, so a border cell that would match only at another offset is not seen).
- `Tile` offsets: per row, dynamic programming over the start columns; a new cell first shares its cost with its
  copies in the row, then the cells used once are dropped one by one and the row is solved again while it needs
  fewer tiles. Only horizontal shifts. Up to 4 passes over the whole image: each pass knows the cells the previous
  one used and how often (a cell used n times costs 1/n), the pass with the fewest tiles is kept.
- Pipeline steps `BackgroundTiles` and `BackgroundTilesRebuild`, example `PipelineExamples/BackgroundTiles/`
  (synthetic image `Images/tiled-background.png`), tests `TestBackgroundTiles`.
- UI: tab R.Eng., group **Background Tiles** (tile size, flips, rotate, offset mode, max error); **Save Blobs** saves
  `{prefix}Tiles.png` and `{prefix}Tiles.json`. Not tried: the UI runs on Windows only.
- Owner's sheet (16x16, flips): 35.6% of the cells stored with `Blob` offsets, 28.6% with `Tile` offsets, error 0.
- Owner's request: with no background color (the default of `BackgroundTilesOptions.Threshold`) the whole image is
  one background, cut into tiles like a single blob; the UI does it when no background color is picked.
