using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 장날 흥정 (하루 한 번). 초록 천막 할아버지 앞에서, 오가는 눈금을 알맞은 값에 멈춥니다.
// 성공하면 그날 파는 값이 오릅니다. 딱 좋은 값 +50%, 괜찮은 값 +25%.
public class HaggleGame : MonoBehaviour
{
    // 흥정이 끝나면 돌아갈 곳 (장날 장터에서 왔으면 장터로)
    public static string ReturnScene = "Farm";
    public static Vector2 ReturnPosition;

    static HaggleGame current;
    public static bool Showing => current != null;      // 흥정 장면에 있는 동안: 정보 상자는 숨기고, 멈춤 메뉴는 열 수 있음

    [Header("게임 설정")]
    public float barSpeed = 2f;
    public float successZoneStart = 0.4f; // 40% 지점
    public float successZoneEnd = 0.6f;   // 60% 지점
    [Tooltip("성공 구간 중앙에서 이 비율 안쪽이면 Perfect")]
    [Range(0f, 1f)] public float perfectRatio = 0.35f;

    public float goodBonus = 0.25f;
    public float perfectBonus = 0.5f;

    private bool isGameActive = false;
    private bool movingRight = true;
    private float value;

    private const float TrackW = 900f, TrackH = 46f, MarkW = 10f;
    private static readonly Color Paper = new Color(0.95f, 0.91f, 0.81f, 1f), Ink = new Color(0.27f, 0.18f, 0.11f, 1f);
    private MenuWindow window;
    private RectTransform mark;
    private TextMeshProUGUI speaker, words, message;

    void Awake()
    {
        current = this;
        BuildWindow();
    }

    void OnDestroy() { if (current == this) current = null; }

    void Start()
    {
        window.Open();
        value = 0f;
        DrawMark();
        DataManager data = DataManager.instance;
        if (data != null && data.market.haggledToday)
        {
            Say(Loc.T("We've struck our deal for today.\nCome back next market day!", "오늘 흥정은 끝났네.\n다음 장날에 또 오게!"));
            message.text = Loc.T("You've already haggled today.", "오늘은 이미 흥정했어요.");
            Invoke(nameof(ReturnToFarm), 2.5f);
            return;
        }
        isGameActive = true;
        Say(Loc.T("Well now, how much will it be?\nTake your time and name a price.", "자, 얼마면 되겠나?\n때를 봐서 값을 불러 보게."));
        message.text = Loc.T("Press [Space] when the marker is in the middle.", "눈금이 가운데 왔을 때 [Space]");
    }

    void Update()
    {
        if (!isGameActive || PauseMenu.Open) return;
        value += (movingRight ? barSpeed : -barSpeed) * Time.deltaTime;
        if (value >= 1f) { value = 1f; movingRight = false; }
        else if (value <= 0f) { value = 0f; movingRight = true; }
        DrawMark();
        if (KeyInput.Down(KeyCode.Space)) CheckResult();
    }

    void CheckResult()
    {
        isGameActive = false;
        float center = (successZoneStart + successZoneEnd) * 0.5f;
        float halfWidth = (successZoneEnd - successZoneStart) * 0.5f;
        float distance = Mathf.Abs(value - center);

        float bonus = 0f;
        if (distance <= halfWidth * perfectRatio)
        {
            bonus = perfectBonus;
            Say(Loc.T("Ha! You drive a fine bargain.\nYour price it is.", "허허, 장사 잘하는구먼!\n자네가 부른 값에 하지."));
            message.text = $"<color={MenuKit.GoldHex}>" + Loc.T("Just right!", "딱 좋은 값!") + "</color>  " + Loc.T($"Today's sell prices +{bonus * 100f:0}%", $"오늘 파는 값 +{bonus * 100f:0}%");
        }
        else if (value >= successZoneStart && value <= successZoneEnd)
        {
            bonus = goodBonus;
            Say(Loc.T("Fair enough.\nWe have a deal.", "그만하면 됐네.\n그 값에 하세."));
            message.text = $"<color={MenuKit.Good}>" + Loc.T("It's a deal!", "흥정 성공!") + "</color>  " + Loc.T($"Today's sell prices +{bonus * 100f:0}%", $"오늘 파는 값 +{bonus * 100f:0}%");
        }
        else
        {
            Say(value < center ? Loc.T("That low? You'd be giving it away.\nThink it over.", "그렇게 싸게? 그러다 남는 게 없네.\n좀 더 생각해 보게.")
                               : Loc.T("Oh no, not at that price.\nThink it over.", "어이구, 그 값엔 안 되지.\n좀 더 생각해 보게."));
            message.text = $"<color={MenuKit.Bad}>" + Loc.T("No deal.", "흥정 실패.") + "</color>  " + Loc.T("Try again next market day.", "다음 장날에 다시 해 봐요.");
        }
        Sfx.Play(bonus > 0f ? "coin" : "close", 0.8f);
        ShowFace(bonus > 0f ? "World/bg_minigame_good" : "World/bg_minigame_no");
        if (DataManager.instance != null) DataManager.instance.ApplyHaggleResult(bonus);

        Invoke(nameof(ReturnToFarm), 2.6f);     // 할아버지 말을 읽을 만큼
    }

