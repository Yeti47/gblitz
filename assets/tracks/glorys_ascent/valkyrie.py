"""The Valkyries that guard the palace of Glory's Ascent: sculpted in fine detail, and baked onto a light model.

Usage: blender --background --python valkyrie.py [-- [--quick] [preview.png]]

Writes valkyrie.glb, and for each of its sculpted parts an image of its bumps (valkyrie_<part>_normal.png), one of its
hollows (valkyrie_<part>_orm.png), and one of a soft light from the front (valkyrie_<part>_light.png). --quick skips the baking and the files, to look at the sculpture alone.

She is made of three kinds of shapes: solids that melt into each other (body, face, and armour), cloth that hangs around a
vertical line, and feathers. The game gives each object its surface by name. Metres. She is 40 m high, stands on 0, and
faces -Y here, which is +Z in glTF. Her right is -X. Measures of her body count from her feet, which are BASE above the ground.
"""
import json
import math
import struct
import sys
from pathlib import Path

import bmesh
import bpy
import numpy as np
import openvdb
from mathutils import Vector

FOLDER = Path(__file__).parent
BASE = 5.6
IMAGE = 2048
TAU = math.tau
RANDOM = np.random.default_rng(7)


# --- solids: functions of a block of places that say how far outside of a shape each one is

class Block:
    """A block of places, and the solid in it so far."""

    def __init__(self, low, high, cell):
        self.low, self.cell = np.array(low, float), cell
        axes = [np.arange(a, b, cell, dtype=np.float32) for a, b in zip(low, high)]
        self.x, self.y, self.z = np.meshgrid(*axes, indexing="ij", sparse=True)
        self.far = np.full([len(a) for a in axes], 9.0, np.float32)

    def ball(self, center, radii):
        """An ellipsoid."""
        radii = (radii,) * 3 if np.isscalar(radii) else radii
        px, py, pz = ((p - c) / r for p, c, r in zip((self.x, self.y, self.z), center, radii))
        size = np.sqrt(px * px + py * py + pz * pz)
        return (size - 1) * min(radii) * (0.5 + 0.5 * sum(radii) / 3 / min(radii))

    def limb(self, a, b, ra, rb):
        """A capsule that gets thicker or thinner."""
        a, b = np.array(a, float), np.array(b, float)
        way = b - a
        t = ((self.x - a[0]) * way[0] + (self.y - a[1]) * way[1] + (self.z - a[2]) * way[2]) / way.dot(way)
        t = np.clip(t, 0, 1)
        d = np.sqrt((self.x - a[0] - t * way[0]) ** 2 + (self.y - a[1] - t * way[1]) ** 2 + (self.z - a[2] - t * way[2]) ** 2)
        return d - (ra + (rb - ra) * t)

    def rope(self, points, radii):
        """Capsules along a line."""
        radii = [radii] * len(points) if np.isscalar(radii) else radii
        far = self.limb(points[0], points[1], radii[0], radii[1])
        for i in range(1, len(points) - 1):
            far = np.minimum(far, self.limb(points[i], points[i + 1], radii[i], radii[i + 1]))
        return far

    def slab(self, center, half, turn=None, round_by=0.1):
        """A box with round edges."""
        p = [q - c for q, c in zip((self.x, self.y, self.z), center)]
        if turn is not None:
            p = [sum(turn[i][j] * p[j] for j in range(3)) for i in range(3)]
        q = [np.abs(a) - h + round_by for a, h in zip(p, half)]
        outside = np.sqrt(sum(np.maximum(a, 0) ** 2 for a in q))
        return outside + np.minimum(np.maximum(np.maximum(q[0], q[1]), q[2]), 0) - round_by

    def add(self, shape, soft=0.0):
        self.far = melt(self.far, shape, soft)

    def cut(self, shape, soft=0.0):
        self.far = -melt(-self.far, shape, soft)

    def mesh(self):
        """Its surface: places and triangles or quads."""
        limit = 4 * self.cell
        grid = openvdb.FloatGrid(limit)
        grid.copyFromArray(np.clip(self.far, -limit, limit))
        places, triangles, quads = grid.convertToPolygons(isovalue=0.0, adaptivity=0.0)
        return places * self.cell + self.low, [*triangles.tolist(), *quads.tolist()]


def melt(a, b, soft):
    """Both shapes together. The transition between them is as wide as it is soft."""
    if soft <= 0:
        return np.minimum(a, b)
    h = np.maximum(soft - np.abs(a - b), 0) / soft
    return np.minimum(a, b) - h * h * soft * 0.25


def curve(points, steps):
    """A Catmull-Rom curve through points."""
    points = [np.array(p, float) for p in points]
    padded = [points[0] * 2 - points[1], *points, points[-1] * 2 - points[-2]]
    result = []
    for i in range(1, len(padded) - 2):
        a, b, c, d = padded[i - 1:i + 3]
        for k in range(steps):
            t = k / steps
            result.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return result + [points[-1]]


# --- her body

SPEAR = (-5.5, -3.2)  # where its shaft stands
SHIELD = np.array([4.7, -4.3, 7.5])
SHIELD_RADIUS = 5.0


