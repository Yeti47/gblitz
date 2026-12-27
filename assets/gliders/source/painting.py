"""Tools shared by all liveries: evaluates patterns per texel in object space (metres), so they cross UV seams cleanly.
Imported by a glider's paint.py, which is run as: python3 paint.py <work_dir> <glider_dir>"""
import sys, os, math, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
W, OUT = sys.argv[1], sys.argv[2]; FILE = os.path.basename(os.path.abspath(OUT)); OUT = f'{OUT}/textures'; os.makedirs(OUT, exist_ok=True)
import re
PARTS = eval(re.search(r'PARTS = (dict\(.*?\))', open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'modelling.py')).read(), re.S).group(1))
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
def noise(s, o=0, at=None):
    a, b, c = at or (x, f, z); q = np.stack([a*s+o, b*s+o*1.7, c*s+o*.3], 1); i = np.floor(q).astype(np.int32); t = q-i; t = t*t*(3-2*t); r = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (t[:, 0] if a else 1-t[:, 0])*(t[:, 1] if b else 1-t[:, 1])*(t[:, 2] if c else 1-t[:, 2])
                r = r+w*LAT[(i[:, 0]+a) & 31, (i[:, 1]+b) & 31, (i[:, 2]+c) & 31]
    return r
fbm = .5*noise(3)+.3*noise(8, 5)+.2*noise(21, 9)

# --- state. Always changed in place, so that a livery which imports these names sees every change.
GRAPH, DARK = rgb('343D47'), rgb('15191E')
col = np.tile(GRAPH, (len(pid), 1)); rough = np.full(len(pid), .5, np.float32); metal = np.zeros_like(rough)
emi = np.zeros_like(col); h = np.zeros_like(rough)
def mix(m, c, r=None, me=None):
    m = np.clip(m, 0, 1).astype(np.float32); col[:] = col*(1-m[:, None])+np.asarray(c, np.float32)*m[:, None]
    if r is not None: rough[:] = rough*(1-m)+r*m
    if me is not None: metal[:] = metal*(1-m)+me*m

# --- decals (projected from outside each side)
def font(sz):
    for p in ('/usr/share/fonts/TTF/DejaVuSans-BoldOblique.ttf', 'DejaVuSans-BoldOblique.ttf', 'DejaVuSans-Bold.ttf'):
        try: return ImageFont.truetype(p, sz)
        except OSError: pass
    return ImageFont.load_default(sz)
LIGHT = '/usr/share/fonts/noto/NotoSans-Light.ttf'
def text(t, sz=220, face=None):
    """A line of text in the usual bold letters, or in another font."""
    F = ImageFont.truetype(face, sz) if face else font(sz); b = F.getbbox(t); im = Image.new('L', (b[2]-b[0]+20, b[3]-b[1]+20)); ImageDraw.Draw(im).text((10-b[0], 10-b[1]), t, 255, F); return np.asarray(im, np.float32)/255
CJK, RUNIC = '/usr/share/fonts/noto-cjk/NotoSerifCJK-Black.ttc', '/usr/share/fonts/noto/NotoSansRunic-Regular.ttf'
def calligraphy(t, sz=260, path=CJK):
    """Characters from top to bottom. Japanese and runes need the Noto fonts (index 0 of the CJK collection is Japanese)."""
    F = ImageFont.truetype(path, sz, index=0); im = Image.new('L', (sz+40, (sz+20)*len(t)+20)); d = ImageDraw.Draw(im)
    for k, c in enumerate(t): d.text((20+sz/2, 10+(k+.5)*(sz+20)), c, 255, F, anchor='mm')
    return np.asarray(im, np.float32)/255
# second digit of a start number, as polygons in a 900 x 520 image
DIGITS = {
    1: [(500, 20), (690, 20), (690, 500), (580, 500), (580, 125), (500, 125)],
    2: [(470, 20), (770, 20), (810, 60), (810, 270), (770, 310), (580, 310), (580, 400), (810, 400), (810, 500), (470, 500), (470, 250), (510, 210), (700, 210), (700, 120), (470, 120)],
    3: [(470, 20), (770, 20), (810, 60), (810, 225), (775, 260), (810, 295), (810, 460), (770, 500), (470, 500), (470, 400), (700, 400), (700, 310), (530, 310), (530, 210), (700, 210), (700, 120), (470, 120)],
    4: [(470, 20), (580, 20), (580, 240), (700, 240), (700, 20), (810, 20), (810, 500), (700, 500), (700, 345), (510, 345), (470, 305)],
    5: [(470, 20), (810, 20), (810, 120), (580, 120), (580, 215), (770, 215), (810, 255), (810, 460), (770, 500), (470, 500), (470, 400), (700, 400), (700, 315), (470, 315)],
    6: [(510, 20), (810, 20), (810, 120), (580, 120), (580, 215), (770, 215), (810, 255), (810, 460), (770, 500), (510, 500), (470, 460), (470, 60)],
    7: [(470, 20), (810, 20), (810, 150), (660, 500), (535, 500), (690, 130), (690, 120), (470, 120)],
    8: [(510, 20), (770, 20), (810, 60), (810, 225), (775, 260), (810, 295), (810, 460), (770, 500), (510, 500), (470, 460), (470, 295), (505, 260), (470, 225), (470, 60)],
}
HOLES = {6: [(580, 310, 700, 405)], 8: [(580, 115, 700, 212), (580, 308, 700, 405)]}
def number(n):
    """A start number like 01, slanted. From 10 to 19, the first digit is a 1."""
    im = Image.new('L', (900, 520)); d = ImageDraw.Draw(im); sl = lambda pts: [(X+(520-Y)*.28, Y) for X, Y in pts]
    if n > 9: d.polygon(sl([(X-330, Y) for X, Y in DIGITS[1]]), 255)
    else:
        d.polygon(sl([(70, 20), (370, 20), (410, 60), (410, 460), (370, 500), (70, 500), (30, 460), (30, 60)]), 255)
        d.polygon(sl([(140, 120), (300, 120), (300, 400), (140, 400)]), 0); d.polygon(sl([(30, 235), (140, 235), (140, 260), (30, 260)]), 0)
    d.polygon(sl(DIGITS[n % 10]), 255)
    for l, t, r, b in HOLES.get(n % 10, ()): d.polygon(sl([(l, t), (r, t), (r, b), (l, b)]), 0)
    return np.asarray(im, np.float32)/255
