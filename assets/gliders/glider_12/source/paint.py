"""Glider 12 - livery: bronze and orange, with a stock market on it. No company on the ticker exists. Run by build.sh, see painting.py."""
from painting import *

# --- palette
BRONZE, DEEP, BRASS, COPPER = rgb('A8693A'), rgb('5C3721'), rgb('D9A862'), rgb('D07A42')
ORANGE, INK, CREAM, GOLD, STEEL, PATINA = rgb('F0660F'), rgb('17100C'), rgb('FFE9CF'), rgb('E8B64A'), rgb('B9BDC2'), rgb('5F7F6C')
UP, DOWN, PAD = np.array([1, .40, .05], np.float32), np.array([.95, .055, .035], np.float32), rgb('FFA044')
AXIS, BAND_R = .72, .645                                            # height of the booster, and the radius of the ticker around it

hull, wing, coin, fin, trim, metal_, lens, bl, pack = (is_(n) for n in ('hull', 'wing', 'nacelle', 'fin', 'trim', 'spoiler', 'lens', 'belly', 'bulkhead'))
pack = pack & (f < -.9); radius = np.hypot(x, z-AXIS); booster = hull & (f < -.80) & (radius > .55); body = hull & ~booster; ticker = booster & (f < -1.578) & (f > -1.862) & (radius > .637)
left = x > 0
paint_machinery(np.clip((-f-2.40)/.39, 0, 1), PAD); paint_cockpit(ORANGE, PAD, rgb('FF3A20'))

# --- bronze: brushed, darker where nobody polishes it
paint = hull | wing | fin | coin; brushed = noise(1, 3, (x*90, f*3, z*90))
mix(paint, BRONZE, .30, 1.); mix(paint*S(.40, .75, fbm)*.40, DEEP); h += paint*(brushed-.5)*.00035; rough += paint*(brushed-.5)*.10
mix(paint*S(.55, .95, 1-ao)*S(.45, .7, noise(14, 2))*.35, PATINA, .7, .3)
mix(bl, rgb('241812'), .6, .5); mix(is_('frame'), rgb('2A1D15'), .4, .6)

# --- orange lacquer: the edges of the wings, the throat of the booster, and an arrow along the nose
lead = np.interp(ax, (.36, .45, .62, .90, 1.25, 1.55, 1.74, 1.84), (1.22, .88, .45, -.12, -.78, -1.32, -1.66, -1.98))-f     # metres behind the leading edge
mix(wing*inside(lead-.135), ORANGE, .28, .1); mix(wing*line(lead-.155, .012), INK, .5, 0)
mix(booster*inside(np.abs(f+.97)-.055), ORANGE, .28, .1); mix(booster*inside(np.abs(f+2.06)-.05), ORANGE, .28, .1)
for c in (-.905, -1.035, -1.995, -2.125): mix(booster*line(f-c, .012), INK, .5, 0)
low = body*inside(z-np.interp(f, (-1.0, .4, 1.6, 2.9), (.475, .445, .415, .365))); mix(low, ORANGE, .28, .1); mix(body*line(z-np.interp(f, (-1.0, .4, 1.6, 2.9), (.483, .453, .423, .373)), .010), INK, .5, 0)

# --- the barrel of a dart: rings and knurling for a good grip
grip = body & (f > 2.17) | bl & (f > 2.17); mix(grip, DEEP, .34, 1.)
for k in range(6):
    c = 2.80-k*.125; ring = grip*inside(np.abs(f-c)-.026); mix(ring, (ORANGE if k == 0 else BRASS), .22, float(k > 0)); groove(grip, np.abs(f-c)-.030, .008)
turn = np.arctan2(x, z-.36)*.17; knurl = np.maximum(line(np.mod(turn+f, .020)-.010, .005), line(np.mod(turn-f, .020)-.010, .005))*grip*(np.abs(np.mod(f-2.80+.0625, .125)-.0625) > .036); h -= .0016*knurl; mix(knurl*.6, INK, .6, .6)

