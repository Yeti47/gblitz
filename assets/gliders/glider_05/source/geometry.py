"""Glider 05 - geometry: a crane out of a Japanese ghost story. A slender neck and beak, sickles for wings, a moon ring of two blades, and a folding fan for a tail. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

ENG, ENG_F, ENG_JET = (.96, .42), -2.30, .30        # x, z; rear end; radius
nose = lambda f: 1.62+(f-1.62)*1.36 if f > 1.62 else f                                      # a long neck
C = lambda keys: curve([(nose(f), v) for f, v in keys])
HULL = Fuselage(
    [nose(f) for f in (3.42,3.38,3.28,3.12,2.94,2.76,2.58,2.4,2.2,2.0,1.84,1.74)] + [1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.42,-2.45], can_f=1.62, can_r=-0.42,
    w=C([(3.42,.012),(3.1,.060),(2.86,.105),(2.72,.175),(2.5,.215),(2.25,.225),(1.95,.29),(1.5,.41),(1.0,.50),(.2,.56),(-1.0,.52),(-2.0,.40),(-2.5,.30)]),
    zc=C([(3.42,.215),(3.1,.262),(2.8,.30),(2.5,.33),(2.0,.355),(.5,.40),(-1.5,.45),(-2.5,.50)]),
    wr=C([(3.42,.004),(3.1,.022),(2.86,.040),(2.7,.075),(2.45,.095),(2.2,.095),(1.62,.13),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.31),(-2.5,.18)]),
    zr=C([(3.42,.228),(3.1,.310),(2.86,.370),(2.7,.440),(2.5,.475),(2.2,.480),(1.62,.54),(.7,.61),(-.4,.655),(-1.4,.68),(-2.5,.66)]),
    H=C([(3.42,.002),(3.0,.008),(2.6,.020),(2.2,.018),(1.62,.025),(1.3,.115),(.9,.24),(.45,.34),(0,.385),(-.42,.385),(-1.1,.30),(-1.8,.18),(-2.5,.08)]),
    zb=C([(3.42,.205),(3.1,.215),(2.8,.215),(2.5,.19),(2.2,.165),(1.8,.125),(1.5,.12),(-1.9,.12),(-2.5,.28)]),
    wb=C([(3.42,.005),(3.1,.030),(2.8,.055),(2.5,.12),(2.0,.19),(1.4,.29),(.3,.38),(-1.2,.36),(-2.5,.20)]),
)
GLASS = (.055, .03, .12, 1)                         # dark violet
# sickles: control points of a curve along the middle of the blade (x, f), and its width along the way
WING = [(.98, -1.00), (1.75, -1.75), (2.95, -1.35), (2.40, .95)]
CANARD = [(.16, 2.62), (.58, 2.22), (1.13, 2.36), (.93, 3.22)]
RING_Z, RING_R = .98, .96                           # the moon ring: centre and radius
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (ENG[0], -2.61, ENG[1]+.005, .92), 'Socket_Jet_R': (-ENG[0], -2.61, ENG[1]+.005, .92),
           'Socket_Pad_Front': (0, 1.62, .058, .8), 'Socket_Pad_Center': (0, -.55, .058, .95), 'Socket_Pad_FL': (ENG[0], .10, .090, .75), 'Socket_Pad_FR': (-ENG[0], .10, .090, .75),
           'Socket_Pad_RL': (ENG[0], -1.35, .080, .85), 'Socket_Pad_RR': (-ENG[0], -1.35, .080, .85), 'Socket_Pilot_Eye': (0, .02, .86)}

def bezier(p, t):
    p = np.array(p, float); return (1-t)**3*p[0]+3*t*(1-t)**2*p[1]+3*t*t*(1-t)*p[2]+t**3*p[3], 3*(1-t)**2*(p[1]-p[0])+6*t*(1-t)*(p[2]-p[1])+3*t*t*(p[3]-p[2])

def sickle(B, points, width, thick, z0, z1, s, part, n=8):
    """A flat, curved blade. Its back is on the outside of the curve, and its cutting edge on the inside, towards the front."""
    secs = []
    for t in (0, .07, .14, .21, .28, .34, .40, .46, .52, .58, .64, .70, .76, .82, .88, .93, .97, 1):
        c, d = bezier(points, t); d /= np.linalg.norm(d); inner = np.array([-d[1], d[0]])      # left of the direction of travel
        w = width*(1-t**2.6)**.75*(.80+.55*math.sin(math.pi*min(1, t*1.25)))+.004; z = z0+(z1-z0)*t**1.6
        back, edge = c-inner*w*.42, c+inner*w*.58
        secs.append(((s*back[0], back[1], z), (s*edge[0], edge[1], z-.02*(1-t)), thick*(1-.72*t), (-.10*s, 1)))
    B.blade(secs, part, n=n, te=.03, side=-s)

def nacelle(B, s):
    """As slender as the scabbard of a sword."""
    A = curve([(1.42,.135),(1.0,.18),(.3,.245),(-.8,.265),(-1.7,.295),(-2.30,.31)]); T = curve([(1.42,.115),(1.0,.155),(.3,.205),(-.8,.255),(-1.7,.29),(-2.30,.305)])
    U = curve([(1.42,.12),(1.0,.165),(.3,.225),(-.8,.262),(-1.7,.28),(-2.30,.305)]); N = curve([(1.42,2.0),(.3,2.2),(-2.3,2.0)]); NB = curve([(1.42,2.0),(.5,2.9),(-1.6,2.9),(-2.3,2.0)]); NS = 32
    def ring(f, scale=1., df=0.):
        row = []; rake = math.exp(-((f-1.42)/.5)**2)
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q); n = N(f) if z > 0 else NB(f)
            x = A(f)*scale*math.copysign(abs(c)**(2/n), c); z = (T(f) if z > 0 else U(f))*scale*math.copysign(abs(z)**(2/n), z)
            row.append((s*(ENG[0]+x), f+df+rake*(2.0*z-1.1*x), ENG[1]+z))                    # cut off at an angle, like bamboo
        return row
    col = NS//4; fl = s > 0
    B.grid([ring(f) for f in (1.42,1.39,1.31,1.16,.94,.65,.3,-.05,-.45,-.85,-1.2,-1.5,-1.8,-2.05,-2.2,-2.30)] + [ring(-2.30, .985, -.012), ring(-2.30, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(1.42), ring(1.42, .91, .012), ring(1.42, .82, -.015), ring(1.32, .78, -.02), ring(1.05, .72, -.02), ring(.75, .64, -.02)],
                 lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(2,))
    B.cap(lip[-1], 'intake', not fl)
    jet(B, (s*ENG[0], ENG_F, ENG[1]+.005), ENG_JET)
    pad(B, (s*ENG[0], .10, .142), .185); pad(B, (s*ENG[0], -1.35, .132), .235)

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    for s in (1, -1):
        # shoulders: thin plates with a concave leading edge
        secs = []
        for t in np.linspace(0, 1, 7):
            x = .32 + (.92-.32)*t
            secs.append(((s*x, 1.35-1.55*t**.55, .375+.03*t), (s*x, -1.75-.20*t, .43-.01*t), .17-.06*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        nacelle(B, s)
        sickle(B, WING, .62, .085, .44, .60, s, 'wing')
        sickle(B, CANARD, .21, .040, .32, .40, s, 'wing', 7)
        # moon ring: a blade on each engine that rises and closes in on the other one, high above the tail
        secs = []
        for t in (0, .07, .15, .24, .33, .42, .51, .60, .69, .78, .86, .93, .97, 1):
            a = math.radians(-26+112*t); x, z = RING_R*math.cos(a), RING_Z+RING_R*math.sin(a); c = .62*(1-t**2.2)**.8*(1-.18*math.sin(math.pi*t))+.006; le = -1.18-.62*t**1.3
            secs.append(((s*x, le, z), (s*x, le-c, z), .085*(1-.7*t), (math.cos(a)*s, math.sin(a))))
        B.blade(secs, 'fin', n=8, te=.03, side=-s)
    # tail: a half open folding fan
    ribs = 14; secs = []
    for i in range(ribs+1):
        a = math.radians(-38+76*i/ribs); fold = .022*(1 if i % 2 else -1)
        secs.append(((.10*math.sin(a), -2.28-.05*math.cos(a), .50+fold*.2), (.98*math.sin(a), -2.28-1.0*math.cos(a), .58+fold), .022, (0, 1)))
    B.blade(secs, 'fin', n=8, side=1, cap_root=True)
    pad(B, (0, 1.62, .110), .19); pad(B, (0, -.55, .110), .36, 36)
    return B, G
