#!/usr/bin/env python3
"""Shapes the giant talons that hold the Talon Federation's platform: talon_federation/talon.glb.

Usage: ./talons.py    (needs numpy and OpenCV)

One talon, for all of them: it bends in the direction of -Z, and the middle of the platform's floor is at the origin.
The glow is white, so that the game can give each talon the colour of its element.
"""
from pathlib import Path
import cv2
import numpy as np
from glb import write

WIDTH, LENGTH = 1024, 2048  # pixels, around and along; the tip is at the top
AROUND, ALONG = 56, 170  # faces
BANDS = [(0.115, 0.15), (0.262, 0.335), (0.505, 0.527)]  # bronze, as a share of the length
RANDOM = np.random.default_rng(5)


def smooth(low, high, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def noise(around, along):
    """Smooth noise from -1 to 1 with this many bumps in each direction. It continues around the talon."""
    grid = RANDOM.uniform(-1, 1, (along + 6, around)).astype(np.float32)
    grid = np.concatenate([grid[:, -3:], grid, grid[:, :3]], 1)
    u = np.arange(WIDTH, dtype=np.float32) / WIDTH * around + 3
    v = np.arange(LENGTH, dtype=np.float32) / LENGTH * along + 2.5
    return cv2.remap(grid, *np.meshgrid(u, v), cv2.INTER_CUBIC)


def spine(t):
    """The middle line: how far out, and how high (m)."""
    out = 15.1 + 4.5 * np.sin(np.pi * t * 0.78) - 7.4 * t**3
    return np.stack([out, -5 + 15 * np.maximum(t, 0) ** 0.92 - 3.2 * t**4], -1)


def thickness(t):
    return 1.12 * np.clip(1 - t, 0, 1) ** 0.8 * (1 + 0.30 * np.exp(-60 * (t - 0.18) ** 2))


def surface(t, angle, height):
    """Places on the talon. At an angle of 0 it is the inside of the bend, which is hollow like a real claw."""
    step = 0.004
    along = spine(t + step) - spine(t - step)
    along /= np.linalg.norm(along, axis=-1, keepdims=True)
    turn = (angle + np.pi) % (2 * np.pi) - np.pi
    shape = 1 - 0.20 * np.exp(-((turn / 0.55) ** 2)) + 0.10 * np.exp(-(((np.abs(turn) - np.pi) / 0.35) ** 2))
    reach = thickness(t) * shape
    inward, aside = np.cos(angle) * (reach * 1.25 + height), np.sin(angle) * (reach * 0.8 + height)
    middle = spine(t)
    # "inward" is at a right angle to the middle line
    return np.stack([aside, middle[..., 1] + inward * along[..., 0], middle[..., 0] - inward * along[..., 1]], -1)


def main():
    t = (1 - (np.arange(LENGTH, dtype=np.float32) + 0.5) / LENGTH)[:, None]
    angle = ((np.arange(WIDTH, dtype=np.float32) + 0.5) / WIDTH * 2 * np.pi)[None]
    thin = np.clip(thickness(t), 0.05, None)

    # horn grows in layers, and splits lengthwise
    fibres = 0.55 * noise(90, 14) + 0.30 * noise(200, 26) + 0.15 * noise(420, 60)
    waves = noise(7, 60) * 0.35
    layers = np.sin(2 * np.pi * (t * 46 + waves + noise(5, 9) * 0.5))
    cracks = np.clip(1 - np.abs(noise(26, 20) + 0.35 * noise(80, 60)) * 7, 0, 1) ** 1.5
    cracks *= smooth(-0.1, 0.5, noise(9, 16))
    height = 0.006 * fibres + 0.012 * np.clip(layers, -0.4, 1) * smooth(0.75, 0.2, t) - 0.035 * cracks
    height = height * np.clip(thin * 1.4, 0, 1)

    band = np.zeros_like(height)
    for low, high in BANDS:
        edge = 0.0022
        band = np.maximum(band, smooth(low - edge, low, t) * (1 - smooth(high, high + edge, t)) * np.ones_like(angle))
    metal = 0.075 + 0.004 * noise(60, 200)
    for low, high in BANDS:
        size = high - low
        groove = np.exp(-(((t - low - size * 0.16) / 0.0014) ** 2)) + np.exp(-(((t - high + size * 0.16) / 0.0014) ** 2))
        metal = metal - 0.030 * groove
        if size > 0.06:
            # feathers, like on the floor
            u = (angle / (2 * np.pi) * 14) % 1 * 2 - 1
            v = (t - low - size * 0.24) / (size * 0.52)
            inside = 1 - np.clip(np.abs(u) / np.clip(0.88 * np.sqrt(np.clip(v * 1.9, 0, 1)) * (1.02 - v**3), 0.02, 1), 0, 1)
            inside *= (v > 0) & (v < 1)
            metal = metal + 0.035 * smooth(0, 0.35, inside) - 0.022 * np.exp(-((u / 0.05) ** 2)) * (inside > 0)
    height = height * (1 - band) + metal * band

    # light rises in the veins of the horn, and fills the tip
    rise = smooth(0.44, 0.98, t)
    veins = np.clip(1 - np.abs(noise(11, 9) + 0.30 * noise(34, 30)) * 5.5, 0, 1) ** 2
    fine = np.clip(1 - np.abs(noise(30, 22) + 0.25 * noise(90, 60)) * 5.0, 0, 1) ** 2
    cloudy = 0.55 + 0.45 * noise(9, 26) + 0.25 * fibres
    glow = veins * smooth(0.40, 0.62, t) * (0.35 + 0.65 * rise) + 0.6 * fine * smooth(0.55, 0.85, t)
    glow = glow * 0.85 + np.clip(cloudy, 0.12, 1.2) * smooth(0.66, 0.97, t) ** 1.6 * 0.55
    glow = np.clip(glow + cracks * smooth(0.5, 0.8, t) * 0.5, 0, 1) * (1 - band)
    halo = cv2.GaussianBlur(glow.astype(np.float32), (0, 0), 9)  # horn lets some light through
    glow = np.clip(glow * 0.8 + halo * 0.30, 0, 1) * (1 - band)

    root, middle, tip = np.array([0.022, 0.020, 0.028]), np.array([0.060, 0.050, 0.058]), np.array([0.20, 0.165, 0.14])
    blend = lambda a, b, x: a + (b - a) * x[..., None]
    horn = blend(blend(root, middle, smooth(0.15, 0.6, t)), tip, smooth(0.6, 1.0, t))
    horn = horn * (1 + 0.20 * fibres + 0.22 * layers + 0.35 * noise(6, 12))[..., None] * (1 - 0.75 * cracks)[..., None]
    worn = smooth(-0.6, 0.9, noise(20, 60) + 0.5 * noise(90, 200))
    bronze = np.array([0.62, 0.36, 0.13]) * (0.62 + 0.38 * worn)[..., None]
    color = blend(np.clip(horn, 0.01, 1), bronze, band)

    around = 2 * np.pi * thin * 1.03 / WIDTH  # size of a pixel (m)
    distance = np.linalg.norm(np.diff(spine(np.linspace(0, 1, 500)), axis=0), axis=1).sum() / LENGTH
    right = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) / (2 * around)
    down = np.gradient(height, distance, axis=0)
    normal = np.dstack([-right, down, np.ones_like(height)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    low = cv2.GaussianBlur(height.astype(np.float32), (0, 0), 7)
    openness = np.clip(1 + (height - low) * 22, 0.35, 1)
    rough = (0.36 - 0.08 * smooth(0.3, 0.9, t) + 0.12 * fibres + 0.25 * cracks) * (1 - band) + (0.46 - 0.16 * worn) * band
    orm = np.dstack([openness, np.clip(rough, 0.1, 1), band])

    # the shape, with the large bumps as geometry
    rows, columns = 0.015 + 0.985 * np.linspace(0, 1, ALONG + 1) ** 0.9, np.linspace(0, 2 * np.pi, AROUND + 1)
    rows = np.sort(np.concatenate([rows] + [[low - 0.002, low + 0.001, high - 0.001, high + 0.002] for low, high in BANDS]))
    v, u = np.meshgrid(rows, columns, indexing="ij")
    wide = np.concatenate([height[:, -8:], height, height[:, :8]], 1).astype(np.float32)
    x, y = (u / (2 * np.pi) * WIDTH + 7.5).astype(np.float32), ((1 - v) * LENGTH - 0.5).astype(np.float32)
    bumps = cv2.remap(cv2.GaussianBlur(wide, (0, 0), 1.5), x, y, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    place = surface(v, u, bumps * smooth(1, 0.96, v))  # no bumps where it ends in a point
    bare = lambda dv, du: surface(np.clip(v + dv, 0, 0.999), u + du, 0)
    aside, up = bare(0, 0.01) - bare(0, -0.01), bare(0.002, 0) - bare(-0.002, 0)
    out = np.cross(aside, up)
    middle_line = spine(v)
    center = np.stack([np.zeros_like(v), middle_line[..., 1], middle_line[..., 0]], -1)
    sign = np.sign((out * (place - center)).sum(-1, keepdims=True).mean())
    unit = lambda x: x / np.maximum(np.linalg.norm(x, axis=-1, keepdims=True), 1e-9)
    out, aside = unit(out * sign), unit(aside)
    # the image's up is the way to the tip
    handed = np.sign((np.cross(out, aside) * up).sum(-1).mean())
    tangent = np.concatenate([aside, np.full((*v.shape, 1), handed)], -1)
    index = np.arange(v.size).reshape(v.shape)
    a, b, c, d = index[:-1, :-1], index[:-1, 1:], index[1:, 1:], index[1:, :-1]
    corners = (a, b, c, a, c, d) if sign > 0 else (a, c, b, a, d, c)
    faces = np.stack(corners, -1).reshape(-1)
    uv = np.stack([u / (2 * np.pi), 1 - v], -1)
    target = Path(__file__).parent / "talon_federation" / "talon.glb"
    flat = lambda x: x.reshape(-1, x.shape[-1])
    srgb = lambda x: np.where(x <= 0.0031308, 12.92 * x, 1.055 * np.clip(x, 1e-9, None) ** (1 / 2.4) - 0.055)
    images = [srgb(color), normal * 0.5 + 0.5, orm, srgb(np.dstack([glow] * 3))]
    write(target, "Talon", flat(place), flat(out), flat(uv), faces, images, flat(tangent))


if __name__ == "__main__":
    main()
