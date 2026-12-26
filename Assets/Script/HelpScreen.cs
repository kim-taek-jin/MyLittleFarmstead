using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 설정에서 여는 화면 (F-5b): 조작법, 글꼴 사용권. 그리고 저장 파일이 망가졌을 때의 안내.
// 타이틀과 멈춤 메뉴 위에 뜨고, 닫으면 스스로 없어집니다.
public class HelpScreen : MonoBehaviour
{
    const int Order = 530;                       // 멈춤 메뉴(520) 위
    const int Lines = 20, LineChars = 96;

    static HelpScreen current;
    static int closedFrame = -10;
    // 떠 있거나 바로 이 프레임에 닫힘 (Esc 한 번에 아래 메뉴까지 닫히지 않게)
    public static bool Busy => current != null || Time.frameCount == closedFrame;

    MenuWindow window;

    // 사용권 화면
    ListCursor cursor;
    MenuTrack track;
    readonly List<TextMeshProUGUI> rows = new List<TextMeshProUGUI>();
    readonly List<RectTransform> tabs = new List<RectTransform>();
    TextMeshProUGUI use;
    List<string> text;
    int tab;

    static HelpScreen Make(string title, float w, float h)
    {
        if (current != null) current.Close();
        ScreenUI.EnsureEventSystem();
        HelpScreen s = new GameObject("HelpScreen").AddComponent<HelpScreen>();
        current = s;
        s.window = new MenuWindow("HelpWindow", s.gameObject, new Vector2(w, h), ScreenUI.Border, ScreenUI.Fill, 0.72f, Order);
        MenuKit.Line("Title", s.window.Frame, 40f, TextAlignmentOptions.Center, ScreenUI.Gold, 200f, 26f, w - 400f, 56f).text = title;
        return s;
    }

    void Button(string label, float x, float y, float w, System.Action act)
    {
        RectTransform b = MenuKit.Place(ScreenUI.Box("Button", window.Frame, ScreenUI.Border, MenuKit.Lit, 3f), x, y, w, 54f);
        MenuKit.Line("Label", b, 24f, TextAlignmentOptions.Center, ScreenUI.Text, 6f, 4f, w - 12f, 46f).text = label;
        MenuKit.Hit(b, act);
    }

    static string CloseText => Loc.T("Close", "닫기") + "  <size=20>[Esc]</size>";

    // ---------------------------------------------------------------- 조작법
    public static void Controls()
    {
        const float W = 1280f, H = 780f;
        HelpScreen s = Make(Loc.T("Controls", "조작법"), W, H);
        var keys = new (string key, string what)[]
        {
            (Loc.T("WASD / Arrows", "WASD / 방향키"), Loc.T("Walk", "걷기")),
            (Loc.T("1-8 / Wheel", "1-8 / 휠"), Loc.T("Choose what to hold", "손에 들 물건 고르기")),
            (Loc.T("Left click", "왼쪽 클릭"), Loc.T("Use it, or harvest", "손에 든 것 쓰기, 거두기")),
            (Loc.T("Right click / F", "오른쪽 클릭 / F"), Loc.T("Eat what you hold", "들고 있는 음식 먹기")),
            ("E", Loc.T("Talk, look, open, pick up", "말 걸기, 살펴보기, 줍기")),
            (Loc.T("Space / E", "스페이스 / E"), Loc.T("Next line in a talk", "이야기 다음으로 넘기기")),
            (Loc.T("Shift + click", "Shift + 클릭"), Loc.T("Move the whole stack", "궤짝에서 한꺼번에 옮기기")),
            ("C", Loc.T("Crafting", "만들기")),
            ("I", Loc.T("Bag", "가방")),
            ("M", Loc.T("Village map", "마을 지도")),
            ("J", Loc.T("Journal", "생활 일지")),
            ("P", Loc.T("Album", "앨범")),
            ("F5", Loc.T("Save now (sleeping saves too)", "바로 저장 (잠들 때도 저장돼요)")),
            ("Esc", Loc.T("Close a window, pause", "창 닫기, 잠깐 멈추기")),
        };
        RectTransform f = s.window.Frame;
        for (int i = 0; i < keys.Length; i++)
        {
            float x = i < 7 ? 50f : 670f, y = 108f + i % 7 * 78f, k = i < 7 ? 220f : 90f;
            RectTransform cap = MenuKit.Place(ScreenUI.Box("Key", f, MenuKit.Edge, MenuKit.Dark, 3f), x, y, k, 54f);
            MenuKit.Line("Label", cap, 24f, TextAlignmentOptions.Center, ScreenUI.Gold, 6f, 4f, k - 12f, 46f).text = keys[i].key;
            MenuKit.Line("What", f, 25f, TextAlignmentOptions.Left, ScreenUI.Text, x + k + 20f, y + 4f, 560f - k - 20f, 46f).text = keys[i].what;
        }
        s.Button(CloseText, W / 2f - 130f, H - 88f, 260f, s.Close);
        s.window.Open();
    }

