using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 픽셀 아트 화면 UI (브라우저 미리보기와 같은 모양). 장면 파일은 건드리지 않고 실행 중에 만듭니다.
//  - 왼쪽 위: 계절, 날짜, 시간, 날씨, 골드, 마음
//  - 오른쪽 위: 체력 / 배고픔 / 목마름 / 에너지 막대
//  - 아래: 핫바 8칸 (Hotbar가 이 칸들을 씁니다) + 들고 있는 아이템 이름
//  - I 키: 가방 (가진 아이템 전부, 칸에 마우스를 올리면 설명)
// 예전 글자 UI(Wood/Stone/Gold, 오른쪽 아이템 목록, 시간/날짜, 슬라이더)는 숨깁니다.
public class PixelHUD : MonoBehaviour
{
    public static PixelHUD Instance { get; private set; }
    public static bool BagOpen => Instance != null && Instance.bag != null && Instance.bag.activeSelf;
    public static bool ViewOpen => Instance != null && Instance.view != null && Instance.view.activeSelf;

    public const int HotbarSlotCount = 8;

    static readonly Color Fill = new Color(20 / 255f, 14 / 255f, 11 / 255f, 0.86f);
    static readonly Color Border = new Color(200 / 255f, 149 / 255f, 82 / 255f, 1f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.29f, 1f);
    static readonly Color Text = new Color(0.965f, 0.937f, 0.886f, 1f);

    // 예전 장면 UI 중 새 UI가 대신하는 것들
    static readonly string[] OldUI = { "WoodText", "StoneText", "GoldText", "DayText", "TimeText",
        "HealthSlider", "HungerSlider", "ThirstSlider", "EnergySlider", "SpecialItemPanel1", "ToggleCraftingButton" };

    private RectTransform root, infoBox;
    private TextMeshProUGUI infoLine1, infoLine2, heldName;
    private readonly List<RectTransform> barFills = new List<RectTransform>();
    private RectTransform hotbarRoot, heldPlate;
    private readonly List<HotbarSlot> hotbarSlots = new List<HotbarSlot>();
    private GameObject bag;
    private RectTransform bagGrid;
    private TextMeshProUGUI bagInfo;
    private readonly List<BagSlot> bagSlots = new List<BagSlot>();
    private GameObject view;
    private RectTransform viewLayers;
    private TextMeshProUGUI viewCaption;
    private int viewOpenedFrame;
    private bool mapShown;                  // 같은 화면(view)을 마을 지도로 쓰는 중
    private RectTransform mapPin;
    private Vector2 mapPinBase;
    public static bool MapOpen => ViewOpen && Instance.mapShown;

    private float nextFontPass;
    private static GameObject introPanel;   // 시작 인트로가 떠 있는 동안에는 이 UI를 숨김
    private Canvas canvas;

