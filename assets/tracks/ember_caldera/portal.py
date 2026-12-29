"""The claws of obsidian and gold that ring the mouths of the lava tube.

Usage: blender --background --python portal.py    (writes portal.glb next to this file)

Computed, like the dragon, whose helpers it uses. Centred on the tube's axis; the tube passes along it. Metres.
"""
import math
import sys
from pathlib import Path

from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
import dragon  # noqa: E402

INNER = 16.5  # the tube is 12 m in radius


def around(angle, radius, y):
    return Vector((math.sin(angle) * radius, y, math.cos(angle) * radius))


def portal():
    model = dragon.Model()
    obsidian, gold, glow = model["steel"], model["gold"], model["glow"]
    ring = [around(k / 48 * math.tau, INNER + 2.2, 0) for k in range(49)]
    dragon.tube(obsidian, ring, [(2.2, 2.2)] * 49, 8, caps=False)
    for y in (-2.1, 2.1):
        dragon.tube(glow, [around(k / 48 * math.tau, INNER + 1.2, y) for k in range(49)], [0.35] * 49, 6, caps=False)
    # claws that reach from the ring outwards and forwards, like a crown of flames
    for k in range(12):
        angle = (k + 0.5) / 12 * math.tau
        long = 1.0 if k % 2 == 0 else 0.62
        path = [around(angle, INNER + 3, 0), around(angle + 0.05, INNER + 3 + 9 * long, -1),
                around(angle + 0.13, INNER + 3 + 15 * long, -5 * long), around(angle + 0.22, INNER + 3 + 17 * long, -11 * long)]
        dragon.tube(obsidian, path, [2.3, 1.7, 0.95, 0.05], 7)
        dragon.tube(gold, [around(angle, INNER + 4.6, 1.4), around(angle + 0.05, INNER + 4 + 9 * long, 0.4),
                           around(angle + 0.13, INNER + 3.6 + 15 * long, -3.8 * long)], [0.55, 0.4, 0.05], 6)
        dragon.ball(glow, around(angle, INNER + 3.4, -2.2), 0.8)
    return model


dragon.TILE.update({"steel": 7.0, "gold": 5.0})
dragon.export_to(Path(__file__).parent / "portal.glb", portal())
