using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 玩家血量（劉承勳）：3 顆心，被打中扣 1 顆，受傷後 1 秒內不會再扣（避免一次扣光）。
/// 掛在 Player 根物件（跟 CharacterController 同一個物件），
/// 這樣落石撞到玩家時 hit.collider.GetComponent&lt;PlayerHealth&gt;() 才拿得到。
///
/// 給鄭基廷：落石、漏電地板直接呼叫 TakeDamage(1) 就好，受傷保護在這裡處理。
/// 給陳永威：HUD 的 3 顆心接 onHealthChanged(目前心數, 最大心數)；受傷閃紅接 onDamaged。
/// 給謝竣宇：場景裡有 GameManager 時，死掉會呼叫 GameManager.RestartCurrentLevel() 重新載入關卡；
///           沒有 GameManager（例如測試場景）時，才在原地回起點重來。
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("血量")]
    public int maxHearts = 3;
    [Tooltip("受傷後幾秒內不會再扣血")]
    public float invincibleDuration = 1f;

    [Header("死亡")]
    [Tooltip("場景裡有 GameManager 時，由 GameManager 重新載入當前關卡（落石、鑰匙卡都會重置）")]
    public bool restartLevelViaGameManager = true;
    [Tooltip("沒有 GameManager 時：心扣完自動回到起點、補滿心、鑰匙卡放回原位")]
    public bool autoRespawn = true;
    [Tooltip("重生點。留空 = 遊戲開始時玩家站的位置")]
    public Transform respawnPoint;

    [Header("事件")]
    [Tooltip("血量改變時（參數：目前心數、最大心數）")]
    public UnityEvent<int, int> onHealthChanged;
    [Tooltip("被打中的瞬間（接受傷閃紅、受傷音效）")]
    public UnityEvent onDamaged;
    [Tooltip("心扣完的瞬間")]
    public UnityEvent onDied;
    [Tooltip("重生完成")]
    public UnityEvent onRespawned;

    public int CurrentHearts { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvincible => Time.time < invincibleUntil;

    float invincibleUntil;
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    PlayerController playerController;
    PlayerInventory inventory;

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        inventory = GetComponent<PlayerInventory>();

        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        CurrentHearts = maxHearts;
    }

    void Start()
    {
        // 讓 HUD 一開始就顯示正確的心數
        onHealthChanged.Invoke(CurrentHearts, maxHearts);
    }

    /// <summary>扣血。受傷保護期間或已經死掉時呼叫不會有效果。</summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead || IsInvincible) return;

        CurrentHearts = Mathf.Max(0, CurrentHearts - amount);
        invincibleUntil = Time.time + invincibleDuration;

        onHealthChanged.Invoke(CurrentHearts, maxHearts);
        onDamaged.Invoke();
        Debug.Log($"[PlayerHealth] 受傷，剩 {CurrentHearts}/{maxHearts} 顆心", this);

        if (CurrentHearts == 0) Die();
    }

    void Die()
    {
        IsDead = true;
        Debug.Log("[PlayerHealth] 心扣完了", this);
        onDied.Invoke();

        if (restartLevelViaGameManager && GameManager.Instance != null)
        {
            GameManager.Instance.RestartCurrentLevel();
            return;
        }

        if (autoRespawn) Respawn();
    }

    /// <summary>回到起點、補滿心、鑰匙卡放回原位。</summary>
    public void Respawn()
    {
        Vector3 position = respawnPoint != null ? respawnPoint.position : spawnPosition;
        Quaternion rotation = respawnPoint != null ? respawnPoint.rotation : spawnRotation;

        if (playerController != null)
            playerController.Teleport(position, rotation);
        else
            transform.SetPositionAndRotation(position, rotation);

        if (inventory != null) inventory.ResetForLevel();

        CurrentHearts = maxHearts;
        IsDead = false;
        invincibleUntil = Time.time + invincibleDuration; // 剛重生給一點保護

        onHealthChanged.Invoke(CurrentHearts, maxHearts);
        onRespawned.Invoke();
    }
}
