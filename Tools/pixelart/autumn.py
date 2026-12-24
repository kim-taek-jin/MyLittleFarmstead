"""F-3a, the autumn rites: the grave path, songpyeon, the Chuseok visitors and the lit window of the empty house,
the rice harvest, kimjang (kimchi-making) and the jar buried by the wall."""
import math
import os
from PIL import Image
from pixel import Canvas, P, ramp, seeded, darken_c
from haggle import PixelMap
from characters import W, H
import villagers as V
import spring as SP

GRASS = ramp('#3f5a24', '#5f7f30', '#8ba444', '#b8c866')
DRYGRASS = ramp('#6a5a24', '#94803a', '#bca654', '#dccc84')
GOLD = ramp('#7a5a18', '#b08a28', '#dcb844', '#f4de84')
RUBBER = ramp('#5e1414', '#92221e', '#c23a30', '#e06a58')          # the red rubber basin every yard owns
CABBAGE = ramp('#4a7a2c', '#7aa844', '#b4d070', '#e4eeb0')
CABWHITE = ramp('#b4bc98', '#d4dcb8', '#eef2dc', '#fbfcf2')
CHILI = ramp('#6e1410', '#a8241a', '#d8442a', '#f07a4a')
CLAY = ramp('#2e1810', '#4e2a1a', '#7a4628', '#a86a40')
STRAW = P['straw']
STONE = ramp('#4c4c50', '#74747a', '#9c9ca2', '#c6c6ca')
DOUGH = ramp('#b8b0a0', '#dcd6c8', '#f2eee4', '#fdfcf8')
MUGWORT = ramp('#3e5a30', '#5e8044', '#86a866', '#b4cc94')
PINK = ramp('#a8586e', '#d08498', '#ecb0be', '#fadce2')
MATC = ramp('#8a7440', '#b09858', '#d2bc7c', '#ead8a4')


# ---------------------------------------------------------------- the back hill
def _grave(clean):
    c = Canvas(64, 38)
    c.shadow(32, 34, 28, 3)
    pal = GRASS if clean else DRYGRASS
    c.ellipse(32, 22, 24, 13, pal)
    for y in range(22, 34):                                            # the foot of the mound spreads into the ground
        half = 24 + (y - 22) * 0.35
        for x in range(int(32 - half), int(32 + half) + 1):
            t = (x - 32) / half
            c.set(x, y, pal[1] if t > 0.55 or y > 30 else pal[2])
    for y in range(11, 33):                                            # mown grass: short, even ticks
        for x in range(9, 56):
            if c.get(x, y) and SP._h(x, y, 21) % 11 == 0:
                c.set(x, y, pal[3] if (x + y) < 46 else pal[1])
                c.set(x, y + 1, pal[1])
    if not clean:                                                      # a summer's worth of weeds
        for i in range(30):
            x = 9 + SP._h(i, 3, 5) % 46
            y = 14 + SP._h(i, 7, 6) % 18
            h = 5 + SP._h(i, 9, 7) % 7
            lean = SP._h(i, 11, 8) % 5 - 2
            c.line(x, y, x + lean, y - h, GRASS[1 + i % 3])
            c.set(x + lean, y - h, DRYGRASS[3])
    c.outline()
    c.rect(24, 33, 40, 35, STONE[2]); c.rect(24, 33, 40, 33, STONE[3]); c.rect(24, 36, 40, 36, STONE[0])    # the low offering stone
    if clean:
        c.rect(27, 30, 30, 32, P['white'][3]); c.rect(27, 32, 30, 32, P['white'][1])                         # a cup
        c.ellipse(35, 31, 3, 2, P['orange']); c.set(35, 29, P['leaf'][1]); c.set(36, 29, P['leaf'][2])          # a persimmon
    c.nosnow = True
    return c


