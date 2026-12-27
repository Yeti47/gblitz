#!/usr/bin/env python3
"""Computes the mountains around the Talon Federation's platform: talon_federation/mountains.glb.

Usage: ./mountains.py    (needs numpy and OpenCV)

Ridges are cut by simulated rain. The result only has a shape, no colours: the game adds rock and snow. The red channel
of its ORM image says how open a place is to the sky, and the green one where rubble and snow have gathered.
"""
from pathlib import Path
import cv2
import numpy as np
from glb import write

SIZE = 1024  # cells along one side
WIDTH = 1500.0  # metres; the platform is in the middle
CELL = WIDTH / SIZE
FOOT = -34.0  # hidden in the clouds, which are at -16
VIEW = 1.85  # radians to both sides of -Z: the camera never looks elsewhere
NEAR, FAR = 135.0, 730.0
RANDOM = np.random.default_rng(23)


def noise(x, z, size):
    """Smooth noise from -1 to 1 with bumps of about this size (m)."""
    count = int(WIDTH * 1.5 / size) + 4
    grid = RANDOM.uniform(-1, 1, (count, count)).astype(np.float32)
    u, v = ((axis / size + count / 2).astype(np.float32) for axis in (x, z))
    return cv2.remap(grid, u, v, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REFLECT)


