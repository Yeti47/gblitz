"""Glider 03 - geometry: a phoenix. Hooked beak, rising wings of flame, a crest, and a cluster of three engines. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

NACX, NACZ = .86, .43
SIDE_JET, TOP_JET = .345, .225                      # radii: the big ones are for its top speed
SIDE_F, TOP_F, TOP_Z = -2.42, -2.49, .66
HULL = Fuselage(
    [3.42,3.39,3.32,3.2,3.02,2.8,2.55,2.3,2.05,1.85,1.74,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.46,-2.5], can_f=1.62, can_r=-0.42,
    w=curve([(3.42,.04),(3.2,.15),(2.7,.29),(2.0,.42),(1.2,.54),(.3,.62),(-1.0,.60),(-2.0,.50),(-2.5,.42)]),
    zc=curve([(3.42,.120),(3.2,.21),(2.8,.29),(2.0,.35),(.5,.40),(-1.5,.44),(-2.5,.50)]),
    wr=curve([(3.42,.014),(3.1,.07),(2.4,.12),(1.62,.14),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.33),(-2.5,.27)]),
    zr=curve([(3.42,.150),(3.3,.255),(3.05,.355),(2.6,.435),(2.0,.50),(1.62,.545),(.7,.61),(-.4,.655),(-1.4,.70),(-2.5,.76)]),
    H=curve([(3.42,.004),(3.0,.022),(2.0,.022),(1.62,.025),(1.3,.115),(.9,.24),(.45,.34),(0,.385),(-.42,.385),(-1.1,.33),(-1.8,.24),(-2.5,.15)]),
    zb=curve([(3.42,.095),(3.25,.135),(2.9,.140),(2.0,.12),(-1.9,.12),(-2.5,.24)]),
    wb=curve([(3.42,.018),(3.0,.11),(2.2,.25),(1.4,.34),(.3,.42),(-1.2,.42),(-2.5,.28)]),
    engine=(TOP_Z, TOP_JET*.9),
)
GLASS = (.09, .035, .012, 1)                        # smoked amber
# tongues of flame from front to rear: root f, tip (x, f, z), chord at the root
FLAMES = [(.42, (2.34, -1.50, .74), 1.12), (-.42, (2.26, -2.34, 1.08), .98), (-1.16, (1.92, -3.02, 1.42), .84)]
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (NACX, -2.78, .435, 1.05), 'Socket_Jet_R': (-NACX, -2.78, .435, 1.05), 'Socket_Jet_C': (0, -2.73, TOP_Z, .68),
           'Socket_Pad_Front': (0, 1.95, .058, .85), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (NACX, .05, .078, .85), 'Socket_Pad_FR': (-NACX, .05, .078, .85),
           'Socket_Pad_RL': (NACX, -1.42, .068, .95), 'Socket_Pad_RR': (-NACX, -1.42, .068, .95), 'Socket_Pilot_Eye': (0, .02, .86)}

def flame(root, tip, chord, s):
    """One tongue: its edges sway like fire, and it bends upwards, ever steeper, into a point."""
    x0, z0 = 1.04, .47; secs = []
    for t in (0, .1, .2, .3, .4, .5, .6, .7, .78, .86, .92, .97, 1):
        x = x0 + (tip[0]-x0)*t; z = z0 + (tip[2]-z0)*t**1.9
        c = chord*((1-t)**.8*(1-.16*math.sin(2*math.pi*t))) + .025
        le = root + (tip[1]+.025-root)*t**1.25 + .07*math.sin(2*math.pi*t)*(1-t)
        slope = (tip[2]-z0)*1.9*t**.9/(tip[0]-x0)
        secs.append(((s*x, le, z), (s*x, le-c, z-.01), .085-.066*t, (-slope*s, 1)))
    return secs

def nacelle(B, s):
    N_a = curve([(1.12,.25),(.8,.30),(.2,.345),(-.9,.375),(-1.8,.37),(-2.42,.355)])
    N_t = curve([(1.12,.17),(.8,.22),(.2,.30),(-.9,.36),(-1.8,.365),(-2.42,.35)])
    N_b = curve([(1.12,.20),(.8,.25),(.2,.295),(-.9,.305),(-1.8,.315),(-2.42,.35)])
    N_n = curve([(1.12,3.4),(.2,3.2),(-1.3,2.6),(-2.42,2.02)])
    NS = 32
    def ring(f, scale=1., df=0.):
        a, t, b, n = N_a(f)*scale, N_t(f)*scale, N_b(f)*scale, N_n(f); row = []; rake = math.exp(-((f-1.12)/.5)**2)
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q)
            x = a*math.copysign(abs(c)**(2/n), c); z = (t if z > 0 else b)*math.copysign(abs(z)**(2/n), z)
            row.append((s*(NACX+x), f+df-rake*(.55*z+.45*x), NACZ+z))      # an open mouth: the lower lip is in front
        return row
    col = NS//4; fl = s > 0
    B.grid([ring(f) for f in (1.12,1.09,1.01,.87,.68,.42,.12,-.25,-.65,-1.05,-1.45,-1.8,-2.1,-2.3,-2.42)] + [ring(-2.42, .985, -.012), ring(-2.42, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(1.12), ring(1.12, .93, .012), ring(1.12, .86, -.015), ring(1.02, .82, -.02), ring(.74, .74, -.02), ring(.42, .66, -.02)],
                 lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(2,))
    B.cap(lip[-1], 'intake', not fl)
    jet(B, (s*NACX, SIDE_F, NACZ+.005), SIDE_JET)
    pad(B, (s*NACX, .05, .130), .24); pad(B, (s*NACX, -1.42, .120), .27)

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    for s in (1, -1):
        # shoulders: short and thick, they carry the engines
        secs = []
        for t in np.linspace(0, 1, 6):
            x = .36 + (.74-.36)*t
            secs.append(((s*x, 1.72-1.05*t**.8, .37+.05*t), (s*x, -2.05, .44), .22-.05*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        for root, tip, chord in FLAMES:
            B.blade(flame(root, tip, chord, s), 'wing', n=8, side=s)
        nacelle(B, s)
        # collar: a small flame on either side of the neck
        B.blade([((s*(.20+.62*t), 2.62-.62*t**1.2, .300+.24*t**1.9), (s*(.20+.62*t), 2.10-.18*t, .300+.24*t**1.9), .055-.038*t, (-.75*t**.9*s, 1)) for t in np.linspace(0, .94, 7)]
                + [((s*.82, 1.98, .54), (s*.82, 1.92, .54), .012, (-.75*s, 1))], 'fin', n=7, side=s)
    # crest: three plumes on the back, every one higher than the last
    for front, height, length in ((-.62, .20, .50), (-1.06, .33, .62), (-1.56, .50, .74)):
        base = HULL.surf(0, front-length*.5)-.06
        B.blade([((0, front-(length*1.15)*t**1.2, base+(height+.06)*t), (0, front-(length*1.15)*t**1.2-length*(1-t)**.8-.03, base-.01+(height+.06)*t), .060-.044*t, (1, 0)) for t in np.linspace(0, 1, 6)], 'fin', n=7, side=-1)
    jet(B, (0, TOP_F, TOP_Z), TOP_JET, seg=28, vanes=10)
    pad(B, (0, 1.95, .110), .20); pad(B, (0, -.55, .110), .385, 36)
    return B, G
