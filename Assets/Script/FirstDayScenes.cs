using UnityEngine;
using UnityEngine.SceneManagement;

// 첫 사흘의 자리: 집 앞 댓돌 (첫날 밥상, 둘째 날부터 씨앗이 담긴 그릇). 규칙과 글은 FirstDayGuide, 그림은 Tools/pixelart/opening.py.
// 이웃에게 그릇을 보여 주는 것은 Villager.Talk이 물어봄 (TryTalk)
public class FirstDayScenes : MonoBehaviour
{
    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static int Today => SummerScenes.Today;
    const float Reach = 1.25f;

    public static Vector2 StepAt => FarmMap.Anchor("door", new Vector2(3.5f, -0.15f)) + new Vector2(1.2f, 0.1f);

    SpriteRenderer view;
    BoxCollider2D box;
    bool hinted;

    public static void Create(Scene scene, Material mat)
    {
        if (Data == null) return;
        if (scene.name == "Market") { FirstDayGuide.SeeMarket(Story, Today); return; }
        if (scene.name != "Farm" || !FarmMap.Active) return;
        var go = new GameObject("FrontStep");
        SceneManager.MoveGameObjectToScene(go, scene);
        FirstDayScenes s = go.AddComponent<FirstDayScenes>();
        s.view = AreaKit.SpriteAt(go.transform, "Thing", null, StepAt, 5, mat);
        s.Refresh();
    }

    void Refresh()
    {
        string key = FirstDayGuide.MealOut(Story, Today) ? "step_meal" : FirstDayGuide.SeedsOut(Story, Today) ? "step_seeds" : null;
        view.enabled = key != null;                          // 자리는 늘 만들어 두고 (처음 켤 때는 새 게임 상태가 나중에 정해짐) 그림만 켜고 끔
        if (key != null) AreaKit.SetSprite(view, key, StepAt);
    }

    void Update()
    {
        if (Data == null || Data.IsGameOver || TitleScreen.Blocking || PixelHUD.ViewOpen || PixelHUD.BagOpen || MenuWindow.Busy) return;
        if (Time.frameCount % 30 == 0) Refresh();
        PlayerAction p = PlayerAction.instance;
        if (!view.enabled || p == null || HUD.DialogueOpen || Villager.InRange != null) return;
        if (Vector2.Distance(p.transform.position, StepAt) > Reach) { hinted = false; return; }
        bool seeds = FirstDayGuide.SeedsOut(Story, Today);
        if (!hinted) { hinted = true; HUD.Toast(FirstDayGuide.StepHint(seeds), 2.6f); }
        if (!AreaKit.PressedE()) return;
        if (seeds) TakeSeeds(); else Eat();
    }

    void Eat()
    {
        HUD.Say("", FirstDayGuide.Meal, null, () =>
        {
            FirstDayGuide.Eat(Story);
            Sfx.Play("eat", 0.8f);
            Data.NoteMeal();
            Data.hunger = Data.maxHunger;
            Data.ChangeHeart(1f, null);
            Data.UpdateAllUI();
            Data.SaveGame();
            Refresh();
        });
    }

    void TakeSeeds()
    {
        HUD.Say("", FirstDayGuide.SeedLines(Story), null, () =>
        {
            FirstDayGuide.TakeSeeds(Story);
            Give("Carrot Seed", FirstDayGuide.SeedCount);
            Data.SaveGame();
            Refresh();
        });
    }

    static void Give(string item, int n)
    {
        Data.AddItem(item, n);
        Sfx.Play("pickup", 0.8f);
        HUD.Toast(Loc.T($"Received: {item} x{n}", $"받은 것: {ItemNames.Display(item)} {n}개"), 3f);
    }

    // ---------------------------------------------------------------- 이웃에게 그릇을 보여 줌
    public static bool Asking(VillagerDef def) => Data != null && FirstDayGuide.CanAsk(Story, def.id);

    public static bool TryTalk(VillagerDef def)
    {
        if (!Asking(def)) return false;
        HUD.Say(def.name, FirstDayGuide.AskLines(def.id), RiteScenes.Face(def.id), () =>
        {
            FirstDayGuide.Ask(Story, def.id, Today);
            if (def.id == FirstDayGuide.Owner)
            {
                Give("Wood", FirstDayGuide.FireWood);
                Data.NoteRite(FirstDayGuide.Diary);
                Data.ChangeHeart(5f, FirstDayGuide.Heart);
                ColorWave.Request(true);                     // 이 마을에서 처음 색이 번지는 순간
            }
            Data.SaveGame();
        });
        return true;
    }
}
