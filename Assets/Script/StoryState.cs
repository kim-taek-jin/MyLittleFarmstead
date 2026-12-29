using System.Collections.Generic;

// 주민 한 명의 진행 상황
[System.Serializable]
public class VillagerProgress
{
    public string id;
    public int wishIndex;   // 넘긴 이야기 장 수 (= 색이 돌아온 단계, 0 = 회색). 옛 이름 그대로 (저장 호환)
    public bool met;        // 처음 인사를 나눴는지
    public int lastDay = Neighbors.NeverDay;   // 지난 장을 넘긴 날 (K-3)
    public bool invited;    // 품앗이 부탁을 들었는지
    public int chore;       // 품앗이를 몇 번 거들었는지
    public int saechamDay = -1;   // 마지막으로 새참을 같이 먹은 날
}

// 색을 먹는 정령의 상태
[System.Serializable]
public class SpiritState
{
    public bool found;
    public int xp;
    public int sun, earth, water, bloom;   // 먹인 색 기운
    public List<string> formsSeen = new List<string>();
}

// 이야기 진행 상태 (저장됨): 주민, 해금, 잡은 물고기, 이벤트 플래그
[System.Serializable]
public class StoryState
{
    public List<VillagerProgress> villagers = new List<VillagerProgress>();
    public List<string> unlocks = new List<string>();   // 레시피/상점/이벤트 플래그
    public List<ItemStack> fishCaught = new List<ItemStack>();

    // 마음의 계절 (0 겨울 ~ 3 가을)
    public int season = 0;
    public int seasonStartDay = 1;   // F-0: 지금 계절이 시작된 날 (SeasonPacing)
    public int highestSeason = 0;
    public List<string> photos = new List<string>();   // 계절 앨범에서 찍은 사진 id

    // 색을 먹는 정령
    public SpiritState spirit = new SpiritState();

    // 나눔 → 별의 언덕
    public RiteState rites = new RiteState();   // K-4: 동지, 정월대보름
    public SpringState spring = new SpringState();   // F-1: 논물, 모판, 삼짇날, 모내기
    public AutumnState autumn = new AutumnState();   // F-3a: 성묘 길, 송편, 추석, 벼 베기, 김장
    public SummerState summer = new SummerState();   // F-2a: 단오, 장마, 복날
    public SecondWinterState second = new SecondWinterState();   // F-4b: 두 번째 겨울
    public LastBusState bus = new LastBusState();   // 막차에서 내린 사람: 게임을 끝맺는 이야기
    public FirstDaysState first = new FirstDaysState();   // 첫 사흘: 밥상과 빈 그릇
    public StationeryState shop = new StationeryState();   // 문구점 외상 장부
    public SmallDaysState small = new SmallDaysState();   // 아무 날도 아닌 날: 오늘의 짧은 장면
    public EndingState ending = new EndingState();   // F-4a: 답장, 한 해가 두고 간 것, 집들이
    public int masilDay = -1;
    public int sikhyeDay = -1;                    // W-1: 복순 할머니 식혜를 받은 날 (하루 한 번)
    public int saechamCount, masilCount;          // 데모 끝 "올겨울의 나"에 (K-5)        // 마지막으로 마실 간 날 (하룻저녁에 한 집, K-3)
    public int kindness;
    public int donationDay = -1;     // 마지막으로 나눔을 한 날 (하루 첫 나눔 보너스용)
    public int shareDay = -1;        // 나눔 상자 점수를 받은 날
    public int sharedToday;          // 그날 나눔 상자로 받은 점수 (하루 상한 있음)

    public const int ShareCapPerDay = 5;

    // 오늘 나눔 상자로 더 받을 수 있는 점수
    public int ShareRoom(int day) => ShareCapPerDay - (shareDay == day ? sharedToday : 0);

    // 나눔 상자 점수 기록 (상한까지만). 실제로 받은 점수를 돌려줍니다.
    public int AddShare(int day, int points)
    {
        if (shareDay != day) { shareDay = day; sharedToday = 0; }
        int got = System.Math.Max(0, System.Math.Min(points, ShareCapPerDay - sharedToday));
        sharedToday += got;
        kindness += got;
        return got;
    }
    public int starsDay = -1;        // 별을 주운 날
    public int starsTonight;         // 그날 밤 주운 별 수
    public int starsTotal;
    public int benchDay = -1;        // 벤치에서 별을 본 날

    // 숲 (맵 3단계): 열림, 빈터 되살리기, 채집, 샘가 쉼터
    public ForestState forest = new ForestState();

    // 호수 (맵 4-1단계): 열림, 놓아주기로 맑히기, 채집, 벤치
    public LakeState lake = new LakeState();

    // 노을 언덕 (맵 4-2단계): 열림, 과수원 되살리기, 곶감, 전망대
    public HillState hill = new HillState();

    // 장 담그기 (K-2): 메주 걸이, 장독 셋, 아궁이 불
    public JangState jang = new JangState();

    public VillagerProgress Get(string id)
    {
        foreach (var v in villagers) if (v.id == id) return v;
        var progress = new VillagerProgress { id = id };
        villagers.Add(progress);
        return progress;
    }

    public bool IsUnlocked(string key) => !string.IsNullOrEmpty(key) && unlocks.Contains(key);

    public bool Unlock(string key)
    {
        if (string.IsNullOrEmpty(key) || unlocks.Contains(key)) return false;
        unlocks.Add(key);
        return true;
    }

    public void RecordFish(string fish)
    {
        foreach (var s in fishCaught)
        {
            if (s.itemName == fish) { s.count++; return; }
        }
        fishCaught.Add(new ItemStack(fish, 1));
    }

    public int FishCount(string fish)
    {
        foreach (var s in fishCaught) if (s.itemName == fish) return s.count;
        return 0;
    }

    public int RestoredVillagers
    {
        get
        {
            int n = 0;
            foreach (VillagerDef def in VillagerDB.All)
            {
                if (Neighbors.Counted(def) && Neighbors.Restored(def, Get(def.id))) n++;
            }
            return n;
        }
    }

    public bool AllVillagersRestored => RestoredVillagers >= Neighbors.CountedVillagers(VillagerDB.All);
}
