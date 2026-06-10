using UnityEngine;
using System;

public static class SaveSystem
{
    private const string KEY_HAS_SAVE = "HasSave";
    private const string KEY_SCORE = "PlayerScore";
    private const string KEY_POS_X = "PlayerPosX";
    private const string KEY_POS_Y = "PlayerPosY";
    private const string KEY_POS_Z = "PlayerPosZ";
    private const string KEY_HEALTH = "PlayerHealth";
    private const string KEY_MAX_HEALTH = "PlayerMaxHealth";
    private const string KEY_DIFFICULTY = "GameDifficulty";

    [Serializable]
    public struct PlayerData
    {
        public int score;
        public float posX, posY, posZ;
        public int currentHealth, maxHealth;
        public int difficultyLevel;
        public long lastPlayedTimestamp;
    }

    public static void SavePlayerData(PlayerData data)
    {
        PlayerPrefs.SetInt(KEY_SCORE, data.score);
        PlayerPrefs.SetFloat(KEY_POS_X, data.posX);
        PlayerPrefs.SetFloat(KEY_POS_Y, data.posY);
        PlayerPrefs.SetFloat(KEY_POS_Z, data.posZ);
        PlayerPrefs.SetInt(KEY_HEALTH, data.currentHealth);
        PlayerPrefs.SetInt(KEY_MAX_HEALTH, data.maxHealth);
        PlayerPrefs.SetInt(KEY_DIFFICULTY, data.difficultyLevel);
        PlayerPrefs.SetInt(KEY_HAS_SAVE, 1);
        PlayerPrefs.Save();

        Debug.Log($"Game saved! Score: {data.score} | HP: {data.currentHealth}/{data.maxHealth}");
    }

    public static PlayerData LoadPlayerData()
    {
        PlayerData data = new PlayerData();

        if (PlayerPrefs.GetInt(KEY_HAS_SAVE, 0) == 1)
        {
            data.score = PlayerPrefs.GetInt(KEY_SCORE, 0);
            data.posX = PlayerPrefs.GetFloat(KEY_POS_X, 0);
            data.posY = PlayerPrefs.GetFloat(KEY_POS_Y, 0);
            data.posZ = PlayerPrefs.GetFloat(KEY_POS_Z, 0);
            data.currentHealth = PlayerPrefs.GetInt(KEY_HEALTH, 3);
            data.maxHealth = PlayerPrefs.GetInt(KEY_MAX_HEALTH, 3);
            data.difficultyLevel = PlayerPrefs.GetInt(KEY_DIFFICULTY, 0);
            data.lastPlayedTimestamp = DateTimeOffset.Now.ToUnixTimeSeconds();

            Debug.Log($"Game loaded! Score: {data.score}");
        }
        else
        {
            data.currentHealth = data.maxHealth = 3;
            data.difficultyLevel = 0;
            Debug.Log("No save found. Starting new game.");
        }

        return data;
    }

    public static bool HasSaveData()
    {
        return PlayerPrefs.GetInt(KEY_HAS_SAVE, 0) == 1;
    }

    public static void DeleteSaveData()
    {
        PlayerPrefs.DeleteKey(KEY_HAS_SAVE);
        PlayerPrefs.DeleteKey(KEY_SCORE);
        PlayerPrefs.DeleteKey(KEY_POS_X);
        PlayerPrefs.DeleteKey(KEY_POS_Y);
        PlayerPrefs.DeleteKey(KEY_POS_Z);
        PlayerPrefs.DeleteKey(KEY_HEALTH);
        PlayerPrefs.DeleteKey(KEY_MAX_HEALTH);
        PlayerPrefs.DeleteKey(KEY_DIFFICULTY);
        PlayerPrefs.Save();
        Debug.Log("Save data deleted.");
    }

    // === HELPER: Quick Save Position ===
    public static void SavePositionOnly(Vector3 position)
    {
        PlayerPrefs.SetFloat(KEY_POS_X, position.x);
        PlayerPrefs.SetFloat(KEY_POS_Y, position.y);
        PlayerPrefs.SetFloat(KEY_POS_Z, position.z);
        PlayerPrefs.Save();
    }

    public static Vector3 LoadPositionOnly()
    {
        return new Vector3(
            PlayerPrefs.GetFloat(KEY_POS_X, 0),
            PlayerPrefs.GetFloat(KEY_POS_Y, 0),
            PlayerPrefs.GetFloat(KEY_POS_Z, 0)
        );
    }
}