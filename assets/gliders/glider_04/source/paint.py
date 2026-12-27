"""Glider 04 - livery: a thunderstorm at night, with lightning in electric yellow. Run by build.sh, see painting.py."""
from painting import *

# --- palette
NIGHT, STORM, VIOLET, LILAC = rgb('0D0A1C'), rgb('171136'), rgb('291D59'), rgb('46338F')
YELLOW, AMBER, PALE, WHITE = rgb('FFD911'), rgb('F2A900'), rgb('FFF6B8'), rgb('F4F1FF')
INK, GLOW, ARC, HALO = rgb('0C0A18'), rgb('FFE23A'), rgb('B9A2FF'), rgb('8E78F0')

paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, STORM, .40, 0)
hull, wing, nac, fin = is_('hull'), is_('wing'), is_('nacelle'), is_('fin')
upper = nac & (z > .69); lower = nac & ~upper
tail = fin & (ax < .45) & (z < .7); crest = fin & ~tail
bolts = (wing & (ax > 1.05)) | crest; shoulder = wing & ~bolts
an = np.where(upper, np.arctan2(z-.93, ax-.58), np.arctan2(z-.40, ax-1.0)); arc = an*.30
down = (np.minimum(v, 1-v)*46-12)/5                                      # on the hull: 0 at the canopy's rim, 1 at the widest point, 1.8 at the belly
saw = lambda t: np.where(np.mod(t, 1) < .72, np.mod(t, 1)/.72, (1-np.mod(t, 1))/.28)-.5      # rises slowly, falls quickly
mouth = np.where(upper, -.42, 1.0)-f                                    # metres behind an engine's intake

def lightning(m, a, b, points, width, glow=1.):
    """A bolt along points (a, b), getting thinner towards its end: a pale halo, a yellow edge, and a white core that glows."""
    i = np.flatnonzero(m); q = np.stack([a[i], b[i]], 1); d = np.full(len(i), 9., np.float32); p = np.array(points, np.float32)
    for k in range(len(p)-1):
        e = p[k+1]-p[k]; t = np.clip(((q-p[k])@e)/(e@e), 0, 1); along = (k+t)/(len(p)-1)
        d = np.minimum(d, np.hypot(*(q-p[k]-t[:, None]*e).T)-width*(1-.8*along))
    D = np.full(len(rough), 9., np.float32); D[i] = d
    mix(m*S(width*4, 0, D)*.75, HALO); emi[:] = emi+(m*S(width*4, 0, D)**2)[:, None]*HALO*.10; mix(m*inside(D), YELLOW, .25, .1)
    core = m*inside(D+width*.45); mix(core, WHITE, .2, 0); emi[:] = emi+core[:, None]*PALE*glow

def clouds(m, heights):
    """Thunderclouds: hard edges between the tones, like the shapes in the other liveries."""
    for level, c in ((.42, VIOLET), (.57, LILAC)): mix(m*S(level-.010, level+.010, heights), c, .40, 0)

bank = .55*noise(1, 3, (ax*2.6, f*1.5, z*4.2))+.30*noise(1, 11, (ax*6, f*3.6, z*9))+.15*noise(1, 19, (ax*13, f*8, z*19))

# --- hull: clouds, darkest at the rear, and a falcon's face
clouds(hull, bank+.10*nz-.08*S(0, -2.2, f))
cheek = hull*inside((.80+.16*saw(f*4.6)-down)*.36)*(f > 1.10)*(f < 2.50); mix(cheek, WHITE, .3)
moustache = np.abs(f-2.20+.22*(down-.4))-.085*np.clip(1-(down-.4)/1.25, 0, 1)                   # a kestrel's: from the eye down to the throat
mix(hull*inside(moustache)*(down > .4)*(down < 1.65), INK, .35)
seat = f+.35*(z-.30); mix(hull*S(2.52-px, 2.52+px, seat), YELLOW, .25, .1); mix(hull*S(2.70-px, 2.70+px, seat), INK, .18, .5)
mix(hull*line(seat-2.52, .016), INK, .4)
spine = hull*(f < -.44)*(nz > .2); mix(spine*inside(ax-.085), NIGHT, .35, .3); mix(spine*line(ax-.092, .013), YELLOW, .25)

# --- engines: yellow at the front, torn off in a zigzag, and dark at the rear
clouds(nac, bank-.10*S(1.0, 2.6, mouth)+.03)
tear = mouth-np.where(upper, .46, .66)-.30*saw(an/(2*np.pi)*6+.1)-.10*saw(an/(2*np.pi)*12+.4)
mix(nac*S(.075, .070, tear), INK, .35); mix(nac*S(.050, .045, tear), WHITE, .25); mix(nac*S(px, -px, tear), YELLOW, .24, .1)
length = np.where(upper, 1.96, 3.20); mix(nac*S(-.42, -.40, mouth-length), NIGHT, .35, .4); mix(nac*line(mouth-length+.43, .018), YELLOW, .25)

# --- wings and fins: bolts with a bright core
te = 1-np.abs(v-.5)*2
mix(bolts, YELLOW, .24, .1); mix(bolts*S(.20, .17, te), AMBER, .3); mix(bolts*S(.60, .64, te+.06*np.sin(u*31)), PALE, .22)
hot = bolts*S(.86, .90, te+.05*np.sin(u*31)); mix(hot, WHITE, .2, 0); emi += hot[:, None]*GLOW*.40
tips = bolts*S(.90, .94, u); mix(tips, WHITE, .2, 0); emi += tips[:, None]*GLOW*.75
root = np.where(crest, np.hypot(ax-.66, z-1.02), ax-1.27); mix(bolts*S(.10, .095, root+.05*saw(f*4)), INK, .35)
clouds(shoulder, bank)

