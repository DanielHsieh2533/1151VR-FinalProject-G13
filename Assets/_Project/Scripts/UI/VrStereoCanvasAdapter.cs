using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
#if G13_CARDBOARD
using Google.XR.Cardboard;
#endif

/// <summary>
/// VR 雙眼 UI 自動適配器（陳永威）：
/// 解決 Google Cardboard / XR 雙眼立體模式下，Screen Space - Overlay Canvas 只會出現在單眼（右眼）的問題。
///
/// 運作方式：
/// - 電腦版／編輯器／非 VR 平面畫面：完全不更動，維持原本 Screen Space - Overlay。
/// - 進入 VR 雙眼模式（XRSettings.isDeviceActive 或 Camera.stereoEnabled）：
///   自動把場景中所有 Overlay Canvas（MainMenuCanvas、GameHUD、EchoCanvas）轉成 World Space，
///   貼合在主相機正前方安全視野內（雙眼完全同步顯示，不裁切角落愛心與字幕，靠近牆面自動拉近避免穿牆）。
/// - 有可點按鈕的 Canvas（主選單、通關結算畫面）：改為「固定在空間中」不跟著頭轉，
///   玩家轉頭讓 VrGazePointer 的準心對準按鈕即可選取（純 HUD 仍跟著頭）。
/// - 離開 VR 模式時自動還原回原本的 Screen Space - Overlay。
///
/// 使用 RuntimeInitializeOnLoadMethod 自動啟動，不需修改任何組員腳本或 Prefab（含 EchoSupport）。
/// </summary>
public class VrStereoCanvasAdapter : MonoBehaviour
{
    const float BaseHudDistance = 1.15f;
    const float MinHudDistance = 0.26f;
    const float StereoSafeFillRatio = 0.72f;
    const float FallbackSafeFillRatio = 0.84f;
    const float ReferenceWidth = 1920f;
    const float ReferenceHeight = 1080f;
    const float DepthStepPerCanvas = 0.004f;
    const float AnchoredMenuFillScale = 0.9f;     // 固定在空間的選單略縮小，轉頭不用轉太大角度就能看到每個按鈕
    const float ReanchorAngle = 65f;              // 玩家把頭轉離選單超過這個角度…
    const float ReanchorDelay = 1.2f;             // …持續這麼久，選單就移回玩家正前方

    static VrStereoCanvasAdapter instance;

    /// <summary>目前是否處於 XR / Cardboard 雙眼立體渲染模式。</summary>
    public static bool IsVrStereoActive
    {
        get
        {
            if (XRSettings.enabled && XRSettings.isDeviceActive) return true;
            Camera cam = Camera.main;
            return cam != null && cam.stereoEnabled;
        }
    }

