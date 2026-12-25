using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// F-3a: 가을 장면들. 규칙은 Autumn (AutumnState.cs), 그림은 Tools/pixelart/autumn.py.
//  - 뒷산 산소 (벌초)                      ForestArea가 만들고 [E]도 자기가 받음. 산소는 일 년 내내 보임
//  - 송편: 방앗간 안
//  - 추석: 정자나무 옆 풀밭(미나와 부모님), 철물점 앞(동수 아저씨의 딸), 감나무 집(그 집 아들과 한결, VillageSpots "houseA"),
//          저녁 달맞이 (VillageSpots "tree")
//  - 벼 베기: 큰 논 (모내기 자리)
//  - 김장: 농장 마당 (배추 절이기, 속 넣기), 담장 밑 김장독
public static class AutumnScenes
{
    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static AutumnState Au => Data.story.autumn;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    public static readonly Vector2 GraveAt = new Vector2(207.0f, 1.9f);       // 뒷산 큰 나무 동쪽 (봉분의 밑 가운데)
    public static readonly Vector2 ParentsAt = new Vector2(17.6f, -6.4f);     // 정자나무 옆 풀밭
    public static readonly Vector2 DaughterAt = new Vector2(-2.45f, 0.95f);   // 철물점 앞, 동수 아저씨 옆
    public static Vector2 HouseAt => MarketMap.Anchor("houseA", new Vector2(16.6f, -0.55f));
    public static readonly Vector2 HouseLitAt = new Vector2(16.528f, 1.728f); // autumn.HOUSE_LIT_AT
    public static readonly Vector2 GimjangAt = new Vector2(4.6f, -1.35f);     // 농장 마당
    public static readonly Vector2 MatsAt = new Vector2(-1.5f, -3.75f);       // F-3c: 마을 마당의 고추 멍석 (가운데 것의 밑)
    public static readonly Vector2 JarAt = new Vector2(0.6f, -2.25f);         // 농장 앞 담장 밑

    public static string GuestName(string id)
    {
        switch (id)
        {
            case "minamom": return Loc.T("Mina's mom", "미나 엄마");
            case "minadad": return Loc.T("Mina's dad", "미나 아빠");
            case "daughter": return Loc.T("Mr. Dongsu's daughter", "동수 아저씨 딸");
            default: return Loc.T("The son of the persimmon-tree house", "감나무 집 아들");
        }
    }

    static string Name(string id) => VillagerDB.Get(id)?.name ?? id;
    static Sprite Face(string id) => RiteScenes.Face(id);
    // 손님들은 조금 잿빛으로 왔다가, 달 아래에서 제 빛깔이 됨
    public static Sprite Guest(string id, bool full = false) => PixelArt.Load($"Villagers/{id}_{(full ? 3 : 1)}");

    public static void Create(Scene scene, Material mat)
    {
        if (scene.name == "Farm" && FarmMap.Active)
        {
            Make(scene, "Autumn_Rice", AutumnSpot.Kind.Rice, SpringScenes.PlantAt, mat);
            Make(scene, "Autumn_Salt", AutumnSpot.Kind.Salt, GimjangAt, mat);
            Make(scene, "Autumn_Gimjang", AutumnSpot.Kind.Gimjang, GimjangAt, mat);
            Make(scene, "Autumn_Jar", AutumnSpot.Kind.Jar, JarAt, mat);
        }
        if (scene.name == "Market")
        {
            Make(scene, "Autumn_Song", AutumnSpot.Kind.Song, RiteScenes.PotAt, mat);
            if (!MarketMap.Active) return;
            Make(scene, "Autumn_Mats", AutumnSpot.Kind.Mats, MatsAt, mat);
            Make(scene, "Autumn_Parents", AutumnSpot.Kind.Parents, ParentsAt, mat);
            Make(scene, "Autumn_Daughter", AutumnSpot.Kind.Daughter, DaughterAt, mat);
            Make(scene, "Autumn_Son", AutumnSpot.Kind.Son, HouseAt, mat);
            Make(scene, "Autumn_HouseLight", AutumnSpot.Kind.HouseLight, HouseLitAt, mat);
            Make(scene, "Autumn_Moon", AutumnSpot.Kind.Moon, SummerScenes.TreeAt, mat);
        }
    }

    // 뒷산은 따로 만들어지므로 ForestArea가 부름
    public static void CreateGrave(Transform parent, Material mat) =>
        Make(parent.gameObject.scene, "Autumn_Grave", AutumnSpot.Kind.Grave, GraveAt, mat).transform.SetParent(parent, true);

    static AutumnSpot Make(Scene scene, string name, AutumnSpot.Kind kind, Vector2 at, Material mat)
    {
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = new Vector3(at.x, at.y, 0f);
        AutumnSpot s = go.AddComponent<AutumnSpot>();
        s.Setup(kind, at, mat);
        return s;
    }

    // ---------------------------------------------------------------- 마을 자리 (VillageSpots가 [E]와 안내를 넘겨줌)
    public static string VillageHint(string id)
    {
        if (Data == null) return null;
        if (id == "tree" && Autumn.MoonNow(Story, Today, Hour)) return Loc.T("Everyone's here, waiting for the moon. [E] Sit with them", "다들 모여 달을 기다려요. [E] 같이 앉기");
        if (id == "houseA" && Autumn.SonHere(Story, Today, Hour)) return Loc.T("Someone is standing at the empty house. [E] Go closer", "빈집 앞에 누가 서 있어요. [E] 다가가기");
        return null;
    }

    public static bool TryVillage(string id)
    {
        if (Data == null) return false;
        if (id == "tree" && Autumn.MoonNow(Story, Today, Hour)) { Moon(); return true; }
        if (id == "houseA" && Autumn.SonHere(Story, Today, Hour)) { Letter(); return true; }
        return false;
    }

    // ---------------------------------------------------------------- 성묘 길
    public static void FinishGrave()
    {
        HUD.Say(Name("rosa"), new[]
        {
            Loc.T("(She sets down a cup and one persimmon, and pats the grass flat with her palm, the way you'd smooth a blanket.)", "(할머니가 잔 하나와 감 하나를 놓고, 이불을 다독이듯 손바닥으로 풀을 쓸어 줘요.)"),
            Loc.T("There. Now you can see out again. You always complained about the view.", "자, 이제 앞이 좀 보이지? 맨날 답답하다 그러더니."),
            Loc.T("This is the one I told you about. The one who turns the mill with me. ...See? I'm not by myself.", "여보, 내가 말한 그 사람이여. 방앗간 같이 돌리는. ...봐, 나 혼자 아니여."),
        }, Face("rosa"), () => HUD.Say(Name("theo"), new[]
        {
            Loc.T("(Mr. Dongsu has already started on the next grave over. Nobody knows whose it is. He cuts it just as carefully.)", "(동수 아저씨는 벌써 옆 산소 풀을 베고 있어요. 누구 산소인지는 아무도 몰라요. 그래도 똑같이 정성껏 베요.)"),
        }, Face("theo"), () =>
        {
            Album.Report("rite", "grave");
            SummerScenes.PassTime(60);
            Data.NoteTalk();
            Data.NoteRite(Loc.T("We cut the grass on the back hill. Grandma Boksun introduced me to her husband.", "뒷산 산소의 풀을 베었다. 복순 할머니가 영감님께 나를 소개해 주셨다."));
            Data.ChangeHeart(4f, Loc.T("The path to the grave is clear.", "산소 가는 길이 훤해졌어요."));
            ColorWave.Request(false);
        }));
    }

