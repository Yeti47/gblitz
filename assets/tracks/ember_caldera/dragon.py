"""The metal dragon that roams Ember Caldera, in the pieces the game strings together: head, body, legs, and tail.

Usage: blender --background --python dragon.py    (writes dragon_*.glb next to this file)

Everything is computed. Each object is named after its material: the game gives "scales", "gold", "steel", and "glow"
their surfaces. Metres; the dragon faces -Y here, which is +Z in glTF, and Z is up. Each piece is centred on the spine.
"""
import math
import random
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

FOLDER = Path(__file__).parent
TILE = {"scales": 3.0, "gold": 2.0, "steel": 2.5, "glow": 1.0}  # metres that a texture covers
TAU = math.tau


class Part:
    """Collects the faces of one material."""

    def __init__(self):
        self.places, self.faces = [], []

    def add(self, places, faces):
        first = len(self.places)
        self.places += [Vector(p) for p in places]
        self.faces += [[first + i for i in face] for face in faces]


class Model:
    def __init__(self):
        self.parts = {name: Part() for name in TILE}

    def __getitem__(self, name):
        return self.parts[name]


def frames(path):
    """A direction, a right, and an up for every place of a path, without sudden turns."""
    result, up = [], Vector((0, 0, 1))
    for i, place in enumerate(path):
        along = (Vector(path[min(i + 1, len(path) - 1)]) - Vector(path[max(i - 1, 0)])).normalized()
        if abs(along.dot(up)) > 0.95:
            up = Vector((0, 1, 0))
        right = along.cross(up).normalized()
        up = right.cross(along).normalized()
        result.append((Vector(place), right, up))
    return result


def tube(part, path, radii, sides=10, caps=True):
    """A smooth tube along a path, with an elliptic cross-section: radii are (across, up), or one number."""
    places, faces = [], []
    for (place, right, up), radius in zip(frames(path), radii):
        rx, rz = radius if isinstance(radius, tuple) else (radius, radius)
        for k in range(sides):
            angle = k / sides * TAU
            places.append(place + right * math.cos(angle) * rx + up * math.sin(angle) * rz)
    for i in range(len(path) - 1):
        for k in range(sides):
            a, b = i * sides + k, i * sides + (k + 1) % sides
            faces.append([a, a + sides, b + sides, b])
    if caps:
        faces.append([k for k in range(sides)])
        faces.append([(len(path) - 1) * sides + k for k in reversed(range(sides))])
    part.add(places, faces)


def blade(part, outline, thickness, normal=(1, 0, 0)):
    """A flat shape with sharp edges: the outline, thickened towards its middle."""
    outline = [Vector(p) for p in outline]
    normal = Vector(normal).normalized() * thickness / 2
    middle = sum(outline, Vector()) / len(outline)
    count = len(outline)
    places = outline + [middle + normal, middle - normal]
    faces = []
    for i in range(count):
        j = (i + 1) % count
        faces.append([i, j, count])
        faces.append([j, i, count + 1])
    part.add(places, faces)


def plate(part, place, along, out, length, width, lift=0.35, thickness=0.16):
    """A scale: a pointed shield lying on the body, its tip raised and pointing backwards."""
    along, out = Vector(along).normalized(), Vector(out).normalized()
    side = out.cross(along).normalized()
    shape = [(0.0, -0.42), (0.0, 0.42), (0.45, 0.5), (0.8, 0.32), (1.0, 0.0), (0.8, -0.32), (0.45, -0.5)]
    top = [Vector(place) + along * (u * length) + side * (v * width) + out * (lift * u * u + thickness * (1 - abs(v)))
           for u, v in shape]
    under = [Vector(place) + along * (u * length) + side * (v * width) + out * (lift * u * u - 0.1) for u, v in shape]
    n = len(shape)
    faces = [list(range(n)), [n + i for i in reversed(range(n))]]
    faces += [[i, n + i, n + (i + 1) % n, (i + 1) % n] for i in range(n)]
    part.add(top + under, faces)


