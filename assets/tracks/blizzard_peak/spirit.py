"""The spirit that watches over Blizzard Peak: a sabre-toothed cat of ice, sitting upright.

Usage: blender --background --python spirit.py [-- preview.png]    (writes spirit_*.glb next to this file)

The body is a distance field: simple shapes that melt into each other, turned into triangles where the field is zero.
Shards of ice stand in for its fur. Everything is computed. Units are arbitrary, the game scales it: the cat is about 11
high. It faces -Y here, which is +Z in glTF, and Z is up. The head has its origin in the neck, about which it turns.

Objects are named after their materials: "ice", "shards" (whose V runs from the root to the tip), "fangs", and "eyes".
"""
import math
import random
import sys
from pathlib import Path

import bpy
import numpy as np

FOLDER = Path(__file__).parent
NECK = np.array([0.0, -1.35, 7.35])  # where the head sits on the body


# --- distance fields: each takes places (n, 3) and returns distances (n) ---

def ellipsoid(center, radii, turn=0.0, tilt=0.0, roll=0.0):
    """turn is about the vertical axis, tilt about the one across, and roll about the one ahead, all in degrees."""
    center, radii = np.array(center, float), np.array(radii, float)
    a, b, c = math.radians(turn), math.radians(tilt), math.radians(roll)
    about_z = np.array([[math.cos(a), -math.sin(a), 0], [math.sin(a), math.cos(a), 0], [0, 0, 1]])
    about_x = np.array([[1, 0, 0], [0, math.cos(b), -math.sin(b)], [0, math.sin(b), math.cos(b)]])
    about_y = np.array([[math.cos(c), 0, -math.sin(c)], [0, 1, 0], [math.sin(c), 0, math.cos(c)]])
    basis = about_z @ about_x @ about_y

    def field(p):
        q = (p - center) @ basis
        k0 = np.linalg.norm(q / radii, axis=1)
        k1 = np.linalg.norm(q / radii ** 2, axis=1)
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
    return field


def limb(points, radii):
    """A tube through some points, with a radius at each."""
    points, radii = np.array(points, float), np.array(radii, float)

    def field(p):
        best = np.full(len(p), 1e9)
        for a, b, ra, rb in zip(points[:-1], points[1:], radii[:-1], radii[1:]):
            way = b - a
            share = np.clip((p - a) @ way / (way @ way), 0, 1)
            best = smooth_min(best, np.linalg.norm(p - a - share[:, None] * way, axis=1) - (ra + (rb - ra) * share), 0.12)
        return best
    return field


