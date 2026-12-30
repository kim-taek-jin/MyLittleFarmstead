using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// F-4b: 두 번째 겨울의 장면들 (모두 농장). 규칙은 SecondWinter, 글은 SecondWinterText, 그림은 Tools/pixelart/secondwinter.py.
//  - 골목의 눈사람 (첫눈 날 미나와), 마당의 팥죽 솥과 상, 평상 위의 한 그릇, 남쪽 논의 달집
public static class SecondWinterScenes
{
    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static SecondWinterState W => Data.story.second;
    static int Today => SummerScenes.Today;
    static string T(string key) => SecondWinterText.T(key);
    static string Name(string id) => VillagerDB.Get(id)?.name ?? id;
    static Sprite Face(string id) => RiteScenes.Face(id);

    public static readonly Vector2 SnowAt = new Vector2(-1.0f, -3.6f);     // 앞 담장 밖, 길가
    public static readonly Vector2 PotAt = new Vector2(5.1f, -1.6f);       // 마당 가운데
    public static readonly Vector2 TableAt = new Vector2(3.2f, -1.8f);
    public static readonly Vector2 BowlAt = new Vector2(-1.45f, -1.5f);     // 마당 평상 위

    // 팥죽 준비를 거들러 온 이웃들 (팥 고르면 할머니, 체에 내리면 동수, 새알심이면 미나). 내가 멀리 가면 돌아감
    public static bool Helping;
    public static readonly string[] Helpers = { "rosa", "theo", "mina" };
    public static bool HelperHere(string id) { int i = System.Array.IndexOf(Helpers, id); return Helping && i >= 0 && W.prep > i; }

    public static void Create(Scene scene, Material mat)
    {
        Helping = false;
        if (scene.name != "Farm" || !FarmMap.Active) return;
        Make(scene, "Second_Snow", SecondWinterSpot.Kind.Snow, SnowAt, mat);
        Make(scene, "Second_Pot", SecondWinterSpot.Kind.Pot, PotAt, mat);
        Make(scene, "Second_Bowl", SecondWinterSpot.Kind.Bowl, BowlAt, mat);
        Make(scene, "Second_Daljip", SecondWinterSpot.Kind.Daljip, RiteScenes.DaljipAt, mat);
    }

