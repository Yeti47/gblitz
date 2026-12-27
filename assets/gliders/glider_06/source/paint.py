"""Glider 06 - livery: mother-of-pearl and gold, with knotwork, runes, and painted shields. Run by build.sh, see painting.py."""
from painting import *

# --- palette
PEARL, IVORY, SAND, SHADE = rgb('F6F2E8'), rgb('E9DEC6'), rgb('CDB98F'), rgb('B9B5B4')
GOLD, BRONZE, PALE = rgb('F5B52E'), rgb('A8701C'), rgb('FFE09A')
INK, NIGHT, GLOW, DAWN = rgb('16130F'), rgb('2B2A33'), rgb('FFD98A'), rgb('FFF1CF')

GILT = .45                                                              # how metallic the gold is: pure metal would only mirror the blue sky, and look brown

paint = is_('hull', 'wing', 'nacelle', 'fin', 'spoiler'); mix(paint | is_('belly'), PEARL, .24, .05)
hull, nac = is_('hull'), is_('nacelle')
plume = is_('wing') & (z > .56); shoulder = is_('wing') & ~plume
helmet = is_('fin') & (f > 2); tail = is_('fin') & ~helmet
metal_ = is_('spoiler'); shield = metal_ & (u > 1.9) & (f < .45) & (ax > 1.2) & (z < .80); arm = metal_ & ~shield & (z > .56); spear = metal_ & ~shield & ~arm
gold = lambda m: (mix(m, GOLD, .20, GILT), mix(m*S(.45, .75, fbm)*.35, BRONZE))

def knot(m, a, b, half, period):
    """A braid of three strands along a, within +-half of b = 0. Every strand passes over one and under the next."""
    q = b/half; phase = a/period*2*np.pi; best = np.full(len(rough), -9., np.float32); d = np.full(len(rough), 9., np.float32)
    for k in range(3):
        p = phase+k*2*np.pi/3; y = .62*np.sin(p); steep = np.sqrt(1+(.62*half*2*np.pi/period*np.cos(p))**2)
        dist = np.abs(q-y)*half/steep; over = np.sin(2*p)
        near = (dist < half*.34) & (over > best); best = np.where(near, over, best); d = np.where(near, dist, d)
    band = m*inside(np.abs(b)-half); mix(band, NIGHT, .35, .3)
    mix(band*inside(d-half*.21), GOLD, .18, GILT); mix(band*line(d, half*.09), BRONZE, .3, 1)
    mix(m*line(np.abs(b)-half, half*.20), GOLD, .18, GILT)

def scales(m, a, b, size, c, amount):
    """Small feathers that overlap like tiles, pointing backwards (-a)."""
    best = np.full(len(rough), 9., np.float32); row = np.floor(a/(size*.5))
    for k in (0, 1, 2):
        r = row+k; cb = (np.floor(b/size-.5*np.mod(r, 2))+.5+.5*np.mod(r, 2))*size; dist = np.hypot(b-cb, a-(r+1)*size*.5-size*.0)/(size*.56)
        best = np.where((best > 1) & (dist < 1), dist, best)
    mix(m*S(.55, .98, best)*(best < 2)*amount, c); mix(m*line((best-.95)*size*.5, .006)*(best < 2)*amount, GOLD, .22, .8)

