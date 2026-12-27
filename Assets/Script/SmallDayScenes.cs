using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 아무 날도 아닌 날의 자리들. 규칙과 글은 SmallDays, 그림은 Tools/pixelart/smalldays.py.
//  - 두부 장수 (장터 골목), 쓸어 놓은 길 (농장 앞길), 언 수도 (장터 수돗가), 정전 (마을회관 안)
public static class SmallDayScenes
{
    static DataManager Data => DataManager.instance;

    public static readonly Vector2 TofuAt = new Vector2(-6.8f, -1.25f);        // 손수레 밑동
    public static readonly Vector2 LaneAt = new Vector2(8.0f, -4.45f);         // swept_lane 그림의 아래 가운데
    public static readonly Vector2 SweeperAt = new Vector2(15.2f, -3.6f);      // 길 끝의 이장님
    public static Vector2 TapAt => MarketTap.At;
    public static Vector2 CandleAt => HallPoint(139, 92);
    public static Vector2 HallSeat => HallPoint(142, 110);                     // 비어 있는 자리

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
        SmallDaysState st = Data != null ? Data.story.small : null;
        if (st != null && !string.IsNullOrEmpty(st.scene) && SmallDays.Seen(Data.story, st.scene)) st.left = true;   // 다 보고 다른 곳으로 갔으면 평소 자리로
        if (scene.name == "Farm" && FarmMap.Active) Make(scene, "lane", SweeperAt, mat);
        if (scene.name != "Market") return;
        Make(scene, "tofu", TofuAt, mat);
        Make(scene, "tap", TapAt, mat);
        Make(scene, "dark", CandleAt, mat);
    }

    static void Make(Scene scene, string id, Vector2 at, Material mat)
    {
        var go = new GameObject("Small_" + id);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.AddComponent<SmallDaySpot>().Setup(id, at, mat);
    }

    // 말을 이어 감. 두부 장수는 이웃이 아니라서 이름과 얼굴을 따로 씀
    public static void Play(string id, System.Action done)
    {
        Chain(SmallDays.Talk(id, who => Data.story.Get(who).met), 0, () =>
        {
            SmallDays.See(Data.story, id);
            Data.NoteSmall(SmallDays.Diary(id));
            done?.Invoke();
            Data.SaveGame();
        });
    }

    static void Chain(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done(); return; }
        if (i == lines.Count - 1 && SmallDays.Today(Data.story, "dark", SummerScenes.Today)) lightsBack = true;
        string who = lines[i].Key;
        string name = who == null ? "" : who == "vendor" ? SmallDays.VendorName : VillagerDB.Get(who)?.name ?? "";
        Sprite face = who == null ? null : who == "vendor" ? PixelArt.Load("World/tofu_man") : RiteScenes.Face(who);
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
            people[i].enabled = here && (v == "vendor" || Data.story.Get(v).met);
            if (people[i].enabled) people[i].sprite = Look(who[i]);
        }
    }

    Vector2 Front => id == "dark" ? SmallDayScenes.HallSeat : id == "tofu" ? at + new Vector2(0f, -0.4f) : id == "tap" ? at + new Vector2(0f, -0.2f) : at;

    void Update()
    {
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
        if (far > (id == "dark" ? 1.1f : 1.4f)) { lastHint = null; return; }
        string hint = SmallDays.Hint(id, seen);
        if (hint != null && hint != lastHint) HUD.Toast(hint, 2.6f);
        lastHint = hint;
        if (Villager.InRange != null || (seen && id == "tap") || !AreaKit.PressedE()) return;   // 다 녹인 수도는 다시 물 마시는 곳
        if (seen) { After(); return; }
        if (id == "dark") SitDown(p);
        else SmallDayScenes.Play(id, id == "tap" ? (System.Action)(() => Sfx.Play("tap_water", 0.8f)) : null);
    }

    void After()
    {
        string v = id == "lane" ? "mayor" : null;
        HUD.Say(v != null ? VillagerDB.Get(v).name : "", new[] { SmallDays.After(id) }, v != null ? RiteScenes.Face(v) : null);
    }

    // 촛불 옆 빈자리에 앉음. 이야기가 끝나면 불이 들어오고 일어남
    void SitDown(PlayerAction p)
    {
        Vector3 stood = p.transform.position;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        Vector2 seat = SmallDayScenes.HallSeat;
        p.transform.position = new Vector3(seat.x, seat.y, stood.z);
        PlayerPixelAnimator.Sit(true);
        SmallDayScenes.Play(id, () =>
        {
            p.transform.position = stood;
            if (rb != null) rb.simulated = true;
            PlayerPixelAnimator.Sit(false);
        });
    }
}
