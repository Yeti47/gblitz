"""Glider 01 - geometry. Builds the opaque body and the glass canopy as bpy mesh objects.

Design space: +x = the glider's LEFT (Blender front-view convention), f = forward, z = up (metres). Blender y = -f, so the nose points
to Blender -Y, which the glTF exporter turns into +Z (glTF "forward").
"""
import bpy, math
import numpy as np

# part ids -> looked up by the texture painter (paint.py)
PARTS = dict(hull=1, belly=2, wing=3, nacelle=4, fin=5, frame=6, tub=7, bulkhead=8, dash=9,
             screen=10, seat=11, yoke=12, nozzle=13, duct=14, engine_core=15, pad=16,
             pad_glow=17, intake=18, fan=19, spoiler=20, trim=21, pad_core=22, tail=23, lens=24)

NACX, NACZ = 1.32, 0.43
CAN_F, CAN_R = 1.62, -0.42          # canopy glass front / rear station

def curve(keys):
    """Smooth monotone interpolation through (f, value) keys."""
    k = sorted(keys); xs = np.array([a for a, _ in k], float); ys = np.array([b for _, b in k], float)
    h = np.diff(xs); d = np.diff(ys) / h; m = np.zeros_like(ys)
    for i in range(1, len(xs) - 1):
        if d[i-1] * d[i] > 0:
            w1, w2 = 2*h[i] + h[i-1], h[i] + 2*h[i-1]
            m[i] = (w1 + w2) / (w1/d[i-1] + w2/d[i])
    m[0], m[-1] = d[0], d[-1]
    def ev(x):
        x = min(max(x, xs[0]), xs[-1]); i = min(int(np.searchsorted(xs, x, 'right')) - 1, len(h) - 1)
        t = (x - xs[i]) / h[i]
        return float((2*t**3-3*t**2+1)*ys[i] + (t**3-2*t**2+t)*h[i]*m[i] + (-2*t**3+3*t**2)*ys[i+1] + (t**3-t**2)*h[i]*m[i+1])
    return ev