def stamp(img, a, b, ca, cb, height, stretch=1.):
    """a: reading direction, b: up (metres)."""
    H, L = img.shape; wd = height*L/H*stretch; X = ((a-ca)/wd+.5)*(L-1); Y = (.5-(b-cb)/height)*(H-1); ok = (X > 0) & (X < L-1) & (Y > 0) & (Y < H-1)
    r = np.zeros_like(rough); Xo, Yo = X[ok], Y[ok]; k = max(1, int(H/height*px))
    if k > 1: img = np.asarray(Image.fromarray((img*255).astype(np.uint8)).filter(ImageFilter.BoxBlur(k/2)), np.float32)/255
    i, j = Yo.astype(int), Xo.astype(int); t, s = Yo-i, Xo-j
    r[ok] = (img[i, j]*(1-s)+img[i, j+1]*s)*(1-t)+(img[i+1, j]*(1-s)+img[i+1, j+1]*s)*t; return r

# --- panel lines, hatches, fasteners  (g: groove 0..1)
g = np.zeros_like(rough); fast = np.zeros_like(rough); tone = np.zeros_like(rough)
def groove(m, d, w=.0075):
    np.maximum(g, m*line(d, w), out=g)
def rivets(m, along, across, step=.07):
    q = (np.mod(along/step+.5, 1)-.5)*step; np.maximum(fast, m*inside(np.hypot(q, across)-.0055), out=fast)
def panel(m, a, b, ca, cb, ha, hb, r=.02, t=.0, scr=True):
    global tone
    d = box(a, b, ca, cb, ha, hb, r); groove(m, d); tone += m*inside(d)*t
    if scr:
        for i in (-1, 1):
            for j in (-1, 1): np.maximum(fast, m*inside(np.hypot(a-ca-i*(ha-.022), b-cb-j*(hb-.022))-.006), out=fast)

def apply_grooves(dark=rgb('101820')):
    global h, tone, col
    h -= .0035*g; h -= .0009*fast; tone = np.clip(tone, -.12, .12)
    col *= (1+tone)[:, None]; mix(g*.80, dark, .75, 0); mix(fast*.45, rgb('2A3640'), .45, .3)

def paint_machinery(nozzle, light):
    """nozzle: 0 at the front of a jet's petals, 1 at their rear edge. light: colour of the pads' rings."""
    global h, emi
    tr = is_('trim'); mix(tr, rgb('2B3239'), .38, .85)
    nz_ = is_('nozzle'); e = np.clip(nozzle, 0, 1); heat = fbm*.25+e
    mix(nz_, rgb('7B7F85'), .34, 1.); mix(nz_*S(.45, .85, heat)*.65, rgb('8A6A4E')); mix(nz_*S(.85, 1.1, heat)*.7, rgb('4F5F8C'))
    pet = nz_*(ax > .8); rad = lambda n: (np.mod(v*n, 1)-.5)*vs/n       # metres to the nearest of n radial lines
    ptl = nz_*(vs > .3)*line(rad(20), .012); h -= .006*ptl; mix(ptl*.8, DARK, .7, .6)
    du = is_('duct'); mix(du, rgb('4A4F56'), .5, .8); rib = np.abs(np.mod(f*16, 1)-.5)*2; h += du*.004*S(.4, .7, rib); mix(du*S(.7, .4, rib)*.5, DARK)
    mix(is_('engine_core'), rgb('75706A'), .42, .9); mix(is_('tail'), rgb('1E242B'), .6, .4)
    mix(is_('intake'), rgb('2C343D'), .5, .3); mix(is_('fan'), rgb('B4BDC6'), .38, .25)
    pad = is_('pad'); mix(pad, rgb('454E58'), .36, .85); rr = u
    mix(pad*line(rad(12), .010)*(vs > .3)*(nz < -.7), DARK, .7, .5)
    mix(is_('pad_core'), rgb('1B2A36'), .3, .6); mix(is_('pad_core')*line(rad(28), .012), rgb('9A6B43'), .35, 1.)
    pg = is_('pad_glow'); mix(pg, rgb('0C2B38'), .3, 0); seg = 1-line(rad(12), .018); emi += (pg*seg)[:, None]*light*.75

