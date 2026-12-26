"""Stage 2: paint PBR textures from the baked data maps. Run: python3 paint.py <work_dir> <out_dir>
Everything is evaluated per texel in object space (metres), so livery crosses UV seams cleanly."""
import sys, os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
W, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
import re
PARTS = eval(re.search(r'PARTS = (dict\(.*?\))', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'geometry.py')).read(), re.S).group(1))
ld = lambda n: np.load(f'{W}/{n}.npy')
pid2 = np.round(ld('part')).astype(np.int16); RES = pid2.shape[0]; M = pid2 > 0; pid = pid2[M]
P = ld('pos')[M]; x, f, z = P[:, 0], -P[:, 1], P[:, 2]; ax = np.abs(x)
Nn = ld('nrm')[M]; nx, nf, nz = Nn[:, 0], -Nn[:, 1], Nn[:, 2]
FL = ld('flow')[M]; u, v, vs = FL.T; ao = ld('ao')[M]; edge = 1-ld('edge')[M]; dens = float(np.load(f'{W}/density.npy')); px = 1/dens
is_ = lambda *n: np.isin(pid, [PARTS[k] for k in n])
S = lambda a, b, t: (lambda q: q*q*(3-2*q))(np.clip((t-a)/(b-a), 0, 1))
rgb = lambda h: np.array([int(h[i:i+2], 16)/255 for i in (0, 2, 4)], np.float32)
line = lambda d, w: 1-S(w/2-px*.3, w/2+px*.9, np.abs(d))              # AA line, d in metres
inside = lambda d: 1-S(-px*.6, px*.6, d)                              # AA fill of an SDF
def box(a, b, ca, cb, ha, hb, r=.015):
    qa, qb = np.abs(a-ca)-ha+r, np.abs(b-cb)-hb+r
    return np.hypot(np.maximum(qa, 0), np.maximum(qb, 0))+np.minimum(np.maximum(qa, qb), 0)-r

# --- tileable-ish 3D value noise
rs = np.random.RandomState(7); LAT = rs.rand(32, 32, 32).astype(np.float32)
def noise(s, o=0):
    q = np.stack([x*s+o, f*s+o*1.7, z*s+o*.3], 1); i = np.floor(q).astype(np.int32); t = q-i; t = t*t*(3-2*t); r = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (t[:, 0] if a else 1-t[:, 0])*(t[:, 1] if b else 1-t[:, 1])*(t[:, 2] if c else 1-t[:, 2])
                r = r+w*LAT[(i[:, 0]+a) & 31, (i[:, 1]+b) & 31, (i[:, 2]+c) & 31]
    return r
fbm = .5*noise(3)+.3*noise(8, 5)+.2*noise(21, 9)

# --- palette
ICE, WHITE, DEEP, NAVY = rgb('62B3E4'), rgb('E8F1F7'), rgb('1A63AE'), rgb('17293D')
GRAPH, DARK, STEEL, AMBER, CYAN = rgb('343D47'), rgb('15191E'), rgb('8C949B'), rgb('F2A23A'), rgb('6FE6FF')
col = np.tile(GRAPH, (len(pid), 1)); rough = np.full(len(pid), .5, np.float32); metal = np.zeros_like(rough)
emi = np.zeros_like(col); h = np.zeros_like(rough)
def mix(m, c, r=None, me=None):
    global col, rough, metal
    m = np.clip(m, 0, 1).astype(np.float32); col = col*(1-m[:, None])+np.asarray(c, np.float32)*m[:, None]
    if r is not None: rough = rough*(1-m)+r*m
    if me is not None: metal = metal*(1-m)+me*m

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
def font(sz):
    for p in ('/usr/share/fonts/TTF/DejaVuSans-BoldOblique.ttf', 'DejaVuSans-BoldOblique.ttf', 'DejaVuSans-Bold.ttf'):
        try: return ImageFont.truetype(p, sz)
        except OSError: pass
    return ImageFont.load_default(sz)
def text(t, sz=220):
    F = font(sz); b = F.getbbox(t); im = Image.new('L', (b[2]-b[0]+20, b[3]-b[1]+20)); ImageDraw.Draw(im).text((10-b[0], 10-b[1]), t, 255, F); return np.asarray(im, np.float32)/255
