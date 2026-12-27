"""The shape of the LD-900 and of its Premium Pro version. It is the same glider: the expensive one only has more of everything. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

PODX, STEM_R, POD_F = 1.14, .232, -2.42             # the engines: like a pair of earbuds, with the sound at the wrong end
MID_F, MID_Z, MID_JET = -2.62, .56, .205            # the third engine, for those who paid for it
ENGINE_X = .8                                       # what is farther out belongs to the engines' collision hulls
POD_r = curve([(1.02,.180),(1.0,.212),(.93,.262),(.82,.302),(.65,.332),(.42,.342),(.18,.325),(-.05,.290),(-.28,.255),(-.52,.238),(-.9,STEM_R),(POD_F,STEM_R)])
POD_z = curve([(1.02,.455),(.4,.465),(-.6,.425),(POD_F,.420)])
LENS = .062                                         # radius of a camera

def hull(pro):
    rear = lambda base, more: more if pro else base
    return Fuselage(
        [3.30,3.29,3.26,3.20,3.10,2.95,2.75,2.5,2.25,2.0,1.82,1.72,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
         -.52,-.7,-.9,-1.12,-1.35,-1.6,-1.85,-2.1,-2.35]+rear([-2.52,-2.62,-2.67,-2.69], [-2.55,MID_F]), can_f=1.62, can_r=-0.42,
        w=curve([(3.30,.055),(3.29,.095),(3.26,.150),(3.20,.215),(3.10,.280),(2.95,.340),(2.7,.402),(2.2,.478),(1.6,.532),(1.0,.575),(.3,.608),(-.6,.595)]+rear([(-1.5,.47),(-2.1,.32),(-2.45,.20),(-2.62,.105),(-2.69,.03)], [(-1.2,.55),(-2.0,.40),(MID_F,.27)])),
        zc=curve([(3.30,.330),(3.1,.335),(2.0,.36),(.5,.40),(-1.5,.45)]+rear([(-2.69,.52)], [(MID_F,.52)])),
        wr=curve([(3.30,.018),(3.26,.045),(3.20,.070),(3.0,.105),(2.4,.135),(1.62,.150),(1.2,.225),(.7,.315),(.1,.36),(-.5,.36),(-1.2,.31)]+rear([(-2.2,.14),(-2.60,.045),(-2.69,.012)], [(MID_F,.145)])),
        zr=curve([(3.30,.345),(3.26,.378),(3.20,.405),(3.10,.436),(2.9,.474),(2.5,.520),(2.0,.556),(1.62,.576),(.7,.62),(-.4,.655),(-1.4,.67)]+rear([(-2.3,.625),(-2.60,.560),(-2.69,.525)], [(MID_F,.69)])),
        H=curve([(3.30,.003),(3.2,.012),(3.0,.022),(2.0,.030),(1.62,.026),(1.3,.112),(.9,.237),(.45,.337),(0,.382),(-.42,.382),(-1.1,.30),(-1.8,.17)]+rear([(-2.4,.05),(-2.69,.004)], [(MID_F,.07)])),
        zb=curve([(3.30,.315),(3.26,.283),(3.20,.255),(3.10,.222),(2.9,.180),(2.5,.140),(2.0,.12),(-1.7,.12)]+rear([(-2.3,.30),(-2.60,.450),(-2.69,.505)], [(MID_F,.335)])),
        wb=curve([(3.30,.020),(3.26,.052),(3.20,.085),(3.0,.155),(2.2,.27),(1.4,.35),(.3,.42),(-1.2,.40)]+rear([(-2.3,.17),(-2.69,.012)], [(MID_F,.15)])),
        engine=(MID_Z, MID_JET*.9) if pro else None,
    )

def sockets(pro):
    """Attachment points: (x, f, z), optionally followed by a scale for the effects there."""
    s = {'Socket_Jet_L': (PODX, -2.67, .420, .69), 'Socket_Jet_R': (-PODX, -2.67, .420, .69),
         'Socket_Pad_Front': (0, 2.05, .058, .85), 'Socket_Pad_Center': (0, -.55, .058), 'Socket_Pad_FL': (PODX, .38, .078, .8), 'Socket_Pad_FR': (-PODX, .38, .078, .8),
         'Socket_Pad_RL': (PODX, -1.45, .088, .75), 'Socket_Pad_RR': (-PODX, -1.45, .088, .75), 'Socket_Pilot_Eye': (0, .02, .86)}
    return {**s, 'Socket_Jet_C': (0, -2.84, MID_Z, .62)} if pro else s

def petal(B, root, direction, middle, chord, length, sweep, thick, part, s, up, taper=.62):
    """A wing with a round end. root: x, z; direction: where it points in x, z; middle: f of the middle of its root."""
    d = np.array(direction, float)/math.hypot(*direction); secs = []
    for t in np.sin(np.linspace(0, math.pi/2, 13)):
        c = max(.012, chord*(1+(taper-1)*t)*math.sqrt(max(0, 1-t**5))); m = middle-sweep*t
        x, z = root[0]+d[0]*length*t, root[1]+d[1]*length*t
        secs.append(((s*x, m+c/2, z), (s*x, m-c/2, z), max(.008, thick*(1-.55*t)*min(1, c/chord*1.6)), (-d[1]*s, d[0]) if up else (d[1], -d[0]*s)))
    B.blade(secs, part, n=10, side=s if up else -1)

def pod(B, s):
    NS = 36; ring = lambda f, k=1., df=0.: [(s*(PODX+POD_r(f)*k*math.cos(q)), f+df, POD_z(f)+POD_r(f)*k*math.sin(q)) for q in (2*math.pi*j/NS+math.pi/2 for j in range(NS))]
    fl = s > 0; col = NS//4; stations = [1.02,1.0,.96,.90,.82,.72,.58,.42,.26,.10,-.06,-.22,-.38,-.55,-.75,-1.0,-1.35,-1.7,-2.0,-2.25,POD_F]
    B.grid([ring(f) for f in stations] + [ring(POD_F, .97, -.012), ring(POD_F, .86, -.005)], 'nacelle', closed=True, flip=fl, seam_cols=(col,))
    lip = B.grid([ring(1.02), ring(1.02, .93, .010), ring(1.02, .86, -.004), ring(1.02, .84, -.030)], 'spoiler', closed=True, flip=not fl, seam_cols=(col,), seam_rows=(0,))
    B.cap(lip[-1], 'fan', not fl)                     # a fine mesh in front of the intake
    jet(B, (s*PODX, POD_F-.02, .420), STEM_R*.955, seg=32, vanes=10)
    pad(B, (s*PODX, .38, .130), .22); pad(B, (s*PODX, -1.45, .140), .21)
    B.revolve((s*PODX, -1.45, .210), 'z', [(0, .012), (.17, .012), (.21, 0)], 30, 'pad', flip=True)      # wider than the engine above it

def bump(B, H, f, half, cameras, rise=.035):
    """The cameras: a plate with round corners on the back, and lenses that stand out even further."""
    tilt = (H.surf(0, f+half)-H.surf(0, f-half))/(2*half); top = max(H.surf(0, f+half)-tilt*half, H.surf(0, f))+rise; n = np.array([0, -tilt, 1.])/math.hypot(tilt, 1)
    at = lambda x, d, up=0.: (x+n[0]*up, f+d+n[1]*up, top+tilt*d+n[2]*up)
    def ring(k, up):
        row = []
        for q in np.linspace(0, 2*math.pi, 48, endpoint=False):
            c, z = math.cos(q), math.sin(q); row.append(at(half*k*math.copysign(abs(c)**(2/4.6), c), half*k*math.copysign(abs(z)**(2/4.6), z), up))
        return row
    ids = B.grid([ring(1, -.20), ring(1, -.012), ring(.975, 0)], 'trim', closed=True, flip=True, seam_cols=(0,)); B.cap(ids[-1], 'trim', True)
    for x, d, r in cameras:
        B.tube([at(x, d, -.01), at(x, d, .020), at(x, d, .026)], [r, r, r*.94], 'spoiler', 32)
        B.tube([at(x, d, 0), at(x, d, .030)], r*.80, 'lens', 32)

def assemble(pro):
    B, G = Builder(), Builder(); H = hull(pro); H.build(B, G)
    for s in (1, -1):
        petal(B, (.42, .385), (1, .05), -.80, 1.30, 1.72 if pro else 1.60, .62, .115, 'wing', s, True)
        pod(B, s)
        if pro: petal(B, (.30, .33), (1, .10), 2.28, .34, .62, .22, .045, 'wing', s, True, .5); petal(B, (.24, .66), (.62, 1), -1.98, .82, .86, .62, .062, 'fin', s, False)
        else: petal(B, (.17, .62), (.62, 1), -2.02, .62, .56, .40, .050, 'fin', s, False)
        # buttons: louder and quieter on one side, off on the other
        for f, length in ((1.16, .15), (.94, .15), (1.42, .07), (.66, .26), (.36, .10)) if pro else (((1.16, .15), (.94, .15)) if s > 0 else ((1.05, .22),)):
            B.box((s*(H.w(f)+.002), f, H.zc(f)), (.030, length, .034), 'spoiler', .008)
        if pro:                                       # rails of gold, above and below the band
            for dz in (-.047, .047): B.tube([(s*(H.w(f)-.004), f, H.zc(f)+dz) for f in np.linspace(3.02, -2.40, 34)], [.002]+[.0075]*32+[.002], 'spoiler', 8)
        else:                                         # the engines are not wireless
            path = bez((s*.52, 1.02, .50), (s*.74, 1.30, .80), (s*.90, .90, .70), 9)+bez((s*.90, .90, .70), (s*1.02, .62, .62), (s*1.10, .52, .815), 9)[1:]
            B.tube(path, .0135, 'yoke', 10); B.tube([path[0], path[1], path[2]], .021, 'yoke', 12); B.tube([path[-3], path[-2], path[-1]], .021, 'yoke', 12)
    if pro:
        jet(B, (0, MID_F, MID_Z), MID_JET, seg=28, vanes=10)
        bump(B, H, -1.17, .285, [(x*.170, d*.170, LENS*1.1) for d in (1, 0, -1) for x in (1, 0, -1)])       # nine, because eight were not professional
    else: bump(B, H, -1.02, .150, [(0, 0, LENS*1.55)])
    # what looks out of the bar in front of the windscreen, nobody knows
    top = H.surf(0, 1.80)
    B.tube([(-.055, 1.80, top+.004), (-.050, 1.80, top+.006), (.050, 1.80, top+.006), (.055, 1.80, top+.004)], [.012, .022, .022, .012], 'lens', 16)
    pad(B, (0, 2.05, .110), .20); pad(B, (0, -.55, .110), .375, 36)
    return B, G
