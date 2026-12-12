using UnityEngine;

/// <summary>
/// 單塊漏電地板（Box Collider）。通電時每幀比對玩家 X/Z 座標，站在格子上且在地面(isGrounded)就扣 1 顆心。
/// 受傷 1 秒保護由 PlayerHealth 負責。
/// </summary>
[RequireComponent(typeof(Collider))]
public class ElectricFloor : MonoBehaviour
{
    [SerializeField] Renderer tileRenderer;
    [SerializeField] ParticleSystem sparks;
    [SerializeField] Color offColor = new Color(0.25f, 0.25f, 0.28f);
    [SerializeField] Color poweredColor = new Color(0.2f, 0.9f, 1f);
    [SerializeField] int damage = 1;

    Collider tileCollider;
    Transform player;
    CharacterController controller;
    PlayerHealth health;
    MaterialPropertyBlock block;

    public bool IsEnabledTile { get; private set; } = true; // 本關有沒有啟用這塊
    public bool IsPowered { get; private set; }

    void Awake()
    {
        tileCollider = GetComponent<Collider>();
        block = new MaterialPropertyBlock();
        Apply(false);
    }

    /// <summary>由 ElectricFloorManager 傳入玩家參考。</summary>
    public void Bind(Transform playerTransform)
    {
        player = playerTransform;
        controller = player.GetComponentInChildren<CharacterController>();
        if (controller == null) controller = player.GetComponentInParent<CharacterController>();
        health = player.GetComponentInParent<PlayerHealth>();
        if (health == null) health = player.GetComponentInChildren<PlayerHealth>();
    }

    public void SetTileEnabled(bool value)
    {
        IsEnabledTile = value;
        if (!value) SetPowered(false);
    }

    public void SetPowered(bool value)
    {
        if (value && !IsEnabledTile) value = false;
        IsPowered = value;
        Apply(value);
    }

    void Apply(bool on)
    {
        if (tileRenderer != null)
        {
            Color c = on ? poweredColor : offColor;
            tileRenderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c); // URP Lit
            block.SetColor("_Color", c);     // Built-in
            tileRenderer.SetPropertyBlock(block);
        }
        if (sparks != null)
        {
            if (on && !sparks.isPlaying) sparks.Play();
            else if (!on && sparks.isPlaying) sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void Update()
    {
        if (!IsPowered || player == null || health == null) return;

        Vector3 p = player.position;
        Bounds b = tileCollider.bounds;
        bool inX = p.x > b.min.x && p.x < b.max.x;
        bool inZ = p.z > b.min.z && p.z < b.max.z;
        bool grounded = controller == null || controller.isGrounded; // 跳起來不算

        if (inX && inZ && grounded) health.TakeDamage(damage);
    }
}
