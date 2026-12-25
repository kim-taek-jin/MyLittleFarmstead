using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

// 만들기 창. [C]로 열고 닫습니다 (불을 땐 아궁이 앞에서는 [E]로도).
// 씬에 연결된 레시피(allRecipes) + 코드로 추가되는 기본 레시피(요리, 도구 업그레이드)를 보여줍니다.
// 창은 실행 중에 만듦: 왼쪽은 목록, 오른쪽은 고른 것의 재료와 [만들기].
public class CraftingManager : MonoBehaviour
{
    public Recipe[] allRecipes;

    [Tooltip("체크하면 코드에 정의된 기본 레시피(요리, 구리 물뿌리개)를 함께 보여줍니다.")]
    public bool includeBuiltInRecipes = true;

    private DataManager dataManager;
    private readonly List<Recipe> recipes = new List<Recipe>();

    private const int Rows = 9, Parts = 4;
    private MenuWindow window;
    private readonly ListCursor cursor = new ListCursor(Rows);
    private List<Recipe> shown = new List<Recipe>();
    private TextMeshProUGUI title, note, hint, nameText, descText, haveText, partsTitle, craftText;
    private Image bigIcon;
    private RectTransform craftButton;
    private MenuTrack track;
    private readonly Row[] rows = new Row[Rows];
    private readonly Row[] parts = new Row[Parts];

    private class Row { public RectTransform box; public Image fill, icon; public TextMeshProUGUI name, side; }

    public GameObject craftingPanel => window != null ? window.Panel : null;

    void Awake() { BuildWindow(); }

    void Start()
    {
        dataManager = DataManager.instance;
        BuildRecipeList();
    }

    void Update()
    {
        if (!window.IsOpen)
        {
            if (KeyInput.Down(KeyCode.C) && !MenuWindow.Blocked) ToggleCraftingWindow();
            return;
        }
        if (!window.Listening) return;
        if (KeyInput.Down(KeyCode.C) || KeyInput.Down(KeyCode.E) || KeyInput.Down(KeyCode.Escape)) { window.Close(); return; }
        int move = MenuWindow.UpDown();
        if (move != 0) { cursor.Move(move); Sfx.Play("click", 0.5f); Draw(); }
        if (MenuWindow.Accept()) CraftSelected();
    }

    void BuildRecipeList()
    {
        recipes.Clear();
        if (allRecipes != null) recipes.AddRange(allRecipes.Where(r => r != null && r.resultItem != null));
        if (!includeBuiltInRecipes) return;

        foreach (Recipe recipe in CreateBuiltInRecipes())
        {
            bool exists = recipes.Any(r => r.name == recipe.name);
            if (!exists) recipes.Add(recipe);
        }
    }