def ball(part, center, radius, sides=12, rows=8, scale=(1, 1, 1)):
    path, radii = [], []
    for i in range(rows + 1):
        angle = -math.pi / 2 + math.pi * i / rows
        path.append(Vector(center) + Vector((0, math.sin(angle) * radius * scale[1], 0)))
        r = max(math.cos(angle) * radius, 0.01)
        radii.append((r * scale[0], r * scale[2]))
    tube(part, path, radii, sides, caps=False)


def armour(model, length, radius, fin=True, glow=True):
    """The trunk: a steel core, rows of scales around it, a golden belly, a crest, and a glowing seam."""
    half = length / 2
    tube(model["steel"], [(0, y, 0) for y in (-half - 0.5, -half * 0.5, half * 0.5, half + 0.5)],
         [radius * s for s in (0.74, 0.82, 0.82, 0.72)], 16)
    rows, around = 3, 11
    for row in range(rows):
        y = -half + row * length / rows - 0.2
        for k in range(around):
            angle = (k + 0.5 * (row % 2)) / around * TAU
            out = Vector((math.sin(angle), 0, math.cos(angle)))
            if out.z < -0.72:
                continue  # the belly is below
            plate(model["scales"], out * radius * 0.84 + Vector((0, y, 0)), (0, 1, 0), out,
                  length / rows * 1.75, radius * TAU / around * 1.12, lift=radius * 0.13)
    for row in range(rows * 2):
        y = -half + row * length / (rows * 2)
        points = []
        for k in range(9):
            angle = math.pi + (k - 4) * 0.19
            points.append(Vector((math.sin(angle), 0, math.cos(angle))) * radius * 0.95)
        tube(model["gold"], [(p.x, y + 0.25 - 0.3 * (p.x / radius) ** 2, p.z) for p in points],
             [(0.14, 0.2)] + [(0.2, 0.34)] * 7 + [(0.14, 0.2)], 6)
    if glow:
        ring = [(math.sin(a) * radius * 0.86, half - 0.05, math.cos(a) * radius * 0.86) for a in
                [k / 20 * TAU for k in range(21)]]
        tube(model["glow"], ring, [0.12] * 21, 6, caps=False)
    if fin:
        top = radius * 0.92
        blade(model["gold"], [(0, -half, top), (0, -half * 0.3, top + radius * 0.55), (0, half * 1.25, top + radius * 0.95),
                              (0, half * 0.35, top + radius * 0.3), (0, half * 0.7, top)], 0.28)
        tube(model["glow"], [(0, -half * 0.7, top + radius * 0.14), (0, half * 0.45, top + radius * 0.14)], [0.1, 0.1], 6)


def claw(model, side, radius):
    """A leg with a hand of four talons."""
    shoulder = Vector((side * radius * 0.75, 0, -radius * 0.45))
    elbow = shoulder + Vector((side * radius * 0.85, radius * 0.45, -radius * 0.55))
    wrist = elbow + Vector((side * radius * 0.1, -radius * 0.95, -radius * 0.45))
    ball(model["steel"], shoulder, radius * 0.38)
    tube(model["scales"], [shoulder, shoulder.lerp(elbow, 0.4), elbow], [radius * 0.3, radius * 0.38, radius * 0.2], 10)
    ball(model["gold"], elbow, radius * 0.22)
    tube(model["scales"], [elbow, elbow.lerp(wrist, 0.3), wrist], [radius * 0.2, radius * 0.26, radius * 0.14], 10)
    ball(model["steel"], wrist, radius * 0.19)
    for k in range(3):
        plate(model["gold"], elbow + Vector((0, 0.1 * k, 0.15)), (side * 0.3, 1, 0.3 - 0.2 * k), (side, 0, 0.2),
              radius * (0.9 - 0.18 * k), radius * 0.22)
    for spread, back in ((-0.55, 0), (0, 0), (0.55, 0), (0.1, 1)):
        base = wrist + Vector((side * spread * radius * 0.35, 0, -radius * 0.08))
        reach = Vector((side * spread * 0.7, 0.75 if back else -1, 0)).normalized()
        knuckle = base + reach * radius * 0.5 + Vector((0, 0, -radius * 0.05))
        tip = knuckle + reach * radius * 0.28 + Vector((0, 0, -radius * 0.42))
        tube(model["steel"], [base, knuckle], [radius * 0.11, radius * 0.1], 8)
        tube(model["gold"], [knuckle, knuckle.lerp(tip, 0.45) + reach * radius * 0.14, tip],
             [radius * 0.11, radius * 0.075, 0.02], 8)


