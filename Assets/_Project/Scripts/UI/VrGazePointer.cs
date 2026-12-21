using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// VR 注視準心（Gaze Pointer）：讓 Cardboard 雙眼模式下也能點選主選單、結算畫面的按鈕。
///
/// 為什麼需要：
/// - VR 模式下沒有滑鼠；點手機螢幕時，Unity 的 EventSystem 會把「觸控在螢幕上的座標」
///   當成單一相機的座標去打 UI，但雙眼畫面左右各一半，座標完全對不上，所以按鈕點不到。
/// - 這支腳本改成「用視線選」：畫面正中央有一個準心，看著哪個按鈕就選中哪個。
///
/// 操作方式（由 VrStereoCanvasAdapter 自動建立，不需放進場景）：
/// - 轉頭讓準心對準按鈕：按鈕會微微放大、準心外圈開始填滿
/// - 按 Cardboard 按鈕／點手機螢幕／按手把 ✕：立刻選取
/// - 或持續注視約 1.8 秒，外圈填滿後自動選取（適用沒有按鈕的紙盒）
///
/// VR 模式期間會暫停原本的螢幕觸控 UI 輸入模組，避免點螢幕時同時誤觸到其他按鈕；
/// 離開 VR 會自動恢復，電腦版完全不受影響。
/// </summary>
[DefaultExecutionOrder(100)]
public class VrGazePointer : MonoBehaviour
{
    const float DwellSeconds = 1.8f;
    const float ArmDelay = 0.6f;          // 選單剛出現時先等一下，避免上一個畫面的點擊直接觸發
    const float ClickCooldown = 0.6f;
    const float IdleReticleDistance = 1.2f;
    const float ReticleAngularSize = 0.05f;   // 準心外圈直徑 ≈ 距離 × 0.05（約 3 度視角）
    const float HoverScale = 1.08f;
    const int ReticleCanvasUnits = 100;

    static readonly Color DotColor = new Color(1f, 1f, 1f, 0.95f);
    static readonly Color RingBackColor = new Color(1f, 1f, 1f, 0.28f);
    static readonly Color RingFillColor = new Color(0.98f, 0.80f, 0.33f, 1f);

    readonly List<Canvas> interactiveCanvases = new List<Canvas>();
    readonly List<Canvas> childCanvases = new List<Canvas>();
    readonly List<BaseInputModule> moduleBuffer = new List<BaseInputModule>();
    readonly List<BaseInputModule> suppressedModules = new List<BaseInputModule>();

    EventSystem suppressedEventSystem;
    bool wasVrActive;
    bool menuVisible;
    float armedTime;
    float nextClickAllowed;

    Selectable hoverSelectable;
    RectTransform hoverRect;
    Vector3 hoverOriginalScale;
    float dwellTimer;
    bool dwellConsumed;

    RectTransform hitCanvasRect;

    GameObject reticleRoot;
    RectTransform reticleRect;
    RectTransform dotRect;
    Image ringBack;
    Image ringFill;

    void OnEnable()
    {
        Application.onBeforeRender += OnBeforeRender;
    }

    void OnDisable()
    {
        Application.onBeforeRender -= OnBeforeRender;
        Deactivate();
    }

    void LateUpdate()
    {
        if (!VrStereoCanvasAdapter.IsVrStereoActive)
        {
            if (wasVrActive) Deactivate();
            return;
        }
        wasVrActive = true;
        SuppressScreenInputModules();

        Camera cam = Camera.main;
        VrStereoCanvasAdapter.GetInteractiveCanvases(interactiveCanvases);
        if (cam == null || interactiveCanvases.Count == 0)
        {
            menuVisible = false;
            SetHover(null);
            SetReticleVisible(false);
            return;
        }

        if (!menuVisible)
        {
            menuVisible = true;
            armedTime = Time.unscaledTime + ArmDelay;
        }

        Selectable target = FindGazeTarget(cam);
        SetHover(target);

        bool armed = Time.unscaledTime >= armedTime && Time.unscaledTime >= nextClickAllowed;
        if (hoverSelectable != null && armed)
        {
            if (!dwellConsumed) dwellTimer += Time.unscaledDeltaTime;

            if (VrStereoCanvasAdapter.WasVrConfirmPressed())
                Click();
            else if (!dwellConsumed && dwellTimer >= DwellSeconds)
                Click();
        }

        UpdateReticle(cam);
    }

    [BeforeRenderOrder(1001)]
    void OnBeforeRender()
    {
        // 排在 VrStereoCanvasAdapter (1000) 之後，用最新一幀的頭部方向擺準心，轉頭不會拖影
        if (!wasVrActive || !menuVisible) return;
        Camera cam = Camera.main;
        if (cam != null) UpdateReticle(cam);
    }

