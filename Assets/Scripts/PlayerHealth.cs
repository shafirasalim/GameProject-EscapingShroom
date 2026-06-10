using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 3;
    private int currentHealth;

    [Header("UI & Visual")]
    public HealthUI healthUI;
    public GameObject gameOverPanel;
    private SpriteRenderer spriteRenderer;

    [Header("Audio")]
    public AudioClip customHitSFX;

    [Header("Settings")]
    public float hitCooldown = 1f;
    private bool isInvincible = false;

    public static event Action OnPlayerDied;

    void Start()
    {
        currentHealth = maxHealth;

        if (healthUI != null)
            healthUI.SetMaxHearts(maxHealth);

        spriteRenderer = GetComponent<SpriteRenderer>();
    }

 
    private void OnEnable()
    {
        if (Time.timeScale != 1f)
        {
            Debug.LogWarning("[PLAYER] Time.timeScale was " + Time.timeScale + ", forcing to 1!");
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f; // Reset physics timestep juga
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Enemy enemy = collision.GetComponent<Enemy>();
        if (enemy != null)
        {
            TakeDamage(enemy.damage);
        }
    }

    private void TakeDamage(int damage)
    {
        if (isInvincible) return;

        currentHealth -= damage;

        // Mainkan SFX saat kena musuh
        PlayHitSound();

        healthUI.UpdateHearts(currentHealth);
        StartCoroutine(FlashRed());
        StartCoroutine(InvincibleCooldown());

        // === GAME OVER LOGIC ===
        if (currentHealth <= 0)
        {
            TriggerGameOver();
        }
    }

    // === METHOD: Handle Game Over ===
    private void TriggerGameOver()
    {
        Debug.Log("[PLAYER] Game Over! Freezing time...");
        Time.timeScale = 0f;

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameOver();
        }
        OnPlayerDied?.Invoke();
    }

    private void PlayHitSound()
    {
        if (customHitSFX != null)
        {
            AudioManager.Instance?.PlaySFX(customHitSFX);
            return;
        }

        if (AudioManager.Instance != null && AudioManager.Instance.enemyHitSFX != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyHitSFX);
            return;
        }
    }

    private IEnumerator FlashRed()
    {
        Color originalColor = spriteRenderer.color;
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = originalColor;
    }

    private IEnumerator InvincibleCooldown()
    {
        isInvincible = true;
        float duration = hitCooldown;
        float flashRate = 0.1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            spriteRenderer.enabled = !spriteRenderer.enabled;
            yield return new WaitForSeconds(flashRate);
            elapsed += flashRate;
        }

        spriteRenderer.enabled = true;
        isInvincible = false;
    }

    public void Heal(int amount)
    {
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        if (healthUI != null)
        {
            healthUI.UpdateHearts(currentHealth);
        }
    }

    public int GetCurrentHealth() => currentHealth;
    public bool IsAlive() => currentHealth > 0;
}