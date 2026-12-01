"""V-1: the village, two screens wide and one and a half tall, built around the old market lane.

The market lane (kmarket.market) is drawn first onto this bigger canvas. The canvas has the same left and top
edges as the old 585 x 328 market background (world x -9.05, y 5.04, 32 px per unit), so every existing prop
lands on exactly the same world spot. New parts only go east of x 9.23 or south of y -5.20:

  east  : the closed stationery shop at the end of the shop row, then the empty-house lane (two houses)
  south : the jangseung at the village mouth, the old zelkova (jeongja-namu) with its pyeong-sang,
          the slate bus shelter, the creek with stepping stones and the laundry stones, a willow

Walls and anchors for the game: Assets/Resources/Maps/market.json (written by export_layout below).
"""
import json
import math
import os

from pixel import Canvas, P, ramp, darken_c, lighten_c
import backgrounds as B
from backgrounds import BG, tuft, _h, path_mask, SNOW, SUMMER, AUTUMN_GRASS, TRAMPLED
import kvillage as K
import kmarket as KM

HERE = os.path.dirname(os.path.abspath(__file__))
MAP_OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Maps', 'market.json')

LEFT, TOP = -9.05, 5.04                 # the old market background's left and top edges (kept)
W, H = 1184, 512                        # 37 x 16 units
CENTER = (LEFT + W / 64, TOP - H / 64)  # (9.45, -2.96)

SLATE = ramp('#3e4450', '#5e6672', '#848c96', '#b0b6be')
CEMENT = ramp('#6e6a62', '#97928a', '#bdb8ae', '#ddd8ce')
BARK = ramp('#3a2a22', '#5a4434', '#7a604a', '#9a806a')
WATER = ramp('#22445a', '#3a6a82', '#5e94aa', '#a6d0dc')
ICE = ramp('#8ea8b8', '#b4cad6', '#d6e4ec', '#f4f8fa')
LEAVES = {
    'spring': ramp('#2c5a24', '#4a8c34', '#7cbc4c', '#b8e27a'),
    'summer': ramp('#1e4a1c', '#2f6e2a', '#4a9a38', '#8ccc58'),
    'autumn': ramp('#7a3a10', '#b05a18', '#dc8a2a', '#f6c45a'),
}


def grass_for(season):
    return {'winter': SNOW, 'spring': P['leaf'], 'summer': SUMMER, 'autumn': AUTUMN_GRASS}[season]


# ---------------------------------------------------------------- props
def _branches(c, x, y, ang, length, width, depth, col, seed, spread=0.55, tips=None):
    """Recursive bare branches: each limb splits in two, thinner and shorter, with a little hand-made wobble."""
    x1 = x + math.cos(ang) * length
    y1 = y - math.sin(ang) * length
    if width >= 2:
        c.thick_line(int(round(x)), int(round(y)), int(round(x1)), int(round(y1)), col[2] if depth > 2 else col[1], int(width))
    else:
        c.line(int(round(x)), int(round(y)), int(round(x1)), int(round(y1)), col[1])
    if depth == 0:
        if tips is not None:
            tips.append((x1, y1))
        return
    j = ((_h(seed, depth, 3) % 100) / 100 - 0.5) * 0.35
    for side, k in ((-1, 1), (1, 2)):
        _branches(c, x1, y1, ang + side * spread + j, length * (0.66 + (_h(seed, k, 4) % 12) / 100), max(1, width * 0.62),
                  depth - 1, col, seed * 3 + k, spread * 0.92, tips)


