#if G13_CARDBOARD
using System.Collections;
using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

/// <summary>
/// Cardboard 手機 VR 的開關與按鈕處理（劉承勳）。
///
/// 不用放進任何場景：在 Android 手機上啟動遊戲時會自動建立，換關也會一直留著，
/// 所以 01_Game 不需要改。電腦上（包含編輯器）完全不會執行。
///
/// 手機上的操作：
///   - 第一次開啟：會跳出掃描 Cardboard 紙盒上 QR Code 的畫面（掃完才知道鏡片參數）
///   - 畫面上方的 X：離開 VR 模式；離開後點一下螢幕就回到 VR
///   - 畫面上方的齒輪：重新掃描紙盒 QR Code
///   - 手把的 OPTIONS 鍵：把「現在面對的方向」設成正前方
///   - 每次載入關卡（換關、死掉重來）也會自動重新置中
///
/// 移動、轉頭都在 PlayerController 處理，這支只管 Cardboard 本身。
/// </summary>
public class CardboardSession : MonoBehaviour
{
    const float NonVrFieldOfView = 60f;

    static CardboardSession instance;

    // 正在啟動 VR 時不要再啟動一次：連點螢幕會重複初始化 XR、重複開 QR Code 掃描畫面
    bool enteringVr;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateOnAndroid()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (instance != null) return;

        var go = new GameObject("[CardboardSession]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CardboardSession>();
#endif
    }

    static bool IsVrModeOn
    {
        get
        {
            var settings = XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.isInitializationComplete;
        }
    }

    void Start()
    {
        // 戴著紙盒不會碰螢幕，不關掉自動休眠的話玩到一半會黑掉
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        if (IsVrModeOn)
        {
            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
            Api.Recenter();
        }
        else
        {
            Debug.LogWarning("[CardboardSession] XR 沒有啟動。請確認 Project Settings → XR Plug-in Management → " +
                             "Android 分頁有勾 Cardboard XR Plugin 和 Initialize XR on Startup（選單 G13 → 劉承勳 → 3. 會幫你設定）");
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 換關時玩家身體會轉回走廊正前方，同時把頭的正前方對齊，不然玩家要扭頭才看得到前面
        if (IsVrModeOn) Api.Recenter();
    }

    void Update()
    {
        if (!IsVrModeOn)
        {
            if (!enteringVr && Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                StartCoroutine(EnterVr());
            return;
        }

        if (Api.IsCloseButtonPressed)
        {
            ExitVr();
            return;
        }

        if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();

        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            Api.Recenter();

        Api.UpdateScreenParams();
    }

    IEnumerator EnterVr()
    {
        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null) yield break;

        enteringVr = true;
        try
        {
            yield return manager.InitializeLoader();

            if (manager.activeLoader == null)
            {
                Debug.LogError("[CardboardSession] Cardboard XR 啟動失敗");
                yield break;
            }

            manager.StartSubsystems();

            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
            else if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();

            Api.Recenter();
        }
        finally
        {
            enteringVr = false;
        }
    }

    void ExitVr()
    {
        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null) return;

        manager.StopSubsystems();
        manager.DeinitializeLoader();

        // 離開 VR 後相機要恢復一般手機畫面的比例和視野
        var cam = Camera.main;
        if (cam != null)
        {
            cam.ResetAspect();
            cam.fieldOfView = NonVrFieldOfView;
        }
    }
}
#endif
