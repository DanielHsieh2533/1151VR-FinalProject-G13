using UnityEngine;

/// <summary>
/// 落石掉落呼嘯聲與重砸地面音效元件（陳永威）：
/// 掛在 StylizedFallingRock.prefab 上，與鄭基廷的 FallingRock.cs 並存，不改動原腳本。
/// 撞擊瞬間以獨立 3D 臨時音源播放砸地聲，確保落石被刪除後重擊尾音仍完整播完。
/// </summary>
public class FallingRockAudio : MonoBehaviour
{
    public AudioClip fallWhooshClip;
    public AudioClip groundImpactClip;
    [Range(0f, 1f)] public float whooshVolume = 0.28f;
    [Range(0f, 1f)] public float impactVolume = 0.42f;
    public float maxHearDistance = 28f;

    bool impactPlayed;
    AudioSource fallSource;

    void Start()
    {
        if (fallWhooshClip == null) return;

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

    void OnCollisionEnter(Collision hit)
    {
        if (impactPlayed) return;
        if (hit.collider == null) return;

        if (hit.collider.CompareTag("Ground") || hit.collider.CompareTag("Player"))
        {
            impactPlayed = true;
            if (fallSource != null && fallSource.isPlaying)
                fallSource.Stop();

            PlayDetachedClip(groundImpactClip, transform.position, impactVolume, Random.Range(0.84f, 1.08f), maxHearDistance);
        }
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
