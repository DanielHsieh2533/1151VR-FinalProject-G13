using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 01_Game 遊戲內 HUD（陳永威 / UI）：
/// - 右上角 3 顆心血量顯示（接 PlayerHealth.onHealthChanged）
/// - 受傷畫面閃紅 0.2 秒（接 PlayerHealth.onDamaged）
/// </summary>
public class GameHudUI : MonoBehaviour
{
    [Header("血量顯示")]
    public Image[] heartIcons;
    public TMP_Text heartCountText;
    public Color fullHeartColor = new Color(0.95f, 0.22f, 0.28f, 1f);
    public Color emptyHeartColor = new Color(0.22f, 0.24f, 0.28f, 0.75f);

    [Header("受傷閃紅")]
    public Image damageFlashImage;
    public float flashDuration = 0.2f;
    public float flashPeakAlpha = 0.45f;

    Coroutine flashRoutine;

    void Start()
    {
        if (damageFlashImage != null)
        {
            Color c = damageFlashImage.color;
            c.a = 0f;
            damageFlashImage.color = c;
        }

        var health = FindAnyObjectByType<PlayerHealth>();
        if (health != null)
            UpdateHearts(health.CurrentHearts, health.maxHearts);
    }

    public void UpdateHearts(int current, int max)
    {
        if (heartIcons != null)
        {
            for (int i = 0; i < heartIcons.Length; i++)
            {
                if (heartIcons[i] == null) continue;
                heartIcons[i].gameObject.SetActive(i < max);
                heartIcons[i].color = i < current ? fullHeartColor : emptyHeartColor;
            }
        }

        if (heartCountText != null)
            heartCountText.text = $"HP {current}/{max}";
    }

    public void TriggerDamageFlash()
    {
        if (damageFlashImage == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashCoroutine());
    }

    IEnumerator FlashCoroutine()
    {
        Color c = damageFlashImage.color;
        float elapsed = 0f;

        while (elapsed < flashDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, flashDuration));
            c.a = Mathf.Lerp(flashPeakAlpha, 0f, t);
            damageFlashImage.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlashImage.color = c;
        flashRoutine = null;
    }
}
