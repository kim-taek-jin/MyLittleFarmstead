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
    return {**spring_sprites(), 'tofu_man': tofu_man(), 'tofu_cart': tofu_cart(), 'yard_broom': broom(), 'kettle_out': kettle(),
            'candle_fire_0': candle(0), 'candle_fire_1': candle(1)}


def images():
    return {'swept_lane': swept_lane(), 'pop_steam': pop_steam()}


# ================================================================ spring
NAVY = ramp('#1c2436', '#2c3850', '#445472', '#66789a')
IRON = ramp('#1c1c22', '#303038', '#4c4c56', '#74747e')
RUBBER = ramp('#5a0c10', '#9a1a1e', '#c8302e', '#f0705e')
SUDS = (250, 252, 255, 255)
SUDS_D = (206, 222, 236, 255)
PEONY = ramp('#5c1022', '#96203a', '#c83c50', '#ec7c84')
LEAFY = (74, 122, 72, 255)
MUD = ramp('#4a3420', '#6e5032', '#94724a', '#b89868')
WING = (34, 40, 66, 255)
WING_L = (74, 88, 130, 255)
THROAT = (184, 72, 44, 255)
BELLY = (244, 240, 230, 255)


def pop_man():
    """a flat cap, a gray moustache, a towel round the neck, a navy vest over a checked shirt, sooty gloves"""
    pal = dict(V.BASE)
    pal.update({'c': (122, 104, 82, 255), 'C': (92, 76, 60, 255), 'i': (152, 132, 106, 255),
                'v': NAVY[2], 'N': NAVY[1], 'u': NAVY[3], 'q': (186, 96, 72, 255), 'Q': (146, 70, 54, 255),
                't': CLOTH[2], 'T': CLOTH[1], 'm': (176, 176, 180, 255), 'x': IRON[2],
                'g': (108, 98, 80, 255), 'G': (82, 74, 60, 255)})
    m = PixelMap(W, H)
    m.seg(3, 5, 9, 'c'); m.seg(4, 4, 9, 'c'); m.seg(5, 4, 9, 'c'); m.seg(6, 3, 9, 'C')
    for y in range(7, 14):
        m.seg(y, 5, 9, 's')
    m.seg(7, 4, 4, 'm'); m.seg(8, 4, 4, 'm')
    m.seg(9, 7, 7, 'E')
    m.seg(10, 5, 5, 'r')
    m.seg(11, 7, 9, 'm')
    m.seg(13, 7, 9, 'S')
    for y in range(14, 23):
        m.seg(y, 2, 3, 'q' if y % 2 else 'Q')
        m.seg(y, 4, 9, 'v')
    for y in range(14, 17):
        m.seg(y, 6, 9, 't')
    m.seg(16, 6, 7, 'T'); m.seg(17, 6, 6, 't'); m.seg(18, 6, 6, 't'); m.seg(19, 6, 6, 'T')
    m.seg(22, 1, 3, 'x')
    for y in range(23, 27):
        m.seg(y, 5, 8, 'g')
    m.seg(27, 4, 8, 'G'); m.seg(28, 4, 8, 'k')
    m.shade({'s': ('S', 'l'), 'v': ('N', 'u'), 'c': ('C', 'i'), 'g': ('G', 'g')})
    return V._frame(m, pal)


def pop_machine():
    """the grain cannon: a fat iron pot on a frame over a gas flame, a crank wheel, a gauge, and a long wire cage"""
    c = Canvas(56, 36)
    c.shadow(27, 34, 25, 2)
    for x in (6, 24):
        c.thick_line(x, 16, x - 2, 33, IRON[1], 1); c.thick_line(x, 16, x + 3, 33, IRON[1], 1)
    c.rect(9, 28, 21, 29, IRON[2])
    for x, h in ((10, 3), (13, 5), (16, 4), (19, 3)):                               # blue-orange flame
        c.line(x, 27, x, 27 - h, (255, 176, 66, 255)); c.set(x, 27, (96, 150, 232, 255)); c.set(x + 1, 27, (96, 150, 232, 255))
    c.ellipse(15, 14, 11, 8, IRON)                                                   # the pot, lying on its side
    c.rect(24, 10, 28, 18, IRON[2]); c.line(24, 10, 28, 10, IRON[3]); c.line(26, 10, 26, 18, IRON[0])   # the lid with its bolt
    c.line(9, 10, 19, 9, IRON[3]); c.set(11, 16, (128, 74, 48, 255)); c.set(12, 17, (128, 74, 48, 255)); c.set(18, 18, (128, 74, 48, 255))
    c.ellipse(3, 14, 3, 5, [IRON[1]] * 4, flat=True); c.ellipse(3, 14, 1, 3, [CLOTH[1]] * 4, flat=True); c.line(3, 10, 3, 18, IRON[3])   # crank wheel
    c.ellipse(14, 4, 2.6, 2.6, [CLOTH[3]] * 4, flat=True); c.set(14, 4, (200, 48, 40, 255)); c.set(15, 3, (200, 48, 40, 255)); c.line(14, 7, 14, 8, IRON[2])  # gauge
    for y in range(9, 27):                                                           # the wire cage that catches it all
        for x in range(30, 54):
            top = 9 + (x - 30) // 8
            if y >= top and (x - y) % 4 == 0 or y >= top and (x + y) % 4 == 0:
                c.set(x, y, ALU[1])
    c.line(30, 9, 53, 12, ALU[2]); c.line(30, 26, 53, 26, ALU[0]); c.line(30, 9, 30, 26, ALU[2]); c.line(53, 12, 53, 26, ALU[0])
    c.line(33, 27, 33, 33, IRON[1]); c.line(50, 27, 50, 33, IRON[1])
    c.outline()
    return c