def skin():
    """Neck, arms, and hands."""
    block = Block((-7.2, -5.6, 10.5), (7.2, 2.2, 25.2), 0.065)
    block.add(block.limb((0, 0.25, 21.8), (0, 0.05, 24.6), 0.90, 0.70))
    block.add(block.limb((-2.4, 0.2, 22.5), (2.4, 0.2, 22.5), 0.75, 0.75), 0.9)
    block.add(block.ball((0, -0.35, 21.6), (2.2, 1.15, 1.6)), 0.6)
    for side in (-1, 1):
        # collar bones, and the muscles from behind the ears down to them
        block.add(block.limb((side * 0.3, -1.05, 22.55), (side * 2.3, -0.55, 22.95), 0.13, 0.16), 0.25)
        block.add(block.limb((side * 0.20, -0.82, 22.6), (side * 0.64, 0.2, 24.7), 0.13, 0.19), 0.35)
    for side, elbow, wrist in ((-1, (-4.75, 0.55, 17.7), (-5.35, -2.35, 20.0)), (1, (5.1, 0.35, 18.0), (4.9, -2.75, 15.1))):
        shoulder = (side * 3.05, 0.1, 22.2)
        block.add(block.limb(shoulder, elbow, 0.98, 0.66), 0.5)
        middle = (np.array(shoulder) * 0.6 + np.array(elbow) * 0.4)
        block.add(block.ball(middle + (0, -0.22, 0), (0.80, 0.80, 1.5)), 0.5)
        block.add(block.limb(elbow, wrist, 0.68, 0.42), 0.35)
        block.add(block.ball(np.array(elbow) * 0.7 + np.array(wrist) * 0.3, (0.76, 0.80, 0.82)), 0.5)
    # the right hand closes around the spear
    x, y = SPEAR
    block.add(block.limb((-5.35, -2.35, 20.0), (x + 0.1, y + 0.62, 20.6), 0.42, 0.5), 0.3)
    block.add(block.ball((x + 0.12, y + 0.58, 20.75), (0.62, 0.42, 0.75)), 0.3)
    for finger in range(4):
        height = 20.2 + 0.36 * finger
        arc = [(x + 0.47 * math.cos(a), y + 0.47 * math.sin(a), height + 0.05 * math.sin(3 * a))
               for a in np.linspace(math.radians(150), math.radians(385), 9)]
        block.add(block.rope(arc, [0.21, 0.21, 0.215, 0.20, 0.20, 0.21, 0.19, 0.18, 0.15]), 0.05)
    block.add(block.rope([(x + 0.45, y + 0.5, 21.2), (x + 0.42, y - 0.05, 21.75), (x + 0.2, y - 0.42, 21.95)], [0.27, 0.22, 0.17]), 0.12)
    # the left one rests on the rim of the shield
    top = SHIELD + (0, 0, SHIELD_RADIUS)
    block.add(block.limb((4.9, -2.75, 15.1), (top[0] + 0.1, top[1] + 0.75, top[2] + 0.95), 0.42, 0.42), 0.3)
    block.add(block.ball((top[0] + 0.05, top[1] + 0.45, top[2] + 0.62), (0.78, 0.75, 0.36)), 0.3)
    for finger in range(4):
        across = top[0] - 0.62 + 0.41 * finger
        long = (0.88, 1.0, 1.0, 0.85)[finger]
        block.add(block.rope([(across, top[1] + 0.1, top[2] + 0.62), (across, top[1] - 0.55 * long, top[2] + 0.42),
                              (across + 0.02, top[1] - 0.86 * long, top[2] - 0.1), (across + 0.02, top[1] - 0.82 * long, top[2] - 0.6 * long)],
                             [0.23, 0.215, 0.20, 0.16]), 0.05)
    block.add(block.rope([(top[0] - 0.6, top[1] + 0.6, top[2] + 0.6), (top[0] - 1.2, top[1] + 0.1, top[2] + 0.35),
                          (top[0] - 1.35, top[1] - 0.35, top[2] - 0.05)], [0.27, 0.23, 0.17]), 0.12)
    return block.mesh()


def face():
    """Calm, and looking ahead. As with all statues of old, there are no pupils."""
    block = Block((-1.7, -2.3, 23.1), (1.7, 1.9, 27.7), 0.034)
    block.add(block.ball((0, 0.15, 25.95), (1.10, 1.34, 1.22)))
    block.add(block.ball((0, -0.32, 25.12), (0.90, 1.02, 1.08)), 0.45)
    block.add(block.ball((0, -0.98, 24.30), (0.27, 0.27, 0.25)), 0.50)
    block.add(block.limb((0, 0.15, 23.0), (0, 0.05, 24.6), 0.74, 0.68), 0.25)
    for side in (-1, 1):
        block.add(block.limb((side * 0.70, -0.1, 24.85), (side * 0.18, -0.88, 24.30), 0.20, 0.18), 0.5)  # jaw
        block.add(block.ball((side * 0.50, -0.90, 25.12), (0.36, 0.34, 0.34)), 0.45)  # cheek
        block.add(block.rope([(side * 0.12, -1.27, 25.90), (side * 0.42, -1.29, 26.02), (side * 0.78, -1.00, 25.92)], [0.08, 0.09, 0.07]), 0.22)
    block.add(block.ball((0, -0.92, 26.15), (0.70, 0.40, 0.42)), 0.4)  # forehead
    for side in (-1, 1):
        block.cut(block.ball((side * 0.45, -1.50, 25.62), (0.33, 0.30, 0.18)), 0.18)
        block.add(block.ball((side * 0.44, -1.04, 25.60), (0.30, 0.27, 0.215)), 0.03)
        # lids, the upper one heavier
        lid = [(side * (0.45 + 0.31 * math.cos(a)), -1.27 + 0.12 * abs(math.cos(a)) ** 1.5, 25.61 + 0.15 * math.sin(a)) for a in np.linspace(0.0, math.pi, 10)]
        block.add(block.rope(lid, [0.02, 0.04, 0.05, 0.055, 0.058, 0.058, 0.055, 0.05, 0.04, 0.02]), 0.03)
        lid = [(side * (0.45 + 0.29 * math.cos(a)), -1.25 + 0.12 * abs(math.cos(a)) ** 1.5, 25.59 - 0.12 * math.sin(a)) for a in np.linspace(0.0, math.pi, 10)]
        block.add(block.rope(lid, 0.028), 0.05)
    # nose and mouth
    block.add(block.rope([(0, -1.26, 25.86), (0, -1.38, 25.50), (0, -1.55, 25.16)], [0.075, 0.08, 0.105]), 0.16)
    for side in (-1, 1):
        block.add(block.ball((side * 0.115, -1.42, 25.12), (0.085, 0.13, 0.08)), 0.08)
    block.add(block.ball((0, -1.10, 24.72), (0.40, 0.22, 0.28)), 0.28)
    block.add(block.rope([(-0.33, -1.18, 24.745), (-0.20, -1.29, 24.795), (-0.07, -1.36, 24.83), (0, -1.355, 24.80), (0.07, -1.36, 24.83), (0.20, -1.29, 24.795), (0.33, -1.18, 24.745)],
                         [0.025, 0.065, 0.085, 0.08, 0.085, 0.065, 0.025]), 0.04)
    block.add(block.rope([(-0.28, -1.18, 24.70), (-0.12, -1.30, 24.64), (0, -1.32, 24.62), (0.12, -1.30, 24.64), (0.28, -1.18, 24.70)], [0.03, 0.095, 0.115, 0.095, 0.03]), 0.04)
    block.cut(block.rope([(-0.33, -1.26, 24.74), (-0.1, -1.43, 24.725), (0, -1.44, 24.715), (0.1, -1.43, 24.725), (0.33, -1.26, 24.74)], 0.022), 0.03)
    return block.mesh()


