using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class ItemForSale
{
    public string itemName;
    public int price;
}

// 행복슈퍼 장보기. E키로 열고, [사기] / [팔기]를 넘깁니다.
// 판매 가격은 '살아있는 시장'(오늘의 수요, 많이 팔면 하락, 흥정 보너스)에 따라 변합니다.
// 창은 실행 중에 만듦: 칸이 아니라, 줄 쳐진 장부에 물건과 값을 한 줄씩.
public class Shop : MonoBehaviour
{
    [Header("판매할 아이템 목록")]
    public List<ItemForSale> itemsForSale = new List<ItemForSale>();

    private bool isPlayerInRange;
    private bool isBuyMode = true;
    private DataManager dataManager;

    private const int Rows = 9;
    private static readonly Color Paper = new Color(0.95f, 0.91f, 0.81f, 1f), Ink = new Color(0.27f, 0.18f, 0.11f, 1f), Faded = new Color(0.44f, 0.34f, 0.25f, 1f),
        Rule = new Color(0.76f, 0.8f, 0.78f, 1f), Red = new Color(0.8f, 0.45f, 0.4f, 1f), Cover = new Color(0.24f, 0.33f, 0.3f, 1f), Marked = new Color(1f, 0.9f, 0.55f, 1f);
    private const string RedInk = "#b0402c";

    private MenuWindow window;
    private readonly ListCursor cursor = new ListCursor(Rows);
    private readonly List<Entry> entries = new List<Entry>();
    private readonly Row[] rows = new Row[Rows];
    private TextMeshProUGUI title, money, news, info, hint, empty, buyText, sellText;
    private RectTransform buyTab, sellTab;
    private MenuTrack track;

    private struct Entry { public string item; public int price, have; }
    private class Row { public Image back, icon; public TextMeshProUGUI name, note, price; }

    public GameObject shopPanel => window != null ? window.Panel : null;

    // F-1: 명숙 아주머니(Villager)에게 말을 걸면 할 이야기가 없을 때 장 보기가 열림
    public static Shop Current { get; private set; }
    void Awake() { Current = this; BuildWindow(); }
    void OnDestroy() { if (Current == this) Current = null; }

    // F-3b: 명숙 아주머니가 바다에 간 날
    static bool ClosedToday()
    {
        DataManager d = DataManager.instance;
        if (d == null || !Autumn.ShopClosed(d.story, d.Today)) return false;
        HUD.Toast(Loc.T("\"Closed today.\" The shelves are tidy and the fridge hums to itself. Come back tomorrow.", "'오늘 쉽니다.' 선반은 가지런하고, 냉장고 혼자 웅웅거려요. 내일 다시 와요."), 3.5f);
        return true;
    }

    public static bool OpenNow()
    {
        if (Current == null) return false;
        if (MenuWindow.Busy || ClosedToday()) return true;
        Current.window.Open();
        Current.ShowTab(true);
        return true;
    }

    void Start()
    {
        dataManager = DataManager.instance;
    }

    void Update()
    {
        if (!window.IsOpen)
        {
            bool talkFirst = Villager.InRange != null && Villager.InRange.villagerId == "myeong";   // 아주머니가 먼저 받음
            if (isPlayerInRange && !talkFirst && KeyInput.Down(KeyCode.E) && !MenuWindow.Blocked) OpenNow();
            return;
        }
        if (!window.Listening) return;
        if (KeyInput.Down(KeyCode.E) || KeyInput.Down(KeyCode.Escape)) { window.Close(); return; }
        int side = MenuWindow.LeftRight(), move = MenuWindow.UpDown();
        if (side != 0 && isBuyMode != side < 0) { Sfx.Play("click", 0.5f); ShowTab(side < 0); }
        if (move != 0) { cursor.Move(move); Sfx.Play("click", 0.5f); Draw(); }
        if (MenuWindow.Accept()) Trade(cursor.Index);
    }

    public void ShowTab(bool buy)
    {
        isBuyMode = buy;
        ReadEntries();
        cursor.Reset();
        Draw();
    }

