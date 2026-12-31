#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 자동 점검 (에디터 전용, 메뉴: 달집 > 자동 점검). 출시판에는 들어가지 않음.
//  겨울부터 두 번째 겨울까지 스스로 돌며 [E]를 누르고, 장면마다 사진을 찍고, Console 오류와 되지 않은 일을 적음.
//  결과: 프로젝트 폴더의 AutoTour/날짜_시각/  (계절별로 묶은 큰 그림 sheet_*.jpg, 낱장 shots/*.png, 기록 report.txt)
//  저장은 따로 (save_autotour.json) 써서, 하던 저장은 읽지도 쓰지도 않음.
public class AutoTour : MonoBehaviour
{
    public const string Flag = "AutoTour.Start", SaveName = "save_autotour.json";
    public const string StoreFlag = "AutoTour.Store";          // "ko"나 "en"이면 점검 대신 상점에 올릴 사진만 (F-5c)
    public static bool Running { get; private set; }
    public const string LanguageFlag = "AutoTour.Language";    // "ko"나 "en": 이 언어로 돎 (F-5d)
    public const string DemoFlag = "AutoTour.Demo";           // 체험판으로 켜고 겨울과 데모 끝만
    static string store = "", language = "";
    static bool demo;
    static bool Store => store != "";
    Lang languageBefore;

    const int CellWidth = 800, Columns = 3, Rows = 6, Gap = 8;

    static string folder;
    readonly List<Color32[]> cells = new List<Color32[]>();
    int cellHeight, shotCount, sheetCount, failCount, errorCount, spillCount;
    readonly HashSet<string> checkedTexts = new HashSet<string>();             // 같은 글은 한 번만 적음
    string label = "시작", chapter = "";
    float startedAt;
    bool finished, ranInBackground;
    readonly Dictionary<string, int> logged = new Dictionary<string, int>();   // 같은 오류는 한 번만 적고 횟수를 셈
    readonly HashSet<string> seen = new HashSet<string>();
    GUIStyle labelStyle;

