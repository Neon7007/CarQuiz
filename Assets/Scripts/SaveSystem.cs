using UnityEngine;

[System.Serializable]
public class PlayerData
{
    public int rating = 100;
    public int coins = 50;
}

public static class SaveSystem
{
    const string Key = "player_data";
    static PlayerData data;

    public static PlayerData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    static void Load()
    {
        string json = PlayerPrefs.GetString(Key, "");
        data = string.IsNullOrEmpty(json) ? new PlayerData() : JsonUtility.FromJson<PlayerData>(json);
    }

    public static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }
}
