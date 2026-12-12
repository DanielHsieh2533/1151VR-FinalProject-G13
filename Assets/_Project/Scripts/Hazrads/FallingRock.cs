using UnityEngine;

/// <summary>掛在落石 Prefab 上：Rigidbody(重力) + SphereCollider。撞到玩家扣血並消失。</summary>
[RequireComponent(typeof(Rigidbody))]
public class FallingRock : MonoBehaviour
{
    [SerializeField] int damage = 1;
    [SerializeField] float groundDestroyDelay = 0.5f; // 碰到地板後 0.5 秒刪除
    [SerializeField] float maxLifetime = 10f;         // 保險：掉出地圖也會被刪

    bool hasHit;

    void Awake()
    {
        var rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous; // 掉太快也不穿過玩家
    }

    void Start() => Destroy(gameObject, maxLifetime);

    void OnCollisionEnter(Collision hit)
    {
        if (hasHit) return;
        var other = hit.collider;

        if (other.CompareTag("Player"))
        {
            hasHit = true;
            var health = other.GetComponentInParent<PlayerHealth>();
            if (health != null) health.TakeDamage(damage);
            else Debug.LogWarning("[FallingRock] 找不到 PlayerHealth");
            Destroy(gameObject);
        }
        else if (other.CompareTag("Ground"))
        {
            hasHit = true;
            Destroy(gameObject, groundDestroyDelay);
        }
    }
}
