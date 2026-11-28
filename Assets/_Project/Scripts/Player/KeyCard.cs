using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 鑰匙卡（劉承勳）：玩家走過去自動撿起。
/// 需要一個勾了 Is Trigger 的 Collider。玩家的 Tag 必須是 "Player"。
/// 撿起後只是隱藏（SetActive false），不刪除，死掉重來時才能放回原位。
/// </summary>
[RequireComponent(typeof(Collider))]
public class KeyCard : MonoBehaviour
{
    [Header("外觀（讓卡比較顯眼）")]
    [Tooltip("每秒旋轉幾度，0 = 不轉")]
    public float spinSpeed = 90f;
    [Tooltip("上下浮動的幅度（公尺），0 = 不動")]
    public float bobHeight = 0.1f;
    public float bobSpeed = 2f;

    [Header("音效（可留空，之後張智瑜放音效）")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float pickupVolume = 1f;

    [Header("事件")]
    public UnityEvent onPickedUp;

    Vector3 startPosition;
    Quaternion startRotation;

    void Reset()
    {
        // 在 Inspector 加上這個元件時，自動把 Collider 設成 Trigger
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
    }

    void Update()
    {
        if (spinSpeed != 0f)
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (bobHeight != 0f)
        {
            Vector3 p = startPosition;
            p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = p;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var inventory = other.GetComponent<PlayerInventory>();
        if (inventory == null || inventory.HasKeyCard) return;

        inventory.PickUpKeyCard(this);

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        onPickedUp.Invoke();
        gameObject.SetActive(false);
    }

    /// <summary>把卡放回原位並重新顯示（死亡重來時由 PlayerInventory 呼叫）。</summary>
    public void ResetCard()
    {
        transform.SetPositionAndRotation(startPosition, startRotation);
        gameObject.SetActive(true);
    }
}
