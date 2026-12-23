using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Crew-wide state, owned by the host: money, secrets, which station you're on, its power puzzle
    /// and the ship's repairs. The host also keeps everyone's own upgrades and gear (see Kits). The host spawns one when it starts and loads/saves it. Anyone
    /// in the crew can ask for things; the host checks and applies.
    /// </summary>
    public class CrewState : NetworkBehaviour
    {
        public static CrewState Instance { get; private set; }

        /// <summary>A line for everyone's toast feed ("Sam bought Nozzle Pressure II").</summary>
        public static event Action<string> Announcement;

        /// <summary>Something happened worth a sound for everyone.</summary>
        public static event Action<Cue> Cued;
        public enum Cue { Purchase, Pickup, Clunk, Wrong, PowerOn, Repair, TakeOff, Wipe, Gear, Step, Secret, Mission }

        readonly NetworkVariable<int> bank = new NetworkVariable<int>();
        // Station and dirt seed in one value, so clients always see them change together. -1 = not yet.
        readonly NetworkVariable<int> place = new NetworkVariable<int>(-1);
        readonly NetworkVariable<int> unlocked = new NetworkVariable<int>();
        // Power puzzle and repairs packed together: found 4 bits, fitted 4, breakers thrown 4, power 1, repairs 8.
        readonly NetworkVariable<int> works = new NetworkVariable<int>();
        NetworkList<int> finds; // per station, see Finds

        CrewSaveData save;
        int appliedPlace = -1, shownWorks = -1, shownFinds, shownDuck;
        readonly Dictionary<ulong, MemberSave> members = new Dictionary<ulong, MemberSave>(); // host only: who's here

        public const int FuseCount = 3, AllFuses = 7;

        public int Bank => bank.Value;
        public int Station => place.Value < 0 ? -1 : place.Value & 7;
        public int Unlocked => unlocked.Value;
        public int Seed => place.Value < 0 ? 0 : place.Value >> 3;
        public int FusesFound => works.Value & 15;
        public int FusesIn => (works.Value >> 4) & 15;
        public int BreakersThrown => (works.Value >> 8) & 15;
        public bool PowerOn => (works.Value & (1 << 12)) != 0;
        public int Repairs => (works.Value >> 16) & 255;
        public int FindsOf(int station) => finds != null && station >= 0 && station < finds.Count ? finds[station] : 0;
        public int FindsHere => FindsOf(Station);
        public bool ChartWiped => (FindsHere & Finds.ChartWiped) != 0 || (StationRoot.Current != null && StationRoot.Current.orderChart.IsComplete);
        public bool HasDuck => Finds.Owns(Gear.ShipDuck, FindsOf);
        public bool Visited(int station) => (FindsOf(station) & Finds.BeenHere) != 0;

        /// <summary>The gun runs on the station's water pumps, so no power means no cleaning.</summary>
        public static bool HasGun => Kits.Has(MyKit, Gear.Sudslinger);
        public static bool HasCannon => HasGun && Kits.Has(MyKit, Gear.SudsCannon);
        public static bool CanSpray => HasGun && Instance != null && Instance.PowerOn;

        /// <summary>What this player owns. Nobody else's upgrades count for you.</summary>
        public static int MyKit => JanitorPlayer.Local != null ? JanitorPlayer.Local.Kit : 0;
        public int UpgradeLevel(int i) => Kits.Level(MyKit, i);
        public bool IsRepaired(int i) => (Repairs & (1 << i)) != 0;
        public bool ShipReady => Station >= 0 && Repairs == (1 << CrewData.Stations[Station].repairs.Length) - 1;
        public int[] BreakerOrder => CrewData.BreakerOrders[(Seed + Station * 5) % CrewData.BreakerOrders.Length];

        /// <summary>The upgrade terminal works once the station has power and somebody has cleaned it.</summary>
        public bool TerminalOnline => PowerOn && TerminalClean;
        public bool TerminalClean => StationRoot.Current != null && StationRoot.Current.terminal != null && StationRoot.Current.terminal.IsComplete;

        static int Pack(int found, int fitted, int thrown, bool power, int repairs) =>
            found | fitted << 4 | thrown << 8 | (power ? 1 << 12 : 0) | repairs << 16;

        public static int BitCount(int v)
        {
            int n = 0;
            for (; v != 0; v &= v - 1) n++;
            return n;
        }

        // ---------- Effective stats for this player: own upgrades, plus the extras the crew has found ----------

        public static float StrengthMult => 1f + 0.3f * Level(CrewData.Pressure);
        public static float RadiusMult => 1f + 0.2f * Level(CrewData.FanTip);
        public static float ExtraRange => 2f * Level(CrewData.Hose) + (Has(Perk.Range) ? 1.5f : 0f);
        public static float ExtraFuel => 1f * Level(CrewData.Tank) + (Has(Perk.Thrust) ? 1f : 0f);
        public static float JumpMult => Has(Perk.Jump) ? 1.45f : 1f;
        public static float RefillMult => Has(Perk.Refill) ? 1.5f : 1f;
        public static float PayMult => Has(Perk.Pay) ? 1.15f : 1f;

        /// <summary>What something costs this crew.</summary>
        public static int Price(int cost) => Has(Perk.Discount) ? Mathf.RoundToInt(cost * 0.85f / 5f) * 5 : cost;
        static bool Has(Perk p) => Instance != null && Finds.Has(p, Instance.FindsOf);
        public static float SpeedMult => 1f + 0.12f * Level(CrewData.Boots);
        static int Level(int i) => Kits.Level(MyKit, i);

        void Awake()
        {
            finds = new NetworkList<int>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                save = CrewSave.Load();
                if (save.seed == 0) save.seed = UnityEngine.Random.Range(1, 90000);
                bank.Value = save.bank;
                unlocked.Value = save.unlocked;
                foreach (var s in save.stations) finds.Add(s.finds);
                CleaningJob.SurfaceCompleted += ServerOnSurfaceCompleted;
                CleaningJob.StationCompleted += ServerOnStationCompleted;
                ServerGoTo(save.station);
            }
            ApplyPlace(); // joining mid-job: same dirt as everyone, then the host sends what's been cleaned
            place.OnValueChanged += OnPlaceChanged;
        }

        public override void OnNetworkDespawn()
        {
            place.OnValueChanged -= OnPlaceChanged;
            if (IsServer)
            {
                CleaningJob.SurfaceCompleted -= ServerOnSurfaceCompleted;
                CleaningJob.StationCompleted -= ServerOnStationCompleted;
            }
            if (Instance == this) Instance = null;
        }

        void OnPlaceChanged(int previous, int current) => ApplyPlace();

        void ApplyPlace()
        {
            if (place.Value < 0 || appliedPlace == place.Value) return;
            appliedPlace = place.Value;
            CleaningJob.Apply(Station, Seed, IsServer ? new HashSet<int>(save.stations[Station].clean) : null);
            shownWorks = -1;
        }

        void Update()
        {
            if (!IsSpawned || StationRoot.Current == null || Station < 0) return;
            if (IsServer) ServerWelcome();
            Refresh();
        }

        /// <summary>Shows the station the way things stand, if anything has changed.</summary>
        void Refresh()
        {
            int duck = HasDuck ? 1 : 0, seen = Closet(FindsHere);
            if (shownWorks == works.Value && shownFinds == seen && shownDuck == duck) return;
            bool first = shownWorks < 0;
            shownWorks = works.Value;
            shownFinds = seen;
            shownDuck = duck;
            StationRoot.Current.Show(PowerOn, FusesFound, FusesIn, PowerOn ? 4 : BreakersThrown, Repairs, seen, duck != 0, Seed, first);
        }

        /// <summary>There is a gun in the closet for everyone: it's only gone from the rack once you have yours.</summary>
        int Closet(int found)
        {
            var gear = CrewData.Stations[Station].gear;
            for (int i = 0; i < gear.Length; i++)
                if (Kits.IsPersonal(gear[i].gear)) found = Kits.Has(MyKit, gear[i].gear) ? found | Finds.GearBit(i) : found & ~Finds.GearBit(i);
            return found;
        }

