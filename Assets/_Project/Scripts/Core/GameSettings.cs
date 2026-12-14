using System;
using UnityEngine;

/// <summary>
/// Persistent player preferences backed by PlayerPrefs.
/// </summary>
public static class GameSettings
{
    const string KeyMusicVol = "SV_MusicVol";
    const string KeySfxVol = "SV_SfxVol";
    const string KeyMouseSens = "SV_MouseSens_v2";
    const string KeyInvertY = "SV_InvertY";
    const string KeyShowOrbits = "SV_ShowOrbits";
    const string KeyUnlimitedBoost = "SV_UnlimitedBoost";
    const string KeyQuality = "SV_Quality";

    public static event Action OnSettingsChanged;

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(KeyMusicVol, 0.7f);
        set { PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(KeySfxVol, 0.85f);
        set { PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static float MouseSensitivity
    {
        get => PlayerPrefs.GetFloat(KeyMouseSens, 0.35f);
        set { PlayerPrefs.SetFloat(KeyMouseSens, Mathf.Clamp(value, 0.1f, 1.5f)); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static bool InvertY
    {
        get => PlayerPrefs.GetInt(KeyInvertY, 0) == 1;
        set { PlayerPrefs.SetInt(KeyInvertY, value ? 1 : 0); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static bool ShowOrbits
    {
        get => PlayerPrefs.GetInt(KeyShowOrbits, 1) == 1;
        set { PlayerPrefs.SetInt(KeyShowOrbits, value ? 1 : 0); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static bool UnlimitedBoost
    {
        get => PlayerPrefs.GetInt(KeyUnlimitedBoost, 0) == 1;
        set { PlayerPrefs.SetInt(KeyUnlimitedBoost, value ? 1 : 0); PlayerPrefs.Save(); OnSettingsChanged?.Invoke(); }
    }

    public static int QualityLevel
    {
        get => PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
        set
        {
            int clamped = Mathf.Clamp(value, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            PlayerPrefs.SetInt(KeyQuality, clamped);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(clamped, true);
            OnSettingsChanged?.Invoke();
        }
    }

    public static void ApplyAll()
    {
        if (PlayerPrefs.HasKey(KeyQuality))
        {
            int q = Mathf.Clamp(QualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            if (QualitySettings.GetQualityLevel() != q)
                QualitySettings.SetQualityLevel(q, true);
        }
        OnSettingsChanged?.Invoke();
    }
}