    static IEnumerable<Recipe> CreateBuiltInRecipes()
    {
        // 주민에게 배우는 레시피 (해금 전에는 목록에 안 보임)
        yield return Make("Copper Watering Can", 1, "", new ItemInfo("Watering Can", 1), new ItemInfo("Stone", 10), new ItemInfo("Wood", 5)).Locked("recipe_copper_can");
        yield return Make("Carrot Pancake", 1, "Campfire", new ItemInfo("Carrot", 2), new ItemInfo("Potato", 1)).Locked("recipe_carrot_cake");
        yield return Make("Grilled Fish", 1, "Campfire", new ItemInfo("Minnow", 1), new ItemInfo("Wood", 1)).Locked("fishing", "Recipe_Grilled Fish (Minnow)");
        yield return Make("Grilled Fish", 2, "Campfire", new ItemInfo("Carp", 1), new ItemInfo("Wood", 1)).Locked("fishing", "Recipe_Grilled Fish (Carp)");
        yield return Make("Pumpkin Porridge", 1, "Campfire", new ItemInfo("Pumpkin", 1), new ItemInfo("Rice Cake", 1)).Locked("season_autumn");
        yield return Make("Mattock", 1, "", new ItemInfo("Wood", 5), new ItemInfo("Stone", 5));
        // 장 담그기 (K-2): 메주는 집 부엌 아궁이에서만 쑴. 장으로 만드는 집밥
        yield return Make(WaterRules.HomemadeTea, WaterRules.TeaPerBrew, "Agungi", new ItemInfo(WaterRules.RoastedBarley, 1), new ItemInfo("Wood", 1));   // W-1: 집 보리차
        yield return Make("Azalea Hwajeon", 2, "Campfire", new ItemInfo("Rice Flour", 1), new ItemInfo("Azalea", 2));   // F-1: 진달래 화전
        yield return Make("Chilled Oiji Soup", 1, "", new ItemInfo("Oiji", 1), new ItemInfo("Red Pepper", 1)).Locked("howto_oiji");   // F-2c: 불 없이. 오이지를 담가 본 뒤에 보임
        yield return Make("Bowl of New Rice", 1, "Campfire", new ItemInfo("New Rice", 1)).Locked("season_autumn");   // F-3a: 햅쌀밥
        yield return Make("Cabbage Doenjang Soup", 1, "Campfire", new ItemInfo("Napa Cabbage", 1), new ItemInfo("Doenjang", 1)).Locked("season_autumn");   // F-3c
        yield return Make("Kimchi Stew", 1, "Campfire", new ItemInfo("Kimchi", 1), new ItemInfo("Gochugaru", 1)).Locked("season_autumn");
        yield return Make("Fresh Meju", 1, "Agungi", new ItemInfo("Soybeans", JangState.SoybeansPerMeju), new ItemInfo("Wood", 1));
        yield return Make("Doenjang Stew", 1, "Campfire", new ItemInfo("Doenjang", 1), new ItemInfo("Potato", 1), new ItemInfo("Carrot", 1));
        yield return Make("Braised Potatoes", 2, "Campfire", new ItemInfo("Potato", 2), new ItemInfo("Ganjang", 1));
        yield return Make("Spring Greens", 1, "", new ItemInfo("Wild Garlic", 1), new ItemInfo("Fern Sprout", 1)).Locked("forest_open");
        yield return Make("Morel Soup", 1, "Campfire", new ItemInfo("Morel", 2), new ItemInfo("Wild Garlic", 1)).Locked("forest_open");
        yield return Make("Roasted Carrot", 1, "Campfire", new ItemInfo("Carrot", 2), new ItemInfo("Wood", 1));
        yield return Make("Baked Potato", 1, "Campfire", new ItemInfo("Potato", 1), new ItemInfo("Wood", 1));
        yield return Make("Steamed Corn", 1, "Campfire", new ItemInfo("Corn", 2));
        yield return Make("Strawberry Jam", 1, "Campfire", new ItemInfo("Strawberry", 3));
    }

    static Recipe Make(string result, int count, string station, params ItemInfo[] required)
    {
        Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
        recipe.name = "Recipe_" + result;
        recipe.resultItem = new ItemInfo(result, count);
        recipe.requiredItems = required;
        recipe.requiredStation = station;
        return recipe;
    }

    public void ToggleCraftingWindow()
    {
        if (window.IsOpen) { window.Close(); return; }
        if (MenuWindow.Busy) return;
        if (dataManager == null) dataManager = DataManager.instance;
        // 지금 만들 수 있는 것부터 (열 때 한 번만 정해서, 만드는 동안 줄이 뛰지 않게)
        shown = recipes.Where(IsAvailable).OrderBy(r => CanCraft(r, out _) ? 0 : 1).ToList();
        cursor.SetCount(shown.Count);
        cursor.Reset();
        window.Open();
        Draw();
    }

    bool IsAvailable(Recipe recipe)
    {
        if (string.IsNullOrEmpty(recipe.requiredUnlock)) return true;
        DataManager data = DataManager.instance;
        return data != null && data.story.IsUnlocked(recipe.requiredUnlock);
    }

    // 아궁이 앞이면 모닥불이 없어도 요리할 수 있고, 메주는 아궁이에서만
    bool StationReady(Recipe recipe) => string.IsNullOrEmpty(recipe.requiredStation) || dataManager.HasItem(recipe.requiredStation)
        || (Agungi.PlayerNear && (recipe.requiredStation == "Campfire" || recipe.requiredStation == "Agungi"));

    bool CanCraft(Recipe recipe, out string reason)
    {
        reason = "";
        if (dataManager == null) dataManager = DataManager.instance;
        if (dataManager == null) return false;

        if (!StationReady(recipe))
        {
            reason = Loc.T($"Needs a {recipe.requiredStation}.", $"{ItemNames.With(recipe.requiredStation, "이", "가")} 있어야 해요.");
            return false;
        }
        foreach (ItemInfo requiredItem in recipe.requiredItems)
        {
            if (!dataManager.HasItem(requiredItem.itemName, requiredItem.count))
            {
                reason = Loc.T($"Not enough {requiredItem.itemName}.", $"{ItemNames.With(requiredItem.itemName, "이", "가")} 모자라요.");
                return false;
            }
        }
        return true;
    }

