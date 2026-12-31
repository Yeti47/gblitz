#!/usr/bin/env python3
"""Computes the peak that stands above the clouds of Glory's Ascent: peak.glb.

Usage: ./mountain.py [preview.png]    (needs numpy and OpenCV)

A horn with sharp ridges, which is then cut by the same simulated rain as the mountains around the Talon Federation's
platform. The result only has a shape, no colours: the game adds rock and snow. Metres. The peak is in the middle, and
heights are altitudes. The red channel of its ORM image says how open a place is to the sky, the green one where snow has
gathered, and the blue one how much of the sun other parts of the mountain keep away.
"""
import sys
from pathlib import Path
import cv2
import numpy as np

FOLDER = Path(__file__).parent
sys.path.insert(0, str(FOLDER.parent.parent / "factions"))
import mountains  # noqa: E402
from glb import write  # noqa: E402

SIZE = 1024
WIDTH = 1900.0
mountains.SIZE, mountains.WIDTH, mountains.CELL = SIZE, WIDTH, WIDTH / SIZE
mountains.RANDOM = np.random.default_rng(12)
CELL = WIDTH / SIZE

TOP = 1965.0  # the same as in LandField.cs
FOOT = 1205.0  # inside of the clouds, where nobody sees that the coarse land takes over
SUN = np.array([0.62, 0.30, 0.70])  # the same as in AscentWorld.cs

# Ridges run down from the top: direction (from +X to +Z), how far they reach, and a lower summit on the way
RIDGES = [(0.35, 1.25, None), (1.55, 1.05, (210, 0.70)), (2.75, 1.30, (265, 0.62)), (3.95, 1.0, None), (5.15, 1.2, (175, 0.76))]


