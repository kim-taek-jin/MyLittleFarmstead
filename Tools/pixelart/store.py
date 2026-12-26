"""상점 그림 (F-5c): 스팀, itch.io에 올릴 대표 그림들.

왼쪽은 아직 회색 겨울, 오른쪽은 색이 돌아온 가을인 우리 집. 게임에 나오는 그림과 같은 점으로 그리고,
크기마다 정수배로만 키움 (흐려지거나 점 크기가 섞이지 않게). 글씨는 게임 이름만.
  python3 Tools/pixelart/store.py   ->  Docs/store/art/*.png
"""
import math
import os
from PIL import Image, ImageDraw, ImageFont

import forest
import kvillage as K
from pixel import seeded

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
ART = os.path.join(ROOT, 'Assets', 'Resources', 'PixelArt')
OUT = os.path.join(ROOT, 'Docs', 'store', 'art')
FONT = os.path.join(ROOT, 'Assets', 'Resources', 'Fonts', 'PixelifySans-Regular.ttf')
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

# 그림판: 집 한가운데가 (CX, GY). 크기마다 필요한 만큼 잘라 씀
W, H, CX, GY = 620, 400, 310, 250


def art(rel):
    return Image.open(os.path.join(ART, rel + '.png')).convert('RGBA')


def canvas_image(c):
    img = Image.new('RGBA', (c.w, c.h))
    for y in range(c.h):
        for x in range(c.w):
            p = c.get(x, y)
            if p: img.putpixel((x, y), tuple(p) if len(p) == 4 else tuple(p) + (255,))
    return img


def ladder(px, x, y, t, cols):
    """t(0..1)에 따라 cols를 차례로, 사이는 점무늬로"""
    v = max(0.0, min(0.9999, t)) * (len(cols) - 1)
    i = int(v)
    px[x, y] = cols[i + 1 if (v - i) * 16 > BAYER[y % 4][x % 4] else i] + (255,)


def ground(winter):
    img = Image.new('RGBA', (W, H))
    px = img.load()
    sky = [(150, 160, 178), (182, 190, 202), (214, 218, 224)] if winter else [(104, 160, 196), (150, 194, 206), (222, 218, 180), (250, 208, 140)]
    for y in range(GY):
        for x in range(W): ladder(px, x, y, y / (GY - 50), sky)
    if not winter:                                                          # 납작한 구름
        for cx, cy, w in ((420, 52, 60), (520, 92, 46), (366, 112, 34), (590, 40, 40)):
            for i, (dx, ww) in enumerate(((10, w * .5), (0, w), (-8, w * 1.2))):
                for x in range(int(cx + dx - ww / 2), int(cx + dx + ww / 2)):
                    for y in range(cy + i * 4, cy + i * 4 + 4):
                        if 0 <= x < W: px[x, y] = ((252, 240, 214) if i < 2 else (240, 214, 178)) + (255,)
    ridges = [(GY - 74, 34, (150, 158, 172), (116, 146, 150)), (GY - 48, 28, (120, 128, 142), (136, 128, 84)), (GY - 26, 16, (98, 106, 116), (120, 112, 48))]
    for k, (base, amp, cold, warm) in enumerate(ridges):
        col = cold if winter else warm
        lit = tuple(min(255, c + 22) for c in col)
        for x in range(W):
            top = int(base - amp * (.55 * math.sin(x / 57 + k * 2.1) + .35 * math.sin(x / 21 + k) + .1 * math.sin(x / 6)))
            for y in range(top, GY): px[x, y] = (lit if y < top + 3 else col) + (255,)
            if winter and k < 2:
                for y in range(top, top + 3 - k): px[x, y] = (226, 230, 236, 255)
    grass = [(196, 200, 208), (206, 210, 216), (184, 188, 198)] if winter else [(164, 146, 60), (174, 156, 68), (150, 134, 54)]
    yard = [(176, 178, 186), (188, 190, 198), (164, 166, 176)] if winter else [(182, 150, 104), (192, 160, 114), (168, 136, 92)]
    rnd = seeded(11)
    for y in range(GY - 22, H):
        for x in range(W):
            edge = 176 + 6 * math.sin(y / 9) + (y - GY) * .3
            c = yard if abs(x - CX) < edge and y > GY - 14 else grass
            n = rnd.random()
            px[x, y] = c[1 if n > .965 else 2 if n < .03 else 0] + (255,)
    return img


