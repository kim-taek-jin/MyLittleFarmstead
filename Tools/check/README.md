# 검사 도구 (Tools/check)

Unity를 켜지 않고 게임 스크립트를 확인합니다. 클라우드 작업에서 코드를 고친 뒤 커밋 전에 돌립니다.

```bash
bash Tools/check/check.sh          # 컴파일 + 로직 테스트 (한국어, 영어 두 번)
bash Tools/check/check.sh compile  # 컴파일만
```

필요한 것: .NET 8 SDK
- Ubuntu: `apt-get install -y dotnet-sdk-8.0`
- 맥: `brew install dotnet@8` (맥에서는 Unity가 직접 컴파일하므로 꼭 필요하진 않음)

처음 돌릴 때 NuGet에서 Unity 참조 어셈블리(`UnityEngine.Modules` 2021.3.33)를 받습니다.

## 1. 컴파일 (game/)

- `Assets/Script`의 모든 .cs를 `.build/src`에 복사해 C# 9(Unity 6과 같음)로 컴파일합니다.
- Unity 6에만 있는 이름은 복사본에서 2021.3 이름으로 바꿉니다 (`linearVelocity` → `velocity` 등, check.sh 안).
- Unity 패키지(uGUI·TextMeshPro, URP)는 `stubs/`의 겉모양으로 대신합니다. 게임이 새 멤버를 쓰면 실제 API와 같은 모양으로 더해 주세요.
- `Assets/Editor`와 `#if UNITY_EDITOR` 코드는 `editor/`에서 한 번 더 컴파일합니다. UnityEditor는 `UnityEditorStub.cs`의 겉모양으로 대신합니다.

이 검사가 통과해도 Unity에서만 나는 오류(장면 연결, 실행 중 오류)는 잡지 못합니다. 맥 점검표는 그대로 필요합니다.

## 1-2. 창 그려 보기 (ui/)

만들기, 궤짝, 장보기, 흥정, 쓰러짐 창의 진짜 코드를 작은 대역 엔진(`ui/Engine.cs`) 위에서 돌립니다.
- `ui/Program.cs`: 열기, 사고팔기, 만들기, 옮기기, 닫기를 실제로 눌러 봄
- `ui/render.js`: 그 창을 게임의 글꼴과 그림으로 그려 `.build/windows/ko`, `en`에 PNG로 남기고, 칸을 넘친 글과 없는 그림을 잡음 (node와 playwright가 있을 때만)

창의 자리나 글을 고치면 PNG를 눈으로도 보세요. 글꼴이 그려지는 모양은 Unity와 조금 다릅니다.

## 2. 로직 테스트 (logic/)

엔진 없이 도는 게임 파일(데이터, 규칙, 글)만 모아 실제로 실행합니다. 목록은 `logic/Logic.csproj`.
- `logic/shim/UnityShim.cs`: Color, Vector2, Mathf처럼 그 파일들이 쓰는 Unity 기능을 진짜로 동작하게 만든 작은 대역
- `logic/Program.cs`: 테스트. 한국어·영어로 한 번씩 돌아, 한쪽 언어에 글이 빠졌거나 영어 글에 한글이 섞이면 잡습니다

확인하는 것
- 아이템: 한국어 이름, 씨앗 ↔ 작물, 옛 이름, 정령 먹이, 마실 것
- 레시피·가게·장날·해금 물건이 모두 있는 아이템인지 (코드 글을 읽어서)
- 주민: 대사 두 언어, 새참 음식·보상 아이템, 품앗이 자리, 장 순서
- 앨범 사진: 제목·힌트 두 언어, 그림 파일
- 계절 문턱, 오일장, 봄(논물·모판·삼짇날·모내기), 겨울 절기(동지·대보름)의 글과 순서
- 맵 파일(Resources/Maps), 넓어진 마을(V-1)의 길·징검다리·자리·소문·버스·개울 소리
- 코드가 부르는 그림(`PixelArt.Load("...")`)과 효과음(`Sfx.Play("...")`) 파일이 다 있는지

새 기능을 만들면 그 규칙의 테스트를 `Program.cs`에 더해 주세요.
