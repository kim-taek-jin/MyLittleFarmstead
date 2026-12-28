using System.Collections.Generic;

// 문구점 외상 장부: 유니티에 의존하지 않는 규칙과 글 (장면은 StationeryScenes, 장부 화면은 LedgerScreen, 그림은 Tools/pixelart/stationery.py).
//
//  첫해 여름 6일째부터 (그 뒤로는 언제든)
//   낮 9~17시    문구점 앞에서 미나와 [E] 세 번: 셔터 올리기 → 외상 장부가 나옴
//   그다음       장부에 적힌 이웃에게 말을 걸면 그때 이야기를 해 주고, 줄을 하나 그음 (순서는 마음대로)
//   네 줄 뒤     번져서 못 읽는 한 줄은 할머니에게 물어봄: "놔둬. 외상이 하나는 있어야 또 오지"
//   마지막       문구점으로 돌아가면 가게에 색이 돌아오고, 내 이름도 한 줄 적음
//  끝난 뒤에는 이레에 하루 미나가 문을 엶.
//  모으는 물건도, 보상도, 날짜 제한도 없음.
[System.Serializable]
public class StationeryState
{
    public int day = -1;                 // 미나가 셔터 앞에 처음 나온 날
    public int lift;                     // 셔터 (0~3)
    public List<string> paid = new List<string>();
    public bool blurAsked;               // 번진 줄을 할머니에게 물어봄
    public bool done;
    public int doneDay = -1;
    public string mine;                  // 내 하드 하나: tab(외상) / cash(돈)
    public int visits, visitDay = -1;
}

// 장부의 한 줄
public class LedgerRow
{
    public string name, item, note;
    public bool crossed, blurred;
}

public static class Stationery
{
    public const int Steps = 3, SummerFrom = 6, From = 9, Until = 17, Cycle = 7, IcePop = 5;
    public const string Blur = "blur", Mine = "mine";
    public static readonly string[] Debtors = { "theo", "mayor", "myeong", "rosa" };
    public static readonly string[] Pays = { "tab", "cash" };

    static StationeryState Of(StoryState s) => s.shop ?? (s.shop = new StationeryState());

    // ---------------------------------------------------------------- 지금
    static bool Season(StoryState s, int day) => s.highestSeason > Summer.Season || (Summer.IsSummer(s) && Summer.Day(s, day) >= SummerFrom);
    public static bool Open(StoryState s, int day) => s != null && Season(s, day) && s.Get("mina").met && s.Get("myeong").met;
    static bool Hours(int hour) => hour >= From && hour < Until;

    public static bool Done(StoryState s) => s != null && Of(s).done;
    public static bool Carrying(StoryState s) => s != null && Of(s).lift >= Steps && !Of(s).done;
    static bool AllPaid(StoryState s) => Of(s).paid.Count >= Debtors.Length;

    // 셔터를 올리는 중 / 장부를 다 돌고 돌아옴 / 여는 날. wet = 비나 눈이 오는지
    public static bool LiftNow(StoryState s, int day, int hour, bool wet) => Open(s, day) && !Of(s).done && Of(s).lift < Steps && Hours(hour) && !wet;
    public static bool ReturnNow(StoryState s, int hour) => Carrying(s) && Of(s).blurAsked && Hours(hour);
    public static bool ShopDay(StoryState s, int day) => Done(s) && (day - Of(s).doneDay) % Cycle == 0;
    public static bool ShopOpen(StoryState s, int day, int hour) => ShopDay(s, day) && Hours(hour);
    public static int DaysToOpen(StoryState s, int day) => (Cycle - (day - Of(s).doneDay) % Cycle) % Cycle;
    public static bool MinaHere(StoryState s, int day, int hour, bool wet) => LiftNow(s, day, hour, wet) || (Carrying(s) && Hours(hour)) || ShopOpen(s, day, hour);     // 장부를 돌리는 동안은 가게를 쓸고 있음

