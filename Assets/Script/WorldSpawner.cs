using UnityEngine;
using UnityEngine.SceneManagement;

// 씬이 열릴 때 코드로 주민과 낚시터를 배치합니다. (씬 파일 수정 없음)
public static class WorldSpawner
{
    public static readonly Vector2 FarmPond = new Vector2(7.05f, -0.6f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Spawn(scene);
        Spawn(SceneManager.GetActiveScene());
    }

    static void Spawn(Scene scene)
    {
        if (!scene.IsValid()) return;
        Material mat = FindSpriteMaterial();

        foreach (VillagerDef def in VillagerDB.All)
        {
            if (def.scene != scene.name && def.eveningScene != scene.name) continue;   // F-2b: 저녁엔 다른 장면에 있는 이웃
            Villager v = Villager.Create(def, mat, PixelArt.CharacterScale);
            SceneManager.MoveGameObjectToScene(v.gameObject, scene);
        }

        if (scene.name == "Farm")
        {
            FishingSpot spot = FishingSpot.Create(FarmMap.Active ? FarmMap.Anchor("pond", FarmPond) : FarmPond, 1.4f);
            SceneManager.MoveGameObjectToScene(spot.gameObject, scene);
            StarHill hill = StarHill.Create(mat, PixelArt.CharacterScale);
            SceneManager.MoveGameObjectToScene(hill.gameObject, scene);
        }

        if (scene.name == "Market")
        {
            DonationBox box = DonationBox.Create(new Vector2(-4.2f, -2.0f), mat, PixelArt.CharacterScale);
            SceneManager.MoveGameObjectToScene(box.gameObject, scene);
            MarketFair.Create(scene, mat);   // 장날이면 노점과 흥정 할아버지
            MarketTap.Create(scene);         // W-1: 마을회관 옆 수돗가
        }

        NeighborScenes.CreateSpots(scene, mat);
        RiteScenes.Create(scene, mat);
        AutumnScenes.Create(scene, mat);          // F-3a: 송편, 추석, 벼 베기, 김장
        SecondWinterScenes.Create(scene, mat);    // F-4b: 두 번째 겨울
        LastBusScenes.Create(scene, mat);         // 막차에서 내린 사람
        FirstDayScenes.Create(scene, mat);        // 첫 사흘: 댓돌의 밥상과 그릇
        StationeryScenes.Create(scene, mat);      // 문구점 외상 장부
        SmallDayScenes.Create(scene, mat);        // 아무 날도 아닌 날: 두부 장수, 쓸어 놓은 길, 언 수도, 정전
        SummerScenes.Create(scene, mat);          // F-2a: 처마 밑, 부침개, 모 세우기, 단오, 복날
        SpringScenes.Create(scene, mat);          // F-1: 모판, 물꼬, 모내기 줄, 논            // K-4: 팥죽 솥, 대문, 달집   // K-3: 품앗이 자리 (떡 시루, 화덕, 연탄, 썰매) + 마을회관

        Spirit.EnsureSpawned();
    }

    // 2D 조명(URP Sprite-Lit)을 받도록 기존 스프라이트의 머티리얼을 빌려 씁니다.
    static Material FindSpriteMaterial()
    {
        if (PlayerAction.instance != null)
        {
            SpriteRenderer sr = PlayerAction.instance.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sharedMaterial != null) return sr.sharedMaterial;
        }
        SpriteRenderer any = Object.FindFirstObjectByType<SpriteRenderer>();
        return any != null ? any.sharedMaterial : null;
    }
}
