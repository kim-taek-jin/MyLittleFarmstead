using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 막차에서 내린 사람의 장면 (모두 마을). 규칙과 글은 LastBus.
//  말을 거는 자리는 VillageSpots의 정류장(busbench)과 빈집(houseA)을 그대로 씀: TryVillage, Hint
public class LastBusScenes : MonoBehaviour
{
    static LastBusScenes instance;
    public static bool Playing { get; private set; }         // 장면이 이어지는 동안 화면 표시와 단축키를 멈춤 (TitleScreen.Blocking)

    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    // 버스는 오른쪽에서 들어와 왼쪽으로 나감. 문은 정류장 쪽이라 화면에서는 버스에 가려짐: 버스가 떠나면 사람이 서 있음
    const float BusStop = 2.0f, BusFrom = 13.5f, BusTo = -13.5f, RoadY = -8.05f;
    static readonly Vector2 GetOff = new Vector2(1.35f, -7.2f), GreetAt = new Vector2(0.25f, -7.2f);
    static readonly Vector2 Porch = new Vector2(16.45f, 0.95f), GuideAt = new Vector2(17.35f, 0.75f), LaneAt = new Vector2(17.1f, -1.35f), CountAt = new Vector2(16.05f, -1.35f);
    static readonly Vector2 Firebox = new Vector2(14.55f, 0.95f), Chimney = new Vector2(18.15f, 4.1f), Yard = new Vector2(17.6f, -0.55f);
    static readonly Vector2[] HelperAt = { new Vector2(15.75f, -0.25f), new Vector2(15.15f, 1.0f), new Vector2(17.4f, 0.95f) };

    SpriteRenderer helper, fire, smoke, windows, bus, person, bag;
    NightGlow headlight, cabin;
    Image curtain;
    bool lit;                                                  // 장면 안에서 창에 불이 켜짐
    int heldHour;
    float heldMinute;

    public static void Create(Scene scene, Material mat)
    {
        Playing = false;
        if (scene.name != "Market" || !MarketMap.Active) return;
        var go = new GameObject("LastBus");
        SceneManager.MoveGameObjectToScene(go, scene);
        instance = go.AddComponent<LastBusScenes>();
        instance.Setup(mat);
    }

    void Setup(Material mat)
    {
        windows = AreaKit.SpriteAt(transform, "Windows", "housea_lit", AutumnScenes.HouseLitAt, -40, mat);
        NightGlow.Add(windows.gameObject, windows, "housea_lit", new Vector2(0f, 0.3f), 3.0f, 0.75f, NightLight.WindowColor, 0f);
        smoke = AreaKit.SpriteAt(transform, "Smoke", "house_smoke_0", Chimney, 20, mat);
        fire = AreaKit.SpriteAt(transform, "Fire", "agungi_fire", Firebox, 5, mat);
        NightGlow.Add(fire.gameObject, fire, "fire", new Vector2(0f, 0.3f), 1.6f, 0.9f, NightLight.FireColor, 0.08f);
        bus = AreaKit.SpriteAt(transform, "Bus", "last_bus", new Vector2(BusFrom, RoadY), 15, mat);
        headlight = Lamp("Headlight", new Vector2(-3.4f, -0.45f), 2.6f, 1.0f, NightLight.LampColor);
        cabin = Lamp("Cabin", new Vector2(0.2f, 0.35f), 2.4f, 0.7f, NightLight.WindowColor);
        helper = Person("Helper", mat);
        person = Person("Newcomer", mat);
        bag = AreaKit.SpriteAt(transform, "Bag", "newcomer_bag", GetOff, 11, mat);
        bus.enabled = person.enabled = bag.enabled = false;
        Refresh();
    }

