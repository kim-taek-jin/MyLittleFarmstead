using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// F-2a: 여름 장면들. 규칙은 Summer (SummerState.cs), 그림은 Tools/pixelart/summer.py.
//  - 저수지 물가 창포 (단오 전)                LakeArea가 만들고 [E]도 자기가 받음
//  - 단오: 정자나무 아래 창포물 대야           VillageSpots "tree"가 [E]를 넘겨줌
//  - 장마: 농장 집 처마 밑, 방앗간 안 부침개
//  - 갠 날: 큰 논 (모내기 자리) 쓰러진 모 세우기
//  - 봉숭아 (F-2c): 농장 담장 밑 봉숭아, 저녁에 농장 평상 (이웃들이 내 집으로 옴)
//  - 복날: 마을 개울 빨래터 탁족과 낮잠        VillageSpots "laundry"가 [E]를 넘겨줌
public static class SummerScenes
{
    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static SummerState Su => Data.story.summer;
    public static int Today => GameTimeManager.instance != null ? GameTimeManager.instance.day : 1;
    public static int Hour => GameTimeManager.instance != null ? GameTimeManager.instance.hour : 12;

    public static Vector2 EavesAt => FarmMap.Anchor("cottage", new Vector2(3.5f, 0f)) + new Vector2(1.55f, -0.25f);
    public static Vector2 GriddleAt => RiteScenes.PotAt;
    public static Vector2 TreeAt => MarketMap.Anchor("tree", new Vector2(11.6f, -7.35f));
    public static Vector2 CreekAt => MarketMap.Anchor("laundry", new Vector2(9.2f, -8.7f));
    public static readonly Vector2 ChangpoAt = new Vector2(259.0f, -0.7f);      // 저수지 서쪽 모래톱 (lake.json)

    public static readonly Vector2 BalsamAt = new Vector2(4.6f, -2.3f);         // 농장 앞 담장 밑 (밑동)
    public static readonly Vector2 BenchAt = new Vector2(-2.0f, -1.65f);        // 농장 마당 평상 (저녁에 미나가 앉는 곳)

    public static readonly string[] Crowd = { "rosa", "theo", "mina", "myeong", "mayor", "hangyeol" };   // F-2b: 여름부터 한결도

    static string Name(string id) => VillagerDB.Get(id)?.name ?? id;

    // 이웃이 절기 자리에 가 있는 동안 평소 자리에서는 숨김 (Villager)
    public static bool Away(string id) => Data != null && (Summer.Away(Story, id, Today, Hour) || Autumn.Away(Story, id, Today, Hour) || Ending.Away(Story, id, Today, Hour) || SecondWinter.Away(Story, id, Today, Hour, RiteScenes.Helped) || SecondWinterScenes.HelperHere(id) || LastBus.Away(Story, id, Today, Hour) || (LastBusScenes.Playing && id == "mayor") || SmallDays.Away(Story, id, Today, Hour));   // F-3a: 가을 절기도

    public static void Create(Scene scene, Material mat)
    {
        if (scene.name == "Farm" && FarmMap.Active)
        {
            Make(scene, "Summer_Eaves", SummerSpot.Kind.Eaves, EavesAt, mat);
            Make(scene, "Summer_Balsam", SummerSpot.Kind.Balsam, BalsamAt, mat);   // F-2c
            Make(scene, "Summer_Dye", SummerSpot.Kind.Dye, BenchAt, mat);
            Make(scene, "Summer_Rice", SummerSpot.Kind.Rice, SpringScenes.PlantAt, mat);
        }
        if (scene.name == "Market")
        {
            Make(scene, "Summer_Griddle", SummerSpot.Kind.Griddle, GriddleAt, mat);
            Make(scene, "Summer_Dano", SummerSpot.Kind.Dano, TreeAt, mat);
            Make(scene, "Summer_Boknal", SummerSpot.Kind.Boknal, CreekAt, mat);
        }
    }

    // 저수지는 따로 만들어지므로 LakeArea가 부름
    public static void CreateChangpo(Transform parent, Material mat)
    {
        SummerSpot s = Make(parent.gameObject.scene, "Summer_Changpo", SummerSpot.Kind.Changpo, ChangpoAt, mat);
        s.transform.SetParent(parent, true);
    }

