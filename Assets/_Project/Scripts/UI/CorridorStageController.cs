using UnityEngine;

/// <summary>
/// 三關連續直線走廊的階段控制器（陳永威 / 01_Game）：
/// 不重載場景，讓玩家從 Lv1 穿過第一道艙門直走進 Lv2，再穿過第二道艙門直走進 Lv3，
/// 最後打開第三道艙門進入終點逃生艙並顯示結算畫面。
/// 不修改 Core / Player / Data 任何既有腳本，僅透過既有的 UnityEvent 與公開欄位串接。
/// </summary>
public class CorridorStageController : MonoBehaviour
{
    [Header("場景參考")]
    public PlayerHealth playerHealth;
    public EchoPresenter echoPresenter;
    public GameObject resultPanel;
    public GameObject lv1EchoZonesRoot;

    [Header("音效音量（撿鑰匙卡／開門音效）")]
    [Range(0f, 1f)] public float echoSfxVolume = 0.10f;

    [Header("三關設定、重生點與障礙控制器（依序 Lv1, Lv2, Lv3）")]
    public LevelConfig[] stageConfigs;
    public Transform[] stageSpawnPoints;
    public StageHazardController[] stageHazards;

    public int CurrentStageIndex { get; private set; } = 0;

    bool isResultOpen;
    float resultInputReadyTime;

    void Start()
    {
        isResultOpen = false;
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (echoPresenter != null && echoPresenter.soundSource != null)
            echoPresenter.soundSource.volume = echoSfxVolume;

        ApplyStage(0, showTransitionHint: false);
    }

    void Update()
    {
        // VR 模式下通關結算畫面（無滑鼠游標）：按手把 ✕ 或 Cardboard 鍵「再玩一次」，按 ○「返回主選單」
        if (!isResultOpen || !VrStereoCanvasAdapter.IsVrStereoActive) return;
        if (Time.unscaledTime < resultInputReadyTime) return;

        if (VrStereoCanvasAdapter.WasVrConfirmPressed())
        {
            isResultOpen = false;
            GameManager.Instance?.StartNewGame();
        }
        else if (VrStereoCanvasAdapter.WasVrCancelPressed())
        {
            isResultOpen = false;
            GameManager.Instance?.ReturnToMainMenu();
        }
    }

    public void EnterStage2()
    {
        if (CurrentStageIndex >= 1) return;
        ApplyStage(1, showTransitionHint: true);
    }

    public void EnterStage3()
    {
        if (CurrentStageIndex >= 2) return;
        ApplyStage(2, showTransitionHint: true);
    }

    public void CompleteGame()
    {
        Debug.Log("[CorridorStageController] 已開啟第三道艙門並抵達逃生艙！");

        if (stageHazards != null)
        {
            foreach (var h in stageHazards)
                if (h != null) h.SetStageActive(false);
        }

        if (resultPanel != null)
            resultPanel.SetActive(true);

        isResultOpen = true;
        resultInputReadyTime = Time.unscaledTime + 0.8f;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ApplyStage(int index, bool showTransitionHint)
    {
        CurrentStageIndex = index;

        if (playerHealth != null && stageSpawnPoints != null && index < stageSpawnPoints.Length && stageSpawnPoints[index] != null)
            playerHealth.respawnPoint = stageSpawnPoints[index];

        // 切換目前啟動落石與漏電音效的關卡區段（確保只會聽到當前關卡的音效，絕不聽到其他關）
        if (stageHazards != null)
        {
            for (int i = 0; i < stageHazards.Length; i++)
            {
                if (stageHazards[i] != null)
                    stageHazards[i].SetStageActive(i == index);
            }
        }

        LevelConfig config = (stageConfigs != null && index < stageConfigs.Length) ? stageConfigs[index] : null;
        if (config != null)
        {
            if (lv1EchoZonesRoot != null)
                lv1EchoZonesRoot.SetActive(index == 0 && config.showEchoHints);

            if (echoPresenter != null)
            {
                echoPresenter.previewConfig = config;
                if (echoPresenter.levelText != null)
                    echoPresenter.levelText.text = config.levelDisplayName;

                if (showTransitionHint && index == 1 && echoPresenter.hints != null && config.showEchoHints)
                    echoPresenter.Show(echoPresenter.hints.levelTwo);
                else if (!config.showEchoHints && echoPresenter.hintText != null)
                    echoPresenter.hintText.text = "";
            }

            Debug.Log($"[CorridorStageController] 切換至 {config.levelDisplayName}（連續走廊模式）");
        }
    }
}
