using UnityEngine;

/// <summary>
/// 巨型風格化落石物理與音效控制器（陳永威）：
/// - 使用 IsTrigger 球形碰撞體 + 重力墜落：不會被太空艙屋頂或任何牆板卡住，
///   砸過走廊後直接穿越地板往下墜落並於地板下方自動銷毀。
/// - 只有玩家位於落石紅圈範圍內（半徑 1.55m 內）被砸到時才會呼叫 PlayerHealth.TakeDamage(1)。
/// - 內建墜落呼嘯聲與穿越地板瞬間的重砸聲。
/// 不修改鄭基廷原版 FallingRock.cs。
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class StylizedFallingRockBehaviour : MonoBehaviour
{
    [Header("傷害與墜落參數")]
    public int damage = 1;
    public float groundY = 0.12f;
    public float destroyBelowY = -7.0f;
    public float maxLifetime = 5.0f;
    public float damageRadius = 1.55f;
    [Tooltip("額外重力倍率：1 = 標準重力，1.8 = 進階加速，2.4 = 高速隕石")]
    public float fallGravityScale = 1.0f;
    [Tooltip("生成瞬間向下的初始衝速（m/s），讓隕石從預警結束後迅速砸進走廊")]
    public float initialDownSpeed = 5.0f;

    [Header("音效")]
    public AudioClip fallWhooshClip;
    public AudioClip groundImpactClip;
    [Range(0f, 1f)] public float whooshVolume = 0.06f;
    [Range(0f, 1f)] public float impactVolume = 0.10f;
    public float maxHearDistance = 22f;

    bool hasDamagedPlayer;
    bool impactPlayed;
    AudioSource fallSource;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = damageRadius;
    }

    void Start()
    {
        Destroy(gameObject, maxLifetime);

        if (rb != null && initialDownSpeed > 0f)
            rb.linearVelocity = Vector3.down * initialDownSpeed;

        if (fallWhooshClip != null)
        {
            fallSource = gameObject.AddComponent<AudioSource>();
            fallSource.clip = fallWhooshClip;
            fallSource.volume = whooshVolume;
            fallSource.pitch = Random.Range(0.88f, 1.12f);
            fallSource.spatialBlend = 0.85f;
            fallSource.rolloffMode = AudioRolloffMode.Linear;
            fallSource.minDistance = 3f;
            fallSource.maxDistance = maxHearDistance;
            fallSource.playOnAwake = false;
            fallSource.Play();
        }
    }

    void FixedUpdate()
    {
        if (rb != null && fallGravityScale > 1.01f)
            rb.AddForce(Physics.gravity * (fallGravityScale - 1f), ForceMode.Acceleration);

        // 砸穿地板瞬間播放重砸聲（不會擋住落石，落石會繼續穿越地板往下掉）
        if (!impactPlayed && transform.position.y <= groundY + 1.15f)
        {
            impactPlayed = true;
            if (fallSource != null && fallSource.isPlaying)
                fallSource.Stop();

            PlayDetachedClip(
                groundImpactClip,
                new Vector3(transform.position.x, groundY, transform.position.z),
                impactVolume,
                Random.Range(0.84f, 1.08f),
                maxHearDistance);
        }

        if (transform.position.y <= destroyBelowY)
            Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasDamagedPlayer || other == null) return;
        if (!other.CompareTag("Player")) return;

        // 雙重確認水平距離在紅圈內，確保站在紅圈外絕對安全
        Vector3 p = other.transform.position;
        float dx = p.x - transform.position.x;
        float dz = p.z - transform.position.z;
        if (dx * dx + dz * dz > (damageRadius + 0.15f) * (damageRadius + 0.15f))
            return;

        hasDamagedPlayer = true;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health != null)
            health.TakeDamage(damage);
    }

    static void PlayDetachedClip(AudioClip clip, Vector3 pos, float volume, float pitch, float maxDist)
    {
        if (clip == null || volume <= 0.001f) return;

        var tempGo = new GameObject("RockImpactSFX");
        tempGo.transform.position = pos;
        var src = tempGo.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.pitch = pitch;
        src.spatialBlend = 0.85f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 4f;
        src.maxDistance = maxDist;
        src.Play();
        Destroy(tempGo, clip.length / Mathf.Max(0.25f, pitch) + 0.1f);
    }
}
