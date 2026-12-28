using System.Collections.Generic;

// F-4a: 엔딩과 집들이의 규칙과 글 (Unity 없이 — 로직 테스트에서도 씁니다). 장면은 EndingScenes.cs, 크레딧은 Credits.cs.
//
//  김장으로 한 해가 끝난 뒤, 집에 도시에서 온 편지 → 답장 셋 (남는다 / 가끔 올라간다 / 아직 모르겠다. 정답 없음, 보상도 같음)
//   → 회색 방에 한 해가 두고 간 것 다섯 가지. 하나씩 볼 때마다 그 둘레부터 색이 돌아옴 → 다 보면 "마지막 색은 나"
//   → 다음 날 저녁(5~10시) 집들이. 못 가면 다음 날 저녁에 또 (놓치는 일 없음) → 크레딧 → 마을의 삶은 계속
//  이웃 이야기를 다 못 봐도 김장 닷새 뒤에는 편지가 옴 (조건을 채워야 열리는 엔딩을 두지 않음)
[System.Serializable]
public class EndingState
{
    public string reply;                                 // stay, visit, unsure
    public List<string> kept = new List<string>();       // 본 것 (Ending.Things)
    public int partyDay = -1;                            // 집들이 첫 저녁
    public bool partyDone;
    public string toast;                                 // 집들이에서 한 말
}

// 크레딧 한 장
public class CreditPage
{
    public string picture, title, text;
    public CreditPage(string picture, string title, string text) { this.picture = picture; this.title = title; this.text = text; }
}

public static class Ending
{
    public static readonly string[] Replies = { "stay", "visit", "unsure" };
    public static readonly string[] Things = { "crock", "prints", "balsam", "chilies", "rice" };   // homeyear.KEEPS와 같은 순서 (home_c_0..4)
    public static readonly string[] Toasts = { "thanks", "more", "none" };
    public const int LateDays = 5, PartyFrom = 17, PartyUntil = 22;
    public const string Maker = "";                      // 크레딧의 "만든 사람" 이름. 비어 있으면 그 줄이 안 나옴

    // 편지가 집에 와 있는지
    public static bool LetterReady(StoryState s, int day) =>
        s != null && Autumn.YearDone(s) && string.IsNullOrEmpty(s.ending.reply) && !s.IsUnlocked("ending_seen")
        && (s.AllVillagersRestored || Autumn.Day(s, day) >= Autumn.GimjangDay + LateDays);

    public static bool Replied(StoryState s) => s != null && !string.IsNullOrEmpty(s.ending.reply);
    public static bool AllKept(StoryState s) => s != null && s.ending.kept.Count >= Things.Length;
    public static bool Looking(StoryState s) => Replied(s) && !AllKept(s);

    // 하나를 봄. 이번에 다섯 가지를 다 봤으면 true
    public static bool Keep(StoryState s, string id, int day)
    {
        EndingState e = s.ending;
        if (!Replied(s) || e.kept.Contains(id)) return false;
        e.kept.Add(id);
        if (e.kept.Count < Things.Length) return false;
        e.partyDay = day + 1;
        return true;
    }

    public static bool PartyNow(StoryState s, int day, int hour) =>
        s != null && s.ending.partyDay >= 0 && !s.ending.partyDone && day >= s.ending.partyDay && hour >= PartyFrom && hour < PartyUntil;
    public static bool Away(StoryState s, string id, int day, int hour) => PartyNow(s, day, hour) && s.Get(id).met;

    // F-4a 이전 저장: 이미 엔딩을 본 집은 "남는다"로 답한 것으로 하고, 집들이만 새로
    public static void Migrate(StoryState s, int day)
    {
        if (s.ending == null) s.ending = new EndingState();
        if (s.ending.kept == null) s.ending.kept = new List<string>();
        if (!s.IsUnlocked("ending_seen") || Replied(s)) return;
        s.ending.reply = "stay";
        s.ending.kept = new List<string>(Things);
        s.ending.partyDay = day + 1;
    }

