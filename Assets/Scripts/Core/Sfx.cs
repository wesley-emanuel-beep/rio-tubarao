using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Atalho para o AudioManager da cena.</summary>
    public static class Sfx
    {
        public static bool Muted
        {
            get => PlayerPrefs.GetInt("mudo", 0) == 1;
            set
            {
                PlayerPrefs.SetInt("mudo", value ? 1 : 0);
                AudioListener.volume = value ? 0 : 1;
            }
        }

        public static void Play(string name, float volume = 0.8f) => AudioManager.I?.Play(name, volume);
        public static void Music(string name) => AudioManager.I?.PlayMusic(name);
    }
}
