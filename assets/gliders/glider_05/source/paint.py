"""Glider 05 - livery: iridescent metal from midnight blue to purple, blades of tempered steel, and ghostly lights. Run by build.sh, see painting.py."""
from painting import *

# --- palette
ABYSS, NAVY, BLUE, AZURE = rgb('0A0B26'), rgb('14206E'), rgb('2350D8'), rgb('5C9BFF')
PLUM, PURPLE, ORCHID = rgb('2A0F52'), rgb('6A25C4'), rgb('B45CFF')
STEEL, SILVER, INK, GHOST, WISP = rgb('8F96B8'), rgb('E4E8FA'), rgb('07071A'), rgb('8FD0FF'), rgb('C48BFF')

paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, NAVY, .30, .85)
hull, wing, nac, fin = is_('hull'), is_('wing'), is_('nacelle'), is_('fin')
fan = fin & (z < .66) & (ax < .72) & (f < -2.2); ring = fin & ~fan
canard = wing & (f > 1.9); sickle = wing & ~canard & (ax > 1.12); shoulder = wing & ~canard & ~sickle
blade = ring | canard | sickle
an = np.arctan2(z-.42, ax-.96); arc = an*.28

def sheen(m, t):
    """The colours of a jewel beetle: they drift from blue to purple across the metal."""
    for lo, hi, c in ((0, .25, NAVY), (.22, .50, BLUE), (.48, .74, PURPLE), (.76, 1, PLUM)): mix(m*S(lo, hi, t), c, .27, .88)

drift = .55*noise(.9, 2)+.45*noise(2.3, 7)
sheen(hull, .50-.17*f+.9*(drift-.5)-.18*nz); sheen(nac, .55-.17*f+.9*(drift-.5)+.12*np.sin(an)); sheen(shoulder, .55-.2*f+.8*(drift-.5))

def waves(m, a, b, size, c):
    """Seigaiha, the traditional pattern of overlapping waves: concentric arcs, in rows that cover each other."""
    best = np.full(len(rough), 9., np.float32)
    row = np.floor(b/(size*.5))
    for k in (2, 1, 0):                                                 # the lower rows lie on top
        r = row-k; cx = (np.floor(a/size-.5*np.mod(r, 2))+.5+.5*np.mod(r, 2))*size; d = np.hypot(a-cx, b-r*size*.5)/(size*.5)
        best = np.where(d < 1, d, best)
    lines = np.max([line((best-q)*size*.5, .007) for q in (.34, .62, .93)], 0)*(best < 2); mix(m*lines, c, .22, .9)

around = np.arctan2(ax, z-.42)*.36                                       # along the hull's rounded back, in metres
waves(hull*(nz > .0)*(f < -.50)*(ax > .125), f, around, .20, STEEL)
waves(nac*S(-.10, -.14, f)*(f > -1.74), f, arc, .20, STEEL)

# --- the head: a dark beak, brush strokes along the neck, and the crane's red crown in purple
beak = f+.30*(z-.30); mix(hull*S(3.24-px, 3.24+px, beak), INK, .16, .8); mix(hull*line(beak-3.24, .014), SILVER, .2, 1)
crown = hull*(nz > .35)*inside(np.hypot((f-2.93)/2.2, ax)-.082); mix(crown, ORCHID, .25, .3); emi += crown[:, None]*WISP*.35
down = (np.minimum(v, 1-v)*46-12)/5                                     # on the hull: 0 at the canopy's rim, 1 at the widest point, 1.8 at the belly
flow = hull*S(3.20, 3.0, f)*S(.15, .6, f)
for k, (o, w) in enumerate(((.55, .026), (.86, .014), (1.12, .009))): mix(flow*line((down-o-.22*np.sin(f*2.3+.6+k*.3))*.22, w), SILVER, .18, 1)       # long brush strokes

# --- blades: dark steel, a wavy temper line, and a polished edge
te = 1-np.abs(v-.5)*2                                                   # 1 at the cutting edge
temper = te-.52-.07*np.sin(u*46)-.05*np.sin(u*27+1)-.05*(noise(9, 3)-.5)
mix(blade, rgb('3A3F78'), .30, 1); mix(blade*S(.25, .85, u)*.8, PURPLE, .28, 1); mix(blade*S(-.10, 0, temper), STEEL, .26, 1); mix(blade*S(0, .02, temper), SILVER, .12, 1)
mix(blade*line(te-.17, .035)*(u > .04)*(u < .80), INK, .4, .6)          # the groove along the back of a sword
wrap = np.where(ring, u, np.where(sickle, (ax-1.27)*.9, 9)); mix((ring | sickle)*S(.085, .080, wrap), INK, .5, .3)
mix((ring | sickle)*(np.abs(wrap-.087) < .006), SILVER, .2, 1)
edge_glow = blade*S(.93, .97, te)*S(.10, .35, u); emi += edge_glow[:, None]*GHOST*.30
tip = blade*S(.90, .97, u); emi += tip[:, None]*WISP*.60

