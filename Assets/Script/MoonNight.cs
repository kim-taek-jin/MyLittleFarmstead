using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 달집의 밤: 대보름 밤 장면을 처음부터 끝까지 이어 보여 줌 (두 겨울이 같이 씀)
//  달맞이 (달이 산 위로) → 횃불 → 내가 [E]로 불을 붙임 → 하나를 태움 → 소원지가 올라감 → 불빛에서 색이 번짐
//  글과 고르기, 저장할 것은 RiteScenes / SecondWinterScenes가 정하고, 여기서는 보여 주기만 함.
//  그림: Tools/pixelart/moonhouse.py의 night_images()
public class MoonNight : MonoBehaviour
{
    public static bool Playing { get; private set; }          // 이어지는 동안 화면 표시와 단축키를 멈춤 (TitleScreen.Blocking)
    public static bool WaitingForE { get; private set; }
    public static string Cue { get; private set; }            // 지금 장면 이름 (자동 점검이 처음 한 번씩 찍음)

    public enum Fire { None, Catch, Full, Low }
    static Fire stage;
    static MoonNight instance;

    // 한 해의 대보름 밤에 채워 넣을 것
    public class Script
    {
        public bool second;
        public System.Func<IEnumerator> onMoon, onLit, onBurn, onWish, onColor;    // 이야기와 고르기 (Speak, Choose를 yield)
        public string moonLine, moonWho;                      // 달이 오르는 동안의 첫마디
        public string torchPrompt, colorCaption;
        public System.Action lit, finish;                     // 저장할 것
        public bool minaLights;                               // 두 번째 겨울: 횃불을 미나에게 건넴
        public string[] handOver;
    }

    // 달집 그림: 장면 중에는 단계대로, 그 뒤에는 밤 열 시부터 잦아듦
    public static string FireKey(int hour)
    {
        int f = Mathf.FloorToInt(Time.unscaledTime * 9f);
        Fire s = Playing ? stage : hour >= 22 ? Fire.Low : Fire.Full;
        return s == Fire.None ? "daljip_built" : s == Fire.Catch ? "moonfire_catch_" + f % 4 : s == Fire.Low ? "moonfire_low_" + f % 4 : "moonfire_" + f % 8;
    }

    // 달집 자리에 그림을 놓음 (불 그림은 발치가 두 점 더 아래)
    public static void Draw(SpriteRenderer view, NightGlow glow, string key, Vector2 at, int hour)
    {
        if (key != null && key.StartsWith("daljip_fire")) key = FireKey(hour);
        bool burning = key != null && key.StartsWith("moonfire");
        JangSpots.SetArt(view, key, burning ? at + new Vector2(0f, -2f / 32f) : at);
        if (glow != null) glow.radius = !burning ? 0f : key.Contains("catch") ? 1.9f : key.Contains("low") ? 3.0f : 4.4f + (instance != null ? instance.flare * 2.2f : 0f);
    }

    static DataManager Data => DataManager.instance;

    Script script;
    Vector2 at;
    System.Action refresh;
    float flare;                                              // 무언가 들어가 불길이 커진 순간 (1 → 0)
    int heldHour;
    float heldMinute;
    PlayerAction player;
    Rigidbody2D body;

    RectTransform canvas, panel, moon;
    Image black, front, colorA, colorB, bigFire;
    TextMeshProUGUI prompt, caption;
    SpriteRenderer torch, thing;
    float rise = -1f;                                         // 달이 오른 정도 (0..1). 음수면 멈춤

    // 384x216 그림 안의 자리 (moonhouse.py와 같아야 함)
    const float PicW = 384f, PicH = 216f, MoonX = 150f, MoonFrom = 178f, MoonTo = 60f, NightX = 214f, FireFoot = 176f;

    static readonly Vector2 Mine = new Vector2(0f, -1.35f), Mayor = new Vector2(-0.9f, -0.95f), Mina = new Vector2(0.95f, -0.95f), Hand = new Vector2(0.34f, 0.62f);

    public static void Begin(Vector2 at, Script script, System.Action refresh)
    {
        if (Playing || PlayerAction.instance == null || GameTimeManager.instance == null) return;
        var go = new GameObject("[MoonNight]");
        instance = go.AddComponent<MoonNight>();
        instance.at = at; instance.script = script; instance.refresh = refresh;
        instance.StartCoroutine(instance.Run());
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        if (instance != this) return;
        instance = null;
        Playing = WaitingForE = false;
        Cue = null;
        CameraFollow.Focus = null;
        ColorWave.Release();
    }

