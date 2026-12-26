"""Stage 3: materials, LODs, collision, sockets, export.  blender -b -P assemble.py -- <work_dir> <asset_dir>"""
import bpy, sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import geometry as g
from mathutils import Vector
W, A = sys.argv[sys.argv.index('--')+1:][:2]; A = os.path.abspath(A); D = bpy.data
bpy.ops.wm.open_mainfile(filepath=f'{W}/stage1.blend'); sc = bpy.context.scene
body, glass = D.objects['Glider_01_Body'], D.objects['Glider_01_Canopy']
PIV = Vector((0, .55, .45))                       # approximate centre of mass becomes the origin
# hulls for collision before the part data is dropped
part = np.empty(len(body.data.polygons), np.float32); body.data.attributes['part'].data.foreach_get('value', part); part = np.round(part).astype(int)
co = np.array([v.co for v in body.data.vertices]); fv = [np.array(p.vertices) for p in body.data.polygons]
inv = {v: k for k, v in g.PARTS.items()}
def verts(names, cond=lambda p: True):
    ids = {i for f, p in zip(fv, part) if inv[p] in names for i in f}; return [tuple(co[i]) for i in ids if cond(co[i])]
import bmesh
root = D.objects.new('Glider_01', None); root.empty_display_size = .5; sc.collection.objects.link(root)
cc = D.collections.new('Collision'); sc.collection.children.link(cc); cols = []
for i, pts in enumerate([verts({'hull', 'belly', 'frame', 'tail'}) + [tuple(v.co) for v in glass.data.vertices],
                         verts({'nacelle', 'nozzle'}, lambda c: c[0] > .8), verts({'nacelle', 'nozzle'}, lambda c: c[0] < -.8),
                         verts({'wing', 'spoiler'}, lambda c: c[2] < .8)]):
    P = np.array(pts); dirs = np.array([[math.cos(a)*math.cos(b), math.sin(a)*math.cos(b), math.sin(b)] for b in np.radians([-90, -50, -15, 15, 50, 90]) for a in np.linspace(0, 2*math.pi, 12, False)])
    P = P[np.unique((P @ dirs.T).argmax(0))]; bm = bmesh.new(); [bm.verts.new(p-np.array(PIV)) for p in P]
    r = bmesh.ops.convex_hull(bm, input=bm.verts); bmesh.ops.delete(bm, geom=list({e for e in r['geom_interior']+r['geom_unused'] if isinstance(e, bmesh.types.BMVert)}), context='VERTS')
    me = D.meshes.new(f'UCX_Glider_01_{i:02d}'); bm.to_mesh(me); bm.free(); o = D.objects.new(me.name, me); cc.objects.link(o); o.display_type = 'WIRE'; o.hide_render = True; cols.append(o)
for o in (body, glass):
    o.data.transform(__import__('mathutils').Matrix.Translation(-PIV)); o.parent = root
    for n in ('flow', 'part'):
        if n in o.data.attributes: o.data.attributes.remove(o.data.attributes[n])
