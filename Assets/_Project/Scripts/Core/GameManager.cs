using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("關卡設定清單（依序放入 Lv1, Lv2, Lv3）")]
    [SerializeField] private List<LevelConfig> levelConfigs = new List<LevelConfig>();

    [Header("場景名稱")]
    [SerializeField] private string gameSceneName = "01_Game";
    [SerializeField] private string mainMenuSceneName = "00_MainMenu";

    public int CurrentLevelIndex { get; private set; } = 0;

    public LevelConfig CurrentLevelConfig
    {
        get
        {
            if (levelConfigs == null || levelConfigs.Count == 0)
            {
                Debug.LogError("[GameManager] 尚未指派任何 LevelConfig！");
                return null;
            }
            int safeIndex = Mathf.Clamp(CurrentLevelIndex, 0, levelConfigs.Count - 1);
            return levelConfigs[safeIndex];
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 從第一關開始遊戲（供主選單按鈕呼叫）
    /// </summary>
    public void StartNewGame()
    {
        CurrentLevelIndex = 0;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// 過關時呼叫（供艙門感應區呼叫）
    /// </summary>
    [ContextMenu("測試：完成當前關卡")]
    public void CompleteLevel()
    {
        CurrentLevelIndex++;

        if (CurrentLevelIndex < levelConfigs.Count)
        {
            Debug.Log($"[GameManager] 進入下一關：{CurrentLevelConfig.levelDisplayName}");
            SceneManager.LoadScene(gameSceneName);
        }
        else
        {
            Debug.Log("[GameManager] 已通關所有關卡！");
            // 本週若尚未製作結算畫面，暫時回到第一關或主選單
            CurrentLevelIndex = 0;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    /// <summary>
    /// 玩家死亡（3顆心歸零）時呼叫，重來當前關卡
    /// </summary>
    [ContextMenu("測試：重來當前關卡")]
    public void RestartCurrentLevel()
    {
        Debug.Log($"[GameManager] 重新開始關卡：{CurrentLevelConfig.levelDisplayName}");
        SceneManager.LoadScene(gameSceneName);
    }
}