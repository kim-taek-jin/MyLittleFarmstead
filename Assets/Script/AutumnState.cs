// F-3a: 가을 — 거두고, 나누고, 묻어 두는 계절. 유니티에 의존하지 않는 규칙만 (로직 테스트에서도 씁니다).
//
//  가을 N일째 (가을이 온 아침 = 1일째):
//   4일째  성묘 길: 뒷산 산소의 풀 베기 (9~16시). 할머니의 영감님 산소
//   6일째  송편 빚기: 저녁(17~21시) 방앗간에서. 소를 하나 고름
//   7일째  추석: 낮(10~18시) 미나의 부모님, 동수 아저씨의 딸이 마을에 옴. 14~18시 감나무 집에 그 집 아들이 와서 한결이 맡아 둔 편지를 전함
//          저녁(18~22시) 정자나무 아래 달맞이. 새 소원은 빌지 않음: 한 해 동안 고른 말들이 달 아래에서 돌아옴
//          그날 밤 내내 감나무 집 창에 불이 켜져 있음. 다음 아침 다들 떠나고 열쇠는 이장님께
//   10일째 소나기 (F-3c): 오후 3시에 비. 그 전에(9~15시) 마을 마당에 널린 고추를 다 같이 걷음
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
    // F-3c: 고추 말리기 (우리 집 마당의 멍석), 소나기, 햅쌀 떡 돌리기, 내 배추
    public int peppers;                  // 멍석의 고추 (0 = 비어 있음)
    public int sun;                      // 볕을 쬔 날
    public bool matOut;                  // 널려 있는지 (아니면 처마 밑 바구니에)
    public bool matUsed;                 // 한 번이라도 널어 봤는지
    public bool pepperGift;              // 할머니가 고추 한 소쿠리를 맡기고 감
    public int gathered;                 // 소나기 날 걷은 멍석
    public bool showerDone, showerMissed;
    public System.Collections.Generic.List<string> tteokTo = new System.Collections.Generic.List<string>();   // 햅쌀 떡을 받은 이웃
    public int myCabbage;                // 김장에 넣은 내 배추
    public bool myPowder;                // 김장에 내 고춧가루를 넣음
}

public static class Autumn
{
    public const int Season = 3;
    public const int GraveDay = 4, GraveFrom = 9, GraveUntil = 16, GraveSteps = 5;
    public const int SongDay = 6, SongFrom = 17, SongUntil = 21, Songpyeon = 4;
    public const int ChuseokDay = 7, GuestsFrom = 10, LetterFrom = 14, MoonFrom = 18, MoonUntil = 22;
    public const int ShowerDay = 10, ShowerGather = 9, ShowerFrom = 15, ShowerUntil = 17, ShowerSteps = 4;   // F-3c
    public const int PepperMin = 4, PepperMax = 8, DryDays = 3, PepperGiftDay = 8, PepperGift = 4;
    public const int TteokHomes = 6, CabbageMax = 4;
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
        return d == GraveDay || d == ChuseokDay || d == ShowerDay || d == RiceDay || d == SaltDay || d == GimjangDay ? false : (bool?)null;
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

    // ---------------------------------------------------------------- F-3c: 고추 말리기
    //  고추 4~8개를 멍석에 널면, 맑은 날 하루마다 마름 (DryDays일). 비가 오면 그날은 쉬고 바구니에 담겨 처마 밑에. 잃는 것은 없음
    public static bool CanSpread(StoryState s, int have) => IsAutumn(s) && s.autumn.peppers == 0 && have >= PepperMin;
    public static int Spread(AutumnState a, int have)
    {
        int n = System.Math.Min(have, PepperMax);
        n -= n % 2;                                   // 둘이 고춧가루 하나
        a.peppers = n; a.sun = 0; a.matOut = a.matUsed = true;
        return n;
    }

    public static bool PeppersDry(AutumnState a) => a.peppers > 0 && a.sun >= DryDays;
    public static int TakePowder(AutumnState a)
    {
        int n = a.peppers / 2;
        a.peppers = 0; a.sun = 0; a.matOut = false;
        return n;
    }

    // 하루가 끝날 때 (wet = 그날 비가 왔는지)
    public static void MatNight(AutumnState a, bool wet) { if (a.peppers > 0 && a.matOut && !wet) a.sun++; }

    // 비 오는 아침, 또는 소나기: 널려 있으면 누가 걷어 둠. 걷었으면 true
    public static bool TakeInMat(AutumnState a)
    {
        if (a.peppers == 0 || !a.matOut) return false;     // 다 마른 것도 비는 피함 (바구니에서 그대로 거둠)
        a.matOut = false;
        return true;
    }

