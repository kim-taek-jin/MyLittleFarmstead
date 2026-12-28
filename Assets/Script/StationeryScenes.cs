using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// 문구점 외상 장부의 장면 (마을). 규칙과 글은 Stationery, 장부 화면은 LedgerScreen.
//  문구점 앞 [E]는 VillageSpots의 stationery를 그대로 쓰고, 이웃에게 장부를 보여 주는 것은 Villager.Talk이 먼저 물어봄
public class StationeryScenes : MonoBehaviour
{
    static StationeryScenes instance;

    static DataManager Data => DataManager.instance;
    static StoryState Story => Data.story;
    static int Today => SummerScenes.Today;
    static int Hour => SummerScenes.Hour;
    static bool Wet => Data.raining || Data.snowing;

    static readonly Vector2 ShopAt = new Vector2(11.26f, 2.29f);       // village.py의 문구점 (아래 가운데)
    static readonly Vector2 MinaAt = new Vector2(10.45f, 2.2f);

    SpriteRenderer gray, open, mina;
    bool busy;

    public static void Create(Scene scene, Material mat)
    {
        if (scene.name != "Market" || !MarketMap.Active) return;
        var go = new GameObject("Stationery");
        SceneManager.MoveGameObjectToScene(go, scene);
        instance = go.AddComponent<StationeryScenes>();
        instance.Setup(mat);
    }

    void Setup(Material mat)
    {
        gray = AreaKit.SpriteAt(transform, "Gray", null, ShopAt, -40, mat);
        open = AreaKit.SpriteAt(transform, "Door", "shop_open", ShopAt, -39, mat);
        var go = new GameObject("Mina");
        go.transform.SetParent(transform, false);
        go.transform.localScale = Vector3.one * PixelArt.CharacterScale;
        go.transform.position = new Vector3(MinaAt.x, MinaAt.y, 0f);
        mina = go.AddComponent<SpriteRenderer>();
        if (mat != null) mina.sharedMaterial = mat;
        mina.sortingOrder = 9;
        Refresh();
    }

    // 미나가 마을의 다른 자리에 나와 있으면 (절기, 정류장 배웅) 둘로 보이지 않게
    static bool MinaElsewhere
    {
        get
        {
            if (SummerScenes.Away("mina")) return true;
            VillagerDef def = VillagerDB.Get("mina");
            VillagerProgress p = Story.Get("mina");
            ChapterDef c = Neighbors.Next(def, p);
            return c != null && c.spot == "sendoff" && Neighbors.Ready(def, p, Today);
        }
    }
    static bool Here => Stationery.MinaHere(Story, Today, Hour, Wet) && !MinaElsewhere;

    void Refresh()
    {
        if (Data == null || busy) return;
        gray.enabled = !Stationery.Done(Story);
        if (gray.enabled) AreaKit.SetSprite(gray, "shop_gray_" + SeasonKey, ShopAt);
        mina.enabled = Here;
        if (mina.enabled) mina.sprite = RiteScenes.Face("mina");
        open.enabled = Here && !Stationery.LiftNow(Story, Today, Hour, Wet);
    }

    static string SeasonKey => Data.CurrentSeason == Season.Spring ? "spring" : Data.CurrentSeason == Season.Summer ? "summer" : Data.CurrentSeason == Season.Autumn ? "autumn" : "winter";

    void Update() { if (Time.frameCount % 15 == 0) Refresh(); }
    void OnDestroy() { if (instance == this) instance = null; }

    static void Say(List<KeyValuePair<string, string>> lines, int i, System.Action done)
    {
        if (i >= lines.Count) { done(); return; }
        string who = lines[i].Key;
        HUD.Say(who != null ? VillagerDB.Get(who).name : "", new[] { lines[i].Value }, who != null ? RiteScenes.Face(who) : null, () => Say(lines, i + 1, done));
    }

    // ---------------------------------------------------------------- 문구점 앞
    public static string VillageHint(string spot) => spot != "stationery" || Data == null || instance == null || MinaElsewhere ? null : Stationery.Hint(Story, Today, Hour, Wet);

