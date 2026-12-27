"""Glider 08 - geometry: a truck of flat steel plates that wants to be a robot and a rocket. Two arms with claws, a bed with sails, grid fins, and a cluster of nozzles. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

SHARP_ANGLE = 15                                    # every plate has its edges; the nozzles have enough faces to stay round
NOSE, TAIL = 2.96, -2.40
PODX, PODZ, POD_F, POD_R = 1.06, .43, -2.22, .270   # the engines at the sides
ROCKETS = [(0, .445, .150), (.29, .300, .118), (-.29, .300, .118), (.29, .590, .118), (-.29, .590, .118)]       # x, z, radius
line = lambda *keys: (lambda f, k=sorted(keys): float(np.interp(f, [a for a, _ in k], [b for _, b in k])))

class Plates(Fuselage):
    """A hull with flat sides and hard edges. The canopy is a flat roof between two slanted windows."""
    def half(s, f):
        w, zc, wr, zr, H, zb, wb = (c(f) for c in (s.w, s.zc, s.wr, s.zr, s.H, s.zb, s.wb)); flat = 5; e = .012
        roof = wr*.62; go = lambda a, b, n: [(a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t) for t in np.linspace(0, 1, n+1)]
        pts = go((0, zr+H), (roof, zr+H), flat) + go((roof, zr+H), (wr, zr), K-flat)[1:] + go((wr, zr), (w, zc+e), SH)[1:] + go((w, zc-e), (wb, zb), LO) + go((wb, zb), (0, zb), BE)[1:]
        return [(x, f, z) for x, z in pts]

HULL = Plates(
    [NOSE,2.90,2.55,2.2,1.9,1.74,1.62,1.55,1.40,1.24,1.08,.92,.76,.6,.44,.30,.18,.02,-.14,-.30,-.42,-.50,-.58,-.68,-.95,-1.3,-1.65,-2.0,-2.30,TAIL], can_f=1.62, can_r=-0.42,
    w=line((NOSE,.47),(2.90,.50),(2.55,.60),(1.9,.66),(-1.9,.66),(TAIL,.60)),
    zc=line((NOSE,.395),(2.55,.40),(-.4,.46),(TAIL,.52)),
    wr=line((NOSE,.42),(2.90,.44),(2.55,.48),(1.62,.44),(.18,.44),(-.42,.46),(-.68,.52),(TAIL,.52)),
    zr=line((NOSE,.455),(2.90,.478),(1.62,.590),(.18,.650),(-.68,.705),(TAIL,.745)),
    H=line((NOSE,.006),(2.90,.012),(1.62,.020),(.18,.470),(-.42,.415),(-.58,.375),(-.68,.006),(TAIL,.006)),
    zb=line((NOSE,.265),(2.90,.235),(2.55,.13),(-1.9,.12),(TAIL,.20)),
    wb=line((NOSE,.36),(2.55,.44),(1.6,.48),(-1.9,.48),(TAIL,.44)),
)
GLASS = (.012, .018, .024, 1)
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (PODX, -2.50, PODZ, .82), 'Socket_Jet_R': (-PODX, -2.50, PODZ, .82), 'Socket_Jet_C': (0, -2.70, .445, 1.05),
           'Socket_Pad_Front': (0, 2.05, .058, .9), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (1.06, 1.02, .078, .78), 'Socket_Pad_FR': (-1.06, 1.02, .078, .78),
           'Socket_Pad_RL': (PODX, -1.30, .068, .85), 'Socket_Pad_RR': (-PODX, -1.30, .068, .85), 'Socket_Pilot_Eye': (0, .02, .86)}

def solid(B, loops, part, ends=None):
    """A convex body through loops of points. Every face looks away from the middle, whatever the order of the points."""
    mid = np.mean([(x, -f, z) for loop in loops for x, f, z in loop], 0)
    def face(points, part):
        v = [B.vert(p) for p in points]; q = np.array([B.v[i] for i in v]); n = np.cross(q[1]-q[0], q[2]-q[0])
        if np.linalg.norm(n) < 1e-9: n = np.cross(q[2]-q[0], q[-1]-q[0])
        c = q.mean(0); flip = n @ (c-mid) < 0; a, b = q[1]-q[0], q[-1]-q[0]
        w = max(np.linalg.norm(b), .02); B.face(v, part, flip, [(p[1], k/len(v), w) for k, p in enumerate(points)])
        for i in range(len(v)): B.seam(v[i-1], v[i])
    for one, two in zip(loops, loops[1:]):
        for j in range(len(one)): face([one[j-1], one[j], two[j], two[j-1]], part)
    face(loops[0], ends or part); face(loops[-1], ends or part)

def beam(B, a, b, size, end=None, part='nacelle', side=(1, 0, 0), chamfer=.22):
    """A bar from a to b with cut corners. size: along `side`, and across it."""
    a, b = np.array(a, float), np.array(b, float); t = b-a; t /= np.linalg.norm(t); u = np.array(side, float); u -= t*(u@t); u /= np.linalg.norm(u); v = np.cross(t, u)
    def loop(p, size, k=1.):
        X, Y = size[0]/2*k, size[1]/2*k; c = min(size)*chamfer
        return [tuple(p+u*x+v*y) for x, y in ((X-c, Y), (X, Y-c), (X, -Y+c), (X-c, -Y), (-X+c, -Y), (-X, -Y+c), (-X, Y-c), (-X+c, Y))]
    e = min(.018, np.linalg.norm(b-a)*.2); solid(B, [loop(a, size, .88), loop(a+t*e, size), loop(b-t*e, end or size), loop(b, end or size, .88)], part)

def joint(B, c, r, width, part='trim'):
    """A motor in a joint, with its axis from left to right."""
    x, f, z = c
    for w, k, p in ((width, 1., part), (width+.05, .62, 'spoiler'), (width+.075, .30, part)): B.tube([(x-w/2, f, z), (x+w/2, f, z)], r*k, p, 26)

def bell(B, c, R, wall):
    """A rocket's nozzle: open at the rear, with a pipe to the wall."""
    P = lambda *a: [(r*R, -o*R) for r, o in a]
    end = B.revolve(c, 'f', P((.40, -(wall-c[1])/R-.1), (.40, 0), (.55, .30), (.72, .70), (.87, 1.15), (.99, 1.70), (1.0, 1.76), (.95, 1.76), (.83, 1.15), (.67, .70), (.48, .30), (.30, .03), (0, .03)), 28,
                    ['nozzle']*7 + ['duct']*4 + ['engine_core'], flip=True)
    B.revolve(c, 'f', P((.62, .12), (.64, .16), (.64, .24), (.62, .28)), 28, 'trim', flip=True)