    // ---------------------------------------------------------------- 송편
    public static void Song()
    {
        HUD.Say(Name("rosa"), new[]
        {
            Loc.T("Wash your hands and sit. A pinch of dough, press a hole with your thumb, fill it, close it.", "손 씻고 앉어. 반죽 요만큼 떼서, 엄지로 꾹 눌러 구멍 내고, 소 넣고, 오므리면 돼."),
            Loc.T("(Mina is making a snail. Hangyeol's come out all exactly the same size. Mrs. Myeongsuk keeps eating the filling.)", "(미나는 달팽이를 만들고 있어요. 한결의 송편은 크기가 전부 똑같아요. 명숙 아주머니는 자꾸 소를 집어 먹어요.)"),
        }, Face("rosa"), () =>
        {
            var options = new string[Autumn.FillingIds.Length];
            for (int i = 0; i < options.Length; i++) options[i] = Autumn.FillingText(Autumn.FillingIds[i]);
            ChoiceMenu.Show(Loc.T("What will you put inside?", "소는 무엇으로 할까요?"), options, i =>
            {
                string filling = Autumn.FillingIds[Mathf.Clamp(i, 0, Autumn.FillingIds.Length - 1)];
                Autumn.FinishSong(Au, filling);
                Sfx.Play("plant");
                HUD.Say(Name("rosa"), new[] { Autumn.FillingLine(filling) }, Face("rosa"), () => HUD.Say(Loc.T("Songpyeon", "송편"), new[]
                {
                    Loc.T("(Yours is supposed to be a half moon. It looks more like an ear. Nobody says so. Then Mina says so.)", "(내 송편은 반달이어야 하는데 귀처럼 생겼어요. 아무도 말하지 않아요. 그러다 미나가 말해요.)"),
                    Loc.T("(Everyone laughs, you too. The lid comes off the steamer and the whole mill smells of pine.)", "(다들 웃어요. 나도요. 시루 뚜껑이 열리자 방앗간 가득 솔잎 냄새가 나요.)"),
                }, null, () =>
                {
                    SummerScenes.PassTime(60);
                    Data.AddItem("Songpyeon", Autumn.Songpyeon);
                    Data.NoteTalk();
                    Data.NoteRite(Loc.T("We shaped songpyeon at the mill. Mine looked like ears. They tasted right.", "방앗간에서 송편을 빚었다. 내 것은 귀처럼 생겼다. 맛은 제대로였다."));
                    Data.ChangeHeart(3f, Loc.T("You made something lopsided, and it was fine.", "못난이를 빚었어요. 그래도 괜찮았어요."));
                }));
            });
        });
    }

    // ---------------------------------------------------------------- 추석 낮: 내려온 사람들
    public static void Parents()
    {
        if (Au.metParents) { HUD.Say(GuestName("minamom"), new[] { Loc.T("We'll be under the big tree tonight. She's already picked where everybody sits.", "저녁에 큰 나무 밑에서 봬요. 누가 어디 앉을지 미나가 벌써 다 정해 놨어요.") }, Guest("minamom")); return; }
        Au.metParents = true;
        HUD.Say(Name("mina"), new[]
        {
            Loc.T("They came! They BOTH came! On the first bus! Look, this is my mom and this is my dad!", "왔어! 둘 다 왔어! 첫차로! 봐, 여기 우리 엄마고 여기 우리 아빠야!"),
        }, Face("mina"), () => HUD.Say(GuestName("minamom"), new[]
        {
            Loc.T("So you're the one from the letters. She writes about you more than about school.", "편지에 나오는 분이시구나. 학교 얘기보다 더 많이 나와요."),
            Loc.T("There's a new pencil mark on the door since the summer. We stood in front of it for quite a while.", "문설주에 여름보다 위로 연필 자국이 하나 더 있더라고요. 둘이 그 앞에 한참 서 있었어요."),
        }, Guest("minamom"), () => HUD.Say(GuestName("minadad"), new[]
        {
            Loc.T("I've still got my work phone on. ...No. You know what? (He holds the button down until the screen goes black.)", "아직 회사 전화를 켜 놨네요. ...아니다. 됐어요. (화면이 까매질 때까지 버튼을 꾹 눌러요.)"),
        }, Guest("minadad"), () =>
        {
            Data.NoteTalk();
            Data.ChangeHeart(2f, Loc.T("Mina is holding two hands at once.", "미나가 양손에 한 사람씩 잡고 있어요."));
        })));
    }

    public static void Daughter()
    {
        if (Au.metDaughter) { HUD.Say(GuestName("daughter"), new[] { Loc.T("He's inside looking for the good cups. He's been looking for twenty minutes. I'm letting him.", "아빠 안에서 좋은 잔 찾고 있어요. 이십 분째요. 그냥 두려고요.") }, Guest("daughter")); return; }
        Au.metDaughter = true;
        HUD.Say(GuestName("daughter"), new[]
        {
            Loc.T("Oh, hello. You must be the one who helped him write. I could tell. He's never used a comma in his life.", "아, 안녕하세요. 편지 같이 써 주신 분이죠? 티가 났어요. 아빠는 평생 쉼표를 찍어 본 적이 없거든요."),
            Loc.T("I said \"I'm thinking of coming\" because I was scared he'd say \"suit yourself\". He said \"suit yourself\". Then he swept the whole street.", "'갈까 해'라고 한 건, '알아서 해라' 할까 봐 무서워서였어요. '알아서 해라' 하더니, 골목을 다 쓸어 놨더라고요."),
        }, Guest("daughter"), () => HUD.Say(Name("theo"), new[]
        {
            Loc.T("...It was dusty.", "...먼지가 많아서 쓸었다."),
        }, Face("theo"), () =>
        {
            Data.NoteTalk();
            Data.ChangeHeart(2f, Loc.T("The hardware store street is very clean today.", "오늘 철물점 앞 골목이 유난히 깨끗해요."));
        }));
    }

