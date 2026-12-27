"""Glider 02 - livery: black, with the teal shimmer of a raven's feathers. Run by build.sh, see painting.py."""
from painting import *

# --- palette
BLACK, INK, TEAL, PETROL = rgb('14181C'), rgb('0B0E11'), rgb('0E5A60'), rgb('0A3A40')
BRIGHT, SILVER, GLOW, AMBER = rgb('1E8C8E'), rgb('8FA3A6'), rgb('35F0D2'), rgb('E0A63C')

paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, BLACK, .30, .15)
hull, wing, nac, fin = is_('hull'), is_('wing'), is_('nacelle'), is_('fin')
feather = wing & (ax > 1.15); strake = wing & ~feather
sheen = np.clip(.55*S(-.1, .9, nz)*S(.25, .8, fbm), 0, 1)             # not quite even, like plumage
mix(paint*sheen*.40, PETROL)

# --- feathers: u runs from root to tip, v around the edge (0 and 1 lead, .5 trails)
te = 1-np.abs(v-.5)*2; tip = u
mix(feather*S(.30, 1., tip), PETROL); mix(feather*S(.62, 1., tip+.10*fbm), TEAL)
barbs = np.abs(np.mod(tip*26+te*3.2, 1)-.5)*2                         # fine lines, slanted backwards
mix(feather*(1-S(.10, .32, barbs))*.45, INK, .5)
shaft = feather*(1-S(.012, .022, np.abs(te-.40)*(1-.35*tip)))*(tip < .93); mix(shaft, BRIGHT, .25, .4)
mix(feather*S(.905, .925, tip), SILVER, .25, .5)

# --- body: a teal cape over the shoulders, ending in feather-shaped points
wave = np.abs(np.mod(ax*5.2, 1)-.5)*2                                 # 0 at a point's middle, 1 between two
cape = hull*(nz > .05)*(f < .9)
for k, (c, tone_) in enumerate(((-.55, PETROL), (-1.05, TEAL), (-1.55, PETROL), (-2.05, TEAL))):
    d = f-c-.20*np.abs(np.mod(ax*4.2+.5*(k % 2), 1)-.5)*2             # scales, every row offset against the last
    mix(cape*(ax > .30)*(1-S(-px, px, d)), tone_*.92, .28, .3); mix(cape*(ax > .30)*line(d, .010), INK)
spine = hull*(nz > .3)*(f < -.40); mix(spine*inside(ax-.30), BLACK, .30, .2); mix(spine*line(ax-.30, .014), BRIGHT, .3, .4)
beak = hull*S(2.98-px, 2.98+px, f+.55*(z-.25)+.25*ax); mix(beak, INK, .22, .55); mix(hull*line(f+.55*(z-.25)+.25*ax-2.965, .016), BRIGHT, .3, .4)
zc = np.interp(f, [-2.5, -1.5, 0, 1.2, 2.4, 3.1, 3.4, 3.66], [.49, .43, .39, .36, .305, .24, .18, .105])
mix(hull*line(z-zc-.020, .016)*(f < 2.9)*(ax > .2), BRIGHT, .3, .4)
mix(hull*(f > 1.6)*(f < 2.9)*(nz > .3)*inside(ax-.030-.012*(2.9-f)), PETROL)
mix(strake*(1-S(-px, px, f+1.35+.5*ax))*.9, PETROL)

nb = -(f-.35*z); mix(nac*S(1.52-px, 1.52+px, nb), INK, .33, .5); mix(nac*line(nb-1.49, .020), BRIGHT, .3, .4)
nf = f-1.0*z-.55*(ax-1.02); mix(nac*S(.18-px, .18+px, nf), PETROL); mix(nac*line(nf-.17, .018), BRIGHT, .3, .4)
tail = fin*(z > .68); ft = z-.62-.42*(-f-1.3)*.55
mix(tail*S(.35, .95, u), PETROL); mix(tail*S(.72, 1., u), TEAL); mix(tail*line(u-.70, .014/.9), BRIGHT)
bl = is_('belly'); mix(bl, INK, .45, .2); mix(bl*line(ax-.055, .012), PETROL)

