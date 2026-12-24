"""F-4a, the ending at home: the five things a year leaves in the room (each one brings back the color around it),
what the neighbors carry in for the housewarming, the long table, and the picture everyone is in."""
import math
from PIL import Image
from pixel import Canvas, P, ramp
import home as HM
import forest as FO
import summeryard as SY

ONGGI = ramp('#3a1c10', '#5e3018', '#844a26', '#ac6c3c')
CLOTH = ramp('#a8a08c', '#d0c8b4', '#ece6d6', '#fffcf4')
STRAW = ramp('#6e4c1e', '#a07830', '#cca24c', '#ecca7c')
CHILI = ramp('#6e0c0c', '#ac1a14', '#dc3420', '#f87c50')
JUTE = ramp('#7e6a48', '#a89068', '#ccb68c', '#e8d8b4')
GLASS = ramp('#6c8c90', '#a4c4c4', '#d0e6e2', '#f6ffff')
PINK = ramp('#b0567a', '#d8849c', '#f0b0c0', '#fcd8e0')
BLUE = ramp('#1e4a86', '#2f6fb8', '#5a9cdc', '#a4d0f4')
LACQ = ramp('#24120c', '#40221a', '#5e3626', '#80503a')
WOOD = HM.WOOD
INK = (40, 28, 24, 255)
W, H = HM.W, HM.H


# ---------------------------------------------------------------- the five things (drawn on the room)
def crock(c):                                                    # winter: a small jar of the first doenjang
    c.shadow(59, 51, 8, 2)
    c.ellipse(59, 44, 7.5, 7, ONGGI)
    c.rect(54, 36, 64, 39, ONGGI[1])
    c.ellipse(59, 36, 6.5, 2.6, CLOTH)                           # a cloth cap, tied with straw
    c.rect(53, 37, 65, 38, CLOTH[2]); c.line(53, 39, 65, 39, STRAW[2])
    c.set(66, 40, STRAW[2]); c.set(66, 41, STRAW[1])
    c.line(54, 44, 56, 47, ONGGI[3]); c.line(60, 45, 64, 45, ONGGI[0])


def prints(c):                                                   # the year in photographs, pegged on a string
    c.line(101, 9, 123, 9, STRAW[1]); c.set(112, 10, STRAW[1])
    sky = [((150, 190, 224, 255), (96, 142, 70, 255)), ((246, 214, 150, 255), (190, 90, 60, 255)), ((70, 84, 130, 255), (232, 220, 170, 255)), ((224, 160, 90, 255), (120, 70, 40, 255))]
    for i, (x, y) in enumerate(((102, 10), (113, 11), (103, 20), (113, 21))):
        c.rect(x, y, x + 8, y + 7, CLOTH[3]); c.line(x, y + 8, x + 8, y + 8, CLOTH[0])
        a, b = sky[i]
        c.rect(x + 1, y + 1, x + 7, y + 3, a); c.rect(x + 1, y + 4, x + 7, y + 5, b)
        c.set(x + 3, y + 3, INK); c.set(x + 5, y + 3, INK); c.set(x + 3, y + 4, (214, 80, 70, 255)); c.set(x + 5, y + 4, (90, 130, 200, 255))
        c.set(x + 4, y - 1 if i < 2 else y, (200, 60, 50, 255))


def balsam(c):                                                   # summer: a jar of balsam seeds, and the red thread
    c.rect(141, 25, 148, 34, GLASS[2]); c.line(141, 25, 141, 34, GLASS[3]); c.line(148, 25, 148, 34, GLASS[1])
    c.rect(141, 29, 148, 34, (196, 74, 84, 255)); c.rect(142, 29, 147, 30, (228, 116, 120, 255))
    for (x, y) in ((143, 32), (146, 31), (145, 33)):
        c.set(x, y, (120, 30, 48, 255))
    c.rect(140, 23, 149, 24, WOOD[2]); c.line(140, 25, 149, 25, WOOD[1])
    c.rect(152, 30, 156, 34, CHILI[2]); c.rect(151, 29, 157, 29, WOOD[3]); c.rect(151, 34, 157, 34, WOOD[1])
    c.line(152, 32, 156, 31, CHILI[3]); c.line(157, 33, 160, 35, CHILI[2])