# --- bright metal
needle, bell = metal_ & (f > 3), metal_ & (ax < .11) & (z > 1.0) & (f > -.8); horn = metal_ & (f > 1.9) & (f < 3); lip = metal_ & (f < -.8) & (radius > .5) & (f > -.95)
mix(metal_, BRASS, .22, 1.); mix(needle, STEEL, .16, 1.); mix(lip, COPPER, .16, 1.); mix(bell, rgb('E3B45C'), .15, 1.); mix(bell*(line(z-1.102, .006)+line(z-1.205, .005)), INK, .5, .5)
mix(horn, rgb('8E5229'), .26, 1.); mix(horn*S(2.15, 2.70, f), rgb('F0D3A0'), .20, .9)
mix(trim & ((z > .9) | (f > 1.9) | (f < -2.2)), rgb('2A1D15'), .42, .6); mix(is_('fan'), DEEP, .4, .9); mix(is_('intake'), rgb('21160F'), .5, .5)
deep = is_('fan')*S(.52, .12, radius); emi += deep[:, None]*UP*.35

# --- the chart. It glows, up in orange and down in red
mix(lens, rgb('D21F14'), .4, 0)                                     # the ripcord
# closing prices, from the tip of the left wing to the tip of the right one: pump, dump, and one last bounce
OPENING, PRICES = .06, [.15, .24, .19, .36, .50, .70, .54, .30, .12, .19, .07, .03]; WICKS = [.04, .07, .05, .05, .08, .04, .05, .06, .05, .08, .05, .05]
STEP, SCALE, FLOOR = .155, .44, -1.940                              # metres between two candles and for a price of 1; where a price of 0 is
display = wing & (nz > .5) & (f < -1.5); mix(display*inside(box(ax, f, 1.142, -1.782, .490, .180, .012)), INK, .22, 0); groove(display, box(ax, f, 1.142, -1.782, .498, .188, .015))
ruled = display*inside(box(ax, f, 1.142, -1.782, .480, .170, .0))*np.maximum(line(np.mod(f-FLOOR, .066)-.033, .003), line(np.mod(ax-.755, STEP)-STEP/2, .003)); mix(ruled*.8, DEEP, .3, .5); emi += ruled[:, None]*UP*.05
slot = np.clip(np.round((ax-.755)/STEP), 0, 5).astype(int); off = ax-.755-slot*STEP; slot = np.where(left, 5-slot, 6+slot)
before, after = np.array([OPENING]+PRICES[:-1])[slot]*SCALE, np.array(PRICES)[slot]*SCALE; low_, high = np.minimum(before, after), np.maximum(before, after); price = f-FLOOR; c = np.where((after > before)[:, None], UP, DOWN)
candle = display*np.maximum(inside(box(off, price, 0, (low_+high)/2, .046, np.maximum((high-low_)/2, .010), .004)), line(off, .009)*inside(np.abs(price-(low_+high)/2)-(high-low_)/2-np.array(WICKS)[slot]*SCALE/2))
mix(candle, c*.55, .2, 0); emi += candle[:, None]*c*1.1

def polyline(t, p, keys, height, width):
    """Metres to a line through (time, price) keys, on a chart of this height and width."""
    T, Q = np.array(keys).T*np.array([[width], [height]]); a, b = t*width, p*height; d = np.full(len(a), 9., np.float32)
    for i in range(len(T)-1):
        q, r = T[i+1]-T[i], Q[i+1]-Q[i]; s = np.clip(((a-T[i])*q+(b-Q[i])*r)/(q*q+r*r), 0, 1); d = np.minimum(d, np.hypot(a-T[i]-s*q, b-Q[i]-s*r))
    return d
