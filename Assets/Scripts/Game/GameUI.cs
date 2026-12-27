using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Single player first: "Solo" runs the same game as a private one-player session that only this PC
    /// can reach, so co-op needs no second code path.
    /// Prototype UI drawn with IMGUI: main menu, HUD with the to-do list, the upgrade shop, the ship's
    /// repairs and destinations, pause menu and settings. Also owns the mouse cursor.
    /// (Placeholder look: will be replaced with proper UI later.)
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        /// <summary>Under the logo: on the title screen, after the opening story and in the films. The wall in Bay 7 has it too (Tools/make_textures.py).</summary>
        public const string Tagline = "Space won't clean itself.";

        public GameObject crewStatePrefab;
        public IntroDirector intro;
        public string address = "127.0.0.1";
        public string port = "7777";

        /// <summary>True while playing alone (no friends can join, the pause menu really pauses).</summary>
        public static bool Solo { get; private set; }

        /// <summary>True while a solo game is paused.</summary>
        public static bool SoloPaused { get; private set; }

        public static bool MouseOverMenu { get; private set; }

        /// <summary>True when the local player should react to mouse, keyboard or controller (no menu open).</summary>
        public static bool GameplayInput { get; private set; }

        /// <summary>While the trailer is being filmed the game leaves the mouse and keyboard alone, and the HUD can be hidden.</summary>
        public static bool Staged, HideHud;

        /// <summary>For the trailer: no messages or cards left over from the shot before.</summary>
        public static void DevClear()
        {
            instance.ResetHud();
            instance.seenStation = instance.seenTrash = -1;
            instance.trashHinted = true;
            instance.panel = Panel.None;
            instance.CountRooms(true);
            instance.shownProgress = instance.stationProgress;
            instance.shownBank = CrewState.Instance.Bank;
            instance.bankKnown = true;
        }

        struct Popup
        {
            public string text;
            public Vector3 world;
            public float born;
            public Color color;
        }

        readonly List<Popup> popups = new List<Popup>();
        readonly List<Popup> toasts = new List<Popup>();
        readonly List<JanitorPlayer> players = new List<JanitorPlayer>();

        enum Panel { None, Shop, Ship, Pause, Notebook, Monster, Emotes }
        Panel panel;
        enum Page { None, Settings, Help, Voice }
        Page page, pageUnder; // open on top of the main menu or the pause menu, or of each other
        bool menuFriends, confirmErase;
        int openedFrame;
        float inputBlockedUntil, arrivalTime = -10f, nextCountTime;
        float shownProgress, shownBank, bankPop, doneTime = -1f;
        bool bankKnown;
        string status = "", nameField;
        CrewSaveData menuSave;
        bool padLost;

        GUIStyle title, big, label, small, center, popup, wrap, header, rich, briefStyle, row, plate;
        GUISkin skin;

        static readonly Color Cyan = new Color(0.36f, 0.86f, 0.82f);
        static readonly Color Green = new Color(0.45f, 1f, 0.55f);
        static readonly Color Amber = new Color(1f, 0.8f, 0.3f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.55f);

        const string HelpText =
            "Your ship has broken down on a very dirty space station. Clean it, get paid, fix the ship and fly on to the next one.\n\n" +
            "- Your first mission on every station is to turn on the power. Find three fuses for the generator, then throw its breakers in the right order. The order is on a chart, and pressing {use} wipes the chart so you can read it.\n" +
            "- The power runs the water pumps and opens the electric lock on the janitor's closet. Your water gun is in the first closet. Later closets hold add-ons for the gun and decorations for the ship.\n" +
            "- Hold {spray} to spray. Up close the spray is strong and narrow. From further away it is wide and weak.\n" +
            "- Nearly everything can be cleaned: walls, floors, ceilings, furniture and your own ship. The last specks vanish on their own.\n" +
            "- Everything you finish pays credits. Hold {dirt} to light up whatever is still dirty.\n" +
            "- Press {use} to pick things up, pull levers and use screens.\n" +
            "- Find the upgrade terminal and wash it. It sells guns, and every gun has its own upgrades and an alternative fire you can unlock. Hold {foam} to use the alternative fire, and press {next} to change guns.\n" +
            "- The more you clean, the higher your cleaning rank. Better parts need a higher rank.\n" +
            "- Trash is lying about everywhere. Feed it to the box monster on each station for costumes, characters and emotes, or burn it in the incinerator for credits. Press {emote} to show off an emote.\n" +
            "- Every room has one secret. It could be something hidden, a suit upgrade or a small job that needs doing. Press {notebook} for your notebook, which has a hint for each one. Finding every secret on a station gives you a bonus for good.\n" +
            "- Your ship needs repairs, and every repair needs two missing parts. The ship's screen tells you which rooms they are in. Once you have the parts, press {use} at the ship to pay for the repair. A finished ship can fly to the next station.\n" +
            "- Things happen by themselves on some stations. The power can fail, the gravity can switch off and meteors can come through the roof. An alarm always warns you first. You can turn these events off in the settings.\n" +
            "- If the game does not run smoothly, pick a lower picture quality in the settings. You can show an FPS counter there as well.\n" +
            "- You can always afford to leave. The terminal keeps enough money back for the ship, and head office pays whatever is missing once a station is 95% clean.\n" +
            "- Press {jump} to jump. Hold it in the air to fly with the jetpack, which refills on the ground.\n" +
            "- Up to five friends can help: one hosts and the rest join. The money, the missions and every secret you find are shared. Guns, upgrades and trash are not, so everyone takes a gun from the closet and buys their own upgrades. What you buy from a box monster is yours in every game you play. The host's PC saves it all.\n" +
            "- You can talk to each other. Hold {talk} while you speak, or pick an open microphone under Voice chat in the settings. Names light up over the heads of whoever is speaking.\n" +
            "- PlayStation and Xbox controllers work as soon as you connect them. A Steam Controller works when you start the game from your Steam library.";

        const string PadHelp =
            "- Move with {move} and look with {look}. The right shoulder button also jumps, so you can fly and aim at the same time.\n" +
            "- Press {menu} to pause. The settings there have the text size, the stick speed, vibration and the button names.\n";

        void Awake()
        {
            GameSettings.ApplyOnStart();
            nameField = GameSettings.RawPlayerName;
            menuSave = CrewSave.Load();
            instance = this;
        }

        void Start()
        {
            ShowMenuStation();
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            CrewDoor.Prepare(nm);
            nm.OnClientDisconnectCallback += OnClientDisconnect;
            nm.OnServerStarted += OnServerStarted;
            if (crewStatePrefab != null)
            {
                // The editor may already have put it in the default prefab list.
                if (!nm.NetworkConfig.Prefabs.Contains(crewStatePrefab)) nm.AddNetworkPrefab(crewStatePrefab);
            }
            else Debug.LogError("GameUI: crewStatePrefab is missing. Re-run Orbital Janitors > Rebuild Prototype Scene.");
        }

        void OnEnable()
        {
            CleaningJob.SurfaceCompleted += OnSurfaceCompleted;
            CleaningJob.StationCompleted += OnStationCompleted;
            CleaningJob.StationApplied += OnStationApplied;
            CrewState.Announcement += OnAnnouncement;
            CrewState.Flew += OnFlew;
            Controls.PadLost += OnPadLost;
        }

        void OnDisable()
        {
            CleaningJob.SurfaceCompleted -= OnSurfaceCompleted;
            CleaningJob.StationCompleted -= OnStationCompleted;
            CleaningJob.StationApplied -= OnStationApplied;
            CrewState.Announcement -= OnAnnouncement;
            CrewState.Flew -= OnFlew;
            Controls.PadLost -= OnPadLost;
        }

        void OnDestroy()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null) return;
            nm.OnClientDisconnectCallback -= OnClientDisconnect;
            nm.OnServerStarted -= OnServerStarted;
        }

        void OnServerStarted()
        {
            // The host brings the crew (bank, stations, everyone's gear) into the session.
            var crew = Instantiate(crewStatePrefab);
            crew.GetComponent<NetworkObject>().Spawn();
        }

        void OnClientDisconnect(ulong clientId)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.IsServer) return;
            if (clientId == nm.LocalClientId || clientId == NetworkManager.ServerClientId)
            {
                status = string.IsNullOrEmpty(nm.DisconnectReason) ? "Disconnected from host." : nm.DisconnectReason;
                BackToMenu();
            }
        }

        /// <summary>The ship takes off: everyone sees the story of the trip, and can skip it without waiting for the others.</summary>
        void OnFlew(int from, int to, bool first)
        {
            if (intro == null || Staged) return;
            SetPanel(Panel.None);
            page = Page.None;
            Ui.CloseKeys();
            banners.Clear(); // old news from the last station
            intro.PlayTrip(from, to, first, () =>
            {
                arrivalTime = Time.time; // the card with the station's name was waiting behind it
                inputBlockedUntil = Time.unscaledTime + 0.25f;
            });
        }

        void OnSurfaceCompleted(DirtMaskSurface s)
        {
            int pay = CleaningJob.SurfacePay(s);
            // In a big crew somebody finishes something every second: only hear about what's near you.
            var me = JanitorPlayer.Local;
            if (!Solo && me != null && s.room != room && s != me.AimSurface) return;
            Controls.Thump(0.15f, 0.5f, 0.09f);
            popups.Add(new Popup { text = $"+{pay} cr", world = s.Center, born = Time.time, color = Green });
            AddToast($"{s.DisplayName} - spotless!", Green);
        }

        void OnAnnouncement(string text) => AddToast(text, Amber);

        /// <summary>The controller's battery died or its cable came out: stop, rather than leave the janitor standing there.</summary>
        void OnPadLost()
        {
            padLost = true;
            if (JanitorPlayer.Local != null && panel == Panel.None) SetPanel(Panel.Pause);
        }

        void AddToast(string text, Color color)
        {
            toasts.Add(new Popup { text = text, born = Time.time, color = color });
            if (toasts.Count > 5) toasts.RemoveAt(0);
        }

        void OnStationCompleted()
        {
            doneTime = Time.time;
            Controls.Thump(0.6f, 0.6f, 0.5f);
        }

        string arrivalText; // settled when the card first shows, so it doesn't change while you read it

        void OnStationApplied()
        {
            arrivalTime = Time.time;
            arrivalText = null;
            doneTime = -1f;
            shownProgress = CleaningJob.Progress();
            popups.Clear();
            if (panel == Panel.Ship) SetPanel(Panel.None); // the ship has just landed somewhere else
        }

        // ---------- Things you walk up to and press E on ----------

        /// <summary>A line only this player sees.</summary>
        public static void Hint(string text) => instance.AddToast(Controls.Words(text), Amber);

        static GameUI instance;
        public static void OpenShop() => instance.SetPanel(Panel.Shop);
        public static void OpenShip() => instance.SetPanel(Panel.Ship);
        public static void OpenMonster() => instance.SetPanel(Panel.Monster);

        /// <summary>The box monster has handed something over. Put it on straight away.</summary>
        public static void OnSold(Wardrobe.Shelf shelf, int i)
        {
            if (shelf != Wardrobe.Shelf.Emote) instance.Wear(shelf, i);
        }

        /// <summary>Test hooks: which tab the terminal or the box monster shows.</summary>
        public static int DevTrying = -1; // what the mirror shows, without a pointer
        public static void DevTab(int tab) => (instance.shopTab, instance.shelf) = (Mathf.Clamp(tab, 0, Armory.Tabs - 1), (Wardrobe.Shelf)Mathf.Clamp(tab, 0, 2));

        /// <summary>Test hook (AutoTest): -1 closes, 0 upgrades, 1 ship, 2 pause, 3 notebook, 4 box monster, 5 emotes.</summary>
        public static float DevSpeed = 1f;
        public static void DevOpen(int which) =>
            instance.panel = which < 0 ? Panel.None : which == 0 ? Panel.Shop : which == 1 ? Panel.Ship : which == 2 ? Panel.Pause : which == 3 ? Panel.Notebook : which == 4 ? Panel.Monster : Panel.Emotes;

        /// <summary>Test hook: opens a page on top of the main menu or the pause menu.</summary>
        public static void DevPage(string name)
        {
            if (name == "none") instance.ClosePage();
            else if (name == "friends") instance.menuFriends = true;
            else instance.OpenPage(name == "voice" ? Page.Voice : name == "help" ? Page.Help : Page.Settings);
        }

        // ---------- Input + cursor ----------

        void Update()
        {
            var nm = NetworkManager.Singleton;
            if (Staged || (intro != null && intro.Playing)) Ui.None(); // the story has its own buttons
            else Ui.Tick();
            bool inGame = nm != null && (nm.IsClient || nm.IsServer) && JanitorPlayer.Local != null;
            if (Controls.PadActive) padLost = false;
            VoiceChat.PageOpen = page == Page.Voice;
            if (inGame && nm.IsHost) WatchDoor();
            if (inGame && !Solo && !Staged) VoiceHints();

            if (Staged || (inGame && intro != null && intro.Playing)) { }
            else if (Ui.KeysOpen)
            {
                if (Controls.Down(Act.Erase)) Ui.EraseKey();
                if (Controls.Down(Act.Back)) { Ui.CloseKeys(); Controls.Eat(); }
            }
            else if (page != Page.None)
            {
                if (Controls.Down(Act.Back) || Controls.Down(Act.Menu)) ClosePage();
            }
            else if (inGame)
            {
                FlipTabs();
                if (Controls.Down(Act.Menu))
                    SetPanel(panel == Panel.None ? Panel.Pause : Panel.None);
                else if (panel != Panel.None && Controls.Down(Act.Back))
                    SetPanel(Panel.None);
                else if (Controls.Down(Act.Use) && Time.frameCount != openedFrame && (panel == Panel.Shop || panel == Panel.Ship || panel == Panel.Notebook || panel == Panel.Monster))
                    SetPanel(Panel.None);
                else if (Controls.Down(Act.Notebook) && (panel == Panel.None || panel == Panel.Notebook))
                    SetPanel(panel == Panel.None ? Panel.Notebook : Panel.None);
                else if (Controls.Down(Act.Emote) && (panel == Panel.None || panel == Panel.Emotes) && !JanitorPlayer.Local.Emoting)
                    SetPanel(panel == Panel.None ? Panel.Emotes : Panel.None);
            }
            else
            {
                panel = Panel.None;
                if (Controls.Down(Act.Back) && (confirmErase || menuFriends))
                {
                    // Back to the button that opened it.
                    Ui.Want(confirmErase ? "New game" : "Play with friends");
                    confirmErase = menuFriends = false;
                }
            }

            SoloPaused = inGame && Solo && panel == Panel.Pause;
            Time.timeScale = SoloPaused ? 0f : DevSpeed;

            bool story = inGame && intro != null && intro.Playing;
            bool free = !inGame || panel != Panel.None || !Controls.Focused || Staged;
            var wanted = free ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != wanted) Cursor.lockState = wanted;
            bool pointer = free && !Controls.PadActive; // no pointer while you steer with a controller
            if (Cursor.visible != pointer) Cursor.visible = pointer;
            GameplayInput = inGame && !free && !story && Time.unscaledTime >= inputBlockedUntil;

            if (Time.unscaledTime >= nextCountTime)
            {
                nextCountTime = Time.unscaledTime + 0.5f;
                players.Clear();
                players.AddRange(FindObjectsByType<JanitorPlayer>());
                CountRooms(inGame);
            }
            WatchProgress(inGame);
            WatchTrash(inGame);
            if (inGame && panel == Panel.Monster) TryOn();

            float dt = Time.deltaTime;
            shownProgress = Mathf.Lerp(shownProgress, stationProgress, 1f - Mathf.Exp(-6f * dt));

            // Bank counts up rather than jumping, with a little pop when it rises.
            var crew = CrewState.Instance;
            if (crew != null)
            {
                int bank = crew.Bank;
                if (!bankKnown) { shownBank = bank; bankKnown = true; }
                if (bank > shownBank + 0.5f)
                {
                    shownBank = Mathf.MoveTowards(shownBank, bank, Mathf.Max(8f, (bank - shownBank) * 6f) * dt);
                    bankPop = 1f;
                }
                else shownBank = bank; // spending drops straight away
            }
            else bankKnown = false;
            bankPop = Mathf.MoveTowards(bankPop, 0f, dt * 4f);

            popups.RemoveAll(p => Time.time - p.born > 1.8f);
            if (banners.Count > 0 && RoomForBanner && (bannerTime += dt) > BannerSeconds) { banners.RemoveAt(0); bannerTime = 0f; }
            toasts.RemoveAll(p => Time.time - p.born > 4f);
        }

        void SetPanel(Panel p)
        {
            Ui.Restart();
            page = pageUnder = Page.None;
            if (panel != Panel.None && p == Panel.None)
                inputBlockedUntil = Time.unscaledTime + 0.25f; // the click that closed a menu shouldn't spray
            panel = p;
            openedFrame = Time.frameCount;
        }

        // ---------- Drawing ----------

        void OnGUI()
        {
            BuildStyles();
            GUI.skin = skin;
            var nm = NetworkManager.Singleton;
            if (nm == null || HideHud || (intro != null && intro.Playing)) return;
            MouseOverMenu = false;
            Ui.Begin();

            if (!nm.IsClient && !nm.IsServer) DrawMenu(nm);
            else
            {
                DrawHud(nm);
                if (panel == Panel.Shop) DrawShop();
                else if (panel == Panel.Ship) DrawShip();
                else if (panel == Panel.Pause) DrawPause(nm);
                else if (panel == Panel.Notebook) DrawNotebook();
                else if (panel == Panel.Monster) DrawMonster();
                else if (panel == Panel.Emotes) DrawEmotes();
            }
            Ui.DrawKeys(header, small);
            Ui.End();
        }

        // Room by room progress, worked out twice a second.
        float stationProgress, roomProgress;
        string room = "";
        System.Collections.Generic.List<DirtMaskSurface> roomLeft = new System.Collections.Generic.List<DirtMaskSurface>();

        void CountRooms(bool inGame)
        {
            stationProgress = CleaningJob.Progress();
            if (!inGame || StationRoot.Current == null) return;
            string at = StationRoot.Current.RoomAt(JanitorPlayer.Local.transform.position + Vector3.up);
            if (at != "") room = at;
            roomProgress = CleaningJob.Progress(room);
            roomLeft = CleaningJob.Remaining(room);
        }

        // ---------- Missions and secrets: notice what changed and say so ----------

        struct Banner { public string over, title, text; public Color color; }
        float BannerSeconds => banners.Count > 1 ? 3.2f : 4.5f;
        readonly List<Banner> banners = new List<Banner>();
        List<Missions.Mission> missions = new List<Missions.Mission>();
        float bannerTime;
        long seenFinds;
        int seenStation = -1, seenMissions, seenPaid, seenRank, seenTrash = -1;
        Locker seenKit;
        bool trashHinted;

        /// <summary>Your own gear, or the ship's.</summary>
        static bool Owned(StationDef def, int slot, long finds, in Locker kit) =>
            Locker.IsPersonal(def.gear[slot].gear) ? kit.Has(def.gear[slot].gear) : Finds.HasGear(finds, slot);

        void WatchProgress(bool inGame)
        {
            var crew = CrewState.Instance;
            if (!inGame || crew == null || crew.Station < 0) { seenStation = -1; return; }
            long finds = crew.FindsHere;
            int done = 0, paid = 0;
            var kit = CrewState.MyKit;
            if (!kit.Known) return; // the host is still looking up what you own
            missions = Missions.For(crew, mine: true);
            var all = Missions.For(crew, mine: false);
            for (int i = 0; i < all.Count; i++) if (all[i].done) paid |= 1 << i;
            for (int i = 0; i < missions.Count; i++) if (missions[i].done) done |= 1 << i;
            if (seenStation == crew.Station && CleaningJob.Station == crew.Station)
            {
                var def = CrewData.Stations[crew.Station];
                for (int i = 0; i < def.gear.Length; i++)
                    if (Owned(def, i, finds, kit) && !Owned(def, i, seenFinds, seenKit))
                        AddBanner(Locker.IsForShip(def.gear[i].gear) ? "FOR YOUR SHIP" : def.gear[i].gear == Gear.SquirtGun ? "YOU HAVE A GUN" : def.gear[i].gear == Gear.TwinNozzle ? "FOR ALL YOUR GUNS" : "NEW GUN", def.gear[i].name, def.gear[i].blurb, Cyan);
                if (crew.Rank > seenRank) AddBanner($"CLEANING RANK {crew.Rank}", Armory.RankName(crew.Rank), NewInStock(crew.Rank, kit), Cyan);
                for (int i = 0; i < def.secrets.Length; i++)
                    if (Finds.Found(finds, crew.Station, i) && !Finds.Found(seenFinds, crew.Station, i))
                        AddBanner($"SECRET {Finds.Count(finds, crew.Station)} OF {def.secrets.Length}", def.secrets[i].name, def.secrets[i].found, Amber);
                if (Finds.FoundAll(finds, crew.Station) && !Finds.FoundAll(seenFinds, crew.Station))
                    AddBanner("EVERY SECRET FOUND", def.buff.name, def.buff.blurb, Amber);
                for (int i = 0; i < missions.Count; i++)
                    if (missions[i].done && (seenMissions & (1 << i)) == 0)
                    {
                        int next = Missions.Current(missions);
                        AddBanner("MISSION COMPLETE", missions[i].name, (missions[i].reward > 0 && (seenPaid & (1 << i)) == 0 ? $"+{missions[i].reward} cr.  " : "") + (missions[next].done ? "That was the last one." : $"Next mission: {missions[next].name}"), Green);
                    }
            }
            seenStation = CleaningJob.Station == crew.Station ? crew.Station : -1;
            seenFinds = finds;
            seenKit = kit;
            seenRank = crew.Rank;
            seenPaid = paid;
            seenMissions = done;
        }

        /// <summary>What the terminal will sell you from this rank on.</summary>
        static string NewInStock(int rank, Locker kit)
        {
            var names = new List<string>();
            int more = 0;
            void Look(int item)
            {
                if (!Counter.Find(item, kit, out string name, out _, out int needs, out var no) || no != Counter.No.None || needs != rank) return;
                if (names.Count < 3) names.Add(name);
                else more++;
            }
            for (int g = 0; g < Armory.Guns.Length; g++) { Look(Counter.Gun(g)); Look(Counter.Alt(g)); }
            for (int t = 0; t < Armory.Tabs; t++)
                for (int i = 0; i < Armory.PartsOf(t).Length; i++) Look(Counter.Part(t, i));
            if (names.Count == 0) return "Keep going. The terminal sells better parts the more you clean.";
            string list = more > 0 ? string.Join(", ", names) + $" and {more} more" : names.Count == 1 ? names[0] : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
            return $"New at the upgrade terminal: {list}.";
        }

        /// <summary>Your bin bag got fuller.</summary>
        void WatchTrash(bool inGame)
        {
            var me = JanitorPlayer.Local;
            if (!inGame || !me.Kit.Known) { seenTrash = -1; return; }
            int now = me.Trash, more = now - seenTrash;
            if (seenTrash >= 0 && more > 0)
            {
                var cam = me.playerCamera.transform;
                popups.Add(new Popup { text = $"+{more} trash", world = cam.position + cam.forward * 1.6f + cam.right * 0.25f - Vector3.up * 0.6f, born = Time.time, color = Amber });
                if (JuiceDirector.Instance != null) JuiceDirector.Instance.Rustle(more);
                if (!trashHinted && CrewState.Instance != null && CrewState.Instance.Station >= 0)
                {
                    trashHinted = true;
                    AddToast($"{CrewData.Stations[CrewState.Instance.Station].monster.name} trades trash for costumes. The incinerator pays credits for it.", Amber);
                }
            }
            seenTrash = now;
        }

        void AddBanner(string over, string name, string text, Color color)
        {
            if (banners.Count == 0) bannerTime = 0f;
            banners.Add(new Banner { over = over, title = name, text = text, color = color });
        }

        /// <summary>Not while the arrival card, the spotless party or a panel is up: they'd wait their turn.</summary>
        bool RoomForBanner => panel == Panel.None && !(intro != null && intro.Playing) && Time.time - arrivalTime >= 9f && (doneTime < 0f || Time.time - doneTime >= 14f);

        void DrawBanner()
        {
            if (banners.Count == 0) return;
            var b = banners[0];
            var old = GUI.color;
            float a = Mathf.Clamp01(bannerTime * 4f) * Mathf.Clamp01((BannerSeconds - bannerTime) * 2f);
            string text = Controls.Words(b.text);
            var r = CardAt(Ui.H * 0.2f - (1f - Mathf.Clamp01(bannerTime * 5f)) * 24f, 620, 74, text);
            Backing(r, a);
            GUI.color = new Color(b.color.r, b.color.g, b.color.b, a);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 4), Texture2D.whiteTexture);
            GUI.Label(new Rect(r.x, r.y + 8, r.width, 20), b.over, center);
            GUI.color = new Color(1f, 1f, 1f, a);
            Heading(new Rect(r.x, r.y + 25, r.width, 40), b.title, 30);
            GUI.Label(new Rect(r.x + 10, r.y + 68, r.width - 20, r.height - 72), text, briefStyle);
            GUI.color = old;
        }

        const float StatusRight = 364f; // where the boxes in the top left end

        /// <summary>A card near the top: in the middle, or shifted and narrower when big text leaves less room.
        /// extra: its height without the text.</summary>
        Rect CardAt(float y, float width, float extra, string text)
        {
            width = Mathf.Min(width, Ui.W - StatusRight - 12f);
            float x = Mathf.Max(Ui.W / 2f - width / 2f, StatusRight);
            return new Rect(x, y, width, extra + Mathf.Max(30f, briefStyle.CalcHeight(new GUIContent(text), width - 20f)));
        }

        /// <summary>One line of big text, a bit smaller if it wouldn't fit.</summary>
        void Heading(Rect r, string text, int fontSize)
        {
            title.fontSize = fontSize;
            float w = title.CalcSize(new GUIContent(text)).x;
            if (w > r.width - 12f) title.fontSize = Mathf.FloorToInt(fontSize * (r.width - 12f) / w);
            GUI.Label(r, text, title);
            title.fontSize = 30;
        }

        /// <summary>The title screen stands in the station you're on, exactly as dirty as you left it.</summary>
        void ShowMenuStation()
        {
            var s = menuSave.stations[menuSave.station];
            CleaningJob.Apply(menuSave.station, menuSave.seed, new HashSet<int>(s.clean));
            StationRoot.Current.Show(s.power, s.fusesFound, s.fusesIn, s.power ? 4 : 0, s.repairs, s.parts, s.finds, (Finds.Owns(Gear.ShipDuck, menuSave.FindsOf) ? 1 : 0) | (Finds.Owns(Gear.ShipNeon, menuSave.FindsOf) ? 2 : 0), menuSave.seed, true);
            StationRoot.Current.ShowTrash(s.trashGone, true);
            if (intro != null)
            {
                var kit = menuSave.locker.Open();
                int best = -1;
                for (int g = 0; g < Armory.Guns.Length; g++) if (kit.Owns(g)) best = g;
                intro.rookie.Carry(best);
                DressRookie();
            }
            MenuCamera.Place();
        }

        void DressRookie()
        {
            if (intro == null) return;
            intro.rookie.SetLook(GameSettings.Look);
            intro.rookie.Dress(GameSettings.Costume, JanitorPlayer.Suit(0));
        }

        /// <summary>The next one along that you own.</summary>
        static int NextOwned(Wardrobe.Shelf shelf, int from, int step)
        {
            int n = Wardrobe.Count(shelf);
            for (int i = 1; i <= n; i++)
            {
                int at = ((from + step * i) % n + n) % n;
                if (Wardrobe.Owns(shelf, at)) return at;
            }
            return from;
        }

        void DrawMenu(NetworkManager nm)
        {
            MouseOverMenu = true;
            bool started = menuSave.Started;
            if (page == Page.Settings) { DrawSettings(); return; }
            if (page == Page.Help) { DrawHelp(); return; }
            if (page == Page.Voice) { DrawVoice(); return; }
            Ui.BeginPage("menu", 400, started ? 370 : 330, Mathf.Clamp(Ui.W * 0.07f, 12f, 120f));

            GUILayout.Label("ORBITAL JANITORS", title);
            GUILayout.Label(Tagline, center);
            GUILayout.Space(10);

            Ui.BeginBody();
            var old = skin.button.fontSize;
            skin.button.fontSize = 18;
            Ui.Button(started ? "Continue" : "New game", () =>
            {
                if (started) StartSolo(nm);
                else NewGame(() => StartSolo(nm));
            }, 54);
            skin.button.fontSize = old;
            GUILayout.Label(started
                    ? $"{CrewData.Stations[menuSave.station].name}: {stationProgress * 100f:0}% clean, {menuSave.bank:N0} cr in the bank"
                    : "Single player. One janitor, one hose and one very dirty space station.",
                small);
            GUILayout.Space(8);
            Ui.Stepper($"Your janitor: {Cast.Names[GameSettings.Look]}", d =>
            {
                GameSettings.Look = NextOwned(Wardrobe.Shelf.Character, GameSettings.Look, d);
                GameSettings.Save();
                DressRookie();
            }, 28);
            if (GameSettings.Bought(Wardrobe.Shelf.Costume) != 0)
            {
                GUILayout.Space(4);
                Ui.Stepper($"Costume: {Wardrobe.Costumes[GameSettings.Costume].name}", d =>
                {
                    GameSettings.Costume = NextOwned(Wardrobe.Shelf.Costume, GameSettings.Costume, d);
                    GameSettings.Save();
                    DressRookie();
                }, 28);
            }
            GUILayout.Space(6);

            if (started && !confirmErase)
                Ui.Button("New game", () =>
                {
                    confirmErase = true;
                    Ui.Want("Cancel"); // so a second press can't wipe a saved game
                }, 34);
            if (started && confirmErase)
            {
                GUILayout.BeginHorizontal();
                GUI.color = new Color(1f, 0.5f, 0.4f);
                Ui.Button("Yes, replace my saved game", () => NewGame(() => StartSolo(nm)), 34);
                GUI.color = Color.white;
                Ui.Button("Cancel", () => confirmErase = false, 34, 90);
                GUILayout.EndHorizontal();
            }
            Ui.Button(menuFriends ? "Play with friends  (hide)" : "Play with friends", () => menuFriends = !menuFriends, 34);
            if (menuFriends) DrawFriends(nm);
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status, wrap);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            Ui.Button("How to play", () => OpenPage(Page.Help), 28);
            Ui.Button("Settings", () => OpenPage(Page.Settings), 28);
            GUILayout.EndHorizontal();
            Ui.EndBody();

            GUILayout.Space(10);
            Ui.Button("Quit", Application.Quit);
            GUILayout.Label($"Version {Application.version}", small);
            Hints(menuFriends || confirmErase ? "{select} choose   {back} close" : "{select} choose");
            Ui.EndPage();
        }

        /// <summary>What the controller's buttons do, at the bottom of a page.</summary>
        void Hints(string keys)
        {
            if (Controls.PadActive) Glyphs.Line(GUILayoutUtility.GetRect(200, 24), keys + (Ui.Scrolls ? "   {look} scroll" : ""), small);
        }

        void OpenPage(Page p)
        {
            pageUnder = page;
            page = p;
            size = Vector2Int.zero;
            Ui.Restart();
            if (p == Page.Settings) Ui.Want(TextSizeNames[TextSizeNow]); // so one press too many changes nothing
            if (p == Page.Voice) Ui.Want(VoiceNames[(int)GameSettings.VoiceMode]);
        }

        static int TextSizeNow
        {
            get
            {
                int at = 0;
                for (int i = 0; i < TextSizes.Length; i++) if (Mathf.Abs(TextSizes[i] - GameSettings.TextSize) < Mathf.Abs(TextSizes[at] - GameSettings.TextSize)) at = i;
                return at;
            }
        }

        /// <summary>Back to the button that opened it.</summary>
        void ClosePage()
        {
            Ui.Want(page == Page.Help ? "How to play" : page == Page.Voice ? "Voice chat" : "Settings");
            page = pageUnder;
            pageUnder = Page.None;
        }

        void DrawHelp()
        {
            Ui.BeginPage("help", 700, 420);
            GUILayout.Label("HOW TO PLAY", header);
            GUILayout.Space(6);
            Ui.BeginBody();
            GUILayout.Label(Controls.Words((Controls.PadActive ? PadHelp : "") + HelpText), wrap);
            Ui.EndBody();
            PageFooter();
        }

        void PageFooter()
        {
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            Hints("{select} choose   {back} back");
            GUILayout.FlexibleSpace();
            Ui.Button("Back", ClosePage, 28, 110);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            Ui.EndPage();
        }

        /// <summary>A clean save (well, a dirty one), the opening story, and off you go.</summary>
        void NewGame(System.Action then)
        {
            status = "";
            confirmErase = false;
            menuSave = new CrewSaveData();
            menuSave.Normalize();
            menuSave.seed = Random.Range(1, 90000);
            ShowMenuStation();
            intro.Play(() =>
            {
                CrewSave.Save(menuSave); // only now, so leaving during the story loses nothing
                then();
            });
        }

        void DrawFriends(NetworkManager nm)
        {
            GUILayout.Label($"Up to {CrewDoor.MaxCrew} janitors. The host's save is the one you play, and it remembers what everyone bought.", small);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Your name", GUILayout.Width(74));
            Ui.Field("Your name", nameField, 16, false, typed =>
            {
                nameField = GameSettings.Clean(typed);
                GameSettings.PlayerName = nameField;
                GameSettings.Save();
            });
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            Ui.Toggle("Let friends join over the internet", GameSettings.OpenToInternet, v => { GameSettings.OpenToInternet = v; GameSettings.Save(); });
            GUILayout.Label(GameSettings.OpenToInternet
                ? "While you host, the game asks your router to let your friends in. It closes the door again when you finish."
                : "Only people on your own network can join you.", small);
            Ui.Button("Host: let friends join my shift", () =>
            {
                if (menuSave.Started) StartHost(nm);
                else NewGame(() => StartHost(nm));
            }, 34);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Host's address", GUILayout.Width(100));
            Ui.Field("Host's address", address, 45, true, typed => address = typed);
            Ui.Button("Paste", () => { string s = (GUIUtility.systemCopyBuffer ?? "").Trim(); address = s.Length <= 45 ? s : s.Substring(0, 45); }, 0, 60);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Port", GUILayout.Width(100));
            Ui.Field("Port", port, 5, true, typed => port = typed, 60);
            GUILayout.FlexibleSpace();
            Ui.Button("Join", () => StartClient(nm), 0, 120);
            GUILayout.EndHorizontal();
        }

        static readonly string[] ButtonNameChoices = { "Automatic", "Xbox", "PlayStation", "Steam" };
        static readonly string[] TextSizeNames = { "Small", "Normal", "Large", "Largest" };
        static readonly float[] TextSizes = { 0.85f, 1f, 1.25f, 1.5f };
        static readonly string[] WindowNames = { "Fullscreen", "Window" };
        Vector2Int size; // the resolution being picked; zero = the one in use

        void DrawSettings()
        {
            Ui.BeginPage("settings", 700, 380);
            GUILayout.Label("SETTINGS", header);
            GUILayout.Space(6);
            Ui.BeginBody();
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(316));

            GUILayout.Label("Text and menu size", label);
            Ui.Pick(TextSizeNames, TextSizeNow, i => { GameSettings.TextSize = TextSizes[i]; GameSettings.Save(); }, 30);
            GUILayout.Label("Everything also grows and shrinks with the window by itself.", small);
            GUILayout.Space(8);

            GUILayout.Label("Screen", label);
            Ui.Pick(WindowNames, Screen.fullScreen ? 0 : 1, i => SetFullscreen(i == 0), 30);
            GUILayout.Space(4);
            var now = new Vector2Int(Screen.width, Screen.height);
            var shown = size == Vector2Int.zero ? now : size;
            GUILayout.Label(Screen.fullScreen ? "Resolution" : "Window size", small);
            Ui.Stepper($"{shown.x} x {shown.y}{(shown == ScreenSize ? "  (your screen)" : "")}", d => size = NextSize(shown, d), 30);
            GUI.enabled = shown != now;
            Ui.Button(Screen.fullScreen ? "Use this resolution" : "Use this size", () => Screen.SetResolution(shown.x, shown.y, Screen.fullScreenMode), 28);
            GUI.enabled = true;
            GUILayout.Space(8);

            GUILayout.Label("Picture quality", label);
            Ui.Pick(PictureQuality.Names, PictureQuality.Level, i => { GameSettings.Quality = i; GameSettings.Save(); }, 30);
            GUILayout.Label($"Lower runs faster. Your graphics card is the {SystemInfo.graphicsDeviceName}.", small);
            Ui.Toggle("Show the FPS counter", GameSettings.FpsCounter, v => { GameSettings.FpsCounter = v; GameSettings.Save(); });
            GUILayout.EndVertical();
            GUILayout.Space(22);

            GUILayout.BeginVertical();
            GUILayout.Label("Mouse", label);
            Ui.Slider($"Mouse speed: {GameSettings.Sensitivity:0.00}x", GameSettings.Sensitivity, 0.2f, 4f, 0.1f, v => { GameSettings.Sensitivity = v; GameSettings.Save(); }, small);
            Ui.Toggle("Invert mouse", GameSettings.InvertY, v => { GameSettings.InvertY = v; GameSettings.Save(); });
            GUILayout.Space(8);
            GUILayout.Label("Controller", label);
            Ui.Slider($"Stick speed: {GameSettings.StickSensitivity:0.00}x", GameSettings.StickSensitivity, 0.3f, 2.5f, 0.1f, v => { GameSettings.StickSensitivity = v; GameSettings.Save(); }, small);
            Ui.Toggle("Invert stick", GameSettings.InvertStick, v => { GameSettings.InvertStick = v; GameSettings.Save(); });
            Ui.Toggle("Vibration", GameSettings.Vibration, v =>
            {
                GameSettings.Vibration = v;
                GameSettings.Save();
                if (v) Controls.Thump(0.4f, 0.4f, 0.2f);
            });
            GUILayout.Space(4);
            int names = (int)GameSettings.ButtonNames;
            Ui.Button($"Button names: {ButtonNameChoices[names]}", () => { GameSettings.ButtonNames = (ButtonNames)((names + 1) % ButtonNameChoices.Length); GameSettings.Save(); }, 28);
            GUILayout.Space(8);

            GUILayout.Label("Sound", label);
            Ui.Slider($"Volume: {GameSettings.Volume * 100f:0}%", GameSettings.Volume, 0f, 1f, 0.05f, v => { GameSettings.Volume = v; GameSettings.Save(); }, small);
            GUILayout.Space(4);
            Ui.Button("Voice chat", () => OpenPage(Page.Voice), 28);
            GUILayout.Space(8);
            GUILayout.Label("Game", label);
            Ui.Toggle("Station events", GameSettings.StationEvents, v => { GameSettings.StationEvents = v; GameSettings.Save(); });
            GUILayout.Label("Power cuts, floating and meteors, from The Gravity Galleria on. In a crew, the host's choice counts.", small);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            Ui.EndBody();
            PageFooter();
        }

        // ---------- Screen ----------

        /// <summary>The size of the monitor the game is on.</summary>
        static Vector2Int ScreenSize
        {
            get
            {
                var d = Screen.mainWindowDisplayInfo;
                return d.width > 0 ? new Vector2Int(d.width, d.height) : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            }
        }

        static readonly Vector2Int[] CommonSizes =
        {
            new Vector2Int(1024, 576), new Vector2Int(1280, 720), new Vector2Int(1280, 800), new Vector2Int(1366, 768), new Vector2Int(1600, 900), new Vector2Int(1920, 1080),
            new Vector2Int(1920, 1200), new Vector2Int(2560, 1440), new Vector2Int(2560, 1600), new Vector2Int(3200, 1800), new Vector2Int(3840, 2160),
        };

        /// <summary>Fullscreen: sizes with the monitor's shape. Window: sizes that fit on it.</summary>
        static List<Vector2Int> Sizes()
        {
            var screen = ScreenSize;
            bool full = Screen.fullScreen;
            var all = new List<Vector2Int>(CommonSizes) { screen };
            if (full) foreach (var r in Screen.resolutions) all.Add(new Vector2Int(r.width, r.height));
            float shape = (float)screen.x / screen.y;
            var fit = new List<Vector2Int>();
            foreach (var s in all)
            {
                if (s.x < 1024 || s.y < 560 || fit.Contains(s)) continue;
                if (full ? s.x <= screen.x && s.y <= screen.y && Mathf.Abs((float)s.x / s.y - shape) < 0.03f : s.x < screen.x && s.y < screen.y - 60) fit.Add(s);
            }
            fit.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            return fit;
        }

        static Vector2Int NextSize(Vector2Int from, int step)
        {
            var all = Sizes();
            if (step > 0)
            {
                foreach (var s in all) if (s.x * s.y > from.x * from.y) return s;
            }
            else
                for (int i = all.Count - 1; i >= 0; i--) if (all[i].x * all[i].y < from.x * from.y) return all[i];
            return from;
        }

        void SetFullscreen(bool full)
        {
            if (full == Screen.fullScreen) return;
            size = Vector2Int.zero;
            var to = ScreenSize;
            if (full) { Screen.SetResolution(to.x, to.y, FullScreenMode.FullScreenWindow); return; }
            var window = new Vector2Int(1280, 720);
            foreach (var s in CommonSizes) if (s.x * 9 == s.y * 16 && s.x <= to.x * 0.85f && s.y <= to.y * 0.85f) window = s;
            Screen.SetResolution(window.x, window.y, FullScreenMode.Windowed);
        }

        void StartSolo(NetworkManager nm)
        {
            ResetHud();
            Solo = true;
            CrewDoor.Prepare(nm);
            // A private session: listens only on this PC, on whatever port is free.
            ushort free;
            using (var probe = new System.Net.Sockets.UdpClient(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0)))
                free = (ushort)((System.Net.IPEndPoint)probe.Client.LocalEndPoint).Port;
            nm.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", free, "127.0.0.1");
            status = nm.StartHost() ? "" : "Couldn't start the shift. Please try again.";
        }

        /// <summary>Test hooks (AutoTest): press the big button, or play the story.</summary>
        public void DevSolo(bool withIntro)
        {
            menuSave = CrewSave.Load(); // the test picks its save file after the menu has loaded
            if (withIntro) NewGame(() => StartSolo(NetworkManager.Singleton));
            else StartSolo(NetworkManager.Singleton);
        }

        void StartHost(NetworkManager nm)
        {
            if (!TryGetPort(out ushort p)) return;
            ResetHud();
            Solo = false;
            CrewDoor.Prepare(nm);
            var transport = nm.GetComponent<UnityTransport>();
            transport.SetConnectionData("127.0.0.1", p, "0.0.0.0"); // listen on all network cards
            VoiceChat.NewCrew();
            voiceHinted = false;
            bool on = nm.StartHost();
            status = on ? "" : "Couldn't start hosting (is the port already in use?)";
            if (on && GameSettings.OpenToInternet) PortOpener.Open(p);
        }

        void StartClient(NetworkManager nm)
        {
            // The host's game hands out "address:port", but the port can be typed separately too.
            var bits = address.Trim().Split(':');
            if (bits.Length == 2) port = bits[1].Trim();
            if (!TryGetPort(out ushort p)) return;
            if (bits.Length > 2 || !System.Net.IPAddress.TryParse(bits[0].Trim(), out var ip))
            {
                status = "That address doesn't look right. It should look like 203.0.113.5:7777.";
                return;
            }
            ResetHud();
            Solo = false;
            CrewDoor.Prepare(nm);
            var transport = nm.GetComponent<UnityTransport>();
            transport.SetConnectionData(ip.ToString(), p);
            VoiceChat.NewCrew();
            voiceHinted = false;
            status = nm.StartClient() ? "Connecting..." : "Couldn't start connecting. Check the address.";
        }

        void BackToMenu()
        {
            var nm = NetworkManager.Singleton;
            if (nm != null && (nm.IsClient || nm.IsServer)) nm.Shutdown();
            PortOpener.Close();
            panel = Panel.None;
            ResetHud();
            menuSave = CrewSave.Load();
            ShowMenuStation();
            MenuCamera.Show(true);
        }

        void ResetHud()
        {
            popups.Clear();
            toasts.Clear();
            banners.Clear();
            shownProgress = 0f;
            bankKnown = false;
            doneTime = -1f;
            arrivalTime = -10f;
        }

        bool TryGetPort(out ushort p)
        {
            if (ushort.TryParse(port, out p) && p > 0) return true;
            status = "Port must be a number like 7777.";
            return false;
        }

        void DrawHud(NetworkManager nm)
        {
            var me = JanitorPlayer.Local;
            var crew = CrewState.Instance;
            var oldColor = GUI.color;

            if (me == null || crew == null)
            {
                GUI.Label(new Rect(0, Ui.H / 2f - 20, Ui.W, 40),
                    Solo ? "Clocking in..." : nm.IsServer ? "Starting..." : "Connecting to the crew...", title);
                Ui.Button(new Rect(Ui.W / 2f - 70, Ui.H / 2f + 30, 140, 30), "Cancel", () =>
                {
                    status = "";
                    BackToMenu();
                });
                return;
            }

            Camera cam = me.playerCamera;

            bool clear = panel == Panel.None; // nothing floats about behind a panel you're reading
            if (clear) foreach (var p in players) if (p != null && p != me) DrawNameTag(cam, p);
            GUI.color = oldColor;

            // Crosshair + what you're aiming at
            // (once it's clean the name goes away again, so it doesn't sit on top of a sign you want to read)
            var aim = me.AimSurface != null ? me.AimSurface : me.FarSurface;
            if (aim != aimed || (aim != null && !aim.IsComplete)) { aimed = aim; aimedTime = Time.time; }
            GUI.color = me.AimSurface == null ? Color.white : aim.IsComplete ? Green : Amber;
            GUI.Label(new Rect(Ui.W / 2f - 10, Ui.H / 2f - 14, 20, 28), "+", big);
            if (aim != null && clear && Time.time - aimedTime < 1.2f && !(aim.IsComplete && me.Target != null))
            {
                string pct = aim.IsComplete ? "CLEAN" : me.AimSurface == null ? "is out of reach" : Percent(aim.Clean01);
                string readout = $"{aim.DisplayName}{(me.AimSurface == null ? " " : "  ")}{pct}";
                float w = center.CalcSize(new GUIContent(readout)).x + 24f;
                Backing(new Rect(Ui.W / 2f - w / 2f, Ui.H / 2f + 16, w, 22), 1f);
                GUI.Label(new Rect(Ui.W / 2f - w / 2f, Ui.H / 2f + 16, w, 22), readout, center);
            }
            GUI.color = oldColor;

            // The boxes in the top left step aside for a panel that would cover them
            float panelWidth = panel == Panel.None ? 0f : panel == Panel.Pause && page == Page.None ? 340f : 700f;
            if (panel == Panel.Emotes) panelWidth = 300f;
            if (panelWidth == 0f || Ui.W / 2f - panelWidth / 2f > StatusRight) DrawStatus(nm, crew);

            if (!Solo && clear) DrawVoices();
            GUI.color = oldColor;

            // Toasts (top centre): as many as fit above the cards, on a dark plate so they show up on a white wall
            var slot = CardAt(0f, 620, 0f, "");
            float under = clear ? DrawEvent(crew) : 0f;
            int fit = Mathf.Clamp(Mathf.FloorToInt((Ui.H * 0.2f - 30f - under) / 25f), under > 0f ? 1 : 2, 5), first = Mathf.Max(0, toasts.Count - fit);
            for (int i = first; clear && i < toasts.Count; i++)
            {
                float a = Mathf.Clamp01(4f - (Time.time - toasts[i].born));
                var c = toasts[i].color;
                float tw = Mathf.Min(slot.width, center.CalcSize(new GUIContent(toasts[i].text)).x + 24f);
                var at = new Rect(slot.center.x - tw / 2f, 12 + under + (i - first) * 25, tw, 23);
                Backing(at, a);
                GUI.color = new Color(c.r, c.g, c.b, a);
                GUI.Label(at, toasts[i].text, center);
            }
            GUI.color = oldColor;

            // Floating "+credits" over finished surfaces
            foreach (var p in popups)
            {
                if (!clear) break;
                float age = Time.time - p.born;
                Vector3 sp = cam.WorldToScreenPoint(p.world + Vector3.up * (0.4f + age * 0.8f)) / Ui.Scale;
                if (sp.z <= 0f) continue;
                GUI.color = new Color(p.color.r, p.color.g, p.color.b, Mathf.Clamp01(1.8f - age));
                popup.fontSize = 22 + Mathf.RoundToInt(Mathf.Max(0f, 0.3f - age) * 30f);
                GUI.Label(new Rect(sp.x - 100, Ui.H - sp.y - 15, 200, 30), p.text, popup);
            }
            GUI.color = oldColor;

            // Which buttons do what (bottom left)
            float kw = 0f;
            if (!Staged) // the trailer does without
            {
                string keys = "";
                for (int brief = 0; brief < 3 && (brief == 0 || kw > Ui.W - 36f); brief++) kw = Glyphs.Line(default, keys = KeyLine(brief), small, false);
                Backing(new Rect(6, Ui.H - 30, kw + 18, 24), 0.8f);
                Glyphs.Line(new Rect(14, Ui.H - (Controls.PadActive ? 29 : 27), kw + 10, 22), keys, small);
            }
            float foot = Ui.H - (kw + 24f > Ui.W / 2f - 104f ? 24f : 0f); // the gauges move up if that line reaches them

            // Jetpack fuel
            GUI.Label(new Rect(Ui.W / 2f - 100, foot - 58, 200, 20), "JETPACK", center);
            Color fuelColor = me.Fuel01 < 0.25f ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.6f, 0.2f);
            DrawBar(new Rect(Ui.W / 2f - 100, foot - 38, 200, 12), me.Fuel01, fuelColor);
            if (clear) DrawGuns(me);

            // What the use button does here
            var target = me.Target;
            if (target != null && panel == Panel.None)
            {
                string text = target.Prompt(crew, out bool usable);
                if (usable) text = "{use}  " + text;
                float tw = Glyphs.Line(default, text, briefStyle, false) + 36f;
                var at = new Rect(Ui.W / 2f - tw / 2f, Ui.H / 2f + 46, tw, 30);
                Backing(at, 1f);
                briefStyle.normal.textColor = usable ? Amber : new Color(1f, 1f, 1f, 0.75f);
                Glyphs.Line(new Rect(at.x + 18, at.y + (Controls.PadActive ? 3 : 5), at.width, 24), text, briefStyle);
                briefStyle.normal.textColor = Color.white;
            }

            // Arrival card, or the latest good news
            float sinceStart = Time.time - arrivalTime;
            if (RoomForBanner) DrawBanner();
            if (sinceStart < 9f && doneTime < 0f && panel == Panel.None)
            {
                float a = Mathf.Clamp01(sinceStart * 3f) * Mathf.Clamp01(9f - sinceStart);
                arrivalText ??= !crew.PowerOn ? CleaningJob.Def.brief : CleaningJob.IsComplete ? "Welcome back. Everything here is still spotless." : "Welcome back. The power is still on, and some of the dirt is still here.";
                var r = CardAt(Ui.H * 0.2f, 640, 88, arrivalText);
                Backing(r, a);
                GUI.color = new Color(1f, 1f, 1f, a);
                Heading(new Rect(r.x, r.y + 8, r.width, 44), CleaningJob.Def.name.ToUpperInvariant(), 30);
                GUI.Label(new Rect(r.x + 10, r.y + 54, r.width - 20, r.height - 86), arrivalText, briefStyle);
                if (missions.Count > 0)
                {
                    int m = Missions.Current(missions);
                    GUI.color = new Color(Amber.r, Amber.g, Amber.b, a);
                    GUI.Label(new Rect(r.x, r.yMax - 30, r.width, 24), $"MISSION {m + 1}: {missions[m].name.ToUpperInvariant()}", center);
                }
                GUI.color = oldColor;
            }

            if (doneTime >= 0f && Time.time - doneTime < 14f && panel == Panel.None)
            {
                float t = Time.time - doneTime;
                var r = CardAt(Ui.H * 0.2f - 8f, 680, 66, CleaningJob.Def.outro);
                Backing(r, 1f);
                GUI.color = Color.Lerp(Color.white, Green, 0.5f + 0.5f * Mathf.Sin(t * 3f));
                Heading(new Rect(r.x, r.y + 6, r.width, 56), $"STATION SPOTLESS!  +{CleaningJob.Def.bonus} bonus", 30 + Mathf.RoundToInt(Mathf.Max(0f, 1f - t * 2f) * 24f + Mathf.Sin(t * 4f) * 2f));
                GUI.color = oldColor;
                GUI.Label(new Rect(r.x + 10, r.y + 62, r.width - 20, r.height - 66), CleaningJob.Def.outro, briefStyle);
            }
        }

        /// <summary>What's going on with the station, on a plate at the top. Returns how much room it took.</summary>
        float DrawEvent(CrewState crew)
        {
            if (crew.Event == Happening.None) return 0f;
            var old = GUI.color;
            bool warning = crew.EventPhase == CrewState.Phase.Warning, gift = crew.Event == Happening.Surge;
            var colour = gift ? Cyan : warning ? Amber : new Color(1f, 0.64f, 0.52f);
            string text = Controls.Words(crew.EventText), name = (warning && !gift ? "WARNING: " : "") + crew.EventName.ToUpperInvariant();
            var slot = CardAt(0f, 620, 0f, "");
            float w = Mathf.Min(slot.width, Mathf.Max(300f, briefStyle.CalcSize(new GUIContent(text)).x + 36f)), th = briefStyle.CalcHeight(new GUIContent(text), w - 24f);
            var r = new Rect(slot.center.x - w / 2f, 10, w, th + 38f);
            Backing(r, 1f);
            float beat = warning ? 0.65f + 0.35f * Mathf.Sin(Time.time * 9f) : 1f;
            GUI.color = new Color(colour.r, colour.g, colour.b, beat);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * crew.EventLeft, 4), Texture2D.whiteTexture);
            GUI.Label(new Rect(r.x, r.y + 7, r.width, 22), name, center);
            GUI.color = old;
            GUI.Label(new Rect(r.x + 12, r.y + 29, r.width - 24, th), text, briefStyle);
            return r.height + 6f;
        }

        /// <summary>
        /// A name floating over a crewmate's head, with their suit's colour underneath. Bigger when they're close,
        /// and fainter behind a wall, so you can still find each other.
        /// </summary>
        void DrawNameTag(Camera cam, JanitorPlayer p)
        {
            Vector3 at = p.HeadTop + Vector3.up * 0.1f, sp = cam.WorldToScreenPoint(at);
            if (sp.z <= 0.1f) return;
            float x = sp.x / Ui.Scale, y = Ui.H - sp.y / Ui.Scale;
            bool hidden = Physics.Linecast(cam.transform.position, at, 1, QueryTriggerInteraction.Ignore);
            float a = hidden ? 0.45f : 1f;
            int before = center.fontSize;
            center.fontSize = Mathf.RoundToInt(Mathf.Lerp(20f, 12f, (sp.z - 2f) / 14f));
            center.fontStyle = FontStyle.Bold;
            string name = p.Muted ? p.PlayerName + " (muted)" : p.PlayerName;
            var size = center.CalcSize(new GUIContent(name));
            float bars = p.Talking ? size.y + 4f : 0f; // speaking: a moving sound mark in front of the name
            var r = new Rect(x - (size.x + bars) / 2f - 9f, y - size.y - 6f, size.x + bars + 18f, size.y + 4f);
            Backing(r, a);
            GUI.color = new Color(p.Tint.r, p.Tint.g, p.Tint.b, a);
            GUI.DrawTexture(new Rect(r.x + 5f, r.yMax - 3f, r.width - 10f, 3f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(r.x + bars, r.y - 1f, r.width - bars, r.height), name, center);
            if (p.Talking) Bars(new Rect(r.x + 8f, r.y + 3f, size.y - 2f, r.height - 8f), p.VoiceLevel, a);
            center.fontSize = before;
            center.fontStyle = FontStyle.Normal;
        }

        static bool PushToTalk => !Solo && GameSettings.VoiceMode == VoiceMode.HoldToTalk;

        /// <summary>What a gun does when you pull the trigger, in one word.</summary>
        static string Verb(FireMode m) => m switch
        {
            FireMode.Sweep => "sweep", FireMode.Pinpoint => "jet", FireMode.Balloon => "balloon", FireMode.Bubble => "bubble", FireMode.Barrage => "barrage", _ => "spray",
        };

        /// <summary>brief: 0 says everything, 2 only what you can't do without.</summary>
        static string KeyLine(int brief)
        {
            var kit = CrewState.MyKit;
            int held = JanitorPlayer.Local != null ? JanitorPlayer.Local.Held : -1, guns = 0;
            for (int g = 0; g < Armory.Guns.Length; g++) if (kit.Owns(g)) guns++;
            bool pad = Controls.PadActive;
            var line = new System.Text.StringBuilder();
            void Say(string key, string mouse, string what) => line.Append(line.Length == 0 ? "" : pad ? "   " : " | ").Append(pad ? key : mouse).Append(' ').Append(what);
            if (!pad) Say("", "WASD", "move");
            if (held >= 0) Say("{spray}", "Left click", Verb(Armory.Guns[held].mode));
            if (held >= 0 && kit.HasAlt(held)) Say("{foam}", "Right click", Verb(Armory.Guns[held].alt));
            if (guns > 1) Say("{next}", "Wheel", "change gun");
            Say("{use}", "E", "use");
            Say("{dirt}", "Q", "show dirt");
            Say("{notebook}", "Tab", "notebook");
            Say("{jump}", "Space", brief == 0 ? "jump, hold in the air to fly" : "jump");
            if (brief < 2) Say("{emote}", "G", "emotes");
            if (PushToTalk) Say("{talk}", "V", "talk");
            Say("{menu}", "Esc", "menu");
            return line.ToString();
        }

        /// <summary>Bottom right: the guns you carry, with the one in your hands lit up, and how far the slow ones have loaded.</summary>
        void DrawGuns(JanitorPlayer me)
        {
            var kit = me.Kit;
            var old = GUI.color;
            float y = Ui.H - 60f, w = 186f, x = Ui.W - w - 12f;
            for (int g = Armory.Guns.Length - 1; g >= 0; g--)
            {
                if (!kit.Owns(g)) continue;
                bool held = me.Held == g;
                var r = new Rect(x, y, w, 24f);
                Backing(r, held ? 1f : 0.55f);
                GUI.color = held ? Cyan : new Color(1f, 1f, 1f, 0.6f);
                if (held) GUI.DrawTexture(new Rect(r.x, r.y, 4f, r.height), Texture2D.whiteTexture);
                GUI.Label(new Rect(r.x + 12f, r.y + 2f, w - 14f, 20f), Controls.PadActive ? Armory.Guns[g].name : $"{g + 1}  {Armory.Guns[g].name}", small);
                float k = me.Loaded01(g);
                if (k < 1f)
                {
                    GUI.color = new Color(Amber.r, Amber.g, Amber.b, held ? 1f : 0.6f);
                    GUI.DrawTexture(new Rect(r.x, r.yMax - 3f, w * k, 3f), Texture2D.whiteTexture);
                }
                y -= 27f;
            }
            GUI.color = old;
        }

        /// <summary>Top left: money, how clean it all is, and what to do next.</summary>
        void DrawStatus(NetworkManager nm, CrewState crew)
        {
            var old = GUI.color;
            string roleLine = Solo ? "" : $"{(nm.IsHost ? "Hosting" : "Connected")}, crew of {players.Count}";
            float h = 150 + (Solo ? 0 : 18);
            GUI.Box(new Rect(12, 12, 340, h), GUIContent.none);
            GUI.Label(new Rect(24, 17, 320, 22), CleaningJob.Def.name, label);
            DrawBar(new Rect(24, 42, 316, 18), shownProgress, Cyan);
            Shadowed(new Rect(24, 41, 316, 20), $"Station {(CleaningJob.IsComplete ? "100%" : Percent(Mathf.Min(shownProgress, 0.9999f), 1))} clean", center);
            DrawBar(new Rect(24, 64, 316, 18), roomProgress, new Color(1f, 0.62f, 0.25f));
            Shadowed(new Rect(24, 63, 316, 20), $"{room} {(roomLeft.Count == 0 ? "100%" : Percent(Mathf.Min(roomProgress, 0.9999f), 1))}", center);

            big.fontSize = 20 + Mathf.RoundToInt(bankPop * 6f);
            GUI.color = Color.Lerp(Color.white, Green, bankPop);
            GUI.Label(new Rect(24, 90, 320, 32), $"{(Solo ? "Bank" : "Crew bank")}: {Mathf.FloorToInt(shownBank):N0} cr", big);
            big.fontSize = 20;
            GUI.color = old;
            int trash = JanitorPlayer.Local != null ? JanitorPlayer.Local.Trash : 0;
            if (trash > 0)
            {
                GUI.color = Amber;
                string bag = $"Trash: {trash}";
                float bw = label.CalcSize(new GUIContent(bag)).x;
                GUI.Label(new Rect(340 - bw, 94, bw + 4f, 24), bag, label);
                GUI.color = old;
            }
            float into = crew.Rank >= Armory.TopRank ? 1f : crew.Career % Armory.PermillePerRank / (float)Armory.PermillePerRank;
            GUI.Label(new Rect(24, 118, 316, 20), $"Cleaning rank {crew.Rank}: {Armory.RankName(crew.Rank)}", small);
            DrawBar(new Rect(24, 139, 316, 5), into, Cyan);
            if (!Solo) GUI.Label(new Rect(24, 146, 320, 21), roleLine, small);

            float y = 12 + h + 6;
            if (missions.Count > 0)
            {
                int at = Missions.Current(missions);
                var m = missions[at];
                float mh = 52 + m.steps.Count * 20 + 24;
                GUI.Box(new Rect(12, y, 340, mh), GUIContent.none);
                GUI.color = Amber;
                GUI.Label(new Rect(24, y + 6, 316, 18), $"MISSION {at + 1} OF {missions.Count}", small);
                GUI.color = old;
                GUI.Label(new Rect(24, y + 21, 316, 24), m.name, label);
                for (int i = 0; i < m.steps.Count; i++)
                {
                    GUI.color = m.steps[i].done ? Green : Color.white;
                    GUI.Label(new Rect(24, y + 46 + i * 20, 316, 20), (m.steps[i].done ? "[x] " : "[  ] ") + m.steps[i].text, small);
                }
                var def = CleaningJob.Def;
                int here = SecretIn(def, room);
                bool got = here >= 0 && Finds.Found(crew.FindsHere, crew.Station, here);
                GUI.color = got || here < 0 ? Dim : Amber;
                GUI.Label(new Rect(24, y + mh - 24, 316, 20), $"Secrets: {Finds.Count(crew.FindsHere, crew.Station)} of {def.secrets.Length}." + (here < 0 ? "" : got ? "  You found the one in this room." : "  There is one in this room."), small);
                GUI.color = old;
                y += mh + 6;
            }

            // Help find the last few dirty things in this room
            roomLeft.RemoveAll(s => s == null || s.IsComplete);
            if (roomLeft.Count > 0 && roomLeft.Count <= 5)
            {
                GUI.Box(new Rect(12, y, 340, 28 + roomLeft.Count * 18), GUIContent.none);
                GUI.color = Amber;
                GUI.Label(new Rect(24, y + 5, 320, 20), Controls.Words("Still dirty in here (hold {dirt} to see it):"), small);
                for (int i = 0; i < roomLeft.Count; i++)
                    GUI.Label(new Rect(34, y + 22 + i * 18, 310, 21), $"{roomLeft[i].DisplayName}  {Percent(roomLeft[i].Clean01)} clean", small);
                GUI.color = old;
            }
        }

        DirtMaskSurface aimed;
        float aimedTime;

        /// <summary>Rounded down, so nothing says 100% while there is still a speck on it.</summary>
        static string Percent(float t, int digits = 0)
        {
            float k = digits == 0 ? 100f : 1000f;
            return (Mathf.Floor(Mathf.Clamp01(t) * k) / k * 100f).ToString(digits == 0 ? "0" : "0.0") + "%";
        }

        static void Shadowed(Rect r, string text, GUIStyle style)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            for (int i = 0; i < 4; i++) GUI.Label(new Rect(r.x + (i % 2 * 2 - 1), r.y + (i / 2 * 2 - 1), r.width, r.height), text, style);
            GUI.color = old;
            GUI.Label(r, text, style);
        }

        static int SecretIn(StationDef def, string roomName)
        {
            for (int i = 0; i < def.secrets.Length; i++) if (def.secrets[i].room == roomName) return i;
            return -1;
        }

        /// <summary>Tab: every mission here, a hint for each secret, and what the crew has for good.</summary>
        void DrawNotebook()
        {
            var crew = CrewState.Instance;
            if (crew == null || crew.Station < 0) return;
            var def = CrewData.Stations[crew.Station];
            BeginPanel("NOTEBOOK: " + def.name.ToUpperInvariant(), crew, 660);
            int now = Missions.Current(missions);
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(268));
            GUILayout.Label("Missions", label);
            for (int i = 0; i < missions.Count; i++)
            {
                var m = missions[i];
                GUI.color = m.done ? Green : i == now ? Color.white : Dim;
                GUILayout.Label($"{(m.done ? "[x]" : "[  ]")} {i + 1}. {m.name}{(m.reward > 0 && !m.done ? $"  (+{m.reward} cr)" : "")}", small);
                if (i != now || m.done) continue;
                foreach (var s in m.steps)
                {
                    GUI.color = s.done ? Green : Amber;
                    GUILayout.Label((s.done ? "      done: " : "      ") + s.text, small);
                }
            }
            GUI.color = Color.white;
            GUILayout.Space(10);
            GUILayout.Label("Yours for good", label);
            bool any = false;
            for (int s = 0; s < CrewData.Stations.Length; s++)
            {
                var st = CrewData.Stations[s];
                for (int i = 0; i < st.gear.Length; i++) if (!Locker.IsPersonal(st.gear[i].gear) && Finds.HasGear(crew.FindsOf(s), i)) Owned(st.gear[i].name, "", ref any);
                for (int i = 0; i < st.secrets.Length; i++)
                    if (st.secrets[i].kind == SecretKind.SuitUpgrade && Finds.Found(crew.FindsOf(s), s, i))
                        Owned(st.secrets[i].name, st.secrets[i].found.Substring(st.secrets[i].found.IndexOf(':') + 2), ref any);
                if (Finds.FoundAll(crew.FindsOf(s), s)) Owned(st.buff.name, st.buff.blurb, ref any);
            }
            var kit = CrewState.MyKit;
            for (int t = 0; t < Armory.Tabs; t++)
            {
                int levels = 0;
                for (int i = 0; i < Armory.PartsOf(t).Length; i++) levels += kit.Level(t, i);
                bool gun = t < Armory.Guns.Length;
                if (gun ? !kit.Owns(t) : levels == 0) continue;
                string with = gun && kit.HasAlt(t) ? Armory.Guns[t].altName : "";
                if (levels > 0) with += (with == "" ? "" : " and ") + (levels == 1 ? "1 upgrade" : $"{levels} upgrades");
                Owned(Armory.TabName(t), with, ref any);
            }
            if (kit.Nozzle) Owned("Twin Nozzle", "all your guns spray 15% wider", ref any);
            if (!any) GUILayout.Label("Nothing yet, apart from a very old spacesuit.", small);
            GUILayout.EndVertical();
            GUILayout.Space(14);

            GUILayout.BeginVertical();
            GUILayout.Label($"Secrets: {Finds.Count(crew.FindsHere, crew.Station)} of {def.secrets.Length}, one in every room", label);
            for (int i = 0; i < def.secrets.Length; i++)
            {
                var s = def.secrets[i];
                bool found = Finds.Found(crew.FindsHere, crew.Station, i);
                GUI.color = found ? Green : Amber;
                int got = CrewState.BitCount(Finds.Steps(crew.FindsHere, i));
                GUILayout.Label(found ? $"[x] {s.room}: {s.name}" : $"[  ] {s.room}{(got > 0 ? $"  ({got} of {s.steps})" : "")}", small);
                GUI.color = Color.white;
                GUILayout.Label("      " + (found ? s.found : s.hint), small);
            }
            GUILayout.Space(6);
            GUI.color = Finds.FoundAll(crew.FindsHere, crew.Station) ? Green : Color.white;
            GUILayout.Label($"Find them all and you get {def.buff.name}. {def.buff.blurb}", small);
            GUI.color = Color.white;
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            EndPanel(Controls.Words("Press {notebook} to open and close this."));
        }

        void Owned(string name, string what, ref bool any)
        {
            any = true;
            GUI.color = Cyan;
            GUILayout.Label(what == "" ? name : name + ":", small);
            GUI.color = Color.white;
            if (what != "") GUILayout.Label("      " + Capital(what), small);
        }

        void BeginPanel(string name, CrewState crew, float guess, bool body = true)
        {
            MouseOverMenu = true;
            Ui.BeginPage(name, 700, guess);
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, header);
            GUILayout.FlexibleSpace();
            GUI.color = Green;
            GUILayout.Label($"Bank: {crew.Bank:N0} cr", header);
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            if (body) Ui.BeginBody();
        }

        void EndPanel(string note)
        {
            Ui.EndBody();
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (Ui.Scrolls && Controls.PadActive) note = "{look} scroll   " + note;
            Glyphs.Line(GUILayoutUtility.GetRect(200, 26), note, small);
            GUILayout.FlexibleSpace();
            Ui.Button($"Close ({(Controls.PadActive ? Controls.Name(Act.Back) : "E")})", () => SetPanel(Panel.None), 26, 110);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
            Ui.EndPage();
        }

        // ---------- The upgrade terminal ----------

        int shopTab;

        /// <summary>The tabs of a shop, between the two shoulder buttons that flip through them.</summary>
        void Tabs(string[] names, int at, System.Action<int> set, float height)
        {
            if (!Controls.PadActive) { Ui.Pick(names, at, set, height); return; }
            GUILayout.BeginHorizontal();
            Glyphs.Line(GUILayoutUtility.GetRect(34f, height, GUILayout.Width(34f)), "{tableft}", small);
            Ui.Pick(names, at, set, height);
            GUILayout.Space(4f);
            Glyphs.Line(GUILayoutUtility.GetRect(34f, height, GUILayout.Width(34f)), "{tabright}", small);
            GUILayout.EndHorizontal();
        }

        void FlipTabs()
        {
            int step = Controls.Down(Act.TabRight) ? 1 : Controls.Down(Act.TabLeft) ? -1 : 0;
            if (step == 0) return;
            if (panel == Panel.Shop)
            {
                shopTab = (shopTab + step + Armory.Tabs) % Armory.Tabs;
                Ui.Want(Armory.TabName(shopTab));
            }
            else if (panel == Panel.Monster)
            {
                (shelf, trying) = ((Wardrobe.Shelf)(((int)shelf + step + ShelfNames.Length) % ShelfNames.Length), -1);
                Ui.Want(ShelfNames[(int)shelf]);
            }
        }

        void DrawShop()
        {
            var crew = CrewState.Instance;
            var me = JanitorPlayer.Local;
            if (crew == null || crew.Station < 0 || me == null) return;
            var kit = me.Kit;
            BeginPanel("UPGRADE TERMINAL", crew, 560, false);

            // The rank, and how far it is to the next one
            bool top = crew.Rank >= Armory.TopRank;
            int into = crew.Career % Armory.PermillePerRank;
            GUILayout.Label($"Cleaning rank {crew.Rank}: {Armory.RankName(crew.Rank)}" + (top ? "" : $"  (clean {(Armory.PermillePerRank - into) / 10f:0.#}% more for rank {crew.Rank + 1})"), small);
            DrawBar(GUILayoutUtility.GetRect(200, 8), top ? 1f : into / (float)Armory.PermillePerRank, Cyan);
            GUILayout.Space(8);
            var tabs = new string[Armory.Tabs];
            for (int i = 0; i < tabs.Length; i++) tabs[i] = Armory.TabName(i);
            Tabs(tabs, shopTab, i => shopTab = i, 32);
            GUILayout.Space(6);

            Ui.BeginBody();
            int tab = shopTab;
            bool gun = tab < Armory.Guns.Length, owned = !gun || kit.Owns(tab);
            if (gun)
            {
                var g = Armory.Guns[tab];
                Row(crew, kit, Counter.Gun(tab), $"<b>{g.name}</b>", owned || g.price > 0 ? g.blurb : $"{g.blurb} {g.found}");
                Row(crew, kit, Counter.Alt(tab), $"<b>{g.altName}</b>  <color=#8fd8ff>alternative fire</color>", Controls.Words(kit.HasAlt(tab) ? $"Hold {{foam}} to use it. {g.altBlurb}" : g.altBlurb));
            }
            if (owned)
                for (int i = 0; i < Armory.PartsOf(tab).Length; i++)
                {
                    var p = Armory.PartsOf(tab)[i];
                    int level = kit.Level(tab, i);
                    Row(crew, kit, Counter.Part(tab, i), $"<b>{p.name}</b>  <color=#8fd8ff>[{new string('#', level)}{new string('-', p.levels - level)}]</color>", $"Each level: {p.effect}.");
                }
            else
            {
                var names = System.Array.ConvertAll(Armory.PartsOf(tab), p => p.name);
                GUILayout.Label($"This gun has {names.Length} upgrades of its own: {string.Join(", ", names)}.", small);
            }

            int free = crew.FreeToSpend;
            string note = Solo ? "Upgrades come with you to every station." : "The money is shared, but an upgrade is only for the janitor who buys it.";
            if (free < crew.Bank) note = $"You can spend {free:N0} cr for now. The rest is kept safe for ship repairs until you have cleaned more.";
            EndPanel(note);
        }

        /// <summary>One thing for sale, with a button that says why not if it isn't.</summary>
        void Row(CrewState crew, in Locker kit, int item, string name, string blurb)
        {
            var no = crew.CanBuy(item, kit, out _, out int price, out int rank);
            GUILayout.BeginHorizontal(row, GUILayout.MinHeight(50));
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label(name, rich);
            GUILayout.Label(blurb, small);
            GUILayout.EndVertical();
            string text = no switch
            {
                Counter.No.Full => item >= 100 ? "Yours" : "Full",
                Counter.No.NoGun => item >= 100 && item < 200 ? "Not for sale" : "Needs the gun",
                Counter.No.NoAlt => $"Needs {Armory.Guns[item / Armory.Slots].altName}",
                Counter.No.Rank => $"Needs rank {rank}",
                Counter.No.Ship => $"{price:N0} cr (kept for the ship)",
                _ => $"Buy  {price:N0} cr",
            };
            GUI.enabled = no == Counter.No.None;
            Ui.Button(text, () => crew.RequestBuy(item), 38, 178);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        // ---------- The box monster ----------

        static readonly string[] ShelfNames = { "Costumes", "Characters", "Emotes" };
        Wardrobe.Shelf shelf;
        Mannequin mirror;
        int trying = -1;    // the row under the pointer or the highlight

        void DrawMonster()
        {
            var crew = CrewState.Instance;
            var me = JanitorPlayer.Local;
            if (crew == null || crew.Station < 0 || me == null) return;
            var monster = CrewData.Stations[crew.Station].monster;
            MouseOverMenu = true;
            const float Glass = 206f, Gap = 8f;
            float width = Mathf.Min(560f, Ui.W - Glass - Gap - 24f), left = (Ui.W - Glass - Gap - width) / 2f;

            // The mirror
            var glass = new Rect(left, Ui.H / 2f - 175f, Glass, 350f);
            GUI.Box(glass, GUIContent.none);
            if (mirror != null && Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(glass.x + 6f, glass.y + 6f, glass.width - 12f, 314f), mirror.Picture, ScaleMode.ScaleAndCrop);
            GUI.Label(new Rect(glass.x, glass.yMax - 27f, glass.width, 22f), trying >= 0 ? Wardrobe.Name(shelf, trying) : Cast.Names[me.Look], center);

            Ui.BeginPage("monster", width, 560, left + Glass + Gap);
            GUILayout.BeginHorizontal();
            GUILayout.Label(monster.name.ToUpperInvariant(), header);
            GUILayout.FlexibleSpace();
            GUI.color = Amber;
            GUILayout.Label($"Your trash: {me.Trash}", header);
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
            GUILayout.Label(monster.hello, small);
            GUILayout.Space(4);
            Tabs(ShelfNames, (int)shelf, i => { shelf = (Wardrobe.Shelf)i; trying = -1; }, 30);
            GUILayout.Space(4);
            Ui.BeginBody();
            int over = -1;
            for (int i = 0; i < Wardrobe.Count(shelf); i++)
            {
                int which = i, price = Wardrobe.Price(shelf, i);
                bool mine = Wardrobe.Owns(shelf, i);
                GUILayout.BeginHorizontal(row, GUILayout.MinHeight(44));
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUILayout.Label($"<b>{Wardrobe.Name(shelf, i)}</b>", rich);
                string blurb = shelf == Wardrobe.Shelf.Costume ? Wardrobe.Costumes[i].blurb : shelf == Wardrobe.Shelf.Character ? Cast.Blurb(i) : "";
                if (blurb != "") GUILayout.Label(blurb, small);
                GUILayout.EndVertical();
                bool on = shelf == Wardrobe.Shelf.Costume ? me.Costume == i : shelf == Wardrobe.Shelf.Character && me.Look == i;
                var twin = shelf == Wardrobe.Shelf.Character ? players.Find(p => p != null && p != me && p.Look == which) : null;
                GUI.enabled = !on && (twin == null || !mine);
                Ui.Button(on ? "Wearing it" : !mine ? $"{price} trash" : twin != null ? $"Taken by {twin.PlayerName}" : shelf == Wardrobe.Shelf.Emote ? "Show me" : shelf == Wardrobe.Shelf.Costume ? "Put it on" : "Be this one", () =>
                {
                    if (!mine)
                    {
                        if (me.Trash >= price) crew.RequestFeed(shelf, which);
                        else Feedback($"{monster.name} wants {price - me.Trash} more {(price - me.Trash == 1 ? "piece" : "pieces")} of trash for that.");
                    }
                    else if (shelf != Wardrobe.Shelf.Emote) Wear(shelf, which);
                    else { SetPanel(Panel.None); me.Emote(which); }
                }, 34, 150);
                if (Ui.OnIt) over = i;
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (!Controls.PadActive && Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition)) over = i;
            }
            if (Event.current.type == EventType.Repaint) trying = DevTrying >= 0 ? DevTrying : over;
            EndPanel(Time.unscaledTime - feedbackAt < 4f ? feedback : "What you buy here is yours in every game you play.");
        }

        string feedback = "";
        float feedbackAt = -10f;
        void Feedback(string text)
        {
            (feedback, feedbackAt) = (text, Time.unscaledTime);
            if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.5f, 0.6f);
        }

        /// <summary>Keeps the janitor in the mirror up to date.</summary>
        void TryOn()
        {
            var me = JanitorPlayer.Local;
            if (mirror == null && intro != null) mirror = Mannequin.Make(intro.rookie);
            if (mirror == null) return;
            mirror.Show(shelf == Wardrobe.Shelf.Character && trying >= 0 ? trying : me.Look, shelf == Wardrobe.Shelf.Costume && trying >= 0 ? trying : me.Costume,
                shelf == Wardrobe.Shelf.Emote ? trying : -1, me.Tint);
        }

        /// <summary>Changes into something you own, here and in the games after this one.</summary>
        void Wear(Wardrobe.Shelf from, int i)
        {
            var me = JanitorPlayer.Local;
            if (me == null || CrewState.Instance == null) return;
            if (from == Wardrobe.Shelf.Character && players.Exists(p => p != null && p != me && p.Look == i)) return; // nobody wants a twin
            if (from == Wardrobe.Shelf.Character) GameSettings.Look = i;
            else GameSettings.Costume = i;
            GameSettings.Save();
            CrewState.Instance.RequestWear(from == Wardrobe.Shelf.Character ? i : me.Look, from == Wardrobe.Shelf.Costume ? i : me.Costume);
        }

        /// <summary>A small list to pick an emote from.</summary>
        void DrawEmotes()
        {
            var me = JanitorPlayer.Local;
            var crew = CrewState.Instance;
            if (me == null || crew == null || crew.Station < 0) return;
            MouseOverMenu = true;
            Ui.BeginPage("emotes", 300, 300);
            GUILayout.Label("EMOTES", header);
            GUILayout.Space(4);
            Ui.BeginBody();
            int locked = 0;
            for (int i = 0; i < Wardrobe.Emotes.Length; i++)
            {
                if (!Wardrobe.Owns(Wardrobe.Shelf.Emote, i)) { locked++; continue; }
                int which = i;
                Ui.Button(Wardrobe.Emotes[i].name, () => { SetPanel(Panel.None); me.Emote(which); }, 32);
            }
            if (locked > 0) GUILayout.Label($"{CrewData.Stations[crew.Station].monster.name} sells {locked} more for trash.", small);
            Ui.EndBody();
            GUILayout.Space(4);
            Hints("{select} choose   {back} close");
            Ui.EndPage();
        }

        void DrawShip()
        {
            var crew = CrewState.Instance;
            if (crew == null || crew.Station < 0) return;
            var def = CrewData.Stations[crew.Station];
            BeginPanel("THE SHIP: OJ-07", crew, 230 + def.repairs.Length * 86 + CrewData.Stations.Length * 54);
            for (int i = 0; i < def.repairs.Length; i++)
            {
                var fix = def.repairs[i];
                bool done = crew.IsRepaired(i);
                GUILayout.BeginHorizontal(row, GUILayout.MinHeight(58));
                GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                GUILayout.Label($"<b>{fix.name}</b>  {(done ? "<color=#80ff99>FIXED</color>" : "<color=#ff9a80>BROKEN</color>")}", rich);
                GUILayout.Label(fix.blurb, small);
                bool parts = crew.HasPartsFor(i);
                if (!done)
                    for (int k = i * CrewData.PartsPerRepair; k < (i + 1) * CrewData.PartsPerRepair; k++)
                    {
                        bool have = crew.HasPart(k);
                        string where = StationRoot.Current != null ? StationRoot.Current.PartRoom(k) : "";
                        GUI.color = have ? Green : Amber;
                        GUILayout.Label(have ? $"[x] {Capital(crew.PartName(k))}" : $"[  ] {Capital(crew.PartName(k))}. It is somewhere in the {where}.", small);
                        GUI.color = Color.white;
                    }
                GUILayout.EndVertical();
                int price = crew.RepairPrice(i);
                GUI.enabled = !done && parts && crew.Bank >= price;
                int which = i;
                Ui.Button(done ? "Done" : !parts ? "Parts missing" : $"Repair  {price:N0} cr", () => crew.RequestRepair(which), 40, 150);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            if (crew.HeadOfficeHelps)
            {
                GUI.color = Green;
                GUILayout.Label("This station is as good as spotless, so head office will pay whatever you are short.", small);
                GUI.color = Color.white;
            }
            GUILayout.Label(crew.ShipReady ? "Ready to fly. Where to?" : "Repair everything above and the ship can fly.", label);
            for (int i = 0; i < CrewData.Stations.Length; i++)
            {
                bool here = i == crew.Station, open = i <= crew.Unlocked;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{CrewData.Stations[i].name}{(here ? "  (you are here)" : "")}", label);
                GUILayout.FlexibleSpace();
                GUI.enabled = crew.ShipReady && open;
                int where = i;
                if (here) GUILayout.Space(150);
                else Ui.Button(!open ? "Locked" : Solo ? "Fly there" : "Fly the crew there", () => crew.RequestTravel(where), 30, 150);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            EndPanel("What you have finished cleaning stays clean, so you can come back later.");
        }

        static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        void DrawPause(NetworkManager nm)
        {
            MouseOverMenu = true;
            if (page == Page.Settings) { DrawSettings(); return; }
            if (page == Page.Help) { DrawHelp(); return; }
            if (page == Page.Voice) { DrawVoice(); return; }
            Ui.BeginPage("pause", 340, 290);
            GUILayout.Label("PAUSED", header);
            GUILayout.Label(padLost ? "The controller lost its connection. Turn it back on, or carry on with the keyboard." : Solo ? "The grime will wait." : "The rest of the crew carries on without you.", small);
            GUILayout.Space(4);
            Ui.BeginBody();
            Ui.Button("Resume", () => SetPanel(Panel.None), 34);
            Ui.Button("Settings", () => OpenPage(Page.Settings), 30);
            Ui.Button("How to play", () => OpenPage(Page.Help), 30);
            if (!Solo) Ui.Button("Voice chat", () => OpenPage(Page.Voice), 30);
            if (!Solo && nm.IsHost) DrawDoor();
            GUILayout.Space(12);
            Ui.Button(Solo ? "Clock out (main menu)" : nm.IsHost ? "End session (sends crew home)" : "Leave job", () =>
            {
                status = "";
                BackToMenu();
            }, 30);
            Ui.Button("Quit to desktop", () =>
            {
                if (nm.IsClient || nm.IsServer) nm.Shutdown();
                Application.Quit();
            }, 26);
            Ui.EndBody();
            Hints("{select} choose   {back} resume");
            Ui.EndPage();
        }

        // ---------- Playing together ----------

        PortOpener.State doorSeen;

        /// <summary>For the host: letting friends in from the internet.</summary>
        void DrawDoor()
        {
            GUILayout.Space(10);
            var door = PortOpener.Now;
            Ui.Toggle("Let friends join over the internet", door != PortOpener.State.Off, on =>
            {
                GameSettings.OpenToInternet = on;
                GameSettings.Save();
                if (on && TryGetPort(out ushort p)) PortOpener.Open(p);
                else PortOpener.Close();
            });
            GUILayout.Label(door switch
            {
                PortOpener.State.Asking => "Asking your router to let your friends in...",
                PortOpener.State.Open => "Friends can join from anywhere. Copy your address and send it to them in a private message.",
                PortOpener.State.Failed => PortOpener.Trouble + " Friends on your own network can still join.",
                _ => "Only people on your own network can join you.",
            }, small);
            Ui.Button(door == PortOpener.State.Open ? "Copy my internet address" : "Copy my home address", () =>
            {
                GUIUtility.systemCopyBuffer = PortOpener.Now == PortOpener.State.Open ? PortOpener.Address : $"{PortOpener.HomeAddress}:{port}";
                copiedAt = Time.unscaledTime;
            }, 30);
            if (Time.unscaledTime - copiedAt < 4f) GUILayout.Label("Copied. Your friends press Paste next to Host's address.", small);
        }

        float copiedAt = -10f;

        void WatchDoor()
        {
            PortOpener.Tick(Time.unscaledDeltaTime);
            var door = PortOpener.Now;
            if (door == doorSeen) return;
            doorSeen = door;
            if (door == PortOpener.State.Open) AddToast(Controls.Words("Friends can join over the internet now. Press {menu} to copy your address."), Green);
            if (door == PortOpener.State.Failed) AddToast(PortOpener.Trouble, Amber);
        }

        // ---------- Voice chat ----------

        static readonly string[] VoiceNames = { "Off", "Hold to talk", "Open mic" };
        static readonly string[] VoiceNotes =
        {
            "You won't hear your crew, and they won't hear you.",
            "Your crew hears you while you hold {talk}.",
            "Your crew hears everything that is louder than the mark on the bar. Headphones stop them from hearing themselves.",
        };
        bool voiceHinted;
        string micTrouble;
        string[] mics = new string[0];
        float micsAt = -10f;

        void VoiceHints()
        {
            if (!voiceHinted && Time.time - arrivalTime < 60f)
            {
                voiceHinted = true;
                var mode = GameSettings.VoiceMode;
                if (mode == VoiceMode.HoldToTalk) AddToast(Controls.Words("Hold {talk} to talk to your crew."), Cyan);
                if (mode == VoiceMode.OpenMic) AddToast("Your microphone is open. Your crew can hear you.", Cyan);
            }
            if (micTrouble == VoiceChat.Problem) return;
            micTrouble = VoiceChat.Problem;
            if (micTrouble != null) AddToast(micTrouble, Amber);
        }

        /// <summary>Who is speaking, in the top right, for when you can't see them.</summary>
        void DrawVoices()
        {
            float y = 12f + FpsCounter.Room;
            foreach (var p in players)
            {
                if (p == null || !p.Talking) continue;
                string name = p == JanitorPlayer.Local ? "You" : p.PlayerName;
                float w = center.CalcSize(new GUIContent(name)).x + 52f;
                var r = new Rect(Ui.W - w - 12f, y, w, 26f);
                Backing(r, 1f);
                GUI.color = p.Tint;
                GUI.DrawTexture(new Rect(r.x + 5f, r.yMax - 4f, r.width - 10f, 3f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Bars(new Rect(r.x + 12f, r.y + 4f, 16f, 16f), p.VoiceLevel, 1f);
                GUI.Label(new Rect(r.x + 32f, r.y, w - 40f, 22f), name, center);
                y += 30f;
            }
        }

        /// <summary>Four little bars that jump about with the voice.</summary>
        static void Bars(Rect r, float level, float alpha)
        {
            var old = GUI.color;
            GUI.color = new Color(Green.r, Green.g, Green.b, alpha);
            float w = r.width / 7f;
            for (int i = 0; i < 4; i++)
            {
                float h = r.height * Mathf.Clamp(0.2f + (0.25f + level) * Mathf.Abs(Mathf.Sin(Time.unscaledTime * (7f + i * 1.7f) + i * 1.9f)), 0.2f, 1f);
                GUI.DrawTexture(new Rect(r.x + i * w * 2f, r.center.y - h / 2f, w, h), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }

        void DrawVoice()
        {
            if (Time.unscaledTime - micsAt > 2f) { micsAt = Time.unscaledTime; mics = VoiceChat.Microphones; }
            Ui.BeginPage("voice", 600, 430);
            GUILayout.Label("VOICE CHAT", header);
            GUILayout.Space(6);
            Ui.BeginBody();
            var mode = GameSettings.VoiceMode;
            GUILayout.Label("When you play with friends", label);
            Ui.Pick(VoiceNames, (int)mode, i => { GameSettings.VoiceMode = (VoiceMode)i; GameSettings.Save(); }, 30);
            GUILayout.Label(Controls.Words(VoiceNotes[(int)mode]), small);
            if (mode != VoiceMode.Off)
            {
                GUILayout.Space(8);
                GUILayout.Label("Your microphone", label);
                int at = System.Array.IndexOf(mics, GameSettings.MicName);
                string name = at < 0 ? "The one Windows uses" : mics[at].Length > 54 ? mics[at].Substring(0, 52) + "..." : mics[at];
                Ui.Stepper(name, d =>
                {
                    int to = (at + 1 + d + mics.Length + 1) % (mics.Length + 1) - 1;
                    GameSettings.MicName = to < 0 ? "" : mics[to];
                    GameSettings.Save();
                    VoiceChat.Restart();
                }, 30);
                GUILayout.Space(4);
                var r = GUILayoutUtility.GetRect(200, 16);
                float loud = Mathf.InverseLerp(-60f, 0f, VoiceChat.Loudness), mark = Mathf.InverseLerp(-60f, 0f, GameSettings.VoiceThreshold);
                bool open = mode == VoiceMode.OpenMic;
                DrawBar(r, loud, open && loud > mark ? Green : Cyan);
                if (open) GUI.DrawTexture(new Rect(r.x + r.width * mark - 1f, r.y - 3f, 3f, r.height + 6f), Texture2D.whiteTexture);
                GUI.color = VoiceChat.Problem != null ? Amber : Color.white;
                GUILayout.Label(VoiceChat.Problem ?? "Say something, and the bar should move.", small);
                GUI.color = Color.white;
                if (open)
                    Ui.Slider("Move the mark to just above the noise in your room", GameSettings.VoiceThreshold, -60f, 0f, 1f, v => { GameSettings.VoiceThreshold = v; GameSettings.Save(); }, small);
                Ui.Toggle("Play my voice back to me (put headphones on first)", VoiceChat.PlayBack, v => VoiceChat.PlayBack = v);
                GUILayout.Space(8);
                GUILayout.Label("Your crew", label);
                Ui.Slider($"How loud they are: {GameSettings.VoiceVolume * 100f:0}%", GameSettings.VoiceVolume, 0f, 2f, 0.1f, v => { GameSettings.VoiceVolume = v; GameSettings.Save(); }, small);
                if (!Solo && JanitorPlayer.Local != null)
                    foreach (var p in players)
                    {
                        if (p == null || p == JanitorPlayer.Local) continue;
                        ulong who = p.OwnerClientId;
                        Ui.Toggle($"Hear {p.PlayerName}", !p.Muted, on => VoiceChat.Mute(who, !on));
                    }
            }
            Ui.EndBody();
            PageFooter();
        }

        /// <summary>Soft dark plate so text stays readable over bright paintwork.</summary>
        void Backing(Rect r, float alpha)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Box(r, GUIContent.none, plate);
            GUI.color = old;
        }

        static void DrawBar(Rect r, float t, Color fill)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            var inner = new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(t), r.height - 4);
            GUI.color = fill * new Color(0.72f, 0.72f, 0.72f, 1f);
            GUI.DrawTexture(inner, Texture2D.whiteTexture);
            GUI.color = fill;
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, inner.height * 0.45f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Rounded 9-slice panel texture, with an optional coloured stripe along the top.</summary>
        static Texture2D Panel9(Color fill, Color edge, Color? stripe = null)
        {
            const int n = 32; const float r = 7f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x - 0.5f, x + 0.5f - (n - r))), dy = Mathf.Max(0f, Mathf.Max(r - y - 0.5f, y + 0.5f - (n - r)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                bool rim = d > r - 1.5f || x < 1 || y < 1 || x >= n - 1 || y >= n - 1;
                Color c = stripe.HasValue && y >= n - 4 ? stripe.Value : rim ? edge : fill;
                c.a *= Mathf.Clamp01(r - d + 0.5f);
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        void BuildStyles()
        {
            if (title != null) return;

            // Same palette as the station: charcoal panels, orange trim, teal buttons, cream text.
            Color cream = new Color(0.95f, 0.91f, 0.8f), orange = new Color(0.87f, 0.36f, 0.12f), teal = new Color(0.09f, 0.45f, 0.46f);
            Color dark = new Color(0.1f, 0.11f, 0.14f, 0.96f);
            skin = Instantiate(GUI.skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            var slice = new RectOffset(9, 9, 9, 9);
            void Look(GUIStyle s, Texture2D normal, Texture2D hover = null, Texture2D active = null)
            {
                s.border = slice;
                s.normal.background = normal;
                s.hover.background = s.focused.background = hover != null ? hover : normal;
                s.active.background = active != null ? active : normal;
                s.normal.textColor = s.hover.textColor = s.focused.textColor = s.active.textColor = cream;
            }
            Look(skin.box, Panel9(dark, new Color(0f, 0f, 0f, 0.6f), orange));
            Look(skin.button, Panel9(teal, teal * 0.7f + Color.black * 0.3f), Panel9(orange, orange * 0.7f + Color.black * 0.3f), Panel9(orange * 0.8f + Color.black * 0.2f, Color.black));
            skin.button.fontStyle = FontStyle.Bold;
            Look(skin.textField, Panel9(new Color(0f, 0f, 0f, 0.5f), new Color(1f, 1f, 1f, 0.25f)));
            skin.textField.padding = new RectOffset(7, 7, 4, 4);
            skin.label.normal.textColor = skin.toggle.normal.textColor = cream;
            row = new GUIStyle(skin.box);
            Look(row, Panel9(new Color(1f, 1f, 1f, 0.07f), new Color(1f, 1f, 1f, 0.12f)));
            plate = new GUIStyle(skin.box);
            Look(plate, Panel9(new Color(0.07f, 0.08f, 0.1f, 0.72f), new Color(0.07f, 0.08f, 0.1f, 0.72f)));
            var on = skin.button; // the selected tab
            on.onNormal.background = on.onHover.background = on.onActive.background = on.onFocused.background = Panel9(orange, orange * 0.7f + Color.black * 0.3f);
            on.onNormal.textColor = on.onHover.textColor = on.onActive.textColor = on.onFocused.textColor = Color.white;
            GUI.skin = skin;
            Ui.Picked = new GUIStyle(skin.button);
            Look(Ui.Picked, Panel9(cream, cream * 0.8f));
            Ui.Picked.normal.textColor = Ui.Picked.hover.textColor = Ui.Picked.active.textColor = Ui.Picked.focused.textColor = new Color(0.1f, 0.11f, 0.14f);

            title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            big = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            header = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            label = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            center = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            wrap = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.UpperLeft };
            briefStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, alignment = TextAnchor.UpperCenter };
            rich = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            popup = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            foreach (var s in new[] { title, big, center, popup, briefStyle }) s.normal.textColor = Color.white; // these get tinted
            foreach (var s in new[] { title, big, header, label, center, rich, popup }) // one line each, never cut off
            {
                s.wordWrap = false;
                s.clipping = TextClipping.Overflow;
            }
        }
    }
}