    // ---------------------------------------------------------------- 글꼴 사용권
    static readonly (string name, string file, string en, string ko)[] Fonts =
    {
        ("Galmuri11", "Galmuri-OFL", "Korean letters", "한글 글자"),
        ("Pixelify Sans", "OFL", "English letters", "영어 글자"),
        ("Liberation Sans", "LiberationSans-OFL", "Spare letters", "예비 글자"),
    };

    public static void Credits()
    {
        const float W = 1280f, H = 860f;
        HelpScreen s = Make(Loc.T("Fonts & Licenses", "글꼴과 사용권"), W, H);
        RectTransform f = s.window.Frame;
        for (int i = 0; i < Fonts.Length; i++)
        {
            int index = i;
            RectTransform t = MenuKit.Place(ScreenUI.Box("Tab", f, ScreenUI.Border, MenuKit.Lit, 3f), 50f + i * 300f, 96f, 284f, 52f);
            MenuKit.Line("Label", t, 24f, TextAlignmentOptions.Center, ScreenUI.Text, 6f, 3f, 272f, 46f).text = Fonts[i].name;
            MenuKit.Hit(t, () => s.ShowFont(index));
            s.tabs.Add(t);
        }
        s.use = MenuKit.Line("Use", f, 22f, TextAlignmentOptions.Right, ScreenUI.Dim, 960f, 98f, 270f, 46f);
        s.cursor = new ListCursor(Lines);
        RectTransform box = MenuKit.Place(ScreenUI.Rect("Text", f, MenuKit.Dark), 50f, 164f, W - 100f, 540f);
        MenuKit.Hit(box, null, null, d => s.Scroll(d * 3));
        for (int i = 0; i < Lines; i++)
            s.rows.Add(MenuKit.Line("Line", box, 20f, TextAlignmentOptions.Left, ScreenUI.Text, 20f, 10f + i * 26f, W - 156f, 26f));
        s.track = new MenuTrack(box, W - 120f, 10f, 520f, new Color(0f, 0f, 0f, 0.4f), ScreenUI.Border);
        MenuKit.Line("Own", f, 22f, TextAlignmentOptions.Left, ScreenUI.Dim, 50f, 716f, W - 100f, 36f).text =
            Loc.T("Pictures and sounds were made for this game.", "그림과 소리는 이 게임을 위해 만들었어요.");
        s.Button(CloseText, W / 2f - 130f, H - 88f, 260f, s.Close);
        s.ShowFont(0);
        s.window.Open();
    }

    void ShowFont(int i)
    {
        tab = i;
        for (int k = 0; k < tabs.Count; k++) tabs[k].GetComponent<Image>().color = k == i ? ScreenUI.Gold : MenuKit.Edge;
        use.text = Loc.T(Fonts[i].en, Fonts[i].ko);
        TextAsset file = Resources.Load<TextAsset>("Fonts/" + Fonts[i].file);
        text = Wrap(file != null ? file.text : "SIL Open Font License 1.1\nhttps://openfontlicense.org", LineChars);
        cursor.SetCount(text.Count);
        cursor.Reset();
        Draw();
    }