    // ---------------------------------------------------------------- 視線偵測

    Selectable FindGazeTarget(Camera cam)
    {
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        float bestDistance = float.MaxValue;
        Selectable best = null;
        hitCanvasRect = null;

        foreach (Canvas canvas in interactiveCanvases)
        {
            if (canvas == null) continue;
            var canvasRect = (RectTransform)canvas.transform;

            if (!TryHitRect(canvasRect, ray, out float distance, out Vector3 point)) continue;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            hitCanvasRect = canvasRect;
            best = TopSelectableAt(canvas, point);
        }

        return best;
    }

    static bool TryHitRect(RectTransform rect, Ray ray, out float distance, out Vector3 point)
    {
        point = default;
        var plane = new Plane(rect.forward, rect.position);
        if (!plane.Raycast(ray, out distance) || distance <= 0f) return false;

        point = ray.GetPoint(distance);
        Vector2 local = rect.InverseTransformPoint(point);
        return rect.rect.Contains(local);
    }

    /// <summary>
    /// 找出注視點上「最上層」的 UI 元件（跟 Unity GraphicRaycaster 一樣用繪製順序判斷），
    /// 這樣「操作說明」面板蓋住主選單時，不會選到被蓋在下面的按鈕。
    /// </summary>
    Selectable TopSelectableAt(Canvas rootCanvas, Vector3 worldPoint)
    {
        rootCanvas.GetComponentsInChildren(false, childCanvases);

        Graphic top = null;
        int topOrder = int.MinValue;
        int topDepth = int.MinValue;

        foreach (Canvas c in childCanvases)
        {
            IList<Graphic> graphics = GraphicRegistry.GetRaycastableGraphicsForCanvas(c);
            for (int i = 0; i < graphics.Count; i++)
            {
                Graphic g = graphics[i];
                if (g == null || !g.raycastTarget || !g.isActiveAndEnabled) continue;
                if (g.depth == -1 || g.canvasRenderer.cull) continue;

                RectTransform rt = g.rectTransform;
                Vector2 local = rt.InverseTransformPoint(worldPoint);
                if (!rt.rect.Contains(local)) continue;

                int order = c.sortingOrder;
                if (order > topOrder || (order == topOrder && g.depth > topDepth))
                {
                    top = g;
                    topOrder = order;
                    topDepth = g.depth;
                }
            }
        }

        if (top == null) return null;

        GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top.gameObject);
        if (handler == null) return null;