    void Update()
    {
        if (GameTimeManager.instance != null) GameTimeManager.instance.SetTime(GameTimeManager.instance.day, heldHour, heldMinute);   // 이야기하는 사이에 밤이 끝나지 않게
        if (Time.frameCount % 3 == 0) refresh?.Invoke();
        flare = Mathf.Max(0f, flare - Time.deltaTime * 0.6f);
        int f = Mathf.FloorToInt(Time.unscaledTime * 9f);
        if (torch != null && torch.enabled) torch.sprite = PixelArt.Load("World/torch_" + f % 2);
        if (bigFire != null && bigFire.enabled) bigFire.sprite = PixelArt.Load("World/moonfire_" + f % 8);
        if (rise >= 0f && panel != null)
        {
            rise = Mathf.Min(1f, rise + Time.deltaTime / 7f);
            float k = 1f - (1f - rise) * (1f - rise);
            Place(moon, MoonX - 72f, Mathf.Round(Mathf.Lerp(MoonFrom, MoonTo, k)) - 72f, 144f, 144f);
            front.color = new Color(1f, 1f, 1f, Mathf.Round(Mathf.Clamp01((rise - 0.35f) / 0.4f) * 4f) / 4f);     // 달빛이 네 단계로 논에 닿음
        }
    }

    // ---------------------------------------------------------------- 차례
    IEnumerator Run()
    {
        player = PlayerAction.instance;
        body = player.GetComponent<Rigidbody2D>();
        heldHour = GameTimeManager.instance.hour; heldMinute = GameTimeManager.instance.minute;
        stage = Fire.None;
        Playing = true;
        if (body != null) { body.linearVelocity = Vector2.zero; body.simulated = false; }
        Build();

        // 달맞이
        yield return Fade(true);
        player.transform.position = new Vector3(at.x + Mine.x, at.y + Mine.y, player.transform.position.z);
        PlayerPixelAnimator.LookAt(at);
        CameraFollow.Focus = at + new Vector2(0f, 1.6f);
        panel.gameObject.SetActive(true);
        rise = 0f;
        yield return Fade(false);
        yield return new WaitForSeconds(1.8f);
        yield return Speak(script.moonWho, script.moonLine);
        while (rise < 1f) yield return null;
        Cue = "moon";
        yield return new WaitForSeconds(0.9f);
        yield return script.onMoon();

        // 횃불
        yield return Fade(true);
        panel.gameObject.SetActive(false);
        rise = -1f;
        yield return Fade(false);
        Vector2 mine = at + Mine + Hand;
        torch.enabled = true;
        if (!script.minaLights) yield return Fly(torch, at + Mayor + Hand, mine, 0.7f, 0.25f);
        else Put(torch, mine);
        Cue = "torch";
        yield return WaitE(script.torchPrompt);
        if (script.minaLights)
        {
            yield return Fly(torch, mine, at + Mina + new Vector2(-0.34f, 0.5f), 0.7f, 0.25f);
            yield return Speak(null, script.handOver);
        }
        else PlayerPixelAnimator.PlayAction("harvest", at);
        yield return Fly(torch, torch.transform.position, at + new Vector2(script.minaLights ? 0.35f : 0f, 0.3f), 0.45f, 0f);
        torch.enabled = false;
        script.lit?.Invoke();
        stage = Fire.Catch;
        ColorWave.Hold(at + new Vector2(0f, 0.6f), 1.3f);     // 불빛이 닿는 곳만 제 색으로
        Cue = "catch";
        yield return new WaitForSeconds(1.7f);
        Sfx.Play("fire_whoosh");
        stage = Fire.Full;
        flare = 1f;
        ActionFX.Embers(at + new Vector2(0f, 1.6f), 26);
        ColorWave.Hold(at + new Vector2(0f, 1.0f), 2.9f);
        Cue = "blaze";
        yield return new WaitForSeconds(1.8f);
        yield return script.onLit();

        // 태우기, 소원지
        yield return script.onBurn();
        yield return script.onWish();

        // 색이 번짐: 불 → 이웃들 → 논 → 마을 → 하늘
        yield return Fade(true);
        ShowColor(script.second ? 4 : 0);                     // 두 번째 겨울에는 색이 이미 돌아와 있음
        caption.text = script.colorCaption;
        yield return Fade(false);
        for (int k = 1; k < 5 && !script.second; k++)
        {
            yield return new WaitForSeconds(k == 1 ? 1.0f : 0.5f);
            yield return Spread(k);
            if (k == 2) Cue = "spread";
        }
        Sfx.Play("heart", 0.8f);
        Cue = "color";
        yield return new WaitForSeconds(0.6f);
        yield return WaitE(Loc.T("[E] Continue", "[E] 계속"));
        yield return script.onColor();
        yield return Fade(true);
        colorA.enabled = colorB.enabled = bigFire.enabled = false;
        caption.text = "";
        yield return Fade(false);

        if (body != null) body.simulated = true;
        Playing = false;
        script.finish?.Invoke();
        ColorWave.Request(true, at + new Vector2(0f, 1.0f));
        Vector2 stood = player.transform.position;
        for (float t = 0f; t < 5f && player != null && Vector2.Distance(stood, player.transform.position) < 1.5f; t += Time.deltaTime) yield return null;   // 물결이 다 퍼지거나 걸어가면 카메라를 돌려줌
        Destroy(gameObject);
    }

