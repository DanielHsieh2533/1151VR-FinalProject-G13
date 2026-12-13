using System.Collections;
using UnityEngine;

/// <summary>
/// 單一關卡區段的障礙與隨機配置控制器（陳永威 / 01_Game 連續三關走廊）：
/// - 直接讀取該關專屬的 LevelConfig（Lv1_Config / Lv2_Config / Lv3_Config），
///   套用落石間隔、B 區開關、漏電地板啟用數與閃爍間隔。
/// - 每次開始遊戲時自動隨機分配：
///   1. 漏電地板位置（從走廊 12 個無重疊候選格位隨機散布，再依 Config 啟用 2 / 5 / 8 塊）
///   2. 落石位置（在落石區 A / B 內每次隨機落點，從高空墜落）
///   3. 鑰匙卡位置（限制在該關太空艙後半段隨機位置，且於 KeyCard.Awake 前套用）
/// 不修改其他組員的 Core / Player / Data / Hazards 任何既有腳本。
/// </summary>
[DefaultExecutionOrder(-50)]
public class StageHazardController : MonoBehaviour
{
    [Header("關卡設定（依序對應 Lv1 / Lv2 / Lv3_Config）")]
    public LevelConfig levelConfig;

    [Header("落石設定")]
    public GameObject rockPrefab;
    public GameObject warningPrefab;
    public BoxCollider rockZoneA;
    public BoxCollider rockZoneB;
    public float warningSeconds = 1.0f;
    public float dropHeight = 9.0f;
    public LayerMask groundMask = ~0;

    [Header("進階難度覆寫（> 0 時覆寫 Config 預設值，不動組員 Config 原檔）")]
    [Tooltip("落石間隔覆寫（秒）；<= 0 代表沿用 LevelConfig.rockSpawnInterval")]
    public float rockIntervalOverride = 0f;
    [Tooltip("每波每個落石區連發顆數（Lv1/2=1, Lv3=2）")]
    public int rocksPerWave = 1;
    [Tooltip("同波連發之間的錯開延遲（秒）")]
    public float burstStaggerSeconds = 0.45f;
    [Tooltip("落石墜落重力倍率（Lv1=1.3, Lv2=1.8, Lv3=2.4）")]
    public float fallGravityScale = 1.3f;
    [Tooltip("落石生成時的向下初速（m/s），避免玩家衝刺直接跑過還沒掉下來的石頭")]
    public float initialRockDownSpeed = 5.0f;
    [Tooltip("當玩家接近落石區時，紅圈預判玩家移動落點的機率（0~1）")]
    [Range(0f, 1f)] public float aimAtPlayerChance = 0.40f;
    [Tooltip("預判玩家往前移動幾秒後的位置作為落點")]
    public float leadPredictionSeconds = 0.55f;
    [Tooltip("漏電地板啟用數覆寫；<= 0 代表沿用 LevelConfig.activeElectricFloorCount")]
    public int activeElectricCountOverride = 0;
    [Tooltip("漏電閃爍間隔覆寫（秒）；<= 0 代表沿用 LevelConfig.electricFloorBlinkInterval")]
    public float blinkIntervalOverride = 0f;
    [Tooltip("開啟後漏電地板改以「整排封路波浪」交替閃爍（偶數排／奇數排輪流通電，逼迫看時機跳躍）")]
    public bool rowWaveBlink = false;

    [Header("漏電地板與對應 Zap 特效（8 組，長度需一致）")]
    public ElectricFloor[] electricTiles;
    public Transform[] electricZapTransforms;
    public float corridorCenterX = 0.14f;
    public float electricAreaMinZ = -4.0f;
    public float electricAreaMaxZ = 7.0f;
    public float electricFloorY = 0.11f;
    public bool randomizeElectricPositions = false;
    [Tooltip("當 LevelConfig.electricFloorBlinkInterval <= 0 時改用的閃爍間隔（秒）。設 0 代表不閃、持續亮著。")]
    public float blinkWhenConfigZero = 4.0f;

    [Header("鑰匙卡後半段隨機範圍")]
    public KeyCard stageKeyCard;
    public float keyCardMinZ = 2.0f;
    public float keyCardMaxZ = 14.0f;
    public float keyCardHalfWidth = 2.0f;
    public float keyCardHeightY = 1.0f;
    public bool randomizeKeyCardPosition = true;

