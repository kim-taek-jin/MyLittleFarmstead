using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 아무 날도 아닌 날의 자리들. 규칙과 글은 SmallDays, 그림은 Tools/pixelart/smalldays.py.
//  - 겨울: 두부 장수 (장터 골목), 쓸어 놓은 길 (농장 앞길), 언 수도 (장터 수돗가), 정전 (마을회관 안)
//  - 봄: 제비집 (우리 집 처마), 뻥튀기 (장터 공터), 겨울 이불 빨래 (개울), 마당 이발 (마을회관 왼쪽)
public static class SmallDayScenes
{
    static DataManager Data => DataManager.instance;

    public static readonly Vector2 TofuAt = new Vector2(-6.8f, -1.25f);        // 손수레 밑동
    public static readonly Vector2 LaneAt = new Vector2(8.0f, -4.45f);         // swept_lane 그림의 아래 가운데
    public static readonly Vector2 SweeperAt = new Vector2(15.2f, -3.6f);      // 길 끝의 이장님
    public static Vector2 TapAt => MarketTap.At;
    public static Vector2 CandleAt => HallPoint(139, 92);
    public static Vector2 HallSeat => HallPoint(142, 110);                     // 비어 있는 자리

    public static Vector2 EavesAt => FarmMap.Anchor("door", new Vector2(3.5f, -0.15f)) + new Vector2(-1.3f, 0.15f);   // 왼쪽 창 앞 댓돌
    public static readonly Vector2 PopAt = new Vector2(0.6f, -0.45f);     // 장날 노점(지붕 끝 y -0.9)보다 위
    public static readonly Vector2 TubAt = new Vector2(7.2f, -8.8f), LineAt = new Vector2(12.2f, -8.85f);
    public static readonly Vector2 ChairAt = new Vector2(3.4f, -2.5f);

    public static int Step = -1;       // 지금 몇 번째 말을 하고 있는지 (-1: 이야기 중이 아님). 장면의 움직임이 여기에 맞춰짐

    public static Vector2 HallPoint(float px, float py)
    {
        RoomData r = InteriorRooms.Get("hall");
        return r != null ? r.World(px, py) : new Vector2(64f + (px - 128f) / 32f, (72f - py) / 32f);
    }

    // 지금 온 마을에 전기가 나갔는지 (NightLight가 매 프레임 물어봄)
    static bool lightsBack;            // 마지막 말을 하는 사이에 불이 들어옴
    public static bool Dark => !lightsBack && Data != null && SmallDays.Dark(Data.story, SummerScenes.Today, SummerScenes.Hour);
    public static bool Frozen => Data != null && SmallDays.Frozen(Data.story, SummerScenes.Today, SummerScenes.Hour);

    // 저녁 여덟 시에 어디에 있든 한 번 알림 (DataManager가 부름)
    public static void Tick()
    {
        if (Time.frameCount % 20 != 0 || !Dark || Data.story.small.told || HUD.DialogueOpen || TitleScreen.Blocking) return;
        Data.story.small.told = true;
        HUD.Toast(SmallDays.DarkNotice, 5f);
    }

    public static void Create(Scene scene, Material mat)
    {
        lightsBack = false;
        Step = -1;
        SmallDaysState st = Data != null ? Data.story.small : null;
        if (st != null && !string.IsNullOrEmpty(st.scene) && SmallDays.Seen(Data.story, st.scene)) st.left = true;   // 다 보고 다른 곳으로 갔으면 평소 자리로
        if (scene.name == "Farm" && FarmMap.Active) Make(scene, "lane", SweeperAt, mat);
        if (scene.name == "Farm" && FarmMap.Active) Make(scene, "swallow", EavesAt, mat);
        if (scene.name != "Market") return;
        Make(scene, "pop", PopAt, mat);
        Make(scene, "quilt", TubAt, mat);
        Make(scene, "haircut", ChairAt, mat);
        Make(scene, "tofu", TofuAt, mat);
        Make(scene, "tap", TapAt, mat);
        Make(scene, "dark", CandleAt, mat);
    }