    // 이 이웃에게 장부를 보여 줄 수 있는지. 할머니는 두 번: 할머니 줄, 그리고 번진 줄
    public static bool Owes(StoryState s, string id)
    {
        if (!Carrying(s) || !s.Get(id).met) return false;
        if (System.Array.IndexOf(Debtors, id) >= 0 && !Of(s).paid.Contains(id)) return true;
        return id == "rosa" && AllPaid(s) && !Of(s).blurAsked;
    }

    public static void Lift(StoryState s) { if (Of(s).lift < Steps) Of(s).lift++; }

    // 이 이웃 차례의 줄 (장부에서 그을 줄, 또는 번진 줄)
    public static string RowFor(StoryState s, string id) => Of(s).paid.Contains(id) ? Blur : id;
    public static void Show(StoryState s, string id)
    {
        if (!Owes(s, id)) return;
        if (Of(s).paid.Contains(id)) Of(s).blurAsked = true; else Of(s).paid.Add(id);
    }

    public static void Finish(StoryState s, int day, string pay)
    {
        StationeryState st = Of(s);
        st.done = true; st.doneDay = st.visitDay = day; st.mine = pay;
        s.Unlock("stationery_open");
    }

    public static void Migrate(StoryState s)
    {
        if (s == null) return;
        if (Of(s).paid == null) s.shop.paid = new List<string>();
    }

    // ---------------------------------------------------------------- 알림
    public static string Morning(StoryState s, int newDay)
    {
        if (!Open(s, newDay)) return null;
        StationeryState st = Of(s);
        if (st.day < 0) { st.day = newDay; return Loc.T("Mina is out in front of the closed stationery shop, pulling at the shutter with both hands.", "미나가 문 닫은 문구점 앞에서 셔터를 두 손으로 당기고 있대요."); }
        return ShopDay(s, newDay) ? Loc.T("The stationery shop is open today. Mina is minding it.", "오늘은 문구점 여는 날이에요. 미나가 가게를 봐요.") : null;
    }

    // 생활 일지의 한 줄
    public static string Journal(StoryState s, int day)
    {
        if (!Open(s, day) || Of(s).day < 0) return null;
        StationeryState st = Of(s);
        if (st.done) return ShopDay(s, day) ? Loc.T("Open today, 9 AM to 5 PM", "오늘 여는 날 (아침 9시~저녁 5시)") : Loc.T($"Opens in {DaysToOpen(s, day)} day(s)", $"{DaysToOpen(s, day)}일 뒤에 열어요");
        if (st.lift < Steps) return Loc.T("On a dry day, help Mina with the shutter (9 AM to 5 PM)", "맑은 날 낮에 미나와 셔터 올리기 (아침 9시~저녁 5시)");
        if (!AllPaid(s))
        {
            var left = new List<string>();
            foreach (string id in Debtors) if (!st.paid.Contains(id)) left.Add(RowName(id));
            return Loc.T("Still in the tab book: ", "장부에 남은 이름: ") + string.Join(", ", left);
        }
        return st.blurAsked ? Loc.T("Take the tab book back to the shop (9 AM to 5 PM)", "장부를 문구점에 돌려주기 (아침 9시~저녁 5시)")
                            : Loc.T("One line is smudged. Grandma Boksun may know", "한 줄이 번졌어요. 복순 할머니는 알지도 몰라요");
    }

    public static string Hint(StoryState s, int day, int hour, bool wet)
    {
        if (LiftNow(s, day, hour, wet)) return Loc.T("Mina is tugging at the shutter. [E] Help her", "미나가 셔터를 당기고 있어요. [E] 거들기");
        if (ReturnNow(s, hour)) return Loc.T("[E] Give the tab book back", "[E] 장부 돌려주기");
        if (Carrying(s) && Hours(hour)) return Loc.T("Mina is sweeping the shop. [E] Look at the tab book", "미나가 가게를 쓸고 있어요. [E] 장부 펼쳐 보기");
        if (ShopOpen(s, day, hour)) return Loc.T("The stationery shop is open. [E] Look in", "문구점이 열렸어요. [E] 들르기");
        return null;
    }

