"""Re-imports the exported GLB (so previews show exactly what a game engine receives) and renders it.
blender -b -P preview.py -- <asset_dir> <out_dir> [view ...]"""
import bpy, os, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index('--')+1:]; A, OUT, sel = a[0], a[1], a[2:]
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=f'{A}/{os.path.basename(os.path.abspath(A))}.glb'); sc = bpy.context.scene
p = bpy.context.preferences.addons['cycles'].preferences; sc.render.engine = 'CYCLES'
for t in ('OPTIX', 'HIP', 'CUDA'):
    try:
        p.compute_device_type = t; p.get_devices()
        if any(x.type == t for x in p.devices): sc.cycles.device = 'GPU'; [setattr(x, 'use', x.type == t) for x in p.devices]; break
    except TypeError: pass
sc.cycles.samples = int(os.environ.get('SPP', 96)); sc.cycles.use_denoising = True; sc.cycles.transparent_max_bounces = 16
sc.render.resolution_x, sc.render.resolution_y = 1600, 1000; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - Medium High Contrast'
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; N = nt.nodes.new; bg = nt.nodes['Background']
tc, sx, rp = N('ShaderNodeTexCoord'), N('ShaderNodeSeparateXYZ'), N('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'], sx.inputs[0]); mr = N('ShaderNodeMapRange'); mr.inputs[1].default_value = -1; nt.links.new(sx.outputs[2], mr.inputs[0]); nt.links.new(mr.outputs[0], rp.inputs[0]); nt.links.new(rp.outputs[0], bg.inputs[0])
e = rp.color_ramp.elements; e[0].position = .3; e[0].color = (.10, .115, .14, 1); e[1].position = .95; e[1].color = (.75, .85, 1, 1); k = e.new(.52); k.color = (.32, .38, .46, 1); bg.inputs[1].default_value = .75
for loc, en, s in (((4, -5, 6), 650, 3), ((-6, 1, 4), 350, 4), ((0, 6, 3.5), 300, 3), ((0, -2, -5), 160, 5)):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = en; l.size = s; o = bpy.data.objects.new('l', l); o.location = loc; o.rotation_euler = (-Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
bpy.ops.mesh.primitive_plane_add(size=600, location=(0, 0, -.85)); fl = bpy.context.object; fm = bpy.data.materials.new('f'); fm.use_nodes = True; fb = fm.node_tree.nodes['Principled BSDF']; fb.inputs['Base Color'].default_value = (.16, .18, .21, 1); fb.inputs['Roughness'].default_value = .35; fl.data.materials.append(fm)
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = .02
V = {'front': ((4.9, -7.2, 2.5), (.15, -.75, -.1), 38), 'rear': ((3.0, 6.6, 2.0), (0, .2, 0), 38), 'under': ((4.3, -5.4, -4.6), (0, -.7, 0), 38), 'top': ((.01, -.45, 11), (0, -.45, 0), 42), 'side': ((11, -.75, .5), (0, -.75, .05), 45),
     'intake': ((2.3, -4.0, .5), (1.2, -1.2, 0), 50), 'pads': ((2.2, -1.2, -2.6), (.75, .2, -.3), 42), 'cockpit': ((.75, -1.75, 1.45), (0, -.35, .15), 38), 'jets': ((.9, 4.6, .55), (.35, 2.2, .05), 42), 'chase': ((0, 7.6, 2.1), (0, -1, .1), 40)}
for n in sel or V:
    loc, t, ln = V[n]; cam.location = loc; cam.data.lens = ln; cam.rotation_euler = (Vector(t)-Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); fl.hide_render = n in ('under', 'top', 'pads')
    sc.render.filepath = f'{OUT}/{n}.png'; bpy.ops.render.render(write_still=True)
