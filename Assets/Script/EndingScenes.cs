using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// F-4a: 집 안의 엔딩 장면. 규칙과 글은 Ending (EndingState.cs), 그림은 Tools/pixelart/homeyear.py.
//  방 그림(288x162) 위에 같은 크기의 겹그림을 얹음: 회색 물건 다섯 → 하나 볼 때마다 home_c_N (그 둘레의 색) → 집들이 뒤 선물
public static class EndingScenes
{
    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Build(scene);
        Build(SceneManager.GetActiveScene());
    }

    static void Build(Scene scene)
    {
        if (!scene.IsValid() || scene.name != HomeRoom.SceneName || !PixelArt.Enabled || GameObject.Find("EndingRoom") != null) return;
        var go = new GameObject("EndingRoom");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<EndingRoom>().Setup();
    }

    // 아침 요약이 닫힌 뒤 (EndingRunner)
    public static void ReadLetter()
    {
        if (!Ending.LetterReady(Story, SummerScenes.Today)) return;
        HUD.Say("", Ending.Letter(), null, () =>
        {
            var options = new string[Ending.Replies.Length];
            for (int i = 0; i < options.Length; i++) options[i] = Ending.ReplyOption(Ending.Replies[i]);
            ChoiceMenu.Show(Loc.T("What will you write back?", "뭐라고 답장할까요?"), options, i =>
            {
                string id = Ending.Replies[i];
                Story.ending.reply = id;
                if (id == "stay") Story.Unlock("chose_village");
                Sfx.Play("page", 0.8f);
                HUD.Say("", new[] { Ending.ReplyLetter(id), Loc.T("You seal the envelope and look up. There are things in this room you never noticed arriving. When did they all get here?", "봉투를 붙이고 고개를 들어요. 방 안에 못 보던 것들이 있어요. 언제 이렇게 늘었을까요?") }, null, () =>
                {
                    HUD.Toast(Loc.T("Five things a year left behind. [E] Look at each of them", "한 해가 두고 간 것 다섯 가지. 가까이 가서 [E]로 하나씩 봐요"), 5f);
                    Data.SaveGame();
                });
            });
        });
    }

    public static void Look(string id)
    {
        bool first = !Story.ending.kept.Contains(id), all = first && Ending.Keep(Story, id, SummerScenes.Today);
        if (first) { Sfx.Play("harvest"); ColorWave.Request(all); }
        HUD.Say(Ending.ThingName(id), new[] { Ending.ThingLine(Story, id) }, null, () =>
        {
            if (id == "prints" && Story.ending.partyDone)
            {
                HUD.Ask(Ending.ThingName(id), Loc.T("Look through the year again?", "한 해를 다시 넘겨 볼까요?"), null, Credits.Show, null, Loc.T("Look", "보기"), Loc.T("Not now", "나중에"));
                return;
            }
            if (!first) return;
            if (!all)
            {
                int n = Story.ending.kept.Count;
                HUD.Toast(Loc.T($"The color comes back around it. ({n}/5)", $"그 자리부터 색이 돌아와요. ({n}/5)"), 2.5f);
                return;
            }
            Story.Unlock("ending_seen");
            PixelArtWorld.RefreshSeasonal();                 // 방 전체와 바깥 집이 컬러로
            Data.ChangeHeart(5f, Loc.T("You're home.", "집이에요."));
            HUD.Announce(Loc.T("<size=46><color=#ffb6d0>The last color was yours</color></size>\n\nThe paper window fills with light. The quilt blushes red.\nThe mother-of-pearl shimmers.\n\nNobody painted these walls.\nYou lived here for a year, that's all.\n\nThere will be gray days again.\nBut now you know where to sit down.", "<size=46><color=#ffb6d0>마지막 색은 나였어요</color></size>\n\n창호지에 볕이 들고, 이불이 발그레해지고, 자개장이 반짝여요.\n누가 칠해 준 게 아니에요. 여기서 한 해를 살았을 뿐이에요.\n\n다시 흐린 날도 있겠지요. 그래도 이제는, 어디에 앉으면 되는지 알아요."), 20f);
            Data.SaveGame();
        });
    }

    // ---------------------------------------------------------------- 집들이
    public static void Party()
    {
        PlayerAction player = PlayerAction.instance;
        Vector3 stood = player.transform.position;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        player.transform.position = new Vector3(EndingRoom.MySeat.x, EndingRoom.MySeat.y, stood.z);
        PlayerPixelAnimator.Sit(true);
        Say(Ending.PartyLines(Story), 0, () =>
        {
            var options = new string[Ending.Toasts.Length];
            for (int i = 0; i < options.Length; i++) options[i] = Ending.ToastText(Ending.Toasts[i]);
            ChoiceMenu.Show(Loc.T("Everyone looks at you. They want you to say something.", "다들 나를 봐요. 한마디 하래요."), options, i =>
            {
                Story.ending.toast = Ending.Toasts[i];
                HUD.Say(VillagerDB.Get("rosa").name, new[] { Ending.ToastAnswer(Story.ending.toast) }, RiteScenes.Face("rosa"), () =>
                    HUD.Say("", new[] { Loc.T("(Hangyeol props a phone against the stew pot and runs back. Three, two...) \"Wait, my eyes were closed!\" \"They're always closed.\" \"One more!\"", "(한결이 휴대폰을 냄비에 기대 놓고 뛰어와요. 셋, 둘...) \"잠깐, 나 눈 감았어!\" \"원래 그래.\" \"한 장 더!\"") }, null, () =>
                    {
                        if (player != null) player.transform.position = new Vector3(EndingRoom.PartyFront.x, EndingRoom.PartyFront.y, stood.z);
                        if (rb != null) rb.simulated = true;
                        PlayerPixelAnimator.Sit(false);
                        FinishParty();
                    }));
            });
        });
    }

    static void Say(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done(); return; }
        HUD.Say(VillagerDB.Get(lines[i].Key).name, new[] { lines[i].Value }, RiteScenes.Face(lines[i].Key), () => Say(lines, i + 1, done));
    }

    static void FinishParty()
    {
        Story.ending.partyDone = true;
        SummerScenes.PassTime(120);
        Data.hunger = Data.maxHunger;
        Data.NoteMeal();
        Data.NoteTalk();
        Data.NoteRite(Loc.T("Housewarming. Seven people around one table. When they left, the room stayed warm for a long time.", "집들이를 했다. 상 하나에 일곱 명이 앉았다. 다들 돌아간 뒤에도 방이 오래 따뜻했다."));
        Data.ChangeHeart(5f, null);
        Data.UpdateAllUI();
        Data.SaveGame();
        Credits.Show();
    }
}