def body():
    model = Model()
    armour(model, 4.0, 3.0)
    return model


def legs():
    model = Model()
    armour(model, 4.0, 3.0)
    for side in (-1, 1):
        claw(model, side, 3.0)
    return model


def tail():
    model = Model()
    tube(model["steel"], [(0, -2.5, 0), (0, 0, 0), (0, 4, 0), (0, 7, 0.3)], [2.3, 1.7, 0.8, 0.25], 12)
    for row in range(4):
        radius = 2.4 - row * 0.45
        for k in range(8):
            angle = (k + 0.5 * (row % 2)) / 8 * TAU
            out = Vector((math.sin(angle), 0, math.cos(angle)))
            plate(model["scales"], out * radius * 0.86 + Vector((0, -2.2 + row * 1.6, 0)), (0, 1, -0.0), out, 2.4,
                  radius * 0.85, lift=0.1)
    ball(model["glow"], (0, 7, 0.3), 0.55)
    # a fan of blades, like a flame
    for lean, reach, height in ((0, 11.0, 0.3), (0.55, 8.5, 3.4), (-0.5, 8.0, -2.4), (1.0, 6.0, 5.2)):
        blade(model["gold"], [(0, 6.2, 0.3), (0, 8.5, 0.6 + height * 0.55), (0, 7 + reach, height * 1.5),
                              (0, 6.5 + reach * 0.62, height * 0.5), (0, 8.2, 0.1 + height * 0.2)], 0.3)
        for side in (-1, 1):
            blade(model["scales"], [(0, 6, 0.2), (side * 1.3, 8, height * 0.4), (side * (1.8 + abs(lean)), 5 + reach, height),
                                    (side * 0.7, 8.4, height * 0.25)], 0.2, (0, 0, 1))
    return model


# the jaws from the back to the tip: y, height, half width, half thickness
UPPER = [(-3.0, 0.75, 1.55, 0.9), (-5.0, 0.6, 1.15, 0.62), (-6.8, 0.55, 0.98, 0.52), (-7.7, 0.85, 1.12, 0.62), (-8.3, 0.7, 0.5, 0.3)]
LOWER = [(-0.8, -0.9, 1.5, 0.7), (-3.0, -1.85, 1.15, 0.45), (-5.2, -2.45, 0.92, 0.34), (-6.9, -2.6, 0.75, 0.3), (-7.6, -2.3, 0.3, 0.16)]


def along(y, jaw, what):
    """A jaw's height (0), half width (1), or half thickness (2) at a place along it."""
    for a, b in zip(jaw, jaw[1:]):
        if y >= b[0]:
            t = min(max((a[0] - y) / (a[0] - b[0]), 0), 1)
            return a[what + 1] + (b[what + 1] - a[what + 1]) * t
    return jaw[-1][what + 1]


