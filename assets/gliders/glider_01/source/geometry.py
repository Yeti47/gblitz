"""Glider 01 - geometry. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

NACX, NACZ = 1.32, 0.43
HULL = Fuselage(
    [3.95,3.9,3.78,3.6,3.35,3.05,2.75,2.45,2.15,1.88,1.74,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
            -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.3,-2.42,-2.45], can_f=1.62, can_r=-0.42,
    w=curve([(3.95,.05),(3.6,.13),(3.0,.24),(2.2,.36),(1.4,.47),(.5,.56),(-.6,.60),(-1.6,.56),(-2.45,.43)]),
    zc=curve([(3.95,.255),(3.0,.30),(2.0,.355),(.5,.41),(-1,.45),(-2.45,.50)]),
    wr=curve([(3.95,.018),(3.0,.07),(2.2,.105),(1.62,.13),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.315),(-2.45,.20)]),
    zr=curve([(3.95,.285),(3.0,.385),(2.2,.475),(1.62,.54),(.7,.615),(-.4,.665),(-1.4,.67),(-2.45,.64)]),
    H=curve([(3.95,.004),(3.0,.012),(2.0,.018),(1.62,.025),(1.3,.12),(.9,.255),(.45,.36),(0,.405),(-.42,.405),(-1.1,.32),(-1.8,.20),(-2.45,.12)]),
    zb=curve([(3.95,.225),(3.2,.17),(2.5,.13),(2.0,.12),(-1.9,.12),(-2.45,.22)]),
    wb=curve([(3.95,.025),(3.2,.10),(2.2,.25),(1.4,.33),(.3,.42),(-1.2,.46),(-2.45,.30)]),
)
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_L': (1.32, -2.88, .435), 'Socket_Jet_R': (-1.32, -2.88, .435), 'Socket_Jet_C': (0, -2.66, .47),
           'Socket_Pad_Front': (0, 1.95, .058), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (1.32, .28, .096), 'Socket_Pad_FR': (-1.32, .28, .096),
           'Socket_Pad_RL': (1.32, -1.38, .082), 'Socket_Pad_RR': (-1.32, -1.38, .082), 'Socket_Pilot_Eye': (0, .02, .86)}

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G)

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
            rows.append([(s*(xc+w*math.cos(q)), fs_-.09*(1-t)**3*math.sin(q)*0, HULL.surf(xc+w*math.cos(q), fs_)-.012+(hh+.012)*math.sin(q)**.7) for q in np.linspace(0, math.pi, 11)])
        ids = B.grid(rows, 'nacelle', flip=s > 0)
        inn = [(s*(.435+.050*math.cos(q)), -1.024, HULL.surf(.435+.050*math.cos(q), -1.02)-.012+.078*math.sin(q)**.7) for q in np.linspace(0, math.pi, 11)]
        B.grid([rows[0], inn, [(px_, pf_-.035, pz_-.002) for px_, pf_, pz_ in inn]], lambda i, j: 'trim' if i == 0 else 'intake', flip=s < 0)
        B.cap([B.vert((px_, pf_-.035, pz_-.002)) for px_, pf_, pz_ in inn], 'intake', s < 0)
        B.box((s*.085, 3.32, HULL.surf(.085, 3.32)+.001), (.030, .20, .016), 'lens', .006, rot=.13)
    B.tube([(0, 3.90, .256), (0, 4.16, .250)], [.011, .004], 'trim', 6)
    return B, G
