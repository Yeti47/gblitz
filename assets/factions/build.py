#!/usr/bin/env python3
"""Carves each faction's crest into a round slab of stone, inlaid with gold: relief.glb.

Usage: ./build.py [name...]    (needs numpy, OpenCV, and Pillow; run ../materials/build.py first)

The slab lies on the ground with its surface at a height of 0, and the top of the crest points to -Z. Large shapes are
real geometry, so that they hold up when seen from low above the ground. The normal map adds the rest.
"""
import sys
from pathlib import Path
import cv2
import numpy as np
from PIL import Image
from glb import write

HERE = Path(__file__).parent
RADIUS = 4.75  # of the slab (m); as in TalonAerie.cs
CREST = 3.5  # half the width of the crest's image (m)
SIZE = 2048  # pixels of the images
CELLS = 256  # of the geometry, along one side
STONE_TILE = 3.2  # size of the stone's texture (m)
STONE_SHADE = 0.42  # darker than the floor around it, so that the gold stands out
BEVEL = 0.075  # width of the slanted edges, which are bare stone (m)
DEPTH = {"light": 0.085, "dark": 0.15}  # of the two tones (m)
HOLLOW = 0.05  # how much deeper wide shapes get towards their middle (m)
RINGS = [(4.44, 4.50), (4.60, 4.63)]  # around the crest
GOLD = {"light": (1.0, 0.50, 0.10), "dark": (0.70, 0.27, 0.03)}  # linear
PIXEL = 2 * RADIUS / SIZE