        Selectable selectable = handler.GetComponent<Selectable>();
        if (selectable == null || !selectable.isActiveAndEnabled || !selectable.IsInteractable()) return null;
        return selectable;
    }

    // ---------------------------------------------------------------- 懸停與點擊

    void SetHover(Selectable target)
    {
        if (target == hoverSelectable && (target != null || ReferenceEquals(hoverSelectable, null))) return;

        if (hoverSelectable != null)
        {
            ExecuteEvents.Execute(hoverSelectable.gameObject, NewPointerData(null), ExecuteEvents.pointerExitHandler);
            if (hoverRect != null) hoverRect.localScale = hoverOriginalScale;
        }

        hoverSelectable = target;
        hoverRect = null;
        dwellTimer = 0f;
        dwellConsumed = false;

        if (target != null)
        {
            ExecuteEvents.Execute(target.gameObject, NewPointerData(target.gameObject), ExecuteEvents.pointerEnterHandler);

            // 專案按鈕的 Highlighted 顏色幾乎跟原色一樣，另外放大一點讓玩家看得出選中了哪個
            hoverRect = target.transform as RectTransform;
            if (hoverRect != null)
            {
                hoverOriginalScale = hoverRect.localScale;
                hoverRect.localScale = hoverOriginalScale * HoverScale;
            }
        }
    }

    void Click()
    {
        Selectable target = hoverSelectable;
        if (target == null) return;

        dwellConsumed = true;
        dwellTimer = 0f;
        nextClickAllowed = Time.unscaledTime + ClickCooldown;

        GameObject go = target.gameObject;
        ExecuteEvents.Execute(go, NewPointerData(go), ExecuteEvents.pointerClickHandler);
    }

    static PointerEventData NewPointerData(GameObject target)
    {
        return new PointerEventData(EventSystem.current)
        {
            button = PointerEventData.InputButton.Left,
            position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f),
            pointerEnter = target,
            pointerPress = target,
            rawPointerPress = target,
            eligibleForClick = target != null,
            clickCount = 1,
            clickTime = Time.unscaledTime
        };
    }

    // ---------------------------------------------------------------- 螢幕觸控 UI 模組

    void SuppressScreenInputModules()
    {
        EventSystem es = EventSystem.current;
        if (es == suppressedEventSystem) return;

        RestoreScreenInputModules();
        suppressedEventSystem = es;
        if (es == null) return;

        es.GetComponents(moduleBuffer);
        foreach (BaseInputModule module in moduleBuffer)
        {
            if (module != null && module.enabled)
            {
                module.enabled = false;
                suppressedModules.Add(module);
            }
        }
    }

    void RestoreScreenInputModules()
    {
        foreach (BaseInputModule module in suppressedModules)
        {
            if (module != null) module.enabled = true;
        }
        suppressedModules.Clear();
        suppressedEventSystem = null;
    }

    void Deactivate()
    {
        wasVrActive = false;
        menuVisible = false;
        SetHover(null);
        SetReticleVisible(false);
        RestoreScreenInputModules();
    }

    // ---------------------------------------------------------------- 準心外觀

    void UpdateReticle(Camera cam)
    {
        EnsureReticle();
        SetReticleVisible(true);

        Transform camT = cam.transform;
        Ray ray = new Ray(camT.position, camT.forward);
        Vector3 position;
        Quaternion rotation;
        float distance;

        if (hitCanvasRect != null && TryHitRect(hitCanvasRect, ray, out distance, out Vector3 point))
        {
            // 貼在選單前方 1 公分，避免跟選單本身 Z-fighting
            position = point - ray.direction * 0.01f;
            rotation = hitCanvasRect.rotation;
        }
        else
        {
            distance = IdleReticleDistance;
            position = ray.GetPoint(distance);
            rotation = camT.rotation;
        }

        float worldSize = Mathf.Max(0.05f, distance) * ReticleAngularSize;
        reticleRect.SetPositionAndRotation(position, rotation);
        reticleRect.localScale = Vector3.one * (worldSize / ReticleCanvasUnits);

        bool hovering = hoverSelectable != null;
        ringBack.enabled = hovering;
        ringFill.enabled = hovering;
        ringFill.fillAmount = hovering && !dwellConsumed ? Mathf.Clamp01(dwellTimer / DwellSeconds) : (dwellConsumed ? 1f : 0f);
        dotRect.localScale = Vector3.one * (hovering ? 1.5f : 1f);
    }

    void SetReticleVisible(bool visible)
    {
        if (reticleRoot != null && reticleRoot.activeSelf != visible)
            reticleRoot.SetActive(visible);
    }

    void EnsureReticle()
    {
        if (reticleRoot != null) return;

        reticleRoot = new GameObject("[VrGazeReticle]", typeof(RectTransform));
        reticleRoot.layer = 5; // UI
        reticleRoot.transform.SetParent(transform, false);

        // 一建立就設成 World Space，VrStereoCanvasAdapter 只會接管非 World Space 的 Canvas，不會動到準心
        var canvas = reticleRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 32000;

        reticleRect = (RectTransform)reticleRoot.transform;
        reticleRect.sizeDelta = new Vector2(ReticleCanvasUnits, ReticleCanvasUnits);

        Sprite ringSprite = CreateCircleSprite(128, 0.72f);
        Sprite dotSprite = CreateCircleSprite(64, 0f);

        ringBack = CreateImage("RingBack", ringSprite, RingBackColor, ReticleCanvasUnits);
        ringFill = CreateImage("RingFill", ringSprite, RingFillColor, ReticleCanvasUnits);
        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillClockwise = true;
        ringFill.fillAmount = 0f;

        Image dot = CreateImage("Dot", dotSprite, DotColor, ReticleCanvasUnits * 0.24f);
        dotRect = dot.rectTransform;
    }

    Image CreateImage(string name, Sprite sprite, Color color, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.layer = 5;
        go.transform.SetParent(reticleRoot.transform, false);

        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    /// <summary>程式產生圓點／圓環貼圖（innerRatio = 0 為實心圓），不需額外匯入素材。</summary>
    static Sprite CreateCircleSprite(int size, float innerRatio)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = innerRatio > 0f ? "GazeRing" : "GazeDot"
        };

        var pixels = new Color32[size * size];
        float radius = size * 0.5f;
        float inner = radius * innerRatio;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                float outer = Mathf.Clamp01(radius - d);
                float innerEdge = innerRatio > 0f ? Mathf.Clamp01(d - inner) : 1f;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * outer * innerEdge));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
