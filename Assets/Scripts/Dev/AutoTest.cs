using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XInput;

namespace OrbitalJanitors.Dev
{
    /// <summary>
    /// Automated smoke test, only active when the game is launched with -autotest MODE.
    /// Modes: solo, host, client, menu, intro (with -storyboard FOLDER: one picture per scene).
    ///   OrbitalJanitors.exe -autotest solo -freshsave -seconds 40 -do "3 goto fuse 0; 4 use; 8 clean terminal"
    /// -do is a list of "TIME command", separated by semicolons, times in seconds since launch:
    ///   goto fuse|box|breaker|terminal|ship|chart|lock|gear [N]   stand in front of it and look at it
    ///   goto secret N [STEP]   the same, hovering if it's up high
    ///   kit                power on and closet emptied, without walking about
    ///   foam               fire the Suds Cannon
    ///   use                press E on whatever we're looking at
    ///   at X Y Z           stand there (station coordinates)
    ///   look X Y Z         look at that point
    ///   spray 1|0          hold or let go of the sprayer (sweep 1|0 waves it about)
    ///   scan 1|0           like sweep, but works its way from the floor to the ceiling over 20 s
    ///   order              throw the breakers in the right order
    ///   breaker N          throw one breaker
    ///   clean terminal     wash just the upgrade terminal
    ///   clean NAME         wash the first dirty thing with that name
    ///   wash [NAME]        really clean it (or everything), the way a player would, and time it
    ///   speed N            run the clock N times faster
    ///   finish 1|0         wash one thing per frame until told to stop
    ///   buy N / repair N / travel N
    ///   screen shop|ship|pause|notebook|none
    ///   shot FILE          screenshot;  tour FOLDER   picture from every photo spot, plus close-ups in menu mode
    ///   pad ps5|xbox|steam|off   plug in a pretend controller, or pull out the last one
    ///   press south|east|west|north|start|select|l1|r1|up|down|left|right [SECONDS]
    ///   stick left|right X Y SECONDS;  trigger left|right SECONDS   (all on the last controller; press2 = on every one)
    ///   text 1.5             text and menu size;  window W H [full]   resize the window
    ///   key                  touch the keyboard, so the prompts go back to it
    ///   voice off|hold|open   how the microphone works (a test copy never opens a real one unless told to with -mic NAME)
    ///   talk 1|0             hold or let go of the talk button;  mute N 1|0   stop hearing player number N
    ///   ear 1|0 [FILE]       start or stop taping what comes out of the crew's voices; writes FILE.NAME.wav
    ///   door 1|0|look        open or close the port on the pretend router given with -router URL
    ///   page voice|settings|none   while a menu is open
    /// Played by typing: see AgentPlayer.cs.
    /// -voicefile FILE.wav   say this (16,000 samples a second, 16 bit, mono) over and over instead of using a microphone
    /// Others: -seconds N -delay N -port N -address IP -name NAME -savefile FILE -freshsave -uncapped -quiet -badnet -gameversion X
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        string mode = "solo", address = "127.0.0.1", storyboard, tour;
        ushort port = 7777;
        float delay, seconds = 20f, sweepYaw;
        bool freshSave, finishing, sweeping;
        int agent, agentCrew = 6;
        float agentSpeed = 1f;
        string agentDir = "";
        float scan = -1f;
        readonly List<(float at, string[] words)> steps = new List<(float, string[])>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") < 0) return;
            var go = new GameObject("AutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoTest>();
        }

        static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : 0f;

