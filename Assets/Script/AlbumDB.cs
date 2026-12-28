using System.Collections.Generic;

// 계절 앨범의 사진 한 장
public class PhotoDef
{
    public string id;
    public Season season;
    public bool second;       // F-4b: 두 번째 해의 쪽 '한 해 더' (24장에는 안 셈)
    public string title;
    public string hint;       // 아직 못 찍었을 때 보여줄 힌트
    public string evt;        // 이 이벤트가 일어나면 찍힘 (Album.Report)
    public string arg;        // 이벤트 인자 (null이면 아무거나)
    public string sprite;     // Resources/PixelArt 기준 그림 경로
}

// 계절마다 6장, 총 24장. 그 계절이 됐거나 지나간 뒤에만 찍을 수 있습니다 (놓쳐도 나중에 찍을 수 있음).
public static class AlbumDB
{
    public static readonly List<PhotoDef> All = new List<PhotoDef>();
    public const int PerSeason = 6;

    static void Add(Season s, string id, string title, string hint, string evt, string arg, string sprite)
    {
        All.Add(new PhotoDef { id = id, season = s, title = title, hint = hint, evt = evt, arg = arg, sprite = sprite });
    }

    static string L(string en, string ko) => Loc.T(en, ko);

    // F-4b: 두 번째 해. 겨울에 네 장 (마지막은 막차)
    static void AddSecond(string id, string arg)
    {
        string n = id.Substring(2);
        All.Add(new PhotoDef { id = id, second = true, title = SecondWinterText.T("a_" + n), hint = SecondWinterText.T("ah_" + n), evt = "rite", arg = arg, sprite = "Photos/" + id });
    }
    public static int YearCount { get { int n = 0; foreach (PhotoDef p in All) if (!p.second) n++; return n; } }
    public static List<PhotoDef> Second => All.FindAll(p => p.second);

    static AlbumDB()
    {
        Build();
        Loc.Changed += () => { All.Clear(); Build(); };
    }