def smooth_min(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def both(shape):
    """The same on the other side."""
    return lambda p: shape(np.column_stack([np.abs(p[:, 0]), p[:, 1:]]))


class Melt:
    """Shapes that melt into each other, and others that are carved out."""

    def __init__(self):
        self.parts, self.carved = [], []

    def add(self, shape, k=0.35):
        self.parts.append((shape, k))

    def carve(self, shape, k=0.12):
        self.carved.append((shape, k))

    def __call__(self, p):
        d = np.full(len(p), 1e3)
        for shape, k in self.parts:
            d = smooth_min(d, shape(p), k)
        for shape, k in self.carved:
            d = -smooth_min(-d, shape(p), k)
        return d


def noise(p, seed):
    """Smooth and irregular, from -1 to 1."""
    cell = np.floor(p).astype(np.int64)
    t = p - cell
    t = t * t * (3 - 2 * t)
    total = np.zeros(len(p))
    for corner in range(8):
        o = np.array([corner & 1, corner >> 1 & 1, corner >> 2 & 1])
        c = cell + o
        h = (c[:, 0] * 374761393 + c[:, 1] * 668265263 + c[:, 2] * 1440662683 + seed * 974711) & 0xFFFFFFFF
        h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
        value = ((h ^ (h >> 16)) & 0xFFFF) / 32767.5 - 1
        total += value * np.prod(np.where(o == 1, t, 1 - t), axis=1)
    return total


# --- from fields to triangles ---

def surface(field, low, high, cell):
    """Naive surface nets: one vertex for every cell that the surface passes through, pulled onto it."""
    low, high = np.array(low, float), np.array(high, float)
    n = np.ceil((high - low) / cell).astype(int) + 1
    axes = [low[i] + np.arange(n[i]) * cell for i in range(3)]
    grid = np.stack(np.meshgrid(*axes, indexing="ij"), -1).reshape(-1, 3)
    d = np.concatenate([field(part) for part in np.array_split(grid, max(1, len(grid) // 400000))]).reshape(n)
    inside = d < 0
    count = np.zeros(n - 1, int)
    for i in range(8):
        a, b, c = i & 1, i >> 1 & 1, i >> 2 & 1
        count += inside[a:n[0] - 1 + a, b:n[1] - 1 + b, c:n[2] - 1 + c]
    cells = np.argwhere((count > 0) & (count < 8))
    index = -np.ones(n - 1, int)
    index[tuple(cells.T)] = np.arange(len(cells))
    places = low + (cells + 0.5) * cell
    for _ in range(5):
        normal = gradient(field, places)
        places = places - normal * np.clip(field(places), -cell, cell)[:, None] * 0.9
    faces = []
    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        a = np.take(inside, range(n[axis] - 1), axis)
        b = np.take(inside, range(1, n[axis]), axis)
        edges = np.argwhere(a != b)
        edges = edges[(edges[:, u] > 0) & (edges[:, v] > 0) & (edges[:, u] < n[u] - 1) & (edges[:, v] < n[v] - 1)]
        flip = a[tuple(edges.T)]
        def at(du, dv):
            q = edges.copy()
            q[:, u] -= du
            q[:, v] -= dv
            return index[tuple(q.T)]
        quad = np.stack([at(1, 1), at(0, 1), at(0, 0), at(1, 0)], 1)
        quad[~flip] = quad[~flip][:, ::-1]
        faces.append(quad)
    return places, np.concatenate(faces)


def gradient(field, p, h=0.01):
    g = np.stack([field(p + np.eye(3)[i] * h) - field(p - np.eye(3)[i] * h) for i in range(3)], 1)
    return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)


class Shards:
    """Splinters of ice, as fur: three-sided, bent, and pointed."""

    def __init__(self, seed):
        self.random = random.Random(seed)
        self.places, self.faces, self.along = [], [], []

    def add(self, root, direction, length, width, bend=(0, 0, 0)):
        direction = np.array(direction, float)
        direction /= np.linalg.norm(direction)
        side = np.cross(direction, [0.31, 0.2, 0.93])
        side /= np.linalg.norm(side)
        up = np.cross(side, direction)
        first, rings, sides = len(self.places), 5, 4
        for ring in range(rings):
            t = ring / (rings - 1)
            middle = np.array(root) + direction * length * t + np.array(bend) * length * t * t
            w = width * (1 - t) ** 0.8 * (0.75 + 0.9 * t * (1 - t) * 2)
            for k in range(sides):
                angle = k / sides * math.tau
                flat = 0.45 if k % 2 else 1.0
                self.places.append(middle + (side * math.cos(angle) + up * math.sin(angle)) * w * flat)
                self.along.append(t)
        for ring in range(rings - 1):
            for k in range(sides):
                a, b = first + ring * sides + k, first + ring * sides + (k + 1) % sides
                self.faces.append([a, b, b + sides, a + sides])

    def cover(self, field, box, count, flow, length, width, where=lambda p: True, lift=0.35):
        """Grows them all over a part of a surface. flow says where they point, before they are lifted off it."""
        low, high = np.array(box[0], float), np.array(box[1], float)
        rng = np.random.default_rng(self.random.randrange(1 << 30))
        p = low + (high - low) * rng.random((count * 30, 3))
        p = p[np.abs(field(p)) < 0.25]
        for _ in range(3):
            p = p - gradient(field, p) * field(p)[:, None]
        n = gradient(field, p)
        done = 0
        for place, normal in zip(p, n):
            if done >= count or not where(place):
                continue
            way = np.array(flow(place), float)
            way -= normal * (way @ normal)
            size = np.linalg.norm(way)
            if size < 0.15:
                continue
            r = self.random
            jitter = np.array([r.uniform(-1, 1) for _ in range(3)]) * 0.25
            l = length * r.uniform(0.6, 1.35)
            self.add(place - normal * 0.08, way / size + normal * lift * r.uniform(0.5, 1.5) + jitter, l,
                     width * r.uniform(0.7, 1.3), -normal * 0.18)
            done += 1


# --- the cat ---

def body():
    m = Melt()
    # trunk: the back rises steeply from the haunches to the shoulders
    m.add(ellipsoid((0, 2.0, 1.75), (1.75, 1.75, 1.7)))
    m.add(limb([(0, 1.75, 2.3), (0, 0.75, 4.0), (0, -0.35, 5.5)], [1.75, 1.62, 1.5]), 0.6)
    m.add(ellipsoid((0, -0.95, 5.15), (1.42, 1.15, 1.75), tilt=-8), 0.6)
    m.add(limb([(0, -0.35, 5.9), (0, -0.95, 6.8), (0, -1.3, 7.5)], [1.45, 1.28, 1.12]), 0.6)
    # forelegs: heavy shoulders, straight down, and broad paws
    m.add(both(ellipsoid((1.18, -0.55, 5.2), (0.72, 1.0, 1.45), tilt=-12)), 0.45)
    m.add(both(limb([(1.22, -0.75, 4.6), (1.16, -1.15, 3.2), (1.08, -1.5, 2.0), (1.06, -1.6, 0.7)], [0.82, 0.62, 0.52, 0.47])), 0.4)
    m.add(both(ellipsoid((1.10, -1.95, 0.42), (0.66, 0.88, 0.44))), 0.3)
    for x in (0.68, 0.96, 1.26, 1.54):
        m.add(both(ellipsoid((x, -2.62 + abs(x - 1.11) * 0.35, 0.34), (0.19, 0.36, 0.30))), 0.10)
    # hind legs, folded
    m.add(both(ellipsoid((1.62, 1.0, 1.85), (0.98, 1.85, 1.55), turn=-8, tilt=24)), 0.35)
    m.add(both(limb([(1.95, -0.2, 1.7), (2.0, 0.9, 0.8), (1.95, 1.6, 0.5)], [0.75, 0.6, 0.5])), 0.4)
    m.add(both(limb([(1.98, 1.5, 0.42), (2.0, 0.2, 0.42), (2.02, -0.75, 0.42)], [0.46, 0.46, 0.5])), 0.3)
    for x in (1.68, 1.92, 2.16, 2.38):
        m.add(both(ellipsoid((x, -1.28 + abs(x - 2.02) * 0.3, 0.31), (0.16, 0.32, 0.27))), 0.10)
    # the tail lies around it
    m.add(limb([(0, 3.2, 1.0), (0.9, 3.95, 0.55), (2.3, 3.75, 0.42), (3.35, 2.5, 0.42), (3.6, 0.9, 0.42),
                (3.3, -0.7, 0.45), (2.75, -2.1, 0.5)], [0.62, 0.5, 0.46, 0.44, 0.45, 0.48, 0.3]), 0.3)
    # between the muscles
    m.carve(both(ellipsoid((0.42, -2.05, 3.0), (0.35, 0.8, 1.6))), 0.35)

    def field(p):
        streaks = noise(p * [3.4, 3.4, 1.1], 3) * 0.05 + noise(p * [8, 8, 2.6], 5) * 0.022
        return m(p) + streaks

    ice = surface(field, (-3, -3.6, -0.1), (4.6, 4.9, 9), 0.085)
    fur = Shards(2)
    # a mane of ice around the neck and down the chest
    fur.cover(field, ((-1.7, -2.6, 5.2), (1.7, 0.9, 8.0)), 330, lambda p: (p[0] * 0.45, -0.25 + 0.5 * (p[1] + 1), -1), 1.15, 0.15, lift=0.45)
    fur.cover(field, ((-1.1, -2.6, 3.4), (1.1, -1.2, 5.6)), 120, lambda p: (p[0] * 0.3, -0.2, -1), 0.95, 0.14, lift=0.4)
    # along the spine, taller, like icicles in the wind
    for i in range(34):
        t = i / 33
        y, z = -0.1 + 3.0 * t ** 1.25, 7.4 - 5.4 * t
        root = np.array([[0, y + 2.2, z + 0.9]])
        for _ in range(12):
            root = root - gradient(field, root) * field(root)[:, None] * 0.7
        for x in (-0.16, 0.0, 0.16):
            fur.add(root[0] + [x, 0, -0.1], (x * 1.6, 0.9, 0.55 - 0.5 * t), (1.5 - 0.7 * t) * fur.random.uniform(0.7, 1.2), 0.15, (0, 0.1, -0.35))
    # elbows, haunches, and the tail's end
    fur.cover(field, ((-2.2, -0.9, 2.0), (2.2, 0.4, 4.4)), 110, lambda p: (0, 0.7, -1), 0.7, 0.10)
    fur.cover(field, ((-2.9, -0.8, 0.8), (2.9, 3.4, 3.4)), 210, lambda p: (0, 0.9, -0.7), 0.62, 0.10, lift=0.25)
    fur.cover(field, ((-2.0, 0.6, 2.8), (2.0, 3.2, 6.0)), 200, lambda p: (0, 0.35, -1), 0.65, 0.10, lift=0.25)
    fur.cover(field, ((2.4, -2.5, 0.1), (4.2, 2.6, 1.1)), 170, lambda p: (-0.45, -1, 0.1), 0.62, 0.10, where=lambda p: p[0] > 2.55, lift=0.35)
    return {"ice": ice, "shards": fur}


def head():
    m = Melt()
    m.add(ellipsoid((0, -0.45, 0.72), (1.02, 1.12, 0.90)))
    m.add(ellipsoid((0, 0.25, 0.25), (0.98, 0.95, 0.95)), 0.4)
    # a long, strong muzzle
    m.add(limb([(0, -0.95, 1.05), (0, -1.65, 0.86), (0, -2.22, 0.60)], [0.55, 0.45, 0.36]), 0.35)
    m.add(ellipsoid((0, -1.6, 0.30), (0.66, 0.86, 0.46)), 0.3)
    m.add(both(ellipsoid((0.33, -2.10, 0.22), (0.40, 0.46, 0.37))), 0.14)
    m.add(both(ellipsoid((0.86, -0.72, 0.22), (0.50, 0.66, 0.60))), 0.35)
    m.add(both(limb([(0.20, -1.58, 1.10), (0.58, -1.34, 1.34), (0.98, -0.80, 1.36)], [0.17, 0.22, 0.16])), 0.22)
    m.add(ellipsoid((0, -2.50, 0.62), (0.31, 0.17, 0.19)), 0.10)
    # the lower jaw hangs open a little
    m.add(limb([(0, -0.55, -0.42), (0, -1.3, -0.62), (0, -1.95, -0.66)], [0.50, 0.36, 0.22]), 0.22)
    m.carve(ellipsoid((0, -1.95, -0.16), (0.50, 0.85, 0.17), tilt=5), 0.10)
    # eyes under heavy brows, slanting
    m.carve(both(ellipsoid((0.50, -1.50, 0.96), (0.37, 0.24, 0.17), turn=24, roll=24)), 0.10)
    m.carve(both(ellipsoid((0.17, -2.62, 0.56), (0.08, 0.12, 0.06))), 0.05)
    # small, round ears
    m.add(both(ellipsoid((0.80, 0.02, 1.62), (0.36, 0.20, 0.50), turn=-20)), 0.16)
    m.carve(both(ellipsoid((0.82, -0.22, 1.68), (0.22, 0.20, 0.36), turn=-20)), 0.08)

    def field(p):
        return m(p) + noise(p * [5, 2.2, 5], 7) * 0.028 + noise(p * [11, 5, 11], 9) * 0.012

    ice = surface(field, (-1.7, -2.9, -1.3), (1.7, 1.5, 2.4), 0.05)
    fur = Shards(4)
    fur.cover(field, ((-1.6, -1.0, -0.8), (1.6, 0.5, 1.3)), 230, lambda p: (np.sign(p[0]) * 0.55, 1, -0.55), 0.95, 0.12,
              where=lambda p: abs(p[0]) > 0.72 and p[2] < 1.05, lift=0.5)
    fur.cover(field, ((-0.7, -1.9, -1.1), (0.7, -0.3, -0.5)), 60, lambda p: (p[0] * 0.3, 0.5, -1), 0.8, 0.10,
              where=lambda p: p[2] < -0.7, lift=0.9)
    fur.cover(field, ((-0.7, -0.9, 1.2), (0.7, 1.2, 2.0)), 80, lambda p: (p[0] * 0.3, 1, 0.1), 0.75, 0.10,
              where=lambda p: abs(p[0]) < 0.42, lift=0.35)
    for side in (-1, 1):
        for i in range(7):  # whiskers
            fur.add((side * 0.58, -2.12 + i % 3 * 0.16, 0.12 + i * 0.05), (side, 0.32, 0.22 - i * 0.07), 1.35, 0.022, (0, 0.1, -0.2))

    fangs = Shards(5)
    for side in (-1, 1):
        fang(fangs, [(side * 0.37, -2.22, 0.10), (side * 0.40, -2.34, -0.75), (side * 0.38, -2.22, -1.70), (side * 0.33, -1.86, -2.65)], 0.235)
        fang(fangs, [(side * 0.25, -2.02, -0.55), (side * 0.27, -2.14, -0.28), (side * 0.27, -2.12, -0.02)], 0.08)
        for k in range(2):
            fang(fangs, [(side * (0.07 + 0.12 * k), -2.40, 0.02), (side * (0.07 + 0.12 * k), -2.42, -0.17)], 0.05)

    def eye(p):
        return both(ellipsoid((0.50, -1.47, 0.95), (0.34, 0.20, 0.135), turn=24, roll=24))(p)
    eyes = surface(eye, (-1.0, -1.9, 0.6), (1.0, -1.0, 1.3), 0.04)
    return {"ice": ice, "shards": fur, "fangs": fangs, "eyes": eyes}


def fang(shards, points, radius):
    """A curved tooth through some points."""
    points = np.array(points, float)
    first, rings, sides = len(shards.places), 14, 10
    for ring in range(rings):
        t = ring / (rings - 1)
        place = t * (len(points) - 1)
        i = min(int(place), len(points) - 2)
        p0, p1, p2, p3 = (points[min(max(j, 0), len(points) - 1)] for j in (i - 1, i, i + 1, i + 2))
        f = place - i
        middle = 0.5 * (2 * p1 + (p2 - p0) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (3 * p1 - p0 - 3 * p2 + p3) * f ** 3)
        w = radius * (1 - t ** 1.7) + 0.004
        for k in range(sides):
            angle = k / sides * math.tau
            shards.places.append(middle + np.array([math.cos(angle) * 0.72, math.sin(angle), 0]) * w)
            shards.along.append(t)
    for ring in range(rings - 1):
        for k in range(sides):
            a, b = first + ring * sides + k, first + ring * sides + (k + 1) % sides
            shards.faces.append([a, a + sides, b + sides, b])


def create(parts, faces_left):
    """Puts the parts into Blender, with fewer triangles where the surface is even."""
    result = []
    for name, part in parts.items():
        is_loose = isinstance(part, Shards)
        places, faces = (part.places, part.faces) if is_loose else part
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([tuple(map(float, p)) for p in places], [], [tuple(map(int, f)) for f in faces])
        mesh.validate()
        mesh.update()
        uv = mesh.uv_layers.new(name="UVMap")
        for loop in mesh.loops:
            along = part.along[loop.vertex_index] if is_loose else 0.0
            uv.data[loop.index].uv = (mesh.vertices[loop.vertex_index].co.x, 1 - along)  # glTF counts V from the top
        mesh.materials.append(bpy.data.materials.new(name))
        item = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(item)
        bpy.context.view_layer.objects.active = item
        if name == "ice":
            slim = item.modifiers.new("slim", "DECIMATE")
            slim.ratio = min(1.0, faces_left / (2 * len(faces)))
            bpy.ops.object.modifier_apply(modifier="slim")
        for face in item.data.polygons:
            face.use_smooth = name != "shards"
        result.append(item)
    return result


def export(name, parts, faces_left):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    items = create(parts, faces_left)
    path = FOLDER / f"spirit_{name}.glb"
    bpy.ops.export_scene.gltf(filepath=str(path), export_format="GLB", export_tangents=True, export_yup=True,
                              export_materials="EXPORT", export_animations=False)
    triangles = sum(len(face.vertices) - 2 for item in items for face in item.data.polygons)
    print(f"{path.name}: {triangles} triangles, {path.stat().st_size / 1e6:.2f} MB")


def preview(path, body_parts, head_parts):
    """Pictures of both together, to judge the shape."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    create(body_parts, 60000)
    for item in create(head_parts, 40000):
        item.location = NECK
    colors = {"ice": (0.35, 0.62, 0.85), "shards": (0.7, 0.88, 1), "fangs": (0.95, 0.97, 1), "eyes": (0.1, 0.9, 1)}
    for material in bpy.data.materials:
        material.use_nodes = True
        name = material.name.split(".")[0]
        shader = material.node_tree.nodes["Principled BSDF"]
        shader.inputs["Base Color"].default_value = (*colors[name], 1)
        shader.inputs["Roughness"].default_value = 0.45
        if name == "eyes":
            shader.inputs["Emission Color"].default_value = (0.1, 0.9, 1, 1)
            shader.inputs["Emission Strength"].default_value = 4
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.08, 0.13, 1)
    for energy, turn in ((3.5, (0.9, 0.2, 0.7)), (2.0, (1.2, 0, -2.2))):
        light = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        light.data.energy, light.rotation_euler = energy, turn
        scene.collection.objects.link(light)
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.render.resolution_x = scene.render.resolution_y = 760
    from mathutils import Vector
    for i, (place, target, lens) in enumerate((((-9, -21, 6), (0.3, 0, 4.9), 50), ((14, -17, 5), (0.3, 0, 4.9), 50),
                                               ((-3.5, -9, 8.2), (0, -2, 7.7), 60), ((-22, 1, 6), (0, 0, 4.9), 50))):
        camera.location, camera.data.lens = place, lens
        camera.rotation_euler = (Vector(target) - Vector(place)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = f"{path[:-4]}_{i}.png"
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    trunk, skull = body(), head()
    if "--" in sys.argv:
        preview(sys.argv[sys.argv.index("--") + 1], trunk, skull)
    export("body", trunk, 24000)
    export("head", skull, 16000)
