using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// K-3: 이웃과 같이 보내는 장면들 (새참, 마실, 편지, 이야기 장 넘기기)과 품앗이 자리.
// 규칙은 Neighbors, 대사는 VillagerDB의 ChapterDef.
public static class NeighborScenes
{
    static DataManager Data => DataManager.instance;
    static int Today => GameTimeManager.instance != null ? GameTimeManager.instance.day : 1;

    static Sprite PortraitOf(string id)
    {
        Villager v = Villager.Find(id);
        if (v != null && v.Portrait != null) return v.Portrait;
        int stage = Neighbors.Stage(VillagerDB.Get(id), Data.story.Get(id));
        return PixelArt.Load($"Villagers/{id}_{stage}");
    }

    // ---------------------------------------------------------------- 이야기 한 장 넘기기 (보상, 품, 색)
    public static void Finish(VillagerDef def, VillagerProgress p, ChapterDef c, System.Action onDone = null, string[] before = null)
    {
        Neighbors.Complete(p, Today);
        bool restored = Neighbors.Restored(def, p);
        Data.AddKindness(3);
        Album.Report("wish", def.id);
        if (restored) Album.Report("restored", def.id);

        var got = new List<string>();
        if (c.gold > 0) { Data.AddGold(c.gold); got.Add($"{c.gold}G"); }
        foreach (var s in c.rewardItems) { Data.AddItem(s.itemName, s.count); got.Add($"{ItemNames.Display(s.itemName)} x{s.count}"); }
        if (Data.story.Unlock(c.unlock) && !string.IsNullOrEmpty(c.unlockText)) got.Add(c.unlockText);

        var lines = new List<string>();
        if (before != null) lines.AddRange(before);
        lines.AddRange(c.scene);
        if (got.Count > 0) lines.Add("<color=#9dff9d>" + Loc.T("Received:", "받은 것:") + "</color> " + string.Join(", ", got));
        if (Data.story.Unlock(c.favor) && !string.IsNullOrEmpty(c.favorText))
            lines.Add("<color=#ffd84a>" + Loc.T("Pumasi returned: ", "품앗이: ") + "</color>" + c.favorText);
        if (restored) lines.Add(def.restored);
        if (c.heart > 0f) Data.ChangeHeart(c.heart, Loc.T($"{def.name} smiled.", $"{def.name}의 얼굴에 웃음이 번졌어요."));

        Villager.Find(def.id)?.Pulse();
        HUD.Say(def.name, lines.ToArray(), PortraitOf(def.id), () =>
        {
            if (restored)
            {
                HUD.Announce("<size=40>" + Loc.T($"{def.name}'s colors have returned!", $"{def.name}에게 색이 돌아왔어요!") + "</size>\n\n"
                    + Loc.T($"{Data.story.RestoredVillagers} / {Neighbors.CountedVillagers(VillagerDB.All)} neighbors", $"색을 되찾은 이웃 {Data.story.RestoredVillagers} / {Neighbors.CountedVillagers(VillagerDB.All)}"), 5f);
                Data.ChangeHeart(5f, Loc.T("The village feels a little brighter.", "마을이 조금 더 환해진 것 같아요."));
            }
            onDone?.Invoke();
            StoryEvents.CheckEnding();
        });
    }

    // ---------------------------------------------------------------- 새참
    public static void Saecham(VillagerDef def, VillagerProgress p, string food, bool chapter)
    {
        if (!Data.HasItem(food)) return;
        Data.RemoveItem(food, 1);
        p.saechamDay = Today;
        Data.story.saechamCount++;
        Data.NoteSaecham();
        Sfx.Play("pickup");
        if (chapter) { Finish(def, p, Neighbors.Next(def, p)); return; }
        Data.AddKindness(1);
        Data.ChangeHeart(2f, Loc.T("You shared a work-break meal.", "새참을 나눠 먹었어요."));
        string[] thanks =
        {
            Loc.T($"(You sit down together and share the {ItemNames.Display(food)}.)", $"(나란히 앉아 {ItemNames.With(food, "을", "를")} 나눠 먹어요.)"),
            Loc.T("Food tastes better when someone brings it. Thank you.", "누가 챙겨 준 밥은 더 맛있어. 고마워."),
        };
        HUD.Say(def.name, thanks, PortraitOf(def.id));
    }