# --- tail: a painted fan
q = np.arctan2(x, -f-2.28)/np.radians(76/14); reach = np.hypot(x, -f-2.28); rib = np.abs(np.mod(q+.5, 1)-.5)
mix(fan, PLUM, .45, .3); mix(fan*S(.42, .95, reach), PURPLE, .4, .4); mix(fan*S(.86, .865, reach), SILVER, .25, .9)
moon = fan*inside(np.hypot(x, -f-2.28-.63)-.155); mix(moon, SILVER, .3, .6); emi += moon[:, None]*GHOST*.35
mix(fan*(reach < .40), INK, .4, .5); mix(fan*(1-S(.05, .09, rib))*.6, INK)

# --- engines: lacquered like a scabbard, with a collar at the rear
mix(nac*S(.98, .985, f-.9*(z-.42)), INK, .15, .7); mix(nac*line(f-.9*(z-.42)-.97, .016), SILVER, .18, 1)
mix(nac*S(-1.98, -1.985, f), INK, .30, .6); mix(nac*line(f+1.99, .016), SILVER, .2, 1)
collar = nac*line(f+2.12, .022); mix(collar, rgb('101840'), .2, 0); emi += collar[:, None]*WISP*.8

spine = hull*(f < -.44)*(nz > .2); mix(spine*inside(ax-.105), INK, .22, .6); mix(spine*line(ax-.112, .010), SILVER, .2, 1)
bl = is_('belly'); mix(bl, ABYSS, .38, .5); mix(bl*line(ax-.055, .010), STEEL, .3, 1)

# --- decals and glowing calligraphy: "phantom crane", from top to bottom as seen by the chase camera
num, name, sign = number(5), text('G-BLITZ'), calligraphy('幻鶴')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); outer = nac*(np.sign(x)*nx > .35)
glyph = hull*(nz > .4)*stamp(sign, -x, f, 0, -1.40, .44); mix(glyph, rgb('10204A'), .3, 0); emi += glyph[:, None]*GHOST*.95
mix(outer*stamp(num, read-.012, z+.010, sgn(.42), .44, .19), INK, .35, .3); mix(outer*stamp(num, read, z, sgn(.42), .44, .19), SILVER, .25, .5)
mix(nac*(nz > .5)*stamp(name, np.where(x > 0, -x+.96, -x-.96), f, 0, -1.86, .065), SILVER, .25, .8)
mix(bl*stamp(num, x, f, 0, .72, .42)*(nz < -.8), PURPLE, .3, .7)

# --- eyes: narrow slits, with a trail of light like a will-o'-the-wisp
t = np.clip((2.90-f)/.34, 0, 1); slit = hull*(f < 2.90)*(f > 2.56)*(nz > -.2)*(nz < .97)
c = ax-(.092+.055*t); mix(slit*inside(np.abs(c)-.020*np.sin(np.pi*t).clip(0)**.6-.006), INK, .3); eye = slit*inside(np.abs(c)-.012*np.sin(np.pi*t**.7)); mix(eye, rgb('10204A'), .15, 0); emi += eye[:, None]*GHOST*1.1
slot = hull*(f < 2.48)*(f > 1.72)*line(down-.18, .05); mix(slot, rgb('10204A'), .2, 0); emi += slot[:, None]*GHOST*.45*S(1.72, 2.48, f)[:, None]

# --- panel lines and hatches: few of them, it should look forged rather than assembled
for c0 in (1.70, .40, -.80, -1.95): groove(hull*((f > 1.65) | (f < -.55) | (z < .62)), f-c0)
for c0 in (.55, -.12, -1.02): groove(nac, f-c0)
groove(nac*(f > -1.98)*(f < .9), (an-2.4)*.28); panel(nac*(nz < 0), f, ax, -.60, .96, .24, .12, t=.03)
for k in range(7): groove(nac*(np.abs(arc-.34) < .06), f+1.10+k*.05, .014)              # vent slats
groove(shoulder, f+.55); groove(shoulder, f+1.3)
for c0 in (1.25, .12, -1.25): groove(bl, f-c0)
panel(bl, f, ax, -1.70, 0, .20, .14, t=.05); rivets(bl, ax, f+1.22)
apply_grooves(rgb('05061A'))

paint_machinery(((-f-2.30)/.30).clip(0, 1), GHOST)
mix(is_('nozzle')*.45, rgb('4A3F7A')); mix(is_('trim'), SILVER, .20, 1.)
paint_cockpit(PURPLE, GHOST, WISP)
finish(paint, .5*nac*S(1.95, 2.35, -f), rgb('A9B0D8'))
