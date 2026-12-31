"""The fan in the mouth of Glory's Ascent's tube: three golden swan wings around a shield boss.

Usage: blender --background --python fan.py [-- preview.png]    (writes fan.glb next to this file)

Computed, with the helpers of Ember Caldera's dragon. Each object is named after its material: the game gives "gold",
"steel", "enamel", and "glow" their surfaces. Metres. It faces -Y here, which is +Z in glTF, and turns about that axis.
The first wing points down (-Z here), where the simulation (Fan.cs) begins to count.

A wing fills the wedge that the simulation blocks: WIDTH at the wall, and narrower towards the axis.
"""
import math
import sys
from pathlib import Path

from mathutils import Vector

FOLDER = Path(__file__).parent
sys.path.insert(0, str(FOLDER.parent / "ember_caldera"))
import dragon  # noqa: E402

dragon.TILE.clear()
dragon.TILE.update({"gold": 3.0, "steel": 3.0, "enamel": 3.0, "glow": 1.0})
TAU = math.tau

# as in GlorysAscent.cs
RADIUS = 24.0
WIDTH = 14.0
THICKNESS = 3.0

REACH = RADIUS - 0.35  # so that it doesn't touch the wall
HALF_ANGLE = WIDTH / RADIUS / 2
HUB = 4.2


def polar(angle, radius, depth=0.0):
    """A place in the fan's plane: the angle is counted from the first wing."""
    return Vector((math.sin(angle) * radius, depth, -math.cos(angle) * radius))


def feather(model, middle, half, start, end, depth, ridge, tip):
    """A long feather from the hub outwards, with a raised quill. It widens with the distance, as the wedge does."""
    rows = 14
    places, faces = [], []
    for row in range(rows + 1):
        t = row / rows
        for side in (-1, -0.5, 0, 0.5, 1):
            # a rounded tip: the edges end earlier than the middle
            radius = start + (end - tip * abs(side) ** 2.2 - start) * t
            angle = middle + half * side
            lift = ridge * (1 - abs(side)) * (1 - 0.55 * t)
            places.append(polar(angle, radius, depth - lift))
    n = 5
    under = len(places)
    places += [p + Vector((0, 0.24 + ridge * 0.5 * (1 - abs(k % n - 2) / 2), 0))
               for k, p in enumerate(places)]
    for row in range(rows):
        for k in range(n - 1):
            a = row * n + k
            faces.append([a, a + 1, a + n + 1, a + n])
            faces.append([under + a, under + a + n, under + a + n + 1, under + a + 1])
        for a, b in ((row * n, (row + 1) * n), (row * n + n - 1, (row + 1) * n + n - 1)):
            faces.append([a, b, under + b, under + a])
    for k in range(n - 1):
        faces.append([k, k + 1, under + k + 1, under + k])
        a = rows * n + k
        faces.append([a, a + 1, under + a + 1, under + a])
    model["gold"].add(places, faces)
    quill = [polar(middle, start + (end - start) * t, depth - ridge * (1 - 0.55 * t) - 0.05)
             for t in (k / 10 * 0.96 for k in range(11))]
    dragon.tube(model["glow"], quill, [0.17 - 0.012 * k for k in range(11)], 6)


def wing(model, turn):
    """Three layers of feathers, the shortest in front, on a dark spar. Its leading edge is the closer one."""
    layers = ((6, HUB * 0.6, REACH, 0.55, 0.32, 1.1), (5, HUB * 0.6, 17.2, 0.0, 0.3, 1.7), (4, HUB * 0.6, 10.8, -0.5, 0.28, 1.6))
    for count, start, end, depth, ridge, tip in layers:
        for k in range(count):
            share = (k + 0.5) / count * 2 - 1
            half = HALF_ANGLE / count
            pitch = -0.42 * share  # turned like a propeller's blade
            feather(model, turn + HALF_ANGLE * share * (1 - 0.02 * k), half * 1.0, start, end, depth + pitch, ridge, tip)
    for side in (-1, 1):  # rods along both edges, which are what one has to stay clear of
        rod = [polar(turn + side * (HALF_ANGLE - 0.008), r, 0.5 - 0.42 * side) for r in (HUB * 0.8, 10, 16, REACH - 1.2)]
        dragon.tube(model["steel"], rod, [0.3, 0.26, 0.22, 0.16], 8)


