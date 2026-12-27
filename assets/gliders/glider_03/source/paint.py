"""Glider 03 - livery: fire, from a golden beak over crimson to charred engines. Run by build.sh, see painting.py."""
from painting import *

# --- palette
MAROON, CRIMSON, SCARLET, ORANGE, GOLD = rgb('4E0B0A'), rgb('A3160E'), rgb('D8330E'), rgb('F2700F'), rgb('FFC033')
CHAR, SOOT, CREAM, GLOW, AMBER = rgb('1D1715'), rgb('100C0B'), rgb('FFE9C0'), rgb('FF7A1C'), rgb('FFC23A')

paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, CRIMSON, .27, .1)
hull, wing, nac, fin = is_('hull'), is_('wing'), is_('nacelle'), is_('fin')
tongue = wing & (ax > .95); shoulder = wing & ~tongue
collar = fin & (f > 1.2); crest = fin & ~collar

def fire(m, heat):
    """Paints flames: the hotter, the brighter, with a hard edge between the colours."""
    for level, c in ((.20, SCARLET), (.42, ORANGE), (.66, GOLD)):
        mix(m*S(level-.012, level+.012, heat), c, .25, .1)

# tongues of fire: noise that is stretched along the glider, and the same on both sides
lick = .62*noise(1, 3, (ax*8.5, f*.85, z*8.5))+.38*noise(1, 11, (ax*19, f*1.9, z*19))

# --- hull: the fire starts at the beak and licks backwards
mix(hull*S(-1.0, -2.3, f)*.75, MAROON)
fire(hull, (f-.35)/2.9+1.15*(lick-.5))
beak = hull*S(2.86-px, 2.86+px, f+.5*(z-.25)+.2*ax); mix(beak, GOLD, .20, .75); mix(hull*line(f+.5*(z-.25)+.2*ax-2.85, .018), SOOT, .4)
zc = np.interp(f, [-2.5, -1.5, .5, 2.0, 2.8, 3.2, 3.42], [.50, .44, .40, .35, .29, .21, .12])
mix(hull*line(z-zc-.022, .016)*(f < 2.8)*(ax > .2), GOLD, .25, .6)
spine = hull*(nz > .3)*(f < -.42); mix(spine*inside(ax-.105), CHAR, .4, .3); mix(spine*line(ax-.112, .014), GOLD, .25, .6)

# --- engines: flames around the intakes, charred at the rear
an = np.arctan2(z-.43, ax-.86); arc = an*.35
fire(nac, (f+.75)/2.3+1.15*(lick-.5))
back = -f+.55*(lick-.5); mix(nac*S(1.62, 1.70, back), MAROON, .35); mix(nac*S(1.80, 1.86, back), CHAR, .42, .4)

# --- wings: u runs from root to tip, and the edge that leads is the hottest
te = 1-np.abs(v-.5)*2
sway = noise(1, 5, (u*2.2, te*7, f*.4)); fire(tongue, u*1.12-.10+.62*(sway-.5)-.12*te)
mix(tongue*S(.93, .96, u), CREAM, .22, .2)
rib = np.abs(te-.42-.05*np.sin(u*7)); mix(tongue*(1-S(.010, .018, rib))*(u < .72), MAROON, .4)
mix(shoulder*S(-.4, -1.6, f), MAROON)
fire(collar, u*1.15-.05+.4*(sway-.5)); fire(crest, u*1.10+.05+.4*(sway-.5))

bl = is_('belly'); mix(bl, CHAR, .45, .2); mix(bl*line(ax-.055, .012), SCARLET)

# --- decals
num, name = number(3), text('G-BLITZ')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); outer = nac*(np.sign(x)*nx > .35)
shadow = lambda m, i, a, b, ca, cb, hh, *k: (mix(m*stamp(i, a-.012, b+.010, ca, cb, hh, *k), SOOT, .35), mix(m*stamp(i, a, b, ca, cb, hh, *k), CREAM, .3))
shadow(outer, num, read, z, sgn(.60), .47, .20)
shadow(nac*(nz > .55), name, np.where(x > 0, -x+.86, -x-.86), f, 0, -1.30, .085, 1.0)       # readable from the chase camera
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), SCARLET)

# --- lights: eyes, glowing wing tips, and embers in the charred parts
slant = ax-.135-.36*(2.66-f)                                           # 0 along the brow, which cuts the eyes off for an angry look
def eye_shape(c, length, width, brow):
    return hull*(nz > .05)*(np.abs(f-c) < length)*inside(slant-width*np.sqrt(np.clip(1-((f-c)/length)**2, 0, 1)))*inside(-slant-brow)
mix(eye_shape(2.54, .34, .050, .016), SOOT, .35); eye = eye_shape(2.60, .19, .027, 0); mix(eye, rgb('3A1604'), .15, 0); emi += eye[:, None]*rgb('FFE08A')
tips = tongue*S(.95, .97, u); emi += tips[:, None]*GLOW*.45
crack = np.abs(noise(1, 17, (ax*9, f*5, z*9))-.5); ember = nac*S(1.86, 2.02, back)*(1-S(.010, .030, crack))*S(.42, .62, fbm+.05)
mix(ember, rgb('5A1A06'), .5, 0); emi += ember[:, None]*GLOW*.55
slot = spine*line(ax-.075, .010)*(f < -.60)*(f > -2.25); mix(slot, rgb('3A1604'), .2, 0); emi += slot[:, None]*GLOW*.6

# --- panel lines and hatches
for c in (2.30, 1.80, .75, -.02, -.80, -1.42, -2.05): groove(hull*((f > 1.75) | (f < -.55) | (z < .62)), f-c)
panel(hull*(nz > .1)*(f > 1), f, ax, 1.98, .20, .13, .04, .012, .03)
panel(hull*(nz > .1), f, ax, -1.12, .225, .20, .055, t=-.05); panel(hull*(nz > .1), f, ax, -1.74, .20, .20, .05, t=-.04)
for c in (.68, .05, -.62, -1.10, -1.60, -2.08): groove(nac, f-c); rivets(nac*(np.abs(np.mod(an, 1.2)-.6) < .5), arc, f-c-.026)
for a0, f0, f1 in ((.62, -2.08, .68), (2.35, -1.10, .68), (-.40, -1.10, .05)): groove(nac*(f > f0)*(f < f1), (an-a0)*.35)
panel(nac, f, arc, -.32, .38, .20, .085, t=-.05); panel(nac*(nz < 0), f, ax, -.68, .86, .26, .14, t=.03)
for k in range(6): groove(nac*(np.abs(arc-.38) < .07), f+1.72-k*.05, .016)                    # vent slats
groove(shoulder, f+.45); groove(shoulder, f+1.3); rivets(shoulder, ax, f+.48)
for c in (1.35, .12, -1.25): groove(bl, f-c)
groove(bl, ax-.30); panel(bl, f, ax, -1.70, 0, .20, .16, t=.05); rivets(bl, ax, f-1.32); rivets(bl, ax, f+1.22)
apply_grooves(rgb('120807'))

paint_machinery(np.where(ax < .4, (-f-2.49)/.225, (-f-2.42)/.345).clip(0, 1), GLOW)
mix(is_('nozzle')*.35, rgb('3A2A22')); mix(is_('trim'), rgb('B8892E'), .28, .9)              # golden rims
paint_cockpit(SCARLET, GLOW, AMBER)
finish(paint, .7*(nac*S(1.9, 2.4, -f)+hull*S(2.1, 2.5, -f)), rgb('E8B070'))
