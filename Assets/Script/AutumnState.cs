// F-3a: 가을 — 거두고, 나누고, 묻어 두는 계절. 유니티에 의존하지 않는 규칙만 (로직 테스트에서도 씁니다).
//
//  가을 N일째 (가을이 온 아침 = 1일째):
//   4일째  성묘 길: 뒷산 산소의 풀 베기 (9~16시). 할머니의 영감님 산소
//   6일째  송편 빚기: 저녁(17~21시) 방앗간에서. 소를 하나 고름
//   7일째  추석: 낮(10~18시) 미나의 부모님, 동수 아저씨의 딸이 마을에 옴. 14~18시 감나무 집에 그 집 아들이 와서 한결이 맡아 둔 편지를 전함
//          저녁(18~22시) 정자나무 아래 달맞이. 새 소원은 빌지 않음: 한 해 동안 고른 말들이 달 아래에서 돌아옴
//          그날 밤 내내 감나무 집 창에 불이 켜져 있음. 다음 아침 다들 떠나고 열쇠는 이장님께
//   12일째 벼 베기: 큰 논에서 (9~17시). 모내기 날 심은 바람이 돌아옴
//   19일째 배추 절이기, 20일째 김장: 내 집 마당에서 (10~18시, 10~17시). 내년의 나에게 편지를 써서 김장독 옆에 묻음
//          → 가을의 마지막 절기. 엔딩은 김장이 지난 뒤에만 (StoryEvents.EndingReady)
//  놓친 날은 벌 없이 지나감. 김장을 놓치면 이웃들이 독을 묻어 두고 빈 종이를 남김 → 혼자 편지를 쓸 수 있음
[System.Serializable]
public class AutumnState
{
    public bool started;                 // F-3a 이후의 가을인지 (이전 저장은 불러온 날을 1일째로 다시 셈)
    public int weeds;                    // 벤 풀
    public bool graveDone, graveMissed;
    public bool songDone;
    public string filling;               // 송편 소
    public bool metParents, metDaughter;
    public bool letterGiven;             // 감나무 집 편지가 전해짐 (직접 보았든 아니든)
    public bool sawLetter;               // 그 자리에 있었음
    public bool moonDone;
    public int cut;                      // 벤 볏단
    public bool riceDone, riceMissed;
    public int salted;                   // 절인 배추
    public bool saltDone, saltMissed;
    public int stuffed;                  // 속 넣은 포기
    public bool gimjangDone, gimjangMissed;
    public string letter;                // 내년의 나에게 쓴 말 (null = 아직)
    public int closedDay = -1;     // F-3b: 행복슈퍼가 쉬는 날 (명숙 아주머니가 바다에 가는 날)
    public int letterDay = -1;
}

public static class Autumn
{
    public const int Season = 3;
    public const int GraveDay = 4, GraveFrom = 9, GraveUntil = 16, GraveSteps = 5;
    public const int SongDay = 6, SongFrom = 17, SongUntil = 21, Songpyeon = 4;
    public const int ChuseokDay = 7, GuestsFrom = 10, LetterFrom = 14, MoonFrom = 18, MoonUntil = 22;
    public const int RiceDay = 12, RiceFrom = 9, RiceUntil = 17, RiceSteps = 5, NewRice = 3;
    public const int SaltDay = 19, SaltFrom = 10, SaltUntil = 18, SaltSteps = 4;
    public const int GimjangDay = 20, GimjangFrom = 10, GimjangUntil = 17, GimjangSteps = 5, Kimchi = 4;

    public static readonly string[] FillingIds = { "sesame", "bean", "chestnut" };
    public static readonly string[] LetterIds = { "enough", "rest", "call" };
    public static readonly string[] SongGuests = { "rosa", "mina", "myeong", "hangyeol" };