    public IReadOnlyList<HotbarSlot> HotbarSlots => hotbarSlots;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        Ensure();
        SceneManager.sceneLoaded += (scene, mode) => HideOldUI(scene);
        HideOldUI(SceneManager.GetActiveScene());
    }

    public static PixelHUD Ensure()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("PixelHUD", typeof(RectTransform));
        DontDestroyOnLoad(go);
        return go.AddComponent<PixelHUD>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Build();
        HUD.SetStatusVisible(false);   // 위쪽 상태줄은 새 정보 상자가 대신함
    }

    static void HideOldUI(Scene scene)
    {
        if (!scene.IsValid()) return;
        foreach (GameObject rootGO in scene.GetRootGameObjects())
            foreach (Transform t in rootGO.GetComponentsInChildren<Transform>(true))
            {
                if (OldUI.Contains(t.name)) t.gameObject.SetActive(false);
                if (t.name == "IntroPanel") introPanel = t.gameObject;
            }
    }

    // ---------------------------------------------------------------- 만들기
    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -10;   // 장면의 메뉴(상점, 제작, 상자)가 이 위에 그려지도록
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UIScale.Reference;
        scaler.matchWidthOrHeight = 0.5f;
        root = (RectTransform)transform;

        // 왼쪽 위 정보 상자
        RectTransform info = Box("Info", root, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(440f, 104f));
        infoBox = info;
        infoLine1 = Label("Line1", info, 34f, TextAlignmentOptions.Left);
        Place(infoLine1.rectTransform, 22f, -12f, 400f, 44f);
        infoLine2 = Label("Line2", info, 28f, TextAlignmentOptions.Left);
        Place(infoLine2.rectTransform, 22f, -56f, 400f, 38f);

        // 오른쪽 위 막대 상자
        RectTransform bars = Box("Bars", root, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(400f, 160f));
        string[][] names = { new[] { "HP", "체력" }, new[] { "Food", "배부름" }, new[] { "Water", "목마름" }, new[] { "Energy", "기력" } };
        Color[] colors = { new Color(0.88f, 0.28f, 0.28f), new Color(0.88f, 0.63f, 0.25f), new Color(0.35f, 0.64f, 0.89f), new Color(0.47f, 0.82f, 0.38f) };
        for (int i = 0; i < 4; i++)
        {
            TextMeshProUGUI label = Label("Bar" + i, bars, 24f, TextAlignmentOptions.Left);
            string[] pair = names[i];
            label.text = Loc.T(pair[0], pair[1]);
            Loc.Changed += () => { if (label != null) label.text = Loc.T(pair[0], pair[1]); };
            Place(label.rectTransform, 20f, -14f - i * 34f, 110f, 30f);
            RectTransform back = Rect("Back", bars, new Color(0.1f, 0.08f, 0.07f, 1f));
            Place(back, 130f, -18f - i * 34f, 250f, 22f);
            RectTransform fill = Rect("Fill", back, colors[i]);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(3f, 3f); fill.offsetMax = new Vector2(-3f, -3f);
            barFills.Add(fill);
        }

        // 아래 핫바
        float slot = 88f, gap = 8f;
        float width = HotbarSlotCount * slot + (HotbarSlotCount - 1) * gap;
        hotbarRoot = new GameObject("Hotbar", typeof(RectTransform)).GetComponent<RectTransform>();
        hotbarRoot.SetParent(root, false);
        hotbarRoot.anchorMin = hotbarRoot.anchorMax = new Vector2(0.5f, 0f);
        hotbarRoot.pivot = new Vector2(0.5f, 0f);
        hotbarRoot.anchoredPosition = new Vector2(0f, 20f);
        hotbarRoot.sizeDelta = new Vector2(width, slot + 46f);
        heldPlate = Rect("HeldPlate", hotbarRoot, new Color(0.08f, 0.06f, 0.05f, 0.7f));      // 눈밭에서도 이름이 읽히게
        heldPlate.anchorMin = heldPlate.anchorMax = heldPlate.pivot = new Vector2(0.5f, 1f);
        heldPlate.anchoredPosition = new Vector2(0f, -1f);
        heldPlate.sizeDelta = Vector2.zero;
        heldName = Label("Held", hotbarRoot, 28f, TextAlignmentOptions.Center);
        heldName.rectTransform.anchorMin = heldName.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        heldName.rectTransform.pivot = new Vector2(0.5f, 1f);
        heldName.rectTransform.anchoredPosition = Vector2.zero;
        heldName.rectTransform.sizeDelta = new Vector2(width, 40f);
        for (int i = 0; i < HotbarSlotCount; i++)
        {
            RectTransform s = Slot("Slot" + (i + 1), hotbarRoot, out Image icon, out TextMeshProUGUI count, out GameObject selector);
            s.anchorMin = s.anchorMax = new Vector2(0f, 0f);
            s.pivot = new Vector2(0f, 0f);
            s.anchoredPosition = new Vector2(i * (slot + gap), 0f);
            s.sizeDelta = new Vector2(slot, slot);
            TextMeshProUGUI key = Label("Key", s, 18f, TextAlignmentOptions.TopLeft);
            key.text = (i + 1).ToString();
            key.color = new Color(1f, 1f, 1f, 0.45f);
            Place(key.rectTransform, 8f, -4f, 30f, 24f);
            HotbarSlot hs = s.gameObject.AddComponent<HotbarSlot>();
            hs.icon = icon; hs.itemCountText = count; hs.selector = selector;
            hs.ClearSlot(); hs.SetSelector(false);
            hotbarSlots.Add(hs);
        }

        BuildBag();
        BuildView();
    }

    // 노을 언덕 전망대에서 보는 풍경 (그림 층을 겹쳐 보여 줌)
    void BuildView()
    {
        var go = new GameObject("View", typeof(RectTransform));
        go.transform.SetParent(root, false);
        Canvas c = go.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 470;
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        RectTransform shade = Rect("Shade", rt, new Color(0.04f, 0.03f, 0.05f, 0.92f));
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;
        shade.offsetMin = Vector2.zero; shade.offsetMax = Vector2.zero;
        RectTransform frame = Box("Frame", rt, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1296f, 736f));
        frame.pivot = new Vector2(0.5f, 0.5f);
        viewLayers = new GameObject("Layers", typeof(RectTransform)).GetComponent<RectTransform>();
        viewLayers.SetParent(frame, false);
        viewLayers.anchorMin = viewLayers.anchorMax = new Vector2(0.5f, 0.5f);
        viewLayers.sizeDelta = new Vector2(1280f, 720f);
        viewCaption = Label("Caption", rt, 26f, TextAlignmentOptions.Center);
        viewCaption.rectTransform.anchorMin = viewCaption.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        viewCaption.rectTransform.anchoredPosition = new Vector2(0f, -360f);
        viewCaption.rectTransform.sizeDelta = new Vector2(1400f, 90f);
        view = go;
        view.SetActive(false);
    }

    // onClose: 닫을 때 한 번 (K-4 달맞이 그림 다음에 이어지는 장면)
    private System.Action viewClosed;
    public static void ShowView(List<string> layers, string caption, string closeHint = null, System.Action onClose = null)
    {
        PixelHUD hud = Ensure();
        foreach (Transform child in hud.viewLayers) Destroy(child.gameObject);
        foreach (string key in layers)
        {
            Sprite sprite = PixelArt.Load("World/" + key);
            if (sprite == null) continue;
            RectTransform img = Rect(key, hud.viewLayers, Color.white);
            img.anchorMin = Vector2.zero; img.anchorMax = Vector2.one;
            img.offsetMin = Vector2.zero; img.offsetMax = Vector2.zero;
            img.GetComponent<Image>().sprite = sprite;
        }
        hud.viewCaption.text = caption + "\n<size=20><color=#c8c0b0>" + (closeHint ?? Loc.T("[E] or [Esc] Close", "[E] 또는 [Esc] 닫기")) + "</color></size>";
        hud.view.SetActive(true);
        hud.viewClosed = onClose;
        hud.viewOpenedFrame = Time.frameCount;
        hud.mapShown = false;
        hud.mapPin = null;
    }

    // ---------------------------------------------------------------- 마을 지도 (M)
