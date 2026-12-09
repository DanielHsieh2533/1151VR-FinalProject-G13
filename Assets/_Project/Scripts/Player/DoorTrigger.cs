using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 艙門感應區（劉承勳）：放在艙門前面，玩家走進來時判斷有沒有鑰匙卡。
///   有卡 → 播開門動畫（鄭基廷的 Animator）→ 等動畫播完 → 過關
///         （先觸發 onLevelComplete，再呼叫 GameManager.Instance.CompleteLevel() 換到下一關；
///          場景裡沒有 GameManager 時只觸發 onLevelComplete，方便在測試場景單獨測）
///   沒卡 → 觸發 onLockedAttempt("需要鑰匙卡")（接張智瑜的 ECHO 提示框）
///
/// 分工界線：這支只負責「判斷」。開門動畫、過關切換都用 Inspector 拖進來，
/// 不用改這支腳本，避免多人改同一個檔案。
/// </summary>
[RequireComponent(typeof(Collider))]
public class DoorTrigger : MonoBehaviour
{
    [Header("艙門")]
    [Tooltip("艙門上的 Animator（鄭基廷做的）。有設定就呼叫 SetTrigger(openTriggerName)")]
    public Animator doorAnimator;
    public string openTriggerName = "Open";
    [Tooltip("還沒有開門動畫時的替代方案：開門時直接把這個物件隱藏")]
    public GameObject fallbackDoorObject;

    [Header("規則")]
    [Tooltip("開門時把鑰匙卡用掉")]
    public bool consumeKeyCard = true;
    [Tooltip("開門後等幾秒才算過關（讓開門動畫播完）")]
    public float levelCompleteDelay = 1.5f;
    public string lockedMessage = "需要鑰匙卡";
    [Tooltip("過關時呼叫 GameManager.CompleteLevel() 換到下一關。\n" +
             "就算 onLevelComplete 有接其他東西（例如測試腳本）也會呼叫；不想換關時再取消勾選")]
    public bool notifyGameManager = true;

    [Header("事件（在 Inspector 拖別人的腳本進來）")]
    [Tooltip("門打開的瞬間（可接開門音效、Door.Open()）")]
    public UnityEvent onDoorOpened;
    [Tooltip("開門動畫播完、該進下一關了（GameManager 換關會在這之後自動呼叫，不用接）")]
    public UnityEvent onLevelComplete;
    [Tooltip("沒帶卡就走到門前，參數是要顯示的文字（接 ECHO 提示框）")]
    public UnityEvent<string> onLockedAttempt;

    [Header("測試用")]
    [Tooltip("在畫面左上角顯示提示文字。ECHO 提示框做好後可以關掉")]
    public bool showDebugMessage = true;

    public bool IsOpen { get; private set; }

    string debugMessage;
    float debugMessageUntil;

    void Reset()
    {
        var col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsOpen || !other.CompareTag("Player")) return;

        var inventory = other.GetComponent<PlayerInventory>();
        if (inventory != null && inventory.HasKeyCard)
            Open(inventory);
        else
            Locked();
    }

    void Open(PlayerInventory inventory)
    {
        IsOpen = true;
        if (consumeKeyCard) inventory.UseKeyCard();

        if (doorAnimator != null)
            doorAnimator.SetTrigger(openTriggerName);
        else if (fallbackDoorObject != null)
            fallbackDoorObject.SetActive(false);

        onDoorOpened.Invoke();
        ShowDebug("Door opened");

        StartCoroutine(CompleteAfterDelay());
    }

    void Locked()
    {
        onLockedAttempt.Invoke(lockedMessage);
        ShowDebug("Need key card (" + lockedMessage + ")");
    }

    IEnumerator CompleteAfterDelay()
    {
        yield return new WaitForSeconds(levelCompleteDelay);
        onLevelComplete.Invoke();

        // 交給謝竣宇的 GameManager 切下一關。
        // 舊版只在 onLevelComplete 留空時才呼叫，結果 01_Game 接了測試腳本之後就永遠不會換關。
        if (!notifyGameManager || LevelCompleteAlreadyCallsGameManager())
            yield break;

        if (GameManager.Instance != null)
            GameManager.Instance.CompleteLevel();
        else
            ShowDebug("Level complete! (no GameManager in scene)");
    }

    /// <summary>
    /// 如果有人已經在 Inspector 把 onLevelComplete 接到 GameManager.CompleteLevel，
    /// 這裡就不要再呼叫一次，否則會一次跳兩關。
    /// </summary>
    bool LevelCompleteAlreadyCallsGameManager()
    {
        for (int i = 0; i < onLevelComplete.GetPersistentEventCount(); i++)
        {
            if (onLevelComplete.GetPersistentTarget(i) is GameManager &&
                onLevelComplete.GetPersistentMethodName(i) == nameof(GameManager.CompleteLevel))
                return true;
        }
        return false;
    }

    void ShowDebug(string message)
    {
        Debug.Log("[DoorTrigger] " + message, this);
        debugMessage = message;
        debugMessageUntil = Time.time + 2.5f;
    }

    void OnGUI()
    {
        if (!showDebugMessage || Time.time > debugMessageUntil) return;

        var style = new GUIStyle(GUI.skin.box) { fontSize = 22 };
        GUI.Box(new Rect(20, 20, 640, 44), debugMessage, style);
    }
}
