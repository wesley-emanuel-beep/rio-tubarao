using UnityEngine;

namespace RioTubarao
{
    /// <summary>Cortina de tela cheia: abre do escuro em degraus e faz o clarao branco.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ScreenFade : MonoBehaviour
    {
        public static ScreenFade I;
        public Color fadeColor = new Color(0.03f, 0.067f, 0.106f, 1f);
        public float duration = 0.32f;
        [Range(2, 8)] public int steps = 5;
        SpriteRenderer sr;
        float t, dur;
        Color col;
        float startAlpha;

        void Awake()
        {
            I = this;
            sr = GetComponent<SpriteRenderer>();
            sr.enabled = false;
        }

        /// <summary>A tela abre a partir do escuro.</summary>
        public static void FadeIn()
        {
            if (I == null) return;
            I.Begin(I.fadeColor, 1f, I.duration);
        }

        public static void FlashWhite(float alpha = 0.55f, float duration = 0.12f)
        {
            if (I == null) return;
            I.Begin(Color.white, alpha, duration);
        }

        void Begin(Color c, float a, float d)
        {
            col = c;
            startAlpha = a;
            dur = t = d;
            Apply();
        }

        void Update()
        {
            if (t <= 0) return;
            t -= Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            float k = Mathf.Clamp01(t / dur);
            k = Mathf.Ceil(k * steps) / steps;
            sr.enabled = k > 0;
            sr.color = new Color(col.r, col.g, col.b, startAlpha * k);
        }
    }
}