    public static bool IsAutumn(StoryState s) => s != null && s.season == Season;
    public static int Day(StoryState s, int day) => day - s.seasonStartDay + 1;
    public static int DateOf(StoryState s, int autumnDay) => s.seasonStartDay + autumnDay - 1;
    public static bool YearDone(StoryState s) => s != null && s.autumn.gimjangDone;

    // 가을이 온 아침, 또는 F-3a 이전 가을 저장을 불러왔을 때 (절기를 한꺼번에 놓치지 않게 오늘을 1일째로)
    public static void Begin(StoryState s, int day)
    {
        if (!IsAutumn(s) || s.autumn.started) return;
        s.autumn.started = true;
        s.seasonStartDay = day;
    }

    static bool On(StoryState s, int day, int autumnDay) => IsAutumn(s) && Day(s, day) == autumnDay;
    static bool On(StoryState s, int day, int hour, int autumnDay, int from, int until) => On(s, day, autumnDay) && hour >= from && hour < until;

    // 절기 날은 꼭 맑음. 그 밖엔 null (평소 확률)
    public static bool? ForcedRain(StoryState s, int day)
    {
        if (!IsAutumn(s)) return null;
        int d = Day(s, day);
        return d == GraveDay || d == ChuseokDay || d == RiceDay || d == SaltDay || d == GimjangDay ? false : (bool?)null;
    }

    // ---------------------------------------------------------------- 성묘 길
    public static bool GraveNow(StoryState s, int day, int hour) => On(s, day, hour, GraveDay, GraveFrom, GraveUntil) && !s.autumn.graveDone;
    // 산소가 말끔한지: 가을에 벌초한 뒤로 (다음 해 이야기는 F-4)
    public static bool GraveClean(StoryState s) => s != null && s.autumn.graveDone;

    static bool Step(ref int count, int steps, ref bool done)
    {
        if (done || count >= steps) return false;
        count++;
        if (count < steps) return false;
        done = true;
        return true;
    }

    public static bool CutWeed(AutumnState a) => Step(ref a.weeds, GraveSteps, ref a.graveDone);

    // ---------------------------------------------------------------- 송편
    public static bool SongNow(StoryState s, int day, int hour) => On(s, day, hour, SongDay, SongFrom, SongUntil) && !s.autumn.songDone;
    public static void FinishSong(AutumnState a, string filling) { a.songDone = true; a.filling = filling; }

    // ---------------------------------------------------------------- 추석
    public static bool ChuseokToday(StoryState s, int day) => On(s, day, ChuseokDay);
    public static bool GuestsNow(StoryState s, int day, int hour) => On(s, day, hour, ChuseokDay, GuestsFrom, MoonFrom);
    public static bool SonHere(StoryState s, int day, int hour) => On(s, day, hour, ChuseokDay, LetterFrom, MoonFrom);
    public static bool LetterNow(StoryState s, int day, int hour) => SonHere(s, day, hour) && !s.autumn.letterGiven;
    public static bool MoonNow(StoryState s, int day, int hour) => On(s, day, hour, ChuseokDay, MoonFrom, MoonUntil) && !s.autumn.moonDone;
    public static bool MoonNight(StoryState s, int day, int hour) => ChuseokToday(s, day) && hour >= 17;      // 하늘에 보름달 (밤이 조금 밝음)
    public static bool HouseLit(StoryState s, int day, int hour) => ChuseokToday(s, day) && hour >= 17;       // 감나무 집 창에 불

    // ---------------------------------------------------------------- 벼 베기
    public static bool RiceNow(StoryState s, int day, int hour) => On(s, day, hour, RiceDay, RiceFrom, RiceUntil) && !s.autumn.riceDone;
    public static bool CutRice(AutumnState a) => Step(ref a.cut, RiceSteps, ref a.riceDone);
    public static bool PaddyCut(StoryState s) => IsAutumn(s) && s.autumn.riceDone;