def number01():
    im = Image.new('L', (900, 520)); d = ImageDraw.Draw(im); sl = lambda pts: [(X+(520-Y)*.28, Y) for X, Y in pts]
    d.polygon(sl([(70, 20), (370, 20), (410, 60), (410, 460), (370, 500), (70, 500), (30, 460), (30, 60)]), 255)
    d.polygon(sl([(140, 120), (300, 120), (300, 400), (140, 400)]), 0); d.polygon(sl([(30, 235), (140, 235), (140, 260), (30, 260)]), 0)
    d.polygon(sl([(500, 20), (690, 20), (690, 500), (580, 500), (580, 125), (500, 125)]), 255); return np.asarray(im, np.float32)/255
def stamp(img, a, b, ca, cb, height, stretch=1.):
    """a: reading direction, b: up (metres)."""
    H, L = img.shape; wd = height*L/H*stretch; X = ((a-ca)/wd+.5)*(L-1); Y = (.5-(b-cb)/height)*(H-1); ok = (X > 0) & (X < L-1) & (Y > 0) & (Y < H-1)
    r = np.zeros_like(rough); Xo, Yo = X[ok], Y[ok]; k = max(1, int(H/height*px))
    if k > 1: img = np.asarray(Image.fromarray((img*255).astype(np.uint8)).filter(ImageFilter.BoxBlur(k/2)), np.float32)/255
    i, j = Yo.astype(int), Xo.astype(int); t, s = Yo-i, Xo-j
    r[ok] = (img[i, j]*(1-s)+img[i, j+1]*s)*(1-t)+(img[i+1, j]*(1-s)+img[i+1, j+1]*s)*t; return r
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

# --- panel lines, hatches, fasteners  (g: groove 0..1)
g = np.zeros_like(rough); fast = np.zeros_like(rough); tone = np.zeros_like(rough)
def groove(m, d, w=.0075):
    global g; g = np.maximum(g, m*line(d, w))
def rivets(m, along, across, step=.07):
    global fast; q = (np.mod(along/step+.5, 1)-.5)*step; fast = np.maximum(fast, m*inside(np.hypot(q, across)-.0055))
def panel(m, a, b, ca, cb, ha, hb, r=.02, t=.0, scr=True):
    global tone, fast
    d = box(a, b, ca, cb, ha, hb, r); groove(m, d); tone += m*inside(d)*t
    if scr:
        for i in (-1, 1):
            for j in (-1, 1): fast = np.maximum(fast, m*inside(np.hypot(a-ca-i*(ha-.022), b-cb-j*(hb-.022))-.006))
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
h -= .0035*g; h -= .0009*fast; tone = np.clip(tone, -.12, .12)
col *= (1+tone)[:, None]; mix(g*.80, rgb('101820'), .75, 0); mix(fast*.45, rgb('2A3640'), .45, .3)

# --- mechanical parts
tr = is_('trim'); mix(tr, rgb('2B3239'), .38, .85)
nz_ = is_('nozzle'); e = np.clip((-f-2.5)/.36, 0, 1); heat = fbm*.25+e
mix(nz_, rgb('7B7F85'), .34, 1.); mix(nz_*S(.45, .85, heat)*.65, rgb('8A6A4E')); mix(nz_*S(.85, 1.1, heat)*.7, rgb('4F5F8C'))
pet = nz_*(ax > .8); rad = lambda n: (np.mod(v*n, 1)-.5)*vs/n       # metres to the nearest of n radial lines
ptl = nz_*(vs > .3)*line(rad(20), .012); h -= .006*ptl; mix(ptl*.8, DARK, .7, .6)
du = is_('duct'); mix(du, rgb('4A4F56'), .5, .8); rib = np.abs(np.mod(f*16, 1)-.5)*2; h += du*.004*S(.4, .7, rib); mix(du*S(.7, .4, rib)*.5, DARK)
mix(is_('engine_core'), rgb('75706A'), .42, .9); mix(is_('tail'), rgb('1E242B'), .6, .4)
mix(is_('intake'), rgb('2C343D'), .5, .3); mix(is_('fan'), rgb('B4BDC6'), .38, .25)
pad = is_('pad'); mix(pad, rgb('454E58'), .36, .85); rr = u
mix(pad*line(rad(12), .010)*(vs > .3)*(nz < -.7), DARK, .7, .5)
mix(is_('pad_core'), rgb('1B2A36'), .3, .6); mix(is_('pad_core')*line(rad(28), .012), rgb('9A6B43'), .35, 1.)
pg = is_('pad_glow'); mix(pg, rgb('0C2B38'), .3, 0); seg = 1-line(rad(12), .018); emi += (pg*seg)[:, None]*CYAN*.75