def weeds():
    """A knee-high clump on the path, to be cut with a sickle."""
    c = Canvas(22, 20)
    for i, (x1, y1) in enumerate(((2, 7), (5, 3), (8, 6), (11, 1), (14, 5), (17, 3), (20, 8), (7, 10), (15, 10))):
        c.line(11 + (x1 - 11) // 3, 18, x1, y1, GRASS[1 + i % 3])
        if i % 2:
            c.set(x1, y1, DRYGRASS[3]); c.set(x1, y1 + 1, DRYGRASS[2])
    c.outline()
    c.nosnow = True
    return c


# ---------------------------------------------------------------- songpyeon
def _songpyeon(c, x, y, pal, r=4):
    """A half-moon rice cake: flat side down, a pinched seam along the top."""
    for yy in range(-r, 2):
        half = math.sqrt(max(0, 1 - (yy / (r + 0.4)) ** 2)) * (r + 1.6) if yy < 0 else r + 1.2 - yy
        for xx in range(-int(half), int(half) + 1):
            c.set(x + xx, y + yy, pal[3] if yy < -r + 2 and xx < 1 else pal[1] if yy >= 1 or xx > half - 1.6 else pal[2])
    c.line(x - r + 1, y - 1, x + r - 1, y - 1, pal[1])


def songpyeon():
    c = Canvas(32, 32)
    c.shadow(16, 28, 13, 2)
    c.ellipse(16, 23, 14, 5.5, ramp('#8a8a94', '#b8b8c0', '#dedee2', '#fafafa'))
    for i in range(16):                                                 # pine needles under the cakes
        a = SP._h(i, 1, 2) % 24
        c.line(4 + a, 22 + i % 4, 8 + a, 20 + i % 4, P['pine'][1 + i % 2] if 'pine' in P else P['leaf'][0])
    for (x, y, pal) in ((10, 20, DOUGH), (22, 20, MUGWORT), (16, 15, PINK), (16, 24, DOUGH)):
        _songpyeon(c, x, y, pal)
    c.outline()
    return c


def songpyeon_tray():
    """A low table in the mill: a bowl of dough, fillings, a tray of finished (and lopsided) songpyeon on pine needles."""
    c = Canvas(56, 28)
    c.shadow(28, 25, 25, 2)
    for x in (6, 47):
        c.rect(x, 16, x + 2, 25, P['wood'][1])
    c.rect(2, 10, 53, 17, P['wood'][2]); c.rect(2, 10, 53, 10, P['wood'][3]); c.rect(2, 17, 53, 18, P['wood'][0])
    c.ellipse(11, 9, 7, 4, ramp('#8a8a94', '#b8b8c0', '#dedee2', '#fafafa')); c.ellipse(11, 6, 5, 3, DOUGH)
    for (x, col) in ((21, P['straw']), (27, P['leaf'])):                # sesame, beans
        c.ellipse(x, 11, 2.6, 1.8, [CLAY[1]] * 4, flat=True); c.set(x - 1, 10, col[2]); c.set(x, 10, col[3]); c.set(x + 1, 11, col[2])
    c.ellipse(42, 11, 10, 4, MATC)
    for i in range(9):
        c.line(33 + i * 2, 12 + i % 2, 36 + i * 2, 10 + i % 2, P['leaf'][0])
    for (x, y, pal, r) in ((36, 11, DOUGH, 3), (43, 10, MUGWORT, 3), (49, 11, PINK, 2), (40, 13, DOUGH, 2)):
        _songpyeon(c, x, y, pal, r)
    c.outline()
    c.nosnow = True
    return c


# ---------------------------------------------------------------- the harvest
def cut_px(x, y):
    """After the harvest: dry pale mud and rows of short stubble, a few dropped straws."""
    col = SP.MUD[2] if SP._h(x // 3, y // 2, 31) % 5 else SP.MUD[3]
    row = y // 7
    lx = (x + row * 2 + SP._h(row, 0, 8) % 3) % 6
    ly = y % 7
    if ly in (2, 3) and lx in (1, 3):
        col = GOLD[3] if ly == 2 else GOLD[2]
    elif ly == 3 and lx == 2:
        col = GOLD[1]
    elif ly == 4 and lx in (1, 2, 3):
        col = darken_c(SP.MUD[1], 0.95)
    if SP._h(x // 7, y, 33) % 61 == 0:
        col = STRAW[2]
    return col


def paddy_cut():
    SP.STYLES['cut'] = cut_px
    return SP.paddy_overlay('cut')


def rice_ripe():
    """A clump of ripe rice, heads bowed with grain."""
    c = Canvas(24, 26)
    for i, (x1, y1, d) in enumerate(((4, 8, -1), (7, 4, -1), (10, 2, -1), (14, 2, 1), (17, 5, 1), (20, 9, 1), (12, 5, 1))):
        c.line(12, 24, x1, y1, GOLD[1 + i % 2])
        for k in range(5):
            c.set(x1 + d * (k // 2), y1 + k, GOLD[3] if k % 2 else GOLD[2])
    for (x, y) in ((8, 22), (15, 22), (12, 18)):
        c.line(x, 24, x, y, GRASS[2])
    c.outline()
    c.nosnow = True
    return c


def rice_sheaf():
    """Cut and tied: a sheaf standing on its own feet."""
    c = Canvas(20, 26)
    c.shadow(10, 23, 8, 2)
    c.poly([(7, 13), (12, 13), (17, 24), (2, 24)], GOLD, light_axis='x')
    c.poly([(3, 4), (16, 4), (12, 13), (7, 13)], GOLD, light_axis='x')
    for x in range(3, 17, 2):
        c.set(x, 3 + SP._h(x, 1, 2) % 3, GOLD[3]); c.set(x + 1, 5, GOLD[1]); c.set(x, 22, GOLD[1])
    c.rect(6, 12, 13, 14, STRAW[1]); c.rect(6, 12, 13, 12, STRAW[3])
    c.outline()
    c.nosnow = True
    return c


# ---------------------------------------------------------------- kimjang
def _basin(c, cx, cy, rx, ry, depth):
    for y in range(int(depth) + 1):
        half = rx * (1 - 0.18 * y / depth)
        for x in range(int(cx - half), int(cx + half) + 1):
            t = (x - cx) / half
            c.set(x, cy + y, RUBBER[1] if t > 0.4 else RUBBER[3] if t < -0.75 else RUBBER[2])
    c.ellipse(cx, cy + depth, rx * 0.82, ry * 0.5, [RUBBER[1]] * 4, flat=True)
    c.ellipse(cx, cy, rx, ry, [RUBBER[3]] * 4, flat=True)
    c.ellipse(cx, cy, rx - 1.6, ry - 1.2, [RUBBER[0]] * 4, flat=True)


def _half_cabbage(c, x, y, red=False):
    """A napa cabbage split in half, cut face up."""
    c.ellipse(x, y, 7, 3.6, CABBAGE)
    c.ellipse(x - 1, y - 0.5, 5, 2.4, CABWHITE)
    for i in range(3):
        c.line(x - 5, y - 1 + i, x + 3, y - 1 + i, CABWHITE[1] if i % 2 else CABBAGE[3])
    if red:
        for i in range(10):
            c.set(x - 5 + SP._h(i, x, 3) % 10, y - 2 + SP._h(i, y, 4) % 4, CHILI[1 + i % 3])


def gimjang_salt():
    """Two red basins: halved cabbages going limp in brine, a sack of salt."""
    c = Canvas(76, 38)
    c.shadow(36, 34, 34, 3)
    c.poly([(60, 14), (71, 14), (74, 33), (57, 33)], ramp('#8c8c86', '#b6b6ae', '#dcdcd4', '#f6f6f0'), light_axis='x')      # salt sack
    c.rect(61, 12, 70, 14, P['white'][3]); c.rect(62, 22, 69, 25, P['blue'][2] if 'blue' in P else (70, 110, 170, 255))
    _basin(c, 19, 19, 17, 7, 13)
    _basin(c, 44, 23, 14, 6, 10)
    for (cx, cy, rx) in ((19, 19, 14), (44, 23, 11)):
        c.ellipse(cx, cy, rx, 4.4, [(150, 184, 176, 255)] * 4, flat=True)
    for (x, y) in ((13, 17), (24, 18), (18, 20), (42, 22), (48, 24)):
        _half_cabbage(c, x, y)
    c.outline()
    c.nosnow = True
    return c


def gimjang_table():
    """A straw mat: the red seasoning basin in the middle, cabbages waiting on one side and dressed ones on the other."""
    c = Canvas(92, 40)
    c.poly([(8, 12), (84, 12), (91, 36), (1, 36)], None, solid=MATC[2])
    for y in range(12, 37):
        for x in range(1, 92):
            if c.get(x, y):
                c.set(x, y, MATC[1] if (y % 4 == 0) else MATC[3] if (x + y) % 9 == 0 else MATC[2])
    c.outline()
    _basin(c, 46, 17, 17, 7, 11)
    c.ellipse(46, 17, 14, 5, CHILI)
    for i in range(26):
        a = SP._h(i, 5, 41) % 24 - 12; b = SP._h(i, 9, 42) % 7 - 3
        c.set(46 + a, 17 + b, (CABBAGE[2], P['white'][3], CHILI[3])[i % 3])
    for (x, y) in ((14, 20), (22, 26), (12, 30)):
        _half_cabbage(c, x, y)
    for (x, y) in ((72, 20), (80, 26), (70, 31)):
        _half_cabbage(c, x, y, red=True)
    c.nosnow = True
    return c


def kimchi_jar():
    """The kimjang jar, buried to its neck by the wall: a lid, a collar of straw, and a flat stone with a letter's corner under it."""
    c = Canvas(40, 24)
    c.ellipse(16, 17, 15, 5, [P['dirt'][1]] * 4, flat=True)
    for i in range(22):                                                 # straw collar
        a = i / 22 * math.tau
        x0, y0 = 16 + math.cos(a) * 9, 15 + math.sin(a) * 3
        c.line(x0, y0, x0 + math.cos(a) * 5, y0 + math.sin(a) * 2.2 + 1, STRAW[1 + i % 3])
    c.ellipse(16, 12, 9, 4.5, CLAY)
    c.ellipse(16, 10, 9, 3.4, [CLAY[2]] * 4, flat=True); c.line(9, 9, 15, 7, CLAY[3])
    c.rect(14, 6, 18, 8, CLAY[2]); c.rect(14, 6, 17, 6, CLAY[3])
    c.rect(32, 15, 37, 17, P['paper'][3])                               # the letter
    c.ellipse(33, 19, 5, 2.4, STONE)
    c.outline()
    c.nosnow = True
    return c


# ---------------------------------------------------------------- items
def _bowl(c, cx, cy, rx, pal):
    c.ellipse(cx, cy + 5, rx * 0.62, 3, [pal[0]] * 4, flat=True)
    for y in range(8):
        half = rx * math.sqrt(1 - (y / 9) ** 2)
        for x in range(int(cx - half), int(cx + half) + 1):
            c.set(x, cy + y, pal[1] if x > cx + half * 0.5 else pal[3] if x < cx - half * 0.7 else pal[2])
    c.ellipse(cx, cy, rx, 3.6, [pal[3]] * 4, flat=True)
    c.ellipse(cx, cy, rx - 1.6, 2.4, [pal[1]] * 4, flat=True)


def new_rice():
    """A small cloth sack of this year's rice, tied at the neck, a few grains spilled."""
    c = Canvas(32, 32)
    c.shadow(16, 28, 11, 2)
    c.ellipse(16, 20, 10, 9, ramp('#8a7a5a', '#b8a680', '#dccda8', '#f4ead0'))
    c.poly([(11, 5), (21, 5), (18, 11), (14, 11)], ramp('#8a7a5a', '#b8a680', '#dccda8', '#f4ead0'), light_axis='x')
    c.rect(13, 10, 19, 11, P['red'][2])
    c.ellipse(16, 21, 4.4, 4.4, [GOLD[2]] * 4, flat=True); c.line(14, 24, 17, 18, GOLD[1]); c.set(18, 19, GOLD[3]); c.set(15, 20, GOLD[3])
    c.outline()
    for (x, y) in ((4, 27), (7, 28), (26, 28), (28, 26)):
        c.set(x, y, P['white'][3]); c.set(x + 1, y, P['white'][2])
    return c


def new_rice_bowl():
    c = Canvas(32, 32)
    c.shadow(16, 27, 11, 2)
    _bowl(c, 16, 17, 11, ramp('#7a5a2a', '#ac8640', '#d4b05c', '#f2dc94'))          # a brass bowl
    c.ellipse(16, 14, 9, 5.4, DOUGH)
    for i in range(16):
        c.set(9 + SP._h(i, 2, 51) % 14, 10 + SP._h(i, 4, 52) % 6, DOUGH[1] if i % 3 else P['white'][3])
    c.outline()
    for (x, y) in ((12, 6), (12, 4), (13, 3), (19, 6), (20, 5), (20, 3)):
        c.set(x, y, (236, 236, 240, 170))
    return c


def kimchi():
    c = Canvas(32, 32)
    c.shadow(16, 27, 12, 2)
    _bowl(c, 16, 17, 12, ramp('#7c828a', '#a8b0b8', '#d2d8dc', '#f6f8fa'))
    c.ellipse(16, 14, 9.5, 4.6, CHILI)
    for (x, y) in ((11, 13), (17, 11), (21, 14), (14, 16)):
        c.poly([(x - 3, y), (x + 1, y - 2), (x + 4, y), (x, y + 2)], CABWHITE, light_axis='x')
        c.set(x, y, CHILI[2]); c.set(x + 1, y + 1, CHILI[1]); c.set(x + 3, y, CABBAGE[1]); c.set(x - 2, y, CHILI[3])
    c.outline()
    return c


# ---------------------------------------------------------------- the people who come down for Chuseok
def _head(m, hair_top, hair_side):
    m.seg(2, 6, 9, 'J'); m.seg(3, 5, 9, 'J')
    for y in range(4, 7):
        m.seg(y, 4, 9, 'J')
    for y in range(7, 13):
        m.seg(y, 5, 9, 's')
    m.seg(7, 5, hair_top, 'J')
    for y in range(7, hair_side):
        m.seg(y, 4, 4, 'J')
    m.seg(9, 7, 7, 'E')
    m.seg(11, 5, 5, 'r'); m.seg(11, 9, 9, 'o')
    m.seg(12, 6, 9, 's'); m.seg(13, 8, 9, 'S')


def mina_mom():
    """A bob to the jaw, a beige trench coat, a dark skirt, flat shoes; still dressed for the office."""
    pal = dict(V.BASE)
    coat = ramp('#7e6442', '#a88a5e', '#cfb286', '#ecd8b4')
    pal.update({'H': (40, 26, 26, 255), 'J': (74, 46, 38, 255), 'K': (116, 78, 62, 255), 'd': coat[2], 'D': coat[1], 'u': coat[3],
                'c': P['white'][3], 'g': (66, 60, 78, 255), 'G': (46, 42, 56, 255), 'n': (60, 40, 40, 255), 'B': coat[0], 'R': (196, 70, 80, 255)})
    m = PixelMap(W, H)
    _head(m, 8, 13)
    for y in range(8, 13):
        m.seg(y, 3, 4, 'J')
    m.put(9, 7, 's'); m.put(10, 7, 's')
    m.seg(11, 9, 9, 'R')
    for y in range(14, 25):
        m.seg(y, 3 if y < 22 else 4, 9, 'd')
    for y in range(15, 21):
        m.seg(y, 2, 2, 'd')
    m.seg(14, 8, 9, 'c'); m.seg(15, 9, 9, 'c')
    m.seg(21, 2, 2, 's'); m.seg(19, 4, 9, 'B')
    m.seg(25, 5, 9, 'g'); m.seg(26, 6, 8, 's'); m.seg(27, 5, 8, 'n'); m.seg(28, 5, 8, 'n')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'J': ('H', 'K'), 'g': ('G', 'g')})
    for y in range(16, 25):
        m.put(10, y, 'D')
    return V._frame(m, pal)


def mina_dad():
    """Neat side parting, square glasses, a navy suit with no tie, a paper gift bag in one hand."""
    pal = dict(V.BASE)
    suit = ramp('#161d30', '#26314c', '#3e4d70', '#5e7098')
    pal.update({'H': (24, 22, 28, 255), 'J': (44, 40, 48, 255), 'K': (78, 72, 84, 255), 'd': suit[2], 'D': suit[1], 'u': suit[3],
                'c': P['white'][3], 'C': P['white'][2], 'f': (60, 60, 72, 255), 'n': (40, 30, 28, 255), 'y': (222, 178, 70, 255), 'Y': (172, 128, 40, 255), 'R': (190, 50, 46, 255)})
    m = PixelMap(W, H)
    _head(m, 7, 9)
    m.put(8, 7, 'J'); m.put(9, 7, 'J'); m.put(10, 7, 'J')
    m.seg(9, 6, 6, 'f'); m.seg(9, 8, 8, 'f'); m.seg(10, 6, 8, 'f'); m.seg(9, 9, 9, 'f')
    for y in range(14, 23):
        m.seg(y, 3, 9, 'd')
    for y in range(15, 21):
        m.seg(y, 2, 2, 'd')
    m.seg(21, 2, 2, 's')
    m.seg(14, 8, 9, 'c'); m.seg(15, 8, 9, 'c'); m.seg(16, 9, 9, 'c'); m.seg(17, 9, 9, 'C')
    for y in range(23, 27):
        m.seg(y, 5, 8, 'd')
    m.seg(27, 4, 8, 'n'); m.seg(28, 4, 8, 'n')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'J': ('H', 'K')})
    for y in range(22, 27):
        for x in range(16, 20):
            m.put(x, y, 'y' if x < 19 else 'Y')
    m.put(17, 24, 'R'); m.put(18, 24, 'R')
    return V._frame(m, pal)


def theo_daughter():
    """Short copper hair, big round glasses, an oversized mustard cardigan, wide jeans, a canvas tote."""
    pal = dict(V.BASE)
    knit = ramp('#7a5214', '#b07e22', '#dcaa3c', '#f4d27c')
    denim = ramp('#22344e', '#365278', '#54789e', '#82a4c4')
    pal.update({'H': (96, 40, 20, 255), 'J': (150, 74, 38, 255), 'K': (200, 118, 66, 255), 'd': knit[2], 'D': knit[1], 'u': knit[3], 'c': P['white'][2],
                'g': denim[2], 'G': denim[1], 'v': denim[3], 'f': (52, 44, 48, 255), 'n': (228, 224, 214, 255), 'a': (226, 214, 188, 255), 'A': (178, 162, 132, 255)})
    m = PixelMap(W, H)
    _head(m, 7, 11)
    for (x, y) in ((3, 6), (3, 8), (16, 5), (16, 9), (8, 7), (12, 7), (13, 7)):
        m.put(x, y, 'J')
    for (x, y) in ((6, 10), (7, 10), (8, 10), (5, 9), (9, 9)):
        m.put(x, y, 'f'); m.put(W - 1 - x, y, 'f')
    for y in range(14, 23):
        m.seg(y, 2, 9, 'd')
    for y in range(14, 21):
        m.seg(y, 9, 9, 'c')
    m.seg(22, 2, 3, 's')
    for y in range(23, 28):
        m.seg(y, 4, 8, 'g')
    m.seg(28, 4, 8, 'n')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'J': ('H', 'K'), 'g': ('G', 'v')})
    for y in range(18, 24):
        for x in range(0, 5):
            m.put(x, y, 'a' if x < 4 else 'A')
    m.put(4, 15, 'A'); m.put(4, 16, 'A'); m.put(4, 17, 'A')
    return V._frame(m, pal)


