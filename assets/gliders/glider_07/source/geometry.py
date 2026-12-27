"""Glider 07 - geometry: a luxury cruiser. A long hood behind an upright grille, pontoon fenders that hide the engines, tail fins, and far too much silver. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

NACX, NACZ = .90, .40
SIDE_JET, MID_JET = .335, .215                      # radii
SIDE_F, MID_F, MID_Z = -2.52, -2.62, .56
NOSE = 3.30                                         # where the grille stands
HULL = Fuselage(
    [NOSE,3.28,3.22,3.1,2.9,2.65,2.4,2.15,1.95,1.8,1.71,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.35,-2.55,-2.62], can_f=1.62, can_r=-0.42,
    w=curve([(NOSE,.205),(3.22,.225),(2.8,.285),(2.0,.385),(1.2,.51),(.3,.585),(-1.0,.56),(-2.0,.40),(-2.62,.275)]),
    zc=curve([(NOSE,.350),(2.8,.355),(2.0,.375),(.5,.41),(-1.5,.45),(-2.62,.52)]),
    wr=curve([(NOSE,.085),(3.1,.105),(2.4,.135),(1.62,.150),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.31),(-2.62,.15)]),
    zr=curve([(NOSE,.515),(3.22,.540),(2.8,.560),(2.2,.570),(1.62,.578),(.7,.62),(-.4,.655),(-1.4,.68),(-2.62,.70)]),
    H=curve([(NOSE,.012),(3.1,.022),(2.0,.028),(1.62,.025),(1.3,.110),(.9,.235),(.45,.335),(0,.380),(-.42,.380),(-1.1,.30),(-1.8,.185),(-2.62,.07)]),
    zb=curve([(NOSE,.170),(3.1,.145),(2.6,.125),(2.0,.12),(-1.9,.12),(-2.62,.33)]),
    wb=curve([(NOSE,.120),(3.0,.15),(2.2,.25),(1.4,.33),(.3,.41),(-1.2,.39),(-2.62,.15)]),
    engine=(MID_Z, MID_JET*.9),
)
GLASS = (.012, .040, .026, 1)                       # so dark that nobody sees who is inside
# the fenders: a swell over the front, a waist, and wide haunches over the jets
MOUTH = 1.86
F_a = curve([(MOUTH,.150),(1.6,.205),(1.1,.262),(.4,.262),(-.3,.268),(-1.2,.335),(-1.9,.352),(SIDE_F,.342)])
F_t = curve([(MOUTH,.130),(1.6,.205),(1.05,.285),(.4,.235),(-.25,.225),(-1.2,.345),(-1.8,.372),(SIDE_F,.338)])
F_b = curve([(MOUTH,.125),(1.6,.180),(1.1,.240),(.4,.268),(-.9,.272),(-1.8,.285),(SIDE_F,.335)])
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (NACX, -2.87, NACZ+.005, 1.02), 'Socket_Jet_R': (-NACX, -2.87, NACZ+.005, 1.02), 'Socket_Jet_C': (0, -2.85, MID_Z, .65),
           'Socket_Pad_Front': (0, 2.05, .058, .85), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (NACX, .55, .078, .8), 'Socket_Pad_FR': (-NACX, .55, .078, .8),
           'Socket_Pad_RL': (NACX, -1.45, .068, .9), 'Socket_Pad_RR': (-NACX, -1.45, .068, .9), 'Socket_Pilot_Eye': (0, .02, .86)}

def section(s, f, q, grow=0., df=0., scale=1.):
    """A place on a fender's surface. q: angle around it, from the outside over the top."""
    c, z = math.cos(q), math.sin(q); n = 2.0 if z > 0 else 2.0+.9*min(1, max(0, (MOUTH-f)/.7))*min(1, max(0, (f-SIDE_F)/.6))     # flat below, for the pads
    x = (F_a(f)*scale+grow)*math.copysign(abs(c)**(2/n), c); y = ((F_t(f) if z > 0 else F_b(f))*scale+grow)*math.copysign(abs(z)**(2/n), z)
    return (s*(NACX+x), f+df, NACZ+y)