# --- cockpit
mix(is_('frame'), rgb('20272F'), .42, .5)
tub = is_('tub'); mix(tub, rgb('2A323B'), .7, 0); groove2 = tub*np.maximum(line(np.mod(f+.3, .42)-.21, .008), line(z-.42, .008)); h -= .002*groove2; mix(groove2*.7, DARK, .8)
fl = tub*(nz > .8)*(z < .35); mix(fl*(np.abs(np.mod((f+x)*28, 1)-.5) < .2), rgb('3B454F'), .55, .5)
bk = is_('bulkhead'); mix(bk, rgb('303942'), .6, .1); bp = bk*np.maximum.reduce([line(box(ax, z, .0, .50, .30, .001, .0), .01), line(ax-.19, .008)*(z < .5), line(box(ax, z, .0, .83, .20, .20, .06), .009)]); h -= .003*bp; mix(bp*.8, DARK, .8)
st = is_('seat'); mix(st, rgb('1D2228'), .78, 0); mix(st*(ax < .085)*(ax > .055), DEEP, .7); rb = st*(ax < .15)*line(np.mod(z*.8+np.where(z < .36, f, 0), .075)-.037, .008); h -= .004*rb; mix(rb*.6, DARK)
mix(is_('dash'), rgb('262C33'), .62, .05); mix(is_('yoke'), rgb('1A1E23'), .5, .4)
sc = is_('screen'); mix(sc, rgb('060B10'), .15, 0)
fs = sc*(f > .8); ui = np.maximum.reduce([line(np.hypot(x, (z-.578)*1.0)-.030, .005)*(ax < .1), line(z-.548, .004)*(ax < .08), (np.mod(ax*70, 1) < .45)*(ax > .055)*(ax < .085)*(z > .560)*(z < .560+.03*np.abs(np.sin(ax*400))+.004),
    (ax > .13)*(ax < .215)*(np.mod(z*75, 1) < .35)*(ax < .15+.06*np.abs(np.sin(np.floor(z*75)*2.3)))])
emi += (fs*ui)[:, None]*CYAN*.55; ss = sc*(f < .8); bt = ss*(np.mod(f*32, 1) < .6)*(np.abs(ax-.283) < .013); emi += bt[:, None]*np.where((np.floor(f*32) % 4 == 0)[:, None], AMBER, CYAN)*.35
mix(is_('lens'), rgb('C9DCE8'), .08, .1)

# --- light wear & grime: this is a clean race craft, so keep it subtle
worn = np.clip(edge*1.6-.5, 0, 1)*S(.50, .72, fbm+.12)*(paint | is_('trim', 'pad', 'frame'))
mix(worn*.35*paint, rgb('DCE8F0'), .4); mix(worn*.4*(~paint), rgb('9AA3AB'), .35, .9)
dirt = (1-ao)**1.5*.35*(~is_('intake', 'fan', 'duct', 'engine_core'))+S(.55, .8, fbm)*.05; col *= (1-dirt*.45)[:, None]
soot = nac*S(1.9, 2.5, -f)*S(.35, .7, fbm)*.25; mix(soot, rgb('20262C'), .5)
rough = np.clip(rough+(fbm-.5)*.14+dirt*.12, .05, 1)

# --- write maps
def full(a, bg=0.):
    o = np.full((RES, RES)+a.shape[1:], bg, np.float32); o[M] = a; return o
H = full(h); dv, du_ = np.gradient(H*dens); B = ld('bevel')*2-1; hn = np.dstack([-du_, -dv, np.ones_like(H)]); edgeM = ~M
B[edgeM] = (0, 0, 1); nn = np.dstack([B[..., 0]+hn[..., 0]*B[..., 2], B[..., 1]+hn[..., 1]*B[..., 2], B[..., 2]]); nn /= np.linalg.norm(nn, axis=2, keepdims=True)
save = lambda a, n, **k: Image.fromarray((np.clip(a, 0, 1)*255+.5).astype(np.uint8)[::-1]).save(f'{OUT}/{n}', **k)
save(full(col, .2), 'glider_01_basecolor.png'); save(nn*.5+.5, 'glider_01_normal.png')
save(np.dstack([full(ao**.8, 1.), full(rough, .5), full(metal)]), 'glider_01_orm.png'); save(full(emi), 'glider_01_emissive.png')
print('painted', RES)
