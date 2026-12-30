#!/usr/bin/env python3
"""Makes veil.png from veil_source.jpg: a much larger moon, and a skyline with lit windows along the horizon.

Usage: ./veil.py    (needs numpy and Pillow)
"""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

FOLDER = Path(__file__).parent
MOON = (3840, 1622, 64)  # in the source: across, down, radius
GROWTH = 2.8
MOON_AT = 1500  # 20 degrees above the horizon, as high as the light of Blacklight Veil comes from

sky = Image.open(FOLDER / "veil_source.jpg").convert("RGB")
width, height = sky.size

x, y, radius = MOON
disc = sky.crop((x - radius, y - radius, x + radius, y + radius))
big = round(2 * radius * GROWTH)
disc = disc.resize((big, big), Image.Resampling.LANCZOS)
mask = Image.new("L", disc.size)
ImageDraw.Draw(mask).ellipse((20, 20, big - 20, big - 20), fill=255)
mask = mask.filter(ImageFilter.GaussianBlur(3))

# the small one disappears into the colours around it
patch = sky.crop((x - 110, y - 110, x + 110, y + 110)).filter(ImageFilter.GaussianBlur(70))
hide = Image.new("L", patch.size)
ImageDraw.Draw(hide).ellipse((20, 20, 200, 200), fill=255)
sky.paste(patch, (x - 110, y - 110), hide.filter(ImageFilter.GaussianBlur(10)))

halo = Image.new("L", sky.size)
ImageDraw.Draw(halo).ellipse((x - big * 0.62, MOON_AT - big * 0.62, x + big * 0.62, MOON_AT + big * 0.62), fill=150)
halo = halo.filter(ImageFilter.GaussianBlur(120))
pixels = np.asarray(sky, np.float32) + np.asarray(halo, np.float32)[..., None] / 255 * np.array([150, 120, 200])
sky = Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8))
sky.paste(disc, (x - big // 2, MOON_AT - big // 2), mask)

# three rows of towers, the farthest the palest
random = np.random.default_rng(7)
draw = ImageDraw.Draw(sky)
windows = [(255, 190, 120), (120, 215, 255), (255, 90, 190), (200, 160, 255)]
for tallest, color, lit in ((230, (62, 30, 88), 0.16), (160, (36, 18, 60), 0.22), (95, (14, 8, 30), 0.26)):
    across = 0
    while across < width:
        wide = int(random.integers(34, 110))
        high = int(tallest * (0.3 + 0.7 * random.random() ** 2))
        top = height - high
        draw.rectangle((across, top, across + wide, height), fill=color)
        if random.random() < 0.25:  # a tiered roof, as on a pagoda
            for tier in range(3):
                z = top - tier * 14
                half = wide * (0.62 - 0.14 * tier)
                middle = across + wide / 2
                draw.polygon([(middle - half, z), (middle - half * 0.5, z - 12), (middle + half * 0.5, z - 12),
                              (middle + half, z)], fill=color)
        elif random.random() < 0.3:
            draw.line((across + wide // 2, top - 40, across + wide // 2, top), fill=color, width=3)
        tint = windows[random.integers(len(windows))]
        for row in range(top + 8, height - 6, 11):
            for column in range(across + 6, across + wide - 6, 10):
                if random.random() < lit:
                    draw.rectangle((column, row, column + 3, row + 4), fill=tint)
        across += wide + int(random.integers(-6, 14))

sky.save(FOLDER / "veil.png", optimize=True)
