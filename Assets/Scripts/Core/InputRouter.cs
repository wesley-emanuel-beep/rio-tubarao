using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace RioTubarao
{
    /// <summary>
    /// Junta teclado, mouse, toque e controle nas acoes do jogo: mover, separar (1/2/3), resgatar e pausar.
    /// O joystick de toque nasce onde o polegar toca na metade esquerda da tela.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class InputRouter : MonoBehaviour
    {
        public static InputRouter I;

        public Vector2 Move;
        public bool ActionHeld;
        public int SortPressed = -1;
        public bool PausePressed;

        public bool PointerDown, PointerUp, PointerHeld;
        public Vector2 PointerPx;
        public bool TouchMode;

        public bool JoyActive;
        public Vector2 JoyBasePx, JoyKnobPx;
        public const float JoyRadius = 14f;

        /// <summary>Retangulo do botao de acao de toque (px); vazio quando escondido.</summary>
        public Rect ActionButtonRect;

        int joyId = -1, pointerId = -1;
        bool mouseWas;
        readonly System.Collections.Generic.Dictionary<UnityEngine.InputSystem.Controls.ButtonControl, bool> prev =
            new System.Collections.Generic.Dictionary<UnityEngine.InputSystem.Controls.ButtonControl, bool>();

        /// <summary>Detecta o aperto mesmo quando o evento chega fora do Update.</summary>
        bool Hit(UnityEngine.InputSystem.Controls.ButtonControl b)
        {
            bool now = b.isPressed;
            prev.TryGetValue(b, out bool was);
            prev[b] = now;
            return b.wasPressedThisFrame || (now && !was);
        }
        Camera cam;

        void Awake()
        {
            I = this;
            TouchMode = Application.isMobilePlatform || Touchscreen.current != null && Mouse.current == null;
        }

        Vector2 ToPx(Vector2 screen)
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return Vector2.zero;
            return Px.FromWorld(cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10)));
        }

        void Update()
        {
            Move = Vector2.zero;
            ActionHeld = false;
            SortPressed = -1;
            PausePressed = false;
            PointerDown = PointerUp = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) Move.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) Move.x += 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) Move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) Move.y -= 1;
                if (kb.spaceKey.isPressed) ActionHeld = true;
                if (Hit(kb.digit1Key) | Hit(kb.numpad1Key)) SortPressed = 0;
                if (Hit(kb.digit2Key) | Hit(kb.numpad2Key)) SortPressed = 1;
                if (Hit(kb.digit3Key) | Hit(kb.numpad3Key)) SortPressed = 2;
                if (Hit(kb.escapeKey) | Hit(kb.pKey)) PausePressed = true;
                if (Hit(kb.anyKey)) TouchMode = false;
            }

            var gp = Gamepad.current;
            if (gp != null)
            {
                var s = gp.leftStick.ReadValue();
                if (s.magnitude > 0.2f) Move += new Vector2(s.x, s.y);
                var d = gp.dpad.ReadValue();
                Move += d;
                if (gp.buttonSouth.isPressed) ActionHeld = true;
                if (Hit(gp.buttonWest)) SortPressed = 0;
                if (Hit(gp.buttonNorth)) SortPressed = 1;
                if (Hit(gp.buttonEast)) SortPressed = 2;
                if (Hit(gp.startButton)) PausePressed = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && !TouchMode)
            {
                PointerPx = ToPx(mouse.position.ReadValue());
                bool now = mouse.leftButton.isPressed;
                // detecta apertar e soltar comparando com o quadro anterior
                PointerDown = mouse.leftButton.wasPressedThisFrame || (now && !mouseWas);
                PointerUp = mouse.leftButton.wasReleasedThisFrame || (!now && mouseWas);
                PointerHeld = now;
                mouseWas = now;
            }

            var ts = Touchscreen.current;
            if (ts != null) HandleTouch(ts);
            else JoyActive = false;

            if (Move.sqrMagnitude > 1) Move.Normalize();
        }

        void HandleTouch(Touchscreen ts)
        {
            bool joySeen = false, pointerSeen = false;
            if (pointerId < 0 && TouchMode) PointerHeld = false;
            foreach (TouchControl t in ts.touches)
            {
                int id = t.touchId.ReadValue();
                bool pressed = t.press.isPressed;
                var p = ToPx(t.position.ReadValue());
                if (t.press.wasPressedThisFrame)
                {
                    TouchMode = true;
                    bool onUi = UiInput.AnyAt(p) || ActionButtonRect.Contains(p);
                    if (!onUi && p.x < Px.W / 2f && joyId < 0)
                    {
                        joyId = id;
                        JoyBasePx = p;
                        JoyKnobPx = p;
                    }
                    else if (pointerId < 0)
                    {
                        pointerId = id;
                        PointerDown = true;
                    }
                }
                if (id == joyId && pressed)
                {
                    joySeen = true;
                    var delta = p - JoyBasePx;
                    if (delta.magnitude > JoyRadius) delta = delta.normalized * JoyRadius;
                    JoyKnobPx = JoyBasePx + delta;
                    var v = delta / JoyRadius;
                    if (v.magnitude > 0.18f) Move += new Vector2(v.x, -v.y);
                }
                if (pressed && ActionButtonRect.width > 0 && ActionButtonRect.Contains(p)) ActionHeld = true;
                if (id == pointerId)
                {
                    PointerPx = p;
                    if (pressed) { pointerSeen = true; PointerHeld = true; }
                }
            }
            if (!joySeen) joyId = -1;
            JoyActive = joyId >= 0;
            if (!pointerSeen && pointerId >= 0)
            {
                pointerId = -1;
                PointerUp = true;
                PointerHeld = false;
            }
        }
    }
}
