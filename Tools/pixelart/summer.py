"""F-2a, summer: sweet flag by the reservoir, the Dano hair-washing basin, the monsoon pancake griddle,
the rice knocked flat by the rain (and stood back up), and the Boknal tray of misugaru by the creek."""
from pixel import Canvas, P, ramp, darken_c

FLAG = ramp('#1f4a30', '#2f7042', '#54a052', '#9ad070')        # sweet flag: a cooler green than the grass
BRASS = ramp('#5e4410', '#9a7420', '#cfa83c', '#f4dc86')
HERB_WATER = ramp('#2e5a4c', '#4c8070', '#7cae96', '#c4e2cc')
IRON = ramp('#1e1a1a', '#332d2d', '#4c4444', '#6e6462')
BATTER = ramp('#8a5a1e', '#c4903a', '#e6be68', '#f8e2a4')
RICE = ramp('#275a26', '#3c8032', '#66ac44', '#a8d86c')
CELADON = ramp('#3e5e58', '#6c948a', '#9cc0b2', '#d6eadc')
GRAIN = ramp('#7a5a3a', '#a8845a', '#ccaa7e', '#e8d2ac')        # misugaru: roasted-grain drink


def _blade(c, x0, y0, x1, y1, w=2):
    """One sword-shaped leaf: a darker spine side, a light edge, a pointed tip."""
    n = max(abs(x1 - x0), abs(y1 - y0))
    for i in range(n + 1):
        k = i / n
        x = round(x0 + (x1 - x0) * k * k)                       # bends more towards the tip
        y = round(y0 + (y1 - y0) * k)
        c.set(x, y, FLAG[2] if k < 0.75 else FLAG[3])
        if k < 0.82 and w > 1:
            c.set(x + 1, y, FLAG[1])


