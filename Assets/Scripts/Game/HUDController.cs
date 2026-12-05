using System.Collections.Generic;
using UnityEngine;

namespace RioTubarao
{
    /// <summary>HUD: saude do rio, placar, avisos, lixeiras, fila e controles de toque.</summary>
    public class HUDController : MonoBehaviour
    {
        [System.Serializable]
        public class BinSlot
        {
            public UiButton button;
            [Tooltip("Moldura verde/vermelha que pisca no acerto ou erro.")] public SpriteRenderer flash;
            public SpriteAnim bin;
            [Tooltip("Numero da tecla (some no toque).")] public GameObject number;
            [System.NonSerialized] public float flashTime;
        }

        [Header("Saude do rio")]
        public SpriteRenderer[] healthSegments;
        public Sprite segLimpa, segNormal, segTurva, segVazio;
        public PixelText objective;
        [Tooltip("Painel da saude: treme quando o rio piora.")] public Juice healthPanel;

        [Header("Placar")]
        public PixelText fishText;
        public PixelText scoreText;
        public PixelText timeText;

        [Header("Lixeiras")]
        public BinSlot[] bins = new BinSlot[3];
        public Sprite slotOk, slotErro;
        [Tooltip("Nome da lixeira sob o mouse, ou o primeiro lixo da fila.")]
        public PixelText binLabel;

        [Header("Fila")]
        public SpriteRenderer[] queueSlots;
        public SpriteRenderer[] queueIcons;
        public Sprite slotNormal, slotSel;
        public PixelText comboText;

        [Header("Aviso (toast)")]
        public GameObject toastRoot;
        [Tooltip("Painel 9-slice: a largura acompanha o texto.")] public SpriteRenderer toastPanel;
        public SpriteRenderer toastIcon;
        public PixelText toastLine1, toastLine2;
        public float toastY = 44f;
        public float toastDuration = 3.4f;

        [Header("Alerta de lixo escapando")]
        [Tooltip("Faixa vermelha na borda esquerda do rio.")] public SpriteRenderer edgeAlert;

        [Header("Toque")]
        public GameObject touchRoot;
        public SpriteRenderer joyBase, joyKnob, actionButton;
        public Sprite actionNormal, actionPressed;
        public Vector2 joyRest = new Vector2(34, 140);
        public Rect actionRect = new Rect(280, 132, 32, 32);

        GameFlow game;
        bool touch, actionVisible;
        float toastTime, toastSlide, edgeT, scoreAcc;
        Vector3 toastBase;
        bool hasToastBase;
        int shownScore, targetScore, lastSaved, lastSecond = -1, lastCombo, lastFilled = -1;
        string lastState;
        float[] segBlink;
        Sprite[] segWant;
        bool[] held;
        readonly Queue<(string a, string b, Color ca, Sprite icon)> toastQueue = new Queue<(string, string, Color, Sprite)>();

        public void Init(GameFlow g, bool touchMode)
        {
            game = g;
            touch = touchMode;
            touchRoot.SetActive(touch);
            foreach (var b in bins)
            {
                b.flashTime = 0;
                b.flash.enabled = false;
                if (b.number != null) b.number.SetActive(!touch);
            }
            toastQueue.Clear();
            toastTime = 0;
            if (!hasToastBase) { toastBase = toastRoot.transform.localPosition; hasToastBase = true; }
            toastRoot.transform.localPosition = toastBase;
            toastRoot.SetActive(false);
            actionVisible = false;
            shownScore = targetScore = lastSaved = lastCombo = 0;
            lastSecond = lastFilled = -1;
            lastState = null;
            edgeT = 0;
            if (edgeAlert != null) edgeAlert.enabled = false;
            segBlink = new float[healthSegments.Length];
            segWant = new Sprite[healthSegments.Length];
            held = new bool[queueIcons.Length];
        }

        // posicoes para os icones que voam
        public Vector2 QueueSlotPx(int k) => Px.Of(queueSlots[Mathf.Clamp(k, 0, queueSlots.Length - 1)].transform);
        public Vector2 BinPx(int k) => Px.Of(bins[k].bin.transform);

        /// <summary>Esconde o icone do slot ate o lixo que voa chegar nele.</summary>
        public void HoldQueueIcon(int k)
        {
            if (k < 0 || k >= held.Length) return;
            held[k] = true;
            queueIcons[k].enabled = false;
        }

        public void LandQueueIcon(int k)
        {
            if (k < 0 || k >= held.Length) return;
            held[k] = false;
            queueIcons[k].enabled = true;
            Juice.On(queueSlots[k])?.Punch(0.3f, 0.24f);
        }

        public void ReleaseAllIcons()
        {
            for (int k = 0; k < held.Length; k++) { held[k] = false; queueIcons[k].enabled = true; }
        }