# the same story again on the flights, leaning backwards with them
r = np.hypot(x, z-AXIS); R = (.56, .70, .86, 1.02, 1.18, 1.30, 1.36); le = -np.interp(r, R, (-1.04, -1.25, -1.49, -1.73, -1.97, -2.15, -2.30)); te = -np.interp(r, R, (-2.16, -2.40, -2.62, -2.80, -2.94, -3.00, -2.97))
back = (-f-le); wide = te-le; t = np.clip((back-.09)/(wide-.17), -1, 2); t = np.where(nx > 0, t, 1-t); p = (r-.695)/.575
screen = fin*inside(np.maximum(np.abs(back-.09-(wide-.17)/2)-(wide-.17)/2, np.abs(r-.98)-.300)); mix(screen, INK, .22, 0)
PUMP = [(0, .06), (.12, .14), (.22, .09), (.40, .30), (.50, .23), (.68, .58), (.76, .50), (.96, .95)]; DUMP = [(.04, .84), (.12, .95), (.26, .52), (.34, .61), (.52, .24), (.62, .32), (.78, .09), (.96, .04)]
grid = np.maximum(line((np.mod(p*5+.5, 1)-.5)*.115, .003), line((np.mod(t*8+.5, 1)-.5)*wide/8, .003)); mix(screen*grid*.8, DEEP, .3, .5); emi += (screen*grid)[:, None]*UP*.05
for side, keys, c in ((left, PUMP, UP), (~left, DUMP, DOWN)):
    d = polyline(t, p, keys, .575, .85); m = screen*side; curve_ = np.interp(t, *np.array(keys).T); emi += (m*(1-S(.006, .013, d))*1.2+m*np.exp(-(d/.035)**2)*.22+m*(p < curve_)*.10*np.clip(p/curve_.clip(.05), 0, 1))[:, None]*c

# --- the ticker around the booster, made of small lamps
PITCH = .0118; COLS, ROWS = round(2*math.pi*BAND_R/PITCH), 24
def lamps(rows):
    """Two lines of (text, rises) entries around the booster, the first one centred at the top. Returns brightness and direction per lamp."""
    F = ImageFont.truetype('/usr/share/fonts/TTF/DejaVuSans-Bold.ttf', 11); out = np.zeros((ROWS, COLS, 2), np.float32)
    for k, entries in enumerate(rows):
        size = [int(F.getlength(word)) for word, _ in entries]; gap = (COLS-sum(size))/len(size); at = COLS//2-size[0]//2
        assert gap > 5, f'{sum(size)} of {COLS} lamps are too many for {entries}'
        for (word, rises), n in zip(entries, size):
            im = Image.new('1', (n, 12)); ImageDraw.Draw(im).text((0, 5.5), word, 1, F, anchor='lm'); c = np.arange(round(at), round(at)+n) % COLS
            out[k*12:k*12+12, c, 0] = np.asarray(im, np.float32); out[k*12:k*12+12, c, 1] = rises; at += n+gap
    return out
L = lamps(([('PUMP ▲99%', 1), ('HOT AIR ▲420%', 1), ('BUBBLES ▲1337%', 1)], [('DUMP ▼99%', 0), ('PENSIONS ▼87%', 0), ('ETHICS ▼100%', 0)]))
a = (.5-np.arctan2(x, z-AXIS)/(2*math.pi))*COLS; b = (-1.578-f)/.284*ROWS; i, j = np.clip(b.astype(int), 0, ROWS-1), a.astype(int) % COLS
dot = 1-S(.30, .30+px/PITCH*1.2, np.hypot(np.mod(a, 1)-.5, np.mod(b, 1)-.5)); mix(ticker, INK, .25, 0); mix(ticker*dot, rgb('3A2416'), .3, 0)
emi += (ticker*dot*L[i, j, 0])[:, None]*np.where(L[i, j, 1:] > .5, UP, DOWN)*1.25

# --- coins: up on one side, down on the other
stack = np.where(f > -.8, 0, 1); cx, cf = np.array([.80, 1.15])[stack], np.array([-.26, -1.34])[stack]; qx, qf = ax-cx, f-cf
mix(coin, COPPER, .26, 1.); mix(coin & (np.mod((z-.176)/.056, 2) > 1), BRASS, .26, 1.)
reed = coin*(np.abs(nz) < .4)*line(np.mod(np.arctan2(qf, qx)*.226, .0118)-.0059, .005); h -= .002*reed; mix(reed*.5, DEEP, .5, 1.)
def arrow():
    im = Image.new('L', (300, 300)); d = ImageDraw.Draw(im); d.polygon([(150, 15), (285, 160), (195, 160), (195, 285), (105, 285), (105, 160), (15, 160)], fill=255); return np.asarray(im, np.float32)/255