    public static string ClosedNote(StoryState s, int day)
    {
        if (!Done(s)) return null;
        if (ShopDay(s, day)) return Loc.T("A note in crayon: \"Open today, 9 to 5. Mina.\"", "크레파스로 쓴 쪽지. \"오늘 여는 날. 아홉 시부터 다섯 시까지. 미나.\"");
        int n = DaysToOpen(s, day);
        return Loc.T($"A note in crayon: \"Open again in {n} day(s). Don't cry. Mina.\"", $"크레파스로 쓴 쪽지. \"{n}일 뒤에 또 열어요. 울지 마세요. 미나.\"");
    }

    // ---------------------------------------------------------------- 셔터와 장부 (Key = 말하는 사람, null = 지문)
    static KeyValuePair<string, string> L(string who, string en, string ko) => new KeyValuePair<string, string>(who, Loc.T(en, ko));

    public static List<KeyValuePair<string, string>> LiftLines(int step)
    {
        switch (step)
        {
            case 0:
                return new List<KeyValuePair<string, string>>
                {
                    L("mina", "The shop grandma called from the hospital! She said, \"Would somebody let some air in for me?\" So Mrs. Myeongsuk gave me the key. ME!", "문구점 할머니가 병원에서 전화했대! \"바람 좀 쐬어 줄래?\" 그랬대. 그래서 명숙 아줌마가 나한테 열쇠를 줬어. 나한테!"),
                    L("mina", "But the shutter won't budge. I've been pulling since breakfast.", "근데 셔터가 꼼짝도 안 해. 아침 먹고부터 당겼는데."),
                    L(null, "(You scrape the rust out of the track with a stick.)", "(막대기로 셔터 홈에 낀 녹을 긁어내요.)"),
                };
            case 1:
                return new List<KeyValuePair<string, string>>
                {
                    L("mina", "One, two... two and a half...", "하나, 둘... 둘 반..."),
                    L(null, "(It goes up by a hand and stops. A smell comes out from under it: erasers, paper, old sugar.)", "(한 뼘 올라가다 멈춰요. 그 틈으로 냄새가 나와요. 지우개, 종이, 오래된 설탕.)"),
                };
            default:
                return new List<KeyValuePair<string, string>>
                {
                    L("mina", "THREE!", "셋!"),
                    L(null, "(The shutter rattles all the way up. Dust hangs in the light. A notebook on a string swings beside the till.)", "(셔터가 드르륵 끝까지 올라가요. 햇빛 속에 먼지가 떠요. 돈통 옆에 끈으로 매단 공책이 흔들려요.)"),
                    L("mina", "\"Tab book.\" What's a tab?", "'외상 장부.' 외상이 뭐야?"),
                    L(null, "(You tell her: it's when you take something now, and promise to pay later.)", "(먼저 가져가고, 돈은 나중에 주기로 약속하는 거라고 알려 줘요.)"),
                    L("mina", "And they just BELIEVED them?", "그걸 그냥 믿어 줬다고?"),
                };
        }
    }

    public static List<KeyValuePair<string, string>> AfterLedger => new List<KeyValuePair<string, string>>
    {
        L("mina", "Five people still haven't paid! ...Wait. I know these people. They're OLD.", "안 갚은 사람이 다섯이나 있어! ...잠깐. 나 이 사람들 아는데. 다 어른이잖아."),
        L("mina", "You go and ask them. I'll stay and sweep. I'm the shopkeeper today.", "언니가 가서 물어봐 줘. 나는 쓸고 있을게. 오늘은 내가 주인이거든."),
    };

    // ---------------------------------------------------------------- 장부
    static string RowName(string id)
    {
        switch (id)
        {
            case "theo": return Loc.T("Dongsu", "동수");
            case "mayor": return Loc.T("Class leader Park", "박 반장");
            case "myeong": return Loc.T("Myeongsuk's boy", "명숙이네 아들");
            case "rosa": return Loc.T("The mill's new bride", "방앗간 새댁");
            case Mine: return Loc.T("From the gray house", "회색 집 언니");
            default: return Loc.T("(smudged)", "(번졌어요)");
        }
    }