    // ---------------------------------------------------------------- 창 (장부)
    void BuildWindow()
    {
        window = new MenuWindow("ShopWindow", gameObject, new Vector2(1060f, 760f), Cover, Paper);
        RectTransform f = window.Frame;
        MenuKit.Place(ScreenUI.Rect("Spine", f, Cover), 0f, 0f, 34f, 760f);
        for (int i = 0; i < 9; i++) MenuKit.Place(ScreenUI.Rect("Stitch", f, Paper), 15f, 32f + i * 82f, 4f, 40f);
        title = MenuKit.Line("Title", f, 36f, TextAlignmentOptions.Left, Ink, 64f, 20f, 480f, 48f);
        buyTab = MenuKit.Place(ScreenUI.Box("BuyTab", f, Faded, Paper, 3f), 700f, 18f, 160f, 52f);
        buyText = MenuKit.Line("Label", buyTab, 26f, TextAlignmentOptions.Center, Ink, 4f, 4f, 152f, 44f);
        MenuKit.Hit(buyTab, () => { Sfx.Play("click", 0.5f); ShowTab(true); });
        sellTab = MenuKit.Place(ScreenUI.Box("SellTab", f, Faded, Paper, 3f), 868f, 18f, 160f, 52f);
        sellText = MenuKit.Line("Label", sellTab, 26f, TextAlignmentOptions.Center, Ink, 4f, 4f, 152f, 44f);
        MenuKit.Hit(sellTab, () => { Sfx.Play("click", 0.5f); ShowTab(false); });
        money = MenuKit.Line("Money", f, 25f, TextAlignmentOptions.Left, Ink, 64f, 78f, 300f, 38f);
        news = MenuKit.Line("News", f, 23f, TextAlignmentOptions.Right, Faded, 370f, 78f, 658f, 38f);

        for (int i = 0; i < Rows; i++)
        {
            int at = i;
            float y = 122f + i * 58f;
            Row r = rows[i] = new Row();
            RectTransform line = MenuKit.Place(ScreenUI.Rect("Row" + i, f, Paper), 38f, y, 984f, 56f);
            r.back = line.GetComponent<Image>();
            MenuKit.Place(ScreenUI.Rect("Rule", f, Rule), 38f, y + 56f, 984f, 2f);
            r.icon = MenuKit.Icon(line, 34f, 6f, 44f);
            r.name = MenuKit.Line("Name", line, 27f, TextAlignmentOptions.Left, Ink, 112f, 5f, 420f, 46f);
            r.note = MenuKit.Line("Note", line, 21f, TextAlignmentOptions.Right, Faded, 540f, 5f, 270f, 46f);
            r.price = MenuKit.Line("Price", line, 27f, TextAlignmentOptions.Right, Ink, 820f, 5f, 144f, 46f);
            MenuKit.Hit(line, () => Trade(cursor.Top + at), () => { cursor.Select(cursor.Top + at); Draw(); }, Wheel);
        }
        MenuKit.Place(ScreenUI.Rect("Margin", f, Red), 132f, 122f, 2f, 522f);      // 장부의 빨간 세로줄
        track = new MenuTrack(f, 1030f, 122f, 522f, Rule, Faded);
        empty = MenuKit.Line("Empty", f, 25f, TextAlignmentOptions.Center, Faded, 150f, 296f, 860f, 56f);
        info = MenuKit.Line("Info", f, 22f, TextAlignmentOptions.Left, Ink, 64f, 656f, 964f, 38f);
        hint = MenuKit.Line("Hint", f, 20f, TextAlignmentOptions.Right, Faded, 64f, 706f, 964f, 34f);
    }

    void Wheel(int by) { cursor.Scroll(by); Draw(); }

    void Draw()
    {
        MarketState m = dataManager.market;
        title.text = Loc.T("Happy Mart ledger", "행복슈퍼 장부");
        buyText.text = Loc.T("Buy", "사기");
        sellText.text = Loc.T("Sell", "팔기");
        PaintTab(buyTab, buyText, isBuyMode);
        PaintTab(sellTab, sellText, !isBuyMode);
        money.text = Loc.T("Your money: ", "가진 돈 ") + $"{dataManager.gold}G";
        news.text = Loc.T("Wanted today: ", "오늘 잘 팔리는 것: ") + $"<color={RedInk}>{ItemNames.Display(m.demandItem)} +{MarketState.DemandBonus * 100f:0}%</color>"
            + (m.haggleBonus > 0f ? "   " + Loc.T("Haggle bonus", "흥정 덤") + $" +{m.haggleBonus * 100f:0}%" : "");
        hint.text = isBuyMode
            ? Loc.T("Click or [Space]: buy one   [A] [D] Buy / Sell   [E] or [Esc] Close", "누르기 또는 [Space]: 하나 사기   [A] [D] 사기 / 팔기   [E] 또는 [Esc] 닫기")
            : Loc.T("Click or [Space]: sell one   [A] [D] Buy / Sell   [E] or [Esc] Close", "누르기 또는 [Space]: 하나 팔기   [A] [D] 사기 / 팔기   [E] 또는 [Esc] 닫기");
        empty.gameObject.SetActive(entries.Count == 0);
        empty.text = Loc.T("Nothing to sell yet. (Tools can't be sold.)", "아직 팔 것이 없어요. (연장은 팔 수 없어요)");

        for (int i = 0; i < Rows; i++)
        {
            Row r = rows[i];
            int n = cursor.Top + i;
            bool used = n < entries.Count;
            r.back.color = used && n == cursor.Index ? Marked : Paper;
            r.back.raycastTarget = used;
            r.name.text = r.note.text = r.price.text = "";
            MenuKit.SetIcon(r.icon, used ? entries[n].item : null);
            if (!used) continue;
            Entry e = entries[n];
            bool poor = isBuyMode && dataManager.gold < e.price;
            r.name.text = ItemNames.Display(e.item);
            r.name.color = poor ? Faded : Ink;
            string have = e.have > 0 ? Loc.T($"in bag: {e.have}", $"가방에 {e.have}개") : "";
            r.note.text = !isBuyMode && m.demandItem == e.item ? $"<color={RedInk}>" + Loc.T("wanted", "잘 팔려요") + $"</color>   {have}" : have;
            r.price.text = poor ? $"<color={RedInk}>{e.price}G</color>" : $"{e.price}G";
        }
        track.Show(cursor);
        info.text = cursor.Index < 0 ? "" : MenuKit.Describe(entries[cursor.Index].item, "#4d6b2c");
    }