        public void BinCatch(int k) => Juice.On(bins[k].button)?.Punch(-0.3f, 0.26f);

        public void FlashEdge()
        {
            edgeT = 0.7f;
        }

        // saude e placar
        public void SetHealth(float v)
        {
            int filled = Mathf.RoundToInt(v / 10f);
            string st = RiverHealth.StateOf(v);
            var full = st == "limpa" ? segLimpa : st == "normal" ? segNormal : segTurva;
            for (int s = 0; s < healthSegments.Length; s++)
            {
                var want = s < filled ? full : segVazio;
                if (segWant != null)
                {
                    if (lastFilled >= 0 && (s < filled) != (s < lastFilled)) segBlink[s] = 0.5f;
                    segWant[s] = want;
                }
                healthSegments[s].sprite = want;
            }
            // rio piorou de estado: o painel treme
            bool worse = st == "turva" || (st == "normal" && lastState == "limpa");
            if (lastState != null && st != lastState && worse) healthPanel?.Shake(2f, 0.35f);
            lastFilled = filled;
            lastState = st;
        }

        public void SetObjective(string s) => objective.Set(s);

        public void SetStats(int saved, int goal, int score, float time, bool timed)
        {
            fishText.Set(saved + "/" + goal);
            if (saved > lastSaved) Juice.On(fishText)?.Punch(0.35f, 0.3f);
            lastSaved = saved;
            if (score > targetScore) Juice.On(scoreText)?.Punch(0.2f, 0.2f);
            targetScore = score;
            if (timed)
            {
                int t = Mathf.Max(0, Mathf.CeilToInt(time));
                timeText.Set((t / 60) + ":" + (t % 60).ToString("00"));
                timeText.SetColor(t <= 30 && t % 2 == 0 ? Pal.Red : Pal.T1);
                if (t <= 10 && t != lastSecond && lastSecond >= 0) Juice.On(timeText)?.Punch(0.3f, 0.25f);
                lastSecond = t;
            }
            else
            {
                timeText.Set("--:--");
                timeText.SetColor(Pal.T1);
            }
        }

        // lixeiras
        public void BinFeedback(int k, bool ok)
        {
            var b = bins[k];
            b.flashTime = 0.9f;
            b.flash.sprite = ok ? slotOk : slotErro;
            if (ok) b.bin.Play(b.bin.frames, 12, false, true);
            else Juice.On(b.button)?.Shake(2.5f, 0.3f);
        }

        /// <summary>Faz a lixeira certa piscar depois de um erro.</summary>
        public void HintBin(int k)
        {
            bins[k].flashTime = 1.6f;
            bins[k].flash.sprite = slotOk;
        }

        // fila
        public void SetQueue(List<ItemData> q, int combo)
        {
            for (int k = 0; k < queueSlots.Length; k++)
            {
                bool has = k < q.Count;
                queueIcons[k].sprite = has ? q[k].icon : null;
                if (held != null && k < held.Length) queueIcons[k].enabled = !held[k];
                queueSlots[k].sprite = k == 0 && has ? slotSel : slotNormal;
                queueSlots[k].color = has ? Color.white : new Color(0.8f, 0.8f, 0.8f, 1f);
            }
            comboText.Set(combo >= 5 ? "COMBO X2!" : combo >= 2 ? combo + " SEGUIDOS" : "");
            if (combo >= 2 && combo != lastCombo) Juice.On(comboText)?.Punch(combo >= 5 ? 0.4f : 0.25f, 0.3f);
            lastCombo = combo;
        }

        // avisos
        /// <summary>Esconde o aviso atual atras de pausa/resultados.</summary>
        public void SetToastVisible(bool v) => toastRoot.SetActive(v && toastTime > 0);

        public void Toast(string line1, string line2, Color c1, Sprite icon = null, bool urgent = false)
        {
            if (urgent)
            {
                toastQueue.Clear();
                toastTime = 0;
            }
            toastQueue.Enqueue((line1, line2, c1, icon));
        }

        void ShowToast((string a, string b, Color ca, Sprite icon) t)
        {
            bool two = !string.IsNullOrEmpty(t.b);
            int iw = t.icon != null ? (int)t.icon.rect.width + 5 : 0;
            int tw = Mathf.Max(toastLine1.font.Measure(t.a.ToUpperInvariant()),
                               two ? toastLine2.font.Measure(t.b.ToUpperInvariant()) : 0);
            float w = 6 + iw + tw + 6;
            float h = two ? 22 : 14;
            float x0 = Mathf.Round((Px.W - w) / 2f), y0 = toastY;

            toastPanel.size = new Vector2(w / Px.PPU, h / Px.PPU);
            toastPanel.transform.position = Px.ToWorld(x0 + w / 2f, y0 + h / 2f, toastPanel.transform.position.z);

            toastIcon.enabled = t.icon != null;
            if (t.icon != null)
            {
                toastIcon.sprite = t.icon;
                var r = t.icon.rect;
                float top = Mathf.Round(y0 + (h - r.height) / 2f);
                toastIcon.transform.position = Px.ToWorld(x0 + 6 + t.icon.pivot.x, top + (r.height - t.icon.pivot.y));
            }

            toastRoot.transform.localPosition = toastBase;
            toastSlide = 0.22f;
            toastLine1.Set(t.a);
            toastLine1.SetColor(t.ca);
            Px.Place(toastLine1.transform, x0 + 6 + iw, y0 + 5);
            toastLine2.gameObject.SetActive(two);
            if (two)
            {
                toastLine2.Set(t.b);
                Px.Place(toastLine2.transform, x0 + 6 + iw, y0 + 13);
            }
            toastRoot.SetActive(true);
            toastTime = toastDuration;
        }

