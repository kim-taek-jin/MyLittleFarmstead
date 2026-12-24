"""F-3c, the autumn yard: napa cabbage, chillies drying on a straw mat, gochugaru, new-rice tteok to carry
from door to door, and the six pictures of the autumn album page (built from the game's own art)."""
import math
import os
import random
from PIL import Image
from pixel import Canvas, P, ramp
import crops as CR
import spring as SP
import jang as JA
import summeryard as SY

RIB = ramp('#8e9c78', '#c2ccA0'.lower(), '#e4e8cc', '#fbfbf0')
CLEAF = ramp('#2a5420', '#4a842e', '#7cb244', '#b8d870')
HEART = ramp('#a89a34', '#d8c850', '#f0e47c', '#fcf6b8')
STRAW = ramp('#6e4c1e', '#a07830', '#cca24c', '#ecca7c')
FRESH = ramp('#6e0c0c', '#ac1a14', '#dc3420', '#f87c50')
DRIED = ramp('#460a0e', '#741414', '#9c201a', '#cc4a34')
POWDER = ramp('#7a160c', '#b02c14', '#d84a20', '#f07c44')
BEAN = ramp('#38141a', '#5c242a', '#823c3c', '#a85e54')
RICE = ramp('#a8a498', '#d4d0c4', '#efece4', '#ffffff')
SACK = ramp('#7e6a48', '#a89068', '#ccb68c', '#e8d8b4')
WICKER = ramp('#5e3a18', '#8c5e2a', '#b88442', '#dcae68')


# ---------------------------------------------------------------- items (32 x 32)
def napa_cabbage():
    c = Canvas(32, 32)
    c.shadow(16, 28, 10, 2)
    for (x, y, rx, ry) in ((8, 13, 5, 9), (24, 13, 5, 9), (12, 9, 5, 7), (20, 9, 5, 7)):
        c.ellipse(x, y, rx, ry, CLEAF)
    c.ellipse(16, 17, 9.5, 11.5, CLEAF)
    c.ellipse(16, 12, 6, 7.5, HEART)
    c.poly([(9, 27), (11, 15), (14, 12), (15, 27)], RIB, light_axis='x')                      # broad white ribs, one leaf over the other
    c.poly([(23, 27), (21, 15), (18, 12), (17, 27)], RIB, light_axis='x')
    c.poly([(13, 28), (14, 17), (16, 14), (18, 17), (19, 28)], RIB, light_axis='x')
    for (x0, y0, x1, y1) in ((14, 18, 11, 13), (18, 18, 21, 13), (11, 17, 8, 12), (21, 17, 24, 12), (16, 15, 16, 8), (14, 14, 13, 8), (18, 14, 19, 8)):
        c.line(x0, y0, x1, y1, RIB[1])
    for (x, y) in ((5, 7), (9, 4), (14, 3), (19, 3), (24, 5), (27, 9), (4, 12), (28, 14)):   # curly edge
        c.rect(x, y, x + 1, y, CLEAF[3])
    c.outline()
    return c


def cabbage_seedling():
    c = SP.pepper_seedling()
    for (x, y, rx, ry) in ((11, 9, 4.6, 3.4), (21, 9, 4.6, 3.4), (16, 6, 3.6, 4)):
        c.ellipse(x, y, rx, ry, CLEAF)
    c.line(16, 12, 16, 4, RIB[2]); c.line(15, 12, 9, 9, RIB[2]); c.line(17, 12, 23, 9, RIB[2])
    c.outline()
    return c


def gochugaru():
    """A cloth sack folded open, heaped with chilli powder, and one dried chilli beside it."""
    c = Canvas(32, 32)
    c.shadow(16, 28, 12, 2)
    c.poly([(5, 15), (27, 15), (25, 28), (7, 28)], SACK, light_axis='x')
    c.ellipse(16, 14, 11.5, 4.5, SACK)
    c.ellipse(16, 12, 9, 5.5, POWDER)
    rng = random.Random(5)
    for _ in range(16):
        x, y = 16 + rng.randint(-7, 7), 12 + rng.randint(-3, 3)
        c.set(x, y, POWDER[rng.choice((0, 3, 3, 1))])
    for x in (10, 15, 21):
        c.line(x, 19, x + (1 if x < 16 else -1), 26, SACK[1])
    _chilli(c, 20, 25, 28, 21, DRIED)
    c.outline()
    return c