def pop_steam():
    """the white cloud after the bang"""
    rnd = seeded(7)
    im = Image.new('RGBA', (112, 72), (0, 0, 0, 0))
    px = im.load()
    puffs = [(56 + rnd.uniform(-38, 38), 44 + rnd.uniform(-22, 16), rnd.uniform(9, 17)) for _ in range(16)] + [(56, 44, 22)]
    for y in range(72):
        for x in range(112):
            best, cx, cy, r = max((r - math.hypot(x - cx, (y - cy) * 1.15), cx, cy, r) for cx, cy, r in puffs)
            if best > 0:
                low = (y - cy) + (x - cx) * 0.4 - r * 0.5
                px[x, y] = (206, 212, 226, 240) if low > r * 0.2 else (230, 234, 242, 240) if low > 0 else (252, 252, 255, 245)
    return im


def popped():
    """what missed the cage"""
    c = Canvas(40, 10)
    rnd = seeded(12)
    for _ in range(26):
        x, y = rnd.randrange(1, 39), rnd.randrange(1, 9)
        c.set(x, y, (250, 246, 232, 255)); c.set(x + 1 if x < 38 else x, y, (222, 210, 184, 255))
    return c


def ears(who):
    """two hands pressed over the ears, arms up. Drawn over a standing person (32 x 32, same centre)."""
    src, hy, x0, sleeve = who
    c = Canvas(32, 32)
    skin, dark = V.BASE['s'], V.BASE['S']
    for side in (0, 1):
        fx = (lambda x: x) if side == 0 else (lambda x: 31 - x)
        for y in range(hy, hy + 4):
            c.set(fx(x0), y, skin); c.set(fx(x0 + 1), y, skin)
        c.set(fx(x0), hy + 3, dark)
        for i in range(5):                                       # forearm down to the elbow, out to the side
            c.set(fx(x0 - 1 - (1 if i > 1 else 0)), hy + 4 + i, sleeve); c.set(fx(x0 - (1 if i > 1 else 0)), hy + 4 + i, sleeve)
    c.outline()
    return c


def _quilt(c, x0, y0, x1, y1):
    """the red peony blanket every house had"""
    c.rect(x0, y0, x1, y1, PEONY[2])
    for i, (x, y) in enumerate(((x0 + 8, y0 + 7), (x0 + 24, y0 + 16), (x0 + 40, y0 + 7), (x0 + 8, y0 + 22), (x0 + 40, y0 + 22))):
        if x + 5 > x1 or y + 4 > y1:
            continue
        c.ellipse(x, y, 5, 4, [PEONY[3]] * 4, flat=True); c.ellipse(x, y, 3, 2, [(250, 196, 190, 255)] * 4, flat=True); c.set(x, y, (240, 200, 90, 255))
        for dx, dy in ((-7, 2), (-6, 3), (7, -2), (6, -3), (6, 3)):
            if x0 < x + dx < x1 and y0 < y + dy < y1:
                c.set(x + dx, y + dy, LEAFY); c.set(x + dx, y + dy - 1, LEAFY)
    c.rect(x0, y1 - 1, x1, y1, PEONY[1])


def quilt_line():
    c = Canvas(68, 50)
    c.shadow(34, 48, 28, 1.5)
    for x in (3, 64):
        c.thick_line(x, 4, x, 47, WOOD[2], 1); c.line(x, 4, x, 47, WOOD[3])
    c.line(3, 7, 64, 7, CLOTH[1])
    _quilt(c, 9, 7, 58, 38)
    for x in (20, 34, 47):                                        # soft folds
        for y in range(10, 38):
            if y % 5:
                c.set(x, y, PEONY[1])
    c.line(9, 7, 58, 7, PEONY[3])
    for x in (14, 31, 52):
        c.rect(x, 5, x + 1, 8, (232, 196, 84, 255))
    c.outline()
    for x, y in ((15, 41), (15, 44), (38, 42), (52, 41), (52, 45)):
        c.set(x, y, P['water'][3])
    return c


