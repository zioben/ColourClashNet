using System.ComponentModel;

namespace ColourClashNet.Color.Transformation
{
    /// <summary>
    /// Tile based systems with preset settings for <see cref="TilePalettesOptions"/>.
    /// </summary>
    public enum TileSystem
    {
        /// <summary>The settings of the options record.</summary>
        Custom,
        /// <summary>Sega Master System: RGB222, 2 palettes of 16, 8x8 tiles, 448 tiles.</summary>
        MasterSystem,
        /// <summary>Sega Game Gear: RGB444, 2 palettes of 16, 8x8 tiles, 448 tiles.</summary>
        GameGear,
        /// <summary>Sega Mega Drive: RGB333, 4 palettes of 15 + backdrop color, 8x8 tiles.</summary>
        MegaDrive,
        /// <summary>NES: fixed palette, 4 palettes of 3 + universal background, one palette per 16x16 area, 256 tiles.</summary>
        Nes,
        /// <summary>SNES mode 1: RGB555, 8 palettes of 15 + backdrop color, 8x8 tiles, 1024 tiles.</summary>
        SnesMode1,
        /// <summary>Game Boy: 4 fixed shades, 1 palette, 8x8 tiles, 256 tiles.</summary>
        GameBoy,
        /// <summary>Game Boy Color: RGB555, 8 palettes of 4, 8x8 tiles, 512 tiles.</summary>
        GameBoyColor,
        /// <summary>PC Engine: RGB333, 16 palettes of 15 + shared color 0, 8x8 tiles.</summary>
        PcEngine,
        /// <summary>Neo Geo: RGB555 (approximation of the 16 bit color), 256 palettes of 15 + backdrop, 16x16 tiles.</summary>
        NeoGeo,
    }

    /// <summary>
    /// Options of <see cref="ColorTransformTilePalettes"/>: the image is cut into tiles, every tile (or attribute area)
    /// uses one of <see cref="Palettes"/> palettes of <see cref="ColorsPerPalette"/> colors.
    /// <para/>
    /// With <see cref="System"/> set to a console, the preset of the console is used and the other settings of this group
    /// are ignored (see <see cref="GetEffective"/>); <see cref="TileSystem.Custom"/> uses them.
    /// </summary>
    public sealed record TilePalettesOptions : TransformOptions
    {
        /// <inheritdoc/>
        public override ColorTransformType TransformType => ColorTransformType.ColorReductionTilePalettes;

        /// <summary>Console preset, or Custom.</summary>
        [Category("Tiles"), Description("Console preset; Custom uses the settings below")]
        public TileSystem System { get; init; } = TileSystem.MegaDrive;

        /// <summary>Tile width in pixels.</summary>
        [Category("Tiles (custom)"), Description("Tile width")]
        public int TileWidth { get; init; } = 8;

        /// <summary>Tile height in pixels.</summary>
        [Category("Tiles (custom)"), Description("Tile height")]
        public int TileHeight { get; init; } = 8;

        /// <summary>Width of the area that shares one palette (a multiple of the tile width; NES: 16).</summary>
        [Category("Tiles (custom)"), Description("Width of the area with one palette (multiple of the tile width)")]
        public int AreaWidth { get; init; } = 8;

        /// <summary>Height of the area that shares one palette.</summary>
        [Category("Tiles (custom)"), Description("Height of the area with one palette (multiple of the tile height)")]
        public int AreaHeight { get; init; } = 8;

        /// <summary>Number of palettes.</summary>
        [Category("Tiles (custom)"), Description("Number of palettes")]
        public int Palettes { get; init; } = 4;

        /// <summary>Colors of a palette, the shared color included.</summary>
        [Category("Tiles (custom)"), Description("Colors per palette, shared color included")]
        public int ColorsPerPalette { get; init; } = 16;

        /// <summary>One color (index 0) shared by every palette: backdrop / universal background.</summary>
        [Category("Tiles (custom)"), Description("Color 0 shared by every palette (backdrop)")]
        public bool SharedColor { get; init; } = true;

        /// <summary>Color depth of the hardware (ignored with a fixed palette).</summary>
        [Category("Tiles (custom)"), Description("Color depth of the hardware")]
        public ColorQuantizationMode ColorDepth { get; init; } = ColorQuantizationMode.RGB333;

        /// <summary>
        /// Fixed hardware palette (e.g. NES, Game Boy shades): the colors are picked from it. Custom: <see cref="TransformOptions.UserPalette"/>.
        /// </summary>
        [Category("Tiles (custom)"), Description("Pick the colors from UserPalette (fixed hardware palette)")]
        public bool FixedPalette { get; init; }

        /// <summary>Maximum number of different tiles (0 = no limit): the most similar tiles are merged.</summary>
        [Category("Tiles (custom)"), Description("Maximum different tiles, 0 = no limit")]
        public int MaxTiles { get; init; }

        /// <summary>The hardware can flip tiles: flipped copies count as the same tile.</summary>
        [Category("Tiles (custom)"), Description("Flipped tiles count as the same tile")]
        public bool AllowFlip { get; init; } = true;

        /// <summary>Iterations of the palette fitting.</summary>
        [Category("Tiles"), Description("Iterations of the palette fitting")]
        public int TrainingLoops { get; init; } = 10;