def armour():
    """A breastplate with trim, shoulder plates, belt, strips over the hips, bracers, and a helmet that leaves the face free."""
    block = Block((-6.4, -3.6, 12.3), (6.4, 2.6, 24.0), 0.06)
    chest = block.ball((0, 0.1, 20.2), (2.22, 1.62, 2.9))
    chest = melt(chest, block.ball((0, 0.1, 17.4), (1.80, 1.42, 1.9)), 0.8)
    chest = melt(chest, block.limb((-2.0, 0.15, 22.0), (2.0, 0.15, 22.0), 1.0, 1.0), 0.8)
    for side in (-1, 1):
        chest = melt(chest, block.ball((side * 0.98, -1.12, 20.55), (1.02, 0.98, 0.98)), 0.35)
        # ribs and waist, as lines in the metal
        chest = melt(chest, block.rope([(side * 0.12, -1.55, 19.2), (side * 0.9, -1.45, 18.55), (side * 1.75, -0.7, 18.2)], 0.10), 0.22)
    chest = melt(chest, block.limb((0, -1.58, 19.1), (0, -1.42, 17.0), 0.09, 0.09), 0.2)
    neckline = block.ball((0, -1.3, 23.35), (1.75, 2.0, 1.75))
    sleeves = np.minimum(block.ball((-3.75, 0.1, 21.7), (1.35, 1.6, 1.9)), block.ball((3.75, 0.1, 21.7), (1.35, 1.6, 1.9)))
    opening = np.minimum(neckline, sleeves)
    trim = np.maximum(chest - 0.10, opening - 0.24)
    solid = np.maximum(np.minimum(chest, trim), -opening)
    block.add(np.maximum(solid, 16.7 - block.z))
    # a pair of wings on the chest, around a jewel
    for side in (-1, 1):
        for k in range(5):
            a = math.radians(12 + 19 * k)
            root = np.array([side * 0.18, -2.0, 19.75])
            tip = root + np.array([side * math.cos(a) * (1.75 - 0.12 * k), 0.55 * math.cos(a) ** 2, math.sin(a) * 1.35])
            block.add(np.maximum(block.limb(root, tip, 0.17, 0.10), chest - 0.17), 0.03)
    block.add(block.ball((0, -1.62, 19.75), (0.32, 0.32, 0.40)), 0.03)
    # belt
    around = np.sqrt((block.x / 2.02) ** 2 + ((block.y - 0.1) / 1.62) ** 2)
    for height, thick, wide in ((16.75, 0.20, 0.34), (17.12, 0.29, 0.10), (16.38, 0.29, 0.10)):
        block.add(np.maximum(np.abs(around - 1) * 1.7 - thick, np.abs(block.z - height) - wide), 0.04)
    block.add(block.ball((0, -1.62, 16.75), (0.72, 0.30, 0.72)), 0.03)
    block.add(block.ball((0, -1.86, 16.75), (0.36, 0.22, 0.36)), 0.03)
    # two layers of strips with studs
    for layer, (count, long, out) in enumerate(((16, 3.5, 0.0), (16, 2.3, 0.22))):
        for k in range(count):
            a = (k + 0.5 * layer) / count * TAU
            way = np.array([math.sin(a), -math.cos(a), 0])
            wide = np.array([math.cos(a), math.sin(a), 0])
            down = np.array([way[0] * 0.40, way[1] * 0.36, -1.0])
            down /= np.linalg.norm(down)
            front = np.cross(wide, down)
            root = np.array([way[0] * (2.20 + out), 0.1 + way[1] * (1.82 + out), 16.5])
            middle = root + down * long / 2
            block.add(block.slab(middle, (0.36, long / 2, 0.10), (wide, down, front), 0.09))
            block.add(block.slab(middle, (0.24, long / 2 - 0.14, 0.15), (wide, down, front), 0.05), 0.03)
            block.add(block.ball(root + down * (long - 0.42) + way * 0.12, 0.17), 0.03)
    # shoulder plates, one below the other
    for side in (-1, 1):
        for k in range(4):
            center = np.array([side * (2.75 + 0.22 * k), 0.1, 22.15 - 0.62 * k])
            radii = np.array([1.55 - 0.13 * k, 1.60 - 0.12 * k, 1.35])
            outer, inner = block.ball(center, radii), block.ball(center - (0, 0, 0.16), radii - 0.13)
            edge = center[2] + 0.12
            shell = np.maximum(np.maximum(outer, -inner), edge - block.z)
            shell = np.maximum(shell, (2.05 if k == 0 else 2.6) - side * block.x)
            rim = np.maximum(np.maximum(outer - 0.07, -inner), np.abs(block.z - edge - 0.10) - 0.10)
            rim = np.maximum(rim, 2.3 - side * block.x)
            block.add(np.minimum(shell, rim), 0.02)
        block.add(block.ball((side * 2.95, -1.25, 22.75), (0.34, 0.26, 0.34)), 0.04)
    # bracers
    for elbow, wrist in (((-4.75, 0.55, 17.7), (-5.35, -2.35, 20.0)), ((5.1, 0.35, 18.0), (4.9, -2.75, 15.1))):
        elbow, wrist = np.array(elbow), np.array(wrist)
        a, b = elbow * 0.72 + wrist * 0.28, elbow * 0.06 + wrist * 0.94
        for start, end, ra, rb in ((a, b, 0.86, 0.60), (a, a * 0.93 + b * 0.07, 0.96, 0.95), (b * 0.93 + a * 0.07, b, 0.70, 0.70)):
            way = (end - start) / np.linalg.norm(end - start)
            along = (block.x - start[0]) * way[0] + (block.y - start[1]) * way[1] + (block.z - start[2]) * way[2]
            piece = np.maximum(block.limb(start - way, end + way, ra, rb), np.maximum(-along, along - np.linalg.norm(end - start)))
            block.add(piece, 0.03)
    return block.mesh()


