#!/usr/bin/env python3
"""출시 파일에 들어가면 안 되는 것과 빌드 설정 검사.

  python3 Tools/check/release.py           # 지금 틀린 것 (있으면 1로 끝남). check.sh가 부름
  python3 Tools/check/release.py --final   # 출시 바로 전: 아직 정하지 않은 것까지
"""
import glob, os, re, sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
read = lambda p: open(os.path.join(ROOT, p), encoding='utf-8', errors='replace').read()
# 우리가 만들었거나 사용권을 아는 그림만. 다른 그림을 넣으면 출처를 확인하고 여기에 더하기
SPRITES = {'BGMG', 'BackGroundFarm', 'BackGroundHome', 'BackGroundMarket', 'Box', 'Exit', 'Rock', 'Shopkeeper', 'Tree', 'bed_sprite_preview',
           'character', 'well', 'spr_Dirt', 'spr_Sprout', 'yellow_border', 'yellow_border_32_thick3'}
FONTS = {'LiberationSans.ttf': 'LiberationSans - OFL.txt', 'Galmuri11.ttf': 'Galmuri-OFL.txt', 'PixelifySans-Regular.ttf': 'OFL.txt'}


def check(final):
    bad = []
    ps = read('ProjectSettings/ProjectSettings.asset')
    get = lambda k: (re.search(r'(?m)^  ' + k + r': ?(.*)$', ps) or ['', ''])[1].strip()
    if get('companyName') in ('', 'DefaultCompany'): bad.append('회사 이름이 DefaultCompany')
    if get('productName') != 'Moonhouse': bad.append('게임 이름이 Moonhouse가 아님: ' + get('productName'))
    if 'DefaultCompany' in ps: bad.append('앱 식별자(applicationIdentifier)에 DefaultCompany')
    if get('m_ShowUnitySplashScreen') != '0': bad.append('유니티 로고 화면이 켜짐')
    icon = re.search(r'm_BuildTargetIcons:\n  - m_BuildTarget: \n    m_Icons:\n    - serializedVersion: 2\n      m_Icon: \{fileID: 2800000, guid: (\w+)', ps)
    meta = os.path.join('Assets', 'Icon', 'app_icon.png.meta')
    if not icon or not os.path.exists(os.path.join(ROOT, meta)) or icon[1] not in read(meta): bad.append('게임 아이콘이 연결되지 않음')
    demo = read('Assets/Script/DemoConfig.cs')
    version = re.search(r'Version = "([^"]*)"', demo)[1]
    if get('bundleVersion') != version: bad.append(f"버전이 다름: 빌드 {get('bundleVersion')}, 화면 {version}")

    # Shader.Find로만 찾는 셰이더는 '항상 넣기' 목록에 없으면 빌드에서 빠짐 (에디터에서는 멀쩡함)
    always = read('ProjectSettings/GraphicsSettings.asset').split('m_AlwaysIncludedShaders:')[1].split('m_PreloadedShaders')[0]
    known = {'Universal Render Pipeline/2D/Sprite-Unlit-Default': '13c02b14c4d048fa9653293d54f6e0e1'}
    for p in glob.glob(os.path.join(ROOT, 'Assets', 'Script', '**', '*.cs'), recursive=True):
        for s in re.findall(r'Shader\.Find\("([^"]+)"\)', open(p, encoding='utf-8').read()):
            if known.get(s, '?') not in always: bad.append(f'빌드에서 빠질 셰이더: {s} ({os.path.basename(p)})')
    for p in glob.glob(os.path.join(ROOT, 'Assets', 'Scenes', '*.unity')):
        if re.search(r'(?m)^  demoMode: 1', open(p, encoding='utf-8').read()): bad.append('정식판도 체험판이 됨 (Demo Mode가 켜져 있음): ' + os.path.basename(p))

    art = os.path.join(ROOT, 'Assets', 'Resources', 'PixelArt') + os.sep
    for p in glob.glob(os.path.join(ROOT, 'Assets', '**', '*'), recursive=True):
        base, ext = os.path.splitext(os.path.basename(p)); rel = os.path.relpath(p, ROOT)
        if ext.lower() in ('.png', '.jpg', '.jpeg', '.psd', '.gif', '.tga') and not p.startswith(art) and base != 'app_icon' and base not in SPRITES:
            bad.append('출처를 모르는 그림: ' + rel)
        if ext.lower() in ('.ttf', '.otf') and not os.path.exists(os.path.join(os.path.dirname(p), FONTS.get(base + ext, '?'))):
            bad.append('사용권 파일이 없는 글꼴: ' + rel)
    shown = re.findall(r'\("[^"]+", "([\w-]+)", "[^"]+", "[^"]+"\),', read('Assets/Script/HelpScreen.cs'))      # 게임 안 사용권 화면이 여는 파일
    for f in ('Galmuri-OFL', 'OFL', 'LiberationSans-OFL'):
        if f not in shown or not os.path.exists(os.path.join(ROOT, 'Assets/Resources/Fonts', f + '.txt')): bad.append('게임 안에서 볼 수 없는 글꼴 사용권: ' + f)
    if final:
        if get('companyName') == 'MyLittleFarmstead' and 'Maker = ""' in read('Assets/Script/EndingState.cs'): bad.append('제작자 이름을 아직 안 정함 (companyName, Ending.Maker, SaveMove의 OldNames)')
        if re.search(r'StoreUrl = "https://itch.io/"', demo): bad.append('가게 주소(DemoConfig.StoreUrl)가 임시 주소')
    return bad


if __name__ == '__main__':
    bad = check('--final' in sys.argv)
    for b in bad: print('  ' + b)
    print(f'문제 {len(bad)}')
    sys.exit(1 if bad else 0)
