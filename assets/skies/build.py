#!/usr/bin/env python3
"""Makes abyss.png: a black sun behind storm clouds. See README.md for what the game expects of a sky.

Usage: ./build.py (needs numpy and Pillow)
"""

from pathlib import Path

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 4096, 1024
SUN_HEIGHT = np.radians(22)  # DarkAbyss' Atmosphere.SunDirection
SUN_SIZE = np.radians(4.2)

random = np.random.default_rng(11)
LATTICE = random.uniform(size=(64, 64, 64)).astype(np.float32)


def noise(place):
    """Smooth random values between 0 and 1. In space instead of in the image: no seam, and no pole."""
    cell = np.floor(place).astype(int)
    t = place - cell
    t = t * t * (3 - 2 * t)
    x, y, z = (cell[..., i] % 64 for i in range(3))
    x1, y1, z1 = (x + 1) % 64, (y + 1) % 64, (z + 1) % 64
    tx, ty, tz = t[..., 0], t[..., 1], t[..., 2]
    mix = lambda a, b, s: a + (b - a) * s
    return mix(
        mix(mix(LATTICE[x, y, z], LATTICE[x1, y, z], tx), mix(LATTICE[x, y1, z], LATTICE[x1, y1, z], tx), ty),
        mix(mix(LATTICE[x, y, z1], LATTICE[x1, y, z1], tx), mix(LATTICE[x, y1, z1], LATTICE[x1, y1, z1], tx), ty),
        tz,
    )


def billows(place, octaves):
    total = np.zeros(place.shape[:-1])
    for i in range(octaves):
        total += noise(place * 2**i + 17.3 * i) * 0.5 ** (i + 1)
    return total / (1 - 0.5**octaves)


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


turn = (np.arange(WIDTH) + 0.5) / WIDTH * 2 * np.pi - np.pi  # 0 is the middle, where the sun is
fall = (np.arange(HEIGHT) + 0.5) / HEIGHT * np.pi / 2  # from straight up
turn, fall = np.meshgrid(turn, fall)
view = np.stack([np.sin(fall) * np.sin(turn), np.cos(fall), np.sin(fall) * np.cos(turn)], -1)
rise = view[..., 1:2]

sun = np.array([0, np.sin(SUN_HEIGHT), np.cos(SUN_HEIGHT)])
angle = np.arccos(np.clip(view @ sun, -1, 1))[..., None]
right = np.array([1.0, 0, 0])
around = np.arctan2(view @ np.cross(sun, right), view @ right)

# behind the clouds: a violet night with stars, and the corona of the black sun
sky = np.array([0.012, 0.012, 0.034]) + np.array([0.075, 0.035, 0.11]) * (1 - rise) ** 4
stars = np.zeros((HEIGHT, WIDTH))
count = 3500
rows = (np.arccos(random.uniform(0, 1, count)) / (np.pi / 2) * HEIGHT).astype(int) % HEIGHT
stars[rows, random.integers(0, WIDTH, count)] = random.uniform(0, 1, count) ** 4
sky = sky + stars[..., None] * np.array([0.75, 0.8, 1.0])

beyond = np.maximum(angle - SUN_SIZE, 0)
ring = np.stack([np.cos(around), np.sin(around), np.zeros_like(around)], -1)
rays = (0.45 + 1.1 * billows(ring * 5 + 9, 4) ** 2)[..., None]
corona = 1.6 * np.exp(-beyond / 0.012) + 0.55 * rays * np.exp(-beyond / 0.075) + 0.13 * np.exp(-beyond / 0.35)
sky = sky + corona * np.array([0.92, 0.72, 1.0])
sky = np.where(angle < SUN_SIZE, np.array([0.002, 0.002, 0.005]), sky)

# the clouds: a ceiling with holes, seen flatter and flatter towards the horizon
ceiling = view / (rise + 0.16)
warp = np.stack([billows(ceiling * 0.9 + k, 4) for k in (0, 31, 67)], -1) - 0.5
thick = billows(ceiling * np.array([0.8, 1, 1.5]) + 1.3 * warp + 3, 7)[..., None]
cover = smooth(0.40, 0.62, thick) * (1 - 0.65 * np.exp(-((angle / 0.22) ** 2)))
edge = np.exp(-(((cover - 0.35) / 0.25) ** 2))  # thin edges let the light through
light = 0.55 * np.exp(-angle / 0.42) + 0.030
cloud = (0.35 + 1.1 * (thick - 0.4)) * light * np.array([0.62, 0.46, 0.86]) + edge * light * np.array([0.42, 0.34, 0.60])
# the glow of whatever burns below the horizon
embers = smooth(0.42, 0.75, billows(np.stack([np.sin(turn), np.cos(turn), rise[..., 0]], -1) * 1.7 + 40, 3))
cloud = cloud + embers[..., None] * np.exp(-rise / 0.10) * np.array([0.30, 0.075, 0.035])
image = sky * (1 - cover) + cloud * cover

image = np.clip(image, 0, None)
image = image / (1 + image * 0.35)  # keeps the brightest parts from turning flat
image = np.where(image <= 0.0031308, image * 12.92, 1.055 * np.maximum(image, 1e-9) ** (1 / 2.4) - 0.055)
image = image + random.uniform(-0.5, 0.5, image.shape) / 255  # hides the steps between dark shades
pixels = (np.clip(image, 0, 1) * 255 + 0.5).astype(np.uint8)
Image.fromarray(pixels).save(Path(__file__).parent / "abyss.png", optimize=True)
