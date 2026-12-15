using System;
using UnityEngine;

namespace EntreLasSombras.MainMenu
{
    /// <summary>Player options stored on this device (PlayerPrefs).</summary>
    public static class MenuSettings
    {
        const string ReduceFlashesKey = "ELS.ReduceFlashes";
        const string AmbientVolumeKey = "ELS.AmbientVolume";

        /// <summary>Set to 1 by the save system once a game exists; enables "Continuar".</summary>
        public const string HasSaveKey = "ELS.HasSave";

        public static event Action Changed;

        public static bool ReduceFlashes
        {
            get => PlayerPrefs.GetInt(ReduceFlashesKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ReduceFlashesKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>0..1 multiplier for rain and thunder.</summary>
        public static float AmbientVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(AmbientVolumeKey, 0.8f));
            set
            {
                PlayerPrefs.SetFloat(AmbientVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        const string MusicVolumeKey = "ELS.MusicVolume";

        /// <summary>0..1 multiplier for the menu music, separate from ambience.</summary>
        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 0.8f));
            set
            {
                PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool HasSave => PlayerPrefs.GetInt(HasSaveKey, 0) == 1;
    }
}