# --- decals
def number02():
    im = Image.new('L', (900, 520)); d = ImageDraw.Draw(im); sl = lambda pts: [(X+(520-Y)*.28, Y) for X, Y in pts]
    d.polygon(sl([(70, 20), (370, 20), (410, 60), (410, 460), (370, 500), (70, 500), (30, 460), (30, 60)]), 255)
    d.polygon(sl([(140, 120), (300, 120), (300, 400), (140, 400)]), 0); d.polygon(sl([(30, 235), (140, 235), (140, 260), (30, 260)]), 0)
    d.polygon(sl([(470, 20), (770, 20), (810, 60), (810, 270), (770, 310), (580, 310), (580, 400), (810, 400), (810, 500), (470, 500), (470, 250), (510, 210), (700, 210), (700, 120), (470, 120)]), 255)
    return np.asarray(im, np.float32)/255
num, name = number02(), text('G-BLITZ')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); outer = nac*(np.sign(x)*nx > .35)
mix(outer*stamp(num, read, z, sgn(-.62), .475, .17), SILVER, .3, .3)
mix(tail*(np.sign(x)*nx > .05)*stamp(num, read, z, sgn(-2.12), .93, .15)*(u < .68), SILVER, .3, .3)
mix(spine*stamp(name, -x, f, 0, -1.68, .088, 1.0), SILVER, .3, .3)    # readable from the chase camera
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), TEAL)

# --- lights: eyes, and thin lines that show where the edges are at night
eye = hull*(nz > .1)*inside(np.abs(ax-(.150+.21*(2.86-f)))-.020*np.sqrt(np.clip(1-((f-2.72)/.20)**2, 0, 1)))*(np.abs(f-2.72) < .20)
mix(eye, rgb('062A26'), .15, 0); emi += eye[:, None]*GLOW*1.0
edge_light = feather*S(.925, .94, tip)*(te < .30)+tail*S(.90, .93, u)*(te > .75)
mix(edge_light, rgb('062A26'), .2, 0); emi += edge_light[:, None]*GLOW*.55
slot = spine*line(ax-.255, .010)*(f < -.75)*(f > -2.25); mix(slot, rgb('062A26'), .2, 0); emi += slot[:, None]*GLOW*.6

# --- panel lines and hatches
for c in (2.55, 1.80, .75, -.02): groove(hull*((f > 1.75) | (z < .60)), f-c)
for c in (-.90, -1.42, -1.95): groove(spine*(ax < .29), f-c)
for k in range(6): groove(spine*(ax > .05)*(ax < .20), f+2.06+k*.036, .014)                   # louvres
panel(spine, f, ax, -1.16, .13, .13, .07, t=-.05)
panel(hull*(nz > .1)*(f > 1), f, ax, 2.02, .20, .16, .04, .012, .03)
an = np.arctan2(z-.42, ax-1.02); arc = an*.23
for c in (.42, -.18, -.95, -1.42, -1.86): groove(nac, f-c); rivets(nac*(np.abs(np.mod(an, 1.2)-.6) < .5), arc, f-c-.024)
for a0, f0, f1 in ((.62, -1.86, .42), (2.35, -.95, .60), (1.57, -.18, .60)): groove(nac*(f > f0)*(f < f1), (an-a0)*.23)
panel(nac, f, arc, -1.18, .26, .17, .06, t=-.05)
groove(strake, f+1.35+.5*ax); groove(strake, f-.10+.6*ax); rivets(strake, ax, f+1.32+.5*ax)
rud = f+2.18+.55*(z-.7); groove(tail*(u < .9), rud, .010)
for c in (1.45, .12, -1.3): groove(bl, f-c)
groove(bl, ax-.30); panel(bl, f, ax, -1.75, 0, .20, .16, t=.05); rivets(bl, ax, f-1.42); rivets(bl, ax, f+1.27)
apply_grooves(rgb('05070A'))

paint_machinery(np.where(ax < .6, (-f-2.49)/.37, (-f-2.12)/.205).clip(0, 1), GLOW)
mix(is_('nozzle')*.45, rgb('2A3236')); mix(is_('trim')*.5, INK)
paint_cockpit(BRIGHT, GLOW, AMBER)
finish(paint, .6*(nac*S(1.6, 2.1, -f)+hull*S(2.1, 2.5, -f)), rgb('5F7F82'))