    void Scroll(int d) { cursor.Scroll(d); Draw(); }

    void Draw()
    {
        for (int i = 0; i < rows.Count; i++) rows[i].text = cursor.Top + i < text.Count ? text[cursor.Top + i] : "";
        track.Show(cursor);
    }

    // 낱말 사이에서 줄 나누기 (한 줄에 max 글자까지)
    public static List<string> Wrap(string text, int max)
    {
        var lines = new List<string>();
        foreach (string raw in text.Replace("\r", "").Replace("\t", "    ").TrimEnd().Split('\n'))
        {
            string rest = raw.TrimEnd();
            while (rest.Length > max)
            {
                int cut = rest.LastIndexOf(' ', max);
                if (cut <= 0) cut = max;
                lines.Add(rest.Substring(0, cut).TrimEnd());
                rest = rest.Substring(cut).TrimStart();
            }
            lines.Add(rest);
        }
        return lines;
    }

    // ---------------------------------------------------------------- 저장 파일이 망가졌을 때
    public static void SaveNotice(SaveHealth health)
    {
        if (health != SaveHealth.Backup && health != SaveHealth.Broken) return;
        const float W = 980f, H = 430f;
        bool back = health == SaveHealth.Backup;
        HelpScreen s = Make(back ? Loc.T("Opened your earlier save", "하나 전 저장으로 열었어요")
                                 : Loc.T("Couldn't read your save", "저장 파일을 읽지 못했어요"), W, H);
        TextMeshProUGUI body = MenuKit.Place(ScreenUI.Label("Body", s.window.Frame, 26f, TextAlignmentOptions.Center, ScreenUI.Text), 50f, 104f, W - 100f, 190f);
        body.text = (back ? Loc.T("Your last save was damaged, so the one before it was opened.\nA little of what you did last may be missing.",
                                  "마지막 저장 파일이 망가져서, 그 바로 전 저장으로 열었어요.\n마지막에 한 일이 조금 빠져 있을 수 있어요.")
                          : Loc.T("Both the save file and its spare copy are damaged.\nYou can start a new game for now.",
                                  "저장 파일과 여벌 파일이 모두 망가져 있어요.\n지금은 처음부터 새로 시작할 수 있어요."))
                    + "\n\n" + Loc.T("The damaged file was not erased. It is still in the save folder.", "망가진 파일은 지우지 않고 저장 폴더에 남겨 두었어요.");
        bool folder = Application.platform != RuntimePlatform.WebGLPlayer;
        if (folder) s.Button(Loc.T("Open save folder", "저장 폴더 열기"), W / 2f - 300f, H - 96f, 290f, SaveSystem.OpenFolder);
        s.Button(Loc.T("OK", "알겠어요") + "  <size=20>[Space]</size>", folder ? W / 2f + 10f : W / 2f - 145f, H - 96f, 290f, s.Close);
        s.window.Open();
    }

    void Update()
    {
        if (!window.Listening) return;
        if (KeyInput.Down(KeyCode.Escape) || MenuWindow.Accept()) { Close(); return; }
        if (cursor == null) return;
        int d = MenuWindow.UpDown(), side = MenuWindow.LeftRight();
        if (d != 0) Scroll(d * 3);
        if (side != 0) { ShowFont((tab + side + Fonts.Length) % Fonts.Length); Sfx.Play("click"); }
    }

    public void Close()
    {
        if (current != this) return;
        window.Close();
        End();
    }

    // 장면이 바뀌어 사라질 때도
    void OnDestroy() { if (current == this) End(); }

    void End()
    {
        current = null;
        closedFrame = Time.frameCount;
        if (window.Panel != null) Destroy(window.Panel.transform.parent.gameObject);
        Destroy(gameObject);
    }
}
