using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music")]
    public AudioClip mainMenuMusic;
    public AudioClip gameplayMusic;

    [Header("SFX")]
    public AudioClip jumpSFX;
    public AudioClip coinSFX;
    public AudioClip enemyHitSFX;
    public AudioClip gameOverSFX;
    public AudioClip buttonSFX;
    public AudioClip spawnSFX;

    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Auto-setup AudioSource jika belum di-assign
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }

        // Set volume default ke 100% (tidak ada slider)
        musicSource.volume = 1f;
        sfxSource.volume = 1f;
    }

    private void Start()
    {
        // Play music sesuai scene
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (sceneName == "Menu")
        {
            PlayMusic(mainMenuMusic);
        }
        else if (sceneName == "GamePlay" || sceneName == "SampleScene")
        {
            PlayMusic(gameplayMusic);
        }
    }

    // ===== MUSIC =====
    public void PlayMusic(AudioClip music)
    {
        if (music == null)
        {
            Debug.LogWarning("[AUDIO] Music clip is null!");
            return;
        }

        // Jangan restart music jika sudah playing
        if (musicSource.clip == music && musicSource.isPlaying)
            return;

        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.Play();
        Debug.Log($"[AUDIO] Playing music: {music.name}");
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    // ===== SFX =====
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("[AUDIO] SFX clip is null!");
            return;
        }

        if (sfxSource == null)
        {
            Debug.LogError("[AUDIO] sfxSource is null!");
            return;
        }

        sfxSource.PlayOneShot(clip);
    }

    // ===== Helper Methods (Shortcut) =====
    public void PlayJump() => PlaySFX(jumpSFX);
    public void PlayCoin() => PlaySFX(coinSFX);
    public void PlayEnemyHit() => PlaySFX(enemyHitSFX);
    public void PlayGameOver() => PlaySFX(gameOverSFX);
    public void PlayButton() => PlaySFX(buttonSFX);
    public void PlaySpawn() => PlaySFX(spawnSFX);
}