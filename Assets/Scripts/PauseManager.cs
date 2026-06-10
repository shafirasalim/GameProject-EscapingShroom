using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    public GameObject pauseMenuUI;
    public GameObject pauseButton;  // ← TAMBAHKAN: Reference ke tombol pause di UI
    private bool isPaused = false;

    [Header("Scene Names")]
    public string menuSceneName = "Menu";

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    // === METHOD BARU: Toggle pause (bisa dipanggil dari UI Button) ===
    public void TogglePause()
    {
        if (isPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);

        // Sembunyikan tombol pause saat menu pause aktif
        if (pauseButton != null)
        {
            pauseButton.SetActive(false);
        }

        Time.timeScale = 0f;
        isPaused = true;
        Debug.Log("[PAUSE] Game paused");
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);

        // Tampilkan kembali tombol pause saat game dilanjutkan
        if (pauseButton != null)
        {
            pauseButton.SetActive(true);
        }

        Time.timeScale = 1f;
        isPaused = false;
        Debug.Log("[PAUSE] Game resumed");
    }

    // === RESTART GAME ===
    public void RestartGame()
    {
        Debug.Log("[PAUSE] Restart clicked!");
        Time.timeScale = 1f;
        pauseMenuUI.SetActive(false);

        // Tampilkan tombol pause setelah restart
        if (pauseButton != null)
        {
            pauseButton.SetActive(true);
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
        Debug.Log("[PAUSE] Quit clicked! Returning to Menu...");
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
        // Tidak perlu show pauseButton karena scene akan berganti
    }

    public void ExitApplication()
    {
        Debug.Log("[PAUSE] Exit Application clicked!");
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}