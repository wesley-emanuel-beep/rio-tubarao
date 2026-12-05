using UnityEngine;

namespace RioTubarao
{
    /// <summary>Peixe preso em rede: aguenta 45 s; solta segurando a acao por 1,5 s perto dele.</summary>
    public class RescueTarget : MonoBehaviour
    {
        public float life = 45f, holdTime = 1.5f;
        [Tooltip("Distancia (px) do centro da canoa para poder soltar o peixe.")]
        public Vector2 reach = new Vector2(34, 18);
        public SpriteAnim net, alert;
        public SpriteRenderer ring;
        public Sprite[] ringFrames;
        public PixelText prompt;

        [HideInInspector] public Vector2 pos;
        [HideInInspector] public float timeLeft;
        [HideInInspector] public bool near, finished;
        float hold;

        public void Init(Vector2 p, bool touch)
        {
            pos = p;
            timeLeft = life;
            Px.Place(transform, p.x, p.y);
            net.Renderer.sortingOrder = 100 + Mathf.RoundToInt(p.y);
            ring.enabled = false;
            prompt.Set(touch ? "SEGURE O BOTÃO" : "SEGURE ESPAÇO");
            prompt.gameObject.SetActive(false);
        }

        /// <summary>Retorna +1 quando resgatado, -1 quando perdido, 0 enquanto continua.</summary>
        public int Tick(CanoeController canoe, bool actionHeld)
        {
            float dt = Time.deltaTime;
            timeLeft -= dt;
            near = Mathf.Abs(canoe.pos.x - pos.x) < reach.x && Mathf.Abs(canoe.pos.y - pos.y) < reach.y;
            if (near && actionHeld) hold += dt;
            else hold = Mathf.Max(0, hold - dt * 2);

            ring.enabled = hold > 0;
            ring.sprite = ringFrames[Mathf.Clamp((int)(hold / holdTime * ringFrames.Length), 0, ringFrames.Length - 1)];
            prompt.gameObject.SetActive(near && hold <= 0);
            // nos ultimos 10 s o alerta pisca
            alert.Renderer.enabled = timeLeft > 10 || (int)(timeLeft * 4) % 2 == 0;

            if (hold >= holdTime) return Finish(true);
            if (timeLeft <= 0) return Finish(false);
            return 0;
        }

        int Finish(bool saved)
        {
            finished = true;
            Destroy(gameObject);
            return saved ? 1 : -1;
        }
    }
}
