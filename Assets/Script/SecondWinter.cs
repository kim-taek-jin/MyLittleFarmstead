using System.Collections.Generic;

// F-4b: 두 번째 겨울. 유니티에 의존하지 않는 규칙만 (로직 테스트에서도 씁니다). 글은 SecondWinterText, 장면은 SecondWinterScenes.
//
//  첫해가 이웃에게 받는 해였다면, 이번에는 내가 차리는 겨울.
//  집들이 다음 날 이장님이 첫눈을 예고하고, 그다음 아침 계절이 가을에서 겨울로 돌아감. 되찾은 색과 마음은 그대로.
//  첫해 겨울의 기록(RiteState: 떠올린 기억, 소원지)은 지우지 않고 남겨 두어서, 작년 이야기를 꺼내 씀.
//
//  겨울 N일째 (첫눈 온 아침 = 1일째):
//   1일째  첫눈: 골목의 미나 (7~18시). 손톱에 남은 봉숭아 물과 여름에 빈 소원 (안 들였으면 미나가 반을 나눠 줌) → 눈사람
//   3~5일째  우리 집 마당의 팥죽 솥: 세 번 거들면 새알심을 빚으며 떠오르는 것 하나 (올해는 도시가 아님)
//   5일째  동지: 16~21시 이웃들이 숟가락을 들고 마당으로. 사람 수보다 한 그릇 더
//   8일째~  달집 쌓기 (나무 5, 품앗이를 했으면 3)
//   10일째~  대보름: 저녁 7시부터, 할 때까지 매일 저녁. 불 붙이라는 말은 내가. 소원지는 남의 것을 씀
//  놓친 날은 벌 없이 지나감. 봄은 F-4c에서 (그때까지 겨울이 이어짐)
[System.Serializable]
public class SecondWinterState
{
    public int due = -1;                 // 겨울이 돌아올 날 (-1 = 아직 정해지지 않음)
    public bool on;                      // 두 번째 겨울이 시작됐는지
    public bool snowTalked;
    public int rolled;                   // 눈 굴린 횟수
    public bool snowDone, snowMissed;
    public int prep;                     // 팥죽 거든 횟수
    public string memory;
    public bool dongjiDone, dongjiMissed;
    public int wood;
    public bool bureom, jwibul, lit, moonDone;
    public string said, burned, wishFor;
    public int moonDay = -1;             // 달집을 태운 날
}

public static class SecondWinter
{
    // 끄면 집들이에서 이야기가 끝남 (예전처럼 가을에 머묾). F-4c 전에 출시하게 되면 false로
    public const bool Open = true;

    public const int SnowFrom = 7, SnowUntil = 18, Rolls = 3;
    public const int PrepFrom = 3, PrepSteps = 3, DongjiDay = 5, ServeFrom = 16, ServeUntil = 21;
    public const int BuildFrom = 8, MoonDay = 10, MoonFrom = 19;
    public static readonly string[] Memories = { "rain", "bench", "song" }, Shouts = { "shout", "quiet", "mina" },
                                    Burns = { "calendar", "envelope", "nothing" }, Wishes = { "knee", "phone", "summer", "bus" };
    static string T(string key) => SecondWinterText.T(key);
    static string T(string key, object arg) => SecondWinterText.T(key, arg);

    public static bool On(StoryState s) => s != null && s.second != null && s.second.on;
    public static int Day(StoryState s, int day) => day - s.seasonStartDay + 1;
    public static int DateOf(StoryState s, int n) => s.seasonStartDay + n - 1;

    // 마음이 차는 띠, 이웃 이야기가 열리는 계절: 한 해를 다 살았으니 끝까지 열려 있음
    public static Season Pace(StoryState s) => On(s) ? Season.Autumn : (Season)s.season;

    // ---------------------------------------------------------------- 계절 되돌리기 (아침마다. newDay = 막 시작된 날)
    // 집들이 다음 날 아침에 날을 정하고, 그날이 되면 true (부르는 쪽에서 계절을 겨울로)
    public static bool Turn(StoryState s, int newDay)
    {
        if (!Open || s == null || s.season != (int)Season.Autumn || !s.ending.partyDone || On(s)) return false;
        if (s.second.due < 0) { s.second.due = newDay + 1; return false; }
        if (newDay < s.second.due) return false;
        s.second.on = true;
        s.season = (int)Season.Winter;
        s.seasonStartDay = newDay;
        return true;
    }

