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

// 시장 상점. E키로 열고, 구매/판매 탭을 전환합니다.
// 판매 가격은 '살아있는 시장'(오늘의 수요, 많이 팔면 하락, 흥정 보너스)에 따라 변합니다.
public class Shop : MonoBehaviour
{
    [Header("UI")]
    public GameObject shopPanel;
    public GameObject buyItemGrid;
    public GameObject sellItemGrid;
    public Button buyButton;
    public Button sellButton;

    [Header("Shop Settings")]
    public GameObject shopSlotPrefab;

    [Header("판매할 아이템 목록")]
    public List<ItemForSale> itemsForSale = new List<ItemForSale>();

    private bool isPlayerInRange;
    private bool isBuyMode = true;
    private DataManager dataManager;

    // F-1: 명숙 아주머니(Villager)에게 말을 걸면 할 이야기가 없을 때 장 보기가 열림
    public static Shop Current { get; private set; }
    void Awake() { Current = this; }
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
        if (Current == null || Current.shopPanel == null) return false;
        if (ClosedToday()) return true;
        Current.shopPanel.SetActive(true);
        Current.ShowBuyPanel();
        return true;
    }

    void Start()
    {
        dataManager = DataManager.instance;
        if (buyButton != null) buyButton.onClick.AddListener(ShowBuyPanel);
        if (sellButton != null) sellButton.onClick.AddListener(ShowSellPanel);
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    void Update()
    {
        if (shopPanel == null) return;

        bool talkFirst = Villager.InRange != null && Villager.InRange.villagerId == "myeong" && !shopPanel.activeSelf;   // 아주머니가 먼저 받음
        if (isPlayerInRange && !talkFirst && Input.GetKeyDown(KeyCode.E))
        {
            if (!shopPanel.activeSelf && ClosedToday()) return;
            bool isActive = !shopPanel.activeSelf;
            shopPanel.SetActive(isActive);
            if (isActive) ShowBuyPanel();
        }
        if (shopPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            shopPanel.SetActive(false);
        }
    }

    void ShowBuyPanel()
    {
        isBuyMode = true;
        if (buyItemGrid != null) buyItemGrid.SetActive(true);
        if (sellItemGrid != null) sellItemGrid.SetActive(false);
        UpdateShopUI(true);
    }

    void ShowSellPanel()
    {
        isBuyMode = false;
        if (buyItemGrid != null) buyItemGrid.SetActive(false);
        if (sellItemGrid != null) sellItemGrid.SetActive(true);
        UpdateShopUI(false);

        if (dataManager != null)
        {
            MarketState m = dataManager.market;
            string bonus = m.haggleBonus > 0f ? "  |  " + Loc.T("Haggle bonus", "흥정 덤") + $" +{m.haggleBonus * 100f:0}%" : "";
            HUD.Toast(Loc.T("Today's demand", "오늘 잘 팔리는 것") + $": {ItemNames.Display(m.demandItem)} (+{MarketState.DemandBonus * 100f:0}%){bonus}", 4f);
        }
    }

    public void UpdateShopUI(bool buyMode)
    {
        if (dataManager == null) dataManager = DataManager.instance;
        GameObject grid = buyMode ? buyItemGrid : sellItemGrid;
        if (grid == null || shopSlotPrefab == null) return;   // S-0: 장면에 상점 칸이 없으면 그리지 않음
        Transform gridParent = grid.transform;

        foreach (Transform child in gridParent)
        {
            Destroy(child.gameObject);
        }

        if (buyMode)
        {
            // 씬에 정해진 상품 + 주민 덕분에 새로 들어온 상품
            var stock = new List<ItemForSale>(itemsForSale);
            if (dataManager != null)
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
                if (crop != null && dataManager != null && !crop.GrowsIn(dataManager.CurrentSeason)) continue;
                GameObject slotGO = Instantiate(shopSlotPrefab, gridParent);
                ShopSlot slotScript = slotGO.GetComponent<ShopSlot>();
                if (slotScript != null) slotScript.SetupForBuy(ItemDB.Normalize(item.itemName), item.price, this);
            }
        }
        else if (dataManager != null)
        {
            // 도구는 팔 수 없습니다. 목록을 복사해서 순회 (판매 중 인벤토리 변경 대비)
            foreach (var item in dataManager.inventory.ToList())
            {
                if (!ItemDB.CanSell(item.Key)) continue;
                GameObject slotGO = Instantiate(shopSlotPrefab, gridParent);
                ShopSlot slotScript = slotGO.GetComponent<ShopSlot>();
                if (slotScript != null) slotScript.SetupForSell(item.Key, item.Value, this);
            }
        }
    }

    public void RefreshCurrentTab()
    {
        UpdateShopUI(isBuyMode);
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
            if (shopPanel != null) shopPanel.SetActive(false);
        }
    }
}
