using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 장날 흥정 화면 (하루 한 번). 초록 천막 할아버지와 말로 밀고 당깁니다. 규칙과 할아버지 말은 HaggleTalk.
// 잘 끝나면 그날 파는 값이 덤만큼 오릅니다 (+10% ~ +50%). 틀어지면 덤 없음.
public class HaggleGame : MonoBehaviour
{
    // 흥정이 끝나면 돌아갈 곳 (장날 장터에서 왔으면 장터로)
    public static string ReturnScene = "Farm";
    public static Vector2 ReturnPosition;

    static HaggleGame current;
    public static bool Showing => current != null;      // 흥정 장면에 있는 동안: 정보 상자는 숨기고, 멈춤 메뉴는 열 수 있음

    private const int Options = 4, Pips = HaggleTalk.MaxOffer / 10;
    private static readonly Color Paper = new Color(0.95f, 0.91f, 0.81f, 1f), Ink = new Color(0.27f, 0.18f, 0.11f, 1f);
    private static readonly HaggleMove[] moves = { HaggleMove.Ask, HaggleMove.Taste, HaggleMove.Walk, HaggleMove.Deal };

    private HaggleTalk talk;
    private int picked;                                 // 고른 단추
    private List<string> treats;                        // 맛보기로 드릴 것을 고르는 중이면 그 목록 (아니면 null)
    private MenuWindow window;
    private TextMeshProUGUI speaker, words, offerText, message;
    private readonly Image[] pips = new Image[Pips];
    private readonly RectTransform[] rows = new RectTransform[Options];
    private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[Options];
    private readonly Image[] icons = new Image[Options];

    void Awake()
    {
        current = this;
        BuildWindow();
    }

    void OnDestroy() { if (current == this) current = null; }

    void Start()
    {
        window.Open();
        speaker.text = Loc.T("Old farmer under the green tarp", "초록 천막 할아버지");
        DataManager data = DataManager.instance;
        if (data == null || data.market.haggledToday)
        {
            words.text = Loc.T("We've struck our deal for today.\nCome back next market day!", "오늘 흥정은 끝났네.\n다음 장날에 또 오게!");
            ShowResult(Loc.T("You've already haggled today.", "오늘은 이미 흥정했어요."));
            Invoke(nameof(ReturnToFarm), 2.5f);
            return;
        }
        talk = new HaggleTalk(HaggleTalk.DayFor(data.Today));
        Draw();
    }

    void Update()
    {
        if (talk == null || talk.Over || PauseMenu.Open || !window.Listening) return;
        for (int i = 0; i < Options; i++)
            if (KeyInput.Down(KeyCode.Alpha1 + i) || KeyInput.Down(KeyCode.Keypad1 + i)) { Choose(i); return; }
        int side = MenuWindow.LeftRight(), up = MenuWindow.UpDown();
        if (side != 0 || up != 0)
        {
            int to = up != 0 ? picked + up * 2 : picked % 2 + side is 0 or 1 ? picked + side : picked;
            if (to >= 0 && to < Options && rows[to].gameObject.activeSelf && to != picked) { picked = to; Sfx.Play("click", 0.5f); Draw(); }
        }
        if (MenuWindow.Accept()) Choose(picked);
    }

    // ---------------------------------------------------------------- 고르기
    void Choose(int i)
    {
        if (talk == null || talk.Over || PauseMenu.Open || i < 0 || i >= Options || !rows[i].gameObject.activeSelf) return;
        picked = i;
        if (treats != null)
        {
            string item = i < treats.Count ? treats[i] : null;
            treats = null;
            picked = 1;
            if (item != null && DataManager.instance.HasItem(item))
            {
                DataManager.instance.RemoveItem(item, 1);
                Play(HaggleMove.Taste);
            }
            else { Sfx.Play("click", 0.5f); Draw(); }
            return;
        }
        HaggleMove move = moves[i];
        if (!talk.Can(move)) { Sfx.Play("click", 0.3f); return; }
        if (move == HaggleMove.Taste)
        {
            List<string> food = Treats();
            if (food.Count == 0) { Sfx.Play("click", 0.3f); return; }
            treats = food;
            picked = 0;
            Sfx.Play("click", 0.5f);
            Draw();
            return;
        }
        Play(move);
    }

