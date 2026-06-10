using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI highScoreText;

    [Header("Scene")]
    public string gameSceneName = "GamePlay";

    void Start()
    {
        Time.timeScale = 1f;

        // Play main menu music
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusic(AudioManager.Instance.mainMenuMusic);
        }

        // Update high score display
        UpdateHighScoreDisplay();
    }

    // --- BUTTON ACTIONS ---

    public void PlayGame()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonSFX);
        }
        SceneManager.LoadScene(gameSceneName);
    }

    public void RetryGame()
    {
        Debug.Log("[MENU] Retry clicked! Unfreezing time...");
        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonSFX);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMenu()
    {
        Debug.Log("[MENU] Back to Menu clicked! Unfreezing time...");
        Time.timeScale = 1f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buttonSFX);
        }

        SceneManager.LoadScene("Menu");
    }

    // --- HIGH SCORE ---
    private void UpdateHighScoreDisplay()
    {
        if (highScoreText != null && SessionHighScore.Instance != null)
        {
            highScoreText.text = "HIGH SCORE: " + SessionHighScore.Instance.currentHighScore;
        }
    }
}