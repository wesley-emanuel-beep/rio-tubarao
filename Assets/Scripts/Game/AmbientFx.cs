using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>Efeitos espalhados pelo rio (brilhos, correnteza, pingos de chuva), com pool do prefab.</summary>
    public class AmbientFx : MonoBehaviour
    {
        public SpriteAnim prefab;
        [Tooltip("Quantos por segundo.")] public float rate = 4f;
        [Tooltip("Area em px (x, y do canto superior esquerdo).")] public Rect area = new Rect(0, 46, 320, 100);
        public int poolSize = 24;
        public float fps = 10f;
        [Tooltip("Deslocamento fixo em px/s.")] public Vector2 drift;
        [Tooltip("Se ligado, desliza junto com a correnteza da fase.")] public ItemSpawner followCurrent;
        public float currentFactor = 1.3f;
        [Tooltip("Opcional: so aparece com o rio acima desta saude.")] public RiverHealth health;
        public float minHealth;
        [Tooltip("Opcional: a quantidade cresce com a saude (rate = rate x saude/100).")] public bool scaleWithHealth;

        class Slot { public SpriteAnim anim; public Vector2 pos; public bool alive; }
        readonly List<Slot> pool = new List<Slot>();
        float acc;

        void Start()
        {
            for (int i = 0; i < poolSize; i++)
            {
                var a = Instantiate(prefab, transform);
                a.playOnEnable = false;
                a.destroyOnEnd = false;
                a.loop = false;
                var s = new Slot { anim = a };
                a.onEnd = () => { s.alive = false; a.gameObject.SetActive(false); };
                a.gameObject.SetActive(false);
                pool.Add(s);
            }
        }

        void OnDisable()
        {
            foreach (var s in pool)
            {
                s.alive = false;
                if (s.anim != null) s.anim.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float r = rate;
            if (health != null)
            {
                if (health.Value < minHealth) r = 0;
                else if (scaleWithHealth) r *= health.Value / 100f;
            }
            acc += r * dt;
            while (acc >= 1f)
            {
                acc -= 1f;
                Spawn();
            }

            var d = drift;
            if (followCurrent != null && followCurrent.Ready) d.x -= followCurrent.Current * currentFactor;
            if (d == Vector2.zero) return;
            foreach (var s in pool)
            {
                if (!s.alive) continue;
                s.pos += d * dt;
                Px.Place(s.anim.transform, s.pos.x, s.pos.y);
            }
        }

        void Spawn()
        {
            foreach (var s in pool)
            {
                if (s.alive) continue;
                s.alive = true;
                s.pos = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
                s.anim.gameObject.SetActive(true);
                Px.Place(s.anim.transform, s.pos.x, s.pos.y);
                s.anim.Play(s.anim.frames, fps, false, true);
                return;
            }
        }
    }
}
