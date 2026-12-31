using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 타이틀 화면 (D-1). 게임을 켜면 한 번 나옵니다 (농장 장면 위에 덮어서, 장면 파일은 그대로).
//  - 이어하기 (저장이 있을 때, 계절과 날짜 표시) / 새로 시작 (저장이 있으면 한 번 더 물어봄) / 설정 (ESC 메뉴) / 언어 / 끝내기
//  - 마우스로 누르거나, ↑↓ + Enter/Space로 고릅니다.
//  - 새로 시작하면 짧은 오프닝(Opening)이 나오고, 그다음 첫날 안내(FirstDayGuide)가 이어집니다.
// 그림: World/title_bg (384x216, 보름달 아래 달집을 둘러싼 이웃들), title_fire (타오르는 여덟 장), title_logo_ko/en (Tools/pixelart/moonhouse.py)
public class TitleScreen : MonoBehaviour
{
    public static bool Open => instance != null && instance.root != null && instance.root.gameObject.activeSelf;
    // 타이틀이나 오프닝이 떠 있는 동안에는 다른 키(가방, 지도, 앨범, 제작...)를 받지 않음
    public static bool Blocking => Open || Opening.Open || ChoiceMenu.Open || DemoEnd.Open || Credits.Open || LastBusScenes.Playing || MoonNight.Playing;

    static TitleScreen instance;
    static bool shownThisSession;