def gridfin(B, s, root, out, width, height, part):
    """A grid fin: air flows through it. root: x, f, z of the hinge; out: where it points in x, z."""
    o = np.array([s*out[0], -.10, out[1]], float); o /= np.linalg.norm(o); a = np.cross(o, [0, 1, 0]); a /= np.linalg.norm(a); n = np.cross(o, a); n /= np.linalg.norm(n)
    c0 = np.array([s*root[0], root[1], root[2]], float); at = lambda u, v: c0+o*(.07+u*height)+a*(v-.5)*width; D = .085
    bar = lambda p, q, t, d: beam(B, p, q, (t, d), part=part, side=np.cross(q-p, n), chamfer=.05)
    for p, q in ((at(0, 0), at(0, 1)), (at(1, .14), at(1, .86)), (at(0, 0), at(.86, 0)), (at(0, 1), at(.86, 1)), (at(.86, 0), at(1, .14)), (at(.86, 1), at(1, .86))): bar(p, q, .020, D)
    for k in range(1, 5): bar(at(k/5, .01), at(k/5, .99), .008, D*.8)
    for k in range(1, 5): bar(at(.01, k/5), at(.99 if 0 < k < 5 else .86, k/5), .008, D*.8)
    B.tube([tuple(c0-o*.06), tuple(c0+o*.075)], .040, 'spoiler', 26)
    beam(B, c0+o*.055-a*width*.30, c0+o*.055+a*width*.30, (.05, .10), part='trim', side=o)

