using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 만들기, 궤짝, 장보기, 흥정, 쓰러짐 창의 바탕: 뒤를 어둡게 덮고 가운데에 창 하나. 장면에 놓지 않고 실행 중에 만들며, 장면이 바뀌면 같이 사라집니다.
// 창이 열려 있는 동안(Busy) 주인공은 걷지 않고, 다른 창을 여는 키도 듣지 않습니다.
public class MenuWindow
{
    public const int Order = 460;       // 정보 상자, 핫바 위 / 그림 보기(470), 안내 글(500) 아래

    static readonly List<MenuWindow> all = new List<MenuWindow>();
    static int closedFrame = -10;

    public readonly GameObject Panel;       // 켜고 끄는 것
    public readonly RectTransform Frame;    // 창 (왼쪽 위 기준으로 MenuKit.Place)

    public bool IsOpen => Panel != null && Panel.activeInHierarchy;
    // 키를 듣는지: 맨 나중에 연 창만, 그리고 연 바로 그 키([E])로 다시 닫히지 않게 다음 프레임부터
    public bool Listening => IsOpen && Time.frameCount > openedFrame && all.FindLast(w => w.IsOpen) == this;
    int openedFrame;

    // 열려 있거나, 바로 이 프레임에 닫힘 (Esc 한 번에 창도 닫히고 멈춤 메뉴도 열리는 일이 없게)
    public static bool Busy => Time.frameCount == closedFrame || AnyOpen;

    public static bool AnyOpen
    {
        get
        {
            foreach (MenuWindow w in all) if (w.IsOpen) return true;
            return false;
        }
    }

    // 다른 큰 창이 떠 있어 지금 열면 겹치는지
    public static bool Blocked => TitleScreen.Blocking || PauseMenu.Open || HUD.DialogueOpen || HUD.AlbumOpen || HUD.AnnouncementOpen
                                  || PixelHUD.BagOpen || PixelHUD.ViewOpen || ChoiceMenu.Open || Busy;

    public MenuWindow(string name, GameObject owner, Vector2 size, Color border, Color fill, float dim = 0.5f, int order = Order)
    {
        all.RemoveAll(w => w.Panel == null);        // 지난 장면의 창
        RectTransform canvas = ScreenUI.Canvas(name, order);
        SceneManager.MoveGameObjectToScene(canvas.gameObject, owner.scene);
        RectTransform shade = ScreenUI.Rect("Shade", canvas, new Color(0f, 0f, 0f, dim), true);     // 뒤쪽 클릭을 막음
        ScreenUI.Stretch(shade);
        Panel = shade.gameObject;
        Frame = ScreenUI.Box("Frame", shade, border, fill);
        ScreenUI.At(Frame, new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), size);
        Panel.SetActive(false);
        all.Add(this);
    }

    public void Open()
    {
        if (IsOpen) return;
        openedFrame = Time.frameCount;
        all.Remove(this); all.Add(this);
        Panel.SetActive(true);
        Sfx.Play("open", 0.8f);
    }

    public void Close()
    {
        if (!IsOpen) return;
        closedFrame = Time.frameCount;
        Panel.SetActive(false);
        Sfx.Play("close", 0.8f);
    }

    public static int UpDown()
    {
        if (KeyInput.Down(KeyCode.UpArrow) || KeyInput.Down(KeyCode.W)) return -1;
        if (KeyInput.Down(KeyCode.DownArrow) || KeyInput.Down(KeyCode.S)) return 1;
        return 0;
    }

    public static int LeftRight()
    {
        if (KeyInput.Down(KeyCode.LeftArrow) || KeyInput.Down(KeyCode.A)) return -1;
        if (KeyInput.Down(KeyCode.RightArrow) || KeyInput.Down(KeyCode.D)) return 1;
        return 0;
    }

    public static bool Accept() => KeyInput.Down(KeyCode.Space) || KeyInput.Down(KeyCode.Return) || KeyInput.Down(KeyCode.KeypadEnter);

    public static bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
}

