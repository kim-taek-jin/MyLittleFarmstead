using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 문구점 외상 장부를 펼쳐 보는 화면. 새로 긋는 줄이 있으면 펼친 뒤에 왼쪽에서 오른쪽으로 그어짐.
// 글과 규칙은 Stationery, 부르는 곳은 StationeryScenes.
public class LedgerScreen : MonoBehaviour
{
    static readonly Color Cover = new Color(0.36f, 0.22f, 0.2f, 1f), Paper = new Color(0.93f, 0.88f, 0.76f, 1f);
    static readonly Color Rule = new Color(0.74f, 0.71f, 0.66f, 1f), Ink = new Color(0.2f, 0.17f, 0.22f, 1f), Faint = new Color(0.45f, 0.4f, 0.38f, 1f);
    static readonly Color Pencil = new Color(0.68f, 0.24f, 0.2f, 1f), Smudge = new Color(0.62f, 0.58f, 0.56f, 1f);
    const float W = 1120f, H = 700f, RowTop = 132f, RowH = 78f, Left = 60f, Right = 1060f;
    const float Wait = 0.35f, Draw = 0.4f;

    static LedgerScreen current;
    public static bool Open => current != null;

    MenuWindow window;
    RectTransform stroke;                    // 이번에 긋는 줄
    float time;
    System.Action after;
    bool Drawn => stroke == null || time >= Wait + Draw;

    // strike = 이번에 그을 줄 (-1이면 보기만)
    public static void Show(List<LedgerRow> rows, int strike, System.Action done)
    {
        if (current != null) current.Close();
        ScreenUI.EnsureEventSystem();
        LedgerScreen s = new GameObject("LedgerScreen").AddComponent<LedgerScreen>();
        current = s;
        s.after = done;
        s.Build(rows, strike);
        s.window.Open();
        Sfx.Play("page", 0.8f);
    }

    void Build(List<LedgerRow> rows, int strike)
    {
        window = new MenuWindow("LedgerWindow", gameObject, new Vector2(W, H), Cover, Paper, 0.6f);
        RectTransform f = window.Frame;
        MenuKit.Line("Title", f, 38f, TextAlignmentOptions.Center, Ink, 200f, 34f, W - 400f, 54f).text = Loc.T("Tab book", "외상 장부");
        MenuKit.Place(ScreenUI.Rect("Head", f, Ink), Left, 108f, Right - Left, 3f);
        for (int i = 0; i < rows.Count; i++)
        {
            LedgerRow r = rows[i];
            float y = RowTop + i * RowH;
            Color ink = r.blurred ? Smudge : Ink;
            MenuKit.Line("Name", f, 27f, TextAlignmentOptions.Left, ink, Left + 12f, y, 330f, 52f).text = r.name;
            MenuKit.Line("Item", f, 27f, TextAlignmentOptions.Left, r.blurred ? Faint : Ink, Left + 352f, y, 296f, 52f).text = r.item;
            MenuKit.Line("Note", f, 24f, TextAlignmentOptions.Right, Faint, Left + 652f, y, 336f, 52f).text = r.note;
            MenuKit.Place(ScreenUI.Rect("Rule", f, Rule), Left, y + 62f, Right - Left, 2f);
            if (!r.crossed && i != strike) continue;
            RectTransform line = MenuKit.Place(ScreenUI.Rect("Strike", f, Pencil), Left + 4f, y + 24f, Right - Left - 8f, 5f);
            if (i == strike) { stroke = line; line.sizeDelta = new Vector2(0f, 5f); }
        }
        RectTransform b = MenuKit.Place(ScreenUI.Box("Button", f, ScreenUI.Border, MenuKit.Lit, 3f), W / 2f - 145f, H - 84f, 290f, 54f);
        MenuKit.Line("Label", b, 24f, TextAlignmentOptions.Center, ScreenUI.Text, 6f, 4f, 278f, 46f).text = Loc.T("Close", "덮기") + "  <size=20>[Space]</size>";
        MenuKit.Hit(b, Next);
    }

    void Update()
    {
        if (window == null) return;
        if (stroke != null && !Drawn)
        {
            float was = time;
            time += Time.unscaledDeltaTime;
            if (was < Wait && time >= Wait) Sfx.Play("swish", 0.7f);
            Stretch();
        }
        if (!window.Listening) return;
        if (KeyInput.Down(KeyCode.Escape) || KeyInput.Down(KeyCode.E) || MenuWindow.Accept()) Next();
    }

    void Stretch() => stroke.sizeDelta = new Vector2(Mathf.Round(Mathf.Clamp01((time - Wait) / Draw) * 31f) / 31f * (Right - Left - 8f), 5f);

    // 긋는 중에 누르면 다 그어 놓고, 다 그었으면 덮음
    void Next()
    {
        if (!Drawn) { time = Wait + Draw; Stretch(); return; }
        Close();
    }

    public void Close()
    {
        if (current != this) return;
        System.Action done = after;
        current = null; after = null;
        window.Close();
        if (window.Panel != null) Destroy(window.Panel.transform.parent.gameObject);
        Destroy(gameObject);
        done?.Invoke();
    }

    void OnDestroy() { if (current == this) current = null; }        // 장면이 바뀌어 사라질 때
}
