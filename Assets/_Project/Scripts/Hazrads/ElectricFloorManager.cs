using System.Collections;
using UnityEngine;

/// <summary>
/// 管理走廊上的 8 塊漏電地板：依 LevelConfig 啟用 N 塊，並依閃爍間隔通電/斷電。
/// electricFloorBlinkInterval &lt;= 0 代表不閃（一直通電，Lv1）。
/// </summary>
public class ElectricFloorManager : MonoBehaviour
{
    [SerializeField] ElectricFloor[] tiles;
    [SerializeField] string playerTag = "Player";
    [SerializeField] int fallbackCount = 2;
    [SerializeField] float fallbackBlinkInterval = 0f;

    void Start()
    {
        int count = fallbackCount;
        float blink = fallbackBlinkInterval;

        if (GameManager.Instance != null)
        {
            var cfg = GameManager.Instance.CurrentLevelConfig;
            if (cfg != null)
            {
                count = cfg.activeElectricFloorCount;
                blink = cfg.electricFloorBlinkInterval;
            }
        }
        else Debug.LogWarning("[ElectricFloorManager] 場景沒有 GameManager，使用預設值");

        var playerObj = GameObject.FindWithTag(playerTag);
        if (playerObj == null) Debug.LogWarning("[ElectricFloorManager] 找不到 Player（Tag 要設成 Player）");

        // 隨機選出 count 塊啟用（Fisher-Yates 洗牌）
        count = Mathf.Clamp(count, 0, tiles.Length);
        int[] idx = new int[tiles.Length];
        for (int i = 0; i < idx.Length; i++) idx[i] = i;
        for (int i = idx.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (idx[i], idx[j]) = (idx[j], idx[i]);
        }

        for (int i = 0; i < tiles.Length; i++) tiles[i].SetTileEnabled(false);
        for (int i = 0; i < count; i++)
        {
            var t = tiles[idx[i]];
            if (playerObj != null) t.Bind(playerObj.transform);
            t.SetTileEnabled(true);
        }

        if (blink <= 0f) SetAllPowered(true);
        else StartCoroutine(BlinkLoop(blink));
    }

    IEnumerator BlinkLoop(float interval)
    {
        bool on = true;
        while (true)
        {
            SetAllPowered(on);
            yield return new WaitForSeconds(interval);
            on = !on;
        }
    }

    void SetAllPowered(bool on)
    {
        foreach (var t in tiles) t.SetPowered(on);
    }
}