# --- hull: down feathers on the neck and the breast
around = np.arctan2(x, z-np.interp(f, [-2.5, 2.0, 2.5, 2.8, 3.1, 3.4, 3.6], [.45, .33, .42, .57, .78, .97, 1.02]))
skin = np.minimum(v, 1-v)*vs                                            # metres along the skin, from the top
rim = np.interp(f, [-2.4, -1, .5, 1.6, 2.2, 2.5], [.34, .45, .42, .42, .30, .20])           # from the canopy's rim to the widest point
down = (np.minimum(v, 1-v)*46-12)/5*rim-rim                             # 0 at the widest point, negative above
scales((hull | is_('belly'))*S(3.30, 2.9, f)*S(1.45, 1.75, f)*((f > 2.6) | (hull & (down < -.10))), f, skin, .13, SAND, .75)
mix(hull*S(-.6, -2.4, f)*.55, IVORY); mix(hull*S(.50, .20, z)*(f < 2.2)*.40, SAND)
# head: a golden beak, a black mask that ends at the eyes, and a diadem
beak = f+.25*(z-.95); mix(hull*S(3.86-px, 3.86+px, beak), GOLD, .20, GILT); mix(hull*line(z-np.interp(f, [3.85, 4.0, 4.14], [.972, .918, .872]), .009)*(f > 3.86), INK, .4)
mask = hull*S(3.86+px, 3.86-px, beak)*inside(np.hypot((f-3.86)/.24, (z-1.02)/.13)-1); mix(mask, INK, .22, .2)
mix(hull*line(np.hypot((f-3.86)/.24, (z-1.02)/.13)*.15-.15, .010)*(beak < 3.86), GOLD, .2, GILT)
lid = z-1.050-.30*(3.69-f); eye = hull*(nz > -.6)*inside(np.hypot((f-3.69)/2.6, lid)-.0125)*inside(lid-.006); mix(eye, rgb('3A2A0C'), .1, 0); emi += eye[:, None]*DAWN*1.2
diadem = hull*line(f-3.40-.55*(z-1.12), .050)*(z > .93); gold(diadem); gem = hull*(nz > .5)*inside(np.hypot((f-3.40)*.8, ax)-.020); mix(gem, rgb('5A4413'), .1, 0); emi += gem[:, None]*GLOW*.9
# a torque around the neck, and a braid along the waist
s_ = f-.75*(z-.55); knot(hull*(f > 2.2)*(f < 3.3), around*.17, s_-2.62, .060, .16); knot(is_('belly')*(f > 2.2), around*.17, s_-2.62, .060, .16)
knot(hull*S(2.38, 2.36, f)*(f > -2.35), f, down+.075, .046, .22)

# --- the back: runes, from top to bottom as seen by the chase camera. They spell "ualkuria", valkyrie.
spine = hull*(f < -.46)*(nz > .2); mix(spine*inside(ax-.125), NIGHT, .30, .5); knotless = line(ax-.133, .016); mix(spine*knotless, GOLD, .18, GILT)
runes = hull*(nz > .4)*stamp(calligraphy('ᚢᛅᛚᚴᚢᚱᛁᛅ', path=RUNIC), -x, f, 0, -1.20, 1.32); mix(runes, rgb('5A4413'), .25, 0); emi += runes[:, None]*GLOW*.95

# --- feathers: pearl, with a golden shaft and golden tips. u runs along the feather, and v around it.
q = np.minimum(v, 1-v)*2                                                # 0 at one edge, 1 at the other
for m, tip in ((plume, .80), (tail, .74), (helmet, .0)):
    barb = np.mod(u*26+np.abs(q-.5)*9, 1); mix(m*S(.35, .5, np.abs(barb-.5))*.22, SHADE)
    mix(m*S(.45, 0, u)*.45, SAND); mix(m*S(tip-.006, tip+.006, u-.22*np.abs(q-.5)), GOLD, .20, GILT)
    mix(m*(1-S(.022, .034, np.abs(q-.5)))*(u < .95), GOLD if tip else BRONZE, .22, GILT)
outer = plume*S(1.55, 2.5, ax); mix(outer*(u < .78)*.25, IVORY)
feathers = plume | tail | helmet; ao[:] = np.where(feathers, 1-(1-ao)*.45, ao)
through = (plume | tail)*S(.35, -.25, nz); emi += through[:, None]*col*np.array([.66, .63, .58], np.float32)       # feathers let some light through
glint = plume*S(.985, .995, u)*(ax > 1.2); emi += glint[:, None]*GLOW*.35

# --- armour: arm of the wing, spears
gold(arm); te = 1-np.abs(v-.5)*2; knot(arm*(u < .75)*(np.abs(nz) > .2), u*1.9, (te-.45)*.14, .034, .17)
shaft = spear*(f < 1.68); mix(shaft, NIGHT, .35, .5); wrap = np.mod(f*5.5+np.arctan2(z-.41, ax-1.03)/(2*np.pi), 1); mix(shaft*(np.abs(wrap-.5) < .16), GOLD, .2, GILT)
head = spear & ~(f < 1.68); gold(head); r = np.maximum(np.abs(ax-1.03), np.abs(z-.41)); mix(head*(f > 1.95)*S(.030, .034, r), rgb('F1F3F6'), .10, 1)
spark = head*S(2.56, 2.66, f); emi += spark[:, None]*DAWN*.6

