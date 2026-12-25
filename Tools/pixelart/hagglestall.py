"""Haggle screen: the old farmer behind his market-day stall, under the green tarp.

Half-resolution scene (287 x 161) scaled 2x as a whole, like the other close-ups.
The lower middle is kept calm because the price bar sits there; the upper right too (his words).
No plants or weather in the background, so the same picture fits every season.
  scene('')      waiting for your price
  scene('good')  a deal
  scene('no')    no deal
"""
from pixel import Canvas, P, darken_c, ramp
from haggle import PixelMap, OUTLINE, mixc

TARP = ramp('#17401d', '#26702c', '#3a9a3e', '#7ccb74')
BASIN = ramp('#5c1512', '#97241d', '#c93c2e', '#ec7a62')
MAT = ramp('#5d4a34', '#84694a', '#a98a62', '#c9ad82')
RAMIE = ramp('#8f8f98', '#c3c3c6', '#ebe9e2', '#ffffff')
FACE = ramp('#6b3a2a', '#a8664a', '#cf9068', '#e8b48a')
BEARD = ramp('#7d828e', '#b3b8c0', '#dfe2e4', '#ffffff')
STRAW = ramp('#6e4c1c', '#a97c30', '#d6ad54', '#f0d68c')


def stamp(c, k, x, y):
    for yy in range(k.h):
        for xx in range(k.w):
            p = k.get(xx, yy)
            if p is not None:
                c.set(x + xx, y + yy, p)


