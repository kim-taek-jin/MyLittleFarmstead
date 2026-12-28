using UnityEngine;
using UnityEngine.SceneManagement;

// 개발용 단축키 (Unity 에디터와 Development Build에서만 동작, 출시 빌드에서는 꺼짐)
//  F1  다음 계절로 (지금 계절의 마지막 절기를 지낸 것으로 하고 하루를 넘김 → 숲/호수/언덕이 열림)
//  F2  마음 +10
//  F3  하루 넘기기
//  F4  테스트 아이템 받기 (곡괭이, 낚싯대, 도토리, 대지의 숨결, 감, 물고기, 나무, 돌, 골드)
//  F6  농장 → 숲 → 호수 → 언덕 순서로 순간이동 (열린 곳만)
//  F7  엔딩 조건 맞추기 (주민 3명 색 회복 + 마음 95) → 집에서 자면 엔딩
//  F8  이 목록 보기
//  F9  대보름 밤 바로 시작 (오늘 = 대보름, 달집 다 쌓음, 저녁 7시) → 농장 남동쪽 논 달집에서 E (K-5 데모 끝 확인용)
//  F12 (여름부터) 문구점 외상 장부를 처음부터, 끝났으면 여는 날로
//  F10 (가을) 이웃 여섯을 모두 만나고 여름 이야기까지 마친 것으로 → 가을 이야기가 바로 열림 (F-3b)
public class DevKeys : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (!Debug.isDebugBuild) return;
        var go = new GameObject("DevKeys");
        DontDestroyOnLoad(go);
        go.AddComponent<DevKeys>();
    }

    void Update()
    {
        DataManager data = DataManager.instance;
        if (data == null || HUD.DialogueOpen || TitleScreen.Blocking) return;

        if (KeyInput.Down(KeyCode.F1))
        {
            if (data.story.ending.partyDone)
            {
                // F-4b: 두 번째 겨울로, 그 안에서는 다음 일이 있는 날 아침으로
                int next = 0;
                if (SecondWinter.On(data.story))
                {
                    int d = SecondWinter.Day(data.story, data.Today);
                    foreach (int n in new[] { SecondWinter.PrepFrom, SecondWinter.DongjiDay, SecondWinter.BuildFrom, SecondWinter.MoonDay }) if (n > d) { next = n; break; }
                    if (next == 0)
                    {
                        // 대보름까지 지낸 것으로 하고 막차가 오는 날 아침으로
                        if (LastBus.Done(data.story)) { HUD.Toast("[DEV] The story is over. Sleep to see the newcomer settle in."); return; }
                        if (!data.story.second.moonDone) SecondWinter.Finish(data.story.second, data.Today);
                        data.DevEndDay();
                        HUD.Toast("[DEV] The last bus comes tonight.");
                        Reload();
                        return;
                    }
                    while (SecondWinter.Day(data.story, data.Today) < next) data.DevEndDay();
                }
                else for (int i = 0; i < 3 && !SecondWinter.On(data.story); i++) data.DevEndDay();
                HUD.Toast($"[DEV] Second winter, day {SecondWinter.Day(data.story, data.Today)}.");
                Reload();
                return;
            }
            // F-0: 지금 계절을 마친 것으로 하고 하루를 넘김 → 아침에 다음 계절 (겨울은 대보름을 지낸 것으로)
            if (data.CurrentSeason >= Season.Autumn)
            {
                // F-3a: 가을에서는 다음 절기 날 아침으로
                int d = Autumn.Day(data.story, data.Today), next = 0;
                foreach (int n in new[] { Autumn.GraveDay, Autumn.SongDay, Autumn.ChuseokDay, Autumn.ShowerDay, Autumn.RiceDay, Autumn.SaltDay, Autumn.GimjangDay }) if (n > d) { next = n; break; }
                if (next == 0) { HUD.Toast("[DEV] That was the last rite of the year."); return; }
                while (Autumn.Day(data.story, data.Today) < next) data.DevEndDay();
                HUD.Toast($"[DEV] Autumn day {next}.");
                Reload();
                return;
            }
            if (data.demoMode) HUD.Toast("[DEV] Demo Mode is on: the season stops at winter. Turn it off on GameManager.", 4f);
            if (data.CurrentSeason == Season.Winter)
            {
                RiteState r = data.story.rites;
                r.Ensure();
                if (r.boreumDay < 0) r.boreumDay = data.Today;
                r.bureom = true;
                Rites.Finish(r);
            }
            else if (data.CurrentSeason == Season.Spring) Spring.FinishMonaegi(data.story.spring, data.story.spring.hope ?? "slow");   // F-1
            else if (data.CurrentSeason == Season.Summer) Summer.FinishBoknal(data.story.summer, true);   // F-2a
            else data.story.seasonStartDay = data.Today - SeasonPacing.TargetDays[(int)data.CurrentSeason];
            data.DevEndDay();
            Reload();
        }
        else if (KeyInput.Down(KeyCode.F2)) data.ChangeHeart(10f, "[DEV] +10 Heart");
        else if (KeyInput.Down(KeyCode.F3)) { data.DevEndDay(); Reload(); }
        else if (KeyInput.Down(KeyCode.F4))
        {
            foreach (var (item, n) in new (string, int)[] { ("Mattock", 1), ("Fishing Rod", 1), ("Acorn", 3), ("Earth's Breath", 6), ("Persimmon", 6),
                                                            ("Minnow", 5), ("Carp", 5), ("Wood", 20), ("Stone", 20), ("Red Pepper", 6), ("Napa Cabbage", 2) })
                if (item == "Mattock" || item == "Fishing Rod" ? !data.HasItem(item) : true) data.AddItem(item, n);
            data.AddGold(500);
            HUD.Toast("[DEV] Test items added (+500G).");
        }
        else if (KeyInput.Down(KeyCode.F6)) Teleport();
        else if (KeyInput.Down(KeyCode.F7))
        {
            if (data.story.ending.partyDay >= 0 && !data.story.ending.partyDone)      // F-4a: 한 번 더 누르면 집들이 저녁으로
            {
                while (data.Today < data.story.ending.partyDay) data.DevEndDay();
                GameTimeManager t = GameTimeManager.instance;
                if (t != null) t.SetTime(t.day, Ending.PartyFrom, 0f);
                HUD.Toast("[DEV] Housewarming tonight. Go home.", 4f);
                return;
            }
            foreach (VillagerDef v in VillagerDB.All) { VillagerProgress p = data.story.Get(v.id); p.met = true; p.wishIndex = v.chapters.Length; }
            data.story.autumn.gimjangDone = true;                              // F-3a: 엔딩은 김장 뒤에
            data.heart = Mathf.Max(data.heart, 95f);
            data.UpdateAllUI();
            HUD.Toast("[DEV] Ending is ready. Go home and sleep (or wake up at home).", 4f);
        }
        else if (KeyInput.Down(KeyCode.F10))
        {
            if (data.CurrentSeason < Season.Autumn) { HUD.Toast("[DEV] F10 works in autumn (press F1 first)."); return; }
            foreach (VillagerDef v in VillagerDB.All)
            {
                VillagerProgress p = data.story.Get(v.id);
                p.met = true;
                int before = 0;
                foreach (ChapterDef c in v.chapters) if (c.season < Season.Autumn) before++;
                if (p.wishIndex < before) { p.wishIndex = before; p.invited = false; p.chore = 0; }
                p.lastDay = Mathf.Min(p.lastDay, data.Today - Neighbors.Gap);
            }
            HUD.Toast("[DEV] The neighbours' autumn stories are open. Some wait for Chuseok (day 8+) or the harvest (day 13+).", 5f);
        }
        else if (KeyInput.Down(KeyCode.F11))
        {
            // 아무 날도 아닌 날의 장면을 차례로 오늘로 (겨울과 봄)
            if (data.CurrentSeason > Season.Spring) { HUD.Toast("[DEV] Small scenes are in winter and spring for now."); return; }
            string[] list = data.CurrentSeason == Season.Spring ? SmallDays.Spring4 : SmallDays.Winter;
            string id = list[smallNext++ % list.Length];
            data.raining = false;
            SmallDays.Set(data.story, id, data.Today);
            data.story.small.seen.Remove(id);
            foreach (VillagerDef v in VillagerDB.All) if (v.arrives == Season.Winter) data.story.Get(v.id).met = true;
            GameTimeManager t = GameTimeManager.instance;
            if (t != null) t.SetTime(t.day, id == "dark" ? 20 : 9, 0f);
            HUD.Toast("[DEV] Small scene: " + (id == "swallow" ? "swallows, under your own eaves" : id == "pop" ? "grain popper, middle of the village" : id == "quilt" ? "blanket washing, by the laundry stones" : id == "haircut" ? "haircut, left of the village hall" : id == "tofu" ? "tofu man, by the mill" : id == "lane" ? "swept lane, follow it east from your gate" : id == "tap" ? "frozen tap, by the village hall" : "power cut, go inside the village hall"), 5f);
        }
        else if (KeyInput.Down(KeyCode.F12))
        {
            // 문구점 외상 장부를 처음부터 (이미 끝났으면 여는 날로)
            if (data.story.highestSeason < Summer.Season) { HUD.Toast("[DEV] The stationery shop opens in summer. F1 to get there."); return; }
            foreach (VillagerDef v in VillagerDB.All) if (v.arrives == Season.Winter) data.story.Get(v.id).met = true;
            data.raining = data.snowing = false;
            GameTimeManager t = GameTimeManager.instance;
            if (Stationery.Done(data.story)) { data.story.shop.doneDay = data.Today - Stationery.Cycle; HUD.Toast("[DEV] The stationery shop is open today."); }
            else
            {
                if (Summer.IsSummer(data.story) && Summer.Day(data.story, data.Today) < Stationery.SummerFrom) { HUD.Toast("[DEV] From summer day 6. F3 to pass a day."); return; }
                data.story.shop = new StationeryState { day = data.Today };
                HUD.Toast("[DEV] Mina is at the stationery shop, east end of the shop row.", 4f);
            }
            if (t != null) t.SetTime(t.day, 10, 0f);
        }
        else if (KeyInput.Down(KeyCode.F9))
        {
            if (SecondWinter.On(data.story)) { HUD.Toast("[DEV] In the second winter, use F1 to reach Daeboreum (day 10).", 4f); return; }
            RiteState r = data.story.rites;
            r.Ensure();
            r.boreumDay = data.Today;
            r.daljipWood = Rites.DaljipWood;
            if (!SeasonPacing.Ready(Season.Winter, data.heart)) data.heart = SeasonPacing.Bottom(Season.Winter) + 20f;
            GameTimeManager t = GameTimeManager.instance;
            if (t != null) t.SetTime(t.day, 19, 0f);
            HUD.Toast("[DEV] Daeboreum night: go to the moon house (south-east paddy) and press E. Sleep after the rite for the demo ending.", 6f);
        }
        else if (KeyInput.Down(KeyCode.F8))
            HUD.Toast("[DEV] F1 next season  F2 +10 Heart  F3 next day  F4 items  F6 teleport  F7 ending ready  F9 Daeboreum night  F10 autumn stories  F11 small scenes (winter, spring)  F12 stationery shop (summer on)", 6f);
    }

    static int smallNext;

    static void Reload()
    {
        PlayerAction player = PlayerAction.instance;
        if (player != null)
        {
            SceneData.nextPlayerPosition = player.transform.position;
            SceneData.hasNextPlayerPosition = true;
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static void Teleport()
    {
        PlayerAction player = PlayerAction.instance;
        if (player == null || SceneManager.GetActiveScene().name != FarmMap.SceneName) { HUD.Toast("[DEV] Teleport works on the farm."); return; }
        var stops = new System.Collections.Generic.List<Vector2> { FarmMap.Active ? FarmMap.Anchor("start", new Vector2(0.9f, -2f)) : new Vector2(0.9f, -2f) };
        if (ForestArea.IsOpen && ForestArea.Map != null && ForestArea.Map.TryArrival("Farm", out Vector2 f)) stops.Add(f);
        if (LakeArea.IsOpen && LakeArea.Map != null && LakeArea.Map.TryArrival("Farm", out Vector2 l)) stops.Add(l);
        if (HillArea.IsOpen && HillArea.Map != null && HillArea.Map.TryArrival("Farm", out Vector2 h)) stops.Add(h);
        Vector2 p = player.transform.position;
        int current = 0;
        for (int i = 1; i < stops.Count; i++) if (Mathf.Abs(p.x - stops[i].x) < 20f) current = i;
        Vector2 to = stops[(current + 1) % stops.Count];
        player.transform.position = new Vector3(to.x, to.y, player.transform.position.z);
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.position = to;
        HUD.Toast(stops.Count == 1 ? "[DEV] No other areas are open yet (F1 opens them)." : "[DEV] Teleported.", 2f);
    }
}