    static void Make(Scene scene, string name, SecondWinterSpot.Kind kind, Vector2 at, Material mat)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.AddComponent<SecondWinterSpot>().Setup(kind, at, mat);
    }

    // 말을 이어 감 (이웃 id, 글). id가 null이면 이름 없는 설명
    static void Chain(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done?.Invoke(); return; }
        string id = lines[i].Key;
        HUD.Say(id != null ? Name(id) : "", new[] { lines[i].Value }, id != null ? Face(id) : null, () => Chain(lines, i + 1, done));
    }

    static KeyValuePair<string, string> L(string id, string key) => new KeyValuePair<string, string>(id, T(key));

    static void Choose(string title, string prefix, string[] ids, System.Action<string> done)
    {
        var options = new string[ids.Length];
        for (int i = 0; i < ids.Length; i++) options[i] = T(prefix + ids[i]);
        ChoiceMenu.Show(title, options, i => done(ids[Mathf.Clamp(i, 0, ids.Length - 1)]));
    }

    // ---------------------------------------------------------------- 첫눈
    public static void SnowTalk()
    {
        var lines = new List<KeyValuePair<string, string>> { L("mina", "s_mina") };
        if (SecondWinter.Dyed(Story)) { lines.Add(L(null, "s_nail")); lines.Add(L("mina", "s_left")); lines.Add(L(null, "w_" + Story.summer.dyeWish)); }
        else { lines.Add(L("mina", "s_plain")); lines.Add(L(null, "s_half")); }
        lines.Add(L("mina", "s_go"));
        Chain(lines, 0, () => { W.snowTalked = true; Data.NoteTalk(); });
    }

    public static void FinishSnowman() => HUD.Say(Name("mina"), new[] { T("s_name") }, Face("mina"), () =>
    {
        Album.Report("rite", "snow2");
        SummerScenes.PassTime(60);
        Data.NoteRite(T("s_diary"));
        Data.ChangeHeart(3f, T("s_heart"));
        ColorWave.Request(false);
        Data.SaveGame();
    });

    // ---------------------------------------------------------------- 동지
    public static void Remember() => Choose(SecondWinter.MemoryAsk(Story), "m_", SecondWinter.Memories, id =>
    {
        W.memory = id;
        Data.NoteRite(T("d_" + id));
        HUD.Say(Name("rosa"), new[] { T("m_after") }, Face("rosa"));
    });

    public static void Serve()
    {
        var lines = new List<KeyValuePair<string, string>>();
        if (W.prep < SecondWinter.PrepSteps) lines.Add(L(null, "v_help"));
        foreach (string id in new[] { "mina", "mayor", "theo", "myeong", "hangyeol", "rosa" }) if (Story.Get(id).met) lines.Add(L(id, "v_" + id));
        lines.Add(L("rosa", "v_extra"));
        Sfx.Play("water", 0.5f);
        Chain(lines, 0, () =>
        {
            W.dongjiDone = true;
            Album.Report("rite", "dongji2");
            SummerScenes.PassTime(60);
            Data.hunger = Data.maxHunger;
            Data.NoteMeal();
            Data.NoteTalk();
            Data.NoteRite(T("v_diary"));
            Data.ChangeHeart(5f, T("v_heart"));
            Data.UpdateAllUI();
            ColorWave.Request(true);
            HUD.Announce("<size=40>" + T("v_title") + "</size>\n\n" + T("v_card"), 7f);
            Data.SaveGame();
        });
    }

    // ---------------------------------------------------------------- 정월대보름
    // 대보름 낮: 미나와 부럼 (RiteScenes.TryTalk가 먼저 물어봄)
    public static bool TryTalk(VillagerDef def)
    {
        if (def.id != "mina" || !SecondWinter.BureomTime(Story, Today, SummerScenes.Hour)) return false;
        HUD.Say(def.name, new[] { T("n1"), T("n2") }, Face("mina"), () =>
        {
            W.bureom = true;
            Sfx.Play("bureom_crack");
            Data.NoteTalk();
            Data.ChangeHeart(1f, T("n_heart"));
        });
        return true;
    }

    public static void Ceremony(SecondWinterSpot daljip)
    {
        if (W.jwibul) { Moonrise(daljip); return; }
        HUD.Say(Name("mina"), new[] { T("g1") }, Face("mina"), () => daljip.StartCoroutine(RiteSpot.Jwibul(daljip.at, () => { W.jwibul = true; Moonrise(daljip); })));
    }

    // 작년에 받은 횃불을 올해는 미나에게 건넴 (미나와 동수 아저씨를 모르면 내가 붙임)
    static void Moonrise(SecondWinterSpot daljip)
    {
        bool pass = Story.Get("mina").met && Story.Get("theo").met;
        MoonNight.Begin(daljip.at, new MoonNight.Script
        {
            second = true,
            moonLine = T("g2"),
            onMoon = Say,
            minaLights = pass,
            torchPrompt = T(pass ? "t_pass" : "t_light"),
            handOver = new[] { T("t_mina1"), T("t_mina2") },
            lit = () => W.lit = true,
            onLit = LastYear,
            onBurn = Burn,
            onWish = Wish,
            colorCaption = T("view"),
            onColor = () => MoonNight.Speak("mayor", T("e_mayor")),
            finish = Finish,
        }, daljip.Refresh);
    }

    static IEnumerator Pick(string ask, string prefix, string[] ids, System.Action<string> picked) =>
        MoonNight.Choose(T(ask), System.Array.ConvertAll(ids, id => T(prefix + id)), i => picked(ids[i]));

    static IEnumerator Say()
    {
        yield return Pick("g_ask", "g_", SecondWinter.Shouts, id => W.said = id);
        yield return MoonNight.Speak(null, T("ga_" + W.said));
    }

    static IEnumerator LastYear()
    {
        yield return MoonNight.Speak("rosa", SecondWinter.LastWish(Story));
        string mine = SecondWinter.LastWishAnswer(Story);
        if (mine != null) yield return MoonNight.Speak(null, mine);
    }

    static IEnumerator Burn()
    {
        yield return Pick("b_ask", "b_", SecondWinter.Burns, id => W.burned = id);
        if (W.burned != "nothing") yield return MoonNight.Throw("burn_" + W.burned);
        yield return MoonNight.Speak(null, T("ba_" + W.burned));
    }

    static IEnumerator Wish()
    {
        yield return Pick("y_ask", "y_", SecondWinter.Wishes, id => W.wishFor = id);
        yield return MoonNight.Speak(W.wishFor == "phone" ? "theo" : W.wishFor == "summer" ? "mina" : "rosa", T("ya_" + W.wishFor));
        yield return MoonNight.Rise();
    }

    static void Finish()
    {
        SecondWinter.Finish(W, Today);
        Album.Report("rite", "moon2");
        Data.NoteTalk();
        Data.NoteRite(SecondWinterText.T("e_diary", T("y_" + W.wishFor)));
        Data.ChangeHeart(6f, T("e_heart"));
        Data.SaveGame();
        HUD.Toast(RiteScenes.StayHint, 5f);
    }
}

