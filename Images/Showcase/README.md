# Showcase

Pictures of the README showcase. Every `.json` file is a pipeline of the command line tool that writes the `.png`
next to it; `make_banner.py` (Python with Pillow) composes `banner.png` from the `banner` results.

```bash
dotnet run --project ColourClash/ColourClash.csproj -- run Images/Showcase
python Images/Showcase/make_banner.py
```

| Folder | Source | Machines |
|-|-|-|
| `8bit` | `kodim23` (parrots) | Commodore 64 multicolor, FLI and PETSCII text, ZX Spectrum, Amstrad CPC mode 0 |
| `16bit` | `kodim21` (lighthouse) | Amiga OCS 32 colors, Extra Half-Brite, HAM6, copper, AGA HAM8 and 256 colors, Atari ST, Atari STE |
| `pc` | `kodim14` (rafting) | Hercules, CGA mode 4, CGA composite, EGA, VGA |
| `banner` | `kodim23` | ZX Spectrum, Amstrad CPC, Commodore 64, Amiga HAM6, EGA, cut into slices |

The results are enlarged 2x with nearest neighbour (no new colors), Hercules is kept at 720x348.
The ZX Spectrum pipelines raise the saturation first (HSV step), so that more cells get a color.

## Sources
`Sources/kodim14.png`, `kodim21.png`, `kodim23.png` are from the Kodak Lossless True Color Image Suite (Photo CD PCD0992),
widely used as test images and described by its publishers as released by the Eastman Kodak Company for unrestricted
usage (see [r0k.us/graphics/kodak](http://r0k.us/graphics/kodak/)).