    // 감나무 집: 한결이 맡아 둔 편지
    static void Letter()
    {
        if (!Autumn.LetterNow(Story, Today, Hour))
        {
            HUD.Say(GuestName("houseson"), new[] { Loc.T("I think I'll light the stove tonight. Just to see if it still draws.", "오늘 밤엔 아궁이에 불을 좀 넣어 보려고요. 아직 드는지.") }, Guest("houseson"));
            return;
        }
        bool kept = Story.IsUnlocked("letter_kept");
        HUD.Say(GuestName("houseson"), new[]
        {
            Loc.T("I only meant to look from the road. It's been eleven years. The tree's got so big.", "길에서 보기만 하고 가려고 했어요. 십일 년 만이에요. 나무가 많이 컸네요."),
        }, Guest("houseson"), () => HUD.Say(Name("hangyeol"), new[]
        {
            kept ? Loc.T("(Hangyeol takes the envelope out of the bag with both hands. It has been in the inside pocket all this time.)", "(한결이 가방에서 봉투를 꺼내 두 손으로 내밀어요. 여름부터 내내 안주머니에 있던 봉투예요.)")
                 : Loc.T("(Hangyeol takes an envelope out of the bag with both hands. \"Addressee unknown\", stamped three times.)", "(한결이 가방에서 봉투를 꺼내 두 손으로 내밀어요. '수취인 불명' 도장이 세 번 찍혀 있어요.)"),
            Loc.T("This came back to us. It's yours. I'm sorry it's late.", "돌아온 편지예요. 받으실 분은 여기 계시고요. 늦어서 죄송합니다."),
        }, Face("hangyeol"), () => HUD.Say(Loc.T("The letter", "편지"), new[]
        {
            Loc.T("\"The persimmons came in heavy this year. You needn't come if you're busy. I've left the ones at the very top, the way you like. - Mother\"", "\"올해 감이 많이 열렸다. 바쁘면 안 와도 된다. 꼭대기 것은 너 좋아하는 거라 남겨 뒀다. - 엄마가\""),
            Loc.T("(He reads it, folds it, and looks up at the top of the tree for a long time. There are still persimmons there.)", "(다 읽고, 접고, 나무 꼭대기를 오래 올려다봐요. 거기 아직 감이 달려 있어요.)"),
        }, null, () => HUD.Say(GuestName("houseson"), new[]
        {
            Loc.T("...There's a bus at six. I think I'll miss it.", "...여섯 시 버스가 있는데요. 놓쳐야겠네요."),
        }, Guest("houseson"), () =>
        {
            Au.letterGiven = Au.sawLetter = true;
            Story.Unlock("letter_given");
            Data.NoteTalk();
            Data.NoteRite(Loc.T("The letter Hangyeol kept reached the persimmon-tree house. Eleven years late, and just in time.", "한결이 맡아 둔 편지가 감나무 집에 닿았다. 십일 년 늦게, 그리고 딱 맞게."));
            Data.ChangeHeart(4f, Loc.T("A letter arrived.", "편지가 도착했어요."));
        }))));
    }

    // ---------------------------------------------------------------- 추석 저녁: 달맞이
    static void Moon()
    {
        var first = new List<string>
        {
            Loc.T("Shove over, make room, make room! I can't remember when this bench was last full.", "좀 붙어 앉아요, 붙어! 이 평상이 마지막으로 꽉 찬 게 언제여? 기억도 안 나네."),
            Loc.T("(It comes up behind the hill, bigger than you expected. The talking stops all by itself.)", "(산 너머로 달이 올라와요. 생각보다 훨씬 커요. 말소리가 저절로 멎어요.)"),
        };
        SummerScenes.SitDown(SummerScenes.TreeAt + new Vector2(0.3f, -0.35f), Name("mayor"), first.ToArray(), Face("mayor"), 0, () =>
            PixelHUD.ShowView(new List<string> { "chuseok_moon" },
                Loc.T("<color=#ffd84a>The harvest moon</color>   One more window is lit than in winter.", "<color=#ffd84a>한가위 보름달</color>   불 켜진 창이 겨울보다 하나 더 많아요."),
                Loc.T("[E] Continue", "[E] 계속"), () =>
                    HUD.Say(Loc.T("Chuseok", "추석"), Autumn.MoonLines(Story), null, () => HUD.Say(Name("mina"), new[]
                    {
                        Loc.T("(Mina is asleep across two laps. Nobody moves, so as not to wake her.)", "(미나는 두 사람 무릎에 걸쳐 잠들었어요. 깨울까 봐 아무도 움직이지 않아요.)"),
                    }, Face("mina"), EndMoon))));
    }

    static void EndMoon()
    {
        Au.moonDone = true;
        Au.letterGiven = true;
        Story.Unlock("letter_given");
        Album.Report("rite", "moon");
        SummerScenes.PassTime(60);
        Data.NoteRest();
        Data.NoteTalk();
        Data.NoteRite(Loc.T("Chuseok. We watched the moon, all of us squeezed onto one bench. I couldn't think of anything to wish for.", "추석. 평상 하나에 다 같이 끼어 앉아 달을 봤다. 빌 소원이 떠오르지 않았다."));
        Data.ChangeHeart(5f, Loc.T("The bench was full.", "평상이 꽉 찼어요."));
        ColorWave.Request(true);
    }

    // ---------------------------------------------------------------- F-3c: 소나기
    public static void FinishGather()
    {
        AutumnState a = Au;
        bool mine = Autumn.TakeInMat(a);
        GameTimeManager t = GameTimeManager.instance;
        if (t != null && t.hour < Autumn.ShowerFrom) t.SetTime(t.day, Autumn.ShowerFrom, 0f);
        Sfx.Play("door_slide", 0.5f);
        HUD.Say(Name("mayor"), new[]
        {
            Loc.T("That's the last one! In, in, under the eaves! (The first drop lands on the back of your hand. Then all the others.)", "마지막이다! 안으로, 처마 밑으로! (첫 방울이 손등에 떨어져요. 그리고 나머지가 한꺼번에 와요.)"),
            Loc.T("Three o'clock on the dot. What did I say? This knee.", "세 시 정각. 내 뭐라 했나? 이 무릎이."),
        }, Face("mayor"), () => HUD.Say(Name("rosa"), new[]
        {
            Loc.T("(Everyone stands in a row, shoulder to shoulder, out of breath, watching the rain hit the empty yard.)", "(다들 처마 밑에 한 줄로 서서, 숨을 고르며 빈 마당에 비 오는 걸 봐요. 어깨가 서로 닿아요.)"),
            mine ? Loc.T("Yours? I took yours in on my way here. You were running to ours, so somebody had to run to yours.", "자네 것? 오는 길에 내가 걷어 놨어. 자네가 우리 것 걷으러 뛰는데, 자네 것은 누가 걷겠어.")
                 : Loc.T("You came running for chilies that weren't even yours. ...That's how it's done. That's all there is to it.", "자네 것도 아닌데 뛰어왔네. ...그러면 된 거여. 사는 게 별거 없어."),
        }, Face("rosa"), () =>
        {
            Album.Report("rite", "shower");
            Data.NoteTalk();
            Data.NoteRite(Loc.T("We got the village chilies in one minute before the rain. We stood under the eaves and nobody was in a hurry.", "비 오기 일 분 전에 마을 고추를 다 걷었다. 처마 밑에 나란히 서 있는데 아무도 바쁘지 않았다."));
            Data.ChangeHeart(4f, Loc.T("Not one chili got wet.", "젖은 고추가 하나도 없어요."));
        }));
    }