def tub_back():
    c = Canvas(60, 26)
    c.shadow(30, 23, 28, 2)
    c.ellipse(30, 11, 28, 8, [RUBBER[3]] * 4, flat=True); c.ellipse(30, 11, 26, 6.6, [RUBBER[1]] * 4, flat=True)
    c.ellipse(30, 12, 25, 5.5, [P['water'][2]] * 4, flat=True)
    c.ellipse(24, 12, 12, 3.4, [PEONY[2]] * 4, flat=True); c.ellipse(40, 13, 9, 2.6, [PEONY[1]] * 4, flat=True)
    c.set(20, 11, PEONY[3]); c.set(21, 11, PEONY[3]); c.set(27, 13, PEONY[3])
    c.outline()
    return c


def tub_front():
    c = Canvas(60, 26)
    for y in range(13, 24):                                       # a round rubber basin, lit from the left
        hw = 27.5 * math.sqrt(1 - ((y - 13) / 13) ** 2 * 0.62)
        for x in range(60):
            u = (x + 0.5 - 30) / hw
            if abs(u) <= 1:
                c.set(x, y, RUBBER[3] if -0.72 < u < -0.52 else RUBBER[2] if u < 0.45 else RUBBER[1])
    for x in range(8, 53):
        c.set(x, 18, RUBBER[1])
    rnd = seeded(5)
    for x in range(3, 57, 3):                                     # suds heaped along the front rim
        r = rnd.choice((2, 2, 3))
        c.ellipse(x + 1, 13 - rnd.randrange(2), r, r * 0.8, [SUDS] * 4, flat=True)
        c.set(x + 1, 14, SUDS_D); c.set(x + 2, 14, SUDS_D)
    c.outline()
    return c


def nest():
    c = Canvas(20, 11)
    c.poly([(2, 1), (17, 1), (14, 8), (5, 8)], MUD, light_axis='y')
    rnd = seeded(3)
    for _ in range(16):
        x, y = rnd.randrange(4, 16), rnd.randrange(2, 8)
        c.set(x, y, MUD[rnd.choice((0, 3))])
    c.set(3, 3, STRAW[3]); c.set(16, 4, STRAW[3]); c.set(6, 8, STRAW[2]); c.set(12, 9, STRAW[2])
    c.outline()
    return c


def nest_board():
    c = Canvas(24, 5)
    c.rect(1, 1, 22, 3, WOOD[2]); c.line(1, 1, 22, 1, WOOD[3]); c.line(1, 3, 22, 3, WOOD[1])
    c.set(4, 2, IRON[3]); c.set(19, 2, IRON[3])
    c.outline()
    return c


def swallow(f):
    """side view, facing right: wings up / wings down / perched"""
    c = Canvas(18, 14)
    c.line(5, 7, 11, 7, WING); c.line(6, 6, 12, 6, WING); c.line(6, 8, 10, 8, BELLY); c.set(11, 7, BELLY)
    c.set(12, 7, THROAT); c.set(13, 6, WING); c.set(12, 5, WING); c.set(14, 7, INK)
    c.line(4, 7, 0, 5, WING); c.line(4, 8, 0, 9, WING)             # forked tail
    if f == 0:
        c.line(8, 5, 5, 0, WING); c.line(9, 5, 6, 1, WING); c.line(10, 5, 7, 2, WING_L)
    elif f == 1:
        c.line(8, 8, 4, 12, WING); c.line(9, 8, 5, 12, WING); c.line(9, 7, 6, 10, WING_L)
    else:
        c.line(4, 7, 9, 6, WING_L); c.line(3, 8, 7, 8, WING); c.set(9, 9, INK); c.set(10, 9, INK)
    return c


def barber_cloth():
    """a wrapping cloth tied at the neck of somebody sitting down, with gray snippets on it and around the stool"""
    c = Canvas(32, 17)
    c.poly([(11, 1), (20, 1), (26, 12), (5, 12)], ramp('#8a6a9a', '#b492c0', '#d6bce0', '#efe0f4'), light_axis='x')
    for x0, x1 in ((13, 10), (16, 16), (18, 21)):
        c.line(x0, 4, x1, 11, (180, 146, 192, 255))
    c.rect(14, 1, 17, 2, (138, 106, 154, 255))
    c.outline()
    for x, y in ((9, 9), (12, 5), (20, 7), (18, 10), (2, 14), (6, 15), (24, 14), (28, 15), (15, 15), (21, 15)):
        c.set(x, y, (120, 120, 128, 255)); c.set(x + 1, y, (168, 168, 176, 255))
    return c


def spring_sprites():
    out = {'pop_man': pop_man(), 'pop_machine': pop_machine(), 'popped_rice': popped(), 'quilt_line': quilt_line(),
           'quilt_tub_back': tub_back(), 'quilt_tub_front': tub_front(), 'swallow_nest': nest(), 'nest_board': nest_board(),
           'barber_cloth': barber_cloth()}
    for f in range(3):
        out[f'swallow_{f}'] = swallow(f)
    who = {'rosa': (None, 9, 7, P['paper'][3]), 'mina': (None, 13, 8, V.SUNNY[2]), 'player': (None, 9, 8, (196, 164, 116, 255))}
    for name, w in who.items():
        if name == 'player':
            out['ears_player'] = ears(w)
        else:
            for i, c in enumerate(V.stages(ears(w))):
                out[f'ears_{name}_{i}'] = c
    return out
