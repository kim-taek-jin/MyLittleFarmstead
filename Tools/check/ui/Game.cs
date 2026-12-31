// 창 코드가 부르는 게임 쪽의 대역. 돈, 가방, 궤짝은 진짜처럼 움직이고 나머지는 '열려 있지 않음'.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DataManager
{
    public static DataManager instance;
    public int gold, Today = 6;
    public bool IsGameOver, SaveFails;
    public bool SaveGame() => !SaveFails;
    public float hunger = 50f, thirst = 50f;
    public void ApplyHaggleResult(float b) { market.haggledToday = true; market.haggleBonus = Mathf.Max(market.haggleBonus, b); }
    public Dictionary<string, int> inventory = new Dictionary<string, int>(), storage = new Dictionary<string, int>();
    public MarketState market = new MarketState();
    public StoryState story = new StoryState();
    public Season CurrentSeason => (Season)story.season;
    public int GetCount(string n) => inventory.TryGetValue(ItemDB.Normalize(n), out int c) ? c : 0;
    public bool HasItem(string n, int c = 1) => GetCount(n) >= c;
    public void AddGold(int g) { gold = Mathf.Max(0, gold + g); }
    public void AddItem(string n, int c = 1) { n = ItemDB.Normalize(n); inventory[n] = GetCount(n) + c; }
    public void RemoveItem(string n, int c) { n = ItemDB.Normalize(n); int left = GetCount(n) - c; if (left > 0) inventory[n] = left; else inventory.Remove(n); }
    public void RefillWater() { }
    public int GetSellPrice(string n) => market.GetSellPrice(n);
    public int SellItem(string n)
    {
        if (!ItemDB.CanSell(n) || !HasItem(n)) return 0;
        int p = market.GetSellPrice(n); RemoveItem(n, 1); market.RecordSale(n); AddGold(p); return p;
    }
    public void MoveItem(string n, bool toStorage, int count)
    {
        var from = toStorage ? inventory : storage; var to = toStorage ? storage : inventory;
        if (!from.TryGetValue(n, out int owned)) return;
        int k = Mathf.Clamp(count, 1, owned);
        if (owned == k) from.Remove(n); else from[n] = owned - k;
        to[n] = (to.TryGetValue(n, out int had) ? had : 0) + k;
    }
}
public static class HUD
{
    public static readonly List<string> Toasts = new List<string>();
    public static bool DialogueOpen, AlbumOpen, AnnouncementOpen;
    public static int DialogueClosedFrame = -10;
    public static void Toast(string t, float s = 3.5f) => Toasts.Add(t);
}
public static class PixelHUD { public static bool BagOpen, ViewOpen; }
public static class ChoiceMenu { public static bool Open; }
public static class DemoConfig { public static bool FriendTest = true; }
public static class PlayLogWriter { public static void OpenFolder() { } }
public static class TitleScreen { public static bool Blocking; }
public enum SaveHealth { None, Good, Backup, Broken }
public static class Agungi { public static bool PlayerNear; }
public class Villager { public static Villager InRange; public string villagerId; }
public static class Album { public static void Report(string k, string v = null) { } }
public static class Sfx { public static float Master = 1f, Music = 0.7f, Effects = 1f; public static void SetMaster(float v) { } public static void SetMusic(float v) { } public static void SetEffects(float v) { } public static void Play(string n, float v = 1f, float p = 0f) { } }
public static class UIScale { public static readonly Vector2 Reference = new Vector2(1920f, 1080f); }
public static class PixelArt
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
    public static Sprite Load(string k) => cache.TryGetValue(k, out Sprite s) ? s : cache[k] = new Sprite { name = k };
}
public static class SaveSystem { public static bool Has = true; public static bool HasSave() => Has; public static void OpenFolder() { } }
public static class SceneData { public static Vector2 nextPlayerPosition; public static bool hasNextPlayerPosition; }
public static class FarmMap { public static void ReturnFrom(string s) { } }
public static class ItemAssets { public static Sprite SpriteFor(string n) { ItemDef d = ItemDB.Get(n); return new Sprite { name = "Items/" + Key(d != null ? d.name : n) + "|" + "Items/" + Key(d?.iconFallback ?? "") }; } static string Key(string n) => n.ToLowerInvariant().Replace(' ', '_').Replace("'", ""); }
public static class KeyInput
{
    public static KeyCode pressed;
    public static bool Down(KeyCode k) => k == pressed;
}
