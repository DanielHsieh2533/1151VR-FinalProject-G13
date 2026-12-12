using System.Collections;
using UnityEngine;

/// <summary>
/// 落石生成器：依 LevelConfig.rockSpawnInterval 週期性在落石區 A(、B) 產生落石。
/// 流程：地上先出現紅圈 → 等 warningSeconds → 在正上方生成石頭往下掉。
/// 落石區 B 只在間隔 &lt; zoneBActiveBelowInterval 時啟用（Lv1=6 秒不啟用，Lv2=4、Lv3=2.5 啟用）。
/// </summary>
public class RockSpawner : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] GameObject rockPrefab;
    [SerializeField] GameObject warningPrefab;

    [Header("落石區（BoxCollider 設成 Is Trigger 當範圍用）")]
    [SerializeField] BoxCollider zoneA;
    [SerializeField] BoxCollider zoneB;
    [SerializeField] float zoneBActiveBelowInterval = 5f;

    [Header("參數")]
    [SerializeField] float warningSeconds = 1f;
    [SerializeField] float dropHeight = 8f;
    [SerializeField] float fallbackInterval = 6f; // 沒有 GameManager 時使用
    [SerializeField] LayerMask groundMask = ~0;

    float interval;

    void Start()
    {
        interval = fallbackInterval;
        if (GameManager.Instance != null)
        {
            var cfg = GameManager.Instance.CurrentLevelConfig;
            if (cfg != null) interval = cfg.rockSpawnInterval;
        }
        else Debug.LogWarning("[RockSpawner] 場景沒有 GameManager，使用預設間隔");

        StartCoroutine(SpawnLoop());
    }

    IEnumerator SpawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(interval);
            if (zoneA != null) StartCoroutine(DropRoutine(zoneA));
            if (zoneB != null && interval < zoneBActiveBelowInterval)
                StartCoroutine(DropRoutine(zoneB));
        }
    }

    IEnumerator DropRoutine(BoxCollider zone)
    {
        Bounds b = zone.bounds;
        float x = Random.Range(b.min.x, b.max.x);
        float z = Random.Range(b.min.z, b.max.z);

        // 找地面高度，紅圈貼在地上
        float groundY = b.min.y;
        Vector3 rayStart = new Vector3(x, b.max.y + dropHeight, z);
        if (Physics.Raycast(rayStart, Vector3.down, out var hit, 100f, groundMask,
                            QueryTriggerInteraction.Ignore))
            groundY = hit.point.y;

        GameObject warning = null;
        if (warningPrefab != null)
            warning = Instantiate(warningPrefab, new Vector3(x, groundY + 0.03f, z), Quaternion.identity);

        yield return new WaitForSeconds(warningSeconds);
        if (warning != null) Destroy(warning);

        Instantiate(rockPrefab, new Vector3(x, groundY + dropHeight, z), Random.rotation);
    }
}