    [Header("漏電地板音效（3D 空間感，靠近通電地板才會聽到）")]
    public AudioClip[] electricZapClips;
    [Range(0f, 1f)] public float electricZapVolume = 0.045f;
    public float electricHearDistance = 9.5f;

    [Header("運行控制")]
    public bool rockSpawningActive = false;

    Coroutine rockCoroutine;
    Coroutine blinkCoroutine;
    Coroutine zapAudioCoroutine;
    AudioSource electricAudioSource;
    Transform playerTransform;
    CharacterController playerController;
    bool electricCurrentlyPowered;
    bool stageAudioActive;
    bool electricInitialized;
    float resolvedBlinkInterval;

    void Awake()
    {
        // 在 KeyCard.Awake()（預設執行順序 0）之前移動鑰匙卡，讓 KeyCard 自動把隨機位置當成浮動與重生原點
        if (randomizeKeyCardPosition && stageKeyCard != null)
        {
            float randX = Random.Range(corridorCenterX - keyCardHalfWidth, corridorCenterX + keyCardHalfWidth);
            float randZ = Random.Range(keyCardMinZ, keyCardMaxZ);
            stageKeyCard.transform.position = new Vector3(randX, keyCardHeightY, randZ);
        }
    }

    void Start()
    {
        SetupElectricFloors();
        SetStageActive(rockSpawningActive);
    }

    /// <summary>同時開關該關卡的落石生成、漏電地板通電／特效與全部音效（已過關或未進入的關卡完全關閉）。</summary>
    public void SetStageActive(bool active)
    {
        stageAudioActive = active;

        if (!active)
        {
            if (blinkCoroutine != null) { StopCoroutine(blinkCoroutine); blinkCoroutine = null; }
            if (zapAudioCoroutine != null) { StopCoroutine(zapAudioCoroutine); zapAudioCoroutine = null; }
            SetAllTilesPowered(false);

            if (electricAudioSource != null)
            {
                electricAudioSource.mute = true;
                if (electricAudioSource.isPlaying) electricAudioSource.Stop();
            }
        }
        else
        {
            if (electricAudioSource != null)
                electricAudioSource.mute = false;

            if (electricInitialized)
            {
                if (resolvedBlinkInterval <= 0f)
                {
                    SetAllTilesPowered(true);
                }
                else if (blinkCoroutine == null)
                {
                    blinkCoroutine = StartCoroutine(ElectricBlinkLoop(resolvedBlinkInterval));
                }

                if (electricAudioSource != null && zapAudioCoroutine == null)
                    zapAudioCoroutine = StartCoroutine(ElectricCrackleLoop());
            }
        }

        SetRockSpawningActive(active);
    }

    public void SetRockSpawningActive(bool active)
    {
        rockSpawningActive = active;
        if (active)
        {
            StartRockSpawning();
        }
        else if (rockCoroutine != null)
        {
            StopCoroutine(rockCoroutine);
            rockCoroutine = null;
        }
    }

    void StartRockSpawning()
    {
        if (rockCoroutine != null || rockPrefab == null) return;
        rockCoroutine = StartCoroutine(RockSpawnLoop());
    }

