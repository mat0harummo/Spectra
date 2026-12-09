using UnityEngine;

// Настройки игрока. Сохраняются между запусками.
public static class Settings
{
    public static readonly string[] DifficultyNames = { "Легко", "Нормально", "Сложно" };

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt("music", 1) == 1;
        set => PlayerPrefs.SetInt("music", value ? 1 : 0);
    }

    public static bool SoundOn
    {
        get => PlayerPrefs.GetInt("sound", 1) == 1;
        set => PlayerPrefs.SetInt("sound", value ? 1 : 0);
    }

    // Показывать найденные поверхности и мебель (рамки), см. RoomVisualizer.
    public static bool ShowSurfaces
    {
        get => PlayerPrefs.GetInt("surfaces", 0) == 1;
        set => PlayerPrefs.SetInt("surfaces", value ? 1 : 0);
    }

    // 0 — легко, 1 — нормально, 2 — сложно.
    public static int Difficulty
    {
        get => PlayerPrefs.GetInt("difficulty", 1);
        set => PlayerPrefs.SetInt("difficulty", Mathf.Clamp(value, 0, 2));
    }

    public static string OnOff(bool value) => value ? "вкл" : "выкл";
}
