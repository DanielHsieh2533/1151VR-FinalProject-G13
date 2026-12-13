using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

// 拖入場景的獨立交付元件；只訂閱既有事件，不改 Player / Core / UI。
public class EchoPresenter : MonoBehaviour
{
    public EchoHintCatalog hints;
    public TMP_Text hintText;
    public TMP_Text levelText;
    public AudioSource soundSource;
    public AudioClip pickupSound;
    public AudioClip doorSound;
    public LevelConfig previewConfig;
    public bool autoBindSceneEvents = true;
    public float messageSeconds = 7f;
#if UNITY_EDITOR
    // 正式場景測試用：記錄實際發出的播放呼叫，不改變音效行為。
    public event System.Action<AudioClip> SoundPlayedForValidation;
#endif

    PlayerInventory[] inventories;
    DoorTrigger[] doors;
    readonly Dictionary<KeyCard, UnityAction> cardListeners = new Dictionary<KeyCard, UnityAction>();
    Coroutine intro;
    float clearAt;
    bool hasMessage;
    LevelConfig lastPreviewConfig;
    bool sceneControlsConfig;
    public LevelConfig ActiveConfig
    {
        get
        {
            // 連續走廊會在遊戲中更新 previewConfig，GameManager 的關卡可能仍停在 Lv1。
            // 未收到場景的新設定前，仍沿用原本的 GameManager／重載關卡模式。
            if (previewConfig != lastPreviewConfig)
            {
                lastPreviewConfig = previewConfig;
                sceneControlsConfig = previewConfig != null;
            }
            if (sceneControlsConfig) return previewConfig;
            return GameManager.Instance != null ? GameManager.Instance.CurrentLevelConfig : previewConfig;
        }
    }
    public string CurrentMessage => hintText != null ? hintText.text : "";

    void Awake() { lastPreviewConfig = previewConfig; }

    void Start()
    {
        var config = ActiveConfig;
        if (levelText != null) levelText.text = config != null ? config.levelDisplayName : "ECHO";
        if (autoBindSceneEvents)
        {
            inventories = FindObjectsByType<PlayerInventory>();
            doors = FindObjectsByType<DoorTrigger>();
            foreach (var item in inventories) item.onKeyCardPicked.AddListener(OnKeyCardPicked);
            foreach (var card in FindObjectsByType<KeyCard>())
            {
                var captured = card;
                UnityAction listener = () => { if (captured.pickupSound == null) PlayPickupSound(); };
                card.onPickedUp.AddListener(listener);
                cardListeners.Add(card, listener);
            }
            foreach (var door in doors)
            {
                door.onLockedAttempt.AddListener(OnLockedAttempt);
                door.onDoorOpened.AddListener(OnDoorOpened);
            }
        }
        if (hints != null && config != null && config.showEchoHints)
        {
            if (config.levelNumber == 1) intro = StartCoroutine(Introduction());
            else if (config.levelNumber == 2) Show(hints.levelTwo);
        }
    }

    IEnumerator Introduction()
    {
        Show(hints.arrival);
        yield return new WaitForSecondsRealtime(messageSeconds);
        Show(MovementHint());
        yield return new WaitForSecondsRealtime(messageSeconds);
        Show(hints.beforeDoor);
        intro = null;
    }

    string MovementHint()
    {
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && player.IsHeadTracking && !string.IsNullOrEmpty(hints.movementVr))
            return hints.movementVr;
        if (Gamepad.current != null && !string.IsNullOrEmpty(hints.movementGamepad))
            return hints.movementGamepad;
        return hints.movement;
    }

    void Update()
    {
        if (hasMessage && Time.unscaledTime >= clearAt)
        {
            hintText.text = "";
            hasMessage = false;
        }
    }

    void InterruptIntro()
    {
        if (intro == null) return;
        StopCoroutine(intro);
        intro = null;
    }

    public void Show(string message)
    {
        if (hintText == null) return;
        hintText.text = message;
        clearAt = Time.unscaledTime + messageSeconds;
        hasMessage = true;
    }

    bool TutorialEnabled => ActiveConfig != null && ActiveConfig.showEchoHints && ActiveConfig.levelNumber == 1;
    public void ShowRockHint() { if (TutorialEnabled && hints != null) { InterruptIntro(); Show(hints.rock); } }
    public void ShowFloorHint() { if (TutorialEnabled && hints != null) { InterruptIntro(); Show(hints.floor); } }
    public void ShowBeforeDoorHint()
    {
        if (!TutorialEnabled || hints == null) return;
        InterruptIntro();
        bool hasCard = false;
        if (inventories != null) foreach (var item in inventories)
            if (item != null && item.HasKeyCard) hasCard = true;
        Show(hasCard ? hints.pickedUp : hints.beforeDoor);
    }

    // 缺卡是互動必要回饋，即使 Lv3 關閉教學仍顯示。
    public void OnLockedAttempt(string message)
    {
        InterruptIntro();
        Show(hints != null ? hints.needKeyCard : message);
    }

    public void OnKeyCardPicked()
    {
        InterruptIntro();
        if (hints != null && ActiveConfig != null && ActiveConfig.showEchoHints) Show(hints.pickedUp);
        else if (hints != null && hintText != null && CurrentMessage == hints.needKeyCard)
        {
            // Lv3 不顯示拾卡教學，但卡已取得，不能繼續留下「需要鑰匙卡」。
            hintText.text = "";
            hasMessage = false;
        }
    }

    // 手動接線時可接 KeyCard.onPickedUp；自動模式會檢查該卡有沒有自己的音效。
    public void PlayPickupSound() { PlaySound(pickupSound); }

    void PlaySound(AudioClip clip)
    {
        if (soundSource == null || clip == null) return;
        soundSource.PlayOneShot(clip, 0.65f);
#if UNITY_EDITOR
        SoundPlayedForValidation?.Invoke(clip);
#endif
    }

    public void OnDoorOpened()
    {
        InterruptIntro();
        if (hints != null && ActiveConfig != null && ActiveConfig.showEchoHints) Show(hints.doorOpened);
        PlaySound(doorSound);
    }

    void OnDestroy()
    {
        foreach (var entry in cardListeners) if (entry.Key != null) entry.Key.onPickedUp.RemoveListener(entry.Value);
        if (inventories != null) foreach (var item in inventories)
            if (item != null) item.onKeyCardPicked.RemoveListener(OnKeyCardPicked);
        if (doors != null) foreach (var door in doors) if (door != null)
        {
            door.onLockedAttempt.RemoveListener(OnLockedAttempt);
            door.onDoorOpened.RemoveListener(OnDoorOpened);
        }
    }
}
