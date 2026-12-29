using System.Collections.Generic;

// 첫 사흘: 밥상과 빈 그릇. 유니티에 의존하지 않는 규칙과 글 (장면은 FirstDayScenes, 화면은 PixelHUD의 안내 카드와 금색 화살표).
//
//   첫날    댓돌에 누가 두고 간 밥상 → 빈 그릇의 주인 찾기 (복순 할머니) → 장작을 얻어 아궁이에 불 → 잠
//   둘째 날  그 그릇이 씨앗을 담고 다시 댓돌에 → 심기 → 물 주기
//   셋째 날  첫 장날: 장터에 가 보기
//  안내를 안 따라도 벌이 없음. 넷째 날이면 안내는 끝나고, 씨앗은 가져갈 때까지 댓돌에 있음.
//  막차 이야기(LastBus)와 짝: 첫날 밤 방을 데워 둔 사람들, 댓돌의 그릇.
[System.Serializable]
public class FirstDaysState
{
    public bool on;                                  // 새 게임에서만 켜짐 (예전 저장에는 없음)
    public bool ate, returned, seeds, market;
    public int returnedDay;
    public List<string> asked = new List<string>();  // 그릇을 보여 준 이웃
}

public static class FirstDayGuide
{
    public const string DoneKey = "guide_done";
    public const int LastDay = 3, SeedCount = 5, FireWood = 2, LateHour = 20;
    public const string Owner = "rosa";
    public static readonly string[] Others = { "mina", "theo", "mayor", "myeong" };

    public enum Step { None, Eat, Return, Fire, Sleep, Seeds, Plant, Water, Market, Done }

    static FirstDaysState Of(StoryState s) => s.first ?? (s.first = new FirstDaysState());
    public static void Begin(StoryState s) { s.first = new FirstDaysState { on = true }; }
    public static void Migrate(StoryState s) { if (s != null && Of(s).asked == null) s.first.asked = new List<string>(); }

    // ---------------------------------------------------------------- 댓돌에 놓인 것
    public static bool MealOut(StoryState s, int day) => s != null && Of(s).on && !Of(s).ate && day == 1;
    // 그릇은 돌려준 다음 날 씨앗을 담고 돌아옴. 밥상을 못 봤어도 씨앗은 옴
    public static bool SeedsOut(StoryState s, int day) => s != null && Of(s).on && !Of(s).seeds && day >= 2 && (Of(s).returned ? day > Of(s).returnedDay : !Of(s).ate);
    public static bool HasBowl(StoryState s) => s != null && Of(s).on && Of(s).ate && !Of(s).returned;
    public static bool CanAsk(StoryState s, string id) => HasBowl(s) && !Of(s).asked.Contains(id) && (id == Owner || System.Array.IndexOf(Others, id) >= 0);

    public static void Eat(StoryState s) => Of(s).ate = true;
    public static void Ask(StoryState s, string id, int day)
    {
        if (!Of(s).asked.Contains(id)) Of(s).asked.Add(id);
        if (id == Owner) { Of(s).returned = true; Of(s).returnedDay = day; }
    }
    public static void TakeSeeds(StoryState s) => Of(s).seeds = true;
    public static void SeeMarket(StoryState s, int day) { if (Of(s).on && MarketState.IsMarketDay(day)) Of(s).market = true; }

    // ---------------------------------------------------------------- 지금 할 일
    // planted/watered = 심은 것이 있는지, 물 준 것이 있는지. wood = 장작이 있는지, fire = 오늘 아궁이에 불을 땠는지
    public static Step Now(StoryState s, bool planted, bool watered, int day, int hour, bool wood, bool fire)
    {
        if (s == null || !Of(s).on || s.IsUnlocked(DoneKey)) return Step.None;
        FirstDaysState f = Of(s);
        if (day > LastDay || (day == LastDay && f.market)) return Step.Done;
        if (day == LastDay) return Step.Market;
        if (day == 2)
        {
            if (HasBowl(s)) return Step.Return;
            if (SeedsOut(s, day)) return Step.Seeds;
            if (!f.seeds) return wood && !fire ? Step.Fire : Step.Sleep;      // 오늘 돌려줌: 씨앗은 내일
            if (!planted) return Step.Plant;
            return watered ? Step.None : Step.Water;
        }
        bool late = hour >= LateHour || hour < 6;           // 밤늦게까지 그릇을 들고 다니지 않게
        if (!f.ate && !late) return Step.Eat;
        if (f.ate && !f.returned && !late) return Step.Return;
        return wood && !fire ? Step.Fire : Step.Sleep;
    }

