using UnityEngine;

/// <summary>
/// 00_MainMenu 主選單控制器（陳永威 / UI）：
/// - 進入主選單時解鎖游標並恢復 Time.timeScale = 1
/// - 控制「操作說明」面板開關
/// - 預設保持 3D 走廊背景鏡頭筆直穩定，不偏移
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("面板")]
    public GameObject controlsPanel;

    [Header("背景相機微幅呼吸擺動")]
    public Transform menuCamera;
    public float swayAngleX = 0.9f;
    public float swayAngleY = 1.8f;
    public float swaySpeed = 0.42f;

    Quaternion baseCamRotation;
    bool hasBaseRotation;
    float vrInputReadyTime;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        vrInputReadyTime = Time.unscaledTime + 0.8f;

        if (controlsPanel != null)
            controlsPanel.SetActive(false);

        if (menuCamera != null)
        {
            baseCamRotation = menuCamera.localRotation;
            hasBaseRotation = true;
        }
    }

    void Update()
    {
        bool vrActive = VrStereoCanvasAdapter.IsVrStereoActive;

        // VR 模式下提供手把 ✕／Cardboard 按鍵快速開始遊戲，△ 切換操作說明，○ 關閉說明
        if (vrActive && Time.unscaledTime >= vrInputReadyTime)
        {
            if (VrStereoCanvasAdapter.WasVrInfoTogglePressed())
            {
                ToggleControlsPanel();
            }
            else if (controlsPanel != null && controlsPanel.activeSelf)
            {
                if (VrStereoCanvasAdapter.WasVrConfirmPressed() || VrStereoCanvasAdapter.WasVrCancelPressed())
                    CloseControlsPanel();
            }
            else if (VrStereoCanvasAdapter.WasVrConfirmPressed())
            {
                GameManager.Instance?.StartNewGame();
                return;
            }
        }

        // VR 模式下暫停鏡頭自動呼吸擺動，避免頭盔內無預警晃動造成暈眩
        if (!hasBaseRotation || menuCamera == null) return;
        if (vrActive)
        {
            menuCamera.localRotation = baseCamRotation;
            return;
        }
        if (Mathf.Approximately(swayAngleX, 0f) && Mathf.Approximately(swayAngleY, 0f)) return;

        float t = Time.unscaledTime * swaySpeed;
        float pitch = Mathf.Sin(t * 0.8f) * swayAngleX;
        float yaw = Mathf.Sin(t * 0.55f) * swayAngleY;
        menuCamera.localRotation = baseCamRotation * Quaternion.Euler(pitch, yaw, 0f);
    }

    public void OpenControlsPanel()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(true);
    }

    public void CloseControlsPanel()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(false);
    }

    public void ToggleControlsPanel()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(!controlsPanel.activeSelf);
    }
}
