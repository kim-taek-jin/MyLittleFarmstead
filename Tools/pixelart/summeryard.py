"""F-2c, the summer yard: cucumbers and oiji (cucumbers pickled under a stone), balsam under the wall,
the nail-dyeing tray, and the six pictures of the summer album page (built from the game's own art)."""
import os
from PIL import Image
from pixel import Canvas, P, ramp
import crops as CR
import spring as SP

CUKE = ramp('#1f4a22', '#34702c', '#5c9c3c', '#a2cc62')
PICKLE = ramp('#5a5a1c', '#86862c', '#b0ac48', '#d8d47c')
STONE = ramp('#46464a', '#6a6a6e', '#929294', '#bcbcba')
BRINE = ramp('#5e7a6a', '#86a490', '#b4ccb4', '#dcead4')
BOWL = ramp('#8a8a94', '#b8b8c0', '#dedee2', '#fafafa')
BALSAM = ramp('#8a1c3a', '#c4304e', '#e85a72', '#f8a0ac')
BALSAM_PALE = ramp('#a8486c', '#d4789a', '#eea6be', '#fcdce6')
STALK = ramp('#2f5a24', '#4c8430', '#7cb048', '#b2d876')
WOOD = ramp('#5a3a1e', '#865a2e', '#b07e46', '#d6a868')


# ---------------------------------------------------------------- items (32 x 32)
def _cuke(c, x0, y0, x1, y1, r, pal, bumps=True):
    n = 18
    for i in range(n + 1):
        t = i / n
        k = r * (0.72 + 0.28 * min(1, 4 * t, 4 * (1 - t)))
        c.ellipse(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + 1.6 * (4 * t * (1 - t)), k, k, pal)
    if bumps:
        for i in (3, 6, 9, 12, 15):
            t = i / n
            c.set(round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t + 1.6 * (4 * t * (1 - t)) - 1), pal[3])


def cucumber():
    c = Canvas(32, 32)
    c.shadow(16, 28, 12, 2)
    _cuke(c, 6, 12, 25, 7, 3.2, CUKE)
    _cuke(c, 7, 22, 26, 17, 3.6, CUKE)
    c.rect(27, 5, 28, 6, P['leaf'][1])
    c.set(3, 13, P['yellow'][3]); c.set(3, 12, P['yellow'][2]); c.set(4, 23, P['yellow'][3])          # the dried flower at the tip
    c.outline()
    return c


def cucumber_seedling():
    c = SP.pepper_seedling()
    c.ellipse(11, 8, 4.4, 3.2, P['leaf']); c.ellipse(21, 11, 4.2, 3, P['leaf'])                        # broad leaves instead of narrow ones
    c.set(11, 8, P['leaf'][1]); c.set(21, 11, P['leaf'][1]); c.set(17, 5, P['leaf'][2]); c.set(18, 4, P['leaf'][2]); c.set(19, 5, P['leaf'][2])
    c.outline()
    return c


def oiji():
    """Three wrinkled, yellow-green pickles on a white dish, one already sliced."""
    c = Canvas(32, 32)
    c.shadow(16, 28, 13, 2)
    c.ellipse(16, 22, 14, 6, BOWL)
    c.ellipse(16, 21, 11.5, 4, [BOWL[2]] * 4, flat=True)
    _cuke(c, 6, 17, 22, 13, 2.6, PICKLE, bumps=False)
    _cuke(c, 8, 21, 24, 17, 2.6, PICKLE, bumps=False)
    for (x, y) in ((9, 18), (13, 17), (17, 16), (20, 14), (12, 22), (16, 21), (20, 20)):               # wrinkles
        c.line(x, y, x + 2, y - 1, PICKLE[1])
    for (x, y) in ((22, 24), (17, 25), (12, 25)):
        c.ellipse(x, y, 2.6, 1.8, PICKLE); c.set(x, y, PICKLE[3])
    c.outline()
    return c


