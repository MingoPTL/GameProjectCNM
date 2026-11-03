using UnityEngine;

namespace ForestSurvival
{
    public static class GamePreferences
    {
        const string VolumeKey = "ForestSurvival.MasterVolume";
        const string SensitivityKey = "ForestSurvival.MouseSensitivity";
        public static float Volume { get; private set; } = 1f;
        public static float Sensitivity { get; private set; } = 1f;

        public static void Load()
        {
            GameLanguage.Load();
            Set(PlayerPrefs.GetFloat(VolumeKey, 1f), PlayerPrefs.GetFloat(SensitivityKey, 1f));
        }

        public static void Set(float volume, float sensitivity)
        {
            Volume = Mathf.Clamp01(float.IsNaN(volume) ? 1f : volume);
            Sensitivity = Mathf.Clamp(float.IsNaN(sensitivity) ? 1f : sensitivity, .25f, 3f);
            AudioListener.volume = Volume;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            PlayerPrefs.SetFloat(SensitivityKey, Sensitivity);
            PlayerPrefs.Save();
        }
    }
}