    // ---------------------------------------------------------------- 이야기 쪽에서 쓰는 것
    public static IEnumerator Speak(string who, params string[] lines)
    {
        bool closed = false;
        HUD.Say(who != null ? VillagerDB.Get(who)?.name ?? "" : "", lines, who != null ? RiteScenes.Face(who) : null, () => closed = true);
        while (!closed) yield return null;
        yield return null;
    }

    public static IEnumerator Choose(string question, string[] options, System.Action<int> pick)
    {
        bool chosen = false;
        ChoiceMenu.Show(question, options, i => { pick(Mathf.Clamp(i, 0, options.Length - 1)); chosen = true; });
        while (!chosen) yield return null;
        yield return null;
    }

    // 손에 든 것을 불에 넣음. 그림이 없으면 (빈손) 아무 일도 없음
    public static IEnumerator Throw(string art)
    {
        MoonNight m = instance;
        Sprite s = PixelArt.Load("World/" + art);
        if (m == null || s == null) yield break;
        m.thing.sprite = s;
        m.thing.enabled = true;
        Put(m.thing, m.at + Mine + new Vector2(0f, 0.95f));
        yield return new WaitForSeconds(0.9f);                // 한 번 들여다봄
        Cue = "burn";
        Sfx.Play("swish", 0.7f);
        yield return m.Fly(m.thing, m.thing.transform.position, m.at + new Vector2(0f, 0.9f), 0.75f, 0.9f);
        m.thing.enabled = false;
        m.flare = 1f;
        Sfx.Play("fire_whoosh", 0.8f);
        ActionFX.Embers(m.at + new Vector2(0f, 1.2f), 22);
        ColorWave.Hold(m.at + new Vector2(0f, 1.0f), 3.5f);
        yield return new WaitForSeconds(1.0f);
    }

    // 소원지가 불티와 함께 하늘로
    public static IEnumerator Rise()
    {
        MoonNight m = instance;
        if (m == null) yield break;
        m.thing.sprite = PixelArt.Load("World/wish_paper");
        m.thing.enabled = true;
        yield return m.Fly(m.thing, m.at + Mine + new Vector2(0f, 0.9f), m.at + new Vector2(0.7f, 1.0f), 0.9f, 0.2f);
        ActionFX.Embers(m.at + new Vector2(0.4f, 1.4f), 24);
        m.flare = 1f;
        ColorWave.Hold(m.at + new Vector2(0f, 1.0f), 4.1f);
        Cue = "wish";
        Vector2 from = m.thing.transform.position;
        for (float t = 0f; t < 3.2f; t += Time.deltaTime)
        {
            Put(m.thing, from + new Vector2(Mathf.Sin(t * 2.6f) * 0.35f, t * t * 0.62f));
            m.thing.color = new Color(1f, 1f, 1f, Mathf.Round(Mathf.Clamp01((3.2f - t) / 0.9f) * 4f) / 4f);
            yield return null;
        }
        m.thing.enabled = false;
        m.thing.color = Color.white;
    }