def chilies(c):                                                  # autumn: dried chilies and garlic on a straw rope
    c.line(176, 5, 176, 33, STRAW[1]); c.line(177, 5, 177, 33, STRAW[2])
    c.set(175, 5, INK); c.set(178, 5, INK)
    for k, (dx, y, n) in enumerate(((-3, 8, 5), (2, 9, 6), (-1, 11, 5), (4, 12, 5), (-4, 14, 6), (1, 15, 5), (3, 18, 6), (-2, 19, 5),
                                    (-4, 22, 5), (2, 23, 5), (0, 25, 6), (4, 25, 5), (-2, 27, 5))):
        x = 176 + dx                                             # pods hang down over each other, stems in the straw
        c.set(x, y - 1, (90, 120, 50, 255))
        for d in range(n):
            bend = 1 if d >= n - 2 else 0
            c.set(x + bend, y + d, CHILI[2] if k % 3 else CHILI[1]); c.set(x + 1 + bend, y + d, CHILI[1] if k % 3 else CHILI[0])
        c.set(x, y + 1, CHILI[3])
    for (x, y) in ((172, 19), (181, 16), (175, 31)):
        c.ellipse(x, y, 2.2, 2, CLOTH); c.set(x, y - 2, STRAW[2])
    c.line(175, 34, 174, 36, STRAW[2]); c.line(178, 34, 179, 36, STRAW[2])


def rice(c):                                                     # spring to autumn: a sack of the rice everybody planted
    c.shadow(242, 53, 8, 2)
    c.poly([(235, 41), (249, 41), (250, 53), (234, 53)], JUTE, light_axis='x')
    c.ellipse(242, 40, 7.5, 2.8, JUTE)
    c.ellipse(242, 39.5, 5.5, 2, [CLOTH[1], CLOTH[2], CLOTH[3], CLOTH[3]])
    c.rect(235, 46, 249, 48, CHILI[1]); c.line(235, 46, 249, 46, CHILI[2])
    c.line(242, 42, 242, 45, JUTE[1]); c.set(238, 50, JUTE[1]); c.set(245, 51, JUTE[1])


KEEPS = [('crock', crock, (56, 74)), ('prints', prints, (108, 34)), ('balsam', balsam, (146, 104)), ('chilies', chilies, (190, 44)), ('rice', rice, (240, 92))]


# ---------------------------------------------------------------- what the neighbors bring
def rolls(c, x, y):
    c.shadow(x + 12, y + 17, 14, 2)
    c.rect(x, y, x + 24, y + 16, PINK[2]); c.rect(x, y, x + 24, y + 2, PINK[3]); c.rect(x, y + 15, x + 24, y + 16, PINK[1])
    for j in range(2):
        for i in range(3):
            cx, cy = x + 4 + i * 8, y + 5 + j * 7
            c.ellipse(cx, cy, 3.2, 2.8, [CLOTH[1], CLOTH[2], CLOTH[3], CLOTH[3]]); c.set(cx, cy, WOOD[1])
    c.line(x + 9, y - 2, x + 15, y - 2, PINK[1]); c.set(x + 8, y - 1, PINK[1]); c.set(x + 16, y - 1, PINK[1])
    c.line(x, y, x, y + 16, PINK[1]); c.line(x + 24, y, x + 24, y + 16, PINK[0])