    // ---------------------------------------------------------------- F-3c: 햅쌀 떡 (방앗간 시루)
    public static bool CanSteam => Data != null && Autumn.CanSteam(Story, Data.HasItem("New Rice"), Data.HasItem("New Rice Tteok"));

    public static void Steam()
    {
        int n = Autumn.Steam(Au);
        Data.RemoveItem("New Rice", 1);
        Data.AddItem("New Rice Tteok", n);
        Sfx.Play("water", 0.6f);
        HUD.Say(Name("rosa"), new[]
        {
            Loc.T("New rice! Rice, red bean, rice, red bean. Don't press it down. It has to breathe.", "햅쌀이네! 쌀, 팥, 쌀, 팥. 꾹꾹 누르지 말어. 숨을 쉬어야 익어."),
            Loc.T($"(The lid comes off. {n} plate(s).) The first steamer isn't for eating. It's for the neighbors. Hold a plate and knock.", $"(시루 뚜껑이 열려요. {n}접시.) 첫 시루는 우리가 먹는 거 아니여. 이웃한테 돌리는 거지. 한 접시 들고 가서 말 걸어 봐."),
        }, Face("rosa"));
    }

    // 떡을 들고 말을 걸었을 때 (Villager.Talk). 처리했으면 true
    public static bool TryBring(VillagerDef d, string held)
    {
        if (held != "New Rice Tteok" || !Data.HasItem(held) || !Autumn.CanBring(Story, d.id)) return false;
        HUD.Ask(d.name, Loc.T("(Hand over a plate of new-rice tteok?)", "(햅쌀 떡 한 접시를 건넬까요?)"), Face(d.id), () =>
        {
            Data.RemoveItem(held, 1);
            bool all = Autumn.Bring(Au, d.id);
            ItemStack back = Autumn.PlateBack(d.id);
            Data.AddItem(back.itemName, back.count);
            Data.AddKindness(1);
            HUD.Say(d.name, new[]
            {
                Autumn.PlateLine(d.id),
                "<color=#9dff9d>" + Loc.T("On the plate:", "접시에 담긴 것:") + $"</color> {ItemNames.Display(back.itemName)} x{back.count}   ({Au.tteokTo.Count}/{Autumn.TteokHomes})",
            }, Face(d.id), () =>
            {
                Album.Report("rite", "tteok");
                Data.ChangeHeart(1f, null);
                if (!all) return;
                Data.NoteRite(Loc.T("I took new-rice tteok to every house. Six plates went out, six came back, and not one was empty.", "햅쌀 떡을 집집마다 돌렸다. 접시 여섯 개가 나가서 여섯 개가 돌아왔다. 빈 접시는 하나도 없었다."));
                Data.ChangeHeart(4f, Loc.T("Six plates went out. Six came back. Not one was empty.", "접시 여섯 개가 나가서, 여섯 개가 돌아왔어요. 빈 접시는 하나도 없었어요."));
            });
        }, null, Loc.T("Hand it over", "건네기"), Loc.T("Not now", "나중에"));
        return true;
    }

    // ---------------------------------------------------------------- 벼 베기
    public static void FinishRice()
    {
        HUD.Say(Name("mayor"), new[]
        {
            Loc.T("That's the last sheaf! Look at it. We put that in with our own hands, and stood it up when it fell.", "마지막 단이다! 봐라, 저거 우리 손으로 심고, 쓰러진 거 세워 놓은 거여."),
            Loc.T("Didn't I tell you? What you plant in spring, you cut in autumn.", "내 뭐라 했나. 봄에 심은 건 가을에 거둔다 안 했나."),
        }, Face("mayor"), () => HUD.Say(Loc.T("Rice harvest", "벼 베기"), new[]
        {
            Autumn.HopeGrown(Story.spring.hope),
            Loc.T("(Everyone eats on the levee: rice, soup, somebody's radish kimchi. The paddy looks very wide with nothing standing in it.)", "(다들 논두렁에 앉아 밥을 먹어요. 밥, 국, 누군가의 깍두기. 다 베고 난 논은 아주 넓어 보여요.)"),
        }, null, () =>
        {
            Album.Report("rite", "rice_cut");
            SummerScenes.PassTime(60);
            Data.hunger = Data.maxHunger;
            Data.NoteMeal();
            Data.AddItem("New Rice", Autumn.NewRice);
            Data.NoteRite(Loc.T("We cut the rice we planted in spring. My arms ache. It's a good ache.", "봄에 심은 벼를 베었다. 팔이 쑤신다. 기분 좋게 쑤신다."));
            Data.ChangeHeart(5f, Loc.T("What you planted came in.", "심은 것이 돌아왔어요."));
            Data.UpdateAllUI();
            ColorWave.Request(true);
        }));
    }

    // ---------------------------------------------------------------- 김장
    public static void FinishSalt()
    {
        var lines = new List<string>();
        int mine = Mathf.Min(Data.GetCount("Napa Cabbage"), Autumn.CabbageMax);   // F-3c: 내 배추
        if (mine > 0)
        {
            Data.RemoveItem("Napa Cabbage", mine);
            Au.myCabbage = mine;
            lines.Add(Loc.T($"(You add your own: {mine} from the field. She raps one with a knuckle and listens.) Hear that? Full to the middle. You grew this?", $"(밭에서 키운 내 배추 {mine}포기도 넣어요. 할머니가 하나를 똑똑 두드려 봐요.) 들리지? 속이 꽉 찼어. 이걸 자네가 키웠다고?"));
        }
        lines.AddRange(new[]
        {
            Loc.T("Now leave them be. They have to lie down in the salt all night before they'll bend. You can't rush a cabbage.", "이제 놔둬. 소금물에 밤새 누워 있어야 숨이 죽어. 배추는 재촉한다고 되는 게 아니여."),
            Loc.T("(Mrs. Myeongsuk says she'll come by at midnight to turn them. The village head says he will. In the end everyone comes.)", "(명숙 아주머니가 한밤중에 뒤집으러 오겠대요. 이장님은 자기가 오겠대요. 결국 다들 오기로 해요.)"),
        });
        HUD.Say(Name("rosa"), lines.ToArray(), Face("rosa"), () =>
        {
            SummerScenes.PassTime(60);
            Data.NoteRite(Loc.T("My yard is full of salted cabbages. Tomorrow is kimjang.", "마당이 절인 배추로 가득하다. 내일은 김장이다."));
            Data.ChangeHeart(2f, Loc.T("The cabbages are resting. So can you.", "배추도 쉬어요. 나도 쉬어요."));
        });
    }

