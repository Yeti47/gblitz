"""Glider 11 - livery: splinter camouflage for the office, in shades of blue. The darkest one has pinstripes. Run by build.sh, see painting.py."""
from painting import *

# --- palette
NAVY, ROYAL, SKY, MIST = rgb('172440'), rgb('2C5492'), rgb('6C96C4'), rgb('B4C8DA')
STEEL, GUN, RUBBER, WHITE, PINK, INK = rgb('A9B1BA'), rgb('2B323C'), rgb('17191D'), rgb('EEF2F6'), rgb('F28DB2'), rgb('0C1220')
BLUE, COLD, RED, PAD = rgb('2E6BFF'), rgb('EAF2FF'), rgb('FF2A20'), rgb('5C9BFF')
PINSTRIPE = .026                                                    # metres between two stripes, like a very large suit

hull, wing, nac, tur, trim, chrome, fan, lens, bl = (is_(n) for n in ('hull', 'wing', 'nacelle', 'fin', 'trim', 'spoiler', 'fan', 'lens', 'belly'))
plough = wing & (f > 2.4); tracks = is_('intake'); wheel = nac & (z < .60) & (ax < 1.336)
paint_machinery(np.clip((-f-2.35)/.18, 0, 1), PAD); paint_cockpit(SKY, COLD, PINK)

# --- camouflage: straight splinters, from the cells around random points in a stretched and tilted space
def splinters(seed, count, stretch, tilt, tints):
    """Blends the tints of the nearest random points over one texel, so that the edges are straight and clean. tints: one row per point."""
    r = np.random.RandomState(seed); c, s = math.cos(tilt), math.sin(tilt)
    turn = np.array([[c, s, .35*s], [-s, c, .2], [-.3*s, -.25, 1]], np.float32)*np.array(stretch, np.float32)[:, None]
    seeds = np.c_[r.uniform(-1.6, 1.6, count), r.uniform(-2.7, 3, count), r.uniform(0, 1.4, count)].astype(np.float32) @ turn.T; out = np.empty((len(x), tints.shape[1]), np.float32)
    for i in range(0, len(x), 200000):
        q = np.stack([x[i:i+200000], f[i:i+200000], z[i:i+200000]], 1) @ turn.T; d = (seeds**2).sum(1)-2*q @ seeds.T; n = np.arange(len(q))
        a = d.argmin(1); da = d[n, a]; d[n, a] = np.inf; b = d.argmin(1)
        gap = (d[n, b]-da)/(2*np.linalg.norm((seeds[a]-seeds[b]) @ turn, axis=1)); w = (.5-gap/px/1.4).clip(0, .5)[:, None]      # metres to the edge
        out[i:i+200000] = tints[a]*(1-w)+tints[b]*w
    return out
TINTS = np.array([[*NAVY, 1, 1], [*ROYAL, 0, 1], [*SKY, 0, 1], [*MIST, 0, 1], [0]*5], np.float32)      # colour, pinstripes, opacity
paint = hull | nac | tur | plough; mix(paint, ROYAL, .56, .1); pick = np.random.RandomState(2)
camo = splinters(11, 170, (1.5, .75, 1.3), .55, TINTS[pick.choice(4, 170, p=(.30, .28, .26, .16))])
over = splinters(5, 420, (2.1, .55, 1.5), -.75, TINTS[pick.choice(5, 420, p=(.10, .05, .06, .05, .74))]); camo = camo*(1-over[:, 4:])+over
mix(paint, camo[:, :3])
across = np.where(np.abs(nx) > .6, f, x); mix(paint*camo[:, 3]*line(np.mod(across, PINSTRIPE)-PINSTRIPE/2, .0028)*.55, SKY)
mix(wheel, ROYAL, .5, .2)

# --- tracks, wheels, guns
mix(tracks, RUBBER, .72, .3); worn = tracks*S(.4, .7, noise(9, 3))*(np.abs(nx) < .5); mix(worn*.45, STEEL, .42, .9)
tyre = trim & (ax > 1.15) & (z < .62) & (f < 2.2); mix(tyre, RUBBER, .8, 0)
gun = trim & (z > .82) & (z < 1.05) & (np.abs(ax-.62) < .12) & (f > -.75) & ~((f < -.70) & (z > 1)); mix(gun, GUN, .42, .7); mix(chrome, STEEL, .26, 1.)
mix(gun*inside(np.abs(f-.99)-.045), PINK, .45, 0); mix(gun*inside(np.abs(f-.90)-.012), WHITE, .45, 0); mix(chrome*(f > 1.95)*(z > .8), rgb('59626D'), .35, 1.)
mix(bl, rgb('1A2231'), .7, .2)

# --- decals
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); out = np.sign(x)*nx > .5
def print_(m, img, a, b, ca, cb, hh, ink=WHITE, rim=NAVY):
    """A decal with a dark rim, because the camouflage hides everything else. That is its job."""
    H, pad = img.shape[0], img.shape[0]//7; img = np.pad(img, pad); fat = np.asarray(Image.fromarray((img*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(H//18*2+1)), np.float32)/255
    for i, c in ((fat, rim), (img, ink)): mix(m*stamp(i, a, b, ca, cb, hh*(H+2*pad)/H), c, .5, 0)