// 두 번째 겨울의 자리 하나
public class SecondWinterSpot : MonoBehaviour
{
    public enum Kind { Snow, Pot, Bowl, Daljip }
    public Vector2 at;
    Kind kind;
    SpriteRenderer view, table;
    BoxCollider2D feet, tableFeet;
    NightGlow glow;
    string lastHint;
    readonly List<SpriteRenderer> crowd = new List<SpriteRenderer>();

    static DataManager Data => DataManager.instance;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;
    static bool Helped => RiteScenes.Helped;
    static string T(string key) => SecondWinterText.T(key);
    static string T(string key, object arg) => SecondWinterText.T(key, arg);

    // SummerScenes.Crowd 순서: 할머니, 동수, 미나, 명숙, 이장님, 한결
    static readonly Vector2[] PotCrowd = { new Vector2(0.95f, 0.2f), new Vector2(-3.4f, 0.35f), new Vector2(-2.6f, 0.5f), new Vector2(-1.7f, 0.55f), new Vector2(-0.7f, 0.85f), new Vector2(0.3f, 0.9f) };
    static readonly Vector2[] FireCrowd = { new Vector2(-1.5f, -0.2f), new Vector2(1.5f, -0.1f), new Vector2(0.95f, -0.95f), new Vector2(2.3f, -0.45f), new Vector2(-0.9f, -0.95f), new Vector2(-2.3f, -0.55f) };

    // 준비할 때 서는 자리: 할머니, 동수, 미나 (Helpers 순서)
    static readonly Vector2[] PotHelp = { new Vector2(0.95f, 0.2f), new Vector2(-1.0f, 0.35f), new Vector2(-1.75f, 0.1f) };

