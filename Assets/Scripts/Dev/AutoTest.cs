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
    ///   foam               fire the Suds Cannon, or the alternative fire of what's in hand
    ///   hold N             take gun N in hand (alt 1|0 holds its alternative fire, emote N performs)
    ///   goto part|trash|monster|incinerator [N]; litter N picks up N piles at once; feed SHELF N; wear LOOK COSTUME
    ///   gift MONEY PARTS PERMILLE   money, ship parts (a bit each) and how clean Bay 7 has been, for free (host)
    ///   use                press E on whatever we're looking at
    ///   at X Y Z           stand there (station coordinates)
    ///   look X Y Z         look at that point
    ///   fly X Y Z          get there with the real jetpack and land on it, with feet at that height
    ///   spray 1|0          hold or let go of the sprayer (sweep 1|0 waves it about)
    ///   scan 1|0           like sweep, but works its way from the floor to the ceiling over 20 s
    ///   order              throw the breakers in the right order
    ///   breaker N          throw one breaker
    ///   clean terminal     wash just the upgrade terminal
    ///   clean NAME         wash the first dirty thing with that name
    ///   wash [NAME]        really clean it (or everything), the way a player would, and time it
    ///   career [greedy]    wash everything and shop along the way: sensibly, or spending every credit as soon as the shop allows
    ///   speed N            run the clock N times faster
    ///   finish 1|0         wash one thing per frame until told to stop
    ///   jump N             skip to shot N of the story that is on
    ///   buy N / repair N / travel N;  station N   go there even if the ship is in bits (host)
    ///   event blackout|gravity|surge|meteors|off   make something go wrong now (host)
    ///   screen shop|ship|pause|notebook|none
    ///   gallery FOLDER     line-ups of every character, costume, gun and emote, away from the station
    ///   bench [SECONDS] [here]   full speed at every photo spot, and what each one costs;  gfx quality|fps|msaa|lights|shadows|cascades|post|hiding N
    ///   hidecheck N [FOLDER]   looks around from N random places: is anything left out because the game thinks it is hidden?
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
    ///   movein FOLDER KEY    fetch saves from that folder (into "movein-test" in the save folder) and settings from that registry key
    /// Played by typing: see AgentPlayer.cs.
    /// -voicefile FILE.wav   say this (16,000 samples a second, 16 bit, mono) over and over instead of using a microphone
    /// Others: -quality N (0 low, 1 medium, 2 high, 3 as filmed) -seconds N -delay N -port N -address IP -name NAME -savefile FILE -freshsave -uncapped -quiet -badnet -gameversion X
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
                    case "-quality": PictureQuality.Override = (int)F(Arg(i + 1)); break;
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
            PictureQuality.Apply();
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

        /// <summary>What happens to an old player's saves and settings (MovingDay.cs), with made-up ones.</summary>
        void MoveIn(string from, string key)
        {
            string to = System.IO.Path.Combine(Application.persistentDataPath, "movein-test");
            int files = MovingDay.MoveFiles(from, to), settings = MovingDay.MoveSettings(key, "autotest.moved.");
            Log($"movein: {files} saves, {settings} settings; look={PlayerPrefs.GetInt("autotest.moved.look", -1)} textSize={PlayerPrefs.GetFloat("autotest.moved.textSize", -1f)} " +
                $"playerName={PlayerPrefs.GetString("autotest.moved.playerName", "?")} crewId={PlayerPrefs.GetString("autotest.moved.crewId", "?").Length} letters");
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
                    if (me != null)
                        for (int tab = 0; tab < Armory.Tabs; tab++)
                        {
                            ups += tab < Armory.Guns.Length ? (tab > 0 ? "/" : "") + (me.Kit.Owns(tab) ? "G" : "-") + (me.Kit.HasAlt(tab) ? "A" : "-") : "/";
                            for (int slot = 0; slot < Armory.PartsOf(tab).Length; slot++) ups += me.Kit.Level(tab, slot);
                        }
                    if (c != null && me != null) ups += $" held={me.Held} trash={me.Trash} look={me.Look} costume={me.Costume} rank={c.Rank} career={c.Career} parts={c.PartsFound} free={c.FreeToSpend}";
                    Log($"t={t:0.0} fps={fps:0} players={FindObjectsByType<JanitorPlayer>().Length} solo={GameUI.Solo} station={CleaningJob.Station} " +
                        $"clean={CleaningJob.Progress() * 100f:0.00}% things={CleaningJob.SurfacesDone}/{CleaningJob.SurfaceCount}" +
                        (c == null ? "" : $" bank={c.Bank} upgrades={ups} fuses={c.FusesFound}/{c.FusesIn} breakers={c.BreakersThrown} power={c.PowerOn} terminal={c.TerminalOnline} repairs={c.Repairs} ready={c.ShipReady} unlocked={c.Unlocked} gun={CrewState.HasGun} secrets={Finds.Count(c.FindsHere, Mathf.Max(0, c.Station))}") +
                        (me == null ? "" : $" door={PortOpener.Now}{(PortOpener.Trouble == "" ? "" : " (" + PortOpener.Trouble + ")")} voice={(VoiceChat.Sending ? "sending" : "-")} mic={(VoiceChat.MicOn ? "on" : "off")} loud={VoiceChat.Loudness:0} at={me.transform.position:0.0} target={(me.Target != null ? me.Target.kind + " " + me.Target.index : "-")} yaw={me.transform.eulerAngles.y:0} pitch={me.cameraPivot.localEulerAngles.x:0} loaded={me.Loaded01(me.Held):0.0} aim={(me.AimSurface != null ? me.AimSurface.DisplayName : "-")}") +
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
                case "hold": me.DevHold(n); break;
                case "alt": me.DevAutoAlt = n != 0; break;
                case "emote": me.Emote(n); break;
                case "gift": crew.DevGift(n, (int)F(A(3)), (int)F(A(4))); break;
                case "litter":
                    foreach (var t in StationRoot.Current.trash) if (t.isActiveAndEnabled && n-- > 0) crew.RequestUse(Interactable.Kind.Trash, t.index);
                    break;
                case "burn": crew.RequestUse(Interactable.Kind.Incinerator, 0); break;
                case "part": crew.RequestUse(Interactable.Kind.Part, n); break;
                case "feed": crew.RequestFeed((Wardrobe.Shelf)n, (int)F(A(3))); break;
                case "wear": crew.RequestWear(n, (int)F(A(3))); break;
                case "tab": GameUI.DevTab(n); break;
                case "everywhere": StartCoroutine(Everywhere(me)); break;
                case "grab": StartCoroutine(Grab(me, n)); break;
                case "use": me.DevUse(); break;
                case "at": me.DevTeleport(StationRoot.Current.transform.TransformPoint(new Vector3(F(A(2)), F(A(3)), F(A(4))))); break;
                case "fly": StartCoroutine(FlyTo(me, StationRoot.Current.transform.TransformPoint(new Vector3(F(A(2)), F(A(3)), F(A(4)))))); break;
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
                case "career": StartCoroutine(ReallyWash(me, "", true, A(2) == "greedy")); break;
                case "wash": StartCoroutine(ReallyWash(me, string.Join(" ", w, 2, w.Length - 2))); break;
                case "finish": finishing = n != 0; break;
                case "buy": crew.RequestBuy(n); break;
                case "repair": crew.RequestRepair(n); break;
                case "travel": crew.RequestTravel(n); break;
                case "jump": FindAnyObjectByType<IntroDirector>().DevJump(n); break;
                case "station": crew.DevStation(n); break;
                case "event": crew.DevEvent(A(2)); break;
                case "screen": GameUI.DevOpen(A(2) == "shop" ? 0 : A(2) == "ship" ? 1 : A(2) == "pause" ? 2 : A(2) == "notebook" ? 3 : A(2) == "monster" ? 4 : A(2) == "emotes" ? 5 : -1); break;
                case "voice": GameSettings.VoiceMode = A(2) == "off" ? VoiceMode.Off : A(2) == "open" ? VoiceMode.OpenMic : VoiceMode.HoldToTalk; break;
                case "talk": VoiceChat.DevTalk = n != 0; break;
                case "mute": VoiceChat.Mute((ulong)n, F(A(3)) != 0f); break;
                case "ear": Ear(n != 0, A(3)); break;
                case "door": if (A(2) == "look") Log("door: " + PortOpener.DevLook()); else if (n != 0) PortOpener.Open(port); else PortOpener.Close(); break;
                case "page": GameUI.DevPage(A(2)); break;
                case "text": GameSettings.TextSize = F(A(2)); break;
                case "movein": MoveIn(A(2), string.Join(" ", w, 3, w.Length - 3)); break;
                case "window": Screen.SetResolution((int)F(A(2)), (int)F(A(3)), A(4) == "full" ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed); break;
                case "shot": ScreenCapture.CaptureScreenshot(A(2)); break;
                case "tour": tour = A(2); break;
                case "bench": StartCoroutine(Bench(A(2) == "" ? 1.5f : F(A(2)), A(3) == "here")); break;
                case "hidecheck": StartCoroutine(HideCheck(n, A(3))); break;
                case "gfx":
                    if (A(2) == "msaa") QualitySettings.antiAliasing = (int)F(A(3));
                    else if (A(2) == "lights") QualitySettings.pixelLightCount = (int)F(A(3));
                    else if (A(2) == "shadows") QualitySettings.shadows = (ShadowQuality)(int)F(A(3));
                    else if (A(2) == "cascades") QualitySettings.shadowCascades = (int)F(A(3));
                    else if (A(2) == "quality") GameSettings.Quality = (int)F(A(3));
                    else if (A(2) == "fps") GameSettings.FpsCounter = A(3) == "1";
                    else if (A(2) == "scale") PictureQuality.DevScale = F(A(3));
                    else if (A(2) == "hiding") foreach (var x in FindObjectsByType<Camera>()) x.useOcclusionCulling = A(3) == "1";
                    else if (A(2) == "post") foreach (var x in FindObjectsByType<StationPost>()) x.enabled = A(3) == "1";
                    break;
                case "gallery": StartCoroutine(Gallery(A(2))); break;
                default: Log("unknown command " + w[1]); break;
            }
        }

        /// <summary>
        /// The honest way: a tireless janitor who walks to the nearest dirty thing and sprays it until it's done,
        /// moving the aim no faster than a person would. Shows what a job pays per minute and finds things that can't be finished.
        /// </summary>
        /// <summary>Spends the crew's money the way a player might. Says when things became affordable.</summary>
        void Shop(JanitorPlayer me, bool greedy, float clock)
        {
            var crew = CrewState.Instance;
            string At() => $"minute {clock / 60f:0.0}, {CleaningJob.Progress() * 100f:0}% clean";
            float done = CleaningJob.Progress();
            for (int i = 0; i < crew.PartCount; i++) // finds the ship's parts on the way
                if (!crew.HasPart(i) && done > (i + 1) * 0.1f) crew.RequestUse(Interactable.Kind.Part, i);
            if (!crew.TerminalOnline) return;
            for (int guard = 0; guard < 60; guard++)
            {
                if (!greedy && done > 0.45f)
                    for (int i = 0; i < CrewData.Stations[crew.Station].repairs.Length; i++)
                    {
                        int had = crew.Repairs;
                        crew.RequestRepair(i);
                        if (crew.Repairs != had) Log($"CAREER repaired {i} at {At()}, bank {crew.Bank}");
                    }
                int best = -1, bestPrice = 0;
                bool saving = false;
                void Look(int item, float worth)
                {
                    var no = crew.CanBuy(item, me.Kit, out _, out int price, out _);
                    if (!greedy && item >= 100 && item < 200 && (no == Counter.No.Money || no == Counter.No.Ship) && price < 700 + crew.Bank) saving = true;
                    if (no == Counter.No.None && (best < 0 || price * worth < bestPrice)) (best, bestPrice) = (item, Mathf.RoundToInt(price * worth));
                }
                for (int g = 1; g <= Armory.Geyser; g++) Look(100 + g, 0.01f);
                int gun = me.Kit.Owns(Armory.Geyser) ? Armory.Geyser : me.Kit.Owns(Armory.Slinger) ? Armory.Slinger : Armory.Squirt;
                if (me.Held != gun) me.DevHold(gun);
                if (best < 0 && saving) break;
                Look(200 + gun, 0.6f);
                for (int slot = 0; slot < Armory.PartsOf(gun).Length; slot++) Look(gun * Armory.Slots + slot, 1f);
                if (greedy) for (int tab = 0; tab < Armory.Tabs; tab++) for (int slot = 0; slot < Armory.PartsOf(tab).Length; slot++) Look(tab * Armory.Slots + slot, 2f);
                if (greedy) for (int g = 0; g < Armory.Guns.Length; g++) Look(200 + g, 2f);
                if (best < 0) break;
                crew.CanBuy(best, me.Kit, out string name, out int cost, out _);
                crew.RequestBuy(best);
                Log($"CAREER bought {name} for {cost} at {At()}, bank {crew.Bank}, free {crew.FreeToSpend}");
            }
        }

        IEnumerator ReallyWash(JanitorPlayer me, string only, bool shop = false, bool greedy = false)
        {
            const float AimSpeed = 70f, WalkSpeed = 4f; // degrees and metres a second
            var spots = new List<(Vector3 at, int pixel)>();
            var inView = new List<(Vector3 at, int pixel)>();
            var givenUp = new HashSet<DirtMaskSurface>();
            var tr = StationRoot.Current;
            float clock = 0f, nextReport = 60f;
            int body = 1 << 0 | 1 << JanitorPlayer.BodyOnlyLayer, washed = 0;
            bool again = false;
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
                if (s == null)
                {
                    if (again || givenUp.Count == 0) break;
                    again = true; // it stands in random places, so what it gave up on gets a second go
                    givenUp.Clear();
                    continue;
                }
                float t0 = clock;
                s.DevSpots(spots);
                int stuck = 0;
                while (!s.IsComplete && stuck < 6)
                {
                    if (CrewState.Instance.Blackout) // walks to the breakers and back
                    {
                        float dark = clock;
                        me.DevAutoSpray = false;
                        while (clock - dark < 40f) { yield return null; if (me == null) yield break; Tick(); }
                        yield return Order(CrewState.Instance);
                        while (CrewState.Instance.Blackout && clock - dark < 120f) { yield return null; if (me == null) yield break; Tick(); }
                        Log($"power cut fixed at minute {clock / 60f:0.0}{(CrewState.Instance.Blackout ? ", PROBLEM: it was not" : "")}");
                    }
                    if (CrewState.Weightless > 0f) s.DevSpots(spots); // it won't keep still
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
                        // On the ground floor, on whatever is below, or in the air
                        var foot = new Vector3(near.x + off.x, tr.transform.position.y + 0.05f, near.z + off.z);
                        if (i % 3 == 1 && Physics.Raycast(new Vector3(foot.x, near.y + 0.5f, foot.z), Vector3.down, out var ground, 12f, body, QueryTriggerInteraction.Ignore)) foot.y = ground.point.y + 0.05f;
                        if (i % 3 == 2) foot.y = Mathf.Max(foot.y, near.y + UnityEngine.Random.Range(-5f, 1f));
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
                if (shop) Shop(me, greedy, clock);
                if (s.IsComplete) washed++;
                else givenUp.Add(s);
                Log($"{(s.IsComplete ? "washed" : "PROBLEM: could not finish")} {s.DisplayName} in {s.room} ({s.Area:0.0} m2, {s.Clean01 * 100f:0}%) in {clock - t0:0.0} s");
            }
            if (shop)
            {
                Shop(me, false, clock); // now for the ship
                Log($"CAREER {(CrewState.Instance.ShipReady ? "the ship can fly" : "PROBLEM: stuck, the ship can't fly")} at minute {clock / 60f:0.0}, bank {CrewState.Instance.Bank}, rank {CrewState.Instance.Rank}, upgrades {me.Kit}");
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

        /// <summary>Can somebody standing on the floor reach every ship part's hiding place and every trash pile?</summary>
        IEnumerator Everywhere(JanitorPlayer me)
        {
            var tr = StationRoot.Current;
            int bad = 0, all = 0;
            foreach (var it in tr.trash) { all++; if (!FromFloor(me, it.transform.position, it.range)) { bad++; Log($"PROBLEM: trash {it.index} at {tr.transform.InverseTransformPoint(it.transform.position)} in {tr.RoomAt(it.transform.position + Vector3.up * 0.2f)} can't be reached"); } yield return null; }
            foreach (var spot in tr.partSpots) { all++; if (!FromFloor(me, spot.position + Vector3.up * 0.08f, tr.partItems[0].range)) { bad++; Log($"PROBLEM: hiding place at {tr.transform.InverseTransformPoint(spot.position)} in {tr.RoomAt(spot.position + Vector3.up * 0.2f)} can't be reached"); } yield return null; }
            foreach (var r in tr.rooms) Log($"litter {r.name}: {Array.FindAll(tr.trash, t => r.bounds.Contains(t.transform.position + Vector3.up * 0.2f)).Length} piles, {Array.FindAll(tr.partSpots, t => r.bounds.Contains(t.position + Vector3.up * 0.2f)).Length} hiding places");
            Log($"everywhere: {all} things, {bad} out of reach");
        }

        static bool FromFloor(JanitorPlayer me, Vector3 at, float range)
        {
            float floor = StationRoot.Current.transform.position.y;
            if (at.y > floor + 3f) floor = at.y - 0.1f; // upstairs
            for (float r = 0.5f; r <= range; r += 0.25f)
            for (int i = 0; i < 24; i++)
            {
                var p = at + Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * r;
                p.y = floor + 0.05f;
                var eye = p + Vector3.up * 1.6f;
                if (Vector3.Distance(eye, at) > range || StationRoot.Current.RoomAt(p + Vector3.up) == "") continue;
                if (Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.4f, 0.36f, ~(1 << JanitorPlayer.SprayOnlyLayer | 1 << 2 | 1 << me.gameObject.layer))) continue;
                if (!Physics.Linecast(eye, Vector3.MoveTowards(at, eye, 0.35f), JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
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

        /// <summary>Jumps, flies over and lands, steering the way a careful player would.</summary>
        IEnumerator FlyTo(JanitorPlayer me, Vector3 to)
        {
            var body = me.GetComponent<CharacterController>();
            float began = Time.time, least = 1f, still = 0f;
            bool up = false;
            while (me != null && Time.time - began < 9f && still < 0.4f)
            {
                var gap = to - me.transform.position;
                var flat = new Vector3(gap.x, 0f, gap.z);
                up |= gap.y < -0.7f;
                float rise = me.DevVelocity.y;
                me.DevJet = !up && (body.isGrounded || rise < 2.2f) || up && gap.y > -0.35f && flat.magnitude > 0.5f;
                me.DevWalk = up || gap.y < 0.2f ? Vector3.ClampMagnitude(flat - new Vector3(me.DevVelocity.x, 0f, me.DevVelocity.z) * 0.25f, 1f) : Vector3.zero;
                least = Mathf.Min(least, me.Fuel01);
                still = body.isGrounded && flat.magnitude < 0.6f && Mathf.Abs(gap.y) < 0.3f ? still + Time.deltaTime : 0f;
                yield return null;
            }
            if (me == null) yield break;
            me.DevJet = false;
            me.DevWalk = Vector3.zero;
            Log($"{(still >= 0.4f ? "landed" : "PROBLEM: did not land")} at {StationRoot.Current.transform.InverseTransformPoint(me.transform.position)} after {Time.time - began:0.0} s, lowest fuel {least * 100f:0}%");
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
                : what == "chart" ? Interactable.Kind.Chart : what == "lock" ? Interactable.Kind.Lock : what == "gear" ? Interactable.Kind.Gear : what == "secret" ? Interactable.Kind.Secret
                : what == "part" ? Interactable.Kind.Part : what == "trash" ? Interactable.Kind.Trash : what == "monster" ? Interactable.Kind.Monster : what == "incinerator" ? Interactable.Kind.Incinerator : Interactable.Kind.Terminal;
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

        /// <summary>Everybody in a row in front of a plain wall, with everything there is to wear, hold and dance.</summary>
        IEnumerator Gallery(string folder)
        {
            System.IO.Directory.CreateDirectory(folder);
            var rookie = FindAnyObjectByType<IntroDirector>(FindObjectsInactive.Include).rookie;
            var root = new GameObject("Gallery").transform;
            root.position = new Vector3(0f, -600f, 0f);
            void Lamp(Vector3 at, Color c, float power)
            {
                var l = new GameObject("Lamp").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.localPosition = at;
                (l.color, l.intensity, l.range, l.renderMode) = (c, power, 16f, LightRenderMode.ForcePixel);
            }
            Lamp(new Vector3(3f, 4f, 5f), new Color(1f, 0.95f, 0.86f), 2.1f);
            Lamp(new Vector3(-4f, 2.5f, 4f), new Color(0.7f, 0.85f, 1f), 1.3f);
            Lamp(new Vector3(0f, 4f, -4f), new Color(1f, 0.8f, 0.6f), 1.6f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(root, false);
            floor.transform.localPosition = Vector3.down * 0.05f;
            floor.transform.localScale = new Vector3(14f, 0.1f, 5f);
            floor.GetComponent<Renderer>().material.color = new Color(0.2f, 0.32f, 0.38f);
            var film = new RenderTexture(1920, 760, 24) { antiAliasing = 4 };
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.transform.SetParent(root, false);
            (eye.targetTexture, eye.clearFlags, eye.backgroundColor, eye.farClipPlane) = (film, CameraClearFlags.SolidColor, new Color(0.1f, 0.17f, 0.22f), 40f);
            var cast = new List<JanitorRig>();
            root.gameObject.SetActive(false);
            for (int i = 0; i < 6; i++) { var j = Instantiate(rookie, root); j.gameObject.SetActive(true); cast.Add(j); }
            root.gameObject.SetActive(true);
            var suits = new[] { new Color(1f, 0.55f, 0.1f), new Color(0.15f, 0.6f, 0.95f), new Color(0.35f, 0.75f, 0.3f), new Color(0.9f, 0.3f, 0.45f), new Color(0.6f, 0.4f, 0.9f), new Color(0.95f, 0.8f, 0.2f) };

            IEnumerator Picture(string name, float gap, Vector3 from, Vector3 at, float fov, float wait, Action<JanitorRig, int> pose, float yaw = 0f)
            {
                for (int i = 0; i < 6; i++)
                {
                    cast[i].transform.localPosition = new Vector3((2.5f - i) * gap, 0f, 0f);
                    cast[i].transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    cast[i].Carry(-1);
                    cast[i].Emote(-1);
                    (cast[i].spraying, cast[i].pitch, cast[i].wave) = (false, 0f, 0f);
                    pose(cast[i], i);
                }
                eye.transform.localPosition = from;
                eye.transform.LookAt(root.TransformPoint(at));
                eye.fieldOfView = fov;
                yield return new WaitForSeconds(wait);
                yield return new WaitForEndOfFrame();
                var was = RenderTexture.active;
                RenderTexture.active = film;
                var t = new Texture2D(film.width, film.height, TextureFormat.RGB24, false);
                t.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
                RenderTexture.active = was;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), t.EncodeToPNG());
                Destroy(t);
            }
            for (int k = 0; k < 2; k++)
            {
                yield return Picture("faces" + k, 0.72f, new Vector3(0.25f, 1.66f, 3.9f), new Vector3(0f, 1.6f, 0f), 25f, 0.4f, (j, i) => { j.SetLook(k * 6 + i); j.Dress(0, suits[i]); });
                foreach (float turn in new[] { 0f, 150f })
                    yield return Picture($"costumes{k}{(turn > 0f ? "-back" : "")}", 1.12f, new Vector3(0.6f, 1.5f, 6.2f), new Vector3(0f, 1.15f, 0f), 25f, 0.4f, (j, i) => { j.SetLook((k * 3 + i) * 5 % 12); j.Dress(Mathf.Min(k * 5 + i, Wardrobe.Costumes.Length - 1), suits[i]); }, turn);
                yield return Picture("heads" + k, 0.8f, new Vector3(0.9f, 1.95f, 4.1f), new Vector3(0f, 1.62f, 0f), 27f, 0.4f, (j, i) => { j.SetLook(i); j.Dress(Mathf.Min(k * 5 + i, Wardrobe.Costumes.Length - 1), suits[i]); }, 12f);
                for (int beat = 0; beat < 2; beat++)
                    yield return Picture($"emotes{k}{beat}", 1.2f, new Vector3(0f, 1.4f, 6.4f), new Vector3(0f, 1.1f, 0f), 26f, beat == 0 ? 0.8f : 1.45f, (j, i) => { j.SetLook(i); j.Dress(0, suits[i]); j.Emote(Mathf.Min(k * 4 + i, Wardrobe.Emotes.Length - 1)); });
            }
            yield return Picture("guns", 1.1f, new Vector3(1.2f, 1.5f, 5.4f), new Vector3(0f, 1.1f, 0f), 26f, 2f, (j, i) => { j.SetLook(i); j.Dress(0, suits[i]); j.Carry(i % 4); j.spraying = true; }, 38f);
            // Just the guns, big, from both sides
            foreach (float turn in new[] { -90f, 60f })
                yield return Picture(turn < 0f ? "guns-left" : "guns-right", 1.1f, new Vector3(0f, 1.2f, 3f), new Vector3(0f, 1.12f, 0f), 30f, 0.5f, (j, i) =>
                {
                    j.transform.localPosition = Vector3.back * 200f;
                    if (i >= 4) return;
                    var g = Instantiate(j.guns[i], root);
                    g.SetActive(true);
                    g.transform.localPosition = new Vector3(0.68f - i % 2 * 1.36f, i < 2 ? 1.42f : 0.85f, 0f);
                    g.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                    g.transform.localScale = Vector3.one * 1.7f;
                    Destroy(g, 0.6f);
                });
            Destroy(root.gameObject);
            film.Release();
            Log("gallery done");
        }

        /// <summary>Test hook: how fast is it? Full speed at every photo spot (or just from where you stand), and what it takes.</summary>
        IEnumerator Bench(float time, bool here)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var me = JanitorPlayer.Local;
            var from = me != null ? me.playerCamera : Camera.main;
            GameObject go = null;
            Camera cam = null;
            if (!here)
            {
                go = new GameObject("BenchCamera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                cam.CopyFrom(from);
                cam.enabled = true;
                Log($"bench quality {PictureQuality.Level}, hiding {cam.useOcclusionCulling}, {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize} MB, suggested {PictureQuality.Suggested}");
                go.AddComponent<StationPost>().shader = from.GetComponent<StationPost>().shader;
                from.enabled = false;
            }
            Unity.Profiling.ProfilerRecorder Rec(Unity.Profiling.ProfilerCategory c, string name) => Unity.Profiling.ProfilerRecorder.StartNew(c, name);
            var R = Unity.Profiling.ProfilerCategory.Render;
            var M = Unity.Profiling.ProfilerCategory.Memory;
            var draws = Rec(R, "Draw Calls Count"); var sets = Rec(R, "SetPass Calls Count"); var tris = Rec(R, "Triangles Count"); var casters = Rec(R, "Shadow Casters Count");
            var gfx = Rec(M, "Gfx Used Memory"); var used = Rec(M, "Total Used Memory"); var gc = Rec(M, "GC Allocated In Frame"); var system = Rec(M, "System Used Memory");
            var spots = here ? new StationRoot.View[1] : StationRoot.Current.photoSpots;
            double sum = 0, sumGpu = 0, sumCpu = 0, sumRender = 0, worst = 0;
            var timing = new FrameTiming[1];
            foreach (var v in spots)
            {
                if (!here)
                {
                    go.transform.position = StationRoot.Current.transform.TransformPoint(v.from);
                    go.transform.LookAt(StationRoot.Current.transform.TransformPoint(v.at));
                    cam.fieldOfView = v.fov;
                }
                yield return new WaitForSecondsRealtime(0.5f);
                float start = Time.realtimeSinceStartup, slow = 0f;
                int n = 0, m = 0;
                double gpu = 0, cpu = 0, render = 0, garbage = 0;
                while (Time.realtimeSinceStartup - start < time)
                {
                    yield return null;
                    n++;
                    slow = Mathf.Max(slow, Time.unscaledDeltaTime);
                    garbage += gc.LastValue;
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                    {
                        m++;
                        gpu += timing[0].gpuFrameTime;
                        cpu += timing[0].cpuMainThreadFrameTime;
                        render += timing[0].cpuRenderThreadFrameTime;
                    }
                }
                double ms = (Time.realtimeSinceStartup - start) * 1000.0 / n;
                gpu /= Math.Max(1, m); cpu /= Math.Max(1, m); render /= Math.Max(1, m);
                sum += ms; sumGpu += gpu; sumCpu += cpu; sumRender += render; worst = Math.Max(worst, ms);
                Log(FormattableString.Invariant($"bench {(here ? "here" : v.name),-22} {ms,6:0.00} ms {1000.0 / ms,5:0} fps | gpu {gpu,6:0.00} main {cpu,5:0.00} render {render,5:0.00} slowest {slow * 1000f,5:0.0} | draws {draws.LastValue} setpass {sets.LastValue} casters {casters.LastValue} tris {tris.LastValue / 1000}k garbage {garbage / n / 1024.0:0.0}k"));
            }
            Log(FormattableString.Invariant($"bench MEAN station {CleaningJob.Station} {Screen.width}x{Screen.height}: {sum / spots.Length:0.00} ms = {1000.0 * spots.Length / sum:0} fps, worst spot {worst:0.00} ms | gpu {sumGpu / spots.Length:0.00} main {sumCpu / spots.Length:0.00} render {sumRender / spots.Length:0.00} | gfx memory {gfx.LastValue >> 20} MB, used {used.LastValue >> 20} MB, process {system.LastValue >> 20} MB"));
            foreach (var r in new[] { draws, sets, tris, casters, gfx, used, gc, system }) r.Dispose();
            if (!here) { Destroy(go); from.enabled = true; }
        }

        /// <summary>Test hook: the same view with and without leaving out what is hidden. Any difference is a hole in the picture.</summary>
        IEnumerator HideCheck(int count, string folder)
        {
            var from = JanitorPlayer.Local.playerCamera;
            var go = new GameObject("HideCheckCamera");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(from);
            cam.enabled = false;
            cam.fieldOfView = 75f;
            cam.renderingPath = RenderingPath.DeferredShading;
            var film = new RenderTexture(480, 270, 24);
            cam.targetTexture = film;
            var tex = new Texture2D(480, 270, TextureFormat.RGBA32, false);
            Color32[] Take(bool hiding)
            {
                cam.useOcclusionCulling = hiding;
                cam.Render();
                RenderTexture.active = film;
                tex.ReadPixels(new Rect(0, 0, 480, 270), 0, 0);
                RenderTexture.active = null;
                return tex.GetPixels32();
            }
            var dice = new System.Random(4711);
            float R(float a, float b) => a + (b - a) * (float)dice.NextDouble();
            var rooms = StationRoot.Current.rooms;
            int bad = 0, tries = 0, looked = 0, worst = 0;
            while (looked < count && tries++ < count * 20)
            {
                var b = rooms[looked % rooms.Length].bounds;
                var at = new Vector3(R(b.min.x + 0.4f, b.max.x - 0.4f), R(b.min.y + 0.5f, b.max.y - 0.5f), R(b.min.z + 0.4f, b.max.z - 0.4f));
                if (Physics.CheckSphere(at, 0.3f, 1 << 0 | 1 << JanitorPlayer.BodyOnlyLayer)) continue;
                looked++;
                go.transform.SetPositionAndRotation(at, Quaternion.Euler(R(-60f, 70f), R(0f, 360f), 0f));
                var all = Take(false);
                var some = Take(true);
                int wrong = 0;
                for (int i = 0; i < all.Length; i++)
                    if (Mathf.Abs(all[i].r - some[i].r) + Mathf.Abs(all[i].g - some[i].g) + Mathf.Abs(all[i].b - some[i].b) > 24) wrong++;
                worst = Mathf.Max(worst, wrong);
                if (wrong > 6)
                {
                    if (bad++ < 12) Log($"hidecheck: {wrong} pixels differ in {rooms[(looked - 1) % rooms.Length].name} at {at - StationRoot.Current.transform.position:0.00} looking {go.transform.eulerAngles:0}");
                    if (folder != "" && bad <= 6)
                    {
                        System.IO.File.WriteAllBytes($"{folder}/hide{bad}-b.png", tex.EncodeToPNG());
                        Take(false);
                        System.IO.File.WriteAllBytes($"{folder}/hide{bad}-a.png", tex.EncodeToPNG());
                    }
                }
                if (looked % 10 == 0) yield return null;
            }
            Log($"{(bad > 0 ? "PROBLEM: " : "")}hidecheck station {CleaningJob.Station}: {looked} views, {bad} with something missing, worst {worst} pixels");
            film.Release();
            Destroy(go);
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
            Destroy(go);
            foreach (var ui in uis) ui.enabled = true;
            Log("tour done");
        }
    }
}
