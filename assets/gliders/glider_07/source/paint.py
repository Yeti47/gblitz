"""Glider 07 - livery: dark green lacquer and polished silver, engraved like a banknote. Run by build.sh, see painting.py."""
from painting import *

# --- palette
BOTTLE, GREEN, MONEY, MINT, INK = rgb('06261A'), rgb('0E4A33'), rgb('357A56'), rgb('9CC9A8'), rgb('04130D')
SILVER, STEEL, IVORY = rgb('E4E8EC'), rgb('AEB6BD'), rgb('EFF3E6')
GLOW, RED = rgb('BFFFD0'), rgb('FF2A18')

paint = is_('hull', 'wing', 'nacelle', 'fin'); mix(paint, GREEN, .20, .25)
hull, wing, nac, fin, chrome = is_('hull'), is_('wing'), is_('nacelle'), is_('fin'), is_('spoiler')
stub = wing & (ax > 1.18); shoulder = wing & ~stub
an = np.arctan2(z-.40, ax-.90); arc = an*.32                             # around a fender: 0 outside, half a turn at the hull

# --- engraving: the fine, woven lines of a banknote
def braid(m, along, across, half, waves, strands, tint=MONEY, width=.0042):
    """A ribbon of interwoven waves along a line."""
    m = m & (np.abs(across) < half+.02)
    for k in range(strands):
        p = 2*np.pi*k/strands
        mix(m*line(across-half*.86*np.sin(along*waves+p)*np.cos(along*waves*.31), width), tint, .22, .35)
    for e in (-1, 1): mix(m*line(across-e*half, width*1.4), tint, .22, .35)
def rosette(m, a, b, ca, cb, radius, petals=12, rings=9, tint=MONEY, width=.0042):
    """Rings that sway in and out, each turned a little further than the last."""
    r, q = np.hypot(a-ca, b-cb), np.arctan2(b-cb, a-ca); m = m & (r < radius*1.05)
    for k in range(rings):
        base = radius*(.30+.70*(k+.5)/rings)
        for sg in (-1, 1): mix(m*line(r-base*(1+.13*sg*np.sin(petals*q+k*.42)), width), tint, .22, .35)
    mix(m*line(r-radius*.24, width*1.6), tint, .22, .35)
    return r

# --- hull: two shades, with a pinstripe between them
top = hull*(nz > -.05)*S(-px, px, np.interp(f, [-2.62, -.42, 1.62, 3.3], [.17, .30, .17, .125])-ax)*((f > 1.66) | (f < -.46))
rim = np.interp(f, [-2.62, -.42, 1.62, 3.3], [.17, .30, .17, .125])-ax
deck = hull*((f > 1.66) | (f < -.46))
mix(deck*S(-px, px, rim), BOTTLE, .16, .3); mix(deck*line(rim, .010), SILVER, .18, 1.); mix(deck*line(rim+.022, .004), SILVER, .2, 1.)
side = hull & (rim < -.03) & (z > .30) & (z < .60)
braid(hull & (f < 1.55) & (f > -2.3) & (z < .60), f, z-np.interp(f, [-2.6, -1.5, .5, 2.0], [.56, .50, .47, .455]), .036, 21, 6)
rosette(deck > 0, f, x, 2.36, 0, .105, 10, 7)
rosette(deck > 0, f, x, -1.12, 0, .200, 14, 9)

# --- fenders
crown = nac*S(-px, px, np.abs(an-np.pi/2)*-1+.62)                         # the upper side, darker, with an edge of silver
mix(crown, BOTTLE, .16, .3)
for e in (.62, .68): mix(nac*line((np.abs(an-np.pi/2)-e)*.32, .009 if e < .65 else .004), SILVER, .18, 1.)
braid(nac & (f < 1.55) & (f > -2.30), f, (an-np.pi/2)*.32, .055, 15, 8)
out = nac & (np.cos(an) > .2)
rosette(out, f, arc, -1.16, .135, .190, 18, 9)                              # behind the number, like a denomination
for c in (-2.30, -2.42): mix(nac*line(f-c, .016 if c < -2.35 else .006), SILVER, .16, 1.)
mix(nac*S(-2.42, -2.424, f), BOTTLE, .2, .3)

# --- wings and fins: silver edges, and a braid along them
te = 1-np.abs(v-.5)*2                                                    # 0 at the trailing edge, 1 at the leading edge
for m in (stub, fin): mix(m*S(.80, .803, te), SILVER, .15, 1.); mix(m*line(te-.74, .010), SILVER, .18, 1.); mix(m*S(.955, .957, u), SILVER, .15, 1.)
braid(fin & (te < .70) & (u < .94), f, z-1.02+.10*(f+2.1), .035, 26, 5, width=.0036)
mix(shoulder*S(.3, -1.2, f)*.6, BOTTLE)

