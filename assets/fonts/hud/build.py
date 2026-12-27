#!/usr/bin/env python3
"""Turns a font and the factions' crests into a signed distance field atlas: hud.png and hud.json.

Usage: ./build.py /usr/share/fonts/noto/NotoSans-BlackItalic.ttf    (needs numpy and Pillow)

Each texel stores the distance to the nearest outline, so text and crests stay sharp at every size.

A crest is an image with a transparent background and three flat colours: a dark outline, and a light and a dark tone. It
becomes three layers, each drawn on top of the one before: the whole shape, both tones, and the light tone.
"""
import json, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SIZE, SPREAD, OVERSAMPLE, WIDTH = 64, 8, 4, 1024  # font size, distance range, precision, atlas width (px)
CREST = 176  # height of a crest (px)
font = ImageFont.truetype(sys.argv[1], SIZE * OVERSAMPLE)
offsets = [(dx, dy) for dy in range(-SPREAD * OVERSAMPLE, SPREAD * OVERSAMPLE + 1, 2)
           for dx in range(-SPREAD * OVERSAMPLE, SPREAD * OVERSAMPLE + 1, 2)]


def distance_field(inside, w, h):
    """Distances for w x h texels. The mask is OVERSAMPLE times as fine, and has a border of SPREAD texels."""
    pad = SPREAD * OVERSAMPLE
    ys = pad + np.arange(h) * OVERSAMPLE + OVERSAMPLE // 2
    xs = pad + np.arange(w) * OVERSAMPLE + OVERSAMPLE // 2
    center = inside[np.ix_(ys, xs)]
    nearest = np.full(center.shape, float(pad))
    for dx, dy in offsets:
        other = inside[np.ix_(ys + dy, xs + dx)] != center
        nearest[other] = np.minimum(nearest[other], np.hypot(dx, dy))
    signed = np.where(center, nearest, -nearest) / pad
    return np.clip(127.5 + 127.5 * signed, 0, 255).astype(np.uint8)


def glyph_field(char):
    left, top, right, bottom = font.getbbox(char, anchor="ls")
    x0, y0 = left // OVERSAMPLE - SPREAD, top // OVERSAMPLE - SPREAD
    w, h = right // OVERSAMPLE + SPREAD + 1 - x0, bottom // OVERSAMPLE + SPREAD + 1 - y0
    pad = SPREAD * OVERSAMPLE
    image = Image.new("L", (w * OVERSAMPLE + 2 * pad, h * OVERSAMPLE + 2 * pad))
    ImageDraw.Draw(image).text((pad - x0 * OVERSAMPLE, pad - y0 * OVERSAMPLE), char, 255, font, anchor="ls")
    return x0, y0, distance_field(np.asarray(image) > 127, w, h)


def crest_fields(path):
    pixels = np.asarray(Image.open(path).convert("RGBA")).astype(float)
    red, green, alpha = pixels[..., 0], pixels[..., 1], pixels[..., 3]
    shape = alpha > 127
    # halfway between the outline and the light tone, and between both tones
    layers = [shape, shape & (red > 135), shape & (green > 172)]
    ys, xs = np.where(shape)
    middle = (xs.min() + xs.max()) / 2
    scale = CREST * OVERSAMPLE / (ys.max() + 1 - ys.min())
    w, h = 2 * round((xs.max() + 1 - xs.min()) * scale / OVERSAMPLE / 2) + 2 * SPREAD, CREST + 2 * SPREAD
    size = ((w + 2 * SPREAD) * OVERSAMPLE, (h + 2 * SPREAD) * OVERSAMPLE)
    box = (middle + 0.5 - size[0] / 2 / scale, ys.min() - 2 * SPREAD * OVERSAMPLE / scale)
    transform = (1 / scale, 0, box[0], 0, 1 / scale, box[1])
    fields = []
    for layer in layers:
        image = Image.fromarray((layer * 255).astype(np.uint8))
        smooth = np.asarray(image.transform(size, Image.Transform.AFFINE, transform, Image.Resampling.BICUBIC)).astype(float)
        fields.append(distance_field(smooth + smooth[:, ::-1] > 255, w, h))  # both halves are exactly alike
    return fields


glyphs, x, y, row = {}, 8, 0, 8
atlas = np.zeros((1024, WIDTH), np.uint8)
atlas[:8, :8] = 255  # a filled corner, for drawing rectangles with the same shader
for char in map(chr, range(32, 127)):
    advance = font.getlength(char) / OVERSAMPLE / SIZE
    if char == " ":
        glyphs[char] = [0, 0, 0, 0, 0, 0, round(advance, 4)]
        continue
    left, top, field = glyph_field(char)
    h, w = field.shape
    if x + w > WIDTH:
        x, y, row = 0, y + row, 0
    atlas[y:y + h, x:x + w] = field
    glyphs[char] = [x, y, w, h, round(left / SIZE, 4), round(top / SIZE, 4), round(advance, 4)]
    x, row = x + w, max(row, h)

here, crests = Path(__file__).parent, {}
x, y, row = 0, y + row, 0
for path in sorted(here.glob("../../factions/*/crest.png")):
    layers = crests[path.parent.name] = []
    for field in crest_fields(path):
        h, w = field.shape
        if x + w > WIDTH:
            x, y, row = 0, y + row, 0
        atlas[y:y + h, x:x + w] = field
        layers.append([x, y, w, h])
        x, row = x + w, max(row, h)

height = y + row
Image.fromarray(atlas[:height]).save(here / "hud.png", optimize=True)
lines = ",\n".join(f"    {json.dumps(c)}: {json.dumps(g)}" for c, g in glyphs.items())
signs = ",\n".join(f"    {json.dumps(name)}: {json.dumps(layers)}" for name, layers in crests.items())
(here / "hud.json").write_text(
    f'{{\n  "size": {SIZE},\n  "width": {WIDTH},\n  "height": {height},\n  "spread": {SPREAD},\n'
    f'  "glyphs": {{\n{lines}\n  }},\n  "crests": {{\n{signs}\n  }}\n}}\n')
