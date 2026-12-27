"""Ordinary days (winter): the tofu man and his handcart, the lane somebody swept in front of your house,
a kettle for the frozen tap, and one candle for the night the power went out."""
import math
from PIL import Image
from pixel import Canvas, P, ramp, seeded
from haggle import PixelMap
from characters import W, H
import villagers as V

WOOD = ramp('#3a2416', '#5e3c22', '#8a5e36', '#b48a56')
TOFU = ramp('#c8b890', '#e4d8b4', '#f4ecd2', '#fffaec')
CLOTH = ramp('#a8a49c', '#ccc8be', '#e8e4da', '#fbf8f0')
BRASS = ramp('#5e4212', '#96701f', '#cda040', '#f4d880')
TIRE = ramp('#1c1c20', '#34343a', '#56565e', '#80808a')
ALU = ramp('#4a5058', '#7c8490', '#aeb6c0', '#e2e8ee')
STRAW = ramp('#5c4418', '#8c6c2a', '#bc9844', '#dcc070')
PARKA = ramp('#1e3a30', '#2e5a48', '#467e66', '#6ca48a')
FLAP = ramp('#3a2a20', '#5c4432', '#84664a', '#ac8c68')
STEAM = (244, 246, 250, 150)
INK = (36, 26, 30, 255)


def tofu_man():
    """a cap with ear flaps, a quilted green parka, a white apron, cotton work gloves"""
    pal = dict(V.BASE)
    pal.update({'h': FLAP[2], 'H': FLAP[1], 'i': FLAP[3], 'w': CLOTH[2], 'W': CLOTH[1], 'z': CLOTH[3],
                'd': PARKA[2], 'D': PARKA[1], 'u': PARKA[3], 'g': (74, 70, 78, 255), 'G': (54, 50, 60, 255)})
    m = PixelMap(W, H)
    m.seg(2, 6, 9, 'h'); m.seg(3, 5, 9, 'h'); m.seg(4, 4, 9, 'h')
    m.seg(5, 4, 9, 'i'); m.seg(6, 4, 9, 'H')                     # the fur brim
    for y in range(7, 14):
        m.seg(y, 5, 9, 's')
    for y in range(7, 13):
        m.seg(y, 3, 4, 'h')                                       # ear flaps, tied loosely
    m.seg(12, 4, 4, 'H')
    m.seg(9, 7, 7, 'E')
    m.seg(10, 5, 5, 'r')
    m.seg(11, 8, 9, 'o')
    m.seg(13, 7, 9, 'S')
    for y in range(14, 23):
        m.seg(y, 2, 9, 'd')
    for y in (16, 19, 22):                                        # quilting lines
        m.seg(y, 2, 9, 'D')
    m.seg(14, 7, 9, 'u')
    for y in range(18, 26):
        m.seg(y, 6, 9, 'w')
    m.seg(18, 6, 9, 'W'); m.seg(25, 6, 9, 'W')
    m.seg(22, 1, 3, 'z')                                          # white cotton gloves
    for y in range(23, 27):
        m.seg(y, 4, 5, 'g')
    m.seg(26, 4, 8, 'g')
    m.seg(27, 4, 8, 'G'); m.seg(28, 4, 8, 'k')
    m.shade({'s': ('S', 'l'), 'h': ('H', 'i'), 'g': ('G', 'g')})
    return V._frame(m, pal)


def tofu_cart():
    """a two-wheeled handcart: a wooden tray of cut tofu under a half-folded cloth, a brass hand bell, steam"""
    c = Canvas(48, 40)
    c.shadow(24, 37, 20, 2)
    c.thick_line(38, 24, 46, 19, WOOD[1], 1); c.line(38, 23, 46, 18, WOOD[3])        # handle
    for x in (12, 32):
        c.ellipse(x, 31, 6, 6, TIRE, flat=True); c.ellipse(x, 31, 4, 4, [ALU[1]] * 4, flat=True)
        c.line(x - 3, 31, x + 3, 31, ALU[3]); c.line(x, 28, x, 34, ALU[3]); c.set(x, 31, TIRE[0])
    c.rect(4, 21, 39, 27, WOOD[2]); c.line(4, 21, 39, 21, WOOD[3]); c.line(4, 24, 39, 24, WOOD[1]); c.line(4, 27, 39, 27, WOOD[0])
    c.rect(8, 14, 30, 20, TOFU[2]); c.rect(8, 14, 30, 15, TOFU[3]); c.line(8, 20, 30, 20, TOFU[0])
    for x in (13, 19, 25):                                         # the cuts, one block already gone
        c.line(x, 14, x, 20, TOFU[0])
    c.rect(26, 14, 30, 17, WOOD[1])
    c.poly([(5, 13), (15, 12), (13, 18), (6, 20)], CLOTH, light_axis='x')            # cloth folded back
    c.line(6, 19, 12, 17, CLOTH[1]); c.line(8, 14, 8, 18, CLOTH[1])
    c.rect(34, 15, 37, 19, BRASS[2]); c.line(33, 20, 38, 20, BRASS[1]); c.line(34, 15, 34, 19, BRASS[3])   # bell
    c.rect(35, 11, 36, 14, WOOD[1])
    c.outline()
    for i, (x, y) in enumerate(((17, 10), (18, 9), (18, 8), (17, 7), (17, 6), (18, 5), (23, 11), (24, 10), (24, 9), (23, 8), (23, 7))):
        c.set(x, y, STEAM)
    return c