    // ---------------------------------------------------------------- 김장 (가을의 마지막 절기)
    public static bool SaltNow(StoryState s, int day, int hour) => On(s, day, hour, SaltDay, SaltFrom, SaltUntil) && !s.autumn.saltDone;
    public static bool Salt(AutumnState a) => Step(ref a.salted, SaltSteps, ref a.saltDone);
    public static bool GimjangNow(StoryState s, int day, int hour) => On(s, day, hour, GimjangDay, GimjangFrom, GimjangUntil) && !s.autumn.gimjangDone;

    // [E] 한 포기. 다 넣었으면 true (절기를 마치는 것은 편지까지 쓴 뒤 FinishGimjang)
    public static bool Stuff(AutumnState a)
    {
        if (a.gimjangDone) return false;
        if (a.stuffed < GimjangSteps) a.stuffed++;
        return a.stuffed >= GimjangSteps;
    }

    public static void FinishGimjang(AutumnState a, string letter, int day) { a.gimjangDone = true; a.letter = letter; a.letterDay = day; }
    public static bool JarBuried(StoryState s) => s != null && s.autumn.gimjangDone;
    public static bool CanWriteAlone(StoryState s) => JarBuried(s) && string.IsNullOrEmpty(s.autumn.letter);
    public static void WriteAlone(AutumnState a, string letter, int day) { a.letter = letter; a.letterDay = day; }

    // ---------------------------------------------------------------- 이웃이 절기 자리에 가 있어서 평소 자리에 없는지
    public static bool Away(StoryState s, string id, int day, int hour)
    {
        if (!IsAutumn(s) || !s.Get(id).met) return false;
        if (id == "myeong" && ShopClosed(s, day)) return true;         // F-3b: 바다에 감
        if (GraveNow(s, day, hour) || MoonNow(s, day, hour) || RiceNow(s, day, hour) || SaltNow(s, day, hour) || GimjangNow(s, day, hour)) return true;
        if (SongNow(s, day, hour)) return System.Array.IndexOf(SongGuests, id) >= 0;
        if (id == "mina") return GuestsNow(s, day, hour);              // 부모님 곁에
        return id == "hangyeol" && SonHere(s, day, hour);              // 감나무 집 앞에
    }

    // ---------------------------------------------------------------- 아침 (newDay = 막 시작된 날). 놓친 일은 벌 없이 지나감
    public static string Morning(StoryState s, int newDay)
    {
        if (!IsAutumn(s) || !s.autumn.started) return null;
        AutumnState a = s.autumn;
        int d = Day(s, newDay);
        var lines = new System.Collections.Generic.List<string>();
        if (d > GraveDay && !a.graveDone)
        {
            a.graveDone = a.graveMissed = true;
            lines.Add(Loc.T("The path to the grave has been cut. Someone left a persimmon on your step: \"He says hello. - Boksun\"", "산소 길 풀은 이웃들이 다 베었대요. 댓돌에 감 하나: \"영감이 안부 전하래. - 복순\""));
        }
        if (d > SongDay && !a.songDone)
        {
            a.songDone = true;
            lines.Add(Loc.T("A covered plate waits on your porch: songpyeon, some pretty, some not. \"Guess which are mine! - Mina\"", "툇마루에 보자기 덮은 접시 하나. 예쁜 송편, 안 예쁜 송편. \"내 거 맞혀 봐! - 미나\""));
        }
        if (d == ChuseokDay + 1)
            lines.Add(a.sawLetter ? Loc.T("The persimmon-tree house is dark again. The key hangs in the village hall now, with a name on it.", "감나무 집은 다시 캄캄해요. 열쇠는 이제 마을회관에 걸려 있어요. 이름표를 달고요.")
                                  : Loc.T("Last night a light was on in the persimmon-tree house. The son came. Hangyeol gave him the letter, and he left the key with the village head.", "간밤에 감나무 집에 불이 켜져 있었어요. 그 집 아들이 다녀갔대요. 한결이 편지를 전했고, 열쇠는 이장님께 맡겼다고 해요."));
        if (d > ChuseokDay) a.letterGiven = true;
        if (d > RiceDay && !a.riceDone)
        {
            a.riceDone = a.riceMissed = true;
            lines.Add(Loc.T("The rice is in. The neighbors left your share by the gate: a small sack, still smelling of sun.", "벼 베기가 끝났어요. 대문 옆에 내 몫이라며 작은 자루 하나. 아직 볕 냄새가 나요."));
        }
        if (d > SaltDay && !a.saltDone)
        {
            a.saltDone = a.saltMissed = true;
            lines.Add(Loc.T("In the night somebody turned the cabbages in your yard. They're salted and ready.", "밤사이 누가 마당의 배추를 뒤집어 놓았어요. 알맞게 절여졌어요."));
        }
        if (d > GimjangDay && !a.gimjangDone)
        {
            a.gimjangDone = a.gimjangMissed = true;
            lines.Add(Loc.T("A kimchi jar has been buried by your wall. Beside it, a blank sheet under a stone: \"For next year's you. Write it when you like.\"", "담장 밑에 김장독이 묻혀 있어요. 그 옆 돌 밑에 빈 종이 한 장: \"내년의 자네한테. 쓰고 싶을 때 쓰게.\""));
        }
        return lines.Count > 0 ? string.Join("\n", lines) : null;
    }

