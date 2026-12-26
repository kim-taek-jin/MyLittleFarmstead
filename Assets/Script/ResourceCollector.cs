using UnityEngine;

// 플레이어에 붙어 있음. 떨어진 사과는 닿으면 줍고, 삭정이와 박힌 돌은 옆에서 [E]로 얻습니다 (GatherSpot이 부름).
// 얻은 것은 그날 하루 동안 없다가 다음 날 다시 생깁니다.
public class ResourceCollector : MonoBehaviour
{
    [Header("드랍 확률 (%)")]
    [Range(0f, 100f)]
    [Tooltip("자연의 정수가 나올 기본 확률. 마음(Heart)이 높을수록 더 자주 발견합니다.")]
    public float specialItemDropChance = 10f;

    [Header("에너지 소모")]
    public float gatherEnergy = 4f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        DataManager data = DataManager.instance;
        if (data == null || data.IsGameOver || !other.CompareTag("Food")) return;

        data.MarkResourceCleared(other.gameObject);
        Destroy(other.gameObject);
        data.AddItem("Apple", 1);
        HUD.Toast(Loc.T("Picked up an Apple. (Right-click / F to eat)", "사과를 주웠어요. (오른쪽 클릭 / F로 먹기)"), 2.5f);
    }

    // 삭정이나 돌 하나를 얻음. 너무 지쳤으면 false
    public bool Gather(GameObject spot, bool wood, Vector2 at)
    {
        DataManager data = DataManager.instance;
        if (data == null || !data.UseEnergy(gatherEnergy)) return false;

        string item = wood ? "Wood" : "Stone";
        data.MarkResourceCleared(spot);
        data.AddItem(item);
        ActionFX.Pop(at, item);

        // 마음이 열려 있을수록 자연의 아름다움을 더 잘 발견합니다. (기본 확률의 50% ~ 150%)
        float chance = specialItemDropChance * (0.5f + data.heart / data.maxHeart);
        if (Random.Range(0f, 100f) < chance)
        {
            data.AddItem(wood ? "Sunshine Shard" : "Earth's Breath");
            string found = wood ? Loc.T("A warm Sunshine Shard was hidden in the branches!", "나뭇가지 사이에 따뜻한 햇살 조각이 숨어 있었어요!")
                                : Loc.T("You found Earth's Breath beneath the stone!", "돌 밑에서 대지의 숨결을 찾았어요!");
            HUD.Toast($"<color=#ffe28a>{found}</color>");
        }
        return true;
    }
}
