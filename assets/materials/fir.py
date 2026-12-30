#!/usr/bin/env python3
"""Draws the boughs of a fir into fir/, without a source image: every needle, and where snow would lie on them.

Usage: ./fir.py (needs numpy, OpenCV, and Pillow)

There are two boughs side by side, seen from above. They start at the trunk, at the top of the image, and end at the bottom.
"""

from pathlib import Path

import cv2
import numpy as np
from PIL import Image

SIZE = 1024  # of the colours; the rest has half of that
FINE = 2  # everything is drawn larger first, to smooth it
MARGIN = 26  # pixels that stay empty around a bough, so that the two don't touch in small versions of the image
NEEDLE = 23  # length in pixels

random = np.random.default_rng(3)
WIDTH, HEIGHT = SIZE // 2 * FINE, SIZE * FINE


def twig(start, angle, length, bend):
    """Points along a twig. Angles are measured from straight down, and it slowly turns by the bend."""
    steps = max(int(length / 4), 2)
    angles = angle + bend * np.linspace(0, 1, steps)
    way = np.stack([np.sin(angles), np.cos(angles)], 1) * (length / steps)
    return start + np.cumsum(way, 0), angles


def twigs():
    """The stem, the twigs at its sides, and the small ones at theirs, from the lowest to the topmost."""
    length = SIZE - 2 * MARGIN - NEEDLE
    stem, angles = twig(np.array([SIZE / 4, MARGIN]), random.uniform(-0.04, 0.04), length, random.uniform(-0.05, 0.05))
    side, small = [], []
    for sign in (-1, 1):
        place = 0.03 + 0.02 * random.uniform()
        while place < 0.97:
            # longest at a third of the way, and shorter towards the tip
            reach = (SIZE / 4 - MARGIN - NEEDLE * 0.6) * min(1, 0.55 + 1.6 * place) * min(1, 1.45 * (1 - place) ** 0.75)
            reach = reach * random.uniform(0.66, 1.0) / np.sin(0.95) + 8
            index = int(place * (len(stem) - 1))
            angle = sign * random.uniform(0.82, 1.02)
            points, turns = twig(stem[index], angles[index] + angle, reach, -sign * 0.28)
            side.append((points, turns, 0.55))
            for step in range(7, len(points) - 5, 9):
                for turn in (-1, 1):
                    rest = 4 * (len(points) - step)
                    offshoot, bends = twig(points[step], turns[step] + turn * 0.75, min(rest * 0.5, 46) * random.uniform(0.7, 1), 0)
                    small.append((offshoot, bends, 0.2))
            place += random.uniform(0.056, 0.084)
    random.shuffle(small)
    return small + side + [(stem, angles, 1.0)]


def bough():
    """Colours with their opacity, and how likely snow lies there."""
    image = np.zeros((HEIGHT, WIDTH, 4), np.float32)
    bed = np.zeros((HEIGHT, WIDTH), np.float32)
    dark, bright = np.array([0.115, 0.215, 0.165]), np.array([0.33, 0.47, 0.33])
    for points, angles, height in twigs():
        scaled = (points * FINE * 16).astype(np.int32)
        for step in range(len(points)):
            for sign in (-1, 1):
                for _ in range(2):
                    turn = angles[step] + sign * random.uniform(0.45, 0.95)
                    reach = NEEDLE * random.uniform(0.7, 1.05) * (1 - 0.35 * step / len(points))
                    start = points[step] + random.uniform(-1.5, 1.5, 2)
                    end = start + reach * np.array([np.sin(turn), np.cos(turn)])
                    light = np.clip(0.15 + 0.5 * height + random.uniform(-0.25, 0.35), 0, 1)
                    color = dark + (bright - dark) * light
                    ends = [tuple(int(v) for v in p * FINE * 16) for p in (start, end)]
                    cv2.line(image, *ends, (*color, 1), 3, cv2.LINE_AA, 4)
        bark = np.array([0.24, 0.18, 0.14]) * random.uniform(0.8, 1.1)
        cv2.polylines(image, [scaled], False, (*bark, 1), int(2 + 6 * height**2), cv2.LINE_AA, 4)
        if height > 0.5:  # the small twigs bend under it
            cv2.polylines(bed, [scaled], False, 1, int((22 + 20 * height) * FINE), cv2.LINE_AA, 4)
    return image, bed


def lumps(low, high):
    """Random hills that are between low and high pixels wide, from -1 to 1 for the most part."""
    noise = random.standard_normal((HEIGHT, WIDTH * 2)).astype(np.float32)
    hills = cv2.GaussianBlur(noise, (0, 0), low * FINE) - cv2.GaussianBlur(noise, (0, 0), high * FINE)
    return hills / hills.std() / 2


def shrink(image, size):
    return cv2.resize(image, (size, size), interpolation=cv2.INTER_AREA)


def save(name, image):
    pixels = (np.clip(image, 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(pixels).save(Path(__file__).parent / "fir" / name, optimize=True)


boughs = [bough() for _ in range(2)]
image = np.concatenate([image for image, _ in boughs], 1)
bed = cv2.GaussianBlur(np.concatenate([bed for _, bed in boughs], 1), (0, 0), 7 * FINE)

# The gaps get the colour of the needles around them, or they would leave a dark outline.
color, opacity = image[..., :3], np.clip(image[..., 3:], 0, 1)
spread = cv2.GaussianBlur(color * opacity, (0, 0), 12 * FINE) + 1e-4 * color[opacity[..., 0] > 0.5].mean(0)
spread /= cv2.GaussianBlur(opacity, (0, 0), 12 * FINE)[..., None] + 1e-4
color = np.where(opacity > 0.02, color / np.maximum(opacity, 0.02), spread)
save("color.png", np.dstack([shrink(color, SIZE), shrink(opacity, SIZE)]))

# Snow lies on the twigs in lumps, which often reach across from one to the next.
snow = np.clip(bed * (0.56 + 0.20 * lumps(11, 50) + 0.05 * lumps(3, 9)), 0, 1)
height = shrink(cv2.GaussianBlur(snow, (0, 0), 3 * FINE), SIZE // 2)
dx, dy = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * 7, (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * 7
normal = np.stack([-dx, dy, np.ones_like(dx)], -1)  # green points up, and rows go down
normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
save("normal.png", normal * 0.5 + 0.5)

openness = 0.55 + 0.45 * np.clip(shrink(color, SIZE // 2).mean(-1) / 0.36, 0, 1)
save("orm.png", np.stack([openness, shrink(snow, SIZE // 2), np.zeros_like(openness)], -1))
