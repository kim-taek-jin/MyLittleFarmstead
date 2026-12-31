using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ESC 일시정지 메뉴 (픽셀 HUD와 같은 갈색/금색 상자). 장면 파일은 건드리지 않고 실행 중에 만듭니다.
//  - 계속하기 / 저장하기 / 볼륨 3개(전체, 음악, 효과음) / 화면 크기 / 언어 / 조작법 / 글꼴 사용권 / 저장하고 끝내기
//  - 타이틀의 [설정]에서 열면 저장과 끝내기는 빠집니다.
//  - 다른 창(가방, 대화, 앨범, 상점, 상자, 제작, 풍경)이 열려 있으면 ESC는 그 창을 닫는 데만 씁니다.
//  - 인트로나 게임 오버처럼 이미 시간이 멈춘 상태에서는 열리지 않습니다.
[DefaultExecutionOrder(-1000)]
public class PauseMenu : MonoBehaviour
{
    public static PauseMenu Instance { get; private set; }
    public static bool Open => Instance != null && Instance.panel != null && Instance.panel.activeSelf;

    static readonly Color Fill = new Color(20 / 255f, 14 / 255f, 11 / 255f, 1f);
    static readonly Color Border = new Color(200 / 255f, 149 / 255f, 82 / 255f, 1f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.29f, 1f);
    static readonly Color Text = new Color(0.965f, 0.937f, 0.886f, 1f);
    static readonly Color ButtonFill = new Color(0.16f, 0.11f, 0.09f, 1f);

