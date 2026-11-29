using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 艙門感應區（劉承勳）：放在艙門前面，玩家走進來時判斷有沒有鑰匙卡。
///   有卡 → 播開門動畫（鄭基廷的 Animator）→ 等動畫播完 → 過關
///         （onLevelComplete 沒接東西時，自動呼叫 GameManager.Instance.CompleteLevel()）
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

    [Header("事件（在 Inspector 拖別人的腳本進來）")]
    [Tooltip("門打開的瞬間（可接開門音效、Door.Open()）")]
    public UnityEvent onDoorOpened;
    [Tooltip("開門動畫播完、該進下一關了。留空 = 自動呼叫 GameManager.CompleteLevel()")]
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

        // Inspector 沒有接任何東西時，直接交給謝竣宇的 GameManager 切下一關
        if (onLevelComplete.GetPersistentEventCount() == 0)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.CompleteLevel();
            else
                ShowDebug("Level complete! (no GameManager in scene)");
        }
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
