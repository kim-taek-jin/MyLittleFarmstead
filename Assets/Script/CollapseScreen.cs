using TMPro;
using UnityEngine;

// 쓰러짐 화면: 어느 장면에서든 같은 창. [일어나기]를 누르면 마지막 저장(마지막 아침)에서 다시 시작합니다.
public class CollapseScreen : MonoBehaviour
{
    const int Order = 512;            // 대화, 안내 글 위
    const float Guard = 0.8f;         // 연장을 쓰느라 누르던 스페이스로 바로 넘어가지 않게

    MenuWindow window;
    RectTransform button;
    TextMeshProUGUI title, why, next, label;
    System.Action onRise;
    float openedAt;

    // 지금 장면에 만듦. 장면이 바뀌면(다시 시작하면) 같이 사라짐
    public static CollapseScreen Show(System.Action rise)
    {
        CollapseScreen s = new GameObject("CollapseScreen").AddComponent<CollapseScreen>();
        s.onRise = rise;
        s.Open();
        return s;
    }

    void Awake()
    {
        window = new MenuWindow("CollapseWindow", gameObject, new Vector2(820f, 400f), ScreenUI.Border, ScreenUI.Fill, 0.72f, Order);
        RectTransform f = window.Frame;
        title = MenuKit.Line("Title", f, 44f, TextAlignmentOptions.Center, ScreenUI.Gold, 40f, 38f, 740f, 60f);
        why = MenuKit.Place(ScreenUI.Label("Why", f, 27f, TextAlignmentOptions.Center, ScreenUI.Text), 60f, 116f, 700f, 80f);
        next = MenuKit.Line("Next", f, 23f, TextAlignmentOptions.Center, ScreenUI.Dim, 40f, 212f, 740f, 40f);
        button = MenuKit.Place(ScreenUI.Box("Rise", f, ScreenUI.Gold, MenuKit.Lit), 240f, 288f, 340f, 72f);
        label = MenuKit.Line("Label", button, 28f, TextAlignmentOptions.Center, ScreenUI.Text, 10f, 6f, 320f, 60f);
        MenuKit.Hit(button, Rise);
    }

    void Open()
    {
        DataManager d = DataManager.instance;
        bool hungry = d != null && d.hunger <= 0f, thirsty = d != null && d.thirst <= 0f;
        title.text = Loc.T("You collapsed...", "쓰러졌어요...");
        why.text = (hungry && thirsty ? Loc.T("You had nothing to eat or drink for too long.", "너무 오래 먹지도 마시지도 못했어요.")
                  : thirsty ? Loc.T("You went too long without water.", "너무 오래 물을 못 마셨어요.")
                  : hungry ? Loc.T("You went too long without food.", "너무 오래 아무것도 못 먹었어요.")
                  : Loc.T("You pushed yourself too hard.", "몸이 더는 버티지 못했어요."))
                  + "\n" + Loc.T("Take better care of yourself.", "몸을 좀 더 아껴 줘요.");
        next.text = SaveSystem.HasSave() ? Loc.T("You wake up from your last save.", "마지막 저장에서 다시 깨어나요.")
                                         : Loc.T("There is no save yet, so you start over.", "아직 저장이 없어서 처음부터 다시 해요.");
        label.text = Loc.T("Get up", "일어나기") + "  <size=22>[Space]</size>";
        openedAt = Time.unscaledTime;
        window.Open();
    }

    void Update()
    {
        if (window.Listening && MenuWindow.Accept()) Rise();
    }

    void Rise()
    {
        if (!window.IsOpen || Time.unscaledTime - openedAt < Guard) return;
        Close();
        onRise?.Invoke();
    }

    public void Close()
    {
        window.Close();
        Destroy(gameObject, 0.1f);
    }
}