    // ---------------------------------------------------------------- 마실 (옆에 앉아서 이야기를 들음, 한 시간이 흐름)
    public static void Masil(VillagerDef def, VillagerProgress p, Villager who)
    {
        int today = Today;
        Data.story.masilDay = today;
        Data.story.masilCount++;
        Data.NoteMasil();
        PlayerAction player = PlayerAction.instance;
        Vector3 stood = player != null ? player.transform.position : Vector3.zero;
        Rigidbody2D rb = player != null ? player.GetComponent<Rigidbody2D>() : null;
        if (player != null)
        {
            if (rb != null) rb.simulated = false;           // 평상 위에 앉히는 동안 벽에 밀려나지 않게
            Vector2 seat = InteriorRooms.EveningPosition(def.id, def.eveningPosition) + new Vector2(0.72f, 0f);
            player.transform.position = new Vector3(seat.x, seat.y, stood.z);
            PlayerPixelAnimator.Sit(true);
        }
        System.Action standUp = () =>
        {
            if (player != null)
            {
                player.transform.position = stood;
                if (rb != null) rb.simulated = true;
            }
            PlayerPixelAnimator.Sit(false);
            GameTimeManager t = GameTimeManager.instance;
            if (t != null) t.SetTime(t.day, Mathf.Min(t.hour + 1, 23), t.minute);   // 이야기하다 보니 한 시간이
        };

        if (Neighbors.MasilChapter(def, p, today)) { Finish(def, p, Neighbors.Next(def, p), standUp); return; }

        Data.ChangeHeart(1f, Loc.T("A quiet evening with a neighbor.", "이웃과 조용한 저녁을 보냈어요."));
        string line = def.masilLines != null && def.masilLines.Length > 0 ? def.masilLines[today % def.masilLines.Length] : def.colorIdle[0];
        HUD.Say(def.name, new[] { Loc.T("(You sit side by side for a while.)", "(한동안 나란히 앉아 있어요.)"), line }, PortraitOf(def.id), standUp);
    }

    // ---------------------------------------------------------------- 동수 아저씨의 편지 (문장 두 개를 고름)
    public static void Letter(VillagerDef def, VillagerProgress p)
    {
        Sprite face = PortraitOf(def.id);
        string open1 = Loc.T("\"How are you doing? It's Dad.\"", "\"잘 지내니? 아빠다.\""), open2 = Loc.T("\"I'm sorry. It's Dad.\"", "\"미안하다. 아빠다.\"");
        string end1 = Loc.T("\"I miss you.\"", "\"보고 싶다.\""), end2 = Loc.T("\"Come anytime. I'll keep the fire going.\"", "\"언제든 와라. 불 피워 놓을게.\"");
        System.Action<string> second = first =>
            HUD.Ask(def.name, Loc.T("...And how should it end?", "...끝은 뭐라고 하지?"), face,
                    () => Write(def, p, first, end1), () => Write(def, p, first, end2), Loc.T("I miss you", "보고 싶다"), Loc.T("Come anytime", "언제든 와라"));
        HUD.Ask(def.name, Loc.T("How should it start? You write, I'll talk.", "첫 줄을 뭐라고 쓸까? 내가 말하면 자네가 받아 적어."), face,
                () => second(open1), () => second(open2), Loc.T("How are you?", "잘 지내니?"), Loc.T("I'm sorry.", "미안하다."));
    }

