using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Work done once here so that the graphics card doesn't have to do it sixty times a second: which things the
    /// sun never reaches (they need no shadow), and what can be seen from where (the rest isn't drawn).
    /// </summary>
    public static partial class PrototypeSetup
    {
        /// <summary>
        /// Walls, floors, built-in furniture and fittings. Not the things that go somewhere else when a game starts, or
        /// come and go: ship parts, secrets, fuses, levers, trash. Those must never count as fixed, or they turn invisible.
        /// </summary>
        static bool NeverMoves(MeshRenderer r, HashSet<Transform> moving)
        {
            if (moving.Contains(r.transform) || r.GetComponentInParent<Interactable>(true) != null || r.GetComponentInParent<SecretSpot>(true) != null) return false;
            if (r.transform.IsChildOf(dressing)) return GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.BatchingStatic);
            var s = r.GetComponentInParent<DirtMaskSurface>(true);
            if (s == null) return false;
            for (var t = r.transform; t != s.transform; t = t.parent)
                if (t.name == "Keep" || !t.gameObject.activeSelf) return false; // levers, screens, broken and repaired parts
            return true;
        }

        /// <summary>
        /// The sun is the only light that casts shadows. Whatever it can't reach is in somebody else's shadow already,
        /// so it doesn't have to cast one. Call when everything is in its place.
        /// </summary>
        static void ShadowsOnlyInTheSun(HashSet<Transform> moving)
        {
            Physics.SyncTransforms();
            Vector3 toSun = -RenderSettings.sun.transform.forward;
            bool backs = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;

            // What stops the sun: anything that casts a shadow and stays where it is.
            var stops = new Dictionary<Collider, bool>();
            bool Stops(Collider c)
            {
                if (stops.TryGetValue(c, out bool yes)) return yes;
                yes = c is MeshCollider && !moving.Contains(c.transform);
                if (yes && c.name != "Spray")
                {
                    var own = c.GetComponent<Renderer>();
                    yes = own != null && own.shadowCastingMode != ShadowCastingMode.Off;
                }
                return stops[c] = yes;
            }
            bool Sunny(Vector3 p)
            {
                for (int i = 0; i < 12; i++) // through glass, invisible walls and so on
                {
                    if (!Physics.Raycast(p, toSun, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore)) return true;
                    if (Stops(hit.collider)) return false;
                    p = hit.point + toSun * 0.01f;
                }
                return true;
            }

            int before = 0, after = 0;
            foreach (var r in stRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.shadowCastingMode == ShadowCastingMode.Off || !NeverMoves(r, moving)) continue;
                before++;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                bool sunny = false;
                if (mesh.vertexCount <= 4) // walls, floors and ceilings: every 40 cm, from both sides
                {
                    Vector3 size = r.transform.lossyScale, n = r.transform.forward * 0.03f;
                    int nx = Mathf.CeilToInt(Mathf.Abs(size.x) / 0.4f), ny = Mathf.CeilToInt(Mathf.Abs(size.y) / 0.4f);
                    for (int i = 0; i <= nx && !sunny; i++)
                    for (int k = 0; k <= ny && !sunny; k++)
                    {
                        var p = r.transform.TransformPoint(new Vector3((float)i / nx - 0.5f, (float)k / ny - 0.5f, 0f) * 0.99f);
                        sunny = Sunny(p + n) || Sunny(p - n);
                    }
                }
                else
                {
                    var v = mesh.vertices;
                    var normals = mesh.normals;
                    int step = Mathf.Max(1, v.Length / 1500);
                    for (int i = 0; i < v.Length && !sunny; i += step)
                    {
                        var n = r.transform.TransformDirection(normals[i]);
                        if (Vector3.Dot(n, toSun) > -0.2f) sunny = Sunny(r.transform.TransformPoint(v[i]) + n * 0.03f);
                    }
                }
                if (sunny) after++;
                else r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Physics.queriesHitBackfaces = backs;
            Debug.Log($"[Setup] {stRoot.name}: {after} of {before} things cast a shadow, because the sun never reaches the others");
        }

        /// <summary>Walls and floors hide things; everything that never moves can be hidden.</summary>
        static void MarkForHiding(HashSet<Transform> moving)
        {
            foreach (var r in stRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!NeverMoves(r, moving)) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject) | StaticEditorFlags.OccludeeStatic;
                var flat = r.GetComponent<DirtMaskSurface>();
                bool solid = r.gameObject.activeInHierarchy && (flat != null && !flat.volume && r.sharedMaterial.shader.name == "OrbitalJanitors/Dirtable" || r.name == "Hull" || r.name == "Roof" || r.name == "Underside");
                if (solid) flags |= StaticEditorFlags.OccluderStatic;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
            }
            // Only from inside the station: that is where you are.
            var b = rooms[0].bounds;
            foreach (var r in rooms) b.Encapsulate(r.bounds);
            var area = new GameObject("Eyes can be here").AddComponent<OcclusionArea>();
            area.transform.SetParent(stRoot, false);
            area.transform.position = b.center;
            area.center = Vector3.zero;
            area.size = b.size + Vector3.one * 0.5f;
        }

        /// <summary>Works out what can be seen from where, for the saved scene that is open.</summary>
        static void WorkOutWhatHidesWhat()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            StaticOcclusionCulling.smallestOccluder = 1f;
            StaticOcclusionCulling.smallestHole = 0.15f;
            StaticOcclusionCulling.backfaceThreshold = 100f; // the pictures on our walls are only there from the front
            bool ok = StaticOcclusionCulling.Compute();
            Debug.Log($"[Setup] What hides what: {(ok ? "done" : "FAILED")}, {StaticOcclusionCulling.umbraDataSize / 1024} KB in {watch.Elapsed.TotalSeconds:0} s");
        }
    }
}
