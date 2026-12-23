using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Everything cleanable on the station you're on, and how far along it is. Every player works
    /// this out locally from the same synced squirts; money lives on the host (CrewState).
    /// </summary>
    public static class CleaningJob
    {
        /// <summary>Something just became spotless from spraying (not from catching up on join).</summary>
        public static event Action<DirtMaskSurface> SurfaceCompleted;

        /// <summary>The whole station is spotless.</summary>
        public static event Action StationCompleted;

        /// <summary>A station was (re)loaded: its dirt is in place.</summary>
        public static event Action StationApplied;

        static readonly Dictionary<int, DirtMaskSurface> surfaces = new Dictionary<int, DirtMaskSurface>();

        public static IEnumerable<DirtMaskSurface> Surfaces => surfaces.Values;

        /// <summary>Index into CrewData.Stations, or -1.</summary>
        public static int Station { get; private set; } = -1;
        public static StationDef Def => Station >= 0 ? CrewData.Stations[Station] : null;
        public static int Seed { get; private set; }

        public static void Register(DirtMaskSurface s)
        {
            if (surfaces.TryGetValue(s.surfaceId, out var existing) && existing != s)
                Debug.LogWarning($"Duplicate surfaceId {s.surfaceId} on '{s.name}' and '{existing.name}'. Re-run Orbital Janitors > Rebuild Prototype Scene.");
            surfaces[s.surfaceId] = s;
        }

        public static void Unregister(DirtMaskSurface s)
        {
            if (surfaces.TryGetValue(s.surfaceId, out var existing) && existing == s) surfaces.Remove(s.surfaceId);
        }

        public static bool TryGet(int id, out DirtMaskSurface s) => surfaces.TryGetValue(id, out s);

        /// <summary>Water lands here: washes every surface within reach of it.</summary>
        public static long Splat(Vector3 point, float radius, float strength, out Color grime)
        {
            long total = 0, most = 0;
            grime = Color.gray;
            float r2 = radius * radius + 0.1f;
            hit.Clear();
            foreach (var s in surfaces.Values)
                if (!s.IsComplete && s.Bounds.SqrDistance(point) < r2) hit.Add(s);
            foreach (var s in hit) // separate pass: finishing one can fire events
            {
                long removed = s.Splat(point, radius, strength);
                total += removed;
                if (removed > most) { most = removed; grime = s.GrimeColor; }
            }
            return total;
        }
        static readonly List<DirtMaskSurface> hit = new List<DirtMaskSurface>();

        public static int SurfacePay(DirtMaskSurface s) =>
            Mathf.Max(1, Mathf.RoundToInt(s.CreditsWhenClean * (Def != null ? Def.payMultiplier : 1f) * CrewState.PayMult));

        /// <summary>Share of the station that's clean, by area. Pass a room for just that room.</summary>
        public static float Progress(string room = null)
        {
            float total = 0f, clean = 0f;
            foreach (var s in surfaces.Values)
            {
                if (room != null && s.room != room) continue;
                total += s.Area;
                clean += s.Area * s.Clean01;
            }
            return total > 0f ? clean / total : 0f;
        }

        public static int SurfaceCount => surfaces.Count;

        public static int SurfacesDone
        {
            get
            {
                int n = 0;
                foreach (var s in surfaces.Values) if (s.IsComplete) n++;
                return n;
            }
        }

        public static bool IsComplete => surfaces.Count > 0 && SurfacesDone == surfaces.Count;

        /// <summary>What's still dirty, cleanest first. Pass a room for just that room.</summary>
        public static List<DirtMaskSurface> Remaining(string room = null)
        {
            var list = new List<DirtMaskSurface>();
            foreach (var s in surfaces.Values) if (!s.IsComplete && (room == null || s.room == room)) list.Add(s);
            list.Sort((a, b) => b.Clean01.CompareTo(a.Clean01));
            return list;
        }

        internal static void NotifyCompleted(DirtMaskSurface s)
        {
            SurfaceCompleted?.Invoke(s);
            if (IsComplete) StationCompleted?.Invoke();
        }

        /// <summary>Switches to a station and fills in its dirt, minus what's already been cleaned.</summary>
        public static void Apply(int station, int seed, ICollection<int> alreadyClean)
        {
            StationRoot.Activate(station);
            Station = station;
            Seed = seed;
            foreach (var s in surfaces.Values)
            {
                s.GenerateDirt(seed);
                if (alreadyClean != null && alreadyClean.Contains(s.surfaceId)) s.SetSpotless();
            }
            StationApplied?.Invoke();
        }
    }
}
