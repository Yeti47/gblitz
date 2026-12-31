#!/usr/bin/env python3
"""Makes glory.png, the sky of Glory's Ascent, from glory_source.jpg: a strip of clouds around the horizon.

Usage: ./glory.py (needs numpy, OpenCV, and Pillow)

The strip goes all the way around, and is an eighth as high as it is wide: 45 degrees. Above it, the sky is computed.
"""

from pathlib import Path

import cv2
import numpy as np
from PIL import Image

FOLDER = Path(__file__).parent
WIDTH, HEIGHT = 7168, 1792  # 90 degrees from top to bottom
SUN = 17.8  # degrees above the horizon, as the light in AscentWorld.cs
SUN_ROW = 0.485  # where the source has it, from the top
SPAN = 45.0
SEAM = 420  # px at each end, over which the difference between both edges fades
ZENITH = np.array([0.215, 0.215, 0.405])
BLEND = 16.0  # degrees below the strip's top, over which it becomes the computed sky


def blur_around(row, sigma):
    pad = int(sigma * 3)
    wrapped = np.concatenate([row[-pad:], row, row[:pad]])[None]
    return cv2.GaussianBlur(wrapped, (0, 0), sigmaX=sigma, sigmaY=0.01)[0, pad:-pad]


def main():
    source = Image.open(FOLDER / "glory_source.jpg").convert("RGB")
    rows = round(SPAN / 90 * HEIGHT)
    strip = np.asarray(source.resize((WIDTH, rows), Image.Resampling.LANCZOS)).astype(np.float32) / 255

    # only the colours differ where the edges meet, so a smooth correction is enough
    step = cv2.GaussianBlur(strip[:, 0] - strip[:, -1], (1, 0), sigmaX=0.1, sigmaY=5).reshape(rows, 3)
    fade = np.clip(1 - np.arange(WIDTH) / SEAM, 0, 1) ** 2
    strip = strip - 0.5 * step[:, None] * fade[None, :, None] + 0.5 * step[:, None] * fade[None, ::-1, None]

    top = SUN + SUN_ROW * SPAN  # degrees
    elevation = 90 - (np.arange(HEIGHT) + 0.5) / HEIGHT * 90
    inside = np.clip((top - elevation) / 90 * HEIGHT, 0, rows - 1).astype(int)
    edge = blur_around(strip[: rows // 30].mean(0), 500)
    up = np.clip((elevation - top + BLEND) / (90 - top + BLEND), 0, 1)[:, None, None]
    above = edge[None] * (1 - up) ** 1.6 + ZENITH * (1 - (1 - up) ** 1.6)
    share = np.clip((elevation - top + BLEND) / BLEND, 0, 1)
    share = (share * share * (3 - 2 * share))[:, None, None]
    sky = strip[inside] * (1 - share) + above * share
    # finer than 8 bits can show: without noise, the gradient has steps
    sky = sky + np.random.default_rng(5).uniform(-0.5, 0.5, sky.shape) / 255 * (share > 0.5)
    Image.fromarray((np.clip(sky, 0, 1) * 255 + 0.5).astype(np.uint8)).save(FOLDER / "glory.png", optimize=True)

    linear = lambda c: np.where(c < 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    for name, low, high in (("horizon", 0, 6), ("middle", 20, 40), ("top", 60, 90)):
        part = linear(sky[(elevation >= low) & (elevation < high)]).mean((0, 1))
        print(name, *(round(float(c), 3) for c in part))


if __name__ == "__main__":
    main()