    private GameObject panel;
    private RectTransform frame;
    private TextMeshProUGUI sizeLabel, status;
    private int size;                 // 0 = 전체 화면, 1부터 창 크기 (WindowSize)
    private bool quitAnyway;          // 저장에 실패한 뒤 한 번 더 누르면 그냥 끝냄
    private float timeScaleBefore = 1f;
    private bool otherUIOpenAtFrameStart;
    private float statusUntil;
    // 언어가 바뀌면 다시 쓰는 글자들
    private readonly List<KeyValuePair<TextMeshProUGUI, System.Func<string>>> localized = new List<KeyValuePair<TextMeshProUGUI, System.Func<string>>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (Instance != null) return;
        var go = new GameObject("PauseMenu", typeof(RectTransform));
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenu>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Build();
        panel.SetActive(false);
        SceneManager.sceneLoaded += OnSceneLoaded;
        Loc.Changed += Relabel;
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; Loc.Changed -= Relabel; }

    void Bind(TextMeshProUGUI t, System.Func<string> text)
    {
        t.text = text();
        localized.Add(new KeyValuePair<TextMeshProUGUI, System.Func<string>>(t, text));
    }

    void Relabel()
    {
        foreach (var pair in localized) if (pair.Key != null) pair.Key.text = pair.Value();
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (Open) Close();
    }

    bool OtherUIOpen()
    {
        if (HUD.DialogueOpen || HUD.AlbumOpen || HUD.AnnouncementOpen || PixelHUD.BagOpen || PixelHUD.ViewOpen || (MenuWindow.Busy && !HaggleGame.Showing)) return true;
        if (TitleScreen.Blocking) return true;     // 타이틀 화면, 오프닝 (ESC는 오프닝 건너뛰기에 씀)
        if (Time.frameCount - HUD.DialogueClosedFrame <= 1) return true;
        return false;
    }

    // 다른 스크립트가 ESC로 자기 창을 닫기 전에, 프레임 시작 때 열린 창이 있었는지 기억합니다.
    void Update()
    {
        otherUIOpenAtFrameStart = !Open && OtherUIOpen();
    }

    void LateUpdate()
    {
        if (status != null && !string.IsNullOrEmpty(status.text) && Time.unscaledTime > statusUntil) status.text = "";
        if (!KeyInput.Down(KeyCode.Escape) || HelpScreen.Busy) return;
        if (Open) { Close(); return; }
        if (otherUIOpenAtFrameStart || Time.timeScale == 0f) return;
        DataManager data = DataManager.instance;
        if (data != null && data.IsGameOver) return;
        Show();
    }

    public void Show(bool fromTitle = false)
    {
        ScreenUI.EnsureEventSystem();
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        size = Screen.fullScreen ? 0 : WindowSize.Nearest(Sizes(), Screen.width);
        quitAnyway = false;
        BuildFrame(fromTitle);
        panel.SetActive(true);
        Sfx.Play("open");
    }

    public void Close()
    {
        panel.SetActive(false);
        Time.timeScale = timeScaleBefore <= 0f ? 1f : timeScaleBefore;
        Sfx.Play("close");
    }

    void SaveNow()
    {
        DataManager data = DataManager.instance;
        if (data == null || data.IsGameOver) { SetStatus(Loc.T("Can't save right now.", "지금은 저장할 수 없어요.")); return; }
        SetStatus(data.SaveGame() ? Loc.T("Saved.", "저장했어요.") : Loc.T("Couldn't save.", "저장하지 못했어요."));
    }

    void SaveAndQuit()
    {
        DataManager data = DataManager.instance;
        if (data != null && !data.IsGameOver && !quitAnyway && !data.SaveGame())
        {
            quitAnyway = true;
            SetStatus(Loc.T("Couldn't save. Press again to quit anyway.", "저장하지 못했어요. 한 번 더 누르면 그냥 끝나요."), 8f);
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;

    static List<(int w, int h)> Sizes()
    {
        Resolution r = Screen.currentResolution;       // 창일 때는 모니터 크기, 전체 화면일 때는 지금 해상도
        return WindowSize.Fits(Mathf.Max(r.width, Display.main.systemWidth), Mathf.Max(r.height, Display.main.systemHeight));
    }

    void StepSize(int d)
    {
        if (Web) { size = size == 0 ? 1 : 0; Screen.fullScreen = size == 0; }
        else
        {
            List<(int w, int h)> sizes = Sizes();
            size = WindowSize.Step(size, d, sizes.Count);
            if (size > 0) Screen.SetResolution(sizes[size - 1].w, sizes[size - 1].h, FullScreenMode.Windowed);
            else
            {
                Resolution r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
        }
        Sfx.Play("click");
        sizeLabel.text = SizeText();
    }

    string SizeText()
    {
        if (size == 0) return Loc.T("Screen: Full", "화면: 전체 화면");
        if (Web) return Loc.T("Screen: Window", "화면: 창");
        List<(int w, int h)> sizes = Sizes();
        var s = sizes[Mathf.Clamp(size - 1, 0, sizes.Count - 1)];
        return Loc.T("Screen: ", "화면: ") + $"{s.w} x {s.h}";
    }

    void SetStatus(string s, float seconds = 2f) { status.text = s; statusUntil = Time.unscaledTime + seconds; }

    // ---------------------------------------------------------------- 만들기
    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 520;   // 모든 UI 위에 (타이틀 화면 505, 오프닝 510보다도 위)
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = UIScale.Reference;
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        panel = Rect("Panel", transform, new Color(0.04f, 0.03f, 0.05f, 0.7f)).gameObject;
        RectTransform shade = (RectTransform)panel.transform;
        shade.anchorMin = Vector2.zero; shade.anchorMax = Vector2.one;
        shade.offsetMin = shade.offsetMax = Vector2.zero;
    }

    // 열 때마다 새로 만듦: 타이틀에서 열면 저장, 끝내기가 없음
    void BuildFrame(bool fromTitle)
    {
        if (frame != null) Destroy(frame.gameObject);
        localized.Clear();
        const float W = 620f;
        frame = Rect("Frame", panel.transform, Border);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
        RectTransform inner = Rect("Fill", frame, Fill);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(6f, 6f); inner.offsetMax = new Vector2(-6f, -6f);

        TextMeshProUGUI title = Label("Title", frame, 48f, TextAlignmentOptions.Center, Gold);
        if (fromTitle) Bind(title, () => Loc.T("Settings", "설정")); else Bind(title, () => Loc.T("Paused", "일시정지"));
        Place(title.rectTransform, 0f, -26f, W, 60f);

        float y = -104f;
        if (!fromTitle)
        {
            AddButton(() => Loc.T("Resume", "계속하기"), 110f, y, 400f, Close); y -= 70f;
            AddButton(() => Loc.T("Save", "저장하기"), 110f, y, 400f, SaveNow); y -= 78f;
        }
        AddSlider(frame, () => Loc.T("Master", "전체"), Sfx.Master, Sfx.SetMaster, ref y);
        AddSlider(frame, () => Loc.T("Music", "음악"), Sfx.Music, Sfx.SetMusic, ref y);
        AddSlider(frame, () => Loc.T("Sound", "효과음"), Sfx.Effects, v => { Sfx.SetEffects(v); Sfx.Play("pickup", 1f, 0.15f); }, ref y);
        y -= 8f;
        AddButton(() => "<", 110f, y, 58f, () => StepSize(-1));
        sizeLabel = AddButton(SizeText, 174f, y, 272f, () => StepSize(1), 25f);
        AddButton(() => ">", 452f, y, 58f, () => StepSize(1)); y -= 70f;
        AddButton(() => Loc.T("Language: English", "언어: 한국어"), 110f, y, 400f, Loc.Toggle); y -= 70f;
        AddButton(() => Loc.T("Controls", "조작법"), 110f, y, 196f, HelpScreen.Controls, 25f);
        AddButton(() => Loc.T("Font licenses", "글꼴 사용권"), 314f, y, 196f, HelpScreen.Credits, 25f); y -= 70f;
        if (DemoConfig.FriendTest) { AddButton(() => Loc.T("Open play record", "플레이 기록 열기"), 110f, y, 400f, PlayLogWriter.OpenFolder, 25f); y -= 70f; }
        if (fromTitle) AddButton(() => Loc.T("Back", "돌아가기"), 110f, y, 400f, Close);
        else AddButton(() => Loc.T("Save & Quit", "저장하고 끝내기"), 110f, y, 400f, SaveAndQuit);
        y -= 70f;

        status = Label("Status", frame, 24f, TextAlignmentOptions.Center, Gold);
        Place(status.rectTransform, 0f, y - 4f, W, 32f);
        TextMeshProUGUI hint = Label("Hint", frame, 20f, TextAlignmentOptions.Center, new Color(Text.r, Text.g, Text.b, 0.6f));
        if (fromTitle) Bind(hint, () => Loc.T("Esc: back to title", "ESC: 타이틀로 돌아가기")); else Bind(hint, () => Loc.T("Esc: back to game", "ESC: 게임으로 돌아가기"));
        Place(hint.rectTransform, 0f, y - 40f, W, 28f);
        frame.sizeDelta = new Vector2(W, 86f - y);
    }

    TextMeshProUGUI AddButton(System.Func<string> text, float x, float y, float w, UnityEngine.Events.UnityAction onClick, float fontSize = 30f)
    {
        RectTransform border = Rect("Button", frame, Border);
        Place(border, x, y, w, 58f);
        Image fill = Rect("Fill", border, ButtonFill).GetComponent<Image>();
        RectTransform frt = (RectTransform)fill.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(3f, 3f); frt.offsetMax = new Vector2(-3f, -3f);
        Button b = border.gameObject.AddComponent<Button>();
        b.targetGraphic = fill;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.8f, 1.8f, 1.5f, 1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        cb.selectedColor = Color.white; cb.colorMultiplier = 1.5f;
        b.colors = cb;
        b.onClick.AddListener(onClick);
        TextMeshProUGUI label = Label("Text", border, fontSize, TextAlignmentOptions.Center, Text);
        Bind(label, text);
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        return label;
    }

    void AddSlider(RectTransform parent, System.Func<string> text, float value, System.Action<float> onChange, ref float y)
    {
        string name = "Volume" + localized.Count;
        TextMeshProUGUI label = Label(name, parent, 26f, TextAlignmentOptions.Left, Text);
        Bind(label, text);
        Place(label.rectTransform, 70f, y - 4f, 160f, 36f);

        RectTransform root = new GameObject(name + "Slider", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        Place(root, 230f, y - 8f, 320f, 28f);
        RectTransform back = Rect("Back", root, new Color(0.1f, 0.08f, 0.07f, 1f));
        back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one; back.offsetMin = back.offsetMax = Vector2.zero;
        RectTransform area = Rect("FillArea", root, Color.clear);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(4f, 4f); area.offsetMax = new Vector2(-4f, -4f);
        RectTransform fill = Rect("Fill", area, Gold);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        RectTransform handleArea = Rect("HandleArea", root, Color.clear);
        handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(8f, 0f); handleArea.offsetMax = new Vector2(-8f, 0f);
        RectTransform handle = Rect("Handle", handleArea, Text);
        handle.sizeDelta = new Vector2(16f, 0f);
        handle.anchorMin = new Vector2(0f, 0f); handle.anchorMax = new Vector2(0f, 1f);
        handle.offsetMin = new Vector2(-8f, -6f); handle.offsetMax = new Vector2(8f, 6f);

        Slider s = root.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = handle; s.targetGraphic = handle.GetComponent<Image>();
        s.minValue = 0f; s.maxValue = 1f; s.value = value;
        s.onValueChanged.AddListener(v => onChange(v));
        y -= 50f;
    }

    static RectTransform Rect(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = color.a > 0f;
        return (RectTransform)go.transform;
    }

    static TextMeshProUGUI Label(string name, Transform parent, float size, TextAlignmentOptions align, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.fontSize = size; t.alignment = align; t.color = color;
        t.raycastTarget = false;
        PixelFont.Apply(t);
        return t;
    }

    // 왼쪽 위 기준 배치 (x, y는 부모 왼쪽 위에서의 거리, y는 아래로 음수)
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
