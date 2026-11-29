using UnityEngine;
using TMPro;

public class LevelManager : MonoBehaviour
{
    [Header("UI 顯示（確認進入下一關用）")]
    [SerializeField] private TMP_Text levelIndicatorText;

    private void Start()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogError("[LevelManager] 場景中找不到 GameManager，請確認是否已放置 GameManager Prefab。");
            return;
        }

        LevelConfig config = GameManager.Instance.CurrentLevelConfig;
        if (config == null) return;

        ApplyLevelConfig(config);
    }

    private void ApplyLevelConfig(LevelConfig config)
    {
        if (levelIndicatorText != null)
        {
            levelIndicatorText.text = config.levelDisplayName;
        }

        Debug.Log($"[LevelManager] 已套用 {config.levelDisplayName} | 落石間隔: {config.rockSpawnInterval}s | 漏電地板數: {config.activeElectricFloorCount}");
    }
}