def smooth(low, high, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def raw_heights(x, z):
    warp_x, warp_z = noise(x, z, 130) * 32, noise(x, z, 130) * 32
    x2, z2 = x + warp_x, z + warp_z
    total, weight, size, carry = 0.0, 1.0, 150.0, 1.0
    for _ in range(7):
        ridge = (1 - np.abs(noise(x2, z2, size))) ** 2
        total = total + ridge * weight * carry
        carry = np.clip(ridge * 1.3, 0, 1)  # details only on the ridges
        weight *= 0.48
        size *= 0.49
    total = (total - 0.55) / 1.15
    distance = np.hypot(x, z)
    angle = np.arctan2(x, -z)
    # the farther away, the higher they may be without hiding the sky; higher at the sides, like a frame
    reach = 16 + distance * (0.082 + 0.035 * smooth(0.25, 0.8, np.abs(angle)))
    reach *= smooth(NEAR - 10, NEAR + 110, distance) * (0.75 + 0.35 * noise(x, z, 210))
    return FOOT + np.clip(total, -0.1, None) * reach * 1.62


def rain(height, drops=40_000, rounds=16, steps=48):
    """Lets drops run downhill. They take rubble along where they are fast, and leave it where they are slow."""
    height = height.astype(np.float64) / CELL
    gathered = np.zeros_like(height)
    limit = SIZE - 2.001
    for _ in range(rounds):
        place = RANDOM.uniform(1, SIZE - 3, (2, drops))
        way = np.zeros((2, drops))
        speed, water, load = np.ones(drops), np.ones(drops), np.zeros(drops)
        for _ in range(steps):
            cell = place.astype(int)
            part = place - cell
            index = cell[0] * SIZE + cell[1]
            corners = [index, index + 1, index + SIZE, index + SIZE + 1]
            weights = [
                (1 - part[0]) * (1 - part[1]),
                (1 - part[0]) * part[1],
                part[0] * (1 - part[1]),
                part[0] * part[1],
            ]
            a, b, c, d = (height.ravel()[i] for i in corners)
            slope = np.stack([(c - a) * (1 - part[1]) + (d - b) * part[1], (b - a) * (1 - part[0]) + (d - c) * part[0]])
            here = a * weights[0] + b * weights[1] + c * weights[2] + d * weights[3]
            way = way * 0.08 - slope * 0.92
            way /= np.hypot(*way) + 1e-9
            place = np.clip(place + way, 1, limit)
            cell2 = place.astype(int)
            part2 = place - cell2
            index2 = cell2[0] * SIZE + cell2[1]
            flat = height.ravel()
            there = (flat[index2] * (1 - part2[1]) + flat[index2 + 1] * part2[1]) * (1 - part2[0]) + (
                flat[index2 + SIZE] * (1 - part2[1]) + flat[index2 + SIZE + 1] * part2[1]
            ) * part2[0]
            drop = there - here
            room = np.maximum(-drop, 0.01) * speed * water * 5
            leave = np.where(drop > 0, np.minimum(drop, load), np.maximum(load - room, 0) * 0.25)
            take = np.where(drop > 0, 0, np.minimum(np.maximum(room - load, 0) * 0.22, -drop))
            change = leave - take
            total = np.zeros(SIZE * SIZE)
            for corner, weight in zip(corners, weights):
                total += np.bincount(corner, change * weight, SIZE * SIZE)
                gathered += np.bincount(corner, leave * weight, SIZE * SIZE).reshape(SIZE, SIZE)
            # many drops at the same place would dig a bottomless hole
            height += np.clip(total, -0.06, 0.06).reshape(SIZE, SIZE)
            load += take - leave
            speed = np.sqrt(np.clip(speed * speed - drop * 2, 0, 16))
            water *= 0.975
        height = cv2.GaussianBlur(height, (0, 0), 0.45)  # rock crumbles
    if not np.abs(height * CELL).max() < 500:
        raise ValueError("The rain got out of control. Lower the limit of the change per step.")
    return (height * CELL).astype(np.float32), gathered.astype(np.float32)


def openness(height):
    """How much of the sky a place sees, from the surroundings at several scales."""
    total = np.zeros_like(height)
    for sigma, weight in ((2, 0.30), (6, 0.35), (18, 0.35)):
        total += weight * (cv2.GaussianBlur(height, (0, 0), sigma) - height) / (sigma * CELL)
    return np.clip(1 - total * 1.9, 0.25, 1)


def mesh(height):
    """A fan around the platform: finer where it is closer."""
    columns, rows = 640, 210
    angle = np.linspace(-VIEW, VIEW, columns)
    distance = NEAR * (FAR / NEAR) ** np.linspace(0, 1, rows)
    distance, angle = np.meshgrid(distance, angle, indexing="ij")
    x, z = np.sin(angle) * distance, -np.cos(angle) * distance
    uv = np.stack([x, z], -1) / WIDTH + 0.5
    pixel = (uv * SIZE - 0.5).astype(np.float32)
    read = lambda image: cv2.remap(image, pixel[..., 0], pixel[..., 1], cv2.INTER_LINEAR)
    y = read(height)
    down, right = np.gradient(cv2.GaussianBlur(height, (0, 0), 1), CELL)
    normal = np.stack([-read(right), np.ones_like(y), -read(down)], -1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    index = np.arange(x.size).reshape(x.shape)
    a, b, c, d = index[:-1, :-1], index[:-1, 1:], index[1:, 1:], index[1:, :-1]
    high = np.maximum.reduce([y[:-1, :-1], y[:-1, 1:], y[1:, 1:], y[1:, :-1]]) > -18  # the rest is below the clouds
    faces = np.stack([x[high] for x in (a, b, c, a, c, d)], 1).ravel()
    used, faces = np.unique(faces, return_inverse=True)
    place = np.stack([x, y, z], -1).reshape(-1, 3)[used]
    first = place[faces[:3]]
    if np.cross(first[1] - first[0], first[2] - first[0])[1] < 0:
        faces = faces.reshape(-1, 3)[:, ::-1].ravel()
    return place, normal.reshape(-1, 3)[used], uv.reshape(-1, 2)[used], faces


def main():
    axis = (np.arange(SIZE, dtype=np.float32) + 0.5) * CELL - WIDTH / 2
    x, z = np.meshgrid(axis, axis)
    height, gathered = rain(raw_heights(x, z))
    fine = cv2.resize(height, (SIZE * 2, SIZE * 2), interpolation=cv2.INTER_CUBIC)
    down, right = np.gradient(fine, CELL / 2)
    # seen from above: the image's right is +X, and its top -Z
    normal = np.dstack([-right, down, np.ones_like(fine)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    gathered = cv2.GaussianBlur(gathered, (0, 0), 1)
    gathered = np.clip(gathered / np.percentile(gathered, 97), 0, 1)
    orm = np.dstack([openness(height), gathered, np.zeros_like(height)])
    target = Path(__file__).parent / "talon_federation" / "mountains.glb"
    write(target, "Mountains", *mesh(height), [None, normal * 0.5 + 0.5, orm, None])


if __name__ == "__main__":
    main()
