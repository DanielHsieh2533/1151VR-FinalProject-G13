#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>選單 SpaceStation > Hazards > Build Hazard Assets：自動產生紅圈、電火花 Prefab 與開門 Animator。</summary>
public static class HazardAssetBuilder
{
    const string PrefabDir = "Assets/_Project/Prefabs/Hazards";
    const string AnimDir   = "Assets/_Project/Art/Animations";
    const string VfxDir    = "Assets/_Project/Art/VFX";

    [MenuItem("SpaceStation/Hazards/Build Hazard Assets")]
    public static void BuildAll()
    {
        Ensure(PrefabDir); Ensure(AnimDir); Ensure(VfxDir);
        BuildWarningCircle();
        BuildSpark();
        BuildDoorAnimator();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[HazardAssetBuilder] 完成：WarningCircle、ElectricSpark、DoorAnimator");
    }

    static void Ensure(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }

    static void BuildWarningCircle()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(r, r)) / r;
                float a = d <= 1f ? Mathf.Lerp(0.85f, 0.25f, d) : 0f;
                if (d > 0.88f && d <= 1f) a = 0.95f; // 外圈
                tex.SetPixel(x, y, new Color(1f, 0.1f, 0.1f, a));
            }
        tex.Apply();
        string texPath = VfxDir + "/WarningCircle.png";
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(texPath);
        var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spritePixelsPerUnit = 128; // 約 1 公尺；可在 Prefab 調 scale
        imp.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texPath);

        var root = new GameObject("WarningCircle");
        var child = new GameObject("Sprite");
        child.transform.SetParent(root.transform, false);
        child.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 平貼地面
        child.transform.localScale = Vector3.one * 2f;
        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/WarningCircle.prefab");
        Object.DestroyImmediate(root);
    }

    static void BuildSpark()
    {
        var go = new GameObject("ElectricSpark");
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 0.4f;
        main.startSpeed = 2.5f;
        main.startSize = 0.06f;
        main.startColor = new Color(0.4f, 0.95f, 1f);
        main.gravityModifier = 0.6f;
        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30f; sh.radius = 0.2f;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // 向上噴

        var pr = go.GetComponent<ParticleSystemRenderer>();
        Shader sh2 = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh2 == null) sh2 = Shader.Find("Sprites/Default");
        var mat = new Material(sh2);
        mat.SetColor("_BaseColor", new Color(0.4f, 0.95f, 1f));
        string matPath = VfxDir + "/ElectricSpark.mat";
        AssetDatabase.CreateAsset(mat, matPath);
        pr.sharedMaterial = mat;

        PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/ElectricSpark.prefab");
        Object.DestroyImmediate(go);
    }

    static void BuildDoorAnimator()
    {
        // 門板子物件名稱須為 "DoorPanel"，local Y 起始為 0；開門＝往上升 3 公尺
        var opening = new AnimationClip { name = "Door_Opening" };
        opening.SetCurve("DoorPanel", typeof(Transform), "localPosition.y", AnimationCurve.EaseInOut(0f, 0f, 1f, 3f));
        AssetDatabase.CreateAsset(opening, AnimDir + "/Door_Opening.anim");

        var open = new AnimationClip { name = "Door_Open" };
        open.SetCurve("DoorPanel", typeof(Transform), "localPosition.y", AnimationCurve.Constant(0f, 0.1f, 3f));
        AssetDatabase.CreateAsset(open, AnimDir + "/Door_Open.anim");

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(AnimDir + "/DoorAnimator.controller");
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;

        var sClosed  = sm.AddState("Closed");
        var sOpening = sm.AddState("Opening"); sOpening.motion = opening;
        var sOpen    = sm.AddState("Open");    sOpen.motion = open;
        sm.defaultState = sClosed;

        var t1 = sClosed.AddTransition(sOpening);
        t1.hasExitTime = false; t1.duration = 0f;
        t1.AddCondition(AnimatorConditionMode.If, 0, "Open");

        var t2 = sOpening.AddTransition(sOpen);
        t2.hasExitTime = true; t2.exitTime = 1f; t2.duration = 0f;
    }
}
#endif