    public static void FinishGimjang()
    {
        var lines = new List<string>
        {
            Loc.T("(Mrs. Myeongsuk tears off a yellow inner leaf, wraps it round a slice of hot pork, and puts it in your mouth before you can say anything.)", "(명숙 아주머니가 노란 속잎을 뜯어 뜨거운 수육을 싸더니, 뭐라 할 새도 없이 입에 쏙 넣어 줘요.)"),
        };
        if (Au.saltMissed) lines.Add(Loc.T("(\"These are the ones we turned for you at midnight,\" she says. \"You were snoring.\")", "(\"밤중에 우리가 뒤집어 준 게 이거야.\" 하고 웃어요. \"코 골던데.\")"));
        if (Data.HasItem("Gochugaru"))                                             // F-3c: 내가 말린 고춧가루
        {
            Data.RemoveItem("Gochugaru", 1);
            Au.myPowder = true;
            lines.Add(Loc.T("This is your chili, isn't it? I can tell. It's got sun in it.", "이거 자네 고추지? 딱 알겠네. 볕 맛이 나."));
        }
        lines.Add(Loc.T("Good? Of course it's good. It's got everybody's hands in it.", "맛있지? 당연하지. 몇 사람 손이 들어갔는데."));
        Sfx.Play("eat");
        HUD.Say(Name("myeong"), lines.ToArray(), Face("myeong"), () => HUD.Say(Name("rosa"), new[]
        {
            Loc.T("One more thing before we bury the jar. We all do it. You write a line to next year's you, and it stays in the ground with the kimchi.", "독 묻기 전에 하나 더. 우리 다 하는 거여. 내년의 자네한테 한 줄 써서, 김치랑 같이 묻어 두는 거."),
            Loc.T("Next kimjang, you dig them both up. One's always sourer than you remember. It isn't always the kimchi.", "내년 김장 날 같이 꺼내 봐. 하나는 꼭 생각보다 시어져 있어. 그게 늘 김치인 건 아니고."),
        }, Face("rosa"), () => WriteLetter(false)));
    }

    // 놓쳤을 때: 담장 밑 김장독 옆의 빈 종이
    public static void WriteAlone() =>
        HUD.Say(Loc.T("The kimjang jar", "김장독"), new[]
        {
            Loc.T("(You lift the stone. The sheet is still blank, and somebody has left a pencil stub with it.)", "(돌을 들어 봐요. 종이는 아직 비어 있고, 누가 몽당연필도 하나 같이 두었어요.)"),
        }, null, () => WriteLetter(true));

    static void WriteLetter(bool alone)
    {
        var options = new string[Autumn.LetterIds.Length];
        for (int i = 0; i < options.Length; i++) options[i] = Autumn.LetterText(Autumn.LetterIds[i]);
        ChoiceMenu.Show(Loc.T("One line to next year's you.", "내년의 나에게 한 줄."), options, i =>
        {
            string id = Autumn.LetterIds[Mathf.Clamp(i, 0, Autumn.LetterIds.Length - 1)];
            string text = Autumn.LetterText(id);
            if (alone) Autumn.WriteAlone(Au, id, Today); else Autumn.FinishGimjang(Au, id, Today);
            Sfx.Play("jar_lid");
            HUD.Say(Loc.T("The kimjang jar", "김장독"), new[]
            {
                Loc.T($"(\"{text}\" You fold it small and slide it under the flat stone.)", $"('{text}' 작게 접어서 납작한 돌 밑에 넣어요.)"),
                alone ? Loc.T("(You press the stone down. Your own handwriting, waiting for you.)", "(돌을 꾹 눌러요. 내 글씨가 나를 기다리고 있을 거예요.)")
                      : Loc.T("(Everyone tramps the dirt down round the jar. Then they all go quiet and look at it, as if it might say something.)", "(다 같이 독 둘레의 흙을 꾹꾹 밟아요. 그러고는 다들 조용히 독을 봐요. 무슨 말이라도 할 것처럼.)"),
            }, null, () =>
            {
                if (!alone)
                {
                    SummerScenes.PassTime(60);
                    Data.hunger = Data.maxHunger;
                    Data.NoteMeal();
                    Data.NoteTalk();
                    Data.AddItem("Kimchi", Autumn.KimchiMade(Au));
                    Album.Report("rite", "gimjang");
                }
                Data.NoteRite(alone ? Loc.T($"I wrote to next year's me: \"{text}\"", $"내년의 나에게 썼다. '{text}'")
                                    : Loc.T($"Kimjang in my own yard. I buried a line for next year's me: \"{text}\"", $"우리 집 마당에서 김장을 했다. 내년의 나에게 한 줄 묻어 두었다. '{text}'"));
                Data.ChangeHeart(alone ? 3f : 6f, alone ? Loc.T("Something is waiting for you next year.", "내년에 기다리는 게 하나 생겼어요.") : Loc.T("The year is in the jar.", "한 해가 독 안에 들었어요."));
                Data.UpdateAllUI();
                ColorWave.Request(!alone);
                if (!alone) StoryEvents.CheckEnding();
            });
        });
    }
}

// 가을 자리 하나
public class AutumnSpot : MonoBehaviour
{
    public enum Kind { Grave, Song, Parents, Daughter, Son, HouseLight, Moon, Rice, Salt, Gimjang, Jar, Mats }
    Kind kind;
    Vector2 at;
    Material mat;
    SpriteRenderer view;
    BoxCollider2D feet;
    bool hinted;
    string lastHint;
    readonly List<SpriteRenderer> crowd = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> bits = new List<SpriteRenderer>();

    static DataManager Data => DataManager.instance;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;