#if UNITY_EDITOR
        // ---------- For filming the trailer ----------

        /// <summary>Puts everything the crew has done in a given state at once. The save file is the trailer's own.</summary>
        public void Stage(int station, int seed, int[] clean, bool power, int thrown, int repairs, int found, int kit, int money)
        {
            var s = save.stations[station];
            s.clean = clean;
            s.power = power;
            s.fusesFound = s.fusesIn = AllFuses;
            s.repairs = repairs;
            s.finds = found | Finds.BeenHere;
            s.missions = ~0;    // nothing pays out in the middle of a shot
            s.bonusPaid = true;
            save.seed = seed;
            save.station = station;
            unlocked.Value = CrewData.Stations.Length - 1;
            bank.Value = money;
            finds[station] = s.finds;
            StageWorks(power, thrown, repairs);
            if (members.ContainsKey(NetworkManager.ServerClientId)) ServerSetKit(NetworkManager.ServerClientId, kit);
            int now = seed * 8 + station;
            bool same = place.Value == now;
            appliedPlace = -1;
            place.Value = now; // applies it, unless it was there already
            if (same) ApplyPlace();
            shownWorks = -1;
            Refresh();
        }

        /// <summary>Breakers, power and repairs, with the lights and sounds that go with a change.</summary>
        public void StageWorks(bool power, int thrown, int repairs) =>
            works.Value = Pack(AllFuses, AllFuses, power ? 0 : thrown, power, repairs);
