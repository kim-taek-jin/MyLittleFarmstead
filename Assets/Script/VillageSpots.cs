using UnityEngine;

// V-1: 넓어진 마을에서 보고, 앉고, 듣는 자리. 글은 VillageRumor (Unity 없이), 자리는 market.json의 anchors.
//  - 정자나무 평상: [E] 앉기 → 지나가던 동네 사람의 한마디 (지금 게임 상태에서 고름) → 일어나면 30분이 흐름
//  - 버스 정류장: [E] 시간표 (오가는 버스만, 타지는 않음)
//  - 정자나무, 문구점, 빈집 둘, 빨래터, 장승, 분교 표지판: [E] 보기 (계절마다 한두 줄)
//  - 징검다리: 다가가면 한 줄
//  처음 다가가면 무엇을 할 수 있는지 짧게 알려 줌 (장면에 들어올 때마다 한 번씩)
public class VillageSpots : MonoBehaviour
{
    public string id;
    public Vector2 at;
    public float reach = 1.2f;
    bool hinted;

    public static void Create(Transform parent)
    {
        Add(parent, "jeongja", new Vector2(14.4f, -7.35f), 1.1f);
        Add(parent, "tree", new Vector2(11.6f, -7.35f), 1.3f);
        Add(parent, "busbench", new Vector2(-1.6f, -7.35f), 1.3f);
        Add(parent, "stationery", new Vector2(11.26f, 1.7f), 1.2f);
        Add(parent, "houseA", new Vector2(16.6f, -0.55f), 1.0f);
        Add(parent, "houseB", new Vector2(23.8f, 0.45f), 1.3f);
        Add(parent, "laundry", new Vector2(9.2f, -8.7f), 1.2f);
        Add(parent, "bridge", new Vector2(5.0f, -8.55f), 0.9f);
        Add(parent, "jangseung", new Vector2(-8.15f, -7.4f), 1.2f);
        Add(parent, "schoolsign", new Vector2(27.35f, -2.1f), 1.0f);
    }

    static void Add(Transform parent, string id, Vector2 fallback, float reach)
    {
        var go = new GameObject("Spot_" + id);
        go.transform.SetParent(parent, false);
        VillageSpots s = go.AddComponent<VillageSpots>();
        s.id = id;
        s.at = MarketMap.Anchor(id, fallback);
        s.reach = reach;
        go.transform.position = new Vector3(s.at.x, s.at.y, 0f);
    }

    static int SeasonIndex(DataManager d) => d.CurrentSeason == Season.Spring ? 1 : d.CurrentSeason == Season.Summer ? 2 : d.CurrentSeason == Season.Autumn ? 3 : 0;

