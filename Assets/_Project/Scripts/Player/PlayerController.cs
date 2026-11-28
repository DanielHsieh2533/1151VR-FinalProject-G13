using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// 第一人稱玩家控制器（劉承勳）
/// 電腦：WASD / 方向鍵 移動、滑鼠 看、空白鍵 跳、Shift 跑。
/// 手把（老師發的 PS4 手把）：左搖桿移動、右搖桿轉向、✕ 跳、按下左搖桿(L3) 跑。
/// Cardboard（手機 VR）：頭轉動控制視角（由 XR 的 Tracked Pose Driver 負責），
///   手把只負責移動和左右轉身，往「眼睛看的方向」走。
/// 專案的 Active Input Handling 是「Input System Package」，所以這裡用新版 Input System，
/// 不能用舊的 Input.GetAxis。
///
/// 其他人會用到的東西：
///   - IsGrounded：漏電地板判斷「跳起來不算」用
///   - Teleport()：死亡重生、關卡重來時把玩家移回起點
///   - InputEnabled：過場或死亡時暫停操作
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("移動")]
    [Tooltip("走路速度（公尺/秒）")]
    public float moveSpeed = 4f;
    [Tooltip("按住 Shift 時的速度")]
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
    [Tooltip("手把右搖桿靈敏度（度/秒）")]
    public float stickSensitivity = 150f;
    public float minPitch = -80f;
    public float maxPitch = 80f;

    [Header("VR（Cardboard）")]
    [Tooltip("偵測到 XR 裝置（例如 Cardboard）時，自動切換成頭部追蹤模式")]
    public bool autoDetectXR = true;
    [Tooltip("強制使用頭部追蹤模式（測試用）")]
    public bool forceHeadTracking = false;

    [Header("其他")]
    [Tooltip("開始時鎖定並隱藏滑鼠游標（Esc 解除，點畫面重新鎖定）")]
    public bool lockCursor = true;

    /// <summary>false 時玩家不能移動也不能轉頭（重力照常）。</summary>
    public bool InputEnabled { get; set; } = true;

    /// <summary>是否踩在地上。跳在空中時為 false。</summary>
    public bool IsGrounded => controller != null && controller.isGrounded;

    /// <summary>
    /// 頭部追蹤模式：上下看交給頭盔／手機陀螺儀，腳本不改相機的上下角度，
    /// 移動方向跟著眼睛看的方向。
    /// </summary>
    public bool IsHeadTracked => forceHeadTracking || (autoDetectXR && XRSettings.isDeviceActive);

    CharacterController controller;
    float verticalVelocity;
    float pitch;

    InputAction moveAction;
    InputAction lookMouseAction;
    InputAction lookStickAction;
    InputAction jumpAction;
    InputAction sprintAction;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        CreateInputActions();
    }

    void OnEnable()
    {
        moveAction.Enable();
        lookMouseAction.Enable();
        lookStickAction.Enable();
        jumpAction.Enable();
        sprintAction.Enable();
    }

    void OnDisable()
    {
        moveAction.Disable();
        lookMouseAction.Disable();
        lookStickAction.Disable();
        jumpAction.Disable();
        sprintAction.Disable();
    }

    void OnDestroy()
    {
        moveAction?.Dispose();
        lookMouseAction?.Dispose();
        lookStickAction?.Dispose();
        jumpAction?.Dispose();
        sprintAction?.Dispose();
    }

    void Start()
    {
        if (lockCursor) SetCursorLocked(true);
        if (cameraRoot != null) pitch = NormalizeAngle(cameraRoot.localEulerAngles.x);
    }

    void Update()
    {
        HandleCursor();
        HandleLook();
        HandleMove();
    }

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
        // 副廠手把如果沒被認成 Gamepad，至少用通用搖桿還能走
        moveAction.AddBinding("<Joystick>/stick");

        lookMouseAction = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta");
        lookStickAction = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
        jumpAction.AddBinding("<Joystick>/trigger");

        sprintAction = new InputAction("Sprint", InputActionType.Button);
        sprintAction.AddBinding("<Keyboard>/leftShift");
        sprintAction.AddBinding("<Gamepad>/leftStickPress");
    }

    void HandleCursor()
    {
        if (!lockCursor) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                 && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);
    }

    void HandleLook()
    {
        if (!InputEnabled || cameraRoot == null) return;

        Vector2 look = Vector2.zero;

        // 游標沒鎖定時（按了 Esc）不讓滑鼠轉視角，方便點 Unity 編輯器
        if (Cursor.lockState == CursorLockMode.Locked || !lockCursor)
            look += lookMouseAction.ReadValue<Vector2>() * mouseSensitivity;

        // 搖桿是「每秒轉多少度」，所以要乘 deltaTime；滑鼠 delta 本身就是這一幀的量，不用乘
        look += lookStickAction.ReadValue<Vector2>() * stickSensitivity * Time.deltaTime;

        // 左右：轉整個玩家身體
        transform.Rotate(0f, look.x, 0f);

        // 上下：頭部追蹤模式由 XR 控制相機，這裡不能再改，不然會跟陀螺儀打架
        if (IsHeadTracked) return;

        pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
        cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void HandleMove()
    {
        Vector2 input = InputEnabled ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        if (input.sqrMagnitude > 1f) input.Normalize();

        float speed = InputEnabled && sprintAction.IsPressed() ? sprintSpeed : moveSpeed;
        // 一般模式往身體前方走；頭部追蹤模式往眼睛看的方向走（只取水平方向）
        Vector3 forward = transform.forward;
        if (IsHeadTracked && cameraRoot != null)
        {
            Vector3 look = Vector3.ProjectOnPlane(cameraRoot.forward, Vector3.up);
            if (look.sqrMagnitude > 0.001f) forward = look.normalized;
        }
        Vector3 right = Vector3.Cross(Vector3.up, forward);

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
        if (cameraRoot != null && !IsHeadTracked) cameraRoot.localRotation = Quaternion.identity;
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
