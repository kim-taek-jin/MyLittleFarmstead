using UnityEditor;
using UnityEditor.SceneManagement;

// 메뉴: 달집 > 자동 점검. 게임을 켜고 AutoTour가 스스로 한 바퀴 돌게 함 (에디터 전용)
static class AutoTourMenu
{
    [MenuItem("달집/자동 점검/한국어")] static void RunKo() => Run("ko", false);
    [MenuItem("달집/자동 점검/영어")] static void RunEn() => Run("en", false);
    [MenuItem("달집/자동 점검/체험판 한국어")] static void DemoKo() => Run("ko", true);
    [MenuItem("달집/자동 점검/체험판 영어")] static void DemoEn() => Run("en", true);
    [MenuItem("달집/자동 점검/체험판 한국어", true)] static bool CanDemoKo() => CanRun();
    [MenuItem("달집/자동 점검/체험판 영어", true)] static bool CanDemoEn() => CanRun();
    [MenuItem("달집/자동 점검/한국어", true)] static bool CanRunKo() => CanRun();
    [MenuItem("달집/자동 점검/영어", true)] static bool CanRunEn() => CanRun();

    static void Run(string language, bool demo)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("자동 점검",
            "게임이 스스로 돌며 사진을 찍고 오류를 적어요.\n끝날 때까지 Game 창을 가리거나 닫지 말아 주세요.\n\n하던 저장은 건드리지 않아요. 끝나면 결과 폴더가 열려요.", "시작", "취소")) return;
        SessionState.SetString(AutoTour.StoreFlag, "");
        SessionState.SetBool(AutoTour.DemoFlag, demo);
        SessionState.SetString(AutoTour.LanguageFlag, language);
        SessionState.SetBool(AutoTour.Flag, true);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.isPlaying = true;
    }

    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    // 상점에 올릴 1920x1080 사진 (F-5c). 언어마다 한 번씩
    [MenuItem("달집/상점 사진 찍기/한국어")] static void StoreKo() => Store("ko");
    [MenuItem("달집/상점 사진 찍기/영어")] static void StoreEn() => Store("en");
    [MenuItem("달집/상점 사진 찍기/한국어", true)] static bool CanStoreKo() => CanRun();
    [MenuItem("달집/상점 사진 찍기/영어", true)] static bool CanStoreEn() => CanRun();

    static void Store(string language)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("상점 사진 찍기",
            "상점에 올릴 만한 장면을 스스로 돌며 찍어요.\n먼저 Game 창 크기를 Full HD (1920x1080)로 골라 주세요.\n끝날 때까지 Game 창을 가리거나 닫지 말아 주세요.\n\n하던 저장은 건드리지 않아요. 끝나면 결과 폴더가 열려요.", "시작", "취소")) return;
        SessionState.SetString(AutoTour.StoreFlag, language);
        SessionState.SetBool(AutoTour.DemoFlag, false);
        SessionState.SetString(AutoTour.LanguageFlag, language);
        SessionState.SetBool(AutoTour.Flag, true);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.isPlaying = true;
    }
}