    public static string Task(StoryState s, Step step)
    {
        switch (step)
        {
            case Step.Eat: return Loc.T("Somebody left something on the front step", "댓돌에 누가 뭘 두고 갔어요");
            case Step.Return:
                return Of(s).asked.Count >= 2 ? Loc.T("It smells of rice cake. Try inside the mill", "떡 냄새가 나는 그릇이에요. 방앗간 안에 가 봐요")
                                              : Loc.T("Find out whose bowl this is", "이 빈 그릇이 누구네 것인지 찾아요");
            case Step.Fire: return Loc.T("Light the fire yourself tonight", "오늘 밤은 직접 불을 때요");
            case Step.Sleep: return Loc.T("When it gets dark, go inside and sleep", "날이 저물면 집에 들어가 자요");
            case Step.Seeds: return Loc.T("That bowl is on the step again", "댓돌에 그 그릇이 또 놓여 있어요");
            case Step.Plant: return Loc.T("Plant the seeds in the plot right of the house", "집 오른쪽 텃밭에 씨앗을 심어요");
            case Step.Water: return Loc.T("Water the seeds you planted", "심은 씨앗에 물을 줘요");
            case Step.Market: return Loc.T("It's market day. Go and see the stalls", "오늘은 장날이에요. 장터에 가 봐요");
            default: return "";
        }
    }

    // 그 단계에 필요한 조작만 (처음 하는 사람 기준)
    public static string Hint(Step step)
    {
        switch (step)
        {
            case Step.Eat: case Step.Seeds: return Loc.T("[WASD] walk  ·  [E] in front of the step", "[WASD] 걷기  ·  댓돌 앞에서 [E]");
            case Step.Return: return Loc.T("The village is down the road to the east  ·  [E] talk to people", "마을은 동쪽 길 끝에 있어요  ·  이웃 앞에서 [E]");
            case Step.Fire: return Loc.T("[E] at the agungi, left of the front door", "집 문 왼쪽 아궁이 앞에서 [E]");
            case Step.Sleep: return Loc.T("Through the house door, [E] at the bed (from 18:00)", "집 문으로 들어가 이부자리에서 [E] (18시부터)");
            case Step.Plant: return Loc.T("Pick the hoe [1], left click the plot  ·  then pick the seeds, left click", "[1] 괭이로 텃밭 왼쪽 클릭  ·  그다음 씨앗을 골라 왼쪽 클릭");
            case Step.Water: return Loc.T("[2] Watering Can, left click the seeds  ·  out of water? [E] at the well", "[2] 물뿌리개로 씨앗 왼쪽 클릭  ·  물이 떨어지면 우물 앞에서 [E]");
            case Step.Market: return Loc.T("Down the road to the east  ·  you can sell what you gathered, too", "동쪽 길 끝  ·  모은 것을 팔 수도 있어요");
            default: return "";
        }
    }

    // 화살표가 가리킬 곳 (농장에서만)
    public static string Target(Step step)
    {
        switch (step)
        {
            case Step.Eat: case Step.Seeds: return "step";
            case Step.Return: case Step.Market: return "road";
            case Step.Fire: return "agungi";
            case Step.Sleep: return "door";
            case Step.Plant: case Step.Water: return "plot";
            default: return null;
        }
    }

    public static string Done() => Loc.T("You know the way now. From here, live as you like.  [M] map  [J] journal",
                                         "이제 길을 다 알아요. 마음 가는 대로 지내 봐요.  [M] 지도  [J] 일지");

    // ---------------------------------------------------------------- 글
    public static string StepHint(bool seeds) => seeds ? Loc.T("The brass bowl. [E] Look inside", "그 놋그릇이에요. [E] 들여다보기") : Loc.T("A small table with a cloth over it. [E] Lift the cloth", "보자기 덮인 밥상이에요. [E] 보자기 걷기");
    public static string[] Meal => new[]
    {
        Loc.T("(Rice, bean-sprout soup, a little kimchi. It's still steaming.)", "(흰밥, 콩나물국, 김치 조금. 아직 김이 나요.)"),
        Loc.T("(There's no note. You haven't met anyone here yet.)", "(쪽지는 없어요. 이 동네에 아는 사람은 아직 한 명도 없는데.)"),
        Loc.T("(You eat all of it, to the last grain. You can't remember when you last sat down to breakfast.)", "(한 톨도 안 남기고 다 먹었어요. 아침밥을 앉아서 먹은 게 언제였는지 모르겠어요.)"),
        Loc.T("(You wash the brass bowl at the well. It ought to go back to somebody.)", "(놋그릇을 우물가에서 씻었어요. 누군가에게 돌려줘야 해요.)"),
    };
    public static string[] SeedLines(StoryState s) => new[]
    {
        Of(s).returned ? Loc.T("(It's the bowl you gave back. This time there's a twist of newspaper in it.)", "(돌려드린 그 그릇이에요. 이번엔 신문지에 싼 뭔가가 들어 있어요.)")
                       : Loc.T("(A brass bowl, with a twist of newspaper in it. There's no note.)", "(놋그릇에 신문지로 싼 뭔가가 들어 있어요. 쪽지는 없어요.)"),
        Loc.T("(Carrot seeds. The bowl goes back on the step, washed and turned upside down. By noon it will be gone.)", "(당근 씨앗이에요. 그릇은 씻어서 댓돌에 엎어 두었어요. 점심때면 없어져 있겠지요.)"),
    };