    // 할아버지 표정: 같은 크기의 장면 그림을 통째로 바꿈
    void ShowFace(string key)
    {
        Sprite face = PixelArt.Load(key), first = PixelArt.Load("World/bg_minigame");
        if (face == null || first == null) return;
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (sr.sprite == first) sr.sprite = face;
    }

    // ---------------------------------------------------------------- 창
    void BuildWindow()
    {
        window = new MenuWindow("HaggleWindow", gameObject, new Vector2(1020f, 236f), ScreenUI.Border, ScreenUI.Fill, 0f);
        RectTransform f = window.Frame;
        ScreenUI.At(f, new Vector2(0.5f, 0f), new Vector2(0f, 152f), new Vector2(1020f, 236f));

        message = MenuKit.Line("Message", f, 28f, TextAlignmentOptions.Center, ScreenUI.Text, 30f, 22f, 960f, 46f);
        RectTransform bar = MenuKit.Place(ScreenUI.Box("Bar", f, MenuKit.Edge, MenuKit.Dark), 56f, 92f, TrackW + 8f, TrackH + 8f);
        float half = (successZoneEnd - successZoneStart) * 0.5f, center = (successZoneStart + successZoneEnd) * 0.5f;
        Zone(bar, "Good", successZoneStart, successZoneEnd, new Color(0.36f, 0.56f, 0.28f, 1f));
        Zone(bar, "Perfect", center - half * perfectRatio, center + half * perfectRatio, new Color(0.93f, 0.72f, 0.22f, 1f));
        for (int i = 1; i < 10; i++)        // 자처럼 눈금
            MenuKit.Place(ScreenUI.Rect("Tick", bar, new Color(1f, 1f, 1f, 0.22f)), 4f + TrackW * i / 10f - 1f, 4f + TrackH - (i == 5 ? 18f : 12f), 2f, i == 5 ? 18f : 12f);
        mark = ScreenUI.Box("Mark", bar, ScreenUI.Fill, Color.white, 2f);
        MenuKit.Line("Low", f, 22f, TextAlignmentOptions.Left, ScreenUI.Dim, 60f, 160f, 280f, 40f).text = Loc.T("Too cheap", "너무 싼 값");
        MenuKit.Line("Mid", f, 22f, TextAlignmentOptions.Center, ScreenUI.Gold, 350f, 160f, 320f, 40f).text = Loc.T("A good price", "알맞은 값");
        MenuKit.Line("High", f, 22f, TextAlignmentOptions.Right, ScreenUI.Dim, 680f, 160f, 280f, 40f).text = Loc.T("Too dear", "너무 비싼 값");

        // 할아버지 말: 오른쪽 위의 종이
        RectTransform note = ScreenUI.Box("Words", window.Panel.transform, Ink, Paper);
        ScreenUI.At(note, new Vector2(0.5f, 1f), new Vector2(400f, -236f), new Vector2(760f, 210f));
        speaker = MenuKit.Line("Speaker", note, 25f, TextAlignmentOptions.Left, new Color(0.17f, 0.42f, 0.2f, 1f), 30f, 20f, 700f, 38f);
        words = MenuKit.Place(ScreenUI.Label("Text", note, 34f, TextAlignmentOptions.TopLeft, Ink), 30f, 70f, 700f, 124f);
    }

    static void Zone(RectTransform bar, string name, float from, float to, Color color)
        => MenuKit.Place(ScreenUI.Rect(name, bar, color), 4f + TrackW * from, 4f, TrackW * (to - from), TrackH);

    void DrawMark() => MenuKit.Place(mark, 4f + TrackW * value - MarkW * 0.5f, -4f, MarkW, TrackH + 16f);

    void Say(string line)
    {
        speaker.text = Loc.T("Old farmer under the green tarp", "초록 천막 할아버지");
        words.text = line;
    }

    void ReturnToFarm()
    {
        if (ReturnScene == "Market")
        {
            ReturnScene = "Farm";
            SceneData.nextPlayerPosition = ReturnPosition;
            SceneData.hasNextPlayerPosition = true;
            SceneManager.LoadScene("Market");
            return;
        }
        FarmMap.ReturnFrom("MiniGame");   // 농장 북쪽 문 앞으로
        SceneManager.LoadScene("Farm");
    }
}
