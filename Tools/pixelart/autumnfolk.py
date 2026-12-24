"""F-3b, the neighbours' last stories: the old man's bench in the orchard, the mill's rice-cake machine, Mina's oak sprout,
the "closed today" sign, the send-off at the bus stop, the school bell, and the sign Dongsu's daughter painted.
chore_X / chore_X_on while the work is going on, kept_X for what stays behind."""
import random
from pixel import Canvas, P, ramp

WOOD = ramp('#4a2e1a', '#74492a', '#a06c40', '#c8965e')
OLDWOOD = ramp('#4a4238', '#6c6252', '#8e836e', '#b2a68e')
VINE = ramp('#34481e', '#4e6a2a', '#76923c', '#a8b85a')
LEAFS = [ramp('#7a2a16', '#a8401e', '#d0662c', '#eca050'), ramp('#7a5414', '#ac7c20', '#dcac3c', '#f4d878'), ramp('#54381e', '#7c5630', '#a47c48', '#ccaa74')]
BRONZE = ramp('#3e3420', '#6a5a30', '#9c8644', '#d2bc74')
IRON = P['metal']
SACK = ramp('#8a7858', '#b4a27c', '#d8c8a2', '#f0e6ca')
RICE = ramp('#bcb4a4', '#dcd6c8', '#f2eee4', '#fdfcf8')
RUBBER = ramp('#5e1414', '#92221e', '#c23a30', '#e06a58')
INK = (44, 38, 40, 255)
PAPER = ramp('#b8aa8c', '#dccfb2', '#f2e8d0', '#fcf6e6')
CASE = ramp('#22304a', '#34486c', '#506a94', '#7c96bc')
BUNDLE = ramp('#6e2440', '#9c3a5c', '#c65c80', '#e694ae')


def _leaf(c, x, y, k):
    pal = LEAFS[k % 3]
    c.rect(x, y, x + 2, y + 1, pal[2]); c.set(x + 1, y, pal[3]); c.set(x + 2, y + 1, pal[1])


def _bench(c, x0, y, w, pal, broken=False):
    """A low seat for two, seen a little from above."""
    x1 = x0 + w
    for lx in (x0 + 4, x1 - 7):
        if broken and lx > x0 + 4:
            continue
        c.rect(lx, y + 8, lx + 3, y + 18, pal[1]); c.rect(lx, y + 8, lx, y + 18, pal[2]); c.rect(lx + 3, y + 8, lx + 3, y + 18, pal[0])
    for i in range(3):                                                  # three planks
        yy = y + i * 3
        for x in range(x0, x1 + 1):
            d = round((x - x0) / w * 5) if broken else 0
            c.rect(x, yy + d, x, yy + 1 + d, pal[3] if i == 0 else pal[2]); c.set(x, yy + 2 + d, pal[1])
    for x in range(x0, x1 + 1):
        d = round((x - x0) / w * 5) if broken else 0
        c.rect(x, y + 9 + d, x, y + 10 + d, pal[0])


def orchard(on=False):
    c = Canvas(56, 40)
    c.shadow(28, 36, 24, 2)
    _bench(c, 6, 15, 43, OLDWOOD, broken=True)
    if on:
        for (x, y, k) in ((4, 34, 2), (14, 36, 0), (36, 36, 1), (48, 34, 0)):
            _leaf(c, x, y, k)
        c.ellipse(46, 33, 4, 2.6, P['stone'])                              # the stone she wedges it with
    else:
        rng = random.Random(5)
        for i in range(34):                                              # bindweed and dry grass, all over it
            x = rng.randint(3, 51); y = rng.randint(14, 34); h = rng.randint(4, 11); lean = rng.randint(-3, 3)
            c.line(x, y, x + lean, y - h, VINE[1 + i % 2])
            if i % 2:
                c.rect(x + lean - 1, y - h, x + lean + 1, y - h + 1, VINE[2]); c.set(x + lean, y - h, VINE[3])
            if i % 5 == 0:
                _leaf(c, x - 1, y - 2, i)
    c.outline(); c.nosnow = True
    return c