def zelkova(season):
    """The village zelkova (jeong-ja-namu): a broad umbrella crown on a thick old trunk, a straw rope round it,
    on a round stone platform. Bare branches in winter."""
    c = Canvas(136, 128)
    c.shadow(68, 123, 58, 5)
    c.ellipse(68, 116, 50, 9, K.WALLSTONE)                     # the stone platform
    for y in range(112, 125, 4):
        for x in range(22, 116, 9):
            xx = x + (y // 4 % 2) * 4
            if c.get(xx, y) is not None and c.get(xx, y - 3) is not None:
                c.line(xx, y, xx, y + 2, K.WALLSTONE[1])
    c.ellipse(68, 110, 46, 6, K.WALLSTONE, flat=True)
    c.ellipse(68, 110, 42, 4.5, [K.WALLSTONE[2]] * 4, flat=True)
    c.poly([(54, 112), (58, 74), (78, 74), (82, 112)], BARK, light_axis='x')   # the trunk, flared roots
    for (x0, x1) in [(54, 44), (58, 50), (78, 86), (82, 92)]:
        c.thick_line(x0, 108, x1, 113, BARK[1], 3)
    for y in range(78, 108, 6):                                 # deep bark furrows
        c.line(62, y, 63, y + 4, BARK[0]); c.line(72, y + 2, 73, y + 6, BARK[0])
    c.set(66, 92, BARK[0]); c.set(67, 92, BARK[0]); c.set(66, 93, BARK[0])   # a knot hole
    tips = []
    for (ang, ln, w, seed) in ((2.25, 22, 6, 1), (1.75, 24, 6, 2), (1.35, 24, 6, 3), (0.85, 22, 6, 4)):
        _branches(c, 68, 78, ang, ln, w, 4, BARK, seed, 0.5, tips)
    c.rect(56, 86, 80, 87, P['straw'][2]); c.rect(56, 88, 80, 88, P['straw'][1])   # the straw rope (geum-jul)
    for x in (60, 67, 74):                                      # white paper strips tucked in it
        c.rect(x, 89, x + 1, 93, P['white'][3]); c.set(x, 94, P['white'][2])
    if season in LEAVES:
        leaf = LEAVES[season]
        # the crown: a wide low dome of leaf clumps, darker underneath, so it reads as one umbrella
        clumps = []
        for k in range(26):
            t = k / 25
            cx = 10 + t * 116 + (_h(k, 1, 2) % 7 - 3)
            top = 18 + 34 * (2 * t - 1) ** 2                    # higher in the middle
            cy = top + _h(k, 2, 2) % 18
            clumps.append((cx, cy, 11 + _h(k, 3, 2) % 6, 8 + _h(k, 4, 2) % 4))
        for k in range(14):                                     # fill the middle of the dome
            clumps.append((26 + (k * 37) % 86, 24 + (k * 13) % 34, 13, 9))
        crown = set()
        for (cx, cy, rx, ry) in clumps:                         # one flat mass first
            for y in range(int(cy - ry), int(cy + ry) + 1):
                for x in range(int(cx - rx), int(cx + rx) + 1):
                    if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1 and 0 <= x < c.w and 0 <= y < c.h:
                        crown.add((x, y))
        for (x, y) in crown:
            c.set(x, y, leaf[2])
        for (cx, cy, rx, ry) in sorted(clumps, key=lambda q: q[1]):   # each clump: a dark lower-right rim only
            for a in range(0, 360, 4):
                t = math.radians(a)
                if not (10 <= a <= 150):
                    continue
                x, y = int(round(cx + math.cos(t) * rx)), int(round(cy + math.sin(t) * ry))
                if (x, y) in crown and (x, y + 2) in crown and (x + 1, y + 1) in crown:
                    c.set(x, y, leaf[1])
        for (x, y) in crown:                                     # light on top, shade underneath
            if (x, y - 1) not in crown or ((x, y - 2) not in crown and (x + y) % 2):
                c.set(x, y, leaf[3])
            elif (x, y + 2) not in crown or (y > 52 and (x * 3 + y) % 4 == 0):
                c.set(x, y, leaf[1])
        for x in range(c.w):                                     # no twigs sticking out above the leaves
            top = min([y for (xx, y) in crown if xx == x] or [0])
            for y in range(0, top):
                c.px[y][x] = None
            if top == 0:
                for y in range(0, 60):
                    if (x, y) not in crown:
                        c.px[y][x] = None
        for k in range(160):                                     # leaf flecks
            x, y = 4 + _h(k, 1, 7) % 128, 6 + _h(k, 2, 7) % 64
            if (x, y) in crown and (x, y - 2) in crown and (x, y + 2) in crown:
                c.set(x, y, leaf[3] if k % 3 else leaf[1])
        for (x, y) in tips[::3]:                                  # a few limbs showing through the crown
            if c.get(int(x), int(y) + 6) is not None:
                c.set(int(x), int(y) + 6, BARK[1])
    c.outline()
    return c


def jangseung(general=True):
    """A carved wooden village guardian: bulging eyes, a toothy grin, a black hat on the general."""
    c = Canvas(14, 54)
    c.shadow(7, 53, 6, 1.5)
    wood = ramp('#4a3424', '#7a5a40', '#a8835e', '#cfae84')
    c.box(3, 10, 10, 52, wood)
    if general:
        c.rect(1, 4, 12, 9, (36, 32, 30, 255)); c.rect(4, 0, 9, 4, (36, 32, 30, 255))   # the tall black hat
    else:
        c.ellipse(6.5, 8, 4, 3, wood)
    c.rect(4, 14, 9, 14, (40, 30, 24, 255))                    # brows
    for x in (4, 8):
        c.rect(x, 16, x + 1, 17, P['white'][3]); c.set(x + 1, 17, (30, 24, 20, 255))
    c.rect(6, 19, 7, 21, wood[3])                              # the nose
    c.rect(4, 23, 9, 25, P['red'][1])                          # the grin
    for x in (4, 6, 8):
        c.set(x, 24, P['white'][3])
    for y in range(29, 50, 4):                                 # carved letters down the front
        c.rect(5, y, 8, y + 1, (60, 40, 28, 255))
    c.outline()
    c.nosnow = True
    return c


def bus_shelter():
    """A slate-roofed bus shelter: plank back wall, a long wooden bench, the hand-written timetable."""
    c = Canvas(92, 66)
    c.shadow(46, 64, 44, 2)
    c.box(4, 22, 87, 62, ramp('#4a3424', '#6e4e32', '#94704a', '#b89268'))           # back wall planks
    for x in range(10, 86, 9):
        c.line(x, 23, x, 61, darken_c(P['wood'][1], 0.9))
    for x0 in (2, 86):                                         # posts
        c.rect(x0, 18, x0 + 3, 63, P['metal'][1]); c.rect(x0, 18, x0, 63, P['metal'][2])
    c.poly([(-2, 22), (6, 6), (86, 2), (94, 18)], SLATE, light_axis='y')                 # slate roof, a little sagging
    for x in range(0, 92, 5):
        for y in range(3, 21):
            if c.get(x, y) is not None:
                c.set(x, y, SLATE[1])
    c.line(46, 20, 46, 23, P['metal'][1])                                              # a bare bulb under the roof (lit at night)
    c.rect(45, 24, 47, 25, P['sun'][3]); c.set(46, 26, P['white'][3])
    c.rect(56, 28, 74, 44, P['paper'][3]); c.rect(56, 28, 74, 29, P['paper'][2])       # the timetable
    for y in range(32, 43, 2):
        c.line(58, y, 58 + 4 + _h(y, 1) % 10, y, (70, 60, 50, 255))
    c.rect(14, 30, 26, 40, (180, 60, 50, 255)); c.rect(16, 32, 24, 34, P['white'][3])  # a faded poster
    c.rect(8, 48, 84, 51, P['woodlight'][2]); c.rect(8, 48, 84, 48, P['woodlight'][3])  # the bench
    for x in (12, 46, 80):
        c.rect(x, 52, x + 1, 61, P['wood'][1])
    c.outline()
    return c


def bus_sign():
    c = Canvas(14, 46)
    c.shadow(7, 45, 4, 1)
    c.rect(6, 12, 7, 44, P['metal'][2]); c.rect(6, 12, 6, 44, P['metal'][3])
    c.ellipse(6.5, 6.5, 6, 6, P['cloth'])
    c.rect(3, 4, 10, 8, P['white'][3]); c.set(4, 9, (30, 30, 40, 255)); c.set(9, 9, (30, 30, 40, 255))   # a tiny bus
    c.outline()
    c.nosnow = True
    return c


def slate_house():
    """An empty cement house with a slate roof: shut door, a cracked window, weeds against the wall."""
    c = Canvas(104, 78)
    c.shadow(52, 76, 50, 2)
    c.box(6, 30, 98, 76, CEMENT)
    for k in range(14):                                         # rain stains down the cement
        x = 10 + _h(k, 3) % 84
        for y in range(32, 32 + 6 + _h(k, 4) % 18):
            if (y + k) % 3:
                c.set(x, y, darken_c(CEMENT[2], 0.88))
    c.poly([(0, 32), (12, 8), (92, 8), (104, 32)], SLATE, light_axis='y')
    for x in range(0, 104, 5):
        for y in range(9, 31):
            if c.get(x, y) is not None:
                c.set(x, y, SLATE[1])
    c.rect(18, 46, 34, 76, ramp('#3a2a20', '#5a4030', '#7a5a42', '#9a7a5a')[1])          # the shut door
    c.rect(19, 47, 33, 75, ramp('#3a2a20', '#5a4030', '#7a5a42', '#9a7a5a')[2])
    c.rect(29, 60, 30, 61, P['metal'][2])
    c.rect(58, 44, 84, 60, P['metal'][1]); c.rect(60, 46, 82, 58, P['glass'][1])        # the window, one pane cracked
    c.line(71, 46, 71, 58, P['metal'][1]); c.line(60, 52, 82, 52, P['metal'][1])
    c.line(63, 47, 69, 51, P['white'][3]); c.line(66, 47, 64, 51, P['white'][3])
    c.outline()
    return c


def faded_freezer():
    c = Canvas(36, 24)
    c.shadow(18, 23, 17, 1.5)
    c.box(1, 6, 34, 22, ramp('#9aa0a6', '#c4c8cc', '#dfe2e4', '#f2f4f4'))
    c.rect(1, 4, 34, 7, ramp('#9aa0a6', '#c4c8cc', '#dfe2e4', '#f2f4f4')[3])            # the sliding lid
    c.rect(4, 11, 31, 14, (200, 140, 140, 255))                 # a faded red stripe that once said "ice cream"
    for x in range(6, 30, 4):
        c.set(x, 12, (230, 200, 200, 255))
    c.outline()
    return c


def stool():
    c = Canvas(12, 12)
    c.ellipse(6, 4, 5, 2, P['cloth'], flat=True)
    for x in (2, 9):
        c.rect(x, 5, x, 11, P['cloth'][1])
    c.outline()
    return c


def mailbox():
    c = Canvas(10, 22)
    c.rect(4, 8, 5, 21, P['wood'][1])
    c.box(0, 0, 9, 9, ramp('#1e3a2a', '#2e5a3e', '#4a7e5a', '#7aa888'))
    c.rect(2, 2, 7, 3, (20, 20, 20, 255))
    c.rect(3, 0, 6, 1, P['paper'][3])                           # a returned letter sticking out
    c.outline()
    return c


def broken_jar():
    c = Canvas(22, 22)
    c.shadow(11, 21, 9, 1.5)
    c.ellipse(11, 13, 9, 8, K.ONGGI)
    c.rect(7, 4, 15, 6, K.ONGGI[1])
    for (x, y) in [(15, 8), (16, 9), (16, 10), (17, 11), (17, 12)]:                    # a crack, a missing chip
        c.set(x, y, (24, 14, 10, 255))
    c.outline()
    return c


def laundry_stones(season):
    """Flat washing stones at the water's edge, a red rubber basin, a wooden paddle, a bundle of cloth."""
    c = Canvas(80, 30)
    for (x, y, rx) in ((14, 18, 12), (40, 20, 14), (64, 17, 11)):
        c.ellipse(x, y, rx, 4.5, K.WALLSTONE)
        c.ellipse(x, y - 1, rx - 2, 2.5, [K.WALLSTONE[3]] * 4, flat=True)
    if season != 'winter':
        c.ellipse(26, 9, 7, 4, ramp('#5a0c10', '#9a1a1e', '#c8302e', '#f0705e'))           # the basin
        c.ellipse(26, 8, 5, 2, [P['white'][2]] * 4, flat=True)                            # washing in it
        c.thick_line(48, 14, 58, 10, P['woodlight'][2], 2); c.rect(57, 9, 60, 11, P['woodlight'][1])   # the paddle
    c.outline()
    c.nosnow = True
    return c


def willow(season):
    """A creek-side willow: a short leaning trunk, a rounded head of limbs, long strands hanging to the water."""
    c = Canvas(84, 96)
    c.shadow(42, 94, 22, 2.5)
    c.poly([(36, 95), (38, 58), (46, 52), (48, 95)], BARK, light_axis='x')
    tips = []
    for (ang, ln, w, seed) in ((2.3, 14, 4, 11), (1.65, 16, 4, 12), (1.1, 15, 4, 13), (0.6, 13, 3, 14)):
        _branches(c, 42, 58, ang, ln, w, 3, BARK, seed, 0.55, tips)
    if season == 'winter':
        strands = ramp('#6a5a2a', '#8e7a3a', '#b89e52', '#dcc47a')      # bare golden twigs
        step = 2
    else:
        strands = {'spring': ramp('#4a7a2a', '#76a83a', '#a6d05a', '#d8f0a0'), 'summer': ramp('#2a5a22', '#3e7a2e', '#5aa03e', '#9ad060'),
                   'autumn': ramp('#7a6a20', '#a89030', '#d0b848', '#f0e090')}[season]
        step = 1
    tips.sort()
    for i, (tx, ty) in enumerate(tips):                          # strands fall from every twig tip
        for n in range(0, 3, step):
            x0 = tx + (n - 1) * 3
            length = 34 + _h(i, n, 9) % 30
            for d in range(length):
                y = int(ty) + d
                if y >= 90:
                    break
                x = int(round(x0 + 1.2 * math.sin((d + i * 3) / 9.0) + d * 0.04 * (x0 - 42) / 20))
                if 0 <= x < 84:
                    c.set(x, y, strands[1 + (d + i + n) % 3])
    c.outline()
    return c


def school_icon():
    c = Canvas(32, 32)
    c.box(6, 14, 26, 28, P['white'])
    c.poly([(4, 14), (16, 6), (28, 14)], P['red'], light_axis='y')
    c.rect(15, 0, 16, 7, P['metal'][2]); c.rect(17, 0, 21, 3, P['cloth'][2])       # a flag on the roof
    c.rect(14, 20, 18, 28, P['wood'][1])
    c.outline()
    return c


# ---------------------------------------------------------------- the village
# ---------------------------------------------------------------- the village
#  pixel rows of the new ground (y grows downward; wy = 5.04 - y / 32)
LANE = (170, 205)        # the empty-house lane, wy -0.27 .. -1.37
ROAD = (385, 423)        # the south road (the bus comes along it), wy -7.0 .. -8.2
CREEK = (449, 481)       # wy -9.0 .. -10.0 (one row of map cells)


def _wob(n, k, amp):
    """Smooth hand-drawn wobble (0 .. amp) along a run of pixels."""
    a, b = _h(n // 14, k, 5) % (amp + 1), _h(n // 14 + 1, k, 5) % (amp + 1)
    t = (n % 14) / 14
    return int(round(a + (b - a) * t))


def _dirt_mask(bg):
    px = bg.px
    m = set()
    for y in range(80, H):
        for x in range(W):
            old = x < 585 + _wob(y, 1, 5) and y < 328 + _wob(x, 2, 5)                         # the old market lane
            shop = x < 760 + _wob(y, 3, 4) and y < LANE[1]                                     # in front of the stationery shop
            lane = LANE[0] + _wob(x, 4, 4) <= y < LANE[1] + _wob(x, 5, 4)
            yard_a = px(14.0, 0)[0] <= x < px(19.9, 0)[0] and 118 <= y < 168
            yard_b = px(21.8, 0)[0] <= x < px(26.6, 0)[0] + _wob(y, 6, 3) and 124 <= y < 172
            down = px(3.45, 0)[0] + _wob(y, 7, 4) <= x < px(5.6, 0)[0] - _wob(y, 8, 4) and y < ROAD[1]
            east = px(25.55, 0)[0] + _wob(y, 9, 3) <= x < px(26.85, 0)[0] - _wob(y, 10, 3) and LANE[0] <= y < ROAD[1]
            road = ROAD[0] + _wob(x, 11, 4) <= y < ROAD[1] - _wob(x, 12, 3)
            if old or shop or lane or yard_a or yard_b or down or east or road:
                m.add((x, y))
    return m


def _smooth(mask, keep, r=6, wobble=0.18):
    """Round off the corners of a pixel mask (box-blur and threshold, with a little noise), keeping 'keep' pixels."""
    S = [[0] * (W + 1) for _ in range(H + 1)]
    for y in range(H):
        row, acc = S[y + 1], 0
        prev = S[y]
        for x in range(W):
            acc += 1 if (x, y) in mask else 0
            row[x + 1] = prev[x + 1] + acc
    out = set()
    n = (2 * r + 1) ** 2
    for y in range(H):
        y0, y1 = max(0, y - r), min(H, y + r + 1)
        for x in range(W):
            if keep(x, y):
                out.add((x, y))
                continue
            x0, x1 = max(0, x - r), min(W, x + r + 1)
            v = (S[y1][x1] - S[y0][x1] - S[y1][x0] + S[y0][x0]) / n
            t = 0.5 + wobble * ((_h(x // 5, y // 5, 13) % 100) / 100 - 0.5)
            if v > t:
                out.add((x, y))
    return out


def village(season='summer'):
    bg = BG(W, H, W / 32, H / 32, CENTER)
    bg.season = season
    snow = season == 'winter'
    g = grass_for(season)
    ground = TRAMPLED if snow else K.YARD
    px = bg.px

    B.grass(bg, 0, 0, W, H, base=g)                             # grass everywhere, then the dirt lanes over it
    mask = _smooth(_dirt_mask(bg), lambda x, y: x < 585 and 80 <= y < 328)
    mask = path_mask(bg, mask, ground)
    for (x, y) in mask:                                         # grass creeping onto the dirt at the edges
        if x >= 585 or y >= 328:
            if (x, y + 3) not in mask and (x, y - 3) in mask and _h(x, y, 21) % 9 == 0:
                tuft(bg, x, y, g)
            elif (x - 3, y) not in mask and _h(x, y, 22) % 11 == 0:
                tuft(bg, x, y, g)
    KM.market(season, bg=bg, apron_w=752, lay_ground=False)    # the old lane's hill, apron and props (same spots)
    for x in range(585, W, 2):                                  # cart tracks along the new lane and road
        for ty in (LANE[0] + 12, LANE[0] + 24, ROAD[0] + 11, ROAD[0] + 26):
            if _h(x // 6, ty, 3) % 3 and bg.c.get(x, ty) in (ground[2],):
                bg.c.set(x, ty, darken_c(ground[2], 0.88))
    for x in range(0, 585, 2):
        for ty in (ROAD[0] + 11, ROAD[0] + 26):
            if _h(x // 6, ty, 3) % 3 and bg.c.get(x, ty) in (ground[2],):
                bg.c.set(x, ty, darken_c(ground[2], 0.88))

    # ---- the creek: pebbly banks, water (ice in winter), reeds
    c0, c1 = CREEK
    for y in list(range(c0 - 4, c0)) + list(range(c1, c1 + 4)):
        for x in range(W):
            if _h(x // 2, y, 7) % 3 == 0:
                bg.c.set(x, y, K.WALLSTONE[2] if (x + y) % 3 else K.WALLSTONE[1])
    for y in range(c0, c1):
        for x in range(W):
            if snow:
                col = ICE[2] if (x // 3 + y) % 9 else ICE[1]
                if _h(x // 9, y // 2, 8) % 17 == 0:
                    col = ICE[3]
            else:
                col = WATER[2] if (y - c0) % 7 else WATER[1]
                if _h((x + y * 3) // 5, y, 9) % 13 == 0:
                    col = WATER[3]                                # glints
                if y < c0 + 2:
                    col = WATER[0]                                # the bank's shadow on the water
            bg.c.set(x, y, col)
    if not snow:
        for k in range(8):                                        # a few fish shadows
            fx, fy = 70 + (k * 149) % (W - 140), c0 + 9 + (k * 7) % 16
            for d in range(-3, 4):
                bg.c.set(fx + d, fy, darken_c(WATER[1], 0.78))
        reed = {'spring': P['leaf'], 'summer': SUMMER, 'autumn': AUTUMN_GRASS}[season]
        for k in range(44):
            x = 12 + (k * 89) % (W - 24)
            if abs(x - px(5.0, 0)[0]) < 50:
                continue
            y = c0 - 1 if k % 2 else c1 + 3
            for d in range(4 + k % 3):
                bg.c.set(x, y - d, reed[1 + d % 2]); bg.c.set(x + 2, y - d + 1, reed[2])

    # stepping stones (jing-geom-dari) straight across, two staggered columns
    sx = px(5.0, 0)[0]
    for k, y in enumerate(range(c0 + 3, c1, 8)):
        for dx in (-9, 8):
            st = Canvas(15, 9)
            st.ellipse(7, 4.5, 6.5, 3.8, K.WALLSTONE); st.ellipse(7, 3.5, 4.5, 1.8, [K.WALLSTONE[3]] * 4, flat=True)
            st.outline()
            st.nosnow = True
            bg.prop(st, x=sx + dx + (3 if k % 2 else -2), y=y + 7)
    bg.prop(laundry_stones(season), wx=9.2, wy=-8.95)
    bg.prop(willow(season), wx=21.5, wy=-10.9)

    # ---- along the south road: the jangseung at the village mouth, the bus shelter
    bg.prop(jangseung(True), wx=-8.55, wy=-6.95)
    bg.prop(jangseung(False), wx=-7.75, wy=-6.95)
    bg.prop(bus_shelter(), wx=-1.6, wy=-6.95)
    bg.prop(bus_sign(), wx=0.45, wy=-7.05)
    # the old zelkova (jeongja-namu) and its pyeong-sang, by the laundry stones
    bg.prop(zelkova(season), wx=11.6, wy=-6.85)
    bg.prop(K.pyeongsang(), wx=14.4, wy=-6.95)
    janggi = Canvas(14, 8)                                      # a janggi board left out on the pyeong-sang
    janggi.box(0, 0, 13, 7, P['woodlight'])
    for (x, y, col) in ((3, 3, P['red'][2]), (9, 4, P['cloth'][2]), (6, 2, P['red'][2]), (10, 2, P['cloth'][2])):
        janggi.set(x, y, col)
    janggi.outline()
    bg.prop(janggi, wx=14.1, wy=-6.6)

    # ---- the east: the closed stationery shop, then the empty-house lane
    bg.prop(KM.building(128, ramp('#5a4a6a', '#8a789a', '#b6a6c4', '#dcd0e6'), KM.RED_TIN, '문구점',
                        ramp('#6a4a1a', '#a87a2a', '#d8b050', '#f0dc98'), (60, 40, 20, 255), door='closed'), wx=11.26, wy=2.29)
    bg.prop(faded_freezer(), wx=12.75, wy=1.95)
    bg.prop(stool(), wx=9.95, wy=1.95)
    house_a = K.house()
    B.gray_canvas(house_a)                                      # nobody has lived here for years
    bg.prop(house_a, wx=16.5, wy=1.0)
    bg.prop(K.stone_wall_h(96, seed=31), wx=14.7, wy=-0.15)
    bg.prop(K.stone_wall_h(80, seed=32), wx=18.6, wy=-0.15)
    bg.prop(mailbox(), wx=17.55, wy=-0.32)
    import kfarm
    bg.prop(kfarm.persimmon(season), wx=20.2, wy=0.25)
    bg.prop(slate_house(), wx=23.8, wy=1.2)
    bg.prop(broken_jar(), wx=26.1, wy=0.5)
    weeds = g if not snow else P['leaf2']
    for k in range(22):                                         # weeds grown over house B's yard
        tuft(bg, px(22.0, 0)[0] + (k * 23) % 140, 128 + (k * 7) % 38, weeds)
    bg.prop(K.pole(speaker=False), wx=21.7, wy=-0.25)           # the lane's security lamp (NightLight)
    bg.prop(B.signpost(school_icon), wx=27.35, wy=-1.75)       # "the old school ->": closed years ago

    # the meadow between the lane and the road
    for k in range(34):
        x, y = px(14.6 + (k * 1.37) % 10.4, -2.0 - (k * 0.61) % 4.4)
        tuft(bg, x, y, g)
    if not snow:
        for k in range(7):
            x, y = px(15.2 + k * 1.45, -2.6 - (k % 3) * 1.1)
            B.flower_cluster(bg, x, y, [P['jam'], P['white'], P['sun']][k % 3], 4)
    bush_r = {'winter': P['leaf2'], 'spring': P['leaf'], 'summer': SUMMER, 'autumn': B.AUT_RED}[season]
    for (wx, wy) in ((17.0, -4.3), (23.6, -3.4), (-6.2, -8.6), (27.0, -8.7)):
        bg.prop(B.bush(30, 22, bush_r), wx=wx, wy=wy)
    return bg.image()


# ---------------------------------------------------------------- walls and anchors for the game (market.json)
#  cells are 1 unit, origin (-9, 5), 37 x 16 (row r covers y 4-r .. 5-r, column c covers x c-9 .. c-8)
#   #  building / back hill   h  the shop row: blocked only above the shop fronts (y 2.3 .. 3)
#   W  wall, freezer, jar      k  persimmon tree   T  tree   P  pyeong-sang   b  bus shelter   J  jangseung
#   ~  water                   S  stepping stones (walkable)   .  open ground
ORIGIN = (-9, 5)
COLS, ROWS = 37, 16
BLOCKS = '#WkTPbJ~h'


def layout():
    rows = [['.'] * COLS for _ in range(ROWS)]

    def put(ch, x0, x1, y0, y1):
        """Mark cells whose centres fall inside world x0..x1, y0..y1."""
        for r in range(ROWS):
            for c in range(COLS):
                cx, cy = ORIGIN[0] + c + 0.5, ORIGIN[1] - r - 0.5
                if x0 <= cx <= x1 and y0 <= cy <= y1:
                    rows[r][c] = ch

    put('#', -10, 29, 3, 6)                      # the back hill
    put('h', -10, 13, 2, 3)                      # the shop row (old market + the stationery shop)
    put('#', 13, 29, 2, 3)                       # behind the houses
    put('W', 12, 13, 1, 2)                       # the freezer
    put('#', 14, 19, 1, 2)                       # empty house A
    put('#', 22, 26, 1, 2)                       # empty house B
    put('W', 13, 20, 0, 1)                       # house A's front stone wall
    put('.', 16, 17, 0, 1)                       #   its gate
    put('k', 20, 21, 0, 1)                       # the persimmon tree
    put('W', 26, 27, 0, 1)                       # the broken jar
    put('J', -9, -7, -7, -6)                     # the jangseung
    put('b', -3, 0, -7, -6)                      # the bus shelter
    put('T', 10, 13, -7, -6)                     # the zelkova on its stone platform
    put('P', 13.5, 15.5, -7, -6)                 # the pyeong-sang
    put('~', -10, 29, -10, -9)                   # the creek
    put('S', 4, 6, -10, -9)                      #   the stepping stones
    put('T', 21, 22, -11, -10)                   # the willow
    return [''.join(r) for r in rows]


ANCHORS = {
    'jeongja': (14.4, -7.35),      # in front of the pyeong-sang under the zelkova (sit, rumours)
    'tree': (11.6, -7.35),         # the zelkova itself
    'busbench': (-1.6, -7.35),     # the bus shelter: bench and timetable
    'stationery': (11.26, 1.7),    # the closed stationery shop's shutter
    'houseA': (16.6, -0.55),       # empty house A: gate, nameplate, mailbox
    'houseB': (23.8, 0.45),        # empty house B: the weedy yard
    'laundry': (9.2, -8.7),        # the laundry stones
    'bridge': (5.0, -8.55),        # the stepping stones
    'jangseung': (-8.15, -7.4),    # the village guardians
    'schoolsign': (27.35, -2.1),   # the old school sign
    'lampGround': (21.7, -0.25),   # the lane's security lamp pole (NightLight works out the lamp head)
    'busLight': (-1.6, -5.65),     # the bulb under the bus shelter roof (canvas y 24.5 of 66)
}


def export_layout():
    data = {
        'name': 'market', 'originX': ORIGIN[0], 'originY': ORIGIN[1], 'width': COLS, 'height': ROWS,
        'artCenterX': round(CENTER[0], 4), 'artCenterY': round(CENTER[1], 4), 'artLeft': LEFT, 'artTop': TOP,
        'artWidth': W / 32, 'artHeight': H / 32,
        'rows': layout(),
        'anchors': [{'name': k, 'x': v[0], 'y': v[1]} for k, v in ANCHORS.items()],
    }
    with open(MAP_OUT, 'w') as f:
        json.dump(data, f, indent=1, ensure_ascii=False)
        f.write('\n')
    meta = MAP_OUT + '.meta'
    if not os.path.exists(meta):
        import hashlib
        guid = hashlib.md5(b'mlf-map/market.json').hexdigest()
        with open(meta, 'w') as f:
            f.write(f"fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    return data