    static LedgerRow Row(StoryState s, string id)
    {
        var r = new LedgerRow { name = RowName(id), blurred = id == Blur, crossed = Of(s).paid.Contains(id) };
        switch (id)
        {
            case "theo": r.item = Loc.T("1 ice pop", "하드 하나"); r.note = Loc.T("\"Tomorrow\"", "\"내일 갚음\""); break;
            case "mayor": r.item = Loc.T("1 reel of kite string", "연실 한 타래"); r.note = Loc.T("\"When the wind's good\"", "\"바람 불면 갚음\""); break;
            case "myeong": r.item = Loc.T("20 paper draws", "종이 뽑기 스무 번"); r.note = Loc.T("\"No winners\"", "\"다 꽝\""); break;
            case "rosa": r.item = Loc.T("1 notebook, 1 pencil", "공책 하나, 연필 하나"); r.note = Loc.T("\"Tell no one\"", "\"아무한테도 말 안 함\""); break;
            case Mine:
                r.item = Loc.T("1 ice pop", "하드 하나"); r.crossed = Of(s).mine == "cash";
                r.note = r.crossed ? Loc.T("\"Paid. Come anyway\"", "\"받음. 그래도 또 올 것\"") : Loc.T("\"Has to come back\"", "\"또 와야 함\"");
                break;
            default: r.item = Loc.T("2 cream buns", "크림빵 둘"); r.note = Loc.T("\"I promise\"", "\"꼭\""); break;
        }
        return r;
    }

    // 장부의 줄들. 다 끝난 뒤에는 내 줄이 하나 늘어남
    public static readonly string[] RowIds = { "theo", "mayor", "myeong", "rosa", Blur };
    public static List<LedgerRow> Rows(StoryState s)
    {
        var rows = new List<LedgerRow>();
        foreach (string id in RowIds) rows.Add(Row(s, id));
        if (!string.IsNullOrEmpty(Of(s).mine)) rows.Add(Row(s, Mine));
        return rows;
    }
    public static int RowIndex(string id) => id == Mine ? RowIds.Length : System.Array.IndexOf(RowIds, id);