        // toque
        public void SetActionVisible(bool v) => actionVisible = v;

        void Update()
        {
            if (game == null) return;
            var input = InputRouter.I;

            // hover das lixeiras mostra o nome
            int hover = -1;
            if (input != null && !input.TouchMode)
                for (int k = 0; k < bins.Length; k++)
                    if (bins[k].button.Contains(input.PointerPx)) hover = k;
            var first = game.Sorting?.First;
            if (hover >= 0) binLabel.Set(ItemData.BinName((Bin)hover));
            else binLabel.Set(first != null ? first.displayName + "?" : "");
            binLabel.SetColor(hover >= 0 ? ItemData.BinColor((Bin)hover) : Pal.T1);

            foreach (var b in bins)
            {
                if (b.flashTime > 0)
                {
                    b.flashTime -= Time.unscaledDeltaTime;
                    b.flash.enabled = b.flashTime > 0 && (int)(b.flashTime * 8) % 2 == 0;
                }
                else b.flash.enabled = false;
            }

            // placar rolando ate o valor novo
            if (shownScore != targetScore)
            {
                scoreAcc += Time.unscaledDeltaTime * Mathf.Max(60f, Mathf.Abs(targetScore - shownScore) * 6f);
                int step = (int)scoreAcc;
                scoreAcc -= step;
                shownScore = shownScore < targetScore ? Mathf.Min(targetScore, shownScore + step) : targetScore;
                scoreText.Set(shownScore.ToString());
            }

            // combo x2 troca de cor
            if (game.Sorting != null && game.Sorting.combo >= 5)
                comboText.SetColor((int)(Time.unscaledTime * 8) % 2 == 0 ? Pal.Gold : Pal.Orange);
            else comboText.SetColor(Pal.Gold);

            // segmentos da saude que mudaram piscam
            if (segBlink != null)
                for (int s = 0; s < segBlink.Length; s++)
                {
                    if (segBlink[s] <= 0) continue;
                    segBlink[s] -= Time.unscaledDeltaTime;
                    var want = segWant[s];
                    var alt = want == segVazio ? segTurva : segVazio;
                    healthSegments[s].sprite = segBlink[s] > 0 && (int)(segBlink[s] * 14) % 2 == 0 ? alt : want;
                }

            // aviso desce deslizando
            if (toastSlide > 0)
            {
                toastSlide -= Time.unscaledDeltaTime;
                float k = 1 - Mathf.Max(0, toastSlide) / 0.22f;
                float off = Mathf.Round((1 - k) * (1 - k) * 12f);
                toastRoot.transform.localPosition = toastBase + new Vector3(0, off / Px.PPU, 0);
            }

            // faixa vermelha do lixo que escapou
            if (edgeAlert != null)
            {
                if (edgeT > 0) edgeT -= Time.deltaTime;
                edgeAlert.enabled = edgeT > 0 && (edgeT > 0.35f || (int)(edgeT * 16) % 2 == 0);
            }

            if (Time.timeScale > 0)
            {
                if (toastTime > 0)
                {
                    toastTime -= Time.deltaTime;
                    if (toastTime <= 0) toastRoot.SetActive(false);
                }
                if (toastTime <= 0 && toastQueue.Count > 0) ShowToast(toastQueue.Dequeue());
            }

            if (touch && input != null)
            {
                var bp = input.JoyActive ? input.JoyBasePx : joyRest;
                var kp = input.JoyActive ? input.JoyKnobPx : bp;
                Px.Place(joyBase.transform, bp.x, bp.y);
                Px.Place(joyKnob.transform, kp.x, kp.y);
                float a = input.JoyActive ? 1f : 0.5f;
                joyBase.color = joyKnob.color = new Color(1, 1, 1, a);
                actionButton.enabled = actionVisible;
                actionButton.sprite = input.ActionHeld ? actionPressed : actionNormal;
                input.ActionButtonRect = actionVisible ? actionRect : Rect.zero;
            }
        }
    }
}
