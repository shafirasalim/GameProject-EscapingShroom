using UnityEngine;
using TMPro; 

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [Header("UI")]
    public TextMeshProUGUI scoreText; 

    [Header("Settings")]
    public int currentScore = 0;
    public int pointsPerGem = 1;

    public static event System.Action<int> OnDifficultyIncreased;
    private int lastDifficultyLevel = 0;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        UpdateScoreUI();
    }

    public void AddScore(int amount)
    {
        currentScore += amount;
        UpdateScoreUI();

        int currentLevel = currentScore / 10;

        if (currentLevel > lastDifficultyLevel)
        {
            lastDifficultyLevel = currentLevel;
            OnDifficultyIncreased?.Invoke(currentLevel);
        }
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
            scoreText.text = "SCORE: " + currentScore;
    }

    public void ResetScore()
    {
        currentScore = 0;
        lastDifficultyLevel = 0;
        UpdateScoreUI();
    }
}