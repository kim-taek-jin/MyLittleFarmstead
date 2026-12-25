# 씬 정리 S-0 — 조사표

씬 파일(.unity)에 남아 있는 물체를 하나하나 확인한 표입니다. (2026-12 기준, 커밋 76e0d8a 이후)

- **쓰임**: 지금 게임이 실제로 씀. 지우면 안 됨
- **가려짐**: 장면에는 있지만 실행하면 스크립트가 바로 숨김. 지워도 게임은 같음
- **안 쓰임**: 아무도 쓰지 않음. 지워도 게임은 같음
- 3단계 "씬 정리" 메뉴가 지울 것은 **가려짐 + 안 쓰임** 중 ✂ 표시한 것만입니다

빌드에 들어가는 장면: Farm, Market, Home, MiniGame. SampleScene은 빌드에서 꺼져 있습니다.

## Farm (62개 + 프리팹 19개)

| 물체 | 하는 일 / 누가 숨기나 | 상태 | 3단계 |
|---|---|---|---|
| Main Camera | 카메라 (CameraFollow·CameraFit가 붙음) | 쓰임 | |
| GameManager | DataManager, GameTimeManager, LightingManager, ItemAssets. 게임 내내 살아 있는 본체 | 쓰임 | |
| AudioManager | 소리 | 쓰임 | |
| Player | 주인공 | 쓰임 | |
| Grid / Square (프리팹, Tilemap) | 갈아 놓은 밭 칸. FarmMap이 (0,0)에 맞춤 | 쓰임 | |
| Global Light 2D | 2D 조명 기준 | 쓰임 | |
| Directional Light | 카메라 배경색 (GameManager의 LightingManager가 씀). 이 물체에 붙은 LightingManager 자체는 아무 일도 안 함 | 쓰임 | 붙은 LightingManager 컴포넌트만 ✂ |
| BackGroundFarm_0 | 농장 맵 그림이 놓이는 자리 (PixelArtWorld) | 쓰임 | |
| HomePortal, MarketPortal | 집·마을로 가는 문 (FarmMap이 자리를 옮김) | 쓰임 | |
| well_0, Storage | 우물, 궤짝 (FarmMap이 자리를 옮김) | 쓰임 | |
| CraftingManager + Canvas/CraftingPanel | C키 만들기 창 | 지금은 코드가 만듦 (S-1) → 장면에서 뺌 | ✂ |
| Canvas/StoragePanel (+자식) | 궤짝 창 | 지금은 코드가 만듦 (S-1) → 장면에서 뺌 | ✂ |
| Canvas/GameOverPanel (+자식) | 쓰러졌을 때 화면 | 지금은 코드가 만듦 (S-1) → 장면에서 뺌 | ✂ |
| Canvas/HotbarPanel | 단축칸 논리 (Hotbar). 예전 그림만 숨김 | 쓰임 | |
| Canvas | 위 창들의 바탕. 붙은 UIManager는 시간 글자가 숨겨져 하는 일이 없음 | 쓰임 | |
| EventSystem | 클릭 받기 | 쓰임 → 코드가 대신 만듦 (2단계) | ✂ |
| Canvas/HealthSlider, HungerSlider, ThirstSlider, EnergySlider (+자식) | 예전 상태 막대. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas/DayText, TimeText | 예전 날짜·시간. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas/Panel (+GoldText, StoneText, WoodText) | 예전 돈·자원 글자. 글자는 PixelHUD가 숨기고, Panel은 크기 0이라 안 보임 | 가려짐 | ✂ |
| Canvas/SpecialItemPanel1 (+SpecialItemSlot) | 예전 가방 줄. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas/ToggleCraftingButton | 예전 만들기 버튼. PixelHUD가 숨김 (C키는 그대로) | 가려짐 | ✂ |
| Canvas/IntroPanel (+Button, Text, City_0) | 예전 시작 화면. IntroManager가 바로 숨김 (TitleScreen·Opening이 대신) | 가려짐 | ✂ |
| Square, Square (1), Square (2) | 예전 장식 사각형. FarmMap이 숨김 | 가려짐 | ✂ |
| MiniGame Portal | 예전 흥정 문. FarmMap이 숨김 (흥정은 장날 장터에서) | 가려짐 | ✂ |
| Wood ×5, Stone ×6, Apple ×6 (프리팹) | FarmMap이 숨기고, 첫 번째 것을 맵의 나무·돌·사과 복제 원본으로 씀 | 가려짐 | 하나씩만 남기고 ✂ |

## Home (33개 + 프리팹 1개)

| 물체 | 하는 일 / 누가 숨기나 | 상태 | 3단계 |
|---|---|---|---|
| Main Camera | 카메라 | 쓰임 | |
| BackGroundHome_0 | 방 그림 자리 (HomeRoom) | 쓰임 | |
| Bed | 잠자기 (그림은 숨기고 자리만) | 쓰임 | |
| FarmPortal | 미닫이문 | 쓰임 | |
| Exit_0 | 예전 출구 표지판. HomeRoom이 숨김 | 가려짐 | ✂ |
| TimeText (맨 위) | 예전 시간. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas의 상태 막대·글자·SpecialItemPanel1 | 예전 HUD. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas/StoragePanel (+자식) | 궤짝 창인데 집에는 궤짝(Storage)이 없어 열 수 없음 | 안 쓰임 | ✂ |
| Canvas | 위 것들을 지우면 비어 있음 | 안 쓰임 | ✂ |