#pragma warning disable 0649   // JsonUtility가 Maps/villagemap.json에서 채움
    [System.Serializable] class MapRegionPos { public string id; public float labelX, labelY, pinX, pinY; }
    [System.Serializable] class MapLayout { public int width, height; public MapRegionPos[] regions; }
#pragma warning restore 0649
    static MapLayout layout;

    static MapLayout Layout()
    {
        if (layout != null) return layout;
        TextAsset text = Resources.Load<TextAsset>("Maps/villagemap");
        layout = text != null ? JsonUtility.FromJson<MapLayout>(text.text) : new MapLayout { width = 640, height = 360, regions = new MapRegionPos[0] };
        return layout;
    }

    // 지도 그림의 픽셀 좌표 (왼쪽 위 0,0, 640 x 360) → 1280 x 720 화면 틀 안의 위치 (가운데 기준)
    static Vector2 MapToFrame(float x, float y) => new Vector2(x * 2f - 640f, 360f - y * 2f);

    public static void ShowMap()
    {
        DataManager data = DataManager.instance;
        if (data == null) return;
        StoryState story = data.story;
        var layers = new List<string> { "vmap" };
        foreach (string id in VillageMap.Fogged(story)) layers.Add("vmap_fog_" + id);

        // 텃밭 뙈기: 열린 수 / 전체
        int plotsOpen = 0, plotsTotal = 0;
        MapData farm = MapData.Load("farm");
        if (farm != null && farm.plots != null)
            foreach (MapPlot p in farm.plots) { plotsTotal++; if (Plots.IsOpen(data.farm, p)) plotsOpen++; }

        ShowView(layers, "<color=#ffd84a>" + Loc.T("Village Map", "마을 지도") + "</color>   <size=22>" + VillageMap.Footer(story) + "</size>",
                 Loc.T("[M] or [Esc] Close", "[M] 또는 [Esc] 닫기"));
        PixelHUD hud = Instance;
        hud.mapShown = true;

        var entries = VillageMap.Entries(story, data.Today, plotsOpen, plotsTotal);
        var ink = new Color(0.24f, 0.16f, 0.1f);
        foreach (MapRegionPos r in Layout().regions)
        {
            VillageMapEntry e = entries.Find(x => x.id == r.id);
            if (e == null) continue;
            // a small paper plate behind the words, so they read over fog and paddies
            RectTransform plate = Rect("Plate_" + r.id, hud.viewLayers, new Color(0.95f, 0.91f, 0.8f, 0.82f));
            plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 0.5f);
            plate.pivot = new Vector2(0.5f, 1f);
            TextMeshProUGUI label = Label("Label_" + r.id, hud.viewLayers, 22f, TextAlignmentOptions.Top);
            RectTransform rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = MapToFrame(r.labelX, r.labelY);
            rt.sizeDelta = new Vector2(300f, 90f);
            label.color = e.open ? ink : new Color(0.38f, 0.36f, 0.38f);
            label.text = $"<b>{e.name}</b>\n<size=17>{e.status}</size>" + (string.IsNullOrEmpty(e.who) ? "" : $"\n<size=15>{e.who}</size>");
            Vector2 size = label.GetPreferredValues(label.text, 300f, 0f);
            plate.anchoredPosition = rt.anchoredPosition + new Vector2(0f, 3f);
            plate.sizeDelta = new Vector2(Mathf.Min(300f, size.x) + 16f, size.y + 6f);
        }

        // 내가 있는 곳: 빨간 핀
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector2 pos = player != null ? (Vector2)player.transform.position : Vector2.zero;
        string here = VillageMap.RegionAt(SceneManager.GetActiveScene().name, pos.x, pos.y);
        foreach (MapRegionPos r in Layout().regions)
        {
            if (r.id != here) continue;
            Sprite pinSprite = PixelArt.Load("World/vmap_pin");
            if (pinSprite == null) break;
            RectTransform pin = Rect("Pin", hud.viewLayers, Color.white);
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 0.5f);
            pin.pivot = new Vector2(0.5f, 0f);
            pin.sizeDelta = new Vector2(pinSprite.rect.width * 2f, pinSprite.rect.height * 2f);
            pin.GetComponent<Image>().sprite = pinSprite;
            hud.mapPinBase = MapToFrame(r.pinX, r.pinY);
            pin.anchoredPosition = hud.mapPinBase;
            hud.mapPin = pin;
        }
    }

    void BuildBag()
    {
        // 가방은 다른 UI 위에 그려지고, 마우스를 받아야 해서 따로 캔버스를 둡니다.
        var go = new GameObject("Bag", typeof(RectTransform));
        go.transform.SetParent(root, false);
        Canvas c = go.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 480;
        go.AddComponent<GraphicRaycaster>();
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(920f, 560f);
        rt.anchoredPosition = new Vector2(0f, 40f);
        RectTransform frame = Box("Frame", rt, new Vector2(0.5f, 0.5f), Vector2.zero, rt.sizeDelta);
        frame.pivot = new Vector2(0.5f, 0.5f);
        TextMeshProUGUI title = Label("Title", frame, 36f, TextAlignmentOptions.Center);
        title.text = "<color=#ffd84a>" + Loc.T("Bag", "가방") + "</color>";
        Loc.Changed += () => { if (title != null) title.text = "<color=#ffd84a>" + Loc.T("Bag", "가방") + "</color>"; };
        Place(title.rectTransform, 0f, -14f, 920f, 46f);
        bagGrid = new GameObject("Grid", typeof(RectTransform)).GetComponent<RectTransform>();
        bagGrid.SetParent(frame, false);
        Place(bagGrid, 30f, -70f, 860f, 360f);
        bagInfo = Label("Info", frame, 24f, TextAlignmentOptions.TopLeft);
        Place(bagInfo.rectTransform, 34f, -440f, 852f, 80f);
        TextMeshProUGUI hint = Label("Hint", frame, 20f, TextAlignmentOptions.Right);
        hint.text = Loc.T("[I] or [Esc] Close", "[I] 또는 [Esc] 닫기");
        Loc.Changed += () => { if (hint != null) hint.text = Loc.T("[I] or [Esc] Close", "[I] 또는 [Esc] 닫기"); };
        hint.color = new Color(0.78f, 0.75f, 0.69f);
        Place(hint.rectTransform, 30f, -520f, 860f, 30f);
        bag = go;
        bag.SetActive(false);
    }

    // 날짜가 두 자리가 되고 장날 표시까지 붙으면 상자가 글에 맞춰 넓어짐 (줄이 넘어가지 않게)
    string fitted;
    void FitInfo()
    {
        if (infoLine1.text == fitted) return;
        fitted = infoLine1.text;
        float need = Mathf.Max(400f, Mathf.Ceil(infoLine1.GetPreferredValues(fitted, 2000f, 0f).x) + 4f);
        Place(infoLine1.rectTransform, 22f, -12f, need, 44f);
        infoBox.sizeDelta = new Vector2(need + 40f, infoBox.sizeDelta.y);
    }

    // ---------------------------------------------------------------- 매 프레임
    void Update()
    {
        bool intro = (introPanel != null && introPanel.activeInHierarchy) || TitleScreen.Blocking || HaggleGame.Showing;
        if (canvas != null && canvas.enabled == intro) canvas.enabled = !intro;
        DataManager data = DataManager.instance;
        GameTimeManager time = GameTimeManager.instance;
        if (data != null)
        {
            Season s = data.CurrentSeason;
            string clock = time != null ? time.FormattedTime : "";
            int day = time != null ? time.day : 1;
            infoLine1.text = $"<color={SeasonSystem.Color(s)}>{SeasonSystem.Name(s)}</color> " + Loc.T($"Day {day}", $"{day}일째") + $"  {clock}"
                + (MarketState.IsMarketDay(day) ? "  <size=28><color=#8fd0ff>" + Loc.T("Market day", "장날") + "</color></size>" : "");
            FitInfo();
            string weather = data.snowing ? "<color=#dfe8ff>" + Loc.T("Snow", "눈") + "</color>"
                : data.raining ? "<color=#8fd0ff>" + Loc.T("Rain", "비") + "</color>"
                : "<color=#ffd84a>" + Loc.T("Sunny", "맑음") + "</color>";
            infoLine2.text = $"{weather}   <color=#ffd84a>{data.gold}G</color>   <color=#ff8fb1>" + Loc.T("Heart", "마음") + $"</color> {data.heart:0}";
            SetBar(0, data.health / Mathf.Max(1f, data.maxHealth));
            SetBar(1, data.hunger / Mathf.Max(1f, data.maxHunger));
            SetBar(2, data.thirst / Mathf.Max(1f, data.maxThirst));
            SetBar(3, data.energy / Mathf.Max(1f, data.MaxEnergyNow));
        }

        bool hasHotbar = Hotbar.Instance != null && !HUD.DialogueOpen;      // 이야기하는 동안은 대화 상자가 이 자리에
        if (hotbarRoot.gameObject.activeSelf != hasHotbar) hotbarRoot.gameObject.SetActive(hasHotbar);
        if (hasHotbar)
        {
            string held = Hotbar.SelectedItem;
            string shown = string.IsNullOrEmpty(held) ? "" : ItemNames.Display(held);
            if (heldName.text != shown || heldPlate.sizeDelta.x <= 0f)
            {
                heldName.text = shown;
                heldPlate.gameObject.SetActive(shown != "");
                heldPlate.sizeDelta = new Vector2(Mathf.Ceil(heldName.GetPreferredValues(shown, 2000f, 0f).x) + 28f, 36f);
            }
        }

        // 상점·상자·제작 창처럼 나중에 생기는 글자도 픽셀 글꼴로 (1초에 한 번 가볍게 확인)
        if (Time.unscaledTime >= nextFontPass && PixelFont.Asset != null)
        {
            nextFontPass = Time.unscaledTime + 1f;
            foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
                if (t.font != PixelFont.Asset) t.font = PixelFont.Asset;
        }

        if (ViewOpen && Time.frameCount > viewOpenedFrame + 1 &&
            (KeyInput.Down(KeyCode.E) || KeyInput.Down(KeyCode.Escape) || KeyInput.Down(KeyCode.Space) ||
             (mapShown && KeyInput.Down(KeyCode.M))))
        {
            view.SetActive(false);
            mapShown = false;
            System.Action closed = viewClosed;
            viewClosed = null;
            closed?.Invoke();
            return;
        }
        if (MapOpen && mapPin != null)
            mapPin.anchoredPosition = mapPinBase + new Vector2(0f, Mathf.Round(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) * 3f) * 2f);
        UpdateGuide();
        if (TitleScreen.Blocking || MenuWindow.Busy) return;
        if (KeyInput.Down(KeyCode.M) && !ViewOpen && !BagOpen && !PauseMenu.Open && !HUD.DialogueOpen && !HUD.AlbumOpen
            && !HUD.AnnouncementOpen && Time.timeScale > 0f)
        {
            ShowMap();
            return;
        }
        if (KeyInput.Down(KeyCode.I) && !PauseMenu.Open && !HUD.DialogueOpen && !HUD.AlbumOpen && !ViewOpen) ToggleBag();
        else if (BagOpen && KeyInput.Down(KeyCode.Escape)) bag.SetActive(false);
    }

    // ---------------------------------------------------------------- 첫날 안내 (FirstDayGuide)
    private RectTransform guideCard;
    private TextMeshProUGUI guideTitle, guideTask, guideHint;
    private FirstDayGuide.Step guideStep;
    private string guideShown;                    // 지금 카드에 쓰인 할 일
    private GameObject guideArrow;

    void BuildGuide()
    {
        guideCard = Box("Guide", root, new Vector2(0f, 1f), new Vector2(24f, -140f), new Vector2(640f, 132f));
        // 위에서부터 차례로 쌓음 (한국어 문장이 두 줄이 되어도 제목·힌트와 겹치지 않게, 카드 높이는 LayoutGuide에서)
        guideTitle = Label("Title", guideCard, 24f, TextAlignmentOptions.TopLeft);
        Place(guideTitle.rectTransform, 22f, -12f, 600f, 30f);
        guideTask = Label("Task", guideCard, 28f, TextAlignmentOptions.TopLeft);
        Place(guideTask.rectTransform, 22f, -46f, 600f, 38f);
        guideHint = Label("Hint", guideCard, 20f, TextAlignmentOptions.TopLeft);
        guideHint.color = new Color(0.78f, 0.75f, 0.69f);
        Place(guideHint.rectTransform, 22f, -88f, 600f, 34f);
        guideCard.gameObject.SetActive(false);
        Loc.Changed += () => guideShown = null;     // 언어가 바뀌면 다시 씀
    }

    // 글 길이에 맞춰 할 일, 힌트를 아래로 쌓고 카드 높이를 맞춤
    void LayoutGuide()
    {
        const float width = 600f, top = 46f, gap = 6f;
        float taskH = Mathf.Ceil(guideTask.GetPreferredValues(guideTask.text, width, 0f).y);
        float hintH = Mathf.Ceil(guideHint.GetPreferredValues(guideHint.text, width, 0f).y);
        Place(guideTask.rectTransform, 22f, -top, width, taskH);
        Place(guideHint.rectTransform, 22f, -(top + taskH + gap), width, hintH);
        guideCard.sizeDelta = new Vector2(guideCard.sizeDelta.x, top + taskH + gap + hintH + 16f);
    }

    void UpdateGuide()
    {
        DataManager data = DataManager.instance;
        if (guideCard == null) BuildGuide();
        FirstDayGuide.Step step = data != null ? FirstDayGuide.Now(data.story, data.farm.crops.Count > 0, data.farm.crops.Exists(c => c.isWatered), data.Today, GameTimeManager.instance != null ? GameTimeManager.instance.hour : 12,
                                                                   data.HasItem("Wood"), data.story.jang != null && data.story.jang.fireToday) : FirstDayGuide.Step.None;
        if (TitleScreen.Blocking || HUD.DialogueOpen) step = step == FirstDayGuide.Step.Done || TitleScreen.Blocking ? FirstDayGuide.Step.None : guideStep;   // 이야기하는 동안은 그대로
        if (step == FirstDayGuide.Step.Done)
        {
            data.story.Unlock(FirstDayGuide.DoneKey);
            HUD.Toast(FirstDayGuide.Done(), 7f);
            Sfx.Play("heart", 0.8f);
            step = FirstDayGuide.Step.None;
        }
        string task = step == FirstDayGuide.Step.None ? "" : FirstDayGuide.Task(data.story, step);
        if (step != guideStep || task != guideShown)
        {
            if (guideStep != FirstDayGuide.Step.None && step > guideStep) Sfx.Play("pickup", 0.8f);   // 한 단계 끝
            guideStep = step;
            guideShown = task;
            guideCard.gameObject.SetActive(task != "");
            if (task != "")
            {
                guideTitle.text = "<color=#ffd84a>" + Loc.T("Today", "오늘 할 일") + "</color>";
                guideTask.text = task;
                guideHint.text = FirstDayGuide.Hint(step);
                LayoutGuide();
            }
        }
        UpdateGuideArrow(step);
    }

    // 마을로 가는 길: 길 끝은 멀어서 화면 밖이므로, 길을 따라 조금 앞을 가리킴
    static Vector2 RoadArrow()
    {
        PlayerAction p = PlayerAction.instance;
        const float gate = 2.0f, laneY = -3.3f, end = 26.2f;               // 대문 앞, 길 위, 마을 어귀
        if (p == null || (p.transform.position.x < 14f && p.transform.position.y > -3.0f)) return new Vector2(gate, laneY);   // 아직 마당 안
        return new Vector2(Mathf.Min(end, Mathf.Round(p.transform.position.x) + 4f), laneY);
    }

    // 금색 화살표: 안내가 가리키는 곳(댓돌, 아궁이, 앞 텃밭, 집 문, 마을 길) 위에서 통통 튐. 농장에서만
    void UpdateGuideArrow(FirstDayGuide.Step step)
    {
        string target = FirstDayGuide.Target(step);
        bool show = target != null && SceneManager.GetActiveScene().name == FarmMap.SceneName && FarmMap.Active;
        Vector2 at = Vector2.zero;
        if (show)
        {
            if (target == "door") at = FarmMap.Anchor("door", new Vector2(3.5f, -0.15f)) + new Vector2(0f, 1.6f);
            else if (target == "step") at = FirstDayScenes.StepAt + new Vector2(0f, 1.35f);
            else if (target == "agungi") at = FarmMap.Anchor("agungi", new Vector2(1.0f, 0f)) + new Vector2(0f, 1.7f);
            else if (target == "road") at = RoadArrow();
            else
            {
                MapPlot front = null;
                if (FarmMap.PlotList != null) foreach (MapPlot p in FarmMap.PlotList) if (p.startOpen) { front = p; break; }
                if (front == null) show = false;
                else at = new Vector2((front.x0 + front.x1 + 1) * 0.5f, front.y1 + 1.5f);
            }
        }
        if (!show)
        {
            if (guideArrow != null) guideArrow.SetActive(false);
            return;
        }
        if (guideArrow == null)
        {
            Sprite sprite = PixelArt.Load("World/guide_arrow");
            if (sprite == null) return;
            guideArrow = new GameObject("GuideArrow");
            SceneManager.MoveGameObjectToScene(guideArrow, SceneManager.GetActiveScene());
            SpriteRenderer sr = guideArrow.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 30;
            float scale = PixelArt.PixelsPerUnit / sprite.pixelsPerUnit;
            guideArrow.transform.localScale = new Vector3(scale, scale, 1f);
        }
        guideArrow.SetActive(true);
        float bob = Mathf.Round(Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 4f) / 32f;
        guideArrow.transform.position = new Vector3(at.x, at.y + bob, 0f);
    }

    void SetBar(int i, float t)
    {
        RectTransform fill = barFills[i];
        fill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
        fill.offsetMax = new Vector2(t >= 0.999f ? -3f : 0f, -3f);
    }

    // ---------------------------------------------------------------- 가방
    public void ToggleBag()
    {
        if (BagOpen) { bag.SetActive(false); return; }
        bag.SetActive(true);
        RefreshBag();
    }

    void RefreshBag()
    {
        DataManager data = DataManager.instance;
        foreach (BagSlot b in bagSlots) Destroy(b.gameObject);
        bagSlots.Clear();
        bagInfo.text = "<color=#c8c0b0>" + Loc.T("Point at an item to see what it is.", "물건을 가리키면 무엇인지 보여요.") + "</color>";
        if (data == null) return;
        var items = data.inventory.Where(p => p.Value > 0).OrderBy(p => ItemDB.SortKey(p.Key)).ToList();
        const int cols = 10;
        const float size = 78f, gap = 8f;
        for (int i = 0; i < items.Count && i < 40; i++)
        {
            RectTransform s = Slot("Item", bagGrid, out Image icon, out TextMeshProUGUI count, out GameObject selector);
            s.anchorMin = s.anchorMax = new Vector2(0f, 1f);
            s.pivot = new Vector2(0f, 1f);
            s.anchoredPosition = new Vector2((i % cols) * (size + gap), -(i / cols) * (size + gap));
            s.sizeDelta = new Vector2(size, size);
            icon.gameObject.SetActive(true);
            icon.sprite = ItemAssets.SpriteFor(items[i].Key);
            icon.preserveAspect = true;
            count.text = items[i].Value > 1 ? items[i].Value.ToString() : "";
            s.GetComponent<Image>().raycastTarget = true;
            BagSlot b = s.gameObject.AddComponent<BagSlot>();
            b.itemName = items[i].Key;
            b.selector = selector;
            b.hud = this;
            bagSlots.Add(b);
        }
        if (items.Count == 0) bagInfo.text = Loc.T("Your bag is empty.", "가방이 비어 있어요.");
    }

    public void ShowItem(string itemName)
    {
        ItemDef def = ItemDB.Get(itemName);
        if (def == null) return;
        string price = ItemDB.CanSell(itemName) ? $"   <color=#ffd84a>{def.sellPrice}G</color>" : "";
        string described = ItemNames.Description(def);
        string desc = string.IsNullOrEmpty(described) ? "" : "\n<color=#d8d0c0>" + described + "</color>";
        string food = def.IsEdible ? "\n<color=#9dff9d>" + Loc.T("Food", "배부름") + $" +{def.hunger:0}  " + Loc.T("Water", "목마름") + $" +{def.thirst:0}"
            + (def.heart > 0 ? "  " + Loc.T("Heart", "마음") + $" +{def.heart:0}" : "") + "</color>" : "";
        bagInfo.text = $"<color=#ffd84a>{ItemNames.Display(def.name)}</color>{price}{desc}{food}";
    }

    // ---------------------------------------------------------------- 그리기 도구
    static RectTransform Rect(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return (RectTransform)go.transform;
    }

    // 나무색 테두리 + 어두운 속 (미리보기의 상자와 같은 색)
    static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform border = Rect(name, parent, Border);
        border.anchorMin = border.anchorMax = anchor;
        border.pivot = anchor;
        border.anchoredPosition = pos;
        border.sizeDelta = size;
        RectTransform inner = Rect("Fill", border, new Color(Fill.r, Fill.g, Fill.b, 1f));
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(4f, 4f); inner.offsetMax = new Vector2(-4f, -4f);
        inner.GetComponent<Image>().color = Fill;
        border.GetComponent<Image>().color = Border;
        return border;
    }

    static RectTransform Slot(string name, Transform parent, out Image icon, out TextMeshProUGUI count, out GameObject selector)
    {
        RectTransform s = Rect(name, parent, Border);
        RectTransform inner = Rect("Fill", s, new Color(0.16f, 0.11f, 0.09f, 0.92f));
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(4f, 4f); inner.offsetMax = new Vector2(-4f, -4f);
        RectTransform iconRT = Rect("Icon", s, Color.white);
        iconRT.anchorMin = Vector2.zero; iconRT.anchorMax = Vector2.one;
        iconRT.offsetMin = new Vector2(12f, 12f); iconRT.offsetMax = new Vector2(-12f, -12f);
        icon = iconRT.GetComponent<Image>();
        icon.gameObject.SetActive(false);
        count = Label("Count", s, 22f, TextAlignmentOptions.BottomRight);
        count.rectTransform.anchorMin = Vector2.zero; count.rectTransform.anchorMax = Vector2.one;
        count.rectTransform.offsetMin = new Vector2(6f, 4f); count.rectTransform.offsetMax = new Vector2(-8f, -4f);
        // 선택 표시: 노란 테두리 (위아래좌우 네 줄)
        var sel = new GameObject("Selector", typeof(RectTransform));
        sel.transform.SetParent(s, false);
        RectTransform selRT = (RectTransform)sel.transform;
        selRT.anchorMin = Vector2.zero; selRT.anchorMax = Vector2.one;
        selRT.offsetMin = new Vector2(-3f, -3f); selRT.offsetMax = new Vector2(3f, 3f);
        Edge(selRT, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero);
        Edge(selRT, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 6f));
        Edge(selRT, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f));
        Edge(selRT, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-6f, 0f), Vector2.zero);
        sel.SetActive(false);
        selector = sel;
        return s;
    }

    static void Edge(RectTransform parent, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        RectTransform e = Rect("Edge", parent, Gold);
        e.anchorMin = min; e.anchorMax = max;
        e.offsetMin = offMin; e.offsetMax = offMax;
    }

    static TextMeshProUGUI Label(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        PixelFont.Apply(t);
        t.fontSize = size;
        t.alignment = align;
        t.color = Text;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    // 왼쪽 위 기준으로 배치
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}

// 가방의 한 칸: 마우스를 올리면 아래에 설명을 보여 줍니다.
public class BagSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public string itemName;
    public GameObject selector;
    public PixelHUD hud;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selector != null) selector.SetActive(true);
        if (hud != null) hud.ShowItem(itemName);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (selector != null) selector.SetActive(false);
    }
}
