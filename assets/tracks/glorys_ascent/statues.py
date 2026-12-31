"""The golden statues of Glory's Ascent: swans with raised wings, and Valkyries that guard the palace.

Usage: blender --background --python statues.py [-- preview.png]    (writes swan.glb and valkyrie.glb next to this file)

Everything is computed, with the helpers of Ember Caldera's dragon. Each object is named after its material: the game gives
"gold", "ivory", "steel", "enamel", and "glow" their surfaces. Metres. They face -Y here, which is +Z in glTF, and Z is up.
The swan is 10 m high and stands on 0, the Valkyrie is 40 m high.
"""
import math
import sys
from pathlib import Path

from mathutils import Vector

FOLDER = Path(__file__).parent
sys.path.insert(0, str(FOLDER.parent / "ember_caldera"))
import dragon  # noqa: E402

dragon.TILE.clear()
dragon.TILE.update({"gold": 4.0, "ivory": 6.0, "steel": 4.0, "enamel": 4.0, "glow": 1.0})
TAU = math.tau


def smooth(points, steps):
    """A Catmull-Rom curve through points."""
    points = [Vector(p) for p in points]
    padded = [points[0] * 2 - points[1], *points, points[-1] * 2 - points[-2]]
    result = []
    for i in range(1, len(padded) - 2):
        a, b, c, d = padded[i - 1:i + 3]
        for k in range(steps):
            t = k / steps
            result.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return result + [points[-1]]


def spread(values, count):
    """As many values as places on a path, in between the given ones."""
    result = []
    for i in range(count):
        at = i / (count - 1) * (len(values) - 1)
        k = min(int(at), len(values) - 2)
        result.append(values[k] + (values[k + 1] - values[k]) * (at - k))
    return result


def lathe(part, center, profile, sides=24, squash=1.0, folds=0, depth=0.0):
    """Turns a profile of (radius, height) around a vertical line. Folds run up and down it."""
    center = Vector(center)
    places, faces = [], []
    for radius, height in profile:
        for k in range(sides):
            angle = k / sides * TAU
            r = radius * (1 - depth * (0.5 + 0.5 * math.cos(angle * folds)))
            places.append(center + Vector((math.sin(angle) * r, -math.cos(angle) * r * squash, height)))
    for i in range(len(profile) - 1):
        for k in range(sides):
            a, b = i * sides + k, i * sides + (k + 1) % sides
            faces.append([a, b, b + sides, a + sides])
    faces.append([(len(profile) - 1) * sides + k for k in range(sides)])
    part.add(places, faces)


def feather(part, root, tip, width, normal, bend, thickness, rows=5):
    """A long feather with a rounded tip and a raised quill, bent towards its normal."""
    root, tip, normal = Vector(root), Vector(tip), Vector(normal).normalized()
    along = tip - root
    side = along.cross(normal).normalized() * width / 2
    places, faces = [], []
    for row in range(rows + 1):
        t = row / rows
        wide = min(0.6 + 1.2 * t, 1) * math.sqrt(max(1 - max(t - 0.62, 0) ** 2 / 0.15, 0.02))
        middle = root + along * t + normal * bend * t * t
        for across, lift in ((-1, 0), (0, thickness), (1, 0), (0, -thickness)):
            places.append(middle + side * across * wide + normal * lift)
    for row in range(rows):
        for k in range(4):
            a, b = row * 4 + k, row * 4 + (k + 1) % 4
            faces.append([a, b, b + 4, a + 4])
    faces.append([rows * 4 + k for k in range(4)])
    part.add(places, faces)