bl = is_('belly'); mix(bl, INK, .3, .2); mix(bl*line(ax-.055, .008), SILVER, .2, 1.)

# --- decals
num, name, creed = number(7), text('G-BLITZ'), text('IN GREED WE TRUST')
read = np.where(x > 0, -f, f); sgn = lambda c: np.where(x > 0, -c, c); outer = nac*(np.sign(x)*nx > .35)
mix(outer*stamp(num, read-.010, z+.008, sgn(-1.16), .540, .165), INK, .3, 0)
mix(outer*stamp(num, read, z, sgn(-1.16), .540, .165), SILVER, .18, 1.)
mix(outer*stamp(text('THE 1%'), read, z, sgn(.62), .510, .068), SILVER, .18, 1.)
mix(nac*(nz > .55)*inside(box(np.where(x > 0, x-.90, x+.90), f, 0, -1.98, .20, .055, .02)), BOTTLE, .16, .3)
mix(nac*(nz > .55)*stamp(name, np.where(x > 0, -x+.90, -x-.90), f, 0, -1.98, .070, 1.0), SILVER, .18, 1.)      # readable from the chase camera
back = hull*(nz > .2)
plate = back*inside(box(x, f, 0, -1.62, .205, .072, .012)); mix(plate, SILVER, .22, 1.)
for t, c, hh in (('MY OTHER GLIDER', -1.590, .036), ('IS A YACHT', -1.650, .036)): mix(back*stamp(text(t), -x, f, 0, c, hh), INK, .4, 0)
mix(bl*stamp(num, x, f, 0, .75, .5)*(nz < -.8), SILVER, .2, 1.)
mix(bl*stamp(creed, x, f, 0, .22, .075)*(nz < -.8), SILVER, .2, 1.)

# --- polished silver, and the coin on the bow
mix(chrome, SILVER, .10, 1.)
coin = chrome & (f > 2.95) & (f < 3.03) & (ax < .075); r = np.hypot(x, z-(z[coin].max()-.070 if coin.any() else 0))
face = coin & (np.abs(nf) > .7) & (r < .053); mix(face, STEEL, .3, 1.); h[:] -= .0015*face
sign = face*stamp(text('$', 200), np.where(nf > 0, x, -x), z, 0, z[coin].max()-.070, .074); mix(sign, SILVER, .1, 1.); h[:] += .003*sign

# --- lights: tail lamps, a line below each fender's silver one, and the grille
lamp = is_('lens') & (f < -2.6)
line_ = nac*line((an+.02)*.32, .010)*(f < 1.50)*(f > -2.30); mix(line_, rgb('10301F'), .2, 0); emi += line_[:, None]*GLOW*.55
slot = hull*(nz > .2)*line(ax-.055, .008)*(f < -1.86)*(f > -2.45); mix(slot, rgb('10301F'), .2, 0); emi += slot[:, None]*GLOW*.6

# --- panel lines: few and thin, as it should look carved from one piece
for c in (1.72, .75, -.44, -2.30): groove(hull*((f > 1.65) | (f < -.43) | (z < .62)), f-c, .005)
groove(hull*(f > 1.72)*(nz > .5), x, .005)                                # the hood opens in the middle
for c in (1.20, -.25, -1.02): groove(nac*(an > -1.0)*(an < 1.2), f-c, .005)
groove(nac*(f < 1.20)*(f > -1.02), (an+.42)*.32, .005)
for k in range(7): groove(hull*(ax > .2)*(np.abs(z-.50) < .030)*(f < 1.56), f-1.44+k*.045, .012)     # louvres
for c in (1.35, .12, -1.25): groove(bl, f-c)
panel(bl, f, ax, -1.70, 0, .20, .15, t=.05); rivets(bl, ax, f-1.32); rivets(bl, ax, f+1.22)
apply_grooves(INK)

paint_machinery(np.where(ax < .4, (-f-2.62)/.215, (-f-2.52)/.335).clip(0, 1), rgb('5CFF9A'))
mix(is_('nozzle')*.6, STEEL, .2, 1.); mix(is_('trim'), SILVER, .14, 1.)
black = is_('trim') & (f > 3.2); mix(black, rgb('07090A'), .5, 0)         # behind the bars of the grille
paint_cockpit(rgb('C8A878'), GLOW, rgb('FFC23A'))
mix(is_('seat')*.85, rgb('8A5A36'), .55, 0)                                # tan leather
stitch = is_('seat')*line(np.mod(ax, .05)-.025, .004); mix(stitch, rgb('E8D2B0'), .6); mix(is_('dash')*.8, rgb('3A1E10'), .25, 0)    # and walnut
mix(is_('frame'), SILVER, .14, 1.)
mix(lamp, rgb('5A0803'), .1, 0); emi += lamp[:, None]*RED*.9
finish(paint, .25*nac*S(2.2, 2.6, -f), rgb('BFD8C8'))
