"""The livery of the LD-900 and of its Premium Pro version: a body without seams, and a band of metal around it. The logos, numbers, and
icons are our own: this makes fun of a way to sell things, and must never look like the badge or the product of a real company."""
from painting import *

WHITE, SNOW, PEARL, ALU, GREY = rgb('F4F5F7'), rgb('E9EBEE'), rgb('DADDE2'), rgb('D3D7DC'), rgb('4A4F57')
JET, COAL, SATIN, GOLD, CHAMPAGNE = rgb('0B0B0D'), rgb('050506'), rgb('17171A'), rgb('E9B45A'), rgb('F6D79A')
GLASS, COOL, WARM, RED, GREEN = rgb('07090D'), rgb('DCEBFF'), rgb('FFC766'), rgb('FF3B30'), rgb('4CE06A')

def livery(pro):
    body, under, metal_, ink = (JET, COAL, GOLD, GOLD) if pro else (WHITE, SNOW, ALU, GREY)
    gloss, sheen, light = (.20, .35, WARM) if pro else (.15, 0, COOL)
    paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, body, gloss, sheen); mix(is_('belly'), under, .3, sheen)
    hull, wing, nac, fin, bl, chrome, trim, lens = (is_(n) for n in ('hull', 'wing', 'nacelle', 'fin', 'belly', 'spoiler', 'trim', 'lens'))
    metal = lambda m, r=.16: mix(m, metal_, r, 1.)
    def glow(m, c, k=1.): emi[:] = emi+m[:, None]*c*k
    zc = np.interp(f, [-2.62, -1.5, .5, 2.0, 3.1, 3.3], [.52, .45, .40, .36, .335, .33]); pz = np.interp(f, [-2.42, -.6, .4, 1.02], [.42, .425, .465, .455])
    an = np.arctan2(z-pz, (ax-1.14)); read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c)

    # --- the band. Thin lines of plastic cut it into antennas, or so they say
    band = hull*(f < 3.24)*inside(np.abs(z-zc)-.030)
    metal(band, .20)
    for c in (2.55, -.62, -1.98): mix(band*inside(np.abs(f-c)-.011), SATIN if pro else PEARL, .4, 0)
    front = band*S(2.72-px, 2.72+px, f)*inside(np.abs(z-zc)-.013); mix(front, rgb('B8C6D8'), .2, 0); glow(front, light, .95)

    # --- engines
    metal(nac*S(-2.265, -2.27, f), .18); groove(nac, f+2.265, .004)
    out = nac & (np.sign(x)*nx > .2)
    mesh = out*inside(box(f, z, .44, .475, .115, .038, .038)); mix(mesh, GLASS, .5, .2)                      # what an earbud has there
    dots = mesh*(np.hypot(np.mod(f/.011, 1)-.5, np.mod(z/.011+.5*np.floor(f/.011), 1)-.5) < .30); h[:] -= .0012*dots; mix(dots, rgb('24272C'), .5, .4)
    if pro: metal(out*line(box(f, z, .44, .475, .122, .045, .045), .007))
    led = out*inside(np.hypot(f+.30, z-pz)-.0085); glow(led, light, 1.2)

    # --- a coin on each engine: the company's mark
    top = nac & (nz > .6); r = np.hypot(f-.40, ax-1.14)
    metal(top*inside(r-.062)); mix(top*line(r-.050, .004), ink*.6, .3, 1.); mix(top*inside(box(ax, f, 1.14, .40, .0075, .028, .003)), body, gloss, sheen)

    # --- wings and fins
    te = 1-np.abs(v-.5)*2                                                # 0 at the trailing edge, 1 at the leading edge
    if pro:
        for m in (wing, fin): metal(m*S(.84, .843, te)); metal(m*line(te-.79, .010)); metal(m*S(.93, .932, u))
    tip = (wing & (ax > 1.4) & (u > .90) & (te > .86)); glow(tip*1., light, .5)

    # --- decals, in thin letters: a bold one would have been a statement
    thin = lambda t: text(t, 220, LIGHT)
    def word(m, t, a, b, ca, cb, hh): mix(m*stamp(thin(t), a, b, ca, cb, hh), ink, .25, 1. if pro else 0)
    arc = (an-.75)*.232; word(nac & (np.sign(x)*nx > .1), 'LD-900' if not pro else 'LD-900 PREMIUM PRO', read, arc, sgn(-1.02 if not pro else -1.12), 0, .078)
    crown = nac & (nz > .55) & (f < -1.5); word(crown, 'G-BLITZ', np.where(x > 0, -x+1.14, -x-1.14), f, 0, -1.92, .056)
    nose = hull & (nz > .3) & (f > 1.8); word(nose, '10' if pro else '09', x, -f, 0, -2.42, .125)
    word(bl & (nz < -.8), '10' if pro else '09', x, f, 0, .75, .40)
    back = hull & (nz > .2) & (f < -.5); end = -1.455 if pro else -1.17
    for k, t in enumerate(('The same glider.', 'For more.') if pro else ('Designed by Lucrum', 'in a tax haven')): word(back, t, -x, f, 0, end-.110-k*.050, .038)

    # --- the battery, for everybody behind it to see
    c = end-.30; shell = back*line(box(-x, f, 0, c, .098, .042, .018), .009); nub = back*inside(box(-x, f, .112, c, .006, .015, .004))
    charge = back*inside(box(-x, f, 0, c, .082, .027, .008))*(-x < (.090 if pro else -.058))
    mix(shell+nub, ink, .25, 1. if pro else 0); glow((shell+nub)*pro, light, .35); mix(charge, body*.3, .3, 0); glow(charge, GREEN if pro else RED, 1.)

    # --- as few lines as possible
    for q in (1.70, -.47): groove(hull*((f > 1.6) | (f < -.43)), f-q, .004)
    groove(bl, f-1.35, .004); groove(bl, f+1.25, .004); panel(bl, f, ax, -.55, 0, .52, .30, t=0, scr=False)
    apply_grooves(ink*.35)

    paint_machinery(np.where(ax < .4, (-f-2.62)/.205, (-f-2.44)/.222).clip(0, 1), light)
    noz = is_('nozzle'); mix(noz*(.75 if pro else .8), metal_, .22, 1.); mix(is_('pad')*(.8 if pro else .9), SATIN if pro else PEARL, .3, .3)
    metal(chrome, .12); metal(trim & (f < -2.2), .14)
    mix(trim & (f > 3.2), body, gloss, sheen); mix(is_('tail'), body, gloss, sheen)
    plate = trim & (f < -.6) & (f > -1.7); mix(plate, SATIN if pro else SNOW, .10, .4 if pro else 0)
    fan = is_('fan'); mix(fan, GLASS, .4, .5); hole = fan*(np.hypot(np.mod(ax/.017+.5*np.floor(z/.0147), 1)-.5, np.mod(z/.0147, 1)-.5) < .33); mix(hole, rgb('000000'), .8, 0); h[:] -= .002*hole; mix(fan*(1-hole)*.8, metal_*.55, .35, 1.)
    paint_cockpit(ink, light, WARM if pro else COOL)
    seat = is_('seat'); mix(seat, SATIN if pro else PEARL, .5, 0); stitch = seat*line(np.mod(ax+.02, .08)-.04, .004); mix(stitch*(.9 if pro else 0), ink, .5, 0)
    mix(is_('frame'), GLASS, .08, 0)                                     # glass from edge to edge
    if not pro: mix(is_('tub', 'bulkhead')*.75, PEARL, .5, 0); mix(is_('dash')*.8, SNOW, .3, 0)
    mix(is_('yoke') & (ax > .45), WHITE, .35, 0)                           # the cables
    mix(lens, GLASS, .05, 0); camera = lens & (f < -.6); mix(camera*S(.80, .95, nz)*.35, rgb('24345E'), .05, .3)
    glow((lens & (f > 1.7)) & (np.hypot(x-.034, f-1.80) < .008), GREEN, 1.)       # it is always listening
    finish(paint, np.zeros_like(rough), rgb('C8A060') if pro else PEARL, wear=.12)