    // ---------------------------------------------------------------- 알림
    public static string Broadcast(StoryState s, int day)
    {
        EndingState e = s.ending;
        if (e.partyDay < 0 || e.partyDone || day < e.partyDay) return null;
        return day == e.partyDay ? Loc.T("Good news from Hangyeol: the house by the field has its color back. That calls for a housewarming! Tonight from five. Nobody bring anything fancy. Mrs. Myeongsuk, that means you.", "한결이가 전하기를, 밭머리 집에 색이 돌아왔답니다. 그럼 집들이를 해야지요! 오늘 저녁 다섯 시부터입니다. 거창한 거 들고 오지 마이소. 명숙 씨, 듣고 있지요?") : Loc.T("The housewarming at the house by the field is still on. Tonight from five. The table isn't going anywhere.", "밭머리 집 집들이는 아직 안 끝났습니다. 오늘 저녁 다섯 시부터입니다. 상은 어디 안 갑니다.");
    }

    // 일지: 다음에 할 일 (없으면 null)
    public static string NextText(StoryState s, int day)
    {
        if (LetterReady(s, day)) return Loc.T("A letter is waiting at home", "집에 편지가 와 있어요");
        if (Looking(s)) return Loc.T($"At home: look at what the year left ({s.ending.kept.Count}/5)", $"집: 한 해가 두고 간 것 둘러보기 ({s.ending.kept.Count}/5)");
        return s.ending.partyDay >= 0 && !s.ending.partyDone ? Loc.T("Housewarming at home, from five in the evening", "우리 집 집들이: 저녁 5시부터") : null;
    }

    // ---------------------------------------------------------------- 편지와 답장
    public static string[] Letter() => new[] { Loc.T("Morning light slips through the window. On the desk: one more letter from the city. The handwriting is your old team lead's.", "아침 햇살이 창으로 스며들어요. 서안 위에 도시에서 온 편지가 하나 더 있어요. 예전 팀장님 글씨예요."), Loc.T("\"I knew you were having a hard time back then, and I pretended not to see it. I'm sorry. I should have said so first.\"", "\"그때 네가 힘든 거 알면서 못 본 척했어. 미안하다. 그 말을 먼저 했어야 했는데.\""), Loc.T("\"Your desk is still empty. I'm not telling you to come back. I just wanted to know how you are. Are you eating?\"", "\"자리는 아직 비어 있어. 오라는 말은 아니고, 어떻게 지내나 궁금해서. 밥은 먹고 다니냐.\""), Loc.T("You read it twice. Your stomach doesn't drop the way it used to. You take out a pen.", "두 번 읽었어요. 예전처럼 가슴이 철렁하지 않아요. 펜을 꺼내요.") };

    public static string ReplyOption(string id)
    {
        switch (id) { case "stay": return Loc.T("I'm staying here.", "저 여기 남을게요."); case "visit": return Loc.T("I'll come up now and then.", "가끔 올라갈게요."); default: return Loc.T("I don't know yet.", "아직 모르겠어요."); }
    }

    public static string ReplyLetter(string id)
    {
        switch (id) { case "stay": return Loc.T("\"I'm staying here. Please give my desk to someone who needs it. I'm eating well. Don't skip your meals either.\"", "\"저 여기 남을게요. 자리는 필요한 분께 주세요. 밥은 잘 먹고 있어요. 팀장님도 거르지 마세요.\""); case "visit": return Loc.T("\"I'll come up now and then. Two days a month, for work that doesn't mind being done slowly. My home is here.\"", "\"가끔 올라갈게요. 한 달에 이틀쯤, 천천히 해도 되는 일이면요. 집은 여기예요.\""); default: return Loc.T("\"I don't know yet. I'll think about it again in spring. It's strange, but writing 'I don't know' doesn't scare me at all.\"", "\"아직 모르겠어요. 봄에 다시 생각해 볼게요. 이상하죠, 모르겠다고 쓰는데 하나도 안 무서워요.\""); }
    }

    // ---------------------------------------------------------------- 한 해가 두고 간 것
    public static string ThingName(string id)
    {
        switch (id)
        {
            case "crock": return Loc.T("A small crock", "작은 단지");
            case "prints": return Loc.T("Photographs on a string", "줄에 건 사진");
            case "balsam": return Loc.T("A jar of seeds", "씨앗이 든 병");
            case "chilies": return Loc.T("A rope of chilies", "고추 엮은 줄");
            default: return Loc.T("A sack of rice", "쌀자루");
        }
    }

