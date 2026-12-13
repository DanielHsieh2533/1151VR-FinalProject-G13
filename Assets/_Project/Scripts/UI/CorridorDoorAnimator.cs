using System.Collections;
using UnityEngine;

/// <summary>
/// Sci Fi Gates 艙門雙向滑開動畫元件（陳永威）：
/// 掛在 01_Game 的 Sci Fi Gates 實例上，由 DoorTrigger.onDoorOpened 觸發 OpenDoor()。
/// 保留金屬門框 Frame，讓 Door_Left 與 Door_Right 沿門框左右平滑滑入牆內，並自動關閉阻擋碰撞體。
/// </summary>
public class CorridorDoorAnimator : MonoBehaviour
{
    [Header("門板參考（留空會自動尋找 Door_Left / Door_Right）")]
    public Transform doorLeft;
    public Transform doorRight;

    [Header("開門參數")]
    [Tooltip("左右門板各自向外滑動的本地距離（對應 Sci Fi Gates 本地 Z 軸）")]
    public float slideLocalDistance = 1.15f;
    [Tooltip("滑開動畫總時長（秒）")]
    public float openDuration = 1.1f;

    public bool IsOpen { get; private set; }

    Vector3 leftClosedPos;
    Vector3 rightClosedPos;

    void Awake()
    {
        if (doorLeft == null) doorLeft = transform.Find("Door_Left");
        if (doorRight == null) doorRight = transform.Find("Door_Right");

        if (doorLeft != null) leftClosedPos = doorLeft.localPosition;
        if (doorRight != null) rightClosedPos = doorRight.localPosition;
    }

    public void OpenDoor()
    {
        if (IsOpen) return;
        IsOpen = true;
        StartCoroutine(SlideOpenRoutine());
    }

    IEnumerator SlideOpenRoutine()
    {
        Vector3 leftTarget = leftClosedPos + new Vector3(0f, 0f, slideLocalDistance);
        Vector3 rightTarget = rightClosedPos + new Vector3(0f, 0f, -slideLocalDistance);

        bool collidersDisabled = false;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, openDuration));
            float smooth = t * t * (3f - 2f * t); // SmoothStep

            if (doorLeft != null)
                doorLeft.localPosition = Vector3.Lerp(leftClosedPos, leftTarget, smooth);
            if (doorRight != null)
                doorRight.localPosition = Vector3.Lerp(rightClosedPos, rightTarget, smooth);

            if (!collidersDisabled && t >= 0.4f)
            {
                collidersDisabled = true;
                DisableDoorColliders();
            }

            yield return null;
        }

        if (doorLeft != null) doorLeft.localPosition = leftTarget;
        if (doorRight != null) doorRight.localPosition = rightTarget;
        if (!collidersDisabled) DisableDoorColliders();
    }

    void DisableDoorColliders()
    {
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (!col.isTrigger)
                col.enabled = false;
        }
    }
}