    // 놓친 날에 이웃이 나눠 준 것 (Morning을 부르기 전에 봄)
    public static System.Collections.Generic.List<ItemStack> Shared(StoryState s, int newDay)
    {
        var gifts = new System.Collections.Generic.List<ItemStack>();
        if (!IsAutumn(s) || !s.autumn.started) return gifts;
        AutumnState a = s.autumn;
        int d = Day(s, newDay);
        if (d > GraveDay && !a.graveDone) gifts.Add(new ItemStack("Persimmon", 1));
        if (d > SongDay && !a.songDone) gifts.Add(new ItemStack("Songpyeon", 2));
        if (d > RiceDay && !a.riceDone) gifts.Add(new ItemStack("New Rice", 1));
        if (d > GimjangDay && !a.gimjangDone) gifts.Add(new ItemStack("Kimchi", 2));
        return gifts;
    }

    // 아침 방송 한 줄 (없으면 null)
    // F-3b: 행복슈퍼 쉬는 날. 쪽지를 쓴 다음 날부터, 절기 날을 피해 제일 먼저 비는 날
    public static bool RiteOn(StoryState s, int day)
    {
        int d = Day(s, day);
        return d == GraveDay || d == SongDay || d == ChuseokDay || d == RiceDay || d == SaltDay || d == GimjangDay;
    }

    public static int PlanClosed(StoryState s, int today)
    {
        int day = today + 1;
        while (RiteOn(s, day)) day++;
        return s.autumn.closedDay = day;
    }

    public static bool ShopClosed(StoryState s, int day) => s != null && s.autumn.closedDay == day;

    public static string Broadcast(StoryState s, int day)
    {
        string rite = RiteBroadcast(s, day);
        if (!ShopClosed(s, day)) return rite;
        string shop = Loc.T("Happy Mart is closed today. The owner has gone to the sea. I repeat: to the sea!", "행복슈퍼 오늘 쉽니다. 주인이 바다에 갔습니다. 다시 말씀드립니다. 바다에 갔습니다!");
        return rite == null ? shop : rite + " " + shop;
    }

