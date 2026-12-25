"""앱 아이콘: 반은 아직 회색, 반은 색이 돌아온 감 하나.

64x64 칸으로 그리고 같은 크기의 칸으로만 키움 (흐려지지 않게).
  python3 Tools/pixelart/icon.py   ->  Assets/Icon/app_icon.png (1024x1024)
"""
import hashlib
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
N = 64                      # 칸 수
SCALE = 16                  # 64 x 16 = 1024

OUT = '#2a1a14'
BODY = ['#8f3412', '#c2541a', '#e0701f', '#ee8f33', '#ffb95a']     # 어두움 -> 밝음
LEAF = ['#1f4527', '#356b34', '#5a9640', '#92c262']
BG_TOP, BG_LOW = '#f3e2b8', '#e6cc94'


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def gray(c):
    v = int(0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2])
    return (int(v * 0.93), int(v * 0.95), min(255, int(v * 1.02)))


def tile():
    """둥근 네모 바탕. 유니티가 맥과 윈도우 아이콘을 같은 그림으로 만들므로 둘레를 조금 비움."""
    px = {}
    a, b = 3, N - 4
    cut = [7, 5, 4, 3, 2, 1, 1]             # 모서리 계단
    for y in range(a, b + 1):
        d = min(y - a, b - y)
        c = cut[d] if d < len(cut) else 0
        for x in range(a + c, b - c + 1):
            px[x, y] = rgb(BG_TOP) if y < 44 else rgb(BG_LOW)
    return px


def persimmon():
    """가로로 넓적한 감. 빛은 위에서 (어느 쪽 반도 어둡지 않게), 밝은 면은 둥글게."""
    px, cx = {}, 31.5
    half = [8, 13, 16, 18, 19, 20, 21, 22, 22, 23, 23, 23, 23, 23, 23, 23, 22, 22, 22, 21, 21, 20, 19, 18, 17, 15, 13, 11, 8, 4]
    top = 21
    for i, h in enumerate(half):
        y = top + i
        for x in range(int(cx - h + .5), int(cx + h + .5)):
            u, v = (x - cx) / 23.0, (i - 14.5) / 15.0
            lit = ((u - .30) / 1.0) ** 2 + ((v + .38) / .95) ** 2           # 밝은 곳은 오른쪽 어깨
            t = 4 if lit < .07 else 3 if lit < .32 else 2 if lit < .85 else 1 if lit < 1.75 else 0
            px[x, y] = rgb(BODY[t])
            if (u * u + v * v) > .80 and u > .3 and v > .35: px[x, y] = rgb(BODY[1])   # 오른쪽 아래 되비친 빛
    for x, y in ((41, 27), (42, 27), (43, 28), (44, 29), (44, 30)):
        px[x, y] = rgb('#ffe0a0')
    # 꼭지: 위에서 본 네 잎. 가운데 (31.5, 25)에서 왼쪽, 오른쪽, 앞, 뒤로
    leaf = {20: [(29, 34)], 21: [(28, 35)], 22: [(20, 24), (28, 35), (39, 43)], 23: [(17, 46)], 24: [(16, 47)], 25: [(18, 45)],
            26: [(21, 42)], 27: [(24, 39)], 28: [(27, 36)], 29: [(27, 36)], 30: [(28, 35)], 31: [(29, 34)], 32: [(31, 32)]}
    shape = {(x, y) for y, spans in leaf.items() for l, r in spans for x in range(l, r + 1)}
    for x, y in shape:
        under = (x, y + 1) not in shape
        px[x, y] = rgb(LEAF[0 if under else 3 if (x, y - 1) not in shape else 2 if y < 26 else 1])
        if under and (x, y + 1) in px: px[x, y + 1] = rgb(BODY[0])          # 잎 그림자
    for x, y in [(x, 24) for x in range(20, 44)] + [(31, y) for y in range(26, 31)]:
        if (x + y) % 3: px[x, y] = rgb(LEAF[1])                            # 잎맥
    for y in range(13, 25):                                               # 가지
        x0 = 31 + (y < 20) + (y < 16)
        for x in range(x0, x0 + 3):
            px[x, y] = rgb('#a87a4a' if x == x0 else '#7a4f2a' if x == x0 + 1 else '#4f3019')
    for x in range(31, 37): px[x, 12] = rgb('#8a623c')
    edge = {(x + dx, y + dy) for x, y in px for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - set(px)
    for p in edge: px[p] = rgb(OUT)
    return px


# 색이 돌아오는 경계: 위에서 아래로 물결치는 선 (게임 속 엔딩 방의 번짐과 같은 느낌)
WAVE = [0, 0, 1, 2, 2, 3, 3, 3, 2, 1, 0, -1, -2, -3, -3, -3, -2, -2, -1, 0, 1, 1]


def draw():
    img = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    px = tile()
    for x in range(14, 50):                                               # 바닥 그림자
        for y in range(50, 54):
            if ((x - 31.5) / 18.0) ** 2 + ((y - 51.5) / 2.2) ** 2 < 1: px[x, y] = rgb('#c4a066')
    px.update(persimmon())
    for (x, y), c in px.items():
        line = 28 + WAVE[(y // 2) % len(WAVE)]
        still = x < line or (x == line + 1 and y % 5 == 0)
        img.putpixel((x, y), (gray(c) if still else c) + (255,))
    return img


META = open(os.path.join(HERE, 'generate.py'), encoding='utf-8').read().split('META = """', 1)[1].split('"""', 1)[0]

if __name__ == '__main__':
    folder = os.path.join(ROOT, 'Assets', 'Icon')
    os.makedirs(folder, exist_ok=True)
    img = draw().resize((N * SCALE, N * SCALE), Image.NEAREST)
    img.save(os.path.join(folder, 'app_icon.png'), optimize=True)
    guid = hashlib.md5(b'mylittlefarmstead/Assets/Icon/app_icon.png').hexdigest()
    with open(os.path.join(folder, 'app_icon.png.meta'), 'w', newline='\n') as f:
        f.write(META.format(guid=guid, sprite_id=hashlib.md5(guid.encode()).hexdigest()))
    print(guid)