#endif

        // ---------- Who's here and what they own (host) ----------

        /// <summary>Gives everyone who has just joined the things they own.</summary>
        void ServerWelcome()
        {
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (members.ContainsKey(c.ClientId) || c.PlayerObject == null) continue;
                MemberSave m = null;
                if (c.ClientId == NetworkManager.ServerClientId) m = new MemberSave { kit = save.kit };
                else
                {
                    string id = CrewDoor.IdOf(c.ClientId);
                    foreach (var known in save.members) if (known.id == id) m = known;
                    if (m == null)
                    {
                        Array.Resize(ref save.members, save.members.Length + 1);
                        save.members[save.members.Length - 1] = m = new MemberSave { id = id };
                    }
                }
                members[c.ClientId] = m;
                ServerSetKit(c.ClientId, WithOldGear(m.kit));
            }
            if (members.Count <= NetworkManager.ConnectedClientsList.Count) return;
            var gone = new List<ulong>();
            foreach (var id in members.Keys) if (!NetworkManager.ConnectedClients.ContainsKey(id)) gone.Add(id);
            foreach (var id in gone) members.Remove(id); // their things stay in the save
        }

        /// <summary>Gear from the closets of earlier stations, so nobody arrives without a gun.</summary>
        int WithOldGear(int kit)
        {
            for (int s = 0; s < Station; s++)
                foreach (var g in CrewData.Stations[s].gear) if (Kits.IsPersonal(g.gear)) kit = Kits.With(kit, g.gear);
            return kit;
        }

        void ServerSetKit(ulong client, int kit)
        {
            members[client].kit = kit;
            if (client == NetworkManager.ServerClientId) save.kit = kit;
            if (NetworkManager.ConnectedClients.TryGetValue(client, out var c) && c.PlayerObject != null)
                c.PlayerObject.GetComponent<JanitorPlayer>().ServerSetKit(kit | Kits.Known);
        }

        // ---------- Requests from any player ----------

        public void RequestBuy(int upgrade) => BuyUpgradeRpc(upgrade, Me);
        public void RequestUse(Interactable.Kind kind, int index) => UseRpc((int)kind, index, Me);
        public void RequestRepair(int index) => RepairRpc(index, Me);
        public void RequestTravel(int station) => TravelRpc(station, Me);
        static string Me => JanitorPlayer.Local != null ? JanitorPlayer.Local.PlayerName : "";

        static string Who(FixedString32Bytes who) => GameUI.Solo ? "You" : who.ToString();

        [Rpc(SendTo.Server)]
        void BuyUpgradeRpc(int upgrade, FixedString32Bytes who, RpcParams from = default)
        {
            ulong buyer = from.Receive.SenderClientId;
            if (!TerminalOnline || upgrade < 0 || upgrade >= CrewData.Upgrades.Length || !members.TryGetValue(buyer, out var m)) return;
            var def = CrewData.Upgrades[upgrade];
            int level = Kits.Level(m.kit, upgrade);
            if (level >= def.MaxLevel || bank.Value < Price(def.costs[level])) return;
            bank.Value -= Price(def.costs[level]);
            ServerSetKit(buyer, Kits.WithLevel(m.kit, upgrade, level + 1));
            Tell(Cue.Purchase, $"{Who(who)} bought {def.name} {CrewData.LevelName(level + 1)}");
            Save();
        }

        [Rpc(SendTo.Server)]
        void UseRpc(int kind, int index, FixedString32Bytes who, RpcParams from = default)
        {
            int found = FusesFound, fitted = FusesIn, thrown = BreakersThrown;
            var what = (Interactable.Kind)kind;
            if (what == Interactable.Kind.Gear || what == Interactable.Kind.Secret || what == Interactable.Kind.Chart)
            {
                ServerUseFind(what, index, who, from.Receive.SenderClientId);
                return;
            }
            if (PowerOn) return;
            switch (what)
            {
                case Interactable.Kind.Fuse:
                    if (index < 0 || index >= FuseCount || (found & (1 << index)) != 0) return;
                    found |= 1 << index;
                    works.Value = Pack(found, fitted, thrown, false, Repairs);
                    int have = BitCount(found);
                    Tell(Cue.Pickup, have < FuseCount ? $"{Who(who)} found a fuse. That makes {have} of {FuseCount}." : $"{Who(who)} found the last fuse. They go in the generator.");
                    break;

                case Interactable.Kind.FuseBox:
                    if (found == fitted) return;
                    fitted = found;
                    works.Value = Pack(found, fitted, 0, false, Repairs);
                    Tell(Cue.Clunk, fitted == AllFuses ? "All the fuses are in. Now for the breakers." : $"{BitCount(fitted)} of {FuseCount} fuses fitted.");
                    break;

                case Interactable.Kind.Breaker:
                    if (fitted != AllFuses) { Tell(Cue.Clunk, "Nothing happens. The generator still needs fuses."); return; }
                    if (index < 0 || index >= BreakerOrder.Length || Array.IndexOf(BreakerOrder, index) < thrown) return; // already thrown
                    if (BreakerOrder[thrown] != index)
                    {
                        works.Value = Pack(found, fitted, 0, false, Repairs);
                        Tell(Cue.Wrong, "Wrong breaker! They all snapped back to off.");
                        return;
                    }
                    thrown++;
                    bool on = thrown == BreakerOrder.Length;
                    works.Value = Pack(found, fitted, on ? 0 : thrown, on, Repairs);
                    if (on) Tell(Cue.PowerOn, "The power is back on! The closet is unlocked and the pumps are running.");
                    else Tell(Cue.Clunk, "");
                    break;
            }
            ServerCheckMissions();
            Save();
        }

        void ServerUseFind(Interactable.Kind what, int index, FixedString32Bytes who, ulong user)
        {
            var def = CrewData.Stations[Station];
            int now = FindsHere;
            if (what == Interactable.Kind.Chart)
            {
                if (PowerOn || ChartWiped) return;
                finds[Station] = now | Finds.ChartWiped;
                Tell(Cue.Wipe, "You can read the start-up chart now. Your sleeve will never be the same.");
            }
            else if (what == Interactable.Kind.Gear)
            {
                if (!PowerOn || index < 0 || index >= def.gear.Length || !members.TryGetValue(user, out var m)) return;
                var gear = def.gear[index].gear;
                if (Kits.IsPersonal(gear) ? Kits.Has(m.kit, gear) : Finds.HasGear(now, index)) return;
                if (Kits.IsPersonal(gear)) ServerSetKit(user, Kits.With(m.kit, gear));
                finds[Station] = now | Finds.GearBit(index);
                Tell(Cue.Gear, $"{Who(who)} picked up the {def.gear[index].name}!");
            }
            else ServerSecretStep(index / 4, index % 4);
            ServerCheckMissions();
            Save();
        }

        void ServerSecretStep(int secret, int step)
        {
            var def = CrewData.Stations[Station];
            if (secret < 0 || secret >= def.secrets.Length || step < 0 || step >= def.secrets[secret].steps) return;
            int now = FindsHere, next = now | Finds.StepBit(secret, step);
            if (next == now) return;
            finds[Station] = next;
            if (!Finds.Found(next, Station, secret))
            {
                Tell(Cue.Step, "");
                return;
            }
            Tell(Cue.Secret, "");
            if (Finds.FoundAll(next, Station)) Tell(Cue.PowerOn, $"Every secret on {def.name} is found! {def.buff.name} is yours for good.");
        }

        /// <summary>Some secrets are found by washing something.</summary>
        void ServerCheckWashed()
        {
            var list = StationRoot.Current.secrets;
            for (int i = 0; i < list.Length; i++)
                if (list[i].wash != null && list[i].wash.IsComplete) ServerSecretStep(i, 0);
        }

        /// <summary>Pays for missions that have just been finished. `quietly`: they were finished before, so only note it.</summary>
        void ServerCheckMissions(bool quietly = false)
        {
            var s = save.stations[Station];
            var list = Missions.For(this, mine: false);
            for (int i = 0; i < list.Count; i++)
            {
                if (!list[i].done || (s.missions & (1 << i)) != 0) continue;
                s.missions |= 1 << i;
                if (quietly) continue;
                bank.Value += list[i].reward;
                Tell(Cue.Mission, "");
            }
        }

        [Rpc(SendTo.Server)]
        void RepairRpc(int index, FixedString32Bytes who)
        {
            var list = CrewData.Stations[Station].repairs;
            if (index < 0 || index >= list.Length || IsRepaired(index) || bank.Value < Price(list[index].cost)) return;
            bank.Value -= Price(list[index].cost);
            works.Value |= 1 << (16 + index);
            Tell(Cue.Repair, $"Ship repair done: {list[index].name.ToLowerInvariant()}");
            if (ShipReady)
            {
                bool more = Station + 1 < CrewData.Stations.Length;
                if (more) unlocked.Value = Mathf.Max(unlocked.Value, Station + 1);
                Tell(Cue.PowerOn, more ? $"The ship can fly! Next stop: {CrewData.Stations[Station + 1].name}." : "The ship can fly! The next station is still being built, though.");
            }
            ServerCheckMissions();
            Save();
        }

        [Rpc(SendTo.Server)]
        void TravelRpc(int station, FixedString32Bytes who)
        {
            if (!ShipReady || station < 0 || station > unlocked.Value || station == Station) return;
            Tell(Cue.TakeOff, "");
            Save();
            ServerGoTo(station);
        }

        void Tell(Cue cue, string text) => TellRpc((int)cue, text);

        [Rpc(SendTo.Everyone)]
        void TellRpc(int cue, FixedString128Bytes text)
        {
            Cued?.Invoke((Cue)cue);
            if (text.Length > 0) Announcement?.Invoke(text.ToString());
        }

        // ---------- Host-side rules ----------

        void ServerGoTo(int station)
        {
            save.station = station;
            var s = save.stations[station];
            works.Value = Pack(s.fusesFound, s.fusesIn, 0, s.power, s.repairs);
            place.Value = save.seed * 8 + station;
            finds[station] = s.finds | Finds.BeenHere;
            foreach (var id in new List<ulong>(members.Keys)) ServerSetKit(id, WithOldGear(members[id].kit));
            ApplyPlace(); // the host applies right away; clients follow from the value
            ServerCheckWashed();
            ServerCheckMissions(quietly: true);
            Save();
        }

        void ServerOnSurfaceCompleted(DirtMaskSurface s)
        {
            if (place.Value < 0) return;
            bank.Value += CleaningJob.SurfacePay(s);
            if (s == StationRoot.Current.terminal)
                Tell(Cue.Pickup, PowerOn ? "The upgrade terminal is online!" : "The terminal is clean, but it has no power yet.");
            ServerCheckWashed();
            ServerCheckMissions();
            Save(); // small file; saving every time means quitting keeps what was earned
        }

        void ServerOnStationCompleted()
        {
            var s = save.stations[Station];
            if (s.bonusPaid) return;
            s.bonusPaid = true;
            bank.Value += CrewData.Stations[Station].bonus;
            Save();
        }

        void Save()
        {
            if (!IsServer || save == null || place.Value < 0) return;
            save.bank = bank.Value;
            save.unlocked = unlocked.Value;
            var s = save.stations[Station];
            s.fusesFound = FusesFound;
            s.fusesIn = FusesIn;
            s.power = PowerOn;
            s.repairs = Repairs;
            for (int i = 0; i < save.stations.Length && i < finds.Count; i++) save.stations[i].finds = finds[i];
            var clean = new List<int>();
            foreach (var d in CleaningJob.Surfaces) if (d.IsComplete) clean.Add(d.surfaceId);
            s.clean = clean.ToArray();
            CrewSave.Save(save);
        }
    }
}