def head():
    model = Model()
    rng = random.Random(7)
    steel, scales, gold, glow = model["steel"], model["scales"], model["gold"], model["glow"]
    # neck and skull; the neck meets the first body segment at y = 3
    tube(steel, [(0, 3.5, 0), (0, 1, 0.1), (0, -1, 0.3)], [2.3, 2.2, 1.9], 16)
    tube(scales, [(0, 2.2, 0.4), (0, 0.2, 0.9), (0, -1.8, 1.1), (0, -3.4, 0.9)],
         [(2.6, 1.9), (2.7, 1.9), (2.2, 1.45), (1.5, 1.0)], 18)
    # upper jaw with a raised nose, lower jaw hanging open
    tube(scales, [(0, y, z) for y, z, _, _ in UPPER], [(w, t) for _, _, w, t in UPPER], 14)
    tube(steel, [(0, y, z) for y, z, _, _ in LOWER], [(w, t) for _, _, w, t in LOWER], 12)
    tube(gold, [(0, -1.0, -1.45), (0, -3.2, -2.3), (0, -5.4, -2.82), (0, -6.9, -2.9)], [(1.1, 0.3), (0.85, 0.24), (0.66, 0.2), (0.4, 0.14)], 10)
    ball(glow, (0, -1.3, -0.65), 0.95, scale=(1.1, 1.0, 0.75))  # the furnace in its throat
    tube(glow, [(0, -2.0, -0.95), (0, -4.0, -1.7), (0, -5.8, -2.2)], [(0.5, 0.1), (0.4, 0.08), (0.15, 0.05)], 8)
    for side in (-1, 1):
        # teeth: fangs at the front, smaller ones behind, seated in both jaws
        for i in range(8):
            y = -3.6 - i * 0.54
            size = 1.2 if i == 6 else 0.5 + 0.12 * rng.random()
            x = side * along(y, UPPER, 1) * 0.82
            z = along(y, UPPER, 0) - along(y, UPPER, 2) * 0.45
            tube(gold, [(x, y, z), (x * 1.02, y - 0.1, z - size * 0.6), (x * 0.98, y + 0.06, z - size * 1.1)],
                 [0.17, 0.11, 0.01], 6)
            x = side * along(y + 0.27, LOWER, 1) * 0.82
            z = along(y + 0.27, LOWER, 0) + along(y + 0.27, LOWER, 2) * 0.5
            size *= 0.85
            tube(gold, [(x, y + 0.27, z), (x, y + 0.17, z + size * 0.6), (x * 0.96, y + 0.3, z + size * 1.05)],
                 [0.15, 0.1, 0.01], 6)
        # eyes, under heavy brows
        ball(glow, (side * 1.72, -2.45, 1.5), 0.42, scale=(0.75, 1.3, 0.8))
        tube(gold, [(side * 1.2, -4.0, 1.45), (side * 1.95, -2.8, 2.05), (side * 2.35, -1.4, 2.25), (side * 2.5, 0.4, 2.9)],
             [0.22, 0.38, 0.3, 0.03], 8)
        tube(steel, [(side * 1.15, -3.7, 0.95), (side * 1.85, -2.5, 0.85), (side * 2.05, -1.0, 0.7)], [0.2, 0.32, 0.2], 8)
        # nostrils
        ball(steel, (side * 0.55, -7.7, 1.2), 0.24, scale=(1, 1.2, 0.8))
        ball(glow, (side * 0.57, -7.98, 1.22), 0.1)
        # antlers
        horn = [(side * 1.2, -0.9, 2.1), (side * 1.9, 1.0, 3.6), (side * 2.4, 3.2, 4.4), (side * 3.0, 5.6, 4.7), (side * 3.2, 7.6, 5.5)]
        tube(gold, horn, [0.5, 0.4, 0.3, 0.2, 0.02], 10)
        tube(gold, [horn[1], (side * 2.6, 1.3, 5.0), (side * 2.9, 2.4, 6.4)], [0.28, 0.16, 0.02], 8)
        tube(gold, [horn[2], (side * 3.7, 4.0, 4.3), (side * 4.7, 5.4, 4.8)], [0.22, 0.13, 0.02], 8)
        for k in range(1, 4):
            point = Vector(horn[k])
            tube(glow, [point + Vector((0, -0.2, 0)), point + Vector((side * 0.04, 0.2, 0.05))], [0.36 - k * 0.06] * 2, 10, caps=False)
        # whiskers, trailing far back in a wave
        path = []
        for i in range(17):
            t = i / 16
            path.append((side * (0.9 + 4.2 * math.sin(t * 2.2)), -7.4 + t * 15.5, 0.8 + 2.4 * math.sin(t * 5.0) - t * 1.2))
        tube(gold, path, [0.2 * (1 - i / 18) for i in range(17)], 7)
        ball(glow, path[-1], 0.2)
        # a mane of blades around the back of the skull, and a beard
        for i, (z, reach, rise) in enumerate(((2.0, 6.2, 2.0), (0.9, 7.0, 0.7), (-0.2, 5.6, -0.6), (-1.1, 4.0, -1.5))):
            root = Vector((side * (2.2 - 0.18 * i), -0.7 + 0.2 * i, z))
            tip = root + Vector((side * (1.4 + 0.2 * i), reach, rise))
            blade(gold if i % 2 else scales, [root + Vector((0, 0, 0.55)), root.lerp(tip, 0.5) + Vector((side * 0.5, 0, 0.75)), tip,
                                              root.lerp(tip, 0.45) + Vector((0, 0, -0.25)), root + Vector((0, 0.2, -0.55))], 0.3)
        for i in range(3):
            root = Vector((side * 0.55, -5.6 + i * 1.2, -2.75 + 0.3 * i))
            blade(gold, [root, root + Vector((side * 0.3, 1.6, -0.9)), root + Vector((side * 0.55, 3.4, -1.5 - 0.3 * i)),
                         root + Vector((side * 0.15, 1.2, -0.2))], 0.2)
    # scales over the skull, and a crest down its middle
    for row in range(4):
        y = -3.2 + row * 1.25
        width, height = (1.6, 2.2, 2.6, 2.7)[row], (1.1, 1.45, 1.8, 1.85)[row]
        for k in range(-3, 4):
            angle = k * 0.42 + (0.21 if row % 2 else 0)
            out = Vector((math.sin(angle), 0, math.cos(angle)))
            place = Vector((out.x * width * 0.96, y, (0.9, 1.1, 0.9, 0.5)[row] + out.z * height * 0.94))
            plate(scales, place, (0, 1, 0.1), out, 1.9, 1.15, lift=0.3)
    for i in range(6):
        y = -6.4 + i * 1.5
        z = (1.05, 1.5, 2.5, 3.0, 2.85, 2.6)[i]
        size = 0.6 + i * 0.22
        blade(gold, [(0, y, z - 0.3), (0, y + size * 0.9, z + size), (0, y + size * 2.0, z + size * 1.15), (0, y + size * 1.2, z - 0.2)], 0.24)
    return model


