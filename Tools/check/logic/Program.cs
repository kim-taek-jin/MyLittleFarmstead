// 로직 테스트 — Unity 엔진 없이 도는 게임 코드(데이터, 규칙, 글)를 확인합니다.
//   dotnet run --project Tools/check/logic -- ko    (한국어로 한 번)
//   dotnet run --project Tools/check/logic -- en    (영어로 한 번)
// check.sh가 두 언어로 다 돌립니다. 한 언어에만 글이 빠졌거나, 영어 글에 한글이 섞인 것도 잡습니다.
// 주의: PlayerPrefs, Resources, Debug.Log처럼 엔진이 있어야 하는 것은 부르면 안 됩니다 (여기선 오류가 남).
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

static class Program
{
    static int fails, passes;
    static string lang;
    static string root;      // Assets
    static string scripts;   // Assets/Script

    static void Check(bool ok, string what)
    {
        if (ok) { passes++; return; }
        fails++;
        Console.WriteLine("  FAIL: " + what);
    }

    static void Section(string name, Action body)
    {
        try { body(); }
        catch (Exception e)
        {
            Exception inner = e is TargetInvocationException || e is TypeInitializationException ? e.InnerException ?? e : e;
            fails++;
            while (inner is TypeInitializationException && inner.InnerException != null) inner = inner.InnerException;
            Console.WriteLine($"  FAIL: [{name}] 예외 {inner.GetType().Name}: {inner.Message}");
            string at = (inner.StackTrace ?? "").Split('\n').FirstOrDefault() ?? "";
            Console.WriteLine("        " + at.Trim());
        }
    }

    static readonly Regex Hangul = new Regex("[가-힣]");
    static bool IsKo(string s) => s != null && Hangul.IsMatch(s);

    // 지금 언어에 맞는 글인지: 한국어면 한글이 있어야 하고, 영어면 한글이 없어야 함
    static void InLang(string s, string what)
    {
        if (string.IsNullOrEmpty(s)) { Check(false, what + ": 비어 있음"); return; }
        Check(lang == "ko" ? IsKo(s) : !IsKo(s), $"{what} ({lang}): \"{Short(s)}\"");
    }
    static string Short(string s) => s.Length > 50 ? s.Substring(0, 50) + "…" : s;

