"""Glider 12 - geometry: a dart from the stock market. One huge booster and the horns of a bull. See modelling.py for the axes."""
import math
import numpy as np
from modelling import *

NOSE = 2.95                                         # where the barrel ends and the needle begins
JET_R, JET_F = .53, -2.27                           # the only jet
AXIS = .72                                          # height of the booster
HULL = Fuselage(
    [NOSE,2.90,2.80,2.65,2.48,2.30,2.12,1.95,1.80,1.70,1.62,1.55,1.42,1.28,1.12,.95,.78,.6,.4,.2,0,-.18,-.34,-.42,
     -.52,-.66,-.82,-1.0,-1.2,-1.4], can_f=1.62, can_r=-0.42,
    w=curve([(NOSE,.082),(2.6,.140),(2.1,.215),(1.62,.300),(1.0,.420),(.3,.500),(-.4,.500),(-1.0,.400),(-1.4,.340)]),
    zc=curve([(NOSE,.360),(1.6,.375),(0,.420),(-1.4,.550)]),
    wr=curve([(NOSE,.040),(2.3,.105),(1.62,.140),(1.2,.225),(.7,.315),(.1,.360),(-.5,.360),(-1.4,.240)]),
    zr=curve([(NOSE,.428),(2.3,.500),(1.62,.545),(.7,.610),(-.4,.660),(-1.4,.700)]),
    H=curve([(NOSE,.014),(2.2,.024),(1.62,.025),(1.3,.115),(.9,.240),(.45,.340),(0,.385),(-.42,.385),(-1.0,.220),(-1.4,.120)]),
    zb=curve([(NOSE,.282),(2.4,.185),(1.9,.120),(-.9,.120),(-1.2,.240),(-1.4,.300)]),
    wb=curve([(NOSE,.040),(1.9,.170),(1.4,.240),(.3,.360),(-.9,.360),(-1.4,.200)]),
)
GLASS = (.10, .045, .010, 1)                        # amber
COINS = [(.80, -.26), (1.15, -1.34)]                # x, f of the stacks that hold the pads
FLIGHT = math.radians(50)                           # how steep the dart's flights are
# attachment points: (x, f, z), optionally followed by a scale for the effects there
SOCKETS = {'Socket_Jet_C': (0, -2.80, AXIS, 1.60),
           'Socket_Pad_Front': (0, 1.45, .058, .75), 'Socket_Pad_Center': (0, -.50, .058, 1.05), 'Socket_Pad_FL': (COINS[0][0], COINS[0][1], .078, .85), 'Socket_Pad_FR': (-COINS[0][0], COINS[0][1], .078, .85),
           'Socket_Pad_RL': (COINS[1][0], COINS[1][1], .078, .85), 'Socket_Pad_RR': (-COINS[1][0], COINS[1][1], .078, .85), 'Socket_Pilot_Eye': (0, .02, .86)}
ENGINE_X = .6                                       # there is no engine at the side: the stacks of coins get these collision hulls

# distance from the middle, leading edge, trailing edge, height, thickness
WING = [(.36, 1.22, -2.00, .400, .13), (.45, .88, -2.00, .405, .14), (.62, .45, -1.99, .400, .13), (.90, -.12, -1.98, .388, .105), (1.25, -.78, -2.00, .372, .080), (1.55, -1.32, -2.08, .358, .056), (1.74, -1.66, -2.20, .348, .036), (1.84, -1.98, -2.32, .342, .014)]

def needle(B):
    """The steel tip of the dart, and the collar that holds it."""
    B.revolve((0, 0, .360), 'f', [(0, 4.06), (.007, 4.03), (.015, 3.75), (.024, 3.35), (.031, 3.14), (.052, 3.12), (.058, 3.09), (.058, 3.04), (.050, 3.03), (.050, 3.01), (.082, 2.99), (.092, 2.97), (.092, 2.91), (.084, 2.89)], 28, ['spoiler']*4+['trim']*9, flip=True)

def booster(B):
    """A rocket engine that is much too large. Its mouth swallows the end of the hull."""
    c = (0, 0, AXIS)
    B.revolve(c, 'f', [(.10, -1.34), (.515, -1.34), (.525, -1.05), (.555, -.88), (.580, -.845), (.605, -.860), (.622, -.93), (.630, -1.05), (.632, -1.56), (.645, -1.572), (.645, -1.868), (.632, -1.88), (.628, -2.00), (.600, -2.15), (.560, -2.24), (.47, -2.25)], 64,
              ['fan', 'intake', 'intake', 'spoiler', 'spoiler', 'spoiler']+['hull']*8+['trim'], flip=True)
    for k in range(18):                             # guide vanes
        a = 2*math.pi*(k+.5)/18; beam(B, (.28*math.cos(a), -1.18, AXIS+.28*math.sin(a)), (.53*math.cos(a), -1.14, AXIS+.53*math.sin(a)), (.012, .13), part='trim', side=(-math.sin(a), 0, math.cos(a)), chamfer=.1)
    jet(B, (0, JET_F, AXIS), JET_R, seg=56, vanes=18)

