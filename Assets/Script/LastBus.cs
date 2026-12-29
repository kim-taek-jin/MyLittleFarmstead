using System.Collections.Generic;

// 막차에서 내린 사람: 게임을 끝맺는 이야기. 유니티에 의존하지 않는 규칙과 글 (장면은 LastBusScenes, 그림은 Tools/pixelart/lastbus.py).
//
//  첫날 내가 받은 것을 이번에는 내가 해 줌.
//   두 번째 대보름 다음 날 아침  이장님 방송: 빈집(감나무 집)에 사람이 온다
//   그날 6~19시   빈집 앞에서 [E] 세 번: 길 쓸기(이장님) → 아궁이에 불(동수 아저씨) → 이불 깔기(할머니)
//   그날 19~23시  버스 정류장에서 [E]: 막차 → 첫마디 → 빈집 → 불빛 → 에필로그와 크레딧
//  못 가면 버스가 하루씩 늦음. 준비를 덜 해도 이웃들이 마저 해 둠. 점수도 실패도 없음.
//  끝난 뒤에는 그 사람이 빈집에 살고, 날이 지날수록 조금씩 색이 돌아옴.
[System.Serializable]
public class LastBusState
{
    public int day = -1;          // 막차가 오는 날 (-1 = 아직 정해지지 않음)
    public int late;              // 하루씩 늦어진 횟수
    public int prep;              // 준비 (0~3)
    public bool done;
    public int doneDay = -1;
    public string said, answer;   // 내 첫마디, 누가 불을 땠느냐는 물음에 한 대답
}

public static class LastBus
{
    public const int Steps = 3, PrepFrom = 6, BusFrom = 19, BusUntil = 23;
    public static readonly string[] Words = { "eaten", "cold", "bag" }, Answers = { "same", "village", "smile" };
    static readonly string[] Helpers = { "mayor", "theo", "rosa" };

    static LastBusState Of(StoryState s) => s.bus ?? (s.bus = new LastBusState());
    public static bool Done(StoryState s) => s != null && Of(s).done;
    public static bool Today(StoryState s, int day) => SecondWinter.On(s) && !Of(s).done && Of(s).day == day;
    public static bool PrepNow(StoryState s, int day, int hour) => Today(s, day) && Of(s).prep < Steps && hour >= PrepFrom && hour < BusFrom;
    public static bool BusNow(StoryState s, int day, int hour) => Today(s, day) && hour >= BusFrom && hour < BusUntil;
    public static bool FireLit(StoryState s, int day) => Today(s, day) && Of(s).prep >= 2;

    // 준비를 거드는 이웃은 한 번에 한 사람만 (가게를 오래 비우지 않게)
    public static string Helper(StoryState s, int day, int hour) => PrepNow(s, day, hour) ? Helpers[Of(s).prep] : null;
    public static bool Away(StoryState s, string id, int day, int hour) => Helper(s, day, hour) == id && s.Get(id).met;
    public static void Prep(StoryState s) { if (Of(s).prep < Steps) Of(s).prep++; }

    // 아침마다. 막차를 못 맞이했으면 하루 늦어짐 (처음 한 번만 까닭을 알려 줌)
    public static string Morning(StoryState s, int newDay)
    {
        if (!SecondWinter.On(s) || !s.second.moonDone || Of(s).done) return null;
        LastBusState b = Of(s);
        bool first = b.day < 0;
        if (!first && newDay > b.day) b.late++;
        b.day = newDay;
        return !first && b.late == 1 ? Loc.T("The bus couldn't get over the pass last night. The driver says it comes this evening instead.", "어젯밤엔 버스가 고개를 못 넘었대요. 오늘 저녁에 온다고 기사님이 전화하셨어요.") : null;
    }

    // 막차가 오는 날은 맑음 (눈이 오면 버스가 안 다녀서)
    public static bool? ForcedSnow(StoryState s, int day) => SecondWinter.On(s) && s.second.moonDone && !Of(s).done ? false : (bool?)null;