def smooth(low, high, x):
    t = np.clip((x - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def to_srgb(x):
    return np.where(x <= 0.0031308, 12.92 * x, 1.055 * np.clip(x, 0, None) ** (1 / 2.4) - 0.055)


def to_linear(x):
    return np.where(x <= 0.04045, x / 12.92, ((x + 0.055) / 1.055) ** 2.4)


def read(path, mode="RGB"):
    return np.asarray(Image.open(path).convert(mode)).astype(np.float32) / 255


def tiled(image):
    """Repeats a material across the slab."""
    size = round(STONE_TILE / PIXEL)
    tile = cv2.resize(image, (size, size), interpolation=cv2.INTER_AREA)
    count = SIZE // size + 1
    return np.tile(tile, (count, count, 1))[:SIZE, :SIZE]


def depth_inside(mask):
    """Metres to the edge of a shape."""
    return cv2.distanceTransform((mask > 0.5).astype(np.uint8), cv2.DIST_L2, 5) * PIXEL


def build(name):
    folder = HERE / name
    image = read(folder / "crest.png", "RGBA")
    image = image[..., :3] * image[..., 3:]
    width = round(2 * CREST / PIXEL)
    image = np.clip(cv2.resize(image, (width, width), interpolation=cv2.INTER_CUBIC), 0, 1)
    crest = np.zeros((SIZE, SIZE, 3), np.float32)
    start = (SIZE - width) // 2
    crest[start : start + width, start : start + width] = image

    axis = (np.arange(SIZE) + 0.5) * PIXEL - RADIUS
    distance = np.hypot(*np.meshgrid(axis, axis))
    # the crest's outline is dark, and becomes the stone between the inlays
    gold = smooth(0.35, 0.55, crest[..., 0])
    is_light = cv2.GaussianBlur(smooth(0.62, 0.72, crest[..., 1]), (0, 0), 3)
    for low, high in RINGS:
        edge = PIXEL
        ring = smooth(low - edge, low + edge, distance) * (1 - smooth(high - edge, high + edge, distance))
        gold = np.maximum(gold, ring)
        is_light = np.maximum(is_light, ring)

    inside = depth_inside(gold)
    depth = DEPTH["dark"] + (DEPTH["light"] - DEPTH["dark"]) * is_light
    height = -depth * smooth(0, BEVEL, inside) - HOLLOW * (1 - np.exp(-inside / 0.35))
    height = cv2.GaussianBlur(height.astype(np.float32), (0, 0), 1.2)

    # relief, plus the grain of the stone and faint marks of the chisel in the gold
    stone = HERE.parent / "materials" / "stone"
    grain = tiled(read(stone / "normal.png"))[..., :2] * 2 - 1
    marks = np.random.default_rng(3).normal(size=(SIZE // 8, SIZE // 8, 2)).astype(np.float32)
    marks = cv2.resize(marks, (SIZE, SIZE), interpolation=cv2.INTER_CUBIC) * 0.035
    down, right = np.gradient(height, PIXEL)
    fill = smooth(BEVEL * 0.72, BEVEL * 0.95, inside)[..., None]
    # thin lines have no room for an edge
    fill = np.maximum(fill, (gold * (distance > RINGS[0][0] - 0.02))[..., None])
    normal = np.dstack([-right, down, np.ones_like(height)])
    normal[..., :2] += grain * (1 - fill) * 0.7 + marks * fill
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)

    tone = np.array(GOLD["dark"]) + (np.array(GOLD["light"]) - np.array(GOLD["dark"])) * is_light[..., None]
    color = to_linear(tiled(read(stone / "color.png"))) * STONE_SHADE * (1 - fill) + tone * fill
    # freshly cut edges are lighter than the polished surface
    cut = smooth(0, 0.012, inside)[..., None] * (1 - fill)
    color += cut * np.array([0.075, 0.062, 0.058])

    # what lies deeper than its surroundings gets less light from the sky
    wide = cv2.GaussianBlur(height, (0, 0), 0.12 / PIXEL)
    openness = np.clip(1 + (height - wide) * 7, 0.2, 1)
    openness *= 1 - 0.5 * smooth(RADIUS - 0.35, RADIUS, distance)
    orm = tiled(read(stone / "orm.png"))
    orm = np.dstack([openness, orm[..., 1] * 0.75 * (1 - fill[..., 0]) + 0.34 * fill[..., 0], fill[..., 0]])

    # the gold glows a little, as if light came from below: more in the middle, so that the edges stay in shadow
    glow = tone * fill * (0.12 + 0.16 * (1 - np.exp(-inside / 0.16)))[..., None]

    half = lambda x: cv2.resize(x.astype(np.float32), (SIZE // 2, SIZE // 2), interpolation=cv2.INTER_AREA)
    images = [to_srgb(color), normal * 0.5 + 0.5, half(orm), to_srgb(half(glow))]
    place, uv, faces = mesh(height)
    # the normal map holds the whole relief, so the geometry's own normals all point upwards
    write(folder / "relief.glb", "Relief", place, np.tile([0, 1, 0], (len(place), 1)), uv, faces, images)


def mesh(height):
    """A grid over the slab, without the corners."""
    line = np.linspace(-RADIUS, RADIUS, CELLS + 1)
    x, z = np.meshgrid(line, line)
    pixel = ((np.stack([x, z]) + RADIUS) / PIXEL - 0.5).astype(np.float32)
    y = cv2.remap(cv2.GaussianBlur(height, (0, 0), 2.5), pixel[0], pixel[1], cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    inside = np.hypot(x, z) < RADIUS + 0.06  # reaches a bit into the wall
    index = np.arange(x.size).reshape(x.shape)
    corners = [index[:-1, :-1], index[1:, :-1], index[1:, 1:], index[:-1, 1:]]
    keep = np.logical_and.reduce([inside[:-1, :-1], inside[1:, :-1], inside[1:, 1:], inside[:-1, 1:]])
    a, b, c, d = (corner[keep] for corner in corners)
    faces = np.stack([a, b, c, a, c, d], 1).ravel()
    used, faces = np.unique(faces, return_inverse=True)
    place = np.stack([x, y, z], -1).reshape(-1, 3)[used].astype("<f4")
    uv = ((place[:, [0, 2]] + RADIUS) / (2 * RADIUS)).astype("<f4")
    return place, uv, faces.astype("<u4")


if __name__ == "__main__":
    for name in sys.argv[1:] or sorted(path.parent.name for path in HERE.glob("*/crest.png")):
        build(name)