    // 오늘의 장면을 아직 안 봤고 그 앞에 서 있으면, 옆의 다른 [E]는 양보함
    public static bool Claims(Vector2 player)
    {
        foreach (SmallDaySpot s in Object.FindObjectsByType<SmallDaySpot>(FindObjectsSortMode.None)) if (s.Claims(player)) return true;
        return false;
    }

    static void Make(Scene scene, string id, Vector2 at, Material mat)
    {
        var go = new GameObject("Small_" + id);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.AddComponent<SmallDaySpot>().Setup(id, at, mat);
    }

    // 말을 이어 감. 두부 장수와 뻥튀기 아저씨는 이웃이 아니라서 이름과 얼굴을 따로 씀
    public static void Play(string id, System.Action done)
    {
        Chain(SmallDays.Talk(id, who => Data.story.Get(who).met), 0, () =>
        {
            Step = -1;
            SmallDays.See(Data.story, id);
            Data.NoteSmall(SmallDays.Diary(id));
            done?.Invoke();
            Data.SaveGame();
        });
    }

    static void Chain(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done(); return; }
        Step = i;
        if (i == lines.Count - 1 && SmallDays.Today(Data.story, "dark", SummerScenes.Today)) lightsBack = true;
        string who = lines[i].Key;
        string name = who == null ? "" : who == "vendor" ? SmallDays.VendorName : who == "popper" ? SmallDays.PopperName : VillagerDB.Get(who)?.name ?? "";
        Sprite face = who == null ? null : who == "vendor" ? PixelArt.Load("World/tofu_man") : who == "popper" ? PixelArt.Load("World/pop_man") : RiteScenes.Face(who);
        HUD.Say(name, new[] { lines[i].Value }, face, () => Chain(lines, i + 1, done));
    }
}

public class SmallDaySpot : MonoBehaviour
{
    string id, lastHint;
    Vector2 at;
    readonly List<SpriteRenderer> things = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> people = new List<SpriteRenderer>();
    readonly List<string> who = new List<string>();
    readonly List<Collider2D> feet = new List<Collider2D>();
    SpriteRenderer lane, candle;
    NightGlow doorGlow;
    SpriteRenderer nest, board, birdA, birdB, steam, rice, line, myEars;          // 봄
    readonly List<SpriteRenderer> ears = new List<SpriteRenderer>();
    BoxCollider2D lineFeet;
    int cued = -1;
    float boomAt = -9f;
    Material mat;
    float bellAt;