    NightGlow Lamp(string name, Vector2 off, float radius, float intensity, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bus.transform, false);
        go.transform.localPosition = new Vector3(off.x / bus.transform.localScale.x, off.y / bus.transform.localScale.y, 0f);
        NightGlow g = NightGlow.Add(go, null, null, Vector2.zero, radius, intensity, color, 0f);
        g.enabled = false;
        return g;
    }

    SpriteRenderer Person(string name, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = 10;
        sr.enabled = false;
        return sr;
    }

    static void Put(SpriteRenderer sr, Vector2 at) { sr.transform.position = new Vector3(at.x, at.y, 0f); sr.enabled = true; }
    static Sprite Newcomer(int stage) => PixelArt.Load("World/newcomer_" + stage);
    static Sprite NewFace => Newcomer(LastBus.Stage(Story, Today));

    void Refresh()
    {
        if (Data == null) return;
        StoryState s = Story;
        windows.enabled = lit || LastBus.HouseLit(s, Hour);
        smoke.enabled = LastBus.Smoke(s, Today, Hour);
        fire.enabled = LastBus.Today(s, Today) || LastBus.Done(s);       // 아궁이는 막차 소식이 온 날부터 늘 거기 있음
        if (fire.enabled) AreaKit.SetSprite(fire, smoke.enabled ? "agungi_fire" : "agungi", Firebox);
        if (Playing) return;
        string who = LastBus.Helper(s, Today, Hour);
        helper.enabled = false;
        if (who != null && s.Get(who).met) { helper.sprite = RiteScenes.Face(who); Put(helper, HelperAt[s.bus.prep]); }
        person.enabled = false;
        if (LastBus.Outside(s, Today, Hour)) { person.sprite = NewFace; Put(person, Yard); }
    }

    void Update()
    {
        if (Data == null) return;
        if (smoke.enabled) AreaKit.SetSprite(smoke, "house_smoke_" + Mathf.FloorToInt(Time.time * 2.5f) % 3, Chimney);
        if (Playing && GameTimeManager.instance != null) GameTimeManager.instance.SetTime(GameTimeManager.instance.day, heldHour, heldMinute);   // 이야기하는 사이에 밤이 끝나지 않게
        if (Time.frameCount % 10 == 0) Refresh();
    }

    void OnDestroy() { if (instance == this) { instance = null; Playing = false; } }

    // ---------------------------------------------------------------- VillageSpots가 먼저 물어봄
    public static string VillageHint(string spot) => Data == null ? null : LastBus.Hint(Story, spot, Today, Hour);

    public static bool TryVillage(string spot)
    {
        if (Data == null || instance == null || Playing) return false;
        if (spot == "busbench" && LastBus.BusNow(Story, Today, Hour)) { instance.StartCoroutine(instance.Arrive()); return true; }
        if (spot != "houseA") return false;
        if (LastBus.PrepNow(Story, Today, Hour)) { instance.Prepare(); return true; }
        if (LastBus.Today(Story, Today)) { HUD.Toast(LastBus.Hint(Story, spot, Today, Hour), 3f); return true; }
        if (!LastBus.Outside(Story, Today, Hour)) return false;
        HUD.Say(LastBus.NewName, new[] { LastBus.Hello(Story, Today) }, NewFace);
        return true;
    }

    void Prepare()
    {
        if (!Data.UseEnergy(2f)) return;
        int step = Story.bus.prep;
        Sfx.Play(step == 0 ? "swish" : step == 1 ? "hit" : "plant", 0.7f);
        PlayerPixelAnimator.PlayAction("harvest", LastBusSpotAt);
        Talk(LastBus.PrepLines(step), 0, () =>
        {
            LastBus.Prep(Story);
            Refresh();
            Data.SaveGame();
            HUD.Toast(LastBus.Hint(Story, "houseA", Today, Hour), 3f);
        });
    }
    static Vector2 LastBusSpotAt => MarketMap.Anchor("houseA", new Vector2(16.6f, -0.55f));

    static void Talk(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done(); return; }
        string who = lines[i].Key;
        HUD.Say(who != null ? VillagerDB.Get(who).name : "", new[] { lines[i].Value }, who != null ? RiteScenes.Face(who) : null, () => Talk(lines, i + 1, done));
    }

    // ---------------------------------------------------------------- 저녁: 말과 움직임을 차례로
    IEnumerator Say(params string[] lines) => Speak("", null, lines);
    IEnumerator New(params string[] lines) => Speak(LastBus.NewName, Newcomer(0), lines);
    static IEnumerator Speak(string name, Sprite face, string[] lines)
    {
        bool closed = false;
        HUD.Say(name, lines, face, () => closed = true);
        while (!closed) yield return null;
        yield return null;
    }

    static IEnumerator Choose(string question, string[] ids, System.Func<string, string> text, System.Action<string> pick)
    {
        bool chosen = false;
        ChoiceMenu.Show(question, System.Array.ConvertAll(ids, id => text(id)), i => { pick(ids[Mathf.Clamp(i, 0, ids.Length - 1)]); chosen = true; });
        while (!chosen) yield return null;
        yield return null;
    }

    IEnumerator Fade(bool dark)
    {
        if (curtain == null)
        {
            RectTransform canvas = ScreenUI.Canvas("LastBusCurtain", 505);
            canvas.SetParent(transform, false);
            RectTransform r = ScreenUI.Rect("Black", canvas, Color.black);
            ScreenUI.Stretch(r);
            curtain = r.GetComponent<Image>();
        }
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float a = Mathf.Round(t / 0.7f * 4f) / 4f;            // 네 단계 (오프닝과 같게)
            curtain.color = new Color(0f, 0f, 0f, dark ? a : 1f - a);
            yield return null;
        }
        curtain.color = new Color(0f, 0f, 0f, dark ? 1f : 0f);
    }

    void PlaceBus(float x)
    {
        float bounce = Mathf.FloorToInt(Time.time * 9f) % 2 == 0 ? 0f : 1f / 32f;      // 털털거리는 헌 버스
        AreaKit.SetSprite(bus, "last_bus", new Vector2(Mathf.Round(x * 32f) / 32f, RoadY + bounce));
    }

    IEnumerator Drive(float from, float to, float seconds, bool arriving)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            PlaceBus(Mathf.Lerp(from, to, arriving ? 1f - (1f - k) * (1f - k) : k * k));   // 천천히 서고 천천히 떠남
            yield return null;
        }
        PlaceBus(to);
    }

    void ShowBus(bool on) { bus.enabled = headlight.enabled = cabin.enabled = on; }

    static void Move(PlayerAction p, Vector2 to) => p.transform.position = new Vector3(to.x, to.y, p.transform.position.z);

    IEnumerator Arrive()
    {
        PlayerAction p = PlayerAction.instance;
        GameTimeManager time = GameTimeManager.instance;
        if (p == null || time == null) yield break;
        heldHour = time.hour; heldMinute = time.minute;
        Playing = true;
        helper.enabled = false;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        Vector2 bench = MarketMap.Anchor("busbench", new Vector2(-1.6f, -7.35f));
        Move(p, bench + new Vector2(0f, 0.8f));
        PlayerPixelAnimator.Sit(true);

        if (Story.bus.prep < LastBus.Steps) yield return Say(LastBus.NotReady);
        yield return Say(LastBus.Waiting);
        PlaceBus(BusFrom);
        ShowBus(true);
        Sfx.Play("bus_come", 0.9f);
        yield return Drive(BusFrom, BusStop, 3.6f, true);
        yield return new WaitForSeconds(0.5f);
        Sfx.Play("bus_door", 0.8f);
        person.sprite = Newcomer(0);
        Put(person, GetOff);
        AreaKit.SetSprite(bag, "newcomer_bag", GetOff + new Vector2(0.55f, -0.5f));
        bag.enabled = true;
        yield return new WaitForSeconds(1.6f);
        Sfx.Play("bus_go", 0.8f);
        yield return Drive(BusStop, BusTo, 3.4f, false);
        ShowBus(false);
        yield return new WaitForSeconds(0.8f);

        yield return Say(LastBus.GotOff);
        PlayerPixelAnimator.Sit(false);
        Move(p, GreetAt);
        yield return Choose(LastBus.Ask, LastBus.Words, LastBus.WordText, id => Story.bus.said = id);
        if (Story.bus.said == "bag") AreaKit.SetSprite(bag, "newcomer_bag", GreetAt + new Vector2(0.4f, -0.5f));
        yield return New(LastBus.Meeting(Story).ToArray());

        yield return Fade(true);
        Move(p, GuideAt);
        Put(person, Porch);
        AreaKit.SetSprite(bag, "newcomer_bag", Porch + new Vector2(-0.6f, -0.5f));
        yield return new WaitForSeconds(0.6f);                 // 카메라가 따라올 틈
        yield return Fade(false);
        yield return Say(LastBus.Door);
        yield return New(LastBus.Warm);
        yield return Choose(LastBus.AnswerAsk, LastBus.Answers, LastBus.AnswerText, id => Story.bus.answer = id);
        if (Story.bus.answer == "same") yield return New(LastBus.AnswerReply("same"));
        else if (Story.bus.answer == "village") yield return New(LastBus.AnswerReply("village"));
        else yield return Say(LastBus.AnswerReply("smile"));
        yield return Say(LastBus.Floor);
        yield return New(LastBus.Night);
        Sfx.Play("door_slide", 0.7f);
        person.enabled = bag.enabled = false;
        yield return new WaitForSeconds(1.2f);
        lit = true;
        Refresh();
        yield return new WaitForSeconds(0.8f);
        yield return Say(LastBus.Lit);

        yield return Fade(true);
        Move(p, LaneAt);
        helper.sprite = RiteScenes.Face("mayor");
        Put(helper, CountAt);
        yield return new WaitForSeconds(0.4f);
        yield return Fade(false);
        yield return Speak(VillagerDB.Get("mayor").name, RiteScenes.Face("mayor"), LastBus.Counting);

        yield return Fade(true);
        helper.enabled = false;
        LastBus.Finish(Story, Today);
        lit = false;                                            // 이제부터는 LastBus.HouseLit이 켬
        if (rb != null) rb.simulated = true;
        Data.NoteTalk();
        Data.NoteRite(LastBus.Diary);
        Data.ChangeHeart(5f, null);
        Data.UpdateAllUI();
        Data.SaveGame();
        Opening.Play(LastBus.Panels, () => Credits.Show(LastBus.Credits(Story), () =>
        {
            Playing = false;
            Refresh();
            if (curtain != null) curtain.color = Color.clear;
            HUD.Toast(LastBus.Heart, 3f);
            Album.Report("rite", "bus2");
        }));
    }
}
