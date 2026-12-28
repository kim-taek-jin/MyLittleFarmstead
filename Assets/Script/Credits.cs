using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// F-4a: 집들이 뒤의 크레딧. 한 해의 그림이 한 장씩 (글은 Ending.Credits). 가만히 두면 저절로, [E]/Space/클릭으로 바로 다음 장.
// 집에서 사진을 보면 다시 볼 수 있음.
public class Credits : MonoBehaviour
{
    const float Seconds = 7f;
    static Credits instance;
    public static bool Open => instance != null && instance.root != null && instance.root.gameObject.activeSelf;

    RectTransform root;
    Image picture;
    TextMeshProUGUI title, body, hint;
    List<CreditPage> pages;
    int page, openedFrame;
    float left;

    static System.Action done;

    // 집에서 다시 볼 때는 막차 이야기까지 이어서
    public static void Show()
    {
        if (DataManager.instance == null) return;
        StoryState s = DataManager.instance.story;
        List<CreditPage> all = Ending.Credits(s);
        if (LastBus.Done(s)) { all.RemoveRange(all.Count - 2, 2); all.AddRange(LastBus.Credits(s)); }
        Show(all, null);
    }

    public static void Show(List<CreditPage> pages, System.Action onDone)
    {
        if (instance == null)
        {
            var go = new GameObject("Credits");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Credits>();
            instance.Build();
        }
        instance.pages = pages;
        done = onDone;
        instance.openedFrame = Time.frameCount;
        instance.root.gameObject.SetActive(true);
        instance.Turn(0);
    }

    void Build()
    {
        RectTransform canvas = ScreenUI.Canvas("CreditsCanvas", 512);
        canvas.SetParent(transform, false);
        root = ScreenUI.Rect("Back", canvas, new Color(0.05f, 0.04f, 0.04f, 1f), true);
        ScreenUI.Stretch(root);
        picture = ScreenUI.Picture("Picture", root, "bg_farmmap_winter");
        picture.preserveAspect = true;
        ScreenUI.At((RectTransform)picture.transform, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(1088f, 688f));   // 사진(136x86)의 8배
        title = ScreenUI.Label("Title", root, 44f, TextAlignmentOptions.Center, ScreenUI.Gold);
        ScreenUI.At(title.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 262f), new Vector2(1500f, 64f));
        body = ScreenUI.Label("Body", root, 30f, TextAlignmentOptions.Top, ScreenUI.Text);
        ScreenUI.At(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(1500f, 160f));
        hint = ScreenUI.Label("Hint", root, 20f, TextAlignmentOptions.Center, ScreenUI.Dim);
        ScreenUI.At(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-220f, 28f), new Vector2(400f, 30f));
        root.gameObject.SetActive(false);
    }

    void Turn(int to)
    {
        page = to;
        left = Seconds;
        CreditPage p = pages[page];
        Sprite art = p.picture != null ? PixelArt.Load(p.picture) : null;
        picture.gameObject.SetActive(art != null);
        picture.sprite = art;
        title.text = p.title;
        body.text = p.text;
        hint.text = Loc.T("[E] / Space / click: next", "[E] / Space / 클릭: 다음");
    }

    void Update()
    {
        if (!Open || Time.frameCount <= openedFrame + 1) return;
        left -= Time.unscaledDeltaTime;
        bool last = page == pages.Count - 1, next = ScreenUI.Confirm() || Input.GetMouseButtonDown(0);
        if (!next && (left > 0f || last)) return;            // 마지막 장은 기다려 줌
        if (next) Sfx.Play("page", 0.6f);
        if (!last) { Turn(page + 1); return; }
        root.gameObject.SetActive(false);
        System.Action then = done;
        done = null;
        then?.Invoke();
    }
}