    static DataManager Data => DataManager.instance;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    public void Setup(string sceneId, Vector2 pos, Material material)
    {
        id = sceneId; at = pos; mat = material;
        switch (id)
        {
            case "tofu":
                Person("vendor", at + new Vector2(-0.95f, 0.7f));
                Person("rosa", at + new Vector2(1.1f, 0.5f));
                Thing("tofu_cart", at, 11);                                        // 두부 장수 앞에
                Feet(Vector2.zero, new Vector2(1.3f, 0.35f));
                break;
            case "lane":
                lane = AreaKit.SpriteAt(transform, "Lane", "swept_lane", SmallDayScenes.LaneAt, 1, mat);
                Person("mayor", at);
                Thing("yard_broom", at + new Vector2(0.55f, -0.5f), 9);           // 등 뒤에
                break;
            case "tap":
                Person("theo", at + new Vector2(-1.25f, 0.3f));
                Thing("kettle_out", at + new Vector2(-0.25f, -0.5f), 6);
                break;
            case "swallow":
                nest = Quiet("swallow_nest", at + new Vector2(0f, 1.28f), 3);
                board = Quiet("nest_board", at + new Vector2(0f, 1.16f), 4);
                birdA = Quiet("swallow_0", at, 12);
                birdB = Quiet("swallow_2", at, 5);
                Person("theo", at + new Vector2(0f, 0.5f));
                break;
            case "pop":
                Thing("pop_machine", at, 9);
                Person("popper", at + new Vector2(-1.35f, 0.5f));
                Person("rosa", at + new Vector2(1.45f, 0.45f));
                Person("mina", at + new Vector2(2.25f, 0.3f));
                ears.Add(Quiet("ears_rosa_0", at, 11));
                ears.Add(Quiet("ears_mina_0", at, 11));
                myEars = Quiet("ears_player", at, 13);
                rice = Quiet("popped_rice", at + new Vector2(0.7f, -0.35f), 5);
                steam = Quiet("pop_steam", at + new Vector2(0.6f, 0.1f), 14);
                Feet(new Vector2(0f, 0f), new Vector2(1.7f, 0.35f));
                break;
            case "quilt":
                Thing("quilt_tub_back", at, 9);
                Person("mina", at + new Vector2(-0.42f, 0.85f));
                Thing("quilt_tub_front", at, 13);
                Feet(Vector2.zero, new Vector2(1.7f, 0.5f));
                line = Quiet("quilt_line", SmallDayScenes.LineAt, 6);
                lineFeet = gameObject.AddComponent<BoxCollider2D>();
                lineFeet.size = new Vector2(2f, 0.2f);
                lineFeet.offset = SmallDayScenes.LineAt - at + new Vector2(0f, 0.1f);
                lineFeet.enabled = false;
                break;
            case "haircut":
                Person("myeong", at + new Vector2(0.72f, 0.75f));
                Person("mayor", at + new Vector2(0f, 0.55f), true);
                Thing("barber_cloth", at, 11);
                Feet(Vector2.zero, new Vector2(0.8f, 0.35f));
                break;
            default:
                candle = Thing("candle_fire_0", at, 6);
                NightGlow.Add(gameObject, candle, "candle", new Vector2(0f, 0.4f), 2.9f, 0.95f, NightLight.FireColor, 0.07f);
                var door = new GameObject("DoorGlow");                             // 밖에서 보이는 회관 문의 촛불 빛
                door.transform.SetParent(transform, false);
                door.transform.position = new Vector3(7.20f, -2.45f, 0f);
                doorGlow = NightGlow.Add(door, null, null, Vector2.zero, 1.4f, 0.8f, NightLight.FireColor, 0.07f);
                Person("rosa", SmallDayScenes.HallPoint(86, 96), true);
                Person("theo", SmallDayScenes.HallPoint(198, 86), true);
                Person("mina", SmallDayScenes.HallPoint(112, 110), true);
                Person("myeong", SmallDayScenes.HallPoint(80, 118), true);
                break;
        }
        Refresh();
    }

    // 때가 되어야 보이는 그림 (Refresh가 켜지 않음)
    SpriteRenderer Quiet(string key, Vector2 bottom, int order)
    {
        SpriteRenderer sr = AreaKit.SpriteAt(transform, key, key, bottom, order, mat);
        sr.enabled = false;
        return sr;
    }

    SpriteRenderer Thing(string key, Vector2 bottom, int order)
    {
        SpriteRenderer sr = AreaKit.SpriteAt(transform, key, key, bottom, order, mat);
        things.Add(sr);
        return sr;
    }

    void Person(string villager, Vector2 center, bool sits = false)
    {
        var go = new GameObject("Who_" + villager);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = 10;
        people.Add(sr);
        who.Add(sits ? villager + "_sit" : villager);
        if (!sits) Feet(center + new Vector2(0f, -0.5f) - at, new Vector2(0.4f, 0.2f));
    }

    void Feet(Vector2 off, Vector2 size)
    {
        BoxCollider2D b = gameObject.AddComponent<BoxCollider2D>();
        b.size = size;
        b.offset = off + new Vector2(0f, size.y * 0.5f);
        feet.Add(b);
    }

    Sprite Look(string key)
    {
        if (key == "vendor") return PixelArt.Load("World/tofu_man");
        if (key == "popper") return PixelArt.Load("World/pop_man");
        bool sits = key.EndsWith("_sit");
        string v = sits ? key.Substring(0, key.Length - 4) : key;
        if (!sits) return RiteScenes.Face(v);
        VillagerDef def = VillagerDB.Get(v);
        int stage = def != null ? Neighbors.Stage(def, Data.story.Get(v)) : 0;
        return PixelArt.Load($"Villagers/{v}_sit_{stage}") ?? RiteScenes.Face(v);
    }

