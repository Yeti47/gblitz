#!/usr/bin/env python3
"""Computes the city around the tower of Lucrum Dynamics: lucrum_dynamics/skyline.glb.

Usage: ./skyline.py    (needs numpy and OpenCV)

Office towers with set-backs. Their windows are one image that repeats; every tower shows another part of it.
"""
from pathlib import Path
import cv2
import numpy as np
from glb import write

FOOT = -75.0  # hidden in the smog, which is at -42
VIEW = 1.85  # radians to both sides of -Z: the camera never looks elsewhere
NEAR, FAR = 95.0, 680.0
TOWERS = 420
FLOORS, COLUMNS = 64, 64  # windows in the image
FLOOR, COLUMN = 3.3, 1.7  # size of a window with its frame (m)
SIZE = 2048
RANDOM = np.random.default_rng(29)


def facade():
    """The windows: colour, normal, ORM, and glow."""
    cell = SIZE // FLOORS
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    u, v = (x % cell) / cell, (y % cell) / cell
    column, floor = x // cell, y // cell
    glass = ((u > 0.10) & (u < 0.90) & (v > 0.16) & (v < 0.90)).astype(np.float32)
    # people work late on some floors, and nobody on others
    busy = RANDOM.choice([0.06, 0.25, 0.75], FLOORS, p=[0.55, 0.33, 0.12])
    lit = (RANDOM.random((FLOORS, COLUMNS)) < busy[:, None]) * RANDOM.uniform(0.35, 1.0, (FLOORS, COLUMNS))
    warmth = RANDOM.random((FLOORS, COLUMNS))[floor, column][..., None]
    light = lit[floor, column] * glass * (0.55 + 0.45 * (1 - v))  # lamps are at the ceiling
    glow = light[..., None] * (np.array([1.0, 0.62, 0.26]) * warmth + np.array([0.80, 0.95, 0.80]) * (1 - warmth))
    tone = RANDOM.uniform(0.75, 1.25, (FLOORS, COLUMNS))[floor, column]
    frame = np.array([0.34, 0.36, 0.35])
    pane = np.array([0.09, 0.19, 0.20]) * tone[..., None]
    color = frame * (1 - glass[..., None]) + pane * glass[..., None]
    orm = np.dstack([np.ones_like(glass), 0.62 - 0.44 * glass, 0.15 + 0.75 * glass])
    height = cv2.GaussianBlur(-glass, (0, 0), 1.2)
    down, right = np.gradient(height)
    normal = np.dstack([-right * 1.6, down * 1.6, np.ones_like(height)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    return [color, normal * 0.5 + 0.5, orm, glow]


class City:
    def __init__(self):
        self.place, self.normal, self.tangent, self.uv, self.faces = [], [], [], [], []

    def quad(self, corners, normal, tangent, uv):
        first = len(self.place)
        self.place += corners
        self.normal += [normal] * 4
        self.tangent += [[*tangent, 1]] * 4
        self.uv += uv
        self.faces += [first, first + 1, first + 2, first, first + 2, first + 3]

    def block(self, x, z, turn, width, depth, low, high, shift):
        """A box without a floor. Its windows are never cut off at the sides."""
        width, depth = (max(2, round(size / COLUMN)) * COLUMN for size in (width, depth))
        ahead, right = np.array([np.sin(turn), 0, np.cos(turn)]), np.array([np.cos(turn), 0, -np.sin(turn)])
        middle = np.array([x, 0, z])
        up = np.array([0, 1, 0])
        for normal, side, reach, span in (
            (ahead, right, depth, width), (-ahead, -right, depth, width),
            (right, -ahead, width, depth), (-right, ahead, width, depth),
        ):
            base = middle + normal * reach / 2
            corners = [base + side * span / 2 * a + up * y for a, y in ((-1, low), (1, low), (1, high), (-1, high))]
            across = span / COLUMN / COLUMNS
            top, bottom = 0.0, (high - low) / FLOOR / FLOORS
            uv = [(0, bottom), (across, bottom), (across, top), (0, top)]
            self.quad(corners, normal, side, [(a + shift[0], b + shift[1]) for a, b in uv])
        corners = [middle + right * width / 2 * a + ahead * depth / 2 * b + up * high for a, b in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
        # a roof shows the frame of a single window
        self.quad(corners, up, right, [(0.001, 0.001)] * 4)


def main():
    city, taken = City(), []
    while len(taken) < TOWERS:
        angle = RANDOM.uniform(-VIEW, VIEW)
        distance = NEAR * (FAR / NEAR) ** RANDOM.random() ** 0.8
        x, z = np.sin(angle) * distance, -np.cos(angle) * distance
        size = RANDOM.uniform(11, 24) * (1 + distance / 700)
        if any(np.hypot(x - a, z - b) < (size + c) * 0.72 for a, b, c in taken):
            continue
        taken.append((x, z, size))
        # the farther away, the higher they may be without hiding the sky; higher at the sides, like a frame
        reach = distance * (0.030 + 0.050 * min(1, abs(angle) / 0.9))
        high = -22 + reach + RANDOM.gamma(1.6, 0.040) * distance * 0.8 + RANDOM.uniform(-8, 8)
        high = min(high, distance * 0.17)
        turn = RANDOM.choice([0.0, 0.0, 0.38]) + 0.12
        shift = RANDOM.integers(0, 64, 2) / 64
        width, depth = size * RANDOM.uniform(0.75, 1.0), size * RANDOM.uniform(0.75, 1.0)
        steps = RANDOM.integers(1, 5)
        low = FOOT
        for step in range(steps):
            top = high - (high - FOOT) * 0.16 * (steps - 1 - step) / max(1, steps - 1) if steps > 1 else high
            shrink = 1 - 0.20 * step
            city.block(x, z, turn, width * shrink, depth * shrink, low, top, shift)
            low = top
        if RANDOM.random() < 0.3:
            city.block(x, z, turn, 0.1, 0.1, high, high + RANDOM.uniform(4, 14), (0, 0))  # a mast
    target = Path(__file__).parent / "lucrum_dynamics" / "skyline.glb"
    arrays = [np.array(a, np.float32) for a in (city.place, city.normal, city.uv, city.tangent)]
    write(target, "Skyline", arrays[0], arrays[1], arrays[2], np.array(city.faces), facade(), arrays[3])


if __name__ == "__main__":
    main()