    public static string Broadcast(StoryState s, int day)
    {
        if (!Today(s, day)) return null;
        if (Of(s).late == 0) return Loc.T("One item today. Somebody's coming to the persimmon-tree house. Yes, the empty one. On the last bus, seven o'clock. Anyone with free hands, come by during the day.",
                                          "오늘 소식은 하나입니다. 감나무 집에 사람이 옵니다. 예, 그 빈집이요. 저녁 일곱 시 막차랍니다. 손 비는 분은 낮에 잠깐 들러 주십시오.");
        return Of(s).late % 2 == 1 ? Loc.T("The last bus, seven o'clock this evening. We're keeping the floor warm.", "오늘 저녁 일곱 시 막차입니다. 방은 안 식게 때고 있습니다.") : null;
    }

    public static string NextText(StoryState s, int day)
    {
        if (Done(s)) return Loc.T("One more light in the village", "불 켜진 집이 하나 늘었어요");
        if (SecondWinter.On(s) && s.second.moonDone && !Today(s, day)) return Loc.T("The embers are still warm. Tomorrow there will be news", "재가 아직 따뜻해요. 내일 아침에 소식이 있어요");
        if (!Today(s, day)) return null;
        return Of(s).prep < Steps ? Loc.T("Someone is coming on the last bus. Get the empty house ready", "막차로 누가 와요. 빈집을 치워 둬요") : Loc.T("Meet the last bus at the stop, from 7 PM", "저녁 일곱 시부터 정류장에서 막차 마중");
    }

    // ---------------------------------------------------------------- 준비
    public static string Hint(StoryState s, string spot, int day, int hour)
    {
        if (spot == "busbench" && BusNow(s, day, hour)) return Loc.T("The last bus is due. [E] Sit and wait", "막차가 올 시간이에요. [E] 앉아서 기다리기");
        if (spot != "houseA") return null;
        if (PrepNow(s, day, hour)) return StepHint(Of(s).prep);
        if (Today(s, day)) return hour < BusFrom ? Loc.T("The house is ready. The last bus comes at seven", "준비가 다 됐어요. 막차는 저녁 일곱 시") : Loc.T("The house is ready. Off to the bus stop", "준비가 다 됐어요. 정류장으로 가요");
        return Outside(s, day, hour) ? Loc.T("[E] Say hello", "[E] 인사하기") : null;
    }
    static string StepHint(int step) => step == 0 ? Loc.T("Nobody has swept here in years. [E] Sweep the path", "몇 해째 쓸지 않은 길이에요. [E] 쓸기")
                                      : step == 1 ? Loc.T("[E] Light the firebox", "[E] 아궁이에 불 때기") : Loc.T("[E] Lay out the bedding", "[E] 이불 깔기");

    // 한 단계를 마치면 거들던 이웃이 하는 말. step = 막 마친 단계
    public static List<KeyValuePair<string, string>> PrepLines(int step)
    {
        var l = new List<KeyValuePair<string, string>>();
        void Say(string who, string en, string ko) => l.Add(new KeyValuePair<string, string>(who, Loc.T(en, ko)));
        if (step == 0)
        {
            Say("mayor", "You don't sweep in front of an empty house. That's what I always say. ...(He sweeps the last bit himself.) So it's not one anymore.", "빈집 앞은 안 쓰는 거라고, 내가 늘 그랬지. ...(남은 데를 이장님이 마저 쓸어요.) 그러니께 이제 빈집이 아닌 거여.");
            Say("mayor", "The son who owns it called. Said better a fire in it than a lock on it.", "집주인 아들이 전화를 했어. 잠가 두느니 누가 불이라도 때 주면 좋겠다고.");
        }
        else if (step == 1)
        {
            Say("theo", "(The firebox is already warm.) ...Stone floor's cold when it's been empty. Takes three days. I started the day before yesterday.", "(아궁이가 벌써 따뜻해요.) ...오래 빈 집은 구들이 식어서, 사흘은 때야 돼. 그저께부터 때고 있었다.");
            Say("theo", "...Yours took four.", "...네 집은 나흘 걸렸고.");
        }
        else
        {
            Say("rosa", "Put it down now, not later. Then it's warm when they get under it. (She pats the quilt flat.)", "이불은 미리 깔아 놔야 돼. 그래야 들어갈 때 뜨뜻하지. (할머니가 이불을 손으로 판판하게 펴요.)");
            Say("rosa", "What are you looking at? You didn't think that floor of yours got warm by itself, the night you came?", "뭘 그렇게 봐? 자네 오던 날 밤에, 그 방이 저절로 뜨뜻했는 줄 알았어?");
            Say(null, "(You think of that first night, and the breakfast on the step. \"Old houses get good sun,\" she'd said.)", "(그 첫날 밤과, 댓돌의 밥상을 떠올려요. 할머니는 \"볕이 잘 들어서 그래\"라고 했었지요.)");
        }
        return l;
    }