def helmet():
    block = Block((-1.9, -2.2, 23.6), (1.9, 2.3, 28.9), 0.04)
    skull = melt(block.ball((0, 0.15, 26.05), (1.36, 1.62, 1.52)), block.ball((0, 0.1, 25.0), (1.20, 1.30, 1.3)), 0.4)
    inside = melt(block.ball((0, 0.15, 26.0), (1.20, 1.46, 1.36)), block.ball((0, 0.1, 25.0), (1.06, 1.16, 1.4)), 0.4)
    # open from the brow down to the chin, with a guard on either cheek that comes forward in a point
    x = np.abs(block.x)
    guard = 0.84 - 0.20 * np.clip(1 - np.abs(block.z - 25.05) / 0.5, 0, 1)
    opening = np.maximum(np.maximum(x - guard, block.y + 0.35), block.z - 26.02 - 0.16 * x)
    below = 24.45 + 0.35 * np.clip(-block.y - 0.35, 0, 2) + 0.25 * np.clip(block.y, 0, 2) - block.z
    shell = np.maximum(np.maximum(skull, -inside), np.maximum(-opening, below))
    trim = np.maximum(np.maximum(skull - 0.07, -inside), np.maximum(np.maximum(-opening, opening - 0.15), below))
    block.add(np.minimum(shell, trim))
    band = np.maximum(np.maximum(skull - 0.09, -inside), np.abs(block.z - 26.28 - 0.10 * x) - 0.14)
    block.add(np.maximum(band, -opening), 0.02)
    # a ridge over the top that ends in a point above the brow, and a jewel
    ridge = np.maximum(skull - 0.34, x - 0.11)
    block.add(np.maximum(ridge, 26.2 - block.z), 0.10)
    block.add(block.rope([(0, -1.60, 26.0), (0, -1.66, 26.5), (0, -1.52, 27.1)], [0.05, 0.19, 0.08]), 0.05)
    block.add(block.ball((0, -1.74, 26.52), (0.13, 0.13, 0.2)), 0.02)
    for side in (-1, 1):
        for size, lift in ((0.46, 0.0), (0.30, 0.12), (0.14, 0.22)):
            block.add(np.maximum(block.ball((side * 1.28, -0.02, 26.0), (0.18 + lift, size, size)), 0.0 - side * block.x), 0.02)
    return block.mesh()


def braids():
    """Two over her chest, and loose hair behind her shoulders."""
    block = Block((-3.0, -3.4, 14.4), (3.0, 2.4, 25.8), 0.055)
    for side in (-1, 1):
        middle = curve([(side * 1.12, 0.15, 24.7), (side * 1.45, -0.45, 23.6), (side * 1.80, -1.42, 22.1), (side * 1.92, -1.95, 20.6),
                        (side * 1.86, -1.78, 19.0), (side * 1.80, -1.62, 17.7)], 12)
        count = len(middle)
        for strand in range(3):
            path, radii = [], []
            for i, place in enumerate(middle):
                a = i / count * TAU * 4.2 + strand * TAU / 3
                thin = 1 - 0.35 * i / count
                path.append(place + np.array([math.sin(a) * 0.27, math.sin(2 * a) * 0.13, 0]) * thin)
                radii.append(0.235 * thin)
            block.add(block.rope(path[::1], radii), 0.02)
        block.add(block.limb(middle[-1], middle[-1] - (0, 0, 0.35), 0.30, 0.30), 0.03)
        for k in range(5):
            a = k / 5 * TAU
            block.add(block.limb(middle[-1] - (0, 0, 0.3), middle[-1] + np.array([math.sin(a) * 0.16, math.cos(a) * 0.12, -0.95]), 0.14, 0.03), 0.03)
        for k in range(6):
            out = 0.55 + 0.30 * k
            lock = curve([(side * 0.9 * min(1, out), 0.7, 25.2), (side * (out + 0.55), 1.0, 23.8), (side * (out + 0.75 + 0.1 * math.sin(k * 2.1)), 1.35, 22.0),
                          (side * (out + 0.55), 1.62, 20.2), (side * (out + 0.35), 1.5, 18.6 + 0.3 * k)], 5)
            block.add(block.rope(lock, np.linspace(0.36, 0.05, len(lock)).tolist()), 0.06)
    return block.mesh()


# --- cloth

def drape(top, bottom, size, folds, depth, lift, seed, steps=(640, 300), hem=None, knee=0.0, thickness=0.22):
    """Cloth that hangs from a belt, as a grid around a vertical line. Its folds are round outside, and narrow inside."""
    around, down = steps
    a = np.linspace(0, TAU, around, endpoint=False)[None, :]
    share = np.linspace(0, 1, down)[:, None]
    end = bottom + (hem(a) if hem else 0)
    z = top + (end - top) * share
    fall = np.clip((top - z) / top, 0, 1)
    wide = np.interp(z, [p[0] for p in size], [p[1] for p in size]) + lift
    deep = np.interp(z, [p[0] for p in size], [p[2] for p in size]) + lift
    # none of them hangs quite like its neighbours
    warp = 0.17 * np.sin(2 * a + 0.23 * z + seed) + 0.09 * np.sin(5 * a - 0.37 * z + 2 * seed) + 0.03 * np.sin(11 * a + 0.8 * z)
    fold = np.abs(np.cos((a + warp) * folds / 2)) ** 0.75
    small = np.abs(np.cos((a + 1.4 * warp) * (folds + 9) / 2 + seed)) ** 0.8
    strength = depth * (0.10 + 0.90 * fall ** 0.8) * (0.72 + 0.28 * np.sin(3 * a + seed) * np.sin(7 * a + 0.2 * z))
    radius = strength * (fold - 0.62) + 0.30 * strength * (small - 0.6)
    radius += 0.42 * depth * fall ** 1.6 * np.sin(7 * a + 0.5 * np.sin(2 * a + seed))
    if knee > 0:
        # her right leg is a step ahead, and the cloth lies on it
        middle = np.interp(z, [0, 7.6, 14.5], [-0.42, -0.38, -0.30])
        near = np.exp(-(((a + math.pi) % TAU - math.pi - middle) / 0.36) ** 2)
        out = np.interp(z, [0, 3, 7.6, 11, 15], [0.35, 0.65, 1.0, 0.62, 0.0]) * knee
        radius = radius * (1 - 0.72 * near * np.clip(out / knee * 1.3, 0, 1)) + near * out
        # and swings from the knee to the other side
        swing = np.exp(-(((a + math.pi) % TAU - math.pi - 0.25) / 0.45) ** 2) * np.interp(z, [0, 5, 9, 13], [0.2, 1, 0.8, 0])
        radius += 0.20 * swing * np.sin(3.1 * z + 5.0 * a)
    x, y = np.sin(a) * (wide + radius), 0.1 - np.cos(a) * (deep + radius)
    z = np.broadcast_to(z, x.shape)
    places = np.stack([x, y, z], 2)
    # turned in at the hem, or it would look like paper
    inner = places[-1] * (1 - thickness / 4, 1 - thickness / 4, 1) + (0, 0, 0.12)
    places = np.concatenate([places, places[-1:] + (0, 0, -0.03), inner[None], (places[-1] * (0.8, 0.8, 1) + (0, 0, 1.0))[None]])
    rows = len(places)
    index = np.arange(rows * around).reshape(rows, around)
    right = np.roll(index, -1, 1)
    faces = np.stack([index[:-1], index[1:], right[1:], right[:-1]], 2).reshape(-1, 4)
    return places.reshape(-1, 3), faces.tolist()