def pod(B, s):
    def ring(f, a, t, b, c, df=0.):
        pts = [(0, t), (-(a-c), t), (-a, t-c), (-a, -b+c), (-(a-c), -b), (a-c, -b), (a, -b+c), (a, t-c), (a-c, t), (0, t)]; row = []
        for (x0, z0), (x1, z1) in zip(pts, pts[1:]): row += [(x0+(x1-x0)*k/4, z0+(z1-z0)*k/4) for k in range(4)]
        return [(s*(PODX+x), f+df*(z+b)/(t+b), PODZ+z) for x, z in row]
    fl = s > 0; keys = [(.30,.20,.10,.20,.05,-.24), (.16,.235,.19,.235,.07,-.16), (-.25,.275,.275,.275,.09,0), (-1.0,.295,.285,.285,.10,0), (-1.75,.295,.285,.285,.10,0), (POD_F,.275,.27,.27,.11,0)]
    B.grid([ring(*k) for k in keys], 'nacelle', closed=True, flip=fl, seam_cols=(0,))
    m = keys[0]; lip = B.grid([ring(*m), ring(m[0], .17, .075, .17, .045, m[5]), ring(m[0]-.10, .165, .07, .165, .045, m[5]), ring(m[0]-.45, .12, .05, .12, .03, 0)], lambda i, j: 'trim' if i < 1 else 'intake', closed=True, flip=not fl, seam_cols=(0,), seam_rows=(1,))
    B.cap(lip[-1], 'intake', not fl)
    last = ring(*keys[-1]); hole = [(s*PODX+POD_R*.9*math.cos(q), POD_F, PODZ+POD_R*.9*math.sin(q)) for q in (math.atan2(z-PODZ, x-s*PODX) for x, _, z in last)]
    B.grid([last, hole], 'tail', closed=True, flip=fl); jet(B, (s*PODX, POD_F, PODZ), POD_R, seg=28, vanes=8)
    pad(B, (s*PODX, -1.30, .120), .245)

def arm(B, s):
    """Shoulder, elbow, and a claw that points forwards. The elbow stands on a pad."""
    P = lambda x, f, z: (s*x, f, z); elbow, wrist = (1.06, 1.02, .52), (.98, 2.02, .40)
    joint(B, P(.72, .70, .43), .155, .16); beam(B, P(.80, .70, .43), P(1.00, .98, .52), (.17, .15), (.14, .13), 'nacelle', (0, 0, 1))
    joint(B, P(*elbow), .135, .20)
    beam(B, P(1.06, 1.02, .46), P(1.06, 1.02, .165), (.20, .17), (.26, .26), 'nacelle'); pad(B, P(1.06, 1.02, .130), .215)
    B.revolve(P(1.06, 1.02, .200), 'z', [(0, .014), (.17, .014), (.215, 0)], 30, 'pad', flip=True)
    beam(B, P(1.055, 1.10, .515), P(1.00, 1.78, .43), (.205, .19), (.15, .14), 'nacelle'); beam(B, P(1.05, 1.22, .605), P(1.01, 1.66, .53), (.11, .05), (.08, .04), 'trim')
    joint(B, P(*wrist), .078, .15); beam(B, P(1.00, 1.76, .432), P(*wrist), (.10, .10), part='spoiler')
    beam(B, P(.975, 2.04, .395), P(.965, 2.20, .375), (.17, .13), (.19, .14), 'trim')
    for dx, dz, up in ((-.062, .045, 1), (.062, .045, 1), (0, -.050, -1)):            # two fingers above, and a thumb
        a, b, c = (.965+dx, 2.18, .375+dz), (.965+dx*1.35, 2.38, .375+dz+.055*up), (.965+dx*1.0, 2.60, .375+dz*.35)
        beam(B, P(*a), P(*b), (.050, .050), (.044, .044), 'nacelle'); beam(B, P(*b), P(*c), (.044, .044), (.016, .014), 'trim'); joint(B, P(*b), .032, .054, 'spoiler')
    # hydraulics
    B.tube([P(.64, 1.42, .33), P(.80, 1.52, .37)], .034, 'trim', 26); B.tube([P(.79, 1.515, .368), P(.96, 1.62, .415)], .018, 'spoiler', 26)
    for dz in (0, .05): B.tube([P(.66, .92, .50+dz), P(.80, 1.02, .60+dz), P(.95, 1.16, .60+dz*.6), P(1.0, 1.32, .56)], .012, 'pad', 8)