    void SetupElectricFloors()
    {
        if (electricTiles == null || electricTiles.Length == 0) return;

        // 1. 將 8 塊漏電地板隨機散布在該關走廊中段（4 排 × 3 列共 12 格無重疊候選位 + 微幅偏移）
        if (randomizeElectricPositions)
        {
            int cols = 3;
            int rows = 4;
            int slotCount = cols * rows;
            Vector3[] slots = new Vector3[slotCount];
            float[] colOffsets = { -1.95f, 0f, 1.95f };

            int idxSlot = 0;
            for (int r = 0; r < rows; r++)
            {
                float t = rows > 1 ? (float)r / (rows - 1) : 0.5f;
                float baseZ = Mathf.Lerp(electricAreaMinZ, electricAreaMaxZ, t);
                for (int c = 0; c < cols; c++)
                {
                    float jitterX = Random.Range(-0.22f, 0.22f);
                    float jitterZ = Random.Range(-0.45f, 0.45f);
                    slots[idxSlot++] = new Vector3(corridorCenterX + colOffsets[c] + jitterX, electricFloorY, baseZ + jitterZ);
                }
            }

            // Fisher-Yates 洗牌候選格位
            for (int i = slotCount - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            for (int i = 0; i < electricTiles.Length && i < slotCount; i++)
            {
                if (electricTiles[i] == null) continue;
                Vector3 pos = slots[i];
                electricTiles[i].transform.position = pos;

                if (electricZapTransforms != null && i < electricZapTransforms.Length && electricZapTransforms[i] != null)
                    electricZapTransforms[i].position = pos + new Vector3(0f, 0.05f, 0f);
            }
        }

        // 2. 依該關 LevelConfig（或高難度覆寫）隨機挑選要啟用的 N 塊地板
        int activeCount = activeElectricCountOverride > 0
            ? activeElectricCountOverride
            : (levelConfig != null ? levelConfig.activeElectricFloorCount : 2);
        float blinkInterval = blinkIntervalOverride > 0f
            ? blinkIntervalOverride
            : (levelConfig != null ? levelConfig.electricFloorBlinkInterval : 0f);
        if (blinkInterval <= 0f && blinkWhenConfigZero > 0f)
            blinkInterval = blinkWhenConfigZero;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            playerController = playerObj.GetComponentInChildren<CharacterController>();
        }
        activeCount = Mathf.Clamp(activeCount, 0, electricTiles.Length);

        int[] indices = new int[electricTiles.Length];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        for (int i = indices.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        for (int i = 0; i < electricTiles.Length; i++)
        {
            if (electricTiles[i] != null)
                electricTiles[i].SetTileEnabled(false);
        }

        for (int i = 0; i < activeCount; i++)
        {
            ElectricFloor tile = electricTiles[indices[i]];
            if (tile == null) continue;
            if (playerObj != null) tile.Bind(playerObj.transform);
            tile.SetTileEnabled(true);
        }

        // 3. 準備 3D 漏電音效音源（動態移至最靠近玩家的通電地板位置）
        if (electricZapClips != null && electricZapClips.Length > 0 && electricAudioSource == null)
        {
            var audioGo = new GameObject(name + "_ElectricAudio");
            audioGo.transform.SetParent(transform, false);
            electricAudioSource = audioGo.AddComponent<AudioSource>();
            electricAudioSource.spatialBlend = 1f;
            electricAudioSource.rolloffMode = AudioRolloffMode.Linear;
            electricAudioSource.minDistance = 2.0f;
            electricAudioSource.maxDistance = electricHearDistance;
            electricAudioSource.mute = true;
            electricAudioSource.playOnAwake = false;
        }

        resolvedBlinkInterval = blinkInterval;
        electricInitialized = true;
        // 預設先全部斷電，交由 SetStageActive(true) 統一啟動當前所在關卡
        SetAllTilesPowered(false);
    }

    IEnumerator ElectricBlinkLoop(float interval)
    {
        bool phaseA = true;
        while (true)
        {
            if (rowWaveBlink)
            {
                SetRowWavePowered(phaseA);
                PlayElectricZapSound(volumeMultiplier: 1.0f);
            }
            else
            {
                SetAllTilesPowered(phaseA);
                if (phaseA) PlayElectricZapSound(volumeMultiplier: 1.0f);
            }
            yield return new WaitForSeconds(interval);
            phaseA = !phaseA;
        }
    }

    void SetRowWavePowered(bool phaseA)
    {
        electricCurrentlyPowered = true;
        if (electricTiles == null) return;
        for (int i = 0; i < electricTiles.Length; i++)
        {
            if (electricTiles[i] == null) continue;
            int row = i / 2;
            bool isEvenRow = (row % 2) == 0;
            electricTiles[i].SetPowered(isEvenRow == phaseA);
        }
    }

    IEnumerator ElectricCrackleLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(1.1f, 1.9f));
            if (electricCurrentlyPowered)
                PlayElectricZapSound(volumeMultiplier: 0.72f);
        }
    }

    void PlayElectricZapSound(float volumeMultiplier)
    {
        if (!stageAudioActive) return;
        if (electricAudioSource == null || electricZapClips == null || electricZapClips.Length == 0) return;

        // 找到最靠近玩家的通電地板
        Vector3 soundPos = transform.position;
        float bestDistSq = float.MaxValue;
        bool foundActive = false;

        if (electricTiles != null)
        {
            Vector3 refPos = playerTransform != null ? playerTransform.position : transform.position;
            foreach (ElectricFloor tile in electricTiles)
            {
                if (tile == null || !tile.IsEnabledTile || !tile.IsPowered) continue;
                float dSq = (tile.transform.position - refPos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    soundPos = tile.transform.position;
                    foundActive = true;
                }
            }
        }

        if (!foundActive) return;
        if (playerTransform != null && bestDistSq > electricHearDistance * electricHearDistance) return;

        AudioClip clip = electricZapClips[Random.Range(0, electricZapClips.Length)];
        if (clip == null) return;

        electricAudioSource.transform.position = soundPos;
        electricAudioSource.pitch = Random.Range(0.90f, 1.16f);
        electricAudioSource.PlayOneShot(clip, electricZapVolume * volumeMultiplier);
    }

    void SetAllTilesPowered(bool on)
    {
        electricCurrentlyPowered = on;
        if (electricTiles == null) return;
        foreach (ElectricFloor tile in electricTiles)
        {
            if (tile != null) tile.SetPowered(on);
        }
    }

    IEnumerator RockSpawnLoop()
    {
        float rawInterval = rockIntervalOverride > 0f
            ? rockIntervalOverride
            : (levelConfig != null ? levelConfig.rockSpawnInterval : 6f);
        float interval = Mathf.Max(0.6f, rawInterval);
        bool useZoneB = levelConfig != null && levelConfig.enableRockZoneB;
        int burstCount = Mathf.Max(1, rocksPerWave);

        // 一進關立刻開始第一波落石，避免玩家衝刺直接跑過整個落石區
        yield return new WaitForSeconds(Mathf.Min(0.45f, interval * 0.35f));

        while (rockSpawningActive)
        {
            for (int k = 0; k < burstCount; k++)
            {
                if (!rockSpawningActive) yield break;
                if (rockZoneA != null) StartCoroutine(DropRockInZone(rockZoneA));
                if (useZoneB && rockZoneB != null) StartCoroutine(DropRockInZone(rockZoneB));

                if (k < burstCount - 1)
                    yield return new WaitForSeconds(burstStaggerSeconds);
            }
            yield return new WaitForSeconds(interval);
        }
    }

    IEnumerator DropRockInZone(BoxCollider zone)
    {
        Bounds b = zone.bounds;
        float x = Random.Range(b.min.x, b.max.x);
        float z = Random.Range(b.min.z, b.max.z);

        // 若玩家正在落石區內或即將衝入，依機率「預判玩家移動前方落點」逼迫即時變向或急停閃避
        if (playerTransform != null && aimAtPlayerChance > 0f && Random.value < aimAtPlayerChance)
        {
            Vector3 p = playerTransform.position;
            Vector3 vel = playerController != null ? playerController.velocity : Vector3.zero;
            Vector3 predicted = p + new Vector3(vel.x, 0f, vel.z) * leadPredictionSeconds;
            if (predicted.z >= b.min.z - 4.0f && predicted.z <= b.max.z + 2.5f)
            {
                x = Mathf.Clamp(predicted.x + Random.Range(-0.55f, 0.55f), b.min.x, b.max.x);
                z = Mathf.Clamp(predicted.z + Random.Range(-0.35f, 0.90f), b.min.z, b.max.z);
            }
        }

        // 只從走廊內部腰部高度（Y = 1.5m）往下偵測地板，絕不會誤打到天花板或屋頂，保證紅圈 100% 貼在地上！
        float groundY = 0.12f;
        Vector3 rayStart = new Vector3(x, 1.5f, z);
        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, 4f, groundMask, QueryTriggerInteraction.Ignore);
        float bestY = float.MinValue;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && hit.collider.CompareTag("Ground") && hit.point.y <= 0.6f && hit.point.y > bestY)
            {
                bestY = hit.point.y;
                groundY = bestY;
            }
        }

        GameObject warning = null;
        if (warningPrefab != null)
            warning = Instantiate(warningPrefab, new Vector3(x, groundY + 0.03f, z), Quaternion.identity);

        yield return new WaitForSeconds(warningSeconds);
        if (warning != null) Destroy(warning);

        if (!rockSpawningActive) yield break;
        GameObject spawned = Instantiate(rockPrefab, new Vector3(x, groundY + dropHeight, z), Random.rotation);
        var rockBehaviour = spawned.GetComponent<StylizedFallingRockBehaviour>();
        if (rockBehaviour != null)
        {
            rockBehaviour.groundY = groundY;
            rockBehaviour.fallGravityScale = fallGravityScale;
            rockBehaviour.initialDownSpeed = initialRockDownSpeed;
        }
    }
}