    public static bool TryVillage(string spot)
    {
        if (spot != "stationery" || Data == null || instance == null) return false;
        if (instance.busy) return true;
        if (Here)
        {
            if (Stationery.LiftNow(Story, Today, Hour, Wet)) instance.Lift();
            else if (Stationery.ReturnNow(Story, Hour)) instance.Return();
            else if (Stationery.Carrying(Story)) LedgerScreen.Show(Stationery.Rows(Story), -1, () => HUD.Toast(Stationery.Journal(Story, Today), 3f));
            else HUD.Say(VillagerDB.Get("mina").name, new[] { Stationery.Visit(Story, Today) }, RiteScenes.Face("mina"));
            return true;
        }
        string note = Stationery.ClosedNote(Story, Today);
        if (note == null) return false;
        HUD.Say("", new[] { note });
        return true;
    }

    void Lift()
    {
        if (!Data.UseEnergy(2f)) return;
        int step = Story.shop.lift;
        Sfx.Play(step == 0 ? "till" : step == 1 ? "hit" : "door_slide", 0.8f);
        PlayerPixelAnimator.PlayAction("harvest", ShopAt);
        Say(Stationery.LiftLines(step), 0, () =>
        {
            Stationery.Lift(Story);
            Refresh();
            if (step < Stationery.Steps - 1) { Data.SaveGame(); HUD.Toast(Stationery.Hint(Story, Today, Hour, Wet), 2.5f); return; }
            LedgerScreen.Show(Stationery.Rows(Story), -1, () => Say(Stationery.AfterLedger, 0, () =>
            {
                Data.NoteTalk();
                Data.SaveGame();
                HUD.Toast(Loc.T("Talk to the people in the book. The names left are in your journal [J]", "장부에 적힌 이웃에게 말을 걸어요. 남은 이름은 일지 [J]에 있어요"), 4f);
            }));
        });
    }

    // ---------------------------------------------------------------- 이웃에게 장부를 보여 줌 (Villager.Talk)
    public static bool TryTalk(VillagerDef def)
    {
        if (Data == null || !Stationery.Owes(Story, def.id)) return false;
        string row = Stationery.RowFor(Story, def.id);
        bool blur = row == Stationery.Blur;
        Sprite face = RiteScenes.Face(def.id);
        HUD.Say(def.name, blur ? Stationery.BlurBefore : Stationery.Story(def.id), face, () =>
            LedgerScreen.Show(Stationery.Rows(Story), blur ? -1 : Stationery.RowIndex(row), () =>
                HUD.Say(def.name, new[] { blur ? Stationery.BlurAfter : Stationery.Paid(def.id) }, face, () =>
                {
                    Stationery.Show(Story, def.id);
                    if (!blur) Data.ChangeHeart(1f, null);
                    Data.SaveGame();
                    HUD.Toast(Stationery.Journal(Story, Today), 3.5f);
                })));
        return true;
    }

    // ---------------------------------------------------------------- 장부를 돌려주면 색이 돌아옴
    void Return()
    {
        busy = true;
        Say(Stationery.ReturnLines, 0, () => StartCoroutine(Color()));
    }

    IEnumerator Color()
    {
        Sfx.Play("heart", 0.9f);
        for (int i = 7; i >= 0; i--)                                  // 여덟 단계로 회색이 옅어짐
        {
            gray.color = new UnityEngine.Color(1f, 1f, 1f, i / 8f);
            yield return new WaitForSeconds(0.14f);
        }
        gray.enabled = false;
        gray.color = UnityEngine.Color.white;
        Say(Stationery.ColorLines, 0, () => ChoiceMenu.Show(Stationery.PayAsk, System.Array.ConvertAll(Stationery.Pays, Stationery.PayText), Pick));
    }

    void Pick(int i)
    {
        string pay = Stationery.Pays[Mathf.Clamp(i, 0, Stationery.Pays.Length - 1)];
        if (pay == "cash" && Data.gold < Stationery.IcePop) pay = "tab";           // 돈이 모자라면 저절로 외상
        if (pay == "cash") Data.gold -= Stationery.IcePop;
        Stationery.Finish(Story, Today, pay);
        Data.NoteTalk();
        Data.NoteRite(Stationery.Diary);
        Data.UpdateAllUI();
        LedgerScreen.Show(Stationery.Rows(Story), pay == "cash" ? Stationery.RowIndex(Stationery.Mine) : -1, () =>
            HUD.Say(VillagerDB.Get("mina").name, new[] { Stationery.PayReply(pay) }, RiteScenes.Face("mina"), () =>
            {
                busy = false;
                Sfx.Play("eat", 0.7f);
                Data.ChangeHeart(4f, Stationery.Heart);
                Data.SaveGame();
                Refresh();
            }));
    }
}
