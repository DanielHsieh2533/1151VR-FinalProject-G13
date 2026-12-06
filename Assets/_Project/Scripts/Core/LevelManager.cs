using UnityEngine;
using TMPro;

public class LevelManager : MonoBehaviour
{
    [Header("UI 顯示")]
    [SerializeField] private TMP_Text levelIndicatorText;
    [Tooltip("通關 Lv3 後要顯示的結算畫面 Panel（交由場景/UI 組員綁定）")]
    [SerializeField] private GameObject resultPanel;

    private void Start()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }

        if (GameManager.Instance == null)
        {
            Debug.LogError("[LevelManager] 場景中找不到 GameManager，請確認是否已放置 GameManager Prefab。");
            return;
        }

        GameManager.Instance.OnGameCompleted += HandleGameCompleted;

        LevelConfig config = GameManager.Instance.CurrentLevelConfig;
        if (config == null) return;

        ApplyLevelConfig(config);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameCompleted -= HandleGameCompleted;
        }
    }

    private void ApplyLevelConfig(LevelConfig config)
    {
        if (levelIndicatorText != null)
        {
            levelIndicatorText.text = config.levelDisplayName;
        }

        Debug.Log($"[LevelManager] 已套用 {config.levelDisplayName} | 落石間隔: {config.rockSpawnInterval}s | 漏電地板數: {config.activeElectricFloorCount}");
    }

    private void HandleGameCompleted()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }

        Time.timeScale = 0f;
        GameManager.Instance.UnlockCursor();
    }
}