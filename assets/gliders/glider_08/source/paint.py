"""Glider 08 - livery: bare, brushed steel with fingerprints, wide gaps, and duct tape. Run by build.sh, see painting.py."""
from painting import *

# --- palette
STEEL, BRIGHT, GUN, BLACK = rgb('B9BDC1'), rgb('DADDE0'), rgb('2A2E33'), rgb('101214')
HAZARD, WHITE, TAPE, RUST = rgb('FFB000'), rgb('F2F3F0'), rgb('70757A'), rgb('8A4A22')
LAMP, AMBER, PAD = rgb('F2F8FF'), rgb('FF9A1F'), rgb('FF9B3D')

# steel: brushed along the glider, and every plate from another delivery
brush = .6*noise(1, 3, (x*70, f*1.3, z*70))+.4*noise(1, 11, (x*170, f*3.1, z*170))
paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, STEEL, .33, 1.)
hull, wing, nac, fin, chrome, trim = is_('hull'), is_('wing'), is_('nacelle'), is_('fin'), is_('spoiler'), is_('trim')
pod = nac & (f < .45); limb = nac & ~pod; pod_out = pod & (np.sign(x)*nx > .8); pod_top = pod & (nz > .8)
plate = np.floor((f+9)/.93)*7+np.floor(nz*2.2)*3+(x > 0)*5
shade = np.modf(np.abs(np.sin(plate*12.99)*43758.5))[0]
col[:] *= (1+paint*((shade-.5)*.07+(brush-.5)*.13))[:, None]; rough[:] = np.clip(rough+paint*((brush-.5)*.16+(shade-.5)*.04), .12, 1)
smudge = paint*S(.60, .74, noise(6, 2))*S(.4, .6, noise(17, 6)); rough[:] = rough+smudge*.20; col[:] *= (1-smudge*.10)[:, None]        # everybody touches it

def stripes(m, coord, width=.075):
    """Hazard stripes."""
    mix(m, HAZARD, .45, 0); mix(m*S(.25-px/width, .25+px/width, np.abs(np.mod(coord/width/2, 1)-.5)), BLACK, .5, 0)

# --- robot parts: cast iron, with hazard stripes where something moves
mix(trim, GUN, .45, .8); mix(chrome, BRIGHT, .14, 1.)
mix(limb*S(.0, .5, noise(3, 8))*.15, GUN)
stripes(trim & (ax > .9) & (f > 1.2) & (f < 1.7) & (z > .5), f+z+ax)
stripes(trim & (f < -2.25) & (ax < .62) & (z > .68), x+z, .06)            # the step at the rear
stripes(nac & (f > .8) & (f < 1.25) & (z < .30) & (z > .17), ax*np.sign(nx)+z+f, .05)
claw = trim & (f > 2.36) & (ax > .8); mix(claw, HAZARD, .4, 0)
stack = trim & (ax > .5) & (ax < .72) & (f > -.90) & (f < -.60) & (z > .65); mix(stack, BLACK, .4, .5)

# --- nose and lower body: black plastic
bl = is_('belly'); mix(bl, rgb('16181B'), .75, 0); mix(bl*(np.abs(np.mod((x+f)*14, 1)-.5) < .03)*(nz < -.9), GUN)
mix(hull*(z < np.interp(f, [-2.4, -.4, 2.55, 2.96], [.55, .49, .425, .41]))*(np.abs(nz) < .8), rgb('1B1E21'), .7, 0)

# --- repairs: duct tape, and one plate of the wrong colour
def tape(m, a, b, ca, cb, turn, length, width=.052):
    c, s = np.cos(turn), np.sin(turn); p, q = (a-ca)*c+(b-cb)*s, -(a-ca)*s+(b-cb)*c
    ragged = length/2+.006*np.sin(q*900)+.004*np.sin(q*2100); k = m*inside(np.maximum(np.abs(p)-ragged, np.abs(q)-width/2))
    mix(k, TAPE*(.92+.16*noise(1, 4, (p*160, q*22, p*0)))[:, None], .62, .1); h[:] += k*(.0012+.0012*noise(1, 9, (p*70, q*30, p*0)))
    return p, q, k
bonnet = hull & (nz > .5) & (f > 1.65)
spare = bonnet*inside(box(f, x, 2.02, -.235, .20, .125, .012)); mix(spare, rgb('7FB8A4'), .6, 0)
# Nothing red here, no large worn patches, and no rust on the front of the hood: random shapes there once looked like the
# badge of a real car maker.
tape(bonnet, f, x, 2.215, -.235, 1.45, .17); tape(bonnet, f, x, 1.83, -.255, 1.70, .19)
p1, q1, k1 = tape(pod_top, f, x, -.62, 1.03, .35, .40); tape(pod_top, f, x, -.62, 1.03, -.75, .33)
side = hull & (np.abs(nx) > .4) & (f > -2.3)
tape(side & (x < 0), f, z, 1.66, .505, 1.15, .16); tape(side & (x < 0), f, z, 1.74, .50, 1.35, .17)

# --- rust: the brochure had ruled it out
seat = noise(9, 14)*S(.50, .72, noise(2, 21)); spots = paint*(1-spare)*(1-hull*(f > 2.2))*S(.62, .80, seat*S(.3, .8, noise(40, 2))*1.5)
mix(spots*.65, RUST, .8, .1)
run = paint*(np.abs(nx) > .6)*S(.70, .86, noise(1, 31, (x*3, f*34, z*2.2)))*S(.55, .75, noise(1.3, 40)); mix(run*.16, RUST, .6)

