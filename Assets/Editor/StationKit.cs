using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The building set for stations: rooms with doorways, floors and ceilings in washable tiles, props
    /// that are cleanable all over, lights that need power, and the check that every bit of dirt can
    /// really be reached. StationOne.cs, StationTwo.cs and StationThree.cs use this to lay out the actual places.
    /// Directions: a wall's yaw is 0 for north (+Z), 90 east, 180 south, -90 west. Props are modelled
    /// facing -Z, so a prop against a wall takes that wall's yaw.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static StationRoot st;
        static Transform stRoot, dressing;
        static string room = "";
        static readonly List<DirtMaskSurface> surfaces = new List<DirtMaskSurface>();
        static readonly HashSet<int> usedIds = new HashSet<int>();
        static readonly List<StationRoot.Room> rooms = new List<StationRoot.Room>();
        static readonly List<Renderer> lamps = new List<Renderer>();
        static readonly List<Light> mainLights = new List<Light>(), emergencyLights = new List<Light>();
        static readonly List<ReflectionProbe> probes = new List<ReflectionProbe>();
        static readonly List<Interactable> fuses = new List<Interactable>();
        static readonly List<Transform> poweredDoors = new List<Transform>(), spinners = new List<Transform>();
        static readonly List<Transform> movers = new List<Transform>(); // dressing that moves, so must not be batched

        const float FlatPay = 1.4f, PropPay = 2.6f; // credits per square metre

        struct Hole
        {
            public float at, width, bottom, top; // `at`: x (north/south walls) or z (east/west walls)
            public char side;
            public bool open; // nothing in it, even though it doesn't start at the floor
            public static Hole Door(char side, float at, float width = 2f, float height = 2.5f) => new Hole { side = side, at = at, width = width, top = height };
            public static Hole Window(char side, float at, float width, float bottom, float top) => new Hole { side = side, at = at, width = width, bottom = bottom, top = top };
        }

        static float storey;                                                      // how far up the floor being built is
        static readonly List<(string room, float y)> decks = new List<(string, float)>(); // floors halfway up a room, so litter lands there too

        /// <summary>
        /// Builds on an upper floor: everything in `build` counts its heights from `y`, as if that were the ground.
        /// </summary>
        static void Upstairs(float y, Action build)
        {
            Transform ground = stRoot, bits = dressing;
            storey = y;
            stRoot = Pivot("Upstairs", ground, Vector3.up * y);
            dressing = Pivot("Dressing upstairs", bits, Vector3.up * y);
            build();
            stRoot = ground;
            dressing = bits;
            storey = 0f;
        }

        static void BeginStation(int index, string name, Vector3 at)
        {
            stRoot = new GameObject(name).transform;
            stRoot.position = at;
            st = stRoot.gameObject.AddComponent<StationRoot>();
            st.index = index;
            dressing = Pivot("Dressing", stRoot, Vector3.zero);
            surfaces.Clear(); rooms.Clear(); lamps.Clear(); mainLights.Clear(); emergencyLights.Clear();
            st.gear = new GameObject[CrewData.Stations[index].gear.Length];
            st.secrets = new SecretSpot[CrewData.Stations[index].secrets.Length];
            probes.Clear(); fuses.Clear(); poweredDoors.Clear(); spinners.Clear(); movers.Clear();
            loose.Clear(); neons.Clear(); rocks.Clear(); decks.Clear();
        }

        static StationVisuals EndStation(Color ambientOn, Color ambientOff)
        {
            st.rooms = rooms.ToArray();
            st.lamps = lamps.ToArray();
            st.lampOn = mLampWarm;
            st.lampOff = mLampDead;
            st.mainLights = mainLights.ToArray();
            st.emergencyLights = emergencyLights.ToArray();
            st.spinners = spinners.ToArray();
            st.doors = poweredDoors.ToArray();
            st.fuseSpots = fuses.ToArray();
            st.neons = neons.ToArray();
            st.rocks = rocks.ToArray();
            st.ambientOn = ambientOn;
            st.ambientOff = ambientOff;
            st.orderPictures = new Texture2D[CrewData.BreakerOrders.Length];
            for (int i = 0; i < st.orderPictures.Length; i++) st.orderPictures[i] = Tex("power_order_" + i);

            var moving = new HashSet<Transform>();
            foreach (var m in movers)
                foreach (var t in m.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            foreach (var m in spinners)
                foreach (var t in m.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            foreach (var r in dressing.GetComponentsInChildren<Renderer>())
                if (!lamps.Contains(r) && !moving.Contains(r.transform))
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);

            var fx = stRoot.gameObject.AddComponent<StationVisuals>();
            fx.probes = probes.ToArray();
            fx.beacons = fx.watchers = new Transform[0];
            ScatterLitter(); // StationLitter.cs
            BakeReach();
            foreach (var d in poweredDoors)
                foreach (var t in d.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            foreach (var l in loose)
                foreach (var t in l.what.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            foreach (var x in rocks)
                foreach (var t in x.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            foreach (var lever in st.levers)
                foreach (var t in lever.GetComponentsInChildren<Transform>(true)) moving.Add(t);
            ShadowsOnlyInTheSun(moving); // StationSpeed.cs
            MarkForHiding(moving);
            if (loose.Count > 0) stRoot.gameObject.AddComponent<LooseThings>().things = loose.ToArray();
            return fx;
        }

        // ---------------- Washable flat pieces ----------------

        static int StableId(string name, Vector3 at)
        {
            // Same place, same id, however much else changes: saved games refer to these.
            uint h = 2166136261;
            string key = System.FormattableString.Invariant($"{st.index}|{name}|{at.x + 0.001f:0.0}|{at.y + storey + 0.001f:0.0}|{at.z + 0.001f:0.0}");
            foreach (char c in key) h = (h ^ c) * 16777619;
            int id = (int)(h & 0x3fffffff);
            while (!usedIds.Add(id)) id++;
            return id;
        }

        static DirtMaskSurface Flat(string display, Transform parent, Vector3 pos, Quaternion rot, float w, float h, Material mat, Vector4 texture, Vector2 noise)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); // comes with a MeshCollider
            go.name = display;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = new Vector3(w, h, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.TwoSided; // keeps the sun out from behind
            var s = go.AddComponent<DirtMaskSurface>();
            s.surfaceId = StableId(display, pos);
            s.displayName = display;
            s.room = room;
            s.creditsPerSquareMetre = FlatPay;
            s.textureRect = texture;
            s.noiseOffset = noise;
            surfaces.Add(s);
            return s;
        }

        /// <summary>
        /// One wall, seen from inside: starts bottom left, runs right. Cut into panels up to ~5 m wide
        /// around its openings. `fit` stretches one picture over the whole wall; otherwise it tiles.
        /// </summary>
        static void WallRun(string display, Vector3 leftBottom, float yaw, float length, float height, Material mat, List<(float u0, float u1, float y0, float y1)> holes, bool fit = false, float tile = 4f)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 right = rot * Vector3.right, back = rot * Vector3.forward;
            var noise = new Vector2(Mathf.Abs(leftBottom.x * 7.3f + yaw * 0.9f) + 11f, Mathf.Abs(leftBottom.z * 5.1f) + 7f);
            void Piece(float u0, float u1, float y0, float y1)
            {
                if (u1 - u0 < 0.05f || y1 - y0 < 0.05f) return;
                int n = Mathf.CeilToInt((u1 - u0) / 5.2f);
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(u0, u1, i / (float)n), w = (u1 - u0) / n, h = y1 - y0;
                    var c = leftBottom + right * (a + w / 2f) + Vector3.up * (y0 + h / 2f);
                    float tw = fit ? length : tile, th = fit ? height : Mathf.Max(tile, height); // short walls show the lower part of the picture
                    Flat(display, stRoot, c, rot, w, h, mat, new Vector4(a / tw, y0 / th, w / tw, h / th), noise + new Vector2(a, y0));
                    Solid("Blocker", stRoot, c + back * 0.15f, new Vector3(w, h, 0.25f)).transform.localRotation = rot;
                }
                // The wall itself is a picture that only faces into the room. This is the hull behind it, for anyone
                // looking at the room from outside through another room's window. It reaches round the corners.
                float e0 = u0 <= 0f ? 0.15f : 0f, e1 = u1 >= length ? 0.15f : 0f, up = y1 >= height ? 0.06f : 0f;
                Hull(leftBottom + right * ((u0 - e0 + u1 + e1) / 2f) + back * 0.125f + Vector3.up * ((y0 + y1 + up) / 2f), new Vector3(u1 - u0 + e0 + e1, y1 - y0 + up, 0.04f), mCream);
                if (y1 - y0 < 1.5f) return;
                for (int i = 0, ribs = Mathf.Max(1, Mathf.RoundToInt((u1 - u0) / 2.4f)); i <= ribs; i++)
                    Hull(leftBottom + right * Mathf.Lerp(u0 - e0 + 0.07f, u1 + e1 - 0.07f, i / (float)ribs) + back * 0.15f + Vector3.up * ((y0 + y1) / 2f), new Vector3(0.14f, y1 - y0, 0.05f), mChar);
            }
            void Hull(Vector3 at, Vector3 size, Material m)
            {
                var plate = Box("Hull", dressing, at, size, m, 0.008f, rot.eulerAngles);
                plate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; // the wall already casts one
            }
            holes.Sort((p, q) => p.u0.CompareTo(q.u0));
            float u = 0f;
            foreach (var o in holes)
            {
                Piece(u, o.u0, 0f, height);
                Piece(o.u0, o.u1, 0f, o.y0);
                Piece(o.u0, o.u1, o.y1, height);
                u = o.u1;
            }
            Piece(u, length, 0f, height);
        }

        /// <summary>A pane of dirty glass, in pieces up to ~5 m wide. Nearly invisible once clean.</summary>
        static void Glass(string display, Vector3 centre, Quaternion rot, float w, float h, Material mat = null)
        {
            int n = Mathf.CeilToInt(w / 5.2f);
            for (int i = 0; i < n; i++)
            {
                var c = centre + rot * Vector3.right * ((i + 0.5f) / n - 0.5f) * w;
                var s = Flat(display, stRoot, c, rot, w / n, h, mat != null ? mat : mWindow, new Vector4(0f, 0f, 1f, 1f), new Vector2(i * w / n + 20f + Mathf.Abs(centre.z), 40f));
                s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                s.creditsPerSquareMetre = FlatPay * 1.3f;
                Solid("GlassSolid", stRoot, c + rot * Vector3.forward * 0.12f, new Vector3(w / n, h, 0.2f)).transform.localRotation = rot;
            }
        }

        static void Tiles(string display, float x0, float z0, float x1, float z1, float y, bool down, Material mat, bool fit = false)
        {
            int nx = Mathf.CeilToInt((x1 - x0) / 5.2f), nz = Mathf.CeilToInt((z1 - z0) / 5.2f);
            float w = (x1 - x0) / nx, d = (z1 - z0) / nz;
            for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                float a = x0 + i * w, b = z0 + k * d;
                var tex = fit ? new Vector4(i / (float)nx, k / (float)nz, 1f / nx, 1f / nz) : new Vector4(a / 4f, b / 4f, w / 4f, d / 4f);
                var rot = Quaternion.Euler(down ? -90f : 90f, 0f, 0f);
                Flat(display, stRoot, new Vector3(a + w / 2f, y, b + d / 2f), rot, w, d, mat, tex, new Vector2(a + 60f, (down ? -b : b) + (down ? 300f : 60f)));
            }
        }

        /// <summary>A plain room: four walls with holes, floor, ceiling, roof, its lights and its reflections.</summary>
        static void Room(string name, float x0, float z0, float x1, float z1, float h, string wall, string floor, params Hole[] holes)
        {
            RoomInfo(name, x0, z0, x1, z1, h);
            var w = Grimy(wall, true);
            Walls(name, x0, z0, x1, z1, h, yaw => w, false, holes);
            Tiles(name + " floor", x0, z0, x1, z1, 0f, false, Grimy(floor, false));
            Tiles(name + " ceiling", x0, z0, x1, z1, h, true, Grimy("ceiling", false));
            Solid("UnderFloor", stRoot, new Vector3((x0 + x1) / 2f, -0.11f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f));
            Solid("Lid", stRoot, new Vector3((x0 + x1) / 2f, h + 0.11f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f));
            Box("Roof", dressing, new Vector3((x0 + x1) / 2f, h + 0.12f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.3f, 0.2f, z1 - z0 + 0.3f), mCream, 0.05f);
            Underside(x0, z0, x1, z1);
        }

        /// <summary>A room higher than the four metres one wall picture is good for: a second storey of wall goes on top. Holes in `high` count from there.</summary>
        static void TallRoom(string name, float x0, float z0, float x1, float z1, float h, string wall, string upper, string floor, Hole[] low, params Hole[] high)
        {
            RoomInfo(name, x0, z0, x1, z1, h);
            Material a = Grimy(wall, true), b = Grimy(upper, true);
            Walls(name, x0, z0, x1, z1, 4f, yaw => a, false, low);
            Walls(name + " upper", x0, z0, x1, z1, h - 4f, yaw => b, false, high, 4f);
            Tiles(name + " floor", x0, z0, x1, z1, 0f, false, Grimy(floor, false));
            Tiles(name + " ceiling", x0, z0, x1, z1, h, true, Grimy("ceiling", false));
            Solid("UnderFloor", stRoot, new Vector3((x0 + x1) / 2f, -0.11f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f));
            Solid("Lid", stRoot, new Vector3((x0 + x1) / 2f, h + 0.11f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.6f, 0.2f, z1 - z0 + 0.6f));
            Box("Roof", dressing, new Vector3((x0 + x1) / 2f, h + 0.12f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.3f, 0.2f, z1 - z0 + 0.3f), mCream, 0.05f);
            Underside(x0, z0, x1, z1);
        }

        /// <summary>The bottom of a room, so that it looks solid from outside.</summary>
        static void Underside(float x0, float z0, float x1, float z1) =>
            Box("Underside", dressing, new Vector3((x0 + x1) / 2f, -0.2f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.3f, 0.3f, z1 - z0 + 0.3f), mChar, 0.05f);

        static void RoomInfo(string name, float x0, float z0, float x1, float z1, float h)
        {
            room = name;
            var size = new Vector3(x1 - x0 + 0.3f, h + 0.4f, z1 - z0 + 0.3f);
            var centre = new Vector3((x0 + x1) / 2f, h / 2f, (z0 + z1) / 2f);
            rooms.Add(new StationRoot.Room { name = name, bounds = new Bounds(stRoot.position + centre, size) });

            var go = new GameObject("Reflections " + name);
            go.transform.SetParent(stRoot, false);
            go.transform.localPosition = new Vector3(centre.x, Mathf.Min(h * 0.5f, 3.2f), centre.z);
            var probe = go.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = size;
            probe.center = new Vector3(0f, centre.y - go.transform.localPosition.y, 0f);
            probe.boxProjection = true;
            probe.blendDistance = 0f; // or the next room would shine through the wall
            probe.resolution = 128;
            probe.hdr = true;
            probe.farClipPlane = 1500f;
            probes.Add(probe);
        }

        static void Walls(string name, float x0, float z0, float x1, float z1, float h, Func<int, Material> mat, bool fit, Hole[] holes, float y = 0f)
        {
            void Side(char side, string word, Vector3 from, int yaw, float len, Func<float, float> along)
            {
                var list = new List<(float, float, float, float)>();
                foreach (var o in holes)
                    if (o.side == side && o.bottom > 0f && !o.open) // a window: glass set back a little, in a frame
                    {
                        var rot = Quaternion.Euler(0f, yaw, 0f);
                        var c = from + rot * Vector3.right * along(o.at) + Vector3.up * (o.bottom + o.top) / 2f;
                        float gh = o.top - o.bottom;
                        Glass($"{name} window", c + rot * Vector3.forward * 0.1f, rot, o.width, gh);
                        Prop("Window frame", c, yaw, p =>
                        {
                            foreach (int k in new[] { -1, 1 })
                            {
                                Box("Side", p, new Vector3(k * o.width / 2f, 0f, 0.03f), new Vector3(0.14f, gh + 0.14f, 0.22f), mChar, 0.03f);
                                Box("Top", p, new Vector3(0f, k * gh / 2f, 0.03f), new Vector3(o.width, 0.14f, 0.22f), mChar, 0.03f);
                                for (int i = 0; i < 3; i++) Bolt(p, new Vector3(k * o.width / 2f, (i - 1) * gh * 0.4f, -0.08f), Vector3.back, 0.025f);
                            }
                            Box("Sill", p, new Vector3(0f, -gh / 2f - 0.06f, -0.08f), new Vector3(o.width + 0.3f, 0.06f, 0.26f), mOrange, 0.02f);
                            for (int i = 1; i < Mathf.RoundToInt(o.width / 1.6f); i++)
                                Box("Bar", p, new Vector3(-o.width / 2f + i * o.width / Mathf.RoundToInt(o.width / 1.6f), 0f, 0.05f), new Vector3(0.07f, gh, 0.1f), mChar, 0.02f);
                        });
                    }
                foreach (var o in holes)
                    if (o.side == side) list.Add((along(o.at) - o.width / 2f, along(o.at) + o.width / 2f, o.bottom, o.top));
                WallRun($"{name} {word} wall", from, yaw, len, h, mat(yaw), list, fit);
            }
            Side('N', "north", new Vector3(x0, y, z1), 0, x1 - x0, x => x - x0);
            Side('E', "east", new Vector3(x1, y, z1), 90, z1 - z0, z => z1 - z);
            Side('S', "south", new Vector3(x1, y, z0), 180, x1 - x0, x => x1 - x);
            Side('W', "west", new Vector3(x0, y, z0), -90, z1 - z0, z => z - z0);
        }

        static Material Grimy(string tex, bool wall, bool repeat = true)
        {
            // Oil on floors, soot on walls and ceilings
            return wall || tex == "ceiling"
                ? Dirty(tex, C(62, 52, 44), C(122, 92, 62), wall ? 0.85f : 0.1f, wall ? 0.5f : 0.2f, 0f, wall ? 0.84f : 0.7f, repeat: repeat)
                : Dirty(tex, C(48, 39, 32), C(104, 78, 52), 0f, 0.6f, 0.05f, 0.86f, 0.42f, repeat: repeat);
        }

        // ---------------- Doorways ----------------

        /// <summary>
        /// Frame through the 0.3 m gap between two rooms. `alongX`: the doorway is in a north/south wall.
        /// Signs read from the south or west side (a) and from the north or east side (b).
        /// </summary>
        static void Doorway(Vector3 at, bool alongX, float width, float height, string signA, string signB, bool powered = false, bool window = false)
        {
            float yaw = alongX ? 0f : 90f; // yaw 0: side A looks along +Z
            Prop("Door frame", at, yaw, p =>
            {
                foreach (int k in new[] { -1, 1 })
                {
                    Box("Jamb", p, new Vector3(k * (width / 2f - 0.04f), height / 2f, 0f), new Vector3(0.16f, height, 0.46f), mOrange, 0.03f, solid: true);
                    Box("JambTrim", p, new Vector3(k * (width / 2f + 0.1f), height / 2f, 0f), new Vector3(0.14f, height + 0.1f, 0.4f), mChar, 0.03f);
                    for (int i = 0; i < 4; i++) foreach (int f in new[] { -1, 1 }) Bolt(p, new Vector3(k * (width / 2f + 0.1f), 0.3f + i * (height - 0.6f) / 3f, f * 0.2f), Vector3.forward * f, 0.022f);
                }
                Box("Lintel", p, new Vector3(0f, height, 0f), new Vector3(width + 0.34f, 0.18f, 0.46f), mChar, 0.04f, solid: true);
                Box("Sill", p, new Vector3(0f, -0.03f, 0f), new Vector3(width, 0.08f, 0.46f), mSteel, 0.02f, solid: true);
                float s = Mathf.Min(width, 1.5f);
                foreach (var (sign, f) in new[] { (signA, -1), (signB, 1) })
                {
                    if (sign == null) continue;
                    Box("SignBack", p, new Vector3(0f, height + 0.31f, f * 0.19f), new Vector3(s + 0.08f, s * 0.225f + 0.08f, 0.05f), mChar, 0.015f);
                    Card("Sign", p, new Vector3(0f, height + 0.31f, f * 0.218f), V(s, s * 0.225f), Picture("sign_" + sign), new Vector3(0f, f > 0 ? 180f : 0f, 0f));
                }
            });
            if (!powered) return;
            var door = Pivot("SlidingDoor", stRoot, at);
            door.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (window)
            {
                // A closet door: you can see what you're missing
                float w = width - 0.2f, top = height - 0.06f, y0 = 1.3f, y1 = 1.95f, half = 0.5f;
                door.gameObject.AddComponent<BoxCollider>().center = new Vector3(0f, height / 2f, 0f);
                door.GetComponent<BoxCollider>().size = new Vector3(w, height - 0.12f, 0.1f);
                Box("SlabLow", door, new Vector3(0f, (0.06f + y0) / 2f, 0f), new Vector3(w, y0 - 0.06f, 0.1f), mSteel, 0.03f);
                Box("SlabHigh", door, new Vector3(0f, (y1 + top) / 2f, 0f), new Vector3(w, top - y1, 0.1f), mSteel, 0.03f);
                foreach (int k in new[] { -1, 1 }) Box("SlabSide", door, new Vector3(k * (half + w / 2f) / 2f, (y0 + y1) / 2f, 0f), new Vector3(w / 2f - half, y1 - y0 + 0.04f, 0.1f), mSteel, 0.02f);
                foreach (int f in new[] { -1, 1 })
                {
                    Card("Pane", door, new Vector3(0f, (y0 + y1) / 2f, f * 0.02f), V(half * 2f, y1 - y0), mGlass, new Vector3(0f, f > 0 ? 180f : 0f, 0f));
                    foreach (int k in new[] { -1, 1 })
                    {
                        Box("PaneSide", door, new Vector3(k * half, (y0 + y1) / 2f, f * 0.055f), new Vector3(0.06f, y1 - y0 + 0.08f, 0.03f), mOrange, 0.01f);
                        Box("PaneTop", door, new Vector3(0f, k > 0 ? y1 : y0, f * 0.055f), new Vector3(half * 2f + 0.06f, 0.06f, 0.03f), mOrange, 0.01f);
                    }
                    Box("Stripe", door, new Vector3(0f, 0.85f, f * 0.055f), new Vector3(w - 0.2f, 0.16f, 0.02f), mYellow, 0.008f);
                    Box("Lamp", door, new Vector3(0f, 2.18f, f * 0.055f), new Vector3(0.12f, 0.12f, 0.03f), mRed, 0.02f);
                }
                poweredDoors.Add(door);
                return;
            }
            Box("Slab", door, new Vector3(0f, height / 2f, 0f), new Vector3(width - 0.2f, height - 0.12f, 0.1f), mSteel, 0.03f).AddComponent<BoxCollider>();
            foreach (int f in new[] { -1, 1 })
            {
                Box("Stripe", door, new Vector3(0f, height * 0.55f, f * 0.055f), new Vector3(width - 0.4f, 0.16f, 0.02f), mYellow, 0.008f);
                Box("Lamp", door, new Vector3(0f, height * 0.72f, f * 0.055f), new Vector3(0.12f, 0.12f, 0.03f), mRed, 0.02f);
            }
            poweredDoors.Add(door);
        }

        // ---------------- Props you can clean all over ----------------

        /// <summary>
        /// Parts that come and go with repairs (put them under a transform called "Swap ..."). They get
        /// dirty and wash off with the rest, but never count, so a missing part can't block 100%.
        /// </summary>
        static bool Swaps(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith("Swap")) return true;
            return false;
        }

        static Transform Keep(Transform p)
        {
            var k = p.Find("Keep");
            return k != null ? k : Pivot("Keep", p, Vector3.zero);
        }

        /// <summary>
        /// Builds a prop, merges its many small shapes into one mesh per material, and wraps the whole
        /// thing in dirt. Anything put under Keep(p) stays separate (screens, levers, parts that change).
        /// Boxes marked solid keep players out; the spray hits the real shape.
        /// </summary>
        static DirtMaskSurface Prop(string display, Vector3 pos, float yaw, Action<Transform> build, float pay = PropPay)
        {
            var p = Pivot(display, stRoot, pos);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            build(p);

            var shader = Shader.Find("OrbitalJanitors/Prop");
            var keep = p.Find("Keep");
            var parts = new List<Renderer>();
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var everything = new List<CombineInstance>();
            var gone = new List<GameObject>();
            foreach (var r in p.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial.shader != shader) continue; // glass
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (keep != null && r.transform.IsChildOf(keep))
                {
                    parts.Add(r);
                    if (r.bounds.size.magnitude > 0.2f)
                    {
                        r.gameObject.layer = JanitorPlayer.SprayOnlyLayer;
                        r.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                    }
                    continue;
                }
                var m = p.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var ci = new CombineInstance { mesh = m.determinant < 0f ? MeshKit.Mirrored(mesh) : mesh, transform = m };
                if (!groups.TryGetValue(r.sharedMaterial, out var list)) groups[r.sharedMaterial] = list = new List<CombineInstance>();
                list.Add(ci);
                everything.Add(ci);
                gone.Add(r.gameObject);
            }
            foreach (var c in p.GetComponentsInChildren<BoxCollider>(true)) c.gameObject.layer = JanitorPlayer.BodyOnlyLayer;
            foreach (var go in gone)
            {
                UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                UnityEngine.Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            }
            for (int i = p.childCount - 1; i >= 0; i--) Prune(p.GetChild(i));

            foreach (var g in groups)
            {
                var go = new GameObject(g.Key.name);
                go.transform.SetParent(p, false);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Combine(display + " " + g.Key.name, g.Value);
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = g.Key;
                parts.Add(r);
            }
            var hull = MeshKit.Combine(display + " spray", everything, positionsOnly: true);
            var spray = new GameObject("Spray") { layer = JanitorPlayer.SprayOnlyLayer };
            spray.transform.SetParent(p, false);
            spray.AddComponent<MeshCollider>().sharedMesh = hull;

            var b = hull.bounds;
            foreach (var r in parts)
                if (keep != null && r.transform.IsChildOf(keep))
                {
                    var rb = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                    for (int i = 0; i < 8; i++)
                        b.Encapsulate(p.InverseTransformPoint(r.transform.TransformPoint(rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))));
                }
            b.Expand(0.08f);

            var s = p.gameObject.AddComponent<DirtMaskSurface>();
            s.surfaceId = StableId(display, pos != Vector3.zero ? pos : p.localRotation * b.center);
            s.displayName = display;
            s.room = room;
            s.creditsPerSquareMetre = pay;
            s.finishAt = 0.93f;
            s.volume = true;
            s.volumeMin = b.min;
            s.volumeSize = b.size;
            float cell = Mathf.Max(0.07f, Mathf.Pow(b.size.x * b.size.y * b.size.z / 60000f, 1f / 3f));
            s.voxels = new Vector3Int(Mathf.Max(2, Mathf.CeilToInt(b.size.x / cell)), Mathf.Max(2, Mathf.CeilToInt(b.size.y / cell)), Mathf.Max(2, Mathf.CeilToInt(b.size.z / cell)));
            s.parts = parts.ToArray();
            surfaces.Add(s);
            return s;
        }

        /// <summary>Throws away empties left over from merging.</summary>
        static bool Prune(Transform t)
        {
            if (t.name == "Keep") return false;
            bool empty = true;
            for (int i = t.childCount - 1; i >= 0; i--) empty &= Prune(t.GetChild(i));
            if (!empty || t.GetComponents<Component>().Length > 1) return false;
            UnityEngine.Object.DestroyImmediate(t.gameObject);
            return true;
        }

        static Interactable Use(Transform parent, Vector3 at, Interactable.Kind kind, int index = 0, float range = 2.6f)
        {
            var go = new GameObject("Use " + kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var i = go.AddComponent<Interactable>();
            i.kind = kind;
            i.index = index;
            i.range = range;
            return i;
        }

        // ---------------- Light ----------------

        static void CeilingLamp(float x, float y, float z, float length, bool alongX)
        {
            var p = Pivot("CeilingLamp", dressing, new Vector3(x, y, z));
            p.localRotation = Quaternion.Euler(0f, alongX ? 90f : 0f, 0f);
            Box("Housing", p, new Vector3(0f, -0.05f, 0f), new Vector3(0.34f, 0.1f, length), mChar, 0.03f);
            lamps.Add(Box("Tube", p, new Vector3(0f, -0.11f, 0f), new Vector3(0.2f, 0.07f, length - 0.16f), mLampWarm, 0.03f).GetComponent<Renderer>());
        }

        static Light RoomLight(float x, float y, float z, float intensity, float range, Color? c = null)
        {
            var l = Lamp("RoomLight", stRoot, LightType.Point, new Vector3(x, y, z), c ?? C(255, 236, 210), intensity * 1.55f, range * 1.1f);
            mainLights.Add(l);
            return l;
        }

        /// <summary>Battery lamp on a wall: all there is to see by until the power is back.</summary>
        static void Emergency(Vector3 at, float yaw, float intensity = 0.8f, float range = 9f)
        {
            var p = Pivot("EmergencyLamp", dressing, at);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box("Case", p, new Vector3(0f, 0f, -0.05f), new Vector3(0.4f, 0.16f, 0.1f), mChar, 0.03f);
            foreach (int k in new[] { -1, 1 }) Part(PrimitiveType.Sphere, "Bulb", p, new Vector3(k * 0.1f, 0f, -0.11f), new Vector3(0.13f, 0.11f, 0.08f), mAmber);
            emergencyLights.Add(Lamp("EmergencyLight", p, LightType.Point, new Vector3(0f, -0.15f, -0.6f), C(255, 158, 74), intensity * 1.25f, range));
        }

        // ---------------- Can it all be reached? ----------------

        /// <summary>
        /// Stands (and hovers) all over the station and works out which bits of every surface a sprayer
        /// can hit. Only those count, so everything can always be finished.
        /// </summary>
        static void BakeReach()
        {
            Physics.SyncTransforms();
            foreach (var d in poweredDoors) d.gameObject.SetActive(false); // they'll be open by then
            foreach (var g in st.repairedParts) if (g != null) g.SetActive(false);
            st.shipDuck.SetActive(false);
            st.shipNeon.SetActive(false);
            var origin = stRoot.position;
            var eyes = new List<Vector3>();
            int body = 1 << 0 | 1 << JanitorPlayer.BodyOnlyLayer;
            foreach (var r in rooms)
            {
                var b = r.bounds;
                for (float x = b.min.x + 0.65f; x < b.max.x - 0.5f; x += 0.75f)
                for (float z = b.min.z + 0.65f; z < b.max.z - 0.5f; z += 0.75f)
                foreach (float up in new[] { 1.6f, 2.5f, 4f, 5.6f, 6.2f, 7.1f, 8.6f })
                {
                    float y = b.min.y + 0.2f + up; // above this room's own floor
                    if (y > b.max.y - 0.5f) break;
                    var foot = new Vector3(x, y - 1.55f, z);
                    if (!Physics.CheckCapsule(foot + Vector3.up * 0.42f, foot + Vector3.up * 1.4f, 0.34f, body)) eyes.Add(new Vector3(x, y, z));
                }
            }
            // Buckets of 3.5 m, so each point only asks eyes that could be near enough
            const float cell = 3.5f;
            var buckets = new Dictionary<Vector2Int, List<Vector3>>();
            foreach (var e in eyes)
            {
                var k = new Vector2Int(Mathf.FloorToInt(e.x / cell), Mathf.FloorToInt(e.z / cell));
                if (!buckets.TryGetValue(k, out var l)) buckets[k] = l = new List<Vector3>();
                l.Add(e);
            }
            var recent = new Vector3[4];
            int next = 0;
            bool From(Vector3 e, Vector3 point, Vector3 normal)
            {
                var d = point - e;
                float dist = d.magnitude;
                if (dist > 5.2f || dist < 0.2f || Vector3.Dot(d, normal) > -0.08f * dist) return false;
                // Water spreads, so landing a hand's width short is as good as hitting it.
                return !Physics.Raycast(e, d / dist, out var h, dist - 0.02f, JanitorPlayer.SprayMask) || h.distance > dist - 0.18f;
            }
            bool Reach(Vector3 point, Vector3 normal)
            {
                foreach (var e in recent) if (From(e, point, normal)) return true;
                var c = new Vector2Int(Mathf.FloorToInt(point.x / cell), Mathf.FloorToInt(point.z / cell));
                for (int i = -2; i <= 2; i++)
                for (int k = -2; k <= 2; k++)
                    if (buckets.TryGetValue(c + new Vector2Int(i, k), out var l))
                        foreach (var e in l)
                            if (From(e, point, normal)) { recent[next++ & 3] = e; return true; }
                return false;
            }

            float flats = 0f, props = 0f, money = 0f;
            string poor = "";
            foreach (var s in surfaces)
            {
                int yes = 0, all = 0;
                if (!s.volume)
                {
                    Vector3 size = s.transform.lossyScale;
                    s.reachW = Mathf.Max(2, Mathf.RoundToInt(size.x / 0.2f));
                    s.reachH = Mathf.Max(2, Mathf.RoundToInt(size.y / 0.2f));
                    s.reachable = new byte[s.reachW * s.reachH];
                    var n = -s.transform.forward;
                    for (int j = 0; j < s.reachH; j++)
                    for (int i = 0; i < s.reachW; i++, all++)
                        if (Reach(s.transform.TransformPoint(new Vector3((i + 0.5f) / s.reachW - 0.5f, (j + 0.5f) / s.reachH - 0.5f, 0f)) + n * 0.01f, n)) { s.reachable[all] = 1; yes++; }
                    flats += size.x * size.y;
                    money += size.x * size.y * s.creditsPerSquareMetre;
                }
                else
                {
                    var v = s.voxels;
                    s.reachable = new byte[v.x * v.y * v.z];
                    var tried = new Dictionary<int, int>();
                    var c = new Vector3(s.volumeSize.x / v.x, s.volumeSize.y / v.y, s.volumeSize.z / v.z);
                    float step = Mathf.Min(c.x, Mathf.Min(c.y, c.z)) * 0.8f;
                    foreach (var r in s.parts)
                    {
                        if (Swaps(r.transform)) continue;
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        var verts = mesh.vertices;
                        var tris = mesh.triangles;
                        for (int i = 0; i < verts.Length; i++) verts[i] = r.transform.TransformPoint(verts[i]);
                        for (int t = 0; t < tris.Length; t += 3)
                        {
                            Vector3 a = verts[tris[t]], ab = verts[tris[t + 1]] - a, ac = verts[tris[t + 2]] - a, n = Vector3.Cross(ab, ac);
                            if (n.sqrMagnitude < 1e-12f) continue;
                            n.Normalize();
                            int na = Mathf.Max(1, Mathf.CeilToInt(ab.magnitude / step)), nb = Mathf.Max(1, Mathf.CeilToInt(ac.magnitude / step));
                            for (int i = 0; i < na; i++)
                            for (int j = 0; j < nb; j++)
                            {
                                float u = (i + 0.4f) / na, w = (j + 0.4f) / nb;
                                if (u + w > 1f) continue;
                                var q = a + ab * u + ac * w;
                                var l = s.transform.InverseTransformPoint(q) - s.volumeMin;
                                int id = (Mathf.Clamp((int)(l.z / c.z), 0, v.z - 1) * v.y + Mathf.Clamp((int)(l.y / c.y), 0, v.y - 1)) * v.x + Mathf.Clamp((int)(l.x / c.x), 0, v.x - 1);
                                if (s.reachable[id] != 0) continue;
                                tried.TryGetValue(id, out int count);
                                if (count >= 4) continue; // four different spots in this voxel all failed
                                tried[id] = count + 1;
                                if (Reach(q + n * 0.012f, n)) { s.reachable[id] = 1; yes++; }
                            }
                        }
                    }
                    all = tried.Count;
                    s.volumeArea = yes * Mathf.Pow(c.x * c.y * c.z, 2f / 3f) * 0.8f;
                    props += s.volumeArea;
                    money += s.volumeArea * s.creditsPerSquareMetre;
                }
                if (yes < all * 0.35f) poor += $" [{s.room}: {s.displayName} {100f * yes / Mathf.Max(1, all):0}%]";
                if (yes == 0) Debug.LogError($"[Setup] {s.room}: nothing on '{s.displayName}' at {s.transform.position - origin} can be reached.");
            }
            foreach (var d in poweredDoors) d.gameObject.SetActive(true);
            Debug.Log($"[Setup] {stRoot.name}: {surfaces.Count} surfaces, {flats:0} m2 of walls and floors, {props:0} m2 of props, {money:0} cr before the station's multiplier, {eyes.Count} standing spots. Mostly hidden:{(poor == "" ? " none" : poor)}");
        }
    }
}