    // ---------------------------------------------------------------- F-3c: 소나기 (10일째 오후 3~5시)
    // 이 날에만: 지금 비가 와야 하는지. 다른 날은 null
    public static bool? Shower(StoryState s, int day, int hour) => On(s, day, ShowerDay) ? hour >= ShowerFrom && hour < ShowerUntil : (bool?)null;
    public static bool GatherNow(StoryState s, int day, int hour) => On(s, day, hour, ShowerDay, ShowerGather, ShowerFrom) && !s.autumn.showerDone;
    public static bool Gather(AutumnState a) => Step(ref a.gathered, ShowerSteps, ref a.showerDone);
    // 마을 마당에 고추 멍석이 널려 있는 날 (2~10일째, 맑은 낮)
    public static bool VillageMats(StoryState s, int day, int hour, bool wet)
    {
        if (!IsAutumn(s) || wet || hour < 7 || hour >= 19) return false;
        int d = Day(s, day);
        return d >= 2 && (d < ShowerDay || (d == ShowerDay && GatherNow(s, day, System.Math.Max(hour, ShowerGather))));
    }

    // ---------------------------------------------------------------- F-3c: 햅쌀 떡 돌리기 (여섯 집에 한 접시씩. 빈 접시로 돌려주는 집은 없음)
    public static bool CanSteam(StoryState s, bool hasRice, bool hasTteok) => IsAutumn(s) && s.autumn.riceDone && hasRice && !hasTteok && s.autumn.tteokTo.Count < TteokHomes;
    public static int Steam(AutumnState a) => TteokHomes - a.tteokTo.Count;
    public static bool CanBring(StoryState s, string id) => s != null && s.Get(id).met && !s.autumn.tteokTo.Contains(id);
    // 접시를 건넴. 여섯 집을 다 돌았으면 true
    public static bool Bring(AutumnState a, string id) { if (!a.tteokTo.Contains(id)) a.tteokTo.Add(id); return a.tteokTo.Count >= TteokHomes; }

    public static ItemStack PlateBack(string id)
    {
        switch (id)
        {
            case "rosa": return new ItemStack("Persimmon", 2);
            case "theo": return new ItemStack("Wood", 4);
            case "mina": return new ItemStack("Acorn", 3);
            case "myeong": return new ItemStack("Salt", 4);
            case "mayor": return new ItemStack("Soybeans", 3);
            default: return new ItemStack("Potato", 2);
        }
    }

    public static string PlateLine(string id)
    {
        switch (id)
        {
            case "rosa": return Loc.T("I steamed it, and you carried it all the way back to me. ...He used to do that. First plate to me, as if I hadn't been standing there. Here. Never send a plate home empty.", "내가 찐 걸 나한테 또 들고 왔네. ...영감이 그랬어. 첫 접시를 꼭 나한테 가져왔지, 내가 옆에 있었는데도. 자, 접시는 빈 채로 보내는 거 아니여.");
            case "theo": return Loc.T("...Warm. (He eats it standing up. Then he goes out back and stacks split logs on the plate, one by one, very neatly.)", "...따뜻하네. (선 채로 다 먹어요. 그러고는 뒤꼍에 가서 접시 위에 장작을 하나씩, 아주 반듯하게 쌓아 와요.)");
            case "mina": return Loc.T("Rice cake delivery! Can I be the delivery person next year? Wait, wait, the plate! You can't have it back empty! ...These are my best ones.", "떡 배달이다! 내년엔 내가 배달해도 돼? 잠깐, 접시! 빈 접시로 주면 안 된댔어! ...이거 내 거 중에 제일 좋은 거야.");
            case "myeong": return Loc.T("Door to door with rice cake! I haven't seen that since the shops were all open. Hold on. No, it's not for sale. Did I say price? It's for the plate.", "떡을 집집이 돌리네! 가게들 다 열려 있을 때나 보던 건데. 잠깐만. 아니, 파는 거 아니야. 누가 돈 달래? 접시 채워 주는 거지.");
            case "mayor": return Loc.T("You should've told me! I'd have announced it! ...No. No, this is better, going round quietly. Beans, from my own field. Take them.", "말을 하지! 방송을 했을 텐데! ...아니다. 조용히 도는 게 더 좋네. 콩이여, 내 밭에서 난 거. 가져가.");
            default: return Loc.T("I'm always the one at the door with something. Nobody's ever come to mine. ...Someone on the route gave me these this morning. I've finally got something to put on a plate.", "늘 제가 뭘 들고 문 앞에 서는데, 누가 저한테 온 건 처음이에요. ...아침에 배달하다 받은 감자예요. 저도 드디어 접시에 담을 게 생겼네요.");
        }
    }