# --- decals
num, name = number(8), text('G-BLITZ')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c)
def label(m, t, a, b, ca, cb, hh, ink=BLACK): mix(m*stamp(text(t), a, b, ca, cb, hh), ink, .5, 0)
mix(pod_out*stamp(num, read, z, sgn(-.55), .455, .25), BLACK, .5, 0)
label(pod_out, 'SELF-FLYING*', read, z, sgn(-1.33), .500, .075); label(pod_out, '*SOON', read, z, sgn(-1.33), .405, .040)
mix(pod_top*stamp(name, np.where(x > 0, -x+1.06, -x-1.06), f, 0, -1.42, .085, 1.0), BLACK, .5, 0)                    # readable from the chase camera
label(pod_top, 'FIX LATER', p1*-1, q1*-1, 0, 0, .030, WHITE)
door = side & (z < .66)
label(door & (x > 0), 'SHATTERPROOF', read, z, sgn(.46), .562, .050)
label(door & (x < 0), 'PANEL GAPS SOLD SEPARATELY', read, z, sgn(.48), .560, .030)
label(bonnet, 'SPARE', x, -f, -.235, -1.990, .042); label(bonnet, 'PART', x, -f, -.235, -2.055, .042)
label(bonnet, 'BETA', x, -f, .21, -2.02, .130)
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), HAZARD, .6, 0)

# --- lights: the visor has one segment that gave up
lens = is_('lens'); visor = lens & (f > 2.5); dead = visor & (x < -.22); roof = lens & (z > 1)
mix(visor, rgb('C9D2DA'), .2, 0)
cells = 1-line(np.mod(x, .035)-.0175, .004)

# --- plates: the gaps are wide, and don't meet in the middle
skew = np.where(x > 0, 0, .021)
for c, w in ((2.52, .011), (1.72, .016), (.62, .013), (-.72, .018), (-1.42, .010), (-2.05, .014)): groove(hull*((f > 1.65) | (f < -.62) | (z < .60)), f-c-skew, w)
groove(bonnet, x-.012, .012); groove(hull*(np.abs(nx) > .4)*(f < 1.6), z-np.interp(f, [-2.4, -.4, 1.6], [.70, .64, .545])+.03*(x < 0), .008)
panel(bonnet, f, x, 2.02, -.235, .20, .125, .012); panel(side*(z > .52), f, z, -1.05, .625, .16, .045, .006, t=.05)
rivets(bonnet, x, f-2.49, .06); rivets(bonnet, f, ax-.43, .09); rivets(side, f, z-np.interp(f, [-2.4, -.4, 1.6, 2.9], [.735, .675, .575, .45]), .085)
for c, w in ((-.22, .012), (-.95, .009), (-1.72, .014)): groove(pod, f-c-skew*np.sign(nz+.01), w); rivets(pod, x+z, f-c-.035, .06)
groove(pod*(np.abs(nx) > .8), z-.30, .008); panel(pod_top, f, ax, -.62, 1.06, .20, .12, .012, t=-.05); panel(pod*(nz < -.8), f, ax, -.55, 1.06, .20, .12, t=.05)
for k in range(5): groove(pod_out*(np.abs(z-.45) < .07), f+1.93+k*.05, .018)
for c in (1.35, .12, -1.25): groove(bl, f-c)
rivets(bl, ax, f-1.32); rivets(bl, ax, f+1.22)
apply_grooves(BLACK)

rocket = is_('nozzle') & (ax < .6)
paint_machinery(np.where(ax < .6, (-f-2.45)/.25, (-f-2.22)/.27).clip(0, 1), PAD)
mix(trim & ~claw & (col.mean(1) > .1) & (col.mean(1) < .25), GUN, .45, .8)
stripes(trim & (ax > .9) & (f > 1.2) & (f < 1.7) & (z > .5), f+z+ax); stripes(trim & (f < -2.25) & (ax < .62) & (z > .68), x+z, .06); mix(claw, HAZARD, .4, 0); mix(stack, BLACK, .4, .5)
# tanks, and the cracks in the window
fan = is_('fan'); tank = fan & (f < -.8); mix(tank, WHITE, .35, 0); mix(tank*inside(np.abs(f+1.45)-.16), BLACK, .4, 0); mix(tank*inside(np.abs(np.abs(f+1.45)-.20)-.012), HAZARD, .4, 0)
label(tank & (nz > .3), 'HOT AIR', -x+np.sign(x)*.165, f, 0, -1.45, .052, WHITE)
mix(fan & ~tank, rgb('E8F2F6'), .5, 0); emi += (fan & ~tank)[:, None]*LAMP*.10
paint_cockpit(HAZARD, LAMP, AMBER)
mix(visor, rgb('C9D2DA'), .2, 0); mix(dead, rgb('3A3026'), .3, 0); emi += (visor*cells*np.where(dead, .0, 1.))[:, None]*LAMP*1.0; emi += (dead*cells*(x > -.30))[:, None]*AMBER*.35
mix(roof, rgb('6A3A08'), .2, 0); emi += roof[:, None]*AMBER*.9
finish(paint, .5*pod*S(1.9, 2.2, -f)+.6*(hull | is_('tail'))*S(2.1, 2.45, -f), BRIGHT)