    static string RiteBroadcast(StoryState s, int day)
    {
        if (!IsAutumn(s)) return null;
        AutumnState a = s.autumn;
        int d = Day(s, day);
        if (d == GraveDay - 1) return Loc.T("Tomorrow we cut the grass on the grave path, up the back hill. Bring a sickle if you have one. If not, bring your hands.", "내일은 뒷산 산소 길 벌초하는 날입니다. 낫 있는 분은 낫, 없는 분은 손만 들고 오이소.");
        if (d == GraveDay && !a.graveDone) return Loc.T("Grass-cutting on the back hill today, by the big old tree. It goes quicker with company.", "오늘 뒷산 큰 나무 옆에서 벌초합니다. 여럿이 하면 금방입니다.");
        if (d == SongDay - 1) return Loc.T("Chuseok is the day after tomorrow. Tomorrow evening we shape songpyeon at the mill. Lopsided ones welcome.", "모레가 추석입니다. 내일 저녁엔 방앗간에서 송편을 빚습니다. 못난이 송편도 환영입니다.");
        if (d == SongDay && !a.songDone) return Loc.T("Songpyeon at the mill this evening. Grandma Boksun has been picking pine needles since dawn.", "오늘 저녁 방앗간에서 송편 빚습니다. 복순 할머니가 새벽부터 솔잎을 따셨답니다.");
        if (d == ChuseokDay) return Loc.T("Happy Chuseok! The morning bus came in full. Full, I tell you! Moon-viewing under the zelkova tonight.", "한가위입니다! 아침 버스가 꽉 차서 왔습니다. 꽉 차서요! 저녁엔 정자나무 아래에서 달 보입시더.");
        if (d == RiceDay - 1) return Loc.T("Tomorrow we cut the rice. The same paddy you all planted.", "내일은 벼를 벱니다. 봄에 다 같이 심은 그 논입니다.");
        if (d == RiceDay && !a.riceDone) return Loc.T("Rice harvest today! Everyone to the big paddy.", "오늘 벼 벱니다! 다들 큰 논으로 나오이소.");
        if (d == SaltDay - 2) return Loc.T($"Kimjang is in three days (day {DateOf(s, GimjangDay)}). This year it's at the house by the big jars. Yes, your yard again. It's the nicest one.", $"사흘 뒤({DateOf(s, GimjangDay)}일째)가 김장입니다. 올해는 장독대 있는 그 집 마당에서 합니다. 예, 또 그 집입니다. 마당이 제일 좋아서요.");
        if (d == SaltDay && !a.saltDone) return Loc.T("Today we salt the cabbages, in that same yard. Rubber boots, please.", "오늘 그 집 마당에서 배추 절입니다. 장화 신고 오이소.");
        if (d == GimjangDay && !a.gimjangDone) return Loc.T("Kimjang today! Red gloves on. There'll be boiled pork, so nobody skip lunch to come early.", "오늘 김장입니다! 고무장갑 끼고 오이소. 수육도 삶습니다.");
        if (d == GimjangDay + 1) return Loc.T("That's the year's work done, everyone. Thank you. I mean it. Thank you.", "올해 일은 이걸로 다 했습니다. 고맙습니다. 참말로, 고맙습니다.");
        return null;
    }

    // ---------------------------------------------------------------- 글
    public static string FillingText(string id)
    {
        switch (id)
        {
            case "sesame": return Loc.T("Sesame and honey", "깨와 꿀");
            case "bean": return Loc.T("Green beans", "풋콩");
            case "chestnut": return Loc.T("Chestnut", "밤");
            default: return "";
        }
    }

    public static string FillingLine(string id)
    {
        switch (id)
        {
            case "sesame": return Loc.T("Everybody wants sesame. That's why I made double. ...No, triple.", "깨 소는 다들 찾어. 그래서 두 배로 했지. ...아니, 세 배로.");
            case "bean": return Loc.T("Bean! Finally, someone on my side. The young ones pick them out and think I can't see.", "콩이여! 드디어 내 편이 하나 생겼네. 젊은 것들은 골라내면서 내가 못 보는 줄 알어.");
            default: return Loc.T("Chestnut was his. He'd dig through the whole basket for one. ...You found it first try.", "밤은 영감 거였어. 한 소쿠리를 다 뒤져서 하나 찾아 먹었지. ...자네는 한 번에 집네.");
        }
    }

