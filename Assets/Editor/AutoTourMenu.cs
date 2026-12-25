using UnityEditor;
using UnityEditor.SceneManagement;

// 메뉴: 내 작은 농장 > 자동 점검. 게임을 켜고 AutoTour가 스스로 한 바퀴 돌게 함 (에디터 전용)
static class AutoTourMenu
{
    [MenuItem("내 작은 농장/자동 점검")]
    static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!EditorUtility.DisplayDialog("자동 점검",
            "게임이 스스로 돌며 사진을 찍고 오류를 적어요.\n끝날 때까지 Game 창을 가리거나 닫지 말아 주세요.\n\n하던 저장은 건드리지 않아요. 끝나면 결과 폴더가 열려요.", "시작", "취소")) return;
        SessionState.SetBool(AutoTour.Flag, true);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        EditorApplication.isPlaying = true;
    }

    [MenuItem("내 작은 농장/자동 점검", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;
}
