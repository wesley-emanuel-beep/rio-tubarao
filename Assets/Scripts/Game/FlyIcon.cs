using System;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Icone que voa em arco: do rio para a fila e da fila para a lixeira.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class FlyIcon : MonoBehaviour
    {
        public float arcPx = 22f;
        Vector2 from, to;
        float t, dur;
        Action onArrive;

        public void Launch(Sprite s, Vector2 fromPx, Vector2 toPx, float duration, Action arrive, float arc = float.NaN)
        {
            GetComponent<SpriteRenderer>().sprite = s;
            from = fromPx;
            to = toPx;
            dur = duration;
            t = 0;
            onArrive = arrive;
            if (!float.IsNaN(arc)) arcPx = arc;
            Place(0);
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            Place(k);
            if (k >= 1)
            {
                onArrive?.Invoke();
                Destroy(gameObject);
            }
        }

        void Place(float k)
        {
            float e = k * k * (3 - 2 * k);
            var p = Vector2.Lerp(from, to, e);
            p.y -= arcPx * 4 * k * (1 - k);
            Px.Place(transform, p.x, p.y);
            float s = 1f + 0.35f * Mathf.Sin(k * Mathf.PI);
            transform.localScale = new Vector3(s, s, 1);
        }
    }
}
