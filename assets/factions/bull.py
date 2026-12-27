#!/usr/bin/env python3
"""Draws the crest of Lucrum Dynamics: lucrum_dynamics/crest.png.

Usage: ./bull.py    (needs Pillow)

A bull, as on every stock exchange. Its horns are charts that only ever go up, and it wears a coin in its nose. Only the
right half is described here, in a square from -1 to 1 with +Y down; the left one is its mirror image.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

SIZE, OVERSAMPLE = 1024, 4
OUTLINE = 0.040  # width of the dark line around everything
INK, LIGHT, DARK = (20, 24, 38), (255, 204, 122), (207, 145, 33)  # the game replaces them, but build.py needs these

# in the order in which they are drawn: tone, and corners of the right half. Shapes on the middle line start and end there.
SHAPES = [
    # horn: up in three steps, with an arrowhead
    (LIGHT, [(0.27, -0.40), (0.50, -0.43), (0.545, -0.60), (0.66, -0.56), (0.725, -0.76), (0.655, -0.785), (0.845, -0.985),
             (0.945, -0.685), (0.870, -0.710), (0.765, -0.385), (0.655, -0.420), (0.610, -0.255), (0.385, -0.215)]),
    (DARK, [(0.385, -0.215), (0.610, -0.255), (0.655, -0.420), (0.765, -0.385), (0.870, -0.710), (0.905, -0.698), (0.800, -0.300),
            (0.690, -0.335), (0.645, -0.175), (0.395, -0.130)]),
    # ear
    (DARK, [(0.415, -0.075), (0.800, -0.135), (0.700, 0.055), (0.420, 0.110)]),
    # forehead, and the blaze down to the nose
    (LIGHT, [(0, -0.500), (0.150, -0.435), (0.270, -0.310), (0.335, -0.110), (0.150, -0.030), (0.105, 0.330), (0, 0.385)]),
    # cheek
    (LIGHT, [(0.395, -0.045), (0.385, 0.140), (0.290, 0.400), (0.165, 0.340), (0.195, 0.115), (0.335, 0.035)]),
    (DARK, [(0.385, 0.140), (0.290, 0.400), (0.165, 0.340), (0.180, 0.225)]),
    # muzzle
    (LIGHT, [(0, 0.445), (0.120, 0.395), (0.275, 0.460), (0.315, 0.580), (0.235, 0.700), (0.150, 0.685), (0, 0.650)]),
    (DARK, [(0.315, 0.580), (0.235, 0.700), (0.150, 0.685), (0.225, 0.590)]),
]
HOLES = [
    [(0.120, 0.500), (0.215, 0.505), (0.205, 0.575), (0.150, 0.585)],  # nostril
]
EYE = [(0.165, 0.035), (0.335, -0.055), (0.315, 0.020), (0.215, 0.070)]
COIN = (0, 0.815, 0.170)  # x, y, radius


def main():
    n = SIZE * OVERSAMPLE
    place = lambda points, side: [((side * x * 0.96 + 1) * n / 2, (y * 0.96 + 1) * n / 2) for x, y in points]
    both = lambda draw, points, tone: [draw.polygon(place(points, side), tone) for side in (1, -1)]

    def disc(draw, radius, tone):
        x, y, _ = COIN
        (left, top), (right, bottom) = place([(x - radius, y - radius), (x + radius, y + radius)], 1)
        draw.ellipse((left, top, right, bottom), tone)

    shape = Image.new("L", (n, n))
    draw = ImageDraw.Draw(shape)
    for _, points in SHAPES:
        both(draw, points, 255)
    disc(draw, COIN[2], 255)
    both(draw, EYE, 255)
    # closes the gaps between the parts, then adds the line around them
    reach = round(OUTLINE * n / 2)
    small = shape.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    for _ in range(round(reach / OVERSAMPLE)):
        small = small.filter(ImageFilter.MaxFilter(3))
    small = small.filter(ImageFilter.GaussianBlur(7)).point(lambda v: 255 if v > 128 else 0)  # rounds the corners
    shape = small.resize((n, n), Image.Resampling.BICUBIC)

    image = Image.new("RGB", (n, n), INK)
    draw = ImageDraw.Draw(image)
    for tone, points in SHAPES:
        both(draw, points, tone)
    for points in HOLES:
        both(draw, points, INK)
    both(draw, EYE, LIGHT)
    # the coin hangs in front of the muzzle, with an upright bar like a slot
    disc(draw, COIN[2] + OUTLINE * 0.8, INK)
    disc(draw, COIN[2], LIGHT)
    disc(draw, COIN[2] * 0.76, DARK)
    both(draw, [(0, 0.725), (0.026, 0.725), (0.026, 0.905), (0, 0.905)], LIGHT)

    result = image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    result.putalpha(shape.resize((SIZE, SIZE), Image.Resampling.LANCZOS))
    result.save(Path(__file__).parent / "lucrum_dynamics" / "crest.png", optimize=True)


if __name__ == "__main__":
    main()