    /// <summary>VR 模式下是否按下「確認」鍵（PS4 手把 ✕ 或 Cardboard 按鈕／螢幕點擊）。由 VrGazePointer 用來點選準心對準的按鈕。</summary>
    public static bool WasVrConfirmPressed()
    {
        if (!IsVrStereoActive) return false;

        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
            return true;

#if G13_CARDBOARD
        if (Api.IsTriggerPressed)
            return true;
#else
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            // 避開上方 Cardboard 離開(X)與齒輪按鈕區域
            Vector2 pos = Touchscreen.current.primaryTouch.position.ReadValue();
            if (pos.y < Screen.height * 0.80f)
                return true;
        }
#endif
        return false;
    }

    /// <summary>VR 模式下是否按下「取消／返回」鍵（PS4 手把 ○）。</summary>
    public static bool WasVrCancelPressed()
    {
        if (!IsVrStereoActive) return false;
        return Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
    }

    /// <summary>VR 模式下是否按下「操作說明切換」鍵（PS4 手把 △）。</summary>
    public static bool WasVrInfoTogglePressed()
    {
        if (!IsVrStereoActive) return false;
        return Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
    }

    class TrackedCanvas
    {
        public Canvas canvas;
        public RectTransform rect;
        public CanvasScaler scaler;
        public RenderMode originalRenderMode;
        public Camera originalWorldCamera;
        public bool originalScalerEnabled;
        public Vector3 originalLocalPos;
        public Quaternion originalLocalRot;
        public Vector3 originalLocalScale;
        public Vector2 originalSizeDelta;
        public Vector2 originalPivot;
        public Vector2 originalAnchorMin;
        public Vector2 originalAnchorMax;
        public Vector2 originalAnchoredPos;
        public bool isConverted;

        public Selectable[] selectables;
        public bool isAnchored;
        public Vector3 anchorPosition;
        public Quaternion anchorRotation;
        public float anchorScale;
        public float offAxisSince = -1f;
    }

    readonly List<TrackedCanvas> tracked = new List<TrackedCanvas>();
    float nextScanTime;
    float smoothedDistance = BaseHudDistance;
    bool wasVrActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (instance != null) return;
        var go = new GameObject("[VrStereoCanvasAdapter]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<VrStereoCanvasAdapter>();
        go.AddComponent<VrGazePointer>();
    }

    /// <summary>
    /// 取得目前 VR 模式下「固定在空間、有可點按鈕」的 Canvas（供 VrGazePointer 做視線選取）。
    /// </summary>
    public static void GetInteractiveCanvases(List<Canvas> results)
    {
        results.Clear();
        if (instance == null) return;

        foreach (var item in instance.tracked)
        {
            if (item.canvas != null && item.isConverted && item.isAnchored && item.canvas.isActiveAndEnabled)
                results.Add(item.canvas);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.onBeforeRender += OnBeforeRender;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Application.onBeforeRender -= OnBeforeRender;
    }

    void OnDestroy()
    {
        RestoreAll();
        if (instance == this) instance = null;
    }

    void Start()
    {
        ScanCanvases();
        SyncState(force: true);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        tracked.Clear();
        smoothedDistance = BaseHudDistance;
        ScanCanvases();
        SyncState(force: true);
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextScanTime)
        {
            nextScanTime = Time.unscaledTime + 0.5f;
            ScanCanvases();
        }

        SyncState(force: false);

        if (wasVrActive)
            UpdateWorldSpacePoses();
    }

    [BeforeRenderOrder(1000)]
    void OnBeforeRender()
    {
        // Order = 1000 確保排在 PlayerController.OnBeforeRender (預設 0) 之後執行，
        // 讀取到最新一幀的 Cardboard 頭部旋轉，徹底消除轉頭 1 幀延遲與殘影
        if (wasVrActive)
            UpdateWorldSpacePoses();
    }

    void SyncState(bool force)
    {
        bool vrNow = IsVrStereoActive;
        if (!vrNow && !wasVrActive && !force) return;

        if (vrNow)
        {
            wasVrActive = true;
            Camera cam = Camera.main;
            if (cam == null) return;

            bool anyConverted = false;
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                var item = tracked[i];
                if (item.canvas == null)
                {
                    tracked.RemoveAt(i);
                    continue;
                }

                if (!item.isConverted)
                {
                    ConvertToVrWorldSpace(item, cam);
                    anyConverted = true;
                }
            }

            if (anyConverted || force)
                UpdateWorldSpacePoses();
        }
        else if (wasVrActive)
        {
            wasVrActive = false;
            RestoreAll();
        }
    }

    void ScanCanvases()
    {
        // 清理已銷毀的參考，並更新每個 Canvas 底下的按鈕清單（按鈕可能是之後才生成的）
        for (int i = tracked.Count - 1; i >= 0; i--)
        {
            if (tracked[i].canvas == null)
                tracked.RemoveAt(i);
            else
                tracked[i].selectables = tracked[i].canvas.GetComponentsInChildren<Selectable>(true);
        }

        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c == null || !c.isRootCanvas) continue;

            // 只納管原本是 Overlay 或 ScreenSpaceCamera 的 HUD/UI Canvas
            if (c.renderMode == RenderMode.WorldSpace) continue;

            bool exists = false;
            for (int i = 0; i < tracked.Count; i++)
            {
                if (tracked[i].canvas == c) { exists = true; break; }
            }
            if (exists) continue;

            var rt = c.GetComponent<RectTransform>();
            if (rt == null) continue;

            tracked.Add(new TrackedCanvas
            {
                canvas = c,
                rect = rt,
                scaler = c.GetComponent<CanvasScaler>(),
                originalRenderMode = c.renderMode,
                originalWorldCamera = c.worldCamera,
                originalScalerEnabled = c.GetComponent<CanvasScaler>() != null && c.GetComponent<CanvasScaler>().enabled,
                originalLocalPos = rt.localPosition,
                originalLocalRot = rt.localRotation,
                originalLocalScale = rt.localScale,
                originalSizeDelta = rt.sizeDelta,
                originalPivot = rt.pivot,
                originalAnchorMin = rt.anchorMin,
                originalAnchorMax = rt.anchorMax,
                originalAnchoredPos = rt.anchoredPosition,
                isConverted = false,
                selectables = c.GetComponentsInChildren<Selectable>(true)
            });
        }

        // 依 sortingOrder 由小到大排序（數字越大排越前面，避免多個 Canvas 重疊 Z-fighting）
        tracked.Sort((a, b) =>
        {
            int orderA = a.canvas != null ? a.canvas.sortingOrder : 0;
            int orderB = b.canvas != null ? b.canvas.sortingOrder : 0;
            return orderA.CompareTo(orderB);
        });
    }

    void ConvertToVrWorldSpace(TrackedCanvas item, Camera cam)
    {
        if (item.scaler != null)
            item.scaler.enabled = false;

        item.canvas.renderMode = RenderMode.WorldSpace;
        item.canvas.worldCamera = cam;
        item.canvas.additionalShaderChannels |=
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        item.rect.anchorMin = new Vector2(0.5f, 0.5f);
        item.rect.anchorMax = new Vector2(0.5f, 0.5f);
        item.rect.pivot = new Vector2(0.5f, 0.5f);
        item.rect.sizeDelta = new Vector2(ReferenceWidth, ReferenceHeight);
        LayoutRebuilder.ForceRebuildLayoutImmediate(item.rect);
        item.isConverted = true;
    }

    void RestoreAll()
    {
        foreach (var item in tracked)
        {
            if (item.canvas == null || !item.isConverted) continue;

            item.canvas.renderMode = item.originalRenderMode;
            item.canvas.worldCamera = item.originalWorldCamera;
            if (item.scaler != null)
                item.scaler.enabled = item.originalScalerEnabled;

            item.rect.anchorMin = item.originalAnchorMin;
            item.rect.anchorMax = item.originalAnchorMax;
            item.rect.pivot = item.originalPivot;
            item.rect.sizeDelta = item.originalSizeDelta;
            item.rect.anchoredPosition = item.originalAnchoredPos;
            item.rect.localPosition = item.originalLocalPos;
            item.rect.localRotation = item.originalLocalRot;
            item.rect.localScale = item.originalLocalScale;
            item.isConverted = false;
            item.isAnchored = false;
        }
    }

    /// <summary>Canvas 底下是否有「目前看得到、可以點」的按鈕（主選單、結算畫面開啟時）。</summary>
    static bool HasActiveSelectable(TrackedCanvas item)
    {
        if (item.selectables == null || !item.canvas.isActiveAndEnabled) return false;

        foreach (Selectable s in item.selectables)
        {
            if (s != null && s.isActiveAndEnabled && s.IsInteractable())
                return true;
        }
        return false;
    }

    /// <summary>把選單固定在玩家「此刻」正前方的空間中（之後轉頭選單不動，準心才能移到不同按鈕上）。</summary>
    void AnchorInFront(TrackedCanvas item, Camera cam, int convertedIndex)
    {
        Transform camT = cam.transform;
        float dist = Mathf.Max(MinHudDistance, ComputeSafeDistance(cam) - convertedIndex * DepthStepPerCanvas);
        ComputeSafeEyeBox(cam, dist, out float safeW, out float safeH);

        item.anchorScale = Mathf.Min(safeH / ReferenceHeight, safeW / ReferenceWidth) * AnchoredMenuFillScale;
        item.anchorPosition = camT.position + camT.forward * dist;
        item.anchorRotation = Quaternion.LookRotation(camT.forward, camT.up);
        item.isAnchored = true;
        item.offAxisSince = -1f;
    }

    void UpdateAnchoredPose(TrackedCanvas item, Camera cam, int convertedIndex)
    {
        Transform camT = cam.transform;

        // 玩家轉頭離開選單太久（例如回頭看走廊），自動把選單搬回正前方，避免找不到選單
        Vector3 toMenu = item.anchorPosition - camT.position;
        if (toMenu.sqrMagnitude > 1e-6f && Vector3.Angle(camT.forward, toMenu) > ReanchorAngle)
        {
            if (item.offAxisSince < 0f) item.offAxisSince = Time.unscaledTime;
            else if (Time.unscaledTime - item.offAxisSince > ReanchorDelay) AnchorInFront(item, cam, convertedIndex);
        }
        else
        {
            item.offAxisSince = -1f;
        }

        item.rect.SetPositionAndRotation(item.anchorPosition, item.anchorRotation);
        ApplyWorldScale(item, item.anchorScale);
    }

    static void ApplyWorldScale(TrackedCanvas item, float scale)
    {
        // 抵銷父物件縮放（例如 EchoCanvas 掛在 EchoSupport 下），確保世界縮放精準一致
        Transform parent = item.rect.parent;
        if (parent != null)
        {
            Vector3 ps = parent.lossyScale;
            item.rect.localScale = new Vector3(
                Mathf.Abs(ps.x) > 1e-4f ? scale / ps.x : scale,
                Mathf.Abs(ps.y) > 1e-4f ? scale / ps.y : scale,
                Mathf.Abs(ps.z) > 1e-4f ? scale / ps.z : scale);
        }
        else
        {
            item.rect.localScale = Vector3.one * scale;
        }
    }

    void UpdateWorldSpacePoses()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // 確保主相機看得到 UI Layer（Layer 5）與 Default Layer（Layer 0）
        cam.cullingMask |= (1 << 5);

        // 若正前方很近有牆壁或關著的艙門，動態把 HUD 拉近到牆前並等比例縮小（視覺大小維持完全一致，絕不穿牆）
        float targetDist = ComputeSafeDistance(cam);
        smoothedDistance = Mathf.Lerp(smoothedDistance, targetDist, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));

        // 計算單眼可視範圍：優先直接讀取 Cardboard 真實立體投影矩陣，
        // 並乘上圓形鏡片安全係數，確保 16:9 四角（右上愛心／下方 Echo 字幕）都落在雙眼清晰區內
        ComputeSafeEyeBox(cam, smoothedDistance, out float safeW, out float safeH);

        float scaleByH = safeH / ReferenceHeight;
        float scaleByW = safeW / ReferenceWidth;
        float baseScale = Mathf.Min(scaleByH, scaleByW);

        Transform camT = cam.transform;
        int convertedIndex = 0;

        for (int i = 0; i < tracked.Count; i++)
        {
            var item = tracked[i];
            if (item.canvas == null || !item.isConverted) continue;

            if (item.canvas.worldCamera != cam)
                item.canvas.worldCamera = cam;

            // 有可點按鈕的選單：固定在空間中，讓視線準心可以對準不同按鈕
            if (HasActiveSelectable(item))
            {
                if (!item.isAnchored) AnchorInFront(item, cam, convertedIndex);
                UpdateAnchoredPose(item, cam, convertedIndex);
                convertedIndex++;
                continue;
            }
            item.isAnchored = false;

            // sortingOrder 越高放越前面（距離微縮 4mm），避免 GameHUD 與 EchoCanvas 重疊閃爍
            float dist = Mathf.Max(MinHudDistance * 0.85f, smoothedDistance - convertedIndex * DepthStepPerCanvas);
            float scale = baseScale * (dist / Mathf.Max(0.05f, smoothedDistance));

            item.rect.position = camT.position + camT.forward * dist;
            item.rect.rotation = camT.rotation;
            ApplyWorldScale(item, scale);
            convertedIndex++;
        }
    }

    static void ComputeSafeEyeBox(Camera cam, float distance, out float safeW, out float safeH)
    {
        if (cam.stereoEnabled)
        {
            Matrix4x4 proj = cam.GetStereoProjectionMatrix(Camera.StereoscopicEye.Left);
            if (proj.m00 > 0.05f && proj.m11 > 0.05f)
            {
                safeW = (2f * distance / proj.m00) * StereoSafeFillRatio;
                safeH = (2f * distance / proj.m11) * StereoSafeFillRatio;
                return;
            }
        }

        float fovV = Mathf.Clamp(cam.fieldOfView, 45f, 105f);
        float frustumH = 2f * distance * Mathf.Tan(fovV * 0.5f * Mathf.Deg2Rad);
        float eyeAspect = cam.aspect > 0.2f ? cam.aspect : 1.0f;
        float effectiveEyeAspect = Mathf.Min(eyeAspect, 1.05f);
        safeW = frustumH * effectiveEyeAspect * FallbackSafeFillRatio;
        safeH = frustumH * FallbackSafeFillRatio;
    }

    float ComputeSafeDistance(Camera cam)
    {
        Vector3 origin = cam.transform.position;
        Vector3 dir = cam.transform.forward;
        float closest = BaseHudDistance;

        RaycastHit[] hits = Physics.SphereCastAll(origin, 0.08f, dir, BaseHudDistance, ~0, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.CompareTag("Player")) continue;
            if (hit.distance > 0.05f && hit.distance - 0.08f < closest)
                closest = hit.distance - 0.08f;
        }

        return Mathf.Clamp(closest, MinHudDistance, BaseHudDistance);
    }
}