face = coin*(nz > .8)*(z > .45); sign = face*np.where(left, stamp(arrow(), qx, qf, 0, 0, .215), stamp(arrow()[::-1], qx, qf, 0, 0, .215)); h += .003*sign; mix(sign, ORANGE, .3, .1)
bead = face*inside(np.hypot((np.mod(np.arctan2(qf, qx)*48/(2*math.pi), 1)-.5)*2*math.pi*.165/48, np.hypot(qx, qf)-.165)-.006); h += .002*bead

# --- the golden parachute
mix(pack, GOLD, .55, .55); weave = (np.sin(x*900)*np.sin(f*900)); h += pack*weave*.0003; mix(pack*line(z-1.330, .006), DEEP, .7, 0); mix(trim & (z > 1.27) & (f < -1), rgb('3A2114'), .7, 0)

# --- decals
read = np.where(left, -f, f); sgn = lambda c: np.where(left, -c, c); out = np.sign(x)*nx > .3
def print_(m, img, a, b, ca, cb, hh, stretch=1., ink=CREAM):
    """A decal with a dark rim, since bronze can be bright or dark behind it."""
    H, pad = img.shape[0], img.shape[0]//7; img = np.pad(img, pad); fat = np.asarray(Image.fromarray((img*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(H//18*2+1)), np.float32)/255
    for i, c in ((fat, INK), (img, ink)): mix(m*stamp(i, a, b, ca, cb, hh*(H+2*pad)/H, stretch), c, .4, 0)
def label(m, t_, *at): mix(m*stamp(text(t_), *at), DEEP, .7, 0)
roof = wing & (nz > .5); num = number(12)
for side, s, word in ((left, 1, 'PUMP'), (~left, -1, 'DUMP')): print_(roof*side, text(word), -x, f, -.865*s, -.79, .165, .80)
print_(body & out & (z > .43), text('NOT FINANCIAL ADVICE'), read, z, sgn(-.02), .535, .062)
print_(body*out, num, read, z, sgn(1.30), .482, .090); mix(bl*stamp(num, x, f, 0, .55, .42)*(nz < -.8), ORANGE, .5, 0)
flank = booster & out
for side, word in ((left, 'BUY HIGH'), (~left, 'SELL LOW')): print_(flank & side, text(word), read, z, sgn(-1.300), .840, .062)
for word, at, size in (('TO THE MOON*', .745, .040), ('*AND BACK', .680, .030)): print_(flank, text(word), read, z, sgn(-1.300), at, size)
top = pack & (nz > .8); label(top, 'GOLDEN', -x, f, 0, -1.215, .062); label(top, 'PARACHUTE', -x, f, 0, -1.310, .055); label(pack & (nf < -.8), 'EXECUTIVES ONLY', -x, z, .02, 1.365, .030)
# a bear was here
for k in range(4):
    c = f+1.12+k*.105-(z-.50)*.55; cut = flank*(~left)*(S(.028, .0, np.abs(z-.50)-.075+.012*(k % 3)))*inside(np.abs(c)-.012*np.clip(1-((z-.50)/.12)**2, 0, 1)); h -= .005*cut; mix(cut, INK, .7, .2)

# --- plates and fasteners
groove(booster, f+1.555); rivets(booster, np.arctan2(x, z-AXIS)*.63, f+1.53, .09); rivets(booster, np.arctan2(x, z-AXIS)*.63, f+1.925, .06)
for c in (1.62, -.62): groove(body*(z > .46), f-c)
groove(body*(f < 1.9), z-np.interp(f, (-1, 0, 1, 2), (.60, .595, .53, .45)), .004)
groove(wing*(lead > .16), f+.62); rivets(roof*(lead > .16), ax, f+2.0, .085)
for c in (1.25, .12, -.86): groove(bl, f-c)
rivets(bl, ax, f-1.22); rivets(bl, ax, f+.10); rivets(fin*(r < .69), f, r-.668, .08)
apply_grooves(INK)
finish(paint, .6*(booster | wing)*S(1.95, 2.25, -f)+.5*fin*S(2.6, 3., -f), rgb('E9BE8C'), .8)