# --- tail: a kestrel's, with a dark band before the bright tips
reach = -f-2.92+.16*saw(ax/.13); clouds(tail, bank+.05); mix(tail*S(-.17, -.165, reach), INK, .35); mix(tail*S(-.02, -.015, reach), YELLOW, .25)

bl = is_('belly'); mix(bl, NIGHT, .42, .2); mix(bl*line(ax-.055, .012), YELLOW)

# --- lightning: along the cockpit, on the engines, and down the back
lightning(hull*(f < 2.1)*(down > .02)*(down < 1.1), f, down*.36, [(1.98, .05), (1.66, .22), (1.74, .07), (1.28, .26), (1.36, .08), (.90, .27), (.98, .10), (.40, .30)], .020)
out = lower*(mouth > 1.0)
lightning(out, f, arc, [(-.02, .40), (-.42, .22), (-.36, .36), (-.86, .14), (-.78, .30), (-1.32, .10), (-1.24, .24), (-1.72, .12)], .022)
lightning(out, f, arc, [(-.36, .36), (-.70, .50), (-.68, .42), (-1.10, .53)], .013)
lightning(upper*(mouth > .7), f, arc, [(-1.12, .02), (-1.44, .20), (-1.38, .06), (-1.76, .24), (-1.72, .12), (-1.98, .22)], .018)

# --- decals
num, name = number(4), text('G-BLITZ')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); outer = lower*(np.sign(x)*nx > .35)
shadow = lambda m, i, a, b, ca, cb, hh, *k: (mix(m*stamp(i, a-.012, b+.010, ca, cb, hh, *k), INK, .35), mix(m*stamp(i, a, b, ca, cb, hh, *k), WHITE, .3))
shadow(outer, num, read, z, sgn(.60), .43, .20)
shadow(upper*(nz > .5), name, np.where(x > 0, -x+.58, -x-.58), f, 0, -1.34, .070, 1.0)     # readable from the chase camera
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), YELLOW)

# --- lights: round eyes with a bright ring, and rings around the engines that crackle
brow = ax-.262-.42*(f-2.31)                                             # 0 along the brow, which cuts the eyes off for an angry look
eye = np.where(hull & (nz > .02), np.hypot((f-2.30)/1.35, ax-.290), 9)
mix(inside(eye-.074)*inside(-brow-.020), INK, .3)
mix(hull*(nz > .02)*inside(np.abs(brow+.004)-.018*np.clip((f-1.86)/.3, 0, 1)*np.clip((2.47-f)/.1, 0, 1)), INK, .3)
ring = inside(np.abs(eye-.043)-.012)*inside(.016-brow); mix(ring, rgb('3A2E04'), .15, 0); emi += ring[:, None]*GLOW
coil = nac*line(mouth-length+.24, .022); mix(coil, rgb('2A2050'), .2, 0); emi += coil[:, None]*ARC*(.35+.65*S(.35, .6, noise(9, 4)))[:, None]
slot = spine*line(ax-.055, .010)*(f < -.60)*(f > -2.2); mix(slot, rgb('2A2050'), .2, 0); emi += slot[:, None]*ARC*.7

# --- panel lines and hatches
for c in (1.70, .75, -.02, -.80, -1.42, -2.02): groove(hull*((f > 1.65) | (f < -.55) | (z < .62)), f-c)
panel(hull*(nz > .1), f, ax, -1.12, .22, .18, .05, t=-.05); panel(hull*(nz > .1), f, ax, -1.72, .20, .18, .045, t=-.04)
for c in (.80, 1.48, 2.06, 2.62): groove(lower, mouth-c); rivets(lower*(np.abs(np.mod(an, 1.2)-.6) < .5), arc, mouth-c-.026)
for c in (.62, 1.12): groove(upper, mouth-c); rivets(upper*(np.abs(np.mod(an, 1.2)-.6) < .5), arc, mouth-c-.026)
for a0, m0, m1 in ((.95, .8, 2.62), (2.35, .3, 2.06), (-.45, .8, 2.06)): groove(lower*(mouth > m0)*(mouth < m1), (an-a0)*.30)
panel(lower*(nz < 0), f, ax, -.62, 1.0, .24, .13, t=.03)
for k in range(5): groove(lower*(np.abs(arc-.36) < .06), mouth-2.24-k*.05, .016)            # vent slats
groove(shoulder, f+.45); groove(shoulder, f+1.3); rivets(shoulder, ax, f+.48)
for c in (1.35, .12, -1.25): groove(bl, f-c)
groove(bl, ax-.28); panel(bl, f, ax, -1.70, 0, .20, .15, t=.05); rivets(bl, ax, f-1.32); rivets(bl, ax, f+1.22)
apply_grooves(rgb('0A0816'))

paint_machinery(np.where(z > .69, (-f-2.38)/.235, (-f-2.20)/.285).clip(0, 1), ARC)
mix(is_('trim'), rgb('3A3354'), .3, .9)
paint_cockpit(YELLOW, ARC, GLOW)
finish(paint, .5*nac*S(-.5, .1, mouth-length), rgb('8C82B5'))