def flight(B, s):
    """A flight, as on every dart."""
    d = (math.cos(FLIGHT), math.sin(FLIGHT)); at = lambda r, f: (s*d[0]*r, f, AXIS+d[1]*r)
    B.blade([(at(r, le), at(r, te), th, (-d[1]*s, d[0])) for r, le, te, th in ((.56, -1.04, -2.16, .055), (.70, -1.25, -2.40, .050), (.86, -1.49, -2.62, .044), (1.02, -1.73, -2.80, .038), (1.18, -1.97, -2.94, .032), (1.30, -2.15, -3.00, .024), (1.36, -2.30, -2.97, .012))], 'fin', n=10, side=s)

def coins(B, x, f, seed):
    """A stack of coins with a pad below. Somebody was in a hurry."""
    rnd = np.random.RandomState(seed); R, T = .226, .056
    for k in range(6):
        z = .176+k*T; dx, df = rnd.uniform(-.009, .009, 2) if k else (0, 0)
        B.revolve((x+dx, f+df, z), 'z', [(0, T-.006), (R*.80, T-.006), (R*.83, T-.001), (R-.008, T-.001), (R, T-.009), (R, .008), (R-.008, 0), (R*.4, 0)], 40, 'nacelle')
    pad(B, (x, f, .130), .205)

def horns(B, s):
    """The horns of a bull. They point upwards, like every forecast."""
    P = [(.16, 2.02, .385), (.27, 2.02, .392), (.40, 2.045, .400), (.52, 2.12, .418), (.60, 2.24, .448), (.635, 2.38, .490), (.632, 2.52, .545), (.610, 2.64, .605), (.585, 2.72, .655)]
    B.tube([(s*x, f, z) for x, f, z in P], [.070, .068, .064, .058, .050, .041, .030, .018, .004], 'spoiler', 20)
    B.tube([(s*.255, 2.02, .391), (s*.300, 2.022, .394)], .078, 'trim', 20)

def bell(B):
    """The opening bell."""
    c = (0, -.665, 1.075)
    B.revolve(c, 'z', [(0, .165), (.028, .163), (.045, .150), (.053, .120), (.058, .070), (.070, .030), (.092, .004), (.094, -.004), (.084, -.004), (.060, .030), (.046, .100), (0, .120)], 32, ['spoiler']*8+['duct']*3)
    B.revolve((0, -.665, 1.062), 'z', [(.022*math.sin(q), .022*math.cos(q)) for q in np.linspace(0, math.pi, 7)], 14, 'trim')
    for s in (1, -1): beam(B, (s*.125, -.665, .90), (s*.118, -.665, 1.262), (.026, .040), part='trim')
    beam(B, (-.140, -.665, 1.262), (.140, -.665, 1.262), (.040, .026), part='trim', side=(0, 1, 0))

def parachute(B):
    """It is golden, and there is only one."""
    loop = lambda x, a, b, z: [(-x, a, z), (x, a, z), (x, b, z), (-x, b, z)]
    solid(B, [loop(.225, -1.00, -1.52, 1.27), loop(.235, -.99, -1.53, 1.395), loop(.215, -1.01, -1.51, 1.440), loop(.180, -1.05, -1.47, 1.455)], 'bulkhead')
    for f in (-1.10, -1.42):
        solid(B, [[(x, f+d, z) for x, z in ((-.243, 1.28), (-.243, 1.398), (-.220, 1.448), (-.182, 1.464), (.182, 1.464), (.220, 1.448), (.243, 1.398), (.243, 1.28))] for d in (.024, -.024)], 'trim')
        beam(B, (.02, f, 1.468), (.10, f, 1.468), (.066, .016), part='spoiler', side=(0, 1, 0))
    B.tube([(-.13, -1.53, 1.36), (-.13, -1.560, 1.352), (-.13, -1.575, 1.335)], .007, 'trim', 8)
    a = np.linspace(0, 2*math.pi, 22); B.tube([(-.13+.040*math.sin(q), -1.575, 1.295+.040*math.cos(q)) for q in a], .008, 'lens', 8)       # the ripcord

def build():
    B, G = Builder(), Builder()
    HULL.build(B, G); needle(B); booster(B); bell(B); parachute(B)
    for s in (1, -1):
        B.blade([((s*x, le, z), (s*x, te, z-.010), th, (.04*s, 1)) for x, le, te, z, th in WING], 'wing', n=12, side=s)
        flight(B, s); horns(B, s)
        for k, (x, f) in enumerate(COINS): coins(B, s*x, f, 2*k+(s > 0))
    pad(B, (0, 1.45, .110), .185); pad(B, (0, -.50, .110), .350, 36)
    return B, G
