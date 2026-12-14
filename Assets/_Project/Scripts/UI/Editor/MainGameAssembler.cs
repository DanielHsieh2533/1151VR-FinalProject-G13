using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// 陳永威的場景整合與建置工具（只在 Editor 執行，不修改其他組員資料夾與測試場景）：
/// 1. 01_Game.unity：把 Lv1 → Lv2 → Lv3 → 終點逃生艙排成一整條完全筆直的連續太空站走廊（不重載場景），
///    並精準套用與原走廊完全一致的隧道高度偏移（tunnel_straight.localPosition.y = 1.41）。
/// 2. 00_MainMenu.unity：使用相同高度對齊的 3D 直線太空站走廊背景 + 開始遊戲／操作說明／離開遊戲 UI。
/// </summary>
public static class MainGameAssembler
{
    const string MainMenuScenePath = "Assets/_Project/Scenes/00_MainMenu.unity";
    const string GameScenePath = "Assets/_Project/Scenes/01_Game.unity";
    const string RockElectricSandboxPath = "Assets/_Project/Scenes/_SandBox/rock & electric floor.unity";

    const string GameManagerPrefabPath = "Assets/_Project/Prefabs/Core/GameManager.prefab";
    const string LevelManagerPrefabPath = "Assets/_Project/Prefabs/Core/LevelManager.prefab";
    const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
    const string KeyCardPrefabPath = "Assets/_Project/Prefabs/Items/KeyCard.prefab";
    const string DoorTriggerPrefabPath = "Assets/_Project/Prefabs/Items/DoorTrigger.prefab";
    const string RockSpawnerPrefabPath = "Assets/_Project/Prefabs/Hazards/RockSpawner.prefab";
    const string ElectricFloorSetPrefabPath = "Assets/_Project/Prefabs/Hazards/ElectricFloorSet.prefab";
    const string WarningCirclePrefabPath = "Assets/_Project/Prefabs/Hazards/WarningCircle.prefab";
    const string EchoSupportPrefabPath = "Assets/_Project/Data/LevelConfigs/EchoSupport.prefab";
    const string EchoFontPath = "Assets/_Project/Data/LevelConfigs/Fonts/EchoChineseSDF.asset";
    const string SourceChineseFontPath = "Assets/_Project/Data/LevelConfigs/Fonts/NotoSansCJKtc-Regular.otf";

    const string FontsDir = "Assets/_Project/Art/Fonts";
    const string MainUiFontPath = FontsDir + "/MainUIChineseSDF.asset";

    const string Lv1ConfigPath = "Assets/_Project/Data/LevelConfigs/Lv1_Config.asset";
    const string Lv2ConfigPath = "Assets/_Project/Data/LevelConfigs/Lv2_Config.asset";
    const string Lv3ConfigPath = "Assets/_Project/Data/LevelConfigs/Lv3_Config.asset";

    const string TunnelPrefabPath = "Assets/Survo_Assets/Worn Sci-Fi Horror Tunnel/Prefabs/Tunnel_Straight.prefab";
    const string SciFiGatesPrefabPath = "Assets/MASH Virtual/Sci Fi Doors/Prefab/Sci Fi Gates.prefab";
    const string DefaultVolumeProfilePath = "Assets/_Project/Settings/SampleSceneProfile.asset";

    // 與 01_Game 現有走廊完全一致的 URP 材質 GUID（只讀）
    const string TunnelMatGuid0 = "eb293fa3e365cdb4ca1c1f584c381941";
    const string TunnelMatGuid1 = "c0df8943bd5712e41b5da680768a27ef";

    const string MaterialsDir = "Assets/_Project/Art/Materials";
    const string BulkheadMatPath = MaterialsDir + "/Airlock_Bulkhead_Mat.mat";
    const string CyanGlowMatPath = MaterialsDir + "/Airlock_CyanGlow_Mat.mat";

    const string EnvPrefabsDir = "Assets/_Project/Prefabs/Environment";
    const string StylizedFallingRockPrefabPath = EnvPrefabsDir + "/StylizedFallingRock.prefab";
    const string LargeWarningCirclePrefabPath = EnvPrefabsDir + "/LargeWarningCircle.prefab";
    const string ElectricZapUrpPrefabPath = EnvPrefabsDir + "/ElectricZapURP.prefab";

    const string ArtAudioDir = "Assets/_Project/Art/Audio";
    const string RockFallWhooshPath = ArtAudioDir + "/RockFallWhoosh.wav";
    const string RockGroundSmashPath = ArtAudioDir + "/RockGroundSmash.wav";

    static readonly string[] ZapSfxPaths =
    {
        "Assets/Vefects/Zap VFX HDRP/Audio/WAV/SFX_Vefects_Zap_Small_01.wav",
        "Assets/Vefects/Zap VFX HDRP/Audio/WAV/SFX_Vefects_Zap_Medium_01.wav",
        "Assets/Vefects/Zap VFX HDRP/Audio/WAV/SFX_Vefects_Zap_Medium_02.wav"
    };

    const string StylizedRocksPrefabsDir = "Assets/PolyOne/Rocks Stylized/Prefabs";
    const string StylizedRocksMaterialPath = "Assets/PolyOne/Rocks Stylized/Materials/Rocks Stylized_M.mat";
    const string ZapVfxSourcePrefabPath = "Assets/Vefects/Zap VFX HDRP/VFX/Zap/Particles/VFX_Zap_02_Blue.prefab";
    const string ZapLightningTexPath = "Assets/Vefects/Zap VFX HDRP/VFX/Zap/Textures/T_VFX_Zap_Lightning_01.tga";
    const string ZapFlareTexPath = "Assets/Vefects/Zap VFX HDRP/VFX/Zap/Textures/T_VFX_Flare_01.tga";

    const int UiLayer = 5;
    const float TunnelSegmentLength = 15.95f;
    const float LevelSectionLength = TunnelSegmentLength * 2f; // 每關 2 段隧道 = 31.90m

    // 太空艙走廊尺寸（旋轉 Y=90° 後：X=長度維持不變、Y=高度 1.25 倍、Z=寬度 1.5 倍讓玩家好閃避）
    static readonly Vector3 CorridorTunnelScale = new Vector3(2.0f, 2.5f, 3.0f);
    static readonly Vector3 CorridorGateScale = new Vector3(2.0f, 2.75f, 3.0f);
    const float CorridorCenterX = 0.14f;
    const float CorridorTunnelWorldY = 0.26f;
    // Sci Fi Gates 的 Frame 子物件 localPosition.z = -0.8954，旋轉 Y=90° 後需補償 0.8954 * scale.z 才會置中
    const float CorridorGateWorldX = CorridorCenterX + 0.8954f * 3.0f;
    const float CorridorGateWorldY = 3.72f;

    // 關鍵修正：01_Game 原走廊對 Tunnel_Straight 子物件的高度覆寫，所有隧道都必須完全一致
    const float TunnelMeshLocalY = 1.41f;
    const float TunnelLightsLocalY = 0.323f;

    static readonly HashSet<string> ManagedGameRootNames = new HashSet<string>
    {
        "EchoTips",
        "GameManager",
        "LevelManager",
        "CorridorStageController",
        "Player",
        "KeyCard",
        "KeyCard_Lv1",
        "KeyCard_Lv2",
        "KeyCard_Lv3",
        "DoorTrigger",
        "DoorTrigger_Lv1",
        "DoorTrigger_Lv2",
        "DoorTrigger_Lv3",
        "EchoSupport",
        "EchoZones",
        "GameHUD",
        "EventSystem",
        "ExitAirlockBay",
        "StartBulkhead",
        "Corridor_ExtendedStages",
        "StageSpawnPoints",
        "StageHazards"
    };

