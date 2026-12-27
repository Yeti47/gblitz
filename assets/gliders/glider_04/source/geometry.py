"""Glider 04 - geometry: a kestrel in a thunderstorm. A short falcon's head, wings and fins like lightning bolts, and four engines in an X. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

LOW, UP = (1.0, .40), (.58, .93)                    # x, z of the engines
LOW_JET, UP_JET = .285, .235                        # radii
LOW_F, UP_F = -2.20, -2.38
nose = lambda f: 1.62+(f-1.62)*.80 if f > 1.62 else f                                       # a short head
C = lambda keys: curve([(nose(f), v) for f, v in keys])
HULL = Fuselage(
    [nose(f) for f in (3.42,3.39,3.32,3.2,3.02,2.8,2.55,2.3,2.05,1.85,1.74)] + [1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.42,-2.45], can_f=1.62, can_r=-0.42,
    w=C([(3.42,.035),(3.2,.15),(2.85,.30),(2.45,.40),(2.0,.45),(1.2,.53),(.3,.60),(-1.0,.58),(-2.0,.46),(-2.5,.36)]),
    zc=C([(3.42,.070),(3.2,.20),(2.8,.30),(2.0,.36),(.5,.40),(-1.5,.44),(-2.5,.50)]),
    wr=C([(3.42,.012),(3.1,.08),(2.6,.15),(2.1,.155),(1.62,.14),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.32),(-2.5,.22)]),
    zr=C([(3.42,.105),(3.34,.255),(3.1,.390),(2.7,.480),(2.2,.525),(1.62,.550),(.7,.61),(-.4,.655),(-1.4,.68),(-2.5,.66)]),
    H=C([(3.42,.004),(3.0,.030),(2.4,.035),(1.62,.025),(1.3,.115),(.9,.24),(.45,.34),(0,.385),(-.42,.385),(-1.1,.31),(-1.8,.19),(-2.5,.08)]),
    zb=C([(3.42,.045),(3.30,.120),(3.10,.155),(2.6,.13),(2.0,.12),(-1.9,.12),(-2.5,.26)]),
    wb=C([(3.42,.015),(3.0,.11),(2.2,.27),(1.4,.34),(.3,.42),(-1.2,.40),(-2.5,.24)]),
)
GLASS = (.10, .075, .015, 1)                        # yellow, like a pair of shooting glasses
# lightning bolts: distance from the root, leading edge, trailing edge, thickness. The jump forwards makes the bolt.
WING = [(0, .30, -1.02, .105), (.34, -.12, -1.20, .090), (.66, -.52, -1.38, .074), (.69, -.10, -1.02, .070), (.95, -.72, -1.36, .054), (1.18, -1.27, -1.67, .038), (1.36, -1.70, -1.90, .022), (1.46, -1.95, -2.02, .010)]
FIN = [(0, -1.10, -2.02, .085), (.22, -1.40, -2.12, .070), (.42, -1.68, -2.24, .058), (.445, -1.38, -1.98, .055), (.64, -1.86, -2.28, .042), (.80, -2.26, -2.52, .028), (.92, -2.56, -2.66, .012)]
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (LOW[0], -2.49, LOW[1]+.005, .86), 'Socket_Jet_R': (-LOW[0], -2.49, LOW[1]+.005, .86), 'Socket_Jet_UL': (UP[0], -2.62, UP[1], .71), 'Socket_Jet_UR': (-UP[0], -2.62, UP[1], .71),
           'Socket_Pad_Front': (0, 1.80, .058, .85), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (LOW[0], .05, .078, .8), 'Socket_Pad_FR': (-LOW[0], .05, .078, .8),
           'Socket_Pad_RL': (LOW[0], -1.30, .068, .85), 'Socket_Pad_RR': (-LOW[0], -1.30, .068, .85), 'Socket_Pilot_Eye': (0, .02, .86)}
ENGINE_X = .3                                       # the upper engines are part of the collision hulls, too

def bolt(B, root, direction, sections, part, s, up):
    """A blade in the shape of a lightning bolt. root: x, z; direction: where it points in x, z."""
    d = np.array(direction, float)/math.hypot(*direction)
    at = lambda r, f: (s*(root[0]+d[0]*r), f, root[1]+d[1]*r)
    B.blade([(at(r, le), at(r, te), th, (-d[1]*s, d[0]) if up else (d[1], -d[0]*s)) for r, le, te, th in sections], part, n=8, side=s if up else -1)

def engine(B, s, centre, stations, a, t, b, mouth, rear, R, seg, vanes):
    """A nacelle with a diamond-shaped mouth. a: half width, t and b: height above and below the centre."""
    A, T, U = curve(a), curve(t), curve(b); NS = 32
    N = curve([(mouth, 1.42), (mouth-.9, 1.75), (rear, 2.0)]); NB = curve([(mouth, 1.42), (mouth-.7, 2.9), (rear+.6, 2.9), (rear, 2.0)])      # flat below, for the pads
    def ring(f, scale=1., df=0.):
        row = []; rake = math.exp(-((f-mouth)/.4)**2)
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q); n = N(f) if z > 0 else NB(f)
            x = A(f)*scale*math.copysign(abs(c)**(2/n), c); z = (T(f) if z > 0 else U(f))*scale*math.copysign(abs(z)**(2/n), z)
            row.append((s*(centre[0]+x), f+df-rake*(.5*x+.35*z), centre[1]+z))
        return row
    col = NS//4; fl = s > 0
    B.grid([ring(f) for f in stations] + [ring(rear, .985, -.012), ring(rear, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(mouth), ring(mouth, .92, .012), ring(mouth, .84, -.015), ring(mouth-.1, .80, -.02), ring(mouth-.36, .74, -.02), ring(mouth-.66, .66, -.02)],
                 lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(2,))
    B.cap(lip[-1], 'intake', not fl)
    jet(B, (s*centre[0], rear, centre[1]+.005), R, seg=seg, vanes=vanes)

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    for s in (1, -1):
        # shoulders: from the hull to the lower engines
        secs = []
        for t in np.linspace(0, 1, 6):
            x = .36 + (.92-.36)*t
            secs.append(((s*x, 1.55-1.10*t**.8, .37+.03*t), (s*x, -1.98, .43-.01*t), .20-.06*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        engine(B, s, LOW, (1.00,.97,.89,.75,.55,.28,-.02,-.35,-.7,-1.05,-1.4,-1.7,-1.95,-2.12,-2.20),
               [(1.0,.215),(.7,.265),(.1,.315),(-.9,.325),(-1.7,.31),(-2.2,.294)], [(1.0,.16),(.7,.21),(.1,.27),(-.9,.305),(-1.7,.305),(-2.2,.29)],
               [(1.0,.17),(.7,.22),(.1,.262),(-.9,.272),(-1.7,.28),(-2.2,.29)], 1.0, -2.20, LOW_JET, 32, 10)
        engine(B, s, UP, (-.42,-.45,-.52,-.64,-.80,-1.0,-1.22,-1.45,-1.68,-1.9,-2.1,-2.28,-2.38),
               [(-.42,.185),(-.8,.235),(-1.4,.262),(-2.0,.256),(-2.38,.243)], [(-.42,.15),(-.8,.205),(-1.4,.25),(-2.0,.252),(-2.38,.24)],
               [(-.42,.17),(-.8,.225),(-1.4,.262),(-2.0,.256),(-2.38,.24)], -.42, -2.38, UP_JET, 28, 8)
        # pylon: carries the upper engine
        B.blade([((s*.34, -.62, .56), (s*.34, -2.22, .56), .15, (1, -.9*s)), ((s*.52, -.80, .78), (s*.52, -2.14, .78), .12, (1, -.9*s))], 'wing', n=8, side=-1)
        bolt(B, (1.10, .42), (1, .10), WING, 'wing', s, True)
        bolt(B, (.66, 1.02), (.62, 1), FIN, 'fin', s, False)
        pad(B, (s*LOW[0], .05, .130), .23); pad(B, (s*LOW[0], -1.30, .120), .245)
    # tail: a fan of five feathers, cut like the edge of a bolt
    edge = [(-.40, -2.92), (-.32, -3.10), (-.235, -2.93), (-.12, -3.26), (-.075, -3.08), (0, -3.42), (.075, -3.08), (.12, -3.26), (.235, -2.93), (.32, -3.10), (.40, -2.92)]
    B.blade([((x*.72, -2.25, .52), (x, te, .56), .055, (0, 1)) for x, te in edge], 'fin', n=8, side=1, cap_root=True)
    pad(B, (0, 1.80, .110), .20); pad(B, (0, -.55, .110), .385, 36)
    return B, G