    // 멍석에 남은 고추는 잃지 않게 고춧가루로. 개수
    public static int TakeChilies(StoryState s) => s.autumn.peppers > 0 ? Autumn.TakePowder(s.autumn) : 0;

    // 첫눈 날은 꼭 눈, 동지와 대보름은 맑음. 그 밖엔 null
    public static bool? ForcedSnow(StoryState s, int day)
    {
        if (!On(s)) return null;
        int d = Day(s, day);
        return d == 1 ? true : d == DongjiDay || d == MoonDay ? false : (bool?)null;
    }

    // ---------------------------------------------------------------- 첫눈
    public static bool SnowNow(StoryState s, int day, int hour) => On(s) && !s.second.snowDone && Day(s, day) == 1 && hour >= SnowFrom && hour < SnowUntil;
    public static bool Dyed(StoryState s) => s.summer.dyeDay >= 0 && !string.IsNullOrEmpty(s.summer.dyeWish);
    // [E] 한 번. 다 만들었으면 true
    public static bool Roll(SecondWinterState w)
    {
        if (w.snowDone || !w.snowTalked) return false;
        w.rolled++;
        w.snowDone = w.rolled >= Rolls;
        return w.snowDone;
    }
    // 눈사람 그림: 없으면 null
    public static string Snowman(StoryState s) => !On(s) || s.season != 0 || s.second.rolled == 0 ? null : "snowman_" + (System.Math.Min(s.second.rolled, Rolls) - 1);

    // ---------------------------------------------------------------- 동지
    public static bool PotOut(StoryState s, int day) => On(s) && !s.second.dongjiDone && Day(s, day) >= PrepFrom && Day(s, day) <= DongjiDay;
    public static bool ServeNow(StoryState s, int day, int hour) => PotOut(s, day) && Day(s, day) == DongjiDay && hour >= ServeFrom && hour < ServeUntil;
    public static bool CanPrep(StoryState s, int day, int hour) => PotOut(s, day) && !ServeNow(s, day, hour) && s.second.prep < PrepSteps && hour >= 6 && hour < 20;
    public static bool Prep(SecondWinterState w) { if (w.prep < PrepSteps) w.prep++; return w.prep >= PrepSteps; }
    // 평상 위의 한 그릇: 그날 밤엔 가득, 다음 날엔 씻어 엎어 놓은 빈 그릇
    public static string ExtraBowl(StoryState s, int day)
    {
        if (!On(s) || !s.second.dongjiDone || s.second.dongjiMissed) return null;
        int d = Day(s, day);
        return d == DongjiDay ? "extra_bowl" : d == DongjiDay + 1 ? "extra_bowl_empty" : null;
    }

    // ---------------------------------------------------------------- 정월대보름
    public static bool MoonOpen(StoryState s, int day) => On(s) && !s.second.moonDone && Day(s, day) >= BuildFrom;
    public static bool Built(StoryState s, bool helped) => s.second.wood >= Rites.WoodNeeded(helped);
    public static bool CanBuild(StoryState s, int day, bool helped) => MoonOpen(s, day) && !Built(s, helped);
    public static int AddWood(SecondWinterState w, int have, bool helped)
    {
        int n = System.Math.Max(0, System.Math.Min(have, Rites.WoodNeeded(helped) - w.wood));
        w.wood += n;
        return n;
    }
    public static bool BureomTime(StoryState s, int day, int hour) => On(s) && !s.second.bureom && Day(s, day) == MoonDay && hour >= 6 && hour < 18;
    public static bool Night(StoryState s, int day, int hour) => MoonOpen(s, day) && Day(s, day) >= MoonDay && hour >= MoonFrom;
    public static bool Gathering(StoryState s, int day, int hour, bool helped) => Night(s, day, hour) && Built(s, helped);
    // 불을 붙인 그날 밤엔 다들 불가에 남아 있음
    public static bool ByTheFire(StoryState s, int day, int hour) => On(s) && s.second.moonDone && day == s.second.moonDay && hour >= MoonFrom;
    public static void Finish(SecondWinterState w, int day) { w.lit = w.moonDone = true; w.moonDay = day; }
    // 달집 그림. frame = 불꽃 0/1
    public static string Daljip(StoryState s, int day, int hour, bool helped, int frame)
    {
        if (!On(s) || s.season != 0) return null;
        SecondWinterState w = s.second;
        if (w.moonDone) return ByTheFire(s, day, hour) ? "daljip_fire_" + frame : "daljip_ash";
        if (w.lit) return "daljip_fire_" + frame;
        return !MoonOpen(s, day) ? null : Built(s, helped) ? "daljip_built" : "daljip_frame";
    }