GOWN = [(0, 4.3, 3.9), (1.2, 3.75, 3.35), (4, 3.35, 2.9), (7.4, 3.0, 2.45), (11, 2.75, 2.1), (14.4, 2.45, 1.85), (16.2, 1.95, 1.5), (17.2, 1.75, 1.35)]


# --- feathers

def feather(root, along, out, long, wide, bend, rows, columns, detail):
    """One feather: a vane that is arched across and bent along, with a quill. In detail, it has barbs, and a few splits."""
    along = np.array(along, float) / np.linalg.norm(along)
    side = np.cross(along, out)
    side /= np.linalg.norm(side)
    out = np.cross(side, along)
    s = np.linspace(0, 1, rows)[:, None]
    if not detail:
        s = 1 - (1 - s) ** 1.9  # most rows where the tip is round
    a = np.linspace(-1, 1, columns)[None, :]
    # narrow at the root, and rounded at the tip
    half = wide / 2 * np.clip(0.45 + 2.2 * s, 0, 1) * np.sqrt(np.clip(1 - np.clip((s - 0.68) / 0.32, 0, 1) ** 2.4, 0.0, 1))
    half = np.maximum(half, 0.02 * wide)
    lift = 0.16 * wide * (1 - a * a) - bend * long * s ** 2
    if detail:
        lift = lift + 0.055 * wide * np.exp(-(a / 0.085) ** 2) * (1 - 0.7 * s)
        slant = (s * long - np.abs(a) * wide * 0.55) / 0.17
        lift = lift + 0.020 * np.abs(np.sin(slant * math.pi)) ** 0.6 * np.clip(np.abs(a) * 8, 0, 1)
        for _ in range(2):
            where, which = RANDOM.uniform(0.35, 0.85), RANDOM.choice([-1, 1])
            line = s * long - np.abs(a) * wide * 0.55 - where * long
            lift = lift - 0.10 * np.exp(-(line / 0.07) ** 2) * (np.sign(a) == which) * np.clip(np.abs(a) * 1.6 - 0.4, 0, 1)
    front = np.array(root) + along * (s * long)[..., None] + side * (a * half)[..., None] + out * lift[..., None]
    back = front - out * (0.05 * wide)
    count = rows * columns
    index = np.arange(count).reshape(rows, columns)
    faces = [np.stack([index[:-1, :-1], index[:-1, 1:], index[1:, 1:], index[1:, :-1]], 2).reshape(-1, 4)]
    faces.append(faces[0][:, ::-1] + count)
    edge = np.concatenate([index[0], index[1:, -1], index[-1, -2::-1], index[-2:0:-1, 0]])
    follow = np.roll(edge, -1)
    faces.append(np.stack([edge, edge + count, follow + count, follow], 1))
    return np.concatenate([front.reshape(-1, 3), back.reshape(-1, 3)]), np.concatenate(faces).tolist()


def gather(meshes):
    places, faces, start = [], [], 0
    for some, corners in meshes:
        places.append(np.asarray(some, float))
        faces += [[i + start for i in face] for face in corners]
        start += len(some)
    return np.concatenate(places), faces


def wings(detail):
    """Raised high. Five rows of feathers lie on each other like tiles, and get longer from the arm to the edge."""
    global RANDOM
    RANDOM = np.random.default_rng(7)
    parts = []
    for side in (-1, 1):
        def bow(u, w):
            """From the wing's own plane into space: it is hollow in front, and leads backwards."""
            return np.array([side * (1.35 + u), 1.5 + 0.10 * u + 0.022 * u * u + 0.05 * w, 20.6 + w])

        arm = curve([(0, 0), (2.3, 1.7), (4.6, 4.4), (5.9, 7.6), (6.3, 10.2)], 12)
        # from the lowest layer, at the back, to the highest: count, length at the shoulder and at the tip, width, start
        layers = [(21, 5.2, 11.6, 1.45, 0.02), (20, 3.9, 7.6, 1.35, 0.02), (21, 2.7, 4.7, 1.15, 0.0), (23, 1.75, 2.8, 0.95, 0.0), (25, 1.0, 1.5, 0.75, 0.0)]
        for depth, (count, short, long, wide, first) in enumerate(layers):
            for k in range(count):
                t = first + (1 - first) * (k + (0.5 if depth % 2 else 0.15)) / count
                u, w = arm[min(int(t * (len(arm) - 1)), len(arm) - 1)]
                angle = math.radians(-66 + 148 * t ** 0.85)
                flat = np.array([math.cos(angle), math.sin(angle)])
                size = short + (long - short) * t ** 1.15
                if depth == 0 and t > 0.9:
                    size *= 1 - 1.3 * (t - 0.9)  # the first one is shorter, as with birds
                start = np.array([u, w]) - flat * 0.25
                root, tip = bow(*start), bow(*(start + flat * size))
                forward = np.array([-side * 0.22, -1, 0.0])
                # every feather lies on the one below it
                place = root + forward * (0.17 * depth + 0.10) + forward * 0.012 * (count - k)
                rows, columns = ((44, 25) if depth < 3 else (26, 17)) if detail else ((9, 5) if depth < 2 else (6, 5) if depth < 4 else (5, 4))
                parts.append(feather(place, tip - root, forward + np.array([0, 0, 0.12]), size, wide * (0.8 + 0.3 * t), 0.05, rows, columns, detail))
        # small ones on the helmet
        for k in range(6):
            root = np.array([side * (1.42 + 0.03 * k), -0.10 + 0.13 * k, 26.0 + 0.05 * k])
            way = np.array([side * (0.42 - 0.03 * k), 0.75 + 0.06 * k, 1.35 - 0.16 * k])
            parts.append(feather(root, way, (side, -0.5, 0), 2.7 - 0.27 * k, 0.55, 0.06, 26 if detail else 6, 15 if detail else 4, detail))
    return gather(parts)


