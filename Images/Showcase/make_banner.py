"""Composes banner.png from the banner/*.png results (run the banner pipelines first).

The same picture is cut into vertical slices, every slice taken from a different conversion,
enlarged 3x with nearest neighbour (no new colors) and labelled.
Requires Pillow: python make_banner.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
SLICES = [
    ("original.png", "Original"),
    ("zx-spectrum.png", "ZX Spectrum"),
    ("cpc.png", "Amstrad CPC"),
    ("c64.png", "Commodore 64"),
    ("amiga.png", "Amiga HAM6"),
    ("ega.png", "IBM EGA"),
]
SCALE = 3
HEIGHT = 192          # the ZX Spectrum slice is 192 lines high
LABEL = 34            # label band, in output pixels


def load_font(size):
    for name in ("DejaVuSans-Bold.ttf", "DejaVuSans.ttf", "arialbd.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default(size)


def main():
    images = [Image.open(HERE / "banner" / file).convert("RGB") for file, _ in SLICES]
    width = images[0].width
    step = width // len(SLICES)
    banner = Image.new("RGB", (width * SCALE, HEIGHT * SCALE + LABEL), (16, 16, 16))
    draw = ImageDraw.Draw(banner)
    font = load_font(18)
    for index, (image, (_, label)) in enumerate(zip(images, SLICES)):
        left = index * step
        right = width if index == len(SLICES) - 1 else left + step
        part = image.crop((left, 0, right, HEIGHT))
        part = part.resize((part.width * SCALE, part.height * SCALE), Image.NEAREST)
        banner.paste(part, (left * SCALE, 0))
        if index > 0:
            draw.line([(left * SCALE, 0), (left * SCALE, HEIGHT * SCALE + LABEL)], fill=(16, 16, 16), width=2)
        center = (left + right) * SCALE // 2
        draw.text((center, HEIGHT * SCALE + LABEL // 2), label, font=font, fill=(235, 235, 235), anchor="mm")
    banner.save(HERE / "banner.png", optimize=True)


if __name__ == "__main__":
    main()