def soap(c, x, y):
    c.shadow(x + 6, y + 16, 7, 1.6)
    c.rect(x, y, x + 11, y + 15, BLUE[1]); c.rect(x, y, x + 11, y + 2, BLUE[3]); c.line(x + 11, y, x + 11, y + 15, BLUE[0])
    c.ellipse(x + 5, y + 8, 3.6, 3.4, [BLUE[3], CLOTH[2], CLOTH[3], CLOTH[3]])
    c.set(x + 9, y + 5, CLOTH[3]); c.set(x + 2, y + 13, CLOTH[3]); c.set(x + 9, y + 12, CLOTH[3])


def gifts(c):
    soap(c, 245, 112); rolls(c, 257, 111)
    c.rect(195, 27, 211, 28, WOOD[3]); c.line(195, 29, 211, 29, WOOD[1])                 # a shelf that fits the wall exactly
    c.rect(197, 30, 198, 32, WOOD[1]); c.rect(208, 30, 209, 32, WOOD[1])
    c.rect(199, 23, 204, 26, ONGGI[2]); c.line(199, 23, 204, 23, ONGGI[3])
    for (x, y) in ((200, 21), (202, 19), (204, 21), (201, 22), (203, 22), (199, 20)):
        c.set(x, y, (86, 150, 66, 255)); c.set(x, y + 1, (58, 112, 48, 255))
    c.rect(230, 9, 246, 21, CLOTH[3]); c.line(230, 22, 246, 22, CLOTH[0])                # Mina's drawing: a house and seven people
    c.rect(236, 8, 240, 9, (240, 220, 120, 255))
    c.line(235, 14, 238, 11, CHILI[2]); c.line(238, 11, 241, 14, CHILI[2]); c.rect(236, 14, 240, 17, (240, 190, 90, 255)); c.set(238, 17, WOOD[1]); c.set(238, 16, WOOD[1])
    c.set(244, 11, (250, 190, 40, 255)); c.set(243, 11, (250, 190, 40, 255)); c.set(244, 12, (250, 190, 40, 255))
    for i, col in enumerate(((200, 90, 160), (60, 110, 60), (250, 200, 60), (90, 60, 160), (200, 70, 50), (60, 110, 200), (90, 90, 90))):
        c.set(232 + 2 * i, 18, INK); c.set(232 + 2 * i, 19, col + (255,))
    c.line(231, 20, 245, 20, (110, 170, 80, 255))


def table():
    """A long folding table (gyojasang) with everything on it."""
    c = Canvas(84, 30)
    c.shadow(42, 27, 38, 2)
    for x in (8, 73):
        c.rect(x, 18, x + 2, 26, LACQ[1])
    c.rect(3, 4, 80, 18, LACQ[2]); c.rect(3, 4, 80, 4, LACQ[3]); c.rect(3, 19, 80, 21, LACQ[1]); c.line(3, 22, 80, 22, LACQ[0])
    c.line(5, 6, 78, 6, LACQ[1]); c.line(5, 17, 78, 17, LACQ[1])
    brass = ramp('#7a5a20', '#a8842c', '#d8b44c', '#f6e08c')
    c.ellipse(42, 11, 7.5, 4, brass); c.ellipse(42, 10.5, 5.5, 2.6, [(170, 60, 30, 255)] * 4, flat=True)      # the stew in the middle
    for (x, y, col) in ((39, 10, (240, 236, 220)), (43, 9, (90, 150, 70)), (45, 11, (240, 236, 220)), (41, 12, (90, 150, 70)), (42, 11, (230, 130, 70))):
        c.set(x, y, col + (255,)); c.set(x + 1, y, col + (255,))

    def plate(x, y, cols, rx=5):
        c.ellipse(x, y, rx, 2.6, [CLOTH[1], CLOTH[2], CLOTH[3], CLOTH[3]])
        for i in range(-int(rx) + 2, int(rx) - 1):
            c.set(x + i, y - 1 + (i % 2), cols[i % len(cols)]); c.set(x + i, y - (i % 2), cols[(i + 1) % len(cols)])
    red, grn, yel, brn, pnk, wht = (196, 52, 36, 255), (92, 140, 60, 255), (240, 204, 96, 255), (128, 78, 42, 255), (150, 80, 78, 255), CLOTH[3]
    plate(12, 8, [red, (228, 90, 60, 255), wht]); plate(24, 8, [yel, (230, 170, 70, 255), grn]); plate(60, 8, [brn, grn, (206, 160, 90, 255)]); plate(72, 8, [pnk, wht, pnk])
    plate(18, 14, [grn, (60, 100, 44, 255)], 4); plate(66, 14, [red, brn], 4)
    for x in (8, 29, 55, 76):                                                              # rice bowls and spoons
        c.rect(x - 2, 13, x + 2, 15, CLOTH[2]); c.line(x - 2, 13, x + 2, 13, CLOTH[3]); c.line(x - 1, 12, x + 1, 12, CLOTH[3]); c.line(x + 4, 13, x + 4, 16, brass[2])
    c.outline()
    return c