    void Refresh()
    {
        if (Data == null) return;
        bool here = SmallDays.Here(Data.story, id, Today, Hour);
        foreach (SpriteRenderer t in things) t.enabled = here;
        foreach (Collider2D f in feet) f.enabled = here;
        if (lane != null) lane.enabled = SmallDays.Today(Data.story, id, Today);           // 쓸어 놓은 길은 그날 내내
        if (doorGlow != null) doorGlow.enabled = SmallDayScenes.Dark;
        for (int i = 0; i < people.Count; i++)
        {
            string v = who[i].Replace("_sit", "");
            people[i].enabled = here && (v == "vendor" || v == "popper" || Data.story.Get(v).met);
            if (people[i].enabled) people[i].sprite = Look(who[i]);
        }
    }

    // ---------------------------------------------------------------- 봄 장면의 움직임
    int Step => SmallDays.Today(Data.story, id, Today) ? SmallDayScenes.Step : -1;

    void Cue(int step)
    {
        if (id == "pop" && step == 3) { boomAt = Time.time; Sfx.Play("ppeong", 1f); }
        if (id == "quilt" && step >= 1) Sfx.Play("water", 0.6f);
        if (id == "haircut" && step == 2) Sfx.Play("snip", 0.8f);
        if (id == "swallow" && step == 3) Sfx.Play("hit", 0.45f);
    }

    void Move()
    {
        int step = Step;
        if (step != cued) { cued = step; Cue(step); }
        if (id == "swallow") Swallows();
        else if (id == "pop") Popping(step);
        else if (id == "quilt") Treading(step);
    }

    void Swallows()
    {
        bool up = SmallDays.Nest(Data.story);
        nest.enabled = up;
        board.enabled = up && (SmallDays.Board(Data.story, Today) || Step >= 3);
        bool about = up && Hour >= 6 && Hour < 19 && !Data.raining;
        birdA.enabled = birdB.enabled = about;
        if (!about) return;
        // 한 마리는 마당을 돌고, 한 마리는 둥지 옆에 앉아 있음
        float t = Time.time * 0.9f;
        Vector2 fly = at + new Vector2(-0.4f + Mathf.Cos(t) * 2.4f, 1.5f + Mathf.Sin(t * 2f) * 0.7f);
        AreaKit.SetSprite(birdA, "swallow_" + Mathf.FloorToInt(Time.time * 7f) % 2, fly);
        birdA.flipX = Mathf.Sin(t) > 0f;                              // 그림은 오른쪽을 봄
        birdB.transform.position = new Vector3(at.x + 0.62f, at.y + 1.42f, 0f);
    }

    void Popping(int step)
    {
        bool here = SmallDays.Here(Data.story, id, Today, Hour);
        for (int i = 0; i < ears.Count; i++)
        {
            SpriteRenderer body = people[i + 1];                       // 0은 뻥튀기 아저씨
            string v = who[i + 1];
            bool covers = body.enabled && (step == 2 || step == 3 || (v == "rosa" && step >= 4 && step <= 6));   // 할머니는 끝까지
            ears[i].enabled = covers;
            if (!covers) continue;
            VillagerDef def = VillagerDB.Get(v);
            ears[i].sprite = PixelArt.Load($"World/ears_{v}_{Neighbors.Stage(def, Data.story.Get(v))}");
            Over(ears[i], body.transform.position);
        }
        PlayerAction p = PlayerAction.instance;
        myEars.enabled = p != null && (step == 2 || step == 3);
        if (myEars.enabled) Over(myEars, p.transform.position);
        rice.enabled = here && (step >= 4 || SmallDays.Seen(Data.story, id));
        float since = Time.time - boomAt;
        float a = step == 3 ? 1f : Mathf.Clamp01(1.6f - since);         // 말을 넘기면 걷힘
        steam.enabled = here && since < 60f && step >= 3 && a > 0f;
        steam.color = new Color(1f, 1f, 1f, a);
    }

    static void Over(SpriteRenderer sr, Vector3 center)
    {
        sr.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        sr.transform.position = new Vector3(center.x, center.y, 0f);
    }

