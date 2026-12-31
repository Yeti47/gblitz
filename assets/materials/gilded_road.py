#!/usr/bin/env python3
"""Makes the road of Glory's Ascent in gilded_road/, without a source image: golden hexagons with light in their seams.

Usage: ./gilded_road.py (needs numpy, OpenCV, and Pillow)

The game repeats it every 13 m, along the middle and both edges of the road. It adds light.png, how bright the seams are.
"""

from pathlib import Path

import cv2
import numpy as np
from PIL import Image

SIZE = 2048
COLUMNS, ROWS = 6, 6  # per side; both even, so that it continues on the opposite one. A hexagon is 2.2 m wide.
SEAM = 0.030  # half its width, as a share of a hexagon
BEVEL = 0.055

random = np.random.default_rng(12)


def noise(low, high, slope, stretch=1.0):
    """Random hills, between low and high waves per side. Stretched, they become scratches along the road. 0 to 1."""
    y, x = np.meshgrid(np.fft.fftfreq(SIZE) * SIZE, np.fft.rfftfreq(SIZE) * SIZE, indexing="ij")
    waves = np.hypot(x, y * stretch)
    strength = np.where((waves >= low) & (waves <= high), np.maximum(waves, 1) ** -slope, 0)
    hills = np.fft.irfft2(np.fft.rfft2(random.standard_normal((SIZE, SIZE))) * strength, (SIZE, SIZE))
    low, high = np.percentile(hills, (0.5, 99.5))
    return np.clip((hills - low) / (high - low), 0, 1)


def hexagons():
    """For every pixel, the distance to the nearest seam (0 to 0.5), and which hexagon it is in."""
    row, column = (np.mgrid[0:SIZE, 0:SIZE] + 0.5) / SIZE
    # in units of a hexagon's width, as if they were regular: they are stretched by 15% along the road
    x, y = column * COLUMNS, row * ROWS * np.sqrt(3) / 2
    best = np.full((SIZE, SIZE), 9.0)
    second, which = best.copy(), np.zeros((SIZE, SIZE), int)
    for i in range(-1, COLUMNS + 2):
        for j in range(-1, ROWS + 2):
            center = (i + 0.5 * (j % 2), j * np.sqrt(3) / 2)
            away = np.hypot(x - center[0], y - center[1])
            nearer = away < best
            second = np.where(nearer, best, np.minimum(second, away))
            which = np.where(nearer, (i % COLUMNS) + COLUMNS * (j % ROWS), which)
            best = np.minimum(best, away)
    return (second - best) / 2, which


def main():
    edge, which = hexagons()
    age = random.uniform(-1, 1, COLUMNS * ROWS)[which]
    clouds, scratches = noise(2, 24, 1.2), noise(60, 900, 0.4, stretch=0.06)
    plate = np.clip((edge - SEAM) / 0.012, 0, 1)
    # a thin engraved line follows the outline of every plate
    line = np.clip(1 - np.abs(edge - 0.17) / 0.008, 0, 1)

    gold = np.array([0.80, 0.56, 0.24]) * (1 + 0.10 * age[..., None]) + np.array([0.0, 0.02, 0.05]) * clouds[..., None]
    gold = gold * (0.80 + 0.20 * clouds + 0.10 * (scratches - 0.5) - 0.38 * line)[..., None]
    color = np.clip(gold * plate[..., None] + np.array([0.16, 0.10, 0.05]) * (1 - plate[..., None]), 0, 1)

    height = np.clip((edge - SEAM) / BEVEL, 0, 1) * 9 - 3.0 * line + 0.35 * scratches
    height = cv2.GaussianBlur(height, (0, 0), 1.2, borderType=cv2.BORDER_REFLECT)
    x = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) * 0.5
    y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 0.5
    normal = np.stack([x, y, np.ones_like(x)], 2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    roughness = np.clip(0.34 + 0.07 * age + 0.16 * (clouds - 0.5) + 0.10 * (scratches - 0.5) + 0.2 * line, 0.2, 0.9)
    roughness = roughness * plate + 0.8 * (1 - plate)
    orm = np.stack([0.6 + 0.4 * plate - 0.2 * line, roughness, 0.85 * plate], 2)
    light = np.clip(1 - edge / SEAM, 0, 1) ** 0.6 + 0.22 * np.exp(-((edge / 0.06) ** 2))
    light = np.repeat(np.clip(light, 0, 1)[..., None], 3, 2)

    folder = Path(__file__).parent / "gilded_road"
    for name, values, size in (("color", color, SIZE), ("normal", normal * 0.5 + 0.5, SIZE // 2), ("orm", orm, SIZE // 2),
                               ("light", light, SIZE // 2)):
        values = cv2.resize(values.astype(np.float32), (size, size), interpolation=cv2.INTER_AREA)
        Image.fromarray((values * 255 + 0.5).astype(np.uint8)).save(folder / f"{name}.png", optimize=True)


if __name__ == "__main__":
    main()
