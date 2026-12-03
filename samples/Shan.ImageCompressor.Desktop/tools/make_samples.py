"""Builds the sample files WPF cannot write itself: an animated GIF and two WebP stills.

Run:  python samples/Shan.ImageCompressor.Desktop/tools/make_samples.py
Needs Pillow (pip install pillow). The output lands in the app's Assets folder,
where it is embedded into the executable.
"""
import math
import pathlib

from PIL import Image, ImageDraw

OUT = pathlib.Path(__file__).resolve().parent.parent / "Assets"
OUT.mkdir(parents=True, exist_ok=True)


def scene(w, h, t):
    """A sky, a moving sun and rolling hills; t in [0, 1) is the animation phase."""
    img = Image.new("RGB", (w, h))
    px = img.load()
    for y in range(h):
        for x in range(w):
            sky = y / h
            hill = h * (0.62 + 0.08 * math.sin(x / w * 6.3 + t * 6.283) + 0.04 * math.sin(x / w * 17))
            if y > hill:
                g = int(120 + 60 * math.sin(x * 0.05 + y * 0.03))
                px[x, y] = (40, max(60, g), 50)
            else:
                px[x, y] = (int(70 + 110 * sky), int(130 + 80 * sky), 235)
    d = ImageDraw.Draw(img)
    cx = int(w * (0.1 + 0.8 * t))
    cy = int(h * (0.35 - 0.2 * math.sin(t * math.pi)))
    r = h // 9
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(255, 205, 60))
    return img


def animated_gif():
    frames = [scene(320, 240, i / 30) for i in range(30)]
    frames[0].save(OUT / "animated.gif", save_all=True, append_images=frames[1:],
                   duration=80, loop=0, optimize=False)


def webp():
    # Grain makes it compress like a real photo; without it the lossless file is tiny and never needs compressing.
    photo = scene(1000, 625, 0.35)
    grain = Image.effect_noise(photo.size, 18).convert("RGB")
    photo = Image.blend(photo, grain, 0.08)
    photo.save(OUT / "photo-lossless.webp", lossless=True)

    badge = Image.new("RGBA", (800, 800), (0, 0, 0, 0))
    d = ImageDraw.Draw(badge)
    for i in range(40, 0, -1):
        c = int(255 * i / 40)
        d.ellipse((400 - i * 9, 400 - i * 9, 400 + i * 9, 400 + i * 9), fill=(c, 90, 255 - c, 255))
    d.rectangle((300, 360, 500, 440), fill=(255, 255, 255, 140))
    badge.save(OUT / "badge-alpha.webp", quality=90)

    # Animated WebP: the library rejects it with UnsupportedImageException (used by the error/fallback examples).
    frames = [scene(96, 64, i / 4) for i in range(4)]
    frames[0].save(OUT / "animated.webp", save_all=True, append_images=frames[1:], duration=120, loop=0)


if __name__ == "__main__":
    animated_gif()
    webp()
    for f in sorted(OUT.iterdir()):
        print(f"{f.name}: {f.stat().st_size // 1024} KB")
