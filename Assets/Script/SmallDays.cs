using System.Collections.Generic;

// 아무 날도 아닌 날: 절기 사이의 평범한 날에 마을에서 마주치는 짧은 장면 (겨울 넷).
// 유니티에 의존하지 않는 규칙과 글만 (장면은 SmallDayScenes).
//  - 하루에 많아야 하나, 장면 사이에 하루는 쉼. 동지와 대보름에는 없음
//  - 고를 것, 실패, 보상, 모은 개수 없음. 그날 일기에 한 줄만
//  - 못 보면 말없이 지나감. 겨울이 길어지면 못 본 것이 다시 올 수 있음
[System.Serializable]
public class SmallDaysState
{
    public string scene;                 // 오늘 있는 장면 (없으면 비어 있음)
    public int day = -1;                 // 그 장면이 있는 날 (가장 최근)
    public bool left;                    // 다 보고 자리를 떠났음 → 이웃이 평소 자리로
    public bool told;                    // 정전 알림을 했음
    public List<string> seen = new List<string>();
    public List<string> came = new List<string>();   // 한 번이라도 온 장면
}

public static class SmallDays
{
    public const int First = 4, Gap = 2;             // 넷째 날부터 (첫 사흘은 마을을 익히는 날)
    public const int SnowDay = 5;                    // 이 밤 눈이 와야 다음 날 아침 쓸 길이 있음
    public static readonly string[] Winter = { "tofu", "lane", "tap", "dark" };

    // 그 장면에 나오는 이웃 (평소 자리에서는 숨김)
    public static readonly string[] DarkGuests = { "rosa", "theo", "mina", "myeong" };   // 이장님은 저녁이면 원래 회관에 있음
    public static string Host(string scene) => scene == "tofu" ? "rosa" : scene == "lane" ? "mayor" : scene == "tap" ? "theo" : "mayor";

    static SmallDaysState Of(StoryState s) => s.small ?? (s.small = new SmallDaysState());

    static bool FirstWinter(StoryState s) => s != null && s.season == 0 && s.highestSeason == 0 && !s.rites.boreumDone;

    static bool Quiet(StoryState s, int day) =>
        FirstWinter(s) && day >= First && day != Rites.DongjiDay && day != s.rites.boreumDay;

    // 아침에 오늘의 장면을 정함. snowed = 어제 눈이 왔는지, snowing = 오늘 눈이 오는지
    public static string Morning(StoryState s, int day, bool snowed, bool snowing)
    {
        SmallDaysState st = Of(s);
        st.scene = null;
        if (!Quiet(s, day) || (st.day >= 0 && day - st.day < Gap)) return null;
        string pick = null;
        foreach (string id in Winter)                               // 아직 안 온 것 먼저, 그다음 못 본 것
            if (!st.came.Contains(id) && Can(s, id, day, snowed, snowing)) { pick = id; break; }
        if (pick == null)
            foreach (string id in Winter)
                if (!st.seen.Contains(id) && Can(s, id, day, snowed, snowing)) { pick = id; break; }
        if (pick != null) Set(s, pick, day);
        return pick;
    }

    static bool Can(StoryState s, string id, int day, bool snowed, bool snowing)
    {
        if (!s.Get(Host(id)).met) return false;
        if (id == "tofu" && day >= Rites.DongjiPrepFrom && day <= Rites.DongjiDay) return false;   // 할머니는 팥죽 쑤느라 바쁨
        if (id != "dark" && MarketState.IsMarketDay(day)) return false;                            // 장날 아침은 이미 붐빔 (정전은 저녁이라 괜찮음)
        return id != "lane" || (snowed && !snowing);
    }

    public static void Set(StoryState s, string id, int day)
    {
        SmallDaysState st = Of(s);
        st.scene = id; st.day = day; st.left = false; st.told = false;
        if (!st.came.Contains(id)) st.came.Add(id);
    }

    // 쓸어 놓은 길이 있으려면 전날 눈이 와야 함: 닷새째는 눈, 엿새째는 갬 (null = 평소 확률)
    public static bool? ForcedSnow(StoryState s, int day)
    {
        if (!FirstWinter(s) || Of(s).came.Contains("lane") || !s.Get(Host("lane")).met) return null;
        return day == SnowDay ? true : day == SnowDay + 1 ? false : (bool?)null;
    }

    // ---------------------------------------------------------------- 지금
    public static bool Today(StoryState s, string id, int day) => s?.small != null && s.small.scene == id && s.small.day == day;
    public static bool Seen(StoryState s, string id) => Of(s).seen.Contains(id);

