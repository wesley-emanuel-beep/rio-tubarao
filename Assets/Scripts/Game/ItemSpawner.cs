using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>
    /// Solta o lixo rio acima, pelos bueiros e nas ondas da chuva; recolhe o que encosta na canoa,
    /// conta o que escapa pela esquerda e mostra o nome do lixo mais proximo.
    /// </summary>
    public class ItemSpawner : MonoBehaviour
    {
        [Header("Prefabs e cena")]
        public FloatingItem itemPrefab;
        public SpriteAnim gushPrefab;
        public CanoeController canoe;
        [Tooltip("Marca no pier onde o pneu e entregue.")]
        public Transform dropZone;
        [Tooltip("Nome do lixo que aparece quando a canoa chega perto.")]
        public PixelText nameLabel;
        [Tooltip("Respingo quando o lixo do bueiro cai na agua.")]
        public SpriteAnim splashPrefab;

        [Header("Regras (px)")]
        public int[] bueiros = { 72, 168, 252 };
        public float bueiroMouthY = 36;
        public float nameRange = 56;
        public float deliverRadius = 14;
        public float waveCurrentBoost = 1.25f;
        [Tooltip("Intervalo minimo entre duas ondas, em segundos.")]
        public float minWaveGap = 30f;

        [Header("Item secreto")]
        public ItemData secretItem;
        [Tooltip("Chance de cada lixo novo ser o item secreto (1 em N).")]
        public int secretOneIn = 400;
        [Tooltip("Lixos que a fase precisa ter soltado antes do secreto poder aparecer.")]
        public int secretAfterSpawns = 15;
        int spawnedCount;
        bool secretOut;

        PhaseData phase;
        GameFlow game;
        public readonly List<FloatingItem> active = new List<FloatingItem>();
        readonly Stack<FloatingItem> free = new Stack<FloatingItem>();
        readonly List<GameObject> gushes = new List<GameObject>();
        float timer, bueiroTimer, elapsed, waveFloor;
        int waveIndex;
        public int WavesStarted => waveIndex;
        readonly int[] waveLeft = new int[8];
        readonly bool[] waveSpawned = new bool[8];
        bool tireOut;

        public Vector2 DropZonePx => Px.Of(dropZone);

        public void Begin(GameFlow g, PhaseData p)
        {
            game = g;
            phase = p;
            StopAllCoroutines();
            foreach (var it in active.ToArray()) Remove(it);
            foreach (var go in gushes) if (go != null) Destroy(go);
            gushes.Clear();
            System.Array.Clear(waveLeft, 0, waveLeft.Length);
            System.Array.Clear(waveSpawned, 0, waveSpawned.Length);
            waveIndex = 0;
            elapsed = 0;
            waveFloor = 0;
            spawnedCount = 0;
            secretOut = false;
            tireOut = false;
            timer = 2.5f;
            bueiroTimer = p.bueiroInterval * 0.6f;
            nameLabel.gameObject.SetActive(false);
        }

        public bool Ready => phase != null && game != null;

        public float Current => phase.current * (game.InWave ? waveCurrentBoost : 1f);

        public void Tick()
        {
            float dt = Time.deltaTime;
            elapsed += dt;

            timer -= dt;
            if (timer <= 0 && active.Count < phase.maxFloating)
            {
                timer = phase.spawnInterval * Random.Range(0.75f, 1.25f);
                Spawn(Pick(), new Vector2(334, Random.Range(50f, 146f)));
            }

            if (phase.bueiros)
            {
                bueiroTimer -= dt;
                if (bueiroTimer <= 0)
                {
                    bueiroTimer = phase.bueiroInterval * Random.Range(0.8f, 1.2f);
                    StartCoroutine(BueiroBurst(bueiros[Random.Range(0, bueiros.Length)]));
                }
            }

            if (phase.waveTimes != null && waveIndex < phase.waveTimes.Length && elapsed >= Mathf.Max(phase.waveTimes[waveIndex], waveFloor))
                StartNextWave();

            float cur = Current;
            var drop = DropZonePx;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var it = active[i];
                it.Tick(cur, canoe.pier);
                if (it.towed)
                {
                    if (Vector2.Distance(it.pos, drop) < deliverRadius)
                    {
                        canoe.towed = null;
                        Remove(it);
                        game.OnTireDelivered(it.pos);
                    }
                    continue;
                }
                if (it.pos.x < -14)
                {
                    Remove(it);
                    game.OnEscaped(it);
                    continue;
                }
                if (!canoe.Touches(it.pos, it.halfSize.x, it.halfSize.y)) continue;
                if (it.IsTire)
                {
                    if (canoe.towed == null)
                    {
                        it.towed = true;
                        canoe.towed = it;
                        game.OnTireHooked(it);
                    }
                }
                else if (game.Sorting.CanTake)
                {
                    Remove(it);
                    game.OnCollected(it);
                }
                else game.OnQueueFull();
            }
            UpdateNameLabel();
        }

        void UpdateNameLabel()
        {
            FloatingItem near = null;
            float best = nameRange;
            foreach (var it in active)
            {
                if (it.towed) continue;
                float d = Vector2.Distance(it.pos, canoe.pos);
                if (d < best) { best = d; near = it; }
            }
            nameLabel.gameObject.SetActive(near != null);
            if (near == null) return;
            nameLabel.Set(near.data.displayName);
            Px.Place(nameLabel.transform, near.pos.x, near.pos.y - near.halfSize.y - 12);
        }

        void StartNextWave()
        {
            StartCoroutine(Wave(waveIndex));
            waveIndex++;
            waveFloor = elapsed + minWaveGap;
        }

        bool WaveRunning => waveIndex > 0 && !waveSpawned[waveIndex - 1];

        /// <summary>Gatilho por lixo recolhido: adianta a proxima onda ou solta uma rajada rio acima.</summary>
        public void Surge()
        {
            if (phase.waveTimes != null && phase.waveTimes.Length > 0)
            {
                if (waveIndex < phase.waveTimes.Length && !WaveRunning && !game.InWave) StartNextWave();
                return;
            }
            if (phase.bueiros && Random.value < 0.5f) StartCoroutine(BueiroBurst(bueiros[Random.Range(0, bueiros.Length)]));
            else StartCoroutine(Rush());
        }

        System.Collections.IEnumerator Rush()
        {
            float y = Random.Range(60f, 136f);
            for (int k = 0; k < phase.surgeSize; k++)
            {
                if (active.Count < phase.maxFloating + 4)
                    Spawn(Pick(), new Vector2(334 + Random.Range(0f, 8f), Mathf.Clamp(y + Random.Range(-14f, 14f), 50, 146)));
                yield return new WaitForSeconds(0.45f);
            }
        }

        ItemData Pick()
        {
            spawnedCount++;
            if (secretItem != null && !secretOut && spawnedCount > secretAfterSpawns && Random.Range(0, secretOneIn) == 0)
            {
                secretOut = true;
                return secretItem;
            }
            // os itens novos da fase aparecem mais vezes
            var fresh = phase.items.Where(d => d.firstPhase == phase.index).ToList();
            if (fresh.Count > 0 && Random.value < 0.45f) return fresh[Random.Range(0, fresh.Count)];
            return phase.items[Random.Range(0, phase.items.Length)];
        }

        public FloatingItem Spawn(ItemData d, Vector2 p, int wave = -1)
        {
            var it = free.Count > 0 ? free.Pop() : Instantiate(itemPrefab, transform);
            it.Init(d, p);
            it.wave = wave;
            if (wave >= 0) waveLeft[wave]++;
            active.Add(it);
            if (it.IsTire) tireOut = true;
            return it;
        }

        void Remove(FloatingItem it)
        {
            active.Remove(it);
            if (it.wave >= 0) waveLeft[it.wave]--;
            if (it.IsTire) tireOut = false;
            if (it.data == secretItem) secretOut = false;
            if (canoe.towed == it) canoe.towed = null;
            it.gameObject.SetActive(false);
            free.Push(it);
        }

        System.Collections.IEnumerator BueiroBurst(int bx)
        {
            var gush = Instantiate(gushPrefab, transform);
            Px.Place(gush.transform, bx, bueiroMouthY);
            gushes.Add(gush.gameObject);
            Sfx.Play("bueiro");
            for (int k = 0; k < 3; k++)
            {
                yield return new WaitForSeconds(0.6f);
                var it = Spawn(Pick(), new Vector2(bx + Random.Range(-3f, 3f), 44));
                it.push = new Vector2(Random.Range(-6f, 6f), Random.Range(14f, 22f));
                it.PopIn();
                if (splashPrefab != null)
                {
                    var fx = Instantiate(splashPrefab, transform);
                    Px.Place(fx.transform, it.pos.x, it.pos.y + 4);
                }
            }
            yield return new WaitForSeconds(0.8f);
            gushes.Remove(gush.gameObject);
            if (gush != null) Destroy(gush.gameObject);
        }

        System.Collections.IEnumerator Wave(int w)
        {
            game.OnWaveStart(w);
            if (phase.tire != null && !tireOut) Spawn(phase.tire, new Vector2(334, Random.Range(80f, 130f)), w);
            for (int k = 0; k < phase.waveSize; k++)
            {
                Spawn(Pick(), new Vector2(334 + Random.Range(0f, 10f), Random.Range(50f, 146f)), w);
                yield return new WaitForSeconds(0.7f);
            }
            waveSpawned[w] = true;
        }

        public bool WaveCleared(int w) => w < waveIndex && waveSpawned[w] && waveLeft[w] <= 0;
    }
}