    // ---------------------------------------------------------------- 창
    void BuildWindow()
    {
        window = new MenuWindow("CraftingWindow", gameObject, new Vector2(1240f, 700f), ScreenUI.Border, ScreenUI.Fill);
        RectTransform f = window.Frame;
        title = MenuKit.Line("Title", f, 36f, TextAlignmentOptions.Left, ScreenUI.Gold, 34f, 20f, 300f, 48f);
        note = MenuKit.Line("Note", f, 22f, TextAlignmentOptions.Right, ScreenUI.Dim, 560f, 26f, 646f, 40f);
        hint = MenuKit.Line("Hint", f, 20f, TextAlignmentOptions.Right, ScreenUI.Dim, 34f, 646f, 1172f, 34f);

        for (int i = 0; i < Rows; i++)
        {
            int at = i;
            Row r = rows[i] = new Row();
            r.box = MenuKit.Place(ScreenUI.Box("Recipe" + i, f, MenuKit.Edge, MenuKit.Dark, 3f), 34f, 84f + i * 61f, 520f, 57f);
            r.fill = r.box.GetChild(0).GetComponent<Image>();
            r.icon = MenuKit.Icon(r.box, 10f, 6f, 45f);
            r.name = MenuKit.Line("Name", r.box, 26f, TextAlignmentOptions.Left, ScreenUI.Text, 68f, 6f, 330f, 45f);
            r.side = MenuKit.Line("Side", r.box, 20f, TextAlignmentOptions.Right, ScreenUI.Dim, 400f, 6f, 106f, 45f);
            MenuKit.Hit(r.box, () => { cursor.Select(cursor.Top + at); Sfx.Play("click", 0.5f); Draw(); }, null, Wheel);
        }
        track = new MenuTrack(f, 562f, 84f, 545f, MenuKit.Dark, MenuKit.Edge);

        RectTransform d = MenuKit.Place(ScreenUI.Box("Detail", f, MenuKit.Edge, MenuKit.Dark, 3f), 586f, 84f, 620f, 545f);
        RectTransform plate = MenuKit.Place(ScreenUI.Box("Plate", d, MenuKit.Edge, MenuKit.Lit, 3f), 24f, 24f, 112f, 112f);
        bigIcon = MenuKit.Icon(plate, 12f, 12f, 88f);
        nameText = MenuKit.Line("Name", d, 32f, TextAlignmentOptions.Left, ScreenUI.Gold, 156f, 20f, 440f, 42f);
        descText = MenuKit.Place(ScreenUI.Label("Desc", d, 21f, TextAlignmentOptions.TopLeft, ScreenUI.Text), 156f, 64f, 440f, 84f);
        partsTitle = MenuKit.Line("PartsTitle", d, 24f, TextAlignmentOptions.Left, ScreenUI.Gold, 24f, 160f, 300f, 34f);
        haveText = MenuKit.Line("Have", d, 21f, TextAlignmentOptions.Right, ScreenUI.Dim, 296f, 160f, 300f, 34f);
        for (int i = 0; i < Parts; i++)
        {
            Row r = parts[i] = new Row();
            r.box = MenuKit.Place(ScreenUI.Rect("Part" + i, d, MenuKit.Lit), 24f, 200f + i * 60f, 572f, 52f);
            r.icon = MenuKit.Icon(r.box, 10f, 4f, 44f);
            r.name = MenuKit.Line("Name", r.box, 25f, TextAlignmentOptions.Left, ScreenUI.Text, 68f, 4f, 330f, 44f);
            r.side = MenuKit.Line("Side", r.box, 25f, TextAlignmentOptions.Right, ScreenUI.Text, 358f, 4f, 200f, 44f);
        }
        craftButton = MenuKit.Place(ScreenUI.Box("Craft", d, ScreenUI.Border, MenuKit.Lit), 24f, 456f, 572f, 66f);
        craftText = MenuKit.Line("Label", craftButton, 28f, TextAlignmentOptions.Center, ScreenUI.Text, 10f, 6f, 552f, 54f);
        MenuKit.Hit(craftButton, CraftSelected);
    }

    void Wheel(int by) { cursor.Scroll(by); Draw(); }

    static string CountName(ItemInfo item) => ItemNames.Display(item.itemName) + (item.count > 1 ? $" x{item.count}" : "");