    static void Write(VillagerDef def, VillagerProgress p, string first, string last)
    {
        string middle = Loc.T("I lit the forge again. A neighbor worked the bellows for me. I remembered what you used to say, that it sings.",
                              "화덕에 다시 불을 넣었다. 이웃이 풀무질을 해 줬다. 네가 하던 말이 생각나더라. 화덕이 노래한다던.");
        HUD.Announce("<size=34>" + Loc.T("A letter", "편지") + "</size>\n\n" + first + "\n" + middle + "\n" + last, 9f);
        Finish(def, p, Neighbors.Next(def, p));
    }

    // ---------------------------------------------------------------- 미나와 낚시: 처음 한 마리를 낚으면
    public static void OnFishCaught()
    {
        VillagerDef mina = VillagerDB.Get("mina");
        if (mina == null || Data == null) return;
        VillagerProgress p = Data.story.Get("mina");
        ChapterDef c = Neighbors.Next(mina, p);
        if (c != null && c.kind == ChapterKind.Fish && p.met) Finish(mina, p, c);
    }

    // ---------------------------------------------------------------- F-1: 미나와 뒷산에 도토리를 심으면
    public static void OnAcornPlanted()
    {
        VillagerDef mina = VillagerDB.Get("mina");
        if (mina == null || Data == null) return;
        VillagerProgress p = Data.story.Get("mina");
        ChapterDef c = Neighbors.Next(mina, p);
        if (c != null && c.kind == ChapterKind.Acorn && Neighbors.Ready(mina, p, Today)) Finish(mina, p, c);
    }

    // ---------------------------------------------------------------- F-2b: 저수지 돌계단에서 물고기를 놓아주면 (미나가 옆에 있을 때)
    public static bool MinaAtSteps
    {
        get
        {
            VillagerDef mina = VillagerDB.Get("mina");
            return mina != null && Data != null && !SummerScenes.Away("mina") && Neighbors.CanReleaseWith(mina, Data.story.Get("mina"), Today, SummerScenes.Hour);
        }
    }

    public static void OnFishReleased()
    {
        if (!MinaAtSteps) return;
        VillagerDef mina = VillagerDB.Get("mina");
        VillagerProgress p = Data.story.Get("mina");
        Finish(mina, p, Neighbors.Next(mina, p));
    }

    // 지금 거들 수 있는 품앗이 자리가 가까이 있으면 그쪽이 [E]를 받음 (VillageSpots가 물어봄)
    public static bool ChoreHere(Vector2 at)
    {
        foreach (Spot s in Spots)
            if (s.summer && Vector2.Distance(at, s.at + new Vector2(0f, 0.3f)) <= ChoreSpot.Reach &&
                Neighbors.CanChoreAt(VillagerDB.Get(s.who), Data.story.Get(s.who), Today, SummerScenes.Hour, s.id)) return true;
        return false;
    }

    // ---------------------------------------------------------------- 품앗이 자리 (떡 시루, 화덕 풀무, 썰매, 연탄 / 여름: 수문, 냉동고, 풀베기, 우편 오토바이)
    //  summer: 그 장이 열려 있을 때만 보이고 [E]를 받음. friend: 일을 부탁한 이웃이 서서 기다리는 자리
    public struct Spot { public string id, who, scene; public Vector2 at; public Vector2 size; public bool summer; public Vector2 friend; }
    public static readonly Spot[] Spots =
    {
        new Spot { id = "steamer",    who = "rosa",  scene = "Market", at = new Vector2(-7.8f, 0.95f), size = new Vector2(0.8f, 0.3f) },
        new Spot { id = "forge",      who = "theo",  scene = "Market", at = new Vector2(1.15f, 0.85f),  size = new Vector2(1.0f, 0.3f) },
        new Spot { id = "briquettes", who = "mayor", scene = "Market", at = new Vector2(4.35f, -3.35f), size = new Vector2(0.8f, 0.3f) },
        new Spot { id = "sled",       who = "mina",  scene = "Farm",   at = new Vector2(-6.0f, -3.55f), size = Vector2.zero },
        new Spot { id = "sluice",     who = "theo",     scene = "Farm",   at = new Vector2(264.0f, -6.05f), size = new Vector2(0.7f, 0.3f), summer = true, friend = new Vector2(1.15f, -0.1f) },
        new Spot { id = "freezer",    who = "myeong",   scene = "Market", at = new Vector2(13.65f, 1.6f),   size = Vector2.zero, summer = true, friend = new Vector2(0.8f, 0.05f) },
        new Spot { id = "weeds",      who = "mayor",    scene = "Market", at = new Vector2(26.9f, -0.95f),  size = Vector2.zero, summer = true, friend = new Vector2(-1.7f, 0.3f) },
        new Spot { id = "postbike",   who = "hangyeol", scene = "Market", at = new Vector2(1.7f, -6.75f),   size = new Vector2(1.2f, 0.3f), summer = true },
    };