    public void Setup(Kind k, Vector2 pos, Material mat)
    {
        kind = k; at = pos;
        view = AreaKit.SpriteAt(transform, "Art", null, at, 6, mat);
        if (kind != Kind.Bowl) feet = Feet(Vector2.zero, kind == Kind.Snow ? new Vector2(0.7f, 0.3f) : kind == Kind.Pot ? new Vector2(1.0f, 0.3f) : new Vector2(1.2f, 0.4f));
        if (kind == Kind.Pot)
        {
            Vector2 off = SecondWinterScenes.TableAt - at;
            table = AreaKit.SpriteAt(transform, "Table", "dongji_table", SecondWinterScenes.TableAt, 6, mat);
            tableFeet = Feet(off, new Vector2(1.8f, 0.4f));
        }
        if (kind == Kind.Daljip) glow = NightGlow.Add(gameObject, view, "fire", new Vector2(0f, 1.1f), 4.2f, 1.25f, NightLight.FireColor, 0.10f);
        Vector2[] spots = kind == Kind.Pot ? PotCrowd : kind == Kind.Daljip ? FireCrowd : kind == Kind.Snow ? new[] { new Vector2(-1.1f, 0.05f) } : new Vector2[0];
        foreach (Vector2 off in spots)
        {
            var go = new GameObject("Crowd_" + crowd.Count);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
            go.transform.position = new Vector3(at.x + off.x, at.y + off.y + 0.45f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = kind == Kind.Pot ? 5 : 10;              // 솥과 상 뒤에 섬
            sr.enabled = false;
            crowd.Add(sr);
        }
        Refresh();
    }

    BoxCollider2D Feet(Vector2 off, Vector2 size)
    {
        BoxCollider2D b = gameObject.AddComponent<BoxCollider2D>();
        b.size = size;
        b.offset = off + new Vector2(0f, size.y * 0.5f);
        return b;
    }

    public void Refresh()
    {
        if (Data == null) return;
        StoryState s = Data.story;
        string key = kind == Kind.Snow ? SecondWinter.Snowman(s)
                   : kind == Kind.Pot ? (SecondWinter.PotOut(s, Today) ? "rite_pot" : null)
                   : kind == Kind.Bowl ? SecondWinter.ExtraBowl(s, Today)
                   : SecondWinter.Daljip(s, Today, Hour, Helped, 0);
        if (kind == Kind.Daljip) MoonNight.Draw(view, glow, key, at, Hour); else JangSpots.SetArt(view, key, at);
        if (feet != null) feet.enabled = key != null;
        bool here = kind == Kind.Snow ? SecondWinter.SnowNow(s, Today, Hour) : kind == Kind.Pot ? SecondWinter.ServeNow(s, Today, Hour) : kind == Kind.Daljip && (RiteScenes.Raising || SecondWinter.Gathering(s, Today, Hour, Helped) || SecondWinter.ByTheFire(s, Today, Hour));
        if (table != null) table.enabled = tableFeet.enabled = here;
        if (kind == Kind.Pot && SecondWinterScenes.Helping && !RiteScenes.Talking && (here || !RiteScenes.Near(at))) SecondWinterScenes.Helping = false;
        for (int i = 0; i < crowd.Count; i++)
        {
            string id = kind == Kind.Snow ? "mina" : SummerScenes.Crowd[i];
            int help = kind == Kind.Pot && !here && SecondWinterScenes.HelperHere(id) ? System.Array.IndexOf(SecondWinterScenes.Helpers, id) : -1;
            if (kind == Kind.Pot)
            {
                Vector2 off = help >= 0 ? PotHelp[help] : PotCrowd[i];
                crowd[i].transform.position = new Vector3(at.x + off.x, at.y + off.y + 0.45f, 0f);
            }
            crowd[i].enabled = (here || help >= 0) && s.Get(id).met;
            if (crowd[i].enabled) crowd[i].sprite = RiteScenes.Face(id);
        }
    }

    string Wood => $"{Data.story.second.wood}/{Rites.WoodNeeded(Helped)}";

    // 지금 할 수 있는 일의 안내 (없으면 null)
    string Hint()
    {
        StoryState s = Data.story;
        SecondWinterState w = s.second;
        switch (kind)
        {
            case Kind.Snow: return !SecondWinter.SnowNow(s, Today, Hour) ? null : !w.snowTalked ? T("h_snow") : T("h_roll") + $" ({w.rolled}/{SecondWinter.Rolls})";
            case Kind.Pot:
                if (!SecondWinter.PotOut(s, Today)) return null;
                if (SecondWinter.ServeNow(s, Today, Hour)) return T("h_serve");
                return SecondWinter.CanPrep(s, Today, Hour) ? T("h_pot" + w.prep) : T("h_ready", SecondWinter.DateOf(s, SecondWinter.DongjiDay));
            case Kind.Daljip:
                if (!SecondWinter.MoonOpen(s, Today)) return null;
                if (!SecondWinter.Built(s, Helped)) return T("h_build", Wood);
                return SecondWinter.Night(s, Today, Hour) ? T("h_night") : T("h_wait", Mathf.Max(Today, SecondWinter.DateOf(s, SecondWinter.MoonDay)));
            default: return null;
        }
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % (kind == Kind.Daljip && Data.story.second.lit ? 4 : 10) == 0) Refresh();
        if (!SecondWinter.On(Data.story)) return;
        PlayerAction p = PlayerAction.instance;
        if (p == null || HUD.DialogueOpen || HUD.AnnouncementOpen || ChoiceMenu.Open) return;
        float reach = kind == Kind.Bowl ? 1.2f : kind == Kind.Pot ? 1.4f : 1.6f;
        if (Vector2.Distance(p.transform.position, at + new Vector2(0f, kind == Kind.Bowl ? -0.3f : kind == Kind.Daljip ? -0.2f : 0.2f)) > reach) { lastHint = null; return; }
        string hint = Hint();
        if (hint != null && hint != lastHint) HUD.Toast(hint, 2.6f);
        lastHint = hint;
        if (Villager.InRange != null || !AreaKit.PressedE()) return;
        Use();
        Refresh();
    }

