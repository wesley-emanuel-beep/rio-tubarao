using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace RioTubarao
{
    /// <summary>
    /// Botao: a area clicavel e o SpriteRenderer do objeto. Troca de sprite no hover e no clique
    /// (ou tinge, se o sprite estiver vazio) e chama o On Click.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class UiButton : MonoBehaviour
    {
        public static readonly List<UiButton> All = new List<UiButton>();

        public Sprite normal, hover, pressed;
        public Color hoverTint = new Color(0.85f, 0.95f, 1f, 1f);
        public PixelText label;
        public SpriteRenderer icon;
        public bool interactable = true;
        public string clickSound = "clique";
        [Tooltip("Sobe alguns px com o mouse em cima.")] public float hoverLiftPx = 1f;
        public UnityEvent onClick = new UnityEvent();

        [System.NonSerialized] public bool isHover, isPressed;
        SpriteRenderer bg;
        Vector3 labelPos, iconPos, basePos;
        float lift;
        bool hasBase, invisible;

        public SpriteRenderer Background => bg != null ? bg : (bg = GetComponent<SpriteRenderer>());
        public int Priority => Background.sortingOrder;

        void OnEnable()
        {
            All.Add(this);
            isHover = isPressed = false;
            Refresh();
        }

        void OnDisable() => All.Remove(this);

        /// <summary>Retangulo em px (x, y do canto superior esquerdo).</summary>
        public Rect PxRect
        {
            get
            {
                var b = Background.bounds;
                var tl = Px.FromWorld(new Vector3(b.min.x, b.max.y));
                // a area de clique nao acompanha o "sobe" do hover (evita tremer na borda)
                return new Rect(tl.x, tl.y + lift, b.size.x * Px.PPU, b.size.y * Px.PPU);
            }
        }

        public bool Contains(Vector2 p) => PxRect.Contains(p);

        public void SetInteractable(bool v)
        {
            interactable = v;
            Refresh();
        }

        public void Refresh()
        {
            if (!hasBase)
            {
                if (label != null) labelPos = label.transform.localPosition;
                if (icon != null) iconPos = icon.transform.localPosition;
                basePos = transform.localPosition;
                invisible = Background.color.a == 0f;
                hasBase = true;
            }
            var b = Background;
            bool down = isPressed && interactable;
            bool over = isHover && interactable;
            var s = down ? pressed : over ? hover : normal;
            if (s != null) b.sprite = s;
            var tint = (down || over) && s == null ? hoverTint : Color.white;
            // area de clique invisivel continua invisivel
            float a = invisible ? 0f : interactable ? 1f : 0.45f;
            b.color = new Color(tint.r, tint.g, tint.b, a);
            var dy = new Vector3(0, down ? -2f / Px.PPU : 0, 0);
            if (label != null)
            {
                label.transform.localPosition = labelPos + dy;
                label.SetAlpha(interactable ? 1f : 0.45f);
            }
            if (icon != null) icon.transform.localPosition = iconPos + dy;
            lift = over && !down && !invisible ? hoverLiftPx : 0f;
            transform.localPosition = basePos + new Vector3(0, lift / Px.PPU, 0);
        }


    }

    /// <summary>Distribui o ponteiro (mouse ou toque) para os botoes ativos.</summary>
    public static class UiInput
    {
        static UiButton down;

        public static bool AnyAt(Vector2 p)
        {
            foreach (var b in UiButton.All)
                if (b.interactable && b.Contains(p)) return true;
            return false;
        }

        public static void Tick(InputRouter input)
        {
            var p = input.PointerPx;
            UiButton hit = null;
            foreach (var b in UiButton.All)
                if (b.interactable && b.Contains(p) && (hit == null || b.Priority > hit.Priority)) hit = b;
            if (input.PointerDown) down = hit;
            bool click = input.PointerUp && down != null && down == hit;
            foreach (var b in UiButton.All.ToArray())
            {
                bool h = b == hit && !input.TouchMode;
                bool pr = b == down && b == hit && input.PointerHeld;
                if (h != b.isHover || pr != b.isPressed)
                {
                    b.isHover = h;
                    b.isPressed = pr;
                    b.Refresh();
                }
            }
            if (input.PointerUp) down = null;
            if (click)
            {
                Sfx.Play(hit.clickSound);
                hit.isPressed = false;
                hit.Refresh();
                Juice.On(hit)?.Punch(0.12f, 0.18f);
                hit.onClick.Invoke();
            }
        }
    }
}