    // 이웃: 할머니, 동수, 미나, 명숙, 이장님, 한결 (SummerScenes.Crowd 순서). 손님: 미나 엄마, 아빠, 동수 딸, 감나무 집 아들
    static readonly string[] Guests = { "minamom", "minadad", "daughter", "houseson" };
    static readonly Vector2 No = new Vector2(-999f, 0f);
    static readonly Vector2[] GraveCrowd = { new Vector2(1.45f, 0.1f), new Vector2(-1.05f, 0.7f), new Vector2(-1.5f, -0.9f), new Vector2(-2.3f, -0.6f), new Vector2(2.0f, -0.9f), new Vector2(-1.7f, -1.7f) };
    static readonly Vector2[] SongCrowd = { new Vector2(1.3f, 0.2f), No, new Vector2(-1.25f, -0.1f), new Vector2(-1.95f, 0.25f), No, new Vector2(2.05f, 0.0f) };
    static readonly Vector2[] MoonCrowd = { new Vector2(-1.1f, -0.25f), new Vector2(1.9f, -0.2f), new Vector2(-3.5f, -0.3f), new Vector2(-1.9f, -0.2f), new Vector2(3.1f, 0.45f), new Vector2(4.2f, -0.3f) };
    static readonly Vector2[] MoonGuests = { new Vector2(-4.25f, -0.2f), new Vector2(-2.75f, -0.2f), new Vector2(2.65f, -0.35f), new Vector2(5.0f, -0.2f) };
    static readonly Vector2[] RiceCrowd = { new Vector2(-3.95f, 0.1f), new Vector2(-3.25f, 0.2f), new Vector2(2.2f, 0.15f), new Vector2(3.3f, 0.05f), new Vector2(4.4f, 0.1f), new Vector2(-4.65f, 0f) };
    static readonly Vector2[] YardCrowd = { new Vector2(1.75f, 0.05f), new Vector2(-1.55f, 0.85f), new Vector2(-1.55f, -0.35f), new Vector2(0.75f, 0.75f), new Vector2(-0.8f, 0.8f), new Vector2(2.5f, 0.5f) };
    static readonly Vector2[] MatsCrowd = { new Vector2(0.95f, 0.05f), new Vector2(-3.0f, 0.3f), new Vector2(2.95f, 0.0f), new Vector2(-3.75f, 0f), new Vector2(-0.95f, 0.05f), new Vector2(3.7f, 0.2f) };   // 장날 노점(위쪽)과 겹치지 않게 옆으로 한 줄
    static readonly Vector2[] WeedAt = { new Vector2(-1.35f, -0.1f), new Vector2(-0.6f, -0.55f), new Vector2(0.35f, -0.5f), new Vector2(1.05f, -0.75f), new Vector2(-0.1f, -1.1f) };

    public void Setup(Kind k, Vector2 pos, Material material)
    {
        kind = k; at = pos; mat = material;
        view = AreaKit.SpriteAt(transform, "Art", null, at, kind == Kind.HouseLight ? -40 : 6, mat);
        Vector2 size = kind == Kind.Grave ? new Vector2(1.7f, 0.5f) : kind == Kind.Song ? new Vector2(1.6f, 0.3f) : kind == Kind.Salt || kind == Kind.Gimjang ? new Vector2(1.9f, 0.35f) : Vector2.zero;
        if (size != Vector2.zero)
        {
            feet = gameObject.AddComponent<BoxCollider2D>();
            feet.size = size;
            feet.offset = new Vector2(0f, size.y * 0.5f);
        }
        if (kind == Kind.HouseLight) NightGlow.Add(gameObject, view, "housea_lit", new Vector2(0f, 0.3f), 3.0f, 0.75f, NightLight.WindowColor, 0f);

        Vector2[] spots = Spots();
        if (spots != null) for (int i = 0; i < spots.Length; i++) crowd.Add(Person("Crowd_" + i, spots[i]));
        if (kind == Kind.Moon) for (int i = 0; i < MoonGuests.Length; i++) crowd.Add(Person("Guest_" + i, MoonGuests[i]));
        if (kind == Kind.Parents) { crowd.Add(Person("Mom", new Vector2(-0.75f, 0f))); crowd.Add(Person("Mina", new Vector2(0f, -0.15f))); crowd.Add(Person("Dad", new Vector2(0.75f, 0f))); }
        if (kind == Kind.Daughter) crowd.Add(Person("Daughter", Vector2.zero));
        if (kind == Kind.Son) { crowd.Add(Person("Son", new Vector2(0.15f, 0.25f))); crowd.Add(Person("Hangyeol", new Vector2(1.0f, -0.55f))); }
        Refresh();
    }

    Vector2[] Spots()
    {
        switch (kind)
        {
            case Kind.Grave: return GraveCrowd;
            case Kind.Song: return SongCrowd;
            case Kind.Moon: return MoonCrowd;
            case Kind.Rice: return RiceCrowd;
            case Kind.Mats: return MatsCrowd;
            case Kind.Salt:
            case Kind.Gimjang: return YardCrowd;
            default: return null;
        }
    }

    SpriteRenderer Person(string name, Vector2 off)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        go.transform.position = new Vector3(at.x + off.x, at.y + off.y + 0.45f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        if (mat != null) sr.sharedMaterial = mat;
        sr.sortingOrder = 10;
        sr.enabled = false;
        return sr;
    }

    // 지금 이 자리에 무언가 벌어지고 있는지 (그림·사람·[E])
    bool Now()
    {
        StoryState s = Data.story;
        switch (kind)
        {
            case Kind.Grave: return Autumn.GraveNow(s, Today, Hour);
            case Kind.Song: return Autumn.SongNow(s, Today, Hour);
            case Kind.Parents: return Autumn.GuestsNow(s, Today, Hour) && s.Get("mina").met;
            case Kind.Daughter: return Autumn.GuestsNow(s, Today, Hour) && s.Get("theo").met;
            case Kind.Son: return Autumn.SonHere(s, Today, Hour);
            case Kind.HouseLight: return Autumn.HouseLit(s, Today, Hour);
            case Kind.Moon: return Autumn.MoonNow(s, Today, Hour);
            case Kind.Rice: return Autumn.RiceNow(s, Today, Hour);
            case Kind.Mats: return Autumn.VillageMats(s, Today, Hour, Data.raining);
            case Kind.Salt: return Autumn.SaltNow(s, Today, Hour);
            case Kind.Gimjang: return Autumn.GimjangNow(s, Today, Hour);
            default: return Autumn.JarBuried(s);
        }
    }