def house_son():
    """The son of the persimmon-tree house, past fifty: gray at the temples, an olive windbreaker, a small travel bag."""
    pal = dict(V.BASE)
    olive = ramp('#2e3420', '#4a5430', '#6e7a48', '#98a46c')
    pal.update({'H': (58, 56, 60, 255), 'J': (92, 88, 92, 255), 'K': (140, 136, 138, 255), 'w': (188, 186, 186, 255), 'd': olive[2], 'D': olive[1], 'u': olive[3], 'z': (210, 200, 176, 255),
                'g': (92, 84, 78, 255), 'G': (66, 60, 56, 255), 'n': (44, 34, 30, 255), 'a': (88, 48, 36, 255), 'A': (60, 32, 26, 255), 'q': (130, 78, 56, 255)})
    m = PixelMap(W, H)
    _head(m, 6, 10)
    for y in range(6, 10):
        m.seg(y, 4, 4, 'w')
    m.put(5, 5, 'w'); m.put(14, 5, 'w')
    m.seg(8, 6, 7, 'H'); m.seg(12, 6, 6, 'S')
    for y in range(14, 23):
        m.seg(y, 3, 9, 'd')
    for y in range(15, 21):
        m.seg(y, 2, 2, 'd')
    m.seg(14, 8, 9, 'z'); m.seg(21, 2, 2, 's')
    for y in range(23, 27):
        m.seg(y, 5, 8, 'g')
    m.seg(27, 4, 8, 'n'); m.seg(28, 4, 8, 'n')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'g': ('G', 'g'), 'J': ('H', 'K')})
    for y in range(15, 23):
        m.put(10, y, 'D')
    for y in range(22, 27):
        for x in range(0, 5):
            m.put(x, y, 'q' if y == 22 else 'a' if x < 4 else 'A')
    return V._frame(m, pal)