        /// <summary>
        /// NES palette (2C02), one of the common emulator approximations; index = NES color number ($00-$3F).
        /// </summary>
        public static IReadOnlyList<int> NesPalette { get; } = new[]
        {
            0x7C7C7C, 0x0000FC, 0x0000BC, 0x4428BC, 0x940084, 0xA80020, 0xA81000, 0x881400, 0x503000, 0x007800, 0x006800, 0x005800, 0x004058, 0x000000, 0x000000, 0x000000,
            0xBCBCBC, 0x0078F8, 0x0058F8, 0x6844FC, 0xD800CC, 0xE40058, 0xF83800, 0xE45C10, 0xAC7C00, 0x00B800, 0x00A800, 0x00A844, 0x008888, 0x000000, 0x000000, 0x000000,
            0xF8F8F8, 0x3CBCFC, 0x6888FC, 0x9878F8, 0xF878F8, 0xF85898, 0xF87858, 0xFCA044, 0xF8B800, 0xB8F818, 0x58D854, 0x58F898, 0x00E8D8, 0x787878, 0x000000, 0x000000,
            0xFCFCFC, 0xA4E4FC, 0xB8B8F8, 0xD8B8F8, 0xF8B8F8, 0xF8A4C0, 0xF0D0B0, 0xFCE0A8, 0xF8D878, 0xD8F878, 0xB8F8B8, 0xB8F8D8, 0x00FCFC, 0xF8D8F8, 0x000000, 0x000000,
        };

        /// <summary>Game Boy shades, from the lightest (shade 0) to the darkest (shade 3).</summary>
        public static IReadOnlyList<int> GameBoyShades { get; } = new[] { 0xE0F8D0, 0x88C070, 0x346856, 0x081820 };

        /// <summary>
        /// The settings used by the transformation: the preset of <see cref="System"/>, or this record for Custom.
        /// <para/>
        /// A method and not a property: a property returning the same record type would be expanded without end by the
        /// PropertyGrid (the options are expandable objects) and walked by the serializers.
        /// </summary>
        public TilePalettesOptions GetEffective() => System switch
        {
            TileSystem.MasterSystem => Preset(8, 8, 2, 16, false, ColorQuantizationMode.RGB222, 448, true),
            TileSystem.GameGear => Preset(8, 8, 2, 16, false, ColorQuantizationMode.RGB444, 448, true),
            TileSystem.MegaDrive => Preset(8, 8, 4, 16, true, ColorQuantizationMode.RGB333, 2048, true),
            TileSystem.Nes => Preset(8, 16, 4, 4, true, ColorQuantizationMode.RGB888, 256, false) with { FixedPalette = true, UserPalette = NesPalette.Distinct().ToList() },
            TileSystem.SnesMode1 => Preset(8, 8, 8, 16, true, ColorQuantizationMode.RGB555, 1024, true),
            TileSystem.GameBoy => Preset(8, 8, 1, 4, false, ColorQuantizationMode.RGB888, 256, false) with { FixedPalette = true, UserPalette = GameBoyShades },
            TileSystem.GameBoyColor => Preset(8, 8, 8, 4, false, ColorQuantizationMode.RGB555, 512, true),
            TileSystem.PcEngine => Preset(8, 8, 16, 16, true, ColorQuantizationMode.RGB333, 2048, false),
            TileSystem.NeoGeo => Preset(16, 16, 256, 16, true, ColorQuantizationMode.RGB555, 0, true),
            _ => this,
        };

        TilePalettesOptions Preset(int tile, int area, int palettes, int colors, bool shared, ColorQuantizationMode depth, int maxTiles, bool flip) => this with
        {
            TileWidth = tile,
            TileHeight = tile,
            AreaWidth = area,
            AreaHeight = area,
            Palettes = palettes,
            ColorsPerPalette = colors,
            SharedColor = shared,
            ColorDepth = depth,
            FixedPalette = false,
            MaxTiles = maxTiles,
            AllowFlip = flip,
        };

        /// <inheritdoc/>
        public override IEnumerable<string> Validate()
        {
            foreach (var error in base.Validate())
                yield return error;
            if (!Enum.IsDefined(System))
                yield return $"{nameof(System)} {System} is not valid";
            var e = GetEffective();
            if (e.TileWidth < 1 || e.TileHeight < 1 || e.TileWidth > 64 || e.TileHeight > 64)
                yield return $"tile size {e.TileWidth}x{e.TileHeight} not valid (1-64)";
            if (e.AreaWidth < e.TileWidth || e.AreaHeight < e.TileHeight || e.AreaWidth % e.TileWidth != 0 || e.AreaHeight % e.TileHeight != 0)
                yield return $"the area {e.AreaWidth}x{e.AreaHeight} must be a multiple of the tile {e.TileWidth}x{e.TileHeight}";
            if (e.Palettes < 1 || e.Palettes > 256)
                yield return $"{nameof(Palettes)} must be between 1 and 256 (is {e.Palettes})";
            if (e.ColorsPerPalette < 2 || e.ColorsPerPalette > 256)
                yield return $"{nameof(ColorsPerPalette)} must be between 2 and 256 (is {e.ColorsPerPalette})";
            if (e.FixedPalette && (e.UserPalette == null || e.UserPalette.Count == 0))
                yield return $"{nameof(FixedPalette)} needs the colors in {nameof(UserPalette)}";
            if (e.MaxTiles < 0)
                yield return $"{nameof(MaxTiles)} must not be negative";
            if (TrainingLoops < 1)
                yield return $"{nameof(TrainingLoops)} must be at least 1";
        }
    }
}
