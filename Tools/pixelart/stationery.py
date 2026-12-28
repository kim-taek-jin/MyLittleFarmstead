"""The stationery shop before and after: the whole building drained of color (one per season, cut out of the
village picture so it lines up), and the doorway with the shutter up."""
import os
from PIL import Image
import kmarket as KM
from pixel import Canvas, ramp

LEFT, TOP, PPU = -9.05, 5.04, 32
AT = (11.26, 2.29)                                       # village.py puts the shop here (bottom center)
SEASONS = ('winter', 'spring', 'summer', 'autumn')


def _shop():
    return KM.building(128, ramp('#5a4a6a', '#8a789a', '#b6a6c4', '#dcd0e6'), KM.RED_TIN, '문구점',
                       ramp('#6a4a1a', '#a87a2a', '#d8b050', '#f0dc98'), (60, 40, 20, 255), door='closed').image()


def _corner(village, shop):
    """Where the shop landed in the village picture (rounding differs by a pixel, so look for the best fit)."""
    x0, y0 = round((AT[0] - LEFT) * PPU - shop.width / 2), round((TOP - AT[1]) * PPU - shop.height)
    s, v = shop.load(), village.load()
    pts = [(x, y) for y in range(20, shop.height - 6, 3) for x in range(4, shop.width - 30, 3) if s[x, y][3] == 255]
    best = max(((sum(v[x0 + dx + x, y0 + dy + y][:3] == s[x, y][:3] for x, y in pts), dx, dy)
                for dx in range(-4, 5) for dy in range(-4, 5)))
    assert best[0] > len(pts) * 0.95, ('the shop is not where village.py says', best, len(pts))
    return x0 + best[1], y0 + best[2]


def images(art):
    shop = _shop()
    load = lambda n: Image.open(os.path.join(art, 'World', n + '.png')).convert('RGBA')
    summer = load('bg_village_summer')
    x0, y0 = _corner(summer, shop)
    s, v = shop.load(), summer.load()
    own = [(x, y) for y in range(shop.height) for x in range(shop.width)
           if s[x, y][3] == 255 and v[x0 + x, y0 + y][:3] == s[x, y][:3]]          # not the freezer in front of it
    out = {}
    for season in SEASONS:
        bg = load('bg_village_' + season).load()
        img = Image.new('RGBA', shop.size)
        p = img.load()
        for x, y in own:
            r, g, b = bg[x0 + x, y0 + y][:3]
            k = int((r * 0.3 + g * 0.59 + b * 0.11) * 0.9)
            p[x, y] = (k, k, min(255, k + 4), 255)
        out['shop_gray_' + season] = img
    out['shop_open'] = open_door(shop.size)
    return out


def open_door(size):
    """The shutter rolled up; inside, three shelves of small bright things and the notebook on its string."""
    w, h = size
    dx = 128 // 2 - 12
    pad = (w - 128) // 2
    c = Canvas(w, h)
    dark, back = (44, 32, 34, 255), (74, 54, 48, 255)
    wood, edge = (150, 104, 62, 255), (104, 70, 46, 255)
    x0, x1, y0, y1 = pad + dx - 5, pad + dx + 29, 46, 84
    c.rect(x0, y0, x1, y1, back)
    metal = ((74, 80, 100, 255), (104, 112, 134, 255), (146, 154, 174, 255))
    for i, y in enumerate(range(y0, y0 + 5)):                 # the rolled shutter
        c.line(x0, y, x1, y, metal[(1, 2, 1, 0, 0)[i]])
    c.line(x0, y0 + 5, x1, y0 + 5, dark)
    red, yel, blu, grn, pnk, wht = (206, 78, 66, 255), (236, 190, 74, 255), (82, 128, 190, 255), (104, 160, 88, 255), (226, 140, 160, 255), (240, 232, 214, 255)
    shelves = {
        61: [(1, 5, 4, red), (7, 6, 4, yel), (13, 5, 3, blu), (18, 7, 2, wht), (21, 6, 4, grn), (27, 5, 5, pnk)],
        72: [(1, 4, 5, wht), (8, 5, 2, yel), (11, 5, 2, red), (14, 5, 2, blu), (18, 6, 5, pnk), (25, 4, 6, grn)],
    }
    for y, things in shelves.items():
        for x, tall, wide, col in things:
            c.rect(x0 + 1 + x, y - tall, x0 + x + wide, y - 1, col)
            c.line(x0 + 1 + x, y - 1, x0 + x + wide, y - 1, tuple(int(v * 0.72) for v in col[:3]) + (255,))
            c.set(x0 + 1 + x, y - tall, tuple(min(255, v + 26) for v in col[:3]) + (255,))
        c.line(x0, y, x1, y, wood); c.line(x0, y + 1, x1, y + 1, edge)
    c.rect(x0, 77, x1, 78, wood); c.rect(x0, 79, x1, y1, edge)     # the counter
    for x in range(x0 + 5, x1, 7):
        c.line(x, 79, x, y1, (84, 56, 40, 255))
    c.rect(x0 + 4, 74, x0 + 9, 76, (120, 128, 146, 255)); c.set(x0 + 6, 74, (190, 196, 206, 255))    # the tin till
    c.line(x0 + 13, 73, x0 + 13, 74, wht); c.rect(x0 + 12, 75, x0 + 15, 80, wht); c.rect(x0 + 12, 75, x0 + 12, 80, red)   # the tab book
    return c.image()
