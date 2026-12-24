"""F-2b, summer neighbours: Hangyeol the young mail carrier, the red motorbike, and the things you do together
(the reservoir's sluice wheel, the stationery shop's old freezer, the weeds on the school road)."""
from pixel import Canvas, P, ramp
from haggle import PixelMap
from characters import W, H
import villagers as V

POST = ramp('#3a5f86', '#5f8db8', '#93bbdc', '#c8e0f0')         # the summer uniform shirt
VEST = ramp('#16233c', '#22365a', '#34507e', '#5474a4')
BAG = ramp('#4a2e18', '#74492a', '#a0703f', '#c89a62')
RED = ramp('#5c1212', '#94201c', '#cc3a2c', '#ee7458')
CONCRETE = ramp('#4a4a48', '#6e6e6a', '#96968e', '#bcbcb0')
RUST = ramp('#4a2414', '#77401f', '#a5632f', '#cc8e50')
WEED = ramp('#23481f', '#3a6e2a', '#62993a', '#a4c85e')


def hangyeol():
    """Tousled dark hair, a sky-blue uniform shirt, a navy vest with one red piping line,
    a leather mailbag worn across the body, gray trousers, white sneakers."""
    pal = dict(V.BASE)
    pal.update({'H': (44, 32, 32, 255), 'J': (70, 50, 46, 255), 'K': (108, 80, 68, 255),
                'd': POST[2], 'D': POST[1], 'u': POST[3], 'v': VEST[2], 'V': VEST[1], 'x': VEST[3],
                'R': RED[2], 'a': BAG[2], 'A': BAG[1], 'q': BAG[3], 'm': P['metal'][3],
                'g': (92, 98, 110, 255), 'G': (68, 72, 84, 255), 'n': (228, 228, 222, 255), 'N': (170, 172, 176, 255)})
    m = PixelMap(W, H)
    m.seg(2, 6, 9, 'J'); m.seg(3, 5, 9, 'J')
    for y in range(4, 7):
        m.seg(y, 4, 9, 'J')
    for (x, y) in ((8, 1), (12, 1), (4, 3), (13, 1), (16, 4)):              # a cowlick, not mirrored
        m.put(x, y, 'J')
    for y in range(7, 13):
        m.seg(y, 5, 9, 's')
    m.seg(7, 5, 6, 'J'); m.put(8, 7, 'J'); m.put(11, 7, 'J'); m.put(13, 7, 'J'); m.put(14, 7, 'J')   # uneven fringe
    m.seg(8, 4, 4, 'J'); m.seg(9, 4, 4, 's')
    m.seg(9, 7, 7, 'E')
    m.seg(11, 5, 5, 'r')
    m.seg(11, 9, 9, 'o')
    m.seg(12, 6, 9, 's'); m.seg(13, 8, 9, 'S')
    for y in range(13, 23):                                                 # shirt sleeves, vest over it
        m.seg(y, 2, 9, 'd')
    m.seg(13, 8, 9, 'S')
    for y in range(14, 23):
        m.seg(y, 4, 9, 'v')
    m.seg(14, 9, 9, 'd'); m.seg(15, 9, 9, 'x')
    m.seg(18, 4, 9, 'R')
    m.seg(13, 2, 2, '.')
    for y in range(18, 23):
        m.seg(y, 2, 3, 's')
    for y in range(23, 27):
        m.seg(y, 5, 8, 'g')
    m.seg(27, 4, 8, 'n'); m.seg(28, 4, 8, 'N')
    m.shade({'s': ('S', 'l'), 'd': ('D', 'u'), 'v': ('V', 'x'), 'J': ('H', 'K'), 'g': ('G', 'g')})
    for i in range(9):                                                      # the strap, shoulder to hip
        m.put(5 + i, 13 + i, 'A')
    for y in range(18, 23):                                                 # the bag on one hip
        for x in range(13, 19):
            m.put(x, y, 'a' if x < 18 else 'A')
    for x in range(13, 19):
        m.put(x, 18, 'q'); m.put(x, 20, 'A')
    m.put(15, 21, 'm')
    return V._frame(m, pal)


