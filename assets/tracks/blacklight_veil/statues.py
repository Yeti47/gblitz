"""The mechanical swordsmen of Blacklight Veil's dojo, their katanas, and the spirit cranes of the city.

Usage: blender --background --python statues.py    (writes *.glb next to this file)

Computed, like Ember Caldera's dragon, whose helpers it uses. Each object is named after its material: the game gives
"lacquer", "steel", "gold", "cloth", and "glow" their surfaces. Metres; figures face -Y here, which is +Z in glTF, and
Z is up.

The figures are one suit of armour that is posed: the joints are given, and every plate hangs between them.
"""
import math
import sys
from pathlib import Path

from mathutils import Matrix, Vector

FOLDER = Path(__file__).parent
sys.path.insert(0, str(FOLDER.parent / "ember_caldera"))
import dragon  # noqa: E402

dragon.TILE.clear()
dragon.TILE.update({"lacquer": 3.0, "steel": 2.5, "gold": 2.0, "cloth": 2.0, "glow": 1.0})
TAU = math.tau
FRONT = Vector((0, -1, 0))
UP = Vector((0, 0, 1))


def tube(model, material, points, radii, sides=8, caps=True):
    dragon.tube(model[material], points, radii if isinstance(radii, list) else [radii] * len(points), sides, caps)


def ball(model, material, center, radius, scale=(1, 1, 1), sides=16, rows=10):
    dragon.ball(model[material], center, radius, sides, rows, scale)


def lathe(model, material, center, profile, sides=32, squash=1.0, flute=0.0, flutes=0, arc=(0.0, TAU)):
    """Turns a profile of (radius, height) around a vertical line. Flutes are folds or ribs that run up and down."""
    c = Vector(center)
    closed = abs(arc[1] - arc[0] - TAU) < 1e-6
    steps = sides if closed else sides + 1
    places, faces = [], []
    for radius, height in profile:
        for k in range(steps):
            angle = arc[0] + (arc[1] - arc[0]) * k / sides
            r = radius * (1 + flute * abs(math.sin(angle * flutes / 2)))
            places.append(c + Vector((math.sin(angle) * r, -math.cos(angle) * r * squash, height)))
    for i in range(len(profile) - 1):
        for k in range(sides):
            a, b = i * steps + k, i * steps + (k + 1) % steps
            faces.append([a, b, b + steps, a + steps])
    model[material].add(places, faces)


def curved_plate(model, material, center, outward, width, height, bow, thickness, trim=None):
    """A lame of armour: a plate bent around the body, with an optional bright edge along its lower rim."""
    c, out = Vector(center), Vector(outward).normalized()
    side = out.cross(UP)
    side = side.normalized() if side.length > 1e-4 else Vector((1, 0, 0))
    up = side.cross(out).normalized()
    if up.z < 0:
        up = -up
    columns = 8
    places, faces = [], []
    for depth in (0.0, -thickness):
        for row in (0, 1):
            for k in range(columns + 1):
                u = k / columns - 0.5
                places.append(c + side * (u * width) + up * ((row - 0.5) * height)
                              + out * (bow * (0.25 - u * u) * 4 + depth))
    n = columns + 1
    for k in range(columns):
        faces.append([k, k + 1, n + k + 1, n + k])
        faces.append([2 * n + k, 3 * n + k, 3 * n + k + 1, 2 * n + k + 1])
        faces.append([k, 2 * n + k, 2 * n + k + 1, k + 1])
        faces.append([n + k, n + k + 1, 3 * n + k + 1, 3 * n + k])
    faces.append([0, n, 3 * n, 2 * n])
    faces.append([columns, 2 * n + columns, 3 * n + columns, n + columns])
    model[material].add(places, faces)
    if trim:
        edge = [places[k] + out * 0.02 * width for k in range(n)]
        tube(model, trim, edge, height * 0.07, 5)


def rivets(model, center, side, count, spacing, radius):
    for k in range(count):
        ball(model, "gold", Vector(center) + Vector(side) * ((k - (count - 1) / 2) * spacing), radius, sides=8, rows=4)