def wing_arms():
    """What the feathers grow from: a strong leading edge with a scroll at the wrist."""
    block = Block((-9.5, -0.4, 19.0), (9.5, 4.4, 32.6), 0.085)
    for side in (-1, 1):
        def bow(u, w):
            return (side * (1.35 + u), 1.5 + 0.10 * u + 0.022 * u * u + 0.05 * w - 0.62, 20.6 + w)

        arm = curve([(-0.6, -0.8), (2.3, 1.7), (4.6, 4.4), (5.9, 7.6), (6.3, 10.6)], 7)
        block.add(block.rope([bow(u, w) for u, w in arm], np.interp(np.linspace(0, 1, len(arm)), [0, 0.3, 0.75, 1], [0.85, 0.62, 0.50, 0.12]).tolist()))
        scroll = [(5.0 + (0.95 - 0.075 * i) * math.cos(0.62 * i + 0.4), 8.2 + (0.95 - 0.075 * i) * math.sin(0.62 * i + 0.4)) for i in range(12)]
        block.add(block.rope([np.array(bow(u, w)) - (0, 0.18, 0) for u, w in scroll], np.linspace(0.30, 0.13, 12).tolist()), 0.05)
    return block.mesh()


# --- what she stands on, and holds

def ring(center, axis_y, profile, sides):
    """Turns a profile of (radius, depth) around a line: along Y for a shield, or upright."""
    places, faces = [], []
    for radius, depth in profile:
        for k in range(sides):
            a = k / sides * TAU
            flat = (math.sin(a) * radius, math.cos(a) * radius)
            places.append((flat[0], depth, flat[1]) if axis_y else (flat[0], -flat[1], depth))
    for i in range(len(profile) - 1):
        for k in range(sides):
            a, b = i * sides + k, i * sides + (k + 1) % sides
            faces.append([a, b, b + sides, a + sides])
    return np.array(places, float) + np.array(center, float), faces


def octagon(profile):
    """A pedestal with eight sides, which has sharp edges."""
    turned = [(r / math.cos(math.pi / 8), h) for r, h in profile]
    places, faces = ring((0, 0, 0), False, turned, 8)
    a = math.pi / 8
    turn = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    return places @ turn.T, faces


def spear():
    x, y = SPEAR
    shaft = ring((x, y, 0), False, [(0.05, 0), (0.24, 0.05), (0.24, 19.4), (0.24, 28.2), (0.40, 28.3), (0.40, 28.7), (0.26, 28.85), (0.26, 29.3), (0.42, 29.5), (0.2, 29.8)], 14)
    # a leaf with a ridge on both sides
    outline = [(0.16, 29.5), (0.30, 29.9), (0.98, 30.7), (0.86, 31.6), (0.45, 33.0), (0.0, 34.4)]
    places, faces = [], []
    for half, height in outline:
        thick = 0.05 + 0.26 * half ** 0.6
        places += [(x - half, y, height), (x, y - thick, height), (x + half, y, height), (x, y + thick, height)]
    for i in range(len(outline) - 1):
        for k in range(4):
            a, b = i * 4 + k, i * 4 + (k + 1) % 4
            faces.append([a, b, b + 4, a + 4])
    return shaft, (np.array(places, float), faces)


# --- Blender

def make(name, mesh, smooth=True, base=BASE):
    places, faces = mesh
    data = bpy.data.meshes.new(name)
    data.from_pydata((np.asarray(places) + (0, 0, base)).tolist(), [], faces)
    data.validate()
    work = bmesh.new()
    work.from_mesh(data)
    bmesh.ops.remove_doubles(work, verts=work.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(work, faces=work.faces)
    work.to_mesh(data)
    work.free()
    data.shade_smooth() if smooth else data.shade_flat()
    item = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(item)
    return item


def join(items, name):
    bpy.ops.object.select_all(action="DESELECT")
    for item in items:
        item.select_set(True)
    bpy.context.view_layer.objects.active = items[0]
    if len(items) > 1:
        bpy.ops.object.join()
    items[0].name = name
    return items[0]


def sharpen(data):
    """Gives both sides of sharp folds their own normals, or some faces would be lit from behind."""
    work = bmesh.new()  # triangles only: both halves of a bent quad face differently
    work.from_mesh(data)
    bmesh.ops.triangulate(work, faces=work.faces)
    work.to_mesh(data)
    work.free()
    data.set_sharp_from_angle(angle=math.radians(70))
    for _ in range(8):  # a new edge changes the normals next to it
        folded = [face for face in data.polygons if any(face.normal.dot(data.corner_normals[i].vector) < 0.02 for i in face.loop_indices)]
        if not folded:
            break
        edges = {key for face in folded for key in face.edge_keys}
        for edge in data.edges:
            if edge.key in edges:
                edge.use_edge_sharp = True
        data.update()


def lighter(item, name, triangles):
    """A copy with fewer triangles."""
    copy = item.copy()
    copy.data = item.data.copy()
    copy.name = name
    bpy.context.collection.objects.link(copy)
    count = sum(len(face.vertices) - 2 for face in copy.data.polygons)
    modifier = copy.modifiers.new("lighter", "DECIMATE")
    modifier.ratio = min(1, triangles / count)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = copy
    copy.select_set(True)
    bpy.ops.object.modifier_apply(modifier="lighter")
    sharpen(copy.data)
    return copy


def unwrap(item):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = item
    item.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0015, area_weight=0.3)
    bpy.ops.object.mode_set(mode="OBJECT")


def box_uv(item, tile):
    layer = item.data.uv_layers.new(name="UVMap")
    for face in item.data.polygons:
        axis = max(range(3), key=lambda i: abs(face.normal[i]))
        for loop in face.loop_indices:
            c = item.data.vertices[item.data.loops[loop].vertex_index].co
            u, v = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[axis]
            layer.data[loop].uv = (u / tile, v / tile)


def use_gpu(samples):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    settings = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA", "HIP", "METAL", "ONEAPI"):
        try:
            settings.compute_device_type = kind
        except TypeError:
            continue
        settings.get_devices()
        found = [device for device in settings.devices if device.type == kind]
        if found:
            for device in settings.devices:
                device.use = device.type == kind
            scene.cycles.device = "GPU"
            break
    scene.cycles.samples = samples


def shine(item, is_lit):
    """
    Lets a sculpture shine as brightly as its surface is open: that is what gets baked as its hollows. If lit, only where a
    light from the front would reach it.
    """
    material = bpy.data.materials.new("open")
    material.use_nodes = True
    nodes, links = material.node_tree.nodes, material.node_tree.links
    nodes.clear()
    hollow = nodes.new("ShaderNodeAmbientOcclusion")
    hollow.inputs["Distance"].default_value = 3.5
    hollow.samples = 16
    light, output = nodes.new("ShaderNodeEmission"), nodes.new("ShaderNodeOutputMaterial")
    links.new(hollow.outputs["Color"], light.inputs["Color"])
    if is_lit:
        place, facing = nodes.new("ShaderNodeNewGeometry"), nodes.new("ShaderNodeVectorMath")
        facing.operation = "DOT_PRODUCT"
        facing.inputs[1].default_value = Vector((0.55, -0.75, 0.50)).normalized()
        links.new(place.outputs["Normal"], facing.inputs[0])
        links.new(facing.outputs["Value"], light.inputs["Strength"])
    links.new(light.outputs[0], output.inputs["Surface"])
    item.data.materials.clear()
    item.data.materials.append(material)