    // 그릇을 보여 주면. 주인이 아닌 이웃들은 모르는 척을 잘 못함
    public static string[] AskLines(string id)
    {
        switch (id)
        {
            case "mina":
                return new[]
                {
                    Loc.T("Oh! I know that bowl! ...No, I don't. It's a secret.", "어! 나 그 그릇 알아! ...아니, 몰라. 비밀이랬어."),
                    Loc.T("(Sniff, sniff.) It smells like rice cake, though. That part's not a secret.", "(킁킁.) 근데 떡 냄새 난다. 이건 비밀 아니야."),
                };
            case "theo":
                return new[]
                {
                    Loc.T("(He turns the bowl over.) Not ours. Every bowl in my house has a chip in it.", "(그릇을 뒤집어 봐요.) 우리 건 아니야. 우리 집 그릇은 죄다 이가 나갔어."),
                    Loc.T("...That room. Was it cold?", "...방은. 안 춥더냐."),
                    Loc.T("(You say the floor was warm.) Hm. Good.", "(바닥이 따뜻했다고 말해요.) 흠. 됐다, 그럼."),
                };
            case "mayor":
                return new[]
                {
                    Loc.T("Not mine. Mine say \"VILLAGE HALL\" on the bottom. They kept walking off.", "우리 건 아닌디. 우리 건 밑에 '마을회관'이라고 써 놨어. 자꾸 없어져서."),
                    Loc.T("Now who'd be up before dawn cooking... (He stops, and coughs.) Ahem. I don't know a thing about it.", "가만, 새벽부터 밥을 지을 만한 집이면... (말하다 말고 헛기침을 해요.) 어흠. 나는 모르는 일이여."),
                };
            case "myeong":
                return new[]
                {
                    Loc.T("Oh, that's real brass. You can't buy those anymore. I should know, I tried to stock them.", "어머, 놋그릇이네. 요즘 이런 거 안 팔아요. 내가 들여놓으려다 못 구했거든."),
                    Loc.T("Somebody polishes that every week. ...I'd ask at the mill, if I were you.", "이거 누가 일주일에 한 번은 닦는 거예요. ...나라면 방앗간에 가 보겠어요."),
                };
            default:
                return new[]
                {
                    Loc.T("...Ah. That's mine. Did you finish it? Every bit?", "...아. 그거 우리 집 그릇이네. 다 먹었어? 싹싹?"),
                    Loc.T("(You thank her, and tell her the floor was warm when you got here.)", "(잘 먹었다고 말해요. 도착했을 때 방바닥이 따뜻했다는 말도요.)"),
                    Loc.T("The floor? I wouldn't know about that. Old houses are like that. They get good sun.", "방바닥? 그건 나는 모르지. 옛날 집이 원래 그래. 볕이 잘 들어서."),
                    Loc.T("(It was the middle of the night when you got here.)", "(도착한 건 한밤중이었어요.)"),
                    Loc.T("Here, take some firewood. Tonight you'll have to light it yourself. ...I mean, if it gets cold.", "자, 장작 좀 가져가. 오늘 밤은 자네가 때야지. ...아니, 추우면 말이여."),
                    Loc.T("And a bowl is never supposed to go home empty. Well. We'll see about that tomorrow.", "그리고 그릇은 빈 채로 오가는 게 아니여. ...그건 내일 보자고."),
                };
        }
    }
    public static string Diary => Loc.T("Somebody left me breakfast. I took the bowl back. She pretended not to know about the floor.", "누가 아침밥을 두고 갔다. 그릇을 돌려드렸다. 방바닥 얘기는 모르는 척하셨다.");
    public static string Heart => Loc.T("Somebody knew you were coming.", "누군가 내가 올 줄 알고 있었어요.");
}
