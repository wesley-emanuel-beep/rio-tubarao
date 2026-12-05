using UnityEngine;

namespace RioTubarao
{
    /// <summary>Canoa: 8 direcoes com leve inercia, correnteza da direita para a esquerda, reboque do pneu.</summary>
    public class CanoeController : MonoBehaviour
    {
        [Header("Partes")]
        public SpriteAnim body;
        public SpriteAnim wake;
        public SpriteRenderer shadow;
        public Sprite[] rowFrames, idleFrames;

        [Header("Game feel")]
        [Tooltip("Respingo do remo (prefab) e onde ele nasce.")]
        public SpriteAnim paddleFx;
        public Transform fxRoot;
        public float paddleEvery = 0.4f;
        [Tooltip("Balanco do casco na agua (px).")] public float bobPx = 1f;

        [Header("Movimento (px)")]
        public Vector2 startPos = new Vector2(150, 100);
        public float accel = 230f, drag = 3.4f, maxSpeed = 60f, towSpeed = 40f;
        [Tooltip("Area onde o centro do casco pode ficar.")]
        public Rect bounds = new Rect(26, 46, 268, 103);
        [Tooltip("Pier e estacas: a canoa nao passa por aqui e o lixo desvia.")]
        public Rect pier = new Rect(31, 19, 24, 48);

        [HideInInspector] public Vector2 pos;
        [HideInInspector] public Vector2 vel;
        [HideInInspector] public bool facingLeft;
        [HideInInspector] public float current = 6f;
        [HideInInspector] public FloatingItem towed;
        float paddleT, bobPhase, bumpCd;

        public void ResetCanoe(float riverCurrent)
        {
            pos = startPos;
            vel = Vector2.zero;
            facingLeft = false;
            towed = null;
            current = riverCurrent;
            body.Play(idleFrames, 2);
            Place();
        }

        public void Tick(InputRouter input, bool canMove)
        {
            float dt = Time.deltaTime;
            var move = canMove ? input.Move : Vector2.zero;
            // y da tela cresce para baixo
            vel += new Vector2(move.x, -move.y) * accel * dt;
            vel -= vel * Mathf.Min(1, drag * dt);
            float max = towed != null ? towSpeed : maxSpeed;
            if (vel.magnitude > max) vel = vel.normalized * max;
            pos += vel * dt;
            pos.x -= current * 0.35f * dt;

            pos.x = Mathf.Clamp(pos.x, bounds.xMin, bounds.xMax);
            pos.y = Mathf.Clamp(pos.y, bounds.yMin, bounds.yMax);
            PushOutOfPier();

            bool wasLeft = facingLeft;
            if (vel.x < -6) facingLeft = true;
            else if (vel.x > 6) facingLeft = false;
            if (wasLeft != facingLeft) Juice.On(body)?.Punch(-0.18f, 0.2f);
            bool rowing = move.sqrMagnitude > 0.01f;
            bobPhase += dt * (rowing ? 4.2f : 2.4f);
            if (rowing)
            {
                paddleT -= dt * (towed != null ? 0.7f : 1f);
                if (paddleT <= 0)
                {
                    paddleT = paddleEvery;
                    Splash();
                }
            }
            else paddleT = 0.05f;
            if (rowing) body.Play(rowFrames, towed != null ? 6 : 9);
            else body.Play(idleFrames, 2);

            if (towed != null)
            {
                var target = pos + new Vector2(facingLeft ? 34 : -34, 3);
                towed.pos = Vector2.Lerp(towed.pos, target, 1 - Mathf.Exp(-6 * dt));
            }
            Place();
        }

        void PushOutOfPier()
        {
            var hull = new Rect(pos.x - 22, pos.y - 7, 44, 14);
            if (!hull.Overlaps(pier)) return;
            float right = pier.xMax - hull.xMin;
            float down = pier.yMax - hull.yMin;
            // batida forte nas estacas: so a velocidade contra o pier conta
            float into = right < down ? -vel.x : -vel.y;
            if (into > 28 && Time.time > bumpCd)
            {
                bumpCd = Time.time + 0.5f;
                Juice.On(body)?.Punch(right < down ? -0.22f : 0.22f, 0.22f);
                CameraShake.Shake(1, 0.15f);
            }
            if (right < down)
            {
                pos.x += right;
                vel.x = Mathf.Max(0, vel.x);
            }
            else
            {
                pos.y += down;
                vel.y = Mathf.Max(0, vel.y);
            }
        }

        void Splash()
        {
            if (paddleFx == null || fxRoot == null) return;
            var fx = Instantiate(paddleFx, fxRoot);
            float x = pos.x + (facingLeft ? 9 : -9), y = pos.y + 8;
            Px.Place(fx.transform, x, y);
            fx.Renderer.sortingOrder = 102 + Mathf.RoundToInt(pos.y);
        }

        void Place()
        {
            float x = Mathf.Round(pos.x), y = Mathf.Round(pos.y);
            float bob = Mathf.Round(Mathf.Sin(bobPhase) * bobPx);
            Px.Place(body.transform, x, y + bob);
            body.Renderer.flipX = facingLeft;
            body.Renderer.sortingOrder = 100 + (int)y;
            Px.Place(shadow.transform, x + 2, y + 8);
            Px.Place(wake.transform, facingLeft ? x + 21 : x - 21, y + 1);
            wake.Renderer.flipX = facingLeft;
            wake.Renderer.color = new Color(1, 1, 1, Mathf.Clamp01((vel.magnitude - 8) / 30f));
        }

        /// <summary>O ponto (px) esta encostado no casco?</summary>
        public bool Touches(Vector2 p, float rx, float ry)
        {
            var d = p - pos;
            return Mathf.Abs(d.x) < 22 + rx && Mathf.Abs(d.y) < 7 + ry;
        }
    }
}
