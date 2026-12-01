using UnityEngine;
using UnityEngine.SceneManagement;

// V-1: 넓어진 마을. 예전 장터 골목은 그대로 두고, 동쪽(빈집 골목)과 남쪽(신작로, 개울)으로 넓혔습니다.
//  맵: Resources/Maps/market.json, 그림: bg_village_<계절> (둘 다 Tools/pixelart/village.py가 만듦)
//  - 예전 장터의 좌표는 하나도 바뀌지 않음 (그림의 왼쪽 위 모서리가 예전 배경과 같음). 새 땅은 x > 9.23, y < -5.2에만
//  - 배경: 원래 장터 배경 자리 대신 맵 그림 자리에 원래 픽셀 크기로 (PixelArtWorld가 PlaceGround를 부름)
//  - 벽: 뒷산, 가게 줄(가게 앞 선보다 위만), 빈집, 돌담, 장승, 버스 정류장, 정자나무, 개울 (징검다리로만 건넘)
//  - 카메라가 주인공을 따라감. 가게·회관 안(InteriorRooms, x 36 이상)에서는 CameraFit이 방에 맞춤
//  - 그림이나 맵 파일이 없으면 예전 한 화면 장터 그대로
public static class MarketMap
{
    public const string SceneName = "Market";

    // 그림이 덮는 곳과 걷기 규칙은 VillageGrid (VillageRumor.cs, Unity 없이)
    public static readonly Vector2 ArtCenter = new Vector2(VillageGrid.ArtCenterX, VillageGrid.ArtCenterY);
    public static readonly Rect ArtRect = new Rect(VillageGrid.ArtLeft, VillageGrid.ArtTop - VillageGrid.ArtHeight, VillageGrid.ArtWidth, VillageGrid.ArtHeight);
    public const float ShopFront = VillageGrid.ShopFront;

    public static MapData Map => MapData.Load("market");
    public static bool Active => Map != null && PixelArt.Enabled;
    public static Vector2 Anchor(string name, Vector2 fallback) => Map != null ? Map.Anchor(name, fallback) : fallback;

    public static bool Blocks(char ch) => VillageGrid.Blocks(ch);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (scene, mode) => Build(scene);
        Build(SceneManager.GetActiveScene());
    }

    static void Build(Scene scene)
    {
        if (!scene.IsValid() || scene.name != SceneName || !Active) return;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == "[MarketMap]") return;              // 이미 만듦
        if (PixelArt.Load("World/bg_village") == null) return;  // 그림이 없으면 예전 장터 그대로

        MapData map = Map;
        var root = new GameObject("[MarketMap]");
        SceneManager.MoveGameObjectToScene(root, scene);
        AreaKit.Walls(root.transform, map, Blocks);
        ShopRowWall(root.transform, map);

        Camera cam = Camera.main;
        if (cam != null) CameraFollow.Attach(cam, ArtRect);
        VillageSpots.Create(root.transform);
    }

    // 'h' 칸: 가게 앞 선(y 2.3)부터 칸 위쪽까지만 막음 (가게 문 앞 [E] 자리, 노점 앞은 그대로 다님)
    static void ShopRowWall(Transform parent, MapData map)
    {
        var walls = new GameObject("ShopRow");
        walls.transform.SetParent(parent, false);
        for (int r = 0; r < map.rows.Length; r++)
        {
            string row = map.rows[r];
            int c = 0;
            while (c < row.Length)
            {
                if (row[c] != 'h') { c++; continue; }
                int start = c;
                while (c < row.Length && row[c] == 'h') c++;
                Vector2Int left = map.CellOf(start, r);
                float top = left.y + 1f;
                BoxCollider2D box = walls.AddComponent<BoxCollider2D>();
                box.size = new Vector2(c - start, top - ShopFront);
                box.offset = new Vector2(left.x + (c - start) * 0.5f, (top + ShopFront) * 0.5f);
            }
        }
    }

    // 배경: 마을 그림 전체를 원래 픽셀 크기로, 그림 자리에
    public static SpriteRenderer PlaceGround(SpriteRenderer original, Sprite sprite)
    {
        SpriteRenderer view = PixelArt.Overlay(original, sprite, native: true);
        if (view == null) return null;
        view.transform.position = new Vector3(ArtCenter.x, ArtCenter.y, original.transform.position.z);
        return view;
    }

    // 지나갈 수 있는 곳인지 (테스트·미리보기와 같은 규칙)
    public static bool Walkable(float x, float y) => Map != null && VillageGrid.Walkable(Map.rows, Map.originX, Map.originY, x, y);
}