def segment(model, a, b, ra, rb, plates, s):
    """A limb: a jointed core inside overlapping rings of armour."""
    a, b = Vector(a), Vector(b)
    tube(model, "steel", [a, a.lerp(b, 0.5), b], [ra * 0.62, (ra + rb) * 0.3, rb * 0.62], 12)
    for k in range(plates):
        t0, t1 = 0.1 + 0.8 * k / plates, 0.1 + 0.8 * (k + 1.15) / plates
        r0, r1 = ra + (rb - ra) * t0, ra + (rb - ra) * t1
        tube(model, "lacquer", [a.lerp(b, t0), a.lerp(b, (t0 + t1) / 2), a.lerp(b, t1)],
             [r0 * 1.08, (r0 + r1) / 2 * 0.98, r1 * 0.86], 14, caps=False)
        rim = a.lerp(b, t0)
        tube(model, "gold", [rim, a.lerp(b, t0 + 0.02)], [r0 * 1.11, r0 * 1.11], 14, caps=False)
    ball(model, "gold", a, ra * 0.55, sides=12, rows=8)


def hand(model, wrist, grip, axis, s):
    """A gauntlet whose four fingers and thumb close around a grip that runs along an axis."""
    wrist, grip, axis = Vector(wrist), Vector(grip), Vector(axis).normalized()
    out = (wrist - grip).normalized()
    across = axis.cross(out).normalized()
    ball(model, "steel", grip + out * 0.42 * s, 0.36 * s, (1, 1, 1))
    for k in range(4):
        base = grip + axis * ((k - 1.5) * 0.19 * s)
        curl = [base + (out * math.cos(a) + across * math.sin(a)) * 0.34 * s
                for a in (math.radians(20 + 62 * i) for i in range(5))]
        tube(model, "steel", curl, [0.1 * s, 0.095 * s, 0.085 * s, 0.075 * s, 0.05 * s], 7)
        ball(model, "gold", curl[1], 0.11 * s, sides=8, rows=5)
    thumb = [grip + out * 0.35 * s - axis * 0.3 * s,
             grip - across * 0.33 * s - axis * 0.2 * s,
             grip - across * 0.22 * s - out * 0.2 * s - axis * 0.05 * s]
    tube(model, "steel", thumb, [0.13 * s, 0.1 * s, 0.06 * s], 7)


