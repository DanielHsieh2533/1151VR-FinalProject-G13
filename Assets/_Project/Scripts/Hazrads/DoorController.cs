using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 艙門動畫：Animator 狀態 Closed → Opening → Open，Trigger 參數名稱 "Open"。
/// 劉承勳的開門判斷呼叫 door.Open() 即可；動畫播完後觸發 onOpened（可接 GameManager.CompleteLevel）。
/// </summary>
public class DoorController : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] float openAnimationSeconds = 1.2f;
    public UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    void Reset() => animator = GetComponent<Animator>();

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (animator != null) animator.SetTrigger("Open");
        StartCoroutine(WaitAndNotify());
    }

    IEnumerator WaitAndNotify()
    {
        yield return new WaitForSeconds(openAnimationSeconds);
        onOpened?.Invoke();
    }
}
