"""F-4b, the second winter: a snowman by the lane, the solstice table in your own yard, the one extra bowl,
and three pictures for the album's extra page."""
from PIL import Image
from pixel import Canvas, ramp
import summeryard as SY

SNOW = ramp('#8494b8', '#b4c2dc', '#dce6f4', '#ffffff')
TWIG = ramp('#3a2416', '#5a3a22', '#7e5632', '#a07a4c')
GOURD = ramp('#7a5424', '#a87c38', '#d0a456', '#ecca84')
CHILI = ramp('#6e0c0c', '#ac1a14', '#dc3420', '#f87c50')
LACQ = ramp('#24120c', '#40221a', '#5e3626', '#80503a')
BOWL = ramp('#8c94a0', '#c0c6cc', '#e6e8e8', '#ffffff')
SOUP = ramp('#4a141c', '#6e222a', '#8e3438', '#b05a54')
INK = (36, 26, 30, 255)


def snowman(stage):
    """0: a rolled ball, 1: two balls, 2: finished (gourd hat, bean eyes, a chili for a nose, twig arms)"""
    c = Canvas(40, 48)
    c.shadow(20, 45, 13, 2)
    c.ellipse(20, 35, 12, 10.5, SNOW)
    for x, y in ((12, 40), (27, 42), (24, 30), (15, 34)):
        c.set(x, y, SNOW[1])
    if stage >= 1:
        c.ellipse(20, 18, 8.5, 8, SNOW)
        c.line(14, 26, 26, 26, SNOW[0])
    if stage >= 2:
        c.thick_line(8, 33, 3, 27, TWIG[1], 1); c.line(3, 27, 1, 27, TWIG[2]); c.line(4, 28, 4, 24, TWIG[2])
        c.thick_line(32, 33, 37, 28, TWIG[1], 1); c.line(37, 28, 39, 29, TWIG[2]); c.line(36, 29, 37, 25, TWIG[2])
        c.rect(16, 17, 17, 18, INK); c.rect(23, 17, 24, 18, INK); c.set(16, 17, SNOW[3]); c.set(23, 17, SNOW[3])
        c.line(20, 20, 23, 21, CHILI[2]); c.line(20, 21, 22, 22, CHILI[1]); c.set(19, 20, (92, 132, 60, 255))
        for x, y in ((17, 23), (18, 24), (19, 24), (21, 24), (22, 24)):
            c.set(x, y, SOUP[1])
        c.ellipse(20, 9.5, 8, 4.5, GOURD); c.rect(11, 11, 29, 12, GOURD[1]); c.line(12, 11, 27, 11, GOURD[3])
        c.set(15, 8, GOURD[3]); c.set(16, 7, GOURD[3])
        for y in (31, 35, 39):
            c.set(20, y, SOUP[1]); c.set(20, y + 1, SOUP[0])
    c.outline()
    return c


def _bowl(c, x, y):
    c.rect(x, y, x + 6, y, BOWL[3]); c.rect(x, y + 1, x, y + 2, BOWL[2]); c.rect(x + 6, y + 1, x + 6, y + 2, BOWL[1])
    c.rect(x + 1, y + 1, x + 5, y + 1, SOUP[1]); c.rect(x + 1, y + 2, x + 5, y + 2, SOUP[2]); c.set(x + 3, y + 1, BOWL[3])
    c.rect(x + 1, y + 3, x + 5, y + 4, BOWL[2]); c.rect(x + 2, y + 5, x + 4, y + 5, BOWL[0]); c.set(x + 5, y + 4, BOWL[1])