    // ---------------------------------------------------------------- 이웃들의 이야기
    public static string[] Story(string id)
    {
        switch (id)
        {
            case "theo":
                return new[]
                {
                    Loc.T("...That book's still around?", "...그 장부가 아직 있어?"),
                    Loc.T("It was the day I put a proper edge on a sickle. First time. No money, but I had to do something about it.", "처음으로 낫날을 제대로 세운 날이었다. 돈은 없고, 가만있을 수는 없고."),
                    Loc.T("So I walked round the whole village with that ice pop in my mouth. Slowly. In case anyone asked.", "하드 하나 물고 온 동네를 돌았지. 천천히. 누가 물어봐 줄까 싶어서."),
                    Loc.T("Nobody asked. ...You're the first.", "아무도 안 묻더라. ...네가 처음이다."),
                };
            case "mayor":
                return new[]
                {
                    Loc.T("Class leader Park! That's me! I was class leader then, and I'm village head now. I've come up in the world.", "박 반장! 그거 나여! 그땐 반장, 지금은 이장. 출세했구먼."),
                    Loc.T("Four of us made a kite and had no string. So we got a reel on the tab and took it up on the reservoir bank.", "넷이서 연을 만들었는디 실이 없었어. 외상으로 한 타래 얻어서 저수지 둑에 올라갔지."),
                    Loc.T("Up it went, till the reel was empty. And then, snap. We stood there looking at the sky for a good long while.", "실이 다 풀리도록 올라가더니, 뚝. 넷이서 한참을 하늘만 쳐다봤어."),
                    Loc.T("The other three all live in the city now. ...I ought to call them. I'll tell them the string's still owing.", "나머지 셋은 다 도시로 나갔어. ...전화나 해 볼까. 연실값 아직 안 냈다고."),
                };
            case "myeong":
                return new[]
                {
                    Loc.T("Twenty?! I run a shop, and my boy goes and does twenty paper draws next door?", "스무 번?! 엄마가 가게를 하는데, 옆집 가서 뽑기를 스무 번이나 했어?"),
                    Loc.T("I remember that day. He came home late and I scolded him something awful. He cried, but he wouldn't say where he'd been.", "그날 기억나요. 늦게 와서 엄청 혼냈거든. 울면서도 어디 갔다 왔는지는 끝까지 말을 안 해."),
                    Loc.T("First prize was a ring. A plastic one. It used to hang right there in the window.", "1등이 반지였어요. 플라스틱 반지. 저기 창가에 걸려 있던 거."),
                    Loc.T("...It was my birthday.", "...그날 내 생일이었거든."),
                };
            default:
                return new[]
                {
                    Loc.T("\"The mill's new bride\"... Oh, my. That's me, dear. I never told a soul.", "'방앗간 새댁'... 아이고. 그거 나여. 아무한테도 말 안 했는데."),
                    Loc.T("When I married, I couldn't write my own name. So I steamed rice cakes all day, and at night I practiced, hiding it from him.", "시집올 때 내 이름도 쓸 줄 몰랐어. 낮에는 떡 찌고, 밤이면 영감 몰래 공책에 썼지."),
                    Loc.T("I got to the very last page. And there was a line there that wasn't mine. \"You write well.\"", "그러다 맨 끝 장까지 갔는데, 내 글씨가 아닌 게 한 줄 있어. '잘 쓰네.'"),
                    Loc.T("...He knew. He knew the whole time, that man.", "...다 알고 있었던 거여. 그 양반이."),
                };
        }
    }

    // 줄을 긋고 난 뒤의 한마디
    public static string Paid(string id)
    {
        switch (id)
        {
            case "theo": return Loc.T("Tell her tomorrow came. Took its time.", "내일이 왔다고 전해라. 좀 늦었다고.");
            case "mayor": return Loc.T("Go on, cross it out. ...No, let me. I'm the class leader.", "그어, 그어. ...아니, 내가 그을게. 반장이잖여.");
            case "myeong": return Loc.T("Cross it out nice and straight. I've got a phone call to make.", "반듯하게 그어 줘요. 나는 전화 한 통 해야겠다.");
            default: return Loc.T("Give me the pencil, dear. I'll cross it out myself. I know how to write.", "연필 이리 줘 봐. 내가 그을게. 나 글씨 쓸 줄 알어.");
        }
    }

    // 번진 한 줄
    public static string[] BlurBefore => new[]
    {
        Loc.T("Can't read whose it is? Let me see. Two cream buns, \"I promise\"...", "누구 건지 못 읽겠다고? 어디 봐. 크림빵 둘, '꼭'..."),
        Loc.T("...Leave that one be.", "...그건 놔둬."),
        Loc.T("There ought to be one tab left open. That's how people come back.", "외상이 하나는 있어야 또 오지."),
    };
    public static string BlurAfter => Loc.T("Now go and give it back to the shop. Mina must have swept it three times over by now.", "이제 가게에 돌려줘. 미나가 벌써 세 번은 쓸었겠다.");

