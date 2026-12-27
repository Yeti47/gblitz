"""Glider 01 - livery. Run by build.sh, see painting.py."""
from painting import *

# --- palette
ICE, WHITE, DEEP, NAVY = rgb('62B3E4'), rgb('E8F1F7'), rgb('1A63AE'), rgb('17293D')
GRAPH, DARK, STEEL, AMBER, CYAN = rgb('343D47'), rgb('15191E'), rgb('8C949B'), rgb('F2A23A'), rgb('6FE6FF')

paint = is_('hull', 'wing', 'nacelle', 'fin', 'spoiler'); mix(paint, ICE, .27, 0)
# --- livery
nac = is_('nacelle') & (ax > .8); hull = is_('hull'); wing = is_('wing'); fin = is_('fin'); spo = is_('spoiler')
sw = f+.55*z-.22                                                      # diagonal colour break on nacelles
mix(nac*S(.56-px, .56+px, sw), WHITE); mix(nac*line(sw-.53, .075), DEEP); mix(nac*line(sw-.44, .022), WHITE)
back = -(f-.4*z)                                                      # rear of the nacelle darkens to navy
mix(nac*S(2.23-px, 2.23+px, back), NAVY, .35); mix(nac*line(back-2.19, .03), WHITE)
ns = f+.5*(z-.3)-.9*ax*.3
mix(hull*S(3.02-px, 3.02+px, ns), WHITE); mix(hull*line(ns-2.985, .07), DEEP); mix(hull*line(ns-2.905, .02), WHITE)
spine = hull*(nz > 0)*(f < 1.95)*0+hull*(nz > .2)
hw = np.where(f > 1.5, .042, .085)
mix(spine*inside(ax-hw)*(f < 2.9), WHITE); mix(spine*line(ax-hw-.028, .022)*(f < 2.9), DEEP)
zc = np.interp(f, [-2.45, -1, .5, 2, 3], [.50, .45, .41, .355, .30]); mix(hull*(nz < .8)*line(z-zc-.030, .020)*(f < 2.75)*(ax > .3), DEEP)
tipd = np.where(ax > 1.55, ax-1.98, ax-.78)*wing                      # wing tips
mix(wing*((ax > 1.55) | (f > 1.97))*S(-px, px, tipd+.10*0), WHITE); mix(wing*((ax > 1.55) | (f > 1.97))*line(tipd+.03, .035), DEEP)
mix(fin*(ax > 1.8), DEEP, .3); mix(fin*(ax < 1.12), DEEP, .3)
tf = fin*(ax > 1.2)*(ax < 1.72)*(z > .6); fd = z-.30*(-f-1.9)
mix(tf*S(1.10-px, 1.10+px, fd), DEEP); mix(tf*line(fd-1.075, .022), WHITE)
mix(spo, WHITE); mix(spo*S(1.18-px, 1.18+px, ax), DEEP); mix(spo*line(ax-1.14, .02), DEEP)
bl = is_('belly'); mix(bl, NAVY, .42); mix(bl*line(ax-.055, .012), DEEP)

# --- decals (projected from outside each side)
def number01():
    im = Image.new('L', (900, 520)); d = ImageDraw.Draw(im); sl = lambda pts: [(X+(520-Y)*.28, Y) for X, Y in pts]
    d.polygon(sl([(70, 20), (370, 20), (410, 60), (410, 460), (370, 500), (70, 500), (30, 460), (30, 60)]), 255)
    d.polygon(sl([(140, 120), (300, 120), (300, 400), (140, 400)]), 0); d.polygon(sl([(30, 235), (140, 235), (140, 260), (30, 260)]), 0)
    d.polygon(sl([(500, 20), (690, 20), (690, 500), (580, 500), (580, 125), (500, 125)]), 255); return np.asarray(im, np.float32)/255