def folk_sprites():
    import k3
    out = {}
    for i, c in enumerate(V.stages(hangyeol())):
        out[f'hangyeol_{i}'] = c
    for i, c in enumerate(V.stages(k3.sit(hangyeol(), 24))):
        out[f'hangyeol_sit_{i}'] = c
    return out


def _wheel(c, cx, cy, r=5):
    c.ellipse(cx, cy, r, r, [(34, 32, 36, 255)] * 4, flat=True)
    c.ellipse(cx, cy, r - 2, r - 2, [P['metal'][1]] * 4, flat=True)
    c.rect(cx - 1, cy - 1, cx, cy, P['metal'][3])
    for (dx, dy) in ((-r + 2, 0), (r - 3, 0), (0, -r + 2), (0, r - 3)):
        c.set(cx + dx, cy + dy, P['metal'][2])


def postbike(on=False):
    """The mail carrier's small red motorbike in profile, a red box on the back, a white helmet on the seat.
    on: the box is open and letters are laid out on it."""
    c = Canvas(48, 36)
    c.shadow(23, 33, 20, 2)
    _wheel(c, 10, 28); _wheel(c, 37, 28)
    c.line(36, 27, 32, 12, P['metal'][2]); c.line(37, 27, 33, 12, P['metal'][1])       # fork
    c.poly([(13, 21), (28, 21), (32, 15), (35, 17), (31, 26), (14, 26)], RED, light_axis='y')   # leg shield and body
    c.rect(18, 24, 26, 29, P['metal'][1]); c.rect(19, 25, 22, 26, P['metal'][3]); c.rect(24, 25, 24, 28, P['metal'][0])   # engine
    c.line(9, 30, 19, 30, P['metal'][2])                                                 # exhaust
    c.rect(14, 18, 25, 20, (46, 40, 42, 255)); c.line(14, 18, 25, 18, (84, 74, 76, 255))    # seat
    c.rect(35, 21, 40, 22, RED[2]); c.set(41, 23, RED[1])                                  # front mudguard
    c.line(29, 11, 34, 10, (46, 40, 42, 255)); c.rect(34, 12, 36, 15, P['sun'][3]); c.set(34, 12, P['white'][3])  # bars, lamp
    c.line(29, 10, 28, 6, P['metal'][2]); c.rect(26, 4, 28, 6, P['glass'][2])              # mirror
    c.rect(1, 7, 14, 18, RED[2]); c.rect(1, 7, 14, 8, RED[3]); c.rect(13, 9, 14, 18, RED[1]); c.rect(1, 17, 14, 18, RED[1])   # the box
    c.rect(4, 11, 10, 15, P['white'][3]); c.line(4, 11, 7, 13, P['white'][1]); c.line(10, 11, 7, 13, P['white'][1])
    if on:
        c.rect(1, 3, 14, 5, RED[1]); c.rect(1, 3, 14, 3, RED[2])
        for (x, y, k) in ((2, 5, 3), (6, 4, 2), (10, 5, 3)):
            c.rect(x, y, x + 3, y + 2, P['white'][k]); c.set(x + 3, y, P['red'][2])
    else:
        c.ellipse(19, 14, 4.5, 4, P['white']); c.rect(20, 15, 23, 17, (60, 66, 80, 255))        # helmet, dark visor
        c.rect(17, 12, 18, 13, P['sun'][2])                                                     # the sunflower sticker
    c.outline()
    return c