def changpo():
    c = Canvas(34, 38)
    c.shadow(17, 35, 13, 2)
    for (x0, x1, top) in ((9, 2, 14), (12, 7, 6), (15, 13, 3), (18, 20, 2), (21, 27, 7), (24, 32, 15), (14, 10, 17), (20, 25, 16)):
        _blade(c, x0, 35, x1, top)
    for y in range(17, 24):                                      # the flower spike leaning off one leaf
        c.set(22 + (23 - y) // 3, y, P['straw'][1]); c.set(23 + (23 - y) // 3, y, P['straw'][2])
    c.rect(9, 34, 24, 35, FLAG[0]); c.rect(12, 36, 21, 36, FLAG[0])
    c.outline()
    return c


def dano_basin():
    """A brass washbasin of warm sweet-flag water, leaves floating, a towel over the rim, a dipper gourd beside it."""
    c = Canvas(44, 26)
    c.shadow(20, 23, 18, 2)
    c.poly([(3, 9), (37, 9), (31, 23), (9, 23)], BRASS, light_axis='x')
    c.ellipse(20, 9, 18, 5, BRASS)
    c.ellipse(20, 9, 15.5, 3.6, [HERB_WATER[2]] * 4, flat=True)
    for (x, y, n) in ((9, 9, 7), (15, 7, 9), (20, 11, 8), (25, 8, 6)):       # floating leaves
        for i in range(n):
            c.set(x + i, y - (i > n // 2), FLAG[1] if i % 5 else FLAG[3])
    c.set(12, 11, HERB_WATER[3]); c.set(13, 11, HERB_WATER[3]); c.set(28, 10, HERB_WATER[3])
    c.rect(30, 8, 36, 17, P['white'][2]); c.rect(30, 8, 36, 8, P['white'][3]); c.rect(36, 9, 36, 17, P['white'][1])
    c.rect(30, 14, 36, 14, P['cloth'][2])                                     # the towel's blue stripe
    c.ellipse(40, 21, 3.5, 2.6, P['bread']); c.line(36, 23, 38, 22, P['bread'][1])
    c.outline()
    c.nosnow = True
    return c


def pancake_griddle():
    """A flat iron griddle on a little clay stove: one pancake frying, two done on a basket lid beside it."""
    c = Canvas(50, 30)
    c.shadow(24, 27, 23, 2)
    clay = ramp('#5a3222', '#8a5238', '#b47654', '#dca47e')
    c.poly([(6, 14), (30, 14), (28, 27), (8, 27)], clay, light_axis='x')
    c.rect(14, 19, 22, 26, IRON[0])
    for (x, y, col) in ((15, 25, P['fire'][1]), (17, 23, P['fire'][2]), (19, 24, P['fire'][3]), (21, 25, P['fire'][2]), (18, 25, P['fire'][1]), (20, 23, P['fire'][1])):
        c.set(x, y, col); c.set(x, y + 1, col)
    c.ellipse(18, 12, 17, 5.5, IRON)
    c.ellipse(18, 11, 14.5, 4, [IRON[1]] * 4, flat=True)
    c.ellipse(18, 11, 11, 3, BATTER)
    for (x, y) in ((11, 11), (15, 10), (20, 12), (24, 10), (17, 12)):         # spring onion and a bit of chilli
        c.set(x, y, P['leaf'][2]); c.set(x + 1, y, P['leaf'][1])
    c.set(21, 10, P['red'][2]); c.set(14, 12, P['red'][2])
    c.ellipse(41, 24, 8, 3.2, P['woodlight'])
    c.ellipse(41, 23, 6.4, 1.9, [BATTER[1]] * 4, flat=True); c.ellipse(41, 22, 6.4, 1.9, [BATTER[2]] * 4, flat=True)
    c.rect(37, 22, 38, 22, P['leaf'][2]); c.rect(42, 21, 43, 21, P['leaf'][1]); c.set(40, 23, P['leaf'][1]); c.set(45, 22, P['red'][2])
    c.outline()
    c.nosnow = True
    return c


def rice_down():
    """A tuft of young rice laid flat by the rain, its tips in the mud."""
    c = Canvas(26, 12)
    mud = darken_c(P['dirt'][1], 0.95)
    c.ellipse(13, 9, 12, 2.6, [mud] * 4, flat=True)
    for (x0, y0, x1, y1, col) in ((4, 9, 22, 7, 1), (4, 8, 21, 5, 2), (5, 8, 17, 3, 2), (4, 9, 23, 9, 1), (5, 9, 19, 6, 3)):
        c.line(x0, y0, x1, y1, RICE[col])
    c.set(8, 10, P["water"][3])
    c.outline()
    c.nosnow = True
    return c


def rice_up():
    """The same tuft standing again, tied loosely with a wisp of straw."""
    c = Canvas(18, 22)
    c.ellipse(9, 19, 7, 2, [P['dirt'][1]] * 4, flat=True)
    for (x1, y1, col) in ((2, 6, 1), (5, 3, 2), (8, 1, 3), (11, 2, 2), (15, 5, 1), (13, 8, 2), (4, 9, 2)):
        c.line(9, 19, x1, y1, RICE[col])
    c.rect(7, 14, 11, 14, P['straw'][2]); c.set(12, 15, P['straw'][1])
    c.outline()
    c.nosnow = True
    return c


def boknal_tray():
    """A low round table (soban) on the bank: bowls of misugaru, a gourd dipper, a paper fan."""
    c = Canvas(40, 24)
    c.shadow(20, 21, 17, 2)
    for x in (8, 30):
        c.rect(x, 13, x + 2, 21, P['wood'][1])
    c.ellipse(20, 12, 18, 5.5, P['wood'])
    c.ellipse(20, 11, 16, 4.2, [P['wood'][2]] * 4, flat=True)
    for (x, y) in ((11, 10), (20, 12), (28, 9)):
        c.rect(x - 4, y - 1, x + 4, y + 1, CELADON[2]); c.rect(x - 3, y + 2, x + 3, y + 2, CELADON[1]); c.rect(x - 1, y + 3, x + 1, y + 3, CELADON[0])
        c.rect(x + 3, y, x + 4, y + 1, CELADON[1])
        c.rect(x - 3, y - 3, x + 3, y - 1, GRAIN[2]); c.rect(x - 4, y - 2, x - 4, y - 1, CELADON[3]); c.rect(x + 4, y - 2, x + 4, y - 1, CELADON[1])
        c.rect(x - 3, y - 4, x + 3, y - 4, CELADON[3]); c.rect(x - 3, y - 1, x + 3, y - 1, GRAIN[1])
        c.rect(x, y - 3, x + 1, y - 2, P['glass'][2])                           # an ice cube
    c.outline()
    c.nosnow = True
    return c


def world_sprites():
    return {'changpo': changpo(), 'dano_basin': dano_basin(), 'pancake_griddle': pancake_griddle(),
            'rice_down': rice_down(), 'rice_up': rice_up(), 'boknal_tray': boknal_tray()}
