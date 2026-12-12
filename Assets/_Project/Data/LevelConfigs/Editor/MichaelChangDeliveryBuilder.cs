using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MichaelChangDeliveryBuilder
{
    public const string Root = "Assets/_Project/Data/LevelConfigs/";
    public const string Sandbox = "Assets/_Project/Scenes/_SandBox/414262284/";
    public const string ScenePath = Sandbox + "Sandbox_MichaelChang.unity";

    [MenuItem("G13/張智瑜/建立交付資產與個人測試場景")]
    public static void Build()
    {
        // 只在自己的目錄建立資產；重跑保留已存在的資料與 Prefab。
        var lv1 = Config(1, 6, false, 2, 0, true, "教學關");
        Config(2, 4, true, 5, 3, true, "進階關");
        Config(3, 2.5f, true, 8, 2, false, "挑戰關");
        var catalog = AssetDatabase.LoadAssetAtPath<EchoHintCatalog>(Root + "EchoHints.asset");
        if (catalog == null) { catalog = ScriptableObject.CreateInstance<EchoHintCatalog>(); AssetDatabase.CreateAsset(catalog, Root + "EchoHints.asset"); }
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Fonts/EchoChineseSDF.asset");
        if (font == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/NotoSansCJKtc-Regular.otf");
            if (source == null) throw new Exception("Missing licensed Chinese font");
            font = TMP_FontAsset.CreateFontAsset(source, 36, 5, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048);
            font.name = "EchoChineseSDF";
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            font.isMultiAtlasTexturesEnabled = true;
            AssetDatabase.CreateAsset(font, Root + "Fonts/EchoChineseSDF.asset");
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
        }
        // 先以動態模式補齊字元，完成後以靜態圖集交付。
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        string fontPath = Application.dataPath + "/_Project/Data/LevelConfigs/Fonts/NotoSansCJKtc-Regular.otf";
        var fontSettings = new SerializedObject(font);
        fontSettings.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
        // 烘焙時指定專案字型來源；儲存前移除本機絕對路徑。
        fontSettings.FindProperty("m_SourceFontFile").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/NotoSansCJKtc-Regular.otf");
        fontSettings.FindProperty("m_SourceFontFilePath").stringValue = fontPath;
        fontSettings.ApplyModifiedPropertiesWithoutUndo();
        string all = JsonUtility.ToJson(catalog) + "Lv1 教學關 Lv2 進階關 Lv3 挑戰關 ECHO 0123456789 個人測試：已切換至；正式場景切換由 Core 整合。sentinel";
        font.ReadFontAssetDefinition();
        var needed = new StringBuilder();
        foreach (char ch in new HashSet<char>(all))
            if (!font.HasCharacter(ch)) needed.Append(ch);
        // TMP 在字元原已存在、沒有新 glyph 要加入時也可能回傳 false。
        // 只新增缺字，再以實際字元表驗收，讓重跑工具保持可重複執行。
        if (needed.Length > 0) font.TryAddCharacters(needed.ToString(), out string missing);
        foreach (char ch in new HashSet<char>(all))
            if (!font.HasCharacter(ch)) throw new Exception("Missing glyph: " + ch);
        // 所有交付文字已烘焙，儲存時移除本機絕對路徑，避免移機後失效。
        fontSettings.Update();
        fontSettings.FindProperty("m_SourceFontFilePath").stringValue = "";
        fontSettings.ApplyModifiedPropertiesWithoutUndo();
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font);
        EditorUtility.SetDirty(font.material);
        foreach (var texture in font.atlasTextures) EditorUtility.SetDirty(texture);
        AssetDatabase.SaveAssets();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "EchoSupport.prefab");
        if (prefab == null)
        {
            var root = new GameObject("EchoSupport");
            var presenter = root.AddComponent<EchoPresenter>();
            presenter.hints = catalog;
            presenter.previewConfig = lv1;
            presenter.soundSource = root.AddComponent<AudioSource>();
            presenter.soundSource.playOnAwake = false;
            presenter.soundSource.spatialBlend = 0;
            presenter.pickupSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/KeyCardPickup.wav");
            presenter.doorSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/SFX/DoorOpen.wav");
            var canvasGo = new GameObject("EchoCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            presenter.hintText = Text(canvasGo.transform, "EchoHint", font, new Vector2(.08f,.04f), new Vector2(.92f,.23f), 36);
            presenter.levelText = Text(canvasGo.transform, "CurrentLevel", font, new Vector2(.04f,.88f), new Vector2(.5f,.97f), 40);
            prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "EchoSupport.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }
        if (!File.Exists(ScenePath)) BuildSandbox(prefab, lv1);
        AssetDatabase.SaveAssets();
        Debug.Log("MichaelChang_BUILD_OK");
    }

    static LevelConfig Config(int number, float interval, bool zoneB, int floors, float blink, bool hints, string title)
    {
        string path = Root + "Lv" + number + "_Config.asset";
        var config = AssetDatabase.LoadAssetAtPath<LevelConfig>(path);
        if (config != null) return config;
        config = ScriptableObject.CreateInstance<LevelConfig>();
        config.levelNumber = number; config.levelDisplayName = "Lv" + number + " " + title;
        config.rockSpawnInterval = interval; config.enableRockZoneB = zoneB;
        config.activeElectricFloorCount = floors; config.electricFloorBlinkInterval = blink; config.showEchoHints = hints;
        AssetDatabase.CreateAsset(config, path);
        return config;
    }

    static TMP_Text Text(Transform parent, string name, TMP_FontAsset font, Vector2 min, Vector2 max, int size)
    {
        var panel = new GameObject(name + "Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(.015f,.04f,.065f,.92f);
        var child = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        child.transform.SetParent(panel.transform, false);
        var text = child.GetComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.color = new Color(.5f,1f,1f);
        text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
        var tr = text.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(24,12); tr.offsetMax = new Vector2(-24,-12);
        return text;
    }

    static void BuildSandbox(GameObject prefab, LevelConfig config)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sun = new GameObject("Light").AddComponent<Light>(); sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        Box("Floor", new Vector3(0,-.1f,10), new Vector3(6,.2f,24));
        Box("LeftWall", new Vector3(-3,1.5f,10), new Vector3(.2f,3,24));
        Box("RightWall", new Vector3(3,1.5f,10), new Vector3(.2f,3,24));
        var player = new GameObject("Player", typeof(CharacterController), typeof(PlayerInventory), typeof(PlayerController));
        player.GetComponent<PlayerInventory>().onKeyCardPicked = new UnityEngine.Events.UnityEvent();
        player.GetComponent<PlayerInventory>().onKeyCardUsed = new UnityEngine.Events.UnityEvent();
        player.tag = "Player"; player.transform.position = new Vector3(0, .1f, 0);
        var cc = player.GetComponent<CharacterController>(); cc.height = 1.8f; cc.center = new Vector3(0,.9f,0);
        var camera = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera"; camera.transform.SetParent(player.transform, false); camera.transform.localPosition = new Vector3(0,1.6f,0);
        player.GetComponent<PlayerController>().cameraRoot = camera.transform;
        var key = Box("KeyCard", new Vector3(1, .9f, 12), new Vector3(.5f,.4f,.15f));
        var keyBox = key.GetComponent<BoxCollider>(); keyBox.isTrigger = true; keyBox.size = new Vector3(3,4,8);
        key.AddComponent<KeyCard>().onPickedUp = new UnityEngine.Events.UnityEvent();
        var body = key.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        var gate = Box("PlaceholderDoor", new Vector3(0,1.5f,20), new Vector3(6,3,.2f));
        var trigger = new GameObject("DoorTrigger", typeof(BoxCollider), typeof(Rigidbody), typeof(DoorTrigger));
        trigger.transform.position = new Vector3(0,1.5f,18);
        var box = trigger.GetComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(6,3,2);
        trigger.GetComponent<Rigidbody>().isKinematic = true;
        var door = trigger.GetComponent<DoorTrigger>(); door.fallbackDoorObject = gate; door.showDebugMessage = false;
        door.onDoorOpened = new UnityEngine.Events.UnityEvent();
        door.onLevelComplete = new UnityEngine.Events.UnityEvent();
        door.onLockedAttempt = new UnityEngine.Events.UnityEvent<string>();
        // 個人場景不呼叫正式 GameManager；測試專用控制器只預覽下一份資料。
        door.notifyGameManager = false;
        var flow = new GameObject("SandboxFlow").AddComponent<MichaelChangSandboxFlow>();
        flow.door = door; flow.player = player.GetComponent<PlayerController>(); flow.card = key.GetComponent<KeyCard>();
        flow.configs = new[] { config, AssetDatabase.LoadAssetAtPath<LevelConfig>(Root + "Lv2_Config.asset"), AssetDatabase.LoadAssetAtPath<LevelConfig>(Root + "Lv3_Config.asset") };
        var support = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        flow.presenter = support.GetComponent<EchoPresenter>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(door.onLevelComplete, flow.NextLevel);
        foreach (var pair in new[] { (5f, EchoHintZone.Hint.Rock), (9f, EchoHintZone.Hint.Floor), (15f, EchoHintZone.Hint.BeforeDoor) })
        {
            var zone = new GameObject("EchoZone_" + pair.Item2, typeof(BoxCollider), typeof(EchoHintZone));
            zone.transform.position = new Vector3(0,1.5f,pair.Item1);
            var collider = zone.GetComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(6,3,1);
            var hint = zone.GetComponent<EchoHintZone>(); hint.presenter = flow.presenter; hint.hint = pair.Item2;
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static GameObject Box(string name, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name;
        go.transform.position = position; go.transform.localScale = scale; return go;
    }
}