    void Use()
    {
        StoryState s = Data.story;
        SecondWinterState w = s.second;
        switch (kind)
        {
            case Kind.Snow:
                if (!SecondWinter.SnowNow(s, Today, Hour)) { if (SecondWinter.Snowman(s) != null) HUD.Toast(T("s_look"), 3f); return; }
                if (!w.snowTalked) { SecondWinterScenes.SnowTalk(); return; }
                if (!Data.UseEnergy(2f)) return;
                bool made = SecondWinter.Roll(w);
                Sfx.Play("plant");
                PlayerPixelAnimator.PlayAction("harvest", at);
                HUD.Toast(T("roll" + w.rolled) + $"  ({w.rolled}/{SecondWinter.Rolls})", 2.5f);
                if (made) SecondWinterScenes.FinishSnowman();
                return;
            case Kind.Pot:
                if (SecondWinter.ServeNow(s, Today, Hour)) { SecondWinterScenes.Serve(); return; }
                if (!SecondWinter.CanPrep(s, Today, Hour)) return;
                if (!Data.UseEnergy(2f)) return;
                bool ready = SecondWinter.Prep(w);
                SecondWinterScenes.Helping = true;
                Refresh();
                Sfx.Play(w.prep == 2 ? "water" : "plant", 0.6f);
                PlayerPixelAnimator.PlayAction("harvest", at);
                string who = w.prep == 1 ? "rosa" : w.prep == 2 ? "theo" : "mina";
                HUD.Say(VillagerDB.Get(who).name, new[] { T("p" + w.prep) }, RiteScenes.Face(who), ready ? (System.Action)SecondWinterScenes.Remember : null);
                return;
            case Kind.Bowl:
                string bowl = SecondWinter.ExtraBowl(s, Today);
                if (bowl != null) HUD.Toast(T(bowl == "extra_bowl" ? "bowl_full" : "bowl_empty"), 3.5f);
                return;
            case Kind.Daljip:
                if (SecondWinter.CanBuild(s, Today, Helped))
                {
                    int have = Data.GetCount("Wood");
                    if (have <= 0) { HUD.Toast(T("no_wood", Wood), 3f); return; }
                    int n = SecondWinter.AddWood(w, have, Helped);
                    Data.RemoveItem("Wood", n);
                    PlayerPixelAnimator.PlayAction("harvest", at);
                    ActionFX.Dust(at);
                    if (!SecondWinter.Built(s, Helped)) { HUD.Toast(T("stack", Wood), 2.5f); return; }
                    RiteScenes.Raising = true;
                    Refresh();
                    Data.NotePumasi();
                    HUD.Say(VillagerDB.Get("mayor").name, new[] { T("built1"), T("built2") }, RiteScenes.Face("mayor"));
                    return;
                }
                if (SecondWinter.Gathering(s, Today, Hour, Helped)) { SecondWinterScenes.Ceremony(this); return; }
                if (SecondWinter.ByTheFire(s, Today, Hour)) RiteScenes.ByTheFire(true);
                else if (w.moonDone) HUD.Toast(T("h_ash"), 2.5f);
                else if (SecondWinter.MoonOpen(s, Today)) HUD.Toast(Hint(), 3f);
                return;
        }
    }
}