def helmet(model, center, s):
    """A ribbed bowl with a flaring neck guard and a tall crest, above a fanged mask."""
    c = Vector(center)
    lathe(model, "lacquer", c, [(0.86 * s, 0.12 * s), (0.83 * s, 0.38 * s), (0.66 * s, 0.68 * s), (0.4 * s, 0.86 * s),
                                (0.12 * s, 0.94 * s)], 48, 1.05, 0.035, 48)
    lathe(model, "gold", c, [(0.9 * s, 0.1 * s), (0.9 * s, 0.2 * s)], 48, 1.05)
    lathe(model, "gold", c, [(0.17 * s, 0.9 * s), (0.11 * s, 1.02 * s), (0.0, 1.03 * s)], 16)
    for row in range(4):  # the neck guard, open at the face
        z = (0.1 - 0.2 * row) * s
        r = (0.9 + 0.14 * row) * s
        lathe(model, "lacquer", c, [(r, z), (r + 0.17 * s, z - 0.22 * s), (r + 0.13 * s, z - 0.24 * s),
                                    (r - 0.04 * s, z - 0.02 * s)], 36, 1.0, arc=(math.radians(62), math.radians(298)))
        edge = [c + Vector((math.sin(a) * (r + 0.17 * s), -math.cos(a) * (r + 0.17 * s), z - 0.22 * s))
                for a in (math.radians(62 + 236 * k / 30) for k in range(31))]
        tube(model, "gold", edge, 0.022 * s, 5)
    for side in (-1, 1):
        # turned-back wings of the neck guard
        curved_plate(model, "lacquer", c + Vector((side * 1.02, -0.45, 0.05)) * s, (side * 0.5, -1, 0), 0.42 * s,
                     0.6 * s, 0.1 * s, 0.06 * s, "gold")
        rivets(model, c + Vector((side * 1.03, -0.6, 0.05)) * s, (0, 0, 1), 1, 0, 0.09 * s)
        # horns that sweep up like a crane's wings
        horn = [c + Vector((side * x, -0.92 - y, z)) * s for x, y, z in
                ((0.12, 0.0, 0.42), (0.55, 0.06, 0.58), (0.98, 0.1, 0.92), (1.22, 0.08, 1.45), (1.2, 0.0, 2.05))]
        tube(model, "gold", horn, [(0.05 * s, 0.14 * s), (0.05 * s, 0.17 * s), (0.045 * s, 0.14 * s),
                                   (0.035 * s, 0.09 * s), (0.008 * s, 0.01 * s)], 8)
        for k, (x, z) in enumerate(((0.62, 0.55), (0.98, 0.82), (1.22, 1.22))):  # feathers on the horns
            tube(model, "gold", [c + Vector((side * x, -0.98, z)) * s,
                                 c + Vector((side * (x + 0.45), -0.98, z + 0.16 - 0.02 * k)) * s],
                 [0.055 * s, 0.006 * s], 6)
    ball(model, "gold", c + Vector((0, -0.95, 0.5)) * s, 0.2 * s, (1, 0.45, 1))
    ball(model, "glow", c + Vector((0, -1.04, 0.5)) * s, 0.08 * s, sides=10, rows=6)
    # the face: dark beneath the brow, where the eyes will glow
    ball(model, "steel", c + Vector((0, -0.12, -0.12)) * s, 0.66 * s, (1, 1.02, 1.06), 24, 16)
    tube(model, "lacquer", [c + Vector((x, -0.8 - 0.06 * (1 - abs(x) * 2), 0.14 + abs(x) * 0.16)) * s
                            for x in (-0.55, -0.25, 0, 0.25, 0.55)], 0.085 * s, 8)
    # the mask
    lathe(model, "lacquer", c + Vector((0, -0.12, 0)) * s,
          [(0.3 * s, -0.86 * s), (0.6 * s, -0.66 * s), (0.71 * s, -0.36 * s), (0.72 * s, -0.16 * s)], 28, 1.08,
          arc=(math.radians(-80), math.radians(80)))
    tube(model, "lacquer", [c + Vector((0, -0.74, -0.02)) * s, c + Vector((0, -0.96, -0.3)) * s],
         [0.07 * s, 0.13 * s], 8)
    tube(model, "gold", [c + Vector((x, -0.87 + abs(x) * 0.3, -0.5 - abs(x) * 0.12)) * s
                         for x in (-0.36, -0.18, 0, 0.18, 0.36)], 0.035 * s, 6)
    for side in (-1, 1):
        tube(model, "gold", [c + Vector((side * x, -0.93 + x * 0.4, z)) * s for x, z in
                             ((0.04, -0.42), (0.26, -0.44), (0.46, -0.3))], [0.05 * s, 0.035 * s, 0.008 * s], 6)
        tube(model, "steel", [c + Vector((side * 0.17, -0.85, -0.54)) * s, c + Vector((side * 0.2, -0.91, -0.66)) * s],
             [0.045 * s, 0.006 * s], 6)


def chest_armour(model, hip, chest, s):
    hip, chest = Vector(hip), Vector(chest)
    spine = chest - hip
    tube(model, "steel", [hip, hip + spine * 0.5, chest + spine * 0.12],
         [(0.62 * s, 0.46 * s), (0.66 * s, 0.5 * s), (0.7 * s, 0.5 * s)], 20)
    rows = 8
    for k in range(rows):  # lacquered bands, each overlapping the one below
        t = 0.08 + 0.86 * k / rows
        at = hip + spine * t
        width = (0.8 + 0.36 * t) * s
        lathe(model, "lacquer", at, [(width * 1.04, 0), (width * 1.0, 0.13 * s), (width * 0.93, 0.25 * s)], 40, 0.72)
        lathe(model, "gold", at, [(width * 1.055, -0.012 * s), (width * 1.05, 0.02 * s)], 40, 0.72)
        for x in (-0.55, -0.2, 0.2, 0.55):  # the silk lacing
            y = -math.sqrt(max(1 - x * x, 0)) * 0.72 * width * 1.05
            tube(model, "cloth", [at + Vector((x * width, y, 0.03 * s)), at + Vector((x * width, y + 0.03 * s, 0.2 * s))],
                 0.035 * s, 5)
    top = hip + spine * 0.99
    lathe(model, "gold", top, [(1.02 * s, 0), (0.78 * s, 0.34 * s), (0.45 * s, 0.46 * s)], 40, 0.72)
    # a heart of UV light in a ring
    heart = hip + spine * 0.72 + Vector((0, -0.86 * s, 0))
    ball(model, "glow", heart, 0.16 * s)
    tube(model, "gold", [heart + Vector((math.cos(a), 0, math.sin(a))) * 0.25 * s
                         for a in (k / 24 * TAU for k in range(25))], 0.045 * s, 6, caps=False)
    # the sash, knotted in front
    lathe(model, "cloth", hip, [(0.84 * s, -0.12 * s), (0.93 * s, 0.05 * s), (0.84 * s, 0.22 * s)], 40, 0.74)
    for side in (-1, 1):
        knot = hip + Vector((0, -0.74 * s, 0.05 * s))
        tube(model, "cloth", [knot, knot + Vector((side * 0.3, -0.08, -0.5)) * s,
                              knot + Vector((side * 0.42, 0.02, -1.15)) * s],
             [(0.1 * s, 0.05 * s), (0.15 * s, 0.04 * s), (0.11 * s, 0.02 * s)], 8)
    ball(model, "cloth", hip + Vector((0, -0.76, 0.05)) * s, 0.17 * s)


