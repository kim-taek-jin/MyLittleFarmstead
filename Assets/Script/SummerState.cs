// F-2a: 여름 — 씻어 보내고 쉬어 가는 계절. 유니티에 의존하지 않는 규칙만 (로직 테스트에서도 씁니다).
//
//  여름 N일째 (여름이 온 아침 = 1일째):
//   3일째  이장님 방송: 모레가 단오. 저수지 물가에서 창포를 벨 수 있음 (단오 날까지). 안 베어 가도 할머니가 베어 둠
//   5일째  단오: 마을 정자나무 아래에서 (10~16시) 창포물에 머리 감기 → "씻어 보내고 싶은 것" 하나
//   8~12일째 장마: 닷새 내내 비. 밭에 물을 줄 필요가 없음. 벌(썩는 작물 등)은 없음
//          처마 밑에 앉아 빗소리 듣기 (농장 집 앞, 하루 한 번), 방앗간에서 부침개 (12~18시, 하루 한 번, 날마다 다른 이웃)
//   13일째 갠 아침: 큰 논에서 (8~17시) 쓰러진 모 세우기. 그날 못 하면 이웃들이 세워 둠
//   18일째 복날 탁족: 마을 개울 빨래터에서 (11~17시) 발 담그고 미숫가루, 그리고 낮잠 → 여름의 마지막 절기
//          그날을 놓치면 다음 아침 그냥 지나감 (가을은 옴)
[System.Serializable]
public class SummerState
{
    public bool changpo;                 // 창포를 베어 둠
    public bool danoDone;
    public string washed;                // 창포물에 씻어 보낸 것
    public int eavesDay = -1;            // 마지막으로 처마 밑에 앉은 날
    public int pancakeDay = -1;          // 마지막으로 부침개를 먹은 날
    public int pancakes;                 // 장마 동안 부침개를 같이 먹은 날 수
    public int raised;                   // 세운 모
    public bool riceDone;
    public bool riceMissed;              // 이웃들이 세워 둠
    public bool boknalDone;
    public bool boknalMissed;
    public bool napped;                  // 복날에 낮잠을 잤는지
}

public static class Summer
{
    public const int Season = 2;
    public const int NoticeDay = 3;
    public const int DanoDay = 5, DanoFrom = 10, DanoUntil = 16;
    public const int RainFrom = 8, RainUntil = 12;
    public const int PancakeFrom = 12, PancakeUntil = 18;
    public const int RiceDay = 13, RiceFrom = 8, RiceUntil = 17, RiceSteps = 5;
    public const int BoknalDay = 18, BoknalFrom = 11, BoknalUntil = 17;

    public static readonly string[] WashIds = { "blame", "compare", "hurry" };
    static readonly string[] Guests = { "theo", "mina", "myeong", "mayor", null };   // 장마 닷새: 마지막 날은 할머니와 둘이

    public static bool IsSummer(StoryState s) => s != null && s.season == Season;
    public static int Day(StoryState s, int day) => day - s.seasonStartDay + 1;
    public static int DateOf(StoryState s, int summerDay) => s.seasonStartDay + summerDay - 1;

    // ---------------------------------------------------------------- 날씨: 장마는 꼭 비, 절기 날은 꼭 맑음. 그 밖엔 null (평소 확률)
    public static bool? ForcedRain(StoryState s, int day)
    {
        if (!IsSummer(s)) return null;
        int d = Day(s, day);
        if (d >= RainFrom && d <= RainUntil) return true;
        if (d == DanoDay || d == RiceDay || d == BoknalDay) return false;
        return null;
    }

    public static bool Monsoon(StoryState s, int day) => IsSummer(s) && Day(s, day) >= RainFrom && Day(s, day) <= RainUntil;
    public static bool AfterMonsoon(StoryState s, int day) => IsSummer(s) && Day(s, day) > RainUntil;

    // ---------------------------------------------------------------- 단오
    public static bool CanCutChangpo(StoryState s, int day) => IsSummer(s) && !s.summer.changpo && !s.summer.danoDone && Day(s, day) >= NoticeDay && Day(s, day) <= DanoDay;
    public static bool DanoToday(StoryState s, int day) => IsSummer(s) && Day(s, day) == DanoDay && !s.summer.danoDone;
    public static bool DanoNow(StoryState s, int day, int hour) => DanoToday(s, day) && hour >= DanoFrom && hour < DanoUntil;
    public static void FinishDano(SummerState su, string washed) { su.danoDone = true; su.washed = washed; }

    // ---------------------------------------------------------------- 장마
    public static bool CanSitEaves(StoryState s, int day, bool raining) => IsSummer(s) && raining && s.summer.eavesDay != day;
    public static bool PancakeOpen(StoryState s, int day, int hour) => Monsoon(s, day) && hour >= PancakeFrom && hour < PancakeUntil;
    public static bool CanEatPancake(StoryState s, int day, int hour) => PancakeOpen(s, day, hour) && s.summer.pancakeDay != day;
    public static void EatPancake(SummerState su, int day) { su.pancakeDay = day; su.pancakes++; }