# --- shields: quartered like those of a longship, around a golden boss
r = u-2
for k, (fc, a_, b_) in enumerate(((.10, PEARL, GOLD), (-.47, GOLD, PEARL), (-1.04, PEARL, GOLD))):
    one = shield*(np.abs(f-fc) < .285+.05*(r > .9)); an = v*2*np.pi; sector = np.mod(np.floor(v*4), 2) > .5
    face = one*(r < .885)*(r > .30); mix(face, np.array(a_), .28, .1 if k != 1 else GILT); mix(face*sector, np.array(b_), .24, GILT if k != 1 else .1)
    edge_ = np.abs(np.mod(v*4+.5, 1)-.5)*vs/4; mix(face*(1-S(.007, .011, edge_)), NIGHT, .4, .3)
gold(shield*(r > .885)); gold(shield*(r <= .30)); mix(shield*(np.abs(r-.30) < .03), NIGHT, .4, .4); mix(shield*(np.abs(r-.885) < .02), NIGHT, .4, .4)
rivets(shield*(np.abs(r-.94) < .03), v*2*np.pi*.30, (r-.94)*.3, .098)

# --- engines
an = np.arctan2(z-.41, ax-1.03); arc = an*.24
gold(nac*S(.42, .425, f)); mix(nac*line(f-.415, .012), NIGHT, .4)
gold(nac*S(-1.86, -1.865, f)); knot(nac*(f < -1.8), arc, f+2.02, .062, .24*2*np.pi/9); collar = nac*line(f+2.18, .018); mix(collar, rgb('5A4413'), .2, 0); emi += collar[:, None]*GLOW*.8
rear = hull*S(-2.26, -2.265, f); gold(rear)
bl = is_('belly')*(f < 2.3); mix(bl, IVORY, .35, .1); mix(bl*(ax < .20), NIGHT, .35, .4); mix(bl*line(ax-.207, .014), GOLD, .2, GILT)

# --- decals
num, name = number(6), text('G-BLITZ')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); side = nac*(np.sign(x)*nx > .35)
mix(side*stamp(num, read-.010, z+.008, sgn(-1.58), .42, .16), NIGHT, .35); mix(side*stamp(num, read, z, sgn(-1.58), .42, .16), GOLD, .22, GILT)
mix(nac*(nz > .5)*stamp(name, np.where(x > 0, -x+1.03, -x-1.03), f, 0, -1.70, .065), NIGHT, .3)
mix(is_('belly')*stamp(num, x, f, 0, .62, .34)*(nz < -.8), GOLD, .22, GILT)

# --- panel lines and hatches
for c in (1.72, .60, -.75, -1.45, -2.0): groove(hull*((f > 1.65) | (f < -.55) | (z < .55)), f-c)
for c in (.10, -.55, -1.25): groove(nac, f-c)
panel(hull*(nz > .1), f, ax, -1.10, .27, .20, .06, t=-.03); panel(hull*(nz > .1), f, ax, -1.72, .26, .17, .055, t=-.03)
groove(shoulder, f+.45); groove(shoulder, f+1.2); rivets(shoulder, ax, f+.48)
for c in (1.15, .12, -1.25): groove(bl, f-c)
panel(bl, f, ax, -1.70, 0, .20, .15, t=.05); rivets(bl, ax, f+1.22)
apply_grooves(rgb('5A4A33'))

paint_machinery(np.where(ax < .5, (-f-2.49)/.365, (-f-2.28)/.225).clip(0, 1), GLOW)
mix(is_('nozzle')*.45, rgb('9A7434')); mix(is_('trim'), GOLD, .20, 1.)
paint_cockpit(GOLD, GLOW, DAWN)
finish(paint, .4*(nac*S(2.0, 2.4, -f)+hull*S(2.2, 2.5, -f)), rgb('CDB47C'))