    // 모내기 날의 바람이 벼 베는 날 돌아옴
    public static string HopeGrown(string hope)
    {
        switch (hope)
        {
            case "slow": return Loc.T("In spring you planted \"walking slowly\". Look back at the row you cut. You were the last to finish, and nobody was waiting.", "봄에 '천천히 걷기'를 심었어요. 베어 온 줄을 돌아봐요. 내가 제일 늦었는데, 재촉한 사람은 없었어요.");
            case "no": return Loc.T("In spring you planted \"saying no when I need to\". You think of the letters from the city. It did grow. Quite tall, actually.", "봄에 '필요할 땐 거절하기'를 심었어요. 도시에서 온 편지들이 떠올라요. 자랐네요. 꽤 크게.");
            case "ask": return Loc.T("In spring you planted \"asking for help\". Today you said \"could you hold this end?\" without even thinking about it.", "봄에 '도와 달라고 말하기'를 심었어요. 오늘 \"이쪽 좀 잡아 주세요\"가 저절로 나왔어요.");
            case "play": return Loc.T("In spring you planted \"playing, just for fun\". There's straw in your hair, and you know exactly whose fault it is. (Mina's. And yours.)", "봄에 '그냥 재미로 놀기'를 심었어요. 머리에 지푸라기가 붙어 있어요. 누구 짓인지 알아요. (미나요. 그리고 나.)");
            default: return Loc.T("You weren't here when it was planted, or you've forgotten what you wished. It grew anyway.", "무엇을 심었는지는 기억나지 않아요. 그래도 자랐어요.");
        }
    }

    // 추석 달 아래: 한 해 동안 고른 말들 (고르지 않은 것은 빠짐)
    public static string[] MoonLines(StoryState s)
    {
        var l = new System.Collections.Generic.List<string>();
        string wish = s.rites.wish, washed = s.summer.washed, dye = s.summer.dyeWish;
        if (!string.IsNullOrEmpty(wish)) l.Add(Loc.T($"(In winter you tied a paper to the moon house: \"{Rites.WishText(wish)}\".)", $"(겨울, 달집에 매단 종이: '{Rites.WishText(wish)}')"));
        if (!string.IsNullOrEmpty(s.spring.hope)) l.Add(Loc.T($"(In spring you planted: \"{Spring.HopeText(s.spring.hope)}\".)", $"(봄, 모와 함께 심은 것: '{Spring.HopeText(s.spring.hope)}')"));
        if (!string.IsNullOrEmpty(washed)) l.Add(Loc.T($"(On Dano you let the creek take: \"{Summer.WashText(washed)}\".)", $"(단오, 개울에 흘려보낸 것: '{Summer.WashText(washed)}')"));
        if (!string.IsNullOrEmpty(dye)) l.Add(Loc.T($"(And on your fingertips, still: \"{Summer.WishText(dye)}\".)", $"(그리고 아직 손톱 끝에: '{Summer.WishText(dye)}')"));
        if (l.Count == 0) l.Add(Loc.T("(You try to think of something to ask for. Nothing comes. You're a little surprised.)", "(빌 것을 생각해 봐요. 떠오르는 게 없어요. 조금 놀라워요.)"));
        else l.Add(Loc.T("(You were going to make a wish. But you've asked for plenty this year. Tonight you just say thank you.)", "(소원을 빌려다 그만둬요. 올해는 이미 많이 빌었어요. 오늘은 그냥, 고맙다고만 해요.)"));
        return l.ToArray();
    }

    public static string LetterText(string id)
    {
        switch (id)
        {
            case "enough": return Loc.T("You did enough this year.", "올해도 충분히 애썼어.");
            case "rest": return Loc.T("If you're tired, sit down first.", "힘들면 일단 앉아.");
            case "call": return Loc.T("Don't stay alone. Go knock on a door.", "혼자 있지 말고, 아무 집이나 두드려.");
            default: return "";
        }
    }
}