    public static bool Hours(string id, int hour)
    {
        switch (id)
        {
            case "tofu": return hour >= 6 && hour < 11;
            case "lane": return hour >= 6 && hour < 11;
            case "tap": return hour >= 6 && hour < 12;
            default: return hour >= 20 && hour < 24;               // 정전: 저녁 마실은 여덟 시까지 그대로
        }
    }

    // 사람이 그 자리에 나와 있는지 (다 보고 멀어지면 평소 자리로)
    public static bool Here(StoryState s, string id, int day, int hour) => Today(s, id, day) && Hours(id, hour) && !s.small.left;
    public static bool CanSee(StoryState s, string id, int day, int hour) => Here(s, id, day, hour) && !Seen(s, id);
    public static bool Frozen(StoryState s, int day, int hour) => CanSee(s, "tap", day, hour);
    public static bool Dark(StoryState s, int day, int hour) => CanSee(s, "dark", day, hour);

    public static bool Away(StoryState s, string who, int day, int hour)
    {
        if (s?.small == null || string.IsNullOrEmpty(s.small.scene)) return false;
        string id = s.small.scene;
        if (!Here(s, id, day, hour)) return false;
        return id == "dark" ? System.Array.IndexOf(DarkGuests, who) >= 0 : who == Host(id);
    }

    public static void See(StoryState s, string id) { if (!Seen(s, id)) s.small.seen.Add(id); }

    // ---------------------------------------------------------------- 글
    public static string Hint(string id, bool seen)
    {
        switch (id)
        {
            case "tofu": return seen ? null : Loc.T("The tofu man is here. [E]", "두부 장수가 왔어요. [E]");
            case "lane": return seen ? null : Loc.T("Somebody has a broom behind his back. [E]", "누가 빗자루를 등 뒤로 감춰요. [E]");
            case "tap": return seen ? null : Loc.T("The village tap has frozen. [E] Lend a hand", "수도가 얼었어요. [E] 거들기");
            default: return seen ? null : Loc.T("One candle, and a space beside it. [E] Sit down", "촛불 하나, 그 옆에 빈자리 하나. [E] 앉기");
        }
    }

    public static string DarkNotice => Loc.T("Every light goes out at once. Over at the village hall, a small one comes on.", "불이 한꺼번에 나갔어요. 마을회관 쪽에 작은 불빛 하나가 켜져요.");
    public static string VendorName => Loc.T("Tofu man", "두부 장수");

