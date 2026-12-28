// 창 그려 보기와 창 동작 테스트. 실행: Ui.dll ko|en [그림 자리를 적을 폴더]
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

static class Program
{
    static int passed, failed;
    static string folder;
    static DataManager D => DataManager.instance;

    static void Check(bool ok, string what) { if (ok) passed++; else { failed++; Console.WriteLine("  실패: " + what); } }

    static int Main(string[] args)
    {
        Loc.Set(args[0] == "ko" ? Lang.Ko : Lang.En);
        folder = args.Length > 1 ? args[1] : null;
        if (folder != null) Directory.CreateDirectory(folder);
        Cursor(); Crafting(); Chest(); Market(); Haggle(); Collapse(); Settings(); Broken(); Ledger();
        Console.WriteLine(failed == 0 ? $"창 통과 ({args[0]}, {passed})" : $"창 실패 {failed} / {passed + failed} ({args[0]})");
        return failed == 0 ? 0 : 1;
    }

    static void Cursor()
    {
        var c = new ListCursor(3);
        c.SetCount(0); c.Move(1); c.Scroll(2);
        Check(c.Index == -1 && c.Top == 0 && !c.Scrollable, "빈 목록");
        c.SetCount(5); c.Reset();
        for (int i = 0; i < 9; i++) c.Move(1);
        Check(c.Index == 4 && c.Top == 2, "아래 끝에서 멈춤");
        c.Move(-1); Check(c.Index == 3 && c.Top == 2, "보이는 동안은 화면이 그대로");
        c.Scroll(-9); Check(c.Top == 0 && c.Index == 3, "휠은 화면만");
        c.Move(-1); c.Move(-9); Check(c.Index == 0 && c.Top == 0, "위 끝에서 멈춤");
        c.Move(9); c.SetCount(2); Check(c.Index == 1 && c.Top == 0, "목록이 줄면 안으로");
    }

    static void Fresh() { DataManager.instance = new DataManager { gold = 50 }; HUD.Toasts.Clear(); Agungi.PlayerNear = false; }