// 창 안을 그리는 도구. 자리는 모두 왼쪽 위에서 잰 값 (아래로 갈수록 y가 커짐)
public static class MenuKit
{
    public static readonly Color Dark = new Color(0.13f, 0.09f, 0.07f, 1f);
    public static readonly Color Edge = new Color(0.45f, 0.34f, 0.22f, 1f);
    public static readonly Color Lit = new Color(0.29f, 0.2f, 0.13f, 1f);
    public const string Good = "#9dff9d", Bad = "#ff9a8a", Soft = "#c8c0b0", GoldHex = "#ffd84a";

    public static T Place<T>(T c, float x, float y, float w, float h) where T : Component
    {
        var rt = (RectTransform)c.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return c;
    }

    // 한 줄 글 (넘치면 ...)
    public static TextMeshProUGUI Line(string name, Transform parent, float size, TextAlignmentOptions align, Color color, float x, float y, float w, float h)
    {
        TextMeshProUGUI t = Place(ScreenUI.Label(name, parent, size, align, color), x, y, w, h);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    public static Image Icon(Transform parent, float x, float y, float size)
    {
        Image img = Place(ScreenUI.Rect("Icon", parent, Color.white), x, y, size, size).GetComponent<Image>();
        img.preserveAspect = true;
        return img;
    }

    public static void SetIcon(Image img, string item)
    {
        img.sprite = string.IsNullOrEmpty(item) ? null : ItemAssets.SpriteFor(item);
        img.enabled = img.sprite != null;
    }

    public static MenuHit Hit(Component c, Action click, Action enter = null, Action<int> wheel = null)
    {
        c.GetComponent<Image>().raycastTarget = true;
        MenuHit hit = c.gameObject.AddComponent<MenuHit>();
        hit.click = click; hit.enter = enter; hit.wheel = wheel;
        return hit;
    }

    // 설명 한 줄과 먹었을 때의 효과
    public static string Describe(string item, string soft)
    {
        ItemDef def = ItemDB.Get(item);
        if (def == null) return "";
        string text = ItemNames.Description(def) ?? "";
        if (!def.IsEdible) return text;
        var gains = new List<string>();
        if (def.hunger > 0f) gains.Add(Loc.T("Food", "배부름") + $" +{def.hunger:0}");
        if (def.thirst > 0f) gains.Add(Loc.T("Water", "목마름") + $" +{def.thirst:0}");
        if (def.heart > 0f) gains.Add(Loc.T("Heart", "마음") + $" +{def.heart:0}");
        return (text == "" ? "" : text + "  ") + $"<color={soft}>{string.Join("  ", gains)}</color>";
    }
}

// 마우스: 누르기, 가리키기, 휠
public class MenuHit : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IScrollHandler
{
    public Action click, enter;
    public Action<int> wheel;

    public void OnPointerClick(PointerEventData e) { if (e == null || e.button == PointerEventData.InputButton.Left) click?.Invoke(); }
    public void OnPointerEnter(PointerEventData e) { enter?.Invoke(); }
    public void OnScroll(PointerEventData e)
    {
        if (Mathf.Abs(e.scrollDelta.y) > 0.01f) wheel?.Invoke(e.scrollDelta.y > 0f ? -1 : 1);
    }
}

// 목록이 길 때 옆에 보이는 막대 (어디쯤인지만 알려 줌)
public class MenuTrack
{
    readonly RectTransform back, thumb;
    readonly float height;

    public MenuTrack(Transform parent, float x, float y, float h, Color track, Color bar)
    {
        height = h;
        back = MenuKit.Place(ScreenUI.Rect("Track", parent, track), x, y, 8f, h);
        thumb = ScreenUI.Rect("Thumb", back, bar);
    }

    public void Show(ListCursor c)
    {
        back.gameObject.SetActive(c.Scrollable);
        if (!c.Scrollable) return;
        float size = Mathf.Max(28f, Mathf.Round(height * c.Visible / c.Count));
        MenuKit.Place(thumb, 0f, Mathf.Round((height - size) * c.Top / c.MaxTop), 8f, size);
    }
}