    public static string NotReady => Loc.T("(You never did finish at the empty house. But when you passed by just now there was smoke from the chimney. Somebody did the rest.)", "(빈집 준비를 다 못 했어요. 그런데 아까 지나올 때 보니 굴뚝에서 연기가 나고 있었어요. 누가 마저 해 둔 거예요.)");

    // ---------------------------------------------------------------- 막차
    public static string NewName => Loc.T("Someone new", "새로 온 사람");
    public static string Waiting => Loc.T("(You sit down on the bench. The road is quiet. Then the snow on the far bend turns yellow.)", "(의자에 앉아서 기다려요. 길은 조용해요. 그러다 저쪽 모퉁이의 눈이 노랗게 밝아져요.)");
    public static string GotOff => Loc.T("(The bus goes. Somebody is standing where it was. One bag. A gray coat. They look at the sign, then at the road, then at the sign again.)", "(버스가 가고, 그 자리에 누가 서 있어요. 가방 하나, 잿빛 외투. 표지판을 보고, 길을 보고, 다시 표지판을 봐요.)");
    public static string Ask => Loc.T("(You know that face. You wore it once.) What do you say first?", "(아는 얼굴이에요. 나도 저런 얼굴로 내렸으니까요.) 뭐라고 할까요?");
    public static string WordText(string id) => id == "eaten" ? Loc.T("\"Have you eaten?\"", "\"밥은 먹었어요?\"") : id == "cold" ? Loc.T("\"You came a long way. Cold, isn't it?\"", "\"먼 길 왔네요. 춥죠?\"") : Loc.T("(Pick up the bag.)", "(말없이 가방을 들어요.)");

    public static List<string> Meeting(StoryState s)
    {
        var l = new List<string>();
        switch (Of(s).said)
        {
            case "eaten": l.Add(Loc.T("...Sorry? Oh. No. I was going to, and then... I don't know when I last did.", "...네? 아, 아니요. 먹으려고 했는데... 언제 먹었는지 모르겠어요.")); break;
            case "cold": l.Add(Loc.T("I'm all right. ...No. Yes. I'm cold. I hadn't noticed.", "괜찮아요. ...아니, 네. 추워요. 추운 줄도 몰랐네요.")); break;
            default: l.Add(Loc.T("Oh, I can... (They don't let go at first. Then they do.) ...Thank you. It's not heavy. It's just been a while.", "아, 제가... (처음엔 손잡이를 안 놓아요. 그러다 놓아요.) ...고맙습니다. 무겁지는 않은데, 오래 들고 있었어요.")); break;
        }
        l.Add(Loc.T("There was a snowman, just before the stop. Looking right at the bus. I thought, well, somebody's waiting.", "내리기 전에 눈사람을 봤어요. 버스 쪽을 보고 서 있더라고요. 누가 기다리긴 하는구나 했어요."));
        if (s.second.wishFor == "bus")
            l.Add(Loc.T("I was late, you know. I ran, and I thought I'd missed it. The driver had waited. I asked him why, and he said he just had a feeling.", "저 사실 늦었거든요. 뛰면서도 놓친 줄 알았어요. 그런데 기사님이 기다리고 계셨어요. 왜 기다리셨냐니까, 그냥 그러고 싶더래요."));
        return l;
    }