def smooth(low, high, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def cone(distance):
    """Steep at the top, and flatter towards the foot."""
    return 860 * np.clip(1 - distance / 800, 0, 1) ** 1.45 + 45 * np.exp(-distance / 45)


def raw_heights(x, z):
    noise = mountains.noise
    x2, z2 = x + noise(x, z, 190) * 42 + noise(x, z, 70) * 13, z + noise(x, z, 190) * 42 + noise(x, z, 70) * 13
    free = smooth(0, 45, np.hypot(x, z))
    x2, z2 = x + (x2 - x) * free, z + (z2 - z) * free
    distance, angle = np.hypot(x2, z2), np.arctan2(z2, x2)
    # between two ridges, the wall lies further back
    nearest = np.full_like(x, 9.0)
    reach = np.zeros_like(x)
    weights = np.zeros_like(x)
    for way, far, _ in RIDGES:
        off = np.abs((angle - way + np.pi) % (2 * np.pi) - np.pi)
        nearest = np.minimum(nearest, off)
        weight = np.exp(-((off / 0.5) ** 2)) + 1e-4
        reach += far * weight
        weights += weight
    reach /= weights
    behind = np.clip(nearest / 0.62, 0, 1.2) ** 0.8
    height = cone(distance * (1 + 0.62 * behind * smooth(0, 160, distance)) / reach)
    for way, _, summit in RIDGES:
        if summit:
            far, share = summit
            place = np.cos(way) * far, np.sin(way) * far
            other = share * cone(np.hypot(x2 - place[0], (z2 - place[1])) * 1.15 + 18)
            blend = np.maximum(50 - np.abs(height - other), 0)
            height = np.maximum(height, other) + blend * blend / 200
    # crags: folded noise, whose small layers only grow on the large ones
    total, weight, size, carry = 0.0, 1.0, 230.0, 1.0
    for _ in range(7):
        ridge = (1 - np.abs(noise(x2, z2, size))) ** 2
        total = total + ridge * weight * carry
        carry = np.clip(ridge * 1.35, 0, 1)
        weight *= 0.52
        size *= 0.48
    height = height + (total - 0.9) * 150 * (0.25 + 0.75 * free)
    # the rock lies in tilted layers, which break off at their edges
    level = height + 0.22 * x + 0.12 * z + 14 * noise(x, z, 160)
    step = 23.0
    part = (level / step) % 1
    height = height + step * 0.55 * (smooth(0.25, 0.75, part) - part) * (0.5 + 0.5 * noise(x, z, 120))
    # no low outcrops far from it, which would look like islands in the clouds
    height -= 190 * smooth(430, 760, np.hypot(x, z))
    return np.maximum(1055 + height, FOOT - 85)


def shadows(height):
    """How much of the sun is blocked, from 0 to 1, with soft edges."""
    flat = SUN[[0, 2]] / np.hypot(*SUN[[0, 2]])
    climb = SUN[1] / np.hypot(*SUN[[0, 2]])
    columns, rows = np.meshgrid(np.arange(SIZE, dtype=np.float32), np.arange(SIZE, dtype=np.float32))
    blocked = np.zeros_like(height)
    way = 1.5
    while way * CELL * climb < TOP - FOOT:
        there = cv2.remap(height, columns + np.float32(flat[0] * way), rows + np.float32(flat[1] * way), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
        above = there - height - way * CELL * climb
        blocked = np.maximum(blocked, above / (2.0 + 0.03 * way * CELL))
        way += max(1.0, way * 0.02)
    return cv2.GaussianBlur(np.clip(blocked, 0, 1), (0, 0), 0.8)


def mesh(height):
    """Rings around the top, closer together where it is steep and high."""
    columns, rows = 560, 200
    angle = np.linspace(0, 2 * np.pi, columns + 1)
    distance = WIDTH * 0.495 * np.linspace(0, 1, rows) ** 1.25
    distance, angle = np.meshgrid(distance, angle, indexing="ij")
    x, z = np.cos(angle) * distance, np.sin(angle) * distance
    uv = np.stack([x, z], -1) / WIDTH + 0.5
    pixel = (uv * SIZE - 0.5).astype(np.float32)
    read = lambda image: cv2.remap(image, pixel[..., 0], pixel[..., 1], cv2.INTER_LINEAR)
    y = read(height)
    index = np.arange(x.size).reshape(x.shape)
    a, b, c, d = index[:-1, :-1], index[:-1, 1:], index[1:, 1:], index[1:, :-1]
    high = np.maximum.reduce([y[:-1, :-1], y[:-1, 1:], y[1:, 1:], y[1:, :-1]]) > FOOT
    faces = np.stack([k[high] for k in (a, b, c, a, c, d)], 1).reshape(-1, 3)
    place = np.stack([x, y, z], -1).reshape(-1, 3)
    # at the top, one side of each ring has no length
    sides = np.cross(place[faces[:, 1]] - place[faces[:, 0]], place[faces[:, 2]] - place[faces[:, 0]])
    faces = faces[np.linalg.norm(sides, axis=1) > 1e-3]
    if np.median(sides[:, 1]) < 0:
        faces = faces[:, ::-1]
    # rings are closed: their first and last places are the same. Narrow ridges are why the normals come from the faces.
    same = np.where(np.arange(len(place)) % (columns + 1) == columns, np.arange(len(place)) - columns, np.arange(len(place)))
    same[: columns + 1] = 0
    corners = place[faces]
    sides = np.cross(corners[:, 1] - corners[:, 0], corners[:, 2] - corners[:, 0])
    normal = np.zeros_like(place)
    for corner in range(3):
        np.add.at(normal, same[faces[:, corner]], sides)
    normal = normal[same]
    normal /= np.maximum(np.linalg.norm(normal, axis=1, keepdims=True), 1e-9)
    used, faces = np.unique(faces.ravel(), return_inverse=True)
    return place[used], normal[used], uv.reshape(-1, 2)[used], faces.ravel()


def preview(path, height, normal, orm):
    """What it looks like from the road, roughly: every column of pixels is filled from the front to the back."""
    wide, high = 1000, 560
    pictures = []
    fine = cv2.resize(height, (SIZE * 2, SIZE * 2), interpolation=cv2.INTER_CUBIC)
    orm = cv2.resize(orm.astype(np.float32), (SIZE * 2, SIZE * 2))
    n = np.dstack([normal[..., 0], normal[..., 2], -normal[..., 1]])
    light = np.clip(n @ (SUN / np.linalg.norm(SUN)), 0, 1) * (1 - orm[..., 2])
    snow = smooth(0.70, 0.80, n[..., 1] + orm[..., 1] * 0.16 + 0.13)[..., None]
    color = (np.array([0.20, 0.15, 0.12]) * (1 - snow) + 0.85 * snow) * (light[..., None] * [2.2, 1.5, 0.95] + orm[..., :1] * [0.35, 0.33, 0.45])
    for turn in (0.4, 2.0, 3.6, 5.2):
        eye = np.array([np.cos(turn), np.sin(turn)]) * 1500
        ahead = -eye / 1500
        side = np.array([-ahead[1], ahead[0]])
        picture = np.full((high, wide, 3), (0.75, 0.5, 0.42))
        low = np.full(wide, high)
        across = np.linspace(-0.55, 0.55, wide)
        for depth in np.arange(600, 2400, 1.6):
            place = eye + ahead * depth + side * (across * depth)[:, None]
            cell = ((place / WIDTH + 0.5) * SIZE * 2).astype(int)
            inside = ((cell >= 0) & (cell < SIZE * 2)).all(1)
            cell = np.clip(cell, 0, SIZE * 2 - 1)
            y = fine[cell[:, 1], cell[:, 0]]
            row = np.clip(high * 0.72 - (y - 1500) / depth * wide / 1.1, 0, high).astype(int)
            for k in np.nonzero(inside & (row < low) & (y > 1290))[0]:
                picture[row[k]:low[k], k] = color[cell[k, 1], cell[k, 0]]
                low[k] = row[k]
        pictures.append(picture)
    sheet = np.vstack([np.hstack(pictures[:2]), np.hstack(pictures[2:])])
    cv2.imwrite(path, (np.clip(sheet, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)[..., ::-1])


def main():
    axis = (np.arange(SIZE, dtype=np.float32) + 0.5) * CELL - WIDTH / 2
    x, z = np.meshgrid(axis, axis)
    middle = 1550  # the rain checks that heights stay within 500 m of 0
    height, gathered = mountains.rain(raw_heights(x, z).astype(np.float32) - middle, rounds=6)
    height = (height + middle).astype(np.float32)
    height += (TOP - height.max()) * np.exp(-((np.hypot(x, z) / 260) ** 2)).astype(np.float32)
    fine = cv2.resize(height, (SIZE * 2, SIZE * 2), interpolation=cv2.INTER_CUBIC)
    # cracks that are too small for the rain
    fine_x, fine_z = np.meshgrid(*[(np.arange(SIZE * 2, dtype=np.float32) + 0.5) * CELL / 2 - WIDTH / 2] * 2)
    fine += 1.6 * (1 - np.abs(mountains.noise(fine_x, fine_z, 9))) ** 2 + 0.8 * (1 - np.abs(mountains.noise(fine_x, fine_z, 4))) ** 2
    down, right = np.gradient(fine, CELL / 2)
    normal = np.dstack([-right, down, np.ones_like(fine)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    gathered = cv2.GaussianBlur(gathered, (0, 0), 1)
    gathered = np.clip(gathered / np.percentile(gathered, 97), 0, 1)
    orm = np.dstack([mountains.openness(height), gathered, shadows(height)])
    write(FOLDER / "peak.glb", "Peak", *mesh(height), [None, normal * 0.5 + 0.5, orm, None])
    if len(sys.argv) > 1:
        preview(sys.argv[1], height, normal, orm)


if __name__ == "__main__":
    main()
