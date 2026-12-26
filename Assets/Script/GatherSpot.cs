using System.Collections.Generic;
using UnityEngine;

// 농장의 소나무와 박힌 돌. 나무는 베지 않습니다: 밑에 떨어진 삭정이만 [E]로 줍고, 나무는 그대로 서 있어요.
// 돌은 [E]로 캐면 흙 자국만 남고, 다음 날 다른 돌이 올라와 있습니다.
// 오늘 얻었는지는 DataManager의 clearedResources(저장됨)를 그대로 봅니다.
public class GatherSpot : MonoBehaviour
{
    public const float Reach = 1.25f;

    static readonly List<GatherSpot> all = new List<GatherSpot>();
    static GatherSpot hinted;          // 안내를 보여 준 자리 (멀어지면 비움)

    bool wood, taken;
    int day = -1;
    Vector2 foot;                      // 밑동 가운데
    SpriteRenderer view, loose;        // 나무나 돌 / 삭정이나 흙 자국
    BoxCollider2D body;

    static DataManager Data => DataManager.instance;

    // 지금 얻을 수 있는지
    public bool Ready => !taken;
    public bool IsWood => wood;
    public Vector2 Foot => foot;
    public static IReadOnlyList<GatherSpot> All => all;

    public static GatherSpot Attach(GameObject go)
    {
        Transform art = go.transform.Find("PixelArt");
        if (art == null) return null;
        GatherSpot g = go.AddComponent<GatherSpot>();
        g.Setup(art.GetComponent<SpriteRenderer>());
        return g;
    }

    void Setup(SpriteRenderer art)
    {
        view = art;
        wood = CompareTag("Wood");
        Bounds b = view.bounds;
        foot = new Vector2(b.center.x, b.min.y + (wood ? 0.06f : 0.1f));

        // 몸이 막히는 곳: 나무는 밑동만, 돌은 아래 절반
        body = GetComponent<BoxCollider2D>();
        if (body != null)
        {
            Vector3 s = transform.lossyScale;
            float sx = Mathf.Max(0.001f, Mathf.Abs(s.x)), sy = Mathf.Max(0.001f, Mathf.Abs(s.y));
            Vector2 size = wood ? new Vector2(0.3f, 0.25f) : new Vector2(0.75f, 0.4f);
            Vector2 center = foot + new Vector2(0f, size.y * 0.5f);
            body.isTrigger = false;
            body.size = new Vector2(size.x / sx, size.y / sy);
            body.offset = new Vector2((center.x - transform.position.x) / sx, (center.y - transform.position.y) / sy);
        }

        var under = new GameObject(wood ? "Twigs" : "DugPatch");
        under.transform.SetParent(transform, true);
        loose = under.AddComponent<SpriteRenderer>();
        loose.sharedMaterial = view.sharedMaterial;
        loose.sortingOrder = 1;
        string key = wood ? "twigs" : "dug_patch";
        loose.sprite = PixelArtWorld.SeasonalSprite(key);
        under.AddComponent<SeasonalArt>().baseKey = key;
        if (loose.sprite != null)
        {
            Vector3 s = transform.lossyScale;
            float k = PixelArt.PixelsPerUnit / loose.sprite.pixelsPerUnit;
            under.transform.localScale = new Vector3(k / Mathf.Max(0.001f, Mathf.Abs(s.x)), k / Mathf.Max(0.001f, Mathf.Abs(s.y)), 1f);
        }
        bool left = Mathf.FloorToInt(foot.x) % 2 != 0;                  // 삭정이가 떨어진 쪽은 나무마다 다름
        loose.flipX = wood && left;
        Vector2 at = foot + (wood ? new Vector2(left ? -0.7f : 0.7f, 0f) : new Vector2(0f, 0.15f));
        under.transform.position = new Vector3(at.x, at.y, transform.position.z);
        Refresh();
    }

    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); if (hinted == this) hinted = null; }

    void Refresh()
    {
        if (Data == null) return;
        taken = Data.IsResourceCleared(gameObject.scene.name, gameObject);
        if (day != AreaKit.Today)
        {
            day = AreaKit.Today;
            if (!wood) view.flipX = (day + Mathf.FloorToInt(foot.x)) % 2 != 0;     // 어제와 다른 돌
        }
        loose.enabled = wood != taken;               // 나무: 줍기 전에만 삭정이 / 돌: 캔 뒤에만 흙 자국
        if (wood) return;
        view.enabled = !taken;
        if (body != null) body.enabled = !taken;
    }

    void Update()
    {
        if (Data == null || view == null) return;
        if (Time.frameCount % 20 == 0) Refresh();
        PlayerAction p = PlayerAction.instance;
        if (p == null) return;
        Vector2 me = p.transform.position;

        // 주인공의 발이 밑동보다 뒤에 있으면 나무나 돌에 가려짐 (주인공 그림은 10)
        view.sortingOrder = me.y - 0.45f > foot.y ? 11 : 2;

        if (Nearest(me) != this)
        {
            if (hinted == this) hinted = null;
            return;
        }
        if (Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy || HUD.DialogueOpen || Villager.InRange != null) return;
        if (hinted != this)
        {
            hinted = this;
            if (!taken && !Data.story.IsUnlocked(wood ? "gathered_wood" : "gathered_stone"))      // 한 번 해 볼 때까지만 알려 줌
                HUD.Toast(wood ? Loc.T("Dry branches lie under the tree. Press E to pick them up.", "나무 밑에 삭정이가 떨어져 있어요. E를 눌러 주워요.")
                               : Loc.T("A stone sticks out of the ground. Press E to dig it up.", "땅에 돌이 박혀 있어요. E를 눌러 캐요."), 3f);
        }
        if (!AreaKit.PressedE() || PlayerPixelAnimator.Busy) return;
        if (taken)
        {
            HUD.Toast(wood ? Loc.T("You picked up everything here. More will fall by morning.", "여기 삭정이는 다 주웠어요. 아침이면 또 떨어져 있을 거예요.")
                           : Loc.T("Only a dent in the dirt. Another stone will work its way up by morning.", "흙 자국만 남았어요. 아침이면 다른 돌이 올라와 있을 거예요."), 2.5f);
            return;
        }
        Vector2 at = loose.transform.position;
        ResourceCollector hands = p.GetComponent<ResourceCollector>();
        if (hands == null || !hands.Gather(gameObject, wood, at)) return;
        PlayerPixelAnimator.PlayAction("harvest", at);
        Sfx.Play(wood ? "swish" : "till", 0.8f, 0.1f);
        if (!wood) ActionFX.Dust(at + new Vector2(0f, 0.25f));
        Data.story.Unlock(wood ? "gathered_wood" : "gathered_stone");
        Refresh();
    }

    static GatherSpot Nearest(Vector2 me)
    {
        GatherSpot best = null;
        float d = Reach;
        foreach (GatherSpot g in all)
        {
            float x = Mathf.Min(Vector2.Distance(me, g.foot), Vector2.Distance(me, g.loose != null ? (Vector2)g.loose.transform.position : g.foot));
            if (x < d) { d = x; best = g; }
        }
        return best;
    }
}