def label(m, t, *at, **colours): print_(m, text(t), *at, **colours)
skirt = nac & out & (ax > 1.38); num = number(11)
label(skirt & (z < .71), 'WE ARE A FAMILY', read, z, sgn(-.04), .598, .135)
print_(tur*out, num, read, z, sgn(-1.245), .955, .165)
glacis = hull & (nz > .5) & (f > 1.64); print_(glacis, num, x, -f, 0, -2.02, .30)
label(tur & (nf < -.4), 'HUMAN RESOURCES', -x, z, 0, .950, .066)
roof = tur & (nz > .8); label(roof, 'G-BLITZ', -x, f, 0, -1.645, .085); label(roof & (z > 1.11), 'OPEN DOOR', -x, f, 0, -1.36, .042)
label(plough & (nf > .3), 'YOUR OPINION MATTERS', x, z, 0, .385, .150)
label(gun & (np.sign(x)*nx > .2), 'PINK SLIPS', read, z, sgn(-.14), .93, .062, ink=PINK, rim=GUN)
brick = nac & (nz > .8) & (z > .78) & (z < .82); local = -x+np.sign(x)*1.11
label(brick, 'MANDATORY', local, f, 0, 1.070, .043); label(brick, 'FUN', local, f, 0, .990, .043)
bin_ = nac & (f < -1.3) & (z > .73) & (z < .932); label(bin_ & (nf < -.8), 'SUGGESTIONS', -x+np.sign(x)*1.125, z, 0, .897, .042)
mix(bin_ & (nf < -.8) & (np.abs(z-.853) < .012) & (np.abs(ax-1.125) < .20), INK, .6, 0)
# what has been cleared away so far: signs on sticks
def placard():
    im = Image.new('L', (200, 260)); d = ImageDraw.Draw(im); d.rectangle((20, 20, 180, 130), fill=255); d.rectangle((92, 130, 108, 250), fill=255); return np.asarray(im, np.float32)/255
def cross():
    im = Image.new('L', (200, 260)); d = ImageDraw.Draw(im); d.line((10, 30, 190, 225), fill=255, width=26); d.line((190, 30, 10, 225), fill=255, width=26); return np.asarray(im, np.float32)/255
mix(bin_*out*inside(box(f, z, -1.68, .828, .300, .072, .01)), NAVY, .5, 0)
for k in range(6):
    for img, c in ((placard(), WHITE), (cross(), PINK))[:2 if k < 5 else 1]: mix(bin_*out*stamp(img, read, z, sgn(-1.68)-.235+k*.094, .828, .115), c, .5, 0)       # the last one is work in progress
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), SKY, .6, 0)

# --- the blade: polite above, steel below
low = plough & (z < .175); mix(low, STEEL, .34, .95)
band = plough & (nf > 0) & (z > .175) & (z < .255); mix(band, WHITE, .5, 0); mix(band*S(.25-px*7, .25+px*7, np.abs(np.mod((x+z)/.15, 1)-.5)), ROYAL, .5, 0)

# --- paper and loudspeakers
paper = fan & (z < .9); horn = fan & ~paper; mix(paper, rgb('F4F1E6'), .8, 0); mix(horn, rgb('D9DEE4'), .4, .1); mix(horn*S(.045, .035, np.hypot(ax-.235, z-1.215)), GUN, .5, .4)

# --- plates, bolts, louvres
for c in (1.72, -.70, -1.88): groove(hull, f-c)
groove(hull*(nz > .5)*(f > 1.62), ax-.50); rivets(glacis, ax-.45, f-1.68, .09); rivets(glacis, x, f-2.31, .11)
for k in range(5): groove(hull*(nz > .8)*(ax < .55), f+1.93+k*.036, .014)
rivets(skirt, f, z-.700, .10); groove(skirt, z-.672, .005)
deck = nac & (nz > .8) & (z > .72) & (z < .735); groove(deck, ax-.86); rivets(deck, f, ax-1.34, .12); rivets(deck, f, ax-.80, .12)
for c in (.36, -.44, -1.24): groove(deck, f-c)
rivets(brick, f, ax-1.29, .11); rivets(brick, f, ax-.93, .11); groove(bin_*out, z-.752, .005)
rivets(tur*out, f, z-.775, .085); rivets(tur & (nf < -.4), x, z-.865, .09); groove(tur*(nz > .8), np.hypot(x, f+1.36)-.235, .009); panel(roof & (z < 1.1), x, f, .0, -.80, .20, .055)
rivets(plough*(nf > 0), x, z-.205, .145); rivets(plough*(nf > 0), x, z-.555, .145)
for c in (.5, 1.0): groove(plough, ax-c)
for c in (1.25, .12, -1.25): groove(bl, f-c)
rivets(bl, ax, f-1.22); rivets(bl, ax, f+1.22)
apply_grooves(INK)

# --- lights
bar = lens & (z > 1.05) & (f > -.8); lamp = lens & (f > 1.5); dome = lens & (f < -.9)
mix(bar, rgb('0E2A7A'), .15, 0); mix(bar & (ax < .09), rgb('C9D6EA'), .15, 0); emi += (bar & (ax > .09))[:, None]*BLUE*1.1+(bar & (ax < .09))[:, None]*COLD*.7
mix(lamp, rgb('DCE6F2'), .12, 0); emi += lamp[:, None]*COLD*.9
mix(dome, rgb('05070B'), .06, .2); emi += (dome*inside(np.hypot(x+.42, z-1.145)-.012)*(nf > 0))[:, None]*RED*1.2
finish(paint, .5*(hull | is_('tail') | tur)*S(1.75, 2.15, -f)+.5*nac*S(2.0, 2.3, -f), rgb('8FA0B4'))
