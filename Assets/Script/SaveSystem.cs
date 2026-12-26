using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 디스크에 저장되는 전체 게임 데이터
[System.Serializable]
public class SaveData
{
    public int version = 1;

    public int gold;
    public float health, hunger, thirst, energy, heart;
    public List<ItemStack> inventory = new List<ItemStack>();
    public List<ItemStack> storage = new List<ItemStack>();
    public FarmData farm = new FarmData();
    public MarketState market = new MarketState();
    public DayLog today = new DayLog();
    public StoryState story = new StoryState();
    public List<string> clearedResources = new List<string>();
    public List<int> heartMilestonesReached = new List<int>();

    public int day = 1;
    public int hour = 6;
    public float minute = 0f;
    public bool raining;
    public bool snowing;
    public int waterCharges;
}

// JSON 파일 저장/불러오기 (Application.persistentDataPath/save.json)
public static class SaveSystem
{
    // 체험판은 따로 저장 (정식판 저장과 섞이지 않게, K-5)
#if UNITY_EDITOR
    // 자동 점검(AutoTour)은 다른 파일에 저장해서, 하던 저장을 절대 건드리지 않음
    public static string SavePath => Path.Combine(Application.persistentDataPath, AutoTour.Running ? AutoTour.SaveName : DemoConfig.IsDemo ? "save_demo.json" : "save.json");
#else
    public static string SavePath => Path.Combine(Application.persistentDataPath, DemoConfig.IsDemo ? "save_demo.json" : "save.json");
#endif

    public static bool HasSave() => SaveFiles.Exists(SavePath);

    // 마지막으로 불러온 결과. 망가져 있었으면 타이틀에서 알려 줌 (HelpScreen.SaveNotice)
    public static SaveHealth Health { get; private set; }

    // 저장했으면 true
    public static bool Save(SaveData data)
    {
        try
        {
            SaveFiles.Write(SavePath, JsonUtility.ToJson(data, true), Health == SaveHealth.Broken, System.DateTime.Now);
            Health = SaveHealth.Good;
            Debug.Log("[SaveSystem] Saved: " + SavePath);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError("[SaveSystem] Save failed: " + e.Message);
            return false;
        }
    }

    public static SaveData Load()
    {
        Health = SaveFiles.Load(SavePath, JsonUtility.FromJson<SaveData>, System.DateTime.Now, out SaveData d);
        if (Health == SaveHealth.Backup) Debug.LogWarning("[SaveSystem] The save could not be read. Loaded the one before it.");
        if (Health == SaveHealth.Broken) Debug.LogWarning("[SaveSystem] Neither the save nor its backup could be read.");
        return d;
    }

    public static void OpenFolder() => Application.OpenURL(new System.Uri(Application.persistentDataPath + "/").AbsoluteUri);

    public static void DeleteSave()
    {
        if (File.Exists(SavePath)) File.Delete(SavePath);
        if (File.Exists(SaveFiles.Backup(SavePath))) File.Delete(SaveFiles.Backup(SavePath));
        Health = SaveHealth.None;
    }
}
