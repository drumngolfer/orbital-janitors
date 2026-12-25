using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// One space station in the scene. Only the one you're on is switched on. Holds everything the
    /// game needs to know about it, and shows the state of its power, puzzle and ship.
    /// Filled in by the setup tool.
    /// </summary>
    public class StationRoot : MonoBehaviour
    {
        [Serializable] public struct Room { public string name; public Bounds bounds; }
        [Serializable] public struct View { public string name; public Vector3 from, at; public float fov; }

        public int index;
        public Transform spawn;
        public Room[] rooms;
        public View menuView;
        public View[] photoSpots;       // for test screenshots
        public Transform rookieSpot;

        [Header("Power")]
        public Renderer[] lamps;        // glow when the power is on
        public Material lampOn, lampOff;
        public Light[] mainLights;
        public Light[] emergencyLights;
        public Transform[] spinners;    // turn when the power is on
        public Transform[] doors;       // slide up when the power is on
        public GameObject[] neons = new GameObject[0]; // coloured tubes, only there while they glow
        public float doorTravel = 3.2f;
        public Color ambientOn = Color.gray, ambientOff = Color.gray;
        public AudioSource generator;

        [Header("Puzzle")]
        public Interactable[] fuseSpots; // more spots than fuses; the seed picks which are used
        public GameObject[] fittedFuses;
        public Transform[] levers;
        public DirtMaskSurface orderChart;
        public Texture2D[] orderPictures;

        public Interactable chartWipe;

        [Header("Closet and secrets")]
        public Interactable closetLock;
        public Renderer lockLight;
        public Material lockShut, lockOpen;
        public GameObject[] gear;       // on the rack until somebody takes it
        public GameObject shipDuck, shipNeon;
        public SecretSpot[] secrets;    // same order as in CrewData

        [Header("Lying about")]
        public Interactable[] trash;    // at most 60; a bit each in the save, so only ever add at the end
        [Tooltip("One per ship part. The seed decides which of the hiding places each ends up in.")]
        public Interactable[] partItems;
        public Transform[] partSpots;
        [Tooltip("Where the flames come out.")]
        public Transform incinerator;
        public BoxMonster monster;
        [Tooltip("Where meteors can land (stations with events). At most 30.")]
        public SpaceRock[] rocks = new SpaceRock[0];
        [Tooltip("The ship on its pad, which steps aside for the landing in the story.")]
        public GameObject ship;

        [Header("Terminal and ship")]
        public DirtMaskSurface terminal;
        public Renderer terminalScreen;
        public Material screenOn, screenOff;
        [Tooltip("Shown until that repair is done / shown once it is.")]
        public GameObject[] brokenParts, repairedParts;

        public static StationRoot Current { get; private set; }
        public static StationRoot[] All { get; private set; } = new StationRoot[0];

        /// <summary>Called when the lights come on during play (not when loading).</summary>
        public static event Action PoweredUp;

        /// <summary>The generator has been started / the lights are on now (not during a power cut).</summary>
        public bool Power { get; private set; }
        public bool Lit { get; private set; }
        /// <summary>0 to 1: how badly the lights stutter.</summary>
        [NonSerialized] public float Flicker;
        float shownFlicker;
        float level;                    // 0 dark, 1 lit
        int thrown, seed;
        float[] mainPower, emergencyPower, doorY;
        Quaternion[] leverRest;

        public static void Activate(int index)
        {
            if (All.Length == 0 || All[0] == null)
            {
                All = FindObjectsByType<StationRoot>(FindObjectsInactive.Include);
                Array.Sort(All, (a, b) => a.index.CompareTo(b.index));
            }
            foreach (var s in All) if (s.index != index) s.gameObject.SetActive(false);
            Current = All[index];
            Current.gameObject.SetActive(true);
        }

        void Awake()
        {
            mainPower = Array.ConvertAll(mainLights, l => l.intensity);
            emergencyPower = Array.ConvertAll(emergencyLights, l => l.intensity);
            doorY = Array.ConvertAll(doors, d => d.localPosition.y);
            leverRest = Array.ConvertAll(levers, l => l.localRotation);
        }

        void OnEnable()
        {
            if (generator == null) return;
            generator.clip = ProceduralAudio.GeneratorLoop;
            generator.loop = true;
            generator.volume = 0f;
            generator.Play();
        }

        /// <summary>Which room is this point in? Empty if none.</summary>
        public string RoomAt(Vector3 p)
        {
            foreach (var r in rooms) if (r.bounds.Contains(p)) return r.name;
            return "";
        }

        public void Show(bool power, int fusesFound, int fusesIn, int breakers, int repairs, int partsFound, long finds, int extras, int newSeed, bool instantly, bool blackout = false)
        {
            bool lit = power && !blackout, turned = lit != Lit;
            Power = power;
            Lit = lit;
            thrown = breakers;
            seed = newSeed;
            if (instantly) level = lit ? 1f : 0f;

            // Three of the hiding places get a fuse: every other one round the list, starting wherever the seed says (needs 5 spots or more).
            for (int i = 0; i < fuseSpots.Length; i++) fuseSpots[i].gameObject.SetActive(false);
            for (int f = 0; f < CrewState.FuseCount; f++)
            {
                var spot = fuseSpots[(seed + f * 2) % fuseSpots.Length];
                spot.index = f;
                spot.gameObject.SetActive((fusesFound & (1 << f)) == 0 && !power);
            }
            for (int i = 0; i < fittedFuses.Length; i++) fittedFuses[i].SetActive(power || (fusesIn & (1 << i)) != 0);
            orderChart.SetPicture(orderPictures[(seed + index * 5) % orderPictures.Length]);

            if ((finds & Finds.ChartWiped) != 0 && !orderChart.IsComplete) orderChart.SetSpotless();
            chartWipe.gameObject.SetActive(!lit && !orderChart.IsComplete);

            closetLock.gameObject.SetActive(!power);
            lockLight.sharedMaterial = power ? lockOpen : lockShut;
            for (int i = 0; i < gear.Length; i++) gear[i].SetActive(!Finds.HasGear(finds, i));
            shipDuck.SetActive((extras & 1) != 0);
            if (shipNeon != null) shipNeon.SetActive((extras & 2) != 0);
            for (int i = 0; i < secrets.Length; i++) secrets[i].Show(Finds.Steps(finds, i), Finds.Found(finds, index, i), instantly);

            if (instantly) HideParts();
            for (int i = 0; i < partItems.Length; i++) partItems[i].gameObject.SetActive((partsFound & (1 << i)) == 0);

            for (int i = 0; i < brokenParts.Length; i++) if (brokenParts[i] != null) brokenParts[i].SetActive((repairs & (1 << i)) == 0);
            for (int i = 0; i < repairedParts.Length; i++) if (repairedParts[i] != null) repairedParts[i].SetActive((repairs & (1 << i)) != 0);
            Light(instantly ? 1f : 0f);
            if (instantly) Settle(1000f);
            if (turned && !instantly) PoweredUp?.Invoke();
        }

        // ---------- Ship parts and trash ----------

        /// <summary>Deals the ship's parts out over the hiding places. Everybody with the same seed gets the same answer.</summary>
        void HideParts()
        {
            var rnd = new System.Random(seed * 13 + index * 7 + 5);
            var free = new System.Collections.Generic.List<Transform>(partSpots);
            foreach (var p in partItems)
            {
                int n = rnd.Next(free.Count);
                p.transform.SetPositionAndRotation(free[n].position, free[n].rotation);
                free.RemoveAt(n);
            }
        }

        /// <summary>The room a ship part is hiding in, for the hints.</summary>
        public string PartRoom(int i) => i < partItems.Length ? RoomAt(partItems[i].transform.position + Vector3.up * 0.1f) : "";

        public void ShowTrash(long gone, bool instantly)
        {
            for (int i = 0; i < trash.Length; i++)
            {
                bool here = (gone & (1L << i)) == 0;
                if (trash[i].gameObject.activeSelf == here) continue;
                trash[i].gameObject.SetActive(here);
                if (!here && !instantly && JuiceDirector.Instance != null) JuiceDirector.Instance.Glint(trash[i].transform.position);
            }
        }

        /// <summary>The meteors that are here, one after another on their way down.</summary>
        public void ShowRocks(int mask)
        {
            if (mask == shownRocks) return;
            int nth = 0;
            for (int i = 0; i < rocks.Length; i++)
            {
                bool here = (mask & (1 << i)) != 0, was = (shownRocks & (1 << i)) != 0;
                rocks[i].Show(here, here && !was ? 0.6f + 1.7f * nth++ : 0f);
            }
            shownRocks = mask;
        }
        int shownRocks;

        void Update()
        {
            float dt = Time.deltaTime;
            if (level != (Lit ? 1f : 0f))
            {
                level = Mathf.MoveTowards(level, Lit ? 1f : 0f, dt / (Lit ? 2.2f : 0.9f));
                Light(dt);
            }
            else if (Flicker > 0.02f || shownFlicker > 0f)
            {
                shownFlicker = Flicker > 0.02f ? Flicker : 0f;
                Light(dt);
            }
            foreach (var s in spinners) s.Rotate(0f, 260f * level * dt, 0f, Space.Self);
            Settle(dt);
            if (terminalScreen != null)
            {
                var want = Lit && terminal.IsComplete ? screenOn : screenOff;
                if (terminalScreen.sharedMaterial != want) terminalScreen.sharedMaterial = want;
            }
            if (generator != null) generator.volume = 0.5f * level * level;
        }

        /// <summary>Puts the light in the air back to this station's, after a story has been somewhere else.</summary>
        public void Relight() => Light(1f);

        /// <summary>For filming: the lights are already this far up.</summary>
        public void DevLights(float k) => level = k;

        /// <summary>Doors and breakers move towards where they belong.</summary>
        void Settle(float dt)
        {
            for (int i = 0; i < doors.Length; i++)
            {
                var p = doors[i].localPosition;
                p.y = Mathf.MoveTowards(p.y, doorY[i] + (Power ? doorTravel : 0f), dt * 1.6f);
                doors[i].localPosition = p;
            }
            var order = CrewData.BreakerOrders[(seed + index * 5) % CrewData.BreakerOrders.Length];
            for (int i = 0; i < levers.Length; i++)
            {
                bool on = Lit || Array.IndexOf(order, i) < thrown;
                levers[i].localRotation = Quaternion.RotateTowards(levers[i].localRotation, leverRest[i] * Quaternion.Euler(on ? 100f : 0f, 0f, 0f), 420f * dt);
            }
        }

        void Light(float dt)
        {
            // Old tubes: they stutter on the way up.
            float k = level;
            if (level > 0.05f && level < 0.95f) k *= Mathf.PerlinNoise(Time.time * 14f, 0.3f) > 0.42f ? 1f : 0.15f;
            if (shownFlicker > 0f && Mathf.PerlinNoise(Time.time * 11f, 7.7f) < 0.2f + 0.28f * shownFlicker) k *= 0.35f;
            for (int i = 0; i < mainLights.Length; i++) { mainLights[i].intensity = mainPower[i] * k; mainLights[i].enabled = k > 0.01f; }
            for (int i = 0; i < emergencyLights.Length; i++) { emergencyLights[i].intensity = emergencyPower[i] * (1f - level); emergencyLights[i].enabled = level < 0.99f; }
            var m = k > 0.4f ? lampOn : lampOff;
            foreach (var r in lamps) if (r.sharedMaterial != m) r.sharedMaterial = m;
            foreach (var n in neons) if (n.activeSelf != k > 0.4f) n.SetActive(k > 0.4f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambientOff, ambientOn, level) * new Color(0.95f, 1.02f, 1.12f);
            RenderSettings.ambientEquatorColor = Color.Lerp(ambientOff, ambientOn, level);
            RenderSettings.ambientGroundColor = Color.Lerp(ambientOff, ambientOn, level) * 0.6f;
        }
    }
}