def skirt(model, hip, s):
    """Flaps of armour hanging from the belt, each of four lames."""
    hip = Vector(hip)
    for k in range(7):
        angle = math.radians(-135 + 45 * k)
        out = Vector((math.sin(angle), -math.cos(angle) * 0.75, 0))
        for row in range(4):
            at = hip + out * (0.86 + 0.15 * row) * s + Vector((0, 0, -0.2 - 0.3 * row)) * s
            curved_plate(model, "lacquer", at, out + UP * 0.35, (0.62 + 0.04 * row) * s, 0.34 * s, 0.09 * s, 0.06 * s,
                         "gold" if row == 3 else None)
            side = out.cross(UP).normalized()
            rivets(model, at + out * 0.11 * s + Vector((0, 0, 0.08 * s)), side, 2, 0.3 * s, 0.035 * s)


def shoulder_guard(model, shoulder, side, s):
    """A broad shield of six lames that hangs from the shoulder."""
    for row in range(6):
        at = Vector(shoulder) + Vector((side * (0.5 + 0.09 * row), -0.05, 0.42 - 0.3 * row)) * s
        curved_plate(model, "lacquer", at, (side, -0.12, 0.42), (1.25 + 0.05 * row) * s, 0.36 * s, 0.24 * s, 0.08 * s,
                     "gold")
    top = Vector(shoulder) + Vector((side * 0.58, -0.05, 0.62)) * s
    ball(model, "gold", top, 0.13 * s)


def figure(model, s, hip, chest, head, shoulders, elbows, wrists, grips, knees, feet, axle=(1, 0, 0)):
    """A swordsman in armour, posed by its joints. Grips are where the hands close, on a grip that runs across."""
    chest_armour(model, hip, chest, s)
    skirt(model, hip, s)
    neck = Vector(chest) + Vector((0, 0, 0.45 * s))
    tube(model, "steel", [neck, Vector(head) + Vector((0, 0, -0.4 * s))], 0.3 * s, 12)
    for k in range(3):
        lathe(model, "gold", neck.lerp(Vector(head), 0.15 + 0.17 * k), [(0.4 * s, 0), (0.33 * s, 0.09 * s)], 20)
    helmet(model, head, s)
    for i, side in enumerate((-1, 1)):
        shoulder, elbow, wrist, grip = (Vector(p[i]) for p in (shoulders, elbows, wrists, grips))
        ball(model, "lacquer", shoulder, 0.5 * s)
        segment(model, shoulder, elbow, 0.4 * s, 0.3 * s, 3, s)
        segment(model, elbow, wrist, 0.36 * s, 0.24 * s, 4, s)
        hand(model, wrist, grip, axle, s)
        shoulder_guard(model, shoulder, side, s)
        socket = Vector(hip) + Vector((side * 0.55 * s, 0, -0.1 * s))
        knee, foot = Vector(knees[i]), Vector(feet[i])
        # pleated trousers, wide at the knee
        tube(model, "cloth", [socket, socket.lerp(knee, 0.55), knee], [0.55 * s, 0.66 * s, 0.46 * s], 18)
        for k in range(9):
            a = k / 9 * TAU
            off = Vector((math.cos(a), 0, math.sin(a)))
            tube(model, "cloth", [socket + off * 0.5 * s, socket.lerp(knee, 0.55) + off * 0.66 * s,
                                  knee + off * 0.45 * s], 0.075 * s, 5)
        for k in range(1, 5):  # plates that hang down the thigh
            at = socket.lerp(knee, k / 5) + Vector((0, -0.64, 0.04)) * s
            curved_plate(model, "lacquer", at, (side * 0.15, -1, 0.35), (0.8 + 0.04 * k) * s, 0.42 * s, 0.16 * s,
                         0.07 * s, "gold")
            rivets(model, at + Vector((0, -0.17, 0.08)) * s, (1, 0, 0), 2, 0.42 * s, 0.045 * s)
        curved_plate(model, "lacquer", knee + Vector((0, -0.42, 0.06)) * s, (side * 0.2, -1, 0.3), 0.75 * s, 0.6 * s,
                     0.18 * s, 0.1 * s, "gold")
        segment(model, knee, foot, 0.42 * s, 0.28 * s, 4, s)
        # a shod foot
        tube(model, "lacquer", [foot + Vector((0, 0.3, -0.02)) * s, foot + Vector((0, -0.3, -0.06)) * s,
                                foot + Vector((0, -0.85, -0.14)) * s],
             [(0.3 * s, 0.24 * s), (0.34 * s, 0.2 * s), (0.2 * s, 0.1 * s)], 12)
        tube(model, "gold", [foot + Vector((-0.3, -0.45, -0.02)) * s, foot + Vector((0.3, -0.45, -0.02)) * s], 0.05 * s, 6)