    IEnumerator WaitE(string text)
    {
        prompt.text = text;
        yield return null;
        WaitingForE = true;
        while (PauseMenu.Open || HUD.DialogueOpen || !(KeyInput.Down(KeyCode.E) || KeyInput.Down(KeyCode.Space) || KeyInput.Down(KeyCode.Return) || Input.GetMouseButtonDown(0))) yield return null;
        WaitingForE = false;
        prompt.text = "";
        Sfx.Play("click");
        yield return null;
    }

    // ---------------------------------------------------------------- 그림
    static void Put(SpriteRenderer sr, Vector2 p) => sr.transform.position = new Vector3(Mathf.Round(p.x * 32f) / 32f, Mathf.Round(p.y * 32f) / 32f, 0f);

    IEnumerator Fly(SpriteRenderer sr, Vector2 from, Vector2 to, float seconds, float arc)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = t / seconds;
            Put(sr, Vector2.Lerp(from, to, k) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * arc));
            yield return null;
        }
        Put(sr, to);
    }

    SpriteRenderer Held(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 26;
        sr.enabled = false;
        return sr;
    }

    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(x / PicW, 1f - (y + h) / PicH);
        rt.anchorMax = new Vector2((x + w) / PicW, 1f - y / PicH);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    Image Full(string name, Transform parent, string key)
    {
        Image img = ScreenUI.Picture(name, parent, key);
        ScreenUI.Stretch((RectTransform)img.transform);
        return img;
    }

    void Build()
    {
        torch = Held("Torch");
        torch.sprite = PixelArt.Load("World/torch_0");
        NightGlow.Add(torch.gameObject, torch, null, new Vector2(0f, 0.45f), 1.5f, 0.95f, NightLight.FireColor, 0.12f);
        thing = Held("Thing");

        canvas = ScreenUI.Canvas("MoonNightCanvas", 490);     // 대화창(500)과 고르기(515) 아래
        panel = ScreenUI.Rect("Sky", canvas, Color.black);
        ScreenUI.Stretch(panel);
        Full("Night", panel, "night_sky");
        moon = (RectTransform)ScreenUI.Picture("Moon", panel, "night_moon").transform;
        Place(moon, MoonX - 72f, MoonFrom - 72f, 144f, 144f);
        Full("Hills", panel, "night_front_0");
        front = Full("Moonlit", panel, "night_front_1");
        front.color = new Color(1f, 1f, 1f, 0f);
        panel.gameObject.SetActive(false);

        colorA = Full("ColorA", canvas, "night_color_4");
        colorB = Full("ColorB", canvas, "night_color_4");
        bigFire = ScreenUI.Picture("Fire", canvas, "moonfire_0");
        Place((RectTransform)bigFire.transform, NightX - 60f, FireFoot - 164f, 120f, 164f);
        colorA.enabled = colorB.enabled = bigFire.enabled = false;

        caption = ScreenUI.Label("Caption", canvas, 30f, TextAlignmentOptions.Center, ScreenUI.Text);
        ScreenUI.At(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(1700f, 50f));
        prompt = ScreenUI.Label("Prompt", canvas, 30f, TextAlignmentOptions.Center, ScreenUI.Gold);
        ScreenUI.At(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 52f), new Vector2(1400f, 50f));

        RectTransform b = ScreenUI.Rect("Black", canvas, Color.clear);
        ScreenUI.Stretch(b);
        black = b.GetComponent<Image>();
    }

    string Night(int k) => "World/" + (script.second ? "night_color_all" : "night_color_" + k);

    void ShowColor(int k)
    {
        colorA.sprite = PixelArt.Load(Night(k));
        colorA.enabled = bigFire.enabled = true;
        colorB.enabled = false;
    }

    IEnumerator Spread(int k)
    {
        colorB.sprite = PixelArt.Load(Night(k));
        colorB.enabled = true;
        for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
        {
            colorB.color = new Color(1f, 1f, 1f, Mathf.Round(t / 0.9f * 5f) / 5f);
            yield return null;
        }
        colorB.color = Color.white;
        ShowColor(k);
    }

    IEnumerator Fade(bool dark)
    {
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            float a = Mathf.Round(t / 0.6f * 4f) / 4f;        // 네 단계 (오프닝과 같게)
            black.color = new Color(0f, 0f, 0f, dark ? a : 1f - a);
            yield return null;
        }
        black.color = new Color(0f, 0f, 0f, dark ? 1f : 0f);
    }
}
