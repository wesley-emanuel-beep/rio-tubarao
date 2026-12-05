using UnityEngine;

namespace RioTubarao
{
    /// <summary>Lixo boiando (prefab): desce com a correnteza da direita para a esquerda e desvia do pier.</summary>
    public class FloatingItem : MonoBehaviour
    {
        public SpriteAnim anim;

        [HideInInspector] public ItemData data;
        [HideInInspector] public int wave = -1;
        [HideInInspector] public Vector2 pos;
        [HideInInspector] public Vector2 push;   // impulso inicial (saida do bueiro)
        [HideInInspector] public bool towed;
        [HideInInspector] public Vector2 halfSize;
        float seed, popT;
        const float PopDur = 0.3f;

        /// <summary>Surge estourando (lixo cuspido pelo bueiro).</summary>
        public void PopIn() => popT = PopDur;

        public bool IsTire => data != null && data.bin == Bin.Pier;

        public void Init(ItemData d, Vector2 p)
        {
            data = d;
            pos = p;
            towed = false;
            push = Vector2.zero;
            wave = -1;
            seed = Random.value * 10f;
            popT = 0;
            transform.localScale = Vector3.one;
            anim.Play(d.floating, 2, true, true);
            var r = d.floating[0].rect;
            halfSize = new Vector2(r.width / 2f - 5, r.height / 2f - 4);
            gameObject.SetActive(true);
            Place();
        }

        public void Tick(float current, Rect pier)
        {
            float dt = Time.deltaTime;
            if (!towed)
            {
                pos.x -= current * dt;
                pos += push * dt;
                push = Vector2.MoveTowards(push, Vector2.zero, 30 * dt);
                pos.y += Mathf.Sin(Time.time * 0.9f + seed) * 2f * dt;
                AvoidPier(pier, dt);
                pos.y = Mathf.Clamp(pos.y, 42, 150);
            }
            Place();
        }

        /// <summary>
        /// A agua contorna as estacas: o lixo que chega na altura do pier escorrega para baixo dele,
        /// onde a canoa alcanca.
        /// </summary>
        void AvoidPier(Rect pier, float dt)
        {
            float clearY = pier.yMax + halfSize.y + 3;
            if (pos.y >= clearY) return;
            if (pos.x > pier.xMax + halfSize.x + 24 || pos.x < pier.xMin - halfSize.x) return;
            pos.y = Mathf.MoveTowards(pos.y, clearY, 30 * dt);
            // encostado nas estacas, espera descer antes de seguir
            if (pos.x < pier.xMax + halfSize.x + 2 && pos.y < clearY - 1)
                pos.x = Mathf.Max(pos.x, pier.xMax + halfSize.x + 2);
        }

        void Place()
        {
            if (popT > 0)
            {
                popT -= Time.deltaTime;
                float t = 1 - Mathf.Max(0, popT) / PopDur;
                float s = t < 0.5f ? Mathf.Lerp(0.3f, 1.3f, t / 0.5f) : Mathf.Lerp(1.3f, 1f, (t - 0.5f) / 0.5f);
                transform.localScale = new Vector3(s, s, 1);
            }
            Px.Place(transform, pos.x, pos.y);
            anim.Renderer.sortingOrder = 100 + Mathf.RoundToInt(pos.y);
        }
    }
}