    static void PaintTab(RectTransform tab, TextMeshProUGUI label, bool on)
    {
        tab.GetComponent<Image>().color = on ? Ink : Faded;
        tab.GetChild(0).GetComponent<Image>().color = on ? Marked : Paper;
        label.color = on ? Ink : Faded;
    }

    // ---------------------------------------------------------------- 사고팔기
    void Trade(int n)
    {
        if (n < 0 || n >= entries.Count) return;
        cursor.Select(n);
        Entry e = entries[n];
        if (isBuyMode)
        {
            if (dataManager.gold < e.price)
            {
                HUD.Toast(Loc.T("Not enough gold!", "돈이 모자라요!"));
                return;
            }
            dataManager.AddGold(-e.price);
            dataManager.AddItem(e.item, 1);
            HUD.Toast(Loc.T($"Bought {e.item}.", $"{ItemNames.With(e.item, "을", "를")} 샀어요."), 2f);
        }
        else
        {
            int price = dataManager.SellItem(e.item);
            if (price <= 0)
            {
                HUD.Toast(Loc.T("You can't sell that.", "그건 팔 수 없어요."));
                return;
            }
            HUD.Toast(Loc.T($"Sold {e.item} for {price}G.", $"{ItemNames.With(e.item, "을", "를")} {price}G에 팔았어요."), 2f);
        }
        ReadEntries();
        Draw();
    }

    void Add(string item, int price)
    {
        item = ItemDB.Normalize(item);
        entries.Add(new Entry { item = item, price = price, have = dataManager.GetCount(item) });
    }

    void ReadEntries()
    {
        if (dataManager == null) dataManager = DataManager.instance;
        entries.Clear();
        if (isBuyMode)
        {
            // 씬에 정해진 상품 + 주민 덕분에 새로 들어온 상품
            var stock = new List<ItemForSale>(itemsForSale);
            {
                foreach (var unlock in VillagerDB.ShopUnlocks)
                {
                    if (dataManager.story.IsUnlocked(unlock.Key)) stock.Add(unlock.Value);
                }
                if (dataManager.CurrentSeason >= Season.Autumn) stock.Add(new ItemForSale { itemName = "Pumpkin Seed", price = 70 });
                if (!dataManager.HasItem("Mattock")) stock.Add(new ItemForSale { itemName = "Mattock", price = 150 });
                // 장 담그기 재료 (K-2)
                stock.Add(new ItemForSale { itemName = "Soybeans", price = 12 });
                stock.Add(new ItemForSale { itemName = "Salt", price = 8 });
                // 마실 것 (W-1)
                stock.Add(new ItemForSale { itemName = WaterRules.BottledTea, price = WaterRules.BottledTeaPrice });
                stock.Add(new ItemForSale { itemName = WaterRules.RoastedBarley, price = WaterRules.RoastedBarleyPrice });
                // 봄 (F-1)
                if (dataManager.CurrentSeason >= Season.Spring || SecondWinter.On(dataManager.story)) stock.Add(new ItemForSale { itemName = "Rice Flour", price = 15 });
                if (dataManager.CurrentSeason == Season.Spring) stock.Add(new ItemForSale { itemName = "Pepper Seedling", price = 25 });
                if (dataManager.CurrentSeason == Season.Summer) stock.Add(new ItemForSale { itemName = "Cucumber Seedling", price = 20 });   // F-2c
                if (dataManager.CurrentSeason == Season.Autumn) stock.Add(new ItemForSale { itemName = "Cabbage Seedling", price = 20 });   // F-3c
                if (MarketState.IsMarketDay(dataManager.Today))
                    foreach (ItemStack fair in MarketState.FairStock) stock.Add(new ItemForSale { itemName = fair.itemName, price = fair.count });   // 장날 (count = 가격)
            }
            foreach (var item in stock)
            {
                // 지금 마음의 계절에 자라지 않는 씨앗은 아직 팔지 않습니다.
                CropDef crop = CropDB.FromSeed(ItemDB.Normalize(item.itemName));
                if (crop != null && !crop.GrowsIn(dataManager.CurrentSeason)) continue;
                Add(item.itemName, item.price);
            }
        }
        else
        {
            // 도구는 팔 수 없습니다.
            foreach (var item in dataManager.inventory.Where(p => p.Value > 0 && ItemDB.CanSell(p.Key)).OrderBy(p => ItemDB.SortKey(p.Key)))
                Add(item.Key, dataManager.GetSellPrice(item.Key));
        }
        cursor.SetCount(entries.Count);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInRange = true;
            HUD.Toast(Loc.T("Press E to trade at the stall.", "E를 눌러 가게에서 사고팔아요."), 2.5f);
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