    // ---------------------------------------------------------------- 빈집
    public static string Door => Loc.T("(You walk up together, not saying much. The path is swept. When the door opens, warm air comes out.)", "(말없이 같이 걸어왔어요. 길은 쓸려 있고, 문을 여니 따뜻한 공기가 나와요.)");
    public static string Warm => Loc.T("It's warm. ...They told me it was an empty house. I don't know anyone here. Who lit the fire?", "따뜻해요. ...빈집이라고 들었는데요. 저, 여기 아는 사람도 없는데. 누가 불을 때 놨어요?");
    public static string AnswerAsk => Loc.T("Who lit the fire?", "누가 불을 땠을까요?");
    public static string AnswerText(string id) => id == "same" ? Loc.T("\"It was warm when I came, too.\"", "\"저 올 때도 따뜻했어요.\"") : id == "village" ? Loc.T("\"Everybody.\"", "\"다 같이요.\"") : Loc.T("(Just smile.)", "(그냥 웃어요.)");
    public static string AnswerReply(string id) => id == "same" ? Loc.T("...You came like this too?", "...이렇게 오셨어요? 저처럼?") : id == "village" ? Loc.T("Everybody? For... (They look at the swept path, all the way back to the road.)", "다 같이요? 저 하나... (쓸어 놓은 길을 큰길까지 눈으로 되짚어요.)") : Loc.T("(They look at you, and don't ask again. Something in their shoulders comes down a little.)", "(나를 보더니 더 묻지 않아요. 올라가 있던 어깨가 조금 내려와요.)");
    public static string Floor => Loc.T("(They take off a glove and lay a palm on the floor. They stay like that for a long time.)", "(장갑을 벗고 방바닥에 손바닥을 대 봐요. 한참을 그대로 있어요.)");
    public static string Night => Loc.T("...I think I'll sleep tonight.", "...오늘은 잘 수 있을 것 같아요.");
    public static string Lit => Loc.T("(The door slides shut. A moment later the paper windows turn yellow, one after the other.)", "(문이 닫혀요. 조금 있다가 창호지가 하나씩 노랗게 밝아져요.)");

    public static string[] Counting => new[]
    {
        Loc.T("Shh. I'm counting. Lit windows.", "쉿. 세고 있었어. 불 켜진 집."),
        Loc.T("The mill, the hardware store, the shop, the hall. Yours, down the lane. ...And that one.", "방앗간, 철물점, 슈퍼, 회관. 저 아래 자네 집. ...그리고 저 집."),
        Loc.T("You came, and it was one more. Now it's one more again. (He counts once more from the start, just to hear it.)", "자네가 와서 하나 늘었는데, 오늘 또 하나 늘었네. (이장님이 처음부터 한 번 더 세요. 그냥 세어 보고 싶은가 봐요.)"),
        Loc.T("Go on, get some sleep. I'll keep the broadcast down tomorrow. There's a house that'll be sleeping in.", "어여 들어가 자. 내일 방송은 작게 할 거여. 늦잠 자는 집이 있으니께."),
    };

    // ---------------------------------------------------------------- 에필로그 (오프닝과 마주 보는 세 장)
    public static readonly (string pic, string en, string ko)[] Panels =
    {
        ("ep_night", "I got off that bus once, with one suitcase. I never knew who had lit the fire.", "나도 가방 하나 들고 그 버스에서 내렸어요. 누가 불을 때 놨는지는 몰랐어요."),
        ("ep_morning", "The next morning there was a bowl on the step. Washed, and turned upside down.", "다음 날 아침, 그 집 댓돌에 그릇이 하나 놓여 있었어요. 씻어서 엎어 놓은 그릇이었어요."),
        ("ep_morning_color", "I still don't know their name. That's all right. A floor takes a while to warm.", "아직 이름은 몰라요. 괜찮아요. 구들은 원래 천천히 따뜻해지니까요."),
    };

