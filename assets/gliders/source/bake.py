"""Stage 1: geometry -> normals -> UV atlas -> bake geometric data maps (Cycles).
Run: blender -b -P bake.py -- <work_dir> <resolution> <glider_dir>"""
import bpy, sys, os, math, time
import numpy as np
WORK, RES, DIR = sys.argv[sys.argv.index('--')+1:][:3]; RES = int(RES); NAME = os.path.basename(os.path.abspath(DIR)).capitalize()
sys.path[:0] = [os.path.dirname(os.path.abspath(__file__)), f'{DIR}/source']
import geometry as g
os.makedirs(WORK, exist_ok=True); T = time.time()
def log(*a): print(f'[{time.time()-T:5.1f}s]', *a, flush=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
B, G = g.build(); body = g.to_object(B, f'{NAME}_Body'); glass = g.to_object(G, f'{NAME}_Canopy')

def cull_hidden(o, rays=(160, 900)):
    """Delete faces that no exterior viewpoint can see (wing roots inside nacelles etc.). What seems hidden is checked again
    with more rays: some faces deep in a cockpit or an engine are visible from a few directions only."""
    import bmesh
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(o.data); bvh = BVHTree.FromBMesh(bm); bm.faces.index_update()
    def directions(n):
        k = np.arange(n)+.5; ph, y = np.arccos(1-2*k/n), np.pi*(1+5**.5)*k
        return [Vector(d) for d in np.random.RandomState(1).permutation(np.stack([np.cos(y)*np.sin(ph), np.sin(y)*np.sin(ph), np.cos(ph)], 1))]
    def escapes(fc, p, d):
        hit, _, i, _ = bvh.ray_cast(p, d)
        if i == fc.index: hit = bvh.ray_cast(hit+d*1e-4, d)[0]       # a twisted face is folded, and can be in its own way
        return hit is None
    def is_hidden(fc, dirs):
        n, c = fc.normal, fc.calc_center_median()
        pts = [c] + [c.lerp(v.co, .93) for v in fc.verts] + [c.lerp((a.co+b.co)/2, .93) for a, b in ((e.verts[0], e.verts[1]) for e in fc.edges)]
        return not any(d.dot(n) > .02 and escapes(fc, q+n*2e-4, d) for q in pts for d in dirs)
    dead = list(bm.faces)
    for n in rays:
        dirs = directions(n); dead = [fc for fc in dead if is_hidden(fc, dirs)]
    log(f'culled {len(dead)} hidden faces of {len(bm.faces)}'); bmesh.ops.delete(bm, geom=dead, context='FACES'); bm.to_mesh(o.data); bm.free()
cull_hidden(body)

def only(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
for o in (body, glass):
    me = o.data; only(o)
    me.polygons.foreach_set('use_smooth', [True]*len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(getattr(g, 'SHARP_ANGLE', 38)))       # less for a glider made of flat plates
    m = o.modifiers.new('wn', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 60
    m = o.modifiers.new('tri', 'TRIANGULATE'); m.quad_method = 'BEAUTY'; m.keep_custom_normals = True
    for n in ('wn', 'tri'): bpy.ops.object.modifier_apply(modifier=n)
    me.uv_layers.new(name='UVMap')

# seams: designed seams + every hard edge of the body
only(body); me = body.data
sharp = np.zeros(len(me.edges), bool); a = me.attributes.get('sharp_edge')
if a: a.data.foreach_get('value', sharp)
seam = np.zeros(len(me.edges), bool); me.edges.foreach_get('use_seam', seam)
# relative texel density per part; seam wherever it changes
DENS = dict(duct=.5, intake=.45, engine_core=.6, tub=.6, belly=.8, fan=.5, frame=.8, dash=.9, hull=1.2, screen=1.5, nozzle=.9, bulkhead=.8)
inv = {v: k for k, v in g.PARTS.items()}; pa = np.empty(len(me.polygons), np.float32); me.attributes['part'].data.foreach_get('value', pa)
fd = np.array([DENS.get(inv[int(round(x))], 1.) for x in pa]); ef = {}
for pl in me.polygons:
    for ek in pl.edge_keys: ef.setdefault(ek, []).append(fd[pl.index])
seam |= np.array([len(set(ef.get(e.key, ()))) > 1 for e in me.edges])
me.edges.foreach_set('use_seam', seam | sharp)
for o in (body, glass):
    only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0.0)
    bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.average_islands_scale()
    if o is body:
        bpy.ops.object.mode_set(mode='OBJECT'); uvd = me.uv_layers[0].data
        for pl in me.polygons:
            for li in pl.loop_indices: uvd[li].uv = uvd[li].uv * float(fd[pl.index])
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(rotate=True, rotate_method='ANY', shape_method='CONCAVE', margin_method='FRACTION', margin=0.0022)
    bpy.ops.object.mode_set(mode='OBJECT')
# UV quality report
me.calc_loop_triangles(); n = len(me.loop_triangles)
L = np.empty(n*3, np.int32); me.loop_triangles.foreach_get('loops', L); V = np.empty(n*3, np.int32); me.loop_triangles.foreach_get('vertices', V)
uv = np.empty(len(me.loops)*2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[L].reshape(n, 3, 2)
co = np.empty(len(me.vertices)*3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)[V].reshape(n, 3, 3)
e1, e2 = uv[:, 1]-uv[:, 0], uv[:, 2]-uv[:, 0]; ua = (e1[:, 0]*e2[:, 1]-e1[:, 1]*e2[:, 0])/2
wa = np.linalg.norm(np.cross(co[:, 1]-co[:, 0], co[:, 2]-co[:, 0]), axis=1)/2; ok = wa > 1e-7
d = np.sqrt(np.abs(ua[ok])/wa[ok])*RES
log(f'tris {n} | UV fill {np.abs(ua).sum():.2f} | flipped {(ua[ok] < -1e-9).sum()} | texels/m median {np.median(d):.0f}, area-weighted 5-95% {np.percentile(np.repeat(d, np.maximum(1, (wa[ok]*2e4).astype(int))), [5, 95]).round()} | area {wa.sum():.1f} m2')
np.save(f'{WORK}/density.npy', np.median(d)); bpy.ops.wm.save_as_mainfile(filepath=f'{WORK}/stage1.blend')

# --- bakes
sc = bpy.context.scene; sc.render.engine = 'CYCLES'
p = bpy.context.preferences.addons['cycles'].preferences
for t in ('OPTIX', 'CUDA', 'HIP', 'ONEAPI', 'METAL'):
    try:
        p.compute_device_type = t; p.get_devices()
        if any(x.type == t for x in p.devices):
            for x in p.devices: x.use = x.type == t
            sc.cycles.device = 'GPU'; log('GPU', t); break
    except TypeError: pass
glass.hide_render = True
m = bpy.data.materials.new('bake'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new
out = N('ShaderNodeOutputMaterial'); em = N('ShaderNodeEmission'); geo = N('ShaderNodeNewGeometry'); img = N('ShaderNodeTexImage')
flow = N('ShaderNodeAttribute'); flow.attribute_name = 'flow'; part = N('ShaderNodeAttribute'); part.attribute_name = 'part'
edge = N('ShaderNodeAmbientOcclusion'); edge.inside = True; edge.samples = 16; edge.inputs['Distance'].default_value = .012
bev = N('ShaderNodeBevel'); bev.samples = 8; bev.inputs['Radius'].default_value = .008; bsdf = N('ShaderNodeBsdfPrincipled')
nt.links.new(bev.outputs[0], bsdf.inputs['Normal']); body.data.materials.clear(); body.data.materials.append(m)
nt.nodes.active = img; only(body); sc.render.bake.use_clear = True; sc.render.bake.margin_type = 'EXTEND'; sc.cycles.use_denoising = False
w = bpy.data.worlds.new('w'); sc.world = w; w.light_settings.distance = .9
def bake(name, kind, spp, src=None, margin=12):
    im = bpy.data.images.new(name, RES, RES, alpha=False, float_buffer=True, is_data=True); img.image = im
    nt.links.new((em if src else bsdf).outputs[0], out.inputs[0])
    if src: nt.links.new(src, em.inputs[0])
    sc.cycles.samples = spp; bpy.ops.object.bake(type=kind, margin=margin)
    a = np.empty(RES*RES*4, np.float32); im.pixels.foreach_get(a); a = a.reshape(RES, RES, 4)[..., :3]
    np.save(f'{WORK}/{name}.npy', a[..., 0] if name in ('part', 'ao', 'edge') else a); bpy.data.images.remove(im); log('baked', name)
bake('pos', 'EMIT', 1, geo.outputs['Position']); bake('nrm', 'EMIT', 1, geo.outputs['Normal'])
bake('flow', 'EMIT', 1, flow.outputs['Vector']); bake('part', 'EMIT', 1, part.outputs['Fac']); 
bake('ao', 'AO', 64); bake('edge', 'EMIT', 16, edge.outputs['AO']); bake('bevel', 'NORMAL', 24)