    // 작년 소원지를 묻는 할머니, 그리고 내 대답 (작년에 안 썼으면 대답은 null)
    public static string LastWish(StoryState s) => string.IsNullOrEmpty(s.rites.wish) ? T("l_none") : T("l_ask", Rites.WishText(s.rites.wish));
    public static string LastWishAnswer(StoryState s) => string.IsNullOrEmpty(s.rites.wish) ? null : T("l_" + s.rites.wish);
    public static string MemoryAsk(StoryState s) => string.IsNullOrEmpty(s.rites.dongjiMemory) ? T("m_ask") : T("m_ask_last", Rites.MemoryText(s.rites.dongjiMemory));

    // ---------------------------------------------------------------- 이웃
    public static bool Away(StoryState s, string id, int day, int hour, bool helped)
    {
        if (!On(s) || !s.Get(id).met) return false;
        return (id == "mina" && SnowNow(s, day, hour)) || ServeNow(s, day, hour) || Gathering(s, day, hour, helped) || ByTheFire(s, day, hour);
    }
    public static string Idle(string id, int n) => T($"i_{id}_{((n % 2) + 2) % 2}");

    // ---------------------------------------------------------------- 아침 (놓친 일은 벌 없이)
    public static string Morning(StoryState s, int newDay)
    {
        if (!On(s)) return null;
        SecondWinterState w = s.second;
        int d = Day(s, newDay);
        if (d > 1 && !w.snowDone) { w.snowDone = w.snowMissed = true; w.rolled = Rolls; return T("s_missed"); }
        if (d > DongjiDay && !w.dongjiDone) { w.dongjiDone = w.dongjiMissed = true; return T("v_missed"); }
        return d == DongjiDay + 1 && !w.dongjiMissed ? T("bowl_morning") : null;
    }

    // 놓친 동지: 댓돌 위의 한 그릇 (Morning을 부르기 전에 봄)
    public static bool SharesPorridge(StoryState s, int newDay) => On(s) && !s.second.dongjiDone && Day(s, newDay) > DongjiDay;

    public static List<string> SharedPhotos(StoryState s, int newDay)
    {
        var ids = new List<string>();
        if (!On(s)) return ids;
        if (s.second.snowMissed) ids.Add("snow2");
        if (s.second.dongjiMissed) ids.Add("dongji2");
        return ids;
    }

    public static string Broadcast(StoryState s, int day)
    {
        if (s == null || s.second == null) return null;
        if (!On(s)) return Open && s.second.due == day + 1 ? T("b_due") : null;
        SecondWinterState w = s.second;
        int d = Day(s, day);
        if (d == 1) return T("b_snow");
        if (d == PrepFrom) return T("b_prep");
        if (d == DongjiDay && !w.dongjiDone) return T("b_dongji");
        if (d == BuildFrom && !w.moonDone) return T("b_build");
        if (d == MoonDay && !w.moonDone) return T("b_moon");
        return d > MoonDay && !w.moonDone && d % 2 == 0 ? T("b_moon_late") : null;
    }

    // 일지 한 줄. 두 번째 겨울 이야기가 아니면 null
    public static string NextText(StoryState s, int day)
    {
        if (s == null || s.second == null) return null;
        if (!On(s)) return s.second.due > day ? T("next_due", s.second.due) : null;
        int d = Day(s, day);
        if (d <= DongjiDay && !s.second.dongjiDone) return T("next_dongji", DateOf(s, DongjiDay));
        if (s.second.moonDone) return T("next_done");
        return d <= MoonDay ? T("next_moon", DateOf(s, MoonDay)) : T("next_wait");
    }

    public static void Migrate(StoryState s) { if (s != null && s.second == null) s.second = new SecondWinterState(); }
}