def farmer(mood):
    """64 x 74 bust: straw hat, white beard, white ramie jacket. Head slightly left of the body axis."""
    W = 64
    m = PixelMap(W, 74)
    # jacket first, so the beard lies over it
    for y, x0 in [(43, 19), (44, 14), (45, 11), (46, 9), (47, 7), (48, 6), (49, 5), (50, 4)]:
        m.seg(y, x0, 31, 'j')
    for y in range(51, 74):
        m.seg(y, 3 if y < 60 else 2, 31, 'j')
    for y in range(37, 46):                                   # neck
        m.seg(y, 25, 31, 'S')
    # face
    for y in range(18, 33):
        m.seg(y, 18, 31, 's')
    for y, x0 in [(33, 19), (34, 19), (35, 20), (36, 21), (37, 23)]:
        m.seg(y, x0, 31, 's')
    for y in range(22, 29):                                   # ears
        m.seg(y, 15 if 22 < y < 28 else 16, 17, 's')
    # crown and brim of the hat
    for y, x0 in enumerate([24, 21, 20, 19, 18, 18, 17, 17, 17]):
        m.seg(y + 1, x0, 31, 'y')
    m.seg(10, 17, 31, 'k'); m.seg(11, 17, 31, 'k'); m.seg(12, 16, 31, 'k')
    for y, x0 in [(13, 9), (14, 5), (15, 3), (16, 4), (17, 8)]:
        m.seg(y, x0, 31, 'y')
    m.shade({'s': ('S', 'l'), 'j': ('J', 'i'), 'y': ('Y', 'h')})
    m.seg(18, 18, 31, 'S'); m.seg(19, 18, 31, 'S')            # shade under the brim
    for y in range(2, 10):                                    # straw weave
        for x in range(18, 46):
            if m.get(x, y) == 'y' and (x + y * 2) % 5 == 0:
                m.put(x, y, 'Y')
    for x in range(6, 58):
        if m.get(x, 15) in 'yh' and x % 4 == 0:
            m.put(x, 15, 'Y')
        if m.get(x, 14) == 'y' and x % 4 == 2:
            m.put(x, 14, 'h')
    m.seg(17, 9, 31, 'Y')
    # white hair at the temples
    for y in range(18, 25):
        m.seg(y, 18, 18 if y > 21 else 19, 'B')
    m.seg(25, 17, 17, 'S')
    # cheeks, nose
    m.seg(29, 20, 22, 'r'); m.seg(30, 21, 22, 'r')
    for y in range(25, 30):
        m.put(33, y, 'S')
    for x in range(30, 35):
        m.put(x, 30, 'n' if x in (30, 34) else 'S')
    m.put(31, 28, 'l'); m.put(31, 29, 'l'); m.put(32, 29, 'l')
    # wrinkles by the eyes
    for x, y in ((20, 24), (20, 26), (43, 24), (43, 26)):
        m.put(x, y, 'S')
    # moustache and beard
    for y, x0, x1 in [(31, 25, 30), (32, 23, 31), (33, 22, 31)]:
        m.seg(y, x0, x1, 'b')
    for y in range(34, 39):
        m.seg(y, 20 + (y - 34) // 2, 24, 'b')
    for y, x0 in [(37, 22), (38, 22), (39, 23), (40, 23), (41, 24), (42, 24), (43, 25), (44, 26), (45, 27), (46, 28), (47, 29), (48, 30), (49, 31)]:
        m.seg(y, x0, 31, 'b')
    for y in range(34, 37):
        m.seg(y, 25, 31, 's')
    m.shade({'b': ('B', 'v')})
    for x, y0, y1 in ((27, 40, 44), (30, 41, 47), (34, 40, 45), (37, 40, 43)):   # strands
        for y in range(y0, y1):
            m.put(x, y, 'B')
    # ---- the mood: brows, eyes, mouth
    if mood == 'good':
        m.seg(20, 21, 27, 'b'); m.seg(21, 20, 22, 'b')
        for e in (0, 16):
            for x, y in ((22, 25), (23, 24), (24, 23), (25, 23), (26, 24), (27, 25)):
                m.put(x + e - (1 if e else 0), y, 'E')
        m.seg(34, 26, 31, 'o'); m.seg(35, 27, 31, 'o'); m.seg(36, 29, 31, 'p')
        m.seg(34, 28, 31, 'v')
    elif mood == 'no':
        m.seg(22, 26, 28, 'b'); m.seg(21, 22, 27, 'b'); m.seg(20, 21, 24, 'b')
        m.seg(24, 23, 26, 'E'); m.seg(25, 24, 25, 'E')
        m.seg(35, 28, 31, 'n'); m.seg(36, 26, 28, 'n'); m.seg(34, 25, 31, 'S')
    else:                                                     # one brow up: well, how much?
        for x in range(21, 28):
            m.put(x, 21, 'b')
        for x in range(20, 24):
            m.put(x, 22, 'b')
        for x in range(36, 43):
            m.put(x, 19, 'b')
        for x in range(40, 44):
            m.put(x, 20, 'b')
        m.seg(24, 24, 25, 'E'); m.seg(25, 24, 25, 'E')
        m.put(24, 24, 'v'); m.put(38, 24, 'v')
        m.seg(23, 23, 26, 'S')
        m.seg(35, 28, 31, 'n'); m.put(36, 34, 'n')
    # collar: left over right, white strip, and the tie
    for i in range(16):
        for d, ch in ((0, 'J'), (1, 'i'), (2, 'i'), (3, 'J')):
            for x, side in ((21 + i + d, 0), (42 - i - d, 1)):
                y = 46 + i
                if m.get(x, y) in 'jJi' and not (side and x < 38):
                    m.put(x, y, ch)
    for y in range(60, 63):
        for x in range(36, 42):
            m.put(x, y, 'i' if y < 62 else 'J')
    for y in range(62, 74):
        for x in (38, 39, 40):
            m.put(x + (y - 62) // 6, y, 'J' if x == 40 else 'i')
    for y in range(63, 70):
        for x in (35, 36):
            m.put(x - (y - 63) // 4, y, 'J' if x == 36 else 'i')
    # sleeve folds
    for x0, y0, n in ((9, 56, 9), (12, 62, 7), (54, 57, 8), (51, 63, 6)):
        for i in range(n):
            m.put(x0 + (i // 4 if x0 < 32 else -(i // 4)), y0 + i, 'J')
    return m.canvas({
        's': FACE[2], 'S': FACE[1], 'l': FACE[3], 'n': FACE[0], 'r': (206, 116, 88, 255),
        'b': BEARD[2], 'B': BEARD[1], 'v': BEARD[3], 'E': OUTLINE, 'o': (96, 40, 34, 255), 'p': P['red'][3],
        'j': RAMIE[2], 'J': RAMIE[1], 'i': RAMIE[3],
        'y': STRAW[2], 'Y': STRAW[1], 'h': STRAW[3], 'k': (74, 54, 44, 255)})


# ---------------------------------------------------------------- goods
def basin(w, h, r=BASIN):
    """A round tub seen from slightly above. Returns the canvas and the y of its rim."""
    k = Canvas(w + 2, h + 14)
    cx, rim, rx = (w + 1) / 2, 13, w / 2 - 1
    for y in range(rim, rim + h):
        t = (y - rim) / h
        half = rx - 1 - t * 4
        for x in range(k.w):
            if abs(x - cx) <= half - (2 if y == rim + h - 1 else 0):
                u = (x - cx) / half
                k.set(x, y, r[3] if -0.82 < u < -0.66 else r[2] if u < 0.35 else r[1] if u < 0.85 else r[0])
    for x in range(k.w):
        if abs(x - cx) <= rx:
            k.set(x, rim - 1, r[3]); k.set(x, rim, r[2]); k.set(x, rim + 1, r[0])
    return k, rim


def heap(k, rim, spots, draw):
    for x, y in spots:
        draw(k, x, rim + y)


def potato(k, x, y):
    t = P['tan']
    k.rect(x - 3, y - 2, x + 3, y + 1, t[2]); k.rect(x - 2, y - 3, x + 2, y + 2, t[2])
    k.line(x - 2, y - 3, x + 1, y - 3, t[3]); k.line(x - 3, y - 2, x - 3, y - 1, t[3])
    k.line(x - 1, y + 2, x + 2, y + 2, t[1]); k.line(x + 3, y - 1, x + 3, y + 1, t[1])
    k.set(x + 1, y - 1, t[1]); k.set(x - 1, y + 1, t[0])


def onion(k, x, y):
    o = ramp('#7a3c14', '#b4682a', '#dc9a4c', '#f4cc8c')
    k.rect(x - 3, y - 1, x + 3, y + 1, o[2]); k.rect(x - 2, y - 2, x + 2, y + 2, o[2])
    k.line(x - 2, y - 2, x - 2, y + 1, o[3]); k.line(x + 1, y - 2, x + 2, y + 1, o[1]); k.line(x + 3, y, x + 3, y + 1, o[1])
    k.set(x, y - 3, o[1]); k.set(x + 1, y - 4, o[0])


def pepper(k, x, y):
    r = P['red']
    k.line(x - 3, y, x + 2, y - 1, r[2]); k.line(x - 2, y + 1, x + 1, y, r[1]); k.set(x - 2, y - 1, r[3])
    k.set(x + 3, y - 2, P['leaf2'][1])


def cabbage():
    k = Canvas(26, 22)
    g, w = P['leaf'], ramp('#8aa86a', '#bcd08a', '#e4ecbc', '#fbfbe8')
    for y in range(2, 20):                                    # outer leaves
        half = [4, 6, 8, 9, 10, 11, 11, 11, 11, 11, 11, 10, 10, 9, 9, 8, 7, 5][y - 2]
        for x in range(13 - half, 13 + half):
            k.set(x, y, g[2] if x < 13 + half - 4 else g[1])
    for y in range(5, 20):                                    # pale heart and ribs
        half = [2, 4, 5, 6, 6, 7, 7, 7, 7, 6, 6, 6, 5, 5, 4][y - 5]
        for x in range(13 - half, 13 + half):
            k.set(x, y, w[2] if x < 13 + half - 3 else w[1])
    for x0, x1 in ((13, 13), (9, 8), (17, 18)):
        k.line(x0, 8, x1, 18, w[3])
    for x, y in ((5, 8), (4, 11), (6, 5), (20, 7), (21, 11), (19, 4), (10, 3), (15, 3)):
        k.set(x, y, g[3])
    k.outline(color=OUTLINE)
    return k


def carrots():
    k = Canvas(34, 20)
    o, g = P['orange'], P['leaf']
    for i, (x, y) in enumerate(((5, 14), (6, 10), (9, 7), (4, 17))):
        for j in range(17):
            half = 2 if j < 9 else 1 if j < 14 else 0
            xx = x + 17 - j
            for d in range(-half, half + 1):
                k.set(xx, y + d - i % 2, o[3] if d == -half and half else o[1] if d == half and half else o[2])
            if j in (3, 7, 11):
                k.set(xx, y - i % 2, o[1])
    for x, y0, y1 in ((23, 14, 9), (23, 12, 5), (23, 10, 3), (23, 15, 14), (23, 16, 17)):
        k.line(x, y0, x + 8, y1, g[2]); k.line(x + 2, y0 + 1, x + 8, y1 + 2, g[1])
    k.rect(22, 8, 23, 17, P['cloth'][2])                      # tied with a blue string
    k.outline(color=OUTLINE)
    return k


def dial_scale():
    """The flat-topped dial scale every market stall has."""
    k = Canvas(30, 36)
    t = ramp('#1d4b46', '#2f7469', '#4d9c8c', '#8accb8')
    s = P['metal']
    k.rect(2, 3, 27, 5, s[2]); k.line(2, 3, 27, 3, s[3]); k.line(3, 6, 26, 6, s[1])
    k.rect(12, 7, 17, 9, s[1])
    for y in range(10, 34):
        x0, x1 = 5 - (y > 28), 24 + (y > 28)
        for x in range(x0, x1 + 1):
            k.set(x, y, t[3] if x == x0 else t[1] if x > x1 - 3 else t[2])
    k.line(4, 33, 25, 33, t[0])
    for y in range(12, 28):
        for x in range(7, 23):
            d = (x - 14.5) ** 2 + (y - 19.5) ** 2
            if d <= 56:
                k.set(x, y, P['white'][3] if d <= 42 else s[1])
    for x, y in ((14, 14), (19, 17), (19, 22), (14, 25), (9, 22), (9, 17)):
        k.set(x, y, OUTLINE)
    k.line(14, 20, 18, 16, P['red'][2]); k.set(14, 20, OUTLINE)
    k.outline(color=OUTLINE)
    return k


def price_card(marks):
    """Torn cardboard with a price in marker (strokes, not letters)."""
    k = Canvas(20, 14)
    c = ramp('#7a5630', '#a67c4a', '#c89c66', '#dcb88a')
    k.rect(1, 1, 18, 12, c[2]); k.line(1, 1, 18, 1, c[3]); k.line(18, 2, 18, 12, c[1]); k.line(2, 12, 18, 12, c[1])
    k.set(18, 1, None); k.px[1][18] = None; k.px[12][1] = None
    ink = (52, 40, 44, 255)
    for x0, y0, x1, y1 in marks:
        k.line(x0, y0, x1, y1, ink)
    k.outline(color=OUTLINE)
    return k


def paper_cup():
    k = Canvas(11, 13)
    for y in range(2, 12):
        i = (y - 2) // 5
        for x in range(1 + i, 9 - i):
            k.set(x, y, P['white'][3] if x < 4 else P['white'][2] if x < 7 else P['white'][1])
    k.line(1, 2, 8, 2, (112, 70, 44, 255))
    for x, y in ((3, 7), (5, 7), (4, 6), (4, 8)):
        k.set(x, y, P['red'][2])
    k.outline(color=OUTLINE)
    return k


# ---------------------------------------------------------------- the lane behind
def lane(c, W):
    sky = ramp('#b9cdd2', '#c9d9d9', '#d9e4de', '#e8ece0')
    for y in range(0, 60):
        for x in range(W):
            c.set(x, y, sky[min(3, y // 13)])
    # far ridge, hazy
    pts = [(0, 40), (24, 34), (52, 38), (84, 29), (118, 36), (150, 31), (184, 39), (214, 33), (246, 37), (287, 30)]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        for x in range(x0, x1):
            top = round(y0 + (y1 - y0) * (x - x0) / (x1 - x0))
            for y in range(top, 74):
                c.set(x, y, (150, 168, 172, 255) if y < top + 6 else (160, 176, 176, 255))
    # packed-earth lane
    for y in range(74, 110):
        for x in range(W):
            c.set(x, y, (178, 154, 118, 255) if y > 78 else (164, 140, 106, 255))
    for x, y in ((8, 84), (31, 90), (142, 82), (166, 88), (189, 80), (252, 90), (277, 83), (206, 90), (160, 80)):
        c.line(x, y, x + 3, y, (160, 136, 102, 255))
    # the shop row: old tile roof, plaster, a wooden sliding door
    haze = lambda q: mixc(q, sky[1], 0.22)
    roof = [haze(q) for q in ramp('#3e444e', '#565e6a', '#707a86', '#8c96a0')]
    wall = [haze(q) for q in ramp('#8c7c66', '#c2b294', '#dccdae', '#ece0c6')]
    wood = [haze(q) for q in P['wood']]
    for y in range(26, 42):
        for x in range(0, 150 - (41 - y) // 2):
            q = roof[2]
            if x % 6 == 0:
                q = roof[0]
            elif x % 6 == 1:
                q = roof[3]
            elif (y + (x // 6) % 2 * 2) % 5 == 0:
                q = roof[1]
            c.set(x, y, q)
    c.rect(0, 24, 141, 25, roof[1]); c.line(0, 24, 141, 24, roof[3])
    c.rect(0, 42, 149, 43, roof[0])
    for y in range(44, 76):
        for x in range(0, 143):
            c.set(x, y, wall[1] if y < 46 else wall[2] if y < 70 else wall[1])
    for x in (0, 46, 100, 141):
        c.rect(x, 44, x + 1, 75, wood[1])
    for x0 in (4, 24, 104, 122):                              # paper-and-lattice doors
        c.rect(x0, 48, x0 + 17, 74, wood[1])
        c.rect(x0 + 2, 50, x0 + 15, 66, wall[3])
        for x in range(x0 + 5, x0 + 15, 4):
            c.line(x, 50, x, 66, wood[2])
        for y in (54, 60):
            c.line(x0 + 2, y, x0 + 15, y, wood[2])
    # another stall further down: blue tarp, bundles
    blue = [haze(q) for q in ramp('#1c3c72', '#2c5ca4', '#4a84cc', '#86b4e6')]
    for y in range(46, 58):
        i = (57 - y) // 3
        for x in range(176 + i, 256 - i):
            c.set(x, y, blue[3] if y < 48 else blue[2] if y < 54 else blue[1])
    for x in range(176, 256):
        if x % 8 < 5:
            c.set(x, 58, blue[1])
    for x in (180, 250):
        c.rect(x, 58, x + 1, 82, haze(P['metal'][2]))
    c.rect(184, 70, 247, 73, wood[3]); c.rect(184, 74, 247, 82, wood[2]); c.line(184, 70, 247, 70, haze(P['woodlight'][3]))
    for x, col in ((188, P['jam']), (200, P['cloth']), (212, P['yellow']), (224, P['shirt']), (236, P['leaf2'])):
        c.rect(x, 64, x + 8, 69, haze(col[2])); c.line(x, 64, x + 8, 64, haze(col[3])); c.line(x, 67, x + 8, 67, haze(col[1]))


def canopy(c, W):
    """The tarp overhead: seen from below, sagging between the poles, rope through the eyelets."""
    for x in range(W):
        sag = round(3.5 * (1 - ((x - 143) / 143) ** 2))
        edge = 13 + sag + (1 if (x // 9) % 2 else 0)
        for y in range(0, edge + 1):
            q = TARP[1]
            if (x + y // 3) % 48 < 2:                         # welded seams
                q = TARP[0]
            elif (x + y // 3) % 48 < 4:
                q = TARP[2]
            if y >= edge - 4:                                 # the hem catches the light
                q = TARP[2] if y > edge - 4 else TARP[3]
            if y == edge:
                q = TARP[0]
            c.set(x, y, q)
        if x % 24 == 12:
            c.rect(x - 1, edge - 3, x, edge - 2, P['metal'][3]); c.set(x, edge - 2, P['metal'][0])
    for x0 in (10, 272):
        for y in range(12, 112):
            for d, q in enumerate((P['metal'][0], P['metal'][3], P['metal'][2], P['metal'][1], P['metal'][0])):
                c.set(x0 + d, y, q)
        for y in (18, 20, 22):
            c.line(x0 - 1, y, x0 + 5, y + 1, P['straw'][2]); c.set(x0 + 5, y + 2, P['straw'][0])


def garlic(c, x, y0):
    k = Canvas(15, 44)
    for i in range(4):
        k.line(7, i * 2, 7, i * 2 + 2, P['straw'][1])
    for i, (dx, y) in enumerate(((3, 9), (8, 11), (3, 16), (8, 18), (3, 23), (8, 25), (5, 31))):
        w = P['white']
        k.rect(dx, y, dx + 4, y + 3, w[2]); k.rect(dx + 1, y - 1, dx + 3, y + 4, w[2])
        k.line(dx + 1, y - 1, dx + 1, y + 3, w[3]); k.line(dx + 4, y + 1, dx + 4, y + 3, w[1]); k.set(dx + 3, y + 1, (206, 176, 196, 255))
        k.set(dx + 2, y - 2, P['straw'][1])
    k.outline(color=OUTLINE)
    stamp(c, k, x - 7, y0)


def table(c, W, top):
    for y in range(top, 161):
        for x in range(W):
            if y < top + 60:                                  # straw mat over the boards
                row, col = (y - top) // 3, (x + ((y - top) // 3) * 5) // 10
                q = MAT[2] if (row + col) % 2 else MAT[3]
                if (y - top) % 3 == 2:
                    q = MAT[1] if (row + col) % 2 else MAT[2]
                if y == top:
                    q = MAT[3]
            elif y < top + 63:
                q = (60, 78, 122, 255) if y < top + 62 else (40, 54, 90, 255)     # cloth binding
            else:
                b = (y - top - 63) // 12
                q = P['wood'][2]
                f = (y - top - 63) % 12
                if f == 0:
                    q = P['wood'][3]
                elif f >= 10:
                    q = P['wood'][0]
                elif (x * 3 + b * 41) % 67 < 12 and f in (4, 7):
                    q = P['wood'][1]
            c.set(x, y, q)


def ground_shadow(c, x0, x1, y):
    for x in range(x0, x1 + 1):
        for d in range(2):
            p = c.get(x + d * 2, y + d)
            if p is not None:
                c.set(x + d * 2, y + d, darken_c(p, 0.3))


def scene(mood=''):
    W, H, top = 287, 161, 90
    c = Canvas(W, H)
    lane(c, W)
    canopy(c, W)
    garlic(c, 262, 16)
    man = farmer(mood)
    stamp(c, man, 66, top - man.h + 6)
    table(c, W, top)

    def put(k, x, bottom):
        ground_shadow(c, x + 3, x + k.w - 2, bottom - 1)
        stamp(c, k, x, bottom - k.h)

    k, rim = basin(46, 14)
    heap(k, rim, ((9, -2), (17, -3), (25, -3), (33, -2), (39, -1), (13, -7), (21, -8), (30, -7), (25, -11)), potato)
    for x in range(3, 45):
        k.set(x, rim, BASIN[3]); k.set(x, rim + 1, BASIN[1])
    k.outline(color=OUTLINE); put(k, 14, 122)
    k, rim = basin(36, 11, ramp('#1c3f78', '#2c62ac', '#4c8cd4', '#94c0ee'))
    heap(k, rim, ((8, -2), (16, -3), (24, -3), (30, -2), (12, -6), (20, -7), (16, -10)), onion)
    for x in range(3, 35):
        k.set(x, rim, (148, 192, 238, 255)); k.set(x, rim + 1, (44, 98, 172, 255))
    k.outline(color=OUTLINE); put(k, 133, 116)
    cab = cabbage()
    put(cab, 176, 110); put(cab, 197, 112); put(cab, 186, 119)
    k, rim = basin(38, 7, ramp('#6a4a1c', '#a07a34', '#ccaa58', '#ecd494'))
    heap(k, rim, ((8, -1), (15, -2), (22, -1), (29, -2), (32, 0), (11, -4), (19, -5), (26, -4), (22, -7), (15, -7)), pepper)
    for x in range(3, 37):
        k.set(x, rim, (236, 212, 148, 255))
    k.outline(color=OUTLINE); put(k, 16, 146)
    put(carrots(), 224, 146)
    put(dial_scale(), 234, 118)
    put(paper_cup(), 117, 108)
    stamp(c, price_card([(6, 4, 6, 9), (10, 4, 10, 9), (13, 4, 13, 9), (10, 4, 13, 4), (10, 9, 13, 9)]), 28, 106)
    stamp(c, price_card([(4, 4, 7, 4), (7, 4, 7, 6), (4, 6, 7, 6), (4, 6, 4, 9), (4, 9, 7, 9), (10, 4, 10, 9), (13, 4, 13, 9), (10, 4, 13, 4), (10, 9, 13, 9)]), 204, 102)
    return c.image().resize((W * 2, H * 2), 0).crop((0, 0, 574, 321))