    // 그날 방앗간에 와 있는 이웃 (null = 할머니 혼자)
    public static string Guest(StoryState s, int day)
    {
        if (!Monsoon(s, day)) return null;
        string id = Guests[(Day(s, day) - RainFrom) % Guests.Length];
        return id != null && s.Get(id).met ? id : null;
    }

    // ---------------------------------------------------------------- 갠 날: 모 세우기
    public static bool RiceNow(StoryState s, int day, int hour) => IsSummer(s) && Day(s, day) == RiceDay && !s.summer.riceDone && hour >= RiceFrom && hour < RiceUntil;

    // [E] 한 포기. 다 세웠으면 true
    public static bool Raise(SummerState su)
    {
        if (su.riceDone || su.raised >= RiceSteps) return false;
        su.raised++;
        if (su.raised < RiceSteps) return false;
        su.riceDone = true;
        return true;
    }

    // ---------------------------------------------------------------- 복날 탁족 (여름의 마지막 절기)
    public static bool BoknalToday(StoryState s, int day) => IsSummer(s) && Day(s, day) == BoknalDay && !s.summer.boknalDone;
    public static bool BoknalNow(StoryState s, int day, int hour) => BoknalToday(s, day) && hour >= BoknalFrom && hour < BoknalUntil;
    public static void FinishBoknal(SummerState su, bool napped) { su.boknalDone = true; su.napped = napped; }

    // 이웃이 절기 자리에 가 있어서 평소 자리에 없는지
    public static bool Away(StoryState s, string id, int day, int hour)
    {
        if (!IsSummer(s) || !s.Get(id).met) return false;
        return DanoNow(s, day, hour) || RiceNow(s, day, hour) || BoknalNow(s, day, hour) || (PancakeOpen(s, day, hour) && Guest(s, day) == id);
    }

    // ---------------------------------------------------------------- 아침 (newDay = 막 시작된 날). 놓친 일은 벌 없이 지나감
    public static string Morning(StoryState s, int newDay)
    {
        if (!IsSummer(s)) return null;
        SummerState su = s.summer;
        int d = Day(s, newDay);
        string line = null;
        if (d > RiceDay && !su.riceDone)
        {
            su.riceDone = su.riceMissed = true;
            line = Loc.T("The neighbors stood the fallen rice back up. \"Many hands,\" says the note on your gate.", "이웃들이 쓰러진 모를 다 세워 두었어요. 대문에 쪽지: \"손이 많으니 금방이더라.\"");
        }
        if (d > BoknalDay && !su.boknalDone)
        {
            su.boknalDone = su.boknalMissed = true;
            line = Loc.T("Boknal went by. Someone left a jar of misugaru on your step: \"Rest a little too.\"", "복날이 지나갔어요. 댓돌 위에 미숫가루 한 병: \"너도 좀 쉬어.\"");
        }
        return line;
    }

    // 아침 방송 한 줄 (없으면 null)
    public static string Broadcast(StoryState s, int day)
    {
        if (!IsSummer(s)) return null;
        SummerState su = s.summer;
        int d = Day(s, day);
        if (d == 1) return Loc.T("We have a new mail carrier from today. Look for the red motorbike by the bus stop, and do say hello.", "오늘부터 새 집배원이 우리 마을을 맡았습니다. 버스 정류장 옆 빨간 오토바이 보이면 인사들 해 주이소.");   // F-2b
        if (d == NoticeDay)
            return Loc.T("Dano is the day after tomorrow. The sweet flag is tall by the reservoir. If you're down that way, cut an armful for the hair-washing water.",
                         "모레가 단오입니다. 저수지 물가에 창포가 많이 자랐습니다. 가시는 분은 머리 감을 물에 넣게 한 아름 베어 오이소.");
        if (d == DanoDay - 1) return Loc.T("Dano tomorrow! Under the zelkova, from late morning. Bring a towel.", "내일이 단옷날입니다! 오전 늦게 정자나무 아래로, 수건 하나씩 들고 오이소.");
        if (d == DanoDay && !su.danoDone) return Loc.T("Today is Dano. The sweet-flag water is warming under the zelkova.", "오늘 단오입니다. 정자나무 아래에 창포물 데워 놨습니다.");
        if (d == RainFrom - 1) return Loc.T("The monsoon starts tomorrow. Five days of rain, they say. Leave the fields be and stay dry.", "내일부터 장마랍니다. 닷새는 온다니까, 밭일은 놔두고 푹들 쉬이소.");
        if (d == RainFrom) return Loc.T("It's the monsoon. Grandma Boksun is frying pancakes at the mill every afternoon till it stops.", "장마 시작입니다. 비 그칠 때까지 오후마다 방앗간에서 복순 할머니가 부침개 부치신답니다.");
        if (d == RiceDay && !su.riceDone) return Loc.T("The rain's stopped! Some of the rice got knocked down. Hands to the big paddy, please.", "비가 갰습니다! 모가 좀 쓰러졌습니다. 손 있는 분은 큰 논으로 좀 나와 주이소.");
        if (d == BoknalDay - 2) return Loc.T($"Boknal, the dog days, is in two days (day {DateOf(s, BoknalDay)}). No work that day. That's an order.", $"모레({DateOf(s, BoknalDay)}일째)가 복날입니다. 그날은 일 금지입니다. 이장 명령입니다.");
        if (d == BoknalDay - 1) return Loc.T("Boknal tomorrow. We'll put our feet in the creek by the laundry stones.", "내일 복날입니다. 빨래터 개울에 발 담그러 오이소.");
        if (d == BoknalDay && !su.boknalDone) return Loc.T("Boknal today! Put down whatever you're holding and come to the creek.", "오늘 복날입니다! 들고 있는 거 다 내려놓고 개울로 오이소.");
        return null;
    }

