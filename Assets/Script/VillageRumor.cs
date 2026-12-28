// V-1: 넓어진 마을의 둘러보기 글 (Unity 없이, 로직 테스트에서도 씀). 보고 앉고 듣기만: 퀘스트·수집·가게·호감도 없음.
//  - 정자나무 평상에 앉으면 지나가던 동네 사람이 한마디: 지금 게임 상태(장날, 눈, 대보름·모내기까지 며칠 등)에서 고름
//  - 버스 정류장 시간표: 하루 네 번 읍내 가는 버스. 오가는 것만 보이고 타지는 않음
//  - 그 밖의 자리(문구점, 빈집 둘, 빨래터, 장승, 분교 표지판, 정자나무)는 계절마다 한두 줄
public static class VillageRumor
{
    public struct Facts
    {
        public int season;          // 0 겨울, 1 봄, 2 여름, 3 가을
        public int day;             // 오늘 (전체 날짜, 고를 때 섞는 값)
        public bool marketToday, marketTomorrow;
        public bool snowing, raining;
        public int boreumIn;        // 대보름까지 며칠 (-1 = 정해지지 않음/지남)
        public int samjitIn;        // 삼짇날까지 며칠 (-1 = 없음)
        public int monaegiIn;       // 모내기까지 며칠 (-1 = 없음)
        public int danoIn, monsoonIn, boknalIn;   // F-2a: 단오, 장마, 복날까지 며칠 (-1 = 없음)
        public int chuseokIn, gimjangIn;          // F-3a: 추석, 김장까지 며칠 (-1 = 없음)
        public int hour;
    }

    public struct Line
    {
        public string en, ko;
        public Line(string en, string ko) { this.en = en; this.ko = ko; }
    }

    // 정자나무 평상의 한마디. 가까운 일(장날, 절기)이 있으면 그 얘기, 없으면 계절 얘기
    public static Line Pick(Facts f)
    {
        var urgent = new System.Collections.Generic.List<Line>();
        if (f.snowing) urgent.Add(new Line("\"With this snow the bus can't make it over the pass. Not one came today.\"", "\"이렇게 눈 오면 버스가 고개를 못 넘어. 오늘은 한 대도 안 왔어.\""));
        if (f.raining) urgent.Add(new Line("\"Rain again. The creek'll be up by evening, mind the stepping stones.\"", "\"또 비네. 저녁엔 개울물 불겠어. 징검다리 조심혀.\""));
        if (f.marketToday) urgent.Add(new Line("\"Market day, so the morning bus was packed. Grandmas with sacks to the ceiling.\"", "\"장날이라 아침 버스가 꽉 찼더라. 할매들 보따리가 천장까지.\""));
        if (f.marketTomorrow) urgent.Add(new Line("\"Market's tomorrow, isn't it? They say the puffed-rice man's coming.\"", "\"내일 장 서지? 뻥튀기 아저씨 온다더라.\""));
        if (f.boreumIn >= 0 && f.boreumIn <= 3)
            urgent.Add(f.boreumIn == 0
                ? new Line("\"Full moon tonight. Have you cracked your nuts yet? Keeps the boils away all year.\"", "\"오늘이 대보름이여. 부럼은 깨물었어? 그래야 일 년 내내 부스럼이 안 나.\"")
                : new Line($"\"Daeboreum's in {f.boreumIn} day(s). Somebody's got to stack the moon house.\"", $"\"대보름이 {f.boreumIn}일 남았네. 달집은 누가 쌓나 몰라.\""));
        if (f.samjitIn >= 0 && f.samjitIn <= 2)
            urgent.Add(new Line("\"Samjitnal's coming. The azaleas up the back hill are just right for hwajeon.\"", "\"곧 삼짇날이여. 뒷산 진달래가 화전 부치기 딱 좋게 폈어.\""));
        if (f.monaegiIn >= 0 && f.monaegiIn <= 3)
            urgent.Add(f.monaegiIn == 0
                ? new Line("\"Rice planting today! Even the dogs are out in the paddies.\"", "\"오늘 모내기여! 강아지까지 논에 나갔어.\"")
                : new Line($"\"Rice planting in {f.monaegiIn} day(s). Better rest your back while you can.\"", $"\"모내기가 {f.monaegiIn}일 남았네. 허리 아껴 둬.\""));
        if (f.danoIn >= 0 && f.danoIn <= 2)
            urgent.Add(new Line("\"Dano already. My mother cut sweet flag before sunrise, every year.\"", "\"벌써 단오네. 우리 어매는 해마다 해 뜨기 전에 창포를 베어 왔어.\""));
        if (f.monsoonIn >= 1 && f.monsoonIn <= 2)
            urgent.Add(new Line("\"My knees say rain. A lot of it. Knees don't lie.\"", "\"무릎이 비 온다 그러네. 많이 온대. 무릎은 거짓말 안 혀.\""));
        if (f.boknalIn >= 0 && f.boknalIn <= 2)
            urgent.Add(new Line("\"Too hot to argue, too hot to hurry. That's what Boknal is for.\"", "\"싸우기도 덥고 서두르기도 더워. 복날이 그래서 있는 거여.\""));
        if (f.chuseokIn >= 0 && f.chuseokIn <= 3)
            urgent.Add(new Line("\"My grandson says he's coming down. I've washed the blankets three times.\"", "\"손주가 내려온다네. 이불을 세 번 빨았어.\""));
        if (f.gimjangIn >= 0 && f.gimjangIn <= 3)
            urgent.Add(new Line("\"However many heads of cabbage you think, it's more. It's always more.\"", "\"몇 포기 할 거냐고? 생각한 것보다 많어. 늘 더 많어.\""));
        if (urgent.Count > 0) return urgent[Mod(f.day, urgent.Count)];

        Line[] pool = Season(f.season);
        return pool[Mod(f.day * 7 + f.season, pool.Length)];
    }