def wing(model, material, shoulder, side, span, out, back, layers):
    """A raised wing: a strong leading edge, and layers of feathers that fan out from it, long ones at the tip."""
    shoulder = Vector(shoulder)
    # the arm: up and out, and then higher
    arm = smooth([shoulder, shoulder + Vector((side * out * 0.35, back * 0.3, span * 0.22)),
                  shoulder + Vector((side * out * 0.62, back * 0.6, span * 0.52)),
                  shoulder + Vector((side * out * 0.60, back * 0.9, span * 0.78))], 5)
    dragon.tube(model[material], arm, spread([span * 0.042, span * 0.044, span * 0.03, span * 0.01], len(arm)), 8)
    normal = Vector((-side * 0.45, -1, 0.1))
    for layer, (count, long, wide) in enumerate(layers):
        for k in range(count):
            t = (k + 0.35) / count
            root = arm[round(t * (len(arm) - 1))]
            # from hanging down at the shoulder to pointing up at the tip
            angle = math.radians(-58 + 128 * t ** 0.9)
            reach = span * long * (0.50 + 0.50 * t ** 1.3)
            way = Vector((side * math.cos(angle), 0.12, math.sin(angle)))
            lift = -normal.normalized() * (0.02 * span * (len(layers) - layer - 1.5) * -1)
            feather(model[material], root + lift, root + lift + way * reach, span * wide, normal, -span * 0.03, span * 0.008)


def swan():
    """It sits upright on a stepped plinth, its neck an S, its wings raised high behind it."""
    model = dragon.Model()
    gold, ivory = model["gold"], model["ivory"]
    lathe(ivory, (0, 0, 0), [(1.75, 0), (1.75, 0.5), (1.45, 0.6), (1.35, 1.5), (1.6, 1.65), (1.6, 1.95), (0.1, 2.0)], 8)
    lathe(model["glow"], (0, 0, 0), [(1.52, 0.60), (1.52, 0.72), (1.3, 0.74)], 8)
    body = smooth([(0, 2.0, 3.5), (0, 1.2, 3.0), (0, 0.1, 2.95), (0, -0.85, 3.5), (0, -1.05, 4.1)], 4)
    dragon.tube(gold, body, [(a, b) for a, b in zip(spread([0.12, 0.85, 1.12, 0.92, 0.5], len(body)),
                                                    spread([0.08, 0.60, 1.0, 0.85, 0.5], len(body)))], 12)
    neck = smooth([(0, -0.95, 3.9), (0, -1.45, 4.9), (0, -1.05, 6.0), (0, -0.62, 7.0), (0, -0.92, 7.85), (0, -1.5, 7.95),
                   (0, -1.95, 7.55)], 5)
    dragon.tube(gold, neck, spread([0.62, 0.45, 0.33, 0.28, 0.29, 0.36, 0.20], len(neck)), 10)
    dragon.tube(model["steel"], [(0, -1.9, 7.6), (0, -2.2, 7.32), (0, -2.55, 7.0)], [(0.17, 0.15), (0.13, 0.09), 0.03], 8)
    for side in (-1, 1):
        dragon.ball(model["glow"], (side * 0.27, -1.62, 7.92), 0.09, 8, 5)
        wing(model, "gold", (side * 0.75, 0.2, 3.9), side, 6.6, 3.0, 0.9, [(11, 0.56, 0.115), (9, 0.38, 0.115), (8, 0.22, 0.10)])
    for k in range(5):
        angle = (k - 2) * 0.28
        feather(gold, (math.sin(angle) * 0.3, 1.6, 3.3), (math.sin(angle) * 1.4, 3.1, 3.9), 0.6, (0, -0.4, 1), 0.1, 0.05)
    return model