def chilled_oiji_soup():
    c = Canvas(32, 32)
    c.shadow(16, 28, 11, 2)
    c.poly([(4, 13), (28, 13), (22, 28), (10, 28)], BOWL, light_axis='x')
    c.ellipse(16, 13, 13, 5, BOWL)
    c.ellipse(16, 13, 11, 3.6, [BRINE[2]] * 4, flat=True)
    for (x, y) in ((10, 13), (15, 15), (20, 12)):
        c.ellipse(x, y, 2.6, 1.7, PICKLE); c.set(x, y, PICKLE[3])
    c.rect(13, 10, 16, 12, P['glass'][3]); c.set(13, 10, P['white'][3]); c.rect(22, 14, 24, 15, P['glass'][3])   # ice
    c.set(18, 15, P['red'][2]); c.set(12, 11, P['red'][2]); c.set(23, 11, P['red'][2]); c.set(17, 10, P['leaf'][2])
    c.outline()
    return c


# ---------------------------------------------------------------- the crop (32 x 32): a vine on two sticks
def _vine(fruit):
    c = Canvas(CR.S, CR.S)
    g = CR.GROUND
    CR.mound(c, 9)
    c.line(7, g - 1, 16, g - 22, WOOD[2]); c.line(25, g - 1, 16, g - 22, WOOD[1]); c.line(10, g - 9, 22, g - 9, WOOD[2])
    for (x, y, r) in ((9, g - 6, 3.2), (23, g - 6, 3.2), (13, g - 12, 3), (20, g - 13, 3), (16, g - 18, 2.6), (16, g - 5, 2.4)):
        c.ellipse(x, y, r, r * 0.8, P['leaf']); c.set(round(x), round(y), P['leaf'][1])
    for (x, y) in ((17, g - 14), (10, g - 10), (22, g - 9)):
        c.rect(x, y, x + 1, y + 1, P['yellow'][3])
    if fruit:
        for (x, y) in ((12, g - 9), (19, g - 10), (15, g - 13)):
            c.rect(x, y, x + 2, y + 7, CUKE[2]); c.rect(x + 2, y, x + 2, y + 7, CUKE[1]); c.rect(x, y + 1, x, y + 6, CUKE[3])
            c.set(x + 1, y + 2, CUKE[1]); c.set(x + 1, y + 5, CUKE[1]); c.set(x + 1, y + 8, P['yellow'][3])
            c.set(x + 1, y - 1, CUKE[0])
    c.outline()
    return c


def cucumber_2():
    return _vine(False)


def cucumber_3():
    return _vine(True)


CROP_STAGES = [CR.seedling, CR.sprout, cucumber_2, cucumber_3]


# ---------------------------------------------------------------- the yard
def oiji_stone():
    """The flat river stone that holds the cucumbers under, on a square of white cloth."""
    c = Canvas(20, 14)
    c.poly([(2, 9), (17, 9), (19, 13), (0, 13)], P['white'], light_axis='x')
    c.ellipse(9.5, 7, 7, 4.2, STONE)
    c.set(6, 5, STONE[3]); c.set(7, 4, STONE[3]); c.set(12, 8, STONE[1]); c.set(13, 7, STONE[1])
    c.outline()
    return c


