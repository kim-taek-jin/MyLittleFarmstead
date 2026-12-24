using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

// Farm 씬의 밭을 관리합니다. (Grid 오브젝트에 붙어 있음)
//  - DataManager.farm 데이터를 타일맵과 작물 오브젝트로 그려줍니다.
//  - 밭 갈기 / 물 주기 / 심기 / 수확 / 정수 사용 같은 농사 행동을 처리합니다.
// 데이터는 항상 DataManager에 있으므로 씬을 이동해도 밭이 그대로 유지됩니다.
public class CropManager : MonoBehaviour
{
    public static CropManager Instance { get; private set; }

    public GameObject cropPrefab;

    [Header("에너지 소모")]
    public float tillEnergy = 4f;
    public float waterEnergy = 2f;
    public float plantEnergy = 1f;
    public float scytheEnergy = 2f;

    private Tilemap tilemap;
    private readonly Dictionary<Vector3Int, Crop> visuals = new Dictionary<Vector3Int, Crop>();

    private DataManager Data => DataManager.instance;
    private FarmData Farm => DataManager.instance != null ? DataManager.instance.farm : null;
    private PlayerAction Player => PlayerAction.instance;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (Data != null) Data.OnNewDay -= RefreshAll;
    }

    void Start()
    {
        tilemap = GetComponentInChildren<Tilemap>();
        if (tilemap == null && Player != null) tilemap = Player.groundTilemap;
        FarmMap.AlignTilemap(tilemap);       // 그림의 칸과 같은 격자 (씬의 타일맵은 x로 2.44 밀려 있었음)

        // 씬에 미리 놓여 있던 작물은 지우고, 저장된 데이터 기준으로 다시 그립니다.
        foreach (Crop crop in FindObjectsByType<Crop>(FindObjectsSortMode.None)) Destroy(crop.gameObject);

        if (Data != null) Data.OnNewDay += RefreshAll;
        RefreshAll();
    }

    // 예전 코드 호환 (이제 데이터가 항상 DataManager에 있으므로 따로 저장할 필요 없음)
    public void SaveCropData() { }

    // ===================================================================
    // 그리기
    // ===================================================================
    public void RefreshAll()
    {
        FarmData farm = Farm;
        if (farm == null || tilemap == null) return;

        foreach (FarmTileData tile in farm.tilledTiles) ApplyTile(tile);

        // 데이터에 없는 작물 오브젝트 제거
        var toRemove = new List<Vector3Int>();
        foreach (var pair in visuals)
        {
            CropData data = farm.GetCrop(pair.Key.x, pair.Key.y);
            if (data == null || pair.Value == null)
            {
                if (pair.Value != null) Destroy(pair.Value.gameObject);
                toRemove.Add(pair.Key);
            }
        }
        foreach (var key in toRemove) visuals.Remove(key);

        // 데이터에 있는 작물 오브젝트 생성/갱신
        foreach (CropData data in farm.crops) RefreshCell(new Vector3Int(data.cellX, data.cellY, 0));
    }

    void ApplyTile(FarmTileData tile)
    {
        if (Player == null || tilemap == null) return;
        TileBase target = tile.wet ? Player.tilledWetDirtTile : Player.tilledDirtTile;
        if (target != null) tilemap.SetTile(new Vector3Int(tile.cellX, tile.cellY, 0), target);
    }

    void RefreshCell(Vector3Int cell)
    {
        FarmData farm = Farm;
        if (farm == null) return;

        FarmTileData tile = farm.GetTile(cell.x, cell.y);
        if (tile != null) ApplyTile(tile);

        CropData data = farm.GetCrop(cell.x, cell.y);
        visuals.TryGetValue(cell, out Crop visual);

        if (data == null)
        {
            if (visual != null) Destroy(visual.gameObject);
            visuals.Remove(cell);
            return;
        }

        if (visual == null)
        {
            GameObject prefab = cropPrefab != null ? cropPrefab : (Player != null ? Player.sproutPrefab : null);
            if (prefab == null) return;
            GameObject go = Instantiate(prefab, tilemap.GetCellCenterWorld(cell), Quaternion.identity);
            visual = go.GetComponent<Crop>();
            if (visual == null) visual = go.AddComponent<Crop>();
            visuals[cell] = visual;
        }
        visual.SetCellSize(CellWorldSize);
        visual.Bind(data);
    }

    // ===================================================================
    // 농사 행동 (PlayerAction에서 호출)
    // ===================================================================
    public TileBase GetTile(Vector3Int cell) => tilemap != null ? tilemap.GetTile(cell) : null;
    public Vector3 GetCellCenter(Vector3Int cell) => tilemap != null ? tilemap.GetCellCenterWorld(cell) : Vector3.zero;
    public Vector3Int WorldToCell(Vector3 world) => tilemap != null ? tilemap.WorldToCell(world) : Vector3Int.zero;
    // 밭 한 칸의 월드 크기 (Grid 셀 크기 × 스케일)
    public float CellWorldSize => tilemap != null && tilemap.layoutGrid != null
        ? Mathf.Abs(tilemap.layoutGrid.cellSize.x * tilemap.transform.lossyScale.x)
        : 1f;
    public bool IsReady => tilemap != null && Farm != null && Player != null;

    // 씬에서 이미 '갈린 흙' 타일로 칠해진 칸은 데이터에도 등록해 둡니다.
    void EnsureTracked(Vector3Int cell)
    {
        if (Farm.IsTilled(cell.x, cell.y)) return;
        TileBase tile = GetTile(cell);
        if (tile != null && (tile == Player.tilledDirtTile || tile == Player.tilledWetDirtTile))
        {
            Farm.Till(cell.x, cell.y).wet = tile == Player.tilledWetDirtTile;
        }
    }

    static List<Vector3Int> GetLine(Vector3Int center, int tier)
    {
        var cells = new List<Vector3Int> { center };
        if (tier >= 2)
        {
            cells.Add(center + Vector3Int.left);
            cells.Add(center + Vector3Int.right);
        }
        return cells;
    }

    public bool TryTill(Vector3Int center, int tier)
    {
        if (!IsReady) return false;
        var targets = new List<Vector3Int>();
        foreach (var cell in GetLine(center, tier))
        {
            if (CanTill(cell) && !Farm.IsTilled(cell.x, cell.y) && Farm.GetCrop(cell.x, cell.y) == null)
                targets.Add(cell);
        }

        if (targets.Count == 0)
        {
            EnsureTracked(center);
            if (Farm.IsTilled(center.x, center.y)) HUD.Toast(Loc.T("This ridge is already tilled. Plant a seed here!", "이미 갈아 둔 이랑이에요. 씨앗을 심어 보세요!"));
            else HUD.Toast(FarmMap.Active ? Loc.T("You can only farm on the ridges of an open plot.", "텃밭 뙈기의 이랑에서만 농사를 지을 수 있어요.")
                                          : Loc.T("You can only till dirt.", "흙에서만 갈 수 있어요."));
            return false;
        }

        float till = (tier >= 2 ? tillEnergy * 1.5f : tillEnergy) * (Data.story.IsUnlocked("favor_hoe") ? 0.6f : 1f);   // 동수 아저씨가 벼려 준 괭이 (K-3)
        if (!Data.UseEnergy(till)) return false;
        foreach (var cell in targets)
        {
            Farm.Till(cell.x, cell.y);
            RefreshCell(cell);
        }
        return true;
    }

    // 갈 수 있는 칸: 새 농장에서는 열린 텃밭 뙈기 안, 예전 농장에서는 흙 타일
    bool CanTill(Vector3Int cell) => FarmMap.Active && FarmMap.PlotList != null ? FarmMap.CanFarmCell(cell) : GetTile(cell) == Player.dirtTile;

    public bool TryWater(Vector3Int center, int tier)
    {
        if (!IsReady) return false;
        if (Data.waterCharges <= 0)
        {
            HUD.Toast(Loc.T("Your watering can is empty. Refill it at the well (E).", "물뿌리개가 비었어요. 우물에서 채우세요 (E)."));
            return false;
        }

        var targets = new List<Vector3Int>();
        foreach (var cell in GetLine(center, tier))
        {
            EnsureTracked(cell);
            FarmTileData tile = Farm.GetTile(cell.x, cell.y);
            if (tile == null) continue;
            CropData crop = Farm.GetCrop(cell.x, cell.y);
            if (!tile.wet || (crop != null && !crop.isWatered)) targets.Add(cell);
        }

        if (targets.Count == 0)
        {
            HUD.Toast(Farm.IsTilled(center.x, center.y) ? Loc.T("This spot is already watered.", "여기는 이미 물을 줬어요.") : Loc.T("Water tilled soil or crops.", "갈아 둔 흙이나 작물에 물을 주세요."));
            return false;
        }

        if (!Data.UseEnergy(waterEnergy)) return false;
        Data.waterCharges--;
        foreach (var cell in targets)
        {
            Farm.Water(cell.x, cell.y);
            RefreshCell(cell);
        }
        if (Data.waterCharges == 0) HUD.Toast(Loc.T("The watering can is empty now.", "물뿌리개가 이제 비었어요."));
        Data.UpdateAllUI();
        return true;
    }

    public bool TryPlant(Vector3Int cell, string seedName)
    {
        if (!IsReady) return false;
        EnsureTracked(cell);

        if (!Farm.IsTilled(cell.x, cell.y))
        {
            HUD.Toast(Loc.T("Till the ridge with a hoe first.", "먼저 괭이로 이랑을 갈아 주세요."));
            return false;
        }
        if (Farm.GetCrop(cell.x, cell.y) != null)
        {
            HUD.Toast(Loc.T("Something is already growing here.", "여기는 이미 뭔가 자라고 있어요."));
            return false;
        }

        CropDef def = CropDB.FromSeed(seedName);
        if (def == null || !Data.HasItem(seedName)) return false;
        if (!def.GrowsIn(Data.CurrentSeason))
        {
            HUD.Toast(SecondWinter.On(Data.story)
                ? Loc.T($"The ground is asleep. {def.harvestItem} can wait until {SeasonSystem.Name(def.minSeason)}.", $"땅이 자고 있어요. {ItemNames.Display(def.harvestItem)}{Josa(def.harvestItem)} {SeasonSystem.Name(def.minSeason)}까지 기다려요.")
                : Loc.T($"It's still {SeasonSystem.Name(Data.CurrentSeason)} in your heart. {def.harvestItem} needs {SeasonSystem.Name(def.minSeason)}.",
                            $"마음은 아직 {SeasonSystem.Name(Data.CurrentSeason)}이에요. {ItemNames.Display(def.harvestItem)}{Josa(def.harvestItem)} {SeasonSystem.Name(def.minSeason)}에 심을 수 있어요."), 3f);
            return false;
        }
        if (!Data.UseEnergy(plantEnergy)) return false;

        Data.RemoveItem(seedName, 1);
        bool rich = FarmMap.Active && FarmMap.IsRestedCell(cell);
        Farm.Plant(cell.x, cell.y, def.id, rich);
        RefreshCell(cell);
        if (rich && !richHintShown)
        {
            richHintShown = true;
            HUD.Toast(Loc.T("This plot rested overnight. The soil is rich: crops planted today give +1 on their first harvest.",
                            "이 뙈기는 하룻밤 쉬었어요. 땅심이 좋아서 오늘 심은 작물은 첫 수확 때 하나 더 열려요."), 4f);
        }
        return true;
    }

    private bool richHintShown;

    // 받침 (을/를): 한국어 이름의 마지막 글자에 받침이 있으면 "은", 없으면 "는"
    static string Josa(string item)
    {
        string name = ItemNames.Display(item);
        if (string.IsNullOrEmpty(name)) return "은";
        char last = name[name.Length - 1];
        if (last < 0xAC00 || last > 0xD7A3) return "은";
        return (last - 0xAC00) % 28 != 0 ? "은" : "는";
    }

    // 손으로 한 칸 수확 (에너지 소모 없음)
    public bool TryHarvest(Vector3Int cell)
    {
        if (!IsReady) return false;
        CropData crop = Farm.GetCrop(cell.x, cell.y);
        if (crop == null || !crop.IsMature) return false;
        HarvestCell(cell, crop);
        return true;
    }

    // 낫으로 주변 3x3 수확
    public bool TryScythe(Vector3Int center)
    {
        if (!IsReady) return false;
        var ripe = new List<Vector3Int>();
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                var cell = new Vector3Int(center.x + dx, center.y + dy, 0);
                CropData crop = Farm.GetCrop(cell.x, cell.y);
                if (crop != null && crop.IsMature) ripe.Add(cell);
            }
        }

        if (ripe.Count == 0)
        {
            HUD.Toast(Loc.T("Nothing is ripe here yet.", "아직 여기엔 익은 게 없어요."));
            return false;
        }
        if (!Data.UseEnergy(scytheEnergy)) return false;
        foreach (var cell in ripe) HarvestCell(cell, Farm.GetCrop(cell.x, cell.y));
        return true;
    }

    void HarvestCell(Vector3Int cell, CropData crop)
    {
        CropDef def = crop.Def;
        bool blessed = crop.blessed;
        bool rich = crop.rich;
        int amount = Farm.Harvest(crop);
        if (amount <= 0) return;

        Data.AddItem(def.harvestItem, amount);
        HUD.Toast(Loc.T($"Harvested {def.harvestItem} x{amount}", $"{ItemNames.Display(def.harvestItem)} x{amount} 수확!")
            + (blessed ? Loc.T("  <color=#ffd84a>(golden!)</color>", "  <color=#ffd84a>(황금빛!)</color>") : "")
            + (rich ? Loc.T("  <color=#c9a46a>(rested soil +1)</color>", "  <color=#c9a46a>(쉰 땅 +1)</color>") : ""));
        FarmPlots.RefreshAll();
        Data.OnHarvest(def.harvestItem, amount, blessed);
        RefreshCell(cell);
    }

    // 자연의 정수 사용: Earth's Breath = 하루 성장, Sunshine Shard = 축복(수확량 +1, 마음 +)
    public bool TryUseEssence(Vector3Int cell, string itemName)
    {
        if (!IsReady) return false;
        CropData crop = Farm.GetCrop(cell.x, cell.y);
        if (crop == null)
        {
            HUD.Toast(Loc.T("Use it on a growing crop.", "자라는 작물에 쓰세요."));
            return false;
        }

        if (itemName == "Earth's Breath")
        {
            if (crop.IsMature)
            {
                HUD.Toast(Loc.T("This crop is already ripe.", "이 작물은 벌써 익었어요."));
                return false;
            }
            crop.daysGrown++;
            HUD.Toast(Loc.T("The crop breathes in the earth's energy and grows!", "작물이 땅의 기운을 들이마시고 쑥 자랐어요!"));
        }
        else if (itemName == "Sunshine Shard")
        {
            if (crop.blessed)
            {
                HUD.Toast(Loc.T("This crop is already glowing with sunlight.", "이 작물은 벌써 햇살로 반짝여요."));
                return false;
            }
            crop.blessed = true;
            HUD.Toast(Loc.T("Warm sunlight wraps around the crop. It will ripen golden.", "따스한 햇살이 작물을 감싸요. 황금빛으로 익을 거예요."));
        }
        else
        {
            return false;
        }

        Data.RemoveItem(itemName, 1);
        RefreshCell(cell);
        return true;
    }
}