    static SummerSpot Make(Scene scene, string name, SummerSpot.Kind kind, Vector2 at, Material mat)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        SummerSpot s = go.AddComponent<SummerSpot>();
        s.Setup(kind, at, mat);
        return s;
    }

    // ---------------------------------------------------------------- 마을 자리 (VillageSpots가 [E]와 안내를 넘겨줌)
    public static string VillageHint(string id)
    {
        if (Data == null) return null;
        if (id == "tree" && Summer.DanoNow(Story, Today, Hour)) return Loc.T("Sweet-flag water, warm and green. [E] Wash your hair", "따뜻하고 푸른 창포물. [E] 머리 감기");
        if (id == "laundry" && Summer.BoknalNow(Story, Today, Hour)) return Loc.T("Everyone has their feet in the creek. [E] Sit down too", "다들 개울에 발을 담그고 있어요. [E] 같이 앉기");
        return null;
    }

    public static bool TryVillage(string id)
    {
        if (Data == null) return false;
        if (id == "tree" && Summer.DanoNow(Story, Today, Hour)) { Dano(); return true; }
        if (id == "laundry" && Summer.BoknalNow(Story, Today, Hour)) { Boknal(); return true; }
        return false;
    }

    // ---------------------------------------------------------------- 단오: 창포물에 머리 감기
    static void Dano()
    {
        var lines = new List<string>
        {
            Su.changpo ? Loc.T("You brought sweet flag! Smell that. The whole basin's gone green.", "창포 베어 왔네! 냄새 좀 맡아 봐. 물이 다 푸르스름해졌어.")
                       : Loc.T("Come here, there's plenty. I cut some sweet flag at dawn.", "이리 와, 넉넉해. 새벽에 내가 창포 좀 베어 놨어."),
            Loc.T("Head down. Eyes shut. I've washed everybody's hair in this village at least once.", "고개 숙이고, 눈 감고. 이 동네 머리 중에 내가 안 감겨 본 머리가 없어."),
            Loc.T("(Warm water runs over your head. It smells like leaves after rain. Her hands are rough and careful.)", "(따뜻한 물이 머리 위로 흘러요. 비 온 뒤 잎사귀 냄새. 할머니 손은 거칠고 조심스러워요.)"),
            Loc.T("They say bad luck washes off with it. Anything you'd like to send down the creek?", "나쁜 것도 같이 씻겨 간다잖여. 개울에 흘려보내고 싶은 거 있어?"),
        };
        Sfx.Play("water", 0.7f);
        HUD.Say(Name("rosa"), lines.ToArray(), RiteScenes.Face("rosa"), () =>
        {
            var options = new string[Summer.WashIds.Length];
            for (int i = 0; i < options.Length; i++) options[i] = Summer.WashText(Summer.WashIds[i]);
            ChoiceMenu.Show(Loc.T("What will you wash away?", "무엇을 씻어 보낼까요?"), options, i =>
            {
                string washed = Summer.WashIds[Mathf.Clamp(i, 0, Summer.WashIds.Length - 1)];
                string text = Summer.WashText(washed);
                Summer.FinishDano(Su, washed);
                Sfx.Play("water", 0.5f);
                HUD.Say(Loc.T("Dano", "단오"), new[]
                {
                    Loc.T("(The basin is tipped into the creek. A few green leaves turn once and float off.)", "(대야의 물을 개울에 부어요. 푸른 잎 몇 장이 한 바퀴 돌고 떠내려가요.)"),
                    Loc.T($"You let it go: {text}. It might come back. You can wash it again.", $"'{text}'을 흘려보냈어요. 또 올지도 몰라요. 그럼 또 씻으면 돼요."),
                    Loc.T("(Mina shakes her wet hair like a puppy. Everyone gets a second bath.)", "(미나가 강아지처럼 젖은 머리를 털어요. 다들 한 번 더 감은 셈이에요.)"),
                }, null, () =>
                {
                    Data.NoteRite(Loc.T($"Dano. Grandma Boksun washed my hair in sweet-flag water. I let go of {text}.", $"단오. 복순 할머니가 창포물에 머리를 감겨 주셨다. '{text}'을 흘려보냈다."));
                    Data.ChangeHeart(4f, Loc.T("Your head feels light.", "머리가 가벼워요."));
                    ColorWave.Request(true);
                    Album.Report("rite", "dano");
                });
            });
        });
    }

    // ---------------------------------------------------------------- 장마: 처마 밑, 부침개
    public static void SitEaves()
    {
        int day = Today;
        SitDown(new Vector2(EavesAt.x - 0.15f, EavesAt.y + 1.0f), "", new[] { Loc.T("(You sit on the edge of the porch, just out of the rain.)", "(툇마루 끝에 걸터앉아요. 비가 딱 닿지 않는 자리.)"), Summer.EavesLine(day) }, null, 40, () =>
        {
            Su.eavesDay = day;
            Data.NoteRest();
            Data.ChangeHeart(1.5f, Loc.T("You listened to the rain.", "빗소리를 들었어요."));
        });
    }

    public static void EatPancake()
    {
        int day = Today;
        string guest = Summer.Guest(Story, day);
        var first = new List<string>();
        if (Su.pancakes == 0) first.Add(Loc.T("Rain like this, you have to fry something. Those are the rules.", "비가 이렇게 오면 뭐라도 부쳐야 돼. 그게 법이여."));
        else first.Add(Loc.T("Here again? Good. I made the batter for you too.", "또 왔어? 잘했어. 반죽 넉넉히 해 놨어."));
        first.Add(Loc.T("(The batter hits the iron and hisses. Outside, the rain hisses back.)", "(반죽이 번철에 닿아 치익. 밖에서 비도 치익.)"));
        string speaker = guest ?? "rosa";
        Sfx.Play("fire_whoosh", 0.3f);
        HUD.Say(Name("rosa"), first.ToArray(), RiteScenes.Face("rosa"), () =>
            HUD.Say(Name(speaker), new[] { Summer.PancakeLine(guest) }, RiteScenes.Face(speaker), () =>
            {
                Summer.EatPancake(Su, day);
                Sfx.Play("eat");
                Data.hunger = Mathf.Min(Data.maxHunger, Data.hunger + 30f);
                Data.NoteTalk();
                Album.Report("rite", "pancake");
                Data.ChangeHeart(2f, Loc.T("Pancakes on a rainy day.", "비 오는 날 부침개."));
                Data.UpdateAllUI();
            }));
    }

    // ---------------------------------------------------------------- 갠 날: 모를 다 세운 뒤
    public static void FinishRice()
    {
        HUD.Say(Name("mayor"), new[]
        {
            Loc.T("That's the lot. See, it wasn't broken. It was only lying down.", "다 됐네. 봐라, 부러진 게 아니여. 그냥 누워 있던 거지."),
            Loc.T("Rice that's been knocked over once grows a thicker foot. Same with people, they say.", "한 번 쓰러진 모가 밑동이 더 굵어진다 안 하나. 사람도 그렇다 카고."),
        }, RiteScenes.Face("mayor"), () =>
        {
            Data.NoteRite(Loc.T("The rain stopped. We stood the fallen rice back up, all of us in a row.", "비가 갰다. 쓰러진 모를 다 같이 한 줄로 서서 세웠다."));
            Data.ChangeHeart(4f, Loc.T("The rice is standing again.", "모가 다시 일어섰어요."));
            ColorWave.Request(false);
            Album.Report("rite", "rice_up");
        });
    }

    // ---------------------------------------------------------------- F-2c: 봉숭아 물들이기
    public static void PickPetals()
    {
        Su.petals = true;
        Sfx.Play("harvest");
        HUD.Toast(Loc.T("You pick a bowlful of petals and the greenest leaves. Your fingertips are already a little pink.", "꽃잎 한 대접, 잎사귀도 싱싱한 걸로. 손끝이 벌써 조금 발그레해요."), 3.5f);
    }

    public static void Dye()
    {
        var lines = new List<string>
        {
            Su.petals ? Loc.T("Look at all these petals! This will come out a proper red.", "꽃잎을 이만큼이나 따 놨네! 이러면 색이 아주 진하게 들지.")
                      : Loc.T("Mina picked a handful on the way in. It's plenty.", "꽃은 미나가 들어오면서 한 움큼 땄어. 이만하면 돼."),
            Loc.T("A pinch of alum, and pound. My mother used salt. Every house does it differently.", "백반 조금 넣고 콩콩. 우리 엄마는 소금을 넣었는데, 집집마다 달라."),
        };
        SitDown(BenchAt + new Vector2(0.35f, 0.1f), Name("myeong"), lines.ToArray(), RiteScenes.Face("myeong"), 0, () =>
            HUD.Say(Name("mina"), new[]
            {
                Loc.T("Give me your hand! Leaf around, thread around. Doesn't hurt, right?", "손 줘 봐! 잎으로 싸고, 실로 묶고. 안 아프지?"),
                Loc.T("(Mr. Dongsu says \"not for me\" and then, looking somewhere else, holds out one little finger.)", "(동수 아저씨는 \"난 됐다\" 하더니, 딴 데를 보면서 새끼손가락 하나를 슬쩍 내밀어요.)"),
                Loc.T("(Hangyeol turns a wrapped hand in the lamplight. \"People will see it every time I hand them a letter. ...I like that.\")", "(한결이 실로 묶은 손을 불빛에 비춰 봐요. \"편지 드릴 때마다 보이겠네요. ...좋네요, 그거.\")"),
                Loc.T("If the color lasts until the first snow, your wish comes true! What's yours?", "첫눈 올 때까지 물이 남아 있으면 소원이 이루어진대! 뭐 빌 거야?"),
            }, RiteScenes.Face("mina"), () => Wish(false)));
    }

    public static void DyeAlone()
    {
        HUD.Say(Loc.T("Balsam", "봉숭아"), new[]
        {
            Loc.T("(You sit by the wall and open Mina's bundle. Petals on the nail, leaf around, thread between your teeth.)", "(담장 밑에 앉아 미나의 꾸러미를 풀어요. 손톱에 꽃잎, 잎으로 감싸고, 실은 이로 물고.)"),
            Loc.T("(The left hand comes out neat. The right hand looks like ten little cabbages. Nobody's checking.)", "(왼손은 제법 얌전하고, 오른손은 꼭 양배추 같아요. 검사하는 사람은 없어요.)"),
            Loc.T("(They say if the color lasts until the first snow, a wish comes true.)", "(첫눈이 올 때까지 물이 남아 있으면 소원이 이루어진대요.)"),
        }, null, () => Wish(true));
    }

    static void Wish(bool alone)
    {
        var options = new string[Summer.WishIds.Length];
        for (int i = 0; i < options.Length; i++) options[i] = Summer.WishText(Summer.WishIds[i]);
        ChoiceMenu.Show(Loc.T("What will you wish for, until the first snow?", "첫눈이 올 때까지, 무엇을 빌까요?"), options, i =>
        {
            string wish = Summer.WishIds[Mathf.Clamp(i, 0, Summer.WishIds.Length - 1)];
            Summer.FinishDye(Su, Today, wish);
            PassTime(60);
            HUD.Say(Loc.T("Balsam", "봉숭아"), new[]
            {
                Loc.T("(You don't say it out loud. That's the rule.)", "(소리 내어 말하지는 않아요. 그게 규칙이에요.)"),
                Loc.T("(Ten fingers in ten green hats. You can't do a single thing with these hands tonight. It's a relief.)", "(손가락 열 개가 초록 모자를 썼어요. 이 손으로 오늘 밤엔 아무 일도 못 해요. 그래서 마음이 놓여요.)"),
            }, null, () =>
            {
                Data.NoteRest();
                Data.NoteRite(alone ? Loc.T("Dyed my nails with balsam, by myself under the wall. Now I wait for morning, and then for snow.", "담장 밑에 혼자 앉아 봉숭아 물을 들였다. 이제 아침을 기다리고, 그다음엔 첫눈을 기다린다.")
                                    : Loc.T("Everyone came to my yard tonight. We dyed our nails with balsam and waited for it to set.", "오늘 저녁엔 다들 우리 집 마당에 왔다. 봉숭아 물을 들이고, 물이 들기를 기다렸다."));
                Data.ChangeHeart(alone ? 3f : 4f, alone ? Loc.T("Something small to look forward to.", "기다릴 게 하나 생겼어요.") : Loc.T("Your yard was full of people.", "마당에 사람이 가득했어요."));
                ColorWave.Request(false);
                Album.Report("rite", "bongsunga");
            });
        });
    }

    // ---------------------------------------------------------------- 복날: 탁족, 미숫가루, 낮잠
    static void Boknal()
    {
        Vector2 seat = CreekAt + new Vector2(0f, 0.1f);
        Sfx.Play("water", 0.5f);
        var lines = new List<string>
        {
            Loc.T("Shoes off. Feet in. ...Cold, isn't it? Good.", "신발 벗고, 발 담그고. ...차지? 좋지."),
            Loc.T("(Someone hands you a bowl of misugaru with ice in it. It tastes like roasted grain and summer holidays.)", "(누가 얼음 띄운 미숫가루 한 사발을 건네요. 볶은 곡식 맛, 여름방학 맛.)"),
            Loc.T("(Nobody talks for a while. A leaf goes by. Then another one.)", "(한참 아무도 말이 없어요. 잎사귀 하나가 지나가요. 또 하나.)"),
            Summer.RestLine(Su.washed),
        };
        if (Su.oijiMade > 0) lines.Insert(2, Loc.T("(Someone has sliced the oiji you made. Crunch. It sounds cooler than the creek.)", "(누가 내가 담근 오이지를 썰어 왔어요. 아작. 그 소리가 개울보다 시원해요.)"));   // F-2c
        SitDown(seat, Name("rosa"), lines.ToArray(), RiteScenes.Face("rosa"), 0, () =>
        {
            Data.thirst = Data.maxThirst;
            Data.NoteDrink();
            Sfx.Play("gulp", 0.7f);
            HUD.Ask(Loc.T("Boknal", "복날"), Loc.T("The shade is cool and your eyes are heavy. Take a nap?", "그늘은 시원하고 눈꺼풀이 무거워요. 낮잠을 잘까요?"), null,
                () => EndBoknal(true), () => EndBoknal(false), Loc.T("Nap", "낮잠 자기"), Loc.T("Just sit a while", "조금만 더 앉아 있기"));
        });
    }

    static void EndBoknal(bool nap)
    {
        Summer.FinishBoknal(Su, nap);
        if (nap) Data.energy = Data.MaxEnergyNow;
        PassTime(nap ? 120 : 40);
        HUD.Say(Loc.T("Boknal", "복날"), new[]
        {
            nap ? Loc.T("(You wake with a straw hat over your face. The shade has moved, and so has someone's fan, a little closer to you.)", "(얼굴에 밀짚모자가 덮여 있어요. 그늘이 옮겨 갔고, 누군가의 부채도 내 쪽으로 조금 옮겨 와 있어요.)")
                : Loc.T("(You sit until your toes are wrinkled. Nothing got done today. Nothing went wrong, either.)", "(발가락이 쪼글쪼글해질 때까지 앉아 있어요. 오늘 한 일은 없어요. 잘못된 일도 없고요.)"),
            Loc.T("Early this evening, the wind smells a little different. The hottest part is over.", "초저녁 바람 냄새가 조금 달라요. 가장 더운 고비가 지났어요."),
        }, null, () =>
        {
            Data.NoteRest();
            Data.NoteRite(nap ? Loc.T("Boknal. Feet in the creek, a bowl of misugaru, and a nap in the middle of the day.", "복날. 개울에 발 담그고, 미숫가루 한 사발, 그리고 대낮에 낮잠.")
                              : Loc.T("Boknal. Feet in the creek, a bowl of misugaru, and nothing else at all.", "복날. 개울에 발 담그고, 미숫가루 한 사발. 그게 다였다."));
            Data.ChangeHeart(5f, Loc.T("You rested, and nobody minded.", "쉬었어요. 아무도 뭐라 하지 않았어요."));
            Data.UpdateAllUI();
            ColorWave.Request(true);
            Album.Report("rite", "boknal");
        });
    }

    // ---------------------------------------------------------------- 도구
    // 자리에 앉아 이야기를 듣고, 일어나면 minutes만큼 시간이 흐름
    public static void SitDown(Vector2 seat, string speaker, string[] lines, Sprite face, int minutes, System.Action done)
    {
        PlayerAction player = PlayerAction.instance;
        Vector3 stood = player.transform.position;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.simulated = false;
        player.transform.position = new Vector3(seat.x, seat.y, stood.z);
        PlayerPixelAnimator.Sit(true);
        HUD.Say(speaker, lines, face, () =>
        {
            if (player != null) player.transform.position = stood;
            if (rb != null) rb.simulated = true;
            PlayerPixelAnimator.Sit(false);
            PassTime(minutes);
            done?.Invoke();
        });
    }

    public static void PassTime(int minutes)
    {
        GameTimeManager t = GameTimeManager.instance;
        if (t == null || minutes <= 0) return;
        int m = t.hour * 60 + (int)t.minute + minutes;
        if (m < 24 * 60) t.SetTime(t.day, m / 60, m % 60);
    }
}