def put(img, s, x, feet, flip=False):
    """발끝 가운데를 (CX + x, GY + feet)에"""
    if flip: s = s.transpose(Image.FLIP_LEFT_RIGHT)
    box = s.getbbox()
    img.alpha_composite(s, (int(CX + x - s.width / 2), int(GY + feet - box[3])))


def scene(winter):
    img = ground(winter)
    pine = art('World/tree_winter' if winter else 'World/tree_autumn')
    for i, x in enumerate(range(-318, 320, 24)): put(img, pine, x + (i * 7) % 9, -12 + (i * 5) % 7, i % 3 == 0)
    wall = canvas_image(K.stone_wall_h(96, 3))
    for x in (-226, -130, 130, 226): put(img, wall, x, 0)
    persimmon = art('World/orchard_persimmon_bare_winter' if winter else 'World/orchard_persimmon_fruit')
    apple = art('World/orchard_apple_bare_winter' if winter else 'World/orchard_apple_fruit')
    pear = art('World/orchard_pear_bare_winter' if winter else 'World/orchard_pear_fruit')
    put(img, apple, -178, 8); put(img, pear, 258, 6)
    put(img, art('World/cottage_color_winter' if winter else 'World/cottage_color'), 0, 6)
    put(img, persimmon, -100, 12); put(img, persimmon, 100, 12)
    put(img, canvas_image(K.jangdokdae()), 168, 14)
    if not winter:
        put(img, art('World/meju_rack_dried'), 232, 40)
        put(img, art('World/pepper_mat_0'), 158, 62)
    # 평상: 게임 속 그림 둘을 이어 넓게. 셋이 앉아 있음
    bench = canvas_image(K.pyeongsang())
    put(img, bench, 26, 47); put(img, bench, 74, 47)
    for who, x in (('Player/player_sit', 20), ('Villagers/rosa_sit_3', 47), ('Villagers/mina_sit_3', 86)): put(img, art(who), x, 36)
    put(img, art('World/tteok_plate'), 67, 38)
    return img


def suitcase(img):
    import opening
    put(img, canvas_image(opening._suitcase()), -68, 44)
    snow = (150, 152, 162, 255)                                              # 대문에서 걸어온 발자국
    for i in range(9):
        x, y = CX - 86 - i * 17, GY + 48 + int(6 * math.sin(i)) + i * 3
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (6, 4), (7, 4), (6, 5), (7, 5)): img.putpixel((x + dx, y + dy), snow)


def key(seam=-30):
    """회색과 색을 비스듬한 점무늬 경계로 이은 한 장"""
    cold, warm = scene(True), scene(False)
    suitcase(cold)
    cold = forest.gray(cold, .96)
    a, b = cold.load(), warm.load()
    for y in range(H):
        line = CX + seam - (y - GY) * .3 + 7 * math.sin(y / 17) + 3 * math.sin(y / 6)
        for x in range(W):
            if (line - x + 9) / 18 * 16 > BAYER[y % 4][x % 4] + .5: b[x, y] = a[x, y]
    return warm


# ---------------------------------------------------------------- 게임 이름
def word(text, size):
    f = ImageFont.truetype(FONT, size)
    x0, y0, x1, y1 = f.getbbox(text)
    m = Image.new('1', (x1 - x0 + 2, y1 - y0 + 2))
    d = ImageDraw.Draw(m); d.fontmode = '1'
    d.text((1 - x0, 1 - y0), text, fill=1, font=f)
    return m.crop(m.getbbox())