    // 객체 안의 모든 string / string[] 필드를 언어 검사 (null·빈 칸은 건너뜀)
    static void LangFields(object o, string what, params string[] skip)
    {
        if (o == null) return;
        foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (skip.Contains(f.Name)) continue;
            object v = f.GetValue(o);
            if (v is string s && s.Length > 0) InLang(s, $"{what}.{f.Name}");
            else if (v is string[] arr) for (int i = 0; i < arr.Length; i++) if (!string.IsNullOrEmpty(arr[i])) InLang(arr[i], $"{what}.{f.Name}[{i}]");
        }
    }

    static string KoName(string id) => Private<Dictionary<string, string>>(typeof(ItemNames), "Ko").GetValueOrDefault(id);
    static T Private<T>(Type t, string field) => (T)t.GetField(field, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);

    static int Main(string[] args)
    {
        lang = args.Length > 0 ? args[0] : "ko";
        string here = AppContext.BaseDirectory;
        DirectoryInfo d = new DirectoryInfo(here);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "Script"))) d = d.Parent;
        if (d == null) { Console.WriteLine("Assets/Script를 찾지 못했어요"); return 2; }
        root = Path.Combine(d.FullName, "Assets");
        scripts = Path.Combine(root, "Script");

        // Loc은 처음에 PlayerPrefs를 읽으므로(엔진 필요), 언어를 직접 넣어 둠
        typeof(Loc).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true);
        typeof(Loc).GetField("current", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, lang == "ko" ? global::Lang.Ko : global::Lang.En);

        Section("영어 복수", Plurals);
        Section("아이템", Items);
        Section("레시피·가게", RecipesAndShops);
        Section("주민", Villagers);
        Section("앨범", Album);
        Section("계절", Seasons);
        Section("장날", Market);
        Section("흥정", Haggling);
        Section("저장 옮기기", SaveMoving);
        Section("망가진 저장", BrokenSaves);
        Section("창 크기", WindowSizes);
        Section("봄", SpringTests);
        Section("여름", SummerTests);
        Section("여름 이웃", SummerFolk);
        Section("여름 살림", SummerYard);
        Section("가을 절기", AutumnTests);
        Section("가을 이웃", AutumnFolk);
        Section("가을 살림", AutumnYard);
        Section("엔딩과 집들이", EndingTests);
        Section("두 번째 겨울", SecondWinterTests);
        Section("막차", LastBusTests);
        Section("문구점", StationeryTests);
        Section("첫 사흘", FirstDaysTests);
        Section("절기", RiteTests);
        Section("소리 규칙", Sounds);
        Section("맵 파일", Maps);
        Section("마을 V-1", Village);
        Section("농장의 나무와 돌", FarmGathering);
        Section("아무 날도 아닌 날", SmallWinter);
        Section("아무 날도 아닌 날 (봄)", SmallSpring);
        Section("플레이 기록", PlayLogTest);
        Section("그림·소리 파일", AssetRefs);

        Evenings();
        LinearNight();
        Console.WriteLine(fails == 0 ? $"ALL PASSED ({lang}, {passes})" : $"{fails} FAILED ({lang}, {passes} passed)");
        return fails == 0 ? 0 : 1;
    }

    // ---------------------------------------------------------------- 저녁: 겨울과 가을은 일찍 어두워짐
    static void Evenings()
    {
        float Dark(float hour, int season) { NightCurve.Sample(NightCurve.Evening(hour, season), false, false, out _, out _, out _, out float a); return a; }
        Check(Dark(19f, 0) > 0.4f && Dark(19f, 2) < 0.35f, "겨울 저녁 7시는 어둡고 여름은 아직 어스름");
        Check(Dark(14f, 0) == 0f && Dark(12f, 3) == 0f, "낮은 어느 계절이나 밝음");
        for (int season = 0; season < 4; season++)
            for (float h = 13f; h < 25.9f; h += 0.1f)
                Check(Dark(h + 0.1f, season) >= Dark(h, season) - 0.02f, $"저녁은 점점 어두워짐 {season} {h:0.0}");
    }

    // 유니티의 Linear 색 공간에서 섞어도 그림판에서 정한 밤빛과 같은지
    static void LinearNight()
    {
        for (float h = 0f; h < 24f; h += 0.5f)
        {
            NightCurve.Sample(h, false, false, out float r, out float g, out float b, out float a);
            float r2 = r, g2 = g, b2 = b, a2 = a;
            NightCurve.ForLinear(ref r2, ref g2, ref b2, ref a2);
            foreach (float s in new[] { 0.3f, 0.5f, 0.8f })
                foreach (var (c, c2) in new[] { (r, r2), (g, g2), (b, b2) })
                {
                    double want = s * (1 - a) + c * a, got = Math.Pow(Math.Pow(s, 2.2) * (1 - a2) + Math.Pow(c2, 2.2) * a2, 1 / 2.2);
                    Check(Math.Abs(want - got) < 0.075, $"밤빛 {h}시 밝기 {s}: {want:0.00} / {got:0.00}");
                }
        }
    }

    // ---------------------------------------------------------------- 아이템, 작물
    static void Items()
    {
        List<string> order = Private<List<string>>(typeof(ItemDB), "order");
        Dictionary<string, string> ko = Private<Dictionary<string, string>>(typeof(ItemNames), "Ko");
        Dictionary<string, string> aliases = Private<Dictionary<string, string>>(typeof(ItemDB), "aliases");
        Check(order.Count > 30, "아이템이 등록되어 있음");
        Check(order.Distinct().Count() == order.Count, "아이템 이름이 겹치지 않음");
        foreach (string id in order)
        {
            ItemDef def = ItemDB.Get(id);
            Check(def != null && def.name == id, "ItemDB.Get: " + id);
            Check(ko.ContainsKey(id) && IsKo(ko[id]), "한국어 이름: " + id);
            if (def == null) continue;
            Check(def.sellPrice >= 0, "값이 0 이상: " + id);
            if (def.category == ItemCategory.Tool) Check(!ItemDB.CanSell(id), "도구는 팔 수 없음: " + id);
            if (def.category == ItemCategory.Seed && !string.IsNullOrEmpty(def.cropId))   // 도토리처럼 밭이 아닌 곳에 심는 씨앗은 cropId 없음
            {
                CropDef crop = CropDB.Get(def.cropId);
                Check(crop != null && crop.seedItem == id, "씨앗 → 작물: " + id);
            }
            if (!string.IsNullOrEmpty(def.iconFallback)) Check(ItemDB.Exists(def.iconFallback), "대신 쓸 아이콘이 있음: " + id + " → " + def.iconFallback);
            Check(ItemNames.Display(id) == (lang == "ko" ? ko.GetValueOrDefault(id, id) : id), "보이는 이름: " + id);
        }
        foreach (var a in aliases) Check(ItemDB.Exists(a.Value) && ItemDB.Normalize(a.Key) == a.Value, "옛 이름 → 지금 이름: " + a.Key);
        foreach (CropDef c in CropDB.All)
        {
            Check(ItemDB.IsSeed(c.seedItem), "작물의 씨앗: " + c.id);
            Check(ItemDB.Exists(c.harvestItem), "작물의 수확물: " + c.id);
            Check(c.daysToMature > 0 && c.harvestAmount > 0 && c.regrowDays >= 0, "작물 일수·수량: " + c.id);
            Check(CropDB.FromSeed(c.seedItem) == c, "씨앗으로 작물 찾기: " + c.id);
        }
        Check(ItemNames.Josa("당근", "을", "를") == "을" && ItemNames.Josa("감자", "을", "를") == "를" && ItemNames.Josa("Apple", "을", "를") == "을", "조사 받침");
        // 정령 먹이
        Dictionary<string, int[]> food = Private<Dictionary<string, int[]>>(typeof(SpiritDB), "food");
        foreach (var f in food) Check(ItemDB.Exists(f.Key) && f.Value.Length == 4, "정령 먹이: " + f.Key);
        // 물 (W-1)
        foreach (string w in new[] { WaterRules.BottledTea, WaterRules.HomemadeTea }) Check(ItemDB.IsEdible(w), "마실 것: " + w);
        Check(ItemDB.Exists(WaterRules.RoastedBarley), "보리차 재료: " + WaterRules.RoastedBarley);
    }

    // ---------------------------------------------------------------- 레시피, 가게 목록 (코드에서 이름을 읽어 확인)
    static void RecipesAndShops()
    {
        string craft = File.ReadAllText(Path.Combine(scripts, "Craftingmanager.cs"));
        int recipes = 0;
        foreach (Match m in Regex.Matches(craft, @"Make\(""([^""]+)"",\s*\d+,\s*""([^""]*)""((?:,\s*new ItemInfo\(""[^""]+"",\s*[^)]+\))*)\)"))
        {
            recipes++;
            Check(ItemDB.Exists(m.Groups[1].Value), "레시피 결과: " + m.Groups[1].Value);
            string station = m.Groups[2].Value;   // 아이템(모닥불) 또는 집의 붙박이(아궁이). 어느 쪽이든 한국어 이름은 있어야 함
            if (station.Length > 0) Check((ItemDB.Exists(station) || station == "Agungi") && IsKo(KoName(station)), "레시피 도구: " + station);
            foreach (Match i in Regex.Matches(m.Groups[3].Value, @"new ItemInfo\(""([^""]+)"""))
                Check(ItemDB.Exists(i.Groups[1].Value), $"레시피 재료: {m.Groups[1].Value} ← {i.Groups[1].Value}");
        }
        Check(recipes >= 10, $"레시피를 읽음 ({recipes})");
        string shop = File.ReadAllText(Path.Combine(scripts, "Shop.cs"));
        foreach (Match m in Regex.Matches(shop, @"itemName = ""([^""]+)"""))
            Check(ItemDB.Exists(m.Groups[1].Value), "가게 물건: " + m.Groups[1].Value);
        foreach (ItemStack s in MarketState.FairStock) Check(ItemDB.Exists(s.itemName) && s.count > 0, "장날 물건: " + s.itemName);
        foreach (var u in VillagerDB.ShopUnlocks) Check(ItemDB.Exists(u.Value.itemName) && u.Value.price > 0, "해금되는 가게 물건: " + u.Value.itemName);
    }

    // ---------------------------------------------------------------- 흥정 (모든 길을 다 가 봄)
    // F-5a: 회사 이름이 바뀐 뒤 처음 켤 때 예전 저장을 복사해 옴
    static void SaveMoving()
    {
        string root = Path.Combine(Path.GetTempPath(), "mlf_" + Guid.NewGuid().ToString("N"));
        string old = Path.Combine(root, "DefaultCompany", "Game"), now = Path.Combine(root, "New", "Game");
        string S(string dir, string f = "save.json") => File.Exists(Path.Combine(dir, f)) ? File.ReadAllText(Path.Combine(dir, f)) : null;
        try
        {
            Check(!SaveMove.Adopt(old, now), "예전 폴더가 없으면 아무 일 없음");
            Directory.CreateDirectory(old); Directory.CreateDirectory(now);
            Check(!SaveMove.Adopt(old, now) && Directory.GetFiles(now).Length == 0, "예전 저장이 없으면 아무 일 없음");
            File.WriteAllText(Path.Combine(old, "save.json"), "A"); File.WriteAllText(Path.Combine(old, "save.json.bak"), "B");
            Check(SaveMove.Adopt(old, now) && S(now) == "A" && S(now, "save.json.bak") == "B" && S(old) == "A", "저장과 백업을 복사하고 예전 것은 남김");
            File.Delete(Path.Combine(now, "save.json")); File.Delete(Path.Combine(now, "save.json.bak"));
            Check(!SaveMove.Adopt(old, now) && S(now) == null, "새로 시작해서 지운 저장은 되살아나지 않음");
            Directory.Delete(now, true); Directory.CreateDirectory(now);
            File.WriteAllText(Path.Combine(now, "save.json"), "NEW");
            Check(!SaveMove.Adopt(old, now) && S(now) == "NEW" && S(now, "save.json.bak") == null, "새 폴더의 저장은 덮어쓰지 않음");
            File.Delete(Path.Combine(now, "save.json"));
            Check(!SaveMove.Adopt(old, now) && S(now) == null, "그 저장을 지워도 예전 것이 끼어들지 않음");
            Check(!SaveMove.Adopt(old, old) && S(old) == "A", "이름이 그대로면 아무 일 없음");
            // 게임 이름을 달집으로 바꾼 뒤: 가장 최근 이름의 저장을 가져오고, 한 번만
            string moon = Path.Combine(root, "MyLittleFarmstead", "Moonhouse"), late = Path.Combine(root, "MyLittleFarmstead", "My Little Farmstead"), early = Path.Combine(root, "DefaultCompany", "My Little Farmstead");
            Directory.CreateDirectory(early); File.WriteAllText(Path.Combine(early, "save.json"), "EARLY");
            Directory.CreateDirectory(late); File.WriteAllText(Path.Combine(late, "save.json"), "LATE");
            Check(SaveMove.AdoptNewest(root, moon) == late && S(moon) == "LATE" && S(late) == "LATE", "이름을 바꿔도 가장 최근 저장을 이어 함");
            File.Delete(Path.Combine(moon, "save.json"));
            Check(SaveMove.AdoptNewest(root, moon) == null && S(moon) == null, "바꾼 뒤 새로 시작해도 더 예전 저장이 끼어들지 않음");
            Directory.Delete(moon, true); Directory.Delete(late, true);
            Check(SaveMove.AdoptNewest(root, moon) == early && S(moon) == "EARLY", "아주 예전 폴더만 있어도 이어 함");
        }
        finally { Directory.Delete(root, true); }
    }

    static void BrokenSaves()
    {
        string dir = Path.Combine(Path.GetTempPath(), "mlf_" + Guid.NewGuid().ToString("N")), save = Path.Combine(dir, "save.json"), bak = save + ".bak";
        Directory.CreateDirectory(dir);
        var now = new DateTime(2027, 1, 15, 9, 30, 0);
        string Parse(string t) => t.StartsWith("{") && t.EndsWith("}") ? t : throw new ArgumentException("잘림");
        SaveHealth Load(out string d) => SaveFiles.Load(save, Parse, now, out d);
        string[] Kept() => Directory.GetFiles(dir, "*.broken-*").Select(File.ReadAllText).OrderBy(t => t).ToArray();
        try
        {
            Check(Load(out string d) == SaveHealth.None && d == null, "저장이 없음");
            SaveFiles.Write(save, "{1}", false, now); SaveFiles.Write(save, "{2}", false, now);
            Check(Load(out d) == SaveHealth.Good && d == "{2}" && File.ReadAllText(bak) == "{1}" && !File.Exists(save + ".tmp"), "멀쩡한 저장과 하나 전 저장");
            File.WriteAllText(save, "{2");
            Check(Load(out d) == SaveHealth.Backup && d == "{1}" && Kept().SequenceEqual(new[] { "{2" }) && SaveFiles.Exists(save), "잘린 저장은 치워 두고 하나 전으로");
            SaveFiles.Write(save, "{3}", false, now);
            Check(File.ReadAllText(bak) == "{1}" && Load(out d) == SaveHealth.Good && d == "{3}", "그 뒤의 저장이 멀쩡한 백업을 덮어쓰지 않음");
            File.WriteAllText(save, "\0\0\0"); File.WriteAllText(bak, "");
            Check(Load(out d) == SaveHealth.Broken && d == null && !SaveFiles.Exists(save) && Kept().Length == 3, "둘 다 망가지면 둘 다 남기고 저장 없음으로");
            Check(File.Exists(save + ".broken-20270115-0930") && File.Exists(save + ".broken-20270115-0930-2"), "같은 때에 또 망가져도 앞의 것을 지우지 않음");
            File.WriteAllText(save, "X");
            SaveFiles.Write(save, "{4}", true, now);
            Check(Load(out d) == SaveHealth.Good && d == "{4}" && !File.Exists(bak) && Kept().Contains("X"), "못 치웠던 파일은 저장하기 전에 치움");
            string gone = Path.Combine(dir, "없는 폴더", "save.json"); bool threw = false;
            try { SaveFiles.Write(gone, "{}", false, now); } catch (IOException) { threw = true; }
            Check(threw, "쓰지 못하면 조용히 넘어가지 않음");
        }
        finally { Directory.Delete(dir, true); }
    }

    static void WindowSizes()
    {
        Check(WindowSize.Fits(1920, 1080).SequenceEqual(new[] { (1280, 720), (1600, 900) }), "모니터보다 작은 창만");
        Check(WindowSize.Fits(3840, 2160).Count == 4 && WindowSize.Fits(1366, 768).Count == 1, "큰 모니터와 작은 노트북");
        Check(WindowSize.Fits(1280, 720).SequenceEqual(new[] { (960, 540) }), "아주 작은 화면에도 하나는");
        var l = WindowSize.Fits(2560, 1440);
        Check(l.Count == 3 && WindowSize.Nearest(l, 1650) == 2 && WindowSize.Nearest(l, 5000) == 3, "끌어서 바꾼 창은 가까운 것으로");
        Check(WindowSize.Step(0, -1, 3) == 3 && WindowSize.Step(3, 1, 3) == 0 && WindowSize.Step(1, 1, 3) == 2, "끝에서 돌아옴");
    }

    static void Haggling()
    {
        Check(HaggleTalk.DayFor(3) == HaggleDay.Tired && Enumerable.Range(0, 8).Select(i => HaggleTalk.DayFor(3 + i * 5)).Distinct().Count() == 4, "장날마다 사정이 다름");
        for (int i = 0; i < 16; i++) Check(HaggleTalk.DayFor(3 + i * 5) != HaggleTalk.DayFor(8 + i * 5), "같은 사정이 잇달아 오지 않음");
        var openings = new HashSet<string>();
        foreach (HaggleDay day in Enum.GetValues(typeof(HaggleDay)))
        {
            openings.Add(HaggleTalk.Opening(day));
            int best = 0, bestNoFood = 0, bestAsk = 0, broken = 0, paths = 0;
            Walk(day, new List<HaggleMove>());
            Check(best >= 40 && bestNoFood >= 30, $"{day}: 잘 들으면 +{best}% (음식 없이 +{bestNoFood}%)");
            Check(best > bestAsk, $"{day}: 조르기만 해서는 가장 좋은 값이 안 나옴 ({bestAsk} < {best})");
            Check(broken > 0, $"{day}: 틀어질 수도 있음");
            Console.WriteLine($"  흥정 {day}: 최고 {best}, 음식 없이 {bestNoFood}, 조르기만 {bestAsk}, 길 {paths} 가운데 {broken} 깨짐");

            void Walk(HaggleDay d, List<HaggleMove> path)
            {
                var t = new HaggleTalk(d);
                foreach (HaggleMove m in path) { Check(t.Can(m), "할 수 있는 말만"); t.Play(m); }
                Check(LangOk(t.Line), $"{d} 대사: {t.Line}");
                Check(t.Line.Split('\n').Length <= 2, "대사는 두 줄까지");
                if (t.Over)
                {
                    paths++;
                    int got = (int)Math.Round(t.Bonus * 100f);
                    Check(got == 0 ? !t.Agreed : got >= 10 && got <= 50, "덤은 10~50, 깨지면 0");
                    if (!t.Agreed) broken++;
                    best = Math.Max(best, got);
                    if (!path.Contains(HaggleMove.Taste)) bestNoFood = Math.Max(bestNoFood, got);
                    if (path.All(m => m == HaggleMove.Ask || m == HaggleMove.Deal)) bestAsk = Math.Max(bestAsk, got);
                    return;
                }
                Check(path.Count < HaggleTalk.Turns, "네 마디 안에 끝남");
                foreach (HaggleMove m in Enum.GetValues(typeof(HaggleMove))) if (t.Can(m)) { path.Add(m); Walk(d, path); path.RemoveAt(path.Count - 1); }
            }
        }
        Check(openings.Count == 4, "첫마디로 사정을 알 수 있음");
    }

    static void Plurals()
    {
        Check(Loc.Plural("in 1 day(s).") == "in 1 day." && Loc.Plural("in 3 day(s).") == "in 3 days." && Loc.Plural("0 bag(s)") == "0 bags", "하나와 여럿");
        Check(Loc.Plural("1 meal(s) and 12 evening(s)") == "1 meal and 12 evenings", "한 문장에 둘");
        Check(Loc.Plural("<size=40>1 more sunny day(s)</size>") == "<size=40>1 more sunny day</size>" && Loc.Plural("<color=#ff8fb1>5</color> crop(s)") == "<color=#ff8fb1>5</color> crops", "태그 안의 수는 안 봄");
        Check(Loc.Plural("no number") == "no number" && Loc.Plural(null) == null, "그대로");
    }

    static bool LangOk(string s) => !string.IsNullOrEmpty(s) && s.Any(c => c >= '가' && c <= '힣') == (Loc.Current == Lang.Ko);

    // ---------------------------------------------------------------- 주민 (대사, 장, 보상)
    static void Villagers()
    {
        Check(VillagerDB.All.Count >= 5, "주민이 있음");
        Check(VillagerDB.All.Select(v => v.id).Distinct().Count() == VillagerDB.All.Count, "주민 id가 겹치지 않음");
        foreach (VillagerDef v in VillagerDB.All)
        {
            Check(VillagerDB.Get(v.id) == v, "VillagerDB.Get: " + v.id);
            LangFields(v, "주민 " + v.id, "id", "scene", "eveningScene");
            if (v.chapters == null) continue;
            for (int i = 0; i < v.chapters.Length; i++)
            {
                ChapterDef c = v.chapters[i];
                string w = $"주민 {v.id} 장 {i}";
                LangFields(c, w, "spot", "needItem", "unlock", "favor", "guests");
                if (!string.IsNullOrEmpty(c.needItem)) Check(ItemDB.Exists(c.needItem), w + " 새참 음식: " + c.needItem);
                foreach (ItemStack r in c.rewardItems ?? new ItemStack[0]) Check(ItemDB.Exists(r.itemName) && r.count > 0, w + " 보상: " + r.itemName);
                if (c.kind == ChapterKind.Pumasi) Check(c.steps != null && c.steps.Length > 0 && !string.IsNullOrEmpty(c.spot), w + " 품앗이 자리와 순서");
                if (i > 0) Check(c.season >= v.chapters[i - 1].season, w + " 계절 순서");
            }
        }
        // 이야기 한 장씩 넘기기 (첫 주민)
        VillagerDef first = VillagerDB.All.First(v => v.chapters != null && v.chapters.Length > 0);
        var p = new VillagerProgress();
        Neighbors.Meet(p);
        Check(p.met && Neighbors.Next(first, p) == first.chapters[0], "처음 만나면 첫 장");
        Neighbors.Complete(p, 3);
        Check(p.wishIndex == 1, "장을 마치면 다음 장으로");
        Check(Neighbors.IsDay(10) && !Neighbors.IsDay(20) && Neighbors.IsEvening(Neighbors.EveningStart), "낮과 저녁");
    }

    // ---------------------------------------------------------------- 앨범 (AlbumDB는 HUD·DataManager를 불러서, 코드 글을 읽어 확인)
    static void Album()
    {
        string src = File.ReadAllText(Path.Combine(scripts, "AlbumDB.cs"));
        var ids = new List<string>();
        foreach (Match m in Regex.Matches(src, @"Add\(Season\.\w+, ""([^""]+)"", L\(""([^""]*)"", ""([^""]*)""\), L\(""([^""]*)"", ""([^""]*)""\), [^\n]*?""([^""]+)""\);"))
        {
            string id = m.Groups[1].Value;
            ids.Add(id);
            Check(!IsKo(m.Groups[2].Value) && IsKo(m.Groups[3].Value) && !IsKo(m.Groups[4].Value) && IsKo(m.Groups[5].Value), "사진 제목·힌트 두 언어: " + id);
            Check(File.Exists(Path.Combine(root, "Resources", "PixelArt", m.Groups[6].Value + ".png")), "사진 그림 파일: " + m.Groups[6].Value);
        }
        Check(ids.Count >= 10, $"사진을 읽음 ({ids.Count})");
        Check(ids.Distinct().Count() == ids.Count, "사진 id가 겹치지 않음");
    }

    // ---------------------------------------------------------------- 계절 (마음과 날)
    static void Seasons()
    {
        Check(SeasonSystem.Thresholds.SequenceEqual(SeasonPacing.Start), "계절 문턱 = 계절 띠의 시작");
        for (int s = 0; s < 4; s++)
        {
            Season season = (Season)s;
            Check(SeasonSystem.ForHeart(SeasonPacing.Start[s]) == season, "마음 문턱에서 계절: " + season);
            Check(SeasonPacing.Bottom(season) < SeasonPacing.Top(season), "계절 띠: " + season);
            InLang(SeasonSystem.Name(season), "계절 이름 " + season);
            InLang(SeasonSystem.Arrival(season), "계절이 오는 글 " + season);
            Check(SeasonSystem.BaseRainChance(season) >= 0 && SeasonSystem.BaseRainChance(season) <= 1, "비 확률: " + season);
        }
        Check(SeasonSystem.Evaluate(100f, Season.Winter, Season.Spring) <= Season.Spring, "계절은 한도를 넘지 않음");
        float prev = -1f; bool mono = true;
        for (float h = 0; h <= 100; h += 1) { float c = SeasonPacing.Color01(h); if (c < prev - 1e-5f) mono = false; prev = c; }
        Check(mono, "마음이 오르면 색도 오름 (거꾸로 가지 않음)");
    }

    // ---------------------------------------------------------------- 오일장
    static void Market()
    {
        for (int day = 1; day < 40; day++)
        {
            int until = MarketState.DaysUntilMarket(day);
            Check(until >= 0 && until < MarketState.MarketCycle && MarketState.IsMarketDay(day + until), "다음 장날: " + day);
            for (int k = 0; k < until; k++) Check(!MarketState.IsMarketDay(day + k), $"그 사이엔 장이 없음: {day}+{k}");
        }
        Check(MarketState.IsMarketDay(3) && MarketState.IsMarketDay(8) && !MarketState.IsMarketDay(5), "3일, 8일이 장날");
    }

    // ---------------------------------------------------------------- 봄 (F-1): 논물, 모판, 삼짇날, 모내기
    static void SummerTests()
    {
        var st = new StoryState { season = Summer.Season, seasonStartDay = 40 };
        SummerState su = st.summer;
        int D(int d) => Summer.DateOf(st, d);
        string[] ids = { "rosa", "theo", "mina", "myeong", "mayor" };
        Check(Summer.IsSummer(st) && Summer.Day(st, 40) == 1 && D(1) == 40, "여름 첫날");
        // 날씨
        for (int d = 1; d <= 20; d++)
        {
            bool? r = Summer.ForcedRain(st, D(d));
            bool monsoon = d >= 8 && d <= 12, rite = d == 5 || d == 13 || d == 15 || d == 18;
            Check(r == (monsoon ? true : rite ? false : (bool?)null), $"여름 {d}일째 날씨");
        }
        Check(Summer.ForcedRain(new StoryState { season = 1, seasonStartDay = 40 }, D(9)) == null, "봄에는 장마가 없음");
        // 이웃을 만나기 전엔 자리를 비우지 않음
        Check(!Summer.Away(st, "theo", D(5), 12) && Summer.Guest(st, D(8)) == null, "못 만난 이웃은 절기 자리에 없음");
        foreach (string id in ids) st.Get(id).met = true;
        // 창포, 단오
        Check(!Summer.CanCutChangpo(st, D(2)) && Summer.CanCutChangpo(st, D(3)) && Summer.CanCutChangpo(st, D(5)) && !Summer.CanCutChangpo(st, D(6)), "창포는 3~5일째");
        Check(Summer.DanoNow(st, D(5), 10) && !Summer.DanoNow(st, D(5), 16) && !Summer.DanoNow(st, D(4), 12), "단오 시간");
        Check(Summer.Away(st, "rosa", D(5), 12) && !Summer.Away(st, "rosa", D(5), 17), "단오 때 이웃은 정자나무 아래");
        Summer.FinishDano(su, "hurry");
        Check(!Summer.DanoNow(st, D(5), 12) && su.washed == "hurry" && !Summer.Away(st, "rosa", D(5), 12), "단오는 한 번, 끝나면 이웃은 제자리로");
        // 장마
        Check(!Summer.CanSitEaves(st, D(9), false) && Summer.CanSitEaves(st, D(9), true), "처마 밑은 비 오는 날만");
        su.eavesDay = D(9); Check(!Summer.CanSitEaves(st, D(9), true) && Summer.CanSitEaves(st, D(10), true), "처마 밑은 하루 한 번");
        var guests = new HashSet<string>();
        for (int d = 8; d <= 12; d++)
        {
            string g = Summer.Guest(st, D(d));
            if (g != null) { guests.Add(g); Check(Summer.Away(st, g, D(d), 13) && !Summer.Away(st, g, D(d), 19), "부침개 먹는 이웃은 방앗간에: " + g); }
            InLang(Summer.PancakeLine(g), "부침개 " + d); InLang(Summer.EavesLine(D(d)), "처마 밑 " + d);
            Check(Summer.CanEatPancake(st, D(d), 12) && !Summer.CanEatPancake(st, D(d), 18), "부침개 시간 " + d);
            Summer.EatPancake(su, D(d)); Check(!Summer.CanEatPancake(st, D(d), 13) && Summer.PancakeOpen(st, D(d), 13), "부침개는 하루 한 번 " + d);
        }
        Check(guests.Count == 4 && !guests.Contains("rosa") && su.pancakes == 5, "장마 동안 이웃 넷이 한 번씩");
        // 모 세우기
        Check(!Summer.RiceNow(st, D(12), 9) && Summer.RiceNow(st, D(13), 9) && !Summer.RiceNow(st, D(14), 9), "모 세우기는 갠 날 하루");
        int n = 1; while (!Summer.Raise(su) && n < 50) n++;
        Check(n == Summer.RiceSteps && !Summer.RiceNow(st, D(13), 9) && !Summer.Raise(su), "모 세우기 횟수");
        Check(Summer.Morning(st, D(14)) == null, "다 세웠으면 쪽지 없음");
        // 복날과 계절
        Check(Summer.BoknalNow(st, D(18), 11) && !Summer.BoknalNow(st, D(18), 17) && !Summer.BoknalNow(st, D(17), 12), "복날 시간");
        Check(SeasonPacing.Next(Season.Summer, st, D(18), Season.Autumn) == Season.Summer, "복날 전에는 여름");
        InLang(SeasonPacing.NextText(Season.Summer, st, D(3)), "일지: 다음 계절");
        Summer.FinishBoknal(su, true);
        Check(SeasonPacing.Next(Season.Summer, st, D(19), Season.Autumn) == Season.Autumn, "복날이 지나면 가을");
        // 아무것도 안 해도 가을은 옴
        var idle = new StoryState { season = Summer.Season, seasonStartDay = 40 };
        for (int d = 2; d <= 18; d++) { string line = Summer.Morning(idle, D(d)); Check((line != null) == (d == 14 || d == 16), "놓친 일의 쪽지 " + d); if (line != null) InLang(line, "쪽지"); Check(SeasonPacing.Next(Season.Summer, idle, D(d), Season.Autumn) == Season.Summer, "아직 여름 " + d); }
        InLang(Summer.Morning(idle, D(19)), "복날 쪽지");
        Check(idle.summer.boknalMissed && idle.summer.riceMissed && SeasonPacing.Next(Season.Summer, idle, D(19), Season.Autumn) == Season.Autumn, "복날을 놓쳐도 가을이 옴");
        // 방송과 글
        var fresh = new StoryState { season = Summer.Season, seasonStartDay = 40 };
        foreach (int d in new[] { 2, 3, 4, 5, 7, 8, 13, 14, 15, 16, 17, 18 }) InLang(Summer.Broadcast(fresh, D(d)), "여름 방송 " + d);
        Check(Summer.Broadcast(fresh, D(10)) == null, "할 말 없는 날");
        foreach (string w in Summer.WashIds) { InLang(Summer.WashText(w), "씻어 보낼 것 " + w); InLang(Summer.RestLine(w), "복날 말 " + w); }
        InLang(Summer.RestLine(null), "복날 말 (단오를 놓침)");
        // 소리
        Check(SoundRules.RainVolume(true, false, true) > SoundRules.RainVolume(false, true, true) && SoundRules.RainVolume(true, false, false) == 0f, "빗소리");
        Check(SoundRules.CicadaVolume(true, false, true, false, 13f) > 0f && SoundRules.CicadaVolume(true, false, true, true, 13f) == 0f && SoundRules.CicadaVolume(true, false, false, false, 13f) == 0f && SoundRules.CicadaVolume(true, false, true, false, 21f) == 0f, "매미: 장마 뒤 맑은 낮에만");
        foreach (string a in new[] { "amb_rain", "amb_cicada" }) Check(File.Exists($"{root}/Resources/Audio/Ambience/{a}.ogg"), "소리 파일 " + a);
    }

    // ---------------------------------------------------------------- F-2b: 여름 이웃 (한결, 여름 이야기, 저수지)
    static void SummerFolk()
    {
        Season now0 = Neighbors.SeasonNow, cap0 = Neighbors.Cap;
        Neighbors.SeasonNow = Season.Summer; Neighbors.Cap = Season.Autumn;
        var st = new StoryState { season = 1, highestSeason = 1 };
        VillagerDef post = VillagerDB.Get("hangyeol");
        Check(!Neighbors.Here(post, st) && Neighbors.Here(VillagerDB.Get("rosa"), st), "한결은 봄에는 없음");
        st.season = st.highestSeason = 2;
        Check(Neighbors.Here(post, st), "한결은 여름부터");
        Check(Neighbors.InScene(post, "Market", 10) && !Neighbors.InScene(post, "Farm", 10) && Neighbors.InScene(post, "Farm", 19) && !Neighbors.InScene(post, "Market", 19), "한결: 낮엔 마을, 저녁엔 저수지");
        Check(!Neighbors.InScene(post, "Market", 23) && !Neighbors.InScene(post, "Farm", 23) && Neighbors.InScene(VillagerDB.Get("rosa"), "Market", 23), "밤엔 읍내로");
        Neighbors.Cap = Season.Winter; Check(!Neighbors.Counted(post), "체험판에서는 세지 않음"); Neighbors.Cap = Season.Autumn;
        foreach (VillagerDef v in VillagerDB.All)
        {
            var sum = v.chapters.Where(c => c.season == Season.Summer).ToArray();
            Check(sum.Length == (v == post ? 3 : 2), "여름 장 수: " + v.id);
            Check(sum.Last().kind == ChapterKind.Masil, "여름 마지막 장은 마실: " + v.id);
            foreach (ChapterDef c in sum) if (c.kind == ChapterKind.Pumasi)
            {
                InLang(string.Join(" ", VillageBroadcast.Lines(new MorningNews { day = 6, before = Season.Summer, after = Season.Summer, helpWanted = c.spot }).Skip(1).Take(1)), "일손 방송 " + c.spot);
                Check(VillageBroadcast.Lines(new MorningNews { day = 6, before = Season.Summer, after = Season.Summer, helpWanted = c.spot }).Count > 2, "일손 방송이 있음 " + c.spot);
                foreach (string suffix in new[] { "", "_on" }) Check(File.Exists($"{root}/Resources/PixelArt/World/chore_{c.spot}{suffix}.png"), "품앗이 그림 " + c.spot + suffix);
            }
            // 여름을 처음부터 끝까지: 이틀 간격으로 열여덟 날 안에 다 넘길 수 있음
            var p = new VillagerProgress { id = v.id };
            Neighbors.Meet(p); p.wishIndex = v.chapters.Count(c => c.season < Season.Summer); p.lastDay = 39;
            int day = 40;
            while (Neighbors.Next(v, p).season == Season.Summer && day < 58)
            {
                ChapterDef c = Neighbors.Next(v, p);
                if (Neighbors.Ready(v, p, day))
                {
                    if (Neighbors.NeedsInvite(c.kind)) { Check(!Neighbors.CanChoreAt(v, p, day, 10, c.spot) && !Neighbors.CanReleaseWith(v, p, day, 10), "부탁을 듣기 전엔 안 됨"); p.invited = true; }
                    if (c.kind == ChapterKind.Pumasi)
                    {
                        Check(Neighbors.CanChoreAt(v, p, day, 10, c.spot) && !Neighbors.CanChoreAt(v, p, day, 20, c.spot), "품앗이는 낮에 " + c.spot);
                        Check(Neighbors.WaitingSomewhere(v, p, day, 10) == Neighbors.MeetThere.Contains(c.spot) && !Neighbors.WaitingSomewhere(v, p, day, 20), "자리에서 기다림 " + c.spot);
                        while (!Neighbors.ChoreStep(v, p, day, c.spot, out _)) { }
                    }
                    if (c.kind == ChapterKind.Release) Check(Neighbors.CanReleaseWith(v, p, day, 10) && !Neighbors.CanReleaseWith(v, p, day, 20), "놓아주기는 낮에");
                    Neighbors.Complete(p, day);
                    Check(!p.invited && p.chore == 0, "장을 넘기면 부탁이 비워짐");
                }
                day++;
            }
            Check(Neighbors.Next(v, p)?.season == Season.Autumn && Neighbors.WaitingForSeason(v, p), "여름 안에 여름 이야기를 다 넘김: " + v.id);
            for (int i = 0; i < 4; i++) Check(File.Exists($"{root}/Resources/PixelArt/Villagers/{v.id}_{i}.png") && File.Exists($"{root}/Resources/PixelArt/Villagers/{v.id}_sit_{i}.png"), $"주민 그림 {v.id} {i}");
        }
        var lake = new LakeState();
        Check(lake.Release(0, LakeState.SluiceFlow, out bool clear).Count == 1 && !clear && lake.released == 0, "수문을 열면 한 구역이 맑아짐");
        foreach (var (spot, key) in new[] { ("stationery", "freezer_on"), ("schoolsign", "school_path"), ("houseA", "letter_kept") })
        {
            Check(VillagerDB.All.Any(v => v.chapters.Any(c => c.unlock == key)), "해금하는 장이 있음 " + key);
            var before = VillageRumor.Look(spot, 2, new List<string>()); var after = VillageRumor.Look(spot, 2, new List<string> { key });
            Check(before.Last().en != after.Last().en && IsKo(after.Last().ko) && !IsKo(after.Last().en), "함께 한 일이 그 자리에 남음 " + spot);
        }
        InLang(Summer.Broadcast(new StoryState { season = 2, seasonStartDay = 40 }, 40), "새 집배원 방송");
        Neighbors.SeasonNow = now0; Neighbors.Cap = cap0;
    }

    // ---------------------------------------------------------------- F-2c: 오이지, 봉숭아, 여름 사진첩
    static void SummerYard()
    {
        // 오이지
        var j = new JangState(); j.Ensure();
        int a = j.StartOiji(10), b = j.Start(10);
        Check(a == 0 && b == 1 && j.jars[0].oiji && !j.jars[1].oiji, "오이지와 장은 다른 독");
        Check(j.BoilableJar(10) == -1 && j.BoilableJar(11) == 0, "소금물은 다음 날부터");
        j.lidsOpen = true; j.AdvanceNight(true);
        Check(j.jars[0].rain == 0 && j.jars[1].rain == 1, "오이지는 뚜껑·비와 상관없음");
        Check(!j.IsReady(0, 12) && j.IsReady(0, 10 + JangState.OijiDays) && !j.IsReady(1, 10 + JangState.OijiDays), "오이지가 장보다 먼저");
        Check(j.BoilableJar(10 + JangState.OijiDays) == -1, "다 익으면 다시 끓이지 않음");
        j.jars[0].boiled = true; Check(j.BoilableJar(11) == -1, "소금물은 한 번만");
        Check(j.TakeOiji(0) == JangState.OijiPerJar + 1 && j.jars[0].Empty && !j.jars[0].oiji, "다시 끓이면 하나 더, 독은 비워짐");
        j.StartOiji(20); Check(j.TakeOiji(0) == JangState.OijiPerJar && j.Start(30) == 0 && !j.jars[0].oiji, "안 끓여도 오이지, 그 독에 다시 장");
        CropDef cuke = CropDB.FromSeed("Cucumber Seedling");
        Check(cuke != null && cuke.harvestItem == "Cucumber" && !cuke.GrowsIn(Season.Spring) && cuke.GrowsIn(Season.Summer), "오이는 여름부터");
        Check(2 + cuke.daysToMature + JangState.OijiDays < Summer.BoknalDay, "복날 전에 오이지를 담글 수 있음");
        foreach (string art in new[] { "Items/cucumber", "Items/cucumber_seedling", "Items/oiji", "Items/chilled_oiji_soup", "World/oiji_stone", "World/balsam_0", "World/balsam_1", "World/balsam_tray", "Crops/cucumber_0", "Crops/cucumber_3" })
            Check(File.Exists($"{root}/Resources/PixelArt/{art}.png"), "그림 " + art);

        // 봉숭아: 이웃들과
        var st = new StoryState { season = Summer.Season, seasonStartDay = 40 };
        SummerState su = st.summer;
        int D(int d) => Summer.DateOf(st, d);
        Check(Summer.BalsamStage(st, D(1)) == 0 && Summer.BalsamStage(st, D(9)) == 1 && Summer.BalsamStage(new StoryState { season = 1 }, 9) == -1, "봉숭아는 여름에만, 9일째부터 핌");
        Check(!Summer.CanPickPetals(st, D(13)) && Summer.CanPickPetals(st, D(14)) && Summer.CanPickPetals(st, D(15)) && !Summer.CanPickPetals(st, D(16)), "꽃잎은 14~15일째");
        foreach (VillagerDef v in VillagerDB.All) st.Get(v.id).met = true;
        Check(!Summer.DyeNow(st, D(15), 17) && Summer.DyeNow(st, D(15), 18) && !Summer.DyeNow(st, D(15), 22) && !Summer.DyeNow(st, D(14), 19), "물들이기는 15일째 저녁");
        foreach (VillagerDef v in VillagerDB.All) Check(Summer.Away(st, v.id, D(15), 19) == Summer.DyeGuests.Contains(v.id), "평상에 온 이웃: " + v.id);
        Check(Summer.NailText(su, D(15)) == null && Summer.NailMorning(st, D(16)) == null, "안 들였으면 손톱 이야기 없음");
        su.riceDone = true; su.petals = true; Summer.FinishDye(su, D(15), "stay");
        Check(su.dyeDeep && !Summer.DyeNow(st, D(15), 19) && !Summer.Away(st, "mina", D(15), 19), "한 번만, 끝나면 제자리로");
        Check(Summer.Morning(st, D(16)) == null && !su.dyeMissed, "들였으면 꾸러미 없음");
        InLang(Summer.NailMorning(st, D(16)), "물든 아침 (진함)"); Check(Summer.NailMorning(st, D(17)) == null, "물든 아침은 하루");
        su.dyeDeep = false; InLang(Summer.NailMorning(st, D(16)), "물든 아침 (은은함)");
        foreach (int n in new[] { 0, 1, 10, 21 }) InLang(Summer.NailText(su, D(15) + n), "손톱 " + n);
        Check(new[] { 0, 1, 10, 21 }.Select(n => Summer.NailText(su, D(15) + n)).Distinct().Count() == 4, "손톱은 네 단계로 자람");
        foreach (string w in Summer.WishIds) InLang(Summer.WishText(w), "첫눈 소원 " + w);
        // 놓치면 혼자
        var alone = new StoryState { season = Summer.Season, seasonStartDay = 40 };
        Check(!Summer.CanDyeAlone(alone), "꾸러미가 오기 전엔 혼자 못 함");
        InLang(Summer.Morning(alone, D(16)), "미나의 꾸러미");
        Check(Summer.CanDyeAlone(alone) && Summer.Morning(alone, D(17)) == null, "꾸러미는 한 번만 걸림");
        Summer.FinishDye(alone.summer, D(17), "sleep"); Check(!Summer.CanDyeAlone(alone) && !alone.summer.dyeDeep, "혼자도 한 번");

        // 사진첩: 놓친 자리의 사진은 다음 아침에
        Check(Summer.SharedPhotos(st, D(5)).Count == 0 && Summer.SharedPhotos(st, D(6)).SequenceEqual(new[] { "dano" }) && Summer.SharedPhotos(st, D(12)).Count == 1 && Summer.SharedPhotos(st, D(19)).Count == 5, "사진은 그날이 지난 뒤에");
        Check(Summer.SharedPhotos(new StoryState { season = 1 }, 50).Count == 0 && Summer.SharedPhotos(new StoryState { season = 3, seasonStartDay = 60 }, 60).Count == 5, "봄엔 없고, 가을 저장에는 모두");
        string album = File.ReadAllText(Path.Combine(scripts, "AlbumDB.cs")), scenes = File.ReadAllText(Path.Combine(scripts, "SummerScenes.cs"));
        foreach (string id in Summer.SharedPhotos(st, D(19)))
            Check(album.Contains($"\"rite\", \"{id}\", \"Photos/") && scenes.Contains($"Album.Report(\"rite\", \"{id}\")"), "앨범과 장면이 같은 사진: " + id);
    }

    // ---------------------------------------------------------------- F-3b: 이웃들의 마지막 이야기
    static void AutumnFolk()
    {
        Season now0 = Neighbors.SeasonNow, cap0 = Neighbors.Cap; int sd0 = Neighbors.SeasonDay;
        Neighbors.SeasonNow = Season.Autumn; Neighbors.Cap = Season.Autumn;
        var st = new StoryState { season = 3, highestSeason = 3, seasonStartDay = 60 };
        int D(int d) => Autumn.DateOf(st, d);
        foreach (VillagerDef v in VillagerDB.All)
        {
            var au = v.chapters.Where(c => c.season == Season.Autumn).ToArray();
            Check(au.Length == 2, "가을 장 수: " + v.id);
            Check(v.chapters.Select(c => (int)c.season).SequenceEqual(v.chapters.Select(c => (int)c.season).OrderBy(x => x)), "장은 계절 순서대로 " + v.id);
            Check(au.Last().heart >= 6f, "마지막 장은 마음이 크게 참 " + v.id);
            foreach (ChapterDef c in au)
            {
                InLang(c.invite, "부탁 " + v.id); InLang(c.hint, "할 일 " + v.id);
                foreach (string l in c.scene) InLang(l, "장면 " + v.id);
                foreach (string g in c.guests) Check(File.Exists($"{root}/Resources/PixelArt/Villagers/{g}_3.png") && c.fromDay > Autumn.ChuseokDay, "손님은 추석 뒤에 " + g);
                if (c.kind != ChapterKind.Pumasi) continue;
                Check(c.steps.Length == 3, "품앗이 세 번 " + c.spot);
                foreach (string l in c.steps) InLang(l, "품앗이 " + c.spot);
                foreach (string suffix in new[] { "", "_on" }) Check(File.Exists($"{root}/Resources/PixelArt/World/chore_{c.spot}{suffix}.png"), "품앗이 그림 " + c.spot + suffix);
                string key = c.spot == "forge" || c.spot == "postbike" ? c.spot + "_autumn" : c.spot;
                var news = VillageBroadcast.Lines(new MorningNews { day = 6, before = Season.Autumn, after = Season.Autumn, helpWanted = key });
                Check(news.Count > 2, "일손 방송이 있음 " + key); InLang(news[1], "일손 방송 " + key);
            }
            // 가을을 처음부터: 때가 되기 전엔 안 열리고, 20일 안에 다 넘길 수 있음
            var p = new VillagerProgress { id = v.id };
            Neighbors.Meet(p); p.wishIndex = v.chapters.Length - 2; p.lastDay = D(0);
            int d = 1;
            for (; d <= 20 && !Neighbors.Restored(v, p); d++)
            {
                Neighbors.SeasonDay = d;
                ChapterDef c = Neighbors.Next(v, p);
                if (d < c.fromDay) { Check(!Neighbors.Ready(v, p, D(d)) && Neighbors.WaitingForSeason(v, p), "아직 때가 아님 " + v.id); InLang(Neighbors.Status(v, p, D(d)), "일지 (기다림) " + v.id); continue; }
                if (!Neighbors.Ready(v, p, D(d))) continue;
                InLang(Neighbors.Status(v, p, D(d)), "일지 " + v.id);
                if (c.kind == ChapterKind.Pumasi)
                {
                    st.villagers.Clear(); st.villagers.Add(p);
                    string want = Neighbors.HelpWanted(st, VillagerDB.All, D(d));
                    Check(want == (c.spot == "forge" || c.spot == "postbike" ? c.spot + "_autumn" : c.spot), "일손 찾기 " + want);
                    p.invited = true;
                    Check(Neighbors.CanChoreAt(v, p, D(d), 10, c.spot) && Neighbors.WaitingSomewhere(v, p, D(d), 10) == Neighbors.MeetThere.Contains(c.spot), "가을 품앗이 " + c.spot);
                    while (!Neighbors.ChoreStep(v, p, D(d), c.spot, out _)) { }
                }
                Neighbors.Complete(p, D(d));
            }
            Check(Neighbors.Restored(v, p) && Neighbors.Stage(v, p) == 3 && d <= 18, $"김장 전에 다 넘길 수 있음: {v.id} ({d})");
        }
        // 함께 한 일이 남음
        foreach (string k in new[] { "orchard", "millwheel", "sprout", "schoolbell", "sign" }) Check(File.Exists($"{root}/Resources/PixelArt/World/kept_{k}.png"), "남는 그림 " + k);
        Check(File.Exists($"{root}/Resources/PixelArt/World/closed_sign.png") && File.Exists($"{root}/Resources/Audio/Sfx/school_bell.wav"), "쪽지와 종소리");
        foreach (string k in new[] { "orchard_bench", "mill_running", "mina_sprout", "bell_up", "forge_sign", "closed_sign" }) Check(VillagerDB.All.Any(v => v.chapters.Any(c => c.unlock == k)), "해금하는 장이 있음 " + k);
        // 행복슈퍼 쉬는 날은 절기를 피함
        st.villagers.Clear(); st.Get("myeong").met = true;
        for (int t = 1; t <= 22; t++)
        {
            int day = Autumn.PlanClosed(st, D(t));
            Check(day > D(t) && !Autumn.RiteOn(st, day) && Autumn.ShopClosed(st, day) && !Autumn.ShopClosed(st, day + 1), "쉬는 날 " + t);
            Check(Autumn.Away(st, "myeong", day, 12) && Autumn.Away(st, "myeong", day, 20) && !Autumn.Away(st, "myeong", day + 1, 7), "바다에 간 날엔 없음");
        }
        Check(Autumn.PlanClosed(st, D(5)) == D(8) && Autumn.PlanClosed(st, D(18)) == D(21), "추석과 김장은 피해서");
        InLang(Autumn.Broadcast(st, D(21)), "쉬는 날 방송"); Check(Autumn.Broadcast(st, D(21)).Contains(Loc.Ko ? "행복슈퍼" : "Happy Mart"), "방송에 나옴");
        Neighbors.SeasonNow = now0; Neighbors.Cap = cap0; Neighbors.SeasonDay = sd0;
    }

    // ---------------------------------------------------------------- F-4a: 답장, 한 해가 두고 간 것, 집들이, 크레딧
    static void LastBusTests()
    {
        var s = new StoryState { season = 3, highestSeason = 3, seasonStartDay = 60 };
        foreach (VillagerDef v in VillagerDB.All) s.Get(v.id).met = true;
        LastBus.Migrate(s);
        Check(LastBus.Morning(s, 80) == null && s.bus.day < 0 && LastBus.ForcedSnow(s, 80) == null, "첫해에는 아무 일도 없음");
        s.ending.partyDone = true; s.second.due = 90; SecondWinter.Turn(s, 90);
        for (int d = 91; d < 102; d++) Check(LastBus.Morning(s, d) == null && s.bus.day < 0 && !LastBus.Done(s), "대보름 전에는 소식 없음");
        SecondWinter.Finish(s.second, 101);
        InLang(LastBus.NextText(s, 101), "일지: 대보름 밤"); Check(LastBus.ForcedSnow(s, 102) == false, "막차 오는 날은 맑음");
        Check(LastBus.Morning(s, 102) == null && s.bus.day == 102 && LastBus.Today(s, 102), "다음 날 막차가 옴");
        InLang(LastBus.Broadcast(s, 102), "방송: 빈집"); InLang(LastBus.NextText(s, 102), "일지: 준비");
        Check(LastBus.Helper(s, 102, 5) == null && LastBus.Helper(s, 102, 6) == "mayor" && LastBus.Helper(s, 102, 19) == null, "준비는 6~19시");
        Check(!LastBus.Smoke(s, 102, 10) && LastBus.Smoke(s, 102, 20), "준비를 덜 해도 저녁에는 연기가 남");
        foreach (string who in new[] { "mayor", "theo", "rosa" })
        {
            Check(LastBus.Away(s, who, 102, 9) && VillagerDB.All.Count(v => LastBus.Away(s, v.id, 102, 9)) == 1, "거드는 이웃은 한 사람씩: " + who);
            InLang(LastBus.Hint(s, "houseA", 102, 9), "안내 " + who);
            foreach (var l in LastBus.PrepLines(s.bus.prep)) InLang(l.Value, "준비 " + who);
            LastBus.Prep(s);
        }
        LastBus.Prep(s);
        Check(s.bus.prep == 3 && !LastBus.PrepNow(s, 102, 12) && LastBus.Smoke(s, 102, 12), "세 번이면 끝, 굴뚝에 연기");
        InLang(LastBus.Hint(s, "houseA", 102, 12), "안내: 준비 끝"); InLang(LastBus.Hint(s, "houseA", 102, 20), "안내: 정류장으로"); InLang(LastBus.NextText(s, 102), "일지: 마중");
        Check(LastBus.Hint(s, "busbench", 102, 18) == null && LastBus.Hint(s, "busbench", 102, 23) == null, "막차는 19~23시"); InLang(LastBus.Hint(s, "busbench", 102, 19), "안내: 막차");
        // 못 가면 하루씩 늦어지고, 언제까지나 기다려 줌
        InLang(LastBus.Morning(s, 103), "하루 늦음"); Check(LastBus.Today(s, 103) && !LastBus.Today(s, 102) && s.bus.prep == 3, "준비한 것은 그대로"); InLang(LastBus.Broadcast(s, 103), "방송: 늦은 막차");
        for (int d = 104; d < 150; d++) Check(LastBus.Morning(s, d) == null && LastBus.BusNow(s, d, 20) && LastBus.ForcedSnow(s, d) == false, "몇 번을 늦어도 옴");
        foreach (string w in LastBus.Words)
        {
            s.bus.said = w; s.second.wishFor = "knee"; int n = LastBus.Meeting(s).Count; s.second.wishFor = "bus";
            Check(n == 2 && LastBus.Meeting(s).Count == 3, "모르는 사람의 소원을 썼으면 한마디 더");
            InLang(LastBus.WordText(w), "첫마디 " + w); foreach (string l in LastBus.Meeting(s)) InLang(l, "만남 " + w);
            foreach (CreditPage p in LastBus.Credits(s)) InLang(p.text, "크레딧 " + p.title);
        }
        foreach (string a in LastBus.Answers) { InLang(LastBus.AnswerText(a), "대답 " + a); InLang(LastBus.AnswerReply(a), "반응 " + a); }
        foreach (string l in new[] { LastBus.NotReady, LastBus.NewName, LastBus.Waiting, LastBus.GotOff, LastBus.Ask, LastBus.Door, LastBus.Warm, LastBus.AnswerAsk, LastBus.Floor, LastBus.Night, LastBus.Lit, LastBus.Diary, LastBus.Heart }.Concat(LastBus.Counting)) InLang(l, "막차 글");
        foreach (var p in LastBus.Panels) Check(IsKo(p.ko) && !IsKo(p.en), "에필로그 " + p.pic);
        LastBus.Finish(s, 149);
        Check(LastBus.Done(s) && !LastBus.Today(s, 149) && LastBus.Morning(s, 150) == null && LastBus.Broadcast(s, 150) == null && LastBus.ForcedSnow(s, 150) == null && s.IsUnlocked("lastbus"), "한 번만"); InLang(LastBus.NextText(s, 150), "일지: 끝");
        Check(LastBus.HouseLit(s, 21) && !LastBus.HouseLit(s, 12) && !LastBus.Outside(s, 149, 12) && LastBus.Outside(s, 150, 12) && !LastBus.Outside(s, 150, 20), "밤에는 불이 켜지고 다음 날부터 낮에 나와 있음");
        Check(LastBus.Stage(s, 150) == 0 && LastBus.Stage(s, 152) == 1 && LastBus.Stage(s, 156) == 2 && LastBus.Stage(s, 163) == 3 && LastBus.Stage(s, 400) == 3, "천천히 색이 돌아옴");
        foreach (int d in new[] { 150, 151, 153, 157, 170 }) InLang(LastBus.Hello(s, d), "인사 " + d);
        foreach (string k in new[] { "a_bus", "ah_bus" }) InLang(SecondWinterText.T(k), k);
        var old = new StoryState { bus = null }; LastBus.Migrate(old); Check(old.bus != null && !LastBus.Done(old), "예전 저장");
    }

    static void FirstDaysTests()
    {
        var s = new StoryState(); bool planted = false, watered = false;
        FirstDayGuide.Step Now(int day, int hour, bool wood = false, bool fire = false) => FirstDayGuide.Now(s, planted, watered, day, hour, wood, fire);
        Check(Now(1, 8) == FirstDayGuide.Step.None && !FirstDayGuide.MealOut(s, 1) && !FirstDayGuide.SeedsOut(s, 2), "예전 저장에는 안내가 없음");
        FirstDayGuide.Begin(s);
        Check(Now(1, 6) == FirstDayGuide.Step.Eat && FirstDayGuide.MealOut(s, 1) && !FirstDayGuide.HasBowl(s) && !FirstDayGuide.CanAsk(s, "rosa"), "첫 할 일은 밥상");
        Check(Now(1, 21) == FirstDayGuide.Step.Sleep, "늦으면 자라고 함");
        // 밥상을 못 본 채로 자도 둘째 날 씨앗이 옴
        Check(!FirstDayGuide.MealOut(s, 2) && FirstDayGuide.SeedsOut(s, 2) && Now(2, 8) == FirstDayGuide.Step.Seeds, "밥상을 못 봐도 씨앗은 옴"); foreach (string l in FirstDayGuide.SeedLines(s)) InLang(l, "씨앗 (주인을 모름)");
        FirstDayGuide.Eat(s);
        Check(Now(1, 8) == FirstDayGuide.Step.Return && FirstDayGuide.HasBowl(s) && !FirstDayGuide.SeedsOut(s, 2) && Now(2, 8) == FirstDayGuide.Step.Return && Now(1, 21) == FirstDayGuide.Step.Sleep, "그릇을 못 돌려줬으면 다음 날에도");
        InLang(FirstDayGuide.Task(s, FirstDayGuide.Step.Return), "주인 찾기"); string vague = FirstDayGuide.Task(s, FirstDayGuide.Step.Return);
        Check(!FirstDayGuide.CanAsk(s, "hangyeol"), "여름에 오는 이웃은 모름");
        foreach (string id in FirstDayGuide.Others) { Check(FirstDayGuide.CanAsk(s, id), "물어봄: " + id); FirstDayGuide.Ask(s, id, 1); Check(!FirstDayGuide.CanAsk(s, id) && FirstDayGuide.HasBowl(s), "한 번씩만: " + id); }
        Check(FirstDayGuide.Task(s, FirstDayGuide.Step.Return) != vague, "두 사람에게 물으면 방앗간을 알려 줌"); InLang(FirstDayGuide.Task(s, FirstDayGuide.Step.Return), "방앗간");
        FirstDayGuide.Ask(s, "rosa", 2); Check(!FirstDayGuide.SeedsOut(s, 2) && Now(2, 12, true) == FirstDayGuide.Step.Fire && FirstDayGuide.SeedsOut(s, 3), "둘째 날 돌려주면 씨앗은 셋째 날"); s.first.returnedDay = 1;
        Check(!FirstDayGuide.HasBowl(s) && !FirstDayGuide.SeedsOut(s, 1) && Now(1, 12, true) == FirstDayGuide.Step.Fire && Now(1, 12, true, true) == FirstDayGuide.Step.Sleep && Now(1, 12) == FirstDayGuide.Step.Sleep, "장작이 있으면 불, 그다음 잠");
        Check(FirstDayGuide.SeedsOut(s, 2) && FirstDayGuide.SeedsOut(s, 9), "씨앗은 가져갈 때까지 기다림"); foreach (string l in FirstDayGuide.SeedLines(s)) InLang(l, "씨앗");
        FirstDayGuide.TakeSeeds(s); Check(!FirstDayGuide.SeedsOut(s, 2) && Now(2, 9) == FirstDayGuide.Step.Plant, "심기");
        planted = true; Check(Now(2, 9) == FirstDayGuide.Step.Water, "물 주기"); watered = true; Check(Now(2, 9) == FirstDayGuide.Step.None, "둘째 날 할 일 끝");
        FirstDayGuide.SeeMarket(s, 2); Check(!s.first.market && MarketState.IsMarketDay(3) && Now(3, 9) == FirstDayGuide.Step.Market, "셋째 날은 첫 장날");
        FirstDayGuide.SeeMarket(s, 3); Check(Now(3, 9) == FirstDayGuide.Step.Done, "장터에 가면 끝");
        s.first.market = false; Check(Now(4, 9) == FirstDayGuide.Step.Done, "안 가도 넷째 날에는 끝"); s.Unlock(FirstDayGuide.DoneKey); Check(Now(4, 9) == FirstDayGuide.Step.None, "한 번만");
        foreach (FirstDayGuide.Step st in System.Enum.GetValues(typeof(FirstDayGuide.Step)))
        {
            if (st == FirstDayGuide.Step.None || st == FirstDayGuide.Step.Done) continue;
            InLang(FirstDayGuide.Task(s, st), "할 일 " + st); InLang(FirstDayGuide.Hint(st), "조작 " + st); Check(FirstDayGuide.Target(st) != null, "화살표 " + st);
        }
        foreach (string id in FirstDayGuide.Others.Append("rosa")) foreach (string l in FirstDayGuide.AskLines(id)) InLang(l, "그릇 " + id);
        foreach (string l in FirstDayGuide.Meal.Concat(new[] { FirstDayGuide.StepHint(true), FirstDayGuide.StepHint(false), FirstDayGuide.Diary, FirstDayGuide.Heart, FirstDayGuide.Done() })) InLang(l, "첫 사흘 글");
        var old = new StoryState { first = null }; FirstDayGuide.Migrate(old); Check(old.first != null && !old.first.on && old.first.asked != null, "예전 저장");
    }

    static void StationeryTests()
    {
        var s = new StoryState { season = 2, highestSeason = 2, seasonStartDay = 40 };
        int D(int n) => 39 + n;
        Check(Stationery.Morning(s, D(8)) == null && s.shop.day < 0, "미나와 명숙을 만나기 전에는 없음");
        foreach (VillagerDef v in VillagerDB.All) s.Get(v.id).met = true;
        Check(Stationery.Morning(s, D(5)) == null && Stationery.Journal(s, D(5)) == null, "단오까지는 없음");
        InLang(Stationery.Morning(s, D(6)), "아침: 셔터"); Check(Stationery.Morning(s, D(7)) == null, "아침 소식은 한 번만");
        Check(!Stationery.LiftNow(s, D(6), 8, false) && Stationery.LiftNow(s, D(6), 9, false) && !Stationery.LiftNow(s, D(6), 17, false) && !Stationery.LiftNow(s, D(6), 12, true), "맑은 날 9~17시");
        InLang(Stationery.Journal(s, D(6)), "일지: 셔터"); InLang(Stationery.Hint(s, D(6), 10, false), "안내: 셔터"); Check(Stationery.ClosedNote(s, D(6)) == null, "끝나기 전에는 쪽지가 없음");
        for (int i = 0; i < Stationery.Steps; i++) { Check(!Stationery.Owes(s, "theo"), "장부가 나오기 전"); foreach (var l in Stationery.LiftLines(i)) InLang(l.Value, "셔터 " + i); Stationery.Lift(s); }
        foreach (var l in Stationery.AfterLedger) InLang(l.Value, "장부가 나온 뒤");
        Check(Stationery.Carrying(s) && !Stationery.LiftNow(s, D(6), 10, false) && Stationery.MinaHere(s, D(6), 10, true) && !Stationery.ReturnNow(s, 10), "장부를 들고 다님"); InLang(Stationery.Hint(s, D(6), 10, false), "안내: 쓰는 중");
        Check(Stationery.Rows(s).Count == 5 && Stationery.Rows(s).All(r => !r.crossed) && Stationery.Rows(s).Count(r => r.blurred) == 1, "다섯 줄, 하나는 번짐");
        Check(!Stationery.Owes(s, "mina") && !Stationery.Owes(s, "hangyeol"), "장부에 없는 이웃");
        s.Get("theo").met = false; Check(!Stationery.Owes(s, "theo"), "안 만난 이웃은 인사부터"); s.Get("theo").met = true;
        // 어떤 순서로 돌아도 끝까지 갈 수 있음 (할머니가 처음이어도, 마지막이어도)
        foreach (string first in Stationery.Debtors)
        {
            s.shop.paid.Clear(); s.shop.blurAsked = false;
            foreach (string id in new[] { first }.Concat(Stationery.Debtors.Where(x => x != first)))
            {
                Check(Stationery.Owes(s, id) && Stationery.RowFor(s, id) == id, "차례: " + id); InLang(Stationery.Journal(s, D(9)), "일지: 남은 이름");
                Stationery.Show(s, id); if (id != "rosa") Stationery.Show(s, id);
                Check(Stationery.Rows(s)[Stationery.RowIndex(id)].crossed, "줄을 그음: " + id);
            }
            Check(s.shop.paid.Count == 4 && Stationery.Debtors.Count(id => Stationery.Owes(s, id)) == 1 && Stationery.Owes(s, "rosa") && Stationery.RowFor(s, "rosa") == Stationery.Blur, "번진 줄은 할머니에게");
            InLang(Stationery.Journal(s, D(9)), "일지: 번진 줄"); Stationery.Show(s, "rosa");
            Check(s.shop.blurAsked && !Stationery.Owes(s, "rosa") && !Stationery.Rows(s)[4].crossed, "번진 줄은 긋지 않음");
        }
        foreach (string id in Stationery.Debtors) { foreach (string l in Stationery.Story(id)) InLang(l, "이야기 " + id); InLang(Stationery.Paid(id), "그은 뒤 " + id); }
        foreach (string l in Stationery.BlurBefore.Append(Stationery.BlurAfter)) InLang(l, "번진 줄");
        Check(Stationery.ReturnNow(s, 12) && !Stationery.ReturnNow(s, 20), "돌려주기"); InLang(Stationery.Journal(s, D(9)), "일지: 돌려주기"); InLang(Stationery.Hint(s, D(9), 12, true), "안내: 돌려주기");
        foreach (var l in Stationery.ReturnLines.Concat(Stationery.ColorLines)) InLang(l.Value, "돌려주는 날");
        foreach (string l in new[] { Stationery.PayAsk, Stationery.Diary, Stationery.Heart }) InLang(l, "문구점 글");
        foreach (string p in Stationery.Pays)
        {
            InLang(Stationery.PayText(p), "하드 값"); InLang(Stationery.PayReply(p), "하드 값 대답");
            Stationery.Finish(s, D(9), p); var rows = Stationery.Rows(s);
            Check(rows.Count == 6 && rows[Stationery.RowIndex(Stationery.Mine)].crossed == (p == "cash"), "내 줄 " + p);
            foreach (LedgerRow r in rows) { InLang(r.name, "장부 이름"); InLang(r.item, "장부 물건"); InLang(r.note, "장부 메모"); }
        }
        Check(Stationery.Done(s) && !Stationery.Carrying(s) && s.IsUnlocked("stationery_open"), "끝"); InLang(Stationery.Visit(s, D(9)), "그날 또 들름");
        int opens = 0; for (int d = D(10); d < D(10) + 70; d++) { if (Stationery.ShopDay(s, d)) opens++; InLang(Stationery.Journal(s, d), "일지: 여는 날"); InLang(Stationery.ClosedNote(s, d), "쪽지"); Check((Stationery.Morning(s, d) != null) == Stationery.ShopDay(s, d), "여는 날 아침에 알려 줌"); }
        Check(opens == 10 && Stationery.DaysToOpen(s, D(10)) == 6 && Stationery.DaysToOpen(s, D(16)) == 0, "이레에 하루");
        InLang(Stationery.Hint(s, D(16), 12, true), "안내: 여는 날"); InLang(Stationery.Visit(s, D(16)), "들름"); Check(s.shop.visits == 1, "하루 한 번"); Stationery.Visit(s, D(16)); Check(s.shop.visits == 1, "같은 날은 세지 않음");
        Check(Enumerable.Range(0, Stationery.VisitCount).Select(Stationery.VisitLine).Distinct().Count() == Stationery.VisitCount, "들를 때마다 다른 말"); for (int i = 0; i < Stationery.VisitCount; i++) InLang(Stationery.VisitLine(i), "여는 날 " + i);
        var late = new StoryState { season = 0, highestSeason = 3 }; late.Get("mina").met = late.Get("myeong").met = true; Check(Stationery.Open(late, 100), "여름을 놓쳐도 나중에 할 수 있음");
        var first1 = new StoryState { season = 0, highestSeason = 0 }; first1.Get("mina").met = first1.Get("myeong").met = true; Check(!Stationery.Open(first1, 10), "첫 겨울에는 없음");
        var old = new StoryState { shop = null }; Stationery.Migrate(old); Check(old.shop != null && old.shop.paid != null, "예전 저장");
    }

    static void SecondWinterTests()
    {
        // 계절 되돌리기: 집들이 다음 날 정해지고, 그다음 아침에 겨울
        StoryState New() { var x = new StoryState { season = 3, highestSeason = 3, seasonStartDay = 60 }; Autumn.Begin(x, 60); x.autumn.gimjangDone = true; x.rites.boreumDone = true; x.rites.boreumDay = 12; x.rites.lit = true;
                           foreach (VillagerDef v in VillagerDB.All) x.Get(v.id).met = true; return x; }
        var s = New();
        for (int d = 80; d < 120; d++) Check(!SecondWinter.Turn(s, d) && s.season == 3, "집들이 전에는 가을 그대로");
        s.ending.partyDone = true;
        Check(!SecondWinter.Turn(s, 121) && s.second.due == 122 && s.season == 3 && !SecondWinter.On(s), "다음 날엔 예고만");
        InLang(SecondWinter.Broadcast(s, 121), "방송: 첫눈 예고"); InLang(SecondWinter.NextText(s, 121), "일지: 예고");
        s.autumn.peppers = 6; s.autumn.matOut = true;
        Check(SecondWinter.Turn(s, 122) && s.season == 0 && s.seasonStartDay == 122 && s.highestSeason == 3 && SecondWinter.On(s) && !SecondWinter.Turn(s, 123), "겨울이 돌아옴 (한 번만)");
        Check(SecondWinter.TakeChilies(s) == 3 && SecondWinter.TakeChilies(s) == 0, "멍석의 고추는 고춧가루로");
        int D(int d) => SecondWinter.DateOf(s, d);
        for (int d = 1; d <= 60; d++) Check(SeasonPacing.Next(Season.Winter, s, D(d), Season.Autumn) == Season.Winter, "두 번째 겨울은 이어짐");
        // 첫해 의식은 다시 열리지 않고, 기록은 남음
        for (int d = 1; d <= 14; d++) for (int h = 6; h < 24; h++)
            Check(!Rites.CanPrep(s.rites, D(d), h) && !Rites.Night(s.rites, D(d), h) && Rites.Broadcast(s.rites, D(d)) == null, "첫해 의식은 조용함");
        // 마음과 이웃 이야기는 끝까지 열려 있음
        Check(SecondWinter.Pace(s) == Season.Autumn && SeasonPacing.Top(SecondWinter.Pace(s)) == 100f && SecondWinter.Pace(new StoryState()) == Season.Winter, "마음은 떨어지지 않음");
        Season sn = Neighbors.SeasonNow; int sd = Neighbors.SeasonDay; Neighbors.SeasonNow = SecondWinter.Pace(s); Neighbors.SeasonDay = 99;
        Check(VillagerDB.All.All(v => v.chapters.All(c => !Neighbors.NotYet(c))), "못 본 이야기가 잠기지 않음"); Neighbors.SeasonNow = sn; Neighbors.SeasonDay = sd;
        Check(SecondWinter.ForcedSnow(s, D(1)) == true && SecondWinter.ForcedSnow(s, D(5)) == false && SecondWinter.ForcedSnow(s, D(10)) == false && SecondWinter.ForcedSnow(s, D(2)) == null && SecondWinter.ForcedSnow(New(), 90) == null, "첫눈 날은 눈");
        // 첫눈
        Check(!SecondWinter.SnowNow(s, D(1), 6) && SecondWinter.SnowNow(s, D(1), 7) && !SecondWinter.SnowNow(s, D(1), 18) && !SecondWinter.SnowNow(s, D(2), 9), "첫눈 시간");
        Check(!SecondWinter.Dyed(s) && SecondWinter.Away(s, "mina", D(1), 9, false) && !SecondWinter.Away(s, "rosa", D(1), 9, false), "미나만 골목에"); s.summer.dyeDay = 40; s.summer.dyeWish = "sleep"; Check(SecondWinter.Dyed(s), "물들인 해");
        Check(!SecondWinter.Roll(s.second) && SecondWinter.Snowman(s) == null, "말을 걸기 전엔 안 굴림"); s.second.snowTalked = true;
        Check(!SecondWinter.Roll(s.second) && SecondWinter.Snowman(s) == "snowman_0" && !SecondWinter.Roll(s.second) && SecondWinter.Roll(s.second) && SecondWinter.Snowman(s) == "snowman_2" && !SecondWinter.Roll(s.second), "세 번이면 눈사람");
        Check(SecondWinter.Morning(s, D(2)) == null, "만들었으면 아침은 조용");
        // 동지
        Check(!SecondWinter.PotOut(s, D(2)) && SecondWinter.CanPrep(s, D(3), 9) && !SecondWinter.CanPrep(s, D(3), 21) && !SecondWinter.ServeNow(s, D(4), 17) && SecondWinter.ServeNow(s, D(5), 16) && !SecondWinter.ServeNow(s, D(5), 21), "솥과 시간");
        Check(!SecondWinter.Prep(s.second) && !SecondWinter.Prep(s.second) && SecondWinter.Prep(s.second) && !SecondWinter.CanPrep(s, D(4), 9), "세 번 거들기");
        InLang(SecondWinter.MemoryAsk(s), "떠오름 (작년 없음)"); foreach (string m in Rites.MemoryIds) { s.rites.dongjiMemory = m; InLang(SecondWinter.MemoryAsk(s), "떠오름 " + m); Check(SecondWinter.MemoryAsk(s).Contains(Rites.MemoryText(m)), "작년 기억을 꺼냄"); }
        Check(VillagerDB.All.All(v => SecondWinter.Away(s, v.id, D(5), 17, false)) && SecondWinter.ExtraBowl(s, D(5)) == null, "다들 마당에");
        s.second.dongjiDone = true; Check(SecondWinter.ExtraBowl(s, D(5)) == "extra_bowl" && SecondWinter.ExtraBowl(s, D(6)) == "extra_bowl_empty" && SecondWinter.ExtraBowl(s, D(7)) == null && !SecondWinter.SharesPorridge(s, D(6)), "한 그릇 더");
        InLang(SecondWinter.Morning(s, D(6)), "아침: 빈 그릇"); Check(SecondWinter.Morning(s, D(7)) == null, "하루만");
        // 대보름: 할 때까지 매일 저녁
        Check(!SecondWinter.CanBuild(s, D(7), false) && SecondWinter.CanBuild(s, D(8), false) && SecondWinter.Daljip(s, D(7), 12, false, 0) == null && SecondWinter.Daljip(s, D(8), 12, false, 0) == "daljip_frame", "달집은 이틀 전부터");
        Check(SecondWinter.AddWood(s.second, 2, false) == 2 && SecondWinter.AddWood(s.second, 9, false) == 3 && SecondWinter.Built(s, false) && SecondWinter.AddWood(s.second, 9, false) == 0 && SecondWinter.Daljip(s, D(9), 12, false, 0) == "daljip_built", "나무 다섯");
        Check(SecondWinter.BureomTime(s, D(10), 9) && !SecondWinter.BureomTime(s, D(10), 18) && !SecondWinter.Night(s, D(9), 20) && SecondWinter.Night(s, D(10), 19) && SecondWinter.Gathering(s, D(25), 20, false), "대보름 밤은 기다려 줌");
        foreach (string w in Rites.WishIds) { s.rites.wish = w; InLang(SecondWinter.LastWish(s), "작년 소원 " + w); InLang(SecondWinter.LastWishAnswer(s), "대답 " + w); }
        s.rites.wish = null; InLang(SecondWinter.LastWish(s), "작년 소원 없음"); Check(SecondWinter.LastWishAnswer(s) == null, "안 썼으면 대답도 없음");
        InLang(SecondWinter.NextText(s, D(9)), "일지"); InLang(SecondWinter.NextText(s, D(12)), "일지: 기다림");
        SecondWinter.Finish(s.second, D(12));
        Check(SecondWinter.ByTheFire(s, D(12), 22) && SecondWinter.Away(s, "rosa", D(12), 22, false) && !SecondWinter.ByTheFire(s, D(13), 22), "그날 밤엔 불가에 남음");
        Check(!SecondWinter.Night(s, D(12), 20) && SecondWinter.Daljip(s, D(12), 20, false, 1) == "daljip_fire_1" && SecondWinter.Daljip(s, D(13), 20, false, 1) == "daljip_ash" && SecondWinter.Broadcast(s, D(14)) == null, "한 번만"); InLang(SecondWinter.NextText(s, D(13)), "일지: 끝");
        // 놓쳐도 벌 없음
        var m2 = New(); m2.ending.partyDone = true; m2.second.due = 90; SecondWinter.Turn(m2, 90);
        Check(SecondWinter.Morning(m2, 91) != null && m2.second.snowDone && SecondWinter.Snowman(m2) == "snowman_2" && SecondWinter.Morning(m2, 92) == null, "미나 혼자 만든 눈사람");
        Check(SecondWinter.SharesPorridge(m2, 95) && SecondWinter.Morning(m2, 95) != null && m2.second.dongjiDone && !SecondWinter.SharesPorridge(m2, 96) && SecondWinter.ExtraBowl(m2, 95) == null, "놓친 동지엔 한 그릇이 남음");
        Check(SecondWinter.SharedPhotos(m2, 96).Count == 2 && SecondWinter.SharedPhotos(s, 200).Count == 0, "놓친 사진은 나눠 줌");
        foreach (int d in new[] { 1, 3, 5, 8, 10, 12 }) { var b = New(); b.ending.partyDone = true; b.second.due = 90; SecondWinter.Turn(b, 90); InLang(SecondWinter.Broadcast(b, 89 + d), "방송 " + d); }
        // 앨범: 한 해 더
        string albumSrc = File.ReadAllText($"{root}/Script/AlbumDB.cs");
        foreach (string id in new[] { "snow", "dongji", "moon" })
        {
            InLang(SecondWinterText.T("a_" + id), "사진 " + id); InLang(SecondWinterText.T("ah_" + id), "사진 힌트 " + id);
            Check(File.Exists($"{root}/Resources/PixelArt/Photos/y_{id}.png") && albumSrc.Contains($"AddSecond(\"y_{id}\", \"{id}2\")"), "사진 그림 " + id);
        }
        // 글: 빠진 것이 없는지
        var keys = new System.Collections.Generic.List<string> { "s_mina", "s_nail", "s_left", "s_plain", "s_half", "s_go", "s_name", "s_look", "roll1", "roll2", "roll3", "h_snow", "h_roll", "h_pot0", "h_pot1", "h_pot2", "h_serve", "p1", "p2", "p3", "m_after",
            "v_help", "v_extra", "v_title", "v_card", "v_heart", "v_diary", "bowl_full", "bowl_empty", "h_night", "h_ash", "built1", "built2", "n1", "n2", "n_heart", "g1", "g2", "g_ask", "view", "b_ask", "y_ask", "e_mayor", "e_heart", "title", "arrive", "a_page", "s_heart", "s_diary" };
        foreach (VillagerDef v in VillagerDB.All) { keys.Add("v_" + v.id); keys.Add($"i_{v.id}_0"); keys.Add($"i_{v.id}_1"); }
        foreach (string w in Summer.WishIds) keys.Add("w_" + w);
        foreach (string w in SecondWinter.Memories) { keys.Add("m_" + w); keys.Add("d_" + w); }
        foreach (string w in SecondWinter.Shouts) { keys.Add("g_" + w); keys.Add("ga_" + w); }
        foreach (string w in SecondWinter.Burns) { keys.Add("b_" + w); keys.Add("ba_" + w); }
        foreach (string w in SecondWinter.Wishes) { keys.Add("y_" + w); keys.Add("ya_" + w); }
        foreach (string k in keys) { Check(SecondWinterText.T(k) != "" && !SecondWinterText.T(k).Contains("{0}"), "글 있음 " + k); InLang(SecondWinterText.T(k), "글 " + k); }
        foreach (string k in new[] { "chilies", "next_due", "next_dongji", "next_moon", "h_ready", "h_build", "no_wood", "stack", "h_wait", "l_ask", "m_ask_last", "e_diary" }) Check(SecondWinterText.T(k).Contains("{0}") && SecondWinterText.T(k, 7).Contains("7"), "빈칸 " + k);
        foreach (string f in new[] { "snowman_0", "snowman_1", "snowman_2", "dongji_table", "extra_bowl", "extra_bowl_empty" }) Check(File.Exists($"{root}/Resources/PixelArt/World/{f}.png"), "그림 " + f);
        var old = New(); old.second = null; Check(!SecondWinter.On(old) && SecondWinter.Broadcast(old, 90) == null && SecondWinter.NextText(old, 90) == null, "예전 저장"); SecondWinter.Migrate(old); Check(old.second != null, "예전 저장 채움");
    }
    static void EndingTests()
    {
        StoryState New() { var x = new StoryState { season = 3, seasonStartDay = 60 }; Autumn.Begin(x, 60); return x; }
        var st = New(); int D(int d) => Autumn.DateOf(st, d);
        Check(!Ending.LetterReady(st, D(30)), "김장 전에는 편지가 없음");
        Autumn.FinishGimjang(st.autumn, "rest", D(20));
        Check(!Ending.LetterReady(st, D(24)) && Ending.LetterReady(st, D(25)), "이웃 이야기를 다 못 봐도 닷새 뒤에는");
        foreach (VillagerDef v in VillagerDB.All) { VillagerProgress p = st.Get(v.id); p.met = true; p.wishIndex = v.chapters.Length; }
        Check(Ending.LetterReady(st, D(21)), "다 봤으면 바로"); InLang(Ending.NextText(st, D(21)), "일지: 편지");
        foreach (string l in Ending.Letter()) InLang(l, "편지");
        Check(!Ending.Keep(st, "crock", D(21)) && st.ending.kept.Count == 0, "답장 전에는 못 봄");
        st.ending.reply = "unsure";
        Check(!Ending.LetterReady(st, D(21)) && Ending.Looking(st) && Ending.Broadcast(st, D(22)) == null, "답장 뒤에는 둘러보기"); InLang(Ending.NextText(st, D(21)), "일지: 둘러보기");
        for (int i = 0; i < 5; i++) Check(Ending.Keep(st, Ending.Things[i], D(21)) == (i == 4) && !Ending.Keep(st, Ending.Things[i], D(21)), "하나씩 " + Ending.Things[i]);
        Check(st.ending.partyDay == D(22) && !Ending.Looking(st) && !Ending.PartyNow(st, D(21), 18), "집들이는 다음 날"); InLang(Ending.NextText(st, D(22)), "일지: 집들이");
        Check(!Ending.PartyNow(st, D(22), 16) && Ending.PartyNow(st, D(22), 17) && Ending.PartyNow(st, D(22), 21) && !Ending.PartyNow(st, D(22), 22) && Ending.PartyNow(st, D(27), 18), "저녁 다섯 시부터, 못 가도 다음 날 또");
        Check(VillagerDB.All.All(v => Ending.Away(st, v.id, D(22), 18)) && !Ending.Away(st, "rosa", D(22), 12), "이웃은 우리 집에");
        InLang(Ending.Broadcast(st, D(22)), "방송"); InLang(Ending.Broadcast(st, D(23)), "방송 (다음 날)"); Check(Ending.Broadcast(st, D(22)) != Ending.Broadcast(st, D(23)), "방송이 다름");
        // 글: 한 일과 안 한 일이 다르고, 세 답장이 다 다름
        var bare = New();
        st.jang.madeDoenjang = 2; for (int i = 0; i < 12; i++) st.photos.Add("p" + i); st.summer.dyeWish = "stay"; st.autumn.matUsed = true; st.spring.hope = "ask"; st.rites.wish = "sleep";
        foreach (string id in Ending.Things)
        {
            InLang(Ending.ThingName(id), "물건 " + id); InLang(Ending.ThingLine(st, id), "물건 (함) " + id); InLang(Ending.ThingLine(bare, id), "물건 (안 함) " + id);
            Check(Ending.ThingLine(st, id) != Ending.ThingLine(bare, id), "한 일에 따라 다름 " + id);
        }
        var said = new System.Collections.Generic.HashSet<string>();
        foreach (string id in Ending.Replies)
        {
            InLang(Ending.ReplyOption(id), "답 " + id); InLang(Ending.ReplyLetter(id), "답장 " + id);
            st.ending.reply = id; var lines = Ending.PartyLines(st);
            Check(lines.Count == 7 && VillagerDB.All.All(v => lines.Any(l => l.Key == v.id)), "여섯 이웃이 다 말함"); foreach (var l in lines) InLang(l.Value, "집들이 " + l.Key);
            said.Add(lines[6].Value); said.Add(Ending.ReplyLetter(id)); said.Add(Ending.Credits(st)[10].text);
        }
        Check(said.Count == 9, "답마다 다른 말");
        foreach (string id in Ending.Toasts) { InLang(Ending.ToastText(id), "한마디 " + id); InLang(Ending.ToastAnswer(id), "대답 " + id); }
        foreach (StoryState s in new[] { st, bare }) foreach (CreditPage c in Ending.Credits(s))
        {
            InLang(c.text, "크레딧 " + c.title); Check(!c.text.Contains("''") && !c.text.Contains("\"\""), "빈 말이 없음 " + c.title);
            if (c.picture != null) Check(File.Exists($"{root}/Resources/PixelArt/{c.picture}.png"), "크레딧 그림 " + c.picture);
        }
        foreach (string f in new[] { "home_keep_gray", "home_gifts", "home_table", "home_c_0", "home_c_1", "home_c_2", "home_c_3", "home_c_4" }) Check(File.Exists($"{root}/Resources/PixelArt/World/{f}.png"), "그림 " + f);
        // 예전 저장
        var old = New(); old.Unlock("ending_seen"); old.ending = null; Ending.Migrate(old, 90);
        Check(old.ending.reply == "stay" && Ending.AllKept(old) && old.ending.partyDay == 91 && !Ending.LetterReady(old, 95), "엔딩을 본 예전 저장은 집들이만 새로");
        var none = New(); none.ending = null; Ending.Migrate(none, 90); Check(none.ending != null && !Ending.Replied(none), "엔딩 전 저장은 그대로");
    }

    // ---------------------------------------------------------------- F-3c: 고추, 소나기, 햅쌀 떡, 배추, 사진첩
    static void AutumnYard()
    {
        var st = new StoryState { season = 3, seasonStartDay = 60 }; AutumnState a = st.autumn;
        int D(int d) => Autumn.DateOf(st, d);
        Autumn.Begin(st, D(1));
        // 말리기
        Check(!Autumn.CanSpread(st, 3) && Autumn.CanSpread(st, 4) && !Autumn.CanSpread(new StoryState { season = 2 }, 8), "고추 네 개부터, 가을에만");
        Check(Autumn.Spread(a, 7) == 6 && a.matOut && !Autumn.CanSpread(st, 8), "짝수로 널음"); a.peppers = 0;
        Check(Autumn.Spread(a, 20) == Autumn.PepperMax, "한 번에 여덟 개");
        Autumn.MatNight(a, false); Autumn.MatNight(a, true); Check(a.sun == 1, "비 온 날은 세지 않음");
        Check(Autumn.TakeInMat(a) && !Autumn.TakeInMat(a) && a.peppers == 8 && a.sun == 1, "걷어도 잃지 않음");
        Autumn.MatNight(a, false); Check(a.sun == 1, "처마 밑에서는 안 마름");
        a.matOut = true; Autumn.MatNight(a, false); Check(!Autumn.PeppersDry(a), "아직 이틀"); Autumn.MatNight(a, false);
        Check(Autumn.PeppersDry(a) && Autumn.TakeInMat(a) && !a.matOut && Autumn.PeppersDry(a) && Autumn.TakePowder(a) == 4 && a.peppers == 0 && Autumn.CanSpread(st, 4), "맑은 사흘 뒤 고춧가루, 다시 널 수 있음");
        Check(ItemDB.Get("Gochugaru").sellPrice <= 2 * ItemDB.Get("Red Pepper").sellPrice, "말려서 버는 장사가 아님");
        // 소나기
        Check(Autumn.Shower(st, D(9), 15) == null && Autumn.Shower(st, D(10), 14) == false && Autumn.Shower(st, D(10), 15) == true && Autumn.Shower(st, D(10), 16) == true && Autumn.Shower(st, D(10), 17) == false, "10일째 3~5시에만");
        foreach (VillagerDef v in VillagerDB.All) st.Get(v.id).met = true;
        Check(!Autumn.GatherNow(st, D(10), 8) && Autumn.GatherNow(st, D(10), 9) && !Autumn.GatherNow(st, D(10), 15) && !Autumn.Away(st, "rosa", D(10), 11) && Autumn.Away(st, "rosa", D(10), 13) && !Autumn.Away(st, "rosa", D(10), 15), "걷는 시간, 한 시부터 다들 모임");
        Check(!Autumn.VillageMats(st, D(1), 12, false) && Autumn.VillageMats(st, D(2), 12, false) && !Autumn.VillageMats(st, D(5), 12, true) && !Autumn.VillageMats(st, D(5), 20, false) && Autumn.VillageMats(st, D(10), 8, false) && !Autumn.VillageMats(st, D(11), 12, false), "마을 멍석이 널린 날");
        int n = 1; while (!Autumn.Gather(a)) n++; Check(n == Autumn.ShowerSteps && !Autumn.GatherNow(st, D(10), 11) && !Autumn.VillageMats(st, D(10), 11, false), "다 걷음");
        // 할머니가 맡긴 고추: 한 번도 안 널었을 때만
        var fresh = new StoryState { season = 3, seasonStartDay = 60 }; Autumn.Begin(fresh, 60);
        Check(Autumn.Shared(fresh, D(8)).Any(g => g.itemName == "Red Pepper" && g.count >= Autumn.PepperMin) && !Autumn.Shared(st, D(8)).Any(g => g.itemName == "Red Pepper"), "널 고추가 없어도 한 번은 해 볼 수 있음");
        Check(D(8) + Autumn.DryDays + 1 < D(Autumn.GimjangDay), "김장 전에 마름");
        // 햅쌀 떡
        Check(!Autumn.CanSteam(st, true, false), "벼 베기 전에는 없음"); a.riceDone = true;
        Check(Autumn.CanSteam(st, true, false) && !Autumn.CanSteam(st, false, false) && !Autumn.CanSteam(st, true, true) && Autumn.Steam(a) == 6, "햅쌀 하나로 여섯 접시");
        var lines = new System.Collections.Generic.HashSet<string>(); int k = 0;
        foreach (VillagerDef v in VillagerDB.All)
        {
            Check(Autumn.CanBring(st, v.id), "떡 " + v.id);
            bool all = Autumn.Bring(a, v.id); k++;
            Check(all == (k == Autumn.TteokHomes) && !Autumn.CanBring(st, v.id), "한 집에 한 접시 " + v.id);
            InLang(Autumn.PlateLine(v.id), "접시 " + v.id); lines.Add(Autumn.PlateLine(v.id));
            ItemStack back = Autumn.PlateBack(v.id); Check(ItemDB.Exists(back.itemName) && back.count > 0, "빈 접시로 돌아오지 않음 " + v.id);
        }
        Check(lines.Count == 6 && !Autumn.CanSteam(st, true, false), "여섯 집이 모두 다른 말, 다 돌면 끝");
        // 배추와 김장
        CropDef cab = CropDB.Get("cabbage");
        Check(cab.harvestItem == "Napa Cabbage" && 2 + cab.daysToMature < Autumn.SaltDay && cab.minSeason == Season.Autumn, "방송 듣고 심으면 김장 전에 거둠");
        Check(Autumn.KimchiMade(new AutumnState()) == Autumn.Kimchi && Autumn.KimchiMade(new AutumnState { myCabbage = 2, myPowder = true }) == Autumn.Kimchi + 2, "내 것이 들어가면 한 포기씩 더");
        // 그림
        foreach (string f in new[] { "Items/napa_cabbage", "Items/cabbage_seedling", "Items/gochugaru", "Items/new_rice_tteok", "Items/cabbage_doenjang_soup", "Items/kimchi_stew", "Crops/cabbage_0", "Crops/cabbage_3", "World/pepper_mat", "World/pepper_mat_0", "World/pepper_mat_1", "World/pepper_basket", "World/village_mat_0", "World/village_mat_1" })
            Check(File.Exists($"{root}/Resources/PixelArt/{f}.png"), "그림 " + f);
        // 사진첩
        Check(Autumn.SharedPhotos(st, D(4)).Count == 0 && Autumn.SharedPhotos(st, D(5)).SequenceEqual(new[] { "grave" }) && Autumn.SharedPhotos(st, D(11)).Count == 3 && Autumn.SharedPhotos(st, D(21)).Count == 6 && Autumn.SharedPhotos(new StoryState { season = 2 }, 90).Count == 0, "가을 사진은 그날이 지난 뒤에");
        string album = File.ReadAllText(Path.Combine(scripts, "AlbumDB.cs")), scenes = File.ReadAllText(Path.Combine(scripts, "AutumnScenes.cs"));
        foreach (string id in Autumn.SharedPhotos(st, D(21)))
            Check(album.Contains($"\"rite\", \"{id}\", \"Photos/") && scenes.Contains($"Album.Report(\"rite\", \"{id}\")"), "앨범과 장면이 같은 사진: " + id);
        Check(Regex.Matches(album, @"Add\(Season\.Autumn,").Count == 6, "가을 사진 여섯 장");
    }

    static void AutumnTests()
    {
        var st = new StoryState { season = Autumn.Season, seasonStartDay = 60 };
        AutumnState a = st.autumn;
        int D(int d) => Autumn.DateOf(st, d);
        Autumn.Begin(st, D(1));
        Check(a.started && st.seasonStartDay == 60, "가을 첫날");
        Autumn.Begin(st, 99); Check(st.seasonStartDay == 60, "한 번만 셈");
        foreach (VillagerDef v in VillagerDB.All) st.Get(v.id).met = true;
        for (int d = 1; d <= 20; d++) { bool rite = new[] { 4, 7, 10, 12, 19, 20 }.Contains(d); Check((Autumn.ForcedRain(st, D(d)) == false) == rite, "절기 날은 맑음 " + d); }
        Check(Autumn.ForcedRain(new StoryState { season = 2, seasonStartDay = 60 }, D(4)) == null, "여름엔 상관없음");

        // 성묘 길
        Check(!Autumn.GraveNow(st, D(3), 10) && Autumn.GraveNow(st, D(4), 9) && !Autumn.GraveNow(st, D(4), 16), "성묘 길 시간");
        Check(VillagerDB.All.All(v => Autumn.Away(st, v.id, D(4), 10)) && !Autumn.Away(st, "rosa", D(4), 17), "벌초에는 다들");
        int n = 0; while (!Autumn.CutWeed(a) && n < 20) n++;
        Check(n + 1 == Autumn.GraveSteps && a.graveDone && !Autumn.CutWeed(a) && a.weeds == Autumn.GraveSteps && !Autumn.GraveNow(st, D(4), 10) && Autumn.GraveClean(st), "벌초 단계");

        // 송편
        Check(Autumn.SongNow(st, D(6), 17) && !Autumn.SongNow(st, D(6), 21) && !Autumn.SongNow(st, D(7), 18), "송편 시간");
        foreach (VillagerDef v in VillagerDB.All) Check(Autumn.Away(st, v.id, D(6), 18) == Autumn.SongGuests.Contains(v.id), "방앗간에 온 이웃: " + v.id);
        Autumn.FinishSong(a, "bean"); Check(!Autumn.SongNow(st, D(6), 18) && a.filling == "bean", "송편은 한 번");

        // 추석
        Check(Autumn.GuestsNow(st, D(7), 10) && !Autumn.GuestsNow(st, D(7), 18) && !Autumn.GuestsNow(st, D(8), 12), "손님은 추석 낮에만");
        Check(Autumn.Away(st, "mina", D(7), 11) && !Autumn.Away(st, "theo", D(7), 11) && !Autumn.Away(st, "hangyeol", D(7), 11) && Autumn.Away(st, "hangyeol", D(7), 15), "미나는 부모님 곁, 한결은 오후에 감나무 집");
        Check(!Autumn.LetterNow(st, D(7), 13) && Autumn.LetterNow(st, D(7), 14) && !Autumn.LetterNow(st, D(7), 18), "편지 시간");
        a.letterGiven = a.sawLetter = true; Check(!Autumn.LetterNow(st, D(7), 15) && Autumn.SonHere(st, D(7), 15), "편지는 한 번, 아들은 저녁까지");
        Check(!Autumn.MoonNow(st, D(7), 17) && Autumn.MoonNow(st, D(7), 18) && !Autumn.MoonNow(st, D(7), 22) && Autumn.MoonNight(st, D(7), 23) && Autumn.HouseLit(st, D(7), 23) && !Autumn.HouseLit(st, D(8), 20), "달맞이와 하룻밤 불빛");
        Check(Autumn.MoonLines(st).Length == 1, "고른 말이 없으면 한 줄"); foreach (string l in Autumn.MoonLines(st)) InLang(l, "달 아래 (없음)");
        st.rites.wish = "rest"; st.spring.hope = "ask"; st.summer.washed = "hurry"; st.summer.dyeWish = "stay";
        Check(Autumn.MoonLines(st).Length == 5, "네 가지가 다 돌아옴"); foreach (string l in Autumn.MoonLines(st)) InLang(l, "달 아래");
        a.moonDone = true; Check(!Autumn.MoonNow(st, D(7), 19) && !Autumn.Away(st, "rosa", D(7), 19), "달맞이는 한 번");
        InLang(Autumn.Morning(st, D(8)), "추석 다음 아침"); Check(Autumn.Morning(st, D(9)) == null, "그다음 날은 조용함");

        // 벼 베기
        Check(Autumn.RiceNow(st, D(12), 9) && !Autumn.RiceNow(st, D(12), 17) && !Autumn.PaddyCut(st), "벼 베기 시간");
        n = 0; while (!Autumn.CutRice(a) && n < 20) n++;
        Check(n + 1 == Autumn.RiceSteps && Autumn.PaddyCut(st), "벼 베기 단계, 논이 비워짐");
        foreach (string h in Spring.HopeIds) InLang(Autumn.HopeGrown(h), "자란 바람 " + h); InLang(Autumn.HopeGrown(null), "자란 바람 (없음)");
        Check(Spring.HopeIds.Select(Autumn.HopeGrown).Distinct().Count() == Spring.HopeIds.Length, "바람마다 다른 말");

        // 김장과 한 해의 끝
        Check(Autumn.SaltNow(st, D(19), 10) && !Autumn.SaltNow(st, D(20), 10), "절이는 날");
        n = 0; while (!Autumn.Salt(a) && n < 20) n++; Check(n + 1 == Autumn.SaltSteps && a.saltDone, "절이기 단계");
        Check(Autumn.GimjangNow(st, D(20), 10) && !Autumn.GimjangNow(st, D(20), 17) && !Autumn.YearDone(st) && !SeasonPacing.Closed(Season.Autumn, st, D(40)), "김장 전에는 한 해가 안 끝남");
        n = 0; while (!Autumn.Stuff(a) && n < 20) n++; Check(n + 1 == Autumn.GimjangSteps && !a.gimjangDone && Autumn.Stuff(a) && a.stuffed == Autumn.GimjangSteps, "속을 다 넣어도 편지까지 써야 끝 (중간에 나가면 다시 이어짐)");
        InLang(SeasonPacing.NextText(Season.Autumn, st, D(3)), "일지: 김장까지");
        Autumn.FinishGimjang(a, "rest", D(20));
        Check(Autumn.YearDone(st) && Autumn.JarBuried(st) && !Autumn.CanWriteAlone(st) && !Autumn.GimjangNow(st, D(20), 12) && SeasonPacing.Closed(Season.Autumn, st, D(20)), "김장으로 한 해가 끝남");
        InLang(SeasonPacing.NextText(Season.Autumn, st, D(21)), "일지: 한 해가 끝남");
        while (!Autumn.Gather(a)) { }
        Check(Autumn.Morning(st, D(21)) == null && Autumn.Shared(st, D(21)).Count == 0, "다 했으면 놓친 일 없음");

        // 아무것도 안 해도 벌 없이
        var idle = new StoryState { season = Autumn.Season, seasonStartDay = 60 }; Autumn.Begin(idle, 60);
        var gifts = new System.Collections.Generic.List<string>();
        for (int d = 2; d <= 22; d++)
        {
            foreach (ItemStack g in Autumn.Shared(idle, D(d))) { gifts.Add(g.itemName); Check(ItemDB.Get(g.itemName) != null, "나눔 " + g.itemName); }
            string line = Autumn.Morning(idle, D(d));
            Check((line != null) == new[] { 5, 7, 8, 11, 13, 20, 21 }.Contains(d), "놓친 일의 쪽지 " + d); if (line != null) InLang(line, "쪽지 " + d);
        }
        Check(gifts.SequenceEqual(new[] { "Persimmon", "Songpyeon", "Red Pepper", "New Rice", "Kimchi" }), "놓친 날마다 이웃이 한 번씩 나눔");
        Check(Autumn.YearDone(idle) && idle.autumn.letterGiven && Autumn.CanWriteAlone(idle), "놓쳐도 한 해가 끝나고, 편지는 혼자 쓸 수 있음");
        Autumn.WriteAlone(idle.autumn, "call", D(25)); Check(!Autumn.CanWriteAlone(idle), "편지는 한 번");

        // 예전 가을 저장: 불러온 날부터 다시
        var old = new StoryState { season = Autumn.Season, seasonStartDay = 60 };
        Check(Autumn.Morning(old, 95) == null && Autumn.Shared(old, 95).Count == 0, "시작 전에는 놓친 일도 없음");
        Autumn.Begin(old, 95); Check(Autumn.Day(old, 95) == 1 && Autumn.Morning(old, 96) == null, "예전 저장은 오늘이 1일째");
        Autumn.Begin(new StoryState { season = 2 }, 5);

        foreach (string id in Autumn.FillingIds) { InLang(Autumn.FillingText(id), "송편 소 " + id); InLang(Autumn.FillingLine(id), "송편 말 " + id); }
        foreach (string id in Autumn.LetterIds) InLang(Autumn.LetterText(id), "내년의 나에게 " + id);
        var fresh = new StoryState { season = Autumn.Season, seasonStartDay = 60 };
        for (int d = 1; d <= 22; d++) { string b = Autumn.Broadcast(fresh, D(d)); Check((b != null) == new[] { 2, 3, 4, 5, 6, 7, 10, 11, 12, 13, 17, 19, 20, 21 }.Contains(d), "방송 " + d); if (b != null) InLang(b, "방송 " + d); }
        Check(VillageRumor.Look("houseA", 3, new[] { "letter_kept", "letter_given" })[0].ko.Contains("문패"), "편지가 닿은 뒤의 감나무 집");
        foreach (string item in new[] { "Songpyeon", "New Rice", "Bowl of New Rice", "Kimchi" })
            Check(ItemDB.Get(item) != null && File.Exists($"{root}/Resources/PixelArt/Items/{item.ToLower().Replace(' ', '_')}.png"), "아이템 " + item);
        foreach (string art in new[] { "World/grave_weedy", "World/grave_weedy_gray", "World/grave_clean", "World/grave_weeds", "World/songpyeon_tray", "World/rice_ripe", "World/rice_sheaf", "World/paddy_cut", "World/housea_lit", "World/gimjang_salt", "World/gimjang_table", "World/kimchi_jar", "World/chuseok_moon" }
                 .Concat(new[] { "minamom", "minadad", "daughter", "houseson" }.SelectMany(g => new[] { $"Villagers/{g}_1", $"Villagers/{g}_3" })))
            Check(File.Exists($"{root}/Resources/PixelArt/{art}.png"), "그림 " + art);
    }

    static void SpringTests()
    {
        var st = new StoryState { season = Spring.Season, seasonStartDay = 20 };
        int day1 = st.seasonStartDay;
        Check(Spring.IsSpring(st) && Spring.Day(st, day1) == 1, "봄 첫날");
        Check(!Spring.CanWaterPaddy(st, day1 + Spring.WaterFrom - 2) && Spring.CanWaterPaddy(st, day1 + Spring.WaterFrom - 1), "논물은 정해진 날부터");
        int steps = 0; while (!Spring.WaterStep(st.spring) && steps < 20) steps++;
        Check(steps + 1 == Spring.WaterSteps, "논물 대기 단계 수");
        int sowDay = day1 + Spring.SeedFrom - 1;
        Check(Spring.CanSow(st, sowDay), "볍씨 뿌리기");
        Spring.Sow(st.spring, sowDay);
        Check(!Spring.CanSow(st, sowDay), "한 번만 뿌림");
        for (int k = 0; k < Spring.SeedWaterNeeded; k++) Spring.WaterSeedbed(st.spring, sowDay + k);
        Check(Spring.SeedStage(st.spring, sowDay + Spring.SeedGrowDays) > Spring.SeedStage(st.spring, sowDay), "모판이 자람");
        int samjit = day1 + Spring.SamjitDay - 1;
        Check(Spring.SamjitToday(st, samjit) && Spring.SamjitNow(st, samjit, Spring.SamjitFrom) && !Spring.SamjitNow(st, samjit, Spring.SamjitUntil), "삼짇날 시간");
        Spring.FinishSamjit(st.spring, "rosa");
        Check(Spring.ThanksDue(st.spring, "rosa") && !Spring.ThanksDue(st.spring, "theo"), "화전 받은 이웃의 인사");
        int monaegi = day1 + Spring.MonaegiDay - 1;
        Check(!Spring.MonaegiToday(st, monaegi - 1) && Spring.MonaegiNow(st, monaegi, Spring.MonaegiFrom), "모내기 날");
        int planted = 0; while (!Spring.Plant(st.spring) && planted < 50) planted++;
        Check(planted + 1 == Spring.PlantSteps, "모내기 포기 수");
        foreach (string h in Spring.HopeIds) InLang(Spring.HopeText(h), "모와 심는 바람 " + h);
        for (int s = 0; s < 4; s++) InLang(Spring.SeedText(s), "모판 모습 " + s);
        Spring.FinishMonaegi(st.spring, Spring.HopeIds[0]);
        Check(!Spring.MonaegiToday(st, monaegi + 1), "모내기는 한 번");
    }

    // ---------------------------------------------------------------- 겨울 절기: 동지 팥죽, 정월대보름
    static void RiteTests()
    {
        var r = new RiteState();
        Check(!Rites.DongjiWindow(Rites.DongjiPrepFrom - 1) && Rites.DongjiWindow(Rites.DongjiDay), "동지 준비 기간");
        int n = 0; while (!Rites.PrepStep(r) && n < 10) n++;
        Check(n + 1 == Rites.PrepSteps && Rites.CanTakePot(r, Rites.DongjiDay) && !Rites.CanTakePot(r, Rites.DongjiDay - 1), "팥죽 솥");
        Check(!Rites.DongjiPassed(r, Rites.DongjiDay), "동지 당일은 아직 지나지 않음");
        Check(Rites.WoodNeeded(true) <= Rites.WoodNeeded(false), "도움을 받으면 나무가 덜 듦");
        r.boreumDay = 12; Check(!Rites.ByTheFire(r, 12, 20), "태우기 전");
        var said = new HashSet<string>();
        foreach (string who in Rites.FireTalkers) foreach (bool again in new[] { false, true }) { string line = Rites.FireLine(who, again); if (line != null) said.Add(line); }
        Check(said.Count == 12 && Rites.FireLine("hangyeol", false) == null, "불가의 한마디: 사람마다, 해마다 다름");
        Check(Rites.HoldSpring(r), "대보름 전에는 봄이 오지 않음");
        Rites.Finish(r);
        Check(!Rites.HoldSpring(r), "대보름이 끝나면 봄");
        Check(Rites.ByTheFire(r, 12, 19) && Rites.ByTheFire(r, 12, 23) && !Rites.ByTheFire(r, 12, 18) && !Rites.ByTheFire(r, 13, 20), "태운 밤은 다들 불가에");
        foreach (string id in Rites.MemoryIds) { InLang(Rites.MemoryText(id), "동지 기억 " + id); InLang(Rites.MemoryDiary(id), "동지 기억 일기 " + id); }
        foreach (string id in Rites.BurnIds) { InLang(Rites.BurnText(id), "달집에 넣을 것 " + id); InLang(Rites.BurnLine(id), "달집 한 줄 " + id); }
        foreach (string id in Rites.WishIds) { InLang(Rites.WishText(id), "소원 " + id); InLang(Rites.WishKeptLine(id), "소원 지킴 " + id); }
        foreach (string who in Rites.Neighbors4) InLang(Rites.DongjiLine(who), "팥죽 받은 이웃 " + who);
    }

    // ---------------------------------------------------------------- 소리 규칙
    static void Sounds()
    {
        Check(SoundRules.Night(20f) && SoundRules.Night(3f) && !SoundRules.Night(12f), "밤 시간");
        Check(SoundRules.Step(true, true) == "step_floor" && SoundRules.Step(false, true) == "step_snow" && SoundRules.Step(false, false) == "step_dirt", "발소리");
        Check(SoundRules.EatSound(10, 30) == "gulp" && SoundRules.EatSound(30, 10) == "eat", "먹는 소리");
        Check(SoundRules.FireVolume(0f) > SoundRules.FireVolume(3f) && SoundRules.FireVolume(10f) == 0f, "불소리는 가까울수록 큼");
        Check(SoundRules.WindVolume(false, true, true, false, 12f) < SoundRules.WindVolume(true, false, true, false, 12f) && SoundRules.WindVolume(true, false, false, false, 12f) == 0f, "바람 소리: 방 안에선 작게, 겨울에만");
    }

    // ---------------------------------------------------------------- 맵 파일 (Resources/Maps)
    static void Maps()
    {
        foreach (string path in Directory.GetFiles(Path.Combine(root, "Resources", "Maps"), "*.json"))
        {
            string name = Path.GetFileNameWithoutExtension(path);
            JsonElement doc = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            if (doc.TryGetProperty("rows", out JsonElement rowsEl))
            {
                string[] rows = rowsEl.EnumerateArray().Select(e => e.GetString()).ToArray();
                Check(rows.Length > 0 && rows.All(r => r.Length == rows[0].Length), $"맵 {name}: 줄 길이가 같음");
            }
            if (doc.TryGetProperty("anchors", out JsonElement an) && an.ValueKind == JsonValueKind.Array)
            {
                var names = an.EnumerateArray().Where(a => a.TryGetProperty("name", out _)).Select(a => a.GetProperty("name").GetString()).ToList();
                Check(names.Distinct().Count() == names.Count, $"맵 {name}: 자리 이름이 겹치지 않음");
            }
        }
    }

    // ---------------------------------------------------------------- 농장의 나무와 돌: 몸이 막히므로 다른 [E] 자리나 모내기 줄과 겹치면 안 됨
    static void FarmGathering()
    {
        var doc = JsonDocument.Parse(File.ReadAllText(root + "/Resources/Maps/farm.json")).RootElement;
        string[] rows = doc.GetProperty("rows").EnumerateArray().Select(e => e.GetString()).ToArray();
        int ox = doc.GetProperty("originX").GetInt32(), oy = doc.GetProperty("originY").GetInt32();
        var spots = new List<(char kind, double x, double y)>();
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
                if (rows[r][c] == 'T' || rows[r][c] == 'r') spots.Add((rows[r][c], ox + c + 0.5, oy - 1 - r));
        Check(spots.Count(s => s.kind == 'T') == 9 && spots.Count(s => s.kind == 'r') == 5, "farm has 9 trees and 5 stones");
        var anchors = doc.GetProperty("anchors").EnumerateArray().ToDictionary(a => a.GetProperty("name").GetString(), a => (x: a.GetProperty("x").GetDouble(), y: a.GetProperty("y").GetDouble()));
        foreach (string need in new[] { "door", "well", "storage", "seedbed", "sluice", "monaegi", "daljip", "starvine", "start" })
            Check(anchors.ContainsKey(need), "farm anchor " + need);
        foreach (var s in spots)
        {
            foreach (var a in anchors)
                Check(Math.Sqrt((s.x - a.Value.x) * (s.x - a.Value.x) + (s.y - a.Value.y) * (s.y - a.Value.y)) > 2.1, $"{s.kind} at {s.x},{s.y} is clear of {a.Key}");
            Check(!(s.x > 2.6 && s.x < 10.8 && s.y < -6.2 && s.y > -7.5), $"{s.kind} at {s.x},{s.y} is not in the planting line");
            foreach (var a in doc.GetProperty("arrivals").EnumerateArray())
                Check(Math.Abs(s.x - a.GetProperty("x").GetDouble()) > 1 || Math.Abs(s.y - a.GetProperty("y").GetDouble()) > 1, $"{s.kind} at {s.x},{s.y} is clear of the arrival from {a.GetProperty("from").GetString()}");
        }
    }

    // ---------------------------------------------------------------- V-1: 넓어진 마을 (Maps/market.json, VillageGrid, VillageRumor)
    static void Village()
    {
        var vdoc = JsonDocument.Parse(File.ReadAllText(root + "/Resources/Maps/market.json")).RootElement;
        string[] vrows = vdoc.GetProperty("rows").EnumerateArray().Select(e => e.GetString()).ToArray();
        int vox = vdoc.GetProperty("originX").GetInt32(), voy = vdoc.GetProperty("originY").GetInt32();
        Check(vrows.Length == 16 && vrows.All(r => r.Length == 37) && vox == -9 && voy == 5, "village map 37 x 16 from (-9, 5)");
        Check(Math.Abs(vdoc.GetProperty("artCenterX").GetDouble() - VillageGrid.ArtCenterX) < 0.01 && Math.Abs(vdoc.GetProperty("artCenterY").GetDouble() - VillageGrid.ArtCenterY) < 0.01, "village art centre matches VillageGrid");
        Func<float, float, bool> walk = (x, y) => VillageGrid.Walkable(vrows, vox, voy, x, y);
        // every old market spot is still where it was, and still walkable
        var old = new (float x, float y, string what)[] {
            (-7.6f, -3.6f, "arrival from the farm"), (-8.5f, 0f, "farm portal"), (-5.8f, 1.9f, "mill door"), (7.51f, 1.9f, "store door"), (6.85f, -3.25f, "hall door"),
            (-5.8f, 1.35f, "mill exit"), (7.51f, 1.4f, "store exit"), (6.85f, -3.55f, "hall exit"), (3.92f, 1.4f, "stall note"), (4.6f, -0.6f, "tap front"),
            (-7.8f, 0.95f, "steamer"), (1.15f, 0.85f, "forge"), (4.35f, -3.35f, "briquettes"), (2.6f, -2.2f, "haggler"), (8.7f, 1.15f, "evening seat"), (-4.2f, -2.5f, "donation box front") };
        foreach (var o in old) Check(walk(o.x, o.y), "old market spot walkable: " + o.what);
        bool oldClear = true;
        for (float x = -9f; x <= VillageGrid.OldRight; x += 0.25f)
            for (float y = VillageGrid.OldBottom; y < VillageGrid.ShopFront - 0.01f; y += 0.25f)
                if (!walk(x, y)) oldClear = false;
        Check(oldClear, "no new walls inside the old market (below the shop fronts)");
        Check(!walk(0f, 2.5f) && !walk(11.26f, 2.6f), "shop row blocks above the shop fronts");
        // reach every look spot from the farm arrival; the far bank only over the stepping stones
        Func<string[], HashSet<(int, int)>> flood = rows =>
        {
            var seen = new HashSet<(int, int)>(); var q = new Queue<(int, int)>();
            (int, int) start = ((int)Math.Round(-7.6 * 4), (int)Math.Round(-3.6 * 4)); seen.Add(start); q.Enqueue(start);
            while (q.Count > 0)
            {
                var (cx, cy) = q.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (cx + dx, cy + dy);
                    if (seen.Contains(n) || !VillageGrid.Walkable(rows, vox, voy, n.Item1 / 4f, n.Item2 / 4f)) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
            return seen;
        };
        var reach = flood(vrows);
        Func<HashSet<(int, int)>, float, float, bool> near = (set, x, y) => set.Any(p => Math.Abs(p.Item1 / 4f - x) <= 0.75f && Math.Abs(p.Item2 / 4f - y) <= 0.75f);
        var anchors = vdoc.GetProperty("anchors").EnumerateArray().ToDictionary(a => a.GetProperty("name").GetString(), a => (x: (float)a.GetProperty("x").GetDouble(), y: (float)a.GetProperty("y").GetDouble()));
        foreach (var id in new[] { "jeongja", "tree", "busbench", "stationery", "houseA", "houseB", "laundry", "bridge", "jangseung", "schoolsign" })
            Check(anchors.ContainsKey(id) && near(reach, anchors[id].x, anchors[id].y), "village spot reachable: " + id);
        Check(near(reach, 5f, -10.5f) && near(reach, 15f, -10.5f), "far bank reachable over the stepping stones");
        var noStones = vrows.Select(r => r.Replace('S', '~')).ToArray();
        Check(!near(flood(noStones), 15f, -10.5f), "without the stepping stones the creek can't be crossed");
        Check(anchors.ContainsKey("lampGround") && anchors.ContainsKey("busLight"), "village night light anchors");
        foreach (var s in new[] { "", "_winter", "_spring", "_summer", "_autumn" })
            Check(File.Exists($"{root}/Resources/PixelArt/World/bg_village{s}.png"), "village art bg_village" + s);
        using (var img = File.OpenRead($"{root}/Resources/PixelArt/World/bg_village.png"))
        {
            var hdr = new byte[24]; img.Read(hdr, 0, 24);
            int w = (hdr[16] << 24) | (hdr[17] << 16) | (hdr[18] << 8) | hdr[19], h = (hdr[20] << 24) | (hdr[21] << 16) | (hdr[22] << 8) | hdr[23];
            Check(w == 1184 && h == 512, "village art is 1184 x 512 (37 x 16 units)");
        }
        // what the pyeong-sang hears
        var f = new VillageRumor.Facts { season = 0, day = 5, boreumIn = -1, samjitIn = -1, monaegiIn = -1, danoIn = -1, monsoonIn = -1, boknalIn = -1, chuseokIn = -1, gimjangIn = -1 };
        for (int sea = 0; sea < 4; sea++) for (int dd = 0; dd < 9; dd++)
        {
            f.season = sea; f.day = dd; var l = VillageRumor.Pick(f);
            Check(!string.IsNullOrEmpty(l.en) && !string.IsNullOrEmpty(l.ko) && IsKo(l.ko) && !IsKo(l.en), $"rumour s{sea} d{dd} in both languages");
        }
        f.season = 0; f.snowing = true; f.day = 0; Check(VillageRumor.Pick(f).ko.Contains("버스"), "snow: the bus didn't come");
        f.snowing = false; f.boreumIn = 0; Check(VillageRumor.Pick(f).ko.Contains("부럼"), "daeboreum day: bureom");
        f.boreumIn = 2; Check(VillageRumor.Pick(f).ko.Contains("2일"), "daeboreum in 2 days");
        f.boreumIn = -1; f.season = 1; f.monaegiIn = 1; Check(VillageRumor.Pick(f).ko.Contains("모내기"), "rice planting soon");
        f.monaegiIn = -1; f.marketTomorrow = true; Check(VillageRumor.Pick(f).ko.Contains("장"), "market tomorrow");
        f.marketTomorrow = false; f.season = 2; f.danoIn = 1; Check(VillageRumor.Pick(f).ko.Contains("단오"), "dano soon"); f.danoIn = -1;
        f.monsoonIn = 1; Check(VillageRumor.Pick(f).ko.Contains("무릎"), "monsoon soon"); f.monsoonIn = -1;
        f.boknalIn = 0; Check(VillageRumor.Pick(f).ko.Contains("복날"), "boknal"); f.boknalIn = -1;
        f.season = 3; f.chuseokIn = 2; Check(VillageRumor.Pick(f).ko.Contains("손주"), "chuseok soon"); f.chuseokIn = -1;
        f.gimjangIn = 1; Check(VillageRumor.Pick(f).ko.Contains("포기"), "gimjang soon"); f.gimjangIn = -1;
        Check(VillageRumor.BusState(6, 55, false) == 0 && VillageRumor.BusState(7, 15, false) == 1 && VillageRumor.BusState(9, 0, false) == -1 && VillageRumor.BusState(7, 0, true) == -1, "bus: due, just gone, none, none in snow");
        Check(VillageRumor.Timetable(7, 15, false).ko.Contains("지나갔") && VillageRumor.Timetable(12, 0, true).ko.Contains("운행 안 함"), "timetable lines");
        foreach (var spot in VillageRumor.LookSpots) for (int sea = 0; sea < 4; sea++)
        {
            var ls = VillageRumor.Look(spot, sea);
            Check(ls.Length > 0 && ls.All(l => l.en.Length > 0 && IsKo(l.ko) && !IsKo(l.en)), $"look {spot} season {sea}");
        }
        Check(SoundRules.CreekVolume(true, SoundRules.CreekDistance(-9.5f), false) > 0.5f && SoundRules.CreekVolume(true, SoundRules.CreekDistance(-2f), false) == 0f
              && SoundRules.CreekVolume(true, 0f, true) < 0.15f && SoundRules.CreekVolume(false, 0f, false) == 0f, "creek: loud at the water, quiet far away, hushed under ice, not indoors");
        Check(File.Exists($"{root}/Resources/Audio/Ambience/amb_creek.ogg"), "creek sound");
    }

    // ---------------------------------------------------------------- 아무 날도 아닌 날 (겨울 장면 넷)
    static void SmallWinter()
    {
        StoryState New(bool met) { var n = new StoryState(); foreach (VillagerDef v in VillagerDB.All) n.Get(v.id).met = met; return n; }

        // 날마다 다 보는 사람: 네 장면이 정해진 날에 한 번씩
        StoryState s = New(true);
        var days = new List<string>();
        bool snow = false;
        for (int d = 1; d <= 14; d++)
        {
            bool now = SmallDays.ForcedSnow(s, d) ?? false;
            string id = SmallDays.Morning(s, d, snow, now);
            snow = now;
            if (id == null) continue;
            days.Add(d + ":" + id);
            Check(!SmallDays.Seen(s, id), "안 본 장면만 옴: " + id);
            SmallDays.See(s, id);
        }
        Check(string.Join(" ", days) == "4:tofu 6:lane 8:dark 10:tap", "겨울 장면 날짜: " + string.Join(" ", days));

        // 날씨가 어떻든: 하루 걸러 하나보다 잦지 않고, 동지와 대보름에는 없고, 눈 온 다음 날 갠 아침에만 길을 쓺
        for (int seed = 0; seed < 200; seed++)
        {
            var rng = new Random(seed);
            s = New(true);
            s.rites.boreumDay = 12 + seed % 5;
            int last = -9;
            snow = false;
            for (int d = 1; d <= 20; d++)
            {
                bool now = SmallDays.ForcedSnow(s, d) ?? rng.NextDouble() < 0.3;
                string id = SmallDays.Morning(s, d, snow, now);
                if (id != null)
                {
                    if (d < SmallDays.First || d - last < SmallDays.Gap || d == Rites.DongjiDay || d == s.rites.boreumDay || (id == "lane" && (!snow || now)))
                        Check(false, $"겨울 장면 규칙 어김: 씨앗 {seed}, {d}일째 {id}");
                    last = d;
                    if (rng.Next(2) == 0) SmallDays.See(s, id);
                }
                snow = now;
            }
            Check(s.small.came.Count == 4, $"네 장면이 다 한 번은 옴 (씨앗 {seed})");
        }
        Check(Enumerable.Range(1, 14).All(d => SmallDays.Morning(New(false), d, true, false) == null), "아무도 만나지 않았으면 장면이 없음");
        s = New(true); s.season = s.highestSeason = 1;
        Check(SmallDays.Morning(s, 40, true, false) == null && SmallDays.ForcedSnow(s, 5) == null, "겨울 장면은 봄에 없음");
        s = New(true); s.rites.boreumDone = true;
        Check(SmallDays.Morning(s, 14, true, false) == null, "대보름이 지나면 없음");
        s.small = null;                                                      // 예전 저장 파일
        Check(SmallDays.Morning(s, 14, true, false) == null && !SmallDays.Dark(s, 14, 20), "예전 저장 파일도 괜찮음");

        // 이웃은 그 시간에만 자리를 비우고, 다 보고 떠나면 돌아감
        s = New(true); SmallDays.Set(s, "tap", 10);
        Check(SmallDays.Away(s, "theo", 10, 8) && !SmallDays.Away(s, "theo", 10, 12) && !SmallDays.Away(s, "theo", 11, 8) && !SmallDays.Away(s, "rosa", 10, 8), "언 수도: 동수 아저씨만, 그날 아침에만");
        Check(SmallDays.Frozen(s, 10, 8) && !SmallDays.Frozen(s, 10, 12), "수도는 낮이면 저절로 녹음");
        SmallDays.See(s, "tap");
        Check(!SmallDays.Frozen(s, 10, 8) && SmallDays.Away(s, "theo", 10, 8), "다 봐도 떠나기 전까지는 그 자리");
        s.small.left = true;
        Check(!SmallDays.Away(s, "theo", 10, 8), "떠나면 평소 자리로");
        s = New(true); SmallDays.Set(s, "dark", 8);
        Check(!SmallDays.Dark(s, 8, 19) && SmallDays.Dark(s, 8, 20) && !SmallDays.Dark(s, 8, 24) && !SmallDays.Away(s, "rosa", 8, 19) && !SmallDays.Away(s, "mayor", 8, 21), "정전은 여덟 시부터, 그 전에는 마실 그대로");
        SmallDays.See(s, "dark");
        Check(!SmallDays.Dark(s, 8, 21), "이야기가 끝나면 불이 들어옴");

        // 글: 만나지 않은 이웃은 말하지 않음. 일기에는 그날 한 줄
        InLang(SmallDays.DarkNotice, "정전 알림"); InLang(SmallDays.VendorName, "두부 장수"); InLang(SmallDays.PopperName, "뻥튀기 아저씨");
        foreach (string id in SmallDays.Winter.Concat(SmallDays.Spring4))
        {
            var talk = SmallDays.Talk(id, w => true);
            Check(talk.Count >= 4 && talk.Count <= 8, $"{id}: 짧은 장면 ({talk.Count}줄)");
            foreach (var l in talk) InLang(l.Value, id + " 대사");
            Check(SmallDays.Talk(id, w => false).All(l => l.Key == null || l.Key == "vendor" || l.Key == "popper"), id + ": 못 만난 이웃은 말하지 않음");
            InLang(SmallDays.Hint(id, false), id + " 안내"); if (id != "tap") InLang(SmallDays.After(id), id + " 뒤"); InLang(SmallDays.Diary(id), id + " 일기");
            string note = SmallDays.Diary(id);
            Check(DayDiary.Lines(new DayFacts { smallNote = note }, 4).Any(l => l.Contains(note)), id + ": 일기에 남음");
            Check(!DayDiary.Lines(new DayFacts(), 4).Any(l => l.Contains(note)), id + ": 못 본 날 일기에는 없음");
        }
        foreach (string key in new[] { "tofu_man", "tofu_cart", "yard_broom", "kettle_out", "swept_lane", "candle_fire_0", "candle_fire_1",
                                       "pop_man", "pop_machine", "pop_steam", "popped_rice", "ears_player", "ears_rosa_0", "ears_rosa_3", "ears_mina_0", "ears_mina_3",
                                       "quilt_tub_back", "quilt_tub_front", "quilt_line", "swallow_nest", "nest_board", "swallow_0", "swallow_1", "swallow_2", "barber_cloth" })
            Check(File.Exists($"{root}/Resources/PixelArt/World/{key}.png") && File.Exists($"{root}/Resources/PixelArt/World/{key}.png.meta"), "그림: " + key);
    }

    static void SmallSpring()
    {
        StoryState New(int start)
        {
            var n = new StoryState { season = 1, highestSeason = 1, seasonStartDay = start };
            n.rites.boreumDone = true;
            foreach (VillagerDef v in VillagerDB.All) n.Get(v.id).met = true;
            foreach (string id in SmallDays.Winter) n.small.came.Add(id);
            return n;
        }

        // 비가 30%일 때: 규칙을 지키는지, 얼마나 보게 되는지
        int all = 0, total = 0;
        const int Runs = 1000;
        for (int seed = 0; seed < Runs; seed++)
        {
            var rng = new Random(seed);
            StoryState s = New(13 + seed % 5);
            int last = -9, got = 0;
            for (int sd = 1; sd <= 24; sd++)
            {
                int day = s.seasonStartDay + sd - 1;
                bool wet = rng.NextDouble() < 0.3;
                string id = SmallDays.Morning(s, day, false, wet);
                if (id == null) continue;
                if (wet || sd <= Spring.SamjitDay || sd >= Spring.MonaegiDay || day - last < SmallDays.Gap || Array.IndexOf(SmallDays.Spring4, id) < 0 || (MarketState.IsMarketDay(day)))
                    Check(false, $"봄 장면 규칙 어김: 씨앗 {seed}, 봄 {sd}일째 {id}");
                last = day; got++;
                SmallDays.See(s, id);
            }
            total += got;
            if (got == 4) all++;
        }
        Console.WriteLine($"  봄 장면: 평균 {(float)total / Runs:0.0}개, 넷 다 오는 봄 {all * 100 / Runs}%");
        Check(total >= Runs * 3, "봄마다 평균 세 장면은 옴");

        // 제비집은 여름까지, 받침은 본 뒤나 다음 날부터
        StoryState t = New(13);
        Check(!SmallDays.Nest(t), "오기 전에는 둥지 없음");
        SmallDays.Set(t, "swallow", 21);
        Check(SmallDays.Nest(t) && !SmallDays.Board(t, 21) && SmallDays.Board(t, 22), "못 봐도 다음 날이면 판자가 달려 있음");
        SmallDays.See(t, "swallow");
        Check(SmallDays.Board(t, 21), "보면 바로");
        t.season = 2; Check(SmallDays.Nest(t), "여름에도 둥지");
        t.season = 3; Check(!SmallDays.Nest(t), "가을이면 떠남");

        // 이발하는 동안만 가게를 비움
        t = New(13); SmallDays.Set(t, "haircut", 27);
        Check(SmallDays.Away(t, "myeong", 27, 9) && SmallDays.Away(t, "mayor", 27, 9) && !SmallDays.Away(t, "myeong", 27, 12) && !SmallDays.Away(t, "rosa", 27, 9), "이발: 두 사람만, 오전에만");
        t.Get("myeong").met = false; t.small = new SmallDaysState();
        foreach (string id in new[] { "swallow", "pop", "quilt" }) t.small.came.Add(id);
        foreach (string id in new[] { "swallow", "pop", "quilt" }) SmallDays.See(t, id);
        Check(SmallDays.Morning(t, 25, false, false) == null, "명숙 아주머니를 만나기 전에는 이발 장면이 없음");
        Check(SmallDays.Talk("pop", w => true)[3].Key == "popper" && SmallDays.Talk("pop", w => w != "mina")[3].Key == "popper", "뻥 소리는 네 번째 말에 맞음");
        foreach (string f in new[] { "ppeong", "snip" }) Check(File.Exists($"{root}/Resources/Audio/Sfx/{f}.wav"), "소리: " + f);
    }

    // ---------------------------------------------------------------- 친구 테스트의 플레이 기록
    static void PlayLogTest()
    {
        var log = new PlayLog("");
        Check(!log.On && log.Text.Contains(Loc.T("stays on this computer", "이 컴퓨터에만")), "기록 첫 줄에 어디에 남는지 적음");
        log.Mark("x"); Check(!log.Text.Contains("x ("), "시작 전에는 적지 않음");
        log.Begin(1, true, "0.5.0");
        for (int i = 0; i < 400; i++) log.Tick(1f, true, 1, 8, "farm");
        log.Mark("bowl");
        Check(log.Text.Contains("bowl") && log.Text.Contains(PlayLog.Time(400f)), "처음 해낸 일과 걸린 시간");
        log.Tick(1f, true, 2, 6, "farm");
        Check(log.Text.Contains(Loc.T("Day 1: 6m 40s", "1일째: 6분 40초")), "하루에 걸린 시간");
        for (int i = 0; i < 300; i++) log.Tick(1f, false, 2, 9, "village");
        string last = log.Text.TrimEnd().Split('\n')[^1];
        Check(last.Contains("village") && last.Contains(PlayLog.Time(461f)) && last.Contains(PlayLog.Time(240f)), "끝줄: 자리, 논 시간, 자리 비운 시간 " + last);
        string before = log.Text; log.End();
        Check(log.Text == before && !log.On, "갑자기 꺼져도 파일은 끝낸 것과 같음");
        var again = new PlayLog(log.Text);
        again.Begin(2, false, "0.5.0"); again.Tick(1f, true, 2, 9, "farm");
        Check(again.Text.StartsWith(log.Text.TrimEnd()) && again.Text.Contains("== "), "다음에 켜면 뒤에 이어서 적음");
        Check(PlayLog.Time(5f).StartsWith("5") && PlayLog.Time(3700f).StartsWith("1"), "시간 글");
    }

    // ---------------------------------------------------------------- 코드가 부르는 그림·소리 파일이 다 있는지
    static void AssetRefs()
    {
        string res = Path.Combine(root, "Resources");
        var sfx = new HashSet<string>(Directory.GetFiles(Path.Combine(res, "Audio", "Sfx")).Where(p => !p.EndsWith(".meta")).Select(Path.GetFileNameWithoutExtension));
        int art = 0, snd = 0;
        foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
        {
            string src = File.ReadAllText(file), name = Path.GetFileName(file);
            foreach (Match m in Regex.Matches(src, @"PixelArt\.Load\(""([^""{}]+)""\)"))
            {
                art++;
                Check(File.Exists(Path.Combine(res, "PixelArt", m.Groups[1].Value + ".png")), $"그림 파일 ({name}): PixelArt/{m.Groups[1].Value}");
            }
            foreach (Match m in Regex.Matches(src, @"Sfx\.Play\(""([^""{}]+)"""))
            {
                snd++;
                Check(sfx.Contains(m.Groups[1].Value), $"효과음 파일 ({name}): {m.Groups[1].Value}");
            }
        }
        Check(art > 5 && snd > 5, $"그림·소리 부르는 곳을 찾음 ({art}, {snd})");
    }
}
