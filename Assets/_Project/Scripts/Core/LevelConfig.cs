using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelConfig", menuName = "SpaceStation/Level Config")]
public class LevelConfig : ScriptableObject
{
    [Header("關卡基本資訊")]
    public int levelNumber = 1;
    public string levelDisplayName = "Lv1 教學關";

    [Header("落石設定")]
    [Tooltip("落石掉落間隔（秒）。Lv1: 6, Lv2: 4, Lv3: 2.5")]
    public float rockSpawnInterval = 6f;
    [Tooltip("是否啟用落石區 B。Lv1: false, Lv2/3: true")]
    public bool enableRockZoneB = false;

    [Header("漏電地板設定")]
    [Tooltip("啟用的漏電地板數量。Lv1: 2, Lv2: 5, Lv3: 8")]
    public int activeElectricFloorCount = 2;
    [Tooltip("地板閃爍間隔（秒）。0 代表不閃爍。Lv1: 0, Lv2: 3, Lv3: 2")]
    public float electricFloorBlinkInterval = 0f;

    [Header("ECHO 提示設定")]
    public bool showEchoHints = true;
}