    string Art(bool now)
    {
        StoryState s = Data.story;
        if (kind == Kind.Grave) return Autumn.GraveClean(s) ? "grave_clean" : s.forest != null && s.forest.treeAwake ? "grave_weedy" : "grave_weedy_gray";   // 산소는 늘 거기 있음
        if (!now) return null;
        switch (kind)
        {
            case Kind.Song: return "songpyeon_tray";
            case Kind.HouseLight: return "housea_lit";
            case Kind.Salt: return "gimjang_salt";
            case Kind.Gimjang: return "gimjang_table";
            case Kind.Jar: return "kimchi_jar";
            default: return null;
        }
    }

    bool wasOn, gathering;
    void Refresh()
    {
        if (Data == null) return;
        StoryState s = Data.story;
        bool now = Now() || (wasOn && crowd.Count > 0 && RiteScenes.Talking);   // 일이 끝나도 이야기하는 동안은 이웃들이 그대로
        wasOn = now;
        gathering = kind == Kind.Mats && ((Hour >= Autumn.ShowerFrom - 2 && Autumn.GatherNow(s, Today, Hour)) || (gathering && RiteScenes.Talking));   // 고추 걷는 날에만 모임
        string key = Art(now);
        if (key == null) view.sprite = null; else AreaKit.SetSprite(view, key, at);
        if (feet != null) feet.enabled = key != null;

        if (kind == Kind.Parents) { Show(0, now, AutumnScenes.Guest("minamom")); Show(1, now, RiteScenes.Face("mina")); Show(2, now, AutumnScenes.Guest("minadad")); }
        else if (kind == Kind.Daughter) Show(0, now, AutumnScenes.Guest("daughter"));
        else if (kind == Kind.Son) { Show(0, now, AutumnScenes.Guest("houseson")); Show(1, now && s.Get("hangyeol").met, RiteScenes.Face("hangyeol")); }
        else
        {
            for (int i = 0; i < crowd.Count; i++)
            {
                if (i >= SummerScenes.Crowd.Length) { Show(i, now, AutumnScenes.Guest(Guests[i - SummerScenes.Crowd.Length], true)); continue; }
                string id = SummerScenes.Crowd[i];
                bool on = now && s.Get(id).met && (kind != Kind.Song || System.Array.IndexOf(Autumn.SongGuests, id) >= 0) && (kind != Kind.Mats || gathering);
                bool sits = (kind == Kind.Moon && id == "mayor") || (kind == Kind.Gimjang && id != "theo" && id != "mayor");
                Sprite seated = on && sits ? PixelArt.Load($"Villagers/{id}_sit_{Neighbors.Stage(VillagerDB.Get(id), s.Get(id))}") : null;
                Show(i, on, seated != null ? seated : RiteScenes.Face(id));
            }
        }

        if (kind == Kind.Grave) Bits(now, Autumn.GraveSteps, i => i < s.autumn.weeds ? null : "grave_weeds", i => at + WeedAt[i]);
        if (kind == Kind.Mats) Bits(now, Autumn.ShowerSteps - 1, i => i < s.autumn.gathered ? "pepper_basket" : i == 1 ? "village_mat_1" : "village_mat_0", i => at + new Vector2(-1.9f + i * 1.9f, 0f));
        if (kind == Kind.Rice) Bits(now, Autumn.RiceSteps, i => i < s.autumn.cut ? "rice_sheaf" : "rice_ripe", i => at + new Vector2(-1.6f + i * 0.8f, -1.2f));
    }

    void Show(int i, bool on, Sprite sprite)
    {
        crowd[i].enabled = on && sprite != null;
        if (on) crowd[i].sprite = sprite;
    }