# --- materials
T = f'{A}/textures'
def img(n, data): i = D.images.load(f'{T}/glider_01_{n}.png'); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i
m = D.materials.new('M_Glider_01'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; m.use_backface_culling = True
def tex(n, data, y): t = nt.nodes.new('ShaderNodeTexImage'); t.image = img(n, data); t.location = (-700, y); return t
L = nt.links.new; L(tex('basecolor', 0, 400).outputs[0], b.inputs['Base Color']); orm = tex('orm', 1, 100)
sp = nt.nodes.new('ShaderNodeSeparateColor'); sp.location = (-350, 100); L(orm.outputs[0], sp.inputs[0]); L(sp.outputs[1], b.inputs['Roughness']); L(sp.outputs[2], b.inputs['Metallic'])
nm = nt.nodes.new('ShaderNodeNormalMap'); nm.location = (-350, -200); L(tex('normal', 1, -200).outputs[0], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal'])
L(tex('emissive', 0, -500).outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.
grp = D.node_groups.new('glTF Material Output', 'ShaderNodeTree'); grp.interface.new_socket('Occlusion', in_out='INPUT', socket_type='NodeSocketFloat')
gn = nt.nodes.new('ShaderNodeGroup'); gn.node_tree = grp; gn.location = (0, -400); L(sp.outputs[0], gn.inputs[0])
gm = D.materials.new('M_Glider_01_Glass'); gm.use_nodes = True; q = gm.node_tree.nodes['Principled BSDF']; gm.surface_render_method = 'BLENDED'
for k, v_ in {'Base Color': (.012, .05, .075, 1), 'Alpha': .24, 'Roughness': .04, 'Metallic': 0.}.items(): q.inputs[k].default_value = v_
for o, mm in ((body, m), (glass, gm)): o.data.materials.clear(); o.data.materials.append(mm); o.data.polygons.foreach_set('material_index', [0]*len(o.data.polygons))
# --- sockets (glTF nodes): VFX / camera / hover-ray attachment points. Local -Y (glTF +Z) = thrust direction for jets, down for pads
socks = {'Socket_Jet_L': (1.32, -2.88, .435), 'Socket_Jet_R': (-1.32, -2.88, .435), 'Socket_Jet_C': (0, -2.66, .47),
         'Socket_Pad_Front': (0, 1.95, .058), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (1.32, .28, .096), 'Socket_Pad_FR': (-1.32, .28, .096),
         'Socket_Pad_RL': (1.32, -1.38, .082), 'Socket_Pad_RR': (-1.32, -1.38, .082), 'Socket_Pilot_Eye': (0, .02, .86)}
for n, (sx, sf, sz) in socks.items():
    e = D.objects.new(n, None); e.empty_display_type = 'SINGLE_ARROW' ; e.empty_display_size = .3; e.location = Vector((sx, -sf, sz))-PIV; e.parent = root; sc.collection.objects.link(e)
    e.rotation_euler = (0, 0, math.pi) if 'Jet' in n else ((math.pi/2, 0, 0) if 'Pad' in n else (0, 0, 0))
# --- LODs
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
lods = []
for i, r in ((1, .45), (2, .16)):
    c = D.collections.new(f'LOD{i}'); sc.collection.children.link(c); rt = D.objects.new(f'Glider_01_LOD{i}', None); c.objects.link(rt); pair = [rt]
    for src, rr in ((body, r), (glass, max(r, .3))):
        o = src.copy(); o.data = src.data.copy(); o.name = o.data.name = f'{src.name}_LOD{i}'; c.objects.link(o); o.parent = rt
        md = o.modifiers.new('d', 'DECIMATE'); md.ratio = rr; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='d'); pair.append(o)
    lods.append(pair); print(f'LOD{i} tris', sum(tris(o) for o in pair[1:]))
print('LOD0 tris', tris(body)+tris(glass), '| collision tris', [tris(o) for o in cols])
def export(objs, name, mats='EXPORT'):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in objs]
    bpy.ops.export_scene.gltf(filepath=f'{A}/{name}.glb', export_format='GLB', use_selection=True, export_yup=True, export_tangents=(mats == 'EXPORT'), export_materials=mats, export_animations=False, export_cameras=False, export_lights=False)
    print(name, round(os.path.getsize(f'{A}/{name}.glb')/1e6, 2), 'MB')
export([root, body, glass]+[o for o in D.objects if o.name.startswith('Socket_')], 'glider_01')
for i, p in enumerate(lods, 1): export(p, f'glider_01_lod{i}', 'PLACEHOLDER')
export(cols, 'glider_01_collision', 'NONE')
for i, p in enumerate(lods, 1): D.collections[f'LOD{i}'].hide_viewport = True; D.collections[f'LOD{i}'].hide_render = True
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=f'{A}/glider_01.blend'); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile()
