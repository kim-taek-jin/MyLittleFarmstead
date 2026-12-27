using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ItemStack
{
    public string itemName;
    public int count;

    public ItemStack() { }
    public ItemStack(string name, int amount) { itemName = name; count = amount; }
}

// 살아있는 시장: 오늘의 수요 작물, 많이 팔수록 떨어지는 가격, 흥정 보너스
[System.Serializable]
public class MarketState
{
    public string demandItem = "Carrot";      // 오늘 시장에서 찾는 작물 (+50%)
    public float haggleBonus = 0f;             // 흥정 성공 시 오늘 판매가 보너스 (0.25 = +25%)
    public bool haggledToday = false;
    public List<ItemStack> soldToday = new List<ItemStack>();

    public const float DemandBonus = 0.5f;

    // 오일장: 5일마다 장이 섭니다 (3일째, 8일째, 13일째...). 장날에만 흥정과 귀한 물건.
    public const int MarketCycle = 5;
    public static bool IsMarketDay(int day) => day > 0 && day % MarketCycle == 3;
    public static int DaysUntilMarket(int day)
    {
        for (int d = 0; d < MarketCycle; d++) if (IsMarketDay(day + d)) return d;
        return MarketCycle;
    }

    // 장날에만 파는 물건
    public static readonly ItemStack[] FairStock =
    {
        new ItemStack("Compost", 30),
        new ItemStack("Earth's Breath", 180),
        new ItemStack("Sunshine Shard", 200),
    };
    public const float SaturationPerSale = 0.04f; // 같은 아이템을 하나 팔 때마다 -4%
    public const float MinSaturation = 0.5f;

    public int GetSoldToday(string itemName)
    {
        foreach (var s in soldToday) if (s.itemName == itemName) return s.count;
        return 0;
    }

    public void RecordSale(string itemName)
    {
        foreach (var s in soldToday)
        {
            if (s.itemName == itemName) { s.count++; return; }
        }
        soldToday.Add(new ItemStack(itemName, 1));
    }

    public int GetSellPrice(string itemName)
    {
        ItemDef def = ItemDB.Get(itemName);
        if (def == null || !ItemDB.CanSell(itemName)) return 0;

        float price = def.sellPrice;
        if (itemName == demandItem) price *= 1f + DemandBonus;
        price *= 1f + haggleBonus;
        price *= Mathf.Max(MinSaturation, 1f - SaturationPerSale * GetSoldToday(itemName));
        return Mathf.Max(1, Mathf.RoundToInt(price));
    }

    public void StartNewDay(System.Random rng, Season season = Season.Autumn)
    {
        List<string> candidates = new List<string>();
        foreach (var crop in CropDB.All) if (crop.GrowsIn(season)) candidates.Add(crop.harvestItem);
        if (candidates.Count == 0) candidates.Add("Carrot");
        demandItem = candidates[rng.Next(candidates.Count)];
        haggleBonus = 0f;
        haggledToday = false;
        soldToday.Clear();
    }
}

// 하루 동안의 생활 기록 (잠들 때 '균형 잡힌 하루'인지 평가하는 데 사용)
[System.Serializable]
public class DayLog
{
    public int harvested;
    public int mealsEaten;
    public bool exhausted;      // 에너지를 바닥까지 썼는지
    public bool starved;        // 배고픔/갈증이 0이 된 적 있는지
    public bool drankWater;
    public int talked;          // 이웃과 이야기한 횟수 (일기)
    public bool rested;         // 쉼터에서 쉬었는지 (일기)
    public bool pumasi;         // 이웃 일을 거들었는지 (K-3)
    public bool saecham;        // 새참을 같이 먹었는지
    public bool masil;          // 저녁에 마실을 갔는지
    public string smallNote;    // 아무 날도 아닌 날의 한 줄
    public string riteNote;     // 오늘 절기 의식에서 남은 일기 한 줄 (K-4)
}