// 여름 자리 하나
public class SummerSpot : MonoBehaviour
{
    public enum Kind { Changpo, Eaves, Griddle, Rice, Dano, Boknal, Balsam, Dye }
    Kind kind;
    Vector2 at;
    Material mat;
    SpriteRenderer view;
    BoxCollider2D feet;
    bool hinted;
    string lastHint;      // 봉숭아는 날마다 할 일이 달라져서, 안내가 바뀌면 다시 보여 줌
    readonly List<SpriteRenderer> crowd = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> tufts = new List<SpriteRenderer>();

    static DataManager Data => DataManager.instance;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    // Crowd 순서: 할머니, 동수, 미나, 명숙, 이장님, 한결
    static readonly Vector2[] DanoAt = { new Vector2(1.6f, -0.1f), new Vector2(-1.9f, 0f), new Vector2(-1.0f, -0.2f), new Vector2(-2.8f, 0f), new Vector2(3.1f, 0.45f), new Vector2(-3.7f, 0.05f) };
    static readonly Vector2[] RiceAt = { new Vector2(-3.95f, 0.1f), new Vector2(-3.25f, 0.2f), new Vector2(2.2f, 0.15f), new Vector2(3.3f, 0.05f), new Vector2(4.4f, 0.1f), new Vector2(-4.65f, 0f) };
    static readonly Vector2[] CreekSeats = { new Vector2(1.8f, -0.5f), new Vector2(-2.5f, -0.5f), new Vector2(-1.7f, -0.5f), new Vector2(2.6f, -0.5f), new Vector2(3.5f, -0.5f), new Vector2(4.4f, -0.5f) };