    static DataManager D => DataManager.instance;
    static StoryState S => D.story;
    static GameTimeManager Clock => GameTimeManager.instance;
    static int SeasonDay => D.Today - S.seasonStartDay + 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        Running = SessionState.GetBool(Flag, false);
        if (!Running) return;
        SessionState.SetBool(Flag, false);
        store = SessionState.GetString(StoreFlag, "");
        SessionState.SetString(StoreFlag, "");
        language = SessionState.GetString(LanguageFlag, "");
        SessionState.SetString(LanguageFlag, "");
        demo = SessionState.GetBool(DemoFlag, false);
        SessionState.SetBool(DemoFlag, false);
        folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "AutoTour", (Store ? "store_" : demo ? "demo_" : "") + (language != "" ? language + "_" : "") + System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss"));
        Directory.CreateDirectory(Path.Combine(folder, "shots"));
        SaveSystem.DeleteSave();                               // 자동 점검용 저장만 (SavePath가 SaveName을 가리킴)
        var go = new GameObject("[AutoTour]");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoTour>();
    }

    void Awake()
    {
        ranInBackground = Application.runInBackground;
        Application.runInBackground = true;                    // 다른 창을 눌러도 멈추지 않게
        Application.logMessageReceived += OnLog;
        startedAt = Time.realtimeSinceStartup;
        languageBefore = Loc.Current;
        if (language != "") Loc.Set(language == "ko" ? Lang.Ko : Lang.En);
        Write($"{(Store ? "상점 사진" : demo ? "체험판 점검" : "자동 점검")}  Unity {Application.unityVersion}  화면 {Screen.width}x{Screen.height}  언어 {(Loc.Ko ? "한국어" : "영어")}\n");
    }

    void Start()
    {
        if (Store && (Screen.width != 1920 || Screen.height != 1080))
        {
            Fail($"Game 창이 {Screen.width}x{Screen.height}");
            finished = true;
            EditorUtility.DisplayDialog("상점 사진 찍기", $"지금 Game 창 크기가 {Screen.width}x{Screen.height}이에요.\n\nGame 창 위쪽의 크기 고르기(Free Aspect라고 쓰인 곳)에서 Full HD (1920x1080)를 고르고 다시 눌러 주세요.", "알겠어요");
            EditorApplication.isPlaying = false;
            return;
        }
        StartCoroutine(Store ? StoreShots() : demo ? DemoTour() : All());
    }

    // 도중에 ▶를 꺼도 그때까지 찍은 것은 남김
    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (!finished) { Fail("도중에 멈춤"); Sheet(); Summary(); }
        SaveSystem.DeleteSave();
        Loc.Set(languageBefore);
        Application.runInBackground = ranInBackground;
        Running = false;
    }

    // ---------------------------------------------------------------- 순서
    IEnumerator All()
    {
        yield return Chapter("1 겨울", Winter());
        yield return Chapter("2 봄", SpringTour());
        yield return Chapter("3 여름", SummerTour());
        yield return Chapter("4 가을", AutumnTour());
        yield return Chapter("5 엔딩", EndingTour());
        yield return Chapter("6 두 번째 겨울", SecondTour());
        Finish();
    }

    IEnumerator DemoTour()
    {
        yield return Chapter("체험판 겨울", Winter());
        yield return Chapter("체험판 끝", DemoEnding());
        Finish();
    }

    // 달집의 밤 다음 날 아침: 끝 화면 네 장, 타이틀, 플레이 기록
    IEnumerator DemoEnding()
    {
        yield return NextDay(false);
        if (!DemoEnd.Open) { Fail("대보름 다음 날 아침에 데모 끝 화면이 나오지 않음"); yield break; }
        yield return Wait(1f);
        for (int i = 1; i <= 4; i++)
        {
            yield return Shot("데모 끝 " + i);
            if (i < 4) { KeyInput.Press(KeyCode.Space); yield return Wait(0.6f); }
        }
        KeyInput.Press(KeyCode.Alpha2);
        yield return Wait(1f);
        if (!TitleScreen.Open) Fail("데모 끝에서 [2]를 눌렀는데 타이틀이 나오지 않음");
        yield return Shot("데모 끝 뒤 타이틀");
        if (S.season != (int)Season.Winter) Fail("체험판인데 계절이 " + (Season)S.season);
        string record = PlayLogWriter.Text;
        if (DemoConfig.FriendTest && record == "") Fail("플레이 기록이 비어 있음");
        Write("\n-- 플레이 기록 (점검 중이라 파일에는 쓰지 않음)\n" + record);
    }

    // 상점에 올릴 만한 장면만, 글씨표 없이. 이 가운데 고르는 법은 Docs/store/STORE_PAGE.md
    IEnumerator StoreShots()
    {
        yield return Chapter("겨울", StoreWinter());
        yield return Chapter("봄", StoreSpring());
        yield return Chapter("여름", StoreSummer());
        yield return Chapter("가을", StoreAutumn());
        yield return Chapter("집들이", StoreParty());
        Finish();
    }

    IEnumerator StoreWinter()
    {
        yield return Begin();
        yield return Look("회색 농장", "Farm", new Vector2(2f, -3.2f), 10);
        yield return Look("회색 마을", "Market", new Vector2(0.8f, -4.6f), 11);
        yield return ToDay(Rites.BoreumEarliest);
        S.rites.boreumDay = D.Today;
        S.rites.daljipWood = 0;
        D.AddItem("Wood", Rites.DaljipWood);
        yield return Act("달집 쌓기", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 10, () => Rites.Built(S.rites, RiteScenes.Helped), 2);
        yield return Act("대보름 밤", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 19, () => S.rites.boreumDone, 2, slow: true, after: true);
    }

    IEnumerator StoreSpring()
    {
        yield return ToSeason(Season.Spring);
        yield return Bloom();
        yield return Look("봄 마을", "Market", new Vector2(10f, -4.6f), 11);
        yield return ToDay(Spring.MonaegiDay);
        yield return Act("모내기", "Farm", SpringScenes.PlantAt, 9, () => S.spring.monaegiDone, Spring.PlantSteps + 1, after: true);
    }

    IEnumerator StoreSummer()
    {
        yield return ToSeason(Season.Summer);
        S.lake.clarity = Mathf.Max(S.lake.clarity, LakeState.Thresholds[LakeState.Thresholds.Length - 1]);
        yield return Bloom();
        D.raining = false;                                          // 첫날이 비면 저수지가 흐리게 찍힘
        yield return Look("저수지", "Farm", new Vector2(267.5f, -1.1f), 15);
        yield return ToDay(Summer.PetalsFrom);
        yield return Act("봉숭아 꽃잎", "Farm", SummerScenes.BalsamAt + new Vector2(0f, 0.6f), 10, () => S.summer.petals, 2);
        yield return ToDay(Summer.DyeDay);
        yield return Act("봉숭아 물들이기", "Farm", SummerScenes.BenchAt + new Vector2(0.9f, -0.6f), 18, () => S.summer.dyeDay >= 0, 2, slow: true);
        yield return ToDay(Summer.BoknalDay);
        yield return Act("복날 개울", "Market", SummerScenes.CreekAt + new Vector2(0f, 0.5f), 12, () => S.summer.boknalDone, 2, slow: true);
    }

    IEnumerator StoreAutumn()
    {
        yield return ToSeason(Season.Autumn);
        S.hill.Ensure();
        for (int i = 0; i < HillState.Trees; i++) { S.hill.tree[i] = 2; S.hill.fruitDay[i] = 0; }
        S.hill.Hang(HillState.RackSize, D.Today);
        yield return Bloom();
        D.raining = false;
        yield return Look("가을 농장", "Farm", new Vector2(2f, -3.2f), 10);
        yield return Look("가을 논밭", "Farm", new Vector2(17f, -7f), 10);
        yield return Look("노을 언덕", "Farm", new Vector2(325f, 3f), 17);
        yield return Haggling();
        yield return ToDay(Autumn.ChuseokDay);
        yield return Act("추석 달맞이", "Market", SummerScenes.TreeAt + new Vector2(0f, -0.7f), 18, () => S.autumn.moonDone, 2, slow: true);
        yield return ToDay(Autumn.SaltDay);
        yield return Act("배추 절이기", "Farm", AutumnScenes.GimjangAt + new Vector2(0f, -0.9f), 11, () => S.autumn.saltDone, Autumn.SaltSteps + 1);
        yield return ToDay(Autumn.GimjangDay);
        yield return Act("김장", "Farm", AutumnScenes.GimjangAt + new Vector2(0f, -0.9f), 11, () => S.autumn.gimjangDone && !string.IsNullOrEmpty(S.autumn.letter), Autumn.GimjangSteps + 1);
    }

    // 상점 사진: 이 계절을 다 보낸 만큼 마음이 차고, 만난 이웃은 이 계절 이야기까지 마친 모습 (놀이로도 닿을 수 있는 만큼만)
    IEnumerator Bloom()
    {
        foreach (VillagerDef v in VillagerDB.All)
        {
            if (v.arrives > D.CurrentSeason) continue;
            VillagerProgress p = S.Get(v.id);
            p.met = true;
            int done = 0;
            foreach (ChapterDef c in v.chapters) if (c.season <= D.CurrentSeason) done++;
            p.wishIndex = Mathf.Max(p.wishIndex, done);
        }
        D.heart = Mathf.Max(D.heart, SeasonPacing.Top(D.CurrentSeason));
        yield return Load("Farm", new Vector2(2f, -3.2f));          // 저수지와 언덕은 농장이 열릴 때 색을 정함
        WorldColor.SetHeart(D.VisibleColor01, true);
        Refill();
        yield return Clear();
    }

    IEnumerator StoreParty()
    {
        S.autumn.gimjangDone = true;
        foreach (VillagerDef v in VillagerDB.All) { VillagerProgress p = S.Get(v.id); p.met = true; p.wishIndex = v.chapters.Length; }
        S.ending.reply = Ending.Replies[0];
        foreach (string id in Ending.Things) Ending.Keep(S, id, D.Today);
        yield return NextDay();
        yield return Look("색이 돌아온 집", "Farm", new Vector2(3.5f, -1.9f), 10);
        yield return Act("집들이", "Home", EndingRoom.PartyFront, 18, () => S.ending.partyDone, 2, slow: true);
    }

    void Finish()
    {
        finished = true;
        Summary();
        SaveSystem.DeleteSave();
        EditorUtility.RevealInFinder(Path.Combine(folder, "report.txt"));
        EditorApplication.isPlaying = false;
    }

    IEnumerator Chapter(string name, IEnumerator steps)
    {
        chapter = name;
        label = name;
        Write($"\n== {name}");
        yield return Guard(steps);
        Sheet();
    }

    // 한 계절에서 점검 코드가 넘어져도 다음 계절로 넘어가게, 안쪽 순서를 직접 돌림
    IEnumerator Guard(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            object current = null;
            bool more;
            try
            {
                more = stack.Peek().MoveNext();
                if (more) current = stack.Peek().Current;
            }
            catch (System.Exception e)
            {
                Fail($"'{label}'에서 이 계절 점검을 멈춤: {e.GetType().Name} {e.Message}\n{e.StackTrace}");
                yield break;
            }
            if (!more) { stack.Pop(); continue; }
            if (current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return current;
        }
    }

    // ---------------------------------------------------------------- 겨울
    IEnumerator Begin()
    {
        yield return Until(() => D != null && Clock != null && PlayerAction.instance != null, 20f, "농장이 열리지 않음");
        yield return Wait(1f);
        yield return Load("Farm", new Vector2(2f, -3.2f));          // 타이틀에서 시작을 누를 때처럼 (TitleScreen)
        Refill();
        if (demo) { D.demoMode = true; D.SyncNeighbors(); }
        else if (D.demoMode) { Write("  알림: Demo Mode가 켜져 있어 점검하는 동안만 끔"); D.demoMode = false; }
        yield return Clear();
    }

    IEnumerator Winter()
    {
        yield return Begin();
        yield return Act("댓돌의 밥상", "Farm", FirstDayScenes.StepAt + new Vector2(0f, -0.7f), 7, () => S.first.ate, 2);
        yield return Look("마을 가는 길 안내", "Farm", new Vector2(2f, -4.2f), 8);
        foreach (string id in new[] { "theo", "mayor", "myeong", "rosa" }) yield return Talk(id, 10);
        if (!S.first.returned) Fail("그릇 주인을 찾지 못함");
        yield return Act("첫날 아궁이", "Farm", FarmMap.Anchor("agungi", new Vector2(1f, 0f)) + new Vector2(0f, -0.6f), 18, () => S.jang.fireToday, 2);
        yield return Places("겨울");
        yield return Look("집 안", "Home", new Vector2(0f, -1.6f), 9);
        yield return Room("mill", "방앗간", 11);
        yield return Room("store", "행복슈퍼", 11);
        yield return Room("hall", "마을회관", 19);
        yield return Talk("theo", 11);
        yield return Look("밤 마을", "Market", new Vector2(8f, -4f), 21);
        yield return Gathering(true, "삭정이 줍기");
        yield return Gathering(false, "돌 캐기");
        yield return Look("밤 농장", "Farm", new Vector2(2f, -2f), 21);
        yield return Window("가방", KeyCode.I, KeyCode.Escape);
        yield return Window("지도", KeyCode.M, KeyCode.Escape);
        yield return Window("일지", KeyCode.J, KeyCode.J);
        yield return Window("앨범", KeyCode.P, KeyCode.P);
        yield return Menus();
        Meet();
        yield return Card("첫 아침 요약");
        yield return Act("둘째 날 씨앗 그릇", "Farm", FirstDayScenes.StepAt + new Vector2(0f, -0.7f), 8, () => S.first.seeds, 2);

        yield return ToDay(SmallDays.First);
        yield return Small("두부 장수", "tofu", "Market", SmallDayScenes.TofuAt + new Vector2(0f, -0.5f), 8);
        yield return ToDay(Rites.DongjiPrepFrom);
        yield return Act("동지 팥죽 준비", "Market", RiteScenes.PotAt + new Vector2(0f, -0.6f), 9, () => S.rites.dongjiPrep >= Rites.PrepSteps && S.rites.dongjiMemory != null, 4);
        yield return ToDay(SmallDays.SnowDay + 1);
        yield return Small("쓸어 놓은 길", "lane", "Farm", SmallDayScenes.SweeperAt + new Vector2(-0.9f, 0f), 8);
        yield return ToDay(Rites.DongjiDay);
        yield return Act("동짓날 팥죽 받기", "Market", RiteScenes.PotAt + new Vector2(0f, -0.6f), 9, () => S.rites.dongjiPot, 2);
        yield return Act("대문에 팥 뿌리기", "Farm", RiteScenes.GateAt, 10, () => S.rites.dongjiDelivered.Contains("gate"), 2, after: true);

        yield return ToDay(8);
        yield return Look("정전 마을", "Market", new Vector2(6f, -4.6f), 20);
        yield return Small("정전", "dark", "Market", SmallDayScenes.HallSeat, 20);
        yield return ToDay(10);
        yield return Small("언 수도", "tap", "Market", SmallDayScenes.TapAt + new Vector2(0f, -0.9f), 8);

        // 대보름: 오늘로 정하고 나무는 가방에
        yield return ToDay(Rites.BoreumEarliest);
        S.rites.boreumDay = D.Today;
        S.rites.daljipWood = 0;
        D.AddItem("Wood", Rites.DaljipWood);
        yield return Act("달집 쌓기", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 10, () => Rites.Built(S.rites, RiteScenes.Helped), 2);
        yield return Act("대보름 밤", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 19, () => S.rites.boreumDone, 2, slow: true, after: true);
    }

    // 봄 장면은 맑은 날에만 와서, 점검에서는 그날로 정하고 비를 그침
    IEnumerator SpringSmall(int day, string name, string id, string scene, Vector2 at)
    {
        yield return ToDay(day);
        SmallDays.Set(S, id, D.Today);
        S.small.seen.Remove(id);
        D.raining = false;
        yield return Small(name, id, scene, at, 9);
    }

    // 아무 날도 아닌 날: 오늘이 그 장면의 날인지부터 확인
    IEnumerator Small(string name, string id, string scene, Vector2 at, int hour)
    {
        if (!SmallDays.Today(S, id, D.Today)) { Fail($"{name}: {SeasonDay}일째인데 오늘의 장면이 '{S.small.scene}'"); yield break; }
        yield return Act(name, scene, at, hour, () => SmallDays.Seen(S, id), 2);
    }

    // ---------------------------------------------------------------- 봄
    IEnumerator SpringTour()
    {
        yield return ToSeason(Season.Spring);
        yield return Morning("봄");
        yield return Places("봄");
        yield return Look("숲 입구", "Farm", new Vector2(216f, 0.1f), 11);
        if (ForestArea.Instance != null) yield return Look("숲 옹달샘", "Farm", ForestArea.Instance.Seat + new Vector2(0f, -0.8f), 11);
        else Fail("봄인데 숲이 열리지 않음");
        yield return Window("앨범 봄", KeyCode.P, KeyCode.P);

        yield return ToDay(Spring.SeedFrom);
        yield return Act("모판에 볍씨", "Farm", SpringScenes.SeedbedAt + new Vector2(0f, -0.6f), 9, () => S.spring.seedSown >= 0, 2, after: true);
        yield return Act("논에 물 대기", "Farm", SpringScenes.SluiceAt + new Vector2(0.6f, 0f), 10, () => S.spring.watered, 4);
        yield return ToDay(Spring.SamjitDay);
        D.AddItem("Azalea", Spring.HwajeonAzaleas);
        if (ForestArea.Instance != null) yield return Act("삼짇날 화전", "Farm", ForestArea.Instance.Seat + new Vector2(0f, -0.8f), 11, () => S.spring.samjitDone, 2);
        yield return SpringSmall(SmallDays.SpringFrom, "제비집", "swallow", "Farm", SmallDayScenes.EavesAt + new Vector2(0f, -0.6f));
        yield return SpringSmall(SmallDays.SpringFrom + 2, "뻥튀기", "pop", "Market", SmallDayScenes.PopAt + new Vector2(0.3f, -0.7f));
        yield return SpringSmall(SmallDays.SpringFrom + 4, "이불 빨래", "quilt", "Market", SmallDayScenes.TubAt + new Vector2(0f, 1.2f));
        yield return Look("널어 둔 이불", "Market", SmallDayScenes.LineAt + new Vector2(-1.6f, 1.2f), 14);
        yield return SpringSmall(SmallDays.SpringFrom + 6, "마당 이발", "haircut", "Market", SmallDayScenes.ChairAt + new Vector2(0f, -0.6f));
        yield return ToDay(Spring.MonaegiDay);
        yield return Act("모내기", "Farm", SpringScenes.PlantAt, 9, () => S.spring.monaegiDone, Spring.PlantSteps + 1, after: true);
    }

    // ---------------------------------------------------------------- 여름
    IEnumerator SummerTour()
    {
        yield return ToSeason(Season.Summer);
        yield return Morning("여름");
        yield return Places("여름");
        yield return Look("저수지", "Farm", new Vector2(255f, 0f), 11);
        yield return Look("저수지 안쪽", "Farm", new Vector2(267.5f, -1.1f), 15);
        yield return Talk("hangyeol", 11);
        Meet();
        yield return Window("앨범 여름", KeyCode.P, KeyCode.P);

        yield return ToDay(Summer.NoticeDay);
        yield return Act("창포 베기", "Farm", SummerScenes.ChangpoAt + new Vector2(-0.6f, 0f), 10, () => S.summer.changpo, 2);
        yield return ToDay(Summer.DanoDay);
        yield return Act("단오 창포물", "Market", SummerScenes.TreeAt + new Vector2(0f, -0.7f), 11, () => S.summer.danoDone, 2);
        yield return ToDay(Stationery.SummerFrom);
        yield return TabBook();
        yield return ToDay(Summer.RainFrom);
        yield return Act("장마 처마 밑", "Farm", SummerScenes.EavesAt, 10, () => S.summer.eavesDay == D.Today, 1);
        yield return Act("비 오는 날 부침개", "Market", SummerScenes.GriddleAt + new Vector2(0f, -0.6f), 13, () => S.summer.pancakeDay == D.Today, 2);
        yield return ToDay(Summer.RiceDay);
        yield return Act("쓰러진 모 세우기", "Farm", SpringScenes.PlantAt, 9, () => S.summer.riceDone, Summer.RiceSteps + 1, after: true);
        yield return ToDay(Summer.PetalsFrom);
        yield return Act("봉숭아 꽃잎", "Farm", SummerScenes.BalsamAt + new Vector2(0f, 0.6f), 10, () => S.summer.petals, 2);
        yield return ToDay(Summer.DyeDay);
        yield return Act("봉숭아 물들이기", "Farm", SummerScenes.BenchAt + new Vector2(0.9f, -0.6f), 18, () => S.summer.dyeDay >= 0, 2, slow: true);
        yield return ToDay(Summer.BoknalDay);
        yield return Act("복날 개울", "Market", SummerScenes.CreekAt + new Vector2(0f, 0.5f), 12, () => S.summer.boknalDone, 2, slow: true, after: true);
    }

    // ---------------------------------------------------------------- 가을
    IEnumerator AutumnTour()
    {
        yield return ToSeason(Season.Autumn);
        yield return Morning("가을");
        yield return Places("가을");
        yield return Look("노을 언덕 입구", "Farm", new Vector2(315f, -5.5f), 11);
        yield return Look("노을 언덕 위", "Farm", new Vector2(325f, 3f), 17);
        yield return Window("앨범 가을", KeyCode.P, KeyCode.P);
        D.AddItem("Red Pepper", Autumn.PepperMin);
        if (!D.raining) yield return Act("고추 널기", "Farm", new Vector2(2.1f, -1.95f), 10, () => S.autumn.peppers > 0, 2, after: true);
        else Write("  알림: 첫날 비가 와서 고추 널기는 건너뜀");

        yield return ToDay(Autumn.GraveDay);
        yield return Act("산소 벌초", "Farm", AutumnScenes.GraveAt + new Vector2(0f, -1f), 10, () => S.autumn.graveDone, Autumn.GraveSteps + 1, after: true);
        yield return ToDay(Autumn.SongDay);
        yield return Act("송편 빚기", "Market", RiteScenes.PotAt + new Vector2(0f, -0.6f), 17, () => S.autumn.songDone, 2);
        yield return ToDay(Autumn.ChuseokDay);
        yield return Act("추석 미나 부모님", "Market", AutumnScenes.ParentsAt + new Vector2(0f, -0.8f), 11, () => S.autumn.metParents, 2);
        yield return Act("추석 동수 아저씨 딸", "Market", AutumnScenes.DaughterAt + new Vector2(0f, -0.6f), 11, () => S.autumn.metDaughter, 2);
        yield return Act("감나무 집 편지", "Market", AutumnScenes.HouseAt + new Vector2(0f, -0.5f), 14, () => S.autumn.letterGiven, 2, slow: true);
        yield return Act("추석 달맞이", "Market", SummerScenes.TreeAt + new Vector2(0f, -0.7f), 18, () => S.autumn.moonDone, 2, slow: true);
        yield return ToDay(Autumn.ShowerDay);
        yield return Act("소나기 전 고추 걷기", "Market", AutumnScenes.MatsAt + new Vector2(0f, -0.9f), 13, () => S.autumn.showerDone, Autumn.ShowerSteps + 1);
        yield return Look("소나기", "Market", new Vector2(2f, -4.5f), 15);
        yield return ToDay(Autumn.RiceDay);
        yield return Act("벼 베기", "Farm", SpringScenes.PlantAt, 10, () => S.autumn.riceDone, Autumn.RiceSteps + 1, after: true);
        yield return ToDay(Autumn.SaltDay);
        yield return Act("배추 절이기", "Farm", AutumnScenes.GimjangAt + new Vector2(0f, -0.9f), 11, () => S.autumn.saltDone, Autumn.SaltSteps + 1);
        yield return ToDay(Autumn.GimjangDay);
        yield return Act("김장", "Farm", AutumnScenes.GimjangAt + new Vector2(0f, -0.9f), 11, () => S.autumn.gimjangDone && !string.IsNullOrEmpty(S.autumn.letter), Autumn.GimjangSteps + 1, after: true);
    }

    // ---------------------------------------------------------------- 엔딩
    IEnumerator EndingTour()
    {
        yield return ToSeason(Season.Autumn);
        S.autumn.gimjangDone = true;
        foreach (VillagerDef v in VillagerDB.All) { VillagerProgress p = S.Get(v.id); p.met = true; p.wishIndex = v.chapters.Length; }
        D.heart = Mathf.Max(D.heart, 95f);
        yield return NextDay();
        seen.Clear();
        label = "회사 편지";
        yield return Go("Home", new Vector2(0f, -1.6f), 9, false);
        yield return Wait(1.2f);
        yield return Drain(() => Ending.Replied(S));
        if (!Ending.Replied(S)) { Fail("집에 들어가도 편지가 오지 않음. 답장한 것으로 하고 이어 감"); S.ending.reply = Ending.Replies[0]; }
        yield return Look("회색 방", "Home", new Vector2(0f, -1.6f), 9);
        for (int i = 0; i < Ending.Things.Length; i++)
        {
            string id = Ending.Things[i];
            yield return Act($"두고 간 것 {i + 1}", "Home", EndingRoom.ThingAt[i], 9, () => S.ending.kept.Contains(id), 2);
        }
        yield return Look("색이 돌아온 방", "Home", new Vector2(0f, -1.6f), 10);
        yield return Look("색이 돌아온 집", "Farm", new Vector2(3.5f, -1.9f), 10);
        yield return NextDay();
        yield return Act("집들이", "Home", EndingRoom.PartyFront, 18, () => S.ending.partyDone, 2, slow: true);
        yield return Look("집들이 뒤의 방", "Home", new Vector2(0f, -1.6f), 20);
    }

    // ---------------------------------------------------------------- 두 번째 겨울
    IEnumerator SecondTour()
    {
        S.ending.partyDone = true;
        for (int i = 0; i < 4 && !SecondWinter.On(S); i++) yield return NextDay(false);
        if (!SecondWinter.On(S)) { Fail("집들이 뒤 나흘이 지나도 두 번째 겨울이 오지 않음"); yield break; }
        yield return Morning("두 번째 겨울");
        yield return Act("첫눈과 눈사람", "Farm", SecondWinterScenes.SnowAt + new Vector2(0.9f, -0.6f), 9, () => S.second.snowDone, 5, after: true);
        yield return Places("두 번째 겨울");
        yield return ToDay(SecondWinter.PrepFrom);
        yield return Act("팥죽 준비", "Farm", SecondWinterScenes.PotAt + new Vector2(0f, -0.7f), 9, () => S.second.prep >= SecondWinter.PrepSteps && S.second.memory != null, 4);
        yield return ToDay(SecondWinter.DongjiDay);
        yield return Act("동지 팥죽 나누기", "Farm", SecondWinterScenes.PotAt + new Vector2(0f, -0.7f), 16, () => S.second.dongjiDone, 2, slow: true);
        yield return Look("한 그릇 더", "Farm", SecondWinterScenes.BowlAt + new Vector2(0f, -0.7f), 17);
        yield return ToDay(SecondWinter.DongjiDay + 1);
        yield return Look("엎어 놓은 그릇", "Farm", SecondWinterScenes.BowlAt + new Vector2(0f, -0.7f), 9);
        yield return ToDay(SecondWinter.BuildFrom);
        D.AddItem("Wood", Rites.DaljipWood);
        yield return Act("두 번째 달집", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 10, () => SecondWinter.Built(S, RiteScenes.Helped), 2);
        yield return ToDay(SecondWinter.MoonDay);
        yield return Act("두 번째 대보름", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 19, () => S.second.moonDone, 2, slow: true, after: true);
        yield return Window("앨범 한 해 더", KeyCode.P, KeyCode.P);
        yield return Window("일지 두 번째 겨울", KeyCode.J, KeyCode.J);
        yield return ToDay(SecondWinter.MoonDay + 1);
        yield return Look("다음 날의 재", "Farm", RiteScenes.DaljipAt + new Vector2(0f, -1.3f), 9);

        // 막차에서 내린 사람
        Vector2 empty = MarketMap.Anchor("houseA", new Vector2(16.6f, -0.55f));
        yield return Act("빈집 준비", "Market", empty, 11, () => S.bus.prep >= LastBus.Steps, 4);
        yield return Look("준비를 마친 빈집", "Market", empty, 17);
        yield return Act("막차", "Market", MarketMap.Anchor("busbench", new Vector2(-1.6f, -7.35f)), LastBus.BusFrom, () => S.bus.done, 2, slow: true);
        yield return Look("불 켜진 빈집", "Market", empty + new Vector2(0f, -0.9f), 21);
        yield return Window("앨범 막차", KeyCode.P, KeyCode.P);
        yield return NextDay(false);
        yield return Act("새 이웃에게 인사", "Market", empty, 11, () => seen.Contains("대화"), 1);
    }

    // ---------------------------------------------------------------- 동작
    // 계절마다 똑같은 자리: 농장 둘, 마을 셋
    IEnumerator Places(string season)
    {
        yield return Look(season + " 농장 마당", "Farm", new Vector2(2f, -3.2f), 10);
        yield return Look(season + " 농장 논밭", "Farm", new Vector2(17f, -7f), 10);
        yield return Look(season + " 마을 서쪽", "Market", new Vector2(0.8f, -4.6f), 11);
        yield return Look(season + " 마을 가운데", "Market", new Vector2(10f, -4.6f), 11);
        yield return Look(season + " 마을 동쪽", "Market", new Vector2(21f, -4.6f), 11);
    }

    // 나무 밑 삭정이와 박힌 돌: 옆에 서서 [E]. 나무는 그대로 서 있고, 다음 날 다시 생김
    IEnumerator Gathering(bool wood, string name)
    {
        label = name;
        yield return Go("Farm", new Vector2(11f, -4.6f), 10);
        GatherSpot spot = null;
        foreach (GatherSpot g in GatherSpot.All)
            if (g.IsWood == wood && g.Ready && g.Foot.x > 3f && g.Foot.x < 14f && (spot == null || g.Foot.x < spot.Foot.x)) spot = g;
        if (spot == null) { Fail(name + ": 농장에 얻을 자리가 없음"); yield break; }
        string item = wood ? "Wood" : "Stone";
        int before = D.GetCount(item);
        yield return Act(name, "Farm", spot.Foot + new Vector2(-0.9f, 0.4f), 10, () => D.GetCount(item) > before, 2, after: true);
    }

    IEnumerator Room(string id, string name, int hour)
    {
        yield return Look(name, "Market", InteriorRooms.Anchor(id, "arrive", Vector2.zero), hour);
    }

    // 문구점 외상 장부: 셔터 → 네 이웃 → 번진 줄 → 돌려주기
    IEnumerator TabBook()
    {
        Vector2 at = MarketMap.Anchor("stationery", new Vector2(11.26f, 1.7f));
        foreach (string id in new[] { "mina", "theo", "mayor", "myeong", "rosa" }) S.Get(id).met = true;
        D.raining = false;
        yield return Act("문구점 셔터", "Market", at, 10, () => S.shop.lift >= Stationery.Steps, 4);
        yield return Window("일지 외상 장부", KeyCode.J, KeyCode.J);
        foreach (string id in Stationery.Debtors) { for (int i = 0; i < 3 && !S.shop.paid.Contains(id); i++) yield return Talk(id, 11); if (!S.shop.paid.Contains(id)) Fail(id + ": 장부 이야기가 나오지 않음"); }
        for (int i = 0; i < 3 && !S.shop.blurAsked; i++) yield return Talk("rosa", 11);
        if (!S.shop.blurAsked) Fail("번진 줄 이야기가 나오지 않음");
        yield return Act("장부 돌려주기", "Market", at, 14, () => S.shop.done, 2, slow: true);
        yield return Look("색이 돌아온 문구점", "Market", at + new Vector2(-1.8f, -0.9f), 14);
    }

    IEnumerator Look(string name, string scene, Vector2 at, int hour)
    {
        label = name;
        yield return Go(scene, at, hour);
        yield return Shot(name);
    }

    // 자리에 서서 until이 될 때까지 [E]. slow = 쥐불놀이처럼 창이 닫힌 채 이어지는 장면이 있음
    IEnumerator Act(string name, string scene, Vector2 at, int hour, System.Func<bool> until, int max, bool slow = false, bool after = false)
    {
        label = name;
        seen.Clear();
        yield return Go(scene, at, hour);
        yield return Shot(name);
        for (int i = 0; i < max && !until(); i++)
        {
            Refill();
            KeyInput.Press(KeyCode.E);
            yield return Frames(4);
            yield return Drain(slow ? until : null);
        }
        if (!until())
            Fail($"{name}: E를 {max}번 눌렀는데 끝나지 않음 ({scene} {V(PlayerAction.instance.transform.position)}, {Clock.hour}시{(Villager.InRange != null ? ", 옆에 이웃이 있음" : "")})");
        if (!after) yield break;
        yield return Wait(3f);                                      // 색 물결이 지나간 뒤
        yield return Shot(name + " 뒤");
    }

    IEnumerator Talk(string id, int hour)
    {
        VillagerDef def = VillagerDB.Get(id);
        label = def.name + "에게 말 걸기";
        seen.Clear();
        yield return Go("Market", new Vector2(0f, -4.6f), hour);
        Villager who = Villager.Find(id);
        if (who == null) { Fail(def.name + ": 마을에 없음"); yield break; }
        yield return Frames(2);
        if (!who.Shown)                                             // 부탁한 일터에 나가 있으면 그리로 가서
        {
            int work = System.Array.FindIndex(NeighborScenes.Spots, x => x.who == id && Neighbors.WaitingAt(def, S.Get(id), Clock.day, hour, x.id));
            if (work < 0) { Fail(def.name + ": 마을에도 일터에도 없음"); yield break; }
            NeighborScenes.Spot spot = NeighborScenes.Spots[work];
            yield return Go(spot.scene, spot.at + new Vector2(0f, -0.5f), hour);
            yield return Press(def);
            yield break;
        }
        yield return Go("Market", (Vector2)who.transform.position + new Vector2(0f, -0.8f), hour);
        yield return Press(def);
    }

    IEnumerator Press(VillagerDef def)
    {
        KeyInput.Press(KeyCode.E);
        yield return Frames(4);
        if (!HUD.DialogueOpen) Fail(def.name + ": E를 눌러도 대화가 열리지 않음");
        yield return Drain(null);
    }

    IEnumerator Window(string name, KeyCode open, KeyCode close)
    {
        label = name;
        yield return Clear();
        KeyInput.Press(open);
        yield return Wait(0.7f);
        if (!PixelHUD.BagOpen && !PixelHUD.ViewOpen && !HUD.AnnouncementOpen && !HUD.AlbumOpen) Fail(name + ": 창이 열리지 않음");
        yield return Shot(name);
        KeyInput.Press(close);
        yield return Wait(0.3f);
    }

    // 씬 파일에 들어 있는 창들: 만들기, 궤짝, 쓰러짐, 장보기, 흥정
    IEnumerator Menus()
    {
        yield return Go("Farm", new Vector2(2f, -2f), 10);
        CraftingManager craft = FindFirstObjectByType<CraftingManager>();
        yield return Menu("만들기 창", () => KeyInput.Press(KeyCode.C), craft != null ? craft.craftingPanel : null);

        Storage box = FindFirstObjectByType<Storage>();
        if (box != null) yield return Go("Farm", (Vector2)box.transform.position + new Vector2(0f, -0.3f), 10);
        yield return Menu("궤짝 창", () => KeyInput.Press(KeyCode.E), box != null ? box.storagePanel : null);

        label = "쓰러짐 화면";                                       // 그림만 (정말 쓰러지지는 않음)
        CollapseScreen over = CollapseScreen.Show(null);
        yield return Wait(0.5f);
        yield return Shot(label);
        over.Close();
        yield return Wait(0.2f);

        yield return Setting("설정", null);                           // F-5b
        yield return Setting("조작법", HelpScreen.Controls);
        yield return Setting("글꼴 사용권", HelpScreen.Credits);
        yield return Setting("저장 안내", () => HelpScreen.SaveNotice(SaveHealth.Backup));

        yield return Go("Market", InteriorRooms.Anchor("store", "arrive", Vector2.zero), 11);
        Shop shop = Shop.Current;
        yield return Menu("장보기 창", () => Shop.OpenNow(), shop != null ? shop.shopPanel : null, () => shop.ShowTab(false));

        yield return Haggling();
        yield return Clear();
    }

    IEnumerator Haggling()
    {
        label = "흥정";
        HaggleGame.ReturnScene = "Market";
        HaggleGame.ReturnPosition = new Vector2(0f, -4.6f);
        yield return Load("MiniGame", Vector2.zero);
        yield return Shot(label);
        KeyInput.Press(KeyCode.Alpha1);
        yield return Wait(0.6f);
        yield return Shot(label + " 한마디");
        KeyInput.Press(KeyCode.Alpha4);
        yield return Wait(0.6f);
        yield return Shot(label + " 결과");
        yield return Until(() => SceneManager.GetActiveScene().name == "Market", 10f, "흥정 뒤에 마을로 돌아오지 않음");
        yield return Wait(0.6f);
        yield return Clear();
    }

    // 멈춤 메뉴 위에 뜨는 화면: Esc 한 번에 위의 것만 닫히는지도 봄
    IEnumerator Setting(string name, System.Action open)
    {
        label = name;
        if (PauseMenu.Instance == null) { Fail(name + ": 멈춤 메뉴가 없음"); yield break; }
        PauseMenu.Instance.Show();
        if (open != null) open();
        yield return Wait(0.5f);
        yield return Shot(name);
        if (open != null)
        {
            KeyInput.Press(KeyCode.Escape);
            yield return Wait(0.3f);
            if (HelpScreen.Busy) Fail(name + ": Esc로 닫히지 않음");
            if (!PauseMenu.Open) Fail(name + ": Esc 한 번에 멈춤 메뉴까지 닫힘");
        }
        if (PauseMenu.Open) PauseMenu.Instance.Close();
        yield return Wait(0.2f);
        Time.timeScale = 1f;
    }

    // second = 창 안의 다른 쪽 (팔기)
    IEnumerator Menu(string name, System.Action open, GameObject panel, System.Action second = null)
    {
        label = name;
        if (panel == null) { Fail(name + ": 장면에 없음"); yield break; }
        open();
        yield return Wait(0.5f);
        if (!panel.activeInHierarchy) Fail(name + ": 열리지 않음");
        yield return Shot(name);
        if (second != null) { second(); yield return Wait(0.4f); yield return Shot(name + " 둘째"); }
        KeyInput.Press(KeyCode.Escape);
        yield return Wait(0.3f);
        if (panel.activeInHierarchy) { Fail(name + ": Esc로 닫히지 않음"); panel.SetActive(false); }
        if (PauseMenu.Open) { KeyInput.Press(KeyCode.Escape); yield return Wait(0.3f); }
        Time.timeScale = 1f;
    }

    // 하루를 넘긴 뒤의 요약 카드
    IEnumerator Card(string name)
    {
        yield return NextDay(false);
        label = name;
        yield return Wait(0.6f);
        yield return Shot(name);
        yield return Clear();
    }

    // 새 계절 첫 아침: 요약 카드와 방송
    IEnumerator Morning(string season)
    {
        label = season + " 첫 아침";
        yield return Wait(0.8f);
        yield return Shot(label);
        for (int i = 0; i < 5 && HUD.AnnouncementOpen; i++) { KeyInput.Press(KeyCode.Space); yield return Wait(0.6f); }
        yield return Wait(2.5f);
        if (BroadcastBanner.Showing) yield return Shot(season + " 방송");
        yield return Clear();
    }

    // 뜬 창을 차례로 읽고 넘김. 종류마다 처음 한 번씩 찍음 (고르기는 늘 첫째 것)
    IEnumerator Drain(System.Func<bool> until)
    {
        float idle = 0f, start = Time.realtimeSinceStartup;
        int presses = 0, page = 0;
        while (Time.realtimeSinceStartup - start < 180f)
        {
            string open = ChoiceMenu.Open ? "고르기" : Opening.Open ? "에필로그" : Credits.Open ? "크레딧" : PixelHUD.ViewOpen ? "그림" : LedgerScreen.Open ? "장부" : HUD.DialogueOpen ? "대화" : HUD.AnnouncementOpen ? "안내" : null;
            if (open == null)
            {
                if (LastBusScenes.Playing) { yield return null; continue; }   // 버스가 오가는 동안
                if (MoonNight.Playing)                                         // 달집의 밤: 장면마다 한 번 찍고, 물어보면 [E]
                {
                    if (MoonNight.Cue != null && seen.Add(MoonNight.Cue)) { yield return Wait(0.5f); yield return Shot($"{label} · {CueName(MoonNight.Cue)}"); }
                    else if (MoonNight.WaitingForE) { KeyInput.Press(KeyCode.E); yield return Frames(4); }
                    else yield return null;
                    continue;
                }
                idle += Time.unscaledDeltaTime;
                if (idle > (until != null && !until() ? 6f : 0.5f)) yield break;
                yield return null;
                continue;
            }
            idle = 0f;
            if (open == "에필로그")
            {
                yield return Wait(0.6f);
                yield return Shot($"에필로그 {++page}");
                KeyInput.Press(KeyCode.Space);                              // 글자를 다 보여 주고, 한 번 더 눌러 다음 장
                yield return Frames(4);
                continue;
            }
            if (open == "크레딧")
            {
                yield return Wait(0.3f);
                if (page++ % 2 == 0) yield return Shot($"크레딧 {page}");
                KeyInput.Press(KeyCode.Space);
                yield return Frames(4);
                continue;
            }
            if (open == "안내") yield return Wait(0.6f);                 // 0.5초가 지나야 닫힘
            if (seen.Add(open)) { yield return Wait(0.2f); yield return Shot($"{label} · {open}"); }
            presses++;
            KeyInput.Press(open == "고르기" ? KeyCode.Alpha1 : open == "대화" && presses % 4 == 0 ? KeyCode.Y : KeyCode.Space);   // 예/아니요 대화는 Y로만 닫힘
            yield return Frames(4);
        }
        Fail(label + ": 창이 3분 동안 끝나지 않음");
    }

    static string CueName(string cue) => cue == "moon" ? "달맞이" : cue == "torch" ? "횃불" : cue == "catch" ? "불붙이기" : cue == "blaze" ? "타오르는 달집" : cue == "burn" ? "태우기" : cue == "wish" ? "소원지" : cue == "spread" ? "색이 번짐" : "다 모인 밤";

    // 떠 있는 카드와 방송을 찍지 않고 치움
    IEnumerator Clear()
    {
        float idle = 0f, start = Time.realtimeSinceStartup;
        int presses = 0;
        while (idle < 0.4f && Time.realtimeSinceStartup - start < 40f)
        {
            if (MenuWindow.AnyOpen) KeyInput.Press(KeyCode.Escape);
            else if (HUD.AlbumOpen) KeyInput.Press(KeyCode.P);
            else if (PixelHUD.BagOpen) KeyInput.Press(KeyCode.Escape);
            else if (ChoiceMenu.Open) KeyInput.Press(KeyCode.Alpha1);
            else if (HUD.DialogueOpen || HUD.AnnouncementOpen || PixelHUD.ViewOpen || Credits.Open || BroadcastBanner.Showing)
                KeyInput.Press(HUD.DialogueOpen && ++presses % 4 == 0 ? KeyCode.Y : KeyCode.Space);
            else { idle += Time.unscaledDeltaTime; yield return null; continue; }
            idle = 0f;
            yield return Frames(4);
        }
    }

    IEnumerator Go(string scene, Vector2 at, int hour, bool clear = true)
    {
        Time.timeScale = 1f;
        if (SceneManager.GetActiveScene().name != scene) yield return Load(scene, at);
        Clock.SetTime(Clock.day, hour, 0f);
        InteriorRooms.Teleport(at);
        yield return Wait(0.3f);
        if (clear) yield return Clear();
        Clock.SetTime(Clock.day, hour, 0f);
        for (float end = Time.realtimeSinceStartup + 5f; clear && ColorWave.Playing && Time.realtimeSinceStartup < end;) yield return null;   // 색 물결이 지나간 뒤
        yield return Frames(35);                                    // 자리마다 30프레임에 한 번 그림을 바꿈
        yield return Wait(0.3f);
    }

    IEnumerator Load(string scene, Vector2 at)
    {
        SceneData.nextPlayerPosition = at;
        SceneData.hasNextPlayerPosition = true;
        SceneManager.LoadScene(scene);
        yield return null;
        yield return Until(() => SceneManager.GetActiveScene().name == scene && PlayerAction.instance != null, 20f, scene + " 장면이 열리지 않음");
        yield return Wait(0.6f);
        int clicks = FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None).Length;
        if (clicks != 1 || UnityEngine.EventSystems.EventSystem.current == null) Fail($"{scene}: 클릭을 받는 EventSystem이 {clicks}개 (하나여야 함)");
    }

    IEnumerator NextDay(bool clear = true)
    {
        yield return Clear();
        D.DevEndDay();
        yield return Load("Farm", new Vector2(2f, -3.2f));
        Refill();
        if (clear) yield return Clear();
    }

    // 이 계절의 n일째 아침으로
    IEnumerator ToDay(int n)
    {
        int season = S.season;
        for (int i = 0; i < 40 && SeasonDay < n && S.season == season; i++) { yield return Clear(); D.DevEndDay(); yield return null; }
        if (SeasonDay != n || S.season != season) Fail($"{chapter} {n}일째로 가지 못함 (지금 {(Season)S.season} {SeasonDay}일째)");
        yield return Load("Farm", new Vector2(2f, -3.2f));
        Refill();
        yield return Clear();
    }

    IEnumerator ToSeason(Season want)
    {
        for (int i = 0; i < 3 && D.CurrentSeason < want; i++)
        {
            yield return Clear();
            if (D.heart < SeasonPacing.Top(D.CurrentSeason)) D.heart = SeasonPacing.Top(D.CurrentSeason);
            KeyInput.Press(KeyCode.F1);
            yield return Wait(1.5f);
            yield return Until(() => PlayerAction.instance != null, 20f, "F1 뒤 농장이 열리지 않음");
        }
        if (D.CurrentSeason < want)
        {
            Fail($"F1로 {want}에 가지 못함. 계절을 직접 바꾸고 이어 감");
            S.season = (int)want;
            S.highestSeason = Mathf.Max(S.highestSeason, (int)want);
            S.seasonStartDay = D.Today + 1;
            yield return NextDay(false);
        }
        Meet();
        Refill();
    }

    // 이 계절에 있는 이웃은 모두 만나고, 지난 계절까지의 이야기를 마친 것으로
    static void Meet()
    {
        foreach (VillagerDef v in VillagerDB.All)
        {
            if (v.arrives > D.CurrentSeason) continue;
            VillagerProgress p = S.Get(v.id);
            if (v.arrives < D.CurrentSeason || v.arrives == Season.Winter) p.met = true;
            int before = 0;
            foreach (ChapterDef c in v.chapters) if (c.season < D.CurrentSeason) before++;
            if (p.met) p.wishIndex = Mathf.Max(p.wishIndex, before);
        }
    }

    static void Refill()
    {
        D.health = D.maxHealth;
        D.hunger = D.maxHunger;
        D.thirst = D.maxThirst;
        D.energy = D.MaxEnergyNow;
        Clock.minutesPerSecond = 0f;                                // 시간은 자리마다 정해 줌
    }

    IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

    IEnumerator Until(System.Func<bool> done, float limit, string otherwise)
    {
        float end = Time.realtimeSinceStartup + limit;
        while (!done())
        {
            if (Time.realtimeSinceStartup > end) throw new System.TimeoutException(otherwise);
            yield return null;
        }
    }

    // ---------------------------------------------------------------- 사진
    IEnumerator Shot(string name)
    {
        label = name;
        if (Store) HUD.ClearToasts();                               // 진행 안내 글이 그림을 가리지 않게
        yield return null;                                          // 이름표가 그려지게
        yield return new WaitForEndOfFrame();
        shotCount++;
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder, "shots", $"{shotCount:000}.png"), shot.EncodeToPNG());
        if (cells.Count == 0) cellHeight = Mathf.Max(1, CellWidth * shot.height / shot.width);
        cells.Add(Shrink(shot.GetPixels32(), shot.width, shot.height, CellWidth, cellHeight));
        Destroy(shot);
        Write($"  {shotCount:000}  {name}");
        CheckTexts();
        if (cells.Count == Columns * Rows) Sheet();
    }

    // 지금 화면의 글: 영어인데 한글이 남았는지(안 된 일), 글이 제 칸을 넘치는지(넘쳐도 괜찮은 자리가 있어 사람이 사진으로 확인)
    void CheckTexts()
    {
        foreach (TMP_Text t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text) || t.canvas == null || t.canvasRenderer.GetInheritedAlpha() < 0.05f) continue;
            string text = t.text.Replace("\n", " / ");
            if (text.Length > 70) text = text.Substring(0, 70) + "…";
            if (!Loc.Ko && t.text != Loc.Name(Lang.Ko) && HasHangul(t.text.Replace(Loc.Name(Lang.Ko), "")) && checkedTexts.Add("ko" + t.text)) Fail($"영어 화면에 한글: {t.name} \"{text}\"");
            Rect box = t.rectTransform.rect;
            if (box.width < 2f || box.height < 2f || t.textInfo == null || t.textInfo.characterCount == 0) continue;
            Bounds b = t.textBounds;
            float wide = Mathf.Max(box.xMin - b.min.x, b.max.x - box.xMax), tall = Mathf.Max(box.yMin - b.min.y, b.max.y - box.yMax);
            if ((wide > 4f || tall > 4f || t.isTextTruncated) && checkedTexts.Add("box" + t.name + t.text))
            {
                spillCount++;
                Write($"       [넘침] {t.name}: {(t.isTextTruncated ? "글이 잘림" : $"옆 {Mathf.Max(0f, wide):0}, 위아래 {Mathf.Max(0f, tall):0}")}  \"{text}\"");
            }
        }
    }

    static bool HasHangul(string s) { foreach (char c in s) if (c >= '가' && c <= '힣') return true; return false; }

    // 칸 안의 점을 평균 내어 줄임 (늘릴 때는 가장 가까운 점)
    static Color32[] Shrink(Color32[] src, int sw, int sh, int w, int h)
    {
        var dst = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            int y0 = y * sh / h, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / h);
            for (int x = 0; x < w; x++)
            {
                int x0 = x * sw / w, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / w), r = 0, g = 0, b = 0, n = 0;
                for (int v = y0; v < y1; v++)
                    for (int u = x0; u < x1; u++) { Color32 c = src[v * sw + u]; r += c.r; g += c.g; b += c.b; n++; }
                dst[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
            }
        }
        return dst;
    }

    void Sheet()
    {
        if (cells.Count == 0) return;
        int rows = (cells.Count + Columns - 1) / Columns, width = Columns * CellWidth + (Columns - 1) * Gap, height = rows * cellHeight + (rows - 1) * Gap;
        var sheet = new Texture2D(width, height, TextureFormat.RGBA32, false);
        sheet.SetPixels32(new Color32[width * height]);
        for (int i = 0; i < cells.Count; i++)
            sheet.SetPixels32(i % Columns * (CellWidth + Gap), (rows - 1 - i / Columns) * (cellHeight + Gap), CellWidth, cellHeight, cells[i]);
        sheet.Apply();
        sheetCount++;
        File.WriteAllBytes(Path.Combine(folder, $"sheet_{sheetCount:00}.jpg"), sheet.EncodeToJPG(88));
        Destroy(sheet);
        cells.Clear();
    }

    void OnGUI()
    {
        if (Store) return;                                          // 상점 사진에는 이름표가 찍히면 안 됨
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft };
            labelStyle.normal.textColor = Color.yellow;
        }
        labelStyle.fontSize = Mathf.Max(11, Screen.height / 40);
        var text = new GUIContent($" {shotCount + 1:000} {label} ");
        Vector2 size = labelStyle.CalcSize(text);
        GUI.Box(new Rect(4f, Screen.height - size.y - 4f, size.x, size.y), text, labelStyle);
    }

    // ---------------------------------------------------------------- 기록
    void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Log) return;
        bool warning = type == LogType.Warning;
        if (!warning) errorCount++;
        string key = type + message;
        logged.TryGetValue(key, out int times);
        logged[key] = times + 1;
        if (times > 0) return;
        Write($"  [{(warning ? "경고" : "오류")}] '{label}' 때: {message}" + (warning ? "" : "\n      " + stack.Trim().Replace("\n", "\n      ")));
    }

    void Fail(string what)
    {
        failCount++;
        Write("  [안 됨] " + what);
    }

    void Summary()
    {
        int minutes = Mathf.RoundToInt((Time.realtimeSinceStartup - startedAt) / 60f);
        var sb = new StringBuilder($"\n== 끝  사진 {shotCount}장, 큰 그림 {sheetCount}장, 안 된 일 {failCount}, 오류 {errorCount}, 넘침 {spillCount}  ({minutes}분)");
        foreach (KeyValuePair<string, int> l in logged) if (l.Value > 1) sb.Append($"\n  {l.Value}번 되풀이: {l.Key}");
        Write(sb.ToString());
    }

    static void Write(string line) => File.AppendAllText(Path.Combine(folder, "report.txt"), line + "\n");

    static string V(Vector3 p) => $"({p.x:0.0}, {p.y:0.0})";
}
#endif