    static T Make<T>() where T : Component { var c = new GameObject(typeof(T).Name).AddComponent<T>(); Call(c, "Start"); return c; }
    static void Call(object o, string method) => o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, null);

    // 한 프레임에 키 하나
    static void Press(Component c, KeyCode k) { Time.frameCount++; KeyInput.pressed = k; Call(c, "Update"); KeyInput.pressed = KeyCode.None; Time.frameCount++; }

    static IEnumerable<GameObject> Under(GameObject root) => new[] { root }.Concat(root.transform.Cast<Transform>().SelectMany(t => Under(t.gameObject)));
    static List<TMP_Text> Texts(GameObject panel) => Under(panel).Where(g => g.activeInHierarchy).Select(g => g.GetComponent<TMP_Text>()).Where(t => t != null && t.text != "").ToList();
    static bool Shows(GameObject panel, string text) => Texts(panel).Any(t => t.text.Contains(text));
    static MenuHit HitWith(GameObject panel, string name) => Texts(panel).Where(t => t.text == name).Select(t => t.transform.parent.GetComponent<MenuHit>()).First(h => h != null);
    static void Click(MenuHit h) { h.OnPointerEnter(null); h.OnPointerClick(null); }

    // ---------------------------------------------------------------- 만들기
    static void Crafting()
    {
        Fresh();
        foreach (string u in new[] { "recipe_copper_can", "recipe_carrot_cake", "fishing", "season_autumn", "howto_oiji", "forest_open" }) D.story.Unlock(u);
        D.AddItem("Watering Can"); D.AddItem("Wood", 12); D.AddItem("Stone", 6); D.AddItem("Potato", 2); D.AddItem("Hoe");
        var c = Make<CraftingManager>();
        Check(!c.craftingPanel.activeInHierarchy && !MenuWindow.Busy, "처음에는 닫혀 있음");
        PixelHUD.BagOpen = true; Press(c, KeyCode.C); PixelHUD.BagOpen = false;
        Check(!MenuWindow.AnyOpen, "가방이 열려 있으면 만들기 창이 겹치지 않음");
        Press(c, KeyCode.C);
        Check(MenuWindow.AnyOpen, "[C]로 열림");
        Dump(c.craftingPanel, "craft_ready");
        Check(Shows(c.craftingPanel, ItemNames.Display("Mattock")), "만들 수 있는 곡괭이가 맨 앞");
        Press(c, KeyCode.Space);
        Check(D.HasItem("Mattock") && D.GetCount("Wood") == 7 && D.GetCount("Stone") == 1, "[Space]로 만들면 재료가 줄고 물건이 생김");
        int wood = D.GetCount("Wood");
        Press(c, KeyCode.Space);
        Check(D.GetCount("Wood") == wood && D.GetCount("Mattock") == 1 && HUD.Toasts.Count == 2, "모자라면 만들어지지 않고 까닭을 말함");
        for (int i = 0; i < 40; i++) Press(c, KeyCode.DownArrow);
        Dump(c.craftingPanel, "craft_bottom");
        Press(c, KeyCode.E);
        Check(!MenuWindow.AnyOpen, "[E]로 닫힘");

        Agungi.PlayerNear = true;
        Time.frameCount++; c.ToggleCraftingWindow();
        KeyInput.pressed = KeyCode.E; Call(c, "Update"); KeyInput.pressed = KeyCode.None;
        Check(MenuWindow.AnyOpen, "아궁이에서 [E]로 연 바로 그 프레임에 다시 닫히지 않음");
        Click(HitWith(c.craftingPanel, ItemNames.Display("Baked Potato")));
        Dump(c.craftingPanel, "craft_agungi");
        Press(c, KeyCode.Space);
        Check(D.HasItem("Baked Potato"), "아궁이 앞에서는 모닥불 없이 요리");
        Time.frameCount++; KeyInput.pressed = KeyCode.Escape; Call(c, "Update"); KeyInput.pressed = KeyCode.None;
        Check(!MenuWindow.AnyOpen && MenuWindow.Busy, "Esc로 닫은 프레임에는 아직 바쁨 (멈춤 메뉴가 같이 열리지 않게)");
        Time.frameCount++;
        Check(!MenuWindow.Busy, "다음 프레임에는 끝");
    }

    // ---------------------------------------------------------------- 궤짝
    static void Chest()
    {
        Fresh();
        var s = Make<Storage>();
        Press(s, KeyCode.E);
        Check(!MenuWindow.AnyOpen, "멀리서는 열리지 않음");
        s.GetType().GetField("isPlayerInRange", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(s, true);
        Press(s, KeyCode.E);
        Dump(s.storagePanel, "chest_empty");
        Press(s, KeyCode.E);
        Check(!MenuWindow.AnyOpen, "[E]로 닫힘");
        foreach (string n in new[] { "Hoe", "Watering Can", "Scythe" }) D.AddItem(n);
        D.AddItem("Wood", 128); D.AddItem("Stone", 41); D.AddItem("Carrot", 3); D.AddItem("Rice Cake", 2); D.AddItem("Carrot Seed", 5);
        int k = 0;
        foreach (string n in Everything().Take(38)) D.storage[n] = 1 + k++ * 7 % 30;
        Press(s, KeyCode.E);
        MenuHit wood = SlotOf(s, "Wood", "Bag");
        Click(wood);
        Check(D.GetCount("Wood") == 127, "누르면 하나");
        Input.held.Add(KeyCode.LeftShift); Click(SlotOf(s, "Wood", "Bag")); Input.held.Clear();
        Check(!D.HasItem("Wood") && D.storage["Wood"] >= 128, "Shift+누르기는 전부");
        SlotOf(s, "Rice Cake", "Bag").OnPointerEnter(null);
        Check(Shows(s.storagePanel, ItemNames.Display("Rice Cake")), "가리키면 이름");
        Dump(s.storagePanel, "chest_full");
        SlotOf(s, "Rice Cake", "Bag").OnScroll(new PointerEventData { scrollDelta = new Vector2(0f, -1f) });
        Press(s, KeyCode.Escape);
        Check(!MenuWindow.AnyOpen, "Esc로 닫힘");
    }

    static MenuHit SlotOf(Storage s, string item, string side) => Under(s.storagePanel).Where(g => g.name == "Slot" && g.transform.parent.gameObject.name == side && g.activeInHierarchy)
        .First(g => { Image i = Under(g).First(x => x.name == "Icon").GetComponent<Image>(); return i.enabled && i.sprite.name == ItemAssets.SpriteFor(item).name; }).GetComponent<MenuHit>();

    static IEnumerable<string> Everything() => ((Dictionary<string, ItemDef>)typeof(ItemDB).GetField("items", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).Keys;

    // ---------------------------------------------------------------- 장보기
    static void Market()
    {
        Fresh();
        D.market.demandItem = "Potato";
        D.AddItem("Apple", 3); D.AddItem("Hoe");
        var s = Make<Shop>();
        foreach (var (n, p) in new[] { ("Wood", 5), ("Carrot Seed", 10), ("Campfire", 50), ("Strawberry Seed", 50), ("Corn Seed", 30), ("Potato Seed", 40), ("Bread", 20), ("Apple", 12) })
            s.itemsForSale.Add(new ItemForSale { itemName = n, price = p });
        Time.frameCount++;
        Check(Shop.OpenNow() && MenuWindow.AnyOpen, "이웃이 열어 줌");
        Dump(s.shopPanel, "shop_buy");
        Press(s, KeyCode.Space);
        Check(D.gold == 45 && D.HasItem("Wood"), "사면 돈이 줄고 가방에 들어옴");
        for (int i = 0; i < 8; i++) Press(s, KeyCode.DownArrow);
        int gold = D.gold;
        D.gold = 0; Press(s, KeyCode.Space);
        Check(D.gold == 0 && HUD.Toasts.Count == 2, "돈이 모자라면 못 삼");
        D.gold = gold;
        foreach (var (n, c) in new[] { ("Potato", 6), ("Carrot", 12), ("Doenjang", 1), ("Kimchi", 2) }) D.AddItem(n, c);
        Press(s, KeyCode.RightArrow);
        Check(!Shows(s.shopPanel, ItemNames.Display("Hoe")), "연장은 팔 물건에 없음");
        Click(HitWith(s.shopPanel, ItemNames.Display("Potato")));
        int price = D.gold - gold;
        Check(D.GetCount("Potato") == 5 && price > 0, "눌러서 하나 팜");
        Dump(s.shopPanel, "shop_sell");
        D.market.haggleBonus = 0.5f; s.ShowTab(false); Dump(s.shopPanel, "shop_haggle");
        D.inventory.Clear(); s.ShowTab(false); Dump(s.shopPanel, "shop_none");
        Press(s, KeyCode.Space);
        Press(s, KeyCode.E);
        Check(!MenuWindow.AnyOpen, "[E]로 닫힘");
    }

    // ---------------------------------------------------------------- 흥정
    static void Haggle()
    {
        // 사정(날), 누르는 키, 결과 덤, 그림 이름. 3일 = 허리 아픈 날, 8일 = 출출한 날, 18일 = 다들 조른 날
        Try(3, 0.5f, "tired", KeyCode.Alpha1, KeyCode.Alpha3, KeyCode.Alpha1);
        Try(8, 0.5f, "hungry", KeyCode.Alpha2, KeyCode.Alpha1, KeyCode.Alpha1, KeyCode.Alpha3, KeyCode.Alpha1);
        Try(18, 0f, "stubborn", KeyCode.Alpha1, KeyCode.Alpha1);
        Try(3, 0.2f, "deal", KeyCode.Space, KeyCode.RightArrow, KeyCode.DownArrow, KeyCode.Space);
        Check(!HaggleGame.Showing && !MenuWindow.AnyOpen, "장면을 떠나면 끝");
    }

    static void Try(int day, float bonus, string name, params KeyCode[] keys)
    {
        Fresh();
        D.Today = day;
        if (name != "tired") { D.AddItem("Potato", 3); D.AddItem("Carrot", 5); D.AddItem("Rice Cake", 2); D.AddItem("Baked Potato"); D.AddItem("Hoe"); D.AddItem("Potato Seed"); }
        int food = D.inventory.Values.Sum();
        var back = new GameObject("BGMG_0").AddComponent<SpriteRenderer>();
        back.sprite = PixelArt.Load("World/bg_minigame");
        HaggleGame.ReturnScene = "Market";
        var h = Make<HaggleGame>();
        GameObject panel = GameObject.All.Last(g => g.name == "Shade");
        Check(HaggleGame.Showing && MenuWindow.Busy, "흥정하는 동안 다른 창은 안 열림");
        Dump(panel, $"haggle_{name}_0", back.sprite.name);
        var pause = new GameObject("PauseMenu", typeof(RectTransform)).AddComponent<PauseMenu>(); pause.Show(); Press(h, KeyCode.Alpha4); pause.Close(); Call(pause, "OnDestroy"); Object.Destroy(pause.gameObject);
        Check(!D.market.haggledToday, "멈춤 메뉴에서 누른 키는 흥정이 아님");
        if (name == "tired") { Press(h, KeyCode.Alpha2); Check(Shows(panel, Loc.T("No food", "음식이 없어요")), "드릴 음식이 없으면 못 고름"); }
        for (int i = 0; i < keys.Length; i++) { Press(h, keys[i]); Dump(panel, $"haggle_{name}_{i + 1}", back.sprite.name); }
        Check(D.market.haggledToday && Mathf.Abs(D.market.haggleBonus - bonus) < 0.001f, $"{name}: +{bonus} (나온 값 {D.market.haggleBonus})");
        Check(back.sprite.name == "World/bg_minigame_" + (bonus > 0f ? "good" : "no"), "표정이 바뀜");
        if (name == "hungry") Check(D.inventory.Values.Sum() == food - 1 && D.HasItem("Potato Seed") && D.HasItem("Hoe"), "맛보기로 음식 하나만 줄어듦");
        Press(h, KeyCode.Alpha1);
        Check(Mathf.Abs(D.market.haggleBonus - bonus) < 0.001f, "끝난 뒤에는 안 바뀜");
        Check(h.invoked == "ReturnToFarm", "조금 뒤에 돌아감");
        Call(h, "ReturnToFarm");
        Check(UnityEngine.SceneManagement.SceneManager.Loaded == "Market", "장터로 돌아감");
        Call(h, "OnDestroy"); Object.Destroy(panel.transform.parent.gameObject); Object.Destroy(h.gameObject); Object.Destroy(back.gameObject);
    }

    // ---------------------------------------------------------------- 쓰러짐
    static void Collapse()
    {
        Fresh(); D.hunger = 0f;
        int rises = 0;
        Time.unscaledTime = 10f;
        CollapseScreen s = CollapseScreen.Show(() => rises++);
        GameObject panel = GameObject.All.Last(g => g.name == "Shade");
        Dump(panel, "collapse");
        Press(s, KeyCode.Space);
        Check(rises == 0 && MenuWindow.AnyOpen, "쓰러지자마자 누른 키로는 넘어가지 않음");
        Time.unscaledTime = 11f;
        Press(s, KeyCode.Space);
        Check(rises == 1 && !MenuWindow.AnyOpen, "[Space]로 일어남");
        D.thirst = 0f; SaveSystem.Has = false;
        CollapseScreen.Show(() => rises++);
        panel = GameObject.All.Last(g => g.name == "Shade");
        Dump(panel, "collapse_nosave");
        Time.unscaledTime = 13f;
        Click(Under(panel).First(g => g.name == "Rise").GetComponent<MenuHit>());
        Check(rises == 2, "눌러서 일어남");
    }

    // ---------------------------------------------------------------- 설정, 조작법, 글꼴 사용권
    static GameObject Shade() => GameObject.All.Last(g => g.name == "Shade");
    static void Tap(GameObject panel, string text) => Texts(panel).First(t => t.text == text).transform.parent.GetComponent<Button>().onClick.Invoke();
    static void Esc(PauseMenu p)          // 한 프레임: 창의 Update가 먼저, 멈춤 메뉴의 LateUpdate가 나중
    {
        Time.frameCount++; KeyInput.pressed = KeyCode.Escape;
        foreach (HelpScreen h in Object.FindObjectsByType<HelpScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Call(h, "Update");
        Call(p, "LateUpdate"); KeyInput.pressed = KeyCode.None; Time.frameCount++;
    }

    static void Settings()
    {
        Fresh();
        var p = new GameObject("PauseMenu", typeof(RectTransform)).AddComponent<PauseMenu>();
        GameObject panel = GameObject.All.Last(g => g.name == "Panel");
        p.Show();
        Dump(panel, "pause");
        Check(PauseMenu.Open && Shows(panel, Loc.T("Save & Quit", "저장하고 끝내기")) && Shows(panel, Loc.T("Full", "전체 화면")), "멈춤 메뉴");
        Tap(panel, ">"); Check(Screen.width == 1280 && !Screen.fullScreen && Shows(panel, "1280 x 720"), "창 크기 1280");
        Tap(panel, ">"); Check(Screen.width == 1600 && Shows(panel, "1600 x 900"), "창 크기 1600");
        Tap(panel, ">"); Check(Screen.fullScreen && Screen.width == 1920, "다시 전체 화면");
        Tap(panel, "<"); Check(!Screen.fullScreen && Screen.width == 1600, "거꾸로도 돎");
        p.Close(); p.Show(); Check(Shows(panel, "1600 x 900"), "다시 열어도 지금 크기");

        D.SaveFails = true; Application.Quitted = false;
        Tap(panel, Loc.T("Save & Quit", "저장하고 끝내기"));
        Dump(panel, "pause_savefail");
        Check(!Application.Quitted && Shows(panel, Loc.T("Press again", "한 번 더")), "저장에 실패하면 바로 끝내지 않음");
        Tap(panel, Loc.T("Save & Quit", "저장하고 끝내기")); Check(Application.Quitted, "한 번 더 누르면 끝냄");
        p.Close();

        p.Show(true);
        Dump(panel, "settings_title");
        Check(!Shows(panel, Loc.T("Save", "저장하기")) && Shows(panel, Loc.T("Settings", "설정")), "타이틀의 설정에는 저장이 없음");
        Tap(panel, Loc.T("Controls", "조작법"));
        Dump(Shade(), "controls");
        Check(HelpScreen.Busy && Shows(Shade(), "F5"), "조작법");
        Esc(p); Check(!MenuWindow.AnyOpen && PauseMenu.Open, "Esc 한 번에는 조작법만 닫힘");
        Tap(panel, Loc.T("Font licenses", "글꼴 사용권"));
        GameObject shade = Shade(); var help = Object.FindFirstObjectByType<HelpScreen>();
        Dump(shade, "credits_galmuri");
        Check(Shows(shade, "Lee Minseo"), "갈무리 사용권");
        for (int i = 0; i < 99; i++) Press(help, KeyCode.DownArrow);
        Dump(shade, "credits_end");
        Check(Shows(shade, "FONT SOFTWARE") && !Shows(shade, "Lee Minseo"), "끝까지 내려감");
        Press(help, KeyCode.RightArrow); Dump(shade, "credits_pixelify"); Check(Shows(shade, "Pixelify Sans Project Authors"), "영어 글꼴 사용권");
        Press(help, KeyCode.RightArrow); Dump(shade, "credits_liberation"); Check(Shows(shade, "Red Hat"), "예비 글꼴 사용권");
        Esc(p); Check(PauseMenu.Open && !HelpScreen.Busy, "사용권만 닫힘");
        Esc(p); Check(!PauseMenu.Open, "다음 Esc에 설정이 닫힘");
        Call(p, "OnDestroy"); Object.Destroy(p.gameObject);
    }

    static void Broken()
    {
        HelpScreen.SaveNotice(SaveHealth.Good); HelpScreen.SaveNotice(SaveHealth.None);
        Check(!MenuWindow.AnyOpen, "저장이 멀쩡하면 안내 없음");
        foreach (SaveHealth h in new[] { SaveHealth.Backup, SaveHealth.Broken })
        {
            HelpScreen.SaveNotice(h);
            Dump(Shade(), "notice_" + h.ToString().ToLowerInvariant());
            Check(HelpScreen.Busy, "안내가 뜸");
            var s = Object.FindFirstObjectByType<HelpScreen>();
            Time.frameCount++; KeyInput.pressed = KeyCode.Space; Call(s, "Update"); KeyInput.pressed = KeyCode.None;
            Check(!MenuWindow.AnyOpen && HelpScreen.Busy, "닫은 그 프레임에는 타이틀이 같은 키를 듣지 않음");
            Time.frameCount++; Check(!HelpScreen.Busy, "다음 프레임부터 타이틀로");
        }
    }

    static void Ledger()
    {
        Fresh();
        var s = new StoryState { season = 2, highestSeason = 2 };
        int closed = 0;
        LedgerScreen.Show(Stationery.Rows(s), -1, () => closed++);
        Dump(Shade(), "ledger_new");
        Check(LedgerScreen.Open && Shows(Shade(), Loc.T("Class leader Park", "박 반장")) && Texts(Shade()).Count >= 17, "장부 다섯 줄");
        Press(Object.FindFirstObjectByType<LedgerScreen>(), KeyCode.E); Check(closed == 1 && !LedgerScreen.Open, "[E]로 덮음");
        foreach (string id in Stationery.Debtors) s.shop.paid.Add(id);
        s.shop.mine = "cash";
        LedgerScreen.Show(Stationery.Rows(s), 5, () => closed++);
        var l = Object.FindFirstObjectByType<LedgerScreen>();
        Press(l, KeyCode.Space); Check(LedgerScreen.Open && closed == 1, "긋는 중에 누르면 줄부터 다 그음");
        Dump(Shade(), "ledger_done");
        Press(l, KeyCode.Space); Check(closed == 2 && !MenuWindow.AnyOpen, "한 번 더 누르면 덮음");
    }

    // ---------------------------------------------------------------- 자리 적기 (render.js가 그림으로)
    static void Dump(GameObject panel, string name, string back = null)
    {
        var items = new List<object>();
        if (back != null) items.Add(new { kind = "box", path = "Back", x = -40f, y = -20f, w = 2000f, h = 1118f, color = "rgba(255,255,255,1)", sprite = back });
        Walk(panel.transform, 0f, 0f, 1920f, 1080f, items);
        if (folder != null) File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(items));
    }

    // 자리 계산은 Unity의 RectTransform과 같게 (y는 위로), 적을 때만 위에서 아래로
    static void Walk(Transform t, float px, float py, float pw, float ph, List<object> items)
    {
        if (!t.gameObject.activeSelf) return;
        var r = (RectTransform)t;
        float w = (r.anchorMax.x - r.anchorMin.x) * pw + r.sizeDelta.x, h = (r.anchorMax.y - r.anchorMin.y) * ph + r.sizeDelta.y;
        float x = px + (r.anchorMin.x + (r.anchorMax.x - r.anchorMin.x) * r.pivot.x) * pw + r.anchoredPosition.x - w * r.pivot.x;
        float y = py + (r.anchorMin.y + (r.anchorMax.y - r.anchorMin.y) * r.pivot.y) * ph + r.anchoredPosition.y - h * r.pivot.y;
        Graphic g = t.gameObject.GetComponent<Graphic>();
        string path = t.gameObject.name;
        if (g is Image img && img.enabled) items.Add(new { kind = "box", path, x, y = 1080f - y - h, w, h, color = Css(img.color), sprite = img.sprite?.name });
        if (g is TMP_Text txt && txt.text != "")
            items.Add(new { kind = "text", path, x, y = 1080f - y - h, w, h, color = Css(txt.color), txt.text, size = txt.fontSize, align = (int)txt.alignment, wrap = txt.textWrappingMode == TextWrappingModes.Normal });
        foreach (Transform k in t) Walk(k, x, y, w, h, items);
    }

    static string Css(Color c) => FormattableString.Invariant($"rgba({c.r * 255:0},{c.g * 255:0},{c.b * 255:0},{c.a:0.##})");
}
