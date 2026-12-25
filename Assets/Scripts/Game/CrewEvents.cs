using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>What can go wrong (or right) on a station by itself. Only on stations with `events` in CrewData.</summary>
    public enum Happening { None, Blackout, Gravity, Surge, Meteors }

    /// <summary>
    /// Random events. The host picks one every few minutes once the power is on, warns everybody first, and
    /// ends it. A power cut lasts until somebody has reset the breakers; the others stop by themselves.
    /// They come from a shuffled bag, so a crew sees every kind before one comes back.
    /// </summary>
    public partial class CrewState
    {
        public enum Phase { Quiet, Warning, On, Ending }

        class EventDef
        {
            public float warning, on, ending;
            public string name, warn, now;
        }

        // Times in seconds. on = 0: until somebody fixes it.
        static readonly EventDef[] Events =
        {
            null,
            new EventDef { name = "Power Cut", warning = 5f, on = 0f,
                warn = "The lights are flickering, and that is never a good sign.", now = "The breakers have tripped. Throw them again in the {0}." },
            new EventDef { name = "Gravity Failure", warning = 7f, on = 40f, ending = 5f,
                warn = "The gravity is about to switch itself off. Hold on to your bucket.", now = "The gravity is off. Look where you want to go, and push {jump} to float up." },
            new EventDef { name = "Pressure Surge", warning = 4f, on = 40f,
                warn = "The water pumps are making a very excited noise.", now = "The pumps have gone wild. Your guns clean twice as hard until they calm down." },
            new EventDef { name = "Meteor Shower", warning = 7f, on = 16f,
                warn = "Meteors are heading for the station. Mind your head.", now = "Rocks are coming through the roof. Pick them up, because head office buys them." },
        };

        /// <summary>Minutes and a bit: the first one comes sooner, so you know what you're in for.</summary>
        const float FirstGap = 100f, ShortestGap = 170f, LongestGap = 280f;

        readonly NetworkVariable<int> happening = new NetworkVariable<int>();   // Happening, then Phase from bit 4
        readonly NetworkVariable<int> rocks = new NetworkVariable<int>();       // a bit per space rock lying about

        public Happening Event => (Happening)(happening.Value & 15);
        public Phase EventPhase => (Phase)(happening.Value >> 4);
        public string EventName => Event == Happening.None ? "" : Events[(int)Event].name;
        public string EventText => Event == Happening.None ? "" : EventPhase == Phase.Warning ? Events[(int)Event].warn
            : EventPhase == Phase.Ending ? "The gravity is coming back. Find something soft to land on."
            : string.Format(Events[(int)Event].now.Replace("{jump}", "{{jump}}"), CrewData.Stations[Station].powerRoom);
        /// <summary>1 when a stage has just begun, 0 when it's over. Stays at 1 for as long as it takes.</summary>
        public float EventLeft
        {
            get
            {
                if (Event == Happening.None) return 0f;
                float all = Length(Event, EventPhase);
                return all <= 0f ? 1f : Mathf.Clamp01(1f - (Time.time - stageSince) / all);
            }
        }

        /// <summary>0 on your feet, 1 floating. It comes back slowly, so nobody drops like a stone.</summary>
        public static float Weightless { get; private set; }
        public static bool Surging => Instance != null && Instance.Event == Happening.Surge && Instance.EventPhase == Phase.On;
        /// <summary>How hard the station is shaking, 0 to 1.</summary>
        public static float Shaking { get; private set; }

        static float Length(Happening e, Phase s)
        {
            var d = Events[(int)e];
            return s == Phase.Warning ? d.warning : s == Phase.On ? d.on : s == Phase.Ending ? d.ending : 0f;
        }

        // ---------- The host decides ----------

        float untilNext = FirstGap, stageLeft;
        readonly List<Happening> bag = new List<Happening>();

        void ServerNoEvent()
        {
            happening.Value = 0;
            rocks.Value = 0;
            untilNext = FirstGap;
        }

        void ServerEvents(float dt)
        {
            if (Event == Happening.None)
            {
                if (!CrewData.Stations[Station].events || !GameSettings.StationEvents || !PowerOn || IntroDirector.Busy) return;
                if ((untilNext -= dt) > 0f) return;
                if (bag.Count == 0)
                {
                    bag.AddRange(new[] { Happening.Blackout, Happening.Gravity, Happening.Surge, Happening.Meteors });
                    for (int i = bag.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (bag[i], bag[k]) = (bag[k], bag[i]); }
                }
                var next = bag[bag.Count - 1];
                bag.RemoveAt(bag.Count - 1);
                ServerPhase(next, Phase.Warning);
                return;
            }
            if (Length(Event, EventPhase) <= 0f) return; // waiting for somebody to fix it
            if ((stageLeft -= dt) > 0f) return;
            if (EventPhase == Phase.Warning) ServerPhase(Event, Phase.On);
            else if (EventPhase == Phase.On && Events[(int)Event].ending > 0f) ServerPhase(Event, Phase.Ending);
            else ServerEventOver();
        }

        void ServerPhase(Happening e, Phase s)
        {
            happening.Value = (int)e | (int)s << 4;
            stageLeft = Length(e, s);
            if (s == Phase.Warning) Tell(Cue.Alarm, "");
            if (s != Phase.On) return;
            switch (e)
            {
                case Happening.Blackout:
                    works.Value = (works.Value & ~(15 << 8)) | BlackoutBit;
                    Tell(Cue.PowerCut, "");
                    break;
                case Happening.Gravity: Tell(Cue.Float, ""); break;
                case Happening.Surge: Tell(Cue.Surge, ""); break;
                case Happening.Meteors: ServerRocks(); Tell(Cue.Meteors, ""); break;
            }
        }

        void ServerEventOver()
        {
            happening.Value = 0;
            untilNext = Random.Range(ShortestGap, LongestGap);
        }

        /// <summary>Starts one now, or stops whatever is going on (test hook).</summary>
        public void DevEvent(string what)
        {
            if (!IsServer) return;
            if (Blackout) works.Value &= ~BlackoutBit;
            happening.Value = 0;
            if (System.Enum.TryParse(what, true, out Happening e) && e != Happening.None) ServerPhase(e, Phase.Warning);
            else ServerEventOver();
        }

        /// <summary>Straight to a station, whatever the ship is missing (test hook).</summary>
        public void DevStation(int n)
        {
            if (!IsServer || flying || n == Station) return;
            unlocked.Value = Mathf.Max(unlocked.Value, n);
            ServerGoTo(n); // no story
        }

        /// <summary>Breakers again, in the same order as before.</summary>
        void ServerResetBreaker(int index, FixedString32Bytes who)
        {
            int thrown = BreakersThrown;
            if (index < 0 || index >= BreakerOrder.Length || System.Array.IndexOf(BreakerOrder, index) < thrown) return;
            bool right = BreakerOrder[thrown] == index;
            thrown = right ? thrown + 1 : 0;
            bool on = thrown == BreakerOrder.Length;
            works.Value = (works.Value & ~(15 << 8 | (on ? BlackoutBit : 0))) | (on ? 0 : thrown << 8);
            if (!right) Tell(Cue.Wrong, "Wrong breaker! They all snapped back to off.");
            else if (!on) Tell(Cue.Clunk, "");
            else
            {
                Tell(Cue.PowerOn, $"{Who(who)} got the power back on. Nobody mention the kettle.");
                ServerEventOver();
            }
        }

        // ---------- Space rocks ----------

        /// <summary>Half of them land near somebody, so there's always something to run after.</summary>
        void ServerRocks()
        {
            var spots = StationRoot.Current.rocks;
            var free = new List<int>();
            for (int i = 0; i < spots.Length; i++) if ((rocks.Value & (1 << i)) == 0) free.Add(i);
            var near = Vector3.zero;
            var crew = NetworkManager.ConnectedClientsList;
            var one = crew.Count > 0 ? crew[Random.Range(0, crew.Count)].PlayerObject : null;
            if (one != null) near = one.transform.position;
            free.Sort((a, b) => (spots[a].transform.position - near).sqrMagnitude.CompareTo((spots[b].transform.position - near).sqrMagnitude));
            int now = rocks.Value;
            for (int n = 0; n < 8 && free.Count > 0; n++)
            {
                int k = n < 4 ? 0 : Random.Range(0, free.Count);
                now |= 1 << free[k];
                free.RemoveAt(k);
            }
            rocks.Value = now;
        }

        void ServerTakeRock(int index, FixedString32Bytes who)
        {
            if (index < 0 || index > 30 || (rocks.Value & (1 << index)) == 0) return;
            rocks.Value &= ~(1 << index);
            bank.Value += CrewData.RockPay;
            Tell(Cue.Rock, $"{Who(who)} picked up a space rock. Head office paid {CrewData.RockPay} cr for it.");
            Save();
        }

        // ---------- Everybody sees it ----------

        int shownHappening;
        float stageSince;

        void ShowEvents()
        {
            if (shownHappening != happening.Value) { shownHappening = happening.Value; stageSince = Time.time; }
            bool on = EventPhase == Phase.On;
            float want = Event == Happening.Gravity && on ? 1f : 0f;
            Weightless = Mathf.MoveTowards(Weightless, want, Time.deltaTime / (want > 0f ? 1.2f : Events[(int)Happening.Gravity].ending));
            float shake = Event == Happening.Meteors && on ? 0.35f + 0.65f * Mathf.PerlinNoise(Time.time * 1.7f, 4f) : Event == Happening.Blackout && EventPhase == Phase.Warning ? 0.12f : 0f;
            Shaking = Mathf.MoveTowards(Shaking, shake * Mathf.Min(1f, EventLeft * 5f), Time.deltaTime * 2f);
            StationRoot.Current.ShowRocks(rocks.Value);
            StationRoot.Current.Flicker = EventPhase == Phase.Warning && Event == Happening.Blackout ? 1f : Shaking * 0.5f;
        }

        static void ForgetEvents() => Weightless = Shaking = 0f;
    }
}
