using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Crew-wide state, owned by the host: money, cleaning rank, secrets, which station you're on, its power
    /// puzzle, the ship's parts and repairs, and which trash piles are gone. The host also keeps everyone's own
    /// guns, upgrades and trash (see Locker). The host spawns one when it starts and loads/saves it. Anyone in
    /// the crew can ask for things; the host checks and applies.
    /// </summary>
    public partial class CrewState : NetworkBehaviour
    {
        public static CrewState Instance { get; private set; }

        /// <summary>A line for everyone's toast feed ("Sam bought Pump Pressure 2").</summary>
        public static event Action<string> Announcement;

        /// <summary>Something happened worth a sound for everyone.</summary>
        public static event Action<Cue> Cued;
        public enum Cue { Purchase, Pickup, Clunk, Wrong, PowerOn, Repair, TakeOff, Wipe, Gear, Step, Secret, Mission, Burn, Fed, Part, Alarm, PowerCut, Float, Surge, Meteors, Rock }

        readonly NetworkVariable<int> bank = new NetworkVariable<int>();
        // Station and dirt seed in one value, so clients always see them change together. -1 = not yet.
        readonly NetworkVariable<int> place = new NetworkVariable<int>(-1);
        readonly NetworkVariable<int> unlocked = new NetworkVariable<int>();
        // Power puzzle and ship packed together: fuses found 4 bits, fitted 4, breakers thrown 4, power 1, power cut 1, then from bit 16 repairs 8 and ship parts found 6.
        readonly NetworkVariable<int> works = new NetworkVariable<int>();
        readonly NetworkVariable<long> trashGone = new NetworkVariable<long>(); // a bit per pile that has been picked up
        readonly NetworkVariable<int> career = new NetworkVariable<int>();      // thousandths of a station cleaned, over all stations
        readonly NetworkVariable<int> toEarn = new NetworkVariable<int>();      // what this station can still pay
        NetworkList<long> finds; // per station, see Finds

        CrewSaveData save;
        int appliedPlace = -1, shownWorks = -1, shownDuck;
        long shownTrash, shownFinds;
        float nextTick, nextLitter;
        readonly Dictionary<ulong, MemberSave> members = new Dictionary<ulong, MemberSave>(); // host only: who's here

        public const int FuseCount = 3, AllFuses = 7;

        public int Bank => bank.Value;
        public int Station => place.Value < 0 ? -1 : place.Value & 7;
        public int Unlocked => unlocked.Value;
        public int Seed => place.Value < 0 ? 0 : place.Value >> 3;
        public int FusesFound => works.Value & 15;
        public int FusesIn => (works.Value >> 4) & 15;
        public int BreakersThrown => (works.Value >> 8) & 15;
        /// <summary>The generator has been started. That's for good: a power cut (Blackout) is only a break from it.</summary>
        public bool PowerOn => (works.Value & (1 << 12)) != 0;
        public bool Blackout => (works.Value & BlackoutBit) != 0;
        const int BlackoutBit = 1 << 13;
        /// <summary>There is power right now: the lights, the pumps, the terminal and the incinerator work.</summary>
        public bool Lit => PowerOn && !Blackout;
        public int Repairs => (works.Value >> 16) & 255;
        public int PartsFound => (works.Value >> 24) & 63;
        public int PartCount => CrewData.Stations[Station].repairs.Length * CrewData.PartsPerRepair;
        public string PartName(int i) => CrewData.Stations[Station].repairs[i / CrewData.PartsPerRepair].parts[i % CrewData.PartsPerRepair];
        public bool HasPart(int i) => (PartsFound & (1 << i)) != 0;
        /// <summary>Everything a repair needs apart from the money.</summary>
        public bool HasPartsFor(int repair)
        {
            int all = ((1 << CrewData.PartsPerRepair) - 1) << (repair * CrewData.PartsPerRepair);
            return (PartsFound & all) == all;
        }

        /// <summary>Thousandths of a station cleaned, added up over every station.</summary>
        public int Career => career.Value;
        public int Rank => Armory.RankAt(career.Value);
        public long FindsOf(int station) => finds != null && station >= 0 && station < finds.Count ? finds[station] : 0;
        public long FindsHere => FindsOf(Station);
        public bool ChartWiped => (FindsHere & Finds.ChartWiped) != 0 || (StationRoot.Current != null && StationRoot.Current.orderChart.IsComplete);
        public bool HasDuck => Finds.Owns(Gear.ShipDuck, FindsOf);
        public bool HasNeon => Finds.Owns(Gear.ShipNeon, FindsOf);
        public bool Visited(int station) => (FindsOf(station) & Finds.BeenHere) != 0;

        /// <summary>The gun runs on the station's water pumps, so no power means no cleaning.</summary>
        public static bool HasGun => MyKit.Armed;
        public static bool CanSpray => HasGun && Instance != null && Instance.Lit;

        /// <summary>What this player owns. Nobody else's upgrades count for you.</summary>
        public static Locker MyKit => JanitorPlayer.Local != null ? JanitorPlayer.Local.Kit : default;
        public bool IsRepaired(int i) => (Repairs & (1 << i)) != 0;
        public bool ShipReady => Station >= 0 && Repairs == (1 << CrewData.Stations[Station].repairs.Length) - 1;
        public int[] BreakerOrder => CrewData.BreakerOrders[(Seed + Station * 5) % CrewData.BreakerOrders.Length];

        /// <summary>The upgrade terminal works once the station has power and somebody has cleaned it.</summary>
        public bool TerminalOnline => Lit && TerminalClean;
        public bool TerminalClean => StationRoot.Current != null && StationRoot.Current.terminal != null && StationRoot.Current.terminal.IsComplete;

        static int Pack(int found, int fitted, int thrown, bool power, int repairs, int parts) =>
            found | fitted << 4 | thrown << 8 | (power ? 1 << 12 : 0) | repairs << 16 | parts << 24;

        public static int BitCount(long v)
        {
            int n = 0;
            for (; v != 0; v &= v - 1) n++;
            return n;
        }

        // ---------- Effective stats for this player: own upgrades, plus the extras the crew has found ----------

        public static float ExtraRange => Has(Perk.Range) ? 1.5f : 0f;
        public static float ExtraFuel => Suit(Stat.Fuel) + (Has(Perk.Thrust) ? 1f : 0f);
        public static float ExtraGrab => Suit(Stat.Grab);
        public static float JumpMult => Has(Perk.Jump) ? 1.45f : 1f;
        public static float RefillMult => Has(Perk.Refill) ? 1.5f : 1f;
        public static float PayMult => Has(Perk.Pay) ? 1.15f : 1f;

        /// <summary>What something costs this crew.</summary>
        public static int Price(int cost) => Has(Perk.Discount) ? Mathf.RoundToInt(cost * 0.85f / 5f) * 5 : cost;
        static bool Has(Perk p) => Instance != null && Finds.Has(p, Instance.FindsOf);
        public static float SpeedMult => (1f + Suit(Stat.Walk)) * (Has(Perk.Speed) ? 1.1f : 1f);
        /// <summary>How much wider and harder every gun of yours works, with what the crew has found and what's going on.</summary>
        public static float WidthMult => (Has(Perk.Shine) ? 1.1f : 1f) * (Surging ? 1.2f : 1f);
        public static float PowerMult => (Has(Perk.Power) ? 1.1f : 1f) * (Has(Perk.Shine) ? 1.1f : 1f) * (Surging ? 2f : 1f);
        static float Suit(Stat s) => Armory.Sum(MyKit, Armory.Suit, s);

        // ---------- Money for the ship comes first ----------

        /// <summary>What the repairs that are left cost all together.</summary>
        public int NeededForShip
        {
            get
            {
                int sum = 0;
                var list = CrewData.Stations[Station].repairs;
                for (int i = 0; i < list.Length; i++) if (!IsRepaired(i)) sum += Price(list[i].cost);
                return sum;
            }
        }

        /// <summary>
        /// What one repair costs now. Once a station is as good as spotless, head office makes up the
        /// difference, so a crew can always leave.
        /// </summary>
        public int RepairPrice(int i)
        {
            int price = Price(CrewData.Stations[Station].repairs[i].cost);
            return NearlySpotless ? Mathf.Clamp(Bank, 0, price) : price;
        }
        public bool HeadOfficeHelps => NearlySpotless && !ShipReady && Bank < NeededForShip;

        /// <summary>From here on nobody has to hunt for the last speck to get away. FreeToSpend keeps what's missing small.</summary>
        bool NearlySpotless => toEarn.Value <= 0 || CleaningJob.Progress() >= 0.95f;

        /// <summary>The most you can spend here and still be sure of leaving, by cleaning no more than four fifths of what's left.</summary>
        public int FreeToSpend => ShipReady ? Bank : Mathf.Clamp(Bank + toEarn.Value * 4 / 5 - NeededForShip, 0, Bank);

        /// <summary>Would the terminal sell this to somebody with this kit? The same answer for the screen and the host.</summary>
        public Counter.No CanBuy(int item, in Locker kit, out string name, out int price, out int rank)
        {
            price = 0;
            if (!Counter.Find(item, kit, out name, out int cost, out rank, out var no)) return Counter.No.NoGun;
            price = Price(cost);
            if (no != Counter.No.None) return no;
            if (Rank < rank) return Counter.No.Rank;
            if (Bank < price) return Counter.No.Money;
            return price > FreeToSpend ? Counter.No.Ship : Counter.No.None;
        }

        void Awake()
        {
            finds = new NetworkList<long>();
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
                if (save.refund > 0) StartCoroutine(TellRefund());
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
            ForgetEvents();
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
            if (IsServer)
            {
                ServerWelcome();
                if (Time.time >= nextTick) { nextTick = Time.time + 1f; ServerTick(); }
                ServerEvents(Time.deltaTime);
            }
            Refresh();
            ShowEvents();
        }

        /// <summary>Shows the station the way things stand, if anything has changed.</summary>
        void Refresh()
        {
            int duck = (HasDuck ? 1 : 0) | (HasNeon ? 2 : 0);
            long seen = Closet(FindsHere);
            if (shownWorks >= 0 && shownTrash != trashGone.Value) StationRoot.Current.ShowTrash(shownTrash = trashGone.Value, false);
            if (shownWorks == works.Value && shownFinds == seen && shownDuck == duck) return;
            bool first = shownWorks < 0;
            shownWorks = works.Value;
            shownFinds = seen;
            shownDuck = duck;
            StationRoot.Current.Show(PowerOn, FusesFound, FusesIn, Lit ? 4 : BreakersThrown, Repairs, PartsFound, seen, duck, Seed, first, Blackout);
            if (first) StationRoot.Current.ShowTrash(shownTrash = trashGone.Value, true);
        }

        /// <summary>There is a gun in the closet for everyone: it's only gone from the rack once you have yours.</summary>
        long Closet(long found)
        {
            var gear = CrewData.Stations[Station].gear;
            for (int i = 0; i < gear.Length; i++)
                if (Locker.IsPersonal(gear[i].gear)) found = MyKit.Has(gear[i].gear) ? found | Finds.GearBit(i) : found & ~Finds.GearBit(i);
            return found;
        }

        /// <summary>Test hook (AutoTest, host only): money, ship parts and how clean Bay 7 has ever been.</summary>
        public void DevGift(int money, int parts, int permille)
        {
            if (!IsServer) return;
            bank.Value += money;
            works.Value |= parts << 24;
            save.stations[0].cleaned = Mathf.Max(save.stations[0].cleaned, permille);
            ServerTick();
            ServerCheckMissions();
            Save();
        }

#if UNITY_EDITOR
        // ---------- For filming the trailer ----------

        /// <summary>Puts everything the crew has done in a given state at once. The save file is the trailer's own.</summary>
        public void Stage(int station, int seed, int[] clean, bool power, int thrown, int repairs, long found, Locker kit, int money, int trash = 0, bool litter = false, bool parts = false, int rank = 0)
        {
            ServerNoEvent();
            ForgetEvents();
            stageParts = parts ? 0 : 63;
            foreach (var one in save.stations) one.cleaned = 0;
            var s = save.stations[station];
            s.cleaned = rank * Armory.PermillePerRank;
            s.parts = stageParts;
            s.trashGone = litter ? 0L : ~0L;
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
            works.Value = 0;
            StageWorks(power, thrown, repairs);
            career.Value = s.cleaned;
            if (members.ContainsKey(NetworkManager.ServerClientId)) { ServerSetKit(NetworkManager.ServerClientId, kit); ServerSetTrash(NetworkManager.ServerClientId, trash); }
            int now = seed * 8 + station;
            bool same = place.Value == now;
            appliedPlace = -1;
            place.Value = now; // applies it, unless it was there already
            if (same) ApplyPlace();
            shownWorks = -1;
            trashGone.Value = s.trashGone;
            nextLitter = Time.time + 1000f; // nobody drops anything while the camera runs
            Refresh();
        }

        /// <summary>A random event without its warning, and it goes on until the next shot.</summary>
        public void StageEvent(Happening e)
        {
            ServerPhase(e, Phase.On);
            stageLeft = 1000f;
        }

        /// <summary>Breakers, power and repairs, with the lights and sounds that go with a change.</summary>
        public void StageWorks(bool power, int thrown, int repairs) =>
            works.Value = Pack(AllFuses, AllFuses, power ? 0 : thrown, power, repairs, stageParts | PartsFound);
        int stageParts = 63;
#endif

        // ---------- Who's here and what they own (host) ----------

        /// <summary>Gives everyone who has just joined the things they own.</summary>
        void ServerWelcome()
        {
            foreach (var c in NetworkManager.ConnectedClientsList)
            {
                if (members.ContainsKey(c.ClientId) || c.PlayerObject == null) continue;
                MemberSave m = null;
                if (c.ClientId == NetworkManager.ServerClientId) m = new MemberSave { locker = save.locker };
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
                ServerSetKit(c.ClientId, WithOldGear(m.locker.Open()));
                ServerSetTrash(c.ClientId, m.locker.trash);
            }
            if (members.Count <= NetworkManager.ConnectedClientsList.Count) return;
            var gone = new List<ulong>();
            foreach (var id in members.Keys) if (!NetworkManager.ConnectedClients.ContainsKey(id)) gone.Add(id);
            foreach (var id in gone) members.Remove(id); // their things stay in the save
        }

        /// <summary>Gear from the closets of earlier stations, so nobody arrives without a gun.</summary>
        Locker WithOldGear(Locker kit)
        {
            for (int s = 0; s < Station; s++)
                foreach (var g in CrewData.Stations[s].gear) if (Locker.IsPersonal(g.gear)) kit = kit.WithGear(g.gear);
            return kit;
        }

        void ServerSetKit(ulong client, Locker kit)
        {
            members[client].locker.Put(kit);
            var p = PlayerOf(client);
            if (p != null) p.ServerSetKit(kit.AsKnown());
        }

        void ServerSetTrash(ulong client, int pieces)
        {
            members[client].locker.trash = pieces;
            var p = PlayerOf(client);
            if (p != null) p.ServerSetTrash(pieces);
        }

        JanitorPlayer PlayerOf(ulong client) =>
            NetworkManager.ConnectedClients.TryGetValue(client, out var c) && c.PlayerObject != null ? c.PlayerObject.GetComponent<JanitorPlayer>() : null;

        // ---------- Once a second (host) ----------

        void ServerTick()
        {
            var s = save.stations[Station];
            s.cleaned = Mathf.Max(s.cleaned, Mathf.FloorToInt(CleaningJob.Progress() * 1000f));
            int sum = 0;
            foreach (var one in save.stations) sum += one.cleaned;
            career.Value = sum;
            ServerCountEarnings();

            // Trash comes back after a while, so there's always some to find.
            var piles = StationRoot.Current.trash;
            if (Time.time < nextLitter || piles.Length == 0) return;
            nextLitter = Time.time + 40f;
            if (BitCount(trashGone.Value) < piles.Length * 0.4f) return;
            for (int tries = 0; tries < 20; tries++)
            {
                int i = UnityEngine.Random.Range(0, piles.Length);
                if ((trashGone.Value & (1L << i)) == 0) continue;
                bool seen = false;
                foreach (var c in NetworkManager.ConnectedClientsList)
                    seen |= c.PlayerObject != null && Vector3.Distance(c.PlayerObject.transform.position, piles[i].transform.position) < 8f;
                if (seen) continue;
                trashGone.Value &= ~(1L << i);
                Save();
                return;
            }
        }

        /// <summary>What's left to earn here for certain: everything that's still dirty. The bonus for all of it doesn't count.</summary>
        void ServerCountEarnings()
        {
            int left = 0;
            foreach (var d in CleaningJob.Surfaces) if (!d.IsComplete) left += CleaningJob.SurfacePay(d);
            toEarn.Value = CleaningJob.IsComplete ? 0 : left;
        }

        /// <summary>Stations cleaned before there were ranks: work out how clean they were left.</summary>
        void ServerCountOldWork()
        {
            for (int i = 0; i < save.stations.Length && i < StationRoot.All.Length; i++)
            {
                var s = save.stations[i];
                if (s.cleaned > 0 || s.clean.Length == 0) continue;
                var clean = new HashSet<int>(s.clean);
                float all = 0f, done = 0f;
                foreach (var d in StationRoot.All[i].GetComponentsInChildren<DirtMaskSurface>(true))
                {
                    all += d.Area;
                    if (clean.Contains(d.surfaceId)) done += d.Area;
                }
                s.cleaned = all > 0f ? Mathf.FloorToInt(done / all * 1000f) : 0;
            }
        }

        System.Collections.IEnumerator TellRefund()
        {
            yield return new WaitForSeconds(3f);
            Tell(Cue.Purchase, $"The workshop has new parts. Your old upgrades were paid back: {save.refund} cr.");
            save.refund = 0;
            Save();
        }

        // ---------- Requests from any player ----------

        public void RequestBuy(int item) => BuyRpc(item, Me);
        public void RequestUse(Interactable.Kind kind, int index) => UseRpc((int)kind, index, Me);
        public void RequestRepair(int index) => RepairRpc(index, Me);
        public void RequestTravel(int station) => TravelRpc(station, Me);
        public void RequestFeed(Wardrobe.Shelf shelf, int index) => FeedRpc((int)shelf, index, Me);
        public void RequestWear(int look, int costume) => WearRpc(look, costume);
        static string Me => JanitorPlayer.Local != null ? JanitorPlayer.Local.PlayerName : "";

        static string Who(FixedString32Bytes who) => GameUI.Solo ? "You" : who.ToString();

        [Rpc(SendTo.Server)]
        void BuyRpc(int item, FixedString32Bytes who, RpcParams from = default)
        {
            ulong buyer = from.Receive.SenderClientId;
            if (!TerminalOnline || !members.TryGetValue(buyer, out var m)) return;
            ServerCountEarnings(); // to the last credit, not a second old
            var kit = m.locker.Open();
            if (CanBuy(item, kit, out string name, out int price, out _) != Counter.No.None) return;
            bank.Value -= price;
            ServerSetKit(buyer, Counter.Add(item, kit));
            Tell(Cue.Purchase, $"{Who(who)} bought {(item >= 100 && item < 200 ? "the " : "")}{name}.");
            Save();
        }

        /// <summary>Feeds the box monster. It keeps the trash, and you keep what you picked.</summary>
        [Rpc(SendTo.Server)]
        void FeedRpc(int shelf, int index, FixedString32Bytes who, RpcParams from = default)
        {
            ulong buyer = from.Receive.SenderClientId;
            var on = (Wardrobe.Shelf)shelf;
            if (!members.TryGetValue(buyer, out var m) || shelf < 0 || shelf > 2 || index < 0 || index >= Wardrobe.Count(on)) return;
            int price = Wardrobe.Price(on, index);
            if (price <= 0 || m.locker.trash < price) return;
            ServerSetTrash(buyer, m.locker.trash - price);
            Tell(Cue.Fed, $"{CrewData.Stations[Station].monster.name} ate {price} pieces of trash and gave {(GameUI.Solo ? "you" : who.ToString())} {Wardrobe.Name(on, index)}!");
            SoldRpc(shelf, index, RpcTarget.Single(buyer, RpcTargetUse.Temp));
            Save();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void SoldRpc(int shelf, int index, RpcParams to = default)
        {
            Wardrobe.Unlock((Wardrobe.Shelf)shelf, index);
            GameUI.OnSold((Wardrobe.Shelf)shelf, index);
        }

        [Rpc(SendTo.Server)]
        void WearRpc(int look, int costume, RpcParams from = default)
        {
            var p = PlayerOf(from.Receive.SenderClientId);
            if (p != null && CrewDoor.Change(from.Receive.SenderClientId, look, costume)) p.ServerSeat();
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
            if (what == Interactable.Kind.Part || what == Interactable.Kind.Trash || what == Interactable.Kind.Incinerator)
            {
                ServerUseLitter(what, index, who, from.Receive.SenderClientId);
                return;
            }
            if (what == Interactable.Kind.Rock) { ServerTakeRock(index, who); return; }
            if (PowerOn)
            {
                if (Blackout && what == Interactable.Kind.Breaker) ServerResetBreaker(index, who);
                return;
            }
            switch (what)
            {
                case Interactable.Kind.Fuse:
                    if (index < 0 || index >= FuseCount || (found & (1 << index)) != 0) return;
                    found |= 1 << index;
                    works.Value = Pack(found, fitted, thrown, false, Repairs, PartsFound);
                    int have = BitCount(found);
                    Tell(Cue.Pickup, have < FuseCount ? $"{Who(who)} found a fuse. That makes {have} of {FuseCount}." : $"{Who(who)} found the last fuse. They go in the generator.");
                    break;

                case Interactable.Kind.FuseBox:
                    if (found == fitted) return;
                    fitted = found;
                    works.Value = Pack(found, fitted, 0, false, Repairs, PartsFound);
                    Tell(Cue.Clunk, fitted == AllFuses ? "All the fuses are in. Now for the breakers." : $"{BitCount(fitted)} of {FuseCount} fuses fitted.");
                    break;

                case Interactable.Kind.Breaker:
                    if (fitted != AllFuses) { Tell(Cue.Clunk, "Nothing happens. The generator still needs fuses."); return; }
                    if (index < 0 || index >= BreakerOrder.Length || Array.IndexOf(BreakerOrder, index) < thrown) return; // already thrown
                    if (BreakerOrder[thrown] != index)
                    {
                        works.Value = Pack(found, fitted, 0, false, Repairs, PartsFound);
                        Tell(Cue.Wrong, "Wrong breaker! They all snapped back to off.");
                        return;
                    }
                    thrown++;
                    bool on = thrown == BreakerOrder.Length;
                    works.Value = Pack(found, fitted, on ? 0 : thrown, on, Repairs, PartsFound);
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
            long now = FindsHere;
            if (what == Interactable.Kind.Chart)
            {
                if (Lit || ChartWiped) return;
                finds[Station] = now | Finds.ChartWiped;
                Tell(Cue.Wipe, "You can read the start-up chart now. Your sleeve will never be the same.");
            }
            else if (what == Interactable.Kind.Gear)
            {
                if (!PowerOn || index < 0 || index >= def.gear.Length || !members.TryGetValue(user, out var m)) return;
                var gear = def.gear[index].gear;
                if (Locker.IsPersonal(gear) ? m.locker.Open().Has(gear) : Finds.HasGear(now, index)) return;
                if (Locker.IsPersonal(gear)) ServerSetKit(user, m.locker.Open().WithGear(gear));
                finds[Station] = now | Finds.GearBit(index);
                Tell(Cue.Gear, $"{Who(who)} picked up the {def.gear[index].name}!");
            }
            else ServerSecretStep(index / 4, index % 4);
            ServerCheckMissions();
            Save();
        }

        /// <summary>Things lying on the floor: parts for the ship, and trash.</summary>
        void ServerUseLitter(Interactable.Kind what, int index, FixedString32Bytes who, ulong user)
        {
            if (!members.TryGetValue(user, out var m)) return;
            if (what == Interactable.Kind.Part)
            {
                if (index < 0 || index >= PartCount || HasPart(index)) return;
                works.Value |= 1 << (24 + index);
                int have = BitCount(PartsFound), repair = index / CrewData.PartsPerRepair;
                Tell(Cue.Part, $"{Who(who)} found the {PartName(index)}. " + (HasPartsFor(repair) ? $"You have all you need to {Lower(CrewData.Stations[Station].repairs[repair].name)}." : $"That makes {have} of {PartCount} parts."));
                ServerCheckMissions();
            }
            else if (what == Interactable.Kind.Trash)
            {
                var piles = StationRoot.Current.trash;
                if (index < 0 || index >= piles.Length || (trashGone.Value & (1L << index)) != 0) return;
                trashGone.Value |= 1L << index;
                ServerSetTrash(user, m.locker.trash + piles[index].pieces);
            }
            else
            {
                int burn = Mathf.Min(m.locker.trash, CrewData.BurnAtOnce);
                if (!Lit || burn <= 0) return;
                ServerSetTrash(user, m.locker.trash - burn);
                bank.Value += burn * CrewData.BurnPay;
                Tell(Cue.Burn, $"{Who(who)} burned {burn} {(burn == 1 ? "piece" : "pieces")} of trash for {burn * CrewData.BurnPay} cr.");
            }
            Save();
        }

        static string Lower(string s) => char.ToLowerInvariant(s[0]) + s.Substring(1);

        void ServerSecretStep(int secret, int step)
        {
            var def = CrewData.Stations[Station];
            if (secret < 0 || secret >= def.secrets.Length || step < 0 || step >= def.secrets[secret].steps) return;
            long now = FindsHere, next = now | Finds.StepBit(secret, step);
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
            if (index < 0 || index >= list.Length || IsRepaired(index) || !HasPartsFor(index)) return;
            ServerCountEarnings();
            int price = RepairPrice(index);
            if (bank.Value < price) return;
            bank.Value -= price;
            works.Value |= 1 << (16 + index);
            Tell(Cue.Repair, $"Ship repair done: {Lower(list[index].name)}.");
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
            if (!ShipReady || station < 0 || station > unlocked.Value || station == Station || flying) return;
            StartCoroutine(ServerFly(station));
        }

        bool flying;

        /// <summary>Everybody watches the trip. The station changes while their screens are still black.</summary>
        System.Collections.IEnumerator ServerFly(int station)
        {
            flying = true;
            Tell(Cue.TakeOff, "");
            Save();
            FlyRpc(Station, station, !Visited(station));
            yield return new WaitForSecondsRealtime(0.25f);
            ServerGoTo(station);
            flying = false;
        }

        /// <summary>The ship leaves: from, to, and whether it's the first time. GameUI plays the story.</summary>
        public static event Action<int, int, bool> Flew;

        [Rpc(SendTo.Everyone)]
        void FlyRpc(int from, int to, bool first) => Flew?.Invoke(from, to, first);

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
            works.Value = Pack(s.fusesFound, s.fusesIn, 0, s.power, s.repairs, s.parts);
            trashGone.Value = s.trashGone;
            ServerNoEvent();
            place.Value = save.seed * 8 + station;
            finds[station] = s.finds | Finds.BeenHere;
            foreach (var id in new List<ulong>(members.Keys)) ServerSetKit(id, WithOldGear(members[id].locker.Open()));
            ApplyPlace(); // the host applies right away; clients follow from the value
            ServerCountOldWork();
            ServerTick();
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
            s.power = PowerOn; // a power cut isn't saved: the lights are on when you come back
            s.repairs = Repairs;
            s.parts = PartsFound;
            s.trashGone = trashGone.Value;
            for (int i = 0; i < save.stations.Length && i < finds.Count; i++) save.stations[i].finds = finds[i];
            var clean = new List<int>();
            foreach (var d in CleaningJob.Surfaces) if (d.IsComplete) clean.Add(d.surfaceId);
            s.clean = clean.ToArray();
            CrewSave.Save(save);
        }
    }
}