    void Bits(bool now, int count, System.Func<int, string> key, System.Func<int, Vector2> where)
    {
        while (now && bits.Count < count) bits.Add(AreaKit.SpriteAt(transform, "Bit", null, at, 7, mat));
        for (int i = 0; i < bits.Count; i++)
        {
            string k = now ? key(i) : null;
            bits[i].enabled = k != null;
            if (k != null) AreaKit.SetSprite(bits[i], k, where(i));
        }
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % 30 == 0) Refresh();
        if (kind == Kind.Son || kind == Kind.Moon || kind == Kind.HouseLight) return;       // [E]는 VillageSpots가 넘겨줌
        PlayerAction p = PlayerAction.instance;
        if (p == null || HUD.DialogueOpen || !(Now() || kind == Kind.Grave)) return;
        float reach = kind == Kind.Grave ? 1.7f : kind == Kind.Daughter ? 0.9f : kind == Kind.Jar ? 1.1f : 1.5f;
        if (Vector2.Distance(p.transform.position, at + new Vector2(0f, kind == Kind.Jar ? 0.4f : 0f)) > reach) return;
        string hint = Hint();
        if (!hinted || hint != lastHint) { hinted = true; lastHint = hint; HUD.Toast(hint, 2.6f); }
        if ((Villager.InRange != null && kind != Kind.Daughter) || !AreaKit.PressedE()) return;
        Use();
        Refresh();
    }

    string Hint()
    {
        StoryState s = Data.story;
        switch (kind)
        {
            case Kind.Grave:
                return Autumn.GraveNow(s, Today, Hour) ? Loc.T("Knee-high grass all around the grave. [E] Cut it", "산소 둘레에 무릎까지 자란 풀. [E] 베기")
                     : Loc.T("A small round mound under the trees. [E] Look", "나무 아래 작고 둥근 봉분. [E] 보기");
            case Kind.Song: return Loc.T("Dough, fillings, pine needles. [E] Shape songpyeon", "반죽과 소와 솔잎. [E] 송편 빚기");
            case Kind.Parents: return Loc.T("Mina, and two people you don't know. [E] Say hello", "미나와, 처음 보는 두 사람. [E] 인사하기");
            case Kind.Daughter: return Loc.T("Someone new in front of the hardware store. [E] Say hello", "철물점 앞에 처음 보는 사람. [E] 인사하기");
            case Kind.Mats:
                return Autumn.GatherNow(s, Today, Hour) ? Loc.T("Rain at three, and the chilies are still out! [E] Bring them in", "세 시에 비가 온다는데 고추가 그대로예요! [E] 걷기")
                     : Loc.T("The whole village's chilies, out in the sun. [E] Look", "온 마을 고추가 볕을 쬐고 있어요. [E] 보기");
            case Kind.Rice: return Loc.T("Ripe rice, bowing. [E] Cut a sheaf", "고개 숙인 벼. [E] 한 단 베기");
            case Kind.Salt: return Loc.T("Cabbages, brine, a sack of salt. [E] Salt one", "배추와 소금물, 소금 한 자루. [E] 절이기");
            case Kind.Gimjang: return Loc.T("Everyone's sleeves are rolled up. [E] Stuff a cabbage", "다들 소매를 걷었어요. [E] 속 넣기");
            default: return Autumn.CanWriteAlone(s) ? Loc.T("The kimjang jar, and a blank sheet under a stone. [E] Write", "김장독, 돌 밑에 빈 종이. [E] 쓰기") : Loc.T("The kimjang jar, buried to its neck. [E] Look", "목까지 묻힌 김장독. [E] 보기");
        }
    }

    void Use()
    {
        StoryState s = Data.story;
        AutumnState a = s.autumn;
        switch (kind)
        {
            case Kind.Grave:
                if (!Autumn.GraveNow(s, Today, Hour))
                {
                    HUD.Toast(Autumn.GraveClean(s) ? Loc.T("The grass is short and even. From here you can see the whole village.", "풀이 짧고 고르게 깎여 있어요. 여기서는 마을이 다 내려다보여요.")
                                                   : Loc.T("An old grave, overgrown. Someone set a flat stone in front of it, carefully, a long time ago.", "풀에 덮인 오래된 산소. 오래전에 누군가 앞에 납작한 돌을 반듯하게 놓아 두었어요."), 3.5f);
                    return;
                }
                if (!Data.UseEnergy(2f)) return;
                bool clear = Autumn.CutWeed(a);
                Sfx.Play("harvest");
                PlayerPixelAnimator.PlayAction("harvest", at);
                string[] cuts =
                {
                    Loc.T("You take a handful and cut low. The smell of green comes up all at once.", "한 줌 쥐고 낮게 베어요. 풀 냄새가 확 올라와요."),
                    Loc.T("A grasshopper leaves in a hurry. Sorry.", "메뚜기 한 마리가 급히 이사를 가요. 미안."),
                    Loc.T("Mr. Dongsu fixes your grip without a word.", "동수 아저씨가 말없이 낫 쥔 손을 고쳐 줘요."),
                };
                HUD.Toast(cuts[(a.weeds - 1) % cuts.Length] + $"  ({a.weeds}/{Autumn.GraveSteps})", 2.2f);
                if (clear) AutumnScenes.FinishGrave();
                return;
            case Kind.Mats:
                if (!Autumn.GatherNow(s, Today, Hour))
                {
                    HUD.Toast(Loc.T("Nobody knows whose is whose any more. Nobody minds.", "어느 게 누구 것인지 이제 아무도 몰라요. 아무도 신경 안 쓰고요."), 3f);
                    return;
                }
                if (!Data.UseEnergy(2f)) return;
                bool inside = Autumn.Gather(a);
                Sfx.Play("harvest");
                PlayerPixelAnimator.PlayAction("harvest", at);
                string[] runs =
                {
                    Loc.T("Lift the four corners and pour. They rustle like paper.", "네 귀를 들어서 바구니에 쏟아요. 종이처럼 바스락거려요."),
                    Loc.T("The wind turns cool all at once. Faster, faster.", "바람이 갑자기 서늘해져요. 빨리, 빨리."),
                    Loc.T("The last mat. You've each got a corner.", "마지막 멍석. 한 귀퉁이씩 잡아요."),
                    Loc.T("Two chilies got away. Mina is chasing them.", "고추 두 개가 굴러가요. 미나가 쫓아가요."),
                };
                HUD.Toast(runs[(a.gathered - 1) % runs.Length] + $"  ({a.gathered}/{Autumn.ShowerSteps})", 2.2f);
                if (inside) AutumnScenes.FinishGather();
                return;
            case Kind.Song: AutumnScenes.Song(); return;
            case Kind.Parents: AutumnScenes.Parents(); return;
            case Kind.Daughter: AutumnScenes.Daughter(); return;
            case Kind.Rice:
                if (!Data.UseEnergy(2f)) return;
                bool all = Autumn.CutRice(a);
                Sfx.Play("harvest");
                PlayerPixelAnimator.PlayAction("harvest", at);
                string[] calls =
                {
                    Loc.T("Grab, pull, cut. The stalks give with a crisp little sound.", "쥐고, 당기고, 싹둑. 사각 소리가 나요."),
                    Loc.T("Twist a few straws, wrap them round, tuck the end in. A sheaf.", "짚 몇 가닥을 꼬아 한 바퀴 두르고 끝을 꽂아요. 한 단."),
                    Loc.T("Down the row somebody starts singing. Somebody else knows the second verse.", "저쪽 줄에서 누가 노래를 시작해요. 이절은 다른 사람이 알아요."),
                };
                HUD.Toast(calls[(a.cut - 1) % calls.Length] + $"  ({a.cut}/{Autumn.RiceSteps})", 2.2f);
                if (all) AutumnScenes.FinishRice();
                return;
            case Kind.Salt:
                if (!Data.UseEnergy(2f)) return;
                bool salted = Autumn.Salt(a);
                Sfx.Play("water", 0.6f);
                string[] salts =
                {
                    Loc.T("Split it halfway, then pull it apart with your hands. It opens like a book.", "반만 칼집을 넣고 손으로 쪼개요. 책처럼 벌어져요."),
                    Loc.T("Dip it in the brine. Salt between the leaves, more at the thick end.", "소금물에 푹. 잎 사이사이 소금, 두꺼운 쪽엔 더."),
                };
                HUD.Toast(salts[(a.salted - 1) % salts.Length] + $"  ({a.salted}/{Autumn.SaltSteps})", 2.2f);
                if (salted) AutumnScenes.FinishSalt();
                return;
            case Kind.Gimjang:
                if (a.stuffed < Autumn.GimjangSteps && !Data.UseEnergy(2f)) return;
                bool done = Autumn.Stuff(a);
                Sfx.Play("plant");
                string[] fills =
                {
                    Loc.T("Lift a leaf, paint it red, lift the next one. Don't skip the ones nobody sees.", "잎 한 장 들고 양념을 바르고, 다음 장. 안 보이는 속도 빼먹지 말고."),
                    Loc.T("Your nose itches. Your gloves are bright red. Mina scratches it for you.", "코가 간지러워요. 장갑은 새빨갛고요. 미나가 대신 긁어 줘요."),
                    Loc.T("Wrap the last big leaf round like a blanket. One done.", "맨 겉잎으로 이불처럼 감싸요. 한 포기 끝."),
                };
                HUD.Toast(fills[(a.stuffed - 1) % fills.Length] + $"  ({a.stuffed}/{Autumn.GimjangSteps})", 2.2f);
                if (done) AutumnScenes.FinishGimjang();
                return;
            case Kind.Jar:
                if (Autumn.CanWriteAlone(s)) AutumnScenes.WriteAlone();
                else HUD.Toast(Loc.T("Under the stone there's a line for next year's you. You leave it alone.", "돌 밑에 내년의 나에게 쓴 한 줄이 있어요. 그대로 둬요."), 3f);
                return;
        }
    }
}