def _chilli(c, x0, y0, x1, y1, pal):
    n = max(abs(x1 - x0), abs(y1 - y0))
    for i in range(n + 1):
        t = i / n
        x, y = round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t + 1.4 * math.sin(math.pi * t))
        c.set(x, y, pal[3 if i % 3 == 1 else 2])
        if t < 0.8:
            c.set(x, y + 1, pal[1])
    c.set(x0, y0 - 1, P['leaf'][1])


def new_rice_tteok():
    """A square of siru-tteok on a white plate: new rice between layers of crumbled red bean."""
    c = Canvas(32, 32)
    c.shadow(16, 28, 13, 2)
    c.ellipse(16, 23, 14.5, 5.5, RICE)
    c.ellipse(16, 22, 12, 3.8, [RICE[2]] * 4, flat=True)
    _tteok(c, 6, 9, 19, 5)
    c.outline()
    return c


def _tteok(c, x0, y0, w, d):
    """One block seen from the front and a little above: bean crumbs on top, then rice, bean, rice."""
    rng = random.Random(9)
    c.poly([(x0 + 2, y0), (x0 + w - 2, y0), (x0 + w, y0 + d), (x0, y0 + d)], [BEAN[2]] * 4)
    for _ in range(w * 2):
        c.set(x0 + 2 + rng.randint(0, w - 4), y0 + 1 + rng.randint(0, d - 1), BEAN[rng.choice((1, 3, 3, 0))])
    y = y0 + d
    for (pal, h) in ((RICE, 3), (BEAN, 1), (RICE, 3), (BEAN, 1)):
        c.rect(x0, y, x0 + w, y + h - 1, pal[2])
        c.rect(x0 + w - 3, y, x0 + w, y + h - 1, pal[1])
        y += h
    c.rect(x0, y0 + d, x0 + w - 4, y0 + d, RICE[3])
    c.rect(x0 + w // 2, y0 + d, x0 + w // 2, y - 1, RICE[0])                                    # cut in two
    for x in range(x0 + 1, x0 + w, 3):
        c.set(x, y0 + d + 3, BEAN[rng.choice((1, 3))]); c.set(x + 1, y0 + d + 7, BEAN[3])


def tteok_plate():
    """The same plate, the size it is in somebody's hands."""
    c = Canvas(18, 12)
    c.ellipse(9, 8.5, 8, 3, RICE)
    c.rect(4, 2, 13, 3, BEAN[2]); c.set(6, 2, BEAN[3]); c.set(10, 3, BEAN[1]); c.set(12, 2, BEAN[3])
    c.rect(4, 4, 13, 5, RICE[3]); c.rect(4, 6, 13, 6, BEAN[1]); c.rect(4, 7, 13, 8, RICE[2]); c.rect(12, 4, 13, 8, RICE[1]); c.rect(12, 6, 13, 6, BEAN[0])
    c.outline()
    c.nosnow = True
    return c


def _pot(c, liquid):
    JA.ttukbaegi(c)
    c.ellipse(16, 15, 11, 3, liquid, flat=True)


def _steam(c):
    for i, x in enumerate((10, 16, 22)):
        for k in range(3):
            c.set(x + (k % 2), 10 - k * 2 - (i % 2), JA.STEAM[k])


def cabbage_doenjang_soup():
    c = Canvas(32, 32)
    c.poly([(4, 14), (28, 14), (22, 28), (10, 28)], RICE, light_axis='x')
    c.ellipse(16, 14, 13, 5, RICE)
    c.ellipse(16, 14, 11, 3.6, JA.DOENJANG, flat=True)
    for (x, y, p) in ((9, 14, HEART), (14, 12, CLEAF), (19, 15, HEART), (22, 13, CLEAF), (14, 16, RIB)):
        c.rect(x, y, x + 3, y + 1, p[2]); c.set(x, y, p[3]); c.set(x + 3, y + 1, p[1])
    _steam(c)
    c.outline()
    return c


def kimchi_stew():
    c = Canvas(32, 32)
    _pot(c, ramp('#8a2210', '#b83818', '#dc5a26', '#f08a4a'))
    for (x, y) in ((8, 15), (16, 14), (21, 16)):
        c.rect(x, y, x + 3, y + 1, FRESH[2]); c.set(x + 1, y, RIB[2]); c.set(x + 3, y + 1, FRESH[1])
    for (x, y) in ((12, 14), (19, 13)):
        c.rect(x, y, x + 2, y + 1, JA.TOFU[2]); c.set(x, y, JA.TOFU[3])
    for (x, y) in ((13, 17), (24, 14)):
        c.set(x, y, P['leaf'][3]); c.set(x + 1, y, P['leaf'][2])
    _steam(c)
    c.outline()
    return c


# ---------------------------------------------------------------- the crop (32 x 32)
def cabbage_2():
    c = Canvas(CR.S, CR.S)
    g = CR.GROUND
    CR.mound(c, 9)
    for (x, y, rx, ry) in ((8, g - 4, 6, 4), (24, g - 4, 6, 4), (11, g - 8, 5, 5), (21, g - 8, 5, 5), (16, g - 9, 4.5, 6)):
        c.ellipse(x, y, rx, ry, CLEAF)
    for (x1, y1) in ((5, g - 5), (27, g - 5), (10, g - 10), (22, g - 10), (16, g - 13)):
        c.line(16, g - 2, x1, y1, RIB[2])
    c.outline()
    return c


def cabbage_3():
    """A full head, its outer leaves tied up with a twist of straw the way they are before the first frost."""
    c = Canvas(CR.S, CR.S)
    g = CR.GROUND
    CR.mound(c, 10)
    for (x, y, rx, ry) in ((6, g - 5, 6, 5), (26, g - 5, 6, 5), (9, g - 11, 5.5, 8), (23, g - 11, 5.5, 8)):
        c.ellipse(x, y, rx, ry, CLEAF)
    c.ellipse(16, g - 11, 8.5, 11, CLEAF)
    c.ellipse(16, g - 18, 5, 4.5, HEART)
    for (x0, x1, y1) in ((16, 16, g - 16), (13, 10, g - 14), (19, 22, g - 14)):
        c.line(x0, g - 1, x1, y1, RIB[3]); c.line(x0 + 1, g - 1, x1 + 1, y1, RIB[2])
    c.line(5, g - 2, 3, g - 7, RIB[2]); c.line(27, g - 2, 29, g - 7, RIB[2])
    c.rect(8, g - 13, 24, g - 12, STRAW[2]); c.rect(8, g - 12, 24, g - 12, STRAW[1]); c.line(22, g - 13, 25, g - 16, STRAW[3]); c.line(23, g - 12, 26, g - 11, STRAW[2])
    for (x, y) in ((13, g - 21), (18, g - 22), (21, g - 19), (11, g - 18)):
        c.set(x, y, HEART[3])
    c.outline()
    return c


CROP_STAGES = [CR.seedling, CR.sprout, cabbage_2, cabbage_3]


# ---------------------------------------------------------------- the yard
def straw_mat(pal=None, w=66, h=32, seed=1, full=1.0):
    """A woven straw mat seen from a little above, covered with chillies lying every which way."""
    c = Canvas(w, h)
    for y in range(2, h - 3):
        for x in range(2, w - 2):
            c.set(x, y, STRAW[2 if (x // 3 + y // 2) % 2 else 1] if (x + y) % 7 else STRAW[3])
    c.rect(2, 2, w - 3, 2, STRAW[3]); c.rect(2, h - 4, w - 3, h - 4, STRAW[0])
    rng = random.Random(seed)
    for y in range(3, h - 4, 3):                                                                # frayed ends
        c.set(1, y + rng.randint(0, 1), STRAW[2]); c.set(w - 2, y + rng.randint(0, 1), STRAW[1])
    c.outline()
    if pal:
        cells = [(x, y) for y in range(6, h - 7, 4) for x in range(7, w - 9, 7)]
        rng.shuffle(cells)
        for (x, y) in sorted(cells[:round(len(cells) * full)], key=lambda p: p[1]):
            x += rng.randint(-2, 2); y += rng.randint(-1, 1)
            dx, dy = rng.choice(((6, 0), (6, 1), (5, -2), (5, 2), (-5, 2), (-6, 1), (-5, -1)))
            x0 = x if dx > 0 else x + 6
            for (ox, oy) in ((0, 2),):                                                          # a thin shadow under each
                c.line(x0 + ox, y + oy, x0 + dx + ox, y + dy + oy, STRAW[0])
            _chilli(c, x0, y, x0 + dx, y + dy, pal)
    c.nosnow = True
    return c


def mat_rolled():
    """The mat rolled up and tied, waiting."""
    c = Canvas(50, 18)
    c.shadow(25, 15, 22, 2)
    c.rect(4, 5, 45, 14, STRAW[2]); c.rect(4, 5, 45, 6, STRAW[3]); c.rect(4, 12, 45, 14, STRAW[1])
    for x in range(6, 45, 4):
        c.line(x, 6, x - 1, 13, STRAW[1])
    c.ellipse(45, 9.5, 3, 5, STRAW); c.ellipse(45, 9.5, 1.4, 2.6, [STRAW[0]] * 4, flat=True); c.set(45, 9, STRAW[2])
    for x in (13, 34):
        c.rect(x, 5, x + 1, 14, WICKER[0]); c.set(x, 5, WICKER[2])
    c.outline()
    c.nosnow = True
    return c


def pepper_basket():
    """Taken in out of the rain: a wide basket of chillies half covered with a cloth, the rolled mat behind it."""
    c = Canvas(52, 32)
    c.shadow(26, 28, 23, 2)
    c.rect(4, 6, 47, 13, STRAW[2]); c.rect(4, 6, 47, 7, STRAW[3]); c.rect(4, 12, 47, 13, STRAW[1])
    for x in (12, 39):
        c.rect(x, 6, x + 1, 13, WICKER[0])
    c.poly([(8, 17), (44, 17), (39, 28), (13, 28)], WICKER, light_axis='x')
    for y in (20, 23, 26):
        c.line(10 + (y - 17) // 2, y, 42 - (y - 17) // 2, y, WICKER[1])
    for x in range(13, 41, 4):
        c.line(x, 19, x + (1 if x < 26 else -1), 27, WICKER[3])
    c.ellipse(26, 17, 18, 5, WICKER); c.ellipse(26, 16, 16, 4.5, FRESH)
    rng = random.Random(4)
    for i in range(9):
        _chilli(c, 12 + i * 3, 15 + rng.randint(-2, 2), 17 + i * 3, 15 + rng.randint(-2, 2), FRESH)
    c.poly([(24, 11), (43, 13), (46, 20), (33, 19), (26, 21)], P['white'], light_axis='x')
    c.line(30, 12, 33, 18, P['white'][1]); c.line(37, 13, 40, 18, P['white'][1])
    c.outline()
    c.nosnow = True
    return c


def item_icons():
    return {'napa_cabbage': napa_cabbage(), 'cabbage_seedling': cabbage_seedling(), 'gochugaru': gochugaru(), 'new_rice_tteok': new_rice_tteok(),
            'cabbage_doenjang_soup': cabbage_doenjang_soup(), 'kimchi_stew': kimchi_stew()}


def world_sprites():
    return {'pepper_mat': mat_rolled(), 'pepper_mat_0': straw_mat(FRESH, seed=3, full=0.8), 'pepper_mat_1': straw_mat(DRIED, seed=3, full=0.8), 'pepper_basket': pepper_basket(), 'tteok_plate': tteok_plate(),
            'village_mat_0': straw_mat(FRESH, 54, 28, 7, 0.9), 'village_mat_1': straw_mat(DRIED, 54, 28, 12, 0.85)}


# ---------------------------------------------------------------- the autumn page of the album
def _rain(im, seed=2):
    rng = random.Random(seed)
    px = im.load()
    for _ in range(70):
        x, y, n = rng.randint(0, im.width - 1), rng.randint(-4, im.height - 1), rng.randint(3, 6)
        for k in range(n):
            if 0 <= y + k < im.height and 0 <= x - k // 3 < im.width:
                r, g, b, a = px[x - k // 3, y + k]
                px[x - k // 3, y + k] = ((r + 190) // 2, (g + 205) // 2, (b + 225) // 2, 255)
    return im


def _moon(art):
    """The harvest moon and the full bench, brought close together out of the big picture (half size)."""
    big = Image.open(os.path.join(art, 'World/chuseok_moon.png')).convert('RGBA')
    half = big.resize((big.width // 2, big.height // 2), Image.NEAREST)
    W, H = SY.PW, SY.PH
    out = half.crop((97, 22, 97 + W, 22 + H))
    row = half.crop((94, 129, 94 + W, 129 + 34))
    px = row.load()
    for y in range(9):                                                                          # over the sky: only the people
        for x in range(W):
            if sum(px[x, y][:3]) > 54:
                px[x, y] = (0, 0, 0, 0)
    out.alpha_composite(row, (0, H - 34))
    return out


def photos(art):
    """art: Assets/Resources/PixelArt, after everything else has been exported."""
    village = ('World/bg_village_autumn', -9.05, 5.04)
    farm = ('World/bg_farmmap_autumn', -9, 5)
    v = lambda i, s=3: f'Villagers/{i}_{s}'
    sit = lambda i: f'Villagers/{i}_sit_3'
    me, back = 'Player/player_down_0', 'Player/player_up_0'
    ph = SY._photo
    mats = [('World/village_mat_0', -3.4, -3.75, 'b')]
    return {
        'a_grave': ph(art, 'World/bg_forest_autumn', 190, 10, (207.0, 2.2), [('World/grave_clean', 207.0, 1.9, 'b'), (v('theo'), 205.6, 1.75, 'c'), (v('rosa'), 208.3, 1.65, 'c'), (me, 207.5, 1.3, 'c')]),
        'a_moon': _moon(art),
        'a_shower': _rain(ph(art, *village, (-1.5, -3.0), [*mats, ('World/pepper_basket', -0.4, -3.75, 'b'), (v('mayor'), -3.2, -2.4, 'c'), (v('mina'), 0.3, -2.6, 'c'), (me, -2.1, -2.9, 'c'), (v('rosa'), -1.3, -2.85, 'c')], (0.74, 0.78, 0.88))),
        'a_rice': ph(art, *farm, (7.0, -7.2), [(v('mayor'), 5.6, -6.55, 'c'), (v('rosa'), 6.5, -6.5, 'c'), (me, 7.4, -6.55, 'c'), (v('mina'), 8.3, -6.6, 'c')] + [('World/rice_sheaf' if i < 3 else 'World/rice_ripe', 5.4 + 0.8 * i, -7.9, 'b') for i in range(5)]),
        'a_tteok': ph(art, *village, (-1.4, 1.6), [(v('theo'), -1.75, 1.35, 'c'), (me, -0.6, 1.3, 'c'), ('World/tteok_plate', -1.17, 1.02, 'c')]),
        'a_gimjang': ph(art, *farm, (4.7, -1.25), [(v('theo'), 3.1, -0.65, 'c'), (v('mayor'), 6.4, -0.6, 'c'), ('World/gimjang_table', 4.6, -1.55, 'b'), (sit('rosa'), 6.05, -1.3, 'c'), (sit('mina'), 3.2, -1.5, 'c'), ('Player/player_sit', 4.6, -1.8, 'c')]),
    }
