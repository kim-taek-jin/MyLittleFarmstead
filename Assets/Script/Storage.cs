using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 궤짝(보관함). E키로 열고, 칸을 누르면 하나씩, Shift+누르기는 전부 옮깁니다.
// 창은 실행 중에 만듦: 왼쪽은 가방, 오른쪽은 궤짝.
public class Storage : MonoBehaviour
{
    private const int Cols = 6, Lines = 5;
    private const float Slot = 82f, Step = 90f;

    private bool isPlayerInRange;
    private DataManager dataManager;
    private MenuWindow window;
    private Side bag, box;
    private TextMeshProUGUI hint, info;
    private string pointed;      // 마우스가 가리키는 물건
    private bool pointedBag;     // 그 물건이 가방 쪽인지

    // 창의 한쪽 (가방 / 궤짝)
    private class Side
    {
        public bool isBag;
        public TextMeshProUGUI title, empty;
        public MenuTrack track;
        public List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>();
        public readonly ListCursor lines = new ListCursor(Lines);        // 여섯 칸씩 한 줄
        public readonly RectTransform[] slots = new RectTransform[Cols * Lines];
        public readonly Image[] icons = new Image[Cols * Lines];
        public readonly TextMeshProUGUI[] counts = new TextMeshProUGUI[Cols * Lines];
    }

    public GameObject storagePanel => window != null ? window.Panel : null;

    void Awake() { BuildWindow(); }

    void Start()
    {
        dataManager = DataManager.instance;
    }

    void Update()
    {
        if (window.IsOpen)
        {
            if (window.Listening && (KeyInput.Down(KeyCode.E) || KeyInput.Down(KeyCode.Escape))) window.Close();
        }
        else if (isPlayerInRange && KeyInput.Down(KeyCode.E) && !MenuWindow.Blocked)
        {
            pointed = null;
            bag.lines.Reset(); box.lines.Reset();
            window.Open();
            Draw();
        }
    }

    // ---------------------------------------------------------------- 창
    void BuildWindow()
    {
        window = new MenuWindow("StorageWindow", gameObject, new Vector2(1240f, 700f), ScreenUI.Border, ScreenUI.Fill);
        bag = BuildSide(true, 34f);
        box = BuildSide(false, 638f);
        info = MenuKit.Line("Info", window.Frame, 23f, TextAlignmentOptions.Left, ScreenUI.Text, 34f, 582f, 1172f, 40f);
        hint = MenuKit.Line("Hint", window.Frame, 20f, TextAlignmentOptions.Right, ScreenUI.Dim, 34f, 646f, 1172f, 34f);
    }

    Side BuildSide(bool isBag, float x)
    {
        var s = new Side { isBag = isBag };
        s.title = MenuKit.Line("Title", window.Frame, 32f, TextAlignmentOptions.Left, ScreenUI.Gold, x + 4f, 20f, 540f, 46f);
        RectTransform area = MenuKit.Place(ScreenUI.Box(isBag ? "Bag" : "Chest", window.Frame, MenuKit.Edge, MenuKit.Dark, 3f), x, 76f, 568f, 490f);
        MenuKit.Hit(area, null, null, by => Wheel(s, by));
        for (int i = 0; i < s.slots.Length; i++)
        {
            int at = i;
            RectTransform slot = s.slots[i] = MenuKit.Place(ScreenUI.Box("Slot", area, MenuKit.Edge, MenuKit.Lit, 3f), 14f + i % Cols * Step, 20f + i / Cols * Step, Slot, Slot);
            s.icons[i] = MenuKit.Icon(slot, 13f, 9f, 56f);
            s.counts[i] = MenuKit.Line("Count", slot, 22f, TextAlignmentOptions.BottomRight, ScreenUI.Text, 6f, 44f, 68f, 34f);
            MenuKit.Hit(slot, () => Move(s, at), () => Point(s, at), by => Wheel(s, by));
        }
        s.track = new MenuTrack(area, 552f, 20f, 442f, MenuKit.Lit, MenuKit.Edge);
        s.empty = MenuKit.Line("Empty", area, 24f, TextAlignmentOptions.Center, ScreenUI.Dim, 14f, 200f, 540f, 90f);
        return s;
    }

    void Wheel(Side s, int by) { s.lines.Scroll(by); Draw(); }

    void Point(Side s, int at)
    {
        int n = s.lines.Top * Cols + at;
        pointed = n < s.items.Count ? s.items[n].Key : null;
        pointedBag = s.isBag;
        Draw();
    }

    void Move(Side s, int at)
    {
        int n = s.lines.Top * Cols + at;
        if (n >= s.items.Count) return;
        dataManager.MoveItem(s.items[n].Key, s.isBag, MenuWindow.Shift ? int.MaxValue : 1);
        Sfx.Play("click", 0.6f);
        Draw();
        Point(s, at);            // 다 옮겨서 칸이 당겨졌으면 그 자리 물건의 설명으로
    }

    void Draw()
    {
        if (dataManager == null) dataManager = DataManager.instance;
        bag.title.text = Loc.T("Bag", "가방");
        box.title.text = Loc.T("Chest", "궤짝");
        bag.empty.text = Loc.T("Your bag is empty.", "가방이 비었어요.");
        box.empty.text = Loc.T("Nothing in here yet.", "아직 아무것도 없어요.");
        hint.text = Loc.T("Click: move one   [Shift] + click: move all   [E] or [Esc] Close", "누르기: 하나씩   [Shift] + 누르기: 전부   [E] 또는 [Esc] 닫기");
        info.text = string.IsNullOrEmpty(pointed)
            ? $"<color={MenuKit.Soft}>" + Loc.T("Point at an item to see what it is.", "물건을 가리키면 무엇인지 보여요.") + "</color>"
            : $"<color={MenuKit.GoldHex}>{ItemNames.Display(pointed)}</color>   {MenuKit.Describe(pointed, MenuKit.Good)}";
        DrawSide(bag, dataManager.inventory);
        DrawSide(box, dataManager.storage);
    }

    void DrawSide(Side s, Dictionary<string, int> source)
    {
        s.items = source.Where(p => p.Value > 0).OrderBy(p => ItemDB.SortKey(p.Key)).ToList();
        s.lines.SetCount((s.items.Count + Cols - 1) / Cols);
        s.empty.gameObject.SetActive(s.items.Count == 0);
        for (int i = 0; i < s.slots.Length; i++)
        {
            int n = s.lines.Top * Cols + i;
            bool has = n < s.items.Count;
            s.slots[i].gameObject.SetActive(s.items.Count > 0);        // 빈 칸도 자리는 보이게
            s.slots[i].GetComponent<Image>().color = has && s.isBag == pointedBag && s.items[n].Key == pointed ? ScreenUI.Gold : MenuKit.Edge;
            MenuKit.SetIcon(s.icons[i], has ? s.items[n].Key : null);
            s.counts[i].text = has && s.items[n].Value > 1 ? s.items[n].Value.ToString() : "";
        }
        s.track.Show(s.lines);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            HUD.Toast(Loc.T("Press E to open the storage box.", "E를 눌러 궤짝을 열어요."), 2f);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = false;
            window.Close();
        }
    }
}