    static void Build()
    {
        // 겨울: 번아웃에서 첫 걸음
        Add(Season.Winter, "w_first_light", L("First Light", "첫 햇살"), L("Harvest your first Carrot.", "처음으로 당근을 거둬요."), "harvest", "Carrot", "Items/carrot");
        Add(Season.Winter, "w_warm_bowl", L("A Warm Bowl", "따뜻한 한 그릇"), L("Eat something you cooked.", "직접 만든 음식을 먹어요."), "eat_cooked", null, "Items/roasted_carrot");
        Add(Season.Winter, "w_early_night", L("Early Night", "일찍 잠들기"), L("Go to bed before midnight.", "자정 전에 잠자리에 들어요."), "sleep_early", null, "World/bed");
        Add(Season.Winter, "w_gray_friend", L("A Gray Friend", "잿빛 친구"), L("Meet a little dokkaebi fire.", "작은 도깨비불을 만나요."), "spirit_found", null, "Spirit/spirit_gray");
        Add(Season.Winter, "w_cold_water", L("Cold Water", "시원한 물"), L("Drink at the well.", "우물물을 마셔요."), "drink", null, "World/well_winter");
        Add(Season.Winter, "w_neighbor", L("Hello, Neighbor", "안녕하세요, 이웃님"), L("Talk to a villager.", "마을 사람과 이야기해요."), "villager_met", null, "Villagers/rosa_0");
        // 봄: 회복
        Add(Season.Spring, "s_strawberry", L("Strawberry Season", "딸기 철"), L("Harvest a Strawberry.", "딸기를 거둬요."), "harvest", "Strawberry", "Items/strawberry");
        Add(Season.Spring, "s_little_color", L("A Little Color", "조그만 빛깔"), L("Grant a villager's wish.", "마을 사람의 소원을 들어줘요."), "wish", null, "Villagers/mina_1");
        Add(Season.Spring, "s_rainy_day", L("Rainy Day", "비 오는 날"), L("Wake up to spring rain.", "봄비 소리에 잠을 깨요."), "rain_morning", null, "Tiles/tilled_wet");
        Add(Season.Spring, "s_first_catch", L("First Catch", "첫 손맛"), L("Catch a fish.", "물고기를 낚아요."), "fish", null, "Items/minnow");
        Add(Season.Spring, "s_sharing", L("Sharing", "나눔"), L("Share food with the village.", "마을과 음식을 나눠요."), "share", null, "World/donation_box");
        Add(Season.Spring, "s_growing_up", L("Growing Up", "쑥쑥"), L("The dokkaebi fire burns a little bigger.", "도깨비불이 조금 커져요."), "spirit_young", null, "Spirit/spirit_bloom_young");
        // 여름: 활력 (F-2c: 물건 대신 사람과 절기의 장면. 놓친 자리는 이웃이 사진을 나눠 줌 = Summer.SharedPhotos)
        Add(Season.Summer, "u_mail", L("The Red Motorbike", "빨간 오토바이"), L("Say hello to the new mail carrier.", "새 집배원과 인사해요."), "villager_met", "hangyeol", "Photos/u_mail");
        Add(Season.Summer, "u_dano", L("Sweet-Flag Water", "창포물"), L("Wash your hair under the zelkova on Dano.", "단옷날 정자나무 아래에서 머리를 감아요."), "rite", "dano", "Photos/u_dano");
        Add(Season.Summer, "u_pancake", L("Pancakes in the Rain", "비 오는 날 부침개"), L("Eat pancakes at the mill during the monsoon.", "장마 때 방앗간에서 부침개를 먹어요."), "rite", "pancake", "Photos/u_pancake");
        Add(Season.Summer, "u_rice", L("Standing Again", "다시 일어선 모"), L("Stand the fallen rice up after the rain.", "비가 갠 날 쓰러진 모를 세워요."), "rite", "rice_up", "Photos/u_rice");
        Add(Season.Summer, "u_bongsunga", L("Ten Red Fingernails", "봉숭아 물든 손톱"), L("Dye your nails with balsam in your own yard.", "우리 집 마당에서 봉숭아 물을 들여요."), "rite", "bongsunga", "Photos/u_bongsunga");
        Add(Season.Summer, "u_boknal", L("Feet in the Creek", "개울에 담근 발"), L("Rest by the creek on Boknal.", "복날 개울가에서 쉬어요."), "rite", "boknal", "Photos/u_boknal");
        // 가을: 거두고 나누고 묻어 둠 (F-3c: 사람과 절기의 장면. 놓친 자리는 Autumn.SharedPhotos)
        Add(Season.Autumn, "a_grave", L("The Grass on the Hill", "산소 가는 길"), L("Cut the grass on the back hill with the neighbors.", "이웃들과 뒷산 산소의 풀을 베어요."), "rite", "grave", "Photos/a_grave");
        Add(Season.Autumn, "a_moon", L("A Full Bench", "꽉 찬 평상"), L("Watch the Chuseok moon under the zelkova.", "추석 저녁 정자나무 아래에서 달을 봐요."), "rite", "moon", "Photos/a_moon");
        Add(Season.Autumn, "a_shower", L("Before the Rain", "소나기 오기 전에"), L("Bring in the village chilies before the shower.", "소나기가 오기 전에 마을 고추를 같이 걷어요."), "rite", "shower", "Photos/a_shower");
        Add(Season.Autumn, "a_rice", L("What We Planted", "우리가 심은 것"), L("Cut the rice in the big paddy.", "큰 논에서 벼를 베어요."), "rite", "rice_cut", "Photos/a_rice");
        Add(Season.Autumn, "a_tteok", L("Never an Empty Plate", "빈 접시는 없어요"), L("Take new-rice tteok to a neighbor.", "햅쌀 떡 한 접시를 이웃에게 가져가요."), "rite", "tteok", "Photos/a_tteok");
        Add(Season.Autumn, "a_gimjang", L("Red Gloves", "빨간 고무장갑"), L("Make kimjang kimchi in your own yard.", "우리 집 마당에서 김장을 해요."), "rite", "gimjang", "Photos/a_gimjang");
        AddSecond("y_snow", "snow2");
        AddSecond("y_dongji", "dongji2");
        AddSecond("y_moon", "moon2");
        AddSecond("y_bus", "bus2");
    }

    public static List<PhotoDef> ForSeason(Season s) => All.FindAll(p => p.season == s && !p.second);

