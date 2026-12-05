using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Toca os efeitos e a musica pelo nome do clipe.</summary>
    public class AudioManager : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public string name;
            public AudioClip clip;
        }

        public AudioSource effects;
        public AudioSource music;
        public Entry[] clips;

        public static AudioManager I { get; private set; }
        readonly Dictionary<string, AudioClip> map = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();

        void Awake()
        {
            I = this;
            foreach (var e in clips)
                if (e.clip != null) map[e.name] = e.clip;
            AudioListener.volume = Sfx.Muted ? 0 : 1;
        }

        public void Play(string name, float volume)
        {
            if (string.IsNullOrEmpty(name) || !map.TryGetValue(name, out var c)) return;
            // evita empilhar o mesmo som no mesmo instante
            if (last.TryGetValue(name, out var t) && Time.unscaledTime - t < 0.05f) return;
            last[name] = Time.unscaledTime;
            effects.PlayOneShot(c, volume);
        }

        public void PlayMusic(string name)
        {
            map.TryGetValue(name ?? "", out var c);
            if (music.clip == c && (c == null || music.isPlaying)) return;
            music.clip = c;
            if (c == null) { music.Stop(); return; }
#if !UNITY_WEBGL || UNITY_EDITOR
            if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
#endif
            music.Play();
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        // espera o clipe carregar antes de tocar (no WebGL o navegador carrega sozinho)
        void Update()
        {
            if (music.clip != null && !music.isPlaying && music.clip.loadState == AudioDataLoadState.Loaded)
                music.Play();
        }
#endif
    }
}