class Builder:
    def __init__(s):
        s.v, s.flow, s.faces, s.part, s.seams = [], [], [], [], set()      # flow is per face corner
    def vert(s, p):
        s.v.append((p[0], -p[1], p[2])); return len(s.v) - 1
    def face(s, idx, part, flip=False, flow=None):
        fl = flow or [(0, 0, 1)]*len(idx)
        keep = [n for n, i in enumerate(idx) if i != idx[n-1]]
        if len(keep) < 3: return
        if flip: keep = keep[::-1]
        s.faces.append([idx[n] for n in keep]); s.flow += [fl[n] for n in keep]; s.part.append(PARTS[part])
    def seam(s, a, b): s.seams.add((min(a, b), max(a, b)))
    def grid(s, rows, part, closed=False, flip=False, skip=None, us=None, seam_cols=(), seam_rows=()):
        """rows[i][j] = (x, f, z). part may be a callable(i, j)."""
        R = len(rows[0]); ids = []; Ls = []; n = R if closed else R - 1
        for i, row in enumerate(rows):
            L = sum(math.dist(row[j], row[j+1]) for j in range(R-1)) or 1e-6
            ids.append([s.vert(p) for p in row]); Ls.append(max(L, .02))
        fl = lambda i, j: (us[i] if us else rows[i][j % R][1], j/n, Ls[i])
        for i in range(len(rows)-1):
            for j in range(n):
                if skip and skip(i, j): continue
                k = (j+1) % R
                s.face([ids[i][j], ids[i][k], ids[i+1][k], ids[i+1][j]], part(i, j) if callable(part) else part, flip,
                       [fl(i, j), fl(i, j+1), fl(i+1, j+1), fl(i+1, j)])
            for c in seam_cols: s.seam(ids[i][c], ids[i+1][c])
        for r in seam_rows:
            for j in range(n): s.seam(ids[r][j], ids[r][(j+1) % R])
        return ids
    def cap(s, ring, part, flip=False):
        s.face(list(ring), part, flip)
        for a, b in zip(ring, list(ring[1:]) + [ring[0]]): s.seam(a, b)
    def revolve(s, centre, axis, profile, seg, parts, flip=False, squash=1.0):
        """profile: [(radius, offset along axis)]. axis 'f' or 'z'. v = angle fraction."""
        cx, cf, cz = centre; prev = None
        for i, (r, o) in enumerate(profile):
            if r < 1e-5:
                p = (cx, cf+o, cz) if axis == 'f' else (cx, cf, cz+o)
                ring = [s.vert(p)] * seg
            else:
                ring = []
                for j in range(seg):
                    a = 2*math.pi*j/seg; c, q = math.cos(a)*r, math.sin(a)*r
                    p = (cx+c, cf+o, cz+q*squash) if axis == 'f' else (cx+c, cf+q, cz+o)
                    ring.append(s.vert(p))
            if prev:
                part = parts[i-1] if isinstance(parts, (list, tuple)) else parts
                for j in range(seg):
                    k = (j+1) % seg
                    q = lambda i, a: (profile[i][1], a/seg, max(2*math.pi*profile[i][0], .02))
                    s.face([prev[j], prev[k], ring[k], ring[j]], part, flip, [q(i-1, j), q(i-1, j+1), q(i, j+1), q(i, j)])
                s.seam(prev[0], ring[0])
            prev = ring
        return prev
    def box(s, centre, size, part, bevel=.015, taper=(1, 1), rot=0., front_part=None):
        """Bevelled box; taper scales the top in x/f; rot tilts about x (top moves back when > 0)."""
        sx, sf, sz = (d/2 for d in size); b = min(bevel, sx*min(1, taper[0])*.45, sf*min(1, taper[1])*.45, sz*.5); rows = []
        for z, ins in ((-sz, b), (-sz+b, 0), (sz-b, 0), (sz, b)):
            t = (z+sz)/(2*sz); tx, tf = 1+(taper[0]-1)*t, 1+(taper[1]-1)*t
            X, F = sx*tx-ins, sf*tf-ins; c = b*.8; row = []
            for x, f in ((X, -F+c), (X, F-c), (X-c, F), (-X+c, F), (-X, F-c), (-X, -F+c), (-X+c, -F), (X-c, -F)):
                ff, zz = f*math.cos(rot)-z*math.sin(rot), f*math.sin(rot)+z*math.cos(rot)
                row.append((centre[0]+x, centre[1]+ff, centre[2]+zz))
            rows.append(row)
        ids = s.grid(rows, (lambda i, j: front_part if (front_part and i == 1 and j == 6) else part), closed=True, flip=True, seam_cols=(0,))
        s.cap(ids[0], part, False); s.cap(ids[-1], part, True)
    def tube(s, pts, r, part, seg=8):
        rows = []; pts = [np.array(p, float) for p in pts]
        for i, p in enumerate(pts):
            t = pts[min(i+1, len(pts)-1)] - pts[max(i-1, 0)]; t /= np.linalg.norm(t)
            up = np.array([0, 0, 1.]) if abs(t[2]) < .9 else np.array([0, 1., 0])
            a = np.cross(t, up); a /= np.linalg.norm(a); b = np.cross(t, a)
            rr = r[i] if isinstance(r, (list, tuple)) else r
            rows.append([tuple(p + rr*(math.cos(q)*a + math.sin(q)*b)) for q in np.linspace(0, 2*math.pi, seg, endpoint=False)])
        ids = s.grid(rows, part, closed=True, seam_cols=(0,), flip=True)
        s.cap(ids[0], part, False); s.cap(ids[-1], part, True)
    def blade(s, sections, part, n=7, te=.12, side=1, cap_root=False, up=None):
        """Aerofoil loft. sections: (le(x,f,z), te(x,f,z), thickness, normal(x,z))."""
        ts = [(1-math.cos(math.pi*i/(n-1)))/2 for i in range(n)]
        prof = lambda t: (2.6*math.sqrt(t)*(1-t)**.85*.55 + te*t)     # rounded nose, thin blunt tail
        rows = []
        for le, tr, th, nm in sections:
            le, tr = np.array(le, float), np.array(tr, float); nn = np.array([nm[0], 0, nm[1]], float); nn /= np.linalg.norm(nn)
            top = [le+(tr-le)*t + nn*prof(t)*th/2 for t in ts]; bot = [le+(tr-le)*t - nn*prof(t)*th/2 for t in ts[1:]][::-1]
            rows.append([tuple(p) for p in top+bot])
        ids = s.grid(rows, part, closed=True, flip=(side > 0), us=[i/(len(rows)-1) for i in range(len(rows))], seam_cols=(0, n-1, n))
        s.cap(ids[-1], part, side > 0)
        if cap_root: s.cap(ids[0], part, side < 0)

