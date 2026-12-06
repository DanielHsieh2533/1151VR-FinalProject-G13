using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("關卡設定清單（依序放入 Lv1, Lv2, Lv3）")]
    [SerializeField] private List<LevelConfig> levelConfigs = new List<LevelConfig>();

    [Header("場景名稱")]
    [SerializeField] private string mainMenuSceneName = "00_MainMenu";
    [SerializeField] private string gameSceneName = "01_Game";

    [Header("結算畫面模式")]
    [Tooltip("勾選：通關後切換到獨立結算場景；不勾選：在 01_Game 內觸發結算 UI 事件")]
    [SerializeField] private bool useSeparateResultScene = false;
    [SerializeField] private string resultSceneName = "02_Result";

    public int CurrentLevelIndex { get; private set; } = 0;
    public bool IsGameCompleted { get; private set; } = false;

    /// <summary>
    /// 通過最後一關（Lv3）時觸發，供 LevelManager 顯示結算畫面
    /// </summary>
    public event Action OnGameCompleted;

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
    /// 從 Lv1 開始新遊戲（供主選單「開始遊戲」與結算畫面「再玩一次」呼叫）
    /// </summary>
    public void StartNewGame()
    {
        Time.timeScale = 1f;
        IsGameCompleted = false;
        CurrentLevelIndex = 0;
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// 過關時呼叫（供艙門感應區呼叫）
    /// </summary>
    [ContextMenu("測試：完成當前關卡")]
    public void CompleteLevel()
    {
        if (IsGameCompleted) return;

        CurrentLevelIndex++;

        if (CurrentLevelIndex < levelConfigs.Count)
        {
            Debug.Log($"[GameManager] 進入下一關：{CurrentLevelConfig.levelDisplayName}");
            SceneManager.LoadScene(gameSceneName);
        }
        else
        {
            IsGameCompleted = true;
            Debug.Log("[GameManager] 已通關所有關卡，進入結算畫面。");

            if (useSeparateResultScene)
            {
                SceneManager.LoadScene(resultSceneName);
            }
            else
            {
                OnGameCompleted?.Invoke();
            }
        }
    }

    /// <summary>
    /// 玩家死亡（3 顆心歸零）時呼叫，重來當前關卡
    /// </summary>
    [ContextMenu("測試：重來當前關卡")]
    public void RestartCurrentLevel()
    {
        Time.timeScale = 1f;
        Debug.Log($"[GameManager] 重新開始關卡：{CurrentLevelConfig.levelDisplayName}");
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// 返回主選單（供結算畫面或暫停選單呼叫）
    /// </summary>
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        IsGameCompleted = false;
        CurrentLevelIndex = 0;
        UnlockCursor();
        SceneManager.LoadScene(mainMenuSceneName);
    }

    /// <summary>
    /// 結束應用程式（供主選單「離開遊戲」按鈕呼叫）
    /// </summary>
    public void QuitGame()
    {
        Debug.Log("[GameManager] 退出遊戲。");
        Application.Quit();
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}