    // 직접 한 일이면 그 기억, 아니면 이웃이 두고 간 이야기
    public static string ThingLine(StoryState s, string id)
    {
        switch (id)
        {
            case "crock": return s.jang != null && s.jang.madeDoenjang > 0 ? Loc.T("The first doenjang you made yourself. You were so sure it had gone wrong that you called Grandma Boksun over at night. \"That's not rot, dear. That's how it lives.\"", "내 손으로 담근 첫 된장. 망친 줄 알고 밤에 복순 할머니를 불렀었죠. \"썩은 게 아니여. 살아 있는 거지.\"") : Loc.T("Doenjang from Grandma Boksun. \"Eat this until you make your own.\" She never said when that had to be.", "복순 할머니가 주신 된장. \"자네 장 담글 때까지 이거 먹어.\" 언제까지라고는 안 하셨어요.");
            case "prints": return s.photos.Count >= 12 ? Loc.T("In the first ones there's a carrot, a bowl, a bed. Further along the string there are people. You don't remember when that changed.", "처음 것들엔 당근, 밥그릇, 이불뿐이에요. 뒤로 갈수록 사람이 있어요. 언제부터 그랬는지 기억이 안 나요.") : Loc.T("The neighbors gave you these, one at a time. You look for yourself in the pictures and find a place left open at the edge of every one.", "이웃들이 한 장씩 준 사진. 나를 찾아봐요. 사진마다 가장자리에 자리가 하나씩 비어 있어요.");
            case "balsam":
                string dye = Summer.WishText(s.summer.dyeWish);
                return !string.IsNullOrEmpty(s.summer.dyeWish) ? Loc.T($"Balsam seeds, and the thread from that night. The color on your nails is down to a thin moon now. Until the first snow: \"{dye}\".", $"봉숭아 씨, 그리고 그날 밤의 실. 손톱에 남은 물은 이제 초승달만 해요. 첫눈까지: '{dye}'") : Loc.T("Balsam seeds from Mina, and a roll of red thread. \"Next summer. You promised.\" You don't remember promising. You will, though.", "미나가 준 봉숭아 씨와 빨간 실. \"내년 여름엔 꼭이야. 약속했다?\" 약속한 기억은 없지만, 그러려고요.");
            case "chilies": return s.autumn.matUsed ? Loc.T("Three days of sun on your own mat. And one shower, and somebody running past your gate to save them.", "우리 집 멍석에서 볕에 사흘 말린 고추. 소나기가 한 번 왔고, 누군가 우리 집으로 뛰어와 줬어요.") : Loc.T("Somebody hung these here while you were out. Nobody will say who. They're all looking at Mr. Dongsu.", "내가 없을 때 누가 걸어 놓고 갔어요. 아무도 누구라고는 안 해요. 다들 동수 아저씨만 쳐다봐요.");
            default:
                string hope = Spring.HopeText(s.spring.hope);
                return !string.IsNullOrEmpty(s.spring.hope) ? Loc.T($"Rice from the big paddy. With the seedlings you planted one more thing that day: \"{hope}\". It took all year, and it came up slowly.", $"큰 논에서 난 쌀. 그날 모와 함께 하나를 더 심었죠. '{hope}' 한 해가 걸렸고, 천천히 자랐어요.") : Loc.T("Your share of the big paddy. \"I didn't do anything,\" you said, and the village head wrote your name on the sack anyway.", "큰 논에서 나온 내 몫. 한 게 없다고 했는데도, 이장님은 자루에 내 이름을 적었어요.");
        }
    }