# ---------------------------------------------------------------- hull profile curves (over f)
H_w   = curve([(3.95,.05),(3.6,.13),(3.0,.24),(2.2,.36),(1.4,.47),(.5,.56),(-.6,.60),(-1.6,.56),(-2.45,.43)])
H_zc  = curve([(3.95,.255),(3.0,.30),(2.0,.355),(.5,.41),(-1,.45),(-2.45,.50)])
H_wr  = curve([(3.95,.018),(3.0,.07),(2.2,.105),(1.62,.13),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.315),(-2.45,.20)])
H_zr  = curve([(3.95,.285),(3.0,.385),(2.2,.475),(1.62,.54),(.7,.615),(-.4,.665),(-1.4,.67),(-2.45,.64)])
H_H   = curve([(3.95,.004),(3.0,.012),(2.0,.018),(1.62,.025),(1.3,.12),(.9,.255),(.45,.36),(0,.405),(-.42,.405),(-1.1,.32),(-1.8,.20),(-2.45,.12)])
H_zb  = curve([(3.95,.225),(3.2,.17),(2.5,.13),(2.0,.12),(-1.9,.12),(-2.45,.22)])
H_wb  = curve([(3.95,.025),(3.2,.10),(2.2,.25),(1.4,.33),(.3,.42),(-1.2,.46),(-2.45,.30)])
K, SH, LO, BE = 12, 5, 3, 2          # segments: blister, shoulder, lower side, belly (half section)
HALF = K + SH + 1 + LO + BE

def bez(a, c, b, n):
    return [tuple((1-t)**2*np.array(a) + 2*t*(1-t)*np.array(c) + t*t*np.array(b)) for t in np.linspace(0, 1, n+1)]

def hull_half(f):
    """Half section, top centre -> bottom centre, as (x, f, z)."""
    w, zc, wr, zr, H, zb, wb = (c(f) for c in (H_w, H_zc, H_wr, H_zr, H_H, H_zb, H_wb))
    pts = []
    for j in range(K+1):
        a = math.pi/2*j/K
        # bow the canopy's front edge forward so the opening reads as a teardrop, rake the rear arch
        warp = .16*math.exp(-((f-CAN_F)/.25)**2)*math.cos(a) - .10*math.exp(-((f-CAN_R)/.35)**2)*math.cos(a)
        pts.append((wr*math.sin(a), f+warp, zr+H*math.cos(a)))
    e = min(.022, w*.2)
    sh = bez((wr, zr), (wr+(w-wr)*.55, zr-(zr-zc)*.18), (w, zc+e), SH)
    lo = bez((w, zc-e), (w-(w-wb)*.15, zb+(zc-zb)*.25), (wb, zb), LO)
    pts += [(x, f, z) for x, z in sh[1:]] + [(x, f, z) for x, z in lo]
    pts += [(wb*(1-t), f, zb) for t in np.linspace(0, 1, BE+1)[1:]]
    return pts

def surf(px, f):
    """Hull top height at lateral offset px."""
    h = hull_half(f)[:K+SH+1]; return float(np.interp(px, [p[0] for p in h], [p[2] for p in h]))

STATIONS = [3.95,3.9,3.78,3.6,3.35,3.05,2.75,2.45,2.15,1.88,1.74,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
            -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.42,-2.45]
IF, IR = STATIONS.index(CAN_F), STATIONS.index(CAN_R)

def full(half):          # right half (top->bottom) + mirrored left half, closed ring starting at top centre
    return half + [(-x, f, z) for x, f, z in half[-2:0:-1]]

