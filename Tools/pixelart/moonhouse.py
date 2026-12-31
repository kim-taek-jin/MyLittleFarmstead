"""게임 이름 "달집 / Moonhouse"의 얼굴: 제목 글자, 제목 화면, 상점 그림, 저장소용 미리보기.

보름달 아래 타오르는 달집. 불빛이 닿는 곳만 색이 있고, 멀어질수록 회색. 왼쪽 회색 속에 가방을 든 내가 서 있음.
글자: '달'의 점은 보름달, '집'의 ㅈ은 지붕, ㅂ은 불 켜진 창. 영어는 첫 o가 보름달.
모든 그림은 게임 속 사람들과 같은 크기의 점으로 그리고 정수배로만 키움.

  python3 Tools/pixelart/moonhouse.py     ->  World/title_bg, title_fire, title_logo_ko, title_logo_en  +  Docs/store/art/*.png
"""
import math
import os
from PIL import Image

from pixel import seeded

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
ART = os.path.join(ROOT, 'Assets', 'Resources', 'PixelArt')
OUT = os.path.join(ROOT, 'Docs', 'store', 'art')
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]


def art(rel):
    return Image.open(os.path.join(ART, rel + '.png')).convert('RGBA')


def dith(x, y, v):
    return v * 16 > BAYER[y % 4][x % 4] + .5


def ladder(x, y, t, cols):
    v = max(0.0, min(.9999, t)) * (len(cols) - 1)
    i = int(v)
    return cols[i + 1 if dith(x, y, v - i) else i]


def mul(c, k):
    return tuple(max(0, min(255, int(a * b))) for a, b in zip(c, k))


def gray(c, cool=1.0):
    v = .3 * c[0] + .59 * c[1] + .11 * c[2]
    return (int(v * .94), int(v * .97), int(min(255, v * 1.06)))


# ---------------------------------------------------------------- 그림
SKY = [(9, 11, 30), (15, 18, 46), (26, 27, 66), (47, 37, 82), (80, 53, 90)]
SNOW = [(58, 64, 98), (74, 78, 112), (112, 92, 112), (176, 116, 92), (232, 160, 88), (252, 206, 124)]
MOON = [(255, 250, 230), (248, 238, 204), (226, 210, 166), (206, 186, 142)]
CROWD = [('rosa_3', -45, -3), ('mayor_3', -66, 4), ('theo_3', 60, -5), ('myeong_3', 80, 2), ('hangyeol_3', 100, 9)]


