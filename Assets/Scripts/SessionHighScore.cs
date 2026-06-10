using UnityEngine;

public class SessionHighScore : MonoBehaviour
{
    public static SessionHighScore Instance { get; private set; }
    public int currentHighScore = 0;
    private const string HIGH_SCORE_KEY = "HighScore";

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Load high score yang tersimpan
        LoadHighScore();
    }

    public bool CheckAndSetHighScore(int score)
    {
        if (score > currentHighScore)
        {
            currentHighScore = score;
            SaveHighScore(); // Auto save saat ada high score baru
            return true;
        }
        return false;
    }

    private void SaveHighScore()
    {
        PlayerPrefs.SetInt(HIGH_SCORE_KEY, currentHighScore);
        PlayerPrefs.Save();
        Debug.Log("High Score Saved: " + currentHighScore);
    }

    private void LoadHighScore()
    {
        currentHighScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);
        Debug.Log("High Score Loaded: " + currentHighScore);
    }

    // Optional: Method untuk reset high score
    public void ResetHighScore()
    {
        PlayerPrefs.DeleteKey(HIGH_SCORE_KEY);
        currentHighScore = 0;
    }
}