// 집 안의 겹그림, 다섯 가지 물건의 [E], 집들이 상과 이웃들
public class EndingRoom : MonoBehaviour
{
    // 방 그림의 픽셀 → 세계: ((px - 144) / 32, (81 - py) / 32)  (HomeRoom)
    static Vector2 At(float px, float py) => new Vector2((px - 144f) / 32f, (81f - py) / 32f);

    public static readonly Vector2[] ThingAt = { At(59f, 56f), At(112f, 44f), At(145f, 44f), At(177f, 44f), At(242f, 58f) };   // 물건 앞 바닥
    static readonly string[] Who = { "rosa", "myeong", "mayor", "hangyeol", "theo", "mina" };                           // homeyear.SEATS
    static readonly Vector2[] Seat = { At(121f, 75f), At(140f, 73f), At(160f, 73f), At(179f, 75f), At(100f, 90f), At(201f, 91f) };
    public static readonly Vector2 MySeat = At(150f, 112f), PartyFront = At(150f, 122f);
    static readonly Vector2 TableAt = At(150f, 108f);

    static DataManager Data => DataManager.instance;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    SpriteRenderer gray, gifts, table;
    readonly SpriteRenderer[] color = new SpriteRenderer[5];
    readonly SpriteRenderer[] people = new SpriteRenderer[6];
    BoxCollider2D feet;
    string lastHint;

    public void Setup()
    {
        gray = Layer("home_keep_gray", 1);
        for (int i = 0; i < color.Length; i++) color[i] = Layer("home_c_" + i, 2);
        gifts = Layer("home_gifts", 3);
        table = AreaKit.SpriteAt(transform, "Table", "home_table", TableAt, 8, null);
        for (int i = 0; i < people.Length; i++)
        {
            var go = new GameObject("Guest_" + Who[i]);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
            go.transform.position = new Vector3(Seat[i].x, Seat[i].y, 0f);
            people[i] = go.AddComponent<SpriteRenderer>();
            people[i].sortingOrder = i < 4 ? 7 : 9;               // 뒷줄은 상 뒤에
        }
        feet = gameObject.AddComponent<BoxCollider2D>();
        feet.size = new Vector2(3.9f, 0.85f);
        feet.offset = new Vector2(TableAt.x, TableAt.y + 0.5f);
        Refresh();
    }

    SpriteRenderer Layer(string key, int order)
    {
        var go = new GameObject(key);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.Load("World/" + key);
        sr.sortingOrder = order;
        if (sr.sprite != null) go.transform.localScale = Vector3.one * (PixelArt.PixelsPerUnit / sr.sprite.pixelsPerUnit);
        return sr;
    }

    void Refresh()
    {
        if (Data == null) return;
        StoryState s = Data.story;
        gray.enabled = Ending.Looking(s);
        for (int i = 0; i < color.Length; i++) color[i].enabled = s.ending.kept.Contains(Ending.Things[i]);
        gifts.enabled = s.ending.partyDone;
        bool party = Ending.PartyNow(s, Today, Hour);
        table.enabled = feet.enabled = party;
        for (int i = 0; i < people.Length; i++)
        {
            VillagerProgress p = s.Get(Who[i]);
            people[i].enabled = party && p.met;
            if (people[i].enabled) people[i].sprite = PixelArt.Load($"Villagers/{Who[i]}_sit_{Neighbors.Stage(VillagerDB.Get(Who[i]), p)}") ?? RiteScenes.Face(Who[i]);
        }
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % 20 == 0) Refresh();
        PlayerAction p = PlayerAction.instance;
        if (p == null || HUD.DialogueOpen || HUD.AnnouncementOpen) return;
        StoryState s = Data.story;
        Vector2 me = p.transform.position;

        if (Ending.PartyNow(s, Today, Hour) && Vector2.Distance(me, MySeat) < 1.5f)
        {
            Hint(Loc.T("Everyone is already sitting down. [E] Sit with them", "다들 벌써 앉아 있어요. [E] 같이 앉기"));
            if (AreaKit.PressedE()) EndingScenes.Party();
            return;
        }
        if (!Ending.Replied(s)) return;
        int near = -1;
        for (int i = 0; i < ThingAt.Length; i++)
            if (Vector2.Distance(me, ThingAt[i]) < 0.75f && (near < 0 || Vector2.Distance(me, ThingAt[i]) < Vector2.Distance(me, ThingAt[near]))) near = i;
        if (near < 0) { lastHint = null; return; }
        string id = Ending.Things[near];
        if (!s.ending.kept.Contains(id)) Hint("[E] " + Ending.ThingName(id));
        if (!AreaKit.PressedE()) return;
        EndingScenes.Look(id);
        Refresh();
    }

    void Hint(string text)
    {
        if (text == lastHint) return;
        lastHint = text;
        HUD.Toast(text, 2.4f);
    }
}