def balsam(stage):
    """A row of balsam at the foot of the wall. 0: only leaves  1: in flower."""
    import random
    rng = random.Random(23)
    c = Canvas(68, 30)
    c.shadow(34, 27, 31, 2)
    flowers = []
    for i, x in enumerate((8, 20, 30, 41, 52, 61)):
        h = (17, 23, 18, 24, 21, 16)[i] - (5 if stage == 0 else 0)
        lean = (-1, 0, 1, 0, -1, 1)[i]
        sx = lambda k: x + round(lean * 2 * k / h)
        for k in range(h):
            c.set(sx(k), 27 - k, STALK[2]); c.set(sx(k) + 1, 27 - k, STALK[1] if k % 6 else STALK[0])   # the thick juicy, jointed stem
        for n, k in enumerate(range(4 + i % 2, h + 1, 4)):                                              # long narrow leaves, a few at each joint
            y = 27 - k
            size = rng.randint(4, 6) if k < h * 0.75 else 3
            for d in ((-1, 1) if (n + i) % 3 else (-1 if n % 2 else 1,)):
                x1 = sx(k) + (0 if d < 0 else 1)
                for j in range(1, size + 1):
                    yy = y - (j if j < 3 else 4 - j // 2 if j < 5 else 1)
                    c.set(x1 + d * j, yy, P['leaf'][3] if j == size else P['leaf'][2]); c.set(x1 + d * j, yy + 1, P['leaf'][1])
        for (dx, dy) in ((-2, 0), (-1, -1), (0, -2), (1, -2), (2, -1), (3, 0), (0, -1), (1, -1)):
            c.set(sx(h) + dx, 27 - h + dy, P['leaf'][3 if dy == -2 else 2])
        for n, k in enumerate(range(6, h - 1, 6)):
            flowers.append((sx(k) + (3 if (n + i) % 2 else -3), 27 - k, BALSAM if i % 3 != 1 else BALSAM_PALE))
    if stage:                                                                                           # soft double flowers close to the stem
        for (fx, fy, pal) in flowers:
            for (dx, dy, k) in ((-1, -2, 2), (0, -2, 3), (1, -2, 2), (-2, -1, 2), (-1, -1, 3), (0, -1, 2), (1, -1, 3), (2, -1, 1), (-2, 0, 1), (-1, 0, 2), (0, 0, 0), (1, 0, 2), (2, 0, 1), (-1, 1, 1), (0, 1, 2), (1, 1, 1)):
                c.set(fx + dx, fy + dy, pal[k])
    if stage:
        for (x, y) in ((12, 28), (33, 28), (44, 27), (54, 28)):
            c.set(x, y, BALSAM[2]); c.set(x + 1, y, BALSAM[1])                                         # fallen petals
    c.outline()
    c.nosnow = True
    return c


def balsam_tray():
    """A stone mortar with crushed petals, a few leaves and a spool of white thread on a tray."""
    c = Canvas(38, 22)
    c.shadow(19, 19, 17, 2)
    c.ellipse(19, 15, 17, 5, WOOD)
    c.ellipse(19, 14, 14.5, 3.6, [WOOD[2]] * 4, flat=True)
    c.poly([(9, 7), (21, 7), (19, 15), (11, 15)], STONE, light_axis='x'); c.ellipse(15, 7, 6.5, 2.6, STONE)
    c.ellipse(15, 7, 4.6, 1.6, [BALSAM[1]] * 4, flat=True); c.set(13, 7, BALSAM[3]); c.set(17, 6, BALSAM[2])
    c.line(17, 6, 22, 0, STONE[2]); c.line(18, 6, 23, 0, STONE[1])
    for (x, y) in ((25, 14), (28, 12), (30, 15)):
        c.ellipse(x, y, 2.6, 1.3, P['leaf'])
    c.rect(23, 9, 26, 12, P['white'][3]); c.rect(23, 9, 26, 9, WOOD[1]); c.rect(23, 12, 26, 12, WOOD[1]); c.set(26, 10, P['white'][1])
    c.outline()
    c.nosnow = True
    return c


def item_icons():
    return {'cucumber': cucumber(), 'cucumber_seedling': cucumber_seedling(), 'oiji': oiji(), 'chilled_oiji_soup': chilled_oiji_soup()}


def world_sprites():
    return {'oiji_stone': oiji_stone(), 'balsam_0': balsam(0), 'balsam_1': balsam(1), 'balsam_tray': balsam_tray()}


# ---------------------------------------------------------------- the summer page of the album: 136 x 86, shown at 2x
PW, PH = 136, 86


def _photo(art, bg, left, top, center, sprites, tint=None):
    """Crop a real place and put people in it. sprites: (name, x, y, 'c' centre / 'b' bottom), in world units, drawn back to front."""
    def load(n):
        return Image.open(os.path.join(art, n + '.png')).convert('RGBA')
    im = load(bg)
    x0 = min(max(0, round((center[0] - left) * 32 - PW / 2)), im.width - PW)
    y0 = min(max(0, round((top - center[1]) * 32 - PH / 2)), im.height - PH)
    out = Image.new('RGBA', (PW, PH), (0, 0, 0, 255))
    out.alpha_composite(im.crop((x0, y0, x0 + PW, y0 + PH)))
    layer = Image.new('RGBA', (PW * 3, PH * 3), (0, 0, 0, 0))
    for (n, x, y, how) in sprites:
        s = load(n)
        sx = round((x - left) * 32 - s.width / 2) - x0 + PW
        sy = round((top - y) * 32 - (s.height if how == 'b' else s.height / 2)) - y0 + PH
        if -s.width < sx < PW * 3 and -s.height < sy < PH * 3 and sx >= 0 and sy >= 0:
            layer.alpha_composite(s, (sx, sy))
    out.alpha_composite(layer.crop((PW, PH, PW * 2, PH * 2)))
    if tint:
        px = out.load()
        for y in range(PH):
            for x in range(PW):
                r, g, b, a = px[x, y]
                px[x, y] = (min(255, int(r * tint[0])), min(255, int(g * tint[1])), min(255, int(b * tint[2])), 255)
    return out


def photos(art):
    """art: Assets/Resources/PixelArt, after everything else has been exported."""
    village = ('World/bg_village_summer', -9.05, 5.04)
    farm = ('World/bg_farmmap_summer', -9, 5)
    v = lambda i, s=3: f'Villagers/{i}_{s}'
    sit = lambda i: f'Villagers/{i}_sit_3'
    evening = (0.86, 0.76, 0.84)
    return {
        'u_mail': _photo(art, *village, (2.35, -6.35), [('World/chore_postbike', 1.6, -6.75, 'b'), (v('hangyeol'), 2.9, -6.35, 'c'), ('Player/player_down_0', 3.7, -6.4, 'c')]),
        'u_dano': _photo(art, *village, (12.0, -7.35), [(sit('mayor'), 13.75, -6.95, 'c'), (v('mina'), 10.75, -7.0, 'c'), ('Player/player_down_0', 11.55, -7.15, 'c'), (v('rosa'), 12.75, -7.15, 'c'),
                                                        ('World/dano_basin', 12.1, -8.15, 'b')]),
        'u_pancake': _photo(art, 'World/room_mill', 36, 2.25, (40.9, -0.75), [(v('rosa'), 42.2, -0.35, 'c'), (v('theo'), 40.1, -0.3, 'c'), (v('mina'), 39.4, -0.45, 'c'), ('World/pancake_griddle', 41.2, -1.3, 'b')]),
        'u_rice': _photo(art, *farm, (7.0, -7.2), [(v('mayor'), 5.6, -6.55, 'c'), (v('rosa'), 6.5, -6.5, 'c'), ('Player/player_down_0', 7.4, -6.55, 'c'), (v('mina'), 8.3, -6.6, 'c')]
                         + [('World/rice_up', 5.4 + 0.8 * i, -7.9, 'b') for i in range(5)]),
        'u_bongsunga': _photo(art, *farm, (-2.0, -1.5), [(sit('myeong'), -3.15, -1.65, 'c'), (sit('mina'), -2.35, -1.6, 'c'), ('Player/player_sit', -1.65, -1.55, 'c'), (sit('hangyeol'), -0.85, -1.65, 'c'), ('World/balsam_tray', -2.0, -2.45, 'b')], evening),
        'u_boknal': _photo(art, *village, (9.2, -8.75), [('World/boknal_tray', 10.1, -8.3, 'b'), (sit('mina'), 7.75, -8.75, 'c'), (sit('theo'), 8.45, -8.75, 'c'), ('Player/player_sit', 9.2, -8.6, 'c'), (sit('rosa'), 10.6, -8.75, 'c')]),
    }
