using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 00_MainMenu 主選單控制器（陳永威 / UI）：
/// - 進入主選單時解鎖游標並恢復 Time.timeScale = 1
/// - 控制「操作說明」面板開關
/// - 預設保持 3D 走廊背景鏡頭筆直穩定，不偏移
/// - VR（Cardboard）模式：背景相機跟著頭轉，搭配 VrGazePointer 用視線準心選按鈕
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
    InputAction headRotationAction;

    void Awake()
    {
        // 與 PlayerController 相同的 Cardboard 頭部轉向來源。
        // 主選單相機沒有 PlayerController，沒套用的話 VR 裡轉頭畫面不會動，準心也就移不到其他按鈕上
        headRotationAction = new InputAction("MenuHeadRotation", InputActionType.PassThrough,
            "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
    }

    void OnEnable()
    {
        headRotationAction?.Enable();
        Application.onBeforeRender += OnBeforeRender;
    }

    void OnDisable()
    {
        Application.onBeforeRender -= OnBeforeRender;
        headRotationAction?.Disable();
    }

    void OnDestroy()
    {
        headRotationAction?.Dispose();
    }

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

        // VR 模式下按鈕由 VrGazePointer 以「視線準心 + Cardboard 鍵／注視」點選；
        // 這裡只保留手把快捷鍵：△ 切換操作說明，○ 關閉說明
        if (vrActive && Time.unscaledTime >= vrInputReadyTime)
        {
            if (VrStereoCanvasAdapter.WasVrInfoTogglePressed())
                ToggleControlsPanel();
            else if (controlsPanel != null && controlsPanel.activeSelf && VrStereoCanvasAdapter.WasVrCancelPressed())
                CloseControlsPanel();
        }

        if (!hasBaseRotation || menuCamera == null) return;

        // VR 模式下暫停鏡頭自動呼吸擺動（避免無預警晃動造成暈眩），改為跟著玩家的頭轉
        if (vrActive)
        {
            ApplyHeadRotation();
            return;
        }
        if (Mathf.Approximately(swayAngleX, 0f) && Mathf.Approximately(swayAngleY, 0f)) return;

        float t = Time.unscaledTime * swaySpeed;
        float pitch = Mathf.Sin(t * 0.8f) * swayAngleX;
        float yaw = Mathf.Sin(t * 0.55f) * swayAngleY;
        menuCamera.localRotation = baseCamRotation * Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnBeforeRender()
    {
        // 算圖前再更新一次頭的角度，降低 VR 延遲
        if (hasBaseRotation && menuCamera != null && VrStereoCanvasAdapter.IsVrStereoActive)
            ApplyHeadRotation();
    }

    void ApplyHeadRotation()
    {
        menuCamera.localRotation = baseCamRotation * ReadHeadRotation();
    }

    Quaternion ReadHeadRotation()
    {
        if (headRotationAction == null) return Quaternion.identity;

        InputControl<Quaternion> fallback = null;
        foreach (var control in headRotationAction.controls)
        {
            if (!(control is InputControl<Quaternion> rotation) || !control.device.added) continue;

            // 優先使用真的 XR 裝置（Cardboard），其次才是 XR 模擬器的假頭盔
            string interfaceName = control.device.description.interfaceName;
            if (!string.IsNullOrEmpty(interfaceName) && interfaceName.StartsWith("XRInput"))
                return rotation.ReadValue();
            if (fallback == null) fallback = rotation;
        }

        return fallback != null ? fallback.ReadValue() : Quaternion.identity;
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