    public static List<CreditPage> Credits(StoryState s)
    {
        string said = Of(s).said;
        return new List<CreditPage>
        {
            new CreditPage("Photos/y_snow", Loc.T("First snow", "첫눈"), Loc.T("The snowman is still facing the bus stop.", "눈사람은 아직도 정류장 쪽을 보고 서 있어요.")),
            new CreditPage("Photos/y_dongji", Loc.T("Winter solstice", "동지"), Loc.T("Seven bowls, and one more.\nNow we know who it was for.", "일곱 그릇, 그리고 하나 더.\n누구 것이었는지 이제 알아요.")),
            new CreditPage("Photos/y_moon", Loc.T("The first full moon", "정월대보름"), Loc.T("You said it, and the fire went up.", "내가 말하니 불이 올라갔어요.")),
            new CreditPage("Photos/y_bus", Loc.T("The last bus", "막차"), said == "eaten" ? Loc.T("The first thing you said was \"Have you eaten?\"\nYou sounded just like them.", "첫마디는 \"밥은 먹었어요?\"였어요.\n어느새 이 동네 말이 됐어요.") : said == "cold" ? Loc.T("The first thing you said was \"You came a long way.\"\nSo had you.", "첫마디는 \"먼 길 왔네요\"였어요.\n나도 먼 길을 왔어요.") : Loc.T("You didn't say anything. You took the bag.\nThat was enough.", "아무 말 없이 가방을 들었어요.\n그걸로 됐어요.")),
            Ending.MakerPage,
            new CreditPage("World/ep_morning_color", Loc.T("Thank you for playing", "플레이해 주셔서 고마워요"), Loc.T("There's a light on in one more house.\nYou can stay as long as you like.", "불 켜진 집이 하나 늘었어요.\n있고 싶은 만큼 있다 가세요.")),
        };
    }

    // ---------------------------------------------------------------- 그 뒤: 빈집에 사는 사람
    static int Since(StoryState s, int day) => day - Of(s).doneDay;
    public static int Stage(StoryState s, int day) { int d = Done(s) ? Since(s, day) : 0; return d >= 14 ? 3 : d >= 7 ? 2 : d >= 3 ? 1 : 0; }
    public static bool Outside(StoryState s, int day, int hour) => Done(s) && Since(s, day) >= 1 && hour >= 10 && hour < 17;
    public static bool HouseLit(StoryState s, int hour) => Done(s) && (hour >= 18 || hour < 7);
    public static bool Smoke(StoryState s, int day, int hour) => FireLit(s, day) || (Today(s, day) && hour >= BusFrom) || (Done(s) && (hour >= 17 || hour < 9));
    public static string Hello(StoryState s, int day)
    {
        switch (Stage(s, day))
        {
            case 0: return Since(s, day) == 1 ? Loc.T("I slept until eleven. ...Nobody woke me. Is that all right here?", "열한 시까지 잤어요. ...아무도 안 깨우더라고요. 여기는 그래도 돼요?") : Loc.T("Somebody left radishes on my step. I've been asking whose they are. Everybody says \"not mine.\"", "댓돌에 누가 무를 두고 갔어요. 누구 거냐고 물어봐도 다들 자기는 아니래요.");
            case 1: return Loc.T("I bought a broom. It's a good broom. I've only used it as far as the gate, so far.", "빗자루를 샀어요. 좋은 빗자루예요. 아직은 대문까지만 쓸어 봤어요.");
            case 2: return Loc.T("The little one asked what my favorite color was, and I had to think. I'm still thinking. It's nice to be asked.", "꼬마가 무슨 색을 좋아하냐고 물었는데, 한참 생각했어요. 아직도 생각 중이에요. 누가 물어봐 주니까 좋더라고요.");
            default: return Loc.T("Have you eaten? ...Oh. I just said it, didn't I? I made too much. Come in, it's warm.", "밥은 먹었어요? ...어, 저 방금 그 말 했죠? 밥을 많이 했어요. 들어와요, 따뜻해요.");
        }
    }

    public static string Diary => Loc.T("Someone got off the last bus. I don't know their name yet. The floor was warm.", "막차에서 누가 내렸다. 이름은 아직 모른다. 방은 따뜻했다.");
    public static string Heart => Loc.T("One more lit window.", "불 켜진 집이 하나 늘었어요.");
    public static void Finish(StoryState s, int day) { LastBusState b = Of(s); b.done = true; b.prep = Steps; b.doneDay = day; s.Unlock("lastbus"); }
    public static void Migrate(StoryState s) { if (s != null) Of(s); }
}