    void Draw()
    {
        title.text = Loc.T("Crafting", "만들기");
        note.text = Agungi.PlayerNear ? Loc.T("By the agungi: you can cook without a campfire.", "아궁이 앞이라 모닥불 없이도 요리해요.")
                                      : Loc.T("Cooking needs a campfire in your bag, or the agungi.", "요리는 가방에 모닥불이 있거나, 아궁이 앞이어야 해요.");
        hint.text = Loc.T("[W] [S] Choose   [Space] Make   [C] or [Esc] Close", "[W] [S] 고르기   [Space] 만들기   [C] 또는 [Esc] 닫기");
        for (int i = 0; i < Rows; i++)
        {
            Row r = rows[i];
            int n = cursor.Top + i;
            r.box.gameObject.SetActive(n < shown.Count);
            if (n >= shown.Count) continue;
            bool can = CanCraft(shown[n], out _), picked = n == cursor.Index;
            r.box.GetComponent<Image>().color = picked ? ScreenUI.Gold : MenuKit.Edge;
            r.fill.color = picked ? MenuKit.Lit : MenuKit.Dark;
            MenuKit.SetIcon(r.icon, shown[n].resultItem.itemName);
            r.icon.color = can ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            r.name.text = CountName(shown[n].resultItem);
            r.name.color = can ? ScreenUI.Text : new Color(0.62f, 0.57f, 0.5f, 1f);
            r.side.text = can ? $"<color={MenuKit.Good}>" + Loc.T("Ready", "가능") + "</color>" : "";
        }
        track.Show(cursor);
        if (cursor.Index < 0) return;

        Recipe recipe = shown[cursor.Index];
        string result = recipe.resultItem.itemName;
        MenuKit.SetIcon(bigIcon, result);
        nameText.text = CountName(recipe.resultItem);
        descText.text = MenuKit.Describe(result, MenuKit.Good);
        partsTitle.text = Loc.T("Needs", "재료");
        haveText.text = Loc.T($"In your bag: {dataManager.GetCount(result)}", $"가방에 {dataManager.GetCount(result)}개");

        bool station = !string.IsNullOrEmpty(recipe.requiredStation);
        for (int i = 0; i < Parts; i++)
        {
            Row r = parts[i];
            bool isPart = i < recipe.requiredItems.Length, isPlace = station && i == recipe.requiredItems.Length;
            r.box.gameObject.SetActive(isPart || isPlace);
            if (isPart)
            {
                ItemInfo need = recipe.requiredItems[i];
                int have = dataManager.GetCount(need.itemName);
                MenuKit.SetIcon(r.icon, need.itemName);
                r.name.text = ItemNames.Display(need.itemName);
                r.side.text = have >= need.count ? $"<color={MenuKit.Good}>{have}</color> / {need.count}"
                                                 : $"<color={MenuKit.Bad}>{have}</color> / {need.count}  <size=20><color={MenuKit.Bad}>" + Loc.T("short", "모자람") + "</color></size>";
            }
            else if (isPlace)
            {
                bool fire = recipe.requiredStation == "Campfire";
                bool ok = StationReady(recipe);
                MenuKit.SetIcon(r.icon, fire ? "Campfire" : null);
                r.name.text = fire ? Loc.T("A fire (not used up)", "모닥불 (안 없어져요)") : Loc.T("Stand at the agungi", "부엌 아궁이 앞에서");
                r.side.text = ok ? $"<color={MenuKit.Good}>" + Loc.T("Ready", "준비됨") + "</color>" : $"<color={MenuKit.Bad}>" + Loc.T("Not here", "아직") + "</color>";
            }
        }
        bool ready = CanCraft(recipe, out string reason);
        craftButton.GetComponent<Image>().color = ready ? ScreenUI.Gold : MenuKit.Edge;
        craftText.color = ready ? ScreenUI.Text : ScreenUI.Dim;
        craftText.text = ready ? Loc.T("Make it", "만들기") : reason;
    }

    void CraftSelected()
    {
        if (cursor.Index < 0) return;
        CraftItem(shown[cursor.Index]);
    }

    void CraftItem(Recipe recipe)
    {
        if (!CanCraft(recipe, out string reason))
        {
            HUD.Toast(reason);
            return;
        }

        foreach (ItemInfo requiredItem in recipe.requiredItems)
        {
            dataManager.RemoveItem(requiredItem.itemName, requiredItem.count);
        }
        dataManager.AddItem(recipe.resultItem.itemName, recipe.resultItem.count);

        // 물뿌리개를 업그레이드하면 물을 가득 채워 줍니다.
        if (ItemDB.GetToolType(recipe.resultItem.itemName) == ToolType.WateringCan) dataManager.RefillWater();

        Draw();
        HUD.Toast(Loc.T($"Crafted {recipe.resultItem.itemName}!", $"{ItemNames.With(recipe.resultItem.itemName, "을", "를")} 만들었어요!"));
        Album.Report("craft", recipe.resultItem.itemName);
    }
}

static class RecipeExtensions
{
    public static Recipe Locked(this Recipe recipe, string unlockKey, string uniqueName = null)
    {
        recipe.requiredUnlock = unlockKey;
        if (!string.IsNullOrEmpty(uniqueName)) recipe.name = uniqueName;
        return recipe;
    }
}
