#!/usr/bin/env python3
"""Turns a font into a signed distance field atlas: hud.png and hud.json.

Usage: ./build.py /usr/share/fonts/noto/NotoSans-BlackItalic.ttf    (needs numpy and Pillow)

Each texel stores the distance to the glyph's outline, so text stays sharp at every size.
"""
import json, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

SIZE, SPREAD, OVERSAMPLE, WIDTH = 64, 8, 4, 1024  # font size, distance range, precision, atlas width (px)
font = ImageFont.truetype(sys.argv[1], SIZE * OVERSAMPLE)
offsets = [(dx, dy) for dy in range(-SPREAD * OVERSAMPLE, SPREAD * OVERSAMPLE + 1, 2)
           for dx in range(-SPREAD * OVERSAMPLE, SPREAD * OVERSAMPLE + 1, 2)]


def distance_field(char):
    left, top, right, bottom = font.getbbox(char, anchor="ls")
    x0, y0 = left // OVERSAMPLE - SPREAD, top // OVERSAMPLE - SPREAD
    w, h = right // OVERSAMPLE + SPREAD + 1 - x0, bottom // OVERSAMPLE + SPREAD + 1 - y0
    pad = SPREAD * OVERSAMPLE
    image = Image.new("L", (w * OVERSAMPLE + 2 * pad, h * OVERSAMPLE + 2 * pad))
    ImageDraw.Draw(image).text((pad - x0 * OVERSAMPLE, pad - y0 * OVERSAMPLE), char, 255, font, anchor="ls")
    inside = np.asarray(image) > 127
    ys = pad + np.arange(h) * OVERSAMPLE + OVERSAMPLE // 2
    xs = pad + np.arange(w) * OVERSAMPLE + OVERSAMPLE // 2
    center = inside[np.ix_(ys, xs)]
    nearest = np.full(center.shape, float(pad))
    for dx, dy in offsets:
        other = inside[np.ix_(ys + dy, xs + dx)] != center
        nearest[other] = np.minimum(nearest[other], np.hypot(dx, dy))
    signed = np.where(center, nearest, -nearest) / pad
    return x0, y0, np.clip(127.5 + 127.5 * signed, 0, 255).astype(np.uint8)


glyphs, x, y, row = {}, 8, 0, 8
atlas = np.zeros((1024, WIDTH), np.uint8)
atlas[:8, :8] = 255  # a filled corner, for drawing rectangles with the same shader
for char in map(chr, range(32, 127)):
    advance = font.getlength(char) / OVERSAMPLE / SIZE
    if char == " ":
        glyphs[char] = [0, 0, 0, 0, 0, 0, round(advance, 4)]
        continue
    left, top, field = distance_field(char)
    h, w = field.shape
    if x + w > WIDTH:
        x, y, row = 0, y + row, 0
    atlas[y:y + h, x:x + w] = field
    glyphs[char] = [x, y, w, h, round(left / SIZE, 4), round(top / SIZE, 4), round(advance, 4)]
    x, row = x + w, max(row, h)

here, height = Path(__file__).parent, y + row
Image.fromarray(atlas[:height]).save(here / "hud.png", optimize=True)
lines = ",\n".join(f"    {json.dumps(c)}: {json.dumps(g)}" for c, g in glyphs.items())
(here / "hud.json").write_text(
    f'{{\n  "size": {SIZE},\n  "width": {WIDTH},\n  "height": {height},\n  "glyphs": {{\n{lines}\n  }}\n}}\n')