def crack(B, s, f0, t0, reach):
    """The side window after a test in front of an audience. f0, t0: where the ball hit it, t from the roof (0) to the hull (1)."""
    def at(f, t):
        wr, zr, H = HULL.wr(f), HULL.zr(f), HULL.H(f); return (s*(wr*(.62+.38*t)+.006), f, zr+H*(1-t)+.004)
    rnd = np.random.RandomState(5); tall = HULL.H(f0)*1.05; rays = []
    for k in range(11):
        q = 2*math.pi*(k+.7*rnd.rand())/11; far = reach*(.55+.6*rnd.rand()); path = []
        for d in (.05, .35, .7, 1):
            bend = q+(rnd.rand()-.5)*.35; path.append((f0+far*d*math.cos(bend), min(.93, max(.07, t0+far*d*math.sin(bend)/tall))))
        rays.append(path)
        for a, b, w in zip(path, path[1:], (.007, .005, .003)): beam(B, at(*a), at(*b), (w, .002), part='fan', side=(0, .3, 1))
    for i in (1, 2):                                # shards: rings with gaps
        for k in range(11):
            if rnd.rand() < (.95 if i == 1 else .6): beam(B, at(*rays[k-1][i]), at(*rays[k][i]), (.0045, .002), part='fan', side=(0, .3, 1))

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    crack(B, 1, .22, .52, .24)
    # visor: a broken line of light. The segments were not aligned, and nobody checked
    f0 = NOSE+.012
    for x0, z0, x1, z1 in ((.015, .352, .215, .366), (.225, .372, .425, .386)):
        for s in (1, -1):
            d = -.007 if s < 0 and x0 > .1 else 0
            beam(B, (s*x0, f0, z0+d), (s*x1, f0-.004, z1+d), (.026, .040), part='lens', side=(0, 0, 1), chamfer=.1)
    solid(B, [[(-.44, NOSE-.02, .402), (.44, NOSE-.02, .402), (.47, NOSE-.10, .43), (-.47, NOSE-.10, .43)], [(-.43, NOSE+.05, .400), (.43, NOSE+.05, .400), (.43, NOSE+.055, .425), (-.43, NOSE+.055, .425)]], 'hull')       # a brow
    solid(B, [[(-.38, NOSE-.10, .22), (.38, NOSE-.10, .22), (.42, NOSE-.02, .325), (-.42, NOSE-.02, .325)], [(-.33, NOSE+.09, .245), (.33, NOSE+.09, .245), (.38, NOSE+.06, .315), (-.38, NOSE+.06, .315)]], 'trim')       # a chin
    for x in (-.22, .22): beam(B, (x, NOSE+.02, .265), (x, NOSE+.16, .275), (.05, .035), part='spoiler')      # hooks, for being towed
    for s in (1, -1):
        # sails: from the roof down to the end of the bed
        solid(B, [[(s*.302, -.52, 1.075), (s*.505, -.52, .690), (s*.515, TAIL+.02, .735), (s*.495, TAIL+.02, .815)], [(s*.262, -.52, 1.075), (s*.450, -.52, .690), (s*.470, TAIL+.02, .735), (s*.455, TAIL+.02, .815)]], 'hull')
        # tanks in the bed, for the hop that was promised years ago
        B.tube([(s*.165, f, .865) for f in (-.92, -.96, -1.03, -1.12, -1.78, -1.87, -1.94, -1.98)], [.050, .092, .122, .132, .132, .122, .092, .050], 'fan', 26)
        for f in (-1.18, -1.72): beam(B, (s*.02, f, .80), (s*.31, f, .80), (.05, .19), part='trim', side=(0, 1, 0))
        B.tube([(s*.165, -.94, .865), (s*.165, -.84, .865), (s*.165, -.78, .80), (s*.165, -.76, .72)], .020, 'spoiler', 26)
        # exhaust stacks. It is electric
        x = .615; B.tube([(s*x, -.74, z) for z in (.60, 1.22)], .048, 'spoiler', 26); B.tube([(s*x, -.74, z) for z in (.70, .72, 1.06, 1.08)], [.050, .070, .070, .050], 'trim', 26)
        B.tube([(s*x, -.74, 1.20), (s*x, -.75, 1.26), (s*x, -.79, 1.32), (s*x, -.84, 1.345)], [.048, .049, .051, .054], 'spoiler', 26); beam(B, (s*.50, -.74, .88), (s*x, -.74, .88), (.03, .05), part='trim', side=(0, 1, 0))
        # struts between the hull and the pods
        for f, w in ((-.35, .22), (-1.75, .26)): beam(B, (s*.60, f+.05, .45), (s*.84, f, .43), (w, .12), (w*.8, .10), 'wing', (0, 1, 0)); B.tube([(s*.62, f-.22, .30), (s*.82, f-.12, .36)], .026, 'spoiler', 26)
        B.blade([((s*x, -.02-.35*t, .47), (s*x, -2.02, .47), .055, (0, 1)) for t, x in ((0, .62), (1, .82))], 'wing', n=5, side=s)
        pod(B, s); arm(B, s)
        gridfin(B, s, (1.24, -1.92, .69), (.55, 1), .46, .46, 'fin'); gridfin(B, s, (1.35, -1.92, .40), (1, .08), .40, .44, 'wing')
        # mirrors, because the law asks for them
        beam(B, (s*.45, 1.02, .66), (s*.60, .99, .71), (.03, .022), part='trim', side=(0, 1, 0)); beam(B, (s*.60, 1.02, .725), (s*.60, .94, .720), (.075, .085), part='hull')
    # rear: a step, and the cluster
    solid(B, [[(-.58, TAIL+.06, .70), (.58, TAIL+.06, .70), (.58, TAIL+.06, .76), (-.58, TAIL+.06, .76)], [(-.56, TAIL-.035, .715), (.56, TAIL-.035, .715), (.56, TAIL-.035, .755), (-.56, TAIL-.035, .755)]], 'trim')
    for x, z, r in ROCKETS: bell(B, (x, TAIL-.05-(.03 if x == 0 else 0), z), r, TAIL)
    # a winch on the roof, holding a row of lamps
    for k in range(-2, 3): beam(B, (k*.095, -.40, 1.112), (k*.095, -.325, 1.116), (.075, .058), part='trim'); beam(B, (k*.095, -.33, 1.116), (k*.095, -.317, 1.116), (.060, .044), part='lens')
    beam(B, (-.27, -.40, 1.085), (.27, -.40, 1.085), (.07, .035), part='spoiler', side=(0, 1, 0))
    pad(B, (0, 2.05, .110), .215); pad(B, (0, -.55, .110), .375, 36)
    return B, G
