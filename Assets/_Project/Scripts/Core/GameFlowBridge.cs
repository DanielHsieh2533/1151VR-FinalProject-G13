using UnityEngine;

/// <summary>
/// 掛載於主選單或結算畫面的 Canvas 上，供 Unity Button OnClick 綁定，
/// 避免 DontDestroyOnLoad 導致場景切換後按鈕失去目標參考。
/// </summary>
public class GameFlowBridge : MonoBehaviour
{
    public void OnClickStartNewGame()
    {
        GameManager.Instance?.StartNewGame();
    }

    public void OnClickRestartCurrentLevel()
    {
        GameManager.Instance?.RestartCurrentLevel();
    }

    public void OnClickReturnToMainMenu()
    {
        GameManager.Instance?.ReturnToMainMenu();
    }

    public void OnClickQuitGame()
    {
        GameManager.Instance?.QuitGame();
    }
}