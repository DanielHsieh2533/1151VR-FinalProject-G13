using UnityEngine;

/// <summary>
/// 風格化落石外觀隨機化元件（陳永威）：
/// 每次生成落石時，從 Free Pack - Rocks Stylized 的 11 種岩石模型中隨機挑一顆，
/// 並依模型邊界自動置中與縮放至指定直徑，確保與球形碰撞體貼合。
/// </summary>
public class StylizedRockVisual : MonoBehaviour
{
    public MeshFilter targetMeshFilter;
    public Mesh[] rockMeshes;
    public float minDiameter = 0.85f;
    public float maxDiameter = 1.10f;

    void Awake()
    {
        if (targetMeshFilter == null || rockMeshes == null || rockMeshes.Length == 0)
            return;

        Mesh chosen = rockMeshes[Random.Range(0, rockMeshes.Length)];
        if (chosen == null) return;

        targetMeshFilter.sharedMesh = chosen;
        ApplyNormalizedTransform(targetMeshFilter.transform, chosen, Random.Range(minDiameter, maxDiameter));
    }

    public static void ApplyNormalizedTransform(Transform visualTransform, Mesh mesh, float targetDiameter)
    {
        if (visualTransform == null || mesh == null) return;

        Bounds b = mesh.bounds;
        float maxExtent = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxExtent <= 0.0001f) return;

        float scale = targetDiameter / maxExtent;
        visualTransform.localScale = Vector3.one * scale;
        visualTransform.localPosition = -b.center * scale;
    }
}