        void Awake()
        {
            var a = Environment.GetCommandLineArgs();
            string Arg(int i) => i < a.Length ? a[i] : "";
            CrewSave.FileName = "autotest-crew.json"; // never touch the real crew save
            for (int i = 0; i < a.Length; i++)
                switch (a[i])
                {
                    case "-autotest": mode = Arg(i + 1); break;
                    case "-address": address = Arg(i + 1); break;
                    case "-port": ushort.TryParse(Arg(i + 1), out port); break;
                    case "-delay": delay = F(Arg(i + 1)); break;
                    case "-seconds": seconds = F(Arg(i + 1)); break;
                    case "-name": GameSettings.NameOverride = GameSettings.Clean(Arg(i + 1)); break;
                    case "-look": GameSettings.LookOverride = (int)F(Arg(i + 1)); break;
                    case "-agent": agent = (int)F(Arg(i + 1)); break;
                    case "-agentdir": agentDir = Arg(i + 1); break;
                    case "-crew": agentCrew = (int)F(Arg(i + 1)); break;
                    case "-speed": agentSpeed = F(Arg(i + 1)); break;
                    case "-voicefile": VoiceChat.DevSound = ReadWav(Arg(i + 1)); break;
                    case "-mic": VoiceChat.DevMic = Arg(i + 1); break;
                    case "-gameversion": CrewDoor.DevVersion = Arg(i + 1); break;
                    case "-badnet": VoiceChat.DevBadNet = true; break;
                    case "-router": PortOpener.DevRouter = Arg(i + 1); break;
                    case "-savefile": CrewSave.FileName = Arg(i + 1); break;
                    case "-freshsave": freshSave = true; break;
                    case "-storyboard": storyboard = Arg(i + 1); break;
                    case "-do":
                        foreach (var line in Arg(i + 1).Split(';'))
                        {
                            var w = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            if (w.Length > 1) steps.Add((F(w[0]), w));
                        }
                        break;
                }
            GameSettings.Prefix = "autotest.";
            Controls.DevAnyFocus = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.targetFrameRate = 60;
            if (Array.IndexOf(a, "-uncapped") >= 0)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
            }
            if (agent > 0)
            {
                // Played by typing: leave the real mouse and keyboard to whoever is using this PC, and keep quiet.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.ResetAndDisableAllDevices;
                Controls.DevAnyFocus = false;
                AudioListener.volume = 0f;
            }
            if (Array.IndexOf(a, "-quiet") >= 0) AudioListener.volume = 0.0005f; // still playing, but nobody hears it
            int logged = 0;
            CleaningJob.SurfaceCompleted += s => { if (logged++ < 40) Log($"clean: #{s.surfaceId} {s.DisplayName} in {s.room} (+{CleaningJob.SurfacePay(s)})"); };
            CleaningJob.StationCompleted += () => Log("STATION COMPLETED");
            CleaningJob.StationApplied += () => Log($"station applied: {CleaningJob.Station} {CleaningJob.Def?.name} seed={CleaningJob.Seed} surfaces={CleaningJob.SurfaceCount} already clean={CleaningJob.SurfacesDone}");
            CrewState.Announcement += text => Log("announce: " + text);
            if (freshSave) CrewSave.Erase();
            StartCoroutine(Run());
        }

        // ---------- Pretend controllers ----------

        class PretendPad
        {
            public Gamepad pad;
            public readonly List<(InputControl what, float x, float y, float until)> held = new List<(InputControl, float, float, float)>();
        }
        readonly List<PretendPad> pads = new List<PretendPad>();

        void PadCommand(string[] w)
        {
            string A(int i) => i < w.Length ? w[i] : "";
            if (w[1] == "pad")
            {
                if (A(2) == "off")
                {
                    if (pads.Count == 0) return;
                    InputSystem.RemoveDevice(pads[pads.Count - 1].pad);
                    pads.RemoveAt(pads.Count - 1);
                    return;
                }
                var p = new PretendPad { pad = A(2) == "ps5" ? (Gamepad)InputSystem.AddDevice<DualSenseGamepadHID>() : InputSystem.AddDevice<XInputControllerWindows>() };
                GameSettings.ButtonNamesOverride = A(2) == "steam" ? ButtonNames.Steam : ButtonNames.Auto;
                pads.Add(p);
                return;
            }
            for (int i = w[1] == "press2" ? 0 : pads.Count - 1; i < pads.Count; i++)
            {
                var g = pads[i].pad;
                float now = Time.realtimeSinceStartup;
                if (w[1] == "stick") pads[i].held.Add((A(2) == "left" ? g.leftStick : g.rightStick, F(A(3)), F(A(4)), now + F(A(5))));
                else if (w[1] == "trigger") pads[i].held.Add((A(2) == "left" ? g.leftTrigger : g.rightTrigger, 1f, 0f, now + F(A(3))));
                else
                {
                    InputControl b = A(2) switch
                    {
                        "south" => g.buttonSouth, "east" => g.buttonEast, "west" => g.buttonWest, "north" => g.buttonNorth, "start" => g.startButton, "select" => g.selectButton,
                        "l1" => g.leftShoulder, "r1" => g.rightShoulder, "up" => g.dpad.up, "down" => g.dpad.down, "left" => g.dpad.left, _ => g.dpad.right,
                    };
                    pads[i].held.Add((b, 1f, 0f, now + (w.Length > 3 ? F(A(3)) : 0.1f)));
                }
            }
        }

        void Update()
        {
            foreach (var p in pads)
            {
                p.held.RemoveAll(h => Time.realtimeSinceStartup > h.until);
                if (p.pad is DualSenseGamepadHID ps5) { SendUsbReport(ps5, p); continue; }
                using (StateEvent.FromDefaultStateFor(p.pad, out var e))
                {
                    foreach (var h in p.held)
                        if (h.what is StickControl s) s.WriteValueIntoEvent(new Vector2(h.x, h.y), e);
                        else ((InputControl<float>)h.what).WriteValueIntoEvent(h.x, e);
                    InputSystem.QueueEvent(e);
                }
            }
        }

        /// <summary>The bytes a real PS5 controller sends over USB, so the test goes the same way as the real thing.</summary>
        [StructLayout(LayoutKind.Explicit, Size = 64)]
        struct UsbReport : IInputStateTypeInfo
        {
            public UnityEngine.InputSystem.Utilities.FourCC format => new UnityEngine.InputSystem.Utilities.FourCC('H', 'I', 'D');
            [FieldOffset(0)] public byte id;
            [FieldOffset(1)] public byte leftX;
            [FieldOffset(2)] public byte leftY;
            [FieldOffset(3)] public byte rightX;
            [FieldOffset(4)] public byte rightY;
            [FieldOffset(5)] public byte l2;
            [FieldOffset(6)] public byte r2;
            [FieldOffset(8)] public byte buttons0;
            [FieldOffset(9)] public byte buttons1;
        }

        static void SendUsbReport(DualSenseGamepadHID g, PretendPad p)
        {
            byte Axis(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(128f + v * 127.5f), 0, 255); // up is 0
            // A stick at rest is never exactly in the middle.
            var r = new UsbReport { id = 1, leftX = 126, leftY = 129, rightX = 130, rightY = 127, buttons0 = 8 };
            foreach (var h in p.held)
            {
                if (h.what == g.leftStick) { r.leftX = Axis(h.x); r.leftY = Axis(-h.y); }
                else if (h.what == g.rightStick) { r.rightX = Axis(h.x); r.rightY = Axis(-h.y); }
                else if (h.what == g.leftTrigger) { r.l2 = 255; r.buttons1 |= 4; }
                else if (h.what == g.rightTrigger) { r.r2 = 255; r.buttons1 |= 8; }
                else if (h.what == g.dpad.up) r.buttons0 = (byte)(r.buttons0 & 0xF0);
                else if (h.what == g.dpad.right) r.buttons0 = (byte)((r.buttons0 & 0xF0) | 2);
                else if (h.what == g.dpad.down) r.buttons0 = (byte)((r.buttons0 & 0xF0) | 4);
                else if (h.what == g.dpad.left) r.buttons0 = (byte)((r.buttons0 & 0xF0) | 6);
                else if (h.what == g.buttonWest) r.buttons0 |= 0x10;
                else if (h.what == g.buttonSouth) r.buttons0 |= 0x20;
                else if (h.what == g.buttonEast) r.buttons0 |= 0x40;
                else if (h.what == g.buttonNorth) r.buttons0 |= 0x80;
                else if (h.what == g.leftShoulder) r.buttons1 |= 1;
                else if (h.what == g.rightShoulder) r.buttons1 |= 2;
                else if (h.what == g.selectButton) r.buttons1 |= 0x10;
                else if (h.what == g.startButton) r.buttons1 |= 0x20;
            }
            InputSystem.QueueStateEvent(g, r);
        }

        void Log(string text) => Debug.Log($"[AutoTest] {mode} {text}");

        IEnumerator Run()
        {
            yield return null;
            yield return null; // let GameUI register network prefabs first
            yield return new WaitForSecondsRealtime(delay);
            var nm = NetworkManager.Singleton;
            var transport = nm.GetComponent<UnityTransport>();
            bool ok = true;
            if (mode == "solo" || mode == "intro")
            {
                FindAnyObjectByType<GameUI>().DevSolo(mode == "intro");
                if (storyboard != null) yield return Storyboard();
            }
            else if (mode == "host")
            {
                CrewDoor.Prepare(nm);
                transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
                ok = nm.StartHost();
            }
            else if (mode == "client")
            {
                CrewDoor.Prepare(nm);
                transport.SetConnectionData(address, port);
                ok = nm.StartClient();
            }
            Log($"started={ok}");
            if (agent > 0)
            {
                var a = gameObject.AddComponent<AgentPlayer>();
                (a.number, a.folder, a.crewSize, a.speed) = (agent, agentDir, agentCrew, agentSpeed);
            }

            float start = Time.realtimeSinceStartup, nextLog = 0f, lastLog = start;
            int lastFrame = Time.frameCount;
            while (Time.realtimeSinceStartup - start < seconds)
            {
                float t = Time.realtimeSinceStartup - start + delay;
                var me = JanitorPlayer.Local;
                if (me != null && sweeping)
                {
                    sweepYaw += 60f * Time.unscaledDeltaTime;
                    me.DevAim(sweepYaw, 40f);
                }
                if (me != null && scan >= 0f)
                {
                    scan += Time.unscaledDeltaTime / 20f;
                    sweepYaw += 220f * Time.unscaledDeltaTime;
                    me.DevAim(sweepYaw, Mathf.Lerp(82f, -80f, scan));
                }
                if (me != null && finishing)
                {
                    var left = CleaningJob.Remaining();
                    if (left.Count > 0) Wash(me, left[left.Count - 1]);
                }
                while (steps.Count > 0 && t >= steps[0].at)
                {
                    var w = steps[0].words;
                    steps.RemoveAt(0);
                    Do(w);
                    if (tour != null) { yield return Tour(); tour = null; }
                }

                if (t >= nextLog)
                {
                    nextLog = Mathf.Floor(t) + 1f;
                    float now = Time.realtimeSinceStartup, fps = (Time.frameCount - lastFrame) / Mathf.Max(0.001f, now - lastLog);
                    lastFrame = Time.frameCount;
                    lastLog = now;
                    var c = CrewState.Instance;
                    string ups = "";
                    if (c != null) for (int u = 0; u < CrewData.Upgrades.Length; u++) ups += c.UpgradeLevel(u);
                    Log($"t={t:0.0} fps={fps:0} players={FindObjectsByType<JanitorPlayer>().Length} solo={GameUI.Solo} station={CleaningJob.Station} " +
                        $"clean={CleaningJob.Progress() * 100f:0.00}% things={CleaningJob.SurfacesDone}/{CleaningJob.SurfaceCount}" +
                        (c == null ? "" : $" bank={c.Bank} upgrades={ups} fuses={c.FusesFound}/{c.FusesIn} breakers={c.BreakersThrown} power={c.PowerOn} terminal={c.TerminalOnline} repairs={c.Repairs} ready={c.ShipReady} unlocked={c.Unlocked} gun={CrewState.HasGun} secrets={Finds.Count(c.FindsHere, Mathf.Max(0, c.Station))}") +
                        (me == null ? "" : $" door={PortOpener.Now}{(PortOpener.Trouble == "" ? "" : " (" + PortOpener.Trouble + ")")} voice={(VoiceChat.Sending ? "sending" : "-")} mic={(VoiceChat.MicOn ? "on" : "off")} loud={VoiceChat.Loudness:0} at={me.transform.position:0.0} target={(me.Target != null ? me.Target.kind + " " + me.Target.index : "-")} yaw={me.transform.eulerAngles.y:0} pitch={me.cameraPivot.localEulerAngles.x:0} foam={me.Foam01:0.0} aim={(me.AimSurface != null ? me.AimSurface.DisplayName : "-")}") +
                        (pads.Count == 0 ? "" : $" | {Controls.DevState} choice={Ui.Focused} play={GameUI.GameplayInput} pointer={Cursor.visible} screen={Screen.width}x{Screen.height}{(Screen.fullScreen ? " full" : "")} text={GameSettings.TextSize:0.00} scale={Ui.Scale:0.00}"));
                }
                yield return null;
            }
            Log("done");
            PortOpener.Close();
            nm.Shutdown();
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }

        // ---------- Voice ----------

        static float[] ReadWav(string file)
        {
            var b = System.IO.File.ReadAllBytes(file);
            var s = new float[(b.Length - 44) / 2];
            for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(b, 44 + i * 2) / 32768f;
            return s;
        }

        static void WriteWav(string file, List<float> s, int rate)
        {
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(file)))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + s.Count * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(s.Count * 2);
                foreach (float v in s) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
            }
        }

        void Ear(bool start, string file)
        {
            var ears = new List<(string name, VoiceEar ear)>();
            foreach (var p in FindObjectsByType<JanitorPlayer>()) if (p.DevEar != null) ears.Add((p.PlayerName, p.DevEar));
            if (VoiceChat.DevOwnEar != null) ears.Add(("own", VoiceChat.DevOwnEar));
            foreach (var (name, ear) in ears)
            {
                Log($"ear {name}: talking={ear.Talking} level={ear.Level:0.00} packets={ear.DevPackets} lost={ear.DevLost} late={ear.DevLate} dry={ear.DevDry}");
                if (start) { ear.DevTape = new List<float>(1 << 20); continue; }
                var tape = ear.DevTape;
                ear.DevTape = null;
                if (tape != null && file != "") WriteWav($"{file}.{name}.wav", new List<float>(tape), AudioSettings.outputSampleRate);
            }
        }

        void Do(string[] w)
        {
            string A(int i) => i < w.Length ? w[i] : "";
            int n = (int)F(A(2));
            var me = JanitorPlayer.Local;
            var crew = CrewState.Instance;
            Log("> " + string.Join(" ", w));
            switch (w[1])
            {
                case "goto": GoTo(me, A(2), A(2) == "secret" ? (int)F(A(3)) * 4 + (int)F(A(4)) : (int)F(A(3))); break;
                case "kit": StartCoroutine(Kit(crew)); break;
                case "pad": case "press": case "press2": case "stick": case "trigger": PadCommand(w); break;
                case "key": InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.F10)); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); break;
                case "foam": me.DevFoam(); break;
                case "grab": StartCoroutine(Grab(me, n)); break;
                case "use": me.DevUse(); break;
                case "at": me.DevTeleport(StationRoot.Current.transform.TransformPoint(new Vector3(F(A(2)), F(A(3)), F(A(4))))); break;
                case "look": LookAt(me, StationRoot.Current.transform.TransformPoint(new Vector3(F(A(2)), F(A(3)), F(A(4))))); break;
                case "spray": me.DevAutoSpray = n != 0; break;
                case "sweep": sweeping = n != 0; break;
                case "scan": scan = n != 0 ? 0f : -1f; break;
                case "order": StartCoroutine(Order(crew)); break;
                case "breaker": crew.RequestUse(Interactable.Kind.Breaker, n); break;
                case "clean":
                    if (A(2) == "terminal") Wash(me, StationRoot.Current.terminal);
                    else foreach (var s in CleaningJob.Remaining()) if (s.DisplayName.StartsWith(A(2), StringComparison.OrdinalIgnoreCase)) { Wash(me, s); break; }
                    break;
                case "speed": GameUI.DevSpeed = n; Time.maximumDeltaTime = 0.02f; Application.targetFrameRate = -1; break;
                case "wash": StartCoroutine(ReallyWash(me, string.Join(" ", w, 2, w.Length - 2))); break;
                case "finish": finishing = n != 0; break;
                case "buy": crew.RequestBuy(n); break;
                case "repair": crew.RequestRepair(n); break;
                case "travel": crew.RequestTravel(n); break;
                case "screen": GameUI.DevOpen(A(2) == "shop" ? 0 : A(2) == "ship" ? 1 : A(2) == "pause" ? 2 : A(2) == "notebook" ? 3 : -1); break;
                case "voice": GameSettings.VoiceMode = A(2) == "off" ? VoiceMode.Off : A(2) == "open" ? VoiceMode.OpenMic : VoiceMode.HoldToTalk; break;
                case "talk": VoiceChat.DevTalk = n != 0; break;
                case "mute": VoiceChat.Mute((ulong)n, F(A(3)) != 0f); break;
                case "ear": Ear(n != 0, A(3)); break;
                case "door": if (A(2) == "look") Log("door: " + PortOpener.DevLook()); else if (n != 0) PortOpener.Open(port); else PortOpener.Close(); break;
                case "page": GameUI.DevPage(A(2)); break;
                case "text": GameSettings.TextSize = F(A(2)); break;
                case "window": Screen.SetResolution((int)F(A(2)), (int)F(A(3)), A(4) == "full" ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); break;
                case "shot": ScreenCapture.CaptureScreenshot(A(2)); break;
                case "tour": tour = A(2); break;
                default: Log("unknown command " + w[1]); break;
            }
        }

        /// <summary>
        /// The honest way: a tireless janitor who walks to the nearest dirty thing and sprays it until it's done,
        /// moving the aim no faster than a person would. Shows what a job pays per minute and finds things that can't be finished.
        /// </summary>
        IEnumerator ReallyWash(JanitorPlayer me, string only)
        {
            const float AimSpeed = 70f, WalkSpeed = 4f; // degrees and metres a second
            var spots = new List<(Vector3 at, int pixel)>();
            var inView = new List<(Vector3 at, int pixel)>();
            var givenUp = new HashSet<DirtMaskSurface>();
            var tr = StationRoot.Current;
            float clock = 0f, nextReport = 60f;
            int body = 1 << 0 | 1 << JanitorPlayer.BodyOnlyLayer, washed = 0;
            void Tick() { clock += Time.deltaTime; if (clock >= nextReport) { nextReport += 60f; Log($"minute {clock / 60f:0}: {washed} things, station {CleaningJob.Progress() * 100f:0.0}%, bank {CrewState.Instance.Bank}"); } }

            while (true)
            {
                DirtMaskSurface s = null;
                float best = float.MaxValue;
                foreach (var d in CleaningJob.Remaining())
                {
                    if (givenUp.Contains(d) || (only != "" && !d.DisplayName.Equals(only, StringComparison.OrdinalIgnoreCase))) continue;
                    float far = Mathf.Sqrt(d.Bounds.SqrDistance(me.transform.position)) + (d.room == tr.RoomAt(me.transform.position + Vector3.up) ? 0f : 8f);
                    if (far < best) { best = far; s = d; }
                }
                if (s == null) break;
                float t0 = clock;
                s.DevSpots(spots);
                int stuck = 0;
                while (!s.IsComplete && stuck < 6)
                {
                    // Where to stand: try places round it, keep the one that sees most dirt
                    var dirty = new List<Vector3>();
                    foreach (var p in spots) if (s.Pixels[p.pixel] > 0) dirty.Add(p.at);
                    if (dirty.Count == 0) { stuck = 99; break; }
                    Vector3 stand = Vector3.zero;
                    float score = 0f;
                    for (int i = 0; i < 160; i++)
                    {
                        var near = dirty[UnityEngine.Random.Range(0, dirty.Count)];
                        var off = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward * UnityEngine.Random.Range(0.6f, 4f);
                        var foot = new Vector3(near.x + off.x, tr.transform.position.y + 0.05f + (i % 2 == 0 ? 0f : UnityEngine.Random.Range(0f, 5.5f)), near.z + off.z);
                        if (tr.RoomAt(foot + Vector3.up * 1.6f) == "" || Physics.CheckCapsule(foot + Vector3.up * 0.42f, foot + Vector3.up * 1.4f, 0.36f, body)) continue;
                        int sees = 0;
                        for (int k = 0; k < 24; k++) if (Sees(me, foot + Vector3.up * 1.55f, dirty[UnityEngine.Random.Range(0, dirty.Count)])) sees++;
                        if (sees > score) { score = sees; stand = foot; }
                    }
                    if (score == 0f) { stuck++; yield return null; Tick(); continue; }
                    if (clock - t0 > 90f) { Log($"slow: {s.DisplayName} {s.Clean01 * 100f:0.0}% clean, {dirty.Count} of {spots.Count} spots dirty, e.g. {tr.transform.InverseTransformPoint(dirty[0])}, from {tr.transform.InverseTransformPoint(stand)} seeing {score}/24"); if (clock - t0 > 240f) break; }
                    float walk = Vector3.Distance(stand, me.transform.position) / WalkSpeed;
                    me.DevAutoSpray = false;
                    me.DevTeleport(stand);
                    for (float w = 0f; w < walk; w += Time.deltaTime) { yield return null; if (me == null) yield break; Tick(); }
                    me.DevAutoSpray = true;

                    inView.Clear();
                    foreach (var p in spots) if (s.Pixels[p.pixel] > 0 && Sees(me, stand + Vector3.up * 1.6f, p.at)) inView.Add(p);
                    long before = s.CurrentDirt;
                    float since = 0f;
                    while (!s.IsComplete && since < 1.5f)
                    {
                        me.DevTeleport(stand); // hovering, if it's up high
                        var eye = me.playerCamera.transform.position;
                        var fwd = me.playerCamera.transform.forward;
                        Vector3 goal = Vector3.zero;
                        float closest = float.MaxValue;
                        foreach (var p in inView)
                        {
                            if (s.Pixels[p.pixel] == 0) continue;
                            float a = Vector3.Angle(fwd, p.at - eye);
                            if (a < closest) { closest = a; goal = p.at; }
                        }
                        if (closest == float.MaxValue) break;
                        LookAt(me, eye + Vector3.RotateTowards(fwd, (goal - eye).normalized, AimSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f));
                        yield return null;
                        if (me == null) yield break;
                        Tick();
                        since = s.CurrentDirt < before ? 0f : since + Time.deltaTime;
                        before = s.CurrentDirt;
                    }
                    if (since >= 1.5f) { stuck++; Log($"no progress: {s.DisplayName}, aiming at {me.AimSurface} from {me.playerCamera.transform.position}"); }
                }
                me.DevAutoSpray = false;
                if (s.IsComplete) washed++;
                else givenUp.Add(s);
                Log($"{(s.IsComplete ? "washed" : "PROBLEM: could not finish")} {s.DisplayName} in {s.room} ({s.Area:0.0} m2, {s.Clean01 * 100f:0}%) in {clock - t0:0.0} s");
            }
            Log($"wash finished: {washed} things in {clock / 60f:0.0} minutes, {givenUp.Count} given up, bank {CrewState.Instance.Bank}");
        }

        static bool Sees(JanitorPlayer me, Vector3 eye, Vector3 at)
        {
            var d = at - eye;
            float far = d.magnitude;
            if (far > me.SprayRange - 0.1f) return false;
            return Physics.Raycast(eye, d / far, out var h, far + 0.3f, JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore) && Vector3.Distance(h.point, at) < 0.22f;
        }

        static IEnumerator Order(CrewState crew)
        {
            foreach (int b in crew.BreakerOrder)
            {
                crew.RequestUse(Interactable.Kind.Breaker, b);
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        static IEnumerator Kit(CrewState crew)
        {
            for (int i = 0; i < CrewState.FuseCount; i++) crew.RequestUse(Interactable.Kind.Fuse, i);
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < CrewState.FuseCount; i++) crew.RequestUse(Interactable.Kind.FuseBox, 0);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Order(crew);
            yield return new WaitForSecondsRealtime(0.3f);
            for (int i = 0; i < CrewData.Stations[crew.Station].gear.Length; i++) crew.RequestUse(Interactable.Kind.Gear, i);
        }

        /// <summary>Gets a secret the way a player has to: from the floor, with a real jump and the real jetpack.</summary>
        IEnumerator Grab(JanitorPlayer me, int step)
        {
            Interactable it = null;
            foreach (var i in FindObjectsByType<Interactable>()) if (i.kind == Interactable.Kind.Secret && i.index == step) it = i;
            if (it == null) { Log($"PROBLEM: no secret {step} to grab"); yield break; }
            float began = Time.time;
            while (it != null && it.isActiveAndEnabled && Time.time - began < 8f)
            {
                var at = it.transform.position;
                LookAt(me, at);
                me.DevJet = me.playerCamera.transform.position.y < at.y + 0.5f;
                if (me.Target == it) { me.DevUse(); Log($"grabbed secret {step} after {Time.time - began:0.0} s, feet at {me.transform.position.y:0.0} m, fuel left {me.Fuel01 * 100f:0}%"); break; }
                yield return null;
            }
            me.DevJet = false;
            if (Time.time - began >= 8f) Log($"PROBLEM: could not reach secret {step} by jetpack");
        }

        static void LookAt(JanitorPlayer me, Vector3 to)
        {
            var d = to - me.playerCamera.transform.position;
            me.DevAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        /// <summary>Finds a free spot near a thing you can use, stands there and looks at it.</summary>
        void GoTo(JanitorPlayer me, string what, int index)
        {
            var kind = what == "fuse" ? Interactable.Kind.Fuse : what == "box" ? Interactable.Kind.FuseBox : what == "breaker" ? Interactable.Kind.Breaker : what == "ship" ? Interactable.Kind.Ship
                : what == "chart" ? Interactable.Kind.Chart : what == "lock" ? Interactable.Kind.Lock : what == "gear" ? Interactable.Kind.Gear : what == "secret" ? Interactable.Kind.Secret : Interactable.Kind.Terminal;
            foreach (var it in FindObjectsByType<Interactable>())
            {
                if (it.kind != kind || it.index != index) continue;
                var at = it.transform.position;
                float floor = StationRoot.Current.transform.position.y;
                foreach (float up in new[] { 0f, 0.7f, 2f, 3.5f, 4.6f })
                for (float r = 0.7f; r <= it.range + 1.5f; r += 0.3f)
                for (int i = 0; i < 16; i++)
                {
                    var p = at + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * r;
                    p.y = floor + 0.05f + up;
                    var eye = p + Vector3.up * 1.6f;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.4f, 0.4f, ~(1 << JanitorPlayer.SprayOnlyLayer | 1 << 2 | 1 << me.gameObject.layer))) continue;
                    if (up == 0f && !Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, 0.7f)) continue;
                    if (Vector3.Distance(eye, at) > it.range - 0.1f || StationRoot.Current.RoomAt(p + Vector3.up) == "") continue;
                    if (Physics.Linecast(eye, Vector3.MoveTowards(at, eye, 0.35f), JanitorPlayer.SprayMask)) continue;
                    me.DevTeleport(p);
                    StartCoroutine(LookSoon(me, at));
                    Log($"{(up > 0f ? $"hovering {up} m up, " : "standing ")}{Vector3.Distance(eye, at):0.0} m from {it.kind} {it.index} in {StationRoot.Current.RoomAt(p)}");
                    return;
                }
                Log($"PROBLEM: nowhere to stand to use {it.kind} {it.index} at {at}");
                return;
            }
            Log($"PROBLEM: no {kind} {index} in the scene");
        }

        static IEnumerator LookSoon(JanitorPlayer me, Vector3 at)
        {
            yield return null;
            LookAt(me, at);
        }

        /// <summary>Washes all of one thing with one huge networked stroke (which also splashes its neighbours).</summary>
        static void Wash(JanitorPlayer me, DirtMaskSurface s)
        {
            for (int i = 0; i < 4 && !s.IsComplete; i++) me.DevStroke(s.Center, s.Facing, s.Bounds.extents.magnitude * 2.2f + 0.3f, 1f);
        }

        IEnumerator Storyboard()
        {
            System.IO.Directory.CreateDirectory(storyboard);
            var story = FindAnyObjectByType<IntroDirector>();
            for (int i = 0; i <= IntroDirector.ShotCount; i++)
            {
                story.DevShow(i);
                yield return new WaitForSecondsRealtime(1f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(storyboard, $"story{i:00}.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }
        }

        // Close-ups of each janitor, front and back.
        static readonly Vector3 Studio = new Vector3(-1.5f, 0f, -1f);

        IEnumerator Portraits(Camera cam)
        {
            MenuCamera.Show(true);
            var rookie = FindAnyObjectByType<JanitorRig>();
            foreach (var r in FindObjectsByType<JanitorRig>()) if (r.name == "Rookie") rookie = r;
            rookie.transform.SetPositionAndRotation(Studio, Quaternion.Euler(0f, 180f, 0f));
            var menuCam = FindAnyObjectByType<MenuCamera>();
            menuCam.enabled = false;
            menuCam.GetComponent<Camera>().enabled = false;
            for (int i = 0; i < 6; i++)
            {
                rookie.Carry(i != 0 && i != 1, i >= 3);
                rookie.SetLook(i % 4);
                rookie.wave = i == 1 ? 1f : 0f;
                rookie.spraying = i == 2 || i == 3;
                rookie.pitch = i == 3 ? 55f : 0f;
                Vector3 from = i == 4 ? new Vector3(0.9f, 1.6f, 2.2f) : i == 5 ? new Vector3(0.1f, 1.62f, -0.95f) : new Vector3(-0.9f, 1.35f, -2.3f);
                cam.transform.position = Studio + from;
                cam.transform.LookAt(Studio + Vector3.up * (i == 5 ? 1.58f : 0.98f));
                cam.fieldOfView = i == 5 ? 42f : 48f;
                yield return new WaitForSecondsRealtime(1.4f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(tour, $"janitor{i}.png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }

            // Everybody's face, from the front and a bit to the side
            rookie.spraying = false;
            rookie.pitch = 0f;
            for (int i = 0; i < Cast.Names.Length * 2; i++)
            {
                rookie.SetLook(i / 2);
                cam.transform.position = Studio + (i % 2 == 0 ? new Vector3(-0.02f, 1.66f, -0.95f) : new Vector3(-0.78f, 1.7f, -0.55f));
                cam.transform.LookAt(Studio + Vector3.up * 1.57f);
                cam.fieldOfView = 44f;
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(tour, $"face{i / 2}{(i % 2 == 0 ? "a" : "b")}.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }

            // On the move: walking right across the picture, then flying
            rookie.spraying = false;
            rookie.pitch = 0f;
            rookie.SetLook(0);
            rookie.Carry(false, false);
            for (int i = 6; i < 9; i++)
            {
                rookie.transform.rotation = Quaternion.Euler(0f, i == 7 ? 150f : 90f, 0f);
                var dir = rookie.transform.forward;
                float t0 = Time.time, snap = i == 7 ? 1.14f : 1f;
                bool shot = false;
                while (Time.time - t0 < 1.3f)
                {
                    float k = Time.time - t0;
                    rookie.transform.position = Studio + dir * ((k - 1f) * 4.5f) + Vector3.up * (i == 8 ? 1.3f : 0f);
                    cam.transform.position = rookie.transform.position + new Vector3(0.4f, 1.2f, -2.7f);
                    cam.transform.LookAt(rookie.transform.position + Vector3.up * 0.95f);
                    if (!shot && k > snap) { shot = true; ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(tour, $"janitor{i}.png")); }
                    yield return null;
                }
            }
        }

        IEnumerator Tour()
        {
            System.IO.Directory.CreateDirectory(tour);
            var uis = FindObjectsByType<GameUI>();
            foreach (var ui in uis) ui.enabled = false;
            var me = JanitorPlayer.Local;
            var from = me != null ? me.playerCamera : Camera.main;
            var go = new GameObject("TourCamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(from);
            cam.depth = 50f;
            cam.enabled = true;
            go.AddComponent<StationPost>().shader = from.GetComponent<StationPost>().shader;
            foreach (var v in StationRoot.Current.photoSpots)
            {
                go.transform.position = StationRoot.Current.transform.TransformPoint(v.from);
                go.transform.LookAt(StationRoot.Current.transform.TransformPoint(v.at));
                cam.fieldOfView = v.fov;
                yield return new WaitForSecondsRealtime(0.4f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(tour, v.name + ".png"));
                yield return new WaitForSecondsRealtime(0.4f);
            }
            if (mode == "menu") yield return Portraits(cam);
            Destroy(go);
            foreach (var ui in uis) ui.enabled = true;
            Log("tour done");
        }
    }
}
