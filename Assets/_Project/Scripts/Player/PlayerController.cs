using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 第一人稱玩家控制器（劉承勳）
///
/// 支援三種操作方式，可以同時插著用：
///   鍵盤滑鼠：WASD／方向鍵 移動、滑鼠 看、空白鍵 跳、左 Shift 跑
///   PS4 手把：左搖桿／十字鍵 移動、右搖桿 看、✕ 跳、L1 或按下左搖桿（L3）跑
///   VR（Cardboard 手機、XR 模擬器）：轉頭看；按住手機螢幕往看的方向走；
///                                    右搖桿左右一推轉 30 度
///
/// 專案的 Active Input Handling 是「Input System Package」，所以這裡用新版 Input System，
/// 不能用舊的 Input.GetAxis。
///
/// 其他人會用到的東西：
///   - IsGrounded：漏電地板判斷「跳起來不算」用
///   - Teleport()：死亡重生、關卡重來時把玩家移回起點
///   - InputEnabled：過場或死亡時暫停操作（VR 的轉頭不會被暫停，避免玩家頭暈）
///   - IsHeadTracking：目前是不是 VR 模式
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public enum ViewMode
    {
        Auto,         // 手機開著 VR（Cardboard）就用頭部追蹤，其他時候用滑鼠／右搖桿
        MouseLook,    // 一律用滑鼠／右搖桿
        HeadTracking, // 有 VR 頭盔（含 XR 模擬器）就用頭部追蹤；在電腦上用 XR 模擬器測 VR 時選這個
    }

    [Header("移動")]
    [Tooltip("走路速度（公尺/秒）")]
    public float moveSpeed = 4f;
    [Tooltip("按住 Shift／L1 時的速度")]
    public float sprintSpeed = 6f;
    [Tooltip("跳躍高度（公尺）")]
    public float jumpHeight = 1.2f;
    [Tooltip("重力，負數往下")]
    public float gravity = -15f;

    [Header("視角")]
    [Tooltip("相機所在的子物件（眼睛高度）")]
    public Transform cameraRoot;
    [Tooltip("滑鼠靈敏度")]
    public float mouseSensitivity = 0.1f;
    [Tooltip("手把右搖桿推到底時，每秒轉幾度")]
    public float gamepadLookSpeed = 160f;
    [Tooltip("手把右搖桿上下反轉")]
    public bool invertGamepadY = false;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("VR（Cardboard／XR 模擬器）")]
    [Tooltip("Auto：手機開著 VR 時用頭部追蹤，其他時候用滑鼠。\n" +
             "HeadTracking：電腦上用 XR 模擬器測 VR 時選這個（按住滑鼠右鍵轉頭）。\n" +
             "MouseLook：一律用滑鼠")]
    public ViewMode viewMode = ViewMode.Auto;
    [Tooltip("VR 模式下右搖桿往左右推一次轉幾度（一次轉一格比連續轉比較不會暈）")]
    public float snapTurnAngle = 30f;
    [Tooltip("VR 模式下按住手機螢幕（Cardboard 上的按鈕）就往看的方向走")]
    public bool touchToWalk = true;

    [Header("其他")]
    [Tooltip("開始時鎖定並隱藏滑鼠游標（Esc 解除，點畫面重新鎖定）。VR 模式不會鎖")]
    public bool lockCursor = true;

    /// <summary>false 時玩家不能移動也不能轉身（重力照常；VR 的轉頭照常）。</summary>
    public bool InputEnabled { get; set; } = true;

    /// <summary>是否踩在地上。跳在空中時為 false。</summary>
    public bool IsGrounded => controller != null && controller.isGrounded;

    /// <summary>目前視角是不是跟著 VR 頭盔（Cardboard 或 XR 模擬器）轉。</summary>
    public bool IsHeadTracking { get; private set; }

    CharacterController controller;
    float verticalVelocity;
    float pitch;
    bool snapTurnReady = true;

    InputAction moveAction;
    InputAction lookMouseAction;
    InputAction lookGamepadAction;
    InputAction jumpAction;
    InputAction sprintAction;
    InputAction headRotationAction;
    InputAction touchWalkAction;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        CreateInputActions();
    }

    void OnEnable()
    {
        foreach (var action in AllActions()) action.Enable();
        Application.onBeforeRender += OnBeforeRender;
    }

    void OnDisable()
    {
        Application.onBeforeRender -= OnBeforeRender;
        foreach (var action in AllActions()) action.Disable();
    }

    void OnDestroy()
    {
        foreach (var action in AllActions()) action?.Dispose();
    }

    void Start()
    {
        if (cameraRoot != null) pitch = NormalizeAngle(cameraRoot.localEulerAngles.x);

        IsHeadTracking = ShouldUseHeadTracking();
        if (lockCursor && !IsHeadTracking) SetCursorLocked(true);
    }

    void Update()
    {
        bool headTracking = ShouldUseHeadTracking();
        if (headTracking != IsHeadTracking) SwitchViewMode(headTracking);

        HandleCursor();
        HandleLook();
        HandleMove();
    }

    InputAction[] AllActions() => new[]
    {
        moveAction, lookMouseAction, lookGamepadAction, jumpAction, sprintAction,
        headRotationAction, touchWalkAction,
    };

    void CreateInputActions()
    {
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");
        moveAction.AddBinding("<Gamepad>/dpad");
        // 有些副廠 PS4 手把在 Windows 上不會被認成 Gamepad，只會是一般搖桿
        moveAction.AddBinding("<Joystick>/stick");

        lookMouseAction = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
        lookGamepadAction = new InputAction("LookGamepad", InputActionType.Value, "<Gamepad>/rightStick");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");      // PS4 的 ✕

        sprintAction = new InputAction("Sprint", InputActionType.Button);
        sprintAction.AddBinding("<Keyboard>/leftShift");
        sprintAction.AddBinding("<Gamepad>/leftShoulder");   // L1
        sprintAction.AddBinding("<Gamepad>/leftStickPress"); // L3

        // VR 頭盔的轉向。Cardboard 官方範例用的也是這個路徑；XR 模擬器的假頭盔也會對到這裡
        headRotationAction = new InputAction("HeadRotation", InputActionType.PassThrough,
            "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");

        // Cardboard 紙盒上的按鈕其實就是在點手機螢幕
        touchWalkAction = new InputAction("TouchWalk", InputActionType.Button, "<Touchscreen>/primaryTouch/press");
    }

    // ---------------------------------------------------------------- 視角模式

    bool ShouldUseHeadTracking()
    {
        switch (viewMode)
        {
            case ViewMode.MouseLook:
                return false;
            case ViewMode.HeadTracking:
                return FindHeadRotationControl(realDeviceOnly: false) != null;
            default:
                // Auto 只認真的 XR 裝置（手機開著 Cardboard），不認 XR 模擬器的假頭盔。
                // 因為謝竣宇開了「進 Play 自動產生 XR 模擬器」，不這樣分的話每個人按 Play 都會變成 VR 模式。
                return FindHeadRotationControl(realDeviceOnly: true) != null;
        }
    }

    /// <summary>
    /// 找到提供頭部轉向的控制項。真的 XR 裝置（Cardboard 等）是由 Unity 的 XR 子系統建立的，
    /// 裝置描述的 interfaceName 會是 "XRInputV1"；XR 模擬器的假頭盔沒有這個標記。
    /// </summary>
    InputControl<Quaternion> FindHeadRotationControl(bool realDeviceOnly)
    {
        InputControl<Quaternion> simulated = null;

        foreach (var control in headRotationAction.controls)
        {
            if (!(control is InputControl<Quaternion> rotation) || !control.device.added) continue;

            string interfaceName = control.device.description.interfaceName;
            bool isRealXRDevice = !string.IsNullOrEmpty(interfaceName) && interfaceName.StartsWith("XRInput");

            if (isRealXRDevice) return rotation;
            if (simulated == null) simulated = rotation;
        }

        return realDeviceOnly ? null : simulated;
    }

    void SwitchViewMode(bool headTracking)
    {
        IsHeadTracking = headTracking;
        snapTurnReady = true;

        if (headTracking)
        {
            // XR 模擬器要用滑鼠（按住右鍵轉頭），所以 VR 模式不鎖游標
            if (lockCursor) SetCursorLocked(false);
        }
        else
        {
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            if (lockCursor) SetCursorLocked(true);
        }
    }

    void OnBeforeRender()
    {
        // 在畫面算圖前再更新一次頭的角度，VR 延遲比較低、比較不會暈
        if (IsHeadTracking) ApplyHeadRotation();
    }

    void ApplyHeadRotation()
    {
        if (cameraRoot == null) return;

        var control = FindHeadRotationControl(realDeviceOnly: viewMode == ViewMode.Auto);
        if (control == null) return;

        // 只套用轉向、不套用位置：Cardboard 本來就只有轉向，眼睛高度維持 PlayerCamera 的設定
        cameraRoot.localRotation = control.ReadValue();
    }

    // ---------------------------------------------------------------- 每幀處理

    void HandleCursor()
    {
        if (!lockCursor || IsHeadTracking) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                 && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    void HandleLook()
    {
        if (cameraRoot == null) return;

        if (IsHeadTracking)
        {
            ApplyHeadRotation();
            if (InputEnabled) HandleSnapTurn();
            return;
        }

        if (!InputEnabled) return;

        Vector2 look = Vector2.zero;

        // 游標沒鎖定時（按了 Esc）不讓滑鼠轉視角，方便點 Unity 編輯器
        if (Cursor.lockState == CursorLockMode.Locked || !lockCursor)
            look += lookMouseAction.ReadValue<Vector2>() * mouseSensitivity;

        Vector2 stick = lookGamepadAction.ReadValue<Vector2>();
        if (invertGamepadY) stick.y = -stick.y;
        look += stick * gamepadLookSpeed * Time.deltaTime;

        transform.Rotate(0f, look.x, 0f);
        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
        cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void HandleSnapTurn()
    {
        float x = lookGamepadAction.ReadValue<Vector2>().x;

        if (snapTurnReady && Mathf.Abs(x) > 0.7f)
        {
            transform.Rotate(0f, Mathf.Sign(x) * snapTurnAngle, 0f);
            snapTurnReady = false;
        }
        else if (Mathf.Abs(x) < 0.3f)
        {
            snapTurnReady = true;
        }
    }

    void HandleMove()
    {
        Vector2 input = InputEnabled ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        if (InputEnabled && IsHeadTracking && touchToWalk && touchWalkAction.IsPressed())
            input.y = 1f;

        if (input.sqrMagnitude > 1f) input.Normalize();

        // VR 模式往「頭看的方向」走；一般模式往「身體面向」走
        Vector3 forward = transform.forward;
        if (IsHeadTracking && cameraRoot != null)
        {
            Vector3 headForward = Vector3.ProjectOnPlane(cameraRoot.forward, Vector3.up);
            if (headForward.sqrMagnitude > 0.01f) forward = headForward.normalized;
        }
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        float speed = InputEnabled && sprintAction.IsPressed() ? sprintSpeed : moveSpeed;
        Vector3 move = (right * input.x + forward * input.y) * speed;

        if (controller.isGrounded)
        {
            // 貼地時給一點向下速度，isGrounded 才會穩定
            if (verticalVelocity < 0f) verticalVelocity = -2f;

            if (InputEnabled && jumpAction.WasPressedThisFrame())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    /// <summary>
    /// 把玩家瞬間移到指定位置。CharacterController 開著的時候直接改 position 會被蓋掉，
    /// 所以要先關掉再開。
    /// </summary>
    public void Teleport(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        controller.enabled = true;

        verticalVelocity = 0f;
        pitch = 0f;
        if (cameraRoot != null && !IsHeadTracking) cameraRoot.localRotation = Quaternion.identity;
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f) angle -= 360f;
        return angle;
    }
}
