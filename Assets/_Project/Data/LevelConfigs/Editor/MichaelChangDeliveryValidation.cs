using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class MichaelChangDeliveryValidation
{
    const string Key = "MichaelChangValidationRunning";
    static int phase;
    static double next;
    static MichaelChangDeliveryValidation() { EditorApplication.update += Tick; }

    [MenuItem("G13/張智瑜/驗證交付（會開啟個人場景並進入 Play）")]
    public static void Run()
    {
        phase = 0;
        next = 0;
        var root = MichaelChangDeliveryBuilder.Root;
        float[] intervals = { 6, 4, 2.5f }; int[] floors = { 2, 5, 8 }; float[] blinks = { 0, 3, 2 };
        for (int i = 0; i < 3; i++)
        {
            var c = AssetDatabase.LoadAssetAtPath<LevelConfig>(root + "Lv" + (i+1) + "_Config.asset");
            Check(c != null && c.levelNumber == i+1 && c.rockSpawnInterval == intervals[i] && c.activeElectricFloorCount == floors[i]
                && c.electricFloorBlinkInterval == blinks[i] && c.enableRockZoneB == (i > 0) && c.showEchoHints == (i < 2), "Config " + (i+1));
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(root + "EchoSupport.prefab");
        var p = prefab.GetComponent<EchoPresenter>();
        Check(p.hints != null && p.hintText != null && p.levelText != null && p.pickupSound != null && p.doorSound != null, "Prefab references");
        foreach (var field in typeof(EchoHintCatalog).GetFields()) if (field.FieldType == typeof(string))
            foreach (char ch in (string)field.GetValue(p.hints))
                Check(p.hintText.font.HasCharacter(ch), "Chinese font glyph " + ch);
        EditorSceneManager.OpenScene(MichaelChangDeliveryBuilder.ScenePath);
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < next) return;
        try
        {
            var flow = UnityEngine.Object.FindAnyObjectByType<MichaelChangSandboxFlow>();
            if (flow == null) return;
            var p = flow.presenter;
            switch (phase)
            {
                case 0:
                    flow.player.lockCursor = false; flow.player.InputEnabled = false;
                    Check(p.CurrentMessage.Contains("甦醒"), "Arrival shown in TMP");
                    Check(!flow.door.notifyGameManager, "Sandbox does not reload formal game scene");
                    break;
                case 1:
                    string movement = flow.player.IsHeadTracking ? p.hints.movementVr :
                        UnityEngine.InputSystem.Gamepad.current != null ? p.hints.movementGamepad : p.hints.movement;
                    Check(p.CurrentMessage == movement, "Movement hint matches active controls");
                    flow.player.Teleport(new Vector3(0, .05f, 5), Quaternion.identity);
                    break;
                case 2:
                    Check(p.CurrentMessage == p.hints.rock, "Real rock teaching trigger");
                    flow.player.Teleport(new Vector3(0, .05f, 9), Quaternion.identity);
                    break;
                case 3:
                    Check(p.CurrentMessage == p.hints.floor, "Real floor teaching trigger");
                    flow.player.Teleport(new Vector3(0, .05f, 15), Quaternion.identity);
                    break;
                case 4:
                    Check(p.CurrentMessage == p.hints.beforeDoor, "Real before-door teaching trigger");
                    flow.player.Teleport(new Vector3(0, .05f, 18), Quaternion.identity);
                    break;
                case 5:
                    Check(p.CurrentMessage.Contains("需要鑰匙卡") && !flow.door.IsOpen, "Locked door feedback");
                    string screenshot = Environment.GetEnvironmentVariable("MichaelChang_SCREENSHOT");
                    if (!string.IsNullOrEmpty(screenshot)) ScreenCapture.CaptureScreenshot(screenshot);
                    flow.player.Teleport(new Vector3(1, .05f, 12), Quaternion.identity);
                    break;
                case 6:
                    Check(flow.player.GetComponent<PlayerInventory>().HasKeyCard && !flow.card.gameObject.activeSelf, "Real key trigger collected card");
                    Check(p.CurrentMessage.Contains("鑰匙卡已取得") && p.soundSource.isPlaying, "Pickup TMP and audio event");
                    flow.player.Teleport(new Vector3(0, .05f, 18), Quaternion.identity);
                    break;
                case 7:
                    Check(flow.door.IsOpen && p.CurrentMessage.Contains("艙門開啟中") && p.soundSource.isPlaying, "Door TMP and audio event");
                    break;
                case 8:
                    Check(p.previewConfig.levelNumber == 2 && p.levelText.text.Contains("Lv2"), "Sandbox Lv2 display");
                    p.Show("sentinel"); p.ShowRockHint(); p.ShowFloorHint(); p.ShowBeforeDoorHint();
                    Check(p.CurrentMessage == "sentinel", "Lv2 suppresses repeated Lv1 teaching");
                    // 驗證 Lv3 不顯示教學；必要的缺卡回饋仍保留。
                    p.previewConfig = flow.configs[2]; p.Show("sentinel"); p.ShowRockHint(); p.ShowFloorHint(); p.ShowBeforeDoorHint();
                    Check(p.CurrentMessage == "sentinel", "Lv3 suppresses tutorial");
                    p.OnLockedAttempt("需要鑰匙卡"); Check(p.CurrentMessage.Contains("需要鑰匙卡"), "Lv3 locked feedback");
                    ValidateSceneConfigSync(flow.configs);
                    SessionState.SetBool(Key, false);
                    Debug.Log("MichaelChang_VALIDATION_OK: configs, CJK glyphs, interaction/audio, scene-driven Lv2/Lv3, return to Lv1, GameManager fallback");
                    if (Application.isBatchMode) EditorApplication.Exit(0);
                    else EditorApplication.ExitPlaymode();
                    return;
            }
            phase++;
            next = EditorApplication.timeSinceStartup + (phase == 1 ? p.messageSeconds + .2 : phase == 8 ? flow.door.levelCompleteDelay + .2 : .25);
        }
        catch (Exception e)
        {
            SessionState.SetBool(Key, false); Debug.LogException(e);
            EditorApplication.ExitPlaymode();
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }
    static void ValidateSceneConfigSync(LevelConfig[] configs)
    {
        var managerObject = new GameObject("MichaelChang_ConfigSyncValidation");
        var manager = managerObject.AddComponent<GameManager>();
        var settings = new SerializedObject(manager);
        var list = settings.FindProperty("levelConfigs");
        list.arraySize = configs.Length;
        for (int i = 0; i < configs.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = configs[i];
        settings.ApplyModifiedPropertiesWithoutUndo();
        var template = AssetDatabase.LoadAssetAtPath<GameObject>(MichaelChangDeliveryBuilder.Root + "EchoSupport.prefab");
        var support = UnityEngine.Object.Instantiate(template);
        try
        {
            var echo = support.GetComponent<EchoPresenter>();
            Check(echo.ActiveConfig == configs[0], "Default uses GameManager Lv1");
            echo.previewConfig = configs[1];
            Check(echo.ActiveConfig == configs[1] && manager.CurrentLevelConfig == configs[0], "Scene Lv2 overrides unchanged GameManager Lv1");
            echo.previewConfig = configs[2];
            echo.Show("sentinel"); echo.OnKeyCardPicked(); echo.OnDoorOpened();
            Check(echo.ActiveConfig == configs[2] && echo.CurrentMessage == "sentinel", "Scene Lv3 suppresses pickup and door teaching");
            echo.OnLockedAttempt("需要鑰匙卡");
            Check(echo.CurrentMessage.Contains("需要鑰匙卡"), "Scene Lv3 keeps necessary locked feedback");
            echo.OnKeyCardPicked();
            Check(echo.CurrentMessage == "", "Scene Lv3 clears obsolete locked feedback after pickup");
            echo.previewConfig = configs[0];
            Check(echo.ActiveConfig == configs[0], "Scene returns to Lv1");
            echo.previewConfig = null;
            Check(echo.ActiveConfig == manager.CurrentLevelConfig, "Clearing scene config restores GameManager");
        }
        finally { UnityEngine.Object.DestroyImmediate(support); }
        list.GetArrayElementAtIndex(0).objectReferenceValue = configs[1];
        settings.ApplyModifiedPropertiesWithoutUndo();
        support = UnityEngine.Object.Instantiate(template);
        try
        {
            Check(support.GetComponent<EchoPresenter>().ActiveConfig == configs[1], "Unchanged prefab preview preserves Core level selection");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(support);
            UnityEngine.Object.DestroyImmediate(managerObject);
        }
    }
    static void Check(bool success, string label)
    {
        if (!success) throw new Exception("MichaelChang_VALIDATION_FAILED: " + label);
        Debug.Log("MichaelChang_PASS: " + label);
    }
}