def build():
    B, G = Builder(), Builder()
    R = 2*HALF
    rings = [full(hull_half(f)) for f in STATIONS]
    top = lambda j: j < K or j >= R-K
    opening = lambda i, j: IF <= i < IR and top(j)
    def hull_part(i, j):
        jj = j if j < HALF else R-1-j
        return 'belly' if jj >= K+SH+1 else 'hull'
    ids = B.grid(rings, hull_part, closed=True, flip=False, skip=opening, seam_cols=(K+SH+1, R-K-SH-1))
    B.cap(ids[0], 'trim', True); B.cap(ids[-1], 'tail', False)

    # --- canopy: outer strip is an opaque frame with thickness, the rest is glass
    fr = [r[-K:] + r[:K+1] for r in rings[IF:IR+1]]     # left rim .. top .. right rim
    nI, nJ = len(fr), len(fr[0])
    is_frame = lambda i, j: j == 0 or j == nJ-2 or i == 0 or i == nI-2
    def offset(rows, d):
        out = []
        P = np.array(rows)
        for i in range(nI):
            o = []
            for j in range(nJ):
                du = P[min(i+1, nI-1), j]-P[max(i-1, 0), j]; dv = P[i, min(j+1, nJ-1)]-P[i, max(j-1, 0)]
                n = np.cross(dv, du); n /= np.linalg.norm(n)+1e-9
                if n[2] < 0: n = -n
                o.append(tuple(P[i, j]+n*d))
            out.append(o)
        return out
    outer, inner = offset(fr, .010), offset(fr, -.014)
    B.grid(outer, 'frame', flip=False, skip=lambda i, j: not is_frame(i, j))
    B.grid(inner, 'frame', flip=True, skip=lambda i, j: not is_frame(i, j))
    # frame edge walls (both around the glass and around the outside)
    def wall(path, flip):
        B.grid([[outer[i][j] for i, j in path], [inner[i][j] for i, j in path]], 'frame', flip=flip)
    loop = lambda a, b, c, d: [(a, j) for j in range(c, d)] + [(i, d) for i in range(a, b)] + [(b, j) for j in range(d, c, -1)] + [(i, c) for i in range(b, a-1, -1)]
    wall(loop(1, nI-2, 1, nJ-2), False); wall(loop(0, nI-1, 0, nJ-1), True)
    G.grid(offset(fr, .002), 'hull', flip=False, skip=is_frame)

    # --- cockpit tub (single sided, faces inwards), front wall, sealed rear bulkhead
    FLOOR = .215; tub = []; sts = STATIONS[IF:IR+1]
    rear = [p for p in inner[-1]]
    for i in range(nI):
        f = sts[i]; wr, zr = H_wr(f), H_zr(f)
        wf = max(min(wr-.07, .27), .05); half = [(wr, f, zr), (wr-.03, f, zr-.012), (wr-.045, f, zr-.05)]
        fl = FLOOR + max(0, (f-1.0))*.32
        half += [(wf+(wr-.045-wf)*.35, f, fl+.12), (wf, f, fl+.03), (wf-.03, f, fl), (0, f, fl)]
        tub.append(half + [(-x, y, z) for x, y, z in half[-2::-1]])
    ids = B.grid(tub, 'tub', flip=True)
    lower = [B.v[i] for i in ids[0]]
    B.cap([B.vert((x, -y, z)) for x, y, z in lower] + [B.vert(p) for p in inner[0][1:-1]], 'tub', False)
    lower = [B.v[i] for i in ids[-1]]
    ring = [B.vert((x, -y+.004, z)) for x, y, z in lower] + [B.vert((x, f+.004, z)) for x, f, z in rear[1:-1]]
    B.cap(ring, 'bulkhead', True)

    # bulkhead dressing: padded headrest fairing + panels, so the closed-off back reads as intentional
    zr = H_zr(CAN_R)
    B.box((0, CAN_R+.035, zr+.16), (.30, .10, .26), 'seat', .03, (.7, .8))
    for sx in (-1, 1): B.box((sx*.245, CAN_R+.02, zr+.03), (.10, .05, .20), 'dash', .012)
    # seat: base, bolsters, reclined back, headrest
    B.box((0, .16, .275), (.36, .52, .10), 'seat', .03, (1, .97), -.10)
    B.box((0, -.21, .52), (.35, .11, .56), 'seat', .035, (.82, .8), .30)
    for sx in (-1, 1):
        B.box((sx*.195, .14, .315), (.065, .50, .15), 'seat', .025, (.7, .95), -.10)
        B.box((sx*.185, -.165, .51), (.06, .17, .44), 'seat', .025, (.8, .7), .30)
    B.box((0, -.315, .84), (.20, .09, .15), 'seat', .03, (.85, .9), .22)
    # side consoles
    for sx in (-1, 1):
        B.box((sx*.285, .42, .50), (.075, .62, .10), 'dash', .015, (.9, 1), -.02)
        B.box((sx*.283, .50, .557), (.045, .16, .012), 'screen', .004)
        B.tube([(sx*.283, .26, .54), (sx*.283, .275, .60), (sx*.275, .28, .625)], [.010, .010, .017], 'yoke')
    # dashboard: hooded cowl with angled screens
    cowl = []
    for f, dz, dw in ((1.30,-.05,0), (1.12,.045,0), (.96,.085,0), (.90,.08,0), (.885,.06,0)):
        w = H_wr(f)-.035; zz = H_zr(f)
        cowl.append([(w*t, f, zz+dz*(1-abs(t)**3)-.012) for t in np.linspace(-1, 1, 11)])
    B.grid(cowl, 'dash', flip=False)
    w = H_wr(.885)-.04
    B.grid([cowl[-1], [(w*t, .93, .36) for t in np.linspace(-1, 1, 11)]], 'dash', flip=False)
    for x, sx in ((0, .19), (-.175, .11), (.175, .11)):
        B.box((x, .885, .575-abs(x)*.08), (sx, .022, .095 if x == 0 else .075), 'dash', .007, rot=-.22, front_part='screen')
    # yoke
    B.tube([(0, .92, .47), (0, .72, .515)], .018, 'yoke')
    B.box((0, .705, .52), (.10, .035, .06), 'yoke', .01, rot=-.2)
    for sx in (-1, 1):
        B.tube([(sx*.04, .705, .52), (sx*.10, .70, .515), (sx*.125, .69, .54), (sx*.12, .675, .60)], [.012, .012, .017, .015], 'yoke')

    # --- main wing / blended strake to the nacelles
    for s in (1, -1):
        secs = []
        for t in np.linspace(0, 1, 7):
            x = .37+(1.12-.37)*t
            secs.append(((s*x, 1.96-1.26*t**.62, .375+.035*t), (s*x, -2.15-.08*t, .43+.01*t), .23-.07*t, (0, 1)))
        B.blade(secs, 'wing', n=11, side=s)
        # nose canard + endplate
        cs = [((s*(.12+.93*t), 3.12-.80*t**.85, .285-.055*t+.03*t*t), (s*(.12+.93*t), 2.50-.36*t, .275-.055*t+.03*t*t), .062-.03*t, (0, 1)) for t in np.linspace(0, 1, 5)]
        B.blade(cs, 'wing', n=8, side=s)
        B.blade([((s*1.05, 2.46, .19), (s*1.05, 2.02, .17), .02, (1, 0)), ((s*1.055, 2.44, .27), (s*1.055, 1.98, .28), .028, (1, 0)),
                 ((s*1.09, 2.20, .385), (s*1.09, 1.90, .40), .016, (1, 0))], 'fin', n=6, side=-1, cap_root=True)
        # outer winglet with down-swept tip and blade endplate
        ws = [((s*(1.66+.62*t), -.15-1.22*t**.9, .46-.17*t), (s*(1.66+.62*t), -2.02-.30*t, .45-.17*t), .105-.055*t, (.27*s, 1)) for t in np.linspace(0, 1, 5)]
        B.blade(ws, 'wing', n=8, side=s)
        B.blade([((s*2.25, -1.45, .13), (s*2.25, -2.30, .10), .022, (1, 0)), ((s*2.285, -1.25, .28), (s*2.285, -2.42, .28), .045, (1, 0)),
                 ((s*2.33, -1.75, .50), (s*2.33, -2.50, .52), .022, (1, 0))], 'fin', n=7, side=-1, cap_root=True)
        # tail fin
        fs = [((s*(1.36+.27*t), -1.02-1.22*t**.92, .70+.72*t), (s*(1.36+.27*t), -2.42-.48*t, .66+.76*t), .10-.055*t, (1, -.36*s)) for t in np.linspace(0, 1, 6)]
        B.blade(fs, 'fin', n=9, side=-1)

    # --- rear wing between the fins (gently arched)
    rows = [((x, -2.28+.12*(1-(x/1.5)**2), 1.10+.13*(1-(x/1.5)**2)), (x, -2.72+.06*(1-(x/1.5)**2), 1.145+.13*(1-(x/1.5)**2)), .058, (0, 1)) for x in np.linspace(-1.5, 1.5, 15)]
    B.blade(rows, 'spoiler', n=8, side=1, cap_root=True)

    # --- engine nacelles
    N_a  = curve([(1.45,.235),(1.35,.265),(.9,.345),(.2,.415),(-.7,.45),(-1.6,.43),(-2.5,.375)])
    N_t  = curve([(1.45,.165),(1.35,.19),(.9,.265),(.2,.335),(-.7,.375),(-1.6,.375),(-2.5,.355)])
    N_b  = curve([(1.45,.165),(1.35,.185),(.9,.235),(.2,.27),(-.7,.285),(-1.6,.29),(-2.5,.345)])
    N_n  = curve([(1.45,3.0),(.2,3.2),(-1.3,2.9),(-2.5,2.02)])
    NS = 32
    def nring(f, s, scale=1., df=0.):
        a, t, b, n = N_a(f)*scale, N_t(f)*scale, N_b(f)*scale, N_n(f); row = []
        rk = math.exp(-((f-1.45)/.55)**2)
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q)
            nn = n if z < 0 else 2+(n-2)*.45
            x = a*math.copysign(abs(c)**(2/nn), c); z = (t if z > 0 else b)*math.copysign(abs(z)**(2/nn), z)
            # raked intake: top lip and outer edge sweep back
            row.append((s*(NACX+x), f+df+rk*(.95*z-.55*x), NACZ+z))
        return row
    NST = [1.45,1.42,1.34,1.2,1.0,.75,.45,.12,-.25,-.65,-1.05,-1.45,-1.8,-2.1,-2.35,-2.5]
    for s in (1, -1):
        fl = s > 0
        inner_col = NS//4 if s > 0 else NS//4       # column facing the fuselage, hidden by the wing
        ids = B.grid([nring(f, s) for f in NST] + [nring(-2.5, s, .985, -.012), nring(-2.5, s, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(inner_col,))
        lip = [nring(1.45, s, .93, .012), nring(1.45, s, .87, -.015), nring(1.36, s, .84, -.02), nring(1.05, s, .74, -.02), nring(.72, s, .66, -.02)]
        l0 = B.grid([nring(1.45, s)] + lip, lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(inner_col,), seam_rows=(2,))
        B.cap(l0[-1], 'intake', not fl)
        # intake spinner and stators
        fc = 1.07; B.revolve((s*NACX, fc, NACZ), 'f', [(.085,-.10), (.08,.02), (.055,.12), (.02,.18), (0,.19)], 14, 'fan')
        for k in range(11):
            a = 2*math.pi*k/11; ca, sa = math.cos(a), math.sin(a); pts = []
            for r in (.06, .165):
                for d in (-1, 1): pts.append((s*NACX+ca*r-sa*d*r*.17, fc-.03*d, NACZ+(sa*r+ca*d*r*.17)*.9))
            v = [B.vert(p) for p in pts]
            B.face([v[0], v[1], v[3], v[2]], 'fan'); w = [B.vert(p) for p in pts]; B.face([w[0], w[2], w[3], w[1]], 'fan')
        jet(B, (s*NACX, -2.5, NACZ+.005), .36)
        # pads under each nacelle
        pad(B, (s*NACX, .28, .148), .27); pad(B, (s*NACX, -1.38, .134), .31)
        # intake strake on the nacelle shoulder
        B.blade([((s*(NACX+.40), .55, .46), (s*(NACX+.42), -1.0, .47), .03, (0, 1)), ((s*(NACX+.515), -.05, .455), (s*(NACX+.52), -1.05, .465), .014, (0, 1))], 'fin', n=6, side=s)
    jet(B, (0, -2.44, .47), .205, seg=24, vanes=8)
    # belly pads: nose and centre
    pad(B, (0, 1.95, .110), .20); pad(B, (0, -.55, .110), .385, 36)
    # spine intake scoops, position-light lenses, pitot
    for s in (1, -1):
        rows = []                                               # teardrop scoop sitting on the shoulder
        for t in (0, .04, .15, .3, .5, .7, .88, 1):
            fs_, w, hh = -1.02-.95*t, .062*(1-t**1.7)+.006, .078*(1-t**1.4)+.002; xc = .435-.05*t
            rows.append([(s*(xc+w*math.cos(q)), fs_-.09*(1-t)**3*math.sin(q)*0, surf(xc+w*math.cos(q), fs_)-.012+(hh+.012)*math.sin(q)**.7) for q in np.linspace(0, math.pi, 11)])
        ids = B.grid(rows, 'nacelle', flip=s > 0)
        inn = [(s*(.435+.050*math.cos(q)), -1.024, surf(.435+.050*math.cos(q), -1.02)-.012+.078*math.sin(q)**.7) for q in np.linspace(0, math.pi, 11)]
        B.grid([rows[0], inn, [(px_, pf_-.035, pz_-.002) for px_, pf_, pz_ in inn]], lambda i, j: 'trim' if i == 0 else 'intake', flip=s < 0)
        B.cap([B.vert((px_, pf_-.035, pz_-.002)) for px_, pf_, pz_ in inn], 'intake', s < 0)
        B.box((s*.085, 3.32, surf(.085, 3.32)+.001), (.030, .20, .016), 'lens', .006, rot=.13)
    B.tube([(0, 3.90, .256), (0, 4.16, .250)], [.011, .004], 'trim', 6)
    return B, G

def jet(B, c, R, seg=32, vanes=12):
    """Rear-facing boost jet: shroud, petals, dark duct, plug and flame-holder. Unlit."""
    P = lambda *a: [(r*R, -o*R) for r, o in a]
    prof = P((.88,-.10),(1.0,-.03),(1.035,.02),(1.035,.12),(.985,.15),(.985,.22),(1.0,.25),(.93,.98),(.90,1.04),(.86,1.03),(.80,.70),(.765,.25),(.74,-.35),(.70,-.75))
    parts = ['trim']*5 + ['nozzle']*4 + ['duct']*4
    end = B.revolve(c, 'f', prof, seg, parts, flip=True)
    B.cap(end, 'engine_core', True)
    B.revolve(c, 'f', P((.33,-.76),(.36,-.45),(.33,-.05),(.22,.35),(.09,.62),(0,.66)), max(16, seg//2), 'engine_core', flip=True)
    for r in (.55,):                                             # flame-holder ring
        B.revolve(c, 'f', P((r+.022,-.36),(r+.022,-.24),(r-.022,-.24),(r-.022,-.36)), seg, 'nozzle', flip=True)
    for k in range(vanes):                                      # radial guide vanes
        a = 2*math.pi*(k+.5)/vanes; ca, sa = math.cos(a), math.sin(a); t = .014*R/.36
        for sg in (1, -1):
            v = [B.vert((c[0]+ca*r*R-sa*sg*t, c[1]+o*R, c[2]+sa*r*R+ca*sg*t)) for r, o in ((.33,.26),(.745,.22),(.73,.62),(.35,.62))]
            B.face(v, 'nozzle', sg > 0)
        v = [B.vert((c[0]+ca*r*R-sa*sg*t, c[1]+o*R, c[2]+sa*r*R+ca*sg*t)) for r, o, sg in ((.33,.26,1),(.745,.22,1),(.745,.22,-1),(.33,.26,-1))]
        B.face(v, 'nozzle', False)

def pad(B, c, R, seg=30):
    """Circular boost pad: housing, glow channel, stepped dish and hub, facing down."""
    prof = [(1.0,.07),(1.0,-.035),(.955,-.052),(.86,-.052),(.835,-.030),(.745,-.030),(.72,-.050),(.62,-.046),(.55,-.012),(.30,-.004),(.27,-.034),(.18,-.044),(0,-.046)]
    parts = ['pad']*4 + ['pad_glow'] + ['pad']*3 + ['pad_core'] + ['pad']*3
    B.revolve(c, 'z', [(r*R, z) for r, z in prof], seg, parts)

def to_object(b, name):
    me = bpy.data.meshes.new(name); me.from_pydata(b.v, [], b.faces); 
    a = me.attributes.new('flow', 'FLOAT_VECTOR', 'CORNER'); a.data.foreach_set('vector', np.array(b.flow, np.float32).ravel())
    p = me.attributes.new('part', 'FLOAT', 'FACE'); p.data.foreach_set('value', np.array(b.part, np.float32))
    seams = b.seams
    for e in me.edges:
        k = tuple(sorted(e.vertices)); e.use_seam = k in seams
    ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.to_mesh(me); bm.free(); return ob
