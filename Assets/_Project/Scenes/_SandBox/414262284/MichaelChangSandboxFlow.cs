using UnityEngine;

// 僅個人驗證場景使用，不代替 Core 的正式關卡切換。
public class MichaelChangSandboxFlow : MonoBehaviour
{
    public EchoPresenter presenter;
    public PlayerController player;
    public DoorTrigger door;
    public KeyCard card;
    public LevelConfig[] configs;
    int index;
    public void NextLevel()
    {
        index = Mathf.Min(index + 1, configs.Length - 1);
        presenter.previewConfig = configs[index];
        presenter.levelText.text = configs[index].levelDisplayName;
        presenter.Show("個人測試：已切換至 " + configs[index].levelDisplayName + "；正式場景切換由 Core 整合。");
        Debug.Log("MichaelChang_SANDBOX_LEVEL_" + configs[index].levelNumber);
    }
}