    public static void CreateSpots(Scene scene, Material mat)
    {
        foreach (Spot s0 in Spots)
        {
            Spot s = s0;
            if (s.scene != scene.name) continue;
            if (s.id == "steamer") { s.at = InteriorRooms.Anchor("mill", "steamer", s.at); s.size = new Vector2(0.8f, 0.3f); }   // H-2: 떡 시루는 방앗간 안
            var go = new GameObject("Chore_" + s.id);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = new Vector3(s.at.x, s.at.y, 0f);
            if (s.size != Vector2.zero)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = s.size;
                box.offset = new Vector2(0f, s.size.y * 0.5f);
            }
            ChoreSpot spot = go.AddComponent<ChoreSpot>();
            spot.spot = s;
            spot.view = AreaKit.SpriteAt(go.transform, "Art", null, s.at, 6, mat);
            spot.MakeFriend(mat);
            spot.Refresh();
        }
        if (scene.name == "Market")
        {
            // 마을회관 (그림은 장터 배경에 있음): 건물만 막음
            var hall = new GameObject("VillageHall");
            SceneManager.MoveGameObjectToScene(hall, scene);
            BoxCollider2D b = hall.AddComponent<BoxCollider2D>();
            b.offset = new Vector2(6.85f, -1.75f);
            b.size = new Vector2(3.1f, 2.2f);
        }
    }
}

// 품앗이 자리 하나: 부탁을 들은 뒤 여기서 [E]를 세 번
public class ChoreSpot : MonoBehaviour
{
    public NeighborScenes.Spot spot;
    public SpriteRenderer view;
    public const float Reach = 1.4f;
    SpriteRenderer friend;
    BoxCollider2D box;

    static DataManager Data => DataManager.instance;
    static int Today => GameTimeManager.instance != null ? GameTimeManager.instance.day : 1;
    static int Hour => GameTimeManager.instance != null ? GameTimeManager.instance.hour : 12;
    VillagerDef Who => VillagerDB.Get(spot.who);
    VillagerProgress Progress => Data.story.Get(spot.who);

    // F-2b: 자리에 나와 기다리는 이웃
    public void MakeFriend(Material mat)
    {
        box = GetComponent<BoxCollider2D>();
        if (spot.friend == Vector2.zero) return;
        var go = new GameObject("Friend_" + spot.who);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        go.transform.position = new Vector3(spot.at.x + spot.friend.x, spot.at.y + spot.friend.y + 0.45f, 0f);
        friend = go.AddComponent<SpriteRenderer>();
        if (mat != null) friend.sharedMaterial = mat;
        friend.sortingOrder = 10;
        friend.enabled = false;
    }

    // 여름 자리는 그 장이 열려 있을 때만 있음 (오토바이는 집배원이 있는 낮이면 늘)
    bool Open()
    {
        if (!spot.summer) return true;
        if (spot.id == "postbike") return Neighbors.Here(Who, Data.story) && Neighbors.InScene(Who, spot.scene, Hour) && !SummerScenes.Away(spot.who);
        ChapterDef c = Neighbors.Next(Who, Progress);
        return c != null && c.spot == spot.id && Neighbors.Ready(Who, Progress, Today);
    }

