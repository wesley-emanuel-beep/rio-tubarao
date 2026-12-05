using UnityEngine;

namespace RioTubarao
{
    /// <summary>Tremor da camera em pixels inteiros.</summary>
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake I;
        [Tooltip("Liga ou desliga o tremor.")] public bool enabledByPlayer = true;
        Vector3 basePos;
        float t, dur, amt;

        void Awake()
        {
            I = this;
            basePos = transform.localPosition;
        }

        public static void Shake(float px, float duration = 0.25f)
        {
            if (I == null || !I.enabledByPlayer) return;
            // um tremor maior nao e cortado por um menor
            float left = I.dur > 0 ? I.amt * I.t / I.dur : 0;
            if (px < left) return;
            I.amt = px;
            I.dur = I.t = duration;
        }

        void LateUpdate()
        {
            if (t <= 0) return;
            t -= Time.unscaledDeltaTime;
            float a = amt * Mathf.Max(0, t) / dur;
            var off = new Vector3(Mathf.Round(Random.Range(-a, a)), Mathf.Round(Random.Range(-a, a)), 0) / Px.PPU;
            transform.localPosition = t > 0 ? basePos + off : basePos;
        }
    }
}