    // 이벤트 → 새로 찍을 수 있는 사진들 (순수 로직: 테스트용)
    public static List<PhotoDef> Matches(string evt, string arg, Season current, ICollection<string> taken)
    {
        var result = new List<PhotoDef>();
        foreach (PhotoDef p in All)
        {
            if (p.evt != evt || p.season > current || taken.Contains(p.id)) continue;
            if (p.arg != null && p.arg != arg) continue;
            result.Add(p);
        }
        return result;
    }
}

// 게임 곳곳에서 Album.Report("harvest", "Carrot") 처럼 호출합니다.
public static class Album
{
    public static void Report(string evt, string arg = null)
    {
        DataManager data = DataManager.instance;
        if (data == null) return;
        StoryState story = data.story;
        Season current = Reached(story);

        foreach (PhotoDef p in AlbumDB.Matches(evt, arg, current, story.photos))
        {
            story.photos.Add(p.id);
            if (p.second)
            {
                HUD.Toast("<color=#ffd84a>" + Loc.T("New photo!", "새 사진!") + $"</color>  \"{p.title}\"  ({SecondWinterText.T("a_page")} {SecondCount(story)}/{AlbumDB.Second.Count})  [P] " + Loc.T("Album", "앨범"), 3.5f);
                continue;
            }
            int have = Count(story, p.season);
            HUD.Toast("<color=#ffd84a>" + Loc.T("New photo!", "새 사진!") + $"</color>  \"{p.title}\"  ({SeasonSystem.Name(p.season)} {have}/{AlbumDB.PerSeason})  [P] " + Loc.T("Album", "앨범"), 3.5f);

            if (have >= AlbumDB.PerSeason && story.Unlock("album_" + SeasonSystem.Key(p.season)))
            {
                data.AddGold(300);
                data.ChangeHeart(5f, null);
                HUD.Announce(Loc.T($"<size=40>{SeasonSystem.Name(p.season)} page complete!</size>\n\nEvery memory of this season is in color now.\n\n<color=#9dff9d>+300G  +5 Heart</color>",
                                   $"<size=40>{SeasonSystem.Name(p.season)} 쪽을 다 채웠어요!</size>\n\n이 계절의 추억이 모두 빛깔을 찾았어요.\n\n<color=#9dff9d>+300G  마음 +5</color>"), 5f);
            }
            if (Total(story) >= AlbumDB.YearCount && story.Unlock("album_all"))
            {
                HUD.Announce(Loc.T("<size=42>The whole album is in color</size>\n\nWinter, spring, summer and autumn.\nA year of your new life, one photo at a time.",
                                   "<size=42>앨범 전체가 빛깔을 찾았어요</size>\n\n겨울, 봄, 여름, 그리고 가을.\n새 삶의 한 해가 사진 한 장 한 장에 담겼어요."), 7f);
            }
        }
    }

    // 지금 앨범에 있는 사진만 셈 (예전 저장에는 바뀌기 전 여름 사진 id가 남아 있을 수 있음)
    public static int Total(StoryState story)
    {
        int n = 0;
        foreach (PhotoDef p in AlbumDB.All) if (!p.second && story.photos.Contains(p.id)) n++;
        return n;
    }

    public static int SecondCount(StoryState story)
    {
        int n = 0;
        foreach (PhotoDef p in AlbumDB.All) if (p.second && story.photos.Contains(p.id)) n++;
        return n;
    }

    // 지나온 계절의 사진은 겨울이 다시 와도 찍을 수 있음
    static Season Reached(StoryState story) => (Season)System.Math.Max(story.season, story.highestSeason);

    // F-2c: 놓친 자리의 사진을 이웃이 나눠 줌. 한 장이라도 들어왔으면 true
    public static bool Share(StoryState story, System.Collections.Generic.List<string> rites)
    {
        bool any = false;
        foreach (string rite in rites)
        {
            if (AlbumDB.Matches("rite", rite, Reached(story), story.photos).Count == 0) continue;
            Report("rite", rite);
            any = true;
        }
        return any;
    }

    public static int Count(StoryState story, Season s)
    {
        int n = 0;
        foreach (PhotoDef p in AlbumDB.All) if (p.season == s && !p.second && story.photos.Contains(p.id)) n++;
        return n;
    }
}