    public void Refresh()
    {
        bool open = Open();
        if (box != null && spot.summer) box.enabled = open;
        if (friend != null)
        {
            friend.enabled = open && !SummerScenes.Away(spot.who) && Neighbors.WaitingAt(Who, Progress, Today, Hour, spot.id);
            if (friend.enabled) friend.sprite = PixelArt.Load($"Villagers/{spot.who}_{Neighbors.Stage(Who, Progress)}");
        }
        if (!open) { JangSpots.SetArt(view, null, spot.at); return; }
        bool working = Progress.chore > 0 && Neighbors.Next(Who, Progress)?.spot == spot.id;
        string key = "chore_" + spot.id + (working ? "_on" : "");
        if (spot.id == "sled" && Data.CurrentSeason != Season.Winter && !working) key = null;   // 썰매는 겨울에만
        JangSpots.SetArt(view, key, spot.at);
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen) return;
        if (Time.frameCount % 30 == 0) Refresh();
        PlayerAction p = PlayerAction.instance;
        if (p == null || Vector2.Distance(p.transform.position, spot.at + new Vector2(0f, 0.3f)) > Reach) return;
        if (Villager.InRange != null || !Open() || !AreaKit.PressedE()) return;
        Use();
        Refresh();
    }

    void Use()
    {
        VillagerDef d = Who;
        VillagerProgress pr = Progress;
        ChapterDef c = Neighbors.Next(d, pr);
        if (!Neighbors.CanChoreAt(d, pr, Today, Hour, spot.id))
        {
            bool mine = c != null && c.kind == ChapterKind.Pumasi && c.spot == spot.id;
            HUD.Toast(mine && !pr.invited ? Loc.T($"Talk to {d.name} first.", $"먼저 {d.name}에게 말을 걸어 봐요.")
                      : mine && !Neighbors.IsDay(Hour) ? Loc.T("It's too late for that today.", "오늘은 늦었어요. 낮에 해요.")
                      : Describe(d), 2.5f);
            return;
        }
        if (!Data.UseEnergy(3f)) return;
        bool done = Neighbors.ChoreStep(d, pr, Today, spot.id, out int step);
        PlayerPixelAnimator.PlayAction(spot.id == "sled" || spot.id == "weeds" || spot.id == "postbike" ? "harvest" : "hoe", spot.at);
        ActionFX.Dust(spot.at);
        Sfx.Play("click");
        HUD.Toast(c.steps[Mathf.Clamp(step - 1, 0, c.steps.Length - 1)] + $"  ({step}/{c.steps.Length})", 2.5f);
        if (done)
        {
            Data.NotePumasi();
            if (spot.id == "sluice") LakeArea.Flow();   // F-2b: 고인 물이 빠지며 저수지가 맑아짐
            NeighborScenes.Finish(d, pr, c);
        }
    }

    string Describe(VillagerDef d)
    {
        switch (spot.id)
        {
            case "steamer": return Loc.T($"{d.name}'s rice-cake steamer.", $"{d.name}의 떡 시루.");
            case "forge": return Loc.T($"{d.name}'s forge and bellows.", $"{d.name}의 화덕과 풀무.");
            case "briquettes": return Loc.T("Coal briquettes for the village hall.", "마을회관에 들일 연탄.");
            case "sluice": return Loc.T("The reservoir's sluice wheel, rusted stiff.", "저수지 수문 바퀴. 녹이 단단히 슬었어요.");
            case "freezer": return Loc.T("The stationery shop's old freezer.", "문구점 앞 낡은 냉동고.");
            case "weeds": return Loc.T("Weeds up to your waist. There's a road under there.", "허리까지 자란 풀. 그 밑에 길이 있어요.");
            case "postbike": return Loc.T("The mail carrier's red motorbike. The helmet has a sunflower sticker.", "집배원의 빨간 오토바이. 헬멧에 해바라기 스티커가 붙어 있어요.");
            default: return Loc.T("Mina's wooden ice sled.", "미나의 나무 얼음썰매.");
        }
    }
}
