using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 劉承勳的 Prefab 產生工具（只在 Unity 編輯器裡跑，不會進 build）。
/// 上方選單 G13 → 劉承勳：
///   1. 建立 Player / KeyCard / DoorTrigger Prefab
///   2. 建立測試場景（_SandBox/414262272/Sandbox_ChengHsun）
/// 重跑會覆蓋舊的 Prefab，所以手動調整過 Prefab 後就不要再跑第 1 項。
/// </summary>
public static class PlayerPrefabBuilder
{
    const string PlayerPrefabDir = "Assets/_Project/Prefabs/Player";
    const string ItemsPrefabDir = "Assets/_Project/Prefabs/Items";
    const string MaterialsDir = "Assets/_Project/Art/Materials";
    // 照組上慣例：_SandBox 底下每人一個學號資料夾
    const string SandboxDir = "Assets/_Project/Scenes/_SandBox/414262272";

    const string PlayerPrefabPath = PlayerPrefabDir + "/Player.prefab";
    const string KeyCardPrefabPath = ItemsPrefabDir + "/KeyCard.prefab";
    const string DoorTriggerPrefabPath = ItemsPrefabDir + "/DoorTrigger.prefab";
    const string KeyCardMaterialPath = MaterialsDir + "/KeyCard_Mat.mat";
    const string SandboxScenePath = SandboxDir + "/Sandbox_ChengHsun.unity";

    static readonly Color KeyCardColor = new Color(0.1f, 0.85f, 1f);

    [MenuItem("G13/劉承勳/1. 建立 Player、KeyCard、DoorTrigger Prefab")]
    public static void BuildPrefabs()
    {
        EnsureFolder(PlayerPrefabDir);
        EnsureFolder(ItemsPrefabDir);
        EnsureFolder(MaterialsDir);

        BuildPlayerPrefab();
        BuildKeyCardPrefab();
        BuildDoorTriggerPrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[G13] 已建立 Player.prefab、KeyCard.prefab、DoorTrigger.prefab");
    }

    [MenuItem("G13/劉承勳/2. 建立測試場景（_SandBox/414262272）")]
    public static void BuildSandboxScene()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath) == null)
            BuildPrefabs();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(SandboxDir);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 光
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1f;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 地板與兩側牆：模擬 40 公尺直走廊（正式場景由陳永威做）
        CreateBox("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(6f, 0.2f, 40f));
        CreateBox("Wall_Left", new Vector3(-3.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 40f));
        CreateBox("Wall_Right", new Vector3(3.1f, 1.5f, 0f), new Vector3(0.2f, 3f, 40f));
        CreateBox("Wall_Back", new Vector3(0f, 1.5f, -20.1f), new Vector3(6f, 3f, 0.2f));

        // 暫代艙門（之後換成鄭基廷有 Animator 的門）
        GameObject door = CreateBox("PlaceholderDoor", new Vector3(0f, 1.5f, 19f), new Vector3(6f, 3f, 0.3f));

        // 玩家、鑰匙卡、感應區
        var player = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath), scene);
        player.transform.position = new Vector3(0f, 0f, -17f);

        var keyCard = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(KeyCardPrefabPath), scene);
        keyCard.transform.position = new Vector3(0f, 1f, 8f);

        var doorTriggerGo = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(DoorTriggerPrefabPath), scene);
        doorTriggerGo.transform.position = new Vector3(0f, 0f, 18f);

        var doorTrigger = doorTriggerGo.GetComponent<DoorTrigger>();
        doorTrigger.fallbackDoorObject = door;
        PrefabUtility.RecordPrefabInstancePropertyModifications(doorTrigger);

        EditorSceneManager.SaveScene(scene, SandboxScenePath);
        AssetDatabase.Refresh();
        Debug.Log("[G13] 已建立測試場景 " + SandboxScenePath + "，按 Play 測試：走到前方撿卡 → 走到門前開門");
    }

    static void BuildPlayerPrefab()
    {
        var root = new GameObject("Player") { tag = "Player" };

        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.05f;

        var controller = root.AddComponent<PlayerController>();
        root.AddComponent<PlayerInventory>();
        root.AddComponent<PlayerHealth>();

        // 相機放在眼睛高度；第一人稱看不到自己，所以不需要角色模型
        var cameraGo = new GameObject("PlayerCamera") { tag = "MainCamera" };
        cameraGo.transform.SetParent(root.transform, false);
        cameraGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = cameraGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cameraGo.AddComponent<AudioListener>();

        controller.cameraRoot = cameraGo.transform;

        SavePrefab(root, PlayerPrefabPath);
    }

    static void BuildKeyCardPrefab()
    {
        var root = new GameObject("KeyCard");

        // 撿取範圍比卡片本身大一點，比較好撿
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(1f, 1.2f, 1f);

        root.AddComponent<KeyCard>();

        var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual";
        Object.DestroyImmediate(visual.GetComponent<BoxCollider>());
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(0.35f, 0.22f, 0.03f);
        visual.GetComponent<MeshRenderer>().sharedMaterial = GetOrCreateKeyCardMaterial();

        // 小小的光，暗走廊裡也看得到卡
        var glow = new GameObject("Glow");
        glow.transform.SetParent(root.transform, false);
        var light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = KeyCardColor;
        light.range = 2.5f;
        light.intensity = 1.5f;

        SavePrefab(root, KeyCardPrefabPath);
    }

    static void BuildDoorTriggerPrefab()
    {
        var root = new GameObject("DoorTrigger");

        // 門前 3m 寬、3m 高、1.5m 深的感應區；底部貼地
        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3f, 3f, 1.5f);
        box.center = new Vector3(0f, 1.5f, 0f);

        root.AddComponent<DoorTrigger>();

        SavePrefab(root, DoorTriggerPrefabPath);
    }

    static Material GetOrCreateKeyCardMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(KeyCardMaterialPath);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        mat = new Material(shader) { name = "KeyCard_Mat" };
        mat.SetColor("_BaseColor", KeyCardColor);
        mat.color = KeyCardColor;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", KeyCardColor * 1.5f);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        AssetDatabase.CreateAsset(mat, KeyCardMaterialPath);
        return mat;
    }

    static GameObject CreateBox(string name, Vector3 position, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = position;
        go.transform.localScale = size;
        return go;
    }

    static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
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
