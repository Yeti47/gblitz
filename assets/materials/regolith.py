#!/usr/bin/env python3
"""Makes the material of the crater field in regolith/, without a source image: grey dust and rock, full of small craters.

Usage: ./regolith.py (needs numpy and Pillow)

Everything is computed on a surface that continues on its opposite side, so it repeats without seams.
"""

from pathlib import Path

import numpy as np
from PIL import Image

SIZE = 1024
CRATERS = 420
RELIEF = 3.2  # strength of the bumps

random = np.random.default_rng(7)


def noise(low, high, slope):
    """Random hills, between low and high waves per side. A larger slope makes the small ones flatter. 0 to 1."""
    y, x = np.meshgrid(np.fft.fftfreq(SIZE) * SIZE, np.fft.rfftfreq(SIZE) * SIZE, indexing="ij")
    waves = np.hypot(x, y)
    strength = np.where((waves >= low) & (waves <= high), np.maximum(waves, 1) ** -slope, 0)
    hills = np.fft.irfft2(np.fft.rfft2(random.standard_normal((SIZE, SIZE))) * strength, (SIZE, SIZE))
    return (hills - hills.min()) / (hills.max() - hills.min())


def craters():
    """Bowls with a raised rim, mostly small ones."""
    height = np.zeros((SIZE, SIZE))
    row, column = np.mgrid[0:SIZE, 0:SIZE]
    for _ in range(CRATERS):
        x, y = random.uniform(0, SIZE, 2)
        radius = 5 + 75 * random.uniform() ** 5
        # the shorter way around, so that craters continue on the other side
        dx = (column - x + SIZE / 2) % SIZE - SIZE / 2
        dy = (row - y + SIZE / 2) % SIZE - SIZE / 2
        place = np.hypot(dx, dy) / radius
        bowl = np.where(place < 1, place**2 - 1, 0) * 0.8
        rim = np.exp(-(((place - 1.05) / 0.22) ** 2)) * 0.45
        height += (bowl + rim) * radius**0.8 / 24
    return height


def save(name, image):
    pixels = (np.clip(image, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(pixels).save(Path(__file__).parent / "regolith" / name, optimize=True)


large, small = noise(2, 40, 1.4), noise(20, 400, 0.9)
cracks = 1 - np.clip(np.abs(noise(3, 90, 1.3) - 0.5) / 0.018, 0, 1)
bowls = craters()
height = 1.1 * large + 0.55 * small + bowls - 0.30 * cracks

shade = 0.27 + 0.13 * (large - 0.5) + 0.20 * (small - 0.5) + 0.07 * np.clip(bowls, -1, 1) - 0.10 * cracks
tint = noise(2, 12, 1.0)[..., None]
warm, cold = np.array([1.06, 0.98, 0.96]), np.array([0.95, 0.98, 1.10])
save("color.png", shade[..., None] * (tint * warm + (1 - tint) * cold))

dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * RELIEF * 4
dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * RELIEF * 4
normal = np.stack([-dx, dy, np.ones_like(dx)], -1)  # green points up, and rows go down
normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
save("normal.png", normal * 0.5 + 0.5)

openness = 1 - 0.45 * np.clip(-bowls, 0, 1) - 0.4 * cracks
save("orm.png", np.stack([openness, 0.96 - 0.14 * small, np.zeros_like(small)], -1))