def paint_cockpit(accent, light, warn):
    global h, emi
    mix(is_('frame'), rgb('20272F'), .42, .5)
    tub = is_('tub'); mix(tub, rgb('2A323B'), .7, 0); groove2 = tub*np.maximum(line(np.mod(f+.3, .42)-.21, .008), line(z-.42, .008)); h -= .002*groove2; mix(groove2*.7, DARK, .8)
    fl = tub*(nz > .8)*(z < .35); mix(fl*(np.abs(np.mod((f+x)*28, 1)-.5) < .2), rgb('3B454F'), .55, .5)
    bk = is_('bulkhead'); mix(bk, rgb('303942'), .6, .1); bp = bk*np.maximum.reduce([line(box(ax, z, .0, .50, .30, .001, .0), .01), line(ax-.19, .008)*(z < .5), line(box(ax, z, .0, .83, .20, .20, .06), .009)]); h -= .003*bp; mix(bp*.8, DARK, .8)
    st = is_('seat'); mix(st, rgb('1D2228'), .78, 0); mix(st*(ax < .085)*(ax > .055), accent, .7); rb = st*(ax < .15)*line(np.mod(z*.8+np.where(z < .36, f, 0), .075)-.037, .008); h -= .004*rb; mix(rb*.6, DARK)
    mix(is_('dash'), rgb('262C33'), .62, .05); mix(is_('yoke'), rgb('1A1E23'), .5, .4)
    sc = is_('screen'); mix(sc, rgb('060B10'), .15, 0)
    fs = sc*(f > .8); ui = np.maximum.reduce([line(np.hypot(x, (z-.578)*1.0)-.030, .005)*(ax < .1), line(z-.548, .004)*(ax < .08), (np.mod(ax*70, 1) < .45)*(ax > .055)*(ax < .085)*(z > .560)*(z < .560+.03*np.abs(np.sin(ax*400))+.004),
        (ax > .13)*(ax < .215)*(np.mod(z*75, 1) < .35)*(ax < .15+.06*np.abs(np.sin(np.floor(z*75)*2.3)))])
    emi += (fs*ui)[:, None]*light*.55; ss = sc*(f < .8); bt = ss*(np.mod(f*32, 1) < .6)*(np.abs(ax-.283) < .013); emi += bt[:, None]*np.where((np.floor(f*32) % 4 == 0)[:, None], warn, light)*.35
    mix(is_('lens'), rgb('C9DCE8'), .08, .1)

def finish(paint, soot, worn_paint=rgb('DCE8F0'), wear=1.):
    """Wear and grime, then writes the textures. soot: where exhaust gases settle, 0..1. wear: 0 for a glider that is always new."""
    global col
    worn = np.clip(edge*1.6-.5, 0, 1)*S(.50, .72, fbm+.12)*(paint | is_('trim', 'pad', 'frame'))*wear
    mix(worn*.35*paint, worn_paint, .4); mix(worn*.4*(~paint), rgb('9AA3AB'), .35, .9)
    dirt = (1-ao)**1.5*.35*(~is_('intake', 'fan', 'duct', 'engine_core'))+S(.55, .8, fbm)*.05*wear; col *= (1-dirt*.45)[:, None]
    soot = soot*S(.35, .7, fbm)*.25; mix(soot, rgb('20262C'), .5)
    rough[:] = np.clip(rough+(fbm-.5)*.14*wear+dirt*.12, .05, 1)

    def full(a, bg=0.):
        o = np.full((RES, RES)+a.shape[1:], bg, np.float32); o[M] = a; return o
    H = full(h); dv, du_ = np.gradient(H*dens); B = ld('bevel')*2-1; hn = np.dstack([-du_, -dv, np.ones_like(H)]); edgeM = ~M
    B[edgeM] = (0, 0, 1); nn = np.dstack([B[..., 0]+hn[..., 0]*B[..., 2], B[..., 1]+hn[..., 1]*B[..., 2], B[..., 2]]); nn /= np.linalg.norm(nn, axis=2, keepdims=True)
    save = lambda a, n, **k: Image.fromarray((np.clip(a, 0, 1)*255+.5).astype(np.uint8)[::-1]).save(f'{OUT}/{n}', **k)
    save(full(col, .2), f'{FILE}_basecolor.png'); save(nn*.5+.5, f'{FILE}_normal.png')
    save(np.dstack([full(ao**.8, 1.), full(rough, .5), full(metal)]), f'{FILE}_orm.png'); save(full(emi), f'{FILE}_emissive.png')
    print('painted', RES)
