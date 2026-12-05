using UnityEngine;

namespace RioTubarao
{
    /// <summary>
    /// Efeitos de impacto: Punch estica e achata, Shake treme, Blink pisca, PopIn surge estourando.
    /// Usa o tempo real, entao funciona com o jogo pausado.
    /// </summary>
    public class Juice : MonoBehaviour
    {
        Vector3 baseScale, basePos;
        bool hasBase;
        float punchT, punchDur, punchAmt;
        float shakeT, shakeDur, shakeAmt;
        float blinkT;
        SpriteRenderer sr;

        void Capture()
        {
            if (hasBase) return;
            baseScale = transform.localScale;
            basePos = transform.localPosition;
            sr = GetComponent<SpriteRenderer>();
            hasBase = true;
        }

        void OnDisable()
        {
            if (!hasBase) return;
            transform.localScale = baseScale;
            transform.localPosition = basePos;
            if (sr != null) sr.enabled = true;
            punchT = shakeT = blinkT = 0;
        }

        /// <summary>Positivo estica na largura primeiro; negativo, na altura.</summary>
        public void Punch(float amount = 0.25f, float duration = 0.22f)
        {
            Capture();
            punchAmt = amount;
            punchDur = punchT = duration;
        }

        public void Shake(float px = 2f, float duration = 0.25f)
        {
            Capture();
            if (shakeT <= 0) basePos = transform.localPosition;
            shakeAmt = px;
            shakeDur = shakeT = duration;
        }

        public void Blink(float duration = 0.4f)
        {
            Capture();
            blinkT = duration;
        }

        /// <summary>Surge do zero ate o tamanho normal, passando um pouco do ponto.</summary>
        public void PopIn(float duration = 0.28f)
        {
            Capture();
            punchAmt = -1f;
            punchDur = punchT = duration;
        }

        void LateUpdate()
        {
            if (!hasBase) return;
            float dt = Time.unscaledDeltaTime;
            if (punchT > 0)
            {
                punchT -= dt;
                float t = 1 - Mathf.Max(0, punchT) / punchDur;
                if (punchAmt <= -1f)
                {
                    // estouro: 0 -> 1,25 -> 0,95 -> 1
                    float s = t < 0.45f ? Mathf.Lerp(0f, 1.25f, t / 0.45f)
                            : t < 0.75f ? Mathf.Lerp(1.25f, 0.95f, (t - 0.45f) / 0.3f)
                            : Mathf.Lerp(0.95f, 1f, (t - 0.75f) / 0.25f);
                    transform.localScale = baseScale * s;
                }
                else
                {
                    float k = punchAmt * (1 - t) * Mathf.Cos(t * Mathf.PI * 2.5f);
                    transform.localScale = new Vector3(baseScale.x * (1 + k), baseScale.y * (1 - k), baseScale.z);
                }
                if (punchT <= 0) transform.localScale = baseScale;
            }
            if (shakeT > 0)
            {
                shakeT -= dt;
                float a = shakeAmt * Mathf.Max(0, shakeT) / shakeDur;
                var off = new Vector3(Mathf.Round(Random.Range(-a, a)), Mathf.Round(Random.Range(-a, a) * 0.5f), 0) / Px.PPU;
                transform.localPosition = shakeT > 0 ? basePos + off : basePos;
            }
            if (blinkT > 0 && sr != null)
            {
                blinkT -= dt;
                sr.enabled = blinkT <= 0 || (int)(blinkT * 14) % 2 == 0;
            }
        }

        /// <summary>Juice do objeto, ou null se ele nao tiver.</summary>
        public static Juice On(Component c) => c != null ? c.GetComponent<Juice>() : null;
    }
}
