#!/usr/bin/env python3
"""Turns each source image into a material that repeats without seams: color.png, normal.png, and orm.png.

Usage: ./build.py [name...]    (needs numpy, OpenCV, and Pillow)

The images only show colours, so the relief is an estimate: what is darker than its surroundings lies deeper. That fits
gaps between panels, cracks, and pores, which is all that is needed here.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import cv2
import numpy as np
from PIL import Image

# size: pixels of the colours; the rest has half of that
# even: how much of the large patches of light and dark to remove, which would give away the repetition (0 to 1)
# relief: strength of the bumps
# rough: roughness of the darkest and the brightest parts
# metal: how metallic it is
# gilt: only what is as yellow as gold is that metallic, and the rest isn't at all
# light: how red windows or sap are, from which on they shine (0 to 1); makes a light.png of what does
MATERIALS = {
    "road": dict(size=2048, even=0.5, relief=2.2, rough=(0.62, 0.38), metal=0.0),
    "metal": dict(size=1024, even=0.6, relief=2.2, rough=(0.70, 0.38), metal=0.55),
    "lake": dict(size=2048, even=0.85, relief=1.0, rough=(0.10, 0.62), metal=0.0),
    "crystal": dict(size=1024, even=0.5, relief=1.2, rough=(0.12, 0.50), metal=0.0),
    "stone": dict(size=1024, even=0.8, relief=0.8, rough=(0.60, 0.34), metal=0.0),
    "rock": dict(size=1024, even=0.6, relief=3.0, rough=(0.95, 0.75), metal=0.0),
    "basalt": dict(size=1024, even=0.7, relief=3.0, rough=(0.92, 0.62), metal=0.0),
    "lava": dict(size=1024, even=0.0, relief=1.5, rough=(0.80, 0.50), metal=0.0),
    "dragon_scales": dict(size=1024, even=0.2, relief=2.0, rough=(0.45, 0.24), metal=0.85),
    "dojo_wood": dict(size=1024, even=0.5, relief=1.6, rough=(0.55, 0.35), metal=0.0),
    "glacier": dict(size=2048, even=0.4, relief=2.6, rough=(0.16, 0.55), metal=0.0),
    "snow": dict(size=1024, even=0.8, relief=1.4, rough=(0.85, 0.60), metal=0.0),
    "canopy": dict(size=2048, even=0.75, relief=2.6, rough=(0.95, 0.80), metal=0.0),
    "meadow": dict(size=1024, even=0.75, relief=1.8, rough=(0.95, 0.80), metal=0.0),
    "palace": dict(size=2048, even=0.0, relief=2.0, rough=(0.55, 0.30), metal=0.9, gilt=True, light=0.91),
    "gilded": dict(size=1024, even=0.3, relief=3.0, rough=(0.55, 0.26), metal=1.0),
    "roots": dict(size=2048, even=0.4, relief=3.4, rough=(0.85, 0.50), metal=0.0, light=0.72),
    "bark": dict(size=1024, even=0.6, relief=3.0, rough=(0.92, 0.62), metal=0.0),
    "roof_tiles": dict(size=1024, even=0.5, relief=3.0, rough=(0.50, 0.30), metal=0.1),
}
SEAM = 48  # width of the transition at the edges (px)


def blur(image, sigma):
    """A Gaussian blur that continues on the opposite side."""
    pad = min(int(sigma * 3), image.shape[0] - 1)
    wrapped = cv2.copyMakeBorder(image, pad, pad, pad, pad, cv2.BORDER_WRAP)
    return cv2.GaussianBlur(wrapped, (0, 0), sigma)[pad:-pad, pad:-pad]


def close_seam(image):
    """Spreads the difference between the first and the last column over both sides, so that they meet."""
    step = image[:, 0] - image[:, -1]
    step = cv2.GaussianBlur(step[:, None], (1, 0), sigmaX=0.1, sigmaY=6).reshape(step.shape)
    fade = np.clip(1 - (np.arange(image.shape[1]) + 0.5) / SEAM, 0, 1) ** 2
    image = image - 0.5 * step[:, None] * fade[None, :, None]
    return image + 0.5 * step[:, None] * fade[None, ::-1, None]


def build(name):
    settings = MATERIALS[name]
    folder = Path(__file__).parent / name
    image = Image.open(folder / "source.jpg").convert("RGB")
    size = settings["size"]
    color = np.asarray(image.resize((size, size), Image.Resampling.LANCZOS)).astype(np.float32) / 255
    color = close_seam(close_seam(color).transpose(1, 0, 2)).transpose(1, 0, 2)
    large = blur(color, size / 14)
    color = np.clip(color - settings["even"] * (large - large.mean((0, 1))), 0, 1)

    height = color.mean(2)
    height = (height - blur(height, size / 40)) / height.std()
    height = 0.65 * blur(height, 1.0) + 0.35 * blur(height, 4.0)
    slope = settings["relief"] * size / 2048 * 0.5
    x = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) * slope
    y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * slope  # up is positive, as in glTF
    normal = np.stack([x, y, np.ones_like(x)], 2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    brightness = np.clip(0.5 + height / 5, 0, 1)
    dark, bright = settings["rough"]
    occlusion = np.clip(1 + np.minimum(height + 0.6, 0) * 0.25, 0.35, 1)
    metal = np.full_like(x, settings["metal"])
    if settings.get("gilt"):
        yellow = (color[..., 0] - color[..., 2]) / np.maximum(color[..., 0], 0.05)
        metal *= np.clip((blur(yellow, 1.5) - 0.28) / 0.17, 0, 1)
    orm = np.stack([occlusion, dark + (bright - dark) * brightness, metal], 2)
    files = {"color": color, "normal": normal * 0.5 + 0.5, "orm": orm}
    if "light" in settings:
        files["light"] = color * np.clip((blur(color[..., 0], 1.0) - settings["light"]) / 0.06, 0, 1)[..., None]
    for file, values in files.items():
        if file != "color":
            values = cv2.resize(values.astype(np.float32), (size // 2, size // 2), interpolation=cv2.INTER_AREA)
        Image.fromarray((values * 255 + 0.5).astype(np.uint8)).save(folder / f"{file}.png", optimize=True)
    return f"{name}: average colour {tuple(round(float(c), 3) for c in color.mean((0, 1)))}"


if __name__ == "__main__":
    names = sys.argv[1:] or [name for name in MATERIALS if (Path(__file__).parent / name / "source.jpg").exists()]
    with ProcessPoolExecutor(4) as pool:
        print(*pool.map(build, names), sep="\n")
