"""Glider 11 - geometry: a tank from the department for human resources. Tracks that never touch the ground, two cannons, loudspeakers, and a blade that clears the way. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

SHARP_ANGLE = 20                                    # armour plates; everything round has enough faces to stay round
NOSE, TAIL = 2.42, -2.15
TRACK, HALF_TRACK = 1.11, .21                       # the middle of a track, and half its width
JETS, JET_R = (0, .46, -.46), .200
WHEELS = [1.35, .65, -.05, -.75, -1.45]             # where the road wheels are
GUN_X, GUN_Z = .62, .93
BLADE_F = 2.70                                      # everything in front of 2.4 m belongs to the blade
ENGINE_X = .84

HULL = Plates(
    [NOSE,2.36,2.15,1.95,1.75,1.62,1.55,1.42,1.30,1.15,1.0,.88,.76,.6,.44,.30,.18,.02,-.14,-.30,-.42,-.50,-.58,-.68,-1.0,-1.4,-1.8,-2.10,TAIL], can_f=1.62, can_r=-0.42,
    w=linear((NOSE,.70),(2.36,.73),(1.95,.78),(-2.10,.78),(TAIL,.75)),
    zc=linear((NOSE,.390),(1.62,.565),(.6,.635),(-2.10,.690),(TAIL,.675)),
    wr=linear((NOSE,.60),(2.36,.62),(1.95,.56),(1.62,.46),(.18,.46),(-.42,.47),(-.68,.60),(TAIL,.60)),
    zr=linear((NOSE,.410),(2.36,.430),(1.62,.600),(.6,.645),(-.42,.705),(-.68,.740),(-2.10,.740),(TAIL,.725)),
    H=linear((NOSE,.006),(1.75,.012),(1.62,.020),(1.0,.235),(.50,.400),(.18,.430),(-.42,.400),(-.58,.350),(-.68,.006),(TAIL,.006)),
    zb=linear((NOSE,.330),(2.36,.300),(1.95,.125),(-1.75,.120),(TAIL,.260)),
    wb=linear((NOSE,.64),(1.95,.72),(-2.10,.72),(TAIL,.69)),
)
GLASS = (.010, .022, .045, 1)
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (JETS[1], -2.55, .50, .62), 'Socket_Jet_R': (JETS[2], -2.55, .50, .62), 'Socket_Jet_C': (0, -2.55, .50, .62),
           'Socket_Pad_Front': (0, 1.72, .058, .85), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (TRACK, 1.05, .068, .82), 'Socket_Pad_FR': (-TRACK, 1.05, .068, .82),
           'Socket_Pad_RL': (TRACK, -1.15, .068, .82), 'Socket_Pad_RR': (-TRACK, -1.15, .068, .82), 'Socket_Pilot_Eye': (0, .02, .86)}

def track_line(n, inset=0.):
    """The way of a track around its wheels: n points (f, z), evenly spaced, each with the direction that faces away from the wheels."""
    pts = []
    for f, z, r in ((2.00, .465, .185), (WHEELS[0], .335, .160), (WHEELS[-1], .335, .160), (-2.02, .455, .185)):
        pts += [(f+(r-inset)*math.cos(q), z+(r-inset)*math.sin(q)) for q in np.linspace(0, 2*math.pi, 40, endpoint=False)]
    pts = sorted(pts); cross = lambda o, a, b: (a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0]); chain = []
    for order in (pts, pts[::-1]):                  # the convex hull of the wheels
        part = []
        for p in order:
            while len(part) > 1 and cross(part[-2], part[-1], p) <= 0: part.pop()
            part.append(p)
        chain += part[:-1]
    P = np.array(chain+chain[:1]); d = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]; at = np.arange(n)*d[-1]/n
    Q = np.c_[np.interp(at, d, P[:, 0]), np.interp(at, d, P[:, 1])]; t = np.roll(Q, -1, 0)-np.roll(Q, 1, 0); t /= np.linalg.norm(t, axis=1)[:, None]
    return Q, np.c_[t[:, 1], -t[:, 0]], t

def track(B, s):
    """A real track, with links. It hangs in the air, because the glider has pads. It is there for the impression."""
    P = lambda x, f, z: (s*x, f, z); inner, outer = TRACK-HALF_TRACK, TRACK+HALF_TRACK
    Q, N, T = track_line(60); band = [[P(x, *(q-n*d)) for q, n in zip(Q, N)] for x, d in ((inner, 0), (outer, 0), (outer, .035), (inner, .035), (inner, 0))]
    B.grid(band, 'intake', closed=True, flip=s > 0, seam_cols=(0, 15, 30, 45), seam_rows=(1, 2, 3))
    for q, n, t in zip(Q, N, T):                    # one plate per link, a bit wider than the belt
        c = q+n*.010; lo = [c-t*.056-n*.012, c+t*.056-n*.012, c+t*.040+n*.014, c-t*.040+n*.014]
        solid(B, [[P(inner-.008, *p) for p in lo], [P(outer+.008, *p) for p in lo]], 'intake')      # 'intake' gets less texture, and nobody reads a track
    Q, _, _ = track_line(40, .05); solid(B, [[P(inner+.03, *q) for q in Q], [P(outer-.07, *q) for q in Q]], 'intake')
    for f, z, r in [(f, .335, .118) for f in WHEELS]+[(2.00, .465, .128), (-2.02, .455, .128)]:
        for a, b, k, part in ((outer-.08, outer-.008, 1, 'trim'), (outer-.02, outer+.004, .70, 'nacelle'), (outer, outer+.022, .30, 'spoiler')): B.tube([P(a, f, z), P(b, f, z)], r*k, part, 26)
    for f in (1.05, -1.15): pad(B, P(TRACK, f, .120), .205)
    # fender, with mudguards, and a skirt of five plates
    top = lambda f0, z0, f1, z1: solid(B, [[P(x, f, z) for x, f, z in ((.76, f0, z0), (1.375, f0, z0), (1.375, f1, z1), (.76, f1, z1))], [P(x, f, z+.022) for x, f, z in ((.76, f0, z0), (1.375, f0, z0), (1.375, f1, z1), (.76, f1, z1))]], 'nacelle')
    top(-2.12, .705, 1.92, .705); top(1.92, .705, 2.26, .600); top(-2.32, .615, -2.12, .705)
    ends = [1.98, 1.16, .36, -.44, -1.24, -2.10]
    for k, (a, b) in enumerate(zip(ends, ends[1:])):
        a, b = a-.006, b+.006; low = .435 if k % 4 else .475; loop = [(a, .722), (a, low+.06), (a-.07, low), (b+.07, low), (b, low+.06), (b, .722)]
        if k == 0: loop = [(a, .700), (a-.12, .56), (a-.24, low), (b+.07, low), (b, low+.06), (b, .722)]
        if k == 4: loop = [(a, .722), (a, low+.06), (a-.07, low), (b+.24, low), (b+.10, .56), (b, .700)]
        solid(B, [[P(1.350, *p) for p in loop], [P(1.388, *p) for p in loop]], 'nacelle')

def cannon(B, s):
    """A cannon beside the cockpit. It fires letters of termination."""
    c = (s*GUN_X, -.62, GUN_Z)
    B.revolve(c, 'f', [(.105, -.10), (.105, .05), (.082, .09), (.082, .86), (.058, .90), (.058, 1.30), (.078, 1.35), (.078, 1.72), (.056, 1.77), (.050, 2.36), (.080, 2.38), (.080, 2.47), (.062, 2.48), (.062, 2.53), (.080, 2.54), (.080, 2.64), (.072, 2.65), (.044, 2.65), (.040, 2.40), (0, 2.40)], 28, ['trim']*10+['spoiler']*7+['duct']*2)
    solid(B, [[(c[0]+x, c[1]-.16, c[2]+z) for x, z in ((-.17, -.15), (.17, -.15), (.17, .13), (-.17, .13))], [(c[0]+x, c[1]+.03, c[2]+z) for x, z in ((-.125, -.115), (.125, -.115), (.125, .110), (-.125, .110))]], 'fin')

def turret(B):
    both = lambda pts, z: [(x, f, z) for x, f in pts]+[(-x, f, z) for x, f in pts[::-1]]
    solid(B, [both([(.36, -.50), (.80, -.78), (.80, -1.42), (.52, -1.86)], .742), both([(.38, -.50), (.84, -.79), (.84, -1.42), (.54, -1.90)], .84), both([(.30, -.56), (.60, -.86), (.60, -1.38), (.40, -1.72)], 1.085)], 'fin')
    for s in (1, -1):
        cannon(B, s)
        # loudspeakers, for good news only
        c = (s*.235, -1.00, 1.215); B.revolve(c, 'f', [(0, -.20), (.050, -.20), (.050, -.09), (.030, -.08), (.036, -.01), (.058, .07), (.098, .13), (.128, .155), (.130, .165), (.118, .162), (.088, .125), (.048, .06), (.026, -.01), (0, -.01)], 28, 'fan')
        beam(B, (c[0], -1.06, 1.07), (c[0], -1.06, 1.19), (.035, .05), part='trim')
        for k in range(3):                          # confetti, for every restructuring
            a = .35+k*.42; p = np.array([s*(.70+.02*k), -.86-k*.13, .985]); d = np.array([s*math.sin(a)*.8, math.cos(a)*.8, .55]); d /= np.linalg.norm(d); B.tube([tuple(p-d*.05), tuple(p+d*.13)], .034, 'trim', 20)
            B.tube([tuple(p+d*.128), tuple(p+d*.134)], .025, 'duct', 20)
        B.tube([(s*.42, -1.60, 1.04), (s*.42, -1.60, 1.13)], .020, 'trim', 12); B.tube([(s*.42, -1.60, 1.12), (s*.44, -1.70, 1.36), (s*.45, -1.80, 1.58)], [.007, .006, .004], 'trim', 8)
    # the door that is always open, and the bars in front of it
    B.tube([(0, -1.36, 1.07), (0, -1.36, 1.115), (0, -1.36, 1.125)], [.205, .205, .190], 'fin', 36)
    for f in (-1.265, -1.455): beam(B, (-.235, f, 1.140), (.235, f, 1.140), (.030, .022), part='spoiler', side=(0, 1, 0))
    # it only watches over you
    B.revolve((-.42, -1.10, 1.085), 'z', [(.060, .034), (.085, .030), (.085, 0)], 26, 'trim'); B.revolve((-.42, -1.10, 1.115), 'z', [(.070*math.sin(q), .070*math.cos(q)) for q in np.linspace(0, math.pi/2, 7)], 26, 'lens')
    # light bar
    beam(B, (-.27, -.66, 1.100), (.27, -.66, 1.100), (.09, .035), part='trim', side=(0, 1, 0))
    for x0, x1 in ((-.262, -.095), (-.085, .085), (.095, .262)): beam(B, (x0, -.66, 1.142), (x1, -.66, 1.142), (.075, .058), part='lens', side=(0, 1, 0))

def blade(B):
    """The blade of a bulldozer, bent like a snow plough."""
    t = np.linspace(0, 1, 9); front = [(BLADE_F+.42*(k-.45)**2+.02, .115+.47*k) for k in t]; back = [(f-.045, z) for f, z in front[::-1]]
    xs = [-1.45, -1.0, -.5, 0, .5, 1.0, 1.45]; rows = [[(x, f-.13*abs(x)/1.45, z) for f, z in front+back] for x in xs]
    ids = B.grid(rows, 'wing', closed=True, flip=True, us=xs, seam_cols=(0, 8, 9, 17)); B.cap(ids[0], 'wing', False); B.cap(ids[-1], 'wing', True)
    for s in (1, -1):
        beam(B, (s*.835, 1.10, .335), (s*.835, 2.60, .300), (.085, .15), part='trim'); beam(B, (s*.60, 2.20, .340), (s*.60, 2.62, .420), (.06, .06), part='spoiler')

def boxes(B, s):
    """What a tank carries on its fenders: here, a box for suggestions with a shredder in it, and lamps."""
    P = lambda x, f, z: (s*x, f, z)
    solid(B, [[P(x, f, .727) for x, f in ((.90, -1.34), (1.35, -1.34), (1.35, -2.02), (.90, -2.02))], [P(x, f, .930) for x, f in ((.90, -1.34), (1.35, -1.34), (1.35, -2.02), (.90, -2.02))]], 'nacelle')
    solid(B, [[P(x, f, .930) for x, f in ((.885, -1.325), (1.365, -1.325), (1.365, -2.035), (.885, -2.035))], [P(x, f, .955) for x, f in ((.90, -1.34), (1.35, -1.34), (1.35, -2.02), (.90, -2.02))]], 'nacelle')
    rnd = np.random.RandomState(3 if s > 0 else 4)
    for k in range(13):                             # what is left of the suggestions
        x = .945+k*.030; n = .06+.09*rnd.rand(); beam(B, P(x, -2.018, .855), P(x+.01*rnd.randn(), -2.035-.02*rnd.rand(), .855-n), (.017, .003), part='fan', chamfer=.02)
    B.tube([P(1.12, 1.80, .800), P(1.12, 1.92, .800), P(1.12, 1.94, .800)], [.070, .082, .082], 'trim', 26); B.tube([P(1.12, 1.93, .800), P(1.12, 1.955, .800)], .066, 'lens', 26); beam(B, P(1.12, 1.87, .72), P(1.12, 1.87, .76), (.05, .06), part='trim')
    solid(B, [[P(x, f, .727) for x, f in ((.88, 1.45), (1.34, 1.45), (1.34, .62), (.88, .62))], [P(x, f, .800) for x, f in ((.91, 1.42), (1.31, 1.42), (1.31, .65), (.91, .65))]], 'nacelle')       # more armour

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G); turret(B); blade(B)
    for s in (1, -1): track(B, s); boxes(B, s)
    for x in JETS:
        jet(B, (x, TAIL-.17, .50), JET_R, seg=28, vanes=8)
        B.revolve((x, TAIL-.17, .50), 'f', [(JET_R*.86, .02), (JET_R*.98, .03), (JET_R*.98, .20)], 28, 'trim')
    pad(B, (0, 1.72, .110), .205); pad(B, (0, -.55, .110), .375, 36)
    return B, G
