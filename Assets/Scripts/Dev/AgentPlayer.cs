using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors.Dev
{
    /// <summary>
    /// Lets somebody play the real game by typing (see Tools/play.sh): one copy of the game each, all in one crew.
    /// It walks, aims, sprays and flies with the same controls and limits a person has, so nothing teleports.
    ///
    /// Reading and typing take time a person wouldn't need, so the clock only runs while everybody is doing something.
    /// The host keeps the clock and writes timeline.txt.
    /// Launch: -autotest host|client -agent N -agentdir FOLDER [-crew 6] [-speed 2]
    /// </summary>
    public class AgentPlayer : MonoBehaviour
    {
        const float AimSpeed = 70f, TurnSpeed = 260f; // degrees a second, while washing and while walking
        const float PatienceSeconds = 150f;           // real time to wait for somebody who is thinking
        const float Cell = 0.25f;

        public int number, crewSize = 6;
        public string folder;
        public float speed = 1f;

        string Mine(string file) => Path.Combine(folder, number.ToString(), file);
        JanitorPlayer me => JanitorPlayer.Local;
        CrewState crew => CrewState.Instance;
        static StationRoot Here => StationRoot.Current;
        float FloorY => Here.transform.position.y;
        Vector3 Eye => me.playerCamera.transform.position;
        Vector3 Ahead => me.playerCamera.transform.forward;

        float clock, walked, sprayed;
        int washedThings;
        readonly StringBuilder say = new StringBuilder();
        readonly List<string> news = new List<string>();
        readonly List<Interactable> spotted = new List<Interactable>();
        readonly HashSet<string> errors = new HashSet<string>();
        static readonly NumberFormatInfo Inv = CultureInfo.InvariantCulture.NumberFormat;
        static string N(float v) => v.ToString("0.0", Inv);
        static string Time0(float t) => $"{(int)t / 60:00}:{(int)t % 60:00}";

        // ---------- Clock: runs while everybody is busy ----------

        enum Doing { Thinking, Busy, Left }
        Doing doing = Doing.Thinking;
        bool running, gone;
        class Mate { public Doing doing; public float since; public bool begun; }
        readonly Dictionary<ulong, Mate> mates = new Dictionary<ulong, Mate>(); // host only

        void Start()
        {
            Directory.CreateDirectory(Path.Combine(folder, number.ToString()));
            GameUI.DevSpeed = 0f;
            AudioListener.volume = 0f;
            CrewState.Announcement += t => { if (t != "") { news.Add("message: " + t); Line(t); } };
            CleaningJob.StationCompleted += () => { news.Add("THE WHOLE STATION IS SPOTLESS."); Line("STATION 100% CLEAN"); };
            Application.logMessageReceived += (text, trace, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
                if (!errors.Add(text)) return;
                news.Add("game error in the log: " + text);
                Note("ERROR " + text + " " + trace.Split('\n')[0]);
            };
            StartCoroutine(Listen());
        }

        void Note(string text) => File.AppendAllText(Mine("events.txt"), $"[{Time0(clock)}] {text}\n");

        /// <summary>The host's record of the whole shift.</summary>
        void Line(string text)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
                File.AppendAllText(Path.Combine(folder, "timeline.txt"), $"[{Time0(clock)}] {text}\n");
        }

        void Send(string name, ulong to, Action<FastBufferWriter> fill)
        {
            using var w = new FastBufferWriter(64, Allocator.Temp);
            fill(w);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessage(name, to, w);
        }

        bool listening;
        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.CustomMessagingManager == null || !nm.IsListening || gone) return;
            if (!listening)
            {
                listening = true;
                nm.CustomMessagingManager.RegisterNamedMessageHandler("agent-doing", (from, r) =>
                {
                    r.ReadValueSafe(out int d);
                    SetMate(from, (Doing)d);
                });
                nm.CustomMessagingManager.RegisterNamedMessageHandler("agent-clock", (from, r) =>
                {
                    r.ReadValueSafe(out bool run);
                    r.ReadValueSafe(out float at);
                    if (nm.IsServer) return;
                    running = run;
                    clock = at;
                });
            }
            if (running) clock += Time.deltaTime;
            GameUI.DevSpeed = running ? speed : 0f;
            if (nm.IsServer) HostClock(nm);
            Watch();
        }

        void SetMate(ulong id, Doing d)
        {
            if (!mates.TryGetValue(id, out var m)) mates[id] = m = new Mate();
            m.doing = d;
            m.since = Time.realtimeSinceStartup;
            m.begun = true;
        }

        void Do(Doing d)
        {
            doing = d;
            var nm = NetworkManager.Singleton;
            if (nm.IsServer) SetMate(nm.LocalClientId, d);
            else Send("agent-doing", NetworkManager.ServerClientId, w => w.WriteValueSafe((int)d));
        }

        void HostClock(NetworkManager nm)
        {
            foreach (var id in mates.Keys.ToList()) if (!nm.ConnectedClientsIds.Contains(id)) mates.Remove(id);
            bool run = mates.Count >= crewSize || clock > 0f, anyone = false;
            foreach (var m in mates.Values)
            {
                if (m.doing == Doing.Thinking && Time.realtimeSinceStartup - m.since < PatienceSeconds) run = false;
                anyone |= m.doing == Doing.Busy;
            }
            run &= anyone; // nobody doing anything: stop the clock rather than run it for nothing
            if (run == running) return;
            running = run;
            foreach (var id in nm.ConnectedClientsIds)
                if (id != nm.LocalClientId) Send("agent-clock", id, w => { w.WriteValueSafe(run); w.WriteValueSafe(clock); });
        }

        // ---------- What's happening ----------

        int seenStation = -1;
        long seenFinds = -1;
        float nextMinute = 60f;
        readonly Dictionary<ulong, Locker> seenKits = new Dictionary<ulong, Locker>();
        readonly HashSet<string> cleanRooms = new HashSet<string>();

        void Watch()
        {
            if (crew == null || !crew.IsSpawned || crew.Station < 0) return;
            if (seenStation != crew.Station) { seenStation = crew.Station; seenFinds = crew.FindsHere; }
            if (seenFinds != crew.FindsHere)
            {
                var list = CrewData.Stations[crew.Station].secrets;
                for (int i = 0; i < list.Length; i++)
                    if (Finds.Found(crew.FindsHere, crew.Station, i) && !Finds.Found(seenFinds, crew.Station, i))
                    {
                        news.Add($"secret found in {list[i].room}: {list[i].name}. {list[i].found}");
                        Line($"SECRET {list[i].room}: {list[i].name}");
                    }
                seenFinds = crew.FindsHere;
            }
            if (!NetworkManager.Singleton.IsServer) return;
            foreach (var p in FindObjectsByType<JanitorPlayer>())
            {
                var now = p.Kit;
                seenKits.TryGetValue(p.OwnerClientId, out Locker had);
                if (had.Equals(now)) continue;
                for (int g = 0; g < Armory.Guns.Length; g++)
                {
                    if (now.Owns(g) && !had.Owns(g)) Line($"GUN {p.PlayerName}: {Armory.Guns[g].name}");
                    if (now.HasAlt(g) && !had.HasAlt(g)) Line($"GUN {p.PlayerName}: {Armory.Guns[g].altName}");
                }
                for (int tab = 0; tab < Armory.Tabs; tab++)
                    for (int slot = 0; slot < Armory.PartsOf(tab).Length; slot++)
                        if (now.Level(tab, slot) > had.Level(tab, slot)) Line($"UPGRADE {p.PlayerName}: {Armory.PartsOf(tab)[slot].name} {now.Level(tab, slot)}");
                seenKits[p.OwnerClientId] = now;
            }
            foreach (var r in Here.rooms)
                if (!cleanRooms.Contains(r.name) && CleaningJob.Surfaces.Any(s => s.room == r.name) && CleaningJob.Remaining(r.name).Count == 0)
                {
                    cleanRooms.Add(r.name);
                    Line($"ROOM CLEAN {r.name}");
                }
            if (clock < nextMinute) return;
            nextMinute += 60f;
            Line($"minute {clock / 60f:0}: {CleaningJob.Progress() * 100f:0.0}% clean, {CleaningJob.SurfacesDone} of {CleaningJob.SurfaceCount} things, bank {crew.Bank}");
        }

        // ---------- Commands ----------

        IEnumerator Listen()
        {
            while (me == null || crew == null || !crew.IsSpawned || !me.Kit.Known) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            File.WriteAllText(Mine("ready.txt"), me.PlayerName);
            while (true)
            {
                string[] lines = null;
                if (File.Exists(Mine("in.txt")))
                    try { lines = File.ReadAllLines(Mine("in.txt")); File.Delete(Mine("in.txt")); } catch (IOException) { }
                if (lines == null || lines.Length < 2) { yield return null; continue; }
                Do(Doing.Busy);
                say.Clear();
                float from = clock;
                foreach (var cmd in lines[1].Split(';'))
                {
                    if (cmd.Trim() == "") continue;
                    say.Append("> ").AppendLine(cmd.Trim());
                    yield return Run(cmd.Trim());
                    StandStill();
                }
                bool left = doing == Doing.Left;
                if (!left) Do(Doing.Thinking);
                Chat();
                var room = RoomNow;
                say.AppendLine($"--- [{Time0(clock)}] that took {N(clock - from)} s. You are in {(room == "" ? "no room" : room)}{(room == "" ? "" : $" ({CleaningJob.Progress(room) * 100f:0}% clean)")}. Station {CleaningJob.Progress() * 100f:0.0}% clean. Bank {crew.Bank} cr. Jetpack {me.Fuel01 * 100f:0}%." +
                    $" Mission: {MissionLine()}");
                if (me.Target != null) say.AppendLine($"Prompt on screen: \"{me.Target.Prompt(crew, out bool usable)}\"{(usable ? "" : " (greyed out)")}");
                foreach (var n in news) say.AppendLine("* " + n);
                news.Clear();
                File.AppendAllText(Mine("log.txt"), say.ToString());
                File.WriteAllText(Mine("out.tmp"), say.ToString());
                File.Move(Mine("out.tmp"), Mine($"out-{lines[0].Trim()}.txt"));
            }
        }

        string RoomNow => Here.RoomAt(me.transform.position + Vector3.up);

        string MissionLine()
        {
            var list = Missions.For(crew, mine: true);
            var m = list[Missions.Current(list)];
            return $"{m.name} ({string.Join("; ", m.steps.Where(s => !s.done).Select(s => s.text))})";
        }

        void StandStill()
        {
            if (me == null) return;
            me.DevWalk = Vector3.zero;
            me.DevAutoSpray = me.DevJet = false;
        }

        IEnumerator Run(string cmd)
        {
            var w = cmd.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string verb = w[0].ToLowerInvariant(), rest = cmd.Substring(w[0].Length).Trim();
            float secs = 0f;
            if (w.Length > 1 && float.TryParse(w[w.Length - 1], NumberStyles.Float, Inv, out secs) && verb == "wash") rest = rest.Substring(0, rest.Length - w[w.Length - 1].Length).Trim();
            if (verb != "shot" && verb != "say" && verb != "close" && verb != "wait") GameUI.DevOpen(-1);
            switch (verb)
            {
                case "look": yield return LookAround(1.5f); Describe(); break;
                case "search": yield return Search(); break;
                case "go": yield return Go(rest); break;
                case "use": yield return Use(rest); break;
                case "wash": yield return Wash(rest, Mathf.Clamp(secs <= 0f ? 30f : secs, 5f, 180f)); break;
                case "buy": yield return Buy(rest); break;
                case "repair": yield return Repair(); break;
                case "notebook": case "notes": GameUI.DevOpen(3); yield return Pass(3f); Notebook(); break;
                case "close": GameUI.DevOpen(-1); break;
                case "jump": me.DevJet = true; yield return Pass(0.15f); me.DevJet = false; yield return Pass(1.5f); break;
                case "jet": yield return Jet(rest); break;
                case "face": yield return Face(rest); break;
                case "shot": yield return Shot(); break;
                case "say": Chat(rest); break;
                case "wait": yield return Pass(Mathf.Clamp(secs, 1f, 120f)); break;
                case "map": // for checking this tool, not for players
                    BuildGrid();
                    var got = new HashSet<int>(Reachable());
                    for (int z = gd - 1; z >= 0; z--) say.AppendLine(new string(Enumerable.Range(0, gw).Select(x => got.Contains(z * gw + x) ? '.' : open[z * gw + x] ? 'o' : '#').ToArray()));
                    break;
                case "leave": Do(Doing.Left); Line($"{me.PlayerName} is done playing"); say.AppendLine("You have put your mop down. The others can carry on without you."); break;
                default: say.AppendLine($"There is no command \"{verb}\"."); break;
            }
        }

        IEnumerator Pass(float seconds)
        {
            for (float end = clock + seconds; clock < end;) yield return null;
        }

        int heard;
        /// <summary>Crew chat. A shared file is plenty: everyone is on this PC.</summary>
        void Chat(string mineToSay = null)
        {
            string file = Path.Combine(folder, "chat.txt");
            if (mineToSay != null)
                for (int i = 0; i < 20; i++)
                    try { File.AppendAllText(file, $"[{Time0(clock)}] {me.PlayerName}: {mineToSay}\n"); break; } catch (IOException) { System.Threading.Thread.Sleep(5); }
            if (!File.Exists(file)) return;
            string[] all;
            try { all = File.ReadAllLines(file); } catch (IOException) { return; }
            for (; heard < all.Length; heard++) if (!all[heard].Contains("] " + me.PlayerName + ": ")) news.Add("crew chat " + all[heard]);
        }

        IEnumerator Shot()
        {
            string file = Mine($"shot-{Time0(clock).Replace(':', '-')}-{Time.frameCount}.png");
            yield return null;
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(file, t.EncodeToPNG());
            Destroy(t);
            say.AppendLine("Picture of your screen: " + file.Replace('\\', '/'));
        }

        void Notebook()
        {
            foreach (var m in Missions.For(crew, mine: true))
                say.AppendLine($"[{(m.done ? "x" : " ")}] {m.name}: {string.Join("; ", m.steps.Select(s => (s.done ? "(done) " : "") + s.text))}");
            var list = CrewData.Stations[crew.Station].secrets;
            say.AppendLine("Secrets, one in every room:");
            for (int i = 0; i < list.Length; i++)
                say.AppendLine(Finds.Found(crew.FindsHere, crew.Station, i) ? $"[x] {list[i].room}: {list[i].name}" : $"[ ] {list[i].room}: {list[i].hint}");
            say.AppendLine($"Cleaning rank {crew.Rank}: {Armory.RankName(crew.Rank)}. Trash in your bag: {me.Trash}.");
            say.AppendLine("Your guns: " + (CrewState.HasGun ? string.Join(", ", Armory.Guns.Where((g, i) => me.Kit.Owns(i)).Select(g => g.name)) : "none") + ".");
            say.AppendLine("Ship parts found: " + string.Join(", ", Enumerable.Range(0, crew.PartCount).Select(i => $"{crew.PartName(i)} ({(crew.HasPart(i) ? "found" : "missing")})")) + ".");
            foreach (var r in Here.rooms)
                if (CleaningJob.Surfaces.Any(s => s.room == r.name)) say.AppendLine($"{r.name}: {CleaningJob.Progress(r.name) * 100f:0}% clean, {CleaningJob.Remaining(r.name).Count} things still dirty");
        }

        // ---------- Looking ----------

        IEnumerator LookAround(float seconds)
        {
            Vector3 f = Ahead;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, end = clock + seconds, t0 = clock;
            while (clock < end) { me.DevAim(yaw + 360f * (clock - t0) / seconds, 5f); Spot(); yield return null; }
            me.DevAim(yaw, 5f);
            Spot();
        }

        string What(Interactable i) => i.kind switch
        {
            Interactable.Kind.Fuse => "a fuse",
            Interactable.Kind.FuseBox => "the generator's fuse box",
            Interactable.Kind.Breaker => $"the {CrewData.BreakerNames[i.index]} breaker",
            Interactable.Kind.Terminal => "the upgrade terminal",
            Interactable.Kind.Ship => "the ship",
            Interactable.Kind.Chart => "the start-up chart",
            Interactable.Kind.Lock => "the closet's electric lock",
            Interactable.Kind.Part => $"a ship part ({crew.PartName(i.index)})",
            Interactable.Kind.Trash => "some trash",
            Interactable.Kind.Incinerator => "the incinerator",
            Interactable.Kind.Monster => "the box monster",
            _ => $"something odd (\"{i.prompt}\")",
        };

        /// <summary>Remembers what you could make out from here: small hidden things only from close by.</summary>
        void Spot()
        {
            foreach (var i in FindObjectsByType<Interactable>())
            {
                if (spotted.Contains(i)) continue;
                bool small = i.kind == Interactable.Kind.Fuse || i.kind == Interactable.Kind.Secret || i.kind == Interactable.Kind.Part || i.kind == Interactable.Kind.Trash;
                var d = i.transform.position - Eye;
                if (d.magnitude > (small ? 3.2f : 12f) || Vector3.Angle(new Vector3(d.x, 0f, d.z), new Vector3(Ahead.x, 0f, Ahead.z)) > 45f) continue;
                if (Physics.Linecast(Eye, Vector3.MoveTowards(i.transform.position, Eye, 0.35f), out var wall, JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore)
                    && (small || Vector3.Distance(wall.point, i.transform.position) > (i.kind == Interactable.Kind.Ship ? 4f : 1f))) continue;
                spotted.Add(i);
                say.AppendLine($"You spot {What(i)} in {Here.RoomAt(i.transform.position)} (thing {spotted.Count}).");
            }
        }

        void Describe()
        {
            string room = RoomNow;
            say.AppendLine($"Rooms on the station: {string.Join(", ", Here.rooms.Select(r => r.name).Distinct())}. The power is {(crew.PowerOn ? "on" : "off")}.");
            foreach (var p in FindObjectsByType<JanitorPlayer>())
                if (p != me) say.AppendLine($"Name tag: {p.PlayerName}, {Vector3.Distance(p.transform.position, me.transform.position):0} m away in {Here.RoomAt(p.transform.position + Vector3.up)}.");
            for (int i = 0; i < spotted.Count; i++)
                if (spotted[i] != null && spotted[i].isActiveAndEnabled) say.AppendLine($"thing {i + 1}: {What(spotted[i])} in {Here.RoomAt(spotted[i].transform.position)}, {Vector3.Distance(Eye, spotted[i].transform.position):0.0} m away, {spotted[i].transform.position.y - FloorY:0.0} m off the floor");
            var dirty = CleaningJob.Remaining(room).Where(s => Vector3.Distance(s.Bounds.ClosestPoint(Eye), Eye) < 14f).OrderBy(s => s.Bounds.SqrDistance(Eye)).ToList();
            say.AppendLine($"Dirty in {room} ({dirty.Count}): " + string.Join(", ", dirty.Take(24).GroupBy(s => s.DisplayName).Select(g => g.Key + (g.Count() > 1 ? $" x{g.Count()}" : "") + (g.First().HasBeenCleaned ? $" ({g.First().Clean01 * 100f:0}% done)" : ""))) + (dirty.Count > 24 ? " and more" : ""));
        }

        /// <summary>Walks round the room and looks behind things.</summary>
        IEnumerator Search()
        {
            string room = RoomNow;
            int before = spotted.Count;
            BuildGrid();
            var cells = Reachable().Where(c => Here.RoomAt(At(c) + Vector3.up) == room).ToList();
            var stops = new List<Vector3> { me.transform.position };
            int want = Mathf.Clamp(cells.Count / 130, 3, 9);
            for (int i = 0; i < want && cells.Count > 0; i++) stops.Add(At(cells.OrderByDescending(c => stops.Min(s => (At(c) - s).sqrMagnitude)).First()));
            stops.RemoveAt(0);
            while (stops.Count > 0)
            {
                var next = stops.OrderBy(s => (s - me.transform.position).sqrMagnitude).First();
                stops.Remove(next);
                yield return Walk(next, true);
                yield return LookAround(1.5f);
            }
            say.AppendLine(spotted.Count == before ? $"You walked all round {room} and saw nothing new to use. Some things are only visible from higher up (jet) or behind something." : $"You had a good look round {room}.");
        }

        IEnumerator Face(string what)
        {
            var it = Thing(what);
            if (it != null) { yield return Aim(() => it.transform.position, 4f, 1.5f); yield break; }
            var f = Ahead;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(f.y) * Mathf.Rad2Deg;
            var w = what.ToLowerInvariant().Split(' ');
            float by = w.Length > 1 && float.TryParse(w[1], NumberStyles.Float, Inv, out float deg) ? deg : 45f;
            if (w[0] == "left") yaw -= by; else if (w[0] == "right") yaw += by; else if (w[0] == "up") pitch -= by; else if (w[0] == "down") pitch += by;
            else { say.AppendLine("Face what? Use left, right, up or down with degrees, or thing N."); yield break; }
            var dir = Quaternion.Euler(Mathf.Clamp(pitch, -85f, 85f), yaw, 0f) * Vector3.forward;
            yield return Aim(() => Eye + dir * 5f, 1f, 2f);
        }

        /// <summary>Turns to look at something, at a person's speed.</summary>
        IEnumerator Aim(Func<Vector3> at, float within, float patience)
        {
            for (float end = clock + patience; clock < end;)
            {
                if (Vector3.Angle(Ahead, at() - Eye) < within) yield break;
                Turn(at(), TurnSpeed);
                yield return null;
            }
        }

        void Turn(Vector3 to, float speedNow)
        {
            var d = Vector3.RotateTowards(Ahead, (to - Eye).normalized, speedNow * Mathf.Deg2Rad * Time.deltaTime, 0f);
            me.DevAim(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg);
        }

        // ---------- Walking ----------

        bool[] open;
        int gw, gd;
        Vector3 corner;
        readonly Collider[] touching = new Collider[8];

        Vector3 At(int c) => corner + new Vector3(c % gw * Cell, 0f, c / gw * Cell);
        int CellAt(Vector3 p) => Mathf.Clamp(Mathf.RoundToInt((p.x - corner.x) / Cell), 0, gw - 1) + Mathf.Clamp(Mathf.RoundToInt((p.z - corner.z) / Cell), 0, gd - 1) * gw;

        bool Free(Vector3 feet, float bottom = 0.3f)
        {
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (bottom + 0.4f), feet + Vector3.up * 1.42f, 0.4f, touching, 1 << 0 | 1 << JanitorPlayer.BodyOnlyLayer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (touching[i].gameObject != me.gameObject) return false;
            return true;
        }

        /// <summary>Which bits of floor there's room to stand on right now (doors open and shut).</summary>
        void BuildGrid()
        {
            var b = Here.rooms[0].bounds;
            foreach (var r in Here.rooms) b.Encapsulate(r.bounds);
            corner = new Vector3(b.min.x, FloorY + 0.03f, b.min.z);
            gw = Mathf.CeilToInt(b.size.x / Cell) + 1;
            gd = Mathf.CeilToInt(b.size.z / Cell) + 1;
            open = new bool[gw * gd];
            for (int c = 0; c < open.Length; c++)
                open[c] = Physics.CheckSphere(At(c) + Vector3.up * 0.2f, 0.3f, 1 << 0, QueryTriggerInteraction.Ignore) && Free(At(c)); // a sphere: feet are wider than the joints between floors
        }

        int NearestOpen(Vector3 p, float within = 1.6f)
        {
            int best = -1;
            float close = within * within;
            for (int c = 0; c < open.Length; c++)
            {
                if (!open[c]) continue;
                var d = At(c) - p;
                float far = d.x * d.x + d.z * d.z;
                if (far < close) { close = far; best = c; }
            }
            return best;
        }

        IEnumerable<int> Next(int c)
        {
            int x = c % gw, z = c / gw;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx == 0 && dz == 0) || x + dx < 0 || z + dz < 0 || x + dx >= gw || z + dz >= gd) continue;
                int n = (z + dz) * gw + x + dx;
                if (open[n] && open[z * gw + x + dx] && open[(z + dz) * gw + x]) yield return n;
            }
        }

        int[] cameFrom;
        float[] cost;

        /// <summary>Everywhere you can walk to from here, with how far it is.</summary>
        List<int> Reachable()
        {
            cameFrom = new int[open.Length];
            cost = new float[open.Length];
            for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
            var found = new List<int>();
            int start = NearestOpen(me.transform.position);
            if (start < 0) return found;
            // Buckets by distance: simple, and quick enough for a few thousand cells.
            var queue = new SortedSet<(float, int)> { (0f, start) };
            cost[start] = 0f;
            cameFrom[start] = -1;
            while (queue.Count > 0)
            {
                var (d, c) = queue.Min;
                queue.Remove(queue.Min);
                found.Add(c);
                foreach (int n in Next(c))
                {
                    float to = d + ((n % gw == c % gw || n / gw == c / gw) ? 1f : 1.414f) * Cell;
                    if (to >= cost[n] - 0.0001f) continue;
                    if (cost[n] < float.MaxValue) queue.Remove((cost[n], n));
                    cost[n] = to;
                    cameFrom[n] = c;
                    queue.Add((to, n));
                }
            }
            return found;
        }

        bool Straight(Vector3 a, Vector3 b)
        {
            int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / (Cell * 0.5f));
            for (int i = 0; i <= steps; i++) if (!open[CellAt(Vector3.Lerp(a, b, steps == 0 ? 0f : (float)i / steps))]) return false;
            return true;
        }

        List<Vector3> PathTo(Vector3 to)
        {
            Reachable();
            int end = NearestOpen(to);
            if (end < 0 || cost[end] == float.MaxValue) return null;
            var all = new List<Vector3>();
            for (int c = end; c >= 0; c = cameFrom[c]) all.Add(At(c));
            all.Reverse();
            var path = new List<Vector3>();
            for (int i = 0; i < all.Count;)
            {
                int far = all.Count - 1;
                while (far > i + 1 && !Straight(all[i], all[far])) far--;
                path.Add(all[Mathf.Min(far, all.Count - 1)]);
                if (far <= i) break;
                i = far;
            }
            return path;
        }

        bool arrived;
        IEnumerator Walk(Vector3 to, bool looking = false)
        {
            arrived = false;
            int stuck = 0;
            for (int tries = 0; tries < 5; tries++)
            {
                BuildGrid();
                var path = PathTo(to);
                if (path == null) { if (tries > 0) Note($"no way from {Local(me.transform.position)} to {Local(to)}"); break; }
                bool ok = true;
                foreach (var node in path)
                {
                    Vector3 mark = me.transform.position;
                    float markAt = clock;
                    while (true)
                    {
                        if (me == null) yield break;
                        var d = node - me.transform.position;
                        d.y = 0f;
                        if (d.magnitude < 0.12f) break;
                        // Slows down for the last bit, the way you do
                        me.DevWalk = d.normalized * Mathf.Clamp(d.magnitude * 3f, 0.25f, 1f);
                        Turn(Eye + d.normalized * 5f + Vector3.down * 0.4f, TurnSpeed);
                        if (looking) Spot();
                        var was = me.transform.position;
                        yield return null;
                        if (me == null) yield break;
                        walked += Vector3.Distance(was, me.transform.position);
                        if (clock - markAt < 1f) continue;
                        if (Vector3.Distance(mark, me.transform.position) < 0.15f) { ok = false; break; }
                        mark = me.transform.position;
                        markAt = clock;
                    }
                    if (!ok) break;
                }
                me.DevWalk = Vector3.zero;
                if (ok) { arrived = true; yield break; }
                stuck++;
                Note($"STUCK at {Local(me.transform.position)} in {RoomNow}, heading for {Local(to)}");
                me.DevJet = true; // hop
                yield return Pass(0.15f);
                me.DevJet = false;
                me.DevWalk = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
                yield return Pass(0.6f);
                me.DevWalk = Vector3.zero;
                yield return Pass(0.8f);
            }
            if (stuck > 0) say.AppendLine($"You got stuck {stuck} times at about {Local(me.transform.position)}.");
        }

        string Local(Vector3 p)
        {
            p = Here.transform.InverseTransformPoint(p);
            return $"({N(p.x)}, {N(p.y)}, {N(p.z)})";
        }

        Interactable Thing(string what)
        {
            what = what.ToLowerInvariant().Replace("the ", "").Trim();
            string number = what.StartsWith("thing") ? what.Substring(5).Trim() : what;
            if (int.TryParse(number, out int n) && n >= 1 && n <= spotted.Count) return spotted[n - 1] != null && spotted[n - 1].isActiveAndEnabled ? spotted[n - 1] : null;
            if (what == "") return null;
            foreach (var i in spotted.Where(i => i != null && i.isActiveAndEnabled).OrderBy(i => (i.transform.position - Eye).sqrMagnitude))
                if (What(i).ToLowerInvariant().Contains(what)) return i;
            if (what.Contains("ship")) return FindObjectsByType<Interactable>().FirstOrDefault(i => i.kind == Interactable.Kind.Ship); // hard to miss
            return null;
        }

        IEnumerator Go(string where)
        {
            var it = Thing(where);
            if (it != null) { yield return GoToThing(it); yield break; }
            var room = Here.rooms.Where(r => r.name.IndexOf(where, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            var mate = FindObjectsByType<JanitorPlayer>().FirstOrDefault(p => p != me && p.PlayerName.Equals(where, StringComparison.OrdinalIgnoreCase));
            if (where == "" || (room.Count == 0 && mate == null)) { say.AppendLine($"You don't know where \"{where}\" is. Go to a room, a crewmate or a thing you have spotted."); yield break; }
            Vector3 to = mate != null ? mate.transform.position : room[0].bounds.center;
            BuildGrid();
            var cells = Reachable().Where(c => mate != null || Here.RoomAt(At(c) + Vector3.up) == room[0].name).ToList();
            if (cells.Count == 0) { say.AppendLine($"You can't get to {where} from here. The way in is blocked or locked."); yield break; }
            to.y = corner.y;
            yield return Walk(At(cells.OrderBy(c => (At(c) - to).sqrMagnitude).First()), true);
            say.AppendLine(arrived ? $"You are {(mate != null ? "next to " + mate.PlayerName : "in " + room[0].name)}." : $"You did not make it to {where}.");
        }

        /// <summary>Stands somewhere you can use it from, if there is such a place on the floor.</summary>
        IEnumerator GoToThing(Interactable it)
        {
            BuildGrid();
            var at = it.transform.position;
            int best = -1;
            foreach (int c in Reachable()) // nearest first
            {
                var eye = At(c) + Vector3.up * 1.57f;
                if (Vector3.Distance(eye, at) > it.range - 0.2f) continue;
                if (Physics.Linecast(eye, Vector3.MoveTowards(at, eye, 0.35f), JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore)) continue;
                best = c;
                break;
            }
            arrived = false;
            if (best < 0)
            {
                foreach (int c in Reachable().OrderBy(c => new Vector2(At(c).x - at.x, At(c).z - at.z).sqrMagnitude).Take(1)) best = c;
                if (best >= 0) yield return Walk(At(best));
                arrived = false;
                say.AppendLine($"You can see {What(it)}, but you can't reach it from the floor. It is {at.y - FloorY:0.0} m up. (use flies up to it with the jetpack.)");
                yield break;
            }
            yield return Walk(At(best));
            if (!arrived) { say.AppendLine($"You did not make it to {What(it)}."); yield break; }
            yield return Aim(() => it.transform.position, 3f, 2f);
            yield return null;
            say.AppendLine($"You are standing at {What(it)}.");
        }

        IEnumerator Use(string what)
        {
            var it = Thing(what);
            if (it == null && what == "") it = me.Target;
            if (it == null) { say.AppendLine(what == "" ? "There is nothing in front of you to use." : $"You haven't spotted \"{what}\", or it is gone."); yield break; }
            if (me.Target != it)
            {
                yield return GoToThing(it);
                if (!arrived)
                {
                    // With the jetpack: fly up next to it and grab it on the way past
                    for (int tries = 0; tries < 4 && it != null && it.isActiveAndEnabled && me.Target != it; tries++)
                    {
                        while (me.Fuel01 < 0.97f) yield return null;
                        for (float end = clock + 5f; clock < end && it != null && it.isActiveAndEnabled && me.Target != it;)
                        {
                            var d = it.transform.position - me.transform.position;
                            d.y = 0f;
                            me.DevWalk = d.magnitude > 1.2f ? d.normalized * 0.5f : Vector3.zero;
                            me.DevJet = Eye.y < it.transform.position.y + 0.6f;
                            Turn(it.transform.position, TurnSpeed);
                            yield return null;
                        }
                    }
                }
            }
            if (me.Target != it)
            {
                StandStill();
                Note($"could not use {it.kind} {it.index} \"{it.prompt}\" at {Local(it.transform.position)} from {Local(me.transform.position)}, looking at {(me.Target == null ? "nothing" : me.Target.kind + " " + me.Target.index)}");
                say.AppendLine($"You couldn't get the prompt for {What(it)}.{(me.Target != null ? $" The screen says \"{me.Target.Prompt(crew, out _)}\" instead." : "")}");
                yield return Pass(1f);
                yield break;
            }
            say.AppendLine($"You press E: \"{it.Prompt(crew, out bool usable)}\"{(usable ? "" : ". Nothing happens, it only beeps")}.");
            me.DevUse();
            StandStill();
            yield return Pass(0.8f);
        }

        IEnumerator Jet(string how)
        {
            if (!float.TryParse(how, NumberStyles.Float, Inv, out float up)) up = 2.5f;
            var from = me.transform.position;
            while (me.Fuel01 < 0.97f) yield return null;
            float top = 0f, t0 = clock, yaw = Mathf.Atan2(Ahead.x, Ahead.z) * Mathf.Rad2Deg;
            while (clock - t0 < 1f || me.Fuel01 > 0.02f)
            {
                Hover(up, from);
                me.DevAim(yaw + (clock - t0) * 140f, 25f);
                Spot();
                top = Mathf.Max(top, me.transform.position.y - FloorY);
                yield return null;
                if (clock - t0 > 9f) break;
            }
            StandStill();
            yield return Pass(1.5f);
            say.AppendLine($"You flew up to {N(top)} m and had a look round.");
        }

        Vector3 lastSpot;
        /// <summary>Taps the jetpack to stay at a height above the floor, over the same spot.</summary>
        void Hover(float up, Vector3 over)
        {
            float v = Time.deltaTime > 0f ? (me.transform.position.y - lastSpot.y) / Time.deltaTime : 0f;
            lastSpot = me.transform.position;
            me.DevJet = me.transform.position.y - FloorY + v * 0.3f < up;
            var d = over - me.transform.position;
            d.y = 0f;
            me.DevWalk = d.magnitude > 0.1f ? Vector3.ClampMagnitude(d, 0.6f) : Vector3.zero;
        }

        // ---------- Money ----------

        IEnumerator Buy(string what)
        {
            var stock = Stock();
            int u = stock.FindIndex(d => what != "" && d.name.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0);
            var it = Thing("upgrade terminal");
            if (u < 0) { say.AppendLine("Buy what? " + string.Join(", ", stock.Select(d => d.name))); yield break; }
            if (it == null) { say.AppendLine("You haven't found the upgrade terminal yet."); yield break; }
            if (me.Target != it) yield return GoToThing(it);
            if (me.Target != it) yield break;
            it.Prompt(crew, out bool usable);
            if (!usable) { say.AppendLine($"It won't let you: \"{it.Prompt(crew, out _)}\"."); yield break; }
            me.DevUse(); // opens the shop
            yield return Pass(1.5f);
            var no = crew.CanBuy(stock[u].item, me.Kit, out string name, out int price, out int rank);
            if (no == Counter.No.None)
            {
                var had = me.Kit;
                crew.RequestBuy(stock[u].item);
                for (float end = clock + 1.5f; clock < end && me.Kit.Equals(had);) yield return null;
                say.AppendLine(me.Kit.Equals(had) ? $"You pressed buy, but you did not get {name}. Somebody else may have spent the money first." : $"You bought {name}.");
            }
            else say.AppendLine(no == Counter.No.Full ? $"You already have all of {name}." : no == Counter.No.NoGun ? $"You need the gun for {name} first." : no == Counter.No.NoAlt ? $"You need the alternative fire for {name} first."
                : no == Counter.No.Rank ? $"{name} needs cleaning rank {rank} and you are rank {crew.Rank}." : no == Counter.No.Money ? $"{name} costs {price} cr and the bank has {crew.Bank} cr." : $"{name} costs {price} cr, but that money is being kept for the ship.");
            say.AppendLine("On sale now: " + string.Join(", ", stock.Where(d => crew.CanBuy(d.item, me.Kit, out _, out _, out _) == Counter.No.None).Select(d => { crew.CanBuy(d.item, me.Kit, out string n, out int p, out _); return $"{n} for {p}"; })));
        }

        /// <summary>Everything the terminal has a line for.</summary>
        static List<(int item, string name)> Stock()
        {
            var all = new List<(int, string)>();
            for (int g = 0; g < Armory.Guns.Length; g++)
            {
                if (Armory.Guns[g].price > 0) all.Add((Counter.Gun(g), Armory.Guns[g].name));
                all.Add((Counter.Alt(g), Armory.Guns[g].altName));
            }
            for (int t = 0; t < Armory.Tabs; t++)
                for (int s = 0; s < Armory.PartsOf(t).Length; s++) all.Add((Counter.Part(t, s), Armory.PartsOf(t)[s].name));
            return all;
        }

        IEnumerator Repair()
        {
            var it = Thing("ship");
            if (me.Target != it) yield return GoToThing(it);
            if (me.Target != it) yield break;
            me.DevUse();
            yield return Pass(1.5f);
            var list = CrewData.Stations[crew.Station].repairs;
            for (int i = 0; i < list.Length; i++)
            {
                if ((crew.Repairs & (1 << i)) != 0) continue;
                if (!crew.HasPartsFor(i)) { say.AppendLine($"\"{list[i].name}\" needs {string.Join(" and ", list[i].parts)}. They are lying about somewhere on this station."); continue; }
                if (crew.Bank < crew.RepairPrice(i)) { say.AppendLine($"\"{list[i].name}\" costs {crew.RepairPrice(i)} cr and the bank has {crew.Bank} cr."); yield break; }
                crew.RequestRepair(i);
                yield return Pass(1f);
                say.AppendLine((crew.Repairs & (1 << i)) != 0 ? $"You paid for \"{list[i].name}\"." : $"You pressed the button for \"{list[i].name}\", but it did not happen.");
                yield break;
            }
            if (crew.ShipReady) say.AppendLine("The ship is already fixed.");
        }

        // ---------- Washing ----------

        readonly HashSet<DirtMaskSurface> givenUp = new HashSet<DirtMaskSurface>();
        readonly List<(Vector3 at, int pixel)> spots = new List<(Vector3, int)>();

        IEnumerator Wash(string what, float seconds)
        {
            if (!CrewState.CanSpray)
            {
                me.DevAutoSpray = true;
                yield return Pass(0.5f);
                me.DevAutoSpray = false;
                say.AppendLine(CrewState.HasGun ? "Nothing comes out. The pumps need the station's power." : "You have no water gun yet.");
                yield break;
            }
            float until = clock + seconds;
            string low = what.ToLowerInvariant().Replace("the ", "").Trim();
            string room = Here.rooms.Select(r => r.name).FirstOrDefault(r => low != "" && r.ToLowerInvariant().Contains(low));
            bool anywhere = low == "everything" || low == "anything", named = room == null && !anywhere && low != "" && low != "room";
            if (room == null && !anywhere) room = RoomNow;
            if (room != null && room != RoomNow) { yield return Go(room); if (!arrived) yield break; }
            givenUp.Clear();
            var done = new List<string>();
            while (clock < until)
            {
                var mates = FindObjectsByType<JanitorPlayer>().Where(p => p != me).Select(p => p.transform.position + Vector3.up).ToList();
                DirtMaskSurface s = null;
                float best = float.MaxValue;
                foreach (var d in CleaningJob.Remaining(anywhere ? null : room))
                {
                    if (givenUp.Contains(d) || (named && !d.DisplayName.ToLowerInvariant().Contains(low))) continue;
                    float far = Mathf.Sqrt(d.Bounds.SqrDistance(me.transform.position + Vector3.up)) + (d.room == RoomNow ? 0f : 8f);
                    foreach (var m in mates) if (d.Area < 8f && d.Bounds.SqrDistance(m) < 4f) far += 4f; // somebody is on it
                    if (far < best) { best = far; s = d; }
                }
                if (s == null) break;
                yield return WashOne(s, until);
                StandStill();
                if (s.IsComplete) { washedThings++; done.Add(s.DisplayName); }
                else if (clock < until)
                {
                    givenUp.Add(s);
                    Note($"COULD NOT FINISH {s.DisplayName} #{s.surfaceId} in {s.room} at {Local(s.Center)}, {s.Clean01 * 100f:0}% clean, standing at {Local(me.transform.position)}");
                    say.AppendLine($"You could not finish {s.DisplayName} ({s.Clean01 * 100f:0}% clean). You can't get at the last of the dirt.");
                }
                else say.AppendLine($"Time is up while washing {s.DisplayName} ({s.Clean01 * 100f:0}% clean).");
            }
            say.AppendLine(done.Count == 0 ? (clock < until ? $"There is nothing{(named ? $" called \"{what}\"" : "")} left to wash{(anywhere ? "" : " in " + room)} that you can get at." : "Nothing was finished yet.")
                : $"Spotless: {string.Join(", ", done.GroupBy(n => n).Select(g => g.Key + (g.Count() > 1 ? $" x{g.Count()}" : "")))}.");
        }

        bool Sees(Vector3 eye, Vector3 at)
        {
            var d = at - eye;
            float far = d.magnitude;
            if (far > me.SprayRange - 0.1f) return false;
            return Physics.Raycast(eye, d / far, out var h, far + 0.3f, JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore) && Vector3.Distance(h.point, at) < 0.22f;
        }

        IEnumerator WashOne(DirtMaskSurface s, float until)
        {
            s.DevSpots(spots);
            var inView = new List<(Vector3 at, int pixel)>();
            int fails = 0;
            float began = clock;
            while (!s.IsComplete && clock < until && fails < 6 && clock - began < 100f)
            {
                var dirty = new List<Vector3>();
                foreach (var p in spots) if (s.Pixels[p.pixel] > 0) dirty.Add(p.at);
                if (dirty.Count == 0) yield break;

                // Where to stand: somewhere you can walk to that sees a lot of the dirt. Fly only if the floor won't do.
                BuildGrid();
                var cells = Reachable();
                var near = cells.Where(c => { var e = At(c) + Vector3.up * 1.57f; return s.Bounds.SqrDistance(e) < me.SprayRange * me.SprayRange; }).ToList();
                int stand = -1;
                float height = 0f, score = 0f;
                for (int pass = 0; pass < 2 && stand < 0; pass++)
                    for (int i = 0; i < 90 && near.Count > 0; i++)
                    {
                        int c = near[UnityEngine.Random.Range(0, near.Count)];
                        float up = pass == 0 ? 0f : UnityEngine.Random.Range(0.8f, 5f);
                        if (up > 0f && (!Free(At(c) + Vector3.up * up, 0f) || Physics.Raycast(At(c) + Vector3.up * 1.7f, Vector3.up, up + 0.2f, 1 << 0, QueryTriggerInteraction.Ignore))) continue;
                        var eye = At(c) + Vector3.up * (1.57f + up);
                        int sees = 0;
                        for (int k = 0; k < 20; k++) if (Sees(eye, dirty[UnityEngine.Random.Range(0, dirty.Count)])) sees++;
                        if (sees == 0) continue;
                        float value = sees / (3f + cost[c] * 0.6f + up * 0.5f); // near is better than perfect
                        if (value > score) { score = value; stand = c; height = up; }
                    }
                if (stand < 0) { fails++; yield return null; continue; }
                var spot = At(stand);
                yield return Walk(spot);
                if (!arrived) { fails++; continue; }

                inView.Clear();
                foreach (var p in spots) if (s.Pixels[p.pixel] > 0 && Sees(spot + Vector3.up * (1.57f + height), p.at)) inView.Add(p);
                long before = s.CurrentDirt;
                float idle = 0f, skip = 0.5f;
                lastSpot = me.transform.position;
                bool resting = false;
                while (!s.IsComplete && idle < 2f && clock < until)
                {
                    if (height > 0f)
                    {
                        if (me.Fuel01 < 0.03f) resting = true;
                        if (resting && me.Fuel01 > 0.97f) resting = false;
                        if (resting) { me.DevJet = false; me.DevWalk = Vector3.zero; me.DevAutoSpray = false; yield return null; continue; }
                        Hover(height, spot);
                    }
                    me.DevAutoSpray = true;
                    Vector3 goal = Vector3.zero;
                    float closest = float.MaxValue;
                    foreach (var p in inView)
                    {
                        if (s.Pixels[p.pixel] == 0) continue;
                        float a = Vector3.Angle(Ahead, p.at - Eye);
                        if (a < closest) { closest = a; goal = p.at; }
                    }
                    if (closest == float.MaxValue) break;
                    Turn(goal, AimSpeed);
                    yield return null;
                    if (me == null) yield break;
                    sprayed += Time.deltaTime;
                    bool upThere = height == 0f || me.transform.position.y - FloorY > height - 0.6f;
                    idle = s.CurrentDirt < before ? 0f : upThere ? idle + Time.deltaTime : idle;
                    before = s.CurrentDirt;
                    if (idle == 0f) skip = 0.5f;
                    else if (idle > skip) { skip += 0.5f; inView.RemoveAll(p => (p.at - goal).sqrMagnitude < 0.09f); } // can't hit that bit from here after all
                }
                me.DevAutoSpray = me.DevJet = false;
                me.DevWalk = Vector3.zero;
                if (idle >= 2f) fails++;
                Debug.Log($"[Wash] {s.DisplayName} {s.Clean01 * 100f:0}% at {clock:0}: {dirty.Count} of {spots.Count} dirty before, stood at {Local(spot)} + {height:0.0} seeing {inView.Count}, idle {idle:0.0}");
            }
        }

        void OnApplicationQuit()
        {
            gone = true;
            if (folder != null) Note($"walked {walked:0} m, sprayed for {Time0(sprayed)}, finished {washedThings} things");
        }
    }
}