    // 대사: (말하는 사람 id, 글). null = 설명, "vendor" = 두부 장수. met = 만난 이웃인지
    public static List<KeyValuePair<string, string>> Talk(string id, System.Func<string, bool> met)
    {
        var l = new List<KeyValuePair<string, string>>();
        void Say(string who, string en, string ko) { if (who == null || who == "vendor" || met(who)) l.Add(new KeyValuePair<string, string>(who, Loc.T(en, ko))); }
        switch (id)
        {
            case "tofu":
                Say(null, "(Ding, ding. A hand bell in the lane. The mill door slides open and Grandma Boksun hurries out with a pot.)", "(딸랑, 딸랑. 골목에 종소리가 나요. 방앗간 문이 열리더니 할머니가 냄비를 들고 나와요.)");
                Say("rosa", "One block! And you there, don't just stand and look. Come here.", "두부 한 모! 거기, 서서 보지만 말고 이리 와 봐.");
                Say("vendor", "She's the only one who still comes out with a pot. I ring it all the way down the lane anyway.", "냄비 들고 나오시는 분은 이제 할머니뿐이에요. 그래도 종은 골목 끝까지 칩니다.");
                Say("vendor", "If I skipped a house, and somebody was in there listening... I wouldn't like that.", "안 치고 지나갔는데 안에서 듣고 있던 집이 있으면, 그건 좀 그렇잖아요.");
                Say(null, "(She breaks off a corner and puts it in your hand. It's almost too hot to hold.)", "(할머니가 한 귀퉁이를 뚝 떼어 손에 올려 줘요. 손바닥이 뜨끈해요.)");
                Say("rosa", "Don't go looking for soy sauce. When it's this fresh, you just eat it.", "간장 찾지 말고 그냥 먹어. 갓 나온 건 그냥 먹는 거야.");
                break;
            case "lane":
                Say(null, "(The village head hides the broom behind his back. It's taller than he is.)", "(이장님이 빗자루를 등 뒤로 감춰요. 빗자루가 이장님보다 커요.)");
                Say("mayor", "Oh, you're up? I was just, ah, passing by.", "어, 일어났는가? 나는 그냥... 지나가던 길이여.");
                Say(null, "(The broom marks start at your porch and stop at his boots.)", "(빗자루 자국은 우리 집 댓돌에서 시작해서 이장님 장화 앞에서 끝나요.)");
                Say("mayor", "Haven't swept this one in years. You don't sweep in front of an empty house, see. Nobody's coming out.", "이 길은 몇 해를 안 쓸었어. 빈집 앞은 안 쓰는 거거든. 나올 사람이 없으니께.");
                Say("mayor", "This morning I had one more to do. Ha. Mind your step, it's slippery.", "오늘은 쓸 데가 하나 늘었더라고. 허허. 미끄러우니께 살살 댕겨.");
                break;
            case "tap":
                Say(null, "(Mr. Dongsu is crouching by the tap, winding an old sweater around the pipe.)", "(동수 아저씨가 수돗가에 쪼그리고 앉아 헌 스웨터를 관에 감고 있어요.)");
                Say("theo", "Frozen. That kettle, there. Pour slow. Pour it all at once and the pipe cracks.", "얼었어. 거기 주전자. 천천히 부어. 확 부으면 관이 터져.");
                Say(null, "(You pour a little at a time. The steam comes up until you can't see each other's faces.)", "(조금씩 부어요. 김이 올라와서 서로 얼굴이 안 보여요.)");
                Say(null, "(The tap coughs once, twice. Then water.)", "(수도꼭지가 컥, 컥, 기침을 해요. 그러더니 물이 나와요.)");
                Say("theo", "...There. One to wrap, one to pour. I was a hand short.", "...됐다. 감는 손, 붓는 손. 손이 하나 모자랐어.");
                Say("theo", "Leave it dripping tonight. Water that moves doesn't freeze.", "오늘 밤엔 졸졸 틀어 놔. 흐르는 물은 안 얼어.");
                break;
            default:
                Say(null, "(Everyone is sitting around one candle. Somebody slides a cushion over to you.)", "(촛불 하나에 다들 둘러앉아 있어요. 누가 방석을 하나 밀어 줘요.)");
                Say("mayor", "I called the power company. An hour, they say. No hwatu tonight, can't see the cards.", "한전에 전화했어. 한 시간은 걸린다네. 화투는 글렀구먼, 패가 안 보여.");
                Say("mina", "Look at the wall! It's a rabbit. ...Now it's a dog. I meant to do that.", "벽 좀 봐요! 토끼예요. ...이젠 개예요. 일부러 바꾼 거예요.");
                Say("rosa", "Every night used to be like this. One light, so we all sat by it.", "옛날엔 밤마다 이랬어. 불이 하나니까 다들 그 옆에 앉았지.");
                Say("theo", "...Quiet.", "...조용하네.");
                Say(null, "(Nobody says anything for a while. The kettle on the stove does the talking.)", "(한참 아무도 말이 없어요. 난로 위 주전자만 떠들어요.)");
                Say(null, "(The lights flicker and come back on. Everyone squints. Nobody is the first to get up.)", "(전등이 깜빡이더니 불이 들어와요. 다들 눈을 찡그려요. 그런데 아무도 먼저 일어나지 않아요.)");
                break;
        }
        return l;
    }

    // 다 본 뒤 한 번 더 말을 걸면 (수도는 다시 물 마시는 곳이라 없음)
    public static string After(string id)
    {
        switch (id)
        {
            case "tofu": return Loc.T("(The bell goes on down the lane, one house at a time.)", "(종소리가 한 집 한 집, 골목을 따라가요.)");
            case "lane": return Loc.T("Go on, go on. I've got the hall to sweep too.", "어여 가 봐. 나는 회관 앞도 쓸어야 혀.");
            default: return Loc.T("(The candle is still burning. Nobody has blown it out.)", "(촛불이 아직 켜져 있어요. 아무도 끄지 않았어요.)");
        }
    }

    public static string Diary(string id)
    {
        switch (id)
        {
            case "tofu": return Loc.T("I ate a corner of hot tofu in the lane this morning. It needed nothing on it.", "아침 골목에서 뜨끈한 두부 한 귀퉁이를 얻어먹었다. 아무것도 안 찍어도 맛있었다.");
            case "lane": return Loc.T("Somebody swept the snow from my door. They were sure I'd be coming out.", "누가 우리 집 앞의 눈을 쓸어 놓았다. 내가 나올 줄 알고 쓴 길이었다.");
            case "tap": return Loc.T("We thawed the village tap. Pour it all at once and it cracks, he said. I think people are like that too.", "언 수도를 같이 녹였다. 확 부으면 터진다고 했다. 사람도 그런 것 같다.");
            default: return Loc.T("The power went out and we all sat around one candle. When the lights came back, we stayed.", "전기가 나가서 촛불 하나에 다 같이 모여 앉았다. 불이 들어온 뒤에도 한참 그대로 있었다.");
        }
    }
}