def sluice(on=False):
    """A concrete post on the dam with a big rusted handwheel; on: the wheel has turned and water runs at its foot."""
    c = Canvas(36, 40)
    c.shadow(18, 37, 13, 2)
    c.rect(8, 30, 27, 36, CONCRETE[2]); c.rect(8, 30, 27, 30, CONCRETE[3]); c.rect(24, 31, 27, 36, CONCRETE[1])
    c.rect(14, 18, 21, 30, CONCRETE[2]); c.rect(14, 18, 15, 30, CONCRETE[3]); c.rect(20, 18, 21, 30, CONCRETE[1])
    for (x, y) in ((10, 33), (17, 34), (22, 32), (16, 25)):
        c.set(x, y, CONCRETE[1]); c.set(x + 1, y + 1, CONCRETE[1])
    r = RUST if not on else [RUST[0], RUST[1], P['metal'][2], P['metal'][3]]
    cx, cy, R = 18, 12, 11
    import math
    for a in range(0, 360, 4):
        x, y = cx + R * math.cos(math.radians(a)), cy + R * 0.92 * math.sin(math.radians(a))
        c.rect(round(x) - 1, round(y) - 1, round(x), round(y), r[3] if y < cy - 4 else r[2] if y < cy + 5 else r[1])
    for a in ((90, 210, 330) if not on else (30, 150, 270)):
        x, y = cx + (R - 1) * math.cos(math.radians(a)), cy + (R - 1) * 0.92 * math.sin(math.radians(a))
        c.line(cx, cy, round(x), round(y), r[2]); c.line(cx - 1, cy, round(x) - 1, round(y), r[1])
    c.rect(cx - 3, cy - 2, cx + 2, cy + 2, r[1]); c.rect(cx - 2, cy - 2, cx + 1, cy - 1, r[3])
    c.outline()
    if on:                                                                  # water spilling flat along the foot, no outline
        w = P['glass']
        c.rect(1, 37, 26, 38, w[1]); c.rect(4, 37, 20, 37, w[2])
        for x in (3, 8, 13, 19):
            c.rect(x, 37, x + 2, 37, P['white'][3])
    c.nosnow = True
    return c


def freezer(on=False):
    """A tin bucket and a rag for scrubbing the freezer in front of the stationery shop; on: suds and a wet floor."""
    c = Canvas(30, 24)
    c.shadow(12, 21, 9, 2)
    c.poly([(4, 8), (20, 8), (18, 21), (6, 21)], P['metal'], light_axis='x')
    c.ellipse(12, 8, 8, 2.4, P['metal'])
    c.ellipse(12, 8, 6, 1.6, [P['cloth'][3]] * 4, flat=True)
    c.line(4, 8, 7, 2, P['metal'][1]); c.line(7, 2, 17, 2, P['metal'][2]); c.line(17, 2, 20, 8, P['metal'][1])
    c.rect(17, 7, 23, 11, P['sun'][3]); c.rect(18, 12, 23, 15, P['sun'][2]); c.rect(20, 7, 20, 15, P['sun'][1])      # the rag over the rim
    if on:
        for (x, y, r) in ((8, 6, 2), (12, 5, 2.4), (15, 7, 1.8)):
            c.ellipse(x, y, r, r, P['white'])
    c.outline()
    c.nosnow = True
    return c


def weeds(on=False):
    """Waist-high weeds across the road; on: half of them cut and tied into bundles."""
    c = Canvas(64, 34)
    import random
    rng = random.Random(7)
    x0 = 30 if on else 3
    c.shadow((x0 + 61) // 2, 31, (61 - x0) // 2, 2)
    for i in range(46 if not on else 22):
        x = rng.randint(x0, 59); h = rng.randint(12, 27); lean = rng.randint(-5, 5)
        for k in range(h):
            t = k / h
            c.set(round(x + lean * t * t), 31 - k, WEED[1] if t < 0.35 else WEED[2] if t < 0.85 else WEED[3])
            if t < 0.5:
                c.set(round(x + lean * t * t) + 1, 31 - k, WEED[0] if t < 0.25 else WEED[1])
        if i % 6 == 0:                                                      # daisy fleabane, everywhere in a Korean summer
            tx, ty = round(x + lean), 31 - h
            c.set(tx - 1, ty, P['white'][3]); c.set(tx + 1, ty, P['white'][3]); c.set(tx, ty - 1, P['white'][3]); c.set(tx, ty, P['sun'][2])
    if on:
        for (x, y) in ((4, 27), (14, 29)):
            c.ellipse(x + 5, y, 6, 2.6, WEED); c.rect(x + 4, y - 2, x + 5, y + 2, P['straw'][2])
            c.line(x - 1, y - 2, x + 1, y - 1, WEED[3]); c.line(x + 10, y - 2, x + 12, y - 3, WEED[3])
    c.outline()
    c.nosnow = True
    return c


def world_sprites():
    out = {}
    for name, fn in (('postbike', postbike), ('sluice', sluice), ('freezer', freezer), ('weeds', weeds)):
        out[f'chore_{name}'] = fn(False)
        out[f'chore_{name}_on'] = fn(True)
    return out