    // F-2c: 평상에 앉은 이웃 (동수 아저씨는 옆에 서서). 할머니와 이장님은 오지 않음
    static readonly Vector2[] BenchSeats = { Vector2.zero, new Vector2(-2.0f, -0.2f), new Vector2(-0.35f, -0.4f), new Vector2(-1.15f, -0.45f), Vector2.zero, new Vector2(1.15f, -0.45f) };

    public void Setup(Kind k, Vector2 pos, Material material)
    {
        kind = k; at = pos; mat = material;
        view = AreaKit.SpriteAt(transform, "Art", null, at, 6, mat);
        if (kind == Kind.Griddle)
        {
            feet = gameObject.AddComponent<BoxCollider2D>();
            feet.size = new Vector2(1.3f, 0.3f);
            feet.offset = new Vector2(0f, 0.15f);
        }
        int n = kind == Kind.Dano || kind == Kind.Rice || kind == Kind.Boknal || kind == Kind.Dye ? SummerScenes.Crowd.Length : kind == Kind.Griddle ? 1 : 0;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Crowd_" + i);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
            Vector2 off = kind == Kind.Dano ? DanoAt[i] : kind == Kind.Rice ? RiceAt[i] : kind == Kind.Boknal ? CreekSeats[i] : kind == Kind.Dye ? BenchSeats[i] : new Vector2(-1.2f, 0.15f);
            go.transform.position = new Vector3(at.x + off.x, at.y + off.y + 0.45f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (mat != null) sr.sharedMaterial = mat;
            sr.sortingOrder = 10;
            sr.enabled = false;
            crowd.Add(sr);
        }
        Refresh();
    }