    // ---------------------------------------------------------------- 집들이
    // 말하는 사람 → 말. 마지막 하나는 답장에 따라 다름
    public static List<KeyValuePair<string, string>> PartyLines(StoryState s)
    {
        var l = new List<KeyValuePair<string, string>>();
        void Add(string who, string line) => l.Add(new KeyValuePair<string, string>(who, line));
        Add("rosa", Loc.T("You own one table for one person, so I brought mine. (The village head, who carried it, says nothing.) Sit, sit. It's getting cold.", "혼자 먹는 상 하나밖에 없길래 우리 집 거 가져왔어. (지고 온 이장님이 아무 말도 안 해요.) 앉어, 앉어. 식어."));
        Add("mayor", Loc.T("There's the owner of the house! Here. Toilet paper! So your life unrolls smoothly. That's how it's done!", "집주인 왔네! 자, 휴지! 인생이 술술 풀리라고! 집들이는 원래 이런 거여!"));
        Add("myeong", Loc.T("Laundry soap, so your luck bubbles over. ...What? Yes, it's from my shop. Of course it's from my shop. Where else would I buy it?", "나는 세제. 살림이 거품처럼 일어나라고. ...왜? 우리 가게 거 맞아. 그럼 내가 어디 가서 사 와?"));
        Add("theo", Loc.T("(He puts up a shelf. It fits the wall to the millimeter.) ...When did I measure it? A while ago. I was passing by.", "(선반을 달아요. 벽에 자로 잰 듯 꼭 맞아요.) ...언제 쟀냐고? 좀 됐어. 지나가다가."));
        Add("mina", Loc.T("I drew us! That's Grandma, that's me, that's Uncle. And this one's you. I ran out of paper so you're holding my hand.", "우리 그린 거야! 이건 할머니, 이건 나, 이건 아저씨. 그리고 이게 너. 종이가 모자라서 나랑 손잡고 있어."));
        Add("hangyeol", Loc.T("In my delivery book this house has always said \"empty\". I crossed it out this morning and wrote your name. I practiced first, so the writing's nice.", "제 배달 수첩에 이 집은 쭉 '빈집'이었거든요. 오늘 아침에 줄 긋고 이름을 적었어요. 연습하고 쓴 거라 글씨가 예뻐요."));
        switch (s.ending.reply)
        {
            case "stay": Add("mayor", Loc.T("So you're staying. (He's quiet for a bit, which is rare.) Good. I already put you on the snow-shoveling list. For three winters.", "남는다고. (이장님이 웬일로 잠깐 조용해요.) 잘했네. 눈 치우는 당번표에 벌써 올려놨어. 삼 년 치.")); break;
            case "visit": Add("myeong", Loc.T("Two days a month? Then tell me the day before and I'll pack you something for the train. And bring back city bread. That's the fare.", "한 달에 이틀? 그럼 전날 말해. 기차에서 먹을 거 싸 줄게. 올 때 도시 빵 좀 사 오고. 그게 차비야.")); break;
            default: Add("rosa", Loc.T("Not knowing is fine. I've lived here seventy years and I still don't know. You eat, you sleep, and one day you notice you've stayed.", "모르면 모르는 대로 살어. 나는 칠십 년을 살았는데 아직도 몰라. 먹고 자고 하다 보면, 어느 날 보니 살고 있더라고.")); break;
        }
        return l;
    }

    public static string ToastText(string id)
    {
        switch (id) { case "thanks": return Loc.T("Thank you for coming.", "와 주셔서 고마워요."); case "more": return Loc.T("There's more rice. Eat up.", "밥 더 있어요. 많이 드세요."); default: return Loc.T("(Nothing comes out.)", "(말이 안 나와요.)"); }
    }

    public static string ToastAnswer(string id)
    {
        switch (id) { case "thanks": return Loc.T("Thank you for having us, dear. It's been a long time since there was a light in this house. We could see it from the lane.", "불러 줘서 고맙지. 이 집에 불 켜진 게 얼마 만이여. 골목에서부터 다 보이더라고."); case "more": return Loc.T("Listen to that! \"Eat up,\" they say! (She laughs until she has to wipe her eyes.) That's my line. You've been here too long.", "들었어? 많이 먹으래! (할머니가 눈물까지 닦으며 웃어요.) 그거 내 말인데. 여기 오래 살았네, 오래 살았어."); default: return Loc.T("(Nobody hurries you. Somebody puts a piece of pancake on your rice. Then somebody else does.) That's all right. Eat first.", "(아무도 재촉하지 않아요. 누가 밥 위에 전을 하나 얹어 줘요. 또 누가 하나 얹어요.) 됐어, 됐어. 먹고 해."); }
    }