def disc(model, material, profile, sides=72):
    """Turns a profile of (radius, depth) around the axis. Negative depths are in front."""
    places, faces = [], []
    for radius, depth in profile:
        places += [polar(k / sides * TAU, max(radius, 0.001), depth) for k in range(sides)]
    for i in range(len(profile) - 1):
        for k in range(sides):
            a, b = i * sides + k, i * sides + (k + 1) % sides
            faces.append([a, b, b + sides, a + sides])
    model[material].add(places, faces)


def ring(model, material, radius, depth, thickness):
    # tube() would leave a twist where the ends meet
    disc(model, material, [(radius + math.cos(a) * thickness, depth + math.sin(a) * thickness)
                           for a in (k / 10 * TAU for k in range(11))])


def valknut(model, size, depth):
    """Three triangles, linked with each other: Odin's knot."""
    for k in range(3):
        center = polar(math.pi + k * TAU / 3, size * 0.42)
        corners = [center + polar(math.pi + i * TAU / 3, size) for i in range(3)]
        for i in range(3):
            a, b = corners[i], corners[(i + 1) % 3]
            # one end of every side lies above the next triangle, and the other below it
            path = [a.lerp(b, t) + Vector((0, depth - 0.12 * math.cos(t * math.pi), 0)) for t in (0, 0.25, 0.5, 0.75, 1)]
            dragon.tube(model["gold"], path, [0.17] * 5, 8)
            dragon.ball(model["gold"], path[0], 0.2, 10, 6)


def hub(model):
    """A round shield with rims, rivets, and the knot, and a plain cone behind it."""
    disc(model, "enamel", [(0, -1.5), (1.4, -1.46), (2.8, -1.3), (HUB, -1.0)])
    disc(model, "gold", [(HUB - 0.35, -1.0), (HUB - 0.3, -1.32), (HUB + 0.1, -1.32), (HUB + 0.35, -0.95), (HUB + 0.35, 0.7),
                         (2.6, 1.3), (0, 1.5)])
    ring(model, "glow", HUB - 0.55, -1.1, 0.11)
    ring(model, "gold", 3.05, -1.3, 0.13)
    for k in range(18):
        dragon.ball(model["gold"], polar(k / 18 * TAU, 3.4, -1.22), 0.16, 10, 6)
    valknut(model, 1.55, -1.62)


def fan():
    model = dragon.Model()
    for k in range(3):
        wing(model, k * TAU / 3)
    hub(model)
    return model


def check(model):
    """What is drawn has to be where the simulation has it, or gliders would hit nothing."""
    for name, part in model.parts.items():
        for place in part.places:
            radius = math.hypot(place.x, place.z)
            assert radius <= RADIUS, f"{name} reaches into the wall: {radius}"
            assert abs(place.y) <= THICKNESS / 2 + 0.5, f"{name} is too thick: {place.y}"
            if radius > HUB + 1:
                angle = math.atan2(place.x, -place.z)
                off = abs((angle + TAU / 6) % (TAU / 3) - TAU / 6) * radius
                assert off <= HALF_ANGLE * radius + 0.3, f"{name} is wider than its wedge: {off} at {radius}"


def preview(path):
    import bpy

    colors = {"gold": (0.9, 0.55, 0.14, 1), "steel": (0.25, 0.2, 0.16, 1), "enamel": (0.35, 0.02, 0.03, 1),
              "glow": (1, 0.8, 0.4, 1)}
    for item in bpy.context.collection.objects:
        material = item.data.materials[0]
        material.use_nodes = True
        shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        shader.inputs["Base Color"].default_value = colors[item.name]
        shader.inputs["Metallic"].default_value = 0 if item.name == "glow" else 0.8
        shader.inputs["Roughness"].default_value = 0.35
        if item.name == "glow":
            shader.inputs["Emission Color"].default_value = colors["glow"]
            shader.inputs["Emission Strength"].default_value = 3
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.location = (9, -62, -8)
    camera.rotation_euler = (Vector((0, 0, 0)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(camera)
    for turn in ((0.8, 0.3, 0.4), (1.3, -0.5, -0.7)):
        sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
        sun.data.energy = 4
        sun.rotation_euler = turn
        bpy.context.collection.objects.link(sun)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.22, 0.2, 1)
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.render.resolution_x = scene.render.resolution_y = 900
    scene.render.filepath = str(Path(path).resolve())
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    shape = fan()
    check(shape)
    dragon.export_to(FOLDER / "fan.glb", shape)
    if "--" in sys.argv:
        preview(sys.argv[sys.argv.index("--") + 1])