def valkyrie():
    """She stands in a long gown, with a winged helmet, a spear in her right hand, and a round shield in her left."""
    model = dragon.Model()
    gold, ivory, steel = model["gold"], model["ivory"], model["steel"]
    lathe(ivory, (0, 0, 0), [(7.0, 0), (7.0, 1.6), (6.2, 1.9), (5.8, 4.4), (6.5, 4.8), (6.5, 5.6), (0.5, 5.7)], 8)
    lathe(model["glow"], (0, 0, 0), [(6.32, 1.9), (6.32, 2.3), (6.0, 2.35)], 8)
    # gown, belt, armour, neck
    lathe(ivory, (0, 0, 5.6), [(5.0, 0), (4.5, 2.5), (3.9, 6), (3.2, 10), (2.55, 13.2), (1.95, 15.2)], 48, 0.8, 14, 0.16)
    lathe(gold, (0, 0, 20.4), [(2.05, 0), (2.3, 0.15), (2.3, 0.9), (2.0, 1.05)], 24, 0.78)
    for k in range(9):
        angle = (k - 4) * 0.36
        out = Vector((math.sin(angle), -math.cos(angle) * 0.8, 0))
        dragon.plate(gold, out * 2.1 + Vector((0, 0, 20.6)), (out.x * 0.35, out.y * 0.35, -1), out, 3.6, 1.7, 0.3, 0.2)
    lathe(gold, (0, 0, 21.2), [(1.85, 0), (2.05, 1.4), (2.6, 3.4), (2.75, 4.8), (2.3, 6.0), (1.1, 6.6), (0.8, 6.8)], 24, 0.72)
    for side in (-1, 1):
        dragon.ball(gold, (side * 1.05, -1.55, 25.0), 1.05, 14, 8, (1, 0.7, 1))
    lathe(ivory, (0, 0, 27.6), [(0.8, 0), (0.7, 1.6)], 12)
    # head, helmet with wings, hair
    dragon.ball(ivory, (0, -0.15, 30.2), 1.35, 16, 10, (0.86, 1.0, 1.15))
    lathe(gold, (0, 0.05, 30.5), [(1.42, -0.15), (1.45, 0.35), (1.3, 1.0), (0.9, 1.6), (0.35, 1.95), (0.05, 2.7)], 20, 1.08)
    dragon.tube(gold, [(0, -1.55, 31.0), (0, -1.62, 30.2), (0, -1.5, 29.6)], [0.2, 0.14, 0.05], 6)
    for side in (-1, 1):
        dragon.tube(gold, [(side * 1.15, -0.75, 30.7), (side * 1.1, -0.85, 29.7), (side * 0.75, -1.0, 28.9)],
                    [(0.3, 0.3), (0.26, 0.26), 0.06], 6)
        for k in range(4):
            root = Vector((side * 1.3, 0.1 + 0.1 * k, 30.9 + 0.12 * k))
            feather(gold, root, root + Vector((side * (0.9 - 0.1 * k), 1.2 - 0.2 * k, 2.0 + 0.55 * k)), 0.6, (side, -0.5, 0), 0.15, 0.06)
        braid = smooth([(side * 1.0, 0.3, 29.6), (side * 1.55, -0.8, 27.6), (side * 1.4, -1.95, 25.6), (side * 1.2, -2.0, 22.8)], 5)
        dragon.tube(gold, braid, [0.34 + 0.09 * (i % 2) for i in range(len(braid) - 1)] + [0.1], 7)
        # shoulder plates
        for k in range(3):
            dragon.plate(gold, (side * (2.3 + 0.35 * k), 0, 27.1 - 0.55 * k), (side, 0, -0.75), (side * 0.5, 0, 1), 1.9, 2.7, 0.25, 0.2)
        # wings, higher than she is
        wing(model, "gold", (side * 1.5, 1.5, 24.5), side, 19, 11.5, 3.4,
             [(16, 0.62, 0.088), (13, 0.43, 0.092), (11, 0.26, 0.085)])
    # right arm (her right is -X) with the spear, planted in front of her side
    grip = Vector((-4.4, -2.6, 23.4))
    dragon.tube(ivory, [(-2.9, 0, 26.3), (-4.2, -0.4, 24.0), (-4.5, -1.3, 22.9)], [0.85, 0.72, 0.62], 10)
    dragon.tube(gold, [(-4.5, -1.1, 22.8), (-4.45, -2.0, 23.2), grip], [0.72, 0.62, 0.5], 10)
    dragon.ball(ivory, grip, 0.55, 10, 7)
    dragon.tube(steel, [(-4.4, -2.9, 5.6), (-4.4, -2.7, 22), (-4.4, -2.6, 35)], [0.22, 0.24, 0.2], 8)
    dragon.blade(gold, [(-4.4, -2.6, 34.6), (-5.3, -2.6, 36.2), (-4.4, -2.6, 40), (-3.5, -2.6, 36.2)], 0.7, (0, 1, 0))
    dragon.ball(model["glow"], (-4.4, -2.6, 34.7), 0.45, 10, 6)
    # left arm behind the shield, which stands on the plinth
    dragon.tube(ivory, [(2.9, 0, 26.3), (4.1, -0.7, 23.6), (4.0, -2.2, 21.4)], [0.85, 0.72, 0.6], 10)
    middle, radius = Vector((3.9, -3.6, 16.6)), 5.0
    for material, profile in (("enamel", [(0, -0.75), (2.0, -0.6), (4.3, -0.1)]),
                              ("gold", [(4.2, -0.05), (4.25, -0.45), (4.9, -0.35), (5.0, 0.1), (4.4, 0.35), (0, 0.3)]),
                              ("gold", [(0, -1.55), (0.7, -1.45), (1.15, -1.0), (1.3, -0.6)])):
        places, faces, sides = [], [], 32
        for r, depth in profile:
            places += [middle + Vector((math.sin(k / sides * TAU) * max(r, 0.01), depth, math.cos(k / sides * TAU) * max(r, 0.01)))
                       for k in range(sides)]
        for i in range(len(profile) - 1):
            for k in range(sides):
                a, b = i * sides + k, i * sides + (k + 1) % sides
                faces.append([a, b, b + sides, a + sides])
        model[material].add(places, faces)
    for k in range(6):
        angle = k / 6 * TAU
        way = Vector((math.sin(angle), 0, math.cos(angle)))
        feather(gold, middle + way * 1.3 + Vector((0, -0.75, 0)), middle + way * 4.0 + Vector((0, -0.35, 0)), 0.9, (0, -1, 0), 0, 0.12)
    assert radius < 5.6 + 6
    return model