def logo(size, one_line=False):
    """첫 줄은 눈빛 흰색, 둘째 줄은 감빛 금색. 어두운 테두리와 아래 그림자"""
    lines = [word('My Little Farmstead', size)] if one_line else [word('My Little', round(size * .72)), word('Farmstead', size)]
    gap, pad = max(2, size // 9), 3 + size // 16
    w = max(l.width for l in lines) + pad * 2
    h = sum(l.height for l in lines) + gap * (len(lines) - 1) + pad * 2
    img = Image.new('RGBA', (w, h)); px = img.load()
    face, y = {}, pad
    for i, l in enumerate(lines):
        x0 = (w - l.width) // 2
        gold = one_line or i == 1
        for yy in range(l.height):
            for xx in range(l.width):
                if not l.getpixel((xx, yy)): continue
                t = yy / l.height
                face[x0 + xx, y + yy] = ((255, 226, 132) if t < .3 else (255, 196, 72) if t < .72 else (236, 146, 48)) if gold else ((255, 252, 242) if t < .6 else (222, 220, 222))
        y += l.height + gap
    r = max(1, size // 16)
    for (x, yy) in face:
        for dy in range(-r, r + 1 + r):
            for dx in range(-r, r + 1):
                if 0 <= x + dx < w and 0 <= yy + dy < h: px[x + dx, yy + dy] = (44, 24, 18, 255)
    for p, c in face.items(): px[p] = c + (255,)
    return img


# 이름: (폭, 높이, 배율, 집이 놓이는 자리 x y (0..1))
SIZES = {
    'steam_header_920x430': (920, 430, 2, .5, .765),
    'steam_small_462x174': (462, 174, 2, .5, 1.12),
    'steam_main_1232x706': (1232, 706, 3, .5, .785),
    'steam_vertical_748x896': (748, 896, 4, .42, .72),
    'steam_library_600x900': (600, 900, 3, .43, .66),
    'steam_library_header_920x430': (920, 430, 2, .5, .765),
    'steam_library_hero_3840x1240': (3840, 1240, 8, .5, .66),
    'steam_page_background_1438x810': (1438, 810, 3, .5, .60),
    'itch_cover_630x500': (630, 500, 3, .42, .72),
}
TITLE = {      # 글자 크기, 글자 가운데 자리 (0..1). 여기 없는 그림에는 글자 없음
    'steam_header_920x430': (48, .5, .20), 'steam_library_header_920x430': (48, .5, .20),
    'steam_small_462x174': (38, .5, .5), 'steam_main_1232x706': (54, .5, .20),
    'steam_vertical_748x896': (31, .5, .20), 'steam_library_600x900': (33, .5, .17), 'itch_cover_630x500': (30, .5, .14),
}


def make():
    os.makedirs(OUT, exist_ok=True)
    base = key()
    for name, (w, h, k, hx, hy) in SIZES.items():
        cw, ch = -(-w // k), -(-h // k)
        x0, y0 = round(CX - cw * hx), round(GY - ch * hy)
        x0 = max(0, min(W - cw, x0)); y0 = max(0, min(H - ch, y0))
        img = base.crop((x0, y0, x0 + cw, y0 + ch))
        if 'background' in name:                                           # 글 뒤에 깔리므로 어둡고 잔잔하게
            img = Image.eval(img.convert('RGB'), lambda v: int(v * .38)).convert('RGBA')
        if name in TITLE:
            size, tx, ty = TITLE[name]
            l = logo(size)
            if l.width > cw - 4: raise SystemExit(f'{name}: 이름이 넘침 {l.width} > {cw}')
            img.alpha_composite(l, (round(cw * tx - l.width / 2), max(2, round(ch * ty - l.height / 2))))
        img.resize((cw * k, ch * k), Image.NEAREST).crop((0, 0, w, h)).convert('RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    l = logo(52)                                                            # 라이브러리 이름 그림 (바탕 투명)
    k = min(1280 // l.width, 720 // l.height)
    l.resize((l.width * k, l.height * k), Image.NEAREST).save(os.path.join(OUT, 'steam_library_logo.png'), optimize=True)


if __name__ == '__main__':
    make()