def paint(w, h, fx, gy, mr=40, me=True, fire=True, reach=1.0, crowd=None, bag=True, seen=None):
    """(fx, gy): 달집 발치 한가운데. mr: 달 반지름. fire=False면 달집은 빼고 (제목 화면은 불이 따로 흔들림)
    crowd: 둘레에 선 이웃, bag: 떨어져 서서 가방을 든 나 / 아니면 불가에 선 내 뒷모습, seen: 색이 번진 반지름 (None이면 불빛만큼)"""
    img = Image.new('RGBA', (w, h)); px = img.load()
    hz = gy - 34                                              # 땅이 시작되는 곳
    mx, my = fx + 4, gy - 88 - round(mr * .28)                # 달집 꼭대기가 달 안으로 들어감
    for y in range(h):
        for x in range(w):
            c = ladder(x, y, y / max(1, hz + 6), SKY)
            d = math.hypot(x - mx, y - my)
            if d < mr * 1.9:                                  # 달무리
                v = (1 - (d - mr) / (mr * .9)) * .55
                if dith(x, y, v): c = tuple(int(a + (b - a) * .22) for a, b in zip(c, (255, 226, 170)))
            px[x, y] = c + (255,)
    rnd = seeded(7)
    for _ in range(w * h // 620):
        x, y = rnd.randint(0, w - 1), rnd.randint(0, min(h - 1, max(1, hz - 30)))
        if math.hypot(x - mx, y - my) > mr * 1.5: px[x, y] = (232, 230, 250, 255) if rnd.random() < .25 else (128, 130, 172, 255)
    for y in range(max(0, my - mr), min(h, my + mr + 1)):     # 달
        for x in range(max(0, mx - mr), min(w, mx + mr + 1)):
            u, v = (x - mx) / mr, (y - my) / mr
            if u * u + v * v > 1: continue
            c = MOON[0 if (u + .25) ** 2 + (v + .25) ** 2 < .62 else 1]
            if u * u + v * v > .88 and u + v > .2: c = MOON[2]
            px[x, y] = c + (255,)
    for u, v, r in ((-.42, -.30, .17), (-.16, -.02, .10), (.38, -.42, .12), (.50, .02, .16), (-.55, .20, .09), (.12, -.62, .08)):
        for y in range(int(my + (v - r) * mr), int(my + (v + r) * mr) + 1):
            for x in range(int(mx + (u - r) * mr), int(mx + (u + r) * mr) + 1):
                if 0 <= x < w and 0 <= y < h and math.hypot((x - mx) / mr - u, ((y - my) / mr - v) * 1.25) < r: px[x, y] = MOON[2] + (255,)
    for base, amp, col, rim, p in ((hz - 14, 13, (30, 30, 62), (70, 68, 108), 1.3), (hz - 3, 8, (22, 23, 48), (50, 52, 88), 4.1)):
        for x in range(w):                                    # 산 두 겹, 능선에만 눈빛
            q = x - fx
            top = int(base - amp * (.6 * math.sin(q / 47 + p) + .3 * math.sin(q / 19 + p * 2) + .1 * math.sin(q / 7)))
            for y in range(max(0, top), h): px[x, y] = (rim if y == top else col) + (255,)
    for q, ww, lit in ((-150, 26, 0), (-118, 20, 1), (-92, 24, 0), (104, 24, 1), (134, 20, 0), (160, 26, 1), (-184, 22, 1), (-214, 24, 0), (192, 22, 0)):
        x0, y0 = fx + q, hz - 9                               # 멀리 지붕들
        for y in range(14):
            for x in range(-3, ww + 3):
                inset = max(0, 5 - y)
                if x < inset - 3 or x > ww + 2 - inset or not (0 <= x0 + x < w and 0 <= y0 + y < h): continue
                if y >= 6 and not (0 <= x < ww): continue
                c = (120, 126, 158) if y < 2 else (38, 40, 66) if y < 6 else (28, 28, 50)
                if lit and 8 <= y <= 10 and x % 8 in (3, 4, 5): c = (250, 190, 98)
                px[x0 + x, y0 + y] = c + (255,)
    n = seeded(23)
    for y in range(hz + 3, h):                                # 눈 덮인 논, 불빛
        for x in range(w):
            d = math.hypot((x - fx) / (112 * reach), (y - gy - 2) / (44 * reach))
            v = max(0., 1.08 - d)
            c = ladder(x, y, v, SNOW)
            r = n.random()
            if r > .975: c = mul(c, (1.14, 1.12, 1.08))
            elif r < .02: c = mul(c, (.86, .86, .9))
            px[x, y] = c + (255,)
    for q in range(-9, 10):                                   # 벼 그루터기 줄
        for j in range(7):
            x, y = fx + q * 26 + (j % 2) * 13, gy + 15 + j * 11
            if 0 <= x < w - 1 and hz + 3 < y < h:
                for dx in (0, 1): px[x + dx, y] = mul(px[x + dx, y][:3], (.6, .58, .62)) + (255,)

    def shade(x, feet, r):                                    # 불 반대쪽으로 눕는 그림자
        s = 1 if x > fx else -1
        for i in range(r * 3):
            for yy in range(-1, 2):
                X, Y = x + s * (i - 3), feet + yy + (i // 7)
                if 0 <= X < w and 0 <= Y < h and abs(yy) <= 1 - (i > r * 2): px[X, Y] = mul(px[X, Y][:3], (.62, .6, .7)) + (255,)

    def stand(s, x, feet, tint):
        b = s.getbbox(); x0 = x - s.width // 2; y0 = feet - b[3]; q = s.load()
        for yy in range(s.height):
            for xx in range(s.width):
                p = q[xx, yy]; X, Y = x0 + xx, y0 + yy
                if p[3] < 128 or not (0 <= X < w and 0 <= Y < h): continue
                near = (xx - s.width / 2) * (fx - x) > 0       # 불을 보는 쪽이 밝음
                px[X, Y] = mul(p[:3], tuple(t * (1.12 if near else .8) for t in tint)) + (255,)
    for who, q, dy in crowd or CROWD:
        shade(fx + q, gy + dy, 5)
        k = 1.0 - abs(q) / 420
        stand(art('Villagers/' + who), fx + q, gy + dy, (1.0 * k, .84 * k, .74 * k))
    if fire:
        s = blaze(0); q = s.load()
        for y in range(FIRE_H):
            for x in range(FIRE_W):
                X, Y = fx - FIRE_W // 2 + x, gy + 4 - FIRE_H + y
                if q[x, y][3] and 0 <= X < w and 0 <= Y < h: px[X, Y] = q[x, y]
    if me and not bag:
        shade(fx + me, gy + 28, 5); stand(art('Player/player_up_0'), fx + me, gy + 28, (.92, .78, .74))
    mina = (fx + 46, gy + 20)
    shade(*mina, 4); stand(art('Villagers/mina_3'), *mina, (1.0, .84, .72))
    # 불에서 멀면 회색
    for y in range(h):
        for x in range(w):
            d = math.hypot((x - fx) / (150 * reach), (y - (gy - 40)) / (150 * reach)) + .05 * math.sin(y / 9)
            if dith(x, y, (d - .82) / .3 if seen is None else (d - seen) / .14): px[x, y] = gray(px[x, y][:3]) + (255,)
    if me and bag:                                            # 나: 색이 없는 곳에서 불빛 쪽을 봄
        X, F = fx + me, gy + 19
        for i in range(1, 12):
            a, b = X - 12 - i * 9, F + 1 + i + (i % 2) * 3
            for dx in (0, 1, 2):
                if 0 <= a + dx < w and 0 <= b < h: px[a + dx, b] = mul(px[a + dx, b][:3], (.66, .66, .72)) + (255,)
        import opening
        c = opening._suitcase(); s = Image.new('RGBA', (c.w, c.h))
        for y in range(c.h):
            for x in range(c.w):
                p = c.get(x, y)
                if p: s.putpixel((x, y), tuple(p) if len(p) == 4 else tuple(p) + (255,))
        shade(X, F, 4)
        stand(s, X - 17, F + 1, (.62, .60, .68))
        p = art('Player/player_side_0')
        stand(p, X, F, (.84, .74, .74))
    return img


# ---------------------------------------------------------------- 타오르는 달집 (여덟 장이 이어짐)
FIRE_W, FIRE_H, FRAMES = 120, 164, 8
FLAME = [(122, 34, 36), (204, 66, 32), (244, 124, 38), (254, 190, 70), (255, 238, 164)]


def blaze(k, size='full'):
    """full: 활활 (여덟 장), catch: 막 붙은 불 (네 장), low: 잦아든 불 (네 장)"""
    img = Image.new('RGBA', (FIRE_W, FIRE_H)); px = img.load()
    ph = k / (FRAMES if size == 'full' else 4) * 2 * math.pi
    tall, wide, lit = {'full': (128, 37, (.62, .34, .24)), 'catch': (46, 15, (.94, .80, .66)), 'low': (62, 25, None)}[size]
    foot, cx = FIRE_H - 4, FIRE_W // 2
    cone = art('World/daljip_built'); q = cone.load()
    for y in range(cone.height):                              # 속에서 타는 짚과 솔가지
        for x in range(cone.width):
            p = q[x, y]
            if p[3] > 127 and lit: px[cx - 32 + x, foot - 86 + y] = mul(p[:3], lit) + (255,)
    if size == 'low':                                         # 짚은 다 타고 기둥만 기대어 섬
        for x0, x1, top in ((-22, 1, 60), (22, -2, 66), (-9, 4, 48), (11, -4, 40)):
            for i in range(top + 1):
                for w in range(3): px[round(cx + x0 + (x1 - x0) * i / top) + w - 1, foot - i] = ((38, 20, 24) if w else (120, 50, 38)) + (255,)
    for y in range(foot, 24, -1):
        t = (foot - y) / tall
        if t >= 1: break
        half = wide * (1 - t) ** .9 + 2
        sway = (7 if size == 'full' else 4) * t * math.sin(y / 17 + ph) + 3 * t * math.sin(y / 7 + 2 * ph)
        for x in range(cx - 46, cx + 47):
            u = (x - cx - sway) / half
            lick = .30 * math.sin(x * .42 + 1.7 * math.sin(y / 13 + ph)) + .20 * math.sin(x * .19 - y * .11 - ph + 1) + .14 * math.sin(x * .83 + y * .16 + 2 * ph)
            v = 1.02 - abs(u) ** 1.7 - .55 * t + lick * (.55 + .9 * t)
            v -= max(0, t - .78) * 4 + max(0, abs(x - cx) - 31) * .16      # 곁에 선 사람에게 닿지 않게
            if y > foot - 5: v -= (y - foot + 5) * .05
            i = -1 if v < .18 else 0 if v < .28 else 1 if v < .50 else 2 if v < .80 else 3 if v < 1.08 else 4
            if i > 0 or (i == 0 and px[x, y][3] == 0): px[x, y] = FLAME[i] + (255,)
            h = foot - y                                      # 불 속에 비치는 집의 뼈대: 기둥 넷과 묶은 띠, 문
            if size == 'full' and h < 92 and i < 4:
                side = 31 * (1 - h / 90)
                pole = min(abs(x - cx - side), abs(x - cx + side), abs(x - cx - side * .36), abs(x - cx + side * .36)) < 1.1
                band = h in (30, 31, 58, 59) and abs(x - cx) < side
                if (pole or band) and px[x, y][3]: px[x, y] = ((96, 34, 32) if i < 3 else (170, 66, 36)) + (255,)
    for x in range(cx - 32, cx + 33):                         # 장작과 재
        for y in (foot, foot + 1):
            if (x * 7 + y * 3) % 5 < 3 and abs(x - cx) < 31 - (y - foot) * 3: px[x, y] = ((64, 28, 28) if x % 3 else (214, 88, 40)) + (255,)
    r = seeded(5)                                             # 불티: 한 바퀴에 한 칸씩 이어 올라감
    for i in range({'full': 5, 'catch': 0, 'low': 1}[size]):
        x0, start, drift = r.gauss(0, 13), r.random() * 16, r.random() * 5
        for j in range(9):
            t = ((start + j * 16 + k * (2 if size == 'full' else 4)) % 144) / 144
            x, y = round(cx + x0 * (.6 + 1.2 * t) + 9 * math.sin(t * 9 + drift)), round(foot - 60 - t * 98)
            if 0 <= x < FIRE_W and 0 <= y < FIRE_H and px[x, y][3] == 0: px[x, y] = (FLAME[3] if t < .4 else FLAME[2] if t < .7 else FLAME[1]) + (255,)
    return img


def fire_sheet():
    """가로로 이은 여덟 장 (TitleScreen.cs가 잘라서 씀)"""
    s = Image.new('RGBA', (FIRE_W * FRAMES, FIRE_H))
    for k in range(FRAMES): s.paste(blaze(k), (k * FIRE_W, 0))
    return s


# ---------------------------------------------------------------- 글자
FACE = [(255, 249, 226), (255, 226, 146), (250, 178, 74), (226, 108, 46), (168, 58, 36)]
EDGE, DROP = (36, 18, 30), (20, 10, 20)


def rect(s, x0, y0, x1, y1): s.update((x, y) for x in range(x0, x1 + 1) for y in range(y0, y1 + 1))
def disc(s, cx, cy, r): s.update((x, y) for x in range(int(cx - r) - 1, int(cx + r) + 2) for y in range(int(cy - r) - 1, int(cy + r) + 2) if (x - cx) ** 2 + (y - cy) ** 2 <= r * r)
def slab(s, x0, y0, x1, y1, t):
    """기운 획: 위에서 아래로 가로 폭 t"""
    for y in range(y0, y1 + 1):
        x = x0 + (x1 - x0) * (y - y0) / max(1, y1 - y0); s.update((round(x) + i, y) for i in range(t))


def word_ko():
    ink, moon, glass = set(), set(), set()
    # 달
    rect(ink, 0, 2, 27, 7); rect(ink, 0, 2, 5, 22); rect(ink, 0, 17, 27, 22)
    rect(ink, 34, 0, 39, 25); rect(ink, 40, 11, 43, 14); disc(moon, 49, 12.5, 6.3)
    rect(ink, 4, 29, 39, 33); rect(ink, 34, 29, 39, 42); rect(ink, 4, 38, 39, 42); rect(ink, 4, 38, 9, 52); rect(ink, 4, 47, 39, 52)
    # 집: 지붕(ㅈ), 불 켜진 창(ㅂ)
    o = 62
    for x in range(0, 33):                                    # 처마 끝이 들린 지붕
        lift = max(0, 3 - min(x, 32 - x)); rect(ink, o + x, 3 - lift, o + x, 8 - lift)
    slab(ink, o + 13, 8, o + 1, 24, 7); slab(ink, o + 13, 8, o + 25, 24, 7)
    rect(ink, o + 38, 0, o + 43, 25)
    rect(ink, o + 5, 29, o + 10, 52); rect(ink, o + 38, 29, o + 43, 52); rect(ink, o + 5, 33, o + 43, 36); rect(ink, o + 5, 47, o + 43, 52)
    rect(glass, o + 11, 37, o + 37, 46)
    return ink, moon, glass


def word_en(two=False):
    """two: 좁은 그림에서는 Moon / house 두 줄로"""
    ink, moon, glass = set(), set(), set()
    T, B = 0, 27                                              # 큰 글자 높이, 작은 글자는 9부터
    def ring(cx):
        a, b = set(), set(); disc(a, cx, 18.5, 9.2); disc(b, cx, 18.5, 4.3); return a, a - b
    x = 0                                                     # M: 지붕 둘
    rect(ink, x, T + 2, x + 4, B); rect(ink, x + 20, T + 2, x + 24, B)
    slab(ink, x, T, x + 10, T + 15, 5); slab(ink, x + 20, T, x + 10, T + 15, 5)
    a, _ = ring(37); moon |= a                                # o: 보름달
    _, r = ring(58); ink |= r
    def n(x): rect(ink, x, 10, x + 4, B); rect(ink, x + 4, 10, x + 12, 14); rect(ink, x + 12, 12, x + 16, B); rect(ink, x + 12, 11, x + 14, 12)
    n(70)
    rect(ink, 91, T, 95, B); n(91)
    _, r = ring(121); ink |= r
    rect(ink, 134, 10, 138, 25); rect(ink, 146, 10, 150, B); rect(ink, 136, 23, 148, B)
    rect(ink, 156, 10, 169, 14); rect(ink, 155, 11, 159, 20); rect(ink, 156, 17, 169, 20); rect(ink, 166, 18, 170, 26); rect(ink, 155, 23, 169, B)
    rect(ink, 176, 10, 189, 14); rect(ink, 175, 11, 179, 26); rect(ink, 186, 11, 190, 20); rect(ink, 176, 17, 189, 20); rect(ink, 176, 23, 190, B)
    if two: ink, moon = ({(x + 7, y) if x < 90 else (x - 91, y + 32) for x, y in s} for s in (ink, moon))
    return ink, moon, glass


def logo(ko, pad=5, two=False):
    ink, moon, glass = word_ko() if ko else word_en(two)
    every = ink | moon | glass
    x0, y0 = min(p[0] for p in every) - pad, min(p[1] for p in every) - pad
    w, h = max(p[0] for p in every) - x0 + pad + 1, max(p[1] for p in every) - y0 + pad + 2
    img = Image.new('RGBA', (w, h)); px = img.load()
    for dy, col in ((2, DROP), (0, EDGE)):
        for x, y in every:
            for a in range(-2, 3):
                for b in range(-2, 3):
                    if abs(a) + abs(b) < 4: px[x - x0 + a, y - y0 + b + dy] = col + (255,)
    top, low = min(p[1] for p in ink), max(p[1] for p in ink)
    for x, y in every:
        X, Y = x - x0, y - y0
        if (x, y) in moon:
            c = MOON[1]
            if (x - 1, y) not in moon or (x, y - 1) not in moon: c = MOON[0]
            if (x + 1, y) not in moon or (x, y + 1) not in moon: c = MOON[2]
        elif (x, y) in glass:
            c = (150, 66, 34) if x - 62 - 11 in (8, 9, 17, 18) else (255, 216, 116) if y < 44 else (255, 190, 84)
        else:
            c = ladder(X, Y, .04 + .92 * (y - top) / (low - top), FACE)
            if (x, y - 1) not in every: c = tuple(min(255, a + 46) for a in c)
            elif (x, y + 1) not in every: c = mul(c, (.80, .72, .74))
        px[X, Y] = c + (255,)
    holes = ((-2, -1), (2, 2), (1, -3)) if ko else ((-4, -3), (3, 2), (1, -5), (-3, 4))
    cx, cy = (49, 12) if ko else (44 if two else 37, 18)
    for a, b in holes:
        for d in ((0, 0), (1, 0), (0, 1), (1, 1)): px[cx + a + d[0] - x0, cy + b + d[1] - y0] = MOON[2] + (255,)
    return img


# ---------------------------------------------------------------- 제목 화면 (384 x 216, 다섯 배로 보임)
TITLE_W, TITLE_H, TITLE_X, TITLE_Y = 384, 216, 268, 176       # TitleScreen.cs의 불 자리와 같아야 함


def title_bg(): return paint(TITLE_W, TITLE_H, TITLE_X, TITLE_Y, 46, me=-98, fire=False)


# ---------------------------------------------------------------- 대보름 밤 (MoonNight.cs): 떠오르는 달, 색이 번지는 다섯 장
NIGHT_X, NIGHT_Y = 214, 172
FIRST = [('rosa_3', -45, -3), ('mayor_3', -66, 4), ('theo_3', 60, -4)]
SECOND = FIRST + [('myeong_3', 82, 3), ('hangyeol_3', -88, 9)]
SPREAD = (.30, .56, .92, 1.45, 9)                             # 불, 이웃들, 논, 마을, 하늘까지


def night_moon():
    r = 36; n = r * 4; img = Image.new('RGBA', (n, n)); px = img.load(); c = n / 2 - .5
    for y in range(n):
        for x in range(n):
            u, v = (x - c) / r, (y - c) / r; d = math.hypot(u, v)
            if d <= 1:
                k = 0 if (u + .25) ** 2 + (v + .25) ** 2 < .62 else 1
                if d * d > .88 and u + v > .2: k = 2
                for a, b, s in ((-.42, -.30, .17), (-.16, -.02, .10), (.38, -.42, .12), (.50, .02, .16), (-.55, .20, .09), (.12, -.62, .08)):
                    if math.hypot(u - a, (v - b) * 1.25) < s: k = 2
                px[x, y] = MOON[k] + (255,)
            elif d < 1.95 and dith(x, y, (1 - (d - 1) / .95) * .5): px[x, y] = (255, 230, 176, 46)
    return img


def night_sky():
    img = Image.new('RGBA', (TITLE_W, TITLE_H)); px = img.load(); r = seeded(31)
    for y in range(TITLE_H):
        for x in range(TITLE_W): px[x, y] = ladder(x, y, y / 170, SKY) + (255,)
    for _ in range(120):
        x, y = r.randint(0, TITLE_W - 1), r.randint(0, 128); px[x, y] = (232, 230, 250, 255) if r.random() < .25 else (128, 130, 172, 255)
    return img


def night_front(lit):
    """산과 마을, 눈 논, 달을 보고 선 뒷모습들. lit: 달빛이 닿은 뒤"""
    w, h, hz = TITLE_W, TITLE_H, 146
    img = Image.new('RGBA', (w, h)); px = img.load(); r = seeded(9)
    for base, amp, col, rim, p in ((hz - 16, 17, (24, 25, 54), (112, 108, 150), .4), (hz - 3, 8, (17, 18, 40), (74, 74, 114), 2.7)):
        for x in range(w):
            top = int(base - amp * (.6 * math.sin(x / 47 + p) + .3 * math.sin(x / 19 + p * 2) + .1 * math.sin(x / 7)))
            for y in range(top, h): px[x, y] = (rim if lit and y == top else col) + (255,)
    for x0, ww, on in ((14, 26, 1), (48, 22, 0), (78, 24, 1), (292, 26, 1), (326, 22, 0), (352, 26, 1)):
        for y in range(14):
            for x in range(-3, ww + 3):
                inset = max(0, 5 - y)
                if x < inset - 3 or x > ww + 2 - inset or (y >= 6 and not 0 <= x < ww) or not 0 <= x0 + x < w: continue
                c = ((150, 154, 190) if lit else (62, 64, 98)) if y < 2 else (30, 31, 56) if y < 6 else (22, 22, 42)
                if on and 8 <= y <= 10 and x % 8 in (3, 4, 5): c = (250, 190, 98)
                px[x0 + x, hz - 9 + y] = c + (255,)
    for y in range(hz + 3, h):
        for x in range(w):
            v = max(0., 1 - math.hypot((x - 150) / 210, (y - hz) / 66)) if lit else .06
            c = ladder(x, y, v, [(40, 44, 78), (58, 64, 104), (88, 94, 138), (128, 132, 172)])
            q = r.random(); px[x, y] = (mul(c, (1.14,) * 3) if q > .975 else mul(c, (.86,) * 3) if q < .02 else c) + (255,)
    dark, edge = (18, 17, 36), (150, 148, 190)

    def back(s, x, feet):                                     # 뒷모습: 윤곽만, 위쪽 가장자리에 달빛
        q = s.load(); b = s.getbbox(); on = lambda a, c: 0 <= a < s.width and 0 <= c < s.height and q[a, c][3] > 127
        half = lambda i: 28 - i if s.width > 50 else 6 - i // 6
        if lit:
            for i in range(26):
                for a in range(-half(i), half(i) + 1):
                    X, Y = x + a, feet + i
                    if 0 <= X < w and Y < h and px[X, Y][3]: px[X, Y] = mul(px[X, Y][:3], (.72, .72, .8)) + (255,)
        for y in range(s.height):
            for a in range(s.width):
                if not on(a, y): continue
                X, Y = x - s.width // 2 + a, feet - b[3] + y
                if 0 <= X < w and 0 <= Y < h: px[X, Y] = (edge if lit and not on(a, y - 1) else dark) + (255,)
    back(art('World/daljip_built'), 300, 186)
    for who, x, y in (('Villagers/rosa_3', 98, 182), ('Villagers/mayor_3', 74, 189), ('Villagers/theo_3', 212, 184), ('Player/player_up_0', 150, 194), ('Villagers/mina_3', 176, 191)): back(art(who), x, y)
    for i in range(7):                                        # 달을 가리키는 미나의 팔
        for d in (0, 1): px[169 - i, 173 - i + d] = (edge if lit and d == 0 else dark) + (255,)
    return img


def night_color(k, second):
    return paint(TITLE_W, TITLE_H, NIGHT_X, NIGHT_Y, 44, me=-38, fire=False, crowd=SECOND if second else FIRST, bag=False, seen=SPREAD[k])


def small(rows, pal):
    img = Image.new('RGBA', (max(map(len, rows)), len(rows)))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch in pal: img.putpixel((x, y), pal[ch] + (255,))
    return img


INK = {'o': (44, 26, 30), 'w': (250, 246, 232), 'g': (206, 200, 190), 'b': (62, 106, 170), 'B': (40, 70, 122), 's': (232, 184, 146), 'h': (70, 46, 38),
       'r': (196, 66, 52), 'y': (240, 206, 110), 't': (112, 70, 42), 'T': (76, 46, 30), 'p': (170, 132, 88)}
THINGS = {
    'burn_badge': ['....b....b....', '.....b..b.....', '......bb......', '......oo......', '..oooooooooo..', '.obbbbbbbbbbo.', '.owwwwwwwwwwo.', '.owhhhwgggwwo.', '.owhshwwwwwwo.', '.owssswgggwwo.', '.owbbbwwwwwwo.', '.owwwwwwwwwwo.', '..oooooooooo..'],
    'burn_overtime': ['.oooooooooooo.', 'oBBBBBBBBBBBBo', 'oBwwwwwwwwwwBo', 'oBwggggggggwBo', 'oBwwwwwwwwwwBo', 'oBwgggggrrrwBo', 'oBwwwwwwwwwwBo', 'oBwggggggggwBo', 'oBwwwwwwwwwwBo', 'oBwgggggrrrwBo', 'oBwwwwwwwwwwBo', 'oBBBBBBBBBBBBo', '.oooooooooooo.'],
    'burn_mail': ['...oooooooooo.', '..owwwwwwwwwo.', '.oooooooooowo.', '.owwwwwwwwowo.', '.owbbbwggwowo.', '.owwwwwwwwowo.', '.owggggggwowo.', '.owwwwwwwwowo.', '.owgggggwwowo.', '.owwwwwwwwoo..', '.owggggggwo...', '.owwwwwwwwo...', '.oooooooooo...'],
    'burn_calendar': ['..o..o..o..o..', '.oooooooooooo.', '.orrrrrrrrrro.', '.orrrrrrrrrro.', '.owwwwwwwwwwo.', '.owgwgwrwgwwo.', '.owwwwwwwwwwo.', '.owgwrwgwgwwo.', '.owwwwwwwwwwo.', '.owrwgwgwrwwo.', '.owwwwwwwwwwo.', '.oooooooooooo.'],
    'burn_envelope': ['oooooooooooooo', 'owowwwwwwwwowo', 'owwowwwwwwowwo', 'owwwowwwwowwwo', 'owwwwoooowwwwo', 'owwwwwrrwwwwwo', 'owwwwwwwwwwwwo', 'owbbbwwwwwwwwo', 'oooooooooooooo'],
    'wish_paper': ['...p....', '...pp...', '.oooooo.', '.owwwwo.', '.owggwo.', '.owwwwo.', '.owggwo.', '.owwwwo.', '.owgwwo.', '.owwwwo.', '.oooooo.'],
}
TORCH = (['....y.....', '...yy.....', '...yww....', '..ryyyr...', '..ryyyr...', '...ryr....'], ['.....y....', '....yy....', '...wwy....', '..ryyyr...', '..ryyyr...', '...ryr....'])
STICK = ['...ttt....', '...tTt....', '....t.....', '....t.....', '....tT....', '....tT....', '....tT....', '....tT....', '....tT....', '....tT....', '....tT....', '....tT....']


def night_images():
    out = {'night_sky': night_sky(), 'night_moon': night_moon(), 'night_front_0': night_front(False), 'night_front_1': night_front(True)}
    for k in range(5):
        out[f'night_color_{k}'] = night_color(k, False)
    out['night_color_all'] = night_color(4, True)
    for k in range(FRAMES): out[f'moonfire_{k}'] = blaze(k)
    for k in range(4): out[f'moonfire_catch_{k}'] = blaze(k, 'catch'); out[f'moonfire_low_{k}'] = blaze(k, 'low')
    for n, rows in THINGS.items(): out[n] = small(rows, INK)
    for k in range(2): out[f'torch_{k}'] = small(TORCH[k] + STICK, {**INK, 'y': FLAME[3], 'w': FLAME[4], 'r': FLAME[1]})
    return out


# ---------------------------------------------------------------- 데모 끝 (DemoEnd.cs): 대보름 다음 날 아침, 달집이 탄 자리의 새싹
DAWN = [(98, 140, 182), (136, 174, 200), (182, 204, 206), (236, 214, 186), (252, 196, 148)]


def morning():
    w, h, hz = TITLE_W, TITLE_H, 104
    fx, gy = 196, 152
    img = Image.new('RGBA', (w, h)); px = img.load(); r = seeded(17)
    put = lambda x, y, c: px.__setitem__((x, y), c + (255,)) if 0 <= x < w and 0 <= y < h else None
    for y in range(h):
        for x in range(w): put(x, y, ladder(x, y, y / (hz - 4), DAWN))
    for y in range(-14, 15):                                  # 지는 달
        for x in range(-14, 15):
            if x * x + y * y <= 196 and not (x * x + y * y > 150 and x + y > 4 and (x + y) % 2): put(66 + x, 30 + y, (214, 226, 226) if (x + 4) ** 2 + (y + 5) ** 2 < 16 or (x - 5) ** 2 + (y - 3) ** 2 < 10 or (x + 5) ** 2 + (y - 6) ** 2 < 6 else (234, 238, 230))
    for cx, cy, cw in ((276, 34, 44), (318, 42, 30), (150, 52, 36), (20, 62, 30)):   # 아침 구름
        for x in range(-cw, cw):
            t = round(5 * (1 - (x / cw) ** 2) + math.sin(x / 5) * 1.2)
            for y in range(-t, 2): put(cx + x, cy + y, (255, 236, 214) if y < 0 else (232, 200, 178))
    for base, amp, cols, p in ((hz - 16, 18, [(96, 128, 136), (112, 146, 146)], .4), (hz - 3, 11, [(84, 124, 86), (108, 150, 96)], 2.7)):
        for x in range(w):
            top = int(base - amp * (.6 * math.sin(x / 47 + p) + .3 * math.sin(x / 19 + p * 2) + .1 * math.sin(x / 7)))
            for y in range(top, h): put(x, y, cols[1] if y < top + 3 or dith(x, y, .55 - (y - top) / 26) else cols[0])
    for x0, ww in ((26, 30), (64, 24), (96, 28), (282, 28), (318, 24), (350, 30)):        # 마을: 굴뚝마다 밥 짓는 연기
        for y in range(17):
            for x in range(-4, ww + 4):
                inset = max(0, 6 - y)
                if x < inset - 4 or x > ww + 3 - inset or (y >= 7 and not 0 <= x < ww): continue
                c = (92, 96, 112) if y < 7 and (x + y) % 4 else (70, 74, 92) if y < 7 else (232, 216, 188) if y < 14 else (150, 112, 82)
                if y >= 9 and x % 9 in (3, 4, 5) and y < 14: c = (150, 104, 70)
                if y == 6: c = (58, 58, 76)
                put(x0 + x, hz - 9 + y, c)
        for i in range(34):
            a, b = x0 + ww - 5 + round(math.sin(i / 5) * (1 + i / 12)), hz - 10 - i
            for d in range(2 + i // 14):
                if dith(a + d, b, .95 - i / 38): put(a + d, b, (240, 236, 230))
    n = seeded(5)
    grid = [[n.random() for _ in range(40)] for _ in range(30)]

    def cloud(x, y, sx, sy, o):                               # 부드러운 얼룩
        a, b = x / sx + o, y / sy + o; i, j = int(a), int(b); u, v = a - i, b - j
        u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v); g = lambda p, q: grid[q % 30][p % 40]
        return (g(i, j) * (1 - u) + g(i + 1, j) * u) * (1 - v) + (g(i, j + 1) * (1 - u) + g(i + 1, j + 1) * u) * v
    for y in range(hz + 7, h):                                # 논: 눈이 군데군데 남고 풀이 올라옴
        for x in range(w):
            t = (y - hz) / (h - hz)
            q = 2.1 * (.68 * cloud(x, y, 34, 9, 3) + .32 * cloud(x, y, 9, 4, 11)) + .25 - .22 * t - (.5 if math.hypot((x - fx) / 74, (y - gy) / 27) < 1 else 0)
            c = ladder(x, y, .1 + .6 * t + .5 * (cloud(x, y, 26, 8, 6) - .5), [(112, 86, 64), (124, 98, 68), (130, 112, 70), (128, 128, 72)])
            if q > 1.35: c = (238, 240, 240) if q > 1.55 or (x + y) % 2 else (196, 208, 218)
            k = n.random()
            if q <= 1.35 and k > .965: c = mul(c, (1.18, 1.18, 1.1))
            elif k < .025: c = mul(c, (.84, .86, .84))
            put(x, y, c)
    for q in range(-9, 10):                                   # 그루터기 줄
        for j in range(8):
            x, y = fx + q * 26 + (j % 2) * 13, hz + 20 + j * 12
            for dx, dy, c in ((0, 0, (150, 124, 74)), (1, 0, (108, 86, 54)), (0, -1, (190, 164, 102))): put(x + dx, y + dy, c)
    for y in range(-15, 16):                                  # 달집이 탄 자리
        for x in range(-50, 51):
            d = math.hypot(x / 48, y / 14) + .05 * math.sin(x * 1.3) + .04 * math.sin(y * 2 + x / 4)
            if d < 1 and dith(x + 60, y + 20, (1.02 - d) * 6):
                k = n.random()
                put(fx + x, gy + y, (112, 104, 108) if k > .96 else (48, 40, 46) if cloud(x + 90, y + 40, 9, 4, 2) < .45 else (62, 53, 58) if d < .8 else (82, 68, 64))
    for x0, x1, top in ((-24, 6, 30), (25, -6, 38), (-6, 3, 20)):                         # 타다 남은 기둥
        for i in range(top + 1):
            for e in range(3): put(round(fx + x0 + (x1 - x0) * i / top) + e - 1, gy + 4 - i, ((84, 70, 70), (46, 36, 40), (30, 24, 30))[e])
    for i in range(11): put(fx - 34 + n.randint(0, 66), gy - 6 + n.randint(0, 14), (228, 104, 50) if i % 3 else (252, 176, 84))
    for i in range(70):                                       # 마지막 연기 한 줄
        a, b = fx + 4 + round(math.sin(i / 9) * (2 + i / 14)), gy - 34 - i
        for d in range(2 + i // 22):
            if dith(a + d, b, .8 - i / 88): put(a + d, b, (226, 224, 222))
    def sprout(x, y, big):
        G1, G2, G3 = (66, 128, 58), (112, 178, 74), (170, 218, 104)
        for i in range(5 if big else 2): put(x, y - i, G1)
        t = y - (5 if big else 2)
        for dx, dy, c in (((-1, 0, G2), (1, 0, G2), (-2, -1, G2), (2, -1, G2), (-3, -2, G3), (3, -2, G3), (-2, -2, G3), (2, -2, G3), (-4, -2, G2), (4, -3, G3), (3, -3, G3), (0, -1, G1)) if big else ((-1, -1, G2), (1, -1, G3))): put(x + dx, t + dy, c)
    for x, y in ((-64, 6), (-56, 16), (-40, 20), (-12, 21), (8, 24), (30, 19), (58, 12), (66, 3), (52, 22), (-70, 20), (80, 16), (-24, 27)): sprout(fx + x, gy + y, False)
    for x, y in ((-47, 15), (74, 9), (-78, 28)): sprout(fx + x, gy + y, True)
    hero = ['..............gg....', '.gggg.......ggLLg...', 'gLLLLgg....gLLLLGg..', 'gGLLLLLg..gLLLLGg...', '.gGGLLLLg.gLLGGg....', '..ggGGLLLggLGgg.....', '....gggGLgGgg.......', '.......ggGg.........', '.........Gg.........', '.........Gg.........', '.........Gg.........', '.........GG.........', '........ddGd........', '......ddDDDDdd......']
    for y, row in enumerate(hero):                            # 재 가장자리를 뚫고 올라온 싹
        for x, ch in enumerate(row):
            if ch != '.': put(fx + 26 + x, gy + 2 + y, {'g': (52, 104, 48), 'G': (96, 168, 66), 'L': (176, 226, 108), 'd': (92, 72, 60), 'D': (62, 48, 46)}[ch])

    def stand(rel, x, feet):
        s = art(rel); b = s.getbbox()
        for i in range(-7, 12):
            for yy in range(-1, 2):
                X, Y = x + i, feet + yy
                if abs(i - 2) / 9 + abs(yy) / 2 < 1.05 and Y < h: px[X, Y] = mul(px[X, Y][:3], (.72, .74, .76)) + (255,)
        img.alpha_composite(s, (x - s.width // 2, feet - b[3]))
    stand('Villagers/mina_3', fx + 64, gy + 26)
    stand('Player/player_up_0', fx + 6, gy + 44)
    return img


def images(): return {**night_images(), 'demo_end': morning(), 'title_bg': title_bg(), 'title_logo_ko': logo(True), 'title_logo_en': logo(False), 'title_fire': fire_sheet()}


# ---------------------------------------------------------------- 상점: 이름 (폭, 높이, 배율, 불 자리 x y, 달 크기, 나, 글자 자리 x y)  없으면 글자 없음
SIZES = {
    'steam_header_920x430': (920, 430, 3, .80, .84, 26, None, .345, .40),
    'steam_small_462x174': (462, 174, 2, .5, 2.25, 30, None, .5, .43),
    'steam_main_1232x706': (1232, 706, 4, .77, .83, 34, -84, .36, .27),
    'steam_vertical_748x896': (748, 896, 3, .5, .82, 44, -92, .5, .15),
    'steam_library_600x900': (600, 900, 3, .52, .80, 44, -74, .5, .13),
    'steam_library_header_920x430': (920, 430, 3, .80, .84, 26, None, .345, .40),
    'steam_library_hero_3840x1240': (3840, 1240, 8, .62, .84, 34, -96, None, None),
    'steam_page_background_1438x810': (1438, 810, 4, .5, .80, 40, None, None, None),
    'itch_cover_630x500': (630, 500, 2, .5, .86, 34, -92, .5, .15),
}


NARROW = ('steam_vertical_748x896', 'steam_library_600x900', 'itch_cover_630x500')


def store():
    os.makedirs(OUT, exist_ok=True)
    marks = {'': logo(False), '_ko': logo(True)}
    for name, (w, h, k, tx, ty, mr, me, lx, ly) in SIZES.items():
        cw, ch = -(-w // k), -(-h // k)
        base = paint(cw, ch, round(cw * tx), round(ch * ty), mr, me)
        if 'background' in name: base = Image.eval(base.convert('RGB'), lambda v: int(v * .45)).convert('RGBA')
        for tail, l in marks.items():
            img = base.copy()
            if lx is None and tail: continue
            if lx is not None:
                if not tail and name in NARROW: l = logo(False, two=True)
                if l.width > cw: raise SystemExit(f'{name}: 이름이 넘침 {l.width} > {cw}')
                x = max(0, min(cw - l.width, round(cw * lx - l.width / 2)))
                img.alpha_composite(l, (x, max(1, round(ch * ly - l.height / 2))))
            img.resize((cw * k, ch * k), Image.NEAREST).crop((0, 0, w, h)).convert('RGB').save(os.path.join(OUT, name + tail + '.png'), optimize=True)
    for tail, l in marks.items():                             # 라이브러리 이름 그림 (바탕 투명)
        k = min(1280 // l.width, 720 // l.height)
        l.resize((l.width * k, l.height * k), Image.NEAREST).save(os.path.join(OUT, f'steam_library_logo{tail}.png'), optimize=True)


if __name__ == '__main__':
    import generate as G
    for n, i in images().items(): G.export_image('World', n, i)
    store()