## Market (38개 + 프리팹 2개)

| 물체 | 하는 일 / 누가 숨기나 | 상태 | 3단계 |
|---|---|---|---|
| Main Camera | 카메라 (마을에서는 CameraFollow) | 쓰임 | |
| BackGroundMarket_0 | 마을 그림 자리 (MarketMap.PlaceGround) | 쓰임 | |
| Shopkeeper | 상점 논리 (그림은 숨기고 행복슈퍼 계산대로) | 쓰임 | |
| Canvas/ShopPanel (+자식 전부) | 상점 창 | 지금은 코드가 만듦 (S-1) → 장면에서 뺌 | ✂ |
| FarmPortal | 농장으로 | 쓰임 | |
| Exit_0 | 출구 표지판 그림 | 쓰임 | |
| Canvas | 상점 창의 바탕 | 지금은 코드가 만듦 (S-1) → 장면에서 뺌 | ✂ |
| EventSystem | 클릭 받기 | 쓰임 → 코드가 대신 만듦 (2단계) | ✂ |
| Canvas의 상태 막대·글자·SpecialItemPanel1 | 예전 HUD. PixelHUD가 숨김 | 가려짐 | ✂ |
| Canvas/TextMeshPro - Text (UI) (ShopSlot 프리팹) | 꺼진 채 남은 상점 칸 하나 | 안 쓰임 | ✂ |

## MiniGame (18개)

S-1 뒤: Canvas와 그 안의 흥정 창은 모두 뺐고, `HaggleGame`이 실행 중에 만듭니다. 남은 것은 카메라, MiniGameManager, 배경 그림.

장날 장터의 흥정(MarketFair)에서 씁니다.

| 물체 | 하는 일 | 상태 | 3단계 |
|---|---|---|---|
| Main Camera, BGMG_0, MiniGameManager (HaggleGame) | 흥정 | 쓰임 | |
| Canvas/HagglePanel, ResultText, Slider (SuccessZone 있는 쪽) | 흥정 막대 | 쓰임 | |
| Canvas/HagglePanel/Slider (SuccessZone 없는 쪽, 180×20) | 같은 자리에 겹친 두 번째 막대. 아무도 안 씀 | 안 쓰임 | ✂ |
| EventSystem | 클릭 받기 | 쓰임 → 코드가 대신 만듦 (2단계) | ✂ |

## SampleScene

빌드에서 꺼져 있고 어떤 코드도 부르지 않습니다. ✂ (ProjectSettings의 templateDefaultScene 줄도 같이 비움)

## 2단계 — 코드 떼어내기 (끝)

조사해 보니 대부분의 코드는 이미 예전 UI가 없어도 돕니다 (DataManager, UIManager, PixelHUD, UIScale, FarmMap, HomeRoom, Craftingmanager는 모두 없으면 건너뜀). 남아 있던 곳만 고쳤습니다.

- **ScreenUI**: 장면이 열릴 때마다 EventSystem이 없으면 장면을 넘어 남는 것 하나를 만듦 → 장면의 EventSystem을 지워도 클릭이 됨
- **Storage**: 창이나 칸이 없으면 열지 않음 (예전엔 칸이 없으면 오류)
- **Shop**: 사기/팔기 칸이 없으면 그리지 않음
- **HaggleGame**: 막대나 글자가 없으면 바로 돌아감
- **FarmMap**: 나무·돌·사과 복제 원본이 없으면 경고 로그 (3단계에서 하나씩은 꼭 남겨야 함)

## 3단계 — 씬 정리 (끝, 35차 작업)

에디터 메뉴 대신 저장소에서 씬 파일을 바로 정리함 (맥에서 씬을 저장하고 올릴 필요가 없게).

| 씬 | 부품 수 | 지운 것 |
|---|---|---|
| Farm | 279 → 130 | ✂ 표시 전부. 나무·돌·사과는 복제 원본 하나씩 남김 |
| Home | 130 → 23 | 예전 Canvas 통째로, TimeText, Exit_0 |
| Market | 155 → 76 | 예전 상태 막대·글자, 꺼진 상점 칸, EventSystem |
| MiniGame | 69 → 52 | 겹친 두 번째 막대, EventSystem |

- 남긴 물체는 원본과 글자까지 같음. 지운 것을 가리키던 칸 11개(UIManager 2, DataManager 9)만 비움
- EventSystem은 이제 ScreenUI가 만드는 하나뿐 ("There can be only one active Event System" 경고가 없어짐)
- `Tools/check/scenes.py`가 끊긴 연결과 꼭 있어야 할 물체를 확인 (`check.sh`에 들어 있음)
- SampleScene은 남겨 둠 (빌드에서 꺼져 있어 게임에는 영향 없음)
- 되돌리기: 이 커밋의 `Assets/Scenes`만 되돌리면 됨. 이제 하는 일이 없는 스크립트: UIManager, IntroManager, PixelHUD.HideOldUI의 이름 목록

## 3단계에서 지키는 것 (처음 계획)

- 이름이 같은 물체가 많으므로 "경로 + 컴포넌트"로 찾고, 찾은 것이 표와 다르면 지우지 않고 로그만
- 지운 목록을 Console과 `Logs/scene_cleanup.txt`에 남김. 되돌리기는 `git checkout -- Assets/Scenes`
- F-5에서: 실행 중에 덮어 그리는 것(PixelArtWorld, FarmMap 이동 등)을 장면에 직접 배치하는 일