GUESTS = {'minamom': mina_mom, 'minadad': mina_dad, 'daughter': theo_daughter, 'houseson': house_son}


def guest_sprites():
    """Visitors arrive a little gray (stage 1) and stand in full colour under the moon (stage 3)."""
    out = {}
    for name, fn in GUESTS.items():
        s = V.stages(fn())
        out[f'{name}_1'], out[f'{name}_3'] = s[1], s[3]
    return out


# ---------------------------------------------------------------- pictures
def house_lit(art):
    """The empty house's paper windows with a lamp behind them, cut out of the village picture (same place, same size)."""
    src = Image.open(os.path.join(art, 'World', 'bg_village_autumn.png')).convert('RGB')
    box = (762, 75, 875, 106)
    out = Image.new('RGBA', (box[2] - box[0], box[3] - box[1]), (0, 0, 0, 0))
    for y in range(out.height):
        for x in range(out.width):
            r, g, b = src.getpixel((box[0] + x, box[1] + y))
            if r > 180 and g > 180 and b > 185:                         # paper
                out.putpixel((x, y), (255, 214, 128, 255) if r > 200 else (242, 182, 96, 255))
    return out


HOUSE_LIT_AT = (-9.05 + (762 + 875) / 2 / 32, 5.04 - 106 / 32)           # bottom-middle, world units (AutumnScenes.HouseLitAt)


