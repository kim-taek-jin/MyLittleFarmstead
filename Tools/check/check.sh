#!/usr/bin/env bash
# 게임 스크립트 검사: 1) Unity 없이 컴파일  2) 씬 파일  3) 로직 테스트
#   bash Tools/check/check.sh          모두
#   bash Tools/check/check.sh compile  컴파일만
# 필요한 것: .NET 8 SDK (Ubuntu: apt-get install dotnet-sdk-8.0, 맥: brew install dotnet@8)
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
BUILD="$HERE/.build"
command -v dotnet >/dev/null || { echo "dotnet이 없습니다. README.md를 보세요."; exit 2; }

# Unity 6에만 있는 이름을 참조 어셈블리(2021.3)의 이름으로 바꾼 복사본
rm -rf "$BUILD/src" && mkdir -p "$BUILD/src"
find "$ROOT/Assets/Script" -name '*.cs' -print0 | while IFS= read -r -d '' f; do
  rel="${f#$ROOT/Assets/Script/}"; mkdir -p "$BUILD/src/$(dirname "$rel")"
  sed -e 's/\.linearVelocity\b/.velocity/g' -e 's/\.linearDamping\b/.drag/g' -e 's/\.angularDamping\b/.angularDrag/g' "$f" > "$BUILD/src/$rel"
done

echo "== 컴파일"
out="$(dotnet build "$HERE/game/Game.csproj" -nologo -clp:NoSummary -v q 2>&1)" || { echo "$out" | grep -E 'error' | sed "s#$BUILD/src/#Assets/Script/#" | sort -u; echo "컴파일 실패"; exit 1; }
w=$( { echo "$out" | grep -E 'warning CS' || true; } | sort -u | wc -l)
echo "오류 0 (경고 $w)"
if [ "$w" -gt 0 ]; then echo "$out" | grep -E 'warning CS' | sed "s#$BUILD/src/#Assets/Script/#; s# \[.*##" | sort -u | head -20; fi

echo "== 컴파일 (에디터)"
out="$(dotnet build "$HERE/editor/Editor.csproj" --no-incremental -nologo -clp:NoSummary -v q 2>&1)" || { echo "$out" | grep -E 'error' | sed "s#$BUILD/src/#Assets/Script/#" | sort -u; echo "컴파일 실패"; exit 1; }
w="$(echo "$out" | grep -E 'warning CS' | sed "s#$BUILD/src/#Assets/Script/#; s# \[.*##" | sort -u || true)"
echo "오류 0 (경고 $(printf '%s' "$w" | grep -c . || true))"
[ -z "$w" ] || echo "$w"

[ "${1:-}" = "compile" ] && exit 0
ok=0
echo "== 씬 파일"
python3 "$HERE/scenes.py" || ok=1
echo "== 로직 테스트"
out="$(dotnet build "$HERE/logic/Logic.csproj" -nologo -clp:NoSummary -v q 2>&1)" || { echo "$out" | grep -E 'error' | sed "s#$BUILD/src/#Assets/Script/#" | sort -u; echo "테스트 빌드 실패"; exit 1; }
for lang in ko en; do dotnet "$BUILD/bin/Logic/Logic.dll" "$lang" || ok=1; done
exit $ok