    bool Now()
    {
        StoryState s = Data.story;
        switch (kind)
        {
            case Kind.Changpo: return Summer.CanCutChangpo(s, Today);
            case Kind.Eaves: return Summer.CanSitEaves(s, Today, Data.raining);
            case Kind.Griddle: return Summer.PancakeOpen(s, Today, Hour);
            case Kind.Rice: return Summer.RiceNow(s, Today, Hour);
            case Kind.Dano: return Summer.DanoNow(s, Today, Hour);
            case Kind.Balsam: return Summer.BalsamStage(s, Today) >= 0;
            case Kind.Dye: return Summer.DyeNow(s, Today, Hour);
            default: return Summer.BoknalNow(s, Today, Hour);
        }
    }

    bool wasOn;
    void Refresh()
    {
        if (Data == null) return;
        StoryState s = Data.story;
        bool now = Now() || (wasOn && crowd.Count > 0 && RiteScenes.Talking);   // 일이 끝나도 이야기하는 동안은 이웃들이 그대로
        wasOn = now;
        string key = !now ? null : kind == Kind.Changpo ? "changpo" : kind == Kind.Griddle ? "pancake_griddle" : kind == Kind.Dano ? "dano_basin" : kind == Kind.Boknal ? "boknal_tray"
            : kind == Kind.Dye ? "balsam_tray" : kind == Kind.Balsam ? "balsam_" + Summer.BalsamStage(s, Today) : null;
        Vector2 bottom = at + (kind == Kind.Dano ? new Vector2(0.5f, -0.4f) : kind == Kind.Boknal ? new Vector2(0.9f, 0.4f) : kind == Kind.Dye ? new Vector2(0f, -0.8f) : Vector2.zero);
        if (key == null) view.sprite = null; else AreaKit.SetSprite(view, key, bottom);
        if (feet != null) feet.enabled = now;

        for (int i = 0; i < crowd.Count; i++)
        {
            string id = kind == Kind.Griddle ? Summer.Guest(s, Today) : SummerScenes.Crowd[i];
            bool on = now && id != null && s.Get(id).met && (kind != Kind.Dye || System.Array.IndexOf(Summer.DyeGuests, id) >= 0);
            crowd[i].enabled = on;
            if (!on) continue;
            bool sits = kind == Kind.Boknal || (kind == Kind.Dano && id == "mayor") || (kind == Kind.Dye && id != "theo");       // 이장님은 평상에 앉아서
            Sprite seated = sits ? PixelArt.Load($"Villagers/{id}_sit_{Neighbors.Stage(VillagerDB.Get(id), s.Get(id))}") : null;
            crowd[i].sprite = seated != null ? seated : RiteScenes.Face(id);
        }

        if (kind != Kind.Rice) return;
        while (now && tufts.Count < Summer.RiceSteps)
        {
            SpriteRenderer t = AreaKit.SpriteAt(transform, "Rice", null, at, 5, mat);
            tufts.Add(t);
        }
        for (int i = 0; i < tufts.Count; i++)
        {
            tufts[i].enabled = now;
            if (now) AreaKit.SetSprite(tufts[i], i < s.summer.raised ? "rice_up" : "rice_down", at + new Vector2(-1.6f + i * 0.8f, -1.2f));
        }
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % 30 == 0) Refresh();
        if (kind == Kind.Dano || kind == Kind.Boknal) return;                               // [E]는 VillageSpots가 넘겨줌
        PlayerAction p = PlayerAction.instance;
        float reach = kind == Kind.Eaves ? 0.8f : kind == Kind.Griddle ? 1.4f : 1.3f;
        if (p == null || HUD.DialogueOpen || Vector2.Distance(p.transform.position, at + new Vector2(0f, kind == Kind.Griddle ? 0.2f : kind == Kind.Balsam ? 0.4f : 0f)) > reach || !Now()) return;
        string hint = Hint();
        if (!hinted || (kind == Kind.Balsam && hint != lastHint)) { hinted = true; lastHint = hint; HUD.Toast(hint, 2.6f); }
        if (Villager.InRange != null || !AreaKit.PressedE()) return;
        Use();
        Refresh();
    }

    string Hint()
    {
        switch (kind)
        {
            case Kind.Changpo: return Loc.T("Sweet flag, taller than you'd think. [E] Cut some", "생각보다 키가 큰 창포. [E] 베기");
            case Kind.Eaves: return Loc.T("Dry under the eaves. [E] Sit and listen to the rain", "비가 안 닿는 처마 밑. [E] 앉아서 빗소리 듣기");
            case Kind.Griddle: return Loc.T("Pancakes on the griddle. [E] Have some", "번철에 부침개가 지글지글. [E] 같이 먹기");
            case Kind.Dye: return Loc.T("Everyone's here to dye their nails. [E] Sit down", "봉숭아 물을 들이러 다들 모였어요. [E] 앉기");
            case Kind.Balsam:
                return Summer.CanPickPetals(Data.story, Today) ? Loc.T("Balsam under the wall, in full flower. [E] Pick some petals", "담장 밑에 활짝 핀 봉숭아. [E] 꽃잎 따기")
                     : Summer.CanDyeAlone(Data.story) ? Loc.T("Balsam under the wall. [E] Open Mina's bundle", "담장 밑 봉숭아. [E] 미나의 꾸러미 풀기")
                     : Loc.T("Balsam under the wall. [E] Look", "담장 밑 봉숭아. [E] 보기");
            default: return Loc.T("The rain flattened some of the rice. [E] Stand it up", "비에 쓰러진 모. [E] 세우기");
        }
    }

    void Use()
    {
        StoryState s = Data.story;
        switch (kind)
        {
            case Kind.Changpo:
                s.summer.changpo = true;
                Sfx.Play("harvest");
                HUD.Toast(Loc.T("You cut an armful of sweet flag. Your hands smell green.", "창포를 한 아름 베었어요. 손에서 풀 냄새가 나요."), 3.5f);
                return;
            case Kind.Eaves:
                SummerScenes.SitEaves();
                return;
            case Kind.Griddle:
                if (Summer.CanEatPancake(s, Today, Hour)) SummerScenes.EatPancake();
                else HUD.Toast(Loc.T("You're full of pancake. Tomorrow, if it's still raining.", "부침개로 배가 불러요. 내일도 비가 오면 또."), 2.5f);
                return;
            case Kind.Dye:
                SummerScenes.Dye();
                return;
            case Kind.Balsam:
                if (Summer.CanPickPetals(s, Today)) SummerScenes.PickPetals();
                else if (Summer.CanDyeAlone(s)) SummerScenes.DyeAlone();
                else HUD.Toast(Summer.BalsamStage(s, Today) == 0 ? Loc.T("Someone who lived here before you planted these. No flowers yet.", "전에 살던 누군가가 심어 둔 봉숭아예요. 꽃은 아직이에요.")
                                                                 : Loc.T("Red, pink, red. Touch a seed pod and it jumps.", "빨강, 분홍, 또 빨강. 씨주머니를 건드리면 톡 터져요."), 3f);
                return;
            case Kind.Rice:
                if (!Data.UseEnergy(2f)) return;
                bool all = Summer.Raise(s.summer);
                Sfx.Play("plant");
                string[] calls =
                {
                    Loc.T("You lift it by the foot and press mud around it.", "밑동을 받쳐 올리고 진흙을 꾹꾹 눌러 줘요."),
                    Loc.T("Four stalks, one wisp of straw. Not too tight.", "네 포기씩 짚으로 살짝. 너무 꽉 묶지 말고."),
                    Loc.T("It leans. You prop it up again. It stays.", "또 기우뚱. 다시 받쳐요. 이번엔 섰어요."),
                };
                HUD.Toast(calls[(s.summer.raised - 1) % calls.Length] + $"  ({s.summer.raised}/{Summer.RiceSteps})", 2f);
                if (all) SummerScenes.FinishRice();
                return;
        }
    }
}