def bake(fine, light, name):
    """Bakes the bumps and hollows of a sculpture onto its light copy, and saves them."""
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    light.data.materials.clear()
    light.data.materials.append(material)
    results = {}
    reach = 0.05 if name == "wings" else 0.12  # farther, and rays would hit the next feather
    for kind, what in (("normal", "NORMAL"), ("open", "EMIT"), ("lit", "EMIT")):
        if what == "EMIT":
            shine(fine, is_lit=kind == "lit")
        image = bpy.data.images.new(f"{name}_{kind}", IMAGE, IMAGE, alpha=False, float_buffer=False, is_data=True)
        node = material.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        material.node_tree.nodes.active = node
        bpy.ops.object.select_all(action="DESELECT")
        fine.select_set(True)
        light.select_set(True)
        bpy.context.view_layer.objects.active = light
        bpy.context.scene.cycles.samples = 4 if kind == "normal" else 24
        bpy.ops.object.bake(type=what, use_selected_to_active=True, margin=6,
                            cage_extrusion=reach, max_ray_distance=3 * reach)
        pixels = np.empty(IMAGE * IMAGE * 4, np.float32)
        image.pixels.foreach_get(pixels)
        results[kind] = pixels.reshape(IMAGE, IMAGE, 4)
    # rays that hit nothing leave black behind: no bumps there
    results["normal"][results["normal"][..., 2] < 0.05] = (0.5, 0.5, 1, 1)
    save(FOLDER / f"valkyrie_{name}_normal.png", results["normal"])
    # roughness and metal come from the game; wear shows where it is open
    half, lit = (results[kind][..., :1].reshape(IMAGE // 2, 2, IMAGE // 2, 2).mean((1, 3))[..., None] for kind in ("open", "lit"))
    save(FOLDER / f"valkyrie_{name}_light.png", np.concatenate([lit, lit, lit, np.ones_like(lit)], 2))
    rough = 1.12 - 0.28 * half
    save(FOLDER / f"valkyrie_{name}_orm.png", np.concatenate([half, np.clip(rough, 0, 1), np.ones_like(half), np.ones_like(half)], 2))
    return results


def save(path, pixels):
    height, width = pixels.shape[:2]
    image = bpy.data.images.new(path.stem, width, height, alpha=False, is_data=True)
    image.pixels.foreach_set(np.ascontiguousarray(pixels, np.float32).ravel())
    image.filepath_raw, image.file_format = str(path), "PNG"
    image.save()


def repair_tangents(path):
    """Where a triangle has no area in its picture, Blender writes tangents without a length, which glTF forbids."""
    data = bytearray(path.read_bytes())
    size = struct.unpack_from("<I", data, 12)[0]
    head, start = json.loads(data[20:20 + size]), 28 + size
    for mesh in head["meshes"]:
        for part in mesh["primitives"]:
            views = []
            for name, width in (("NORMAL", 3), ("TANGENT", 4)):
                accessor = head["accessors"][part["attributes"][name]]
                offset = start + head["bufferViews"][accessor["bufferView"]].get("byteOffset", 0) + accessor.get("byteOffset", 0)
                views.append(np.frombuffer(data, "<f4", accessor["count"] * width, offset).reshape(-1, width))
            normal, tangent = views
            bad = ~(np.abs(np.linalg.norm(tangent[:, :3], axis=1) - 1) < 0.01)
            across = np.where(np.abs(normal[bad, 1:2]) < 0.9, (0.0, 1.0, 0.0), (1.0, 0.0, 0.0))
            right = np.cross(across, normal[bad])
            tangent[bad, :3] = right / np.linalg.norm(right, axis=1, keepdims=True)
            tangent[:, 3] = np.where(tangent[:, 3] < 0, -1, 1)
    path.write_bytes(data)


def sculpt():
    """Everything in full detail, by name, and the light model that goes with it."""
    gown = drape(17.0, 0.0, GOWN, 19, 1.55, 0.0, 1.3, knee=1.35)
    over = drape(16.9, 9.2, GOWN, 16, 1.35, 0.42, 4.1, steps=(560, 170), knee=0.95,
                 hem=lambda a: 1.7 * np.sin(a - 0.5) + 0.55 * np.sin(3 * a + 0.8) + 0.25 * np.sin(19 * a))
    foot = Block((-2.9, -5.6, -0.1), (0.2, -2.0, 1.6), 0.05)
    foot.add(foot.limb((-1.35, -2.6, 0.75), (-1.62, -4.55, 0.32), 0.62, 0.42))
    for k in range(5):
        root = np.array([-2.02 + 0.22 * k, -4.6 - 0.10 * (k > 1), 0.30])
        foot.add(foot.limb(root, root + (0, -0.42 - 0.07 * k, -0.08), 0.15 + 0.012 * k, 0.13 + 0.015 * k), 0.06)
    fine = {
        "ivory": [skin(), face(), gown, over, foot.mesh()],
        "gold": [armour(), helmet(), braids(), wing_arms()],
        "wings": [wings(detail=True)],
    }
    budget = {"ivory": (2600, 3400, 7200, 4800, 500), "gold": (13500, 3600, 4200, 1800)}
    pairs = {}
    for name, meshes in fine.items():
        items = [make(f"fine {name}", mesh) for mesh in meshes]
        if name == "wings":
            light = [make(name, wings(detail=False))]
            sharpen(light[0].data)
        else:
            light = [lighter(item, name, count) for item, count in zip(items, budget[name])]
        pairs[name] = (join(items, f"fine {name}"), join(light, name))
    return pairs


def extras():
    """What needs no sculpting: the pedestal, the shield, the spear, and lines of light."""
    shaft, leaf = spear()
    x, y, z = SHIELD
    lit = [octagon([(6.62, 2.02), (6.62, 2.32), (6.3, 2.34)]), octagon([(6.75, 5.0), (6.75, 5.16), (6.4, 5.18)])]
    items = {
        "stone": make("stone", gather([
            octagon([(7.6, 0), (7.6, 1.5), (7.35, 1.75), (6.6, 1.9), (6.4, 2.3), (6.4, 4.5), (6.7, 4.75), (7.0, 5.0), (7.0, 5.4), (6.8, 5.6), (0.01, 5.6)]),
        ]), smooth=False, base=0),
        "carved": make("carved", gather([
            octagon([(6.45, 2.55), (6.58, 2.6), (6.58, 4.3), (6.45, 4.35)]),
            (np.array([(x + a * 2.1, y + b * 0.75 + 0.1, c * 2.55) for c in (0, 1) for b in (-1, 1) for a in (-1, 1)], float) + (0, 0, BASE),
             [[0, 1, 3, 2], [4, 6, 7, 5], [0, 4, 5, 1], [2, 3, 7, 6], [0, 2, 6, 4], [1, 5, 7, 3]]),
        ]), smooth=False, base=0),
        "glow": make("glow", gather(lit), smooth=False, base=0),
        "plain": make("plain", gather([
            leaf,
            ring(SHIELD, True, [(4.35, -0.28), (4.42, -0.50), (4.62, -0.58), (4.85, -0.50), (5.0, -0.24), (5.0, 0.02), (4.8, 0.2), (4.2, 0.12), (0.01, -0.35)], 64),
            ring(SHIELD, True, [(0.01, -1.62), (0.45, -1.52), (0.80, -1.25), (0.98, -0.95), (1.22, -0.92), (1.25, -0.70)], 32),
        ])),
        "steel": make("steel", shaft),
        "shield": make("shield", ring(SHIELD, True, [(0.01, -1.0), (1.1, -0.95), (2.2, -0.80), (3.4, -0.55), (4.45, -0.25)], 48)),
    }
    for item in items.values():
        if item.name in ("plain", "steel"):
            item.data.set_sharp_from_angle(angle=math.radians(40))
        box_uv(item, {"carved": 3.0}.get(item.name, 4.0))
    # the picture of the shield covers all of it, including its rim
    layer, data = items["shield"].data.uv_layers[0], items["shield"].data
    for loop in data.loops:
        c = data.vertices[loop.vertex_index].co
        layer.data[loop.index].uv = (0.5 + (c.x - x) / (2 * SHIELD_RADIUS), 0.5 + (c.z - BASE - z) / (2 * SHIELD_RADIUS))
    return items


COLORS = {"gold": (0.95, 0.60, 0.20), "wings": (0.95, 0.62, 0.22), "plain": (0.95, 0.60, 0.20), "carved": (0.8, 0.5, 0.15), "ivory": (0.72, 0.60, 0.47),
          "stone": (0.72, 0.60, 0.47), "steel": (0.3, 0.2, 0.12), "shield": (0.4, 0.03, 0.04), "glow": (1, 0.7, 0.3)}


def preview(path, items, baked):
    """Three views: all of her, her upper half, and her face."""
    for item in items:
        kind = item.name.split()[-1]
        material = bpy.data.materials.new(kind)
        material.use_nodes = True
        nodes, links = material.node_tree.nodes, material.node_tree.links
        shader = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
        shader.inputs["Base Color"].default_value = (*COLORS[kind], 1)
        shader.inputs["Metallic"].default_value = 0 if kind in ("ivory", "stone", "shield", "glow") else 1
        shader.inputs["Roughness"].default_value = 0.5 if kind in ("ivory", "stone") else 0.32
        if baked and kind in ("ivory", "gold", "wings"):
            image = nodes.new("ShaderNodeTexImage")
            image.image = bpy.data.images.load(str(FOLDER / f"valkyrie_{kind}_normal.png"))
            image.image.colorspace_settings.name = "Non-Color"
            bumps = nodes.new("ShaderNodeNormalMap")
            links.new(image.outputs[0], bumps.inputs["Color"])
            links.new(bumps.outputs[0], shader.inputs["Normal"])
        item.data.materials.clear()
        item.data.materials.append(material)
    scene = bpy.context.scene
    for turn, energy, color in (((0.95, 0.1, 0.75), 4.5, (1, 0.8, 0.55)), ((1.2, 0, -1.0), 1.2, (0.7, 0.7, 1))):
        sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        sun.data.energy, sun.data.color, sun.rotation_euler, sun.data.angle = energy, color, turn, 0.05
        bpy.context.collection.objects.link(sun)
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.50, 0.36, 0.38, 1)
    use_gpu(48)
    scene.view_settings.view_transform = "AgX"
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    bpy.context.collection.objects.link(camera)
    scene.camera = camera
    path = Path(path).resolve()
    for name, place, look, lens, size in (("all", (9, -62, 14), (0.4, 0, 21), 46, (900, 1000)), ("bust", (7, -34, 27), (0, -1, 25.4), 62, (1000, 1000)),
                                          ("face", (2.6, -12, 30.6), (0, -1, 30.9), 62, (700, 1000))):
        camera.location, camera.data.lens = place, lens
        camera.rotation_euler = (Vector(look) - Vector(place)).to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = size
        scene.render.filepath = str(path.with_name(f"{path.stem}_{name}.png"))
        bpy.ops.render.render(write_still=True)


def main(arguments):
    quick = "--quick" in arguments
    pictures = [a for a in arguments if a.endswith(".png")]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    pairs, others = sculpt(), extras()
    if quick:
        for _, light in pairs.values():
            bpy.data.objects.remove(light)
        shown = [fine for fine, _ in pairs.values()] + list(others.values())
    else:
        use_gpu(16)
        bpy.context.scene.world = bpy.data.worlds.new("world")
        for name, (fine, light) in pairs.items():
            unwrap(light)
        for _, light in pairs.values():
            light.hide_render = True  # or it would darken the sculpture around it
        for name, (fine, light) in pairs.items():
            light.hide_render = False
            bake(fine, light, name)
            light.hide_render = True
        for fine, light in pairs.values():
            bpy.data.objects.remove(fine)
            light.hide_render = False
        shown = [light for _, light in pairs.values()] + list(others.values())
        for item in shown:
            item.data.materials.clear()
            item.data.materials.append(bpy.data.materials.new(item.name))
        bpy.ops.export_scene.gltf(filepath=str(FOLDER / "valkyrie.glb"), export_format="GLB", export_tangents=True, export_yup=True,
                                  export_materials="EXPORT", export_animations=False)
        repair_tangents(FOLDER / "valkyrie.glb")
        for item in shown:
            print(f"{item.name}: {sum(len(f.vertices) - 2 for f in item.data.polygons)} triangles")
    if pictures:
        preview(pictures[0], shown, baked=not quick)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