    RectTransform root, menu;
    TextMeshProUGUI record;
    TextMeshProUGUI subtitle, hint, message;
    Image logo, fire;
    Sprite[] flames;
    // title_bg 안의 자리 (칸): moonhouse.py의 TITLE_* , FIRE_*와 같아야 함
    const float PicW = 384f, PicH = 216f, FireX = 268f, FireFoot = 180f, LogoX = 22f, LogoY = 22f;
    const int Frames = 8;
    readonly List<(RectTransform box, TextMeshProUGUI label, System.Action act)> items = new List<(RectTransform, TextMeshProUGUI, System.Action)>();
    int selected;
    bool confirming;
    bool built;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
#if UNITY_EDITOR
        if (AutoTour.Running) return;          // 자동 점검은 타이틀 없이 바로 농장에서
#endif
        if (shownThisSession || SceneManager.GetActiveScene().name != FarmMap.SceneName) return;
        shownThisSession = true;
        var go = new GameObject("TitleScreen");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<TitleScreen>();
    }

    void Awake()
    {
        root = ScreenUI.Canvas("TitleCanvas", 505);
        root.SetParent(transform, false);
        Time.timeScale = 0f;
        Loc.Changed += Relabel;
    }

    void OnDestroy() { Loc.Changed -= Relabel; }

    // 데모 끝 화면에서 "타이틀로" (K-5)
    public static void Reopen()
    {
        if (instance == null)
        {
            var go = new GameObject("TitleScreen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TitleScreen>();
            return;
        }
        instance.root.gameObject.SetActive(true);
        Time.timeScale = 0f;
        if (instance.built) instance.ShowMain();
    }

    // 메뉴는 첫 Update에서 만듦: 그때는 DataManager가 저장을 이미 불러온 뒤라 "이어하기"에 날짜를 쓸 수 있음
    void Build()
    {
        built = true;
        ScreenUI.EnsureEventSystem();
        RectTransform shade = ScreenUI.Rect("Back", root, Color.black, true);
        ScreenUI.Stretch(shade);
        Image bg = ScreenUI.Picture("Picture", root, "title_bg");
        ScreenUI.Stretch((RectTransform)bg.transform);

        fire = ScreenUI.Picture("Fire", bg.transform, "title_fire");
        flames = Cut(fire.sprite, Frames);
        fire.sprite = flames[0];
        Place(fire, FireX - flames[0].rect.width / 2f, FireFoot - flames[0].rect.height);
        logo = ScreenUI.Picture("Logo", bg.transform, Loc.T("title_logo_en", "title_logo_ko"));

        // 글과 메뉴는 왼쪽 회색 밤하늘과 눈밭 위에. 오른쪽 달집은 가리지 않음
        subtitle = ScreenUI.Label("Subtitle", root, 30f, TextAlignmentOptions.Left, ScreenUI.Text);
        ScreenUI.At(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(620f, -478f), new Vector2(980f, 50f));
        menu = new GameObject("Menu", typeof(RectTransform)).GetComponent<RectTransform>();
        menu.SetParent(root, false);
        ScreenUI.At(menu, new Vector2(0f, 1f), new Vector2(370f, -780f), new Vector2(480f, 480f));
        message = ScreenUI.Label("Message", root, 30f, TextAlignmentOptions.Left, ScreenUI.Gold);
        ScreenUI.At(message.rectTransform, new Vector2(0f, 1f), new Vector2(620f, -526f), new Vector2(980f, 50f));
        hint = ScreenUI.Label("Hint", root, 22f, TextAlignmentOptions.Left, ScreenUI.Dim);
        ScreenUI.At(hint.rectTransform, new Vector2(0f, 0f), new Vector2(620f, 40f), new Vector2(980f, 34f));
        // 체험판 표시와 버전 (오른쪽 아래, K-5)
        TextMeshProUGUI version = ScreenUI.Label("Version", root, 22f, TextAlignmentOptions.Right, ScreenUI.Dim);
        ScreenUI.At(version.rectTransform, new Vector2(1f, 0f), new Vector2(-190f, 40f), new Vector2(340f, 34f));
        version.text = (DemoConfig.IsDemo ? "<color=#ffd84a>DEMO 체험판</color>   " : "") + "v" + DemoConfig.Version;
        if (DemoConfig.FriendTest)                      // 기록한다는 것을 처음 화면에서 알림
        {
            record = ScreenUI.Label("Record", root, 22f, TextAlignmentOptions.Right, ScreenUI.Dim);
            ScreenUI.At(record.rectTransform, new Vector2(1f, 0f), new Vector2(-420f, 76f), new Vector2(800f, 34f));
        }
        ShowMain();
        HelpScreen.SaveNotice(SaveSystem.Health);      // 저장 파일이 망가져 있었으면 알려 줌
    }

    // 가로로 이은 그림을 같은 폭으로 자름
    static Sprite[] Cut(Sprite sheet, int n)
    {
        var list = new Sprite[n];
        float w = sheet.rect.width / n;
        for (int i = 0; i < n; i++) list[i] = Sprite.Create(sheet.texture, new Rect(sheet.rect.x + w * i, sheet.rect.y, w, sheet.rect.height), new Vector2(0.5f, 0f), sheet.pixelsPerUnit);
        return list;
    }

    // 배경 그림의 (x, y)칸에 왼쪽 위를 맞춤 (창 비율이 달라도 배경과 같이 늘어남)
    static void Place(Image img, float x, float y)
    {
        float w = img.sprite.rect.width, h = img.sprite.rect.height;
        var rt = (RectTransform)img.transform;
        rt.anchorMin = new Vector2(x / PicW, 1f - (y + h) / PicH);
        rt.anchorMax = new Vector2((x + w) / PicW, 1f - y / PicH);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void Relabel()
    {
        if (!built) return;
        if (confirming) ShowConfirm(); else ShowMain();
    }

    // ---------------------------------------------------------------- 메뉴
    void ShowMain()
    {
        confirming = false;
        logo.sprite = PixelArt.Load("World/" + Loc.T("title_logo_en", "title_logo_ko"));
        if (record != null) record.text = Loc.T("Test build: a play record is kept on this computer only", "친구 테스트판: 플레이 기록이 이 컴퓨터에만 남아요");
        Place(logo, LogoX, LogoY);
        subtitle.text = Loc.T("A tired heart, a quiet village, and color slowly coming back.", "지친 마음이 시골에서 조금씩 색을 되찾는 이야기");
        hint.text = Loc.T("Up/Down choose   Enter select   (mouse works too)", "위/아래 키로 고르기   Enter 선택   (마우스도 돼요)");
        message.text = "";
        var list = new List<(string, System.Action)>();
        DataManager data = DataManager.instance;
        bool hasSave = SaveSystem.HasSave() && SaveSystem.Health != SaveHealth.Broken;   // 못 읽은 저장은 이어 할 수 없음
        if (hasSave && data != null)
        {
            int day = data.Today > 0 ? data.Today : 1;
            list.Add((Loc.T($"Continue  <size=24><color=#c8c0b0>{SeasonSystem.Name(data.CurrentSeason)}, day {day}</color></size>",
                            $"이어하기  <size=24><color=#c8c0b0>{SeasonSystem.Name(data.CurrentSeason)} {day}일째</color></size>"), Continue));
        }
        list.Add((hasSave ? Loc.T("New Game", "새로 시작") : Loc.T("Start", "시작하기"), hasSave ? (System.Action)ShowConfirm : StartFresh));
        list.Add((Loc.T("Settings", "설정"), OpenSettings));
        list.Add((Loc.T("Language: English", "언어: 한국어"), () => { Loc.Toggle(); Sfx.Play("click"); }));
        if (Application.platform != RuntimePlatform.WebGLPlayer) list.Add((Loc.T("Quit", "끝내기"), Quit));
        SetItems(list);
    }

    void ShowConfirm()
    {
        confirming = true;
        message.text = Loc.T("Start over? Your current save will be erased.", "새로 시작할까요? 지금 저장은 지워져요.");
        SetItems(new List<(string, System.Action)>
        {
            (Loc.T("Cancel", "아니요"), ShowMain),
            (Loc.T("Start over", "새로 시작"), StartOver),
        });
    }

    void SetItems(List<(string text, System.Action act)> list)
    {
        foreach (var it in items) Destroy(it.box.gameObject);
        items.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            int index = i;
            RectTransform box = ScreenUI.Box("Item" + i, menu, ScreenUI.Border, ScreenUI.Fill);
            ScreenUI.At(box, new Vector2(0.5f, 1f), new Vector2(0f, -36f - i * 78f), new Vector2(480f, 64f));
            box.GetComponent<Image>().raycastTarget = true;
            Button b = box.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => { selected = index; Choose(); });
            TextMeshProUGUI label = ScreenUI.Label("Text", box, 34f, TextAlignmentOptions.Center, ScreenUI.Text);
            label.text = list[i].text;
            ScreenUI.Stretch(label.rectTransform);
            items.Add((box, label, list[i].act));
        }
        selected = 0;
        Highlight();
    }

    void Highlight()
    {
        for (int i = 0; i < items.Count; i++)
        {
            bool on = i == selected;
            items[i].box.GetComponent<Image>().color = on ? ScreenUI.Gold : ScreenUI.Border;
            items[i].label.color = on ? ScreenUI.Gold : ScreenUI.Text;
        }
    }

    void Choose()
    {
        if (selected < 0 || selected >= items.Count) return;
        Sfx.Play("click");
        items[selected].act();
    }

    void Update()
    {
        if (!built) { Build(); return; }
        if (!Open) return;
        Time.timeScale = 0f;
        fire.sprite = flames[(int)(Time.unscaledTime * 9f) % Frames];
        if (PauseMenu.Open || HelpScreen.Busy) return;    // 설정 창이나 안내가 위에 떠 있는 동안
        int before = selected;
        if (KeyInput.Down(KeyCode.UpArrow) || KeyInput.Down(KeyCode.W)) selected = (selected + items.Count - 1) % items.Count;
        if (KeyInput.Down(KeyCode.DownArrow) || KeyInput.Down(KeyCode.S)) selected = (selected + 1) % items.Count;
        if (before != selected) { Highlight(); Sfx.Play("pickup", 0.5f); }
        if (ScreenUI.Confirm()) Choose();
        else if (confirming && KeyInput.Down(KeyCode.Escape)) ShowMain();
    }

    // ---------------------------------------------------------------- 고른 것
    void Close()
    {
        root.gameObject.SetActive(false);
    }

    void Continue()
    {
        Close();
        Time.timeScale = 1f;
        DataManager data = DataManager.instance;
        if (data != null)
        {
            HUD.Toast(Loc.T($"Welcome back. Day {data.Today}.", $"다시 왔어요. {data.Today}일째."));
            SceneManager.LoadScene("Farm");      // 타이틀 뒤의 농장은 저장을 읽기 전에 만들어진 것이라, 읽은 상태로 다시
        }
    }

    // 저장이 없을 때: DataManager가 이미 새 게임 상태라, 농장만 그 상태로 다시 불러오고 오프닝
    void StartFresh()
    {
        Close();
        Opening.PlayOnNextLoad = true;
        SceneManager.LoadScene("Farm");
    }

    // 저장이 있을 때: 저장을 지우고 농장을 다시 불러온 뒤 오프닝
    void StartOver()
    {
        Close();
        Opening.PlayOnNextLoad = true;
        if (DataManager.instance != null) DataManager.instance.StartNewGame();
        else Opening.Play();
    }

    void OpenSettings()
    {
        if (PauseMenu.Instance != null) PauseMenu.Instance.Show(true);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
