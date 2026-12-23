using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace OrbitalJanitors
{
    /// <summary>Everything a player can do, whichever thing they hold in their hands.</summary>
    public enum Act { Spray, Foam, Use, Jump, Dirt, Notebook, Menu, Select, Back, Erase, Move, Look, Talk, Next, Previous, Emote, TabLeft, TabRight }

    /// <summary>Whose names and symbols the button prompts use.</summary>
    public enum ButtonNames { Auto, Xbox, PlayStation, Steam }

    /// <summary>
    /// Keyboard, mouse and controllers in one place. Xbox and PlayStation controllers come straight in through
    /// Unity's Input System. A Steam Controller comes in through Steam, which hands it to the game as an Xbox one.
    /// The prompts follow whatever was touched last. One controller is listened to at a time, so Steam showing the
    /// same controller twice never presses a button twice.
    ///
    /// Left stick move, right stick look, right trigger spray, left trigger the gun's other trick, D-pad left and right change guns, D-pad up emotes, X / Square use,
    /// A / Cross or right bumper jump, left bumper show dirt, Y / Triangle talk, View / Create (or the touchpad) notebook, Menu / Options menu.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class Controls : MonoBehaviour
    {
        const float TurnSpeed = 190f, TiltSpeed = 125f, StickCurve = 1.8f; // degrees a second at full tilt
        static readonly int Acts = Enum.GetValues(typeof(Act)).Length;

        static readonly bool[] now = new bool[Acts], before = new bool[Acts];
        static Gamepad pad;
        static float padUsed, menuRepeat, mouseMoved, nextHum;
        static float aloneSince;
        static float thumpLow, thumpHigh, thumpUntil, humLow, humHigh, sentLow, sentHigh;
        static Vector2Int menuHeld;
        static bool twin; // Steam is showing the game a second, pretend copy of a PlayStation controller

        /// <summary>True while a controller was the last thing touched.</summary>
        public static bool PadActive { get; private set; }

        /// <summary>The controller in use has gone (unplugged, asleep or out of battery).</summary>
        public static event Action PadLost;

        /// <summary>One step in a menu this frame, repeating while held. Up is +1.</summary>
        public static Vector2Int MenuStep { get; private set; }

        /// <summary>The right stick, for scrolling.</summary>
        public static float Scroll => Listening ? pad.rightStick.ReadValue().y : 0f;

        /// <summary>Test hook: run without the window in front.</summary>
        public static bool DevAnyFocus;
        public static bool Focused => Application.isFocused || DevAnyFocus;

        static bool Listening => pad != null && PadActive && Focused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            pad = null;
            PadActive = twin = false;
            PadLost = null;
            var go = new GameObject("Controls");
            DontDestroyOnLoad(go);
            go.AddComponent<Controls>();
        }

        void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;
        void OnDisable() { InputSystem.onDeviceChange -= OnDeviceChange; Quiet(); }
        void OnApplicationQuit() => Quiet();
        void OnApplicationFocus(bool focused) { if (!focused) Quiet(); }

        static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad) || (change != InputDeviceChange.Removed && change != InputDeviceChange.Disconnected)) return;
            twin = false;
            if (device != pad) return;
            bool wasPlaying = PadActive;
            pad = null;
            PadActive = false;
            sentLow = sentHigh = 0f;
            Array.Clear(now, 0, Acts);
            if (wasPlaying) PadLost?.Invoke();
        }

        void Update()
        {
            Array.Copy(now, before, Acts);
            ChoosePad();
            NoticeKeyboard();
            for (int i = 0; i < Acts; i++) now[i] = Listening && Read((Act)i);
            StepMenu();
            Buzz();
        }

        // ---------- Which controller ----------

        static bool Busy(Gamepad g)
        {
            if (g.leftStick.ReadValue().sqrMagnitude > 0.1f || g.rightStick.ReadValue().sqrMagnitude > 0.1f) return true;
            if (g.leftTrigger.ReadValue() > 0.3f || g.rightTrigger.ReadValue() > 0.3f || g.dpad.ReadValue().sqrMagnitude > 0.1f) return true;
            if (g is DualShockGamepad ds && ds.touchpadButton.isPressed) return true;
            return g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed || g.leftShoulder.isPressed ||
                g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed || g.leftStickButton.isPressed || g.rightStickButton.isPressed;
        }

        static void ChoosePad()
        {
            if (!Focused) return;
            float t = Time.unscaledTime;
            if (pad != null && Busy(pad)) { padUsed = t; PadActive = true; }

            // Steam's copy has gone quiet while the real controller is in use: then it wasn't a copy.
            if (twin && !Busy(pad))
            {
                bool real = false;
                foreach (var g in Gamepad.all) real |= g is DualShockGamepad && Busy(g);
                if (!real) aloneSince = t;
                else if (t - aloneSince > 0.3f) twin = false;
            }
            else aloneSince = t;

            Gamepad other = null;
            foreach (var g in Gamepad.all)
            {
                if (g == pad || (twin && g is DualShockGamepad) || !Busy(g)) continue;
                // The same button down on both kinds at once: that is one controller seen twice.
                if (pad != null && g is DualShockGamepad != pad is DualShockGamepad && SameButton(g, pad))
                {
                    twin = true;
                    if (pad is DualShockGamepad) other = g; // keep the one Steam's own settings apply to
                    break;
                }
                other = g;
            }
            if (other == null || (pad != null && !twin && t - padUsed < 0.5f)) return;
            Quiet();
            pad = other;
            padUsed = t;
            PadActive = true;
        }

        static bool SameButton(Gamepad a, Gamepad b) =>
            (a.buttonSouth.isPressed && b.buttonSouth.isPressed) || (a.buttonEast.isPressed && b.buttonEast.isPressed) ||
            (a.buttonWest.isPressed && b.buttonWest.isPressed) || (a.buttonNorth.isPressed && b.buttonNorth.isPressed);

        /// <summary>Hands back on the keyboard? Mouse movement alone counts only once the controller has been still
        /// for a moment, because Steam can send a trackpad or gyro as mouse movement.</summary>
        static void NoticeKeyboard()
        {
            if (!PadActive) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool typed = keys != null && keys.anyKey.wasPressedThisFrame;
            bool clicked = mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame);
            if (mouse != null && Time.unscaledTime - padUsed > 1.5f) mouseMoved += mouse.delta.ReadValue().magnitude;
            else mouseMoved = 0f;
            if (!typed && !clicked && mouseMoved < 60f) return;
            PadActive = false;
            mouseMoved = 0f;
            Quiet();
        }

        // ---------- Buttons ----------

        static bool Read(Act a)
        {
            switch (a)
            {
                case Act.Spray: return pad.rightTrigger.ReadValue() > 0.25f;
                case Act.Foam: return pad.leftTrigger.ReadValue() > 0.4f;
                case Act.Use: case Act.Erase: return pad.buttonWest.isPressed;
                case Act.Jump: return pad.buttonSouth.isPressed || pad.rightShoulder.isPressed;
                case Act.Dirt: return pad.leftShoulder.isPressed;
                case Act.Notebook: return pad.selectButton.isPressed || (pad is DualShockGamepad ds && ds.touchpadButton.isPressed);
                case Act.Menu: return pad.startButton.isPressed;
                case Act.Select: return pad.buttonSouth.isPressed;
                case Act.Back: return pad.buttonEast.isPressed;
                case Act.Talk: return pad.buttonNorth.isPressed;
                case Act.Next: return pad.dpad.right.isPressed;
                case Act.Previous: return pad.dpad.left.isPressed;
                case Act.Emote: return pad.dpad.up.isPressed;
                case Act.TabLeft: return pad.leftShoulder.isPressed;
                case Act.TabRight: return pad.rightShoulder.isPressed;
                default: return false;
            }
        }

        static bool PadDown(Act a) => now[(int)a] && !before[(int)a];

        /// <summary>Pressed this frame, on the keyboard, the mouse or a controller.</summary>
        public static bool Down(Act a)
        {
            if (PadDown(a)) return true;
            switch (a)
            {
                case Act.Spray: return Input.GetMouseButtonDown(0);
                case Act.Foam: return Input.GetMouseButtonDown(1);
                case Act.Use: return Input.GetKeyDown(KeyCode.E);
                case Act.Jump: return Input.GetKeyDown(KeyCode.Space);
                case Act.Dirt: return Input.GetKeyDown(KeyCode.Q);
                case Act.Notebook: return Input.GetKeyDown(KeyCode.Tab);
                case Act.Menu: return Input.GetKeyDown(KeyCode.Escape);
                case Act.Next: return Input.mouseScrollDelta.y < -0.1f && Notch();
                case Act.Previous: return Input.mouseScrollDelta.y > 0.1f && Notch();
                case Act.Emote: return Input.GetKeyDown(KeyCode.G);
                default: return false; // the menu buttons: a mouse just clicks
            }
        }

        /// <summary>A free-spinning wheel sends dozens of notches at once: that is still only one change of gun.</summary>
        static bool Notch()
        {
            if (Time.unscaledTime < nextNotch) return false;
            nextNotch = Time.unscaledTime + 0.12f;
            return true;
        }
        static float nextNotch;

        /// <summary>The number key pressed this frame, counting from 0, or -1.</summary>
        public static int NumberKey()
        {
            for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i;
            return -1;
        }

        public static bool Held(Act a)
        {
            if (now[(int)a]) return true;
            switch (a)
            {
                case Act.Spray: return Input.GetMouseButton(0);
                case Act.Foam: return Input.GetMouseButton(1);
                case Act.Jump: return Input.GetKey(KeyCode.Space);
                case Act.Dirt: return Input.GetKey(KeyCode.Q);
                case Act.Talk: return Input.GetKey(KeyCode.V);
                default: return false;
            }
        }

        /// <summary>This press has done its job; nobody else should act on it this frame.</summary>
        public static void Eat()
        {
            Array.Copy(now, before, Acts);
            MenuStep = Vector2Int.zero;
        }

        /// <summary>Walking: x sideways, y forwards, length up to 1.</summary>
        public static Vector2 Move
        {
            get
            {
                float Key(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b) ? 1f : 0f;
                var v = new Vector2(Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow), Key(KeyCode.W, KeyCode.UpArrow) - Key(KeyCode.S, KeyCode.DownArrow));
                if (Listening) v += pad.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        /// <summary>How far to turn this frame, in degrees: x right, y up. Small stick movements turn slowly, for careful aiming.</summary>
        public static Vector2 Turn(float mouseSpeed)
        {
            var v = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y") * (GameSettings.InvertY ? -1f : 1f)) * mouseSpeed * GameSettings.Sensitivity;
            if (!Listening) return v;
            var stick = Vector2.ClampMagnitude(pad.rightStick.ReadValue(), 1f);
            stick *= Mathf.Pow(stick.magnitude, StickCurve - 1f);
            float k = GameSettings.StickSensitivity * Time.deltaTime;
            return v + new Vector2(stick.x * TurnSpeed, stick.y * TiltSpeed * (GameSettings.InvertStick ? -1f : 1f)) * k;
        }

        static void StepMenu()
        {
            MenuStep = Vector2Int.zero;
            var held = Vector2Int.zero;
            if (Listening)
            {
                var v = pad.dpad.ReadValue();
                if (v.sqrMagnitude < 0.1f) v = pad.leftStick.ReadValue();
                if (v.magnitude > 0.5f) held = Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2Int(v.x > 0f ? 1 : -1, 0) : new Vector2Int(0, v.y > 0f ? 1 : -1);
            }
            if (held != menuHeld)
            {
                menuHeld = held;
                MenuStep = held;
                menuRepeat = Time.unscaledTime + 0.4f;
            }
            else if (held != Vector2Int.zero && Time.unscaledTime > menuRepeat)
            {
                MenuStep = held;
                menuRepeat = Time.unscaledTime + 0.1f;
            }
        }

        // ---------- Vibration ----------

        /// <summary>A short bump: low is the heavy motor, high the light one.</summary>
        public static void Thump(float low, float high, float seconds)
        {
            thumpLow = low;
            thumpHigh = high;
            thumpUntil = Time.unscaledTime + seconds;
        }

        /// <summary>A steady buzz. Call it every frame for as long as it should last.</summary>
        public static void Hum(float low, float high)
        {
            humLow = Mathf.Max(humLow, low);
            humHigh = Mathf.Max(humHigh, high);
        }

        static void Buzz()
        {
            bool on = Listening && GameSettings.Vibration;
            bool thump = Time.unscaledTime < thumpUntil;
            float low = on ? Mathf.Max(humLow, thump ? thumpLow : 0f) : 0f, high = on ? Mathf.Max(humHigh, thump ? thumpHigh : 0f) : 0f;
            humLow = humHigh = 0f;
            bool stop = low + high <= 0f && sentLow + sentHigh > 0f;
            if (pad == null || (!stop && (Time.unscaledTime < nextHum || Mathf.Abs(low - sentLow) + Mathf.Abs(high - sentHigh) < 0.03f))) return;
            nextHum = Time.unscaledTime + 0.04f;
            Send(low, high);
        }

        static void Quiet()
        {
            thumpUntil = 0f;
            if (pad != null && sentLow + sentHigh > 0f) Send(0f, 0f);
        }

        static void Send(float low, float high)
        {
            sentLow = low;
            sentHigh = high;
            pad.SetMotorSpeeds(low, high);
        }

        // ---------- What the buttons are called ----------

        static float nextSteamLook;
        static bool steamPad;

        /// <summary>Whose symbols to show. Steam hands every controller over as an Xbox one, so look around for the real one.</summary>
        public static ButtonNames Names
        {
            get
            {
                if (GameSettings.ButtonNames != ButtonNames.Auto) return GameSettings.ButtonNames;
                if (pad is DualShockGamepad) return ButtonNames.PlayStation;
                if (Time.unscaledTime >= nextSteamLook)
                {
                    nextSteamLook = Time.unscaledTime + 3f;
                    steamPad = false;
                    foreach (var d in InputSystem.GetUnsupportedDevices()) steamPad |= IsValve(d);
                    foreach (var d in InputSystem.devices) steamPad |= !(d is Gamepad) && IsValve(d.description);
                }
                if (twin) return ButtonNames.PlayStation;
                return steamPad ? ButtonNames.Steam : ButtonNames.Xbox;
            }
        }

        static bool IsValve(UnityEngine.InputSystem.Layouts.InputDeviceDescription d) =>
            d.interfaceName == "HID" && d.capabilities != null && (d.capabilities.Contains("\"vendorId\":10462") || (d.manufacturer ?? "").Contains("Valve")); // 0x28DE

        /// <summary>The button's name in words, for the middle of a sentence.</summary>
        public static string Name(Act a)
        {
            if (!PadActive)
                switch (a)
                {
                    case Act.Spray: return "left click";
                    case Act.Foam: return "right click";
                    case Act.Use: return "E";
                    case Act.Jump: return "Space";
                    case Act.Dirt: return "Q";
                    case Act.Notebook: return "Tab";
                    case Act.Menu: return "Esc";
                    case Act.Select: return "click";
                    case Act.Back: return "Esc";
                    case Act.Move: return "WASD";
                    case Act.Look: return "the mouse";
                    case Act.Talk: return "V";
                    case Act.Next: case Act.Previous: return "the mouse wheel";
                    case Act.Emote: return "G";
                    default: return "";
                }
            var n = Names;
            bool ps = n == ButtonNames.PlayStation, xbox = n == ButtonNames.Xbox;
            switch (a)
            {
                case Act.Spray: return xbox ? "RT" : "R2";
                case Act.Foam: return xbox ? "LT" : "L2";
                case Act.Dirt: case Act.TabLeft: return xbox ? "LB" : "L1";
                case Act.TabRight: return xbox ? "RB" : "R1";
                case Act.Use: case Act.Erase: return ps ? "Square" : "X";
                case Act.Jump: case Act.Select: return ps ? "Cross" : "A";
                case Act.Back: return ps ? "Circle" : "B";
                case Act.Talk: return ps ? "Triangle" : "Y";
                case Act.Notebook: return ps ? "Create" : "View";
                case Act.Menu: return ps ? "Options" : "Menu";
                case Act.Move: return "the left stick";
                case Act.Next: return "right on the D-pad";
                case Act.Previous: return "left on the D-pad";
                case Act.Emote: return "up on the D-pad";
                default: return "the right stick";
            }
        }

        /// <summary>The same, short enough to print on a button.</summary>
        public static string Short(Act a)
        {
            switch (a)
            {
                case Act.Next: return PadActive ? "D-pad right" : "Wheel";
                case Act.Previous: return PadActive ? "D-pad left" : "Wheel";
                case Act.Emote: return PadActive ? "D-pad up" : "G";
                case Act.Move: return PadActive ? "L stick" : "WASD";
                case Act.Look: return PadActive ? "R stick" : "Mouse";
                default: return Name(a);
            }
        }

        static readonly Dictionary<string, Act> tokens = new Dictionary<string, Act>
        {
            { "{spray}", Act.Spray }, { "{foam}", Act.Foam }, { "{use}", Act.Use }, { "{jump}", Act.Jump }, { "{dirt}", Act.Dirt }, { "{notebook}", Act.Notebook },
            { "{menu}", Act.Menu }, { "{select}", Act.Select }, { "{back}", Act.Back }, { "{erase}", Act.Erase }, { "{move}", Act.Move }, { "{look}", Act.Look }, { "{talk}", Act.Talk },
            { "{next}", Act.Next }, { "{previous}", Act.Previous }, { "{emote}", Act.Emote }, { "{tableft}", Act.TabLeft }, { "{tabright}", Act.TabRight },
        };
        public static bool Token(string s, out Act a) => tokens.TryGetValue(s, out a);

        /// <summary>Swaps {use}, {spray} and so on for the names of the buttons you're holding.</summary>
        public static string Words(string s)
        {
            if (s == null || s.IndexOf('{') < 0) return s;
            foreach (var t in tokens) if (s.Contains(t.Key)) s = s.Replace(t.Key, Name(t.Value));
            return s;
        }

        // ---------- Test hooks (AutoTest) ----------

        public static string DevState => $"move={Move:0.00} raw={(pad == null ? Vector2.zero : pad.leftStick.ReadUnprocessedValue()):0.00} pad={(pad == null ? "none" : pad.name)} active={PadActive} names={Names} twin={twin} buzz={sentLow:0.00}/{sentHigh:0.00}";
    }
}
