"""Glider 06 - geometry: a swan as a valkyrie. A neck like the prow of a longship, arched wings of single feathers, spears that run through the engines, and a row of round shields. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

ENGINE_X = .6
ENG, ENG_F, ENG_JET = (1.03, .41), -2.28, .225      # x, z; rear end; radius
MAIN_F, MAIN_Z, MAIN_JET = -2.49, .60, .365
HULL = Fuselage(
    [4.14,4.125,4.07,3.98,3.89,3.80,3.70,3.60,3.50,3.40,3.28,3.15,3.0,2.85,2.7,2.55,2.4,2.25,2.1,1.95,1.82,1.72] + [1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.46,-2.5], can_f=1.62, can_r=-0.42,
    w=curve([(4.14,.034),(4.08,.058),(3.95,.082),(3.75,.118),(3.55,.150),(3.35,.138),(3.1,.130),(2.8,.155),(2.5,.225),(2.1,.36),(1.6,.51),(1.0,.63),(.2,.70),(-1.0,.70),(-1.9,.59),(-2.5,.46)]),
    zc=curve([(4.14,.872),(4.0,.920),(3.85,.975),(3.6,1.035),(3.4,1.000),(3.1,.830),(2.8,.620),(2.5,.485),(2.1,.415),(1.6,.40),(.5,.41),(-1.5,.46),(-2.5,.58)]),
    wr=curve([(4.14,.014),(4.0,.038),(3.85,.052),(3.6,.080),(3.4,.072),(3.1,.062),(2.8,.070),(2.4,.095),(1.9,.125),(1.62,.14),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.34),(-2.5,.28)]),
    zr=curve([(4.14,.898),(4.0,.985),(3.85,1.070),(3.65,1.150),(3.5,1.160),(3.35,1.120),(3.1,.965),(2.8,.755),(2.5,.610),(2.2,.555),(1.95,.545),(1.62,.550),(.7,.62),(-.4,.665),(-1.4,.75),(-2.5,.83)]),
    H=curve([(4.14,.003),(3.9,.014),(3.6,.030),(3.3,.022),(2.0,.022),(1.62,.025),(1.3,.115),(.9,.24),(.45,.34),(0,.385),(-.42,.385),(-1.1,.32),(-1.8,.22),(-2.5,.13)]),
    zb=curve([(4.14,.846),(4.0,.868),(3.8,.888),(3.55,.880),(3.35,.780),(3.1,.590),(2.8,.375),(2.5,.225),(2.2,.150),(1.8,.12),(-1.8,.12),(-2.5,.24)]),
    wb=curve([(4.14,.016),(4.0,.036),(3.8,.060),(3.5,.070),(3.1,.045),(2.7,.050),(2.3,.13),(1.8,.26),(1.0,.40),(.2,.46),(-1.2,.46),(-2.5,.28)]),
    engine=(MAIN_Z, MAIN_JET*.9), cuts=(2.55, 1.62),
)
GLASS = (.10, .065, .02, 1)                         # honey
ARM = [(.52, .30, .55), (1.05, .78, 1.30), (1.75, .62, 1.62), (2.04, -.42, 1.20)]             # control points of the wing's front edge
SHIELDS, SHIELD_X, SHIELD_R = (.10, -.47, -1.04), 1.285, .315
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (ENG[0], -2.51, ENG[1]+.005, .69), 'Socket_Jet_R': (-ENG[0], -2.51, ENG[1]+.005, .69), 'Socket_Jet_C': (0, -2.87, MAIN_Z, 1.12),
           'Socket_Pad_Front': (0, 1.55, .058, .85), 'Socket_Pad_Center': (0, -.55, .058, 1.08), 'Socket_Pad_FL': (ENG[0], .05, .085, .75), 'Socket_Pad_FR': (-ENG[0], .05, .085, .75),
           'Socket_Pad_RL': (ENG[0], -1.45, .080, .80), 'Socket_Pad_RR': (-ENG[0], -1.45, .080, .80), 'Socket_Pilot_Eye': (0, .02, .86)}

def bezier(p, t):
    p = np.array(p, float); return (1-t)**3*p[0]+3*t*(1-t)**2*p[1]+3*t*t*(1-t)*p[2]+t**3*p[3], 3*(1-t)**2*(p[1]-p[0])+6*t*(1-t)*(p[2]-p[1])+3*t*t*(p[3]-p[2])

def feather(B, s, base, direction, length, width, part, slope=0., thick=.022, bend=0., n=5):
    """A thin blade with a rounded tip. slope: how steeply the wing rises there; bend: how far the tip curves up."""
    d = np.array(direction, float); d /= np.linalg.norm(d); e = np.array([-d[1], d[0]]); e /= np.linalg.norm(e); secs = []
    for t in (0, .3, .6, .78, .9, .97, 1):
        w = width*(.72+.28*math.sin(math.pi*min(1, t*.75)))*math.sqrt(max(0, 1-max(0, (t-.60)/.40)**2.4))+.004
        c = np.array(base, float)+np.array([*(d[:2]*length*t), (d[2] if len(d) > 2 else 0)*length*t+bend*t*t])
        lift = lambda q: (s*(c[0]+e[0]*w*q), c[1]+e[1]*w*q, c[2]+slope*e[0]*w*q)
        secs.append((lift(.5), lift(-.5), thick*(1-.6*t), (-slope*s, 1)))
    B.blade(secs, part, n=n, te=.05, side=s, cap_root=True)

def wing(B, s):
    """An armoured arm that carries two layers of feathers."""
    secs = []
    for t in np.linspace(0, 1, 15):
        p, d = bezier(ARM, t); c = .30*(1-t)**.6+.035; slope = d[2]/max(d[0], .25)
        secs.append(((s*p[0], p[1]+.05, p[2]), (s*p[0], p[1]-c, p[2]-.02), .13*(1-t)**.7+.030, (-slope*s, 1)))
    B.blade(secs, 'spoiler', n=8, side=s)
    for layer, (count, t0, long, wide, drop) in enumerate(((13, .16, 1.0, .235, .030), (11, .14, .50, .235, -.018))):
        for i in range(count):
            q = i/(count-1); t = t0+(1-t0)*q; p, d = bezier(ARM, t); slope = float(np.clip(d[2]/max(d[0], .25), -1.6, 1.6))
            a = math.radians(2+44*q**1.5)                                   # the outer ones point outwards
            L = long*(1.18+.42*math.sin(math.pi*min(1, q*1.15))-.18*q)
            feather(B, s, (p[0], p[1]-.06, p[2]-drop-.004*i), (math.sin(a), -math.cos(a), -.10-.10*q), L, wide*(1-.18*q), 'wing', slope*.75, bend=.05+.10*q)

def nacelle(B, s):
    A = curve([(.62,.205),(.3,.238),(-.8,.250),(-1.7,.245),(-2.28,.232)]); T = curve([(.62,.205),(.3,.235),(-.8,.245),(-1.7,.240),(-2.28,.230)])
    U = curve([(.62,.205),(.3,.245),(-.8,.258),(-1.7,.258),(-2.28,.230)]); NB = curve([(.62,2.0),(.2,2.7),(-1.7,2.7),(-2.28,2.0)]); NS = 28
    def ring(f, scale=1., df=0.):
        row = []
        for j in range(NS):
            q = 2*math.pi*j/NS + math.pi/2; c, z = math.cos(q), math.sin(q); n = 2.0 if z > 0 else NB(f)
            row.append((s*(ENG[0]+A(f)*scale*math.copysign(abs(c)**(2/n), c)), f+df, ENG[1]+(T(f) if z > 0 else U(f))*scale*math.copysign(abs(z)**(2/n), z)))
        return row
    col = NS//4; fl = s > 0
    B.grid([ring(f) for f in (.62,.60,.53,.40,.2,-.1,-.45,-.85,-1.25,-1.6,-1.9,-2.12,-2.28)] + [ring(-2.28, .985, -.012), ring(-2.28, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(.62), ring(.62, .92, .012), ring(.62, .84, -.015), ring(.52, .80, -.02), ring(.25, .72, -.02), ring(-.05, .64, -.02)],
                 lambda i, j: 'trim' if i < 2 else 'intake', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(2,))
    B.cap(lip[-1], 'intake', not fl)
    jet(B, (s*ENG[0], ENG_F, ENG[1]+.005), ENG_JET, seg=26, vanes=10)
    pad(B, (s*ENG[0], .05, .145), .185, 26); pad(B, (s*ENG[0], -1.45, .140), .20, 26)
    # the spear: its shaft comes out of the intake
    B.revolve((s*ENG[0], 0, ENG[1]), 'f', [(.050,-.12),(.050,1.70),(.072,1.72),(.072,1.80),(.054,1.82),(.054,1.90),(.040,1.98),(0,2.06)], 14, 'spoiler', flip=False)
    for up in (0, 1):                                                       # two crossed blades, so it is a spearhead from every side
        secs = []
        for t in (0, .06, .14, .24, .36, .5, .64, .78, .9, 1):
            f = 1.86+.86*t; w = (.145 if not up else .075)*(math.sin(math.pi*min(1, t/.24)/2) if t < .24 else (1-((t-.24)/.76)**1.35))+.003
            a, b = ((s*(ENG[0]+w), f, ENG[1]), (s*(ENG[0]-w), f, ENG[1])) if not up else ((s*ENG[0], f, ENG[1]+w), (s*ENG[0], f, ENG[1]-w))
            secs.append((a, b, .045*(1-.8*t), (0, 1) if not up else (1, 0)))
        B.blade(secs, 'spoiler', n=7, te=.02, side=-s if not up else 1)

def shield(B, s, f0, tilt=.10):
    """A round shield, facing outwards: rim, face, and boss."""
    seg = 24; prof = [(1.0,-.035),(1.0,.014),(.97,.026),(.90,.026),(.885,.014),(.31,.040),(.30,.060),(.22,.105),(.12,.128),(0,.134)]; rows = []
    for r, o in prof:
        rows.append([(s*(SHIELD_X+o-tilt*(math.sin(q)*r*SHIELD_R)*.6), f0+math.cos(q)*r*SHIELD_R+.12*o, .43+math.sin(q)*r*SHIELD_R) for q in np.linspace(0, 2*math.pi, seg, False)])
    B.grid(rows, 'spoiler', closed=True, flip=s > 0, us=[2+r for r, _ in prof], seam_cols=(0,))

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)
    for s in (1, -1):
        # shoulders
        secs = []
        for t in np.linspace(0, 1, 7):
            x = .40+(1.00-.40)*t
            secs.append(((s*x, 1.45-1.35*t**.6, .40), (s*x, -1.95, .45-.02*t), .22-.08*t, (0, 1)))
        B.blade(secs, 'wing', n=10, side=s)
        nacelle(B, s); wing(B, s)
        for f0 in SHIELDS: shield(B, s, f0)
        # the wings of the helmet
        for k, (a, L) in enumerate(((4, .40), (20, .50), (36, .54))):
            feather(B, s, (.105+.012*k, 3.52-.05*k, 1.045+.030*k), (.20+.05*k, -math.cos(math.radians(a)), math.sin(math.radians(a))), L, .100, 'fin', slope=1.6, thick=.018, n=5)
        # tail: raised, and spread
        for k, a in enumerate((10, 25, 40)):
            feather(B, s, (.09+.10*k, -1.98+.03*k, 1.00-.045*k), (math.sin(math.radians(a)), -math.cos(math.radians(a)), .24-.04*k), .98-.10*k, .25, 'fin', slope=-.35, bend=.10, thick=.026)
    feather(B, 1, (0, -1.94, 1.03), (0, -1, .26), 1.04, .27, 'fin', bend=.10, thick=.03)
    jet(B, (0, MAIN_F, MAIN_Z), MAIN_JET)
    pad(B, (0, 1.55, .110), .21); pad(B, (0, -.55, .110), .40, 36)
    return B, G
