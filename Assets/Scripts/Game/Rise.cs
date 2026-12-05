using UnityEngine;

namespace RioTubarao
{
    /// <summary>Numero que sobe e some (+50).</summary>
    [RequireComponent(typeof(PixelText))]
    public class Rise : MonoBehaviour
    {
        public float speed = 14f, hold = 0.5f, fade = 0.4f;
        PixelText text;
        Vector2 start;
        float life;

        public void Show(Vector2 px, string s, Color c)
        {
            text = GetComponent<PixelText>();
            text.Set(s);
            text.SetColor(c);
            start = px;
            Px.Place(transform, px.x, px.y);
        }

        void Update()
        {
            life += Time.deltaTime;
            // sobe rapido e desacelera; nasce um pouco maior
            float y = start.y - speed * 1.4f * (1 - Mathf.Exp(-life * 5f));
            Px.Place(transform, start.x, y);
            float s = life < 0.08f ? 1.5f : life < 0.14f ? 1.2f : 1f;
            transform.localScale = new Vector3(s, s, 1);
            if (life > hold) text.SetAlpha((int)(life * 16) % 2 == 0 ? 1 - (life - hold) / fade : 0.25f);
            if (life > hold + fade) Destroy(gameObject);
        }
    }
}