    static Line[] Season(int season)
    {
        switch (season)
        {
            case 1:
                return new[]
                {
                    new Line("\"The seedbeds are late this year. The mornings are still cold.\"", "\"올해는 못자리가 좀 늦네. 아침이 아직 차.\""),
                    new Line("\"The swallows came back to the mill's eaves. That means a good year, they say.\"", "\"방앗간 처마에 제비가 다시 왔어. 그러면 풍년이라잖아.\""),
                    new Line("\"Who'd have thought the old zelkova would leaf out again? Older than all of us.\"", "\"느티나무 또 잎 나는 것 좀 봐. 우리 다 합친 것보다 나이가 많아.\""),
                };
            case 2:
                return new[]
                {
                    new Line("\"No shade like this tree's. The hall's air conditioner can't beat it.\"", "\"이 나무 그늘만 한 데가 없어. 회관 에어컨도 못 따라와.\""),
                    new Line("\"Better tie the pepper stakes before the monsoon.\"", "\"장마 오기 전에 고추 지지대 묶어야지.\""),
                    new Line("\"The kids used to swim down at the creek. Now it's just the herons.\"", "\"예전엔 애들이 개울에서 멱을 감았는데. 이젠 왜가리만 와.\""),
                };
            case 3:
                return new[]
                {
                    new Line("\"Persimmons all over that empty house's tree, and no one to pick them.\"", "\"빈집 감나무에 감이 주렁주렁인데 딸 사람이 없네.\""),
                    new Line("\"Good sun for drying peppers. Spread them on the hall roof, why don't you.\"", "\"고추 말리기 좋은 볕이여. 회관 옥상에 널어.\""),
                    new Line("\"The zelkova's turning. Every year it goes red before anything else.\"", "\"느티나무 물드는 것 좀 봐. 해마다 제일 먼저 붉어져.\""),
                };
            default:
                return new[]
                {
                    new Line("\"The creek's frozen solid. Perfect for the kids' sleds.\"", "\"개울이 꽁꽁 얼었네. 애들 썰매 타기 딱 좋겠어.\""),
                    new Line("\"Briquettes went up again, they say. Keep your floor warm anyway.\"", "\"연탄값이 또 올랐대. 그래도 방은 뜨듯하게 혀.\""),
                    new Line("\"The bus driver says the city's got no snow at all. Funny, isn't it.\"", "\"버스 기사 말이 도시엔 눈이 하나도 없대. 희한하지.\""),
                };
        }
    }

    // ---------------------------------------------------------------- 버스 (읍내행, 하루 네 번)
    public static readonly int[] BusTimes = { 7 * 60 + 10, 11 * 60 + 40, 15 * 60 + 20, 18 * 60 + 50 };
    public const int BusSoon = 20, BusJustGone = 10;

    // 0 = 곧 옴 (20분 안), 1 = 방금 지나감 (10분 안), -1 = 그 밖
    public static int BusState(int hour, int minute, bool snowing)
    {
        if (snowing) return -1;
        int now = hour * 60 + minute;
        foreach (int t in BusTimes)
        {
            if (now >= t - BusSoon && now < t) return 0;
            if (now >= t && now < t + BusJustGone) return 1;
        }
        return -1;
    }

    public static string Clock(int minutes) => $"{minutes / 60}:{minutes % 60:00}";

