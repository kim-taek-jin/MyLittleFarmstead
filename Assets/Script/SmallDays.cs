using System.Collections.Generic;

// 아무 날도 아닌 날: 절기 사이의 평범한 날에 마을에서 마주치는 짧은 장면 (겨울 넷, 봄 넷).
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

    // 봄: 삼짇날이 지나고 모내기 준비 전까지 (계절의 날짜). 넷 다 맑은 날에만
    public static readonly string[] Spring4 = { "swallow", "pop", "quilt", "haircut" };
    public const int SpringFrom = Spring.SamjitDay + 2, SpringUntil = Spring.MonaegiDay - 1;

    // 그 장면에 나와 있는 이웃 (평소 자리에서는 숨김). 정전: 이장님은 저녁이면 원래 회관에 있음
    public static string[] Cast(string scene)
    {
        switch (scene)
        {
            case "tofu": return new[] { "rosa" };
            case "lane": return new[] { "mayor" };
            case "tap": case "swallow": return new[] { "theo" };
            case "dark": return new[] { "rosa", "theo", "mina", "myeong" };
            case "pop": return new[] { "rosa", "mina" };
            case "quilt": return new[] { "mina" };
            case "haircut": return new[] { "mayor", "myeong" };
            default: return new string[0];
        }
    }
    public static string Host(string scene) => scene == "tofu" ? "rosa" : scene == "lane" ? "mayor" : scene == "tap" || scene == "swallow" ? "theo" : scene == "pop" ? "rosa" : scene == "quilt" ? "mina" : "mayor";

    static SmallDaysState Of(StoryState s) => s.small ?? (s.small = new SmallDaysState());

    static bool FirstWinter(StoryState s) => s != null && s.season == 0 && s.highestSeason == 0 && !s.rites.boreumDone;

    static bool Quiet(StoryState s, int day) =>
        FirstWinter(s) && day >= First && day != Rites.DongjiDay && day != s.rites.boreumDay;

    static bool InSpring(StoryState s, int day)
    {
        int d = s == null ? 0 : day - s.seasonStartDay + 1;
        return s != null && s.season == Spring.Season && s.highestSeason == Spring.Season && d >= SpringFrom && d <= SpringUntil;
    }

    static string[] Now(StoryState s, int day) => Quiet(s, day) ? Winter : InSpring(s, day) ? Spring4 : null;

    // 아침에 오늘의 장면을 정함. snowed = 어제 눈이 왔는지, wet = 오늘 눈이나 비가 오는지
    public static string Morning(StoryState s, int day, bool snowed, bool wet)
    {
        SmallDaysState st = Of(s);
        st.scene = null;
        string[] list = Now(s, day);
        if (list == null || (st.day >= 0 && day - st.day < Gap)) return null;
        string pick = null;
        foreach (string id in list)                               // 아직 안 온 것 먼저, 그다음 못 본 것
            if (!st.came.Contains(id) && Can(s, id, day, snowed, wet)) { pick = id; break; }
        if (pick == null)
            foreach (string id in list)
                if (!st.seen.Contains(id) && Can(s, id, day, snowed, wet)) { pick = id; break; }
        if (pick != null) Set(s, pick, day);
        return pick;
    }

    static bool Can(StoryState s, string id, int day, bool snowed, bool wet)
    {
        if (!s.Get(Host(id)).met) return false;
        if (id == "tofu" && day >= Rites.DongjiPrepFrom && day <= Rites.DongjiDay) return false;   // 할머니는 팥죽 쑤느라 바쁨
        if (id != "dark" && MarketState.IsMarketDay(day)) return false;                            // 장날 아침은 이미 붐빔 (정전은 저녁이라 괜찮음)
        if (System.Array.IndexOf(Spring4, id) >= 0) return !wet && (id != "haircut" || s.Get("myeong").met);
        return id != "lane" || (snowed && !wet);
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
            case "swallow": return hour >= 6 && hour < 12;
            case "pop": return hour >= 9 && hour < 14;
            case "quilt": return hour >= 9 && hour < 15;
            case "haircut": return hour >= 8 && hour < 12;         // 오후에는 가게를 열어야 함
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
        return System.Array.IndexOf(Cast(id), who) >= 0;
    }

    // 제비집은 여름까지 처마에 남음. 받침 판자는 다음 날이면 (못 봤어도) 달려 있음
    public static bool Nest(StoryState s) => s?.small != null && s.small.came.Contains("swallow") && (s.season == Spring.Season || s.season == Summer.Season);
    public static bool Board(StoryState s, int day) => Nest(s) && (Seen(s, "swallow") || s.small.scene != "swallow" || s.small.day != day);

    public static void See(StoryState s, string id) { if (!Seen(s, id)) s.small.seen.Add(id); }

    // ---------------------------------------------------------------- 글
    public static string Hint(string id, bool seen)
    {
        switch (id)
        {
            case "swallow": return seen ? null : Loc.T("Somebody is hammering under your eaves. [E]", "누가 우리 집 처마 밑에서 못을 박고 있어요. [E]");
            case "pop": return seen ? null : Loc.T("A black iron pot is turning over a fire. [E] Watch", "까만 무쇠 통이 불 위에서 돌아가요. [E] 구경하기");
            case "quilt": return seen ? null : Loc.T("A winter blanket, and room for two more feet. [E] Step in", "겨울 이불과, 두 발이 들어갈 자리. [E] 들어가 밟기");
            case "haircut": return seen ? null : Loc.T("The village head is wrapped in a cloth. [E]", "이장님이 보자기를 두르고 앉아 있어요. [E]");
            case "tofu": return seen ? null : Loc.T("The tofu man is here. [E]", "두부 장수가 왔어요. [E]");
            case "lane": return seen ? null : Loc.T("Somebody has a broom behind his back. [E]", "누가 빗자루를 등 뒤로 감춰요. [E]");
            case "tap": return seen ? null : Loc.T("The village tap has frozen. [E] Lend a hand", "수도가 얼었어요. [E] 거들기");
            default: return seen ? null : Loc.T("One candle, and a space beside it. [E] Sit down", "촛불 하나, 그 옆에 빈자리 하나. [E] 앉기");
        }
    }

    public static string DarkNotice => Loc.T("Every light goes out at once. Over at the village hall, a small one comes on.", "불이 한꺼번에 나갔어요. 마을회관 쪽에 작은 불빛 하나가 켜져요.");
    public static string VendorName => Loc.T("Tofu man", "두부 장수");

    public static string PopperName => Loc.T("Popping man", "뻥튀기 아저씨");

    // 대사: (말하는 사람 id, 글). null = 설명, "vendor" = 두부 장수. met = 만난 이웃인지
    public static List<KeyValuePair<string, string>> Talk(string id, System.Func<string, bool> met)
    {
        var l = new List<KeyValuePair<string, string>>();
        void Say(string who, string en, string ko) { if (who == null || who == "vendor" || who == "popper" || met(who)) l.Add(new KeyValuePair<string, string>(who, Loc.T(en, ko))); }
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
            case "swallow":
                Say(null, "(Little beads of mud are stuck under your eaves. A swallow darts in and out. Below it, Mr. Dongsu is hammering at a board.)", "(처마 밑에 콩알만 한 진흙이 다닥다닥 붙어 있어요. 제비가 들락날락하고, 그 밑에서 동수 아저씨가 판자를 달고 있어요.)");
                Say("theo", "...Did I wake you. I was passing. Saw it.", "...시끄러웠나. 지나가다 보여서.");
                Say("theo", "Without a board it all comes down on your step. Mud, droppings. Chicks, sometimes.", "판자 안 대면 댓돌로 다 떨어져. 진흙도, 똥도. 새끼도 가끔.");
                Say(null, "(Four taps, and it's done. The swallow comes down, pecks the board once, and flies off for more mud.)", "(망치질 네 번에 끝나요. 제비가 내려와 판자를 콕 찍어 보더니, 다시 진흙을 물러 날아가요.)");
                Say("theo", "They came last year too. Circled a few days and left. ...This year they're building.", "작년에도 왔었어. 며칠 돌아보다가 그냥 가더라고. ...올해는 짓네.");
                break;
            case "pop":
                Say(null, "(The iron pot goes round and round over the flame. Grandma Boksun is standing guard over it with an empty sack.)", "(무쇠 통이 불 위에서 빙글빙글 돌아요. 할머니가 빈 자루를 들고 그 옆을 지키고 있어요.)");
                Say("popper", "Stay back, now. It's ready. One, two...", "가까이 오면 안 돼요. 다 됐어요. 하나, 두울...");
                Say(null, "(Everyone covers their ears. You do too.)", "(다들 귀를 막아요. 나도 얼른 막아요.)");
                Say("popper", "BBEONG-IYO!", "뻥이요!");
                Say(null, "(The white cloud thins out. The whole lane smells of toasted rice. Grandma still has her hands over her ears.)", "(하얀 김이 걷혀요. 골목이 온통 고소해요. 할머니는 아직도 귀를 막고 있어요.)");
                Say("mina", "Grandma! It's over! I said it's OVER!", "할머니! 끝났어! 끝났다고!");
                Say("rosa", "Eh? Has it not gone off yet?", "응? 아직 안 터졌어?");
                Say(null, "(A warm handful of puffed rice. It weighs nothing at all.)", "(따뜻한 튀밥 한 움큼을 받았어요. 하나도 안 무거워요.)");
                break;
            case "quilt":
                Say("mina", "Grandma says you wash the big blanket with your feet. Shoes off! Socks too!", "할머니가 이불 빨래는 발로 하는 거래. 신발 벗어! 양말도!");
                Say(null, "(You step in, and both of you scream. The creek hasn't heard that it's spring.)", "(발을 넣자마자 둘 다 소리를 질러요. 개울물은 아직 봄인 줄 몰라요.)");
                Say("mina", "One, two! One, two! Your side's too slow!", "하나, 둘! 하나, 둘! 그쪽이 느려!");
                Say(null, "(Suds come up between your toes. A whole winter of sleep goes gray in the water and runs off down the creek.)", "(발가락 사이로 거품이 올라와요. 겨우내 덮고 잔 것이 뿌옇게 풀려서 개울을 따라 내려가요.)");
                Say("mina", "There! Winter's all out! ...I can't feel my feet.", "됐다! 겨울 다 빠졌어! ...근데 나 발에 감각이 없어.");
                break;
            case "haircut":
                Say("mayor", "Going all the way to town for a haircut, what a bother. I said just a trim. Just a little.", "머리 깎자고 읍내까지 나가기도 그렇고. 조금만 다듬어 달라고 했어. 조금만.");
                Say("myeong", "Sit still. If you move, it's not my fault.", "가만히 좀 계세요. 움직이면 난 책임 못 져.");
                Say(null, "(Snip. Mrs. Myeongsuk's hand stops. She looks at you. You look at her.)", "(싹둑. 아주머니 손이 멈춰요. 아주머니가 나를 봐요. 나도 아주머니를 봐요.)");
                Say("myeong", "...You do own a hat, don't you?", "...이장님, 모자 있으시죠?");
                Say("mayor", "Why? What is it? Somebody hand me a mirror.", "왜? 왜 그려? 누가 거울 좀 줘 봐.");
                Say(null, "(You tell him everything grows fast in spring. Mrs. Myeongsuk's shoulders are shaking.)", "(봄에는 뭐든 금방 자란다고 말해 줬어요. 아주머니 어깨가 자꾸 떨려요.)");
                break;
            default:
                Say(null, "(Everyone is sitting around one candle. Somebody slides a cushion over to you.)", "(촛불 하나에 다들 둘러앉아 있어요. 누가 방석을 하나 밀어 줘요.)");
                Say("mayor", "I called the power company. An hour, they say. No hwatu tonight, can't see the cards.", "한전에 전화했어. 한 시간은 걸린다네. 화투는 글렀구먼, 패가 안 보여.");
                Say("mina", "Look at the wall! It's a rabbit. ...Now it's a dog. I meant to do that.", "벽 좀 봐! 토끼야. ...이젠 개야. 일부러 바꾼 거야.");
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
            case "swallow": return Loc.T("Don't stare. They get shy and stop building.", "쳐다보지 마. 신경 쓰여서 못 지어.");
            case "pop": return Loc.T("(The pot is turning again. Everyone has moved half a step back.)", "(통이 또 돌아가요. 다들 반걸음씩 물러나 있어요.)");
            case "quilt": return Loc.T("It's so heavy! It drank the whole creek!", "엄청 무거워! 이불이 개울을 다 마셨나 봐!");
            case "haircut": return Loc.T("Breezy today, isn't it. Is it breezy for you too?", "오늘따라 바람이 시원하네. 자네도 시원한가?");
            case "tofu": return Loc.T("(The bell goes on down the lane, one house at a time.)", "(종소리가 한 집 한 집, 골목을 따라가요.)");
            case "lane": return Loc.T("Go on, go on. I've got the hall to sweep too.", "어여 가 봐. 나는 회관 앞도 쓸어야 혀.");
            default: return Loc.T("(The candle is still burning. Nobody has blown it out.)", "(촛불이 아직 켜져 있어요. 아무도 끄지 않았어요.)");
        }
    }

    public static string Diary(string id)
    {
        switch (id)
        {
            case "swallow": return Loc.T("Swallows are building under my eaves. They looked the house over and chose it.", "우리 집 처마에 제비가 집을 짓는다. 둘러보고 고른 집이 여기인 모양이다.");
            case "pop": return Loc.T("The grain popper came. My ears rang all day, and my pockets smelled of toasted rice.", "뻥튀기 아저씨가 왔다. 하루 종일 귀가 먹먹하고 주머니에서 고소한 냄새가 났다.");
            case "quilt": return Loc.T("Mina and I trod the winter blanket clean. Tonight my feet are cold and I sleep in the smell of sun.", "미나와 겨울 이불을 밟아 빨았다. 발은 시린데 이불에서는 볕 냄새가 난다.");
            case "haircut": return Loc.T("The village head got a haircut. A little, he said. It was not a little.", "이장님이 머리를 깎았다. 조금만이라고 했는데, 조금이 아니었다.");
            case "tofu": return Loc.T("I ate a corner of hot tofu in the lane this morning. It needed nothing on it.", "아침 골목에서 뜨끈한 두부 한 귀퉁이를 얻어먹었다. 아무것도 안 찍어도 맛있었다.");
            case "lane": return Loc.T("Somebody swept the snow from my door. They were sure I'd be coming out.", "누가 우리 집 앞의 눈을 쓸어 놓았다. 내가 나올 줄 알고 쓴 길이었다.");
            case "tap": return Loc.T("We thawed the village tap. Pour it all at once and it cracks, he said. I think people are like that too.", "언 수도를 같이 녹였다. 확 부으면 터진다고 했다. 사람도 그런 것 같다.");
            default: return Loc.T("The power went out and we all sat around one candle. When the lights came back, we stayed.", "전기가 나가서 촛불 하나에 다 같이 모여 앉았다. 불이 들어온 뒤에도 한참 그대로 있었다.");
        }
    }
}
