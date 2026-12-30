"""앱 아이콘: 보름달 앞에서 타오르는 달집.

64x64 칸으로 그리고 같은 크기의 칸으로만 키움 (흐려지지 않게). 작게 줄여도 보이게 달과 달집 둘만 크게.
  python3 Tools/pixelart/icon.py   ->  Assets/Icon/app_icon.png (1024x1024)
"""
import hashlib
import math
import os
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
N = 64                      # 칸 수
SCALE = 16                  # 64 x 16 = 1024

SKY = ['#14173c', '#1f2050', '#322a66', '#4a3576']                 # 위 -> 아래
MOON = ['#fff9e4', '#f8eccb', '#e4d2a4']
FIRE = ['#8a2a28', '#d8481f', '#f58228', '#ffc34c', '#fff0ae']     # 가장자리 -> 속
POLE, OUT = '#4a1a1e', '#2a1022'


def rgb(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def tile():
    """둥근 네모 바탕. 유니티가 맥과 윈도우 아이콘을 같은 그림으로 만들므로 둘레를 조금 비움."""
    px = {}
    a, b = 3, N - 4
    cut = [7, 5, 4, 3, 2, 1, 1]             # 모서리 계단
    for y in range(a, b + 1):
        d = min(y - a, b - y)
        c = cut[d] if d < len(cut) else 0
        for x in range(a + c, b - c + 1):
            px[x, y] = rgb(SKY[min(3, y // 12)]) if y < 48 else rgb('#5a5888')
    return px


def tongues(x):
    """x에서 불꽃 끝의 높이 (y). 가운데가 가장 높고 양옆으로 갈라진 혀"""
    top = 99
    for tip, y, half, foot in ((33, 7, 9, 40), (23, 21, 7, 48), (42, 19, 7, 48), (15, 37, 5, 53), (49, 36, 5, 53)):
        d = abs(x - tip) / half
        if d < 1: top = min(top, y + (foot - y) * d ** 1.35)
    return top


def draw():
    img = Image.new('RGBA', (N, N), (0, 0, 0, 0))
    base = tile()
    px = dict(base)
    put = lambda x, y, c: px.__setitem__((x, y), rgb(c)) if (x, y) in base else None
    for x, y in ((9, 10), (13, 19), (54, 9), (57, 25), (7, 29)): put(x, y, '#c8c4e8')
    for y in range(N):
        for x in range(N):
            d = math.hypot(x - 32, y - 27)
            if d < 22.5: put(x, y, MOON[2] if d > 20 and x - 32 + y - 27 > 6 else MOON[0] if math.hypot(x - 27, y - 22) < 16 else MOON[1])
            if math.hypot((x - 32) / 26, (y - 54) / 6) < 1 and y >= 48: put(x, y, '#f0a050' if math.hypot((x - 32) / 19, (y - 54) / 4) < 1 else '#b0687a')
    for cx, cy, r in ((19, 21, 3.2), (24, 12, 2.2), (47, 27, 2.6), (43, 12, 1.8)):
        for y in range(N):
            for x in range(N):
                if math.hypot(x - cx, y - cy) < r: put(x, y, MOON[2])
    fire = {}
    for x in range(8, 57):                                                # 불: 달집을 감싸고 위로
        top, foot = tongues(x), 54
        for y in range(8, foot + 1):
            tent = abs(x - 32) <= 2 + (y - 16) * .47 and y >= 16
            if y >= top or tent: fire[x, y] = 1
    for x, y in fire:                                                     # 가장자리에서 안쪽으로 밝아짐
        d = min([12] + [math.hypot(x - a, y - b) for a in range(x - 11, x + 12) for b in range(y - 11, min(y + 12, 55)) if (a, b) not in fire])
        d += 1.1 * math.sin(x * .9 + y * .22) - max(0, y - 44) * .12
        put(x, y, FIRE[0 if d < .6 else 1 if d < 2.6 else 2 if d < 5.6 else 3 if d < 11 else 4])
    for y in range(17, 55):                                               # 집의 뼈대: 엇갈려 묶은 기둥
        s = (y - 20) * .47
        for t in (-1, 1):
            for w in (0, 1): put(int(31.5 + t * s) + w, y, POLE)
        if y in (38, 39):
            for x in range(int(32 - s), int(33 + s)): put(x, y, POLE)
    for y in range(44, 55):                                               # 문: 달을 보고 열린 자리
        for x in range(27, 38):
            if y > 45 or 29 <= x <= 35: put(x, y, POLE if x in (27, 28, 36, 37) or y < 46 else FIRE[4])
    for x, y in ((21, 52), (24, 47), (41, 50), (43, 53), (33, 27), (30, 33), (36, 35), (25, 43), (40, 44)):      # 짚 매듭
        for dy in (0, 1): put(x, y + dy, FIRE[2])
    edge = {(x + dx, y + dy) for x, y in fire for dx, dy in ((1, 0), (-1, 0), (0, -1))} - set(fire)
    for x, y in edge: put(x, y, OUT)
    for x, y in ((21, 9), (44, 6), (50, 16), (13, 27)): put(x, y, FIRE[2])
    for p, c in px.items(): img.putpixel(p, c + (255,))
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