    void Treading(int step)
    {
        bool hung = SmallDays.Today(Data.story, id, Today) && SmallDays.Seen(Data.story, id);
        line.enabled = lineFeet.enabled = hung;                         // 다 빤 이불은 저녁까지 널어 둠
        PlayerAction p = PlayerAction.instance;
        if (hung && p != null) line.sortingOrder = p.transform.position.y - 0.5f > SmallDayScenes.LineAt.y ? 12 : 6;
        float beat = Time.time * 5f;
        people[0].transform.position = new Vector3(at.x - 0.42f, at.y + 0.85f + (step >= 0 ? Mathf.Max(0f, Mathf.Sin(beat)) * 0.1f : 0f), 0f);
        if (step >= 1 && p != null)
            p.transform.position = new Vector3(at.x + 0.42f, at.y + 0.85f + Mathf.Max(0f, -Mathf.Sin(beat)) * 0.1f, p.transform.position.z);
    }

    float Near => id == "dark" ? 1.1f : 1.4f;
    public bool Claims(Vector2 player) => Data != null && SmallDays.Here(Data.story, id, Today, Hour) && !SmallDays.Seen(Data.story, id) && Vector2.Distance(player, Front) <= Near;

    Vector2 Front => id == "swallow" ? at + new Vector2(0f, -0.5f) : id == "pop" ? at + new Vector2(0.3f, -0.6f) : id == "quilt" ? at + new Vector2(0f, 0.7f) : id == "haircut" ? at + new Vector2(0f, -0.4f) : id == "dark" ? SmallDayScenes.HallSeat : id == "tofu" ? at + new Vector2(0f, -0.4f) : id == "tap" ? at + new Vector2(0f, -0.2f) : at;

    void Update()
    {
        if (Data != null) Move();
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % 10 == 0) Refresh();
        if (!SmallDays.Here(Data.story, id, Today, Hour)) { lastHint = null; return; }
        if (candle != null) AreaKit.SetSprite(candle, "candle_fire_" + Mathf.FloorToInt(Time.time * 5f) % 2, at);
        PlayerAction p = PlayerAction.instance;
        if (p == null || HUD.DialogueOpen || HUD.AnnouncementOpen || ChoiceMenu.Open) return;

        float far = Vector2.Distance(p.transform.position, Front);
        bool seen = SmallDays.Seen(Data.story, id);
        if (seen && far > 12f) { Data.story.small.left = true; Refresh(); return; }       // 화면 밖으로 나가면 다들 평소 자리로
        if (id == "tofu" && !seen && far < 14f && !InteriorRooms.Inside && Time.time > bellAt)
        {
            bellAt = Time.time + 7f;
            Sfx.Play("door_bell", Mathf.Clamp01(1f - far / 16f) * 0.7f);                  // 가까울수록 크게
        }
        if (far > Near) { lastHint = null; return; }
        string hint = SmallDays.Hint(id, seen);
        if (hint != null && hint != lastHint) HUD.Toast(hint, 2.6f);
        lastHint = hint;
        if (Villager.InRange != null || (seen && id == "tap") || !AreaKit.PressedE()) return;   // 다 녹인 수도는 다시 물 마시는 곳
        if (seen) { After(); return; }
        if (id == "dark" || id == "quilt") JoinIn(p);
        else SmallDayScenes.Play(id, id == "tap" ? (System.Action)(() => Sfx.Play("tap_water", 0.8f)) : null);
    }

    void After()
    {
        string v = id == "lane" || id == "haircut" ? "mayor" : id == "swallow" ? "theo" : id == "quilt" ? "mina" : null;
        HUD.Say(v != null ? VillagerDB.Get(v).name : "", new[] { SmallDays.After(id) }, v != null ? RiteScenes.Face(v) : null);
    }

    // 촛불 옆 빈자리에 앉거나 대야에 들어감. 이야기가 끝나면 있던 자리로
    void JoinIn(PlayerAction p)
    {
        Vector3 stood = p.transform.position;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        if (id == "dark")
        {
            Vector2 seat = SmallDayScenes.HallSeat;
            p.transform.position = new Vector3(seat.x, seat.y, stood.z);
            PlayerPixelAnimator.Sit(true);
        }
        SmallDayScenes.Play(id, () =>
        {
            p.transform.position = stood;
            if (rb != null) rb.simulated = true;
            PlayerPixelAnimator.Sit(false);
        });
    }
}
