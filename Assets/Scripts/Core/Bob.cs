using UnityEngine;

namespace RioTubarao
{
    /// <summary>Balanco suave em pixels inteiros.</summary>
    public class Bob : MonoBehaviour
    {
        public float amplitudePx = 2f;
        public float period = 2.4f;
        public float phase;
        Vector3 basePos;
        bool hasBase;

        void OnEnable()
        {
            if (!hasBase) { basePos = transform.localPosition; hasBase = true; }
        }

        void OnDisable()
        {
            if (hasBase) transform.localPosition = basePos;
        }

        void LateUpdate()
        {
            float y = Mathf.Round(Mathf.Sin((Time.unscaledTime / period + phase) * Mathf.PI * 2f) * amplitudePx);
            transform.localPosition = basePos + new Vector3(0, y / Px.PPU, 0);
        }
    }
}
