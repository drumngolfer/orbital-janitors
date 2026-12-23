using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>Something you can press E on. What it does is decided by CrewState (and GameUI for screens).</summary>
    public class Interactable : MonoBehaviour
    {
        public enum Kind { Fuse, FuseBox, Breaker, Terminal, Ship, Chart, Lock, Gear, Secret }

        public Kind kind;
        [Tooltip("Which one. For secrets: secret * 4 + step.")]
        public int index;
        [Tooltip("What the prompt says (gear and secrets).")]
        public string prompt;
        public float range = 2.6f;

        static readonly System.Collections.Generic.List<Interactable> all = new System.Collections.Generic.List<Interactable>();
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>The one you're looking at from close enough, or null.</summary>
        public static Interactable Find(Transform eye)
        {
            Interactable best = null;
            float score = 0.8f; // how directly you must look at it
            foreach (var i in all)
            {
                Vector3 d = i.transform.position - eye.position;
                float dist = d.magnitude;
                if (dist > i.range) continue;
                float s = Vector3.Dot(eye.forward, d / Mathf.Max(dist, 0.01f)) + (i.kind == Kind.Ship ? 0.12f : 0f);
                if (s > score && !i.Hidden(eye.position)) { score = s; best = i; }
            }
            return best;
        }

        /// <summary>Small things don't work through walls and doors.</summary>
        bool Hidden(Vector3 eye) => (kind == Kind.Fuse || kind == Kind.Gear || kind == Kind.Secret || kind == Kind.Chart)
            && Physics.Linecast(eye, Vector3.MoveTowards(transform.position, eye, 0.35f), JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore);

        /// <summary>What the prompt says, and whether E would do anything.</summary>
        public string Prompt(CrewState crew, out bool usable)
        {
            usable = true;
            switch (kind)
            {
                case Kind.Fuse: return "Take the fuse";
                case Kind.FuseBox:
                    int loose = CrewState.BitCount(crew.FusesFound & ~crew.FusesIn), fitted = CrewState.BitCount(crew.FusesIn);
                    if (loose > 0) return loose == 1 ? "Fit the fuse" : $"Fit {loose} fuses";
                    usable = false;
                    return crew.PowerOn ? "The generator is running" : fitted == CrewState.FuseCount ? "Fuses fitted. Throw the breakers in the right order" : $"Needs {CrewState.FuseCount} fuses ({fitted} fitted). Have a look around the station";
                case Kind.Breaker:
                    usable = !crew.PowerOn;
                    return crew.PowerOn ? "The generator is running" : $"Throw the {CrewData.BreakerNames[index]} breaker";
                case Kind.Terminal:
                    usable = crew.TerminalOnline;
                    return usable ? "Buy upgrades" : !crew.TerminalClean && !crew.PowerOn ? "Upgrade terminal: filthy, and it has no power"
                        : crew.TerminalClean ? "Upgrade terminal: clean, but it has no power" : "Upgrade terminal: too filthy to use. Clean it";
                case Kind.Chart: return "Wipe the chart with your sleeve";
                case Kind.Lock:
                    usable = false;
                    return "Electric lock: it needs power to open";
                case Kind.Gear:
                    usable = crew.PowerOn;
                    return usable ? prompt : "Locked in. The door needs power";
                case Kind.Secret: return prompt;
                default: return crew.ShipReady ? "Fly somewhere" : "Repair the ship";
            }
        }
    }
}