def halo(model, center, radius):
    """A wheel of blades behind the head: these are temple guardians."""
    c = Vector(center)
    for r, thickness, material in ((radius, 0.035, "gold"), (radius * 0.84, 0.012, "glow")):
        tube(model, material, [c + Vector((math.cos(a), 0, math.sin(a))) * r for a in (k / 64 * TAU for k in range(65))],
             radius * thickness, 8, caps=False)
    for k in range(16):
        a = k / 16 * TAU
        out = Vector((math.cos(a), 0, math.sin(a)))
        across = Vector((-math.sin(a), 0, math.cos(a)))
        if out.z < -0.55:
            continue
        dragon.blade(model["gold"], [c + out * radius * 0.98 - across * radius * 0.07, c + out * radius * 1.45,
                                     c + out * radius * 0.98 + across * radius * 0.07], radius * 0.05, (0, 1, 0))


def plinth(model, width, depth):
    lathe(model, "steel", (0, 0.4, -0.9), [(width, 0), (width, 0.25), (width * 0.9, 0.4), (width * 0.9, 0.62),
                                            (width * 0.97, 0.78), (width * 0.97, 0.9), (0.0, 0.9)], 48, depth / width)
    lathe(model, "glow", (0, 0.4, -0.9), [(width * 0.915, 0.47), (width * 0.915, 0.55)], 48, depth / width)
    for k in range(28):  # lotus petals
        a = k / 28 * TAU
        out = Vector((math.sin(a), -math.cos(a) * depth / width, 0))
        curved_plate(model, "gold", Vector((0, 0.4, -0.72)) + out * width * 0.99, out + UP * 0.5, width * 0.17, 0.3,
                     0.09, 0.05)


def kneeling(grip):
    """A giant swordsman on one knee, both hands on a hilt that turns at `grip` (forward, up)."""
    model = dragon.Model()
    k = 1.25  # the whole figure, but not the grip, which the game decides
    s = 1.55 * k
    forward, up = grip
    g = Vector((0, -forward, up))
    hip, chest = Vector((0, 0.9, 3.0)), Vector((0, 0.1, 5.7))
    head = Vector((0, -0.35, 7.6))
    shoulders = [Vector((side * 1.75, 0.1, 6.0)) for side in (-1, 1)]
    grips = [g + Vector((side * 0.55, 0, 0)) for side in (-1, 1)]
    wrists = [p + Vector((side * 0.35, 0.55, 0.12)) for side, p in zip((-1, 1), grips)]
    elbows = [Vector((side * 2.45, -1.6, (5.6 + up) / 2)) for side in (-1, 1)]
    knees = [Vector((-1.55, -2.0, 2.7)), Vector((1.6, -0.4, 0.5))]
    feet = [Vector((-1.65, -1.9, 0.35)), Vector((1.7, 2.7, 0.45))]
    hip, chest, head = hip * k, chest * k, head * k
    shoulders, elbows, knees, feet = ([p * k for p in joints] for joints in (shoulders, elbows, knees, feet))
    figure(model, s, hip, chest, head, shoulders, elbows, wrists, grips, knees, feet)
    tube(model, "gold", [grips[0], grips[1]], 0.16, 12)  # the axle that the sword turns on
    halo(model, head + Vector((0, 1.7, 0.2)) * k, 2.5 * k)
    plinth(model, 4.0 * k, 3.7 * k)
    return model