    void Play(HaggleMove move)
    {
        talk.Play(move);
        Sfx.Play(!talk.Over ? "page" : talk.Agreed ? "coin" : "close", 0.8f);
        if (talk.Over)
        {
            DataManager.instance.ApplyHaggleResult(talk.Bonus);
            Invoke(nameof(ReturnToFarm), 3f);      // 할아버지 말을 읽을 만큼
        }
        Draw();
    }

    // 드릴 수 있는 것: 가방에 있는 먹을 것 가운데 싼 것부터 셋
    static List<string> Treats() => DataManager.instance.inventory.Where(p => p.Value > 0 && ItemDB.IsEdible(p.Key) && ItemDB.CanSell(p.Key))
        .OrderBy(p => DataManager.instance.GetSellPrice(p.Key)).ThenBy(p => ItemDB.SortKey(p.Key)).Take(Options - 1).Select(p => p.Key).ToList();

    // 할아버지 표정: 같은 크기의 장면 그림을 통째로 바꿈
    void ShowFace(HaggleFace face)
    {
        string[] keys = { "World/bg_minigame", "World/bg_minigame_good", "World/bg_minigame_no" };     // HaggleFace 차례
        Sprite next = PixelArt.Load(keys[(int)face]);
        if (next == null) return;
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (sr.sprite != null && keys.Any(k => sr.sprite == PixelArt.Load(k))) sr.sprite = next;
    }

    // ---------------------------------------------------------------- 창
    void BuildWindow()
    {
        window = new MenuWindow("HaggleWindow", gameObject, new Vector2(1100f, 256f), ScreenUI.Border, ScreenUI.Fill, 0f);
        RectTransform f = window.Frame;
        ScreenUI.At(f, new Vector2(0.5f, 0f), new Vector2(0f, 156f), new Vector2(1100f, 256f));

        offerText = MenuKit.Line("Offer", f, 27f, TextAlignmentOptions.Left, ScreenUI.Text, 34f, 18f, 250f, 44f);
        for (int i = 0; i < Pips; i++)      // 덤 10%마다 한 칸
        {
            RectTransform pip = MenuKit.Place(ScreenUI.Box("Pip", f, MenuKit.Edge, MenuKit.Dark, 3f), 292f + i * 40f, 24f, 32f, 32f);
            pips[i] = pip.GetChild(0).GetComponent<Image>();
        }
        message = MenuKit.Line("Message", f, 23f, TextAlignmentOptions.Right, ScreenUI.Dim, 510f, 18f, 556f, 44f);

        for (int i = 0; i < Options; i++)
        {
            int at = i;
            RectTransform row = rows[i] = MenuKit.Place(ScreenUI.Box("Option" + i, f, MenuKit.Edge, MenuKit.Dark, 3f), 30f + i % 2 * 524f, 78f + i / 2 * 82f, 516f, 74f);
            labels[i] = MenuKit.Line("Label", row, 26f, TextAlignmentOptions.Left, ScreenUI.Text, 20f, 8f, 420f, 58f);
            icons[i] = MenuKit.Icon(row, 452f, 13f, 48f);
            MenuKit.Hit(row, () => Choose(at), () => { if (picked != at && talk != null && !talk.Over) { picked = at; Draw(); } });
        }

        // 할아버지 말: 오른쪽 위의 종이
        RectTransform note = ScreenUI.Box("Words", window.Panel.transform, Ink, Paper);
        ScreenUI.At(note, new Vector2(0.5f, 1f), new Vector2(400f, -236f), new Vector2(760f, 210f));
        speaker = MenuKit.Line("Speaker", note, 25f, TextAlignmentOptions.Left, new Color(0.17f, 0.42f, 0.2f, 1f), 30f, 20f, 700f, 38f);
        words = MenuKit.Place(ScreenUI.Label("Text", note, 31f, TextAlignmentOptions.TopLeft, Ink), 30f, 70f, 706f, 124f);
    }