read = np.where(x > 0, -f, f)                                         # text runs aft on +x, forward on -x
outer = nac*(np.sign(x)*nx > .35)
num, name = number01(), text('G-BLITZ')
sgn = lambda c: np.where(x > 0, -c, c)
mix(outer*stamp(num, read, z, sgn(-.42), .56, .27), WHITE); mix(outer*stamp(name, read, z, sgn(.87), .47, .072, 1.15), DEEP)
fo = tf*(np.sign(x)*nx > .2); mix(fo*stamp(num, read, z, sgn(-2.08), .925, .17), WHITE)
mix(spo*(nz > .3)*stamp(name, -x, f, 0, -2.40, .17, 1.35), DEEP)      # readable from the chase camera
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), rgb('2C4D70'))
small = text('NO STEP', 60); mix(wing*(nz > .5)*(ax < 1.0)*stamp(small, np.where(x > 0, -x+.72, -x-.72)*1., f, 0, -1.55, .035), NAVY)
tri = [(outer, .02), (outer, -1.62)]
for m_, c in tri: mix(m_*inside(box(f+.0*z, z, c, .335, .035, .022, .004))*(np.mod((f+z)*22, 1) < .5), AMBER)

# --- panel lines and hatches
vm = v*vs
for c in (3.30, 2.55, 1.80, .75, -.02, -.80, -1.50, -2.12):
    groove(hull*((f > 1.75) | (f < -.55) | (z < .66)), f-c)
tb = hull*(nz > .1); hc = np.interp(f, [-2.45, -1.2, -.5, 1.5, 2.2, 3.9], [.28, .40, .455, .30, .20, .05])
groove(tb*(f > -2.3)*(f < 2.55), ax-hc)
panel(tb, f, ax, -1.98, .13, .11, .07, t=-.05); panel(tb, f, ax, -1.15, .22, .20, .06, t=-.04)
panel(hull*(nz > .1), f, ax, 2.15, .15, .16, .035, .012, .03)
for k in range(5): groove(tb*(ax > .06)*(ax < .20), f+1.62+k*.035, .014)                      # spine louvres
an = np.arctan2(z-.43, (ax-1.32)); arc = an*.40
for c in (1.12, .62, -.10, -.88, -1.62, -2.18): groove(nac, f-c+.0*z); rivets(nac*(np.abs(np.mod(an, 1.2)-.6) < .5), arc, f-c-.028)
for a0, f0, f1 in ((.62, -2.2, .62), (2.35, -.88, 1.12), (-.35, -.1, .62), (-.45, -2.18, -.88), (1.57, -.10, 1.12)):
    groove(nac*(f > f0)*(f < f1), (an-a0)*.40)
panel(nac, f, arc, -1.25, .43, .24, .10, t=-.05); panel(nac, f, arc, .30, .82, .22, .11, t=.03); panel(nac, f, arc, -.50, .44, .23, .08, t=0)
for k in range(7): groove(nac*(np.abs(arc-.43) < .07), f+1.40-k*.05, .016)                    # vent slats in the hatch
panel(nac*(nz < 0), f, ax, -.55, 1.32, .24, .15, t=.03); panel(nac*(nz < 0), f, ax, .86, 1.32, .13, .12, t=.0)
iw = wing*(ax < 1.2)*(f < 1.97); ow = wing*(ax > 1.55); cw = wing*(f > 1.97)
groove(iw, f+1.72); groove(iw, f+.55); groove(iw, f-.35); groove(iw*(f < -1.72), ax-.74); rivets(iw, ax, f+1.69); rivets(iw, ax, f+.52)
panel(iw*(nz > 0), f, ax, -1.10, .74, .26, .12, t=-.05); panel(iw*(nz < 0), f, ax, -1.10, .74, .34, .13, t=.04)
hinge = f+1.86+.30*(ax-1.66); groove(ow, hinge, .010); groove(ow*(hinge < 0), ax-1.82); groove(ow*(hinge > 0), ax-1.86)
groove(cw, f-2.60+.25*ax*1.0, .008); groove(cw*(f < 2.60-.25*ax), ax-.45)
rud = f+2.26+.42*(z-.7); groove(tf, rud, .010); groove(tf*(rud < 0), z-1.0); groove(tf*(rud > 0), fd-.775)
groove(spo, f+2.57, .010)
for c in (.38, 1.02): groove(spo*(f < -2.57), ax-c)
groove(bl, f-1.45); groove(bl, f-.12); groove(bl, f+1.3); groove(bl, ax-.30-.0*f); panel(bl, f, ax, -1.62, 0, .20, .16, t=.05); rivets(bl, ax, f-1.42); rivets(bl, ax, f+1.27)
apply_grooves()
paint_machinery(np.clip((-f-2.5)/.36, 0, 1), CYAN)
paint_cockpit(DEEP, CYAN, AMBER)
finish(paint, nac*S(1.9, 2.5, -f))
