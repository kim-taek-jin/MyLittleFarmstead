#!/usr/bin/env python3
"""씬 파일(.unity) 검사: 유니티 없이, 연결이 끊긴 곳과 꼭 있어야 할 물체를 확인.

  python3 Tools/check/scenes.py          # 문제가 있으면 줄마다 적고 1로 끝남
"""
import glob, os, re, sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
REF = re.compile(r'\{fileID: (-?\d+)\}')          # guid가 없는 것 = 같은 씬 안의 연결
# 코드가 이름으로 찾거나 씬에만 있는 것 (Docs/SCENE_AUDIT.md의 "쓰임")
NEED = {
    'Farm': ['Main Camera', 'GameManager', 'AudioManager', 'Player', 'Grid', 'Global Light 2D', 'Directional Light', 'BackGroundFarm_0',
             'HomePortal', 'MarketPortal', 'well_0', 'Storage', 'CraftingManager', 'Canvas', 'CraftingPanel', 'StoragePanel', 'GameOverPanel',
             'HotbarPanel', 'Wood', 'Stone', 'Apple'],
    'Home': ['Main Camera', 'BackGroundHome_0', 'Bed', 'FarmPortal'],
    'Market': ['Main Camera', 'BackGroundMarket_0', 'Shopkeeper', 'Canvas', 'ShopPanel', 'FarmPortal', 'Exit_0'],
    'MiniGame': ['Main Camera', 'BGMG_0', 'MiniGameManager', 'Canvas', 'HagglePanel', 'ResultText', 'SuccessZone'],
}


def load(path):
    """(머리말, [[종류, 번호, 글, 프리팹에서 온 껍데기인지]])"""
    with open(path, encoding='utf-8', newline='') as f:
        parts = re.split(r'(?m)^(?=--- !u!)', f.read())
    docs = []
    for p in parts[1:]:
        m = re.match(r'--- !u!(\d+) &(-?\d+)( stripped)?', p)
        docs.append([m[1], m[2], p, bool(m[3])])
    return parts[0], docs


def field(text, name):
    m = re.search(r'(?m)^  ' + name + r': \{fileID: (-?\d+)', text)
    return m[1] if m else None


def children(text):
    m = re.search(r'(?m)^  m_Children:\n((?:  - \{fileID: -?\d+\}\n)*)', text)
    return REF.findall(m[1]) if m else []


def check(path):
    name = os.path.basename(path)[:-6]
    _, docs = load(path)
    bad, by = [], {}
    for d in docs:
        if d[1] in by: bad.append(f'번호가 겹침 {d[1]}')
        by[d[1]] = d
    names, roots = set(), []
    for kind, i, text, stripped in docs:
        for r in REF.findall(text):
            if r != '0' and r not in by: bad.append(f'{i}(종류 {kind})가 없는 물체 {r}를 가리킴')
        if stripped: continue
        if kind == '1':
            m = re.search(r'(?m)^  m_Name: (.*)', text)
            names.add(m[1].strip())
            for c in re.findall(r'- component: \{fileID: (-?\d+)\}', text):
                if c in by and field(by[c][2], 'm_GameObject') != i: bad.append(f'{m[1]}의 부품 {c}가 다른 물체 것')
        elif kind == '1001':
            names.update(re.findall(r'propertyPath: m_Name\n\s+value: (.*)', text))
            if field(text, '  m_TransformParent') == '0': roots.append(i)
        else:
            go = field(text, 'm_GameObject')
            if go == '0': bad.append(f'부품 {i}(종류 {kind})에 주인이 없음')
            if go and go != '0' and go in by and not by[go][3] and '- component: {fileID: ' + i + '}' not in by[go][2]: bad.append(f'부품 {i}가 물체 {go}의 목록에 없음')
            if kind in ('4', '224'):
                father = field(text, 'm_Father')
                if father == '0': roots.append(i)
                elif father in by and i not in children(by[father][2]): bad.append(f'{i}가 부모 {father}의 목록에 없음')
                for c in children(text):
                    if c in by and not by[c][3] and field(by[c][2], 'm_Father') != i: bad.append(f'자식 {c}의 부모가 {i}가 아님')
    listed = [REF.findall(d[2]) for d in docs if d[0] == '1660057539']
    if listed and sorted(listed[0]) != sorted(roots): bad.append(f'맨 위 물체 목록이 다름: {set(listed[0]) ^ set(roots)}')
    for need in NEED.get(name, []):
        if need not in names: bad.append(f'꼭 있어야 할 물체가 없음: {need}')
    return len(docs), bad


if __name__ == '__main__':
    fail = 0
    for path in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'Scenes', '*.unity'))):
        n, bad = check(path)
        for b in bad: print(f'  {os.path.basename(path)}: {b}')
        fail += len(bad)
    print(f'문제 {fail}')
    sys.exit(1 if fail else 0)