def table():
    """seven bowls of patjuk, dongchimi in the middle"""
    c = Canvas(64, 30)
    c.shadow(32, 27, 28, 2)
    c.rect(3, 3, 60, 16, LACQ[2]); c.line(3, 3, 60, 3, LACQ[3]); c.rect(3, 17, 60, 20, LACQ[1]); c.line(3, 20, 60, 20, LACQ[0])
    for x in (6, 54):
        c.rect(x, 21, x + 3, 26, LACQ[1]); c.line(x, 21, x, 26, LACQ[2])
    for x in (6, 19, 38, 51):
        _bowl(c, x, 4)
    for x in (10, 29, 46):
        _bowl(c, x, 11)
    c.rect(28, 4, 35, 8, BOWL[1]); c.rect(29, 4, 34, 6, (214, 230, 220, 255)); c.set(30, 5, (250, 250, 246, 255)); c.set(32, 5, CHILI[2]); c.set(33, 6, (120, 160, 90, 255))
    c.outline()
    return c


def lone_bowl(empty):
    c = Canvas(12, 9)
    if empty:                                                     # washed and turned over
        c.rect(3, 2, 7, 2, BOWL[1]); c.rect(2, 3, 8, 4, BOWL[2]); c.rect(1, 5, 9, 6, BOWL[2]); c.line(1, 6, 9, 6, BOWL[1]); c.line(3, 3, 3, 5, BOWL[3])
    else:
        _bowl(c, 2, 2); c.line(8, 1, 10, 0, GOURD[2])
    c.outline()
    return c


def world_sprites():
    out = {f'snowman_{i}': snowman(i) for i in range(3)}
    out.update({'dongji_table': table(), 'extra_bowl': lone_bowl(False), 'extra_bowl_empty': lone_bowl(True)})
    return out


def photos(art):
    ph, farm = SY._photo, ('World/bg_farmmap_winter', -9, 5)
    v = lambda i, s=3: f'Villagers/{i}_{s}'
    me = 'Player/player_down_0'
    fire = ph(art, *farm, (18.5, -8.75), [('World/daljip_fire_0', 18.5, -9.4, 'b'), (v('theo'), 16.7, -9.0, 'c'), (v('rosa'), 20.2, -9.0, 'c'), (v('mina'), 17.3, -9.45, 'c'), (me, 19.6, -9.5, 'c')], (0.26, 0.28, 0.48))
    lit = ph(art, *farm, (18.5, -8.75), [('World/daljip_fire_0', 18.5, -9.4, 'b'), (v('theo'), 16.7, -9.0, 'c'), (v('rosa'), 20.2, -9.0, 'c'), (v('mina'), 17.3, -9.45, 'c'), (me, 19.6, -9.5, 'c')], (0.98, 0.8, 0.58))
    w, h = fire.size                                              # night, with the fire lighting the middle in steps
    fp, lp = fire.convert('RGBA'), lit.convert('RGBA')
    for y in range(h):
        for x in range(w):
            d = (((x - w / 2) / (w * 0.5)) ** 2 + ((y - h * 0.5) / (h * 0.66)) ** 2) ** 0.5
            f = min(1.0, max(0.0, (1.05 - d) / 0.75)) * 4            # five steps, dithered where they meet
            k = min(4, int(f + ((0.0, 0.5), (0.75, 0.25))[y % 2][x % 2])) / 4
            a, b = fp.getpixel((x, y)), lp.getpixel((x, y))
            fp.putpixel((x, y), tuple(int(a[i] + (b[i] - a[i]) * k) for i in range(3)) + (255,))
    return {
        'y_snow': ph(art, *farm, (-1.2, -2.9), [('World/snowman_2', -1.0, -3.6, 'b'), (v('mina'), -2.1, -3.1, 'c'), (me, 0.1, -3.1, 'c')]),
        'y_dongji': ph(art, *farm, (4.75, -1.2), [(v('mina'), 2.9, -0.65, 'c'), (v('rosa'), 3.8, -0.6, 'c'), (v('hangyeol'), 4.7, -0.6, 'c'), ('World/rite_pot', 5.6, -1.6, 'b'), ('World/dongji_table', 3.7, -1.8, 'b'), (me, 6.3, -1.35, 'c')]),
        'y_moon': fp,
    }
