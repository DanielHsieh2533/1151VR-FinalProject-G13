using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 玩家身上的道具（劉承勳）。目前只有鑰匙卡：每關撿 1 張，帶著走到艙門前就能開門。
/// 掛在 Player 根物件（跟 CharacterController 同一個物件）。
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    [Tooltip("撿到鑰匙卡時觸發（可接音效、HUD 圖示、ECHO 提示）")]
    public UnityEvent onKeyCardPicked;

    [Tooltip("用掉鑰匙卡（開門）時觸發")]
    public UnityEvent onKeyCardUsed;

    /// <summary>目前身上有沒有鑰匙卡。</summary>
    public bool HasKeyCard { get; private set; }

    // 記住撿到的是哪一張，死掉重來時要把它放回原位
    KeyCard heldCard;

    public void PickUpKeyCard(KeyCard card)
    {
        if (HasKeyCard) return;

        HasKeyCard = true;
        heldCard = card;
        onKeyCardPicked.Invoke();
    }

    /// <summary>開門時呼叫，把卡用掉。</summary>
    public void UseKeyCard()
    {
        if (!HasKeyCard) return;

        HasKeyCard = false;
        heldCard = null;
        onKeyCardUsed.Invoke();
    }

    /// <summary>
    /// 死亡重來時呼叫：清掉身上的卡，並把撿過的卡放回場景原位，
    /// 不然卡已經被撿走、身上又被清空，就會卡關。
    /// </summary>
    public void ResetForLevel()
    {
        if (heldCard != null) heldCard.ResetCard();

        HasKeyCard = false;
        heldCard = null;
    }
}
