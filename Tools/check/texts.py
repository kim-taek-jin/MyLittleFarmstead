#!/usr/bin/env python3
"""한국어·영어 글의 짝 검사. 코드에 나란히 적힌 두 언어를 읽어 비교합니다.

  python3 Tools/check/texts.py            # 틀린 것 (있으면 1로 끝남). check.sh가 부름
  python3 Tools/check/texts.py --dump f   # 영어 글만 파일로 (맞춤법이나 원어민 검토용)

 - 한국어 글 옆에 영어가 없음, 영어 글에 한글이 섞임
 - 두 언어에서 누르는 키([E] 같은 것), 날씨나 개수처럼 끼워 넣는 값, 색 태그가 서로 다름
"""
import glob, os, re, sys
from collections import Counter

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SKIP = {'AutoTour.cs', 'DevKeys.cs'}      # 에디터와 개발 빌드에서만 도는 것
HANGUL = re.compile('[가-힣]')


def tokens(src):
    """주석을 뺀 토큰: ('s', 글, 줄) 또는 ('c', 글자, 줄). 끼워 넣는 값 {…}은 그대로 둠"""
    i, line, n = 0, 1, len(src)
    while i < n:
        c = src[i]
        if c == '\n': line += 1; i += 1; continue
        if src.startswith('//', i): i = src.find('\n', i) if src.find('\n', i) >= 0 else n; continue
        if src.startswith('/*', i): j = src.find('*/', i) + 2; line += src.count('\n', i, j); i = j; continue
        if c == "'": i = src.index("'", i + (2 if src[i + 1] != '\\' else 3)) + 1; continue
        m = re.compile(r'(\$@|@\$|\$|@)?"').match(src, i)
        if m:
            pre, at, i = m[1] or '', line, m.end()
            start, depth = i, 0
            while True:
                if depth and src[i] == '"':       # 끼워 넣는 값 안의 글
                    i += 1
                    while src[i] != '"': i += 2 if src[i] == '\\' else 1
                elif '$' in pre and src.startswith('{{', i) and not depth: i += 1
                elif '$' in pre and src[i] == '{': depth += 1
                elif depth and src[i] == '}': depth -= 1
                elif src[i] == '\\' and '@' not in pre: i += 1
                elif src[i] == '"':
                    if '@' in pre and src.startswith('""', i): i += 1
                    else: break
                if src[i] == '\n': line += 1
                i += 1
            yield ('s', src[start:i], at, '$' in pre); i += 1; continue
        if not c.isspace(): yield ('c', c, line, False)
        i += 1


def args(toks, k):
    """k = 여는 괄호 뒤. 인자마다 (그 안의 글 목록, 줄)"""
    out, cur, depth = [], [], 0
    at = toks[k][2]
    while k < len(toks):
        t = toks[k]
        if t[0] == 'c' and t[1] in '([{': depth += 1
        elif t[0] == 'c' and t[1] in ')]}':
            if depth == 0: out.append(cur); return out, at
            depth -= 1
        elif t[0] == 'c' and t[1] == ',' and depth == 0: out.append(cur); cur = []; k += 1; continue
        cur.append(t); k += 1
    return out, at


def marks(text, holes):
    keys = Counter(re.findall(r'\[(?:[A-Z]|Esc|Space|Shift|F\d+|\d)\]', text))
    tags = Counter(re.findall(r'</?(?:color|size)[^>]*>', text))
    return keys, tags


def main():
    bad, english, pairs = [], [], 0
    for p in sorted(glob.glob(os.path.join(ROOT, 'Assets', 'Script', '**', '*.cs'), recursive=True)):
        name = os.path.basename(p)
        if name in SKIP: continue
        src = open(p, encoding='utf-8-sig').read()
        lines = src.split('\n')
        toks = list(tokens(src))
        used = set()
        for k, t in enumerate(toks):
            if t[1] != '(' or t[0] != 'c': continue
            before = ''.join(x[1] for x in toks[max(0, k - 5):k] if x[0] == 'c')
            if not (before.endswith('Loc.T') or re.search(r'(^|[^A-Za-z_.])(L|T)$', before) or before in ('L', 'T')): continue
            a, at = args(toks, k + 1)
            if len(a) != 2: continue
            en, ko = [''.join(x[1] for x in part if x[0] == 's') for part in a]
            if not en and not ko: continue
            pairs += 1
            used.update(id(x) for part in a for x in part)
            where = f'{name}:{at}'
            if en: english.append((where, en))
            plain = re.sub(r'\{[^{}]*\}', '', en)
            if HANGUL.search(plain): bad.append(f'{where} 영어 글에 한글: {en[:60]}')
            if not ko: continue
            ke, te = marks(en, 0); kk, tk = marks(ko, 0)
            if set(ke) != set(kk): bad.append(f'{where} 누르는 키가 다름: {sorted(ke)} / {sorted(kk)}')
            if te != tk: bad.append(f'{where} 색·크기 태그가 다름: {dict(te - tk)} / {dict(tk - te)}')
        prev = None
        for k, t in enumerate(toks):
            if t[0] != 's': continue
            # ("영어", "한국어")처럼 바로 앞이 영어 짝이면 됨. 인스펙터 설명글, 기록, 따로 Loc.Ko를 보고 고르는 줄은 빼고
            own = re.sub(r'\{[^{}]*\}', '', t[1])
            if len(own) < 2: own = ''      # 은/는 같은 조사
            if HANGUL.search(own) and id(t) not in used and prev and not HANGUL.search(prev[1]) and re.search('[A-Za-z]', prev[1]) and id(prev) not in used:
                english.append((f'{name}:{prev[2]}', prev[1])); pairs += 1
            elif HANGUL.search(own) and id(t) not in used and not re.search(r'\[(Header|Tooltip|TextArea)|Debug\.Log|Loc\.Ko|new\[\] \{', lines[t[2] - 1]):
                bad.append(f'{name}:{t[2]} 영어 짝이 없는 한국어: {t[1][:60]}')
            prev = t
    if '--dump' in sys.argv:
        with open(sys.argv[sys.argv.index('--dump') + 1], 'w', encoding='utf-8') as f:
            f.writelines(f'{w}\t{e}\n' for w, e in english)
    for b in bad: print('  ' + b)
    print(f'짝 {pairs}, 문제 {len(bad)}')
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main())