    public static Line Timetable(int hour, int minute, bool snowing)
    {
        string times = string.Join("  ", System.Array.ConvertAll(BusTimes, Clock));
        Line head = new Line($"Bus to town: {times}  (written by hand, the 9:30 crossed out)", $"읍내행 버스: {times}  (손글씨. 9:30은 줄을 그어 지웠어요)");
        switch (BusState(hour, minute, snowing))
        {
            case 0: return new Line(head.en + "\nThe bus is due any minute.", head.ko + "\n버스가 곧 올 시간이에요.");
            case 1: return new Line(head.en + "\nThe bus just went by in a puff of dust. Nobody got off.", head.ko + "\n방금 버스가 먼지를 일으키며 지나갔어요. 내린 사람은 없었어요.");
        }
        if (snowing) return new Line(head.en + "\nA paper's taped on: \"No buses while it snows.\"", head.ko + "\n종이 한 장이 붙어 있어요. \"눈 오는 날은 운행 안 함.\"");
        return head;
    }

    // ---------------------------------------------------------------- 그 밖의 자리 (계절마다)
    // F-2b: 이웃과 함께 한 일은 그 자리에 남음 (done = story.unlocks)
    public static Line[] Look(string spot, int season, System.Collections.Generic.ICollection<string> done)
    {
        Line[] l = Look(spot, season);
        if (done == null || l.Length == 0) return l;
        if (spot == "stationery" && done.Contains("freezer_on"))
            return new[] { l[0], new Line("The old freezer out front is humming again. Someone taped up a note: \"Ice pops. Myeongsuk.\"", "앞에 놓인 냉동고가 다시 웅웅 돌아가요. 쪽지 한 장. \"하드 있음. 명숙.\"") };
        if (spot == "schoolsign" && done.Contains("school_path"))
            return new[] { new Line("\"Branch School →\". The road beyond has been cleared, and you can see hopscotch lines on it.", "'○○분교 →'. 그 너머 길은 풀을 베어 훤해요. 사방치기 선이 보여요.") };
        if (spot == "houseA" && done.Contains("lastbus"))        // 막차에서 내린 사람이 사는 집
            return new[] { new Line("The persimmon-tree house. There are shoes on the step.", "감나무 집. 댓돌에 신발이 놓여 있어요.") };
        if (spot == "houseA" && done.Contains("letter_given"))   // F-3a: 추석에 그 집 아들이 다녀감
            return new[] { new Line("The persimmon-tree house. Someone has written the name on the gate plate again, carefully.", "감나무 집. 대문 문패의 이름을 누가 또박또박 다시 써 두었어요."), new Line("The mailbox has been wiped clean. It's empty, and it looks like it's waiting.", "우편함도 말끔히 닦여 있어요. 비어 있는데, 무언가 기다리는 것 같아요.") };
        if (spot == "houseA" && done.Contains("letter_kept") && season != 3)
            return new[] { l[0], new Line("The mailbox is empty. Hangyeol is keeping the letter until someone comes.", "우편함은 비어 있어요. 편지는 누가 올 때까지 한결이 맡아 두고 있어요.") };
        return l;
    }