def export_to(path, model):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for material, part in model.parts.items():
        if not part.faces:
            continue
        mesh = bpy.data.meshes.new(material)
        mesh.from_pydata([tuple(p) for p in part.places], [], part.faces)
        mesh.validate()
        import bmesh

        work = bmesh.new()
        work.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(work, faces=work.faces)
        bmesh.ops.triangulate(work, faces=work.faces)
        uv = work.loops.layers.uv.new("UVMap")
        for face in work.faces:
            face.smooth = True
            n = face.normal
            axis = max(range(3), key=lambda i: abs(n[i]))
            for loop in face.loops:
                c = loop.vert.co
                u, v = ((c.y, c.z), (c.x, c.z), (c.x, c.y))[axis]
                loop[uv].uv = (u / TILE[material], v / TILE[material])
        work.to_mesh(mesh)
        work.free()
        mesh.set_sharp_from_angle(angle=math.radians(38))
        mesh.materials.append(bpy.data.materials.new(material))
        item = bpy.data.objects.new(material, mesh)
        bpy.context.collection.objects.link(item)
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_tangents=True, export_yup=True,
                              export_materials="EXPORT", export_animations=False)
    triangles = sum(len(o.data.polygons) for o in bpy.context.collection.objects)
    print(f"{path.name}: {triangles} triangles, {path.stat().st_size / 1e6:.2f} MB")


if __name__ == "__main__":
    for name, make in (("head", head), ("body", body), ("legs", legs), ("tail", tail)):
        export_to(FOLDER / f"dragon_{name}.glb", make())
