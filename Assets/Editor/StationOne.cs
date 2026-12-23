using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Bay 7 Station: a hangar with your broken ship, a corridor, canteen, supply office (upgrade
    /// terminal), generator room and crew quarters. North is +Z.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static StationVisuals BuildStationOne()
        {
            BeginStation(0, "Bay 7 Station", Vector3.zero);
            Hangar(out var watchers, out var fan, out var beacons, out var hum);
            Corridor();
            Canteen();
            SupplyOffice();
            GeneratorRoom();
            CrewQuarters();
            ClosetOne(); // StationSecrets.cs
            SecretsOne(hum);

            // Seven hiding places; three hold a fuse each game.
            FuseSpot(new Vector3(-6.62f, 0.062f, 15.15f), new Vector3(90f, 30f, 0f));   // canteen, on the floor by the counter end
            FuseSpot(new Vector3(-16.9f, 0.665f, 4.05f), new Vector3(90f, 80f, 0f));     // on the lower bunk
            FuseSpot(new Vector3(8.3f, 0.965f, -8.25f), new Vector3(90f, 60f, 0f));     // on a drum in the bay
            FuseSpot(new Vector3(6.6f, 0.655f, 10.7f), new Vector3(90f, 100f, 0f));   // corridor bench
            FuseSpot(new Vector3(-2.9f, 1.065f, 4.2f), new Vector3(90f, 20f, 0f));      // on top of crate B
            FuseSpot(new Vector3(5.95f, 0.85f, 16.1f), new Vector3(90f, 10f, 0f));     // office desk
            FuseSpot(new Vector3(-9.3f, 1.015f, 21.9f), new Vector3(90f, 45f, 0f));     // canteen, on a crate in the corner

            // Twelve hiding places for the six parts the ship needs
            HidingSpot(-5.3f, 1.5f, 2.6f, 40f);      // on the noodle crate
            HidingSpot(9.35f, 0f, 6.05f, -60f);      // by the fuel tanks
            HidingSpot(-9.4f, 0f, -9.2f, 140f);      // in the corner, past the lockers
            HidingSpot(1.05f, 0f, 10.75f, 200f);     // corridor, behind the crate
            HidingSpot(-0.95f, 0f, 20.45f, 80f);     // canteen, between the counter and the fridge
            HidingSpot(-9.45f, 0f, 16.0f, -90f);     // canteen, under the chart
            HidingSpot(1.0f, 0f, 14.15f, 160f);      // office, behind the door
            HidingSpot(14.0f, 0f, 20.1f, 60f);       // beside the generator
            HidingSpot(13.7f, 0.8f, 14.4f, 200f);    // on the parts crate, where nobody would ever look
            HidingSpot(-15.2f, 0f, 3.95f, 180f);     // between the bunks
            HidingSpot(-10.85f, 0f, 9.45f, 30f);     // crew quarters, behind the door
            HidingSpot(10.8f, 0f, 9.45f, -30f);      // in the closet, on the way out

            st.spawn = Pivot("Spawn", stRoot, new Vector3(0f, 0f, -7f));
            st.menuView = new StationRoot.View { from = new Vector3(-0.35f, 1.5f, -6.9f), at = new Vector3(0.45f, 1.75f, 0f), fov = 60f };
            st.rookieSpot = Pivot("RookieSpot", stRoot, new Vector3(1.7f, 0f, -4.6f));
            st.rookieSpot.localRotation = Quaternion.Euler(0f, 196f, 0f);
            StationRoot.View Shot(string n, float x, float y, float z, float tx, float ty, float tz, float fov = 75f) => new StationRoot.View { name = n, from = new Vector3(x, y, z), at = new Vector3(tx, ty, tz), fov = fov };
            st.photoSpots = new[]
            {
                Shot("bay", -8.6f, 3.6f, -8.6f, 1f, 1.6f, 0f), Shot("bay-back", 8.6f, 4.6f, 8.6f, -2f, 1.4f, -1f), Shot("ship", -3.6f, 1.9f, -3.4f, 0f, 1f, 0f, 60f),
                Shot("corridor", -9.4f, 1.9f, 11.2f, 4f, 1.3f, 12f), Shot("canteen", -1.2f, 2.3f, 14.3f, -7f, 0.9f, 20f), Shot("canteen-back", -9.3f, 2.2f, 21.8f, -3f, 1f, 15f),
                Shot("office", 1.1f, 2.1f, 14.2f, 4.4f, 1f, 19f), Shot("generator", 8.1f, 2.2f, 14.2f, 12.4f, 1f, 20.4f), Shot("crew", -10.9f, 2.2f, 4.1f, -16.5f, 0.9f, 8f),
                Shot("crew-back", -17.7f, 2.1f, 9.4f, -12.5f, 0.9f, 4f), Shot("engine", -0.4f, 1.6f, 4.8f, 1f, 0.7f, 0.8f, 60f), Shot("closet", 13.3f, 1.9f, 9.5f, 11.6f, 1.2f, 6.4f), Shot("closet-door", 11.2f, 1.7f, 13.1f, 12.1f, 1.5f, 10f), Shot("roof", 0f, 1.7f, -8.8f, 0f, 8f, 3f, 80f),
            };

            var fx = EndStation(C(150, 144, 136), C(78, 82, 98));
            fx.watchers = watchers;
            fx.fan = fan;
            fx.beacons = beacons;
            return fx;
        }

        // ---------------- Hangar ----------------

        static void Hangar(out Transform[] watchers, out Transform fan, out Transform[] beacons, out DirtMaskSurface hum)
        {
            const float top = 9f;
            RoomInfo("Hangar", -10f, -10f, 10f, 10f, top);
            var art = new Dictionary<int, Material>
            {
                [0] = Grimy("wall_north", true, false), [90] = Grimy("wall_east", true, false), [180] = Grimy("wall_south", true, false), [-90] = Grimy("wall_west", true, false),
            };
            Walls("Hangar", -10f, -10f, 10f, 10f, 5f, yaw => art[yaw], true, new[] { Hole.Door('N', -7.5f, 2.6f, 3f), Hole.Door('W', 8.1f) });
            Tiles("Hangar floor", -10f, -10f, 10f, 10f, 0f, false, Dirty("floor", C(48, 39, 32), C(104, 78, 52), 0f, 0.6f, 0.15f, 0.86f, 0.42f), true);
            Solid("UnderFloor", stRoot, new Vector3(0f, -0.11f, 0f), new Vector3(20.6f, 0.2f, 20.6f));

            // Above the ledge: plain panels east, west and either side of the control room
            var upper = Grimy("upper", true);
            var none = new List<(float, float, float, float)>();
            WallRun("Upper east wall", new Vector3(10f, 5.2f, 10f), 90f, 20f, top - 5.2f, upper, new List<(float, float, float, float)>(none));
            WallRun("Upper west wall", new Vector3(-10f, 5.2f, -10f), -90f, 20f, top - 5.2f, upper, new List<(float, float, float, float)>(none));
            WallRun("Upper south wall", new Vector3(10f, 5.2f, -10f), 180f, 5.3f, top - 5.2f, upper, new List<(float, float, float, float)>(none));
            WallRun("Upper south wall", new Vector3(-4.7f, 5.2f, -10f), 180f, 5.3f, top - 5.2f, upper, new List<(float, float, float, float)>(none));
            WallRun("Control room front", new Vector3(4.7f, 8.35f, -10f), 180f, 9.4f, top - 8.35f, upper, new List<(float, float, float, float)>(none));
            Tiles("Hangar roof", -10f, -10f, -4.35f, 10f, top, true, Grimy("ceiling", false));
            Tiles("Hangar roof", 4.35f, -10f, 10f, 10f, top, true, Grimy("ceiling", false));
            Solid("Lid", stRoot, new Vector3(0f, 9.32f, 0f), new Vector3(20.6f, 0.4f, 20.6f));
            Underside(-10f, -10f, 10f, 10f);
            foreach (int k in Both) Box("RoofSlab", dressing, new Vector3(k * 7.3f, top + 0.17f, 0f), new Vector3(6.2f, 0.3f, 20.6f), mChar);

            // The big window and the skylight
            Glass("Big window", new Vector3(0f, 6.9f, 10.12f), Quaternion.identity, 20f, 3.4f);
            for (int i = 0; i < 4; i++)
                Glass("Skylight", new Vector3(0f, top + 0.05f, -7.5f + i * 5f), Quaternion.Euler(-90f, 0f, 0f), 8.4f, 5f);
            Prop("Window frame", Vector3.zero, 0f, p =>
            {
                Box("WindowHead", p, new Vector3(0f, 8.82f, 10.05f), new Vector3(20.2f, 0.44f, 0.4f), mCream, 0.06f);
                for (int i = 0; i <= 6; i++) Box("Mullion", p, new Vector3(-10f + i * 20f / 6f, 6.95f, 10.02f), new Vector3(0.22f, 3.6f, 0.34f), i % 6 == 0 ? mCream : mChar, 0.06f);
            });

            // Steelwork: ledge, ribs, braces
            foreach (int k in Both)
            {
                Prop("Ledge", Vector3.zero, 0f, p =>
                {
                    Box("LedgeZ", p, new Vector3(0f, 5.1f, k * 9.92f), new Vector3(20f, 0.2f, 0.36f), mChar);
                    Box("LipZ", p, new Vector3(0f, 5.1f, k * 9.73f), new Vector3(20f, 0.07f, 0.05f), mOrange, 0.02f);
                });
                Prop("Ledge", Vector3.zero, 0f, p =>
                {
                    Box("LedgeX", p, new Vector3(k * 9.92f, 5.1f, 0f), new Vector3(0.36f, 0.2f, 19.4f), mChar);
                    Box("LipX", p, new Vector3(k * 9.73f, 5.1f, 0f), new Vector3(0.05f, 0.07f, 19.4f), mOrange, 0.02f);
                });
                Prop("Skylight beam", Vector3.zero, 0f, p => Box("Beam", p, new Vector3(k * 4.25f, top - 0.15f, 0f), new Vector3(0.3f, 0.5f, 19.9f), mCream, 0.05f));
                for (int i = 0; i < 4; i++) lamps.Add(Box("Strip", dressing, new Vector3(k * 9.86f, 5.42f, -7.5f + i * 5f), new Vector3(0.08f, 0.09f, 3.6f), mLampWarm, 0.03f).GetComponent<Renderer>());
                Prop("Wall pipes", Vector3.zero, 0f, p =>
                {
                    Pipe(p, new Vector3(k * 9.6f, 6.35f, -9.9f), new Vector3(k * 9.6f, 6.35f, 9.9f), 0.13f, mTeal);
                    Pipe(p, new Vector3(k * 9.68f, 6.02f, -9.9f), new Vector3(k * 9.68f, 6.02f, 9.9f), 0.07f, k < 0 ? mBrass : mOrange);
                });
            }
            var boss = MeshKit.Lathe("Boss", V(0, 0), V(0.16f, 0), V(0.16f, 0.05f), V(0.1f, 0.09f), V(0, 0.09f));
            foreach (float z in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
            {
                Prop("Roof rib", Vector3.zero, 0f, p => Box("RoofRib", p, new Vector3(0f, top - 0.12f, z), new Vector3(19.9f, 0.34f, 0.26f), mOrange, 0.05f));
                foreach (int k in Both)
                    Prop("Column", Vector3.zero, 0f, p =>
                    {
                        Box("Column", p, new Vector3(k * 9.8f, 7.05f, z), new Vector3(0.36f, 3.8f, 0.4f), mCream, 0.06f);
                        Box("Brace", p, new Vector3(k * 8.75f, 7.75f, z), new Vector3(0.2f, 3f, 0.2f), mOrange, 0.05f, new Vector3(0f, 0f, k * 42f));
                        Shape(boss, "Boss", p, new Vector3(k * 9.62f, 6.8f, z), mBrass, new Vector3(0f, 0f, k * 90f));
                    });
            }
            Prop("Air duct", Vector3.zero, 0f, p =>
            {
                Box("Duct", p, new Vector3(-8.3f, 8.45f, 0f), new Vector3(0.9f, 0.6f, 19.8f), mSteel, 0.1f);
                for (int i = 0; i < 4; i++)
                {
                    Box("DuctBand", p, new Vector3(-8.3f, 8.45f, -6.3f + i * 5f), new Vector3(0.98f, 0.68f, 0.14f), mChar, 0.08f);
                    Box("Grille", p, new Vector3(-8.3f, 8.12f, -7.8f + i * 5f), new Vector3(0.6f, 0.06f, 0.9f), mRubber, 0.02f);
                }
            });
            foreach (var (x, sag, m) in new[] { (-6.9f, 0.42f, mRubber), (-6.75f, 0.55f, mOrange), (7.6f, 0.45f, mRubber), (7.75f, 0.3f, mTeal) })
                Prop("Hanging cable", Vector3.zero, 0f, p =>
                {
                    for (int i = 0; i < 3; i++)
                        Shape(MeshKit.Tube($"Sling_{sag:0.00}", 0.024f, Vector3.zero, new Vector3(0f, -sag * 0.75f, 1.25f), new Vector3(0f, -sag, 2.5f), new Vector3(0f, -sag * 0.75f, 3.75f), new Vector3(0f, 0f, 5f)), "Cable", p, new Vector3(x, 8.7f, -7.5f + i * 5f), m);
                });
            foreach (int x in Both)
            foreach (float z in new[] { -5f, 0f, 5f })
            {
                var at = new Vector3(x * 6f, 8.05f, z);
                Box("LampHousing", dressing, at, new Vector3(0.55f, 0.22f, 2f), mChar, 0.08f);
                lamps.Add(Box("LampTube", dressing, at + Vector3.down * 0.1f, new Vector3(0.36f, 0.1f, 1.8f), mLampWarm, 0.04f).GetComponent<Renderer>());
                foreach (int e in Both) Rod("LampStem", dressing, at + new Vector3(0f, 0.1f, e * 0.7f), at + new Vector3(0f, 0.95f, e * 0.7f), 0.02f, mSteel);
            }

            ControlRoom(dressing);
            beacons = Airlock();
            HangarStuff(out hum);
            Overhead(out watchers, out fan);
            Ship(new Vector3(0f, 1.17f, 0f), 168f, 0);

            foreach (int x in Both) foreach (int z in Both) RoomLight(x * 5.5f, 6.9f, z * 5.2f, 1.3f, 15f);
            Lamp("PlanetGlow", stRoot, LightType.Point, new Vector3(-3f, 7f, 8.8f), C(90, 220, 225), 0.7f, 11f);
            Emergency(new Vector3(-5.9f, 4.4f, 9.98f), 0f, 1.0f, 11f);
            Emergency(new Vector3(9.98f, 4.4f, -4.6f), 90f, 1.0f, 11f);
            Emergency(new Vector3(-9.98f, 4.4f, -1.5f), -90f, 1.0f, 11f);
            Motes(new Vector3(0f, 4.2f, 0f), new Vector3(19f, 7.5f, 19f));
        }

        static void Pipe(Transform root, Vector3 a, Vector3 b, float r, Material mat)
        {
            Rod("Pipe", root, a, b, r, mat);
            var flange = MeshKit.Lathe($"Flange_{r:0.###}", V(r, -0.06f), V(r * 1.45f, -0.06f), V(r * 1.45f, 0.06f), V(r, 0.06f));
            for (int i = 0; i < 6; i++) Shape(flange, "Flange", root, Vector3.Lerp(a, b, (i + 0.65f) / 6f), mSteel, FaceForward);
        }

        /// <summary>Lit office above the south wall, where someone could be watching.</summary>
        static void ControlRoom(Transform root)
        {
            Prop("Control room window", Vector3.zero, 0f, p =>
            {
                Box("SouthSill", p, new Vector3(0f, 5.6f, -10.1f), new Vector3(9.4f, 0.8f, 0.4f), mTeal, 0.06f);
                for (int i = -2; i <= 2; i++) Box("RoomPost", p, new Vector3(i * 2.3f, 7.2f, -10.08f), new Vector3(0.12f, 2.5f, 0.2f), mChar);
            });
            Glass("Control room glass", new Vector3(0f, 7.17f, -10.12f), Quaternion.Euler(0f, 180f, 0f), 9.4f, 2.4f);
            foreach (int k in Both) Box("RoomSide", root, new Vector3(k * 4.7f, 7.1f, -11.3f), new Vector3(0.1f, 3f, 2.2f), mChar);
            Card("RoomBack", root, new Vector3(0f, 7.1f, -12.4f), V(9.4f, 3.4f), mWarmRoom, new Vector3(0f, 180f, 0f));
            Box("RoomFloor", root, new Vector3(0f, 5.8f, -11.3f), new Vector3(9.4f, 0.1f, 2.2f), mChar);
            Box("RoomCeil", root, new Vector3(0f, 8.6f, -11.3f), new Vector3(9.4f, 0.1f, 2.2f), mChar);
            Box("Desk", root, new Vector3(1f, 6.25f, -11.1f), new Vector3(4.6f, 0.8f, 0.7f), mChar, 0.08f);
            for (int i = 0; i < 3; i++) Box("Monitor", root, new Vector3(-0.4f + i * 1.3f, 6.95f, -11.15f), new Vector3(0.9f, 0.55f, 0.08f), mRubber, 0.03f, new Vector3(-8f, 0f, 0f));
            Plant(root, new Vector3(-3.4f, 5.85f, -11f), 1.8f);
        }

        static Transform[] Airlock()
        {
            var spin = new Vector3(0f, 0f, 90f); // turns lathed shapes to face into the room
            Prop("Airlock door", Vector3.zero, 0f, p =>
            {
                Box("Plate", p, new Vector3(9.93f, 1.85f, 0f), new Vector3(0.16f, 3.5f, 3.5f), mChar, 0.06f, solid: true);
                Shape(MeshKit.Torus(1.45f, 0.15f), "Ring", p, new Vector3(9.82f, 1.85f, 0f), mOrange, spin);
                Shape(MeshKit.Lathe("Door", V(0, 0), V(1.36f, 0), V(1.36f, 0.1f), V(1.18f, 0.14f), V(1.12f, 0.08f), V(0.62f, 0.08f), V(0.56f, 0.16f), V(0.4f, 0.18f), V(0.36f, 0.1f), V(0, 0.1f)),
                    "Door", p, new Vector3(9.86f, 1.85f, 0f), mSteel, spin);
                Shape(MeshKit.Lathe("Porthole", V(0.35f, 0), V(0, 0.05f)), "Porthole", p, new Vector3(9.76f, 1.85f, 0f), mVisor, spin);
                Shape(MeshKit.Torus(0.9f, 0.012f), "Seal", p, new Vector3(9.775f, 1.85f, 0f), mLampCool, spin);
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI / 4f;
                    Box("Clamp", p, new Vector3(9.78f, 1.85f + 1.45f * Mathf.Sin(a), 1.45f * Mathf.Cos(a)), new Vector3(0.2f, 0.34f, 0.2f), mChar, 0.04f, new Vector3(-(i + 0.5f) * 45f + 90f, 0f, 0f));
                }
                Box("Panel", p, new Vector3(9.83f, 0.45f, -1.5f), new Vector3(0.1f, 0.34f, 0.24f), mShell, 0.03f);
                Card("Keypad", p, new Vector3(9.776f, 0.45f, -1.5f), V(0.21f, 0.28f), Glow("Keypad", Color.white, 0.8f, Tex("keypad")), new Vector3(0f, 90f, 0f));
                Handwheel(p, new Vector3(9.6f, 1.85f, 0f), 0.3f, Vector3.left, mYellow);
                for (int i = 0; i < 12; i++) // bolts round the door's inner ring
                {
                    float a = i * Mathf.PI / 6f;
                    Bolt(p, new Vector3(9.74f, 1.85f + 1.24f * Mathf.Sin(a), 1.24f * Mathf.Cos(a)), Vector3.left, 0.035f);
                }
                foreach (int k in Both)
                {
                    foreach (float y in new[] { 0.28f, 3.42f }) Bolt(p, new Vector3(9.85f, y, k * 1.58f), Vector3.left, 0.05f);
                    Rod("PistonSleeve", p, new Vector3(9.74f, 3.3f, k * 1.35f), new Vector3(9.7f, 2.82f, k * 0.98f), 0.05f, mTeal);
                    Rod("Piston", p, new Vector3(9.7f, 2.82f, k * 0.98f), new Vector3(9.68f, 2.4f, k * 0.66f), 0.028f, mSteel);
                    Part(PrimitiveType.Sphere, "Joint", p, new Vector3(9.68f, 2.4f, k * 0.66f), Vector3.one * 0.12f, mChar);
                    Shape(MeshKit.Tube($"AirHose{k}", 0.032f, new Vector3(9.84f, 3.5f, k * 1.2f), new Vector3(9.72f, 4.1f, k * 1.35f), new Vector3(9.78f, 4.7f, k * 1.15f), new Vector3(9.66f, 5.3f, k * 1.0f), new Vector3(9.66f, 5.95f, k * 1.0f)), "AirHose", p, Vector3.zero, mRubber);
                }
                Box("SignBox", p, new Vector3(9.93f, 4.1f, 0f), new Vector3(0.18f, 0.5f, 1.7f), mChar, 0.05f);
            });
            Card("Sign", dressing, new Vector3(9.83f, 4.1f, 0f), V(1.6f, 0.4f), Glow("AirlockSign", Color.white, 1.5f, Tex("sign_airlock")), new Vector3(0f, 90f, 0f));

            var beacons = new List<Transform>();
            foreach (int k in Both)
            {
                var at = new Vector3(9.72f, 5.2f, k * 1.7f);
                Shape(MeshKit.Lathe("BeaconBase", V(0.16f, 0), V(0.16f, 0.07f), V(0, 0.07f)), "BeaconBase", dressing, at, mChar);
                Shape(MeshKit.Lathe("BeaconDome", V(0.12f, 0.07f), V(0.12f, 0.2f), V(0.09f, 0.27f), V(0, 0.3f)), "BeaconDome", dressing, at, mAmber);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.15f;
                    Shape(MeshKit.Tube($"Cage{i}", 0.007f, d + Vector3.up * 0.06f, d + Vector3.up * 0.24f, d * 0.6f + Vector3.up * 0.34f, Vector3.up * 0.36f, d * -0.6f + Vector3.up * 0.34f, -d + Vector3.up * 0.24f, -d + Vector3.up * 0.06f), "Cage", dressing, at, mChar);
                }
                var l = Lamp("BeaconLight", stRoot, LightType.Spot, at + Vector3.up * 0.15f, C(255, 140, 30), 3f, 9f);
                l.spotAngle = 70f;
                l.renderMode = LightRenderMode.Auto;
                l.transform.localRotation = Quaternion.Euler(0f, k * 90f, 0f);
                beacons.Add(l.transform);
            }
            return beacons.ToArray();
        }

        static void HangarStuff(out DirtMaskSurface hum)
        {
            // Cargo
            Crate("Crate_A", "Noodle crate", new Vector3(-5f, 0f, 3f), new Vector3(2f, 1.5f, 2f), "crate_a");
            Crate("Crate_B", "Small crate", new Vector3(-2.9f, 0f, 4.2f), new Vector3(1.5f, 1f, 1.5f), "crate_b");
            hum = MonsterCrate("Humming crate", new Vector3(5.6f, 0f, -2f), 0f, 1f, "crate_c"); // StationLitter.cs
            hum.gameObject.name = "Crate_C"; // the story looks for it
            Crate("Crate_C_Top", "Plant crate", new Vector3(5.6f, 2f, -2f), new Vector3(1.5f, 1.2f, 1.5f), "crate_ctop");
            Incinerator(new Vector3(-10f, 0f, 0.4f), -90f);

            Prop("Solar panel", new Vector3(4.2f, 0f, 6.4f), 0f, SolarPanel);

            // Crew lockers, one per player colour, with a bench
            Prop("Crew lockers", Vector3.zero, 0f, p =>
            {
                for (int i = 0; i < 4; i++)
                {
                    float z = -7.1f + i * 0.74f;
                    Box("Locker", p, new Vector3(-9.72f, 1.09f, z), new Vector3(0.54f, 2.18f, 0.73f), mChar, 0.03f, solid: true);
                    Card("LockerDoor", p, new Vector3(-9.443f, 1.09f, z), V(0.68f, 2.08f), Picture($"locker_{i + 1}", 0.5f), new Vector3(0f, -90f, 0f));
                    Shape(MeshKit.Tube("LockerHandle", 0.011f, new Vector3(0f, -0.09f, 0f), new Vector3(0.045f, -0.08f, 0f), new Vector3(0.045f, 0.08f, 0f), new Vector3(0f, 0.09f, 0f)), "Handle", p, new Vector3(-9.44f, 1.05f, z + 0.225f), mSteel);
                    foreach (float y in new[] { 0.35f, 1.8f }) Rod("Hinge", p, new Vector3(-9.435f, y - 0.06f, z - 0.33f), new Vector3(-9.435f, y + 0.06f, z - 0.33f), 0.014f, mSteel);
                    Box("NamePlate", p, new Vector3(-9.438f, 1.62f, z), new Vector3(0.012f, 0.06f, 0.24f), mBrass, 0.004f);
                }
                // A padlock on number 4. They know what they did.
                Box("Padlock", p, new Vector3(-9.385f, 0.9f, -4.655f), new Vector3(0.03f, 0.075f, 0.07f), mBrass, 0.01f);
                Card("Rookie", p, new Vector3(-9.4365f, 0.62f, -7.1f), V(0.26f, 0.26f), Picture("rookie"), new Vector3(0f, -90f, 0f));
                Box("Toolbox", p, new Vector3(-9.7f, 2.29f, -6.98f), new Vector3(0.26f, 0.2f, 0.5f), mRedPaint, 0.03f);
                Shape(MeshKit.Tube("BoxHandle", 0.013f, new Vector3(0f, 0f, -0.12f), new Vector3(0f, 0.07f, -0.1f), new Vector3(0f, 0.07f, 0.1f), new Vector3(0f, 0f, 0.12f)), "BoxHandle", p, new Vector3(-9.7f, 2.39f, -6.98f), mChar);
                for (int i = 0; i < 3; i++) Box("Towel", p, new Vector3(-9.7f, 2.215f + i * 0.062f, -6.2f + i * 0.012f), new Vector3(0.3f, 0.06f, 0.38f), i == 1 ? mOrange : mPaper, 0.028f);
                Shape(MeshKit.Capsule(0.09f, 0.46f), "SpareTank", p, new Vector3(-9.7f, 2.27f, -5.3f), mTeal, FaceForward);
                foreach (float z in new[] { -0.1f, 0.1f }) Shape(MeshKit.Torus(0.091f, 0.01f), "SpareBand", p, new Vector3(-9.7f, 2.27f, -5.3f + z), mBrass, FaceForward);
            });
            Prop("Locker bench", Vector3.zero, 0f, p =>
            {
                Box("BenchTop", p, new Vector3(-8.2f, 0.48f, -6f), new Vector3(0.42f, 0.08f, 2.4f), mOrange, 0.03f);
                foreach (int k in Both) Box("BenchLeg", p, new Vector3(-8.2f, 0.22f, -6f + k * 0.9f), new Vector3(0.3f, 0.45f, 0.08f), mChar, 0.02f);
                Solid("BenchSolid", p, new Vector3(-8.2f, 0.26f, -6f), new Vector3(0.42f, 0.52f, 2.4f));
                Box("LunchBox", p, new Vector3(-8.2f, 0.605f, -5.25f), new Vector3(0.2f, 0.17f, 0.32f), mTeal, 0.035f, new Vector3(0f, 12f, 0f));
                Shape(MeshKit.Tube("LunchHandle", 0.01f, new Vector3(0f, 0f, -0.07f), new Vector3(0f, 0.05f, -0.055f), new Vector3(0f, 0.05f, 0.055f), new Vector3(0f, 0f, 0.07f)), "LunchHandle", p, new Vector3(-8.2f, 0.69f, -5.25f), mChar, new Vector3(0f, 12f, 0f));
                Mug(p, new Vector3(-8.12f, 0.52f, -5.75f), mOrange, 40f);
                Shape(MeshKit.Capsule(0.06f, 0.36f), "RolledTowel", p, new Vector3(-8.22f, 0.575f, -6.75f), mPaper, new Vector3(90f, 8f, 0f));
            });

            // Where the terminal used to stand, before head office moved it "for security"
            Prop("Workbench", new Vector3(5.4f, 0f, -10f), 180f, p =>
            {
                Box("Top", p, new Vector3(0f, 0.9f, -0.4f), new Vector3(2.2f, 0.08f, 0.76f), mWood, 0.02f, solid: true);
                foreach (int k in Both) Box("Leg", p, new Vector3(k * 0.98f, 0.43f, -0.4f), new Vector3(0.12f, 0.86f, 0.68f), mChar, 0.02f, solid: true);
                Box("LowShelf", p, new Vector3(0f, 0.28f, -0.4f), new Vector3(1.9f, 0.05f, 0.64f), mSteel, 0.015f);
                Box("PegBoard", p, new Vector3(0f, 1.6f, -0.02f), new Vector3(2.1f, 1f, 0.04f), mTeal, 0.015f);
                for (int i = 0; i < 5; i++) // spanners, small to large
                {
                    float s = 0.6f + i * 0.13f;
                    Rod("Spanner", p, new Vector3(-0.85f + i * 0.2f, 1.75f, -0.055f), new Vector3(-0.85f + i * 0.2f, 1.75f - 0.42f * s, -0.055f), 0.014f * s, mSteel);
                    Shape(MeshKit.Torus(0.035f, 0.013f), "SpannerEnd", p, new Vector3(-0.85f + i * 0.2f, 1.78f, -0.055f), mSteel, FaceForward);
                }
                Rod("HammerShaft", p, new Vector3(0.35f, 1.3f, -0.06f), new Vector3(0.35f, 1.72f, -0.06f), 0.018f, mWood);
                Box("HammerHead", p, new Vector3(0.35f, 1.75f, -0.06f), new Vector3(0.22f, 0.07f, 0.07f), mChar, 0.015f);
                Shape(MeshKit.Torus(0.16f, 0.025f), "CableLoop", p, new Vector3(0.78f, 1.6f, -0.07f), mOrange, FaceForward);
                Box("ViceBase", p, new Vector3(-0.75f, 1.02f, -0.55f), new Vector3(0.2f, 0.16f, 0.26f), mRedPaint, 0.03f);
                Box("ViceJaw", p, new Vector3(-0.75f, 1.12f, -0.72f), new Vector3(0.22f, 0.1f, 0.05f), mSteel, 0.012f);
                Rod("ViceScrew", p, new Vector3(-0.75f, 1.03f, -0.66f), new Vector3(-0.75f, 1.03f, -0.86f), 0.018f, mSteel);
                Box("Toolbox", p, new Vector3(0.55f, 1.05f, -0.35f), new Vector3(0.5f, 0.22f, 0.26f), mRedPaint, 0.03f);
                Box("PartsBin", p, new Vector3(-0.4f, 0.4f, -0.4f), new Vector3(0.5f, 0.2f, 0.36f), mYellow, 0.03f);
                Box("PartsBin", p, new Vector3(0.3f, 0.4f, -0.4f), new Vector3(0.5f, 0.2f, 0.36f), mOrange, 0.03f);
                Mug(p, new Vector3(0f, 0.94f, -0.6f), mShell, 200f);
            });
            Framed("Poster", new Vector3(7.5f, 2.15f, -9.98f), 180f, "poster_repeat", 0.95f, 1.33f);
            Framed("Poster", new Vector3(8.75f, 2.15f, -9.98f), 180f, "poster_smile", 0.95f, 1.33f);
            Clipboard(new Vector3(3.7f, 1.6f, -9.98f), 180f);
            Extinguisher(new Vector3(3.0f, 1.0f, -9.98f), 180f);

            Prop("Fuel tanks", Vector3.zero, 0f, FuelTanks);
            Drum(new Vector3(9.3f, 0f, -9.3f), mOrange, "drum_lemon", new Vector3(-1f, 0f, 1f));
            Drum(new Vector3(8.35f, 0f, -8.3f), mTeal, "drum_soap", new Vector3(-1f, 0f, 0.6f));
            Drum(new Vector3(9.35f, 0f, -8.5f), mYellow, "drum_goo", new Vector3(-1f, 0f, 0.3f));
            MopBucket(new Vector3(-6.6f, 0f, -8.9f), 0f);
            WetSign(new Vector3(-2.6f, 0f, -2.6f), 20f);
            WetSign(new Vector3(-7.3f, 0f, 8.3f), -25f);
        }

        static void SolarPanel(Transform p)
        {
            Shape(MeshKit.Lathe("SolarPost", V(0, 0), V(0.45f, 0), V(0.45f, 0.08f), V(0.16f, 0.2f), V(0.09f, 0.3f), V(0.09f, 2f), V(0, 2f)), "Post", p, Vector3.zero, mSteel);
            Solid("PostSolid", p, new Vector3(0f, 1f, 0f), new Vector3(0.3f, 2f, 0.3f));
            Shape(MeshKit.Lathe("SolarCollar", V(0.09f, 0), V(0.14f, 0.02f), V(0.14f, 0.16f), V(0.09f, 0.18f)), "Collar", p, new Vector3(0f, 1.2f, 0f), mOrange);
            var panel = Pivot("Panel", p, new Vector3(0f, 2.1f, 0f));
            panel.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            Box("Backing", panel, new Vector3(0f, -0.005f, 0f), new Vector3(3.06f, 0.07f, 1.86f), mSteel, 0.02f, solid: true);
            Card("Cells", panel, new Vector3(0f, 0.035f, 0f), V(3f, 1.8f), Picture("solar", 0.95f, true), new Vector3(90f, 0f, 0f));
            foreach (int k in Both)
            {
                Rod("Strut", p, new Vector3(0f, 1.25f, 0f), new Vector3(k * 1.1f, 2.03f, 0f), 0.03f, mSteel);
                Box("FrameLong", panel, new Vector3(0f, 0.035f, k * 0.92f), new Vector3(3.12f, 0.06f, 0.05f), mShell, 0.012f);
                Box("FrameShort", panel, new Vector3(k * 1.535f, 0.035f, 0f), new Vector3(0.05f, 0.06f, 1.88f), mShell, 0.012f);
                Box("Spar", panel, new Vector3(k * 0.75f, -0.07f, 0f), new Vector3(0.09f, 0.08f, 1.7f), mSteel, 0.02f);
            }
            Box("Junction", panel, new Vector3(0.3f, -0.1f, 0.35f), new Vector3(0.34f, 0.12f, 0.26f), mOrange, 0.03f);
            for (int i = 0; i < 8; i++) Bolt(p, new Vector3(Mathf.Cos(i * Mathf.PI / 4f) * 0.38f, 0.095f, Mathf.Sin(i * Mathf.PI / 4f) * 0.38f), Vector3.up, 0.028f);
            Dial(p, new Vector3(0f, 1.0f, -0.105f), 0.07f, Vector3.back);
            Rod("Crank", p, new Vector3(0.13f, 1.28f, 0f), new Vector3(0.3f, 1.28f, 0f), 0.02f, mSteel);
            Rod("CrankArm", p, new Vector3(0.3f, 1.28f, 0f), new Vector3(0.3f, 1.12f, 0.06f), 0.018f, mSteel);
            Rod("CrankKnob", p, new Vector3(0.3f, 1.12f, 0.06f), new Vector3(0.42f, 1.12f, 0.06f), 0.026f, mRedPaint);
        }

        static void FuelTanks(Transform p)
        {
            Box("Skid", p, new Vector3(9.05f, 0.1f, 8.2f), new Vector3(1.5f, 0.2f, 3.1f), mChar, 0.04f, solid: true);
            var tank = MeshKit.Lathe("FuelTank", V(0.3f, 0), V(0.55f, 0.06f), V(0.64f, 0.22f), V(0.64f, 2.1f), V(0.55f, 2.3f), V(0.34f, 2.42f), V(0, 2.46f));
            var band = MeshKit.Lathe("TankBand", V(0.64f, 0), V(0.665f, 0.01f), V(0.665f, 0.15f), V(0.64f, 0.16f));
            foreach (float z in new[] { 7.45f, 8.95f })
            {
                var c = new Vector3(9.05f, 0.2f, z);
                Shape(tank, "FuelTank", p, c, mCream);
                foreach (float y in new[] { 0.5f, 1.75f }) Shape(band, "TankBand", p, c + Vector3.up * y, mOrange);
                Shape(MeshKit.Lathe("TankValve", V(0.1f, 0), V(0.1f, 0.12f), V(0.18f, 0.12f), V(0.18f, 0.17f), V(0, 0.17f)), "TankValve", p, c + Vector3.up * 2.43f, mBrass);
                Solid("TankSolid", p, c + Vector3.up * 1.2f, new Vector3(1.15f, 2.4f, 1.15f));
                Card("Spicy", p, c + new Vector3(-0.662f, 0.98f, 0f), V(0.46f, 0.46f), Picture("spicy"), new Vector3(0f, 90f, 0f));
                Dial(p, c + new Vector3(-0.66f, 1.47f, 0f), 0.095f, Vector3.left);
                Handwheel(p, c + new Vector3(0f, 2.72f, 0f), 0.16f, Vector3.up, mRedPaint);
                for (int i = 0; i < 10; i++) Bolt(p, c + new Vector3(Mathf.Cos(i * Mathf.PI / 5f) * 0.45f, 2.375f, Mathf.Sin(i * Mathf.PI / 5f) * 0.45f), Vector3.up, 0.024f);
            }
            Shape(MeshKit.Tube("TankLink", 0.045f, new Vector3(-0.1f, 0f, -0.6f), new Vector3(-0.14f, 0.16f, -0.35f), new Vector3(-0.14f, 0.2f, 0f), new Vector3(-0.14f, 0.16f, 0.35f), new Vector3(-0.1f, 0f, 0.6f)), "TankLink", p, new Vector3(9.05f, 2.62f, 8.2f), mBrass);
            Shape(MeshKit.Tube("FuelHose", 0.04f, new Vector3(-0.66f, 0.42f, 0f), new Vector3(-0.95f, 0.3f, -0.05f), new Vector3(-0.98f, 0.06f, -0.4f), new Vector3(-0.8f, 0.045f, -0.85f), new Vector3(-0.35f, 0.045f, -1.05f)), "FuelHose", p, new Vector3(9.05f, 0f, 7.45f), mHose);
            for (int i = 0; i < 2; i++) Shape(MeshKit.Torus(0.21f, 0.04f), "HoseCoil", p, new Vector3(8.75f, 0.045f + i * 0.078f, 6.3f), mHose);
            Shape(MeshKit.Lathe("HoseNozzle", V(0.04f, 0), V(0.05f, 0.03f), V(0.04f, 0.09f), V(0.022f, 0.2f), V(0, 0.2f)), "HoseNozzle", p, new Vector3(8.75f, 0.16f, 6.3f), mBrass, new Vector3(75f, 210f, 0f));
        }

        static void Overhead(out Transform[] watchers, out Transform fan)
        {
            // Tannoy horns either side of the control room
            foreach (int k in Both)
                Prop("Tannoy", new Vector3(k * 5.6f, 6.9f, -9.93f), 0f, p =>
                {
                    Box("HornMount", p, Vector3.zero, new Vector3(0.18f, 0.24f, 0.14f), mChar, 0.03f);
                    Shape(MeshKit.SmoothLathe("Horn", V(0.05f, 0), V(0.07f, 0.12f), V(0.12f, 0.3f), V(0.27f, 0.48f), V(0.25f, 0.475f), V(0.09f, 0.28f), V(0.04f, 0.14f), V(0, 0.13f)), "Horn", p, new Vector3(0f, 0f, 0.06f), mYellow, new Vector3(102f, k * -20f, 0f));
                });
            Prop("Spill sign", Vector3.zero, 0f, p =>
            {
                Box("SpillBox", p, new Vector3(9.62f, 7.6f, 5f), new Vector3(0.22f, 1.1f, 2.5f), mChar, 0.05f);
                Card("SpillSign", p, new Vector3(9.5f, 7.6f, 5f), V(2.4f, 1f), Glow("SpillSign", Color.white, 1.3f, Tex("sign_spill")), new Vector3(0f, 90f, 0f));
            });

            // Extractor fan, set in a ring on the west wall
            var c = new Vector3(-9.96f, 7.55f, 0f);
            Shape(MeshKit.Lathe("FanRing", V(0.72f, 0), V(0.82f, 0), V(0.82f, 0.16f), V(0.72f, 0.2f), V(0.68f, 0.16f), V(0.68f, 0)), "FanRing", dressing, c, mOrange, new Vector3(0f, 0f, -90f));
            Shape(MeshKit.Disc(0.7f), "FanDark", dressing, c + Vector3.right * 0.01f, mRubber, new Vector3(0f, 0f, -90f));
            fan = Pivot("Fan", dressing, c + Vector3.right * 0.09f);
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(i * 72f, 0f, 0f);
                Box("Blade", fan, q * new Vector3(0f, 0.36f, 0f), new Vector3(0.02f, 0.56f, 0.24f), mSteel, 0.008f, (q * Quaternion.Euler(0f, 24f, 0f)).eulerAngles);
            }
            Part(PrimitiveType.Sphere, "Hub", fan, Vector3.zero, new Vector3(0.16f, 0.22f, 0.22f), mChar);
            for (int i = -1; i <= 1; i++) Rod("FanGuard", dressing, c + new Vector3(0.2f, -0.7f, i * 0.3f), c + new Vector3(0.2f, 0.7f, i * 0.3f), 0.012f, mChar);
            movers.Add(fan);

            // Two security cameras that watch you work
            var cams = new List<Transform>();
            foreach (var at in new[] { new Vector3(-9.55f, 5.75f, 9.3f), new Vector3(9.5f, 5.75f, -9.4f) }) cams.Add(SecurityCamera(at, Mathf.Sign(at.x) * 0.3f));
            watchers = cams.ToArray();
        }

        static Transform SecurityCamera(Vector3 at, float wall)
        {
            Rod("CamArm", dressing, at + new Vector3(wall, 0.25f, 0f), at + Vector3.up * 0.1f, 0.03f, mSteel);
            var cam = Pivot("SecurityCamera", dressing, at);
            Box("Case", cam, Vector3.zero, new Vector3(0.17f, 0.17f, 0.4f), mShell, 0.03f);
            Box("Hood", cam, new Vector3(0f, 0.1f, 0.04f), new Vector3(0.21f, 0.025f, 0.46f), mOrange, 0.01f);
            Shape(MeshKit.Lathe("Lens", V(0.07f, 0), V(0.075f, 0.09f), V(0.06f, 0.09f), V(0.055f, 0.06f), V(0, 0.07f)), "Lens", cam, new Vector3(0f, 0f, 0.19f), mVisor, FaceForward);
            Part(PrimitiveType.Sphere, "RecLight", cam, new Vector3(0.055f, 0.055f, 0.2f), Vector3.one * 0.028f, mRed);
            movers.Add(cam);
            return cam;
        }

        // ---------------- The other rooms ----------------

        static void Corridor()
        {
            Room("Corridor", -10f, 10.3f, 14f, 13.3f, 3.4f, "room_corridor", "floor_deck",
                Hole.Door('S', -7.5f, 2.6f, 3f), Hole.Door('S', 12.1f), Hole.Door('N', -5f), Hole.Door('N', 3.5f), Hole.Door('N', 11f));
            Doorway(new Vector3(-7.5f, 0f, 10.15f), true, 2.6f, 3f, null, null);
            Doorway(new Vector3(-5f, 0f, 13.45f), true, 2f, 2.5f, "canteen", null);
            Doorway(new Vector3(3.5f, 0f, 13.45f), true, 2f, 2.5f, "supply", null);
            Doorway(new Vector3(11f, 0f, 13.45f), true, 2f, 2.5f, "generator", null);
            for (int i = 0; i < 4; i++) CeilingLamp(-7f + i * 6f, 3.4f, 11.8f, 1.8f, true);
            RoomLight(-5f, 3f, 11.8f, 1.1f, 10f);
            RoomLight(8f, 3f, 11.8f, 1.1f, 10f);
            Emergency(new Vector3(-0.8f, 2.7f, 13.28f), 0f, 0.9f);
            Emergency(new Vector3(8.2f, 2.7f, 13.28f), 0f, 0.8f, 7f);

            WallPipes(new Vector3(2.45f, 3.1f, 10.3f), 180f, 16.3f, mTeal, mBrass);
            ElectricLock(new Vector3(10.65f, 1.45f, 10.3f), 180f, new Vector3(12.1f, 1.4f, 10.4f));
            Prop("Bench", new Vector3(6.6f, 0f, 10.3f), 180f, p =>
            {
                Box("Seat", p, new Vector3(0f, 0.55f, -0.4f), new Vector3(1.9f, 0.08f, 0.42f), mOrange, 0.03f, solid: true);
                Box("Back", p, new Vector3(0f, 0.95f, -0.08f), new Vector3(1.9f, 0.34f, 0.06f), mOrange, 0.025f);
                foreach (int k in Both) Box("Leg", p, new Vector3(k * 0.75f, 0.27f, -0.35f), new Vector3(0.09f, 0.54f, 0.5f), mChar, 0.02f);
            });
            Framed("Cleaning rota", new Vector3(-1.9f, 1.6f, 13.28f), 0f, "rota", 0.9f, 1.2f, mOrange);
            Framed("Poster", new Vector3(6.6f, 1.6f, 13.28f), 0f, "poster_smile", 0.9f, 1.26f);
            Extinguisher(new Vector3(1.4f, 0.8f, 13.28f), 0f);
            Crate("Crate_D", "Corridor crate", new Vector3(-0.2f, 0f, 10.95f), new Vector3(1.2f, 0.9f, 1.1f), "crate_b");
            WetSign(new Vector3(6.2f, 0f, 12.4f), 60f);
            Bin(new Vector3(-9.6f, 0f, 12.9f));
        }

        static void Canteen()
        {
            Room("Canteen", -10f, 13.6f, -0.5f, 22.6f, 3.6f, "room_canteen", "floor_canteen", Hole.Door('S', -5f), Hole.Window('N', -5.2f, 5f, 1.25f, 2.95f));
            CanteenTable(new Vector3(-6.9f, 0f, 18.2f), 90f, 0);
            CanteenTable(new Vector3(-4.0f, 0f, 18.2f), 90f, 1);
            CanteenTable(new Vector3(-5.4f, 0f, 21.2f), 0f, 2);

            Counter("Serving counter", new Vector3(-0.5f, 0f, 17.6f), 90f, 4.4f, mTeal, p =>
            {
                SoupPot(p, new Vector3(-1.5f, 0.975f, -0.36f), true);
                Rod("Ladle", p, new Vector3(-1.42f, 1.18f, -0.4f), new Vector3(-1.2f, 1.5f, -0.45f), 0.012f, mSteel);
                for (int i = 0; i < 7; i++) Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, new Vector3(-0.8f, 0.975f + i * 0.014f, -0.4f), mPaper);
                Box("Till", p, new Vector3(1.5f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mRedPaint, 0.04f);
                Box("TillTop", p, new Vector3(1.5f, 1.3f, -0.26f), new Vector3(0.36f, 0.16f, 0.1f), mChar, 0.02f);
                for (int i = 0; i < 9; i++) Box("TillKey", p, new Vector3(1.4f + i % 3 * 0.1f, 1.235f, -0.5f + i / 3 * 0.075f), new Vector3(0.07f, 0.02f, 0.05f), mShell, 0.008f);
                for (int i = 0; i < 5; i++) Box("Toast", p, new Vector3(0.05f + i * 0.05f, 1.05f, -0.36f), new Vector3(0.022f, 0.13f, 0.13f), mWood, 0.01f);
                Box("ToastRack", p, new Vector3(0.15f, 0.985f, -0.36f), new Vector3(0.32f, 0.02f, 0.16f), mSteel, 0.008f);
                Duck(p, new Vector3(0.75f, 0.975f, -0.5f), 0.2f, 160f);
            });
            Framed("Menu board", new Vector3(-0.52f, 2.5f, 17.6f), 90f, "menu_board", 2.4f, 1f, mWood);
            Fridge(new Vector3(-0.5f, 0f, 21.6f), 90f, true);
            Vending(new Vector3(-1.4f, 0f, 13.6f), 180f, "vending", "Snack machine");
            OrderChart(new Vector3(-9.98f, 1.75f, 17.4f), -90f);
            Framed("Poster", new Vector3(-9.98f, 1.7f, 20.2f), -90f, "poster_repeat", 0.85f, 1.19f);
            Crate("Crate_E", "Potato crate", new Vector3(-9.3f, 0f, 21.9f), new Vector3(1.1f, 0.95f, 1.1f), "crate_a");
            Bin(new Vector3(-9.55f, 0f, 14.1f));
            Extinguisher(new Vector3(-3.3f, 0.8f, 13.62f), 180f);
            WallPipes(new Vector3(-9.98f, 3.3f, 18.1f), -90f, 8.8f, mOrange, mSteel);
            foreach (float x in new[] { -7.2f, -3f }) CeilingLamp(x, 3.6f, 18f, 3f, false);
            RoomLight(-7f, 3f, 18f, 1.2f, 9f);
            RoomLight(-3f, 3f, 18f, 1.2f, 9f);
            Emergency(new Vector3(-9.98f, 2.85f, 15.2f), -90f, 1f, 9f);
        }

        static void SupplyOffice()
        {
            Room("Supply Office", 0.5f, 13.6f, 6.5f, 19.6f, 3.4f, "room_office", "floor_office", Hole.Door('S', 3.5f));
            Terminal(new Vector3(3.5f, 0f, 19.6f), 0f);
            Desk(new Vector3(6.5f, 0f, 16f), 90f);
            Chair(new Vector3(5.05f, 0f, 16.1f), 80f, mOrange);
            Shelves("Supply shelves", new Vector3(0.5f, 0f, 16f), -90f, 1.9f, 3);
            Shelves("Supply shelves", new Vector3(0.5f, 0f, 18.1f), -90f, 1.9f, 8);
            Cabinet(new Vector3(5.2f, 0f, 19.6f), 0f, mTeal, "plant");
            Cabinet(new Vector3(5.75f, 0f, 19.6f), 0f, mTeal);
            Clipboard(new Vector3(2.1f, 1.6f, 19.58f), 0f);
            Framed("Poster", new Vector3(6.48f, 1.8f, 18.2f), 90f, "poster_smile", 0.8f, 1.12f);
            Bin(new Vector3(6.1f, 0f, 14.05f));
            CeilingLamp(3.5f, 3.4f, 16.6f, 2.4f, false);
            RoomLight(3.5f, 2.9f, 16.4f, 1.2f, 8f);
            Emergency(new Vector3(6.48f, 2.8f, 14.8f), 90f, 0.8f, 7f);
        }

        static void GeneratorRoom()
        {
            Room("Generator Room", 7.5f, 13.6f, 14.5f, 21.6f, 3.6f, "room_machine", "floor_deck", Hole.Door('S', 11f));
            Generator(new Vector3(11.4f, 0f, 21.5f), 0f);
            PowerPanel(new Vector3(14.48f, 0f, 16.7f), 90f);
            Drum(new Vector3(8f, 0f, 14.15f), mRedPaint, "drum_goo", new Vector3(1f, 0f, 0.6f));
            Drum(new Vector3(8.75f, 0f, 14.05f), mTeal, "drum_soap", new Vector3(0.4f, 0f, 1f));
            Shelves("Spare parts", new Vector3(7.5f, 0f, 17.4f), -90f, 2.2f, 21);
            WallPipes(new Vector3(7.52f, 3.3f, 17.6f), -90f, 7.8f, mRedPaint, mBrass);
            WallPipes(new Vector3(11f, 3.3f, 21.58f), 0f, 6.8f, mTeal, mOrange);
            Extinguisher(new Vector3(13.3f, 0.8f, 13.62f), 180f);
            Crate("Crate_F", "Parts crate", new Vector3(13.7f, 0f, 14.4f), new Vector3(1.1f, 0.8f, 1.1f), "crate_b");
            CeilingLamp(9.8f, 3.6f, 17f, 2.4f, false);
            CeilingLamp(12.4f, 3.6f, 17f, 2.4f, false);
            RoomLight(11f, 3f, 17f, 1.4f, 9f);
            Emergency(new Vector3(14.48f, 2.9f, 18.9f), 90f, 1f, 9f);
        }

        static void CrewQuarters()
        {
            Room("Crew Quarters", -18.3f, 3.5f, -10.3f, 10f, 3.4f, "room_crew", "floor_crew", Hole.Door('E', 8.1f), Hole.Window('W', 7.2f, 3f, 1.2f, 2.7f));
            Doorway(new Vector3(-10.15f, 0f, 8.1f), false, 2f, 2.5f, "bay", "crew");
            Bunk(new Vector3(-16.6f, 0f, 3.5f), 180f, mCloth);
            Bunk(new Vector3(-13.8f, 0f, 3.5f), 180f, mTeal);
            Sink(new Vector3(-16.9f, 0f, 10f), 0f, true);
            Sink(new Vector3(-15.8f, 0f, 10f), 0f, true);
            Prop("Card table", new Vector3(-13.6f, 0f, 7.6f), 0f, p =>
            {
                Shape(MeshKit.Lathe("RoundTable", V(0, 0.72f), V(0.56f, 0.72f), V(0.58f, 0.74f), V(0.56f, 0.77f), V(0, 0.77f)), "Top", p, Vector3.zero, mTeal);
                Shape(MeshKit.Lathe("PostFoot", V(0, 0), V(0.24f, 0), V(0.22f, 0.03f), V(0.06f, 0.06f), V(0, 0.06f)), "Foot", p, Vector3.zero, mSteel);
                Rod("Post", p, new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.73f, 0f), 0.05f, mSteel);
                Solid("TableSolid", p, new Vector3(0f, 0.4f, 0f), new Vector3(0.86f, 0.76f, 0.86f));
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 0.9f;
                    Box("PlayingCard", p, new Vector3(Mathf.Cos(a) * (0.12f + i * 0.02f), 0.776f + i * 0.002f, Mathf.Sin(a) * (0.12f + i * 0.02f)), new Vector3(0.09f, 0.004f, 0.13f), i % 3 == 0 ? mRedPaint : mPaper, 0.002f, new Vector3(0f, i * 53f, 0f));
                }
                Mug(p, new Vector3(0.3f, 0.77f, 0.25f), mYellow, 20f);
                Mug(p, new Vector3(-0.38f, 0.77f, -0.05f), mOrange, 120f);
            });
            Stool(new Vector3(-14.5f, 0f, 7.3f), mOrange);
            Stool(new Vector3(-13.3f, 0f, 8.5f), mYellow);
            Stool(new Vector3(-12.8f, 0f, 7.0f), mTeal);
            Shelves("Book shelves", new Vector3(-10.3f, 0f, 5.2f), 90f, 1.8f, 14);
            Framed("Poster", new Vector3(-12.2f, 1.7f, 9.98f), 0f, "poster_repeat", 0.8f, 1.12f);
            Framed("Poster", new Vector3(-13.6f, 1.7f, 9.98f), 0f, "poster_smile", 0.8f, 1.12f);
            Prop("Rug", new Vector3(-13.6f, 0f, 7.6f), 0f, p =>
            {
                Shape(MeshKit.Lathe("Rug", V(0, 0.001f), V(1.3f, 0.001f), V(1.3f, 0.012f), V(1.05f, 0.014f)), "Outer", p, Vector3.zero, mRedPaint);
                Shape(MeshKit.Lathe("Rug2", V(1.05f, 0.012f), V(1.04f, 0.016f), V(0.75f, 0.016f)), "Middle", p, Vector3.zero, mYellow);
                Shape(MeshKit.Lathe("Rug3", V(0.76f, 0.012f), V(0.75f, 0.017f), V(0, 0.017f)), "Inner", p, Vector3.zero, mCloth);
            });
            Prop("Pot plant", new Vector3(-17.8f, 0f, 9.4f), 0f, p => Plant(p, Vector3.zero, 1.9f));
            CeilingLamp(-14.3f, 3.4f, 7f, 3f, true);
            RoomLight(-14.3f, 2.9f, 6.9f, 1.3f, 9f, C(255, 214, 160));
            Emergency(new Vector3(-10.32f, 2.75f, 6.5f), 90f, 0.9f, 9f);
        }
    }
}