    [MenuItem("G13/陳永威/1. 建置三關一直線連續走廊到 01_Game")]
    public static void AssembleMainGame()
    {
        Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
            throw new Exception("[MainGameAssembler] 無法開啟場景：" + GameScenePath);

        // 1. 保留陳永威原本的 Lv1 走廊（CorriderPrefab）
        GameObject corridorRoot = FindRootByName(scene, "CorriderPrefab");
        if (corridorRoot == null)
            throw new Exception("[MainGameAssembler] 找不到 CorriderPrefab，停止整合以免破壞場景。");

        int removedMissing = RemoveMissingScriptsRecursive(corridorRoot);
        if (removedMissing > 0)
            Debug.Log($"[MainGameAssembler] 已清除走廊中 {removedMissing} 個 Missing Script。");

        Transform sciFiGatesLv1 = FindDeepChild(corridorRoot.transform, "Sci Fi Gates");
        Transform tunnel0 = FindDeepChild(corridorRoot.transform, "Tunnel_Straight");
        Transform tunnel1 = FindDeepChild(corridorRoot.transform, "Tunnel_Straight (1)");
        Transform level1Markers = FindDeepChild(corridorRoot.transform, "Corridor_Level1");

        // 2. 調整 01_Game 環境光與霧效，讓遊戲內整體稍微偏暗、更有斷電太空站氛圍
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.085f, 0.080f, 0.075f, 1f);
        RenderSettings.fogDensity = 0.075f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.055f, 0.050f, 0.045f, 1f);

        // 將原本 Lv1 兩段走廊與第一道艙門同步加寬並調暗燈光（使用絕對數值，重複執行不會累乘）
        ApplyWideTransformAndDimLighting(tunnel0, new Vector3(CorridorCenterX, CorridorTunnelWorldY, -7.08f), isMenu: false);
        ApplyWideTransformAndDimLighting(tunnel1, new Vector3(CorridorCenterX, CorridorTunnelWorldY, 8.87f), isMenu: false);
        // 關閉視覺走廊 MeshCollider，由貫穿全 7 段的平坦地板與左右牆 Collider 承接碰撞，讓高空落石可從太空艙外掉入
        if (tunnel0 != null) DisableMeshCollidersRecursive(tunnel0.gameObject);
        if (tunnel1 != null) DisableMeshCollidersRecursive(tunnel1.gameObject);

        if (sciFiGatesLv1 != null)
        {
            sciFiGatesLv1.position = new Vector3(CorridorGateWorldX, CorridorGateWorldY, 16.437f);
            sciFiGatesLv1.rotation = Quaternion.Euler(0f, 90f, 0f);
            sciFiGatesLv1.localScale = CorridorGateScale;
            if (sciFiGatesLv1.GetComponent<BoxCollider>() == null)
            {
                var gateCol = sciFiGatesLv1.gameObject.AddComponent<BoxCollider>();
                gateCol.size = new Vector3(0.3f, 3.0f, 2.8f);
                gateCol.center = new Vector3(0f, 0f, -0.8954f);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(sciFiGatesLv1);
        }

        Transform lv1WarnLight = FindDeepChild(corridorRoot.transform, "WarningLight");
        if (lv1WarnLight != null)
        {
            lv1WarnLight.position = new Vector3(CorridorCenterX, 6.7f, 16.0f);
            var wl = lv1WarnLight.GetComponent<WarningLight>();
            if (wl != null) wl.maxIntensity = 7.5f;
            var l = lv1WarnLight.GetComponent<Light>();
            if (l != null) { l.intensity = 4.5f; l.range = 24f; }
        }

        // 3. 清除舊的殘留與前一次建置產物
        var rootsToDelete = new List<GameObject>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (ManagedGameRootNames.Contains(root.name))
                rootsToDelete.Add(root);
        }
        foreach (GameObject go in rootsToDelete)
            UnityEngine.Object.DestroyImmediate(go);

        // 4. 基準座標（全部沿 +Z 一直線排列）
        float centerX = CorridorCenterX;
        float floorY = 0.12f;

        Vector3 tunnelBasePos = new Vector3(CorridorCenterX, CorridorTunnelWorldY, 8.87f);
        Quaternion tunnelRot = Quaternion.Euler(0f, 90f, 0f);
        Vector3 tunnelScale = CorridorTunnelScale;

        Vector3 gate1Pos = new Vector3(CorridorGateWorldX, CorridorGateWorldY, 16.437f);
        Quaternion gateRot = Quaternion.Euler(0f, 90f, 0f);
        Vector3 gateScale = CorridorGateScale;

        // 起點保證嚴格位於太空艙第一段內部（Z = -13.2f，距離後方封門 1.8m、距離第一組漏電地板 2.2m，Y 高於地板 10cm）
        Vector3 spawnLv1Pos = new Vector3(centerX, floorY + 0.10f, -13.2f);
        Vector3 spawnLv2Pos = new Vector3(centerX, floorY + 0.10f, gate1Pos.z + 2.2f);
        Vector3 spawnLv3Pos = new Vector3(centerX, floorY + 0.10f, gate1Pos.z + LevelSectionLength + 2.2f);

        // 鑰匙卡預設座標位於各關後半段鑰匙卡區，開局會再於該區內隨機位置生成
        Vector3 keyCardLv1Pos = new Vector3(centerX, 1.0f, 12.6f);
        Vector3 keyCardLv2Pos = new Vector3(centerX, 1.0f, 10.2f + LevelSectionLength);
        Vector3 keyCardLv3Pos = new Vector3(centerX, 1.0f, 6.6f + LevelSectionLength * 2f);

        // ECHO Lv1 教學感應區對齊 Lv1 無縫動線：落石A前 → 4×2漏電地板前 → 鑰匙卡／艙門前
        float rockHintZ = -11.8f;
        float floorHintZ = -5.6f;
        float beforeDoorHintZ = 10.5f;

        // 4. 建置 Lv2、Lv3 與終點逃生艙的「一直線延伸走廊」與前後封門
        TMP_FontAsset chineseFont = LoadChineseFont();
        Material bulkheadMat = GetOrCreateBulkheadMaterial();
        Material cyanGlowMat = GetOrCreateCyanGlowMaterial();
        Material[] corridorMaterials = GetCorridorTunnelMaterials(tunnel1);

        BuildStraightStartCap(scene, tunnel0, gate1Pos, gateRot, gateScale, centerX, bulkheadMat);

        BuildContinuousCorridorStages(
            scene,
            tunnelBasePos,
            tunnelRot,
            tunnelScale,
            gate1Pos,
            gateRot,
            gateScale,
            centerX,
            level1Markers,
            corridorMaterials,
            bulkheadMat,
            cyanGlowMat,
            out GameObject gateLv2Go,
            out GameObject gateLv3Go);

        // 5. 建立三關重生點
        var spawnsRoot = new GameObject("StageSpawnPoints");
        SceneManager.MoveGameObjectToScene(spawnsRoot, scene);
        Transform spawnLv1 = CreateMarker(spawnsRoot.transform, "Spawn_Lv1", spawnLv1Pos);
        Transform spawnLv2 = CreateMarker(spawnsRoot.transform, "Spawn_Lv2", spawnLv2Pos);
        Transform spawnLv3 = CreateMarker(spawnsRoot.transform, "Spawn_Lv3", spawnLv3Pos);

        // 6. 放入謝竣宇的 Core Prefab（GameManager 必須在 Scene Root 才能 DontDestroyOnLoad）
        InstantiateRequiredPrefab(GameManagerPrefabPath, scene);
        GameObject levelManagerGo = InstantiateRequiredPrefab(LevelManagerPrefabPath, scene);

        // 7. 放入劉承勳的 Player Prefab（連續走廊模式：死掉回到該關起點，不重載場景）
        GameObject playerGo = InstantiateRequiredPrefab(PlayerPrefabPath, scene);
        playerGo.transform.SetPositionAndRotation(spawnLv1Pos, Quaternion.identity);
        PrefabUtility.RecordPrefabInstancePropertyModifications(playerGo.transform);
        var playerHealth = playerGo.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.restartLevelViaGameManager = false;
            playerHealth.autoRespawn = true;
            playerHealth.respawnPoint = spawnLv1;
            PrefabUtility.RecordPrefabInstancePropertyModifications(playerHealth);
        }

        // 8. 放入張智瑜的 EchoSupport Prefab（調降拾卡／開門音效音量至 0.10，不改動原 Prefab）與 Lv1 三個 EchoHintZone
        GameObject echoSupportGo = InstantiateRequiredPrefab(EchoSupportPrefabPath, scene);
        var echoPresenter = echoSupportGo.GetComponent<EchoPresenter>();
        if (echoPresenter != null && echoPresenter.soundSource != null)
        {
            echoPresenter.soundSource.volume = 0.10f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(echoPresenter.soundSource);
        }

        var echoZonesRoot = new GameObject("EchoZones");
        SceneManager.MoveGameObjectToScene(echoZonesRoot, scene);
        CreateEchoZone(echoZonesRoot.transform, "EchoZone_Rock", new Vector3(centerX, 1.5f, rockHintZ), echoPresenter, EchoHintZone.Hint.Rock);
        CreateEchoZone(echoZonesRoot.transform, "EchoZone_Floor", new Vector3(centerX, 1.5f, floorHintZ), echoPresenter, EchoHintZone.Hint.Floor);
        CreateEchoZone(echoZonesRoot.transform, "EchoZone_BeforeDoor", new Vector3(centerX, 1.5f, beforeDoorHintZ), echoPresenter, EchoHintZone.Hint.BeforeDoor);

        // 9. 建立 GameHUD（3 顆心 + 0.2s 閃紅 + 通關結算畫面）
        GameObject resultPanel = BuildGameHudAndWireEvents(
            scene,
            chineseFont,
            playerHealth,
            levelManagerGo.GetComponent<LevelManager>(),
            echoPresenter);

        // 10. 放入三張鑰匙卡（執行時會由各關 StageHazardController 隨機擺在該關太空艙後半段）
        KeyCard cardLv1 = CreateKeyCard(scene, "KeyCard_Lv1", keyCardLv1Pos);
        KeyCard cardLv2 = CreateKeyCard(scene, "KeyCard_Lv2", keyCardLv2Pos);
        KeyCard cardLv3 = CreateKeyCard(scene, "KeyCard_Lv3", keyCardLv3Pos);

        // 11. 建置 Lv1 / Lv2 / Lv3 三關各自獨立的風格化落石與 8 格隨機漏電地板（嚴格讀取 Echo 的三份 LevelConfig）
        LevelConfig lv1Config = AssetDatabase.LoadAssetAtPath<LevelConfig>(Lv1ConfigPath);
        LevelConfig lv2Config = AssetDatabase.LoadAssetAtPath<LevelConfig>(Lv2ConfigPath);
        LevelConfig lv3Config = AssetDatabase.LoadAssetAtPath<LevelConfig>(Lv3ConfigPath);

        GameObject stylizedRockPrefab = GetOrCreateStylizedFallingRockPrefab();
        GameObject largeWarningPrefab = GetOrCreateLargeWarningCirclePrefab();
        GameObject zapUrpPrefab = GetOrCreateElectricZapUrpPrefab();

        var hazardsRoot = new GameObject("StageHazards");
        SceneManager.MoveGameObjectToScene(hazardsRoot, scene);

        StageHazardController h1 = BuildStageHazardSetup(scene, hazardsRoot.transform, "Stage1_Hazards",
            lv1Config, layoutVariant: 0, zOffset: 0f, centerX, cardLv1, stylizedRockPrefab, largeWarningPrefab, zapUrpPrefab, startActive: true);
        StageHazardController h2 = BuildStageHazardSetup(scene, hazardsRoot.transform, "Stage2_Hazards",
            lv2Config, layoutVariant: 1, zOffset: LevelSectionLength, centerX, cardLv2, stylizedRockPrefab, largeWarningPrefab, zapUrpPrefab, startActive: false);
        StageHazardController h3 = BuildStageHazardSetup(scene, hazardsRoot.transform, "Stage3_Hazards",
            lv3Config, layoutVariant: 2, zOffset: LevelSectionLength * 2f, centerX, cardLv3, stylizedRockPrefab, largeWarningPrefab, zapUrpPrefab, startActive: false);

        // 12. 建立三關連續走廊控制器（不重載場景，依序進入 Lv2 → Lv3 → 通關結算，並切換對應關卡障礙與 ECHO 提示）
        var stageCtrlGo = new GameObject("CorridorStageController", typeof(CorridorStageController));
        SceneManager.MoveGameObjectToScene(stageCtrlGo, scene);
        var stageCtrl = stageCtrlGo.GetComponent<CorridorStageController>();
        stageCtrl.playerHealth = playerHealth;
        stageCtrl.echoPresenter = echoPresenter;
        stageCtrl.resultPanel = resultPanel;
        stageCtrl.lv1EchoZonesRoot = echoZonesRoot;
        stageCtrl.echoSfxVolume = 0.10f;
        stageCtrl.stageConfigs = new[] { lv1Config, lv2Config, lv3Config };
        stageCtrl.stageSpawnPoints = new[] { spawnLv1, spawnLv2, spawnLv3 };
        stageCtrl.stageHazards = new[] { h1, h2, h3 };

        // 13. 放入三道艙門感應區（串接雙向滑開門動畫 CorridorDoorAnimator 與 CorridorStageController）
        DoorTrigger door1 = CreateDoorTrigger(scene, "DoorTrigger_Lv1",
            new Vector3(centerX, floorY, gate1Pos.z - 1.5f),
            sciFiGatesLv1 != null ? sciFiGatesLv1.gameObject : null,
            completeDelay: 0.7f);
        UnityEventTools.AddPersistentListener(door1.onLevelComplete, stageCtrl.EnterStage2);
        PrefabUtility.RecordPrefabInstancePropertyModifications(door1);

        DoorTrigger door2 = CreateDoorTrigger(scene, "DoorTrigger_Lv2",
            new Vector3(centerX, floorY, gate1Pos.z + LevelSectionLength - 1.5f),
            gateLv2Go,
            completeDelay: 0.7f);
        UnityEventTools.AddPersistentListener(door2.onLevelComplete, stageCtrl.EnterStage3);
        PrefabUtility.RecordPrefabInstancePropertyModifications(door2);

        DoorTrigger door3 = CreateDoorTrigger(scene, "DoorTrigger_Lv3",
            new Vector3(centerX, floorY, gate1Pos.z + LevelSectionLength * 2f - 1.5f),
            gateLv3Go,
            completeDelay: 1.5f);
        UnityEventTools.AddPersistentListener(door3.onLevelComplete, stageCtrl.CompleteGame);
        PrefabUtility.RecordPrefabInstancePropertyModifications(door3);

        // 14. EventSystem
        var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventSystemGo, scene);

        // 13. 儲存 01_Game
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, GameScenePath);
        AssetDatabase.SaveAssets();

        if (!saved)
            throw new Exception("[MainGameAssembler] 儲存 01_Game.unity 失敗！");

        Debug.Log("[MainGameAssembler] 01_Game 三關一直線連續走廊建置完成！（總長 7 段隧道，Lv1 → Lv2 → Lv3 → 逃生艙）");
    }

    [MenuItem("G13/陳永威/2. 建立 00_MainMenu 主選單場景")]
    public static void BuildMainMenuScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 環境：徹底移除藍色天空盒與藍色環境反射，呈現與 01_Game 一致的昏黃微暗斷電太空站氛圍
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.070f, 0.052f, 0.026f, 1f);
        RenderSettings.fogDensity = 0.072f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.042f, 0.030f, 0.014f, 1f);

        var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
        if (volumeProfile != null)
        {
            var volGo = new GameObject("Global Volume", typeof(Volume));
            SceneManager.MoveGameObjectToScene(volGo, scene);
            var vol = volGo.GetComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
        }

        // 3D 加寬直線太空站走廊背景：與 01_Game 相同寬度／高度與更暗的昏黃光照
        var backdropRoot = new GameObject("MenuBackdrop");
        SceneManager.MoveGameObjectToScene(backdropRoot, scene);

        Material[] tunnelMats = GetCorridorTunnelMaterials(null);
        Material bulkheadMat = GetOrCreateBulkheadMaterial();

        var tunnelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TunnelPrefabPath);
        if (tunnelPrefab != null)
        {
            var frontTunnel = SpawnAlignedTunnel(scene, tunnelPrefab, backdropRoot.transform, "Menu_Tunnel_Front",
                new Vector3(CorridorCenterX, CorridorTunnelWorldY, -7.08f), Quaternion.Euler(0f, 90f, 0f), CorridorTunnelScale, tunnelMats);
            var mainTunnel = SpawnAlignedTunnel(scene, tunnelPrefab, backdropRoot.transform, "Menu_Tunnel_Main",
                new Vector3(CorridorCenterX, CorridorTunnelWorldY, 8.87f), Quaternion.Euler(0f, 90f, 0f), CorridorTunnelScale, tunnelMats);

            ApplyWarmDimTunnelLighting(frontTunnel, intensity: 1.15f, range: 14f, colorTemp: 2350f, warmTint: new Color(1f, 0.88f, 0.68f, 1f));
            ApplyWarmDimTunnelLighting(mainTunnel, intensity: 1.15f, range: 14f, colorTemp: 2350f, warmTint: new Color(1f, 0.88f, 0.68f, 1f));
        }

        var gatesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiGatesPrefabPath);
        if (gatesPrefab != null)
        {
            var gates = (GameObject)PrefabUtility.InstantiatePrefab(gatesPrefab, scene);
            gates.name = "Menu_SciFiGates";
            gates.transform.SetParent(backdropRoot.transform, false);
            gates.transform.position = new Vector3(CorridorGateWorldX, CorridorGateWorldY, 16.44f);
            gates.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            gates.transform.localScale = CorridorGateScale;
        }

        // 門後薄封板（內縮於加寬後的隧道輪廓內，避免露出太空）
        CreatePrimitiveBox(backdropRoot.transform, "Menu_BackSeal",
            new Vector3(CorridorCenterX, 2.9f, 16.85f), new Vector3(6.8f, 5.6f, 0.2f), bulkheadMat, false);

        // 微弱昏黃的走廊暗光（暖黃色調、暗沉斷電氛圍，與 01_Game 一致）
        CreateWarmPointLight(backdropRoot.transform, "Menu_WarmLight_Near",
            new Vector3(CorridorCenterX, 4.4f, 5.2f), colorTemp: 2350f, intensity: 1.35f, range: 13f);
        CreateWarmPointLight(backdropRoot.transform, "Menu_WarmLight_Mid",
            new Vector3(CorridorCenterX, 4.4f, 11.2f), colorTemp: 2350f, intensity: 1.15f, range: 13f);

        // 遠端艙門上方的暗紅警示閃燈
        var warningLightGo = new GameObject("Menu_WarningLight");
        warningLightGo.transform.SetParent(backdropRoot.transform, false);
        warningLightGo.transform.position = new Vector3(CorridorCenterX, 6.4f, 15.6f);
        var warnLight = warningLightGo.AddComponent<Light>();
        warnLight.type = LightType.Point;
        warnLight.color = new Color(1f, 0.12f, 0.04f, 1f);
        warnLight.range = 20f;
        warnLight.intensity = 2.6f;
        warningLightGo.AddComponent<UniversalAdditionalLightData>();
        var warnScript = warningLightGo.AddComponent<WarningLight>();
        warnScript.speed = 4.0f;
        warnScript.maxIntensity = 4.8f;

        // 主相機：置中於加寬後的走廊人眼高度，筆直望向正前方的 Sci Fi Gates（實色深暖暗底，無藍天）
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        SceneManager.MoveGameObjectToScene(camGo, scene);
        camGo.transform.position = new Vector3(CorridorCenterX, 2.0f, 1.0f);
        camGo.transform.rotation = Quaternion.identity;
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.025f, 0.018f, 0.010f, 1f);
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.1f;
        camGo.AddComponent<AudioListener>();
        var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;

        // 謝竣宇的 GameManager Prefab（根物件）
        InstantiateRequiredPrefab(GameManagerPrefabPath, scene);

        // 主選單 Canvas UI（Layer 5 UI + AdditionalShaderChannels）
        TMP_FontAsset chineseFont = LoadChineseFont();
        BuildMainMenuCanvas(scene, chineseFont, camGo.transform);

        // EventSystem
        var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventSystemGo, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        AssetDatabase.SaveAssets();

        if (!saved)
            throw new Exception("[MainGameAssembler] 儲存 00_MainMenu.unity 失敗！");

        Debug.Log("[MainGameAssembler] 00_MainMenu 主選單場景建置完成（走廊背景已對齊置中）！");
    }

    [MenuItem("G13/陳永威/3. 一鍵建置 00_MainMenu 與 01_Game（最後停在主選單）")]
    public static void AssembleAll()
    {
        AssembleMainGame();
        BuildMainMenuScene();
    }

    [MenuItem("G13/陳永威/4. 建立落石與漏電地板測試場（rock & electric floor）")]
    public static void BuildRockElectricSandbox()
    {
        EnsureFolder("Assets/_Project/Scenes/_SandBox");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 環境：測試場亮度調高，方便清楚檢視風格化落石、紅圈與地面電弧特效
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.reflectionIntensity = 0f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.14f, 0.125f, 0.105f, 1f);
        RenderSettings.fogDensity = 0.032f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.18f, 0.16f, 0.13f, 1f);

        var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
        if (volumeProfile != null)
        {
            var volGo = new GameObject("Global Volume", typeof(Volume));
            SceneManager.MoveGameObjectToScene(volGo, scene);
            var vol = volGo.GetComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;
        }

        // 1. 建置 2 段加寬太空艙走廊 + 前後封門 + 平坦地板與側牆（Tag = Ground）
        var envRoot = new GameObject("TestCorridor_Environment");
        SceneManager.MoveGameObjectToScene(envRoot, scene);

        Material[] tunnelMats = GetCorridorTunnelMaterials(null);
        Material bulkheadMat = GetOrCreateBulkheadMaterial();
        var tunnelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TunnelPrefabPath);
        var gatesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiGatesPrefabPath);

        Quaternion tunnelRot = Quaternion.Euler(0f, 90f, 0f);
        var tA = SpawnAlignedTunnel(scene, tunnelPrefab, envRoot.transform, "Tunnel_Test_A",
            new Vector3(CorridorCenterX, CorridorTunnelWorldY, -7.08f), tunnelRot, CorridorTunnelScale, tunnelMats);
        var tB = SpawnAlignedTunnel(scene, tunnelPrefab, envRoot.transform, "Tunnel_Test_B",
            new Vector3(CorridorCenterX, CorridorTunnelWorldY, 8.87f), tunnelRot, CorridorTunnelScale, tunnelMats);
        ApplyWarmDimTunnelLighting(tA, intensity: 2.8f, range: 20f, colorTemp: 2800f);
        ApplyWarmDimTunnelLighting(tB, intensity: 2.8f, range: 20f, colorTemp: 2800f);

        // 關閉視覺隧道 MeshCollider，由下方的平坦地板與兩側牆面 Collider 承接碰撞，
        // 這樣高空落石可以從太空艙外（天花板上方）直接墜落穿入走廊內部！
        DisableMeshCollidersRecursive(tA);
        DisableMeshCollidersRecursive(tB);

        // 測試場額外補光，讓地板電弧與落石細節一目了然
        CreateWarmPointLight(envRoot.transform, "Test_FillLight_A",
            new Vector3(CorridorCenterX, 4.6f, -6.5f), colorTemp: 2850f, intensity: 3.0f, range: 18f);
        CreateWarmPointLight(envRoot.transform, "Test_FillLight_B",
            new Vector3(CorridorCenterX, 4.6f, 6.5f), colorTemp: 2850f, intensity: 3.0f, range: 18f);

        Vector3 backGatePos = new Vector3(CorridorGateWorldX, CorridorGateWorldY, -15.05f);
        Vector3 frontGatePos = new Vector3(CorridorGateWorldX, CorridorGateWorldY, 16.44f);
        SpawnCorridorGate(scene, gatesPrefab, envRoot.transform, "SciFiGates_Back", backGatePos, tunnelRot, CorridorGateScale, true);
        GameObject frontGateGo = SpawnCorridorGate(scene, gatesPrefab, envRoot.transform, "SciFiGates_Front", frontGatePos, tunnelRot, CorridorGateScale, true);
        CreatePrimitiveBox(envRoot.transform, "BackSeal",
            new Vector3(CorridorCenterX, 2.9f, backGatePos.z - 0.35f), new Vector3(6.8f, 5.6f, 0.2f), bulkheadMat, true);
        CreatePrimitiveBox(envRoot.transform, "FrontSeal",
            new Vector3(CorridorCenterX, 2.9f, frontGatePos.z + 0.35f), new Vector3(6.8f, 5.6f, 0.2f), bulkheadMat, true);

        float totalLen = TunnelSegmentLength * 2f;
        float midZ = 0.90f;
        var floorCol = new GameObject("Test_WalkableFloor", typeof(BoxCollider)) { tag = "Ground" };
        floorCol.transform.SetParent(envRoot.transform, false);
        floorCol.transform.position = new Vector3(CorridorCenterX, 0.0f, midZ);
        floorCol.GetComponent<BoxCollider>().size = new Vector3(8.4f, 0.24f, totalLen + 1f);

        var wallL = new GameObject("Test_WallCol_Left", typeof(BoxCollider));
        wallL.transform.SetParent(envRoot.transform, false);
        wallL.transform.position = new Vector3(CorridorCenterX - 3.45f, 3.2f, midZ);
        wallL.GetComponent<BoxCollider>().size = new Vector3(0.4f, 6.8f, totalLen + 1f);

        var wallR = new GameObject("Test_WallCol_Right", typeof(BoxCollider));
        wallR.transform.SetParent(envRoot.transform, false);
        wallR.transform.position = new Vector3(CorridorCenterX + 3.45f, 3.2f, midZ);
        wallR.GetComponent<BoxCollider>().size = new Vector3(0.4f, 6.8f, totalLen + 1f);

        // 2. 建立／載入 URP 風格化落石、放大版紅圈與貼地多分岔 Zap 電弧特效 Prefab（不動原素材包與鄭基廷原檔）
        GameObject stylizedRockPrefab = GetOrCreateStylizedFallingRockPrefab();
        GameObject largeWarningPrefab = GetOrCreateLargeWarningCirclePrefab();
        GameObject zapUrpPrefab = GetOrCreateElectricZapUrpPrefab();

        // 3. 依照簡報動線：起點 → 落石區 A → 漏電地板 8 格 (4×2) → 落石區 B → 鑰匙卡 → 艙門
        GameObject rockSpawnerGo = InstantiateRequiredPrefab(RockSpawnerPrefabPath, scene);
        rockSpawnerGo.name = "RockSpawner_Test";
        rockSpawnerGo.transform.SetPositionAndRotation(new Vector3(CorridorCenterX, 0f, 0f), Quaternion.identity);

        Transform zoneA = rockSpawnerGo.transform.Find("ZoneA");
        if (zoneA != null)
        {
            zoneA.position = new Vector3(CorridorCenterX, 0.5f, -5.4f);
            zoneA.localScale = new Vector3(3.2f, 0.4f, 6.0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(zoneA);
        }
        Transform zoneB = rockSpawnerGo.transform.Find("ZoneB");
        if (zoneB != null)
        {
            zoneB.position = new Vector3(CorridorCenterX, 0.5f, 5.8f);
            zoneB.localScale = new Vector3(3.2f, 0.4f, 6.0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(zoneB);
        }

        var rockSpawner = rockSpawnerGo.GetComponent<RockSpawner>();
        if (rockSpawner != null)
        {
            var so = new SerializedObject(rockSpawner);
            if (stylizedRockPrefab != null)
                so.FindProperty("rockPrefab").objectReferenceValue = stylizedRockPrefab;
            if (largeWarningPrefab != null)
                so.FindProperty("warningPrefab").objectReferenceValue = largeWarningPrefab;
            // 從太空艙外部高空（Y ≈ 9.1m，高過艙頂）墜落穿進走廊，視覺衝擊感更強
            so.FindProperty("dropHeight").floatValue = 9.0f;
            so.FindProperty("warningSeconds").floatValue = 1.0f;
            so.FindProperty("fallbackInterval").floatValue = 2.8f; // < 5s 同時啟用 ZoneA 與 ZoneB 方便實測
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(rockSpawner);
        }

        // 4. 漏電地板 8 個位置（簡報 4 排 × 2 列格狀分布，依關卡隨機啟用並搭配 URP Zap 閃電特效）
        GameObject electricSetGo = InstantiateRequiredPrefab(ElectricFloorSetPrefabPath, scene);
        electricSetGo.name = "ElectricFloorSet_Test";
        electricSetGo.transform.SetPositionAndRotation(new Vector3(CorridorCenterX, 0f, 0f), Quaternion.identity);

        var zapRoot = new GameObject("ElectricZapEffects");
        SceneManager.MoveGameObjectToScene(zapRoot, scene);

        var tiles = electricSetGo.GetComponentsInChildren<ElectricFloor>(true);
        float[] rowZs = { -9.70f, -1.10f, 1.50f, 12.90f };
        for (int i = 0; i < tiles.Length; i++)
        {
            int row = i / 2;
            int col = i % 2;
            float z = row < rowZs.Length ? rowZs[row] : 12.90f;
            float xOffset = col == 0 ? -1.50f : 1.50f;
            Vector3 tilePos = new Vector3(CorridorCenterX + xOffset, 0.11f, z);

            Transform tf = tiles[i].transform;
            tf.position = tilePos;
            tf.rotation = Quaternion.identity;
            tf.localScale = new Vector3(3.0f, 0.1f, 2.6f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tf);

            if (zapUrpPrefab != null)
            {
                // 關閉原本的基礎小火花，改掛等比例縮放的 URP Zap 閃電特效（避免被地板 0.1 高度壓扁）
                Transform oldSpark = tf.Find("ElectricSpark");
                if (oldSpark != null)
                {
                    oldSpark.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(oldSpark.gameObject);
                }

                var zapInst = (GameObject)PrefabUtility.InstantiatePrefab(zapUrpPrefab, scene);
                zapInst.name = $"ElectricZap_{i + 1}";
                zapInst.transform.SetParent(zapRoot.transform, false);
                zapInst.transform.SetPositionAndRotation(tilePos + new Vector3(0f, 0.05f, 0f), Quaternion.identity);
                zapInst.transform.localScale = Vector3.one;

                var zapPs = zapInst.GetComponent<ParticleSystem>();
                if (zapPs != null)
                {
                    var tileSo = new SerializedObject(tiles[i]);
                    tileSo.FindProperty("sparks").objectReferenceValue = zapPs;
                    tileSo.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tiles[i]);
                }
            }
        }

        var electricMgr = electricSetGo.GetComponentInChildren<ElectricFloorManager>(true);
        if (electricMgr != null)
        {
            var so = new SerializedObject(electricMgr);
            so.FindProperty("fallbackCount").intValue = 5;
            so.FindProperty("fallbackBlinkInterval").floatValue = 2.5f; // 每 2.5 秒閃爍通電／斷電
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(electricMgr);
        }

        // 5. 鑰匙卡（位於落石B與最後兩塊並排漏電地板之間）與終點艙門感應區
        CreateKeyCard(scene, "KeyCard_Test", new Vector3(CorridorCenterX, 1.0f, 10.2f));
        CreateDoorTrigger(scene, "DoorTrigger_Test", new Vector3(CorridorCenterX, 0.12f, 15.2f), frontGateGo, completeDelay: 0.5f);

        // 6. 放入劉承勳的 Player.prefab（嚴格位於太空艙內起點安全區，高於地板 10cm）
        var spawnGo = new GameObject("TestSpawnPoint");
        SceneManager.MoveGameObjectToScene(spawnGo, scene);
        spawnGo.transform.SetPositionAndRotation(new Vector3(CorridorCenterX, 0.22f, -13.2f), Quaternion.identity);

        GameObject playerGo = InstantiateRequiredPrefab(PlayerPrefabPath, scene);
        playerGo.transform.SetPositionAndRotation(spawnGo.transform.position, Quaternion.identity);
        PrefabUtility.RecordPrefabInstancePropertyModifications(playerGo.transform);
        var playerHealth = playerGo.GetComponent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.restartLevelViaGameManager = false;
            playerHealth.autoRespawn = true;
            playerHealth.respawnPoint = spawnGo.transform;
            PrefabUtility.RecordPrefabInstancePropertyModifications(playerHealth);
        }

        // 7. 放入 3 顆心 HUD 與測試說明條 + EventSystem
        TMP_FontAsset chineseFont = LoadChineseFont();
        BuildGameHudAndWireEvents(scene, chineseFont, playerHealth, null, null);

        GameObject hudRoot = FindRootByName(scene, "GameHUD");
        if (hudRoot != null)
        {
            var tipPanel = CreatePanel(hudRoot.transform, "SandboxTipPanel",
                new Vector2(0.02f, 0.88f), new Vector2(0.74f, 0.97f),
                new Color(0.045f, 0.036f, 0.022f, 0.82f));
            var tipText = CreateText(tipPanel.transform, "SandboxTipText",
                "測試場：起點 → 落石A（風格化岩石）→ 4×2 漏電地板（Zap 閃電）→ 落石B → 鑰匙卡 → 艙門",
                chineseFont, 21, TextAlignmentOptions.MidlineLeft);
            tipText.color = new Color(0.98f, 0.86f, 0.62f, 1f);
            SetAnchors(tipText.rectTransform, new Vector2(0.02f, 0.08f), new Vector2(0.98f, 0.92f));
            SetLayerRecursive(tipPanel, UiLayer);
        }

        var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventSystemGo, scene);

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, RockElectricSandboxPath);
        AssetDatabase.SaveAssets();

        if (!saved)
            throw new Exception("[MainGameAssembler] 儲存 rock & electric floor.unity 失敗！");

        Debug.Log("[MainGameAssembler] 測試場 rock & electric floor 建置完成！（已套用 Stylized 岩石與 URP Zap 閃電特效）");
    }

    // -------------------------------------------------------------------------
    // 01_Game：三關一直線延伸走廊（Lv2 + Lv3 + 終點逃生艙室）
    // -------------------------------------------------------------------------
    static void BuildContinuousCorridorStages(
        Scene scene,
        Vector3 tunnel1Pos,
        Quaternion tunnelRot,
        Vector3 tunnelScale,
        Vector3 gate1Pos,
        Quaternion gateRot,
        Vector3 gateScale,
        float centerX,
        Transform level1Markers,
        Material[] corridorMaterials,
        Material bulkheadMat,
        Material cyanGlowMat,
        out GameObject gateLv2Go,
        out GameObject gateLv3Go)
    {
        var extRoot = new GameObject("Corridor_ExtendedStages");
        SceneManager.MoveGameObjectToScene(extRoot, scene);

        var tunnelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TunnelPrefabPath);
        var gatesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiGatesPrefabPath);

        // --- Lv2 走廊（2 段隧道 + 警示燈 + 第二道艙門 + 障礙物位置標記） ---
        var lv2Root = new GameObject("Stage2_Corridor");
        lv2Root.transform.SetParent(extRoot.transform, false);

        var t2a = SpawnAlignedTunnel(scene, tunnelPrefab, lv2Root.transform, "Tunnel_Lv2_A",
            tunnel1Pos + new Vector3(0f, 0f, TunnelSegmentLength * 1f), tunnelRot, tunnelScale, corridorMaterials);
        var t2b = SpawnAlignedTunnel(scene, tunnelPrefab, lv2Root.transform, "Tunnel_Lv2_B",
            tunnel1Pos + new Vector3(0f, 0f, TunnelSegmentLength * 2f), tunnelRot, tunnelScale, corridorMaterials);
        ApplyWarmDimTunnelLighting(t2a, intensity: 1.45f, range: 14f, colorTemp: 2566f);
        ApplyWarmDimTunnelLighting(t2b, intensity: 1.45f, range: 14f, colorTemp: 2566f);
        DisableMeshCollidersRecursive(t2a);
        DisableMeshCollidersRecursive(t2b);

        CreateWarningLight(lv2Root.transform, "WarningLight_Lv2",
            new Vector3(centerX, 6.7f, gate1Pos.z + LevelSectionLength - 0.6f), speed: 6.5f, maxIntensity: 7.5f);

        gateLv2Go = SpawnCorridorGate(scene, gatesPrefab, lv2Root.transform, "SciFiGates_Lv2",
            gate1Pos + new Vector3(0f, 0f, LevelSectionLength), gateRot, gateScale, addSolidCollider: true);

        CloneLevelMarkers(level1Markers, lv2Root.transform, "Corridor_Level2", LevelSectionLength);

        // --- Lv3 走廊（2 段隧道 + 警示燈 + 第三道艙門 + 障礙物位置標記） ---
        var lv3Root = new GameObject("Stage3_Corridor");
        lv3Root.transform.SetParent(extRoot.transform, false);

        var t3a = SpawnAlignedTunnel(scene, tunnelPrefab, lv3Root.transform, "Tunnel_Lv3_A",
            tunnel1Pos + new Vector3(0f, 0f, TunnelSegmentLength * 3f), tunnelRot, tunnelScale, corridorMaterials);
        var t3b = SpawnAlignedTunnel(scene, tunnelPrefab, lv3Root.transform, "Tunnel_Lv3_B",
            tunnel1Pos + new Vector3(0f, 0f, TunnelSegmentLength * 4f), tunnelRot, tunnelScale, corridorMaterials);
        ApplyWarmDimTunnelLighting(t3a, intensity: 1.35f, range: 14f, colorTemp: 2566f);
        ApplyWarmDimTunnelLighting(t3b, intensity: 1.35f, range: 14f, colorTemp: 2566f);
        DisableMeshCollidersRecursive(t3a);
        DisableMeshCollidersRecursive(t3b);

        CreateWarningLight(lv3Root.transform, "WarningLight_Lv3",
            new Vector3(centerX, 6.7f, gate1Pos.z + LevelSectionLength * 2f - 0.6f), speed: 9f, maxIntensity: 8.5f);

        gateLv3Go = SpawnCorridorGate(scene, gatesPrefab, lv3Root.transform, "SciFiGates_Lv3",
            gate1Pos + new Vector3(0f, 0f, LevelSectionLength * 2f), gateRot, gateScale, addSolidCollider: true);

        CloneLevelMarkers(level1Markers, lv3Root.transform, "Corridor_Level3", LevelSectionLength * 2f);

        // --- 終點逃生艙室（打開第三道艙門後看到的最後一段亮青色逃生艙通道） ---
        var escapeRoot = new GameObject("EscapePod_Bay");
        escapeRoot.transform.SetParent(extRoot.transform, false);

        var tEsc = SpawnAlignedTunnel(scene, tunnelPrefab, escapeRoot.transform, "Tunnel_EscapePod",
            tunnel1Pos + new Vector3(0f, 0f, TunnelSegmentLength * 5f), tunnelRot, tunnelScale, corridorMaterials);
        ApplyWarmDimTunnelLighting(tEsc, intensity: 1.2f, range: 14f, colorTemp: 3200f);
        DisableMeshCollidersRecursive(tEsc);

        Vector3 endGatePos = gate1Pos + new Vector3(0f, 0f, LevelSectionLength * 2f + TunnelSegmentLength);
        SpawnCorridorGate(scene, gatesPrefab, escapeRoot.transform, "SciFiGates_EscapePodEnd",
            endGatePos, gateRot, gateScale, addSolidCollider: true);

        // 終點門後薄封板（內縮於加寬後的隧道輪廓內，裡面看不到太空空洞）
        CreatePrimitiveBox(escapeRoot.transform, "EscapePod_EndSeal",
            new Vector3(centerX, 2.9f, endGatePos.z + 0.35f), new Vector3(6.8f, 5.6f, 0.2f), bulkheadMat, true);

        float escapeStartZ = gate1Pos.z + LevelSectionLength * 2f;
        CreatePrimitiveBox(escapeRoot.transform, "EscapePod_GuideL",
            new Vector3(centerX - 1.95f, 0.14f, escapeStartZ + TunnelSegmentLength * 0.5f),
            new Vector3(0.10f, 0.03f, TunnelSegmentLength - 1.2f), cyanGlowMat, false);
        CreatePrimitiveBox(escapeRoot.transform, "EscapePod_GuideR",
            new Vector3(centerX + 1.95f, 0.14f, escapeStartZ + TunnelSegmentLength * 0.5f),
            new Vector3(0.10f, 0.03f, TunnelSegmentLength - 1.2f), cyanGlowMat, false);

        CreatePointLight(escapeRoot.transform, "EscapePod_Light_1",
            new Vector3(centerX, 4.8f, escapeStartZ + 4.5f), new Color(0.24f, 0.90f, 1f, 1f), 6.5f, 20f);
        CreatePointLight(escapeRoot.transform, "EscapePod_Light_2",
            new Vector3(centerX, 4.8f, escapeStartZ + 12.0f), new Color(0.20f, 1.0f, 0.72f, 1f), 8.5f, 22f);

        // --- 貫穿 Lv1 + Lv2 + Lv3 + 逃生艙全部 7 段的加寬連續平坦地板與兩側防穿牆 Collider（Tag = Ground） ---
        float fullLength = TunnelSegmentLength * 7f; // 111.65m
        float fullStartZ = gate1Pos.z - LevelSectionLength; // ≈ -15.46m
        float fullCenterZ = fullStartZ + fullLength * 0.5f;

        var floorColGo = new GameObject("Extended_WalkableFloor", typeof(BoxCollider));
        floorColGo.tag = "Ground";
        floorColGo.transform.SetParent(extRoot.transform, false);
        floorColGo.transform.position = new Vector3(centerX, 0.0f, fullCenterZ);
        floorColGo.GetComponent<BoxCollider>().size = new Vector3(8.4f, 0.24f, fullLength + 2f);

        var wallLeft = new GameObject("Extended_WallCol_Left", typeof(BoxCollider));
        wallLeft.transform.SetParent(extRoot.transform, false);
        wallLeft.transform.position = new Vector3(centerX - 3.45f, 3.2f, fullCenterZ);
        wallLeft.GetComponent<BoxCollider>().size = new Vector3(0.4f, 6.8f, fullLength + 2f);

        var wallRight = new GameObject("Extended_WallCol_Right", typeof(BoxCollider));
        wallRight.transform.SetParent(extRoot.transform, false);
        wallRight.transform.position = new Vector3(centerX + 3.45f, 3.2f, fullCenterZ);
        wallRight.GetComponent<BoxCollider>().size = new Vector3(0.4f, 6.8f, fullLength + 2f);
    }

    static void BuildStraightStartCap(
        Scene scene,
        Transform tunnel0,
        Vector3 gate1Pos,
        Quaternion gateRot,
        Vector3 gateScale,
        float centerX,
        Material bulkheadMat)
    {
        var startCap = new GameObject("StartBulkhead");
        SceneManager.MoveGameObjectToScene(startCap, scene);

        Vector3 startGatePos = gate1Pos - new Vector3(0f, 0f, LevelSectionLength - 0.4f);
        var gatesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiGatesPrefabPath);
        SpawnCorridorGate(scene, gatesPrefab, startCap.transform, "SciFiGates_StartBack",
            startGatePos, gateRot, gateScale, addSolidCollider: true);

        CreatePrimitiveBox(startCap.transform, "Start_BackSeal",
            new Vector3(centerX, 2.9f, startGatePos.z - 0.35f), new Vector3(6.8f, 5.6f, 0.2f), bulkheadMat, true);
    }

    static GameObject SpawnAlignedTunnel(
        Scene scene,
        GameObject tunnelPrefab,
        Transform parent,
        string name,
        Vector3 worldPos,
        Quaternion worldRot,
        Vector3 scale,
        Material[] urpMaterials)
    {
        if (tunnelPrefab == null) return null;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(tunnelPrefab, scene);
        instance.name = name;
        instance.tag = "Ground";
        instance.transform.SetParent(parent, false);
        instance.transform.SetPositionAndRotation(worldPos, worldRot);
        instance.transform.localScale = scale;

        // 關鍵修正：套用與 01_Game 原始走廊完全相同的子物件高度覆寫（1.41 與 0.323）
        Transform meshChild = instance.transform.Find("tunnel_straight");
        if (meshChild != null)
        {
            meshChild.gameObject.tag = "Ground";
            meshChild.localPosition = new Vector3(0f, TunnelMeshLocalY, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(meshChild);
        }

        Transform lightsChild = instance.transform.Find("Point_Lights");
        if (lightsChild != null)
        {
            lightsChild.localPosition = new Vector3(0f, TunnelLightsLocalY, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(lightsChild);
        }

        ApplyTunnelMaterialsAndFixLights(instance, urpMaterials);
        return instance;
    }

    static GameObject SpawnCorridorGate(
        Scene scene,
        GameObject gatesPrefab,
        Transform parent,
        string name,
        Vector3 worldPos,
        Quaternion worldRot,
        Vector3 scale,
        bool addSolidCollider)
    {
        if (gatesPrefab == null) return null;

        var gate = (GameObject)PrefabUtility.InstantiatePrefab(gatesPrefab, scene);
        gate.name = name;
        gate.transform.SetParent(parent, false);
        gate.transform.SetPositionAndRotation(worldPos, worldRot);
        gate.transform.localScale = scale;

        if (addSolidCollider && gate.GetComponent<BoxCollider>() == null)
        {
            var col = gate.AddComponent<BoxCollider>();
            col.size = new Vector3(0.3f, 3.0f, 2.8f);
            col.center = new Vector3(0f, 0f, -0.8954f);
        }

        return gate;
    }

    static void CloneLevelMarkers(Transform sourceLevel1, Transform targetParent, string newName, float zOffset)
    {
        if (sourceLevel1 == null) return;
        GameObject clone = UnityEngine.Object.Instantiate(sourceLevel1.gameObject, targetParent);
        clone.name = newName;
        clone.transform.position = sourceLevel1.position + new Vector3(0f, 0f, zOffset);
        clone.transform.rotation = sourceLevel1.rotation;
        clone.transform.localScale = sourceLevel1.lossyScale;
    }

    static KeyCard CreateKeyCard(Scene scene, string name, Vector3 pos)
    {
        GameObject keyCardGo = InstantiateRequiredPrefab(KeyCardPrefabPath, scene);
        keyCardGo.name = name;
        keyCardGo.transform.SetPositionAndRotation(pos, Quaternion.identity);
        var card = keyCardGo.GetComponent<KeyCard>();
        if (card != null)
        {
            card.pickupVolume = 0.25f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(card);
        }
        return card;
    }

    static StageHazardController BuildStageHazardSetup(
        Scene scene,
        Transform parent,
        string stageName,
        LevelConfig config,
        int layoutVariant,
        float zOffset,
        float centerX,
        KeyCard stageKeyCard,
        GameObject rockPrefab,
        GameObject warningPrefab,
        GameObject zapUrpPrefab,
        bool startActive)
    {
        // 三關各自有不同的無縫貼齊配置（皆保持兩塊並排、寬 6.0m、前後 0 縫隙）：
        // Variant 0 (Lv1 教學關)：落石A(-11～-5) → 4×2 漏電區(-5～+5.4) → 緩衝區(+5.4～+11) → 鑰匙卡(+11～+14.2)
        // Variant 1 (Lv2 進階關)：2並排(-11～-8.4) → 落石A(-8.4～-2.4) → 2×2(-2.4～+2.8) → 落石B(+2.8～+8.8) → 鑰匙卡(+8.8～+11.6) → 2並排(+11.6～+14.2)
        // Variant 2 (Lv3 挑戰關)：2×2(-11～-5.8) → 落石A(-5.8～-0.8) → 落石B(-0.8～+4.2) → 鑰匙卡(+4.2～+9.0) → 2×2衝刺(+9.0～+14.2)
        float[] flushRowZs;
        float rockAZ, rockALen, rockBZ, rockBLen, cardMinZ, cardMaxZ;

        if (layoutVariant == 0)
        {
            // Lv1 教學關：落石區嚴格避開漏電地板（-5.0～+5.4）
            flushRowZs = new[] { -3.70f, -1.10f, 1.50f, 4.10f };
            rockAZ = -8.10f; rockALen = 5.80f; // -11.00 ～ -5.20
            rockBZ = 8.30f;  rockBLen = 5.40f; // +5.60 ～ +11.00（Lv1 關閉）
            cardMinZ = 11.4f; cardMaxZ = 13.8f;
        }
        else if (layoutVariant == 2)
        {
            // Lv3 挑戰關：落石區嚴格夾在前後兩組 2x2 漏電地板（-11～-5.8、+9.0～+14.2）之間，絕不在漏電地板上方掉落
            flushRowZs = new[] { -9.70f, -7.10f, 10.30f, 12.90f };
            rockAZ = -3.25f; rockALen = 4.70f; // -5.60 ～ -0.90
            rockBZ = 1.65f;  rockBLen = 4.70f; // -0.70 ～ +4.00
            cardMinZ = 5.0f; cardMaxZ = 8.2f;
        }
        else
        {
            // Lv2 進階關：落石區嚴格夾在各組漏電地板之間，絕不在漏電地板上方掉落
            flushRowZs = new[] { -9.70f, -1.10f, 1.50f, 12.90f };
            rockAZ = -5.40f; rockALen = 5.60f; // -8.20 ～ -2.60
            rockBZ = 5.80f;  rockBLen = 5.60f; // +3.00 ～ +8.60
            cardMinZ = 9.3f; cardMaxZ = 11.1f;
        }

        var stageGo = new GameObject(stageName, typeof(StageHazardController));
        stageGo.transform.SetParent(parent, false);
        var ctrl = stageGo.GetComponent<StageHazardController>();
        ctrl.levelConfig = config;
        ctrl.rockPrefab = rockPrefab;
        ctrl.warningPrefab = warningPrefab;
        ctrl.dropHeight = 9.0f;
        ctrl.corridorCenterX = centerX;
        ctrl.electricFloorY = 0.11f;
        // 保持 8 塊地板整齊並排、無縫貼齊；開局由難度參數隨機抽取 4/6/8 塊通電
        ctrl.randomizeElectricPositions = false;
        ctrl.blinkWhenConfigZero = 2.2f;
        ctrl.stageKeyCard = stageKeyCard;
        ctrl.keyCardMinZ = cardMinZ + zOffset;
        ctrl.keyCardMaxZ = cardMaxZ + zOffset;
        ctrl.keyCardHalfWidth = 2.1f;
        ctrl.keyCardHeightY = 1.0f;
        ctrl.randomizeKeyCardPosition = true;
        ctrl.rockSpawningActive = startActive;

        // 依關卡設定三段遞增難度（不動組員 Config 原檔，純由 StageHazardController 覆寫調校）
        if (layoutVariant == 0)
        {
            // Lv1 教學關：有威脅但好上手
            ctrl.rockIntervalOverride = 2.0f;
            ctrl.rocksPerWave = 1;
            ctrl.warningSeconds = 0.85f;
            ctrl.fallGravityScale = 1.35f;
            ctrl.initialRockDownSpeed = 5.5f;
            ctrl.aimAtPlayerChance = 0.45f;
            ctrl.leadPredictionSeconds = 0.50f;
            ctrl.activeElectricCountOverride = 4;
            ctrl.blinkIntervalOverride = 2.2f;
            ctrl.rowWaveBlink = false;
        }
        else if (layoutVariant == 1)
        {
            // Lv2 進階關：雙區 1.35s 預判高速落石 + 6 塊整排波浪閃電（1.5s）
            ctrl.rockIntervalOverride = 1.35f;
            ctrl.rocksPerWave = 1;
            ctrl.warningSeconds = 0.65f;
            ctrl.fallGravityScale = 1.85f;
            ctrl.initialRockDownSpeed = 9.0f;
            ctrl.aimAtPlayerChance = 0.65f;
            ctrl.leadPredictionSeconds = 0.55f;
            ctrl.activeElectricCountOverride = 6;
            ctrl.blinkIntervalOverride = 1.5f;
            ctrl.rowWaveBlink = true;
        }
        else
        {
            // Lv3 挑戰關（微調至刺激但公平可過）：雙區 1.25s 高速隕石 + 8 塊全開 1.35s 整排波浪閃電
            ctrl.rockIntervalOverride = 1.25f;
            ctrl.rocksPerWave = 1;
            ctrl.burstStaggerSeconds = 0.40f;
            ctrl.warningSeconds = 0.62f;
            ctrl.fallGravityScale = 2.0f;
            ctrl.initialRockDownSpeed = 10.5f;
            ctrl.aimAtPlayerChance = 0.65f;
            ctrl.leadPredictionSeconds = 0.50f;
            ctrl.activeElectricCountOverride = 8;
            ctrl.blinkIntervalOverride = 1.35f;
            ctrl.rowWaveBlink = true;
        }

        // 落石區 A（寬度 3.2m，讓直徑 3.5m 的巨石與 3.4m 紅圈完全落在寬 6.9m 走廊內不穿牆）
        var zoneAGo = new GameObject("RockZoneA", typeof(BoxCollider));
        zoneAGo.transform.SetParent(stageGo.transform, false);
        zoneAGo.transform.position = new Vector3(centerX, 0.5f, rockAZ + zOffset);
        var boxA = zoneAGo.GetComponent<BoxCollider>();
        boxA.isTrigger = true;
        boxA.size = new Vector3(3.2f, 0.4f, rockALen);
        ctrl.rockZoneA = boxA;

        // 落石區 B
        var zoneBGo = new GameObject("RockZoneB", typeof(BoxCollider));
        zoneBGo.transform.SetParent(stageGo.transform, false);
        zoneBGo.transform.position = new Vector3(centerX, 0.5f, rockBZ + zOffset);
        var boxB = zoneBGo.GetComponent<BoxCollider>();
        boxB.isTrigger = true;
        boxB.size = new Vector3(3.2f, 0.4f, rockBLen);
        ctrl.rockZoneB = boxB;

        // 掛上 Vefects 漏電地板 3D 電流音效（只在該關啟動且靠近 9.5m 內才聽得到，極柔和音量）
        ctrl.electricZapClips = LoadElectricZapClips();
        ctrl.electricZapVolume = 0.045f;
        ctrl.electricHearDistance = 9.5f;

        // 8 塊漏電地板（複用鄭基廷的 ElectricFloorSet.prefab，停用內建單關 Manager 改由 StageHazardController 控制）
        GameObject electricSetGo = InstantiateRequiredPrefab(ElectricFloorSetPrefabPath, scene);
        electricSetGo.name = stageName + "_ElectricFloors";
        electricSetGo.transform.SetParent(stageGo.transform, false);
        electricSetGo.transform.SetPositionAndRotation(new Vector3(centerX, 0f, zOffset), Quaternion.identity);

        var builtinMgr = electricSetGo.GetComponentInChildren<ElectricFloorManager>(true);
        if (builtinMgr != null)
        {
            builtinMgr.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(builtinMgr);
        }

        var zapRoot = new GameObject(stageName + "_ElectricZaps");
        zapRoot.transform.SetParent(stageGo.transform, false);

        ElectricFloor[] tiles = electricSetGo.GetComponentsInChildren<ElectricFloor>(true);
        Transform[] zapTransforms = new Transform[tiles.Length];

        for (int i = 0; i < tiles.Length; i++)
        {
            int row = i / 2;
            int col = i % 2;
            float z = (row < flushRowZs.Length ? flushRowZs[row] : flushRowZs[flushRowZs.Length - 1]) + zOffset;
            float xOffset = col == 0 ? -1.50f : 1.50f;
            Vector3 tilePos = new Vector3(centerX + xOffset, 0.11f, z);

            Transform tf = tiles[i].transform;
            tf.position = tilePos;
            tf.rotation = Quaternion.identity;
            tf.localScale = new Vector3(3.0f, 0.1f, 2.6f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(tf);

            if (zapUrpPrefab != null)
            {
                Transform oldSpark = tf.Find("ElectricSpark");
                if (oldSpark != null)
                {
                    oldSpark.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(oldSpark.gameObject);
                }

                var zapInst = (GameObject)PrefabUtility.InstantiatePrefab(zapUrpPrefab, scene);
                zapInst.name = $"ElectricZap_{i + 1}";
                zapInst.transform.SetParent(zapRoot.transform, false);
                zapInst.transform.SetPositionAndRotation(tilePos + new Vector3(0f, 0.05f, 0f), Quaternion.identity);
                zapInst.transform.localScale = Vector3.one;
                zapTransforms[i] = zapInst.transform;

                var zapPs = zapInst.GetComponent<ParticleSystem>();
                if (zapPs != null)
                {
                    var tileSo = new SerializedObject(tiles[i]);
                    tileSo.FindProperty("sparks").objectReferenceValue = zapPs;
                    tileSo.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(tiles[i]);
                }
            }
        }

        ctrl.electricTiles = tiles;
        ctrl.electricZapTransforms = zapTransforms;
        return ctrl;
    }

    static DoorTrigger CreateDoorTrigger(Scene scene, string name, Vector3 pos, GameObject doorObject, float completeDelay)
    {
        GameObject go = InstantiateRequiredPrefab(DoorTriggerPrefabPath, scene);
        go.name = name;
        go.transform.SetPositionAndRotation(pos, Quaternion.identity);

        var col = go.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = true;
            col.size = new Vector3(7.0f, 3.6f, 1.6f);
            col.center = new Vector3(0f, 1.8f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(col);
        }

        var trigger = go.GetComponent<DoorTrigger>();
        trigger.notifyGameManager = false; // 連續走廊模式：不重載場景，由 CorridorStageController 控制
        trigger.showDebugMessage = false;
        trigger.levelCompleteDelay = completeDelay;

        if (doorObject != null)
        {
            // 為 Sci Fi Gates 掛載雙向滑開門動畫（保留金屬門框，左右門板平滑滑開）
            var doorAnim = doorObject.GetComponent<CorridorDoorAnimator>();
            if (doorAnim == null)
                doorAnim = doorObject.AddComponent<CorridorDoorAnimator>();
            doorAnim.doorLeft = doorObject.transform.Find("Door_Left");
            doorAnim.doorRight = doorObject.transform.Find("Door_Right");
            doorAnim.slideLocalDistance = 1.15f;
            doorAnim.openDuration = 1.1f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(doorAnim);

            trigger.fallbackDoorObject = null;
            UnityEventTools.AddPersistentListener(trigger.onDoorOpened, doorAnim.OpenDoor);
        }
        else
        {
            trigger.fallbackDoorObject = null;
        }

        PrefabUtility.RecordPrefabInstancePropertyModifications(trigger);
        return trigger;
    }

    static Transform CreateMarker(Transform parent, string name, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        return go.transform;
    }

    static void CreateWarningLight(Transform parent, string name, Vector3 worldPos, float speed, float maxIntensity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.red;
        light.intensity = 5f;
        light.range = 30f;
        go.AddComponent<UniversalAdditionalLightData>();
        var wl = go.AddComponent<WarningLight>();
        wl.speed = speed;
        wl.maxIntensity = maxIntensity;
    }

    // -------------------------------------------------------------------------
    // 00_MainMenu：主選單 Canvas UI
    // -------------------------------------------------------------------------
    static void BuildMainMenuCanvas(Scene scene, TMP_FontAsset font, Transform menuCamera)
    {
        var canvasGo = new GameObject("MainMenuCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasGo, scene);

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var flowBridge = canvasGo.AddComponent<GameFlowBridge>();
        var menuUI = canvasGo.AddComponent<MainMenuUI>();
        menuUI.menuCamera = menuCamera;
        menuUI.swayAngleX = 0.9f;
        menuUI.swayAngleY = 1.8f;
        menuUI.swaySpeed = 0.42f;

        // 左側深暖暗色半透明主控面板（昏黃緊急燈風格，移除藍色調，讓背景昏黃走廊透出來）
        var leftPanel = CreatePanel(canvasGo.transform, "MenuPanel",
            new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.92f),
            new Color(0.045f, 0.036f, 0.022f, 0.72f));

        CreatePanel(leftPanel.transform, "AccentStripe",
            new Vector2(0f, 0f), new Vector2(0.012f, 1f),
            new Color(0.95f, 0.64f, 0.18f, 0.95f));

        var tagText = CreateText(leftPanel.transform, "StationTag",
            "軌道研究站「曙光號」 // 2150 緊急斷電協議", font, 22, TextAlignmentOptions.MidlineLeft);
        tagText.color = new Color(0.96f, 0.75f, 0.36f, 0.95f);
        SetAnchors(tagText.rectTransform, new Vector2(0.08f, 0.84f), new Vector2(0.94f, 0.92f));

        var titleText = CreateText(leftPanel.transform, "GameTitle",
            "斷電太空站\nESCAPE", font, 72, TextAlignmentOptions.MidlineLeft);
        titleText.color = new Color(0.98f, 0.94f, 0.86f, 1f);
        titleText.fontStyle = FontStyles.Bold;
        titleText.lineSpacing = -10f;
        SetAnchors(titleText.rectTransform, new Vector2(0.08f, 0.58f), new Vector2(0.94f, 0.84f));

        CreatePanel(leftPanel.transform, "Divider",
            new Vector2(0.08f, 0.555f), new Vector2(0.55f, 0.562f),
            new Color(0.92f, 0.60f, 0.16f, 0.85f));

        var subtitleText = CreateText(leftPanel.transform, "Subtitle",
            "研究站遭隕石擊中全面斷電。\n閃過落石與漏電地板，撿起鑰匙卡打開三道艙門，抵達逃生艙！",
            font, 26, TextAlignmentOptions.TopLeft);
        subtitleText.color = new Color(0.86f, 0.80f, 0.70f, 0.95f);
        SetAnchors(subtitleText.rectTransform, new Vector2(0.08f, 0.40f), new Vector2(0.92f, 0.54f));

        Button startBtn = CreateButton(leftPanel.transform, "StartGameButton", "開始遊戲", font,
            new Vector2(0.08f, 0.27f), new Vector2(0.78f, 0.365f), new Color(0.76f, 0.45f, 0.10f, 0.96f));
        UnityEventTools.AddPersistentListener(startBtn.onClick, flowBridge.OnClickStartNewGame);

        Button controlsBtn = CreateButton(leftPanel.transform, "ControlsButton", "操作與規則說明", font,
            new Vector2(0.08f, 0.16f), new Vector2(0.78f, 0.245f), new Color(0.24f, 0.19f, 0.13f, 0.94f));
        UnityEventTools.AddPersistentListener(controlsBtn.onClick, menuUI.ToggleControlsPanel);

        Button quitBtn = CreateButton(leftPanel.transform, "QuitGameButton", "離開遊戲", font,
            new Vector2(0.08f, 0.055f), new Vector2(0.78f, 0.135f), new Color(0.36f, 0.13f, 0.11f, 0.92f));
        UnityEventTools.AddPersistentListener(quitBtn.onClick, flowBridge.OnClickQuitGame);

        var creditText = CreateText(canvasGo.transform, "CreditLabel",
            "Unity3D 虛擬實境應用｜G13 斷電太空站 Escape", font, 20, TextAlignmentOptions.MidlineRight);
        creditText.color = new Color(0.78f, 0.70f, 0.56f, 0.85f);
        SetAnchors(creditText.rectTransform, new Vector2(0.55f, 0.02f), new Vector2(0.97f, 0.07f));

        // 操作說明覆蓋面板（預設關閉，統一昏黃暖暗色系）
        var controlsOverlay = CreatePanel(canvasGo.transform, "ControlsPanel",
            new Vector2(0.50f, 0.14f), new Vector2(0.95f, 0.86f),
            new Color(0.05f, 0.04f, 0.026f, 0.94f));

        CreatePanel(controlsOverlay.transform, "ControlsHeaderBar",
            new Vector2(0f, 0.88f), new Vector2(1f, 1f),
            new Color(0.26f, 0.17f, 0.07f, 0.95f));

        var controlsTitle = CreateText(controlsOverlay.transform, "ControlsTitle",
            "操作與逃生規則", font, 38, TextAlignmentOptions.MidlineLeft);
        controlsTitle.color = new Color(0.98f, 0.76f, 0.36f, 1f);
        controlsTitle.fontStyle = FontStyles.Bold;
        SetAnchors(controlsTitle.rectTransform, new Vector2(0.06f, 0.88f), new Vector2(0.94f, 1f));

        var controlsBody = CreateText(controlsOverlay.transform, "ControlsBody",
            "【鍵盤滑鼠】\n" +
            "  • WASD / 方向鍵：移動<pos=45%>• 滑鼠：轉動視角（Esc 放開游標）\n" +
            "  • 空白鍵：跳躍<pos=45%>• 左 Shift：奔跑\n" +
            "【PS4 手把】\n" +
            "  • 左搖桿 / 十字鍵：移動<pos=45%>• 右搖桿：轉動視角\n" +
            "  • ╳ 鍵：跳躍<pos=45%>• L1 或按下左搖桿：奔跑\n" +
            "【Cardboard VR】\n" +
            "  • 轉頭看；按住螢幕或推左搖桿，往看的方向走\n" +
            "  • 右搖桿左右推：轉向 30 度<pos=45%>• OPTIONS：重新置中\n" +
            "【逃生規則】\n" +
            "  • 共有 3 顆心，被落石或通電地板打中扣 1 顆心（含 1 秒保護）\n" +
            "  • 3 顆心歸零會回到目前關卡起點重來\n" +
            "  • 依序撿起每區發光的青色鑰匙卡，連續打開三道艙門進入逃生艙",
            font, 25, TextAlignmentOptions.TopLeft);
        controlsBody.color = new Color(0.94f, 0.90f, 0.82f, 1f);
        controlsBody.lineSpacing = 10f;
        // 內容較多（含 PS4 手把與 Cardboard），放不下時自動縮小字級
        controlsBody.enableAutoSizing = true;
        controlsBody.fontSizeMin = 18f;
        controlsBody.fontSizeMax = 25f;
        SetAnchors(controlsBody.rectTransform, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.84f));

        Button closeControlsBtn = CreateButton(controlsOverlay.transform, "CloseControlsButton", "關閉說明", font,
            new Vector2(0.30f, 0.045f), new Vector2(0.70f, 0.14f), new Color(0.68f, 0.40f, 0.10f, 1f));
        UnityEventTools.AddPersistentListener(closeControlsBtn.onClick, menuUI.CloseControlsPanel);

        controlsOverlay.SetActive(false);
        menuUI.controlsPanel = controlsOverlay;

        SetLayerRecursive(canvasGo, UiLayer);
    }

    // -------------------------------------------------------------------------
    // 01_Game HUD（3 顆心 + 受傷閃紅 + 結算畫面）
    // -------------------------------------------------------------------------
    static GameObject BuildGameHudAndWireEvents(
        Scene scene,
        TMP_FontAsset font,
        PlayerHealth playerHealth,
        LevelManager levelManager,
        EchoPresenter echoPresenter)
    {
        var hudRoot = new GameObject("GameHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(hudRoot, scene);

        var canvas = hudRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        var scaler = hudRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var hudUI = hudRoot.AddComponent<GameHudUI>();
        var flowBridge = hudRoot.AddComponent<GameFlowBridge>();

        var flashGo = new GameObject("DamageFlash", typeof(RectTransform), typeof(Image));
        flashGo.transform.SetParent(hudRoot.transform, false);
        SetAnchors(flashGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        var flashImg = flashGo.GetComponent<Image>();
        flashImg.color = new Color(0.95f, 0.08f, 0.08f, 0f);
        flashImg.raycastTarget = false;
        hudUI.damageFlashImage = flashImg;

        var heartsPanel = CreatePanel(hudRoot.transform, "HeartsPanel",
            new Vector2(0.76f, 0.88f), new Vector2(0.96f, 0.97f),
            new Color(0.015f, 0.04f, 0.065f, 0.88f));

        var hpLabel = CreateText(heartsPanel.transform, "HeartCountText", "HP 3/3", font, 34, TextAlignmentOptions.MidlineLeft);
        SetAnchors(hpLabel.rectTransform, new Vector2(0.06f, 0.1f), new Vector2(0.46f, 0.9f));
        hpLabel.color = new Color(0.95f, 0.96f, 1f, 1f);
        hudUI.heartCountText = hpLabel;

        hudUI.heartIcons = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var iconGo = new GameObject($"Heart_{i + 1}", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(heartsPanel.transform, false);
            float minX = 0.50f + i * 0.155f;
            SetAnchors(iconGo.GetComponent<RectTransform>(), new Vector2(minX, 0.24f), new Vector2(minX + 0.125f, 0.76f));

            var iconImg = iconGo.GetComponent<Image>();
            iconImg.color = hudUI.fullHeartColor;
            iconImg.raycastTarget = false;
            hudUI.heartIcons[i] = iconImg;
        }

        var resultPanel = CreatePanel(hudRoot.transform, "ResultPanel",
            Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.08f, 0.88f));

        var card = CreatePanel(resultPanel.transform, "ResultCard",
            new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f),
            new Color(0.06f, 0.12f, 0.18f, 0.96f));

        var titleText = CreateText(card.transform, "Title", "逃脫成功！", font, 56, TextAlignmentOptions.Center);
        titleText.color = new Color(0.45f, 1f, 0.95f, 1f);
        SetAnchors(titleText.rectTransform, new Vector2(0.08f, 0.64f), new Vector2(0.92f, 0.88f));

        var descText = CreateText(card.transform, "Subtitle", "恭喜你打開三道艙門，順利抵達逃生艙。", font, 30, TextAlignmentOptions.Center);
        descText.color = Color.white;
        SetAnchors(descText.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.60f));

        Button replayBtn = CreateButton(card.transform, "ReplayButton", "再玩一次", font,
            new Vector2(0.12f, 0.14f), new Vector2(0.46f, 0.32f), new Color(0.12f, 0.56f, 0.72f, 1f));
        UnityEventTools.AddPersistentListener(replayBtn.onClick, flowBridge.OnClickStartNewGame);

        Button menuBtn = CreateButton(card.transform, "MainMenuButton", "回到主選單", font,
            new Vector2(0.54f, 0.14f), new Vector2(0.88f, 0.32f), new Color(0.26f, 0.32f, 0.40f, 1f));
        UnityEventTools.AddPersistentListener(menuBtn.onClick, flowBridge.OnClickReturnToMainMenu);

        resultPanel.SetActive(false);

        SetLayerRecursive(hudRoot, UiLayer);

        if (playerHealth != null)
        {
            UnityEventTools.AddPersistentListener(playerHealth.onHealthChanged, hudUI.UpdateHearts);
            UnityEventTools.AddPersistentListener(playerHealth.onDamaged, hudUI.TriggerDamageFlash);
            PrefabUtility.RecordPrefabInstancePropertyModifications(playerHealth);
        }

        if (levelManager != null)
        {
            var so = new SerializedObject(levelManager);
            if (echoPresenter != null && echoPresenter.levelText != null)
                so.FindProperty("levelIndicatorText").objectReferenceValue = echoPresenter.levelText;
            so.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(levelManager);
        }

        return resultPanel;
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------
    static GameObject InstantiateRequiredPrefab(string assetPath, Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (prefab == null)
            throw new Exception("[MainGameAssembler] 找不到必要 Prefab：" + assetPath);
        return (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
    }

    static void CreateEchoZone(Transform parent, string name, Vector3 worldPos, EchoPresenter presenter, EchoHintZone.Hint hint)
    {
        var go = new GameObject(name, typeof(BoxCollider), typeof(EchoHintZone));
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;

        var box = go.GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(7.5f, 3.6f, 1.2f);

        var zone = go.GetComponent<EchoHintZone>();
        zone.presenter = presenter;
        zone.hint = hint;
    }

    static TMP_FontAsset LoadChineseFont()
    {
        EnsureFolder(FontsDir);

        // 預先烘焙陳永威所有 UI 畫面用到的中英文與符號，避免靜態字型缺字變框框，也不動到張智瑜的 EchoChineseSDF
        const string PreloadUiCharacters =
            "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            " !?.,:;/-+=()[]•　「」【】｜（），。：！" +
            "軌道研究站曙光號緊急斷電協議太空站遭隕石擊中全面閃過落石與漏電地板撿起鑰匙卡打開三道艙門抵達逃生艙" +
            "開始遊戲操作規則說明離開虛擬實境應用鍵盤滑鼠方向鍵移動轉動視角放開游標空白跳躍左奔跑手把支援按住螢幕往前走" +
            "共有顆心被通打中扣含秒保護歸零會回到目前關卡起點重來依序每區發光的青色連續進入關閉逃脫成功恭喜你順利再玩一次主選單" +
            "測試場前方閃爍砸踩" +
            "╳、下先十右字察度或推搖新桿看確線置觀認路頭；";

        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MainUiFontPath);
        if (existing != null && existing.atlasPopulationMode == AtlasPopulationMode.Dynamic && existing.sourceFontFile != null)
        {
            existing.TryAddCharacters(PreloadUiCharacters);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceChineseFontPath);
        if (sourceFont != null)
        {
            if (existing != null)
                AssetDatabase.DeleteAsset(MainUiFontPath);

            var created = TMP_FontAsset.CreateFontAsset(
                sourceFont, 44, 5, GlyphRenderMode.SDFAA, 2048, 2048,
                AtlasPopulationMode.Dynamic, true);
            created.name = "MainUIChineseSDF";

            AssetDatabase.CreateAsset(created, MainUiFontPath);
            if (created.atlasTexture != null)
            {
                created.atlasTexture.name = "MainUIChineseSDF Atlas";
                AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
            }
            if (created.material != null)
            {
                created.material.name = "MainUIChineseSDF Material";
                AssetDatabase.AddObjectToAsset(created.material, created);
            }

            created.TryAddCharacters(PreloadUiCharacters);
            EditorUtility.SetDirty(created);
            AssetDatabase.SaveAssets();
            Debug.Log("[MainGameAssembler] 已建立獨立動態中文字型：" + MainUiFontPath);
            return created;
        }

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(EchoFontPath);
    }

    static Material[] GetCorridorTunnelMaterials(Transform referenceTunnel)
    {
        if (referenceTunnel != null)
        {
            var mr = referenceTunnel.GetComponentInChildren<MeshRenderer>();
            if (mr != null && mr.sharedMaterials != null && mr.sharedMaterials.Length > 0)
                return mr.sharedMaterials;
        }

        string p0 = AssetDatabase.GUIDToAssetPath(TunnelMatGuid0);
        string p1 = AssetDatabase.GUIDToAssetPath(TunnelMatGuid1);
        Material m0 = !string.IsNullOrEmpty(p0) ? AssetDatabase.LoadAssetAtPath<Material>(p0) : null;
        Material m1 = !string.IsNullOrEmpty(p1) ? AssetDatabase.LoadAssetAtPath<Material>(p1) : m0;
        if (m0 != null) return new[] { m0, m1, m1 };
        return null;
    }

    static void ApplyTunnelMaterialsAndFixLights(GameObject tunnelInstance, Material[] urpMaterials)
    {
        RemoveMissingScriptsRecursive(tunnelInstance);

        if (urpMaterials != null)
        {
            var mr = tunnelInstance.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterials = urpMaterials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(mr);
            }
        }

        foreach (Light light in tunnelInstance.GetComponentsInChildren<Light>(true))
        {
            light.range = 30f;
            if (light.GetComponent<UniversalAdditionalLightData>() == null)
                light.gameObject.AddComponent<UniversalAdditionalLightData>();
        }
    }

    static Material GetOrCreateBulkheadMaterial()
    {
        EnsureFolder(MaterialsDir);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(BulkheadMatPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader) { name = "Airlock_Bulkhead_Mat" };
        mat.SetColor("_BaseColor", new Color(0.11f, 0.14f, 0.19f, 1f));
        mat.SetFloat("_Metallic", 0.65f);
        mat.SetFloat("_Smoothness", 0.45f);
        AssetDatabase.CreateAsset(mat, BulkheadMatPath);
        return mat;
    }

    static Material GetOrCreateCyanGlowMaterial()
    {
        EnsureFolder(MaterialsDir);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(CyanGlowMatPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader) { name = "Airlock_CyanGlow_Mat" };
        Color glow = new Color(0.15f, 0.92f, 0.96f, 1f);
        mat.SetColor("_BaseColor", glow);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", glow * 2.2f);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat, CyanGlowMatPath);
        return mat;
    }

    // -------------------------------------------------------------------------
    // 風格化落石 Prefab（Free Pack - Rocks Stylized）與 URP Zap 閃電特效 Prefab
    // -------------------------------------------------------------------------
    static GameObject GetOrCreateStylizedFallingRockPrefab()
    {
        EnsureFolder(EnvPrefabsDir);

        var rockMeshes = new List<Mesh>();
        for (int i = 1; i <= 11; i++)
        {
            string p = $"{StylizedRocksPrefabsDir}/SM_Rocks_{i:00}.prefab";
            var rockAsset = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (rockAsset == null) continue;
            var mf = rockAsset.GetComponentInChildren<MeshFilter>(true);
            if (mf != null && mf.sharedMesh != null)
                rockMeshes.Add(mf.sharedMesh);
        }

        if (rockMeshes.Count == 0)
        {
            Debug.LogWarning("[MainGameAssembler] 找不到 PolyOne Rocks Stylized 模型，改回預設落石。");
            return null;
        }

        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>(StylizedRocksMaterialPath);

        var root = new GameObject("StylizedFallingRock");
        var rb = root.AddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // IsTrigger 球形碰撞體（半徑 1.55m，嚴格收在 3.4m 紅圈內）：不會被屋頂卡住，砸過走廊直接穿越地板往下掉！
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.55f;

        GetOrCreateRockAudioClips(out AudioClip whooshClip, out AudioClip smashClip);
        var rockBehaviour = root.AddComponent<StylizedFallingRockBehaviour>();
        rockBehaviour.damage = 1;
        rockBehaviour.groundY = 0.12f;
        rockBehaviour.destroyBelowY = -7.0f;
        rockBehaviour.damageRadius = 1.55f;
        rockBehaviour.fallWhooshClip = whooshClip;
        rockBehaviour.groundImpactClip = smashClip;
        rockBehaviour.whooshVolume = 0.06f;
        rockBehaviour.impactVolume = 0.10f;

        var visualGo = new GameObject("Visual");
        visualGo.transform.SetParent(root.transform, false);
        var visualMf = visualGo.AddComponent<MeshFilter>();
        visualMf.sharedMesh = rockMeshes[0];
        var visualMr = visualGo.AddComponent<MeshRenderer>();
        if (rockMat != null) visualMr.sharedMaterial = rockMat;
        // 視覺巨石直徑 3.3m～3.9m（跟 3.4m 紅圈一樣大甚至略大，極具壓迫感！）
        StylizedRockVisual.ApplyNormalizedTransform(visualGo.transform, rockMeshes[0], 3.55f);

        var variant = root.AddComponent<StylizedRockVisual>();
        variant.targetMeshFilter = visualMf;
        variant.rockMeshes = rockMeshes.ToArray();
        variant.minDiameter = 3.30f;
        variant.maxDiameter = 3.90f;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, StylizedFallingRockPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MainGameAssembler] 已更新巨型穿透地板落石 Prefab（IsTrigger=true, 3.3~3.9m, 含 {rockMeshes.Count} 種岩石與音效）：{StylizedFallingRockPrefabPath}");
        return savedPrefab;
    }

    static AudioClip[] LoadElectricZapClips()
    {
        var list = new List<AudioClip>();
        foreach (string p in ZapSfxPaths)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(p);
            if (clip != null) list.Add(clip);
        }
        return list.ToArray();
    }

    static void GetOrCreateRockAudioClips(out AudioClip whooshClip, out AudioClip smashClip)
    {
        EnsureFolder(ArtAudioDir);

        whooshClip = AssetDatabase.LoadAssetAtPath<AudioClip>(RockFallWhooshPath);
        if (whooshClip == null)
        {
            WriteProceduralWav(RockFallWhooshPath, GenerateRockWhooshSamples(44100, 0.75f), 44100);
            AssetDatabase.ImportAsset(RockFallWhooshPath, ImportAssetOptions.ForceSynchronousImport);
            whooshClip = AssetDatabase.LoadAssetAtPath<AudioClip>(RockFallWhooshPath);
        }

        smashClip = AssetDatabase.LoadAssetAtPath<AudioClip>(RockGroundSmashPath);
        if (smashClip == null)
        {
            WriteProceduralWav(RockGroundSmashPath, GenerateRockSmashSamples(44100, 0.95f), 44100);
            AssetDatabase.ImportAsset(RockGroundSmashPath, ImportAssetOptions.ForceSynchronousImport);
            smashClip = AssetDatabase.LoadAssetAtPath<AudioClip>(RockGroundSmashPath);
        }
    }

    static float[] GenerateRockWhooshSamples(int sampleRate, float seconds)
    {
        int n = Mathf.RoundToInt(sampleRate * seconds);
        float[] samples = new float[n];
        var rng = new System.Random(1301);
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float env = Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.45f, 1.0f, t);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            // 低通濾波由高往低掃頻，營造巨石破空墜落呼嘯聲
            float alpha = Mathf.Lerp(0.18f, 0.04f, t);
            lp += alpha * (white - lp);
            float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 55f, t) * (i / (float)sampleRate)) * 0.22f;
            samples[i] = Mathf.Clamp((lp * 1.9f + sub) * env * 0.75f, -0.98f, 0.98f);
        }
        return samples;
    }

    static float[] GenerateRockSmashSamples(int sampleRate, float seconds)
    {
        int n = Mathf.RoundToInt(sampleRate * seconds);
        float[] samples = new float[n];
        var rng = new System.Random(1302);
        float lp1 = 0f;
        float lp2 = 0f;
        float phase = 0f;

        for (int i = 0; i < n; i++)
        {
            float sec = i / (float)sampleRate;
            float t = (float)i / n;

            // 1. 深沉低頻砸地重擊（95Hz 快速下墜至 36Hz）
            float freq = Mathf.Lerp(95f, 36f, Mathf.Pow(t, 0.45f));
            phase += 2f * Mathf.PI * freq / sampleRate;
            float thumpEnv = Mathf.Exp(-sec * 6.5f);
            float thump = Mathf.Sin(phase) * thumpEnv * 0.85f;

            // 2. 岩石碎裂與金屬地板轟鳴雜訊
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp1 += 0.25f * (white - lp1);
            lp2 += 0.06f * (white - lp2);
            float crunchEnv = Mathf.Exp(-sec * 5.2f);
            float rumbleEnv = Mathf.Exp(-sec * 2.8f);

            // 前 12ms 瞬間衝擊感
            float attack = Mathf.Clamp01(sec / 0.008f);
            float val = (thump + lp1 * crunchEnv * 0.65f + lp2 * rumbleEnv * 0.75f) * attack;
            samples[i] = Mathf.Clamp(val * 0.92f, -0.98f, 0.98f);
        }
        return samples;
    }

    static void WriteProceduralWav(string assetPath, float[] samples, int sampleRate)
    {
        string fullPath = System.IO.Path.GetFullPath(assetPath);
        string dir = System.IO.Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
            System.IO.Directory.CreateDirectory(dir);

        int dataSize = samples.Length * 2;
        using (var fs = new System.IO.FileStream(fullPath, System.IO.FileMode.Create, System.IO.FileAccess.Write))
        using (var bw = new System.IO.BinaryWriter(fs))
        {
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);  // PCM
            bw.Write((short)1);  // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);
            for (int i = 0; i < samples.Length; i++)
                bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
        }
    }

    static GameObject GetOrCreateLargeWarningCirclePrefab()
    {
        EnsureFolder(EnvPrefabsDir);

        var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WarningCirclePrefabPath);
        if (srcPrefab == null) return null;

        var clone = (GameObject)UnityEngine.Object.Instantiate(srcPrefab);
        clone.name = "LargeWarningCircle";
        Transform spriteChild = clone.transform.Find("Sprite");
        if (spriteChild != null)
            spriteChild.localScale = Vector3.one * 3.4f; // 原 2.0 → 放大為 3.4m 清楚大紅圈
        else
            clone.transform.localScale = Vector3.one * 1.7f;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(clone, LargeWarningCirclePrefabPath);
        UnityEngine.Object.DestroyImmediate(clone);
        Debug.Log("[MainGameAssembler] 已建立放大版紅圈預警 Prefab：" + LargeWarningCirclePrefabPath);
        return savedPrefab;
    }

    static GameObject GetOrCreateElectricZapUrpPrefab()
    {
        EnsureFolder(EnvPrefabsDir);
        EnsureFolder(MaterialsDir);

        Texture2D lightningTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ZapLightningTexPath);
        Texture2D flareTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ZapFlareTexPath);
        if (lightningTex == null)
        {
            Debug.LogWarning("[MainGameAssembler] 找不到 Vefects Zap 貼圖，維持原版電火花。");
            return null;
        }

        // 從原版 VFX_Zap_02_Blue 讀取閃電貼圖的 Flipbook 格數（若無則預設 4x4）
        int tilesX = 4;
        int tilesY = 4;
        var srcPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ZapVfxSourcePrefabPath);
        if (srcPrefab != null)
        {
            foreach (ParticleSystem ps in srcPrefab.GetComponentsInChildren<ParticleSystem>(true))
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                string matName = (r != null && r.sharedMaterial != null) ? r.sharedMaterial.name.ToLowerInvariant() : "";
                if (ps.textureSheetAnimation.enabled && (matName.Contains("lightning") || matName.Contains("zap")))
                {
                    tilesX = Mathf.Max(1, ps.textureSheetAnimation.numTilesX);
                    tilesY = Mathf.Max(1, ps.textureSheetAnimation.numTilesY);
                    break;
                }
            }
        }

        Material urpZapLightningMat = GetOrCreateUrpAdditiveParticleMat(
            MaterialsDir + "/Zap_URP_Lightning_Mat.mat", lightningTex, new Color(0.30f, 1.45f, 2.35f, 1f));
        Material urpZapFlareMat = GetOrCreateUrpAdditiveParticleMat(
            MaterialsDir + "/Zap_URP_Flare_Mat.mat", flareTex, new Color(0.25f, 1.25f, 2.20f, 1f));

        // 建置「貼地、低矮、多分岔」的 URP Zap 漏電特效（電流集中在地面 0.05m～0.35m，不衝太高）
        var root = new GameObject("ElectricZapURP");
        var rootPs = root.AddComponent<ParticleSystem>();
        var rootMain = rootPs.main;
        rootMain.loop = true;
        rootMain.playOnAwake = false;
        rootMain.duration = 1.0f;
        var rootEm = rootPs.emission;
        rootEm.enabled = false;
        var rootPr = root.GetComponent<ParticleSystemRenderer>();
        if (rootPr != null) rootPr.enabled = false;

        // 1. 貼地水平分岔電弧（大量細密閃電脈絡平鋪整塊漏電地板）
        var groundBranches = new GameObject("FloorLightning_Horizontal");
        groundBranches.transform.SetParent(root.transform, false);
        var psH = groundBranches.AddComponent<ParticleSystem>();
        var mH = psH.main;
        mH.loop = true;
        mH.playOnAwake = false;
        mH.duration = 1.0f;
        mH.startLifetime = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
        mH.startSpeed = new ParticleSystem.MinMaxCurve(0.0f, 0.12f);
        mH.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.05f);
        mH.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mH.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.92f, 1f, 0.95f), new Color(0.80f, 0.98f, 1f, 1f));
        mH.maxParticles = 60;
        var eH = psH.emission;
        eH.rateOverTime = 34f; // 多分岔高頻跳動
        var sH = psH.shape;
        sH.shapeType = ParticleSystemShapeType.Box;
        sH.scale = new Vector3(2.60f, 0.06f, 2.25f);
        sH.position = new Vector3(0f, 0.05f, 0f);
        var uvH = psH.textureSheetAnimation;
        uvH.enabled = true;
        uvH.numTilesX = tilesX;
        uvH.numTilesY = tilesY;
        uvH.animation = ParticleSystemAnimationType.WholeSheet;
        uvH.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);
        var rH = groundBranches.GetComponent<ParticleSystemRenderer>();
        rH.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        rH.sharedMaterial = urpZapLightningMat;

        // 2. 低空跳躍分岔電弧（緊貼地板上方 0.08m～0.35m，不會拉太高）
        var lowArcs = new GameObject("FloorLightning_LowArcs");
        lowArcs.transform.SetParent(root.transform, false);
        var psL = lowArcs.AddComponent<ParticleSystem>();
        var mL = psL.main;
        mL.loop = true;
        mL.playOnAwake = false;
        mL.duration = 1.0f;
        mL.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        mL.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        mL.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
        mL.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        mL.startColor = new ParticleSystem.MinMaxGradient(new Color(0.28f, 0.88f, 1f, 0.95f), Color.white);
        mL.maxParticles = 60;
        var eL = psL.emission;
        eL.rateOverTime = 26f;
        var sL = psL.shape;
        sL.shapeType = ParticleSystemShapeType.Box;
        sL.scale = new Vector3(2.55f, 0.14f, 2.20f);
        sL.position = new Vector3(0f, 0.14f, 0f);
        var uvL = psL.textureSheetAnimation;
        uvL.enabled = true;
        uvL.numTilesX = tilesX;
        uvL.numTilesY = tilesY;
        uvL.animation = ParticleSystemAnimationType.WholeSheet;
        uvL.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f);
        var rL = lowArcs.GetComponent<ParticleSystemRenderer>();
        rL.renderMode = ParticleSystemRenderMode.Billboard;
        rL.sharedMaterial = urpZapLightningMat;

        // 3. 貼地低空跳動細碎電火花（高度約 0.1m～0.35m）
        var lowSparks = new GameObject("FloorSparks_LowPop");
        lowSparks.transform.SetParent(root.transform, false);
        var psS = lowSparks.AddComponent<ParticleSystem>();
        var mS = psS.main;
        mS.loop = true;
        mS.playOnAwake = false;
        mS.duration = 1.0f;
        mS.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
        mS.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
        mS.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        mS.gravityModifier = 0.85f;
        mS.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.95f, 1f, 1f), Color.white);
        mS.maxParticles = 60;
        var eS = psS.emission;
        eS.rateOverTime = 30f;
        var sS = psS.shape;
        sS.shapeType = ParticleSystemShapeType.Cone;
        sS.radius = 1.15f;
        sS.angle = 42f;
        sS.rotation = new Vector3(-90f, 0f, 0f);
        sS.position = new Vector3(0f, 0.06f, 0f);
        var rS = lowSparks.GetComponent<ParticleSystemRenderer>();
        rS.renderMode = ParticleSystemRenderMode.Stretch;
        rS.lengthScale = 1.6f;
        rS.sharedMaterial = urpZapFlareMat;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, ElectricZapUrpPrefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"[MainGameAssembler] 已建立貼地多分岔 URP Zap 閃電特效 Prefab（Flipbook {tilesX}x{tilesY}）：{ElectricZapUrpPrefabPath}");
        return savedPrefab;
    }

    static void DisableMeshCollidersRecursive(GameObject root)
    {
        if (root == null) return;
        // 停用視覺隧道本身的所有 Collider（包含原本 Lv1 Tunnel_Straight 上阻擋屋頂的 BoxCollider 與 MeshCollider），
        // 統一由貫穿全 7 段的平坦地板與兩側防穿牆 Collider 負責碰撞
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
        {
            c.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        }
    }

    static Material GetOrCreateUrpAdditiveParticleMat(string assetPath, Texture2D tex, Color hdrColor)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (mat == null)
        {
            mat = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(assetPath) };
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else if (shader != null)
        {
            mat.shader = shader;
        }

        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MainTex", tex);
        }
        mat.SetColor("_BaseColor", hdrColor);
        mat.SetColor("_Color", hdrColor);
        mat.SetFloat("_Surface", 1f); // Transparent
        mat.SetFloat("_Blend", 2f);   // Additive
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
        mat.SetInt("_ZWrite", 0);
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.EnableKeyword("_BLENDMODE_ADD");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static GameObject CreatePrimitiveBox(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat, bool keepCollider)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.localScale = scale;
        if (!keepCollider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }
        if (mat != null)
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void ApplyWideTransformAndDimLighting(Transform tunnel, Vector3 worldPos, bool isMenu)
    {
        if (tunnel == null) return;
        tunnel.position = worldPos;
        tunnel.rotation = Quaternion.Euler(0f, 90f, 0f);
        tunnel.localScale = CorridorTunnelScale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(tunnel);

        ApplyWarmDimTunnelLighting(
            tunnel.gameObject,
            intensity: isMenu ? 0.85f : 1.45f,
            range: isMenu ? 9f : 14f,
            colorTemp: isMenu ? 2400f : 2566f);
    }

    static void ApplyWarmDimTunnelLighting(GameObject tunnelInstance, float intensity = 1.45f, float range = 14f, float colorTemp = 2566f, Color? warmTint = null)
    {
        if (tunnelInstance == null) return;
        Color targetColor = warmTint ?? Color.white;
        foreach (Light light in tunnelInstance.GetComponentsInChildren<Light>(true))
        {
            light.color = targetColor;
            light.useColorTemperature = true;
            light.colorTemperature = colorTemp;
            light.intensity = intensity;
            light.range = range;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
        }
    }

    static void CreateWarmPointLight(Transform parent, string name, Vector3 worldPos, float colorTemp, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.88f, 0.68f, 1f);
        light.useColorTemperature = true;
        light.colorTemperature = colorTemp;
        light.intensity = intensity;
        light.range = range;
        go.AddComponent<UniversalAdditionalLightData>();
    }

    static void CreatePointLight(Transform parent, string name, Vector3 worldPos, Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        go.AddComponent<UniversalAdditionalLightData>();
    }

    static GameObject CreatePanel(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        SetAnchors(go.GetComponent<RectTransform>(), min, max);
        go.GetComponent<Image>().color = color;
        return go;
    }

    static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string content, TMP_FontAsset font, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = align;
        text.raycastTarget = false;
        return text;
    }

    static Button CreateButton(Transform parent, string name, string label, TMP_FontAsset font, Vector2 min, Vector2 max, Color bgColor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        SetAnchors(go.GetComponent<RectTransform>(), min, max);

        var img = go.GetComponent<Image>();
        img.color = bgColor;

        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        var txt = CreateText(go.transform, "Label", label, font, 32, TextAlignmentOptions.Center);
        txt.color = Color.white;
        txt.fontStyle = FontStyles.Bold;
        SetAnchors(txt.rectTransform, Vector2.zero, Vector2.one);

        return btn;
    }

    static void SetLayerRecursive(GameObject root, int layer)
    {
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursive(child.gameObject, layer);
    }

    static GameObject FindRootByName(Scene scene, string targetName)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == targetName) return root;
        }
        return null;
    }

    static Transform FindDeepChild(Transform parent, string targetName)
    {
        if (parent == null) return null;
        foreach (Transform child in parent)
        {
            if (child.name == targetName) return child;
            Transform found = FindDeepChild(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    static int RemoveMissingScriptsRecursive(GameObject root)
    {
        int total = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);
        foreach (Transform child in root.transform)
            total += RemoveMissingScriptsRecursive(child.gameObject);
        return total;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string folder = System.IO.Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
