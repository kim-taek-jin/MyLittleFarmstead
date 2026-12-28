"""The last bus: the old country bus at night, the person who gets off, smoke over the empty house,
three closing pictures that answer the opening, and one photo."""
import math
import os
from PIL import Image
from characters import PixelMap
from pixel import Canvas, ramp
import autumn as A
import forest
import opening as OP
import summeryard as SY
import villagers as V

W, H = 640, 360
BAYER = OP.BAYER
INK = (36, 26, 30, 255)
LEFT, TOP = -9.05, 5.04                                  # the village picture's corner, in world units
CROP = (478, 0, 478 + W, H)                              # both empty houses, the road, the stationery shop


def newcomer():
    """Late twenties or thirties, hard to say: a knit hat pulled low, a long padded coat, a scarf up to the chin."""
    pal = dict(V.BASE)
    coat = ramp('#4a3a22', '#75592e', '#a5803e', '#cda862')
    knit = ramp('#24363c', '#38545c', '#52767c', '#7aa0a2')
    pal.update({'H': (44, 32, 30, 255), 'J': (66, 48, 42, 255), 'K': (92, 68, 56, 255),
                'd': coat[2], 'D': coat[1], 'u': coat[3], 'e': coat[0],
                'k': knit[2], 'j': knit[1], 'i': knit[3], 'r': (164, 74, 58, 255), 'R': (128, 52, 44, 255),
                'g': (58, 58, 72, 255), 'G': (42, 42, 54, 255), 'n': (52, 42, 40, 255)})
    m = PixelMap(A.W, A.H)
    A._head(m, 6, 10)
    for y, x0 in ((1, 6), (2, 5), (3, 4), (4, 3), (5, 3)):   # the hat, right across, with a ribbed brim
        m.seg(y, x0, 9, 'k')
    m.seg(6, 3, 9, 'i'); m.seg(7, 3, 9, 'i')
    for x in range(4, 10, 2):
        m.put(x, 6, 'j'); m.put(x, 7, 'j')
    for y in range(14, 25):                               # the coat, a little wider at the hem
        m.seg(y, 3 if y < 20 else 2, 9, 'd')
    for y in range(15, 22):
        m.seg(y, 2, 2, 'd')
    m.seg(22, 2, 2, 's')
    for y in (17, 20, 23):                                # quilting
        m.seg(y, 3, 9, 'D')
    m.seg(13, 6, 9, 'r'); m.seg(14, 6, 9, 'r'); m.put(8, 15, 'r'); m.put(8, 16, 'R'); m.put(9, 14, 'R')
    m.seg(25, 5, 8, 'g'); m.seg(26, 5, 8, 'g'); m.seg(27, 4, 8, 'n'); m.seg(28, 4, 8, 'n')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'k': ('j', 'i'), 'g': ('G', 'g'), 'J': ('H', 'K')})
    for y in range(16, 25):
        m.put(10, y, 'e')
    return V._frame(m, pal)


def bag():
    c = Canvas(18, 18)
    body = ramp('#34343c', '#4e4e58', '#6c6c78', '#90909c')
    c.shadow(8.5, 16, 8, 1)
    c.box(1, 5, 16, 16, body)
    c.rect(6, 1, 11, 2, body[1]); c.rect(6, 1, 6, 5, body[1]); c.rect(11, 1, 11, 5, body[1])
    c.rect(1, 10, 16, 10, body[1]); c.rect(8, 9, 9, 11, (200, 176, 110, 255))
    c.outline()
    return c


