using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// 플레이 기록을 저장 폴더의 글 파일에 씀. 친구 테스트용 체험판에서만 (DemoConfig.FriendTest). 인터넷은 쓰지 않음.
public class PlayLogWriter : MonoBehaviour
{
    static PlayLogWriter instance;
    PlayLog log;
    float nextLook, nextSave, since;
    bool touched;
    Vector3 mouse;
    readonly HashSet<string> known = new HashSet<string>();

    static string FilePath => Path.Combine(Application.persistentDataPath, PlayLog.FileName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (instance != null) return;
        var go = new GameObject("[PlayLog]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PlayLogWriter>();
    }

    public static void OpenFolder()
    {
        if (instance != null) instance.Save();
        SaveSystem.OpenFolder();
    }

#if UNITY_EDITOR
    public static string Text => instance != null && instance.log != null ? instance.log.Text : "";   // 자동 점검이 확인함
#endif

    void Update()
    {
        if (Input.anyKey || Input.mousePosition != mouse) { touched = true; mouse = Input.mousePosition; }
        if (Application.isFocused) since += Mathf.Min(Time.unscaledDeltaTime, 1f);
        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.5f;

        DataManager data = DataManager.instance;
        if (!DemoConfig.FriendTest || data == null || GameTimeManager.instance == null) return;
        if (TitleScreen.Open)
        {
            if (log != null && log.On) { log.End(); Save(); }
            since = 0f;
            return;
        }
        int day = GameTimeManager.instance.day;
        if (log == null) log = new PlayLog(ReadOld());
        if (!log.On)
        {
            known.Clear();
            bool fresh = Opening.Open || (day == 1 && !data.story.first.ate);
            foreach (KeyValuePair<string, string> step in Steps(data.story)) known.Add(step.Key);   // 이어하기 전에 이미 한 일
            log.Begin(day, fresh, DemoConfig.Version);
            nextSave = 0f;
        }
        log.Tick(since, touched, day, GameTimeManager.instance.hour, Place());
        since = 0f;
        touched = false;
        foreach (KeyValuePair<string, string> step in Steps(data.story)) if (known.Add(step.Key)) log.Mark(step.Value);
        if (Time.unscaledTime >= nextSave) Save();
    }

    void OnApplicationQuit()
    {
        if (log == null) return;
        log.End();
        Save();
    }

    // 지금까지 해낸 일
    static IEnumerable<KeyValuePair<string, string>> Steps(StoryState s)
    {
        if (s.first.ate) yield return Step("ate", Loc.T("Ate the breakfast on the step", "댓돌의 밥을 먹음"));
        if (s.first.returned) yield return Step("bowl", Loc.T("Found whose bowl it was", "빈 그릇의 주인을 찾음"));
        if (s.jang.fireToday) yield return Step("fire", Loc.T("Lit the kitchen fire", "아궁이에 불을 땜"));
        if (s.first.seeds) yield return Step("seeds", Loc.T("Took the seeds", "씨앗을 받음"));
        if (s.masilCount > 0) yield return Step("masil", Loc.T("Went on the first evening visit", "첫 마실을 감"));
        if (s.rites.dongjiPot) yield return Step("dongji", Loc.T("Carried the solstice porridge", "동지 팥죽을 받음"));
        if (s.rites.boreumDay > 0) yield return Step("date", Loc.T("Daeboreum was announced", "대보름 날이 정해짐"));
        if (s.rites.boreumDone) yield return Step("moon", Loc.T("Finished Daeboreum night", "달집의 밤을 마침"));
        if (s.IsUnlocked("demo_end")) yield return Step("end", Loc.T("Saw the end of the demo", "체험판 끝을 봄"));
    }

    static KeyValuePair<string, string> Step(string id, string text) => new KeyValuePair<string, string>(id, text);

    static string Place()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (InteriorRooms.Inside) return Loc.T("inside a village building", "마을 건물 안");
        if (scene == "Home") return Loc.T("at home", "집 안");
        if (scene == "MiniGame") return Loc.T("haggling", "흥정하는 중");
        Vector2 p = PlayerAction.instance != null ? (Vector2)PlayerAction.instance.transform.position : Vector2.zero;
        string at = scene == "Market" ? Loc.T("village", "마을") : p.x > 300f ? Loc.T("hill", "언덕") : p.x > 240f ? Loc.T("reservoir", "저수지") : p.x > 180f ? Loc.T("forest", "숲") : Loc.T("farm", "농장");
        return $"{at} ({p.x:0}, {p.y:0})";
    }

    static string ReadOld()
    {
        if (Testing) return "";
        try { return File.Exists(FilePath) ? File.ReadAllText(FilePath) : ""; }
        catch (System.Exception e) { Debug.LogWarning("[PlayLog] " + e.Message); return ""; }
    }

    void Save()
    {
        nextSave = Time.unscaledTime + 20f;
        if (log == null || Testing) return;
        try { File.WriteAllText(FilePath, log.Text); }
        catch (System.Exception e) { Debug.LogWarning("[PlayLog] " + e.Message); }
    }

    // 자동 점검 중에는 파일을 건드리지 않음
#if UNITY_EDITOR
    static bool Testing => AutoTour.Running;
#else
    static bool Testing => false;
#endif
}
