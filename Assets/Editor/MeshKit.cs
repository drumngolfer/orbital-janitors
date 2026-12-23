using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>Small procedural mesh toolbox: rounded boxes, lathed shapes and lofted hulls.</summary>
    public static class MeshKit
    {
        const string Folder = "Assets/Meshes";
        const long BookSize = 44L << 20; // several files, because GitHub refuses any over 100 MB and grumbles over 50
        static long inBook;
        static int books;
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        static Object container;

        public static void Begin()
        {
            Directory.CreateDirectory(Folder);
            cache.Clear();
            pending.Clear();
            made = 0;
            books = 0;
            foreach (var old in Directory.GetFiles(Folder, "StationMeshes*.asset")) AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            NewBook();
        }

        static void NewBook()
        {
            inBook = 0;
            container = ScriptableObject.CreateInstance<MeshBook>();
            AssetDatabase.CreateAsset(container, $"{Folder}/StationMeshes{++books}.asset");
        }

        static long SizeOf(Mesh m)
        {
            long bytes = 0;
            for (int i = 0; i < m.vertexBufferCount; i++) bytes += (long)m.GetVertexBufferStride(i) * m.vertexCount;
            for (int i = 0; i < m.subMeshCount; i++) bytes += (long)m.GetIndexCount(i) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2);
            return bytes;
        }

        static Mesh Store(string key, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris)
        {
            var m = new Mesh { name = key };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return Save(m);
        }

        static readonly HashSet<Mesh> pending = new HashSet<Mesh>();
        static int made;

        static Mesh Save(Mesh m)
        {
            pending.Add(m);
            cache[m.name] = m;
            return m;
        }

        /// <summary>
        /// Writes the meshes used under these objects to the asset file. Call before saving them.
        /// (Shapes that only went into a combined mesh never reach the disk.)
        /// </summary>
        public static void Keep(params GameObject[] roots)
        {
            foreach (var root in roots)
            {
                foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) Write(f.sharedMesh);
                foreach (var c in root.GetComponentsInChildren<MeshCollider>(true)) Write(c.sharedMesh);
            }
            void Write(Mesh m)
            {
                if (m == null || !pending.Remove(m)) return;
                long size = SizeOf(m);
                if (inBook > 0 && inBook + size > BookSize) NewBook();
                inBook += size;
                AssetDatabase.AddObjectToAsset(m, container);
            }
        }

        /// <summary>Several shapes as one mesh.</summary>
        public static Mesh Combine(string name, List<CombineInstance> shapes, bool positionsOnly = false)
        {
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.CombineMeshes(shapes.ToArray(), true, true);
            if (positionsOnly) m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = m.vertices, triangles = m.triangles };
            m.name = $"{name} #{made++}";
            m.RecalculateBounds();
            return Save(m);
        }

        /// <summary>Same mesh with its triangles turned round, for shapes scaled by -1.</summary>
        public static Mesh Mirrored(Mesh source)
        {
            var m = Object.Instantiate(source);
            var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3) (t[i], t[i + 1]) = (t[i + 1], t[i]);
            m.triangles = t;
            return m;
        }

        /// <summary>Box with rounded edges, centred on the origin. UVs are in metres.</summary>
        public static Mesh RoundedBox(Vector3 size, float r, int steps = 4)
        {
            string key = $"RBox_{size.x:0.###}_{size.y:0.###}_{size.z:0.###}_{r:0.###}";
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            Vector3 h = size / 2f;
            r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();

            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2; float sign = face % 2 == 0 ? 1f : -1f;
                int a = (axis + 1) % 3, b = (axis + 2) % 3;
                float[] ga = Lines(h[a], r, steps), gb = Lines(h[b], r, steps);
                int start = v.Count;
                foreach (float ya in ga)
                foreach (float yb in gb)
                {
                    Vector3 p = Vector3.zero; p[axis] = sign * h[axis]; p[a] = ya; p[b] = yb;
                    Vector3 inner = p;
                    for (int k = 0; k < 3; k++) inner[k] = Mathf.Clamp(p[k], -(h[k] - r), h[k] - r);
                    Vector3 nn = (p - inner).normalized;
                    if (nn == Vector3.zero) nn[axis] = sign;
                    v.Add(inner + nn * r); n.Add(nn); uv.Add(new Vector2(p[a], p[b]));
                }
                int w = gb.Length;
                for (int i = 0; i < ga.Length - 1; i++)
                for (int j = 0; j < w - 1; j++)
                {
                    int q = start + i * w + j;
                    if (sign > 0) t.AddRange(new[] { q, q + w, q + 1, q + 1, q + w, q + w + 1 });
                    else t.AddRange(new[] { q, q + 1, q + w, q + 1, q + w + 1, q + w });
                }
            }
            return Store(key, v, n, uv, t);
        }

        static float[] Lines(float h, float r, int steps)
        {
            var l = new List<float>();
            for (int i = 0; i <= steps; i++) l.Add(-h + r * (1f - Mathf.Cos(i / (float)steps * Mathf.PI / 2f)));
            for (int i = steps; i >= 0; i--) l.Add(h - r * (1f - Mathf.Cos(i / (float)steps * Mathf.PI / 2f)));
            return l.ToArray();
        }

        /// <summary>
        /// Spins a profile of (radius, height) points around Y. List points bottom to top along the
        /// outside. Corners sharper than ~35 degrees stay crisp, the rest are smoothed.
        /// </summary>
        public static Mesh Lathe(string key, params Vector2[] p) => Slice(key, 0f, 360f, p);

        /// <summary>A slice of a lathed shape, like a segment of an orange's peel. Angles in degrees.</summary>
        public static Mesh Slice(string key, float from, float to, params Vector2[] p)
        {
            key = "Lathe_" + key;
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            const int seg = 32;
            // Wrap textures at roughly life size, in whole repeats of the 0.625 m paint and fabric tiles.
            float widest = 0f;
            foreach (var q in p) widest = Mathf.Max(widest, q.x);
            float round = widest * Mathf.PI * 2f, wrap = round > 2.5f ? 4f : Mathf.Max(1f, Mathf.Round(round / 0.625f)) * 0.625f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var sn = new Vector2[p.Length - 1];
            for (int i = 0; i < sn.Length; i++)
            {
                Vector2 d = (p[i + 1] - p[i]).normalized;
                sn[i] = new Vector2(d.y, -d.x);
            }
            for (int i = 0; i < sn.Length; i++)
            {
                Vector2 n0 = i > 0 && Vector2.Dot(sn[i], sn[i - 1]) > 0.8f ? (sn[i] + sn[i - 1]).normalized : sn[i];
                Vector2 n1 = i < sn.Length - 1 && Vector2.Dot(sn[i], sn[i + 1]) > 0.8f ? (sn[i] + sn[i + 1]).normalized : sn[i];
                int start = v.Count;
                for (int s = 0; s <= seg; s++)
                {
                    float a = Mathf.Lerp(from, to, s / (float)seg) * Mathf.Deg2Rad, c = Mathf.Cos(a), q = Mathf.Sin(a);
                    v.Add(new Vector3(p[i].x * c, p[i].y, p[i].x * q)); n.Add(new Vector3(n0.x * c, n0.y, n0.x * q)); uv.Add(new Vector2(s * wrap / seg, p[i].y));
                    v.Add(new Vector3(p[i + 1].x * c, p[i + 1].y, p[i + 1].x * q)); n.Add(new Vector3(n1.x * c, n1.y, n1.x * q)); uv.Add(new Vector2(s * wrap / seg, p[i + 1].y));
                }
                for (int s = 0; s < seg; s++)
                {
                    int q = start + s * 2;
                    t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 });
                }
            }
            return Store(key, v, n, uv, t);
        }

        public static Mesh Capsule(float r, float length)
        {
            var pts = new List<Vector2>();
            for (int i = 0; i <= 8; i++) { float a = (i / 8f - 1f) * Mathf.PI / 2f; pts.Add(new Vector2(r * Mathf.Cos(a), -length / 2f + r + r * Mathf.Sin(a))); }
            for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI / 2f; pts.Add(new Vector2(r * Mathf.Cos(a), length / 2f - r + r * Mathf.Sin(a))); }
            return Lathe($"Cap_{r:0.###}_{length:0.###}", pts.ToArray());
        }

        public static Mesh Torus(float R, float r)
        {
            var pts = new Vector2[17];
            for (int i = 0; i <= 16; i++) { float a = i / 16f * Mathf.PI * 2f; pts[i] = new Vector2(R + r * Mathf.Cos(a), r * Mathf.Sin(a)); }
            return Lathe($"Tor_{R:0.###}_{r:0.###}", pts);
        }

        /// <summary>A flat piece cut out of a picture, facing -Z. The corners are where in the picture it comes from.</summary>
        public static Mesh Pane(float w, float h, float u0, float v0, float u1, float v1)
        {
            string key = $"Pane_{w:0.###}_{h:0.###}_{u0:0.###}_{v0:0.###}_{u1:0.###}_{v1:0.###}";
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var v = new List<Vector3> { new Vector3(-w / 2f, -h / 2f), new Vector3(w / 2f, -h / 2f), new Vector3(-w / 2f, h / 2f), new Vector3(w / 2f, h / 2f) };
            var n = new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            var uv = new List<Vector2> { new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u0, v1), new Vector2(u1, v1) };
            return Store(key, v, n, uv, new List<int> { 0, 2, 1, 1, 2, 3 });
        }

        /// <summary>Flat ring in the XZ plane; texture U runs from the inner to the outer edge.</summary>
        public static Mesh FlatRing(float inner, float outer)
        {
            const int seg = 96;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(d * inner); v.Add(d * outer); n.Add(Vector3.up); n.Add(Vector3.up);
                uv.Add(new Vector2(0.002f, 0.5f)); uv.Add(new Vector2(0.998f, 0.5f));
                if (s < seg) { int q = s * 2; t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
            }
            return Store($"FlatRing_{inner}_{outer}", v, n, uv, t);
        }

        /// <summary>Flat disc facing +Y with the whole picture on it (dials, badges).</summary>
        public static Mesh Disc(float r)
        {
            string key = $"Disc_{r:0.####}";
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var v = new List<Vector3> { Vector3.zero }; var n = new List<Vector3> { Vector3.up }; var uv = new List<Vector2> { Vector2.one * 0.5f }; var t = new List<int>();
            for (int s = 0; s <= 40; s++)
            {
                float a = s / 40f * Mathf.PI * 2f, c = Mathf.Cos(a), q = Mathf.Sin(a);
                v.Add(new Vector3(c * r, 0f, q * r)); n.Add(Vector3.up); uv.Add(new Vector2(0.5f + c * 0.5f, 0.5f + q * 0.5f));
                if (s < 40) t.AddRange(new[] { 0, s + 2, s + 1 });
            }
            return Store(key, v, n, uv, t);
        }

        /// <summary>Bent tube through the points (hoses, cables, handles, smiles). Ends are rounded off.</summary>
        public static Mesh Tube(string key, float r, params Vector3[] p)
        {
            key = "Tube_" + key;
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            const int seg = 12, sub = 8;
            var path = new List<Vector3>();
            for (int i = 0; i < p.Length - 1; i++)
            for (int k = 0; k < sub; k++) path.Add(Spline(p, i, k / (float)sub));
            path.Add(p[p.Length - 1]);

            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 side = Vector3.zero; float along = 0f; int rings = 0;
            void Ring(Vector3 c, Vector3 fwd, float radius, float cap)
            {
                if (side == Vector3.zero) side = Vector3.Cross(fwd, Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.right);
                side = (side - fwd * Vector3.Dot(side, fwd)).normalized;
                Vector3 up = Vector3.Cross(fwd, side);
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f;
                    Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(c + o * radius); n.Add((o + fwd * cap).normalized); uv.Add(new Vector2(s / (float)seg, along));
                }
                rings++;
            }
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 fwd = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i > 0) along += Vector3.Distance(path[i], path[i - 1]);
                if (i == 0) { Ring(path[0] - fwd * r, fwd, r * 0.02f, -50f); Ring(path[0] - fwd * r * 0.6f, fwd, r * 0.8f, -1f); }
                Ring(path[i], fwd, r, 0f);
                if (i == path.Count - 1) { Ring(path[i] + fwd * r * 0.6f, fwd, r * 0.8f, 1f); Ring(path[i] + fwd * r, fwd, r * 0.02f, 50f); }
            }
            for (int i = 0; i < rings - 1; i++)
            for (int s = 0; s < seg; s++)
            {
                int q = i * (seg + 1) + s;
                t.AddRange(new[] { q, q + 1, q + seg + 1, q + 1, q + seg + 2, q + seg + 1 });
            }
            return Store(key, v, n, uv, t);
        }

        static Vector3 Spline(Vector3[] p, int i, float k)
        {
            Vector3 a = p[Mathf.Max(i - 1, 0)], b = p[i], c = p[i + 1], d = p[Mathf.Min(i + 2, p.Length - 1)];
            return 0.5f * (2f * b + (c - a) * k + (2f * a - 5f * b + 4f * c - d) * k * k + (3f * b - a - 3f * c + d) * k * k * k);
        }

        /// <summary>Lathe through a smooth curve instead of straight segments (bellies, boots, ducks).</summary>
        public static Mesh SmoothLathe(string key, params Vector2[] p)
        {
            var src = new Vector3[p.Length];
            for (int i = 0; i < p.Length; i++) src[i] = p[i];
            var pts = new List<Vector2>();
            for (int i = 0; i < p.Length - 1; i++)
            for (int k = 0; k < 5; k++) { Vector2 q = Spline(src, i, k / 5f); q.x = Mathf.Max(0f, q.x); pts.Add(q); }
            pts.Add(p[p.Length - 1]);
            return Lathe("S" + key, pts.ToArray());
        }

        /// <summary>One slice of a hull: position along Z, half width, half height, centre height.</summary>
        public struct Section
        {
            public float z, w, h, y;
            public Section(float z, float w, float h, float y) { this.z = z; this.w = w; this.h = h; this.y = y; }
        }

        /// <summary>Skins a hull through rounded-rectangle sections, tail to nose.</summary>
        public static Mesh Loft(string key, float squareness, params Section[] s)
        {
            key = "Loft_" + key;
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            const int seg = 40;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 At(float fi, int j)
            {
                int i = Mathf.Clamp(Mathf.FloorToInt(fi), 0, s.Length - 2); float k = fi - i;
                float a = j / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), q = Mathf.Sin(a), e = 2f / squareness;
                float w = Mathf.Lerp(s[i].w, s[i + 1].w, k), h = Mathf.Lerp(s[i].h, s[i + 1].h, k);
                return new Vector3(w * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e),
                    Mathf.Lerp(s[i].y, s[i + 1].y, k) + h * Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), e), Mathf.Lerp(s[i].z, s[i + 1].z, k));
            }
            for (int i = 0; i < s.Length; i++)
            for (int j = 0; j <= seg; j++)
            {
                v.Add(At(i, j)); uv.Add(new Vector2(j / 8f, s[i].z)); n.Add(Vector3.zero);
            }
            for (int i = 0; i < s.Length - 1; i++)
            for (int j = 0; j < seg; j++)
            {
                int q = i * (seg + 1) + j;
                foreach (var tri in new[] { new[] { q, q + 1, q + seg + 1 }, new[] { q + 1, q + seg + 2, q + seg + 1 } })
                {
                    t.AddRange(tri);
                    Vector3 fn = Vector3.Cross(v[tri[1]] - v[tri[0]], v[tri[2]] - v[tri[0]]);
                    foreach (int x in tri) n[x] += fn;
                }
            }
            for (int i = 0; i < s.Length; i++) // close the seam
            {
                int a = i * (seg + 1), b = a + seg;
                n[a] = n[b] = n[a] + n[b];
            }
            for (int i = 0; i < n.Count; i++) n[i] = n[i].sqrMagnitude > 0f ? n[i].normalized : Vector3.forward;
            return Store(key, v, n, uv, t);
        }
    }
}
