using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class GameController : MonoBehaviour
{
    [Header("UI References")]
    public GameObject gameOverPanel;
    public Button restartButton;
    public ScoreManager scoreManager;

    public TextMeshProUGUI highScoreText;

    void Start()
    {
        // Gameplay Music
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusic(
                AudioManager.Instance.gameplayMusic
            );
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        PlayerHealth.OnPlayerDied += ShowGameOver;

        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        UpdateHighScoreDisplay();
    }

    private void ShowGameOver()
    {
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        // Game Over SFX
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.gameOverSFX
            );
        }

        int finalScore = scoreManager.currentScore;

        if (SessionHighScore.Instance != null)
        {
            SessionHighScore.Instance.CheckAndSetHighScore(finalScore);
        }

        UpdateHighScoreDisplay();

        ObjectSpawner[] spawners = FindObjectsOfType<ObjectSpawner>();
        foreach (var sp in spawners)
            sp.enabled = false;
    }

    private void UpdateHighScoreDisplay()
    {
        if (highScoreText != null && SessionHighScore.Instance != null)
        {
            highScoreText.text =
                "HIGH SCORE: " +
                SessionHighScore.Instance.currentHighScore;
        }
    }

    public void RestartGame()
    {
        // Button SFX
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.buttonSFX
            );
        }

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    private void OnDestroy()
    {
        PlayerHealth.OnPlayerDied -= ShowGameOver;
    }
}