    // ---------------------------------------------------------------- F-3c: 김장에 들어가는 내 것 (없어도 이웃이 나눠 줘서 김장은 똑같이 함)
    public static int KimchiMade(AutumnState a) => Kimchi + (a.myCabbage > 0 ? 1 : 0) + (a.myPowder ? 1 : 0);

    // ---------------------------------------------------------------- F-3c: 놓친 자리의 사진 (Album의 "rite" 인자)
    public static System.Collections.Generic.List<string> SharedPhotos(StoryState s, int newDay)
    {
        var ids = new System.Collections.Generic.List<string>();
        if (!IsAutumn(s) || !s.autumn.started) return ids;
        int d = Day(s, newDay);
        if (d > GraveDay) ids.Add("grave");
        if (d > ChuseokDay) ids.Add("moon");
        if (d > ShowerDay) ids.Add("shower");
        if (d > RiceDay) ids.Add("rice_cut");
        if (d > GimjangDay) { ids.Add("tteok"); ids.Add("gimjang"); }
        return ids;
    }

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
        if (hour >= ShowerFrom - 2 && GatherNow(s, day, hour)) return true;      // F-3c: 구름이 몰려오면 다들 마당으로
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
        if (d == PepperGiftDay && !a.matUsed)
        {
            a.pepperGift = true;
            lines.Add(Loc.T("A basket of red chilies sits by your rolled-up mat. \"No room left to dry these at mine. Your yard gets good sun. - Boksun\"", "말아 둔 멍석 옆에 홍고추 한 소쿠리가 놓여 있어요. \"우리 집엔 널 데가 없어. 자네 마당은 볕이 좋잖어. - 복순\""));
        }
        if (d > ShowerDay && !a.showerDone)
        {
            a.showerDone = a.showerMissed = true;
            lines.Add(Loc.T("Yesterday's shower didn't catch a single chili. They say the village head ran the whole way in his slippers.", "어제 소나기에 젖은 고추는 하나도 없대요. 이장님이 슬리퍼 바람으로 뛰셨다고 해요."));
        }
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
        if (d == PepperGiftDay && !a.matUsed) gifts.Add(new ItemStack("Red Pepper", PepperGift));
        if (d > RiceDay && !a.riceDone) gifts.Add(new ItemStack("New Rice", 1));
        if (d > GimjangDay && !a.gimjangDone) gifts.Add(new ItemStack("Kimchi", 2));
        return gifts;
    }

    // 아침 방송 한 줄 (없으면 null)
    // F-3b: 행복슈퍼 쉬는 날. 쪽지를 쓴 다음 날부터, 절기 날을 피해 제일 먼저 비는 날
    public static bool RiteOn(StoryState s, int day)
    {
        int d = Day(s, day);
        return d == GraveDay || d == SongDay || d == ChuseokDay || d == ShowerDay || d == RiceDay || d == SaltDay || d == GimjangDay;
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
        if (d == 2) return Loc.T("It's chili-drying weather. Three sunny days on the mat, that's all it takes. Cabbage seedlings are in at Happy Mart too, if you want your own for kimjang.", "고추 널기 좋은 볕입니다. 멍석에 맑은 날로 사흘이면 됩니다. 행복슈퍼에 배추 모종도 들어왔으니, 김장에 제 배추 넣고 싶은 분은 지금 심으이소.");
        if (d == ShowerDay) return Loc.T("A shower is coming at three this afternoon. My knee says so, and my knee is never wrong. The chilies are still out in the village yard! Everybody come and help before three.", "오늘 오후 세 시에 소나기 옵니다. 제 무릎이 그럽니다. 제 무릎은 틀린 적이 없습니다. 마을 마당에 고추가 그대로 널려 있습니다! 세 시 전에 다들 나와서 좀 걷읍시다.");
        if (d == RiceDay + 1) return Loc.T("The new rice is in. In the old days we'd steam the first of it and send a plate to every house. The steamer at the mill is free, I hear.", "햅쌀이 들어왔습니다. 옛날엔 첫 쌀로 떡을 쪄서 집집마다 한 접시씩 돌렸지요. 방앗간 시루가 비어 있답니다.");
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