    // ---------------------------------------------------------------- 크레딧 (점수·등급 없음)
    public static CreditPage MakerPage => new CreditPage(null, Loc.T("My Little Farmstead", "My Little Farmstead"), (Maker.Length > 0 ? Loc.T($"Made by {Maker}", $"만든 사람: {Maker}") + "\n\n" : "") + Loc.T("Fonts: Galmuri11, Pixelify Sans (SIL Open Font License 1.1)\nMade with Unity", "글꼴: 갈무리11, Pixelify Sans (SIL 오픈 폰트 라이선스 1.1)\nUnity로 만들었어요"));
    public static List<CreditPage> Credits(StoryState s)
    {
        string wish = Rites.WishText(s.rites.wish), hope = Spring.HopeText(s.spring.hope);
        var p = new List<CreditPage>
        {
            new CreditPage("World/bg_farmmap_winter", Loc.T("Winter", "겨울"), !string.IsNullOrEmpty(s.rites.wish) ? Loc.T($"You got off the last bus with one bag.\nTo the moon house you tied: \"{wish}\".", $"가방 하나 들고 막차에서 내렸어요.\n달집에는 '{wish}'라고 매달았어요.") : Loc.T("You got off the last bus with one bag.\nSomeone had already lit the floor.", "가방 하나 들고 막차에서 내렸어요.\n누가 벌써 방에 불을 때 놓았어요.")),
            new CreditPage("World/bg_farmmap_spring", Loc.T("Spring", "봄"), !string.IsNullOrEmpty(s.spring.hope) ? Loc.T($"You planted a paddy, one handful at a time.\nAnd in yourself: \"{hope}\".", $"한 줌씩, 논 하나를 다 심었어요.\n나에게는 '{hope}'를 심었어요.") : Loc.T("The neighbors planted the paddy, one handful at a time.\nYou learned the way to the back hill.", "이웃들이 한 줌씩, 논 하나를 다 심었어요.\n나는 뒷산 가는 길을 익혔어요.")),
            new CreditPage("Photos/u_boknal", Loc.T("Summer", "여름"), Loc.T("It rained for days, and nobody asked you to hurry.\nYou put your feet in the creek.", "며칠씩 비가 왔고, 아무도 재촉하지 않았어요.\n개울에 발을 담갔어요.")),
            new CreditPage("Photos/a_rice", Loc.T("Autumn", "가을"), Loc.T("What everyone planted, everyone cut.\nThere is a letter in the ground, next to the kimchi.", "같이 심은 것을 같이 거뒀어요.\n김칫독 옆에, 편지 하나가 묻혀 있어요.")),
            new CreditPage("Photos/a_grave", VillagerDB.Get("rosa").name, Loc.T("The mill starts at six. She says good morning to the old machine first.", "방앗간은 여섯 시에 돌아가요. 할머니는 오래된 기계한테 먼저 인사해요.")),
            new CreditPage("Photos/a_tteok", VillagerDB.Get("theo").name, Loc.T("The forge is lit three days a week. On Sundays the phone rings, and he picks up on the first ring.", "화덕은 일주일에 사흘 켜져요. 일요일엔 전화가 오고, 아저씨는 첫 벨에 받아요.")),
            new CreditPage("Photos/u_bongsunga", VillagerDB.Get("mina").name, Loc.T("She is teaching the dokkaebi fire to read. It is not going well.", "도깨비불에게 글자를 가르치는 중이에요. 잘 안 되고 있어요.")),
            new CreditPage("Photos/u_pancake", VillagerDB.Get("myeong").name, Loc.T("Happy Mart is closed on some Wednesdays. The sign says why, every time, with a drawing of a wave.", "행복슈퍼는 어떤 수요일엔 쉬어요. 팻말에는 매번 이유가 적혀 있어요. 파도 그림과 함께.")),
            new CreditPage("Photos/a_shower", VillagerDB.Get("mayor").name, Loc.T("He rings the bell at five. Some days he is the first to stop working.", "이장님은 다섯 시에 종을 쳐요. 어떤 날은 제일 먼저 일을 놓아요.")),
            new CreditPage("Photos/u_mail", VillagerDB.Get("hangyeol").name, Loc.T("No longer gets lost. Takes the long way anyway.", "이제 길을 안 잃어요. 그래도 먼 길로 돌아가요.")),
            new CreditPage("Photos/a_moon", Loc.T("And you", "그리고 나"), s.ending.reply == "stay" ? Loc.T("You're on the snow-shoveling list for three winters.", "눈 치우는 당번표에 삼 년 치 이름이 올라 있어요.") : s.ending.reply == "visit" ? Loc.T("Two days a month you take the train. You always come back with bread.", "한 달에 이틀은 기차를 타요. 돌아올 땐 늘 빵을 사 와요.") : Loc.T("You still don't know. You bought a second pair of rubber boots, though.", "아직 잘 모르겠어요. 그런데 장화를 한 켤레 더 샀어요.")),
            MakerPage,
            new CreditPage("Photos/e_party", Loc.T("Thank you for playing", "플레이해 주셔서 고마워요"), Loc.T("Life in the village goes on.\nTomorrow morning there will be a broadcast again.", "마을의 삶은 계속돼요.\n내일 아침에도 방송이 나올 거예요.")),
        };
        return p;
    }
}
