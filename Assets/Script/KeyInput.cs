using UnityEngine;

// 키 입력은 모두 여기로. 출시판에서는 Input.GetKeyDown 그대로이고,
// 에디터에서는 자동 점검(AutoTour)이 한 프레임 동안 키를 대신 누를 수 있음.
public static class KeyInput
{
#if UNITY_EDITOR
    static KeyCode fake;
    static int fakeFrame = -1;

    // 다음 프레임에 한 번 누른 것으로
    public static void Press(KeyCode key) { fake = key; fakeFrame = Time.frameCount + 1; }

    public static bool Down(KeyCode key) => Input.GetKeyDown(key) || (key == fake && Time.frameCount == fakeFrame);
#else
    public static bool Down(KeyCode key) => Input.GetKeyDown(key);
#endif
}
