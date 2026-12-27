"""Glider 02 - geometry: a raven. Beak-like nose, split feather wings, and one oversized engine. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

NACX, NACZ = 1.02, 0.42
MAIN_JET, SIDE_JET = .37, .205                      # radii: the one in the middle is for the turbo
MAIN_Z = .51
HULL = Fuselage(
    [3.66,3.63,3.56,3.44,3.25,3.0,2.72,2.45,2.15,1.88,1.74,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.46,-2.5], can_f=1.62, can_r=-0.42,
    w=curve([(3.66,.03),(3.4,.115),(2.8,.27),(1.9,.44),(1.0,.60),(0,.71),(-1.2,.74),(-2.1,.64),(-2.5,.52)]),
    zc=curve([(3.66,.105),(3.4,.18),(3.1,.24),(2.4,.305),(1.2,.36),(0,.39),(-1.5,.43),(-2.5,.49)]),
    wr=curve([(3.66,.012),(3.3,.05),(3.0,.075),(2.2,.11),(1.62,.13),(1.2,.225),(.7,.315),(.1,.36),(-.5,.37),(-1.2,.37),(-2.5,.34)]),
    zr=curve([(3.66,.130),(3.5,.225),(3.25,.310),(2.9,.375),(2.2,.455),(1.62,.54),(.7,.60),(-.4,.64),(-1.4,.68),(-2.5,.71)]),
    H=curve([(3.66,.004),(3.0,.016),(2.0,.02),(1.62,.025),(1.3,.11),(.9,.225),(.45,.315),(0,.355),(-.42,.355),(-1.1,.33),(-1.8,.26),(-2.5,.17)]),
    zb=curve([(3.66,.082),(3.45,.125),(3.2,.140),(2.6,.13),(2.0,.12),(-1.9,.12),(-2.5,.15)]),
    wb=curve([(3.66,.016),(3.2,.08),(2.2,.22),(1.4,.32),(.3,.42),(-1.2,.48),(-2.5,.40)]),
    engine=(MAIN_Z, MAIN_JET*.9),
)
MAIN_F, SIDE_F = -2.49, -2.12
# feathers from front to rear: root f, tip (x, f, z), chord at the root and near the tip
FEATHERS = [(.52, (2.34, -1.12, .17), .92, .30), (-.10, (2.30, -1.80, .27), .86, .27), (-.72, (2.14, -2.36, .37), .80, .25), (-1.28, (1.88, -2.74, .47), .72, .22)]
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (NACX, -2.33, .425, .62), 'Socket_Jet_R': (-NACX, -2.33, .425, .62), 'Socket_Jet_C': (0, -2.87, .51, 1.12),
           'Socket_Pad_Front': (0, 1.95, .058, .8), 'Socket_Pad_Center': (0, -.55, .058, 1.1), 'Socket_Pad_FL': (NACX, .02, .118, .75), 'Socket_Pad_FR': (-NACX, .02, .118, .75),
           'Socket_Pad_RL': (NACX, -1.30, .108, .8), 'Socket_Pad_RR': (-NACX, -1.30, .108, .8), 'Socket_Pilot_Eye': (0, .02, .86)}

def feather(root, tip, chord, tip_chord, s, layer):
    """One wing feather: broad at the root, bent backwards, ending in a point."""
    x0, z0 = 1.10, .455 + .012*layer; secs = []
    for t in (0, .14, .28, .42, .56, .68, .78, .86, .92, .97, 1):
        x = x0 + (tip[0]-x0)*t; le = root + (tip[1]-root)*t**1.45; z = z0 + (tip[2]-z0)*t**1.25
        c = chord + (tip_chord-chord)*t**.8
        if t > .56: c *= math.sqrt(1.012 - ((t-.56)/.44)**2)      # rounded off towards the tip
        slope = (tip[2]-z0)/(tip[0]-x0)
        secs.append(((s*x, le, z), (s*x, le-c, z-.012), .060-.036*t, (-slope*s, 1)))
    return secs

def nacelle(B, s):
    N_a = curve([(.98,.17),(.7,.205),(.1,.235),(-.9,.24),(-1.7,.225),(-2.12,.212)])
    N_t = curve([(.98,.12),(.7,.155),(.1,.20),(-.9,.225),(-1.7,.22),(-2.12,.208)])
    N_b = curve([(.98,.13),(.7,.17),(.1,.225),(-.9,.24),(-1.7,.225),(-2.12,.208)])
    N_n = curve([(.98,5.),(.1,4.2),(-1.3,3.),(-2.12,2.02)])
    NS = 28
    def ring(f, scale=1., df=0.):
        a, t, b, n = N_a(f)*scale, N_t(f)*scale, N_b(f)*scale, N_n(f); row = []; rake = math.exp(-((f-.98)/.5)**2)
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q)
            x = a*math.copysign(abs(c)**(2/n), c); z = (t if z > 0 else b)*math.copysign(abs(z)**(2/n), z)
            row.append((s*(NACX+x), f+df+rake*(1.5*z-1.0*x), NACZ+z))      # sharply raked, like a half-open claw
        return row
    col = NS//4; fl = s > 0
    B.grid([ring(f) for f in (.98,.95,.88,.74,.55,.3,0,-.35,-.75,-1.15,-1.5,-1.8,-2.0,-2.12)] + [ring(-2.12, .985, -.012), ring(-2.12, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(.98), ring(.98, .92, .012), ring(.98, .84, -.015), ring(.88, .80, -.02), ring(.6, .72, -.02), ring(.3, .64, -.02)],
                 lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(2,))
    B.cap(lip[-1], 'intake', not fl)
    jet(B, (s*NACX, SIDE_F, NACZ+.005), SIDE_JET, seg=24, vanes=8)
    pad(B, (s*NACX, .02, .170), .20); pad(B, (s*NACX, -1.30, .160), .225)

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    for s in (1, -1):
        # strake: a thin plate from the chine to the nacelle, with its leading edge swept like a cape
        secs = []
        for t in np.linspace(0, 1, 7):
            x = .42 + (1.06-.42)*t
            secs.append(((s*x, 1.95-1.72*t**.75, .355+.045*t), (s*x, -2.02+.05*t, .425+.01*t), .17-.05*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        for k, (root, tip, chord, tip_chord) in enumerate(FEATHERS):
            B.blade(feather(root, tip, chord, tip_chord, s, k), 'wing', n=7, side=s)
        nacelle(B, s)
        # tail: two blades, spread like a raven's. They begin inside the hull.
        tail = [((s*.36, -1.30, HULL.surf(.36, -1.30)-.05), (s*.36, -2.33, HULL.surf(.36, -2.33)-.05), .085, (1, -1.03*s))]
        tail += [((s*(.50+.62*t), -1.32-1.28*t**.9, .74+.60*t), (s*(.50+.62*t), -2.36-.62*t, .70+.66*t), .085-.055*t, (1, -1.03*s)) for t in np.linspace(0, .86, 6)]
        tail.append(((s*1.12, -2.74, 1.34), (s*1.12, -2.98, 1.36), .016, (1, -1.03*s)))
        B.blade(tail, 'fin', n=8, side=-1)
        # talon: a small blade below each nacelle's outer edge
        B.blade([((s*1.16, .10, .27), (s*1.16, -.95, .27), .05, (1, .5*s)), ((s*1.30, -.42, .08), (s*1.30, -1.10, .09), .018, (1, .5*s))], 'fin', n=6, side=-1)
    jet(B, (0, MAIN_F, MAIN_Z), MAIN_JET, seg=36, vanes=14)
    pad(B, (0, 1.95, .110), .19); pad(B, (0, -.55, .110), .42, 36)
    return B, G
