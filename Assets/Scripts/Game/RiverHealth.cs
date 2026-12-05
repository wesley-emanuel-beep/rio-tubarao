using System;
using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>
    /// Saude do rio (0 a 100) e a agua: turva ate 33, normal ate 66, limpa acima.
    /// Na agua limpa os peixes aparecem.
    /// </summary>
    public class RiverHealth : MonoBehaviour
    {
        [Tooltip("Agua atual.")] public SpriteRenderer under;
        [Tooltip("Agua do estado novo durante a transicao (por cima).")] public SpriteRenderer over;
        public Sprite[] turva, normal, limpa;
        public float fps = 4f;
        public AmbientFish[] fishes;

        public float Value { get; private set; } = 50;
        public event Action<float, string> Changed;
        public readonly Dictionary<string, float> losses = new Dictionary<string, float>();

        string shown, target;
        float fade = 1;

        public static string StateOf(float v) => v >= 67 ? "limpa" : v >= 34 ? "normal" : "turva";
        public string State => StateOf(Value);

        public void ResetHealth(float start = 50)
        {
            Value = start;
            losses.Clear();
            shown = target = State;
            fade = 1;
            over.enabled = false;
            foreach (var f in fishes) f.ResetFish();
            Changed?.Invoke(Value, null);
        }

        Sprite Frame(string state, int i)
        {
            var arr = state == "limpa" ? limpa : state == "normal" ? normal : turva;
            return arr != null && arr.Length > 0 ? arr[i % arr.Length] : null;
        }

        public void Add(float delta, string reason = null)
        {
            float before = Value;
            Value = Mathf.Clamp(Value + delta, 0, 100);
            if (delta < 0 && reason != null)
            {
                losses.TryGetValue(reason, out var l);
                losses[reason] = l + (before - Value);
            }
            Changed?.Invoke(Value, reason);
        }

        void Update()
        {
            if (shown == null) shown = target = State;
            int f = (int)(Time.time * fps);
            var st = State;
            if (st != target && fade >= 1)
            {
                target = st;
                fade = 0;
                over.enabled = true;
            }
            under.sprite = Frame(shown, f);
            if (fade < 1)
            {
                fade = Mathf.Min(1, fade + Time.deltaTime / 0.5f);
                over.sprite = Frame(target, f);
                over.color = new Color(1, 1, 1, fade);
                if (fade >= 1)
                {
                    shown = target;
                    under.sprite = Frame(shown, f);
                    over.enabled = false;
                }
            }
            foreach (var fish in fishes) fish.visibleTarget = shown == "limpa" ? 1 : 0;
        }
    }
}
