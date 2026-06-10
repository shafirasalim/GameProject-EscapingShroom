using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Gem : MonoBehaviour, IItem
{
    // Event ini tetap boleh ada (kalau ada script lain yang butuh), 
    // tapi kita akan pakai cara langsung ke ScoreManager untuk score.
    public static event Action<int> OnGemCollect;

    public int worth = 1; // Default 1 poin (bisa diatur di Inspector per prefab)

    public void Collect()
    {
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(worth);
        }

        OnGemCollect?.Invoke(worth);

        // Mainkan suara coin
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(
                AudioManager.Instance.coinSFX
            );
        }

        Destroy(gameObject);
    }
}