    public static Line[] Look(string spot, int season)
    {
        bool winter = season == 0, spring = season == 1, summer = season == 2, autumn = season == 3;
        switch (spot)
        {
            case "tree":
                return new[]
                {
                    new Line("A zelkova older than the village. A straw rope with white paper strips is tied round it.", "마을보다 나이가 많은 느티나무. 하얀 한지를 끼운 금줄이 둘려 있어요."),
                    winter ? new Line("Bare branches spread like an umbrella frame against the snow.", "잎 진 가지가 우산살처럼 하늘에 펼쳐져 있어요.")
                    : spring ? new Line("Tiny new leaves, the green of rice cakes.", "쑥떡 빛깔 새잎이 조그맣게 돋았어요.")
                    : summer ? new Line("Under it the wind is a little cooler. Cicadas are going all at once.", "그 아래만 바람이 조금 더 시원해요. 매미가 한꺼번에 울어요.")
                    : new Line("The leaves have gone rust red, and they fall on the pyeong-sang.", "잎이 녹슨 붉은빛으로 물들어 평상 위로 떨어져요."),
                };
            case "stationery":
                return new[]
                {
                    new Line("The stationery shop. The shutter is down, with a note: \"Closed for a while.\"", "문구점. 셔터가 내려져 있고 쪽지가 붙어 있어요. \"당분간 쉽니다.\""),
                    new Line("In the old freezer out front, only faded letters that once said \"ice cream\".", "앞에 놓인 냉동고엔 '아이스크림'이었을 빛바랜 글씨만 남았어요."),
                };
            case "houseA":
                return new[]
                {
                    new Line("An empty house. The name on the gate plate has been washed away by the rain.", "빈집. 대문 문패의 이름은 비에 씻겨 잘 보이지 않아요."),
                    autumn ? new Line("Persimmons ripen on the tree by the wall, and nobody picks them.", "담장 옆 감나무에 감이 익어 가는데, 따는 사람이 없어요.")
                           : new Line("A returned letter sticks out of the mailbox.", "우편함에 돌아온 편지 한 통이 꽂혀 있어요."),
                };
            case "houseB":
                return new[]
                {
                    new Line("A slate-roofed house. Weeds have taken the yard.", "슬레이트 지붕 빈집. 마당은 풀이 차지했어요."),
                    winter ? new Line("Not a single footprint in the snow on the step.", "섬돌에 쌓인 눈엔 발자국 하나 없어요.")
                           : new Line("A cracked jar sits by the wall. Someone must have made jang in it once.", "담 밑에 금 간 항아리 하나. 누군가 여기서 장을 담갔겠지요."),
                };
            case "laundry":
                return new[]
                {
                    new Line("The laundry stones. Women used to gather here and beat the washing with paddles.", "빨래터. 예전엔 동네 아낙들이 모여 방망이를 두드리던 자리예요."),
                    winter ? new Line("The creek is frozen. Washing day will wait for spring.", "개울이 얼었어요. 빨래는 봄까지 쉬어요.")
                           : new Line("You hear the water running over the stones.", "돌 사이로 물 흐르는 소리가 들려요."),
                };
            case "jangseung":
                return new[]
                {
                    new Line("Two jangseung, the village guardians: the General of Heaven and the General of Earth.", "마을 어귀를 지키는 장승 둘. 천하대장군, 지하여장군."),
                    new Line("Their grins look stern from far away, and a little shy up close.", "멀리서 보면 무섭고, 가까이서 보면 조금 수줍게 웃어요."),
                };
            case "schoolsign":
                return new[]
                {
                    new Line("\"Branch School →\". It closed a few years ago. The road beyond is overgrown.", "'○○분교 →'. 몇 해 전에 문을 닫았대요. 그 너머 길은 풀에 덮였어요."),
                };
            case "bridge":
                return new[]
                {
                    winter ? new Line("Stepping stones over the frozen creek.", "얼어붙은 개울 위로 징검다리.")
                           : new Line("Stepping stones. One, two... hop across.", "징검다리. 하나, 둘... 건너가 봐요."),
                };
        }
        return new Line[0];
    }

    public static readonly string[] LookSpots = { "tree", "stationery", "houseA", "houseB", "laundry", "jangseung", "schoolsign" };

    static int Mod(int a, int n) => ((a % n) + n) % n;
}

// V-1: 마을 맵(market.json)의 걷기 규칙 (Unity 없이: MarketMap, 로직 테스트, 웹 미리보기가 같은 규칙을 씀)
//  칸 하나 = 1유닛. 열 c → x = originX + c, 행 r → y = originY - 1 - r (0행이 맨 위)
//  '#WkTPbJ~' 막힘, 'h' 가게 줄 (가게 앞 선 y 2.3보다 위만 막힘), 'S' 징검다리, '.' 빈 땅
public static class VillageGrid
{
    public const string Blocking = "#WkTPbJ~";
    public const float ShopFront = 2.3f;
    // 그림이 덮는 곳 (village.py: 1184 x 512 px, 왼쪽 위 = 예전 장터 배경의 왼쪽 위)
    public const float ArtLeft = -9.05f, ArtTop = 5.04f, ArtWidth = 37f, ArtHeight = 16f;
    public const float ArtCenterX = ArtLeft + ArtWidth * 0.5f, ArtCenterY = ArtTop - ArtHeight * 0.5f;
    // 예전 장터 그림 (585 x 328 px): 이 안의 좌표는 V-1에서 바뀌지 않음
    public const float OldRight = 9.23f, OldBottom = -5.2f;

    public static bool Blocks(char ch) => Blocking.IndexOf(ch) >= 0;

    public static char At(string[] rows, int originX, int originY, int cellX, int cellY)
    {
        int c = cellX - originX, r = originY - 1 - cellY;
        if (r < 0 || r >= rows.Length || c < 0 || c >= rows[r].Length) return ' ';
        return rows[r][c];
    }

    public static bool Walkable(string[] rows, int originX, int originY, float x, float y)
    {
        if (x < ArtLeft || x > ArtLeft + ArtWidth || y > ArtTop || y < ArtTop - ArtHeight) return false;
        char ch = At(rows, originX, originY, Floor(x), Floor(y));
        if (ch == ' ') return false;
        if (ch == 'h') return y < ShopFront;
        return !Blocks(ch);
    }

    static int Floor(float v) { int i = (int)v; return v < i ? i - 1 : i; }
}