def last_bus():
    """Driving left, so this is the side without doors: the stop is behind it."""
    c = Canvas(150, 64)
    body = ramp('#28483a', '#3c6850', '#588a68', '#8ab892')
    cream = ramp('#8c8468', '#b8ae8c', '#dcd4b0', '#f4eed2')
    metal = ramp('#24242c', '#3c3c46', '#5c5c68', '#84848e')
    lit, warm, dim = (255, 220, 132, 255), (246, 188, 92, 255), (206, 138, 66, 255)
    c.shadow(75, 61, 70, 2)
    c.box(3, 7, 146, 53, body)
    c.rect(4, 9, 145, 33, cream[2]); c.line(4, 9, 145, 9, cream[3]); c.rect(4, 32, 145, 33, cream[1])
    c.rect(3, 6, 146, 7, cream[1]); c.rect(3, 40, 146, 41, cream[2]); c.rect(3, 50, 146, 53, body[1])
    c.rect(3, 12, 11, 32, metal[0]); c.rect(4, 13, 10, 31, warm); c.line(4, 13, 4, 31, lit)      # windscreen, seen from the side
    c.rect(15, 13, 29, 31, metal[0]); c.rect(16, 14, 28, 30, warm)                                 # the driver
    c.ellipse(22, 21, 3, 3.4, [(92, 62, 48, 255)] * 4, flat=True); c.rect(18, 25, 26, 30, (74, 66, 84, 255)); c.rect(18, 17, 25, 18, (50, 52, 72, 255)); c.rect(16, 18, 18, 18, (50, 52, 72, 255))
    for i, x in enumerate(range(33, 126, 18)):                                                     # five and a bit empty rows
        c.rect(x, 13, x + 14, 27, metal[0]); c.rect(x + 1, 14, x + 13, 26, lit)
        c.rect(x + 1, 23, x + 13, 26, warm); c.rect(x + 3, 21, x + 10, 26, dim); c.line(x + 3, 21, x + 10, 21, (150, 86, 48, 255))
        c.line(x + 7, 14, x + 7, 20, cream[1])
    c.rect(2, 41, 4, 46, (255, 246, 206, 255)); c.rect(4, 42, 5, 45, warm)                          # headlight
    c.rect(144, 40, 146, 45, (206, 54, 44, 255)); c.rect(0, 47, 5, 51, metal[2]); c.rect(144, 47, 149, 51, metal[2])
    c.line(8, 36, 8, 48, body[0]); c.line(120, 36, 120, 48, body[0]); c.line(139, 36, 139, 48, body[0])
    for x, y in ((60, 46), (61, 46), (60, 47), (98, 44), (99, 45), (134, 48), (135, 48), (136, 49)):  # rust
        c.set(x, y, (150, 86, 54, 255))
    for x in (28, 116):
        c.ellipse(x, 53, 9.5, 9, [body[0]] * 4, flat=True)
        c.ellipse(x, 54, 7.5, 7.5, metal); c.ellipse(x, 54, 3.2, 3.2, [metal[3]] * 4, flat=True); c.set(x, 54, metal[0])
    for x in range(20, 130, 1):                                                                    # snow it carried over the pass
        n = 2 if (x * 7 // 5) % 3 else 1
        for y in range(5 - n, 6):
            c.set(x, y, (250, 252, 255, 255) if y < 5 else (206, 218, 236, 255))
    c.outline()
    return c


def smoke(k):
    """three puffs drifting up and to the left; the pattern moves up as k goes 0, 1, 2"""
    c = Canvas(30, 44)
    for i in range(7):
        t = (i + k / 3) / 7
        cx, cy, r = 24 - 15 * t + math.sin(t * 7) * 1.5, 40 - 34 * t, 2.2 + 3.6 * t
        for y in range(44):
            for x in range(30):
                d = math.hypot(x - cx, (y - cy) * 1.1)
                if d < r and (1 - t) * 15 + 2 > BAYER[y % 4][x % 4]:
                    c.set(x, y, (246, 246, 250, 255) if d < r * 0.55 and x < cx + 1 else (212, 214, 226, 255))
    return c


def world_sprites():
    out = {'newcomer_bag': bag(), 'last_bus': last_bus()}
    for i, s in enumerate(V.stages(newcomer())):
        out[f'newcomer_{i}'] = s
    for k in range(3):
        out[f'house_smoke_{k}'] = smoke(k)
    return out


# ---------------------------------------------------------------- the closing pictures
def _load(art, n):
    return Image.open(os.path.join(art, n + '.png')).convert('RGBA')


def _village(art, season):
    return _load(art, 'World/bg_village_' + season).crop(CROP)


def _put(img, sprite, x, feet):
    b = sprite.getbbox()
    img.alpha_composite(sprite, (int(x - sprite.width / 2), int(feet - b[3])))


DOOR = 818 - CROP[0]                                      # middle of the persimmon-tree house, in the crop


def _night(art):
    img = _village(art, 'winter')
    px = img.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = px[x, y]
            px[x, y] = (int(r * 0.33), int(g * 0.37), int(b * 0.55), 255)
    img.alpha_composite(_load(art, 'World/housea_lit'), (762 - CROP[0], 75))
    day = _village(art, 'winter').load()
    for y in range(H):                                    # window light on the yard and the lamp by the persimmon tree, in steps
        for x in range(W):
            if 75 <= y <= 106 and 762 - CROP[0] <= x < 875 - CROP[0]:
                continue
            k = max((1 - math.hypot((x - DOOR) / 118, (y - 122) / 54)) * 1.05, (1 - math.hypot((x - 503) / 62, (y - 156) / 34)) * 0.8, 0)
            k = min(4, int(k * 4 + BAYER[y % 4][x % 4] / 16)) / 4
            if k:
                r, g, b, _ = day[x, y]
                p = px[x, y]
                t = (min(255, r * 1.0), g * 0.78, b * 0.50)
                px[x, y] = tuple(int(p[i] + (t[i] - p[i]) * k * 0.8) for i in range(3)) + (255,)
    dim = lambda s, k: Image.merge('RGBA', [ch.point(lambda v, m=m: int(v * m)) for ch, m in zip(s.split()[:3], k)] + [s.split()[3]])
    _put(img, dim(_load(art, 'Player/player_up_0'), (0.80, 0.70, 0.72)), DOOR + 14, 199)
    _put(img, dim(_load(art, 'Villagers/mayor_3'), (0.80, 0.70, 0.72)), DOOR - 18, 199)
    img.alpha_composite(dim(_load(art, 'World/house_smoke_1'), (0.60, 0.62, 0.80)), (872 - CROP[0] - 24, 0), (0, 13))
    return img


def _morning(art, season):
    img = _village(art, season)
    if season == 'spring':                                 # the paper windows have kept some of the night's warmth
        img.alpha_composite(_load(art, 'World/housea_lit'), (762 - CROP[0], 75))
    img.alpha_composite(_load(art, 'World/house_smoke_0'), (872 - CROP[0] - 24, 0), (0, 13))
    _put(img, _load(art, 'World/newcomer_3'), DOOR - 14, 128)
    bowl = _load(art, 'World/extra_bowl_empty')
    _put(img, bowl, DOOR + 8, 127)
    return img


def images(art):
    winter, spring = _morning(art, 'winter'), _morning(art, 'spring')
    gray = forest.gray(winter)
    warm = OP._dither_mix(gray, spring, lambda x, y: max((96 - math.hypot(x - DOOR, (y - 104) * 1.15)) / 16, (44 - math.hypot(x - 458, y - 112)) / 16))
    close = lambda im: im.crop((DOOR - 150, 24, DOOR + 170, 204)).resize((W, H), Image.NEAREST)     # near enough to see the bowl
    return {'ep_night': close(_night(art)), 'ep_morning': close(gray), 'ep_morning_color': close(warm)}


def photos(art):
    """Under the shelter's one bulb: the sign, the bag, two people."""
    im = SY._photo(art, 'World/bg_village_winter', LEFT, TOP, (0.75, -6.6), [('World/newcomer_0', 1.35, -7.1, 'c'), ('World/newcomer_bag', 1.95, -7.6, 'b'), ('Player/player_side_0', 0.1, -7.1, 'c')])
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            d = math.hypot((x - im.width * 0.42) / (im.width * 0.62), (y - im.height * 0.55) / (im.height * 0.85))
            k = min(4, max(0, int((1.05 - d) / 0.8 * 4 + BAYER[y % 4][x % 4] / 16))) / 4
            r, g, b, _ = px[x, y]
            m = [a + (z - a) * k for a, z in ((0.32, 1.0), (0.38, 0.86), (0.62, 0.64))]
            px[x, y] = (min(255, int(r * m[0])), min(255, int(g * m[1])), min(255, int(b * m[2])), 255)
    return {'y_bus': im}