def fender(B, s):
    NS = 36; angles = [2*math.pi*j/NS + math.pi/2 for j in range(NS)]; col = NS//4; fl = s > 0
    ring = lambda f, scale=1., df=0.: [section(s, f, q, 0, df, scale) for q in angles]
    B.grid([ring(f) for f in (MOUTH,1.83,1.76,1.64,1.48,1.28,1.05,.8,.52,.22,-.1,-.42,-.75,-1.05,-1.35,-1.65,-1.95,-2.2,-2.4,SIDE_F)] + [ring(SIDE_F, .985, -.012), ring(SIDE_F, .86, -.005)],
           'nacelle', closed=True, flip=fl, seam_cols=(col,))
    # the intake looks like a headlamp: round, with a silver rim
    lip = B.grid([ring(MOUTH), ring(MOUTH, 1.06, .022), ring(MOUTH, .98, .040), ring(MOUTH, .84, .022), ring(MOUTH, .80, -.03), ring(MOUTH-.1, .62, -.02), ring(MOUTH-.4, .46, -.02)],
                 lambda i, j: 'spoiler' if i < 4 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(0, 4))
    B.cap(lip[-1], 'intake', not fl)
    # an ornament in the middle of it: a silver bullet
    B.revolve((s*NACX, MOUTH-.02, NACZ), 'f', [(0, .075), (.022, .055), (.034, .015), (.036, -.05), (.030, -.12)], 14, 'spoiler', flip=True)
    for q in (0, 2*math.pi/3, 4*math.pi/3):
        B.box((s*(NACX+.075*math.cos(q+.5)), MOUTH-.05, NACZ+.065*math.sin(q+.5)), (.10 if abs(math.cos(q+.5)) > .5 else .012, .02, .012 if abs(math.cos(q+.5)) > .5 else .10), 'spoiler', .003)
    jet(B, (s*NACX, SIDE_F, NACZ+.005), SIDE_JET, vanes=14)
    pad(B, (s*NACX, .55, .130), .22); pad(B, (s*NACX, -1.45, .120), .26)
    # silver line: follows the widest place of the fender from the lamp to the jet, thickest in the front
    stations = np.linspace(1.62, -2.38, 26)
    B.tube([section(s, f, .10, .004) for f in stations], [.006+.012*math.sin(math.pi*min(1, .08+.92*(1-i/25)))**.6 for i in range(26)], 'spoiler', 8)
    # tail fin: grows out of the haunch, and ends behind the jet
    secs = []
    for t in np.linspace(0, 1, 8):
        z = NACZ + F_t(-1.6)*.90 + .50*t; x = NACX + .10 + .13*t
        secs.append(((s*x, -.95-1.62*t**.8, z), (s*x, -2.42-.62*t**1.4, z), .075-.050*t, (1, -.22*s)))
    B.blade(secs, 'fin', n=9, side=-1)
    # tail lamp: a bullet in the end of the fin
    B.revolve((s*(NACX+.155), -2.60, NACZ+F_t(-1.6)*.90+.24), 'f', [(.0, .30), (.028, .22), (.044, .06), (.046, -.02), (.040, -.06)], 16, 'spoiler', flip=True)
    B.revolve((s*(NACX+.155), -2.60, NACZ+F_t(-1.6)*.90+.24), 'f', [(.040, -.06), (.036, -.10), (.022, -.15), (0, -.17)], 16, 'lens', flip=True)

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    # grille: a silver frame with upright bars in front of a dark opening
    frame = lambda grow, f: [(x*(1+grow/.18), f, .345+(z-.345)*(1+grow/.18)) for x, _, z in full(HULL.half(NOSE))]
    B.grid([frame(.004, NOSE-.05), frame(.022, NOSE-.02), frame(.024, NOSE+.035), frame(.010, NOSE+.055), frame(-.016, NOSE+.045), frame(-.022, NOSE+.004)], 'spoiler', closed=True, flip=True, seam_cols=(0,))
    for k in range(-6, 7):
        x = k*.0275; top, low = HULL.surf(abs(x), NOSE)-.012, .185+max(0, abs(x)-.10)*.9
        B.box((x, NOSE+.028, (top+low)/2), (.0115, .035, top-low), 'spoiler', .004)
    # mascot: the first coin it ever made, with wings
    top = HULL.surf(0, 3.02)
    B.box((0, 3.01, top+.012), (.05, .11, .035), 'spoiler', .010, (.6, .8))
    B.revolve((0, 3.00, top+.095), 'f', [(0, .012), (.052, .012), (.056, .019), (.066, .019), (.070, .012), (.070, -.012), (.066, -.019), (.056, -.019), (.052, -.012), (0, -.012)], 28, 'spoiler', flip=True)
    for s in (1, -1):
        for k, (z, reach) in enumerate(((.115, .20), (.092, .165), (.070, .125))):       # three feathers on either side
            B.blade([((s*.055, 3.00, top+z), (s*.055, 2.955, top+z), .012, (-.3*s, 1)), ((s*(.055+.05*(1-.2*k)), 3.00-reach*.55, top+z+.024), (s*(.055+.05*(1-.2*k)), 2.945-reach*.62, top+z+.024), .010, (-.4*s, 1)),
                     ((s*(.055+.07*(1-.2*k)), 3.00-reach, top+z+.045), (s*(.055+.07*(1-.2*k)), 2.99-reach, top+z+.045), .004, (-.4*s, 1))], 'spoiler', n=5, side=s, cap_root=True)
        # shoulders: carry the fenders, like the running boards of an old limousine
        secs = []
        for t in np.linspace(0, 1, 6):
            x = .34 + (.80-.34)*t
            secs.append(((s*x, 1.70-.55*t**.9, .36+.03*t), (s*x, -2.05+.05*t, .43-.02*t), .20-.05*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        fender(B, s)
        # a stub of a wing, for the looks: it was cheaper than a real one
        B.blade([((s*(1.16+.42*t), -.55-.75*t**.8, .37+.035*t), (s*(1.16+.42*t), -1.75-.10*t, .37+.035*t), .060-.040*t, (0, 1)) for t in np.linspace(0, 1, 6)], 'wing', n=8, side=s)
        # silver rail along the cockpit, and two exhaust pipes that lead nowhere
        B.tube([(s*(HULL.wr(f)+.020), f, HULL.zr(f)+.004) for f in np.linspace(1.50, -1.6, 24)], [.004]+[.010]*22+[.004], 'spoiler', 8)
        for k in range(4):
            f = 2.30-k*.20; w = HULL.w(f)
            B.tube([(s*(w-.055), f+.03, .455), (s*(w+.028), f-.02, .435), (s*(w+.050), f-.10, .37), (s*(w+.045), f-.22, .30), (s*(w+.012), f-.34, .255)], .021, 'spoiler', 10)
    jet(B, (0, MID_F, MID_Z), MID_JET, seg=28, vanes=10)
    # bumper: a silver blade below the grille
    B.blade([((x, NOSE+.10-.55*(abs(x)/.34)**2.2, .165), (x, NOSE-.04-.55*(abs(x)/.34)**2.2, .165), .042, (0, 1)) for x in np.linspace(-.34, .34, 13)], 'spoiler', n=7, side=1, cap_root=True)
    pad(B, (0, 2.05, .110), .20); pad(B, (0, -.55, .110), .375, 36)
    return B, G