def kept_orchard():
    c = Canvas(56, 40)
    c.shadow(28, 36, 24, 2)
    _bench(c, 6, 16, 43, OLDWOOD)
    c.rect(38, 21, 46, 23, P['cloth'][2]); c.rect(38, 21, 46, 21, P['cloth'][3])        # a folded cushion on his side
    for x in (22, 27):                                                                 # two cups
        c.rect(x, 14, x + 2, 17, P['white'][3]); c.set(x + 2, 17, P['white'][1]); c.set(x + 1, 14, P['white'][1])
    _leaf(c, 11, 19, 0); _leaf(c, 3, 35, 1); _leaf(c, 47, 36, 0)
    c.ellipse(45, 34, 3, 2, P['stone'])
    c.outline(); c.nosnow = True
    return c


def _basin(c, cx, cy, rx, fill):
    c.ellipse(cx, cy + 4, rx - 1, 6, RUBBER); c.ellipse(cx, cy, rx, 5, RUBBER); c.ellipse(cx, cy, rx - 2, 3.4, fill, flat=True)


def millwheel(on=False):
    c = Canvas(52, 36)
    c.shadow(26, 32, 22, 2)
    if not on:                                                          # a sack of the new rice, and rice soaking in a basin
        c.poly([(5, 10), (19, 10), (22, 31), (3, 31)], SACK, light_axis='x')
        c.rect(8, 6, 16, 10, SACK[2]); c.rect(8, 9, 16, 9, WOOD[1]); c.rect(9, 6, 15, 6, SACK[3])
        c.rect(8, 17, 16, 24, SACK[3]); c.line(12, 18, 12, 23, VINE[1]); c.set(11, 19, P['sun'][2]); c.set(13, 18, P['sun'][2]); c.set(13, 20, P['sun'][2])
        _basin(c, 36, 22, 13, RICE)
        c.rect(30, 22, 32, 22, P['glass'][2]); c.rect(38, 21, 41, 21, P['glass'][3])
    else:                                                               # garaetteok, coiling into the basin
        _basin(c, 26, 22, 18, [RUBBER[0]] * 4)
        for (y, x0, x1) in ((23, 13, 38), (20, 15, 36), (17, 17, 34)):
            c.rect(x0, y, x1, y + 2, RICE[2]); c.rect(x0, y, x1, y, RICE[3]); c.rect(x0, y + 2, x1, y + 2, RICE[0])
        c.rect(29, 3, 31, 17, RICE[2]); c.rect(29, 3, 29, 17, RICE[3]); c.rect(31, 3, 31, 17, RICE[1])
    c.outline()
    if on:
        for (x, y) in ((12, 9), (21, 5), (39, 7)):
            for k in range(6):
                c.set(x + (k // 2) % 2, y + k, (255, 255, 255, 150))
    c.nosnow = True
    return c


def kept_millwheel():
    c = Canvas(52, 36)
    c.shadow(26, 32, 22, 2)
    c.rect(4, 14, 47, 24, WOOD[2]); c.rect(4, 14, 47, 14, WOOD[3]); c.rect(4, 25, 47, 28, WOOD[1]); c.rect(4, 28, 47, 28, WOOD[0])
    for (x0, x1, y) in ((9, 41, 9), (7, 43, 13), (8, 40, 17), (10, 44, 21)):     # long white rice cakes laid out to dry
        c.rect(x0, y, x1, y + 2, RICE[2]); c.rect(x0, y, x1, y, RICE[3]); c.rect(x0, y + 3, x1, y + 3, RICE[0])
        c.rect(x1, y, x1, y + 2, RICE[1]); c.set(x0, y, RICE[1])
    c.rect(5, 29, 8, 32, WOOD[1]); c.rect(43, 29, 46, 32, WOOD[0])
    c.outline(); c.nosnow = True
    return c


def _sprout(c, cx, base):
    c.line(cx, base, cx, base - 11, VINE[0]); c.line(cx + 1, base, cx + 1, base - 9, VINE[1])
    for s in (-1, 1):                                                   # two lobed oak leaves
        for k, (dx, w) in enumerate(((1, 1), (3, 2), (5, 1), (7, 2), (9, 1))):
            x = cx + s * dx
            c.rect(min(x, x + s), base - 12 - k // 2 - w + 1, max(x, x + s), base - 11 - k // 2 + w - 1, VINE[2])
            c.set(x, base - 12 - k // 2 - w + 1, VINE[3])
    c.rect(cx, base - 15, cx + 1, base - 12, VINE[3])


def sprout(stage=0):
    c = Canvas(48, 34)
    c.shadow(24, 28, 18, 3)
    for (x, y) in ((8, 27), (13, 30), (20, 31), (28, 31), (35, 30), (40, 27), (37, 23), (11, 23)):     # Mina's ring of pebbles
        c.ellipse(x, y, 2.4, 1.8, P['stone'])
    c.ellipse(24, 27, 10, 2.6, ramp('#4a3020', '#6a462c', '#86603c', '#a07c52'))
    rng = random.Random(3)
    n = (0, 12, 34)[stage]
    for i in range(n):
        x = rng.randint(10, 35); y = rng.randint(22, 29) if stage == 2 else rng.randint(25, 29)
        _leaf(c, x, y, i)
    _sprout(c, 23, 26)
    if stage < 2:                                                       # the armful still waiting to one side
        for i in range(10 if stage == 0 else 5):
            _leaf(c, 1 + (i * 3) % 7, 20 - i // 3 * 2, i)
    c.outline(); c.nosnow = True
    return c


def closed(on=False):
    """A stool, a sheet of paper and a brush."""
    c = Canvas(34, 30)
    c.shadow(17, 27, 13, 2)
    c.rect(4, 12, 29, 18, WOOD[2]); c.rect(4, 12, 29, 12, WOOD[3]); c.rect(4, 19, 29, 20, WOOD[0])
    c.rect(6, 21, 8, 27, WOOD[1]); c.rect(25, 21, 27, 27, WOOD[1])
    c.rect(6, 9, 21, 17, PAPER[3]); c.rect(6, 17, 21, 17, PAPER[0]); c.rect(21, 9, 21, 17, PAPER[1])
    if on:
        _words(c, 8, 11)
    c.rect(24, 11, 28, 15, INK); c.rect(25, 12, 27, 13, (74, 70, 84, 255))
    c.line(23, 8, 28, 3, WOOD[2]); c.set(23, 9, INK); c.set(22, 10, INK)
    c.outline(); c.nosnow = True
    return c


def _words(c, x, y):
    """Four brush-written syllables: only their rhythm."""
    for i, bits in enumerate((((0, 0), (1, 0), (0, 2), (1, 2), (2, 2)), ((0, 0), (2, 0), (1, 1), (0, 3), (2, 3)), ((0, 0), (0, 1), (1, 2), (2, 0), (2, 2)), ((0, 0), (1, 0), (0, 2), (1, 2), (2, 1)))):
        for (dx, dy) in bits:
            c.set(x + i * 3 + dx - (i > 2), y + dy, INK)


def closed_sign():
    c = Canvas(18, 14)
    c.rect(1, 2, 16, 11, PAPER[3]); c.rect(1, 11, 16, 11, PAPER[0]); c.rect(16, 2, 16, 11, PAPER[1])
    _words(c, 3, 5)
    c.rect(7, 1, 10, 3, P['red'][2])
    c.outline(); c.nosnow = True
    return c


def _suitcase(c, x, y, w, h):
    c.rect(x, y, x + w, y + h, CASE[2]); c.rect(x, y, x + w, y + 1, CASE[3]); c.rect(x + w - 1, y, x + w, y + h, CASE[1]); c.rect(x, y + h, x + w, y + h, CASE[0])
    c.rect(x + 3, y, x + 4, y + h, CASE[1]); c.rect(x + w - 5, y, x + w - 4, y + h, CASE[1])
    c.rect(x + w // 2 - 3, y - 3, x + w // 2 + 3, y - 3, CASE[0]); c.rect(x + w // 2 - 3, y - 2, x + w // 2 - 3, y - 1, CASE[0]); c.rect(x + w // 2 + 3, y - 2, x + w // 2 + 3, y - 1, CASE[0])


def sendoff(on=False):
    c = Canvas(48, 30)
    c.shadow(32 if on else 24, 27, 12 if on else 20, 2)
    if not on:
        _suitcase(c, 3, 11, 18, 14)
    c.ellipse(32, 20, 8, 6, BUNDLE); c.rect(25, 24, 39, 25, BUNDLE[1])        # bojagi: a cloth bundle, knotted on top
    c.poly([(31, 14), (25, 8), (30, 11)], BUNDLE); c.poly([(33, 14), (39, 8), (34, 11)], BUNDLE); c.rect(30, 12, 34, 15, BUNDLE[1])
    for (x, y) in ((42, 23), (44, 25), (40, 26)):
        c.ellipse(x, y, 2.2, 2, P['orange']); c.set(x, y - 2, P['leaf'][1])
    c.outline(); c.nosnow = True
    return c


def _bell(c, cx, top):
    for i in range(13):
        half = 3 + (i * 4) // 12 + (2 if i > 10 else 0)
        for x in range(cx - half, cx + half + 1):
            t = (x - cx + half) / (2 * half)
            c.set(x, top + i, BRONZE[3] if 0.18 < t < 0.36 else BRONZE[2] if t < 0.62 else BRONZE[1] if t < 0.86 else BRONZE[0])
    c.rect(cx - 7, top + 9, cx + 7, top + 9, BRONZE[1]); c.rect(cx - 1, top + 13, cx + 1, top + 14, IRON[1]); c.rect(cx - 1, top - 2, cx + 1, top - 1, IRON[1])


def schoolbell(stage=0):
    c = Canvas(48, 62)
    c.shadow(24, 58, 20, 2)
    for x in (6, 38):
        c.rect(x, 9, x + 3, 57, WOOD[2]); c.rect(x, 9, x, 57, WOOD[3]); c.rect(x + 3, 9, x + 3, 57, WOOD[0])
        c.rect(x - 1, 54, x + 4, 58, P['stone'][2]); c.rect(x - 1, 54, x + 4, 54, P['stone'][3])
    c.rect(3, 10, 44, 13, WOOD[2]); c.rect(3, 10, 44, 10, WOOD[3]); c.rect(3, 13, 44, 13, WOOD[0])
    for i in range(24):                                                  # a small tin roof over the beam
        c.rect(24 - i, 3 + i // 5, 24 + i, 3 + i // 5 + 1, IRON[1 + (i // 5) % 2])
    c.rect(1, 8, 47, 8, IRON[0])
    if stage == 0:
        _bell(c, 23, 43)
    else:
        c.line(23, 14, 23, 19, P['straw'][1])
        _bell(c, 23, 20)
        c.line(24, 35, 25, 47, P['straw'][2]); c.line(25, 35, 26, 47, P['straw'][1]); c.rect(24, 47, 27, 49, P['straw'][3])
    c.outline(); c.nosnow = True
    return c


def kept_sign():
    """The board Dongsu's daughter painted: a hammer, a flame, and a few notes."""
    c = Canvas(30, 38)
    c.shadow(15, 35, 11, 2)
    c.line(6, 28, 3, 35, WOOD[1]); c.line(7, 28, 4, 35, WOOD[0]); c.line(23, 28, 26, 35, WOOD[1]); c.line(22, 28, 25, 35, WOOD[0])
    c.rect(3, 4, 26, 29, WOOD[1]); c.rect(3, 4, 26, 4, WOOD[3]); c.rect(5, 6, 24, 27, PAPER[2]); c.rect(5, 6, 24, 6, PAPER[3]); c.rect(24, 6, 24, 27, PAPER[1])
    c.rect(8, 11, 14, 14, IRON[1]); c.rect(8, 11, 14, 11, IRON[2]); c.rect(10, 15, 12, 24, WOOD[2]); c.rect(12, 15, 12, 24, WOOD[1])
    c.poly([(19, 12), (23, 20), (21, 24), (17, 24), (15, 20)], P['orange']); c.poly([(19, 17), (21, 21), (19, 24), (17, 21)], P['sun'])
    for (x, y) in ((16, 9), (21, 8)):                                      # it sings
        c.rect(x, y, x + 1, y + 1, INK); c.line(x + 1, y, x + 1, y - 2, INK)
    c.outline(); c.nosnow = True
    return c


def world_sprites():
    out = {}
    for name, fn in (('orchard', orchard), ('millwheel', millwheel), ('closed', closed), ('sendoff', sendoff)):
        out[f'chore_{name}'] = fn(False)
        out[f'chore_{name}_on'] = fn(True)
    out['chore_sprout'], out['chore_sprout_on'], out['kept_sprout'] = sprout(0), sprout(1), sprout(2)
    out['chore_schoolbell'], out['chore_schoolbell_on'], out['kept_schoolbell'] = schoolbell(0), schoolbell(1), schoolbell(1)
    out['kept_orchard'] = kept_orchard(); out['kept_millwheel'] = kept_millwheel()
    out['kept_sign'] = kept_sign(); out['closed_sign'] = closed_sign()
    return out