def broom():
    """a bush-clover yard broom, bristles down"""
    c = Canvas(14, 34)
    c.thick_line(7, 1, 7, 18, WOOD[2], 1); c.line(7, 1, 7, 18, WOOD[3])
    c.poly([(5, 17), (9, 17), (12, 32), (2, 32)], STRAW, light_axis='x')
    for x0, x1 in ((6, 3), (7, 6), (8, 9), (8, 11)):
        c.line(x0, 20, x1, 32, STRAW[1])
    c.rect(5, 18, 9, 19, WOOD[0])
    c.set(3, 32, (236, 242, 250, 255)); c.set(8, 32, (236, 242, 250, 255))
    c.outline()
    return c


def kettle():
    """a dented aluminium kettle, steaming, on the ground by the tap"""
    c = Canvas(22, 24)
    c.shadow(10, 22, 8, 1.5)
    c.ellipse(10, 17, 7, 5, ALU); c.rect(6, 11, 14, 12, ALU[2]); c.line(7, 10, 13, 10, ALU[3]); c.set(10, 9, INK)
    c.thick_line(16, 17, 19, 12, ALU[2], 1); c.set(20, 12, ALU[3])
    c.line(5, 10, 5, 7, ALU[0]); c.line(5, 7, 14, 6, ALU[0]); c.line(15, 7, 15, 10, ALU[0])
    c.set(7, 18, ALU[0]); c.set(8, 19, ALU[1])
    c.outline()
    for x, y in ((20, 9), (20, 8), (19, 7), (19, 6), (20, 5), (20, 4), (19, 2)):
        c.set(x, y, STEAM)
    return c


def candle(frame):
    """a stub of candle stuck to an upturned bowl"""
    c = Canvas(12, 18)
    c.rect(2, 14, 9, 15, ALU[3]); c.rect(1, 16, 10, 16, ALU[2]); c.line(3, 13, 8, 13, ALU[2])
    c.rect(5, 8, 7, 13, CLOTH[3]); c.line(7, 8, 7, 13, CLOTH[1]); c.set(4, 12, CLOTH[2]); c.set(4, 13, CLOTH[2])
    c.set(6, 7, INK)
    c.outline()
    hot, mid = (255, 246, 190, 255), (255, 188, 72, 255)
    tip = 6 if frame == 0 else 5
    c.set(6, 6, hot); c.set(6, 5, hot); c.set(5, 6, mid); c.set(7, 6, mid); c.set(6, 4, mid); c.set(tip, 3, mid)
    return c


def swept_lane():
    """the lane from the porch, out the gate and along the road: bare ground, broom arcs, snow pushed to both sides.
    448 x 138, covering world x 1..15, y -0.14..-4.45 (see SmallDayScenes.LaneAt)."""
    w, h = 448, 138
    rnd = seeded(41)
    pts = [(80, -4), (79, 34), (62, 56), (44, 72), (37, 90), (41, 106), (58, 116), (110, 119), (200, 117), (300, 121), (400, 118), (444, 119)]
    seg = list(zip(pts, pts[1:]))

    def near(x, y):
        best, along, total = 1e9, 0, 0
        for (ax, ay), (bx, by) in seg:
            dx, dy = bx - ax, by - ay
            ln = math.hypot(dx, dy)
            t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (ln * ln)))
            d = math.hypot(x - ax - dx * t, y - ay - dy * t)
            if d < best:
                best, along = d, total + ln * t
            total += ln
        return best, along

    ground = [(158, 150, 147, 255), (170, 162, 158, 255), (149, 141, 139, 255)]
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    px = im.load()
    wob = [rnd.random() for _ in range(200)]  # noise
    for y in range(h):
        for x in range(w):
            d, a = near(x, y)
            edge = 9 + wob[int(a / 6) % 200] * 2.5                    # an uneven edge: one broom stroke at a time
            if d < edge:
                s = a + 7 * (1 - (d / 10) ** 2) + wob[int(a / 40)] * 5    # broom strokes: broken, uneven, never a full arc
                n, arc = int(s // 9), s % 9
                side = d * (1 if (x * 3 + y) % 7 else 0.5)
                on = side < 3 + wob[(n * 7 + 90) % 200] * 6 and wob[(n * 3 + int(d / 2)) % 200] > 0.35
                px[x, y] = ground[1] if on and arc < 1.2 else ground[2] if on and arc < 2 else ground[0]
            elif d < edge + 1:
                px[x, y] = (150, 160, 182, 255)
            elif d < edge + 3.2 + wob[int(a / 5 + 60) % 200] * 1.8:
                px[x, y] = (246, 250, 255, 255) if d < edge + 3 else (214, 224, 238, 255)
    for _ in range(60):                                               # crumbs of snow the broom left
        x, y = rnd.randrange(w), rnd.randrange(h)
        if near(x, y)[0] < 7:
            px[x, y] = (232, 238, 246, 255)
    return im


def world_sprites():
    return {'tofu_man': tofu_man(), 'tofu_cart': tofu_cart(), 'yard_broom': broom(), 'kettle_out': kettle(),
            'candle_fire_0': candle(0), 'candle_fire_1': candle(1)}


def images():
    return {'swept_lane': swept_lane()}