    // ---------------------------------------------------------------- 돌려주는 날
    public static List<KeyValuePair<string, string>> ReturnLines => new List<KeyValuePair<string, string>>
    {
        L("mina", "Everybody's crossed out! ...Except this one.", "다 그었네! ...이거 하나만 빼고."),
        L(null, "(You tell her what Grandma Boksun said. Mina thinks about it for a long time.)", "(복순 할머니 말을 전해 줘요. 미나가 한참 생각해요.)"),
        L("mina", "I read the whole book to the shop grandma on the phone. She laughed and laughed. Then she went quiet. Then she laughed again.", "문구점 할머니한테 전화로 장부 다 읽어 줬어. 막 웃으셨어. 그러다 조용해졌어. 그러다 또 웃었어."),
        L("mina", "And she said, \"Would you open it for me? Just one day a week.\" So I'm a real shopkeeper now!", "그러더니 \"일주일에 하루만 열어 줄래?\" 하셨어. 그러니까 나 이제 진짜 주인이야!"),
    };
    public static List<KeyValuePair<string, string>> ColorLines => new List<KeyValuePair<string, string>>
    {
        L(null, "(The sign turns yellow again, and the wall lilac. Somebody chose that color, once.)", "(간판이 다시 노래지고 벽이 연보랏빛이 돼요. 누군가 고른 색이었어요.)"),
        L("mina", "You're my first customer! An ice pop! Mrs. Myeongsuk filled the box for me.", "언니가 첫 손님이야! 하드 하나! 명숙 아줌마가 한 통 채워 줬어."),
    };
    public static string PayAsk => Loc.T("How will you pay for the ice pop?", "하드 값은 어떻게 할까요?");
    public static string PayText(string id) => id == "cash" ? Loc.T($"Pay now ({IcePop} gold)", $"지금 낼게 ({IcePop}골드)") : Loc.T("Put it on my tab", "외상으로 달아 줘");
    public static string PayReply(string id) => id == "cash"
        ? Loc.T("Paid! ...Hey, that doesn't mean you can stop coming. I'm writing that down too.", "받았습니다! ...근데 갚았다고 안 오면 안 돼. 그것도 적어 놓을 거야.")
        : Loc.T("Hee hee. Now you HAVE to come back. It's in the book.", "히히. 그럼 또 와야 돼. 장부에 적었다?");
    public static string Diary => Loc.T("Took the old tab book around the village. The stationery shop has its color back.", "외상 장부를 들고 마을을 돌았다. 문구점에 색이 돌아왔다.");
    public static string Heart => Loc.T("The shop opens one day a week now.", "이제 이레에 하루 문구점이 열려요.");

    // ---------------------------------------------------------------- 여는 날
    public const int VisitCount = 5;
    public static string Visit(StoryState s, int day)
    {
        StationeryState st = Of(s);
        if (st.visitDay == day) return st.visits == 0 ? Loc.T("We're open! ...You were just here.", "어서 오세요! ...방금 왔잖아.") : Loc.T("Back again? You can just look. Looking's free.", "또 왔어? 구경만 해도 돼. 구경은 공짜야.");
        st.visitDay = day;
        return VisitLine(st.visits++ % VisitCount);
    }
    public static string VisitLine(int n)
    {
        switch (n)
        {
            case 0: return Loc.T("Mr. Dongsu came. He bought one ice pop and walked all the way round the village with it. I asked him what the good news was. He went red!", "동수 아저씨가 왔다 갔어. 하드 하나 사서 온 동네를 한 바퀴 돌던데? 무슨 좋은 일 있냐고 물어보니까 빨개졌어!");
            case 1: return Loc.T("Want a paper draw? ...Blank! Nobody's won the ring yet. I check every time.", "뽑기 할래? ...꽝! 반지는 아직 아무도 못 뽑았어. 내가 맨날 확인해.");
            case 2: return Loc.T("Grandma Boksun bought a notebook. She said she's writing down her recipes. In the front she wrote \"You write well.\" To herself!", "복순 할머니가 공책 샀어. 떡 만드는 법 적을 거래. 맨 앞에 '잘 쓰네'라고 써 놨더라. 자기한테!");
            case 3: return Loc.T("The village head came with a kite and no string. He wanted it on the tab. I said yes. He looked really happy about it.", "이장 할아버지가 연만 들고 왔어. 실은 외상으로 달래. 그러라고 했더니 되게 좋아하셨어.");
            default: return Loc.T("The shop grandma calls when I close up. She doesn't ask what I sold. She asks who came.", "문 닫을 때 되면 문구점 할머니가 전화해. 뭐 팔았냐고는 안 물어봐. 누가 왔냐고 물어봐.");
        }
    }
}