# ---------------------------------------------------------------- images
def _diff(a, b):
    out = Image.new('RGBA', a.size, (0, 0, 0, 0))
    pa, pb, po = a.load(), b.load(), out.load()
    for y in range(a.height):
        for x in range(a.width):
            if pa[x, y] != pb[x, y]:
                po[x, y] = pb[x, y]
    return out


def _owner(x, y):
    """Which thing's color reaches this pixel (soft, wavering borders)."""
    best, who = 1e9, 0
    for i, (_, _, (cx, cy)) in enumerate(KEEPS):
        d = math.hypot(x - cx, (y - cy) * 0.8) + 3 * math.sin(y * 0.21 + i * 2) + 2 * math.sin(x * 0.17 + i) + (2.5 if (x + y) % 2 else 0) * (1 if i % 2 else -1)
        if d < best:
            best, who = d, i
    return who


def images():
    room = HM.home_room().image().convert('RGBA')
    c = HM.home_room()
    for _, fn, _ in KEEPS:
        fn(c)
    year = c.image().convert('RGBA')
    gifts(c)
    after = c.image().convert('RGBA')
    gray_year = FO.gray(year).convert('RGBA')
    out = {'home_keep_gray': _diff(FO.gray(room).convert('RGBA'), gray_year), 'home_gifts': _diff(year, after)}
    parts = [Image.new('RGBA', year.size, (0, 0, 0, 0)) for _ in KEEPS]
    src, dst = year.load(), [p.load() for p in parts]
    for y in range(H):
        for x in range(W):
            dst[_owner(x, y)][x, y] = src[x, y]
    for i, p in enumerate(parts):
        out[f'home_c_{i}'] = p
    return out


def world_sprites():
    return {'home_table': table()}


# world units from the picture (HomeRoom.cs): x = (px - 144) / 32, y = (81 - py) / 32
SEATS = [('rosa', 121, 75), ('myeong', 140, 73), ('mayor', 160, 73), ('hangyeol', 179, 75), ('theo', 100, 90), ('mina', 201, 91)]


def photos(art):
    """The housewarming picture. The room itself is the backdrop (images() must be exported first)."""
    im = Image.open(f'{art}/World/bg_home.png').convert('RGBA')
    for i in range(5):
        im.alpha_composite(Image.open(f'{art}/World/home_c_{i}.png').convert('RGBA'))
    im.alpha_composite(Image.open(f'{art}/World/home_gifts.png').convert('RGBA'))

    def put(key, x, y, bottom=False):
        s = Image.open(f'{art}/{key}.png').convert('RGBA')
        im.alpha_composite(s, (int(x - s.width // 2), int(y - (s.height if bottom else s.height // 2))))
    for who, x, y in SEATS:
        put(f'Villagers/{who}_sit_3', x, y)
    put('World/home_table', 150, 108, True)
    put('Player/player_sit', 150, 112)
    size = Image.open(f'{art}/Photos/a_gimjang.png').size
    x0, y0 = 150 - size[0] // 2, 44
    return {'e_party': im.crop((x0, y0, x0 + size[0], y0 + size[1]))}