    // ---------------------------------------------------------------- 글
    public static string WashText(string id)
    {
        switch (id)
        {
            case "blame": return Loc.T("blaming myself", "나를 탓하는 마음");
            case "compare": return Loc.T("comparing myself to others", "남과 견주는 마음");
            case "hurry": return Loc.T("always being in a hurry", "조급한 마음");
            default: return "";
        }
    }

    // 복날에 할머니가 하는 말: 단오에 무엇을 씻어 보냈는지에 따라
    public static string RestLine(string washed)
    {
        switch (washed)
        {
            case "blame": return Loc.T("You washed the blame out of your hair, remember? So don't go blaming yourself for sitting down.", "단옷날 네 탓은 씻어 보냈잖여. 앉아 쉰다고 또 네 탓 하지 말어.");
            case "compare": return Loc.T("Look at the creek. It isn't racing the one in the next village.", "저 개울 좀 봐. 옆 동네 개울이랑 견주간디.");
            case "hurry": return Loc.T("The hurry's gone down the creek by now. Halfway to the sea. Let it go on ahead.", "조급한 건 벌써 떠내려가서 바다 다 갔겄다. 먼저 가라 그래.");
            default: return Loc.T("Sitting down isn't laziness, dear. Even an ox lies down on Boknal.", "쉬는 건 게으른 게 아니여. 복날엔 소도 눕는 거여.");
        }
    }

    // 처마 밑에서: 날마다 다른 한 줄
    public static string EavesLine(int day)
    {
        switch (((day % 5) + 5) % 5)
        {
            case 0: return Loc.T("(Rain drips off the eaves in a line of little holes in the dirt.)", "(처마 끝 낙숫물이 흙바닥에 조그만 구멍을 한 줄로 파 놓았어요.)");
            case 1: return Loc.T("(You listen. The roof, the jars, the leaves: each one has its own sound.)", "(가만히 들어 봐요. 지붕, 장독, 잎사귀. 저마다 소리가 달라요.)");
            case 2: return Loc.T("(A frog sits under the eaves too. Neither of you says anything.)", "(개구리도 처마 밑에 들어와 있어요. 둘 다 아무 말 안 해요.)");
            case 3: return Loc.T("(In the city, rain meant wet socks and late trains. Here it's only rain.)", "(도시에서 비는 젖은 양말과 늦은 전철이었어요. 여기선 그냥 비예요.)");
            default: return Loc.T("(There's nothing to do. You keep checking. There's really nothing to do.)", "(할 일이 없어요. 자꾸 확인해 봐요. 정말로 할 일이 없어요.)");
        }
    }

    // 방앗간 부침개: 그날 온 이웃의 말 (null = 할머니와 둘이)
    public static string PancakeLine(string guest)
    {
        switch (guest)
        {
            case "theo": return Loc.T("Can't light the forge in this damp. ...Give me the crispy edge.", "눅눅해서 화덕을 못 피운다. ...가장자리 바삭한 데는 내 거다.");
            case "mina": return Loc.T("Listen! The pancake sounds JUST like the rain!", "들어 봐! 부침개 소리가 빗소리랑 똑같아!");
            case "myeong": return Loc.T("No customers in this rain. I put up a sign: \"Gone for pancakes.\"", "비 와서 손님도 없어. '부침개 먹으러 감' 써 붙이고 왔지.");
            case "mayor": return Loc.T("I came to check for leaks. ...Officially. Is there soy sauce?", "비 새나 점검하러 왔습니다. ...공식적으로는요. 간장 있습니까?");
            default: return Loc.T("Just us today. He used to eat three on a day like this and say he was full after one.", "오늘은 둘뿐이네. 영감은 이런 날 석 장을 먹고도 한 장 먹었다 그랬어.");
        }
    }
}