def chuseok_moon():
    """640 x 360: the harvest moon over the village, persimmons in front of it, the village seen from behind on the bench under the tree.
    One more house is lit than in the winter picture."""
    WW, HH = 640, 360
    c = Canvas(WW, HH)
    sky = [(12, 18, 44), (20, 30, 64), (32, 44, 84), (56, 62, 100), (98, 86, 108)]
    for y in range(HH):
        t = y / 250
        band = min(len(sky) - 1, int(t * len(sky)))
        nxt = min(len(sky) - 1, band + 1)
        frac = t * len(sky) - band
        for x in range(WW):
            use = nxt if ((x * 7 + y * 13) % 16) / 16 < frac and frac > 0.55 else band
            c.set(x, y, sky[use] + (255,))
    rnd = seeded(11)
    for _ in range(70):
        c.set(rnd.randint(0, WW - 1), rnd.randint(0, 170), (190, 196, 226, 255))
    mx, my, mr = 330, 112, 56
    for y in range(my - 116, my + 117):
        for x in range(mx - 116, mx + 117):
            d = math.hypot(x - mx, y - my)
            if mr < d < 112 and ((x + y) % 2 == 0 or d < mr + 14):
                p = c.get(x, y)
                if p:
                    k = 0.30 * max(0, 1 - (d - mr) / 56)
                    c.set(x, y, (int(p[0] + (255 - p[0]) * k), int(p[1] + (226 - p[1]) * k), int(p[2] + (160 - p[2]) * k), 255))
    moon = ramp('#d8b06c', '#efd090', '#fbe8b8', '#fff6da')
    for y in range(my - mr, my + mr + 1):
        for x in range(mx - mr, mx + mr + 1):
            d = math.hypot(x - mx, y - my)
            if d <= mr:
                c.set(x, y, moon[1] if d > mr - 5 and x > mx else moon[2] if (x + y - mx - my) > -26 else moon[3])
    for (x, y, r) in ((312, 96, 11), (326, 104, 7), (348, 126, 9), (338, 138, 6), (306, 126, 5), (360, 98, 5)):      # the rabbit and its mortar, more or less
        c.ellipse(x, y, r, r * 0.8, [moon[0]] * 4, flat=True)
    for (base, amp, col, seed) in ((214, 30, (34, 40, 68), 5), (238, 18, (24, 28, 50), 9)):
        r2 = seeded(seed)
        ph = [r2.random() * 6 for _ in range(3)]
        for x in range(WW):
            top = base - amp * (0.55 * math.sin(x / 90 + ph[0]) + 0.3 * math.sin(x / 37 + ph[1]) + 0.15 * math.sin(x / 13 + ph[2]))
            for y in range(int(top), HH):
                c.set(x, y, col + (255,))
    roof = (14, 16, 30, 255)
    for (x0, w, h) in ((20, 70, 26), (110, 60, 22), (190, 80, 28), (474, 56, 20), (560, 70, 24)):                    # the second house was dark all winter
        y0 = 268 - h
        for y in range(y0, 272):
            inset = max(0, 8 - (y - y0)) if y < y0 + 8 else 0
            for x in range(x0 + inset - 4, x0 + w - inset + 4):
                c.set(x, y, roof)
        new = x0 == 110
        for wx in range(x0 + 10, x0 + w - 10, 18):
            c.rect(wx, y0 + 12, wx + 6, y0 + 17, (255, 232, 156, 255) if new else (244, 184, 100, 255))
        if new:
            for y in range(y0 - 4, 284):
                for x in range(x0 - 16, x0 + w + 16):
                    if (x + y) % 2 == 0 and c.get(x, y):
                        d = math.hypot((x - x0 - w / 2) / 1.7, y - y0 - 15)
                        if d < 28:
                            p = c.get(x, y); k = 0.34 * (1 - d / 28)
                            c.set(x, y, (int(p[0] + (255 - p[0]) * k), int(p[1] + (206 - p[1]) * k), int(p[2] + (120 - p[2]) * k), 255))
    ground = ((18, 20, 26, 255), (24, 26, 32, 255))
    for y in range(270, HH):
        for x in range(WW):
            c.set(x, y, ground[1] if SP._h(x // 3, y // 2, 61) % 7 == 0 else ground[0])
    sil = (8, 8, 14, 255); rim = (120, 104, 92, 255)
    # the long bench and everyone on it, backs to us, a moonlit edge on their heads
    c.rect(150, 312, 500, 318, sil); c.rect(150, 311, 500, 311, rim)
    for x in (166, 320, 476):
        c.rect(x, 318, x + 6, 334, sil)
    for (x, h, w) in ((172, 50, 30), (206, 52, 32), (238, 34, 22), (268, 50, 30), (306, 48, 30), (342, 52, 32), (378, 50, 30), (414, 47, 29), (448, 53, 33), (482, 50, 30)):
        top = 313 - h
        c.poly([(x - w // 2 + 3, top + 17), (x + w // 2 - 3, top + 17), (x + w // 2, 314), (x - w // 2, 314)], None, solid=sil)
        r = 8 if h > 40 else 6.5
        c.ellipse(x, top + 9, r, r + 1, [sil] * 4, flat=True)
        for a in range(200, 341, 5):
            c.set(x + math.cos(math.radians(a)) * r, top + 9 + math.sin(math.radians(a)) * (r + 1), rim)
        for k in range(4):
            c.set(x - w // 2 + 2 - k // 2, top + 18 + k * 3, rim)
    # a persimmon branch across the top corner
    bark = (22, 18, 24, 255)
    pts = [(640, 14), (580, 30), (520, 34), (470, 50), (430, 52)]
    for (a, b) in zip(pts, pts[1:]):
        for k in range(5):
            c.line(a[0], a[1] + k - 2, b[0], b[1] + (k - 2) // (1 if b[0] > 500 else 2), bark)
    for (x0, y0, x1, y1) in ((560, 32, 548, 62), (520, 36, 500, 14), (486, 46, 482, 70), (600, 24, 610, 58)):
        c.line(x0, y0, x1, y1, bark); c.line(x0 + 1, y0, x1 + 1, y1, bark)
    for (x, y) in ((548, 70), (482, 78), (610, 66), (432, 60), (520, 48), (584, 42)):
        c.ellipse(x, y, 8, 7, ramp('#6a2a14', '#a84a1c', '#d8742c', '#f4a45a'))
        c.rect(x - 3, y - 7, x + 3, y - 6, (60, 70, 40, 255))
    for (x, y) in ((500, 14), (508, 24), (566, 20), (626, 34), (456, 42)):
        c.poly([(x - 9, y), (x, y - 5), (x + 9, y), (x, y + 5)], None, solid=(34, 40, 44, 255)); c.line(x - 8, y, x + 8, y, (52, 58, 58, 255))
    return c


def world_sprites():
    clean, weedy = _grave(True), _grave(False)
    return {'grave_weedy': weedy, 'grave_weedy_gray': V.stages(weedy)[0], 'grave_clean': clean, 'grave_weeds': weeds(),
            'songpyeon_tray': songpyeon_tray(), 'rice_ripe': rice_ripe(), 'rice_sheaf': rice_sheaf(),
            'gimjang_salt': gimjang_salt(), 'gimjang_table': gimjang_table(), 'kimchi_jar': kimchi_jar()}


def item_icons():
    return {'songpyeon': songpyeon(), 'new_rice': new_rice(), 'bowl_of_new_rice': new_rice_bowl(), 'kimchi': kimchi()}


def images(art):
    return {'paddy_cut': paddy_cut(), 'housea_lit': house_lit(art), 'chuseok_moon': chuseok_moon().image()}
