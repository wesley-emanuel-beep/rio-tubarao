using System;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Animacao por quadros.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnim : MonoBehaviour
    {
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
        public bool playOnEnable = true;
        [Tooltip("Efeito de uma vez so: some ao terminar.")]
        public bool destroyOnEnd;
        [Tooltip("Continua animando com o jogo pausado.")]
        public bool unscaled;
        public Action onEnd;

        float time;
        bool playing;
        SpriteRenderer sr;

        public SpriteRenderer Renderer => sr != null ? sr : (sr = GetComponent<SpriteRenderer>());

        void OnEnable()
        {
            if (!playOnEnable) return;
            time = 0;
            playing = true;
            Apply(0);
        }

        public void Play(Sprite[] f, float framesPerSecond, bool doLoop = true, bool restart = false)
        {
            if (frames == f && playing && !restart) return;
            frames = f;
            fps = framesPerSecond;
            loop = doLoop;
            time = 0;
            playing = true;
            Apply(0);
        }

        /// <summary>Recomeca os quadros atuais.</summary>
        public void Restart()
        {
            time = 0;
            playing = true;
            Apply(0);
        }

        public void SetFrame(int i)
        {
            playing = false;
            Apply(i);
        }

        void Apply(int i)
        {
            if (frames == null || frames.Length == 0) return;
            Renderer.sprite = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
        }

        void Update()
        {
            if (!playing || frames == null || frames.Length == 0 || fps <= 0) return;
            time += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            int i = (int)(time * fps);
            if (i >= frames.Length)
            {
                if (loop) i %= frames.Length;
                else
                {
                    playing = false;
                    Apply(frames.Length - 1);
                    onEnd?.Invoke();
                    if (destroyOnEnd) Destroy(gameObject);
                    return;
                }
            }
            Apply(i);
        }
    }
}