    void Draw()
    {
        words.text = talk.Line;
        ShowFace(talk.Face);
        offerText.text = Loc.T($"Bonus now  <color={MenuKit.GoldHex}>+{talk.Offer}%</color>", $"지금 덤  <color={MenuKit.GoldHex}>+{talk.Offer}%</color>");
        for (int i = 0; i < Pips; i++)      // 5%는 반 칸 밝기
        {
            int part = talk.Offer - i * 10;
            pips[i].color = part >= 10 ? ScreenUI.Gold : part > 0 ? new Color(0.55f, 0.45f, 0.18f, 1f) : MenuKit.Dark;
        }
        if (talk.Over)
        {
            int percent = Mathf.RoundToInt(talk.Bonus * 100f);
            ShowResult(talk.Agreed
                ? $"<color={MenuKit.Good}>" + Loc.T("It's a deal!", "흥정 성공!") + "</color>  " + Loc.T($"Today's sell prices +{percent}%", $"오늘 파는 값 +{percent}%")
                : $"<color={MenuKit.Bad}>" + Loc.T("No deal.", "흥정이 깨졌어요.") + "</color>  " + Loc.T("Try again next market day.", "다음 장날에 다시 해 봐요."));
            return;
        }
        message.text = treats != null ? Loc.T("What will you offer? (You give one.)", "무엇을 드릴까요? (한 개 드려요)")
                     : talk.Left == HaggleTalk.Turns ? Loc.T("Listen to him and watch his face.", "할아버지 말과 얼굴을 잘 살펴보세요.")
                     : Loc.T($"Words left: {talk.Left}", $"남은 말 {talk.Left}번");
        List<string> food = treats ?? Treats();
        for (int i = 0; i < Options; i++)
        {
            string text, item = null;
            bool can = true, show = true;
            if (treats != null)
            {
                item = i < treats.Count ? treats[i] : null;
                show = i <= treats.Count;
                text = item != null ? ItemNames.Display(item) + $"  <size=21><color={MenuKit.Soft}>x{DataManager.instance.GetCount(item)}</color></size>" : Loc.T("Never mind", "그만두기");
            }
            else if (moves[i] == HaggleMove.Taste)
            {
                can = !talk.Tasted && food.Count > 0;
                text = talk.Tasted ? Loc.T("(He already had a taste.)", "(맛은 이미 보셨어요)")
                     : food.Count == 0 ? Loc.T("(No food in your bag)", "(가방에 드릴 음식이 없어요)")
                     : Loc.T("\"Have a taste of this.\"", "\"이거 맛 좀 보세요.\"");
            }
            else text = moves[i] == HaggleMove.Ask ? Loc.T("\"Could you go a bit higher?\"", "\"조금만 더 쳐주세요.\"")
                      : moves[i] == HaggleMove.Walk ? Loc.T("\"Maybe next time, then.\"", "\"그럼 다음에 올게요.\"")
                      : Loc.T($"\"Deal, at +{talk.Offer}%.\"", $"\"+{talk.Offer}%, 그 값에 할게요.\"");
            rows[i].gameObject.SetActive(show);
            rows[i].GetComponent<Image>().color = i == picked ? ScreenUI.Gold : MenuKit.Edge;
            rows[i].GetChild(0).GetComponent<Image>().color = i == picked ? MenuKit.Lit : MenuKit.Dark;
            labels[i].text = $"<color={MenuKit.GoldHex}>[{i + 1}]</color>  {text}";
            labels[i].color = can ? ScreenUI.Text : new Color(0.62f, 0.57f, 0.5f, 1f);
            MenuKit.SetIcon(icons[i], item);
        }
    }

    // 끝: 단추 대신 결과 한 줄을 크게
    void ShowResult(string text)
    {
        foreach (RectTransform row in rows) row.gameObject.SetActive(false);
        bool done = talk != null;
        offerText.gameObject.SetActive(done && talk.Agreed);
        foreach (Image pip in pips) pip.transform.parent.gameObject.SetActive(done && talk.Agreed);
        message.fontSize = 32f;
        message.color = ScreenUI.Text;
        message.alignment = TextAlignmentOptions.Center;
        MenuKit.Place(message, 30f, 104f, 1040f, 60f);
        message.text = text;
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