    void Update()
    {
        DataManager data = DataManager.instance;
        PlayerAction p = PlayerAction.instance;
        if (data == null || p == null || data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (InteriorRooms.Inside || HUD.DialogueOpen || Villager.InRange != null) return;
        if (Vector2.Distance(p.transform.position, at) > reach || NeighborScenes.ChoreHere(p.transform.position)) return;   // F-2b: 품앗이가 먼저

        if (!hinted)
        {
            hinted = true;
            string hint = LastBusScenes.VillageHint(id) ?? StationeryScenes.VillageHint(id) ?? SummerScenes.VillageHint(id) ?? AutumnScenes.VillageHint(id) ?? Hint(SeasonIndex(data));   // F-2a: 단오, 복날
            if (hint != null) HUD.Toast(hint, 2.6f);
        }
        if (id == "bridge" || !AreaKit.PressedE() || SmallDayScenes.Claims(p.transform.position)) return;

        if (LastBusScenes.TryVillage(id) || StationeryScenes.TryVillage(id) || SummerScenes.TryVillage(id) || AutumnScenes.TryVillage(id)) return;
        switch (id)
        {
            case "jeongja": Sit(data); break;
            case "busbench": BusStop(data); break;
            default: Look(data); break;
        }
    }

    string Hint(int season)
    {
        switch (id)
        {
            case "jeongja": return Loc.T("The pyeong-sang under the zelkova. [E] Sit for a while", "느티나무 아래 평상. [E] 잠깐 앉기");
            case "busbench": return Loc.T("The bus stop. [E] Read the timetable", "버스 정류장. [E] 시간표 보기");
            case "bridge":
                VillageRumor.Line[] b = VillageRumor.Look("bridge", season);
                return b.Length > 0 ? Loc.T(b[0].en, b[0].ko) : null;
            default: return Loc.T("[E] Look", "[E] 보기");
        }
    }

    void Look(DataManager data)
    {
        VillageRumor.Line[] lines = VillageRumor.Look(id, SeasonIndex(data), data.story.unlocks);
        if (lines.Length == 0) return;
        if (id == "laundry" && data.CurrentSeason != Season.Winter) Sfx.Play("water", 0.4f);
        HUD.Say("", System.Array.ConvertAll(lines, l => Loc.T(l.en, l.ko)));
    }

    void BusStop(DataManager data)
    {
        GameTimeManager t = GameTimeManager.instance;
        int hour = t != null ? t.hour % 24 : 12, minute = t != null ? (int)t.minute : 0;
        VillageRumor.Line l = VillageRumor.Timetable(hour, minute, data.snowing);
        HUD.Say("", new[] { Loc.T(l.en, l.ko) });
    }

    // 평상에 앉아 쉬기: 지나가던 사람이 한마디, 일어나면 30분
    void Sit(DataManager data)
    {
        GameTimeManager t = GameTimeManager.instance;
        int day = t != null ? t.day : data.Today;
        var f = new VillageRumor.Facts
        {
            season = SeasonIndex(data),
            day = day,
            marketToday = MarketState.IsMarketDay(day),
            marketTomorrow = MarketState.IsMarketDay(day + 1),
            snowing = data.snowing,
            raining = data.raining,
            boreumIn = data.CurrentSeason == Season.Winter && Rites.Scheduled(data.story.rites) ? Mathf.Max(-1, data.story.rites.boreumDay - day)
                     : SecondWinter.On(data.story) && !data.story.second.moonDone ? Mathf.Max(-1, SecondWinter.DateOf(data.story, SecondWinter.MoonDay) - day) : -1,
            samjitIn = Spring.IsSpring(data.story) && !data.story.spring.samjitDone ? Spring.SamjitDay - Spring.Day(data.story, day) : -1,
            monaegiIn = Spring.IsSpring(data.story) && !data.story.spring.monaegiDone ? Mathf.Max(0, Spring.MonaegiDay - Spring.Day(data.story, day)) : -1,
            danoIn = Summer.IsSummer(data.story) && !data.story.summer.danoDone ? Mathf.Max(-1, Summer.DanoDay - Summer.Day(data.story, day)) : -1,
            monsoonIn = Summer.IsSummer(data.story) ? Mathf.Max(-1, Summer.RainFrom - Summer.Day(data.story, day)) : -1,
            boknalIn = Summer.IsSummer(data.story) && !data.story.summer.boknalDone ? Mathf.Max(-1, Summer.BoknalDay - Summer.Day(data.story, day)) : -1,
            chuseokIn = Autumn.IsAutumn(data.story) && !data.story.autumn.moonDone ? Mathf.Max(-1, Autumn.ChuseokDay - Autumn.Day(data.story, day)) : -1,   // F-3a
            gimjangIn = Autumn.IsAutumn(data.story) && !data.story.autumn.gimjangDone ? Mathf.Max(-1, Autumn.GimjangDay - Autumn.Day(data.story, day)) : -1,
            hour = t != null ? t.hour : 12,
        };
        VillageRumor.Line said = VillageRumor.Pick(f);

        PlayerAction player = PlayerAction.instance;
        Vector3 stood = player.transform.position;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        player.transform.position = new Vector3(at.x - 0.25f, at.y + 0.75f, stood.z);
        PlayerPixelAnimator.Sit(true);
        System.Action standUp = () =>
        {
            player.transform.position = stood;
            if (rb != null) rb.simulated = true;
            PlayerPixelAnimator.Sit(false);
            GameTimeManager tm = GameTimeManager.instance;
            if (tm != null)
            {
                int m = tm.hour * 60 + (int)tm.minute + 30;
                if (m < 24 * 60) tm.SetTime(tm.day, m / 60, m % 60);
            }
        };
        HUD.Say("", new[]
        {
            Loc.T("(You sit in the shade of the old tree. Someone passing by stops for a word.)", "(느티나무 그늘에 앉아 쉬어요. 지나가던 동네 사람이 한마디 하고 가요.)"),
            Loc.T(said.en, said.ko),
        }, null, standUp);
    }
}