def preview(path):
    import bpy

    bpy.ops.wm.read_factory_settings(use_empty=True)
    colors = {"gold": (0.95, 0.60, 0.18, 1), "ivory": (0.8, 0.72, 0.6, 1), "steel": (0.3, 0.24, 0.2, 1),
              "enamel": (0.4, 0.02, 0.03, 1), "glow": (1, 0.8, 0.4, 1)}
    for name, x, scale in (("valkyrie", -9, 1.0), ("swan", 17, 3.0)):
        bpy.ops.import_scene.gltf(filepath=str(FOLDER / f"{name}.glb"))
        for item in bpy.context.selected_objects:
            item.location, item.scale = (x, 0, 0), (scale,) * 3
            material = bpy.data.materials.new(item.name)
            material.use_nodes = True
            shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            kind = item.name.split(".")[0]
            shader.inputs["Base Color"].default_value = colors[kind]
            shader.inputs["Metallic"].default_value = 0.9 if kind in ("gold", "steel") else 0
            shader.inputs["Roughness"].default_value = 0.35
            item.data.materials.clear()
            item.data.materials.append(material)
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.location = (16, -92, 14)
    camera.rotation_euler = (Vector((3, 0, 20)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(camera)
    for turn, energy in (((0.9, 0.3, 0.5), 5), ((1.2, -0.5, -0.9), 2)):
        sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        sun.data.energy, sun.rotation_euler = energy, turn
        bpy.context.collection.objects.link(sun)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.36, 0.32, 1)
    scene.camera, scene.render.engine, scene.cycles.samples = camera, "CYCLES", 16
    scene.render.resolution_x, scene.render.resolution_y = 1200, 900
    scene.render.filepath = str(Path(path).resolve())
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    dragon.export_to(FOLDER / "swan.glb", swan())
    dragon.export_to(FOLDER / "valkyrie.glb", valkyrie())
    if "--" in sys.argv:
        preview(sys.argv[sys.argv.index("--") + 1])
