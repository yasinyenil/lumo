using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Lumo.Game.Explore
{
    /// <summary>
    /// Two-thumb input for walking (docs/v3/01): a floating stick anywhere on the left half, the Light button bottom
    /// right (tap = on/off, hold and drag = aim) and the context button above it. A short tap anywhere else is
    /// tap-to-walk. Keyboard for the editor: WASD or arrows, Space light, E use, H help, IJKL aim; a mouse click is a
    /// tap, also on the buttons. A gamepad works too.
    /// </summary>
    public sealed class ExploreInput : MonoBehaviour
    {
        /// <summary>Stick push, x right and y up on screen, length 0..1.</summary>
        public Vector2 Move { get; private set; }
        /// <summary>Aim on screen while the Light button is held and dragged (or IJKL / right stick); zero when not aiming.</summary>
        public Vector2 Aim { get; private set; }
        public bool LightPressed { get; private set; }
        public bool UsePressed { get; private set; }
        public bool HelpPressed { get; private set; }
        /// <summary>A short tap on the world this frame (not on a button, not a drag): walk there.</summary>
        public bool Tapped { get; private set; }
        /// <summary>Where <see cref="Tapped"/> was, in pixels from the bottom left.</summary>
        public Vector2 TapPosition { get; private set; }

        /// <summary>Where the stick is drawn while a thumb is down (pixels, origin bottom left).</summary>
        public bool StickActive { get; private set; }
        public Vector2 StickOrigin { get; private set; }
        public Vector2 StickKnob { get; private set; }

        public static float Unit => Mathf.Max(1f, Screen.height) / 1080f;
        public static float StickRadius => 150f * Unit;
        public static Vector2 LightCenter => new Vector2(Screen.width - 190f * Unit, 190f * Unit);
        public static float LightRadius => 110f * Unit;
        public static Vector2 UseCenter => new Vector2(Screen.width - 150f * Unit, 430f * Unit);
        public static float UseRadius => 80f * Unit;
        public static Vector2 HelpCenter => new Vector2(Screen.width - 110f * Unit, Screen.height - 110f * Unit);
        public static float HelpRadius => 70f * Unit;

        /// <summary>A panel is open over the world: no walking, no buttons, until it closes.</summary>
        public bool Blocked { get; set; }

        /// <summary>A tap is shorter than this and moves less than <see cref="TapSlop"/>.</summary>
        const float TapSeconds = 0.3f;
        static float TapSlop => 30f * Unit;

        int _stickTouch = -1, _lightTouch = -1, _tapTouch = -1;
        Vector2 _lightStart, _tapStart, _tapLast;
        float _tapTime;
        bool _lightDragged;

        void Update()
        {
            LightPressed = UsePressed = HelpPressed = Tapped = false;
            if (Blocked)
            {
                Move = Aim = Vector2.zero;
                StickActive = false;
                _stickTouch = _lightTouch = _tapTouch = -1;
                return;
            }
            Vector2 move = Vector2.zero, aim = Vector2.zero;

            var kb = Keyboard.current;
            if (kb != null)
            {
                move += Axis(kb.dKey, kb.aKey, kb.wKey, kb.sKey) + Axis(kb.rightArrowKey, kb.leftArrowKey, kb.upArrowKey, kb.downArrowKey);
                // Shift walks: a keyboard has no half push.
                if (move.sqrMagnitude > 0f) move = move.normalized * (kb.leftShiftKey.isPressed ? 0.6f : 1f);
                aim += Axis(kb.lKey, kb.jKey, kb.iKey, kb.kKey);
                LightPressed |= kb.spaceKey.wasPressedThisFrame;
                UsePressed |= kb.eKey.wasPressedThisFrame;
                HelpPressed |= kb.hKey.wasPressedThisFrame;
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                var rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.25f) aim += rs;
                LightPressed |= pad.buttonSouth.wasPressedThisFrame;
                UsePressed |= pad.buttonWest.wasPressedThisFrame;
                HelpPressed |= pad.buttonNorth.wasPressedThisFrame;
            }

            Touches(ref move, ref aim);
            Clicks();

            Move = Vector2.ClampMagnitude(move, 1f);
            Aim = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector2.zero;
        }

        void Touches(ref Vector2 move, ref Vector2 aim)
        {
            var screen = Touchscreen.current;
            StickActive = false;
            if (screen == null) return;

            bool stickAlive = false, lightAlive = false, tapAlive = false;
            foreach (var t in screen.touches)
            {
                int id = t.touchId.ReadValue();
                var pos = t.position.ReadValue();
                if (t.press.wasPressedThisFrame)
                {
                    if (In(pos, LightCenter, LightRadius) && _lightTouch < 0)
                    {
                        _lightTouch = id;
                        _lightStart = pos;
                        _lightDragged = false;
                    }
                    else if (In(pos, UseCenter, UseRadius)) UsePressed = true;
                    else if (In(pos, HelpCenter, HelpRadius)) HelpPressed = true;
                    else
                    {
                        // Any touch on the world may turn out to be a tap, also the one that starts the stick.
                        if (_tapTouch < 0)
                        {
                            _tapTouch = id;
                            _tapStart = _tapLast = pos;
                            _tapTime = Time.unscaledTime;
                        }
                        if (pos.x < Screen.width * 0.5f && _stickTouch < 0)
                        {
                            _stickTouch = id;
                            StickOrigin = pos;
                        }
                    }
                }
                if (!t.press.isPressed) continue;

                if (id == _tapTouch)
                {
                    tapAlive = true;
                    _tapLast = pos;
                }

                if (id == _stickTouch)
                {
                    stickAlive = true;
                    var d = (pos - StickOrigin) / StickRadius;
                    move += Vector2.ClampMagnitude(d, 1f);
                    StickActive = true;
                    StickKnob = StickOrigin + Vector2.ClampMagnitude(pos - StickOrigin, StickRadius);
                }
                else if (id == _lightTouch)
                {
                    lightAlive = true;
                    var d = pos - _lightStart;
                    if (d.magnitude > 40f * Unit)
                    {
                        _lightDragged = true;
                        aim += d;
                    }
                }
            }

            if (!stickAlive) _stickTouch = -1;
            if (!tapAlive && _tapTouch >= 0)
            {
                _tapTouch = -1;
                if (Time.unscaledTime - _tapTime <= TapSeconds && (_tapLast - _tapStart).magnitude <= TapSlop)
                {
                    Tapped = true;
                    TapPosition = _tapLast;
                }
            }
            if (!lightAlive && _lightTouch >= 0)
            {
                // Lifting without a drag was a tap: toggle. A drag only aimed.
                if (!_lightDragged) LightPressed = true;
                _lightTouch = -1;
            }
        }

        /// <summary>A mouse, where there is no finger: a click on a button presses it, a click on the world is a tap.</summary>
        void Clicks()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            var screen = Touchscreen.current;
            if (screen != null && screen.primaryTouch.press.isPressed) return;
            var pos = mouse.position.ReadValue();
            if (In(pos, LightCenter, LightRadius)) LightPressed = true;
            else if (In(pos, UseCenter, UseRadius)) UsePressed = true;
            else if (In(pos, HelpCenter, HelpRadius)) HelpPressed = true;
            else
            {
                Tapped = true;
                TapPosition = pos;
            }
        }

        static bool In(Vector2 p, Vector2 center, float radius) => (p - center).sqrMagnitude <= radius * radius;

        static Vector2 Axis(ButtonControl right, ButtonControl left, ButtonControl up, ButtonControl down)
            => new Vector2((right.isPressed ? 1f : 0f) - (left.isPressed ? 1f : 0f), (up.isPressed ? 1f : 0f) - (down.isPressed ? 1f : 0f));
    }
}
