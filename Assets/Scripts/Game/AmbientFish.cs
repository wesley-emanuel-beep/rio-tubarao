using UnityEngine;

namespace RioTubarao
{
    /// <summary>Peixe submerso que so aparece quando a agua esta limpa.</summary>
    [RequireComponent(typeof(SpriteAnim))]
    public class AmbientFish : MonoBehaviour
    {
        [Tooltip("Faixa do rio (0 = mais acima).")] public int lane;
        [HideInInspector] public float visibleTarget;
        float alpha, speed, baseY, phase;
        Vector2 pos;
        SpriteAnim anim;

        void Awake()
        {
            anim = GetComponent<SpriteAnim>();
            ResetFish();
        }

        public void ResetFish()
        {
            alpha = 0;
            baseY = 70 + lane * 28 + Random.Range(-6f, 6f);
            pos = new Vector2(Random.Range(40f, 280f), baseY);
            speed = Random.Range(7f, 12f) * (lane % 2 == 0 ? -1 : 1);
            phase = Random.value * 6f;
            if (anim != null) anim.Renderer.color = new Color(1, 1, 1, 0);
        }

        void Update()
        {
            alpha = Mathf.MoveTowards(alpha, visibleTarget, Time.deltaTime * 0.8f);
            pos.x += speed * Time.deltaTime;
            pos.y = baseY + Mathf.Sin(Time.time * 0.6f + phase) * 4f;
            if (pos.x < -20 && speed < 0 || pos.x > 340 && speed > 0)
            {
                speed = -speed;
                baseY = Random.Range(62f, 140f);
            }
            // o sprite olha para a esquerda; vira quando nada para a direita
            anim.Renderer.flipX = speed > 0;
            anim.Renderer.color = new Color(1, 1, 1, alpha);
            Px.Place(transform, pos.x, pos.y);
        }
    }
}
