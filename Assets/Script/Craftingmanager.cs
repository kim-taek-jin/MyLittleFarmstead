using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

// 제작 창. 버튼 또는 C키로 열고 닫습니다.
// 씬에 연결된 레시피(allRecipes) + 코드로 추가되는 기본 레시피(요리, 도구 업그레이드)를 보여줍니다.
public class CraftingManager : MonoBehaviour
{
    public GameObject craftingPanel;
    public GameObject recipeSlotPrefab;
    public Transform recipeContentParent;
    public Recipe[] allRecipes;

    [Tooltip("체크하면 코드에 정의된 기본 레시피(요리, 구리 물뿌리개)를 함께 보여줍니다.")]
    public bool includeBuiltInRecipes = true;

    private DataManager dataManager;
    private readonly List<Recipe> recipes = new List<Recipe>();

    void Start()
    {
        dataManager = DataManager.instance;
        if (craftingPanel != null) craftingPanel.SetActive(false);
        BuildRecipeList();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C) && !TitleScreen.Blocking) ToggleCraftingWindow();
        if (craftingPanel != null && craftingPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) craftingPanel.SetActive(false);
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

    // 제작 창을 켜고 끄는 함수 (씬의 Craft 버튼에 연결되어 있음)
    public void ToggleCraftingWindow()
    {
        if (craftingPanel == null) return;
        craftingPanel.SetActive(!craftingPanel.activeSelf);
        if (craftingPanel.activeSelf) DisplayRecipes();
    }

    bool IsAvailable(Recipe recipe)
    {
        if (string.IsNullOrEmpty(recipe.requiredUnlock)) return true;
        DataManager data = DataManager.instance;
        return data != null && data.story.IsUnlocked(recipe.requiredUnlock);
    }

    bool CanCraft(Recipe recipe, out string reason)
    {
        reason = "";
        if (dataManager == null) dataManager = DataManager.instance;
        if (dataManager == null) return false;

        // 아궁이 앞이면 모닥불이 없어도 요리할 수 있고, 메주는 아궁이에서만
        bool atAgungi = Agungi.PlayerNear;
        bool stationOk = string.IsNullOrEmpty(recipe.requiredStation) || dataManager.HasItem(recipe.requiredStation)
                         || (atAgungi && (recipe.requiredStation == "Campfire" || recipe.requiredStation == "Agungi"));
        if (!stationOk)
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

    void DisplayRecipes()
    {
        if (recipeContentParent == null || recipeSlotPrefab == null) return;

        foreach (Transform child in recipeContentParent)
        {
            Destroy(child.gameObject);
        }

        foreach (Recipe recipe in recipes)
        {
            if (!IsAvailable(recipe)) continue;
            GameObject slotGO = Instantiate(recipeSlotPrefab, recipeContentParent);

            Image itemIcon = FindChild<Image>(slotGO.transform, "ItemIcon");
            TextMeshProUGUI itemNameText = FindChild<TextMeshProUGUI>(slotGO.transform, "ItemNameText");
            TextMeshProUGUI requiredItemsText = FindChild<TextMeshProUGUI>(slotGO.transform, "RequiredItemsText");
            Button craftButton = FindChild<Button>(slotGO.transform, "CraftButton");

            string resultName = recipe.resultItem.itemName;
            if (itemIcon != null)
            {
                itemIcon.sprite = ItemAssets.SpriteFor(resultName);
                itemIcon.preserveAspect = true;
            }
            if (itemNameText != null)
            {
                itemNameText.text = recipe.resultItem.count > 1 ? $"{ItemNames.Display(resultName)} x{recipe.resultItem.count}" : ItemNames.Display(resultName);
            }
            if (requiredItemsText != null)
            {
                string requiredText = string.Join(", ", recipe.requiredItems.Select(i => $"{ItemNames.Display(i.itemName)} x{i.count}"));
                if (!string.IsNullOrEmpty(recipe.requiredStation)) requiredText += $"  [{ItemNames.Display(recipe.requiredStation)}]";
                requiredItemsText.text = requiredText;
            }

            if (craftButton != null)
            {
                craftButton.interactable = CanCraft(recipe, out _);
                Recipe captured = recipe;
                craftButton.onClick.AddListener(() => CraftItem(captured));
            }
        }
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

        DisplayRecipes();
        HUD.Toast(Loc.T($"Crafted {recipe.resultItem.itemName}!", $"{ItemNames.With(recipe.resultItem.itemName, "을", "를")} 만들었어요!"));
        Album.Report("craft", recipe.resultItem.itemName);
    }

    static T FindChild<T>(Transform parent, string name) where T : Component
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<T>() : null;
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