def master():
    """Kneels astride the road: a knee on each side, the chest high above, and a hilt at either rail."""
    model = dragon.Model()
    s = 4.6
    hip, chest = Vector((0, 8.0, 17.0)), Vector((0, 3.5, 25.0))
    head = Vector((0, 1.0, 31.8))
    shoulders = [Vector((side * 7.6, 3.5, 26.0)) for side in (-1, 1)]
    grips = [Vector((side * 14.0, 0, 1.2)) for side in (-1, 1)]
    wrists = [p + Vector((side * 1.2, 0.6, 1.6)) for side, p in zip((-1, 1), grips)]
    elbows = [Vector((side * 18.0, 2.0, 14.0)) for side in (-1, 1)]
    knees = [Vector((side * 20.0, 4.0, 9.0)) for side in (-1, 1)]
    feet = [Vector((side * 21.0, 12.0, 1.4)) for side in (-1, 1)]
    figure(model, s, hip, chest, head, shoulders, elbows, wrists, grips, knees, feet, axle=(0, 1, 0))
    for grip in grips:
        tube(model, "gold", [grip + Vector((0, -2.2, 0)), grip + Vector((0, 2.2, 0))], 0.5, 12)
    halo(model, head + Vector((0, 5.0, 1.0)), 9.0)
    return model


def katana():
    """A blade from 0 to 1 in height, which the game stretches to its length. Its flat faces the gliders; the edge is
    towards +X and bellies out, so that the point sweeps back towards the spine, as a katana's does."""
    model = dragon.Model()
    steps = 40
    sori = 0.22  # how far the middle is from a straight line; the hits are along that line

    def outline(t):
        """Back, ridge, and edge across the blade at a height."""
        bend = sori * math.sin(math.pi * t) - 0.06
        width = 0.46 - 0.12 * t
        if t > 0.92:  # the point: the edge sweeps up to meet the back
            share = (t - 0.92) / 0.08
            width *= math.sqrt(max(1 - share * share, 0.0004))
        back = bend - 0.19 + 0.04 * t
        return back, back + width * 0.34, back + width

    places, faces = [], []
    heights = [0.035 + (1 - 0.035) * k / steps for k in range(steps + 1)]
    for t in heights:
        back, ridge, edge = outline(t)
        thick = 0.045 * (1 - 0.45 * t)
        places += [(back, -thick * 0.65, t), (ridge, -thick, t), (edge, 0, t), (ridge, thick, t), (back, thick * 0.65, t)]
    for i in range(steps):
        for k in range(5):
            a, b = i * 5 + k, i * 5 + (k + 1) % 5
            faces.append([a, b, b + 5, a + 5])
    faces.append([0, 1, 2, 3, 4])
    model["steel"].add(places, faces)
    # the temper line, waving along the edge, lit by UV
    hamon = []
    for t in heights:
        back, ridge, edge = outline(t)
        hamon.append((edge - (edge - ridge) * (0.17 + 0.07 * math.sin(t * 90)), t))
    for side in (-1, 1):
        dragon.tube(model["glow"], [(x, side * 0.03 * (1 - 0.45 * t), t) for x, t in hamon], [(0.022, 0.004)] * len(hamon), 6)
    dragon.tube(model["glow"], [(outline(t)[2], 0, t) for t in heights], [(0.016, 0.0018)] * len(heights), 5)
    # the collar that seats it in the guard
    back, _, edge = outline(0.035)
    middle = (back + edge) / 2
    dragon.tube(model["gold"], [(middle, 0, 0), (middle, 0, 0.042)], [(0.25, 0.07), (0.23, 0.06)], 16)
    return model


def hilt():
    """The guard and the long grip, wrapped in silk that crosses in diamonds."""
    model = dragon.Model()
    length = 1.9
    tube(model, "steel", [(0, 0, -length), (0, 0, -length / 2), (0, 0, -0.1)], [(0.2, 0.15), (0.18, 0.13), (0.22, 0.16)], 16)
    turns = 5
    for direction in (-1, 1):
        for start in (0.0, math.pi):
            wrap = []
            for k in range(81):
                t = k / 80
                a = start + direction * t * turns * math.pi
                pinch = 1 - 0.1 * math.sin(math.pi * t)
                wrap.append((math.cos(a) * 0.215 * pinch, math.sin(a) * 0.165 * pinch, -length + 0.12 + t * (length - 0.3)))
            tube(model, "cloth", wrap, (0.05), 5)
    tube(model, "gold", [(0, 0, -length - 0.16), (0, 0, -length + 0.1)], [(0.2, 0.15), (0.24, 0.19)], 16)
    ball(model, "glow", (0, 0, -length - 0.19), 0.09)
    tube(model, "gold", [(0, 0, -0.16), (0, 0, -0.07)], [(0.26, 0.2), (0.26, 0.2)], 16)
    # the guard: a disc with a rim, pierced by four openings drawn in gold
    tube(model, "steel", [(0, 0, -0.07), (0, 0, 0.03)], [(0.68, 0.48), (0.68, 0.48)], 40)
    for z in (-0.075, 0.035):
        tube(model, "gold", [(math.cos(a) * 0.68, math.sin(a) * 0.48, z) for a in (k / 48 * TAU for k in range(49))],
             0.045, 6, caps=False)
        for q in range(4):
            a = math.radians(45 + 90 * q)
            center = (math.cos(a) * 0.4, math.sin(a) * 0.29, z)
            tube(model, "gold", [(center[0] + math.cos(b) * 0.12, center[1] + math.sin(b) * 0.09, z)
                                 for b in (k / 20 * TAU for k in range(21))], 0.022, 5, caps=False)
    return model


def eyes():
    """Two slits, centred between them."""
    model = dragon.Model()
    for side in (-1, 1):
        dragon.blade(model["glow"], [(side * x, 0, z) for x, z in ((0.09, -0.05), (0.24, 0.07), (0.52, 0.14),
                                                                    (0.34, -0.08))], 0.1, (0, 1, 0))
    return model


def crane_body():
    model = dragon.Model()
    spine = [(0, -1.7, 0.42), (0, -1.45, 0.5), (0, -0.85, 0.12), (0, -0.2, 0), (0, 0.55, 0), (0, 1.5, 0.05)]
    dragon.tube(model["glow"], spine, [0.07, 0.12, 0.08, (0.3, 0.24), (0.2, 0.16), 0.02], 8)
    dragon.tube(model["gold"], [(0, -1.7, 0.44), (0, -2.25, 0.36)], [0.06, 0.005], 6)
    for x in (-0.09, 0.09):
        dragon.tube(model["gold"], [(x, 0.5, -0.1), (x * 1.3, 1.6, -0.14), (x * 1.5, 2.3, -0.16)],
                    [0.035, 0.025, 0.01], 4)
    return model


def crane_wing(side):
    """Folded like paper: pointed feathers in a fan. It turns about the Y axis at its root."""
    model = dragon.Model()
    root = Vector((side * 0.2, 0, 0))
    for k in range(6):
        reach = 2.9 - 0.34 * k
        tip = Vector((side * reach, 0.25 + 0.34 * k, 0.04))
        front = Vector((side * reach * 0.45, -0.55 + 0.33 * k, 0.1))
        rear = Vector((side * reach * 0.45, -0.12 + 0.33 * k, 0.02))
        dragon.blade(model["glow"], [root + Vector((0, -0.35 + 0.17 * k, 0)), front, tip, rear], 0.035, (0, 0, 1))
    return model


if __name__ == "__main__":
    for name, model in (("statue", kneeling((4.6, 1.2))), ("statue_high", kneeling((4.6, 3.5))), ("master", master()),
                        ("katana", katana()), ("hilt", hilt()), ("eyes", eyes()), ("crane_body", crane_body()),
                        ("crane_left", crane_wing(-1)), ("crane_right", crane_wing(1))):
        dragon.export_to(FOLDER / f"{name}.glb", model)
