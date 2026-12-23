using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The Greasy Spoon: a truck stop for spaceships. Ship dock, a big diner, kitchen, cold store (its
    /// door needs power), washrooms, generator room and the manager's office (upgrade terminal).
    /// </summary>
    public static partial class PrototypeSetup
    {
        static StationVisuals BuildStationTwo()
        {
            BeginStation(1, "The Greasy Spoon", new Vector3(200f, 0f, 0f));
            Dock(out var watchers);
            Diner();
            Kitchen(out var hood);
            ColdStore();
            Washrooms();
            ManagersOffice();
            DinerGenerator();
            ClosetTwo(); // StationSecrets.cs
            SecretsTwo(hood);

            FuseSpot(new Vector3(-7.6f, 0.785f + 0.062f, 0.55f), new Vector3(90f, 40f, 0f)); // diner, on a booth table
            FuseSpot(new Vector3(-10.9f, 1.045f, 17.6f), new Vector3(90f, 85f, 0f));  // kitchen worktop
            FuseSpot(new Vector3(16.9f, 0.062f, 6.9f), new Vector3(90f, 15f, 0f));    // washroom floor, past the last cubicle
            FuseSpot(new Vector3(7.2f, 1.015f, -14.6f), new Vector3(90f, 60f, 0f));   // on a crate in the dock
            FuseSpot(new Vector3(17.4f, 0.85f, 11.2f), new Vector3(90f, 0f, 0f));     // manager's desk
            FuseSpot(new Vector3(-13.3f, 1.065f, 4.2f), new Vector3(90f, 30f, 0f));   // generator room, on a crate
            FuseSpot(new Vector3(11.3f, 0.062f, 13.4f), new Vector3(90f, 70f, 0f));   // diner, in the corner by the window

            // Thirteen hiding places for the six parts the ship needs
            HidingSpot(7.9f, 1.3f, -2f, 30f);        // on the pasta crate
            HidingSpot(8.45f, 0f, -12.4f, 90f);      // dock, by the wall
            HidingSpot(-8.4f, 0f, -5.2f, -90f);      // dock, near the closet
            HidingSpot(-5.4f, 0f, 12.55f, 10f);      // behind the bar
            HidingSpot(11.45f, 0f, 5.75f, 60f);      // diner, between the doors
            HidingSpot(-0.6f, 0f, 17.4f, 80f);       // kitchen, under the chart
            HidingSpot(-11.4f, 0f, 22.7f, -40f);     // kitchen, in the far corner
            HidingSpot(5.8f, 0f, 20.7f, 60f);        // at the back of the cold store
            HidingSpot(17.55f, 0f, 0.4f, 120f);      // in a cubicle
            HidingSpot(17.75f, 0f, 8.85f, 130f);     // manager's office, in the corner
            HidingSpot(-19.7f, 0f, 10.3f, -40f);     // beside the generator
            HidingSpot(-12.85f, 0f, 10.4f, 40f);     // generator room, in the corner
            HidingSpot(-9.8f, 0f, -3.7f, 140f);      // in the closet

            st.spawn = Pivot("Spawn", stRoot, new Vector3(0f, 0f, -14.4f));
            st.menuView = new StationRoot.View { from = new Vector3(-1.2f, 1.6f, -14.6f), at = new Vector3(0.6f, 1.7f, -7f), fov = 62f };
            st.rookieSpot = Pivot("RookieSpot", stRoot, new Vector3(1.6f, 0f, -12.3f));
            st.rookieSpot.localRotation = Quaternion.Euler(0f, 200f, 0f);
            StationRoot.View Shot(string n, float x, float y, float z, float tx, float ty, float tz, float fov = 75f) => new StationRoot.View { name = n, from = new Vector3(x, y, z), at = new Vector3(tx, ty, tz), fov = fov };
            st.photoSpots = new[]
            {
                Shot("dock", -8.2f, 3.6f, -15.4f, 1f, 1.6f, -7f), Shot("diner", -11.2f, 2.9f, 1.8f, 2f, 1.1f, 9f), Shot("diner-back", 11.2f, 2.9f, 9.2f, -4f, 1f, 5f),
                Shot("bar", -2.5f, 2.2f, 6.6f, -2.5f, 1.5f, 13f), Shot("kitchen", -0.8f, 2.3f, 15.1f, -8f, 1f, 21f), Shot("kitchen-back", -11.2f, 2.3f, 22.5f, -3f, 1f, 16f),
                Shot("cold", 1f, 2f, 19f, 5.5f, 1.1f, 19.5f), Shot("wash", 12.9f, 2.1f, 0.8f, 16.6f, 1f, 5.6f), Shot("office", 12.9f, 2.1f, 8.9f, 16.6f, 1f, 13f), Shot("generator", -12.9f, 2.2f, 3.7f, -18f, 1f, 9.6f),
                Shot("closet", -9.8f, 1.9f, -0.9f, -12f, 1.2f, -2.9f), Shot("closet-door", -5.6f, 1.7f, -3.6f, -9.1f, 1.5f, -2f),
            };

            var fx = EndStation(C(154, 142, 134), C(78, 78, 96));
            fx.watchers = watchers;
            return fx;
        }

        static void Dock(out Transform[] watchers)
        {
            const float x0 = -9f, x1 = 9f, z0 = -16.3f, z1 = -0.3f, h = 7f;
            RoomInfo("Ship Dock", x0, z0, x1, z1, h);
            var wall = Grimy("room_dock", true);
            Walls("Dock", x0, z0, x1, z1, 4f, yaw => wall, false, new[] { Hole.Door('N', 0f, 3f, 3f), Hole.Window('E', -8.3f, 8f, 1.5f, 3.6f), Hole.Window('W', -8.3f, 8f, 1.5f, 3.6f), Hole.Door('W', -2.2f) });
            ElectricLock(new Vector3(x0, 1.45f, -0.82f), -90f, new Vector3(-8.9f, 1.4f, -2.2f));
            var upper = Grimy("upper", true);
            foreach (var (from, yaw, len) in new[] { (new Vector3(x0, 4f, z1), 0f, 18f), (new Vector3(x1, 4f, z1), 90f, 16f), (new Vector3(x1, 4f, z0), 180f, 18f), (new Vector3(x0, 4f, z0), -90f, 16f) })
                WallRun("Dock upper wall", from, yaw, len, h - 4f, upper, new List<(float, float, float, float)>());
            Tiles("Dock floor", x0, z0, x1, z1, 0f, false, Grimy("floor_deck", false));
            Tiles("Dock roof", x0, z0, x1, z1, h, true, Grimy("ceiling", false));
            Solid("UnderFloor", stRoot, new Vector3(0f, -0.11f, -8.3f), new Vector3(18.6f, 0.2f, 16.6f));
            Solid("Lid", stRoot, new Vector3(0f, h + 0.11f, -8.3f), new Vector3(18.6f, 0.2f, 16.6f));
            Underside(x0, z0, x1, z1);
            Box("Roof", dressing, new Vector3(0f, h + 0.12f, -8.3f), new Vector3(18.3f, 0.2f, 16.3f), mCream, 0.05f);

            Ship(new Vector3(0f, 1.17f, -7.6f), 160f, 1);
            Prop("Landing pad", new Vector3(0f, 0f, -7.6f), 0f, p =>
            {
                Shape(MeshKit.Lathe("PadRing", V(3f, 0.002f), V(2.98f, 0.018f), V(2.7f, 0.018f), V(2.68f, 0.002f)), "Ring", p, Vector3.zero, mOrange);
                Shape(MeshKit.Lathe("PadRing2", V(2.6f, 0.002f), V(2.59f, 0.014f), V(2.5f, 0.014f), V(2.49f, 0.002f)), "Ring", p, Vector3.zero, mShell);
                for (int i = 0; i < 8; i++)
                {
                    var q = Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                    Box("Tick", p, q * new Vector3(0f, 0.009f, 3.35f), new Vector3(0.14f, 0.018f, 0.5f), mYellow, 0.006f, new Vector3(0f, i * 45f + 22.5f, 0f));
                }
            });
            // The outer doors, shut. Space is on the other side.
            Prop("Dock doors", new Vector3(0f, 0f, z0), 180f, p =>
            {
                for (int i = 0; i < 9; i++) Box("Slat", p, new Vector3(0f, 0.3f + i * 0.58f, -0.09f), new Vector3(9f, 0.55f, 0.12f), i % 4 == 1 ? mOrange : mSteel, 0.04f);
                foreach (int k in Both)
                {
                    Box("Rail", p, new Vector3(k * 4.65f, 2.75f, -0.16f), new Vector3(0.34f, 5.5f, 0.32f), mChar, 0.05f, solid: true);
                    for (int i = 0; i < 7; i++) Bolt(p, new Vector3(k * 4.65f, 0.4f + i * 0.8f, -0.32f), Vector3.back, 0.045f);
                }
                Box("Drum", p, new Vector3(0f, 5.55f, -0.3f), new Vector3(9.7f, 0.6f, 0.6f), mYellow, 0.1f);
                Solid("DoorSolid", p, new Vector3(0f, 2.7f, -0.08f), new Vector3(9.2f, 5.4f, 0.16f));
            });
            Doorway(new Vector3(0f, 0f, -0.15f), true, 3f, 3f, "diner", "dock");
            Card("Neon", dressing, new Vector3(0f, 5.1f, z1 - 0.12f), V(5.6f, 1.4f), Glow("NeonSign", Color.white, 1.6f, Tex("sign_neon")), Vector3.zero);
            Box("NeonBack", dressing, new Vector3(0f, 5.1f, z1 - 0.055f), new Vector3(5.8f, 1.55f, 0.1f), mChar, 0.04f);
            Lamp("NeonLight", stRoot, LightType.Point, new Vector3(0f, 5f, -2f), C(255, 110, 70), 1.1f, 9f);

            Crate("Crate_G", "Bun crate", new Vector3(7.2f, 0f, -14.6f), new Vector3(1.4f, 0.95f, 1.4f), "crate_b", 8f);
            Crate("Crate_H", "Pasta crate", new Vector3(7.9f, 0f, -2f), new Vector3(1.6f, 1.3f, 1.6f), "crate_a");
            Crate("Crate_I", "Salad crate", new Vector3(6f, 0f, -1.7f), new Vector3(1.5f, 1.2f, 1.5f), "crate_ctop", 4f);
            Incinerator(new Vector3(-3.75f, 0f, z1), 0f);
            Drum(new Vector3(-8.4f, 0f, -15.6f), mRedPaint, "drum_goo", new Vector3(1f, 0f, 1f));
            Drum(new Vector3(-7.6f, 0f, -15.7f), mTeal, "drum_soap", new Vector3(0.2f, 0f, 1f));
            Drum(new Vector3(-8.45f, 0f, -14.8f), mYellow, "drum_lemon", new Vector3(1f, 0f, 0.2f));
            Extinguisher(new Vector3(3.2f, 1f, z1 - 0.02f), 0f);
            MopBucket(new Vector3(-6.8f, 0f, -1.4f), 30f);
            WetSign(new Vector3(2.6f, 0f, -2.6f), -20f);
            WallPipes(new Vector3(x1 - 0.02f, 6.2f, -8.3f), 90f, 15.4f, mTeal, mBrass);
            WallPipes(new Vector3(x0 + 0.02f, 6.2f, -8.3f), -90f, 15.4f, mRedPaint, mBrass);
            foreach (float z in new[] { -12.3f, -4.3f })
            {
                Prop("Roof beam", Vector3.zero, 0f, p => Box("Beam", p, new Vector3(0f, h - 0.2f, z), new Vector3(17.9f, 0.36f, 0.3f), mRedPaint, 0.05f));
                foreach (float x in new[] { -4.5f, 4.5f })
                {
                    CeilingLamp(x, h - 0.02f, z + 2f, 2.6f, true);
                    RoomLight(x, 5.8f, z + 1f, 1.2f, 11f);
                }
            }
            Emergency(new Vector3(-4.6f, 3.6f, z1 - 0.02f), 0f, 1.1f, 11f);
            Emergency(new Vector3(6.4f, 3.6f, z0 + 0.02f), 180f, 1.1f, 11f);
            Motes(new Vector3(0f, 3.4f, -8.3f), new Vector3(17f, 6f, 15f));
            watchers = new[] { SecurityCamera(new Vector3(-8.6f, 5.4f, -0.9f), -0.3f) };
        }

        static void Diner()
        {
            Room("Diner", -12f, 0f, 12f, 14f, 4.2f, "room_diner", "floor_diner",
                Hole.Door('S', 0f, 3f, 3f), Hole.Door('N', -9.6f), Hole.Door('E', 4f), Hole.Door('E', 11f), Hole.Door('W', 7f), Hole.Window('N', 7.6f, 7f, 1.2f, 3.3f), Hole.Window('W', 12.2f, 2.6f, 1.2f, 3.3f));
            Doorway(new Vector3(-9.6f, 0f, 14.15f), true, 2f, 2.5f, "kitchen", "diner");
            Doorway(new Vector3(12.15f, 0f, 4f), false, 2f, 2.5f, "wash", "diner");
            Doorway(new Vector3(12.15f, 0f, 11f), false, 2f, 2.5f, "office", "diner");
            Doorway(new Vector3(-12.15f, 0f, 7f), false, 2f, 2.5f, "diner", "generator");

            int n = 0;
            foreach (float x in new[] { -10.3f, -7.4f, -4.5f, 4.5f, 7.4f, 10.3f }) Booth(new Vector3(x, 0f, 0f), 180f, n++);
            MonsterCrate("Staff lunch crate", new Vector3(-11.15f, 0f, 3.9f), -90f, 0.8f, "crate_m"); // StationLitter.cs
            CanteenTable(new Vector3(5f, 0f, 5.6f), 0f, 1);
            CanteenTable(new Vector3(9f, 0f, 7.6f), 90f, 2);
            CanteenTable(new Vector3(-6.4f, 0f, 5f), 0f, 0);

            // The bar
            Counter("Bar", new Vector3(-2.6f, 0f, 11.3f), 0f, 9.4f, mRedPaint, p =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = -3.6f + i * 2.9f;
                    Shape(MeshKit.Lathe("CakeStand", V(0, 0), V(0.1f, 0), V(0.03f, 0.03f), V(0.03f, 0.12f), V(0.2f, 0.14f), V(0.2f, 0.155f), V(0, 0.155f)), "CakeStand", p, new Vector3(x, 0.975f, -0.4f), mSteel);
                    if (i == 1) Duck(p, new Vector3(x, 1.13f, -0.4f), 0.24f, 170f);
                    else for (int k = 0; k < 5; k++) Shape(MeshKit.Torus(0.05f, 0.024f), "Donut", p, new Vector3(x + 0.1f * Mathf.Cos(k * 1.256f), 1.155f, -0.4f + 0.1f * Mathf.Sin(k * 1.256f)), k % 2 == 0 ? mPlunger : mWood);
                }
                Box("Till", p, new Vector3(3.9f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mTeal, 0.04f);
                Box("TillTop", p, new Vector3(3.9f, 1.3f, -0.26f), new Vector3(0.36f, 0.16f, 0.1f), mChar, 0.02f);
                for (int i = 0; i < 5; i++) Mug(p, new Vector3(-2.4f + i * 0.17f, 0.975f, -0.3f - i % 2 * 0.14f), i % 2 == 0 ? mOrange : mShell, i * 70f);
                SoupPot(p, new Vector3(2f, 0.975f, -0.36f), true);
            });
            for (int i = 0; i < 7; i++) Stool(new Vector3(-6.5f + i * 1.3f, 0f, 10f), i % 2 == 0 ? mRedPaint : mShell);
            Counter("Back counter", new Vector3(-3f, 0f, 14f), 0f, 6.8f, mTeal, p =>
            {
                CoffeeMachine(p, new Vector3(-2.3f, 0.975f, -0.36f));
                CoffeeMachine(p, new Vector3(-1.3f, 0.975f, -0.36f));
                for (int i = 0; i < 8; i++) Shape(MeshKit.SmoothLathe("Sauce", V(0, 0), V(0.03f, 0.002f), V(0.032f, 0.02f), V(0.03f, 0.1f), V(0.01f, 0.14f), V(0.004f, 0.18f), V(0, 0.18f)), "Sauce", p, new Vector3(0.2f + i * 0.1f, 0.975f, -0.3f), i % 2 == 0 ? mRedPaint : mYellow);
                Box("BunBox", p, new Vector3(2.2f, 1.13f, -0.36f), new Vector3(0.8f, 0.3f, 0.44f), mWood, 0.03f);
            });
            Framed("Menu board", new Vector3(-3f, 2.45f, 13.98f), 0f, "menu_board", 3f, 1.25f, mWood);
            Vending(new Vector3(12f, 0f, 7.4f), 90f, "jukebox", "Jukebox");
            Vending(new Vector3(2.3f, 0f, 14f), 0f, "vending", "Snack machine");
            Framed("Poster", new Vector3(-11.98f, 1.9f, 4.4f), -90f, "poster_repeat", 0.95f, 1.33f);
            Framed("Poster", new Vector3(-11.98f, 1.9f, 9.6f), -90f, "poster_smile", 0.95f, 1.33f);
            Prop("Pot plant", new Vector3(11.4f, 0f, 1.9f), 0f, p => Plant(p, Vector3.zero, 2f));
            Bin(new Vector3(-11.5f, 0f, 10.8f));
            WetSign(new Vector3(1.6f, 0f, 6.8f), 35f);

            foreach (float x in new[] { -8f, 0f, 8f })
            {
                foreach (float z in new[] { 3.6f, 9.6f }) CeilingLamp(x, 4.2f, z, 2.8f, true);
                RoomLight(x, 3.5f, 6.5f, 1.3f, 11f, C(255, 214, 176));
            }
            // Pendant lamps over the bar
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(-6f + i * 2.3f, 2.7f, 10.9f);
                Rod("Cord", dressing, at + Vector3.up * 0.2f, at + Vector3.up * 1.5f, 0.012f, mRubber);
                Shape(MeshKit.Lathe("Pendant", V(0.24f, 0), V(0.245f, 0.01f), V(0.08f, 0.2f), V(0, 0.22f)), "Shade", dressing, at, mRedPaint);
                lamps.Add(Part(PrimitiveType.Sphere, "Bulb", dressing, at + Vector3.up * 0.02f, Vector3.one * 0.16f, mLampWarm).GetComponent<Renderer>());
            }
            Emergency(new Vector3(-6f, 3.6f, 0.02f), 180f, 1f, 10f);
            Emergency(new Vector3(6f, 3.6f, 0.02f), 180f, 1f, 10f);
            Emergency(new Vector3(-11.98f, 3.3f, 8.8f), -90f, 0.9f, 9f);
        }

        static void CoffeeMachine(Transform p, Vector3 at)
        {
            var m = Pivot("Coffee", p, at);
            Box("Case", m, new Vector3(0f, 0.32f, 0.06f), new Vector3(0.5f, 0.64f, 0.34f), mSteel, 0.05f);
            Box("Head", m, new Vector3(0f, 0.52f, -0.14f), new Vector3(0.48f, 0.2f, 0.2f), mRedPaint, 0.04f);
            Box("Drip", m, new Vector3(0f, 0.03f, -0.14f), new Vector3(0.44f, 0.05f, 0.22f), mChar, 0.015f);
            foreach (int k in Both)
            {
                Rod("Spout", m, new Vector3(k * 0.11f, 0.43f, -0.16f), new Vector3(k * 0.11f, 0.34f, -0.16f), 0.018f, mBrass);
                Mug(m, new Vector3(k * 0.11f, 0.055f, -0.16f), mShell, 200f);
            }
            Dial(m, new Vector3(0f, 0.53f, -0.245f), 0.05f, Vector3.back);
        }

        static void Stove(Vector3 at, float yaw, int seed) => Prop("Cooker", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 0.46f, -0.38f), new Vector3(0.98f, 0.92f, 0.72f), mSteel, 0.03f, solid: true);
            Box("Door", p, new Vector3(0f, 0.42f, -0.755f), new Vector3(0.82f, 0.5f, 0.04f), mChar, 0.02f);
            Box("Glass", p, new Vector3(0f, 0.42f, -0.778f), new Vector3(0.6f, 0.3f, 0.01f), mVisor, 0.004f);
            Rod("Handle", p, new Vector3(-0.32f, 0.72f, -0.81f), new Vector3(0.32f, 0.72f, -0.81f), 0.018f, mBrass);
            Box("Back", p, new Vector3(0f, 1.1f, -0.06f), new Vector3(0.98f, 0.34f, 0.08f), mSteel, 0.02f);
            for (int i = 0; i < 5; i++) Shape(MeshKit.Lathe("Knob", V(0.03f, 0), V(0.032f, 0.02f), V(0.02f, 0.03f), V(0, 0.03f)), "Knob", p, new Vector3(-0.32f + i * 0.16f, 0.82f, -0.745f), mRedPaint, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                var c = new Vector3((i & 1) == 0 ? -0.24f : 0.24f, 0.93f, (i & 2) == 0 ? -0.2f : -0.54f);
                Shape(MeshKit.Torus(0.13f, 0.014f), "Ring", p, c, mRubber);
                Shape(MeshKit.Torus(0.07f, 0.012f), "Ring", p, c, mRubber);
                if ((i + seed) % 3 == 0) SoupPot(p, c + Vector3.up * 0.01f, false);
                if ((i + seed) % 3 == 1)
                {
                    Shape(MeshKit.Lathe("Pan", V(0, 0), V(0.14f, 0), V(0.17f, 0.05f), V(0.16f, 0.05f), V(0.13f, 0.01f), V(0, 0.01f)), "Pan", p, c + Vector3.up * 0.015f, mChar);
                    Rod("PanHandle", p, c + new Vector3(0.05f, 0.05f, -0.16f), c + new Vector3(0.1f, 0.1f, -0.36f), 0.015f, mWood);
                    Part(PrimitiveType.Sphere, "EggWhite", p, c + Vector3.up * 0.03f, new Vector3(0.17f, 0.018f, 0.15f), mEye);
                    Part(PrimitiveType.Sphere, "Yolk", p, c + new Vector3(0.01f, 0.042f, 0f), new Vector3(0.07f, 0.035f, 0.07f), mDuck);
                }
            }
        });

        static void Kitchen(out DirtMaskSurface hood)
        {
            Room("Kitchen", -12f, 14.3f, 0f, 23.3f, 3.6f, "room_kitchen", "floor_kitchen", Hole.Door('S', -9.6f), Hole.Door('E', 19f), Hole.Window('N', -10f, 2.6f, 1.4f, 2.8f));
            for (int i = 0; i < 4; i++) Stove(new Vector3(-6.6f + i * 1.05f, 0f, 23.3f), 0f, i);
            hood = Prop("Extractor hood", new Vector3(-5.05f, 2.3f, 23.3f), 0f, p =>
            {
                Shape(MeshKit.Loft("Hood", 6f, new MeshKit.Section(0f, 2.15f, 0.42f, 0f), new MeshKit.Section(0.12f, 2.15f, 0.42f, 0f), new MeshKit.Section(0.6f, 1.1f, 0.24f, 0.14f)), "Hood", p, new Vector3(0f, 0f, -0.46f), mSteel, new Vector3(-90f, 0f, 0f));
                Box("Lip", p, new Vector3(0f, 0.03f, -0.46f), new Vector3(4.36f, 0.09f, 0.9f), mBrass, 0.03f);
                Box("Flue", p, new Vector3(0f, 0.95f, -0.32f), new Vector3(0.9f, 0.7f, 0.5f), mSteel, 0.05f);
                for (int i = 0; i < 7; i++) // pans on hooks
                {
                    float x = -1.8f + i * 0.6f, s = 0.1f + 0.02f * (i % 3);
                    Rod("Hook", p, new Vector3(x, -0.01f, -0.86f), new Vector3(x, -0.14f, -0.86f), 0.008f, mSteel);
                    Shape(MeshKit.Lathe($"HungPan{i % 3}", V(0, 0), V(s, 0), V(s * 1.2f, 0.05f), V(s * 1.1f, 0.05f), V(0, 0.012f)), "Pan", p, new Vector3(x, -0.38f - s, -0.86f), i % 2 == 0 ? mChar : mBrass, new Vector3(-90f, 0f, 0f));
                    Rod("PanHandle", p, new Vector3(x, -0.14f, -0.86f), new Vector3(x, -0.38f, -0.86f), 0.012f, mWood);
                }
            });
            Counter("Worktop", new Vector3(-12f, 0f, 18.6f), -90f, 4.6f, mSteel, p =>
            {
                Box("Board", p, new Vector3(0.6f, 0.99f, -0.4f), new Vector3(0.6f, 0.03f, 0.4f), mWood, 0.01f);
                Shape(MeshKit.Capsule(0.035f, 0.3f), "Leek", p, new Vector3(0.55f, 1.035f, -0.36f), mLeaf, new Vector3(0f, 30f, 90f));
                Box("Knife", p, new Vector3(0.75f, 1.01f, -0.48f), new Vector3(0.24f, 0.008f, 0.045f), mSteel, 0.003f, new Vector3(0f, -20f, 0f));
                Rod("KnifeGrip", p, new Vector3(0.86f, 1.015f, -0.44f), new Vector3(0.97f, 1.015f, -0.4f), 0.014f, mChar);
                for (int i = 0; i < 9; i++) Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, new Vector3(1.7f, 0.975f + i * 0.014f, -0.36f), mPaper);
                Shape(MeshKit.SmoothLathe("Mixer", V(0, 0), V(0.14f, 0.005f), V(0.16f, 0.12f), V(0.17f, 0.2f), V(0.16f, 0.2f), V(0.02f, 0.05f), V(0, 0.05f)), "MixerBowl", p, new Vector3(-1.7f, 1.0f, -0.42f), mSteel);
                Box("MixerArm", p, new Vector3(-1.7f, 1.38f, -0.3f), new Vector3(0.18f, 0.16f, 0.48f), mRedPaint, 0.06f);
                Box("MixerNeck", p, new Vector3(-1.7f, 1.18f, -0.13f), new Vector3(0.15f, 0.42f, 0.14f), mRedPaint, 0.05f);
            });
            Counter("Pot wash", new Vector3(-4f, 0f, 14.3f), 180f, 3.4f, mSteel, p =>
            {
                foreach (int k in Both)
                {
                    Box("Tub", p, new Vector3(k * 0.7f, 0.985f, -0.4f), new Vector3(0.8f, 0.03f, 0.46f), mChar, 0.012f);
                    Box("Water", p, new Vector3(k * 0.7f, 0.996f, -0.4f), new Vector3(0.7f, 0.02f, 0.38f), mBottle, 0.008f);
                }
                Shape(MeshKit.Tube("BigTap", 0.022f, new Vector3(0f, 0.95f, -0.06f), new Vector3(0f, 1.6f, -0.1f), new Vector3(0f, 1.72f, -0.26f), new Vector3(0f, 1.4f, -0.4f)), "BigTap", p, Vector3.zero, mSteel);
                for (int i = 0; i < 8; i++) Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, new Vector3(0.62f + 0.03f * (i % 3), 1.0f + i * 0.02f, -0.36f), mPaper, new Vector3(i * 4f % 11f, 0f, i * 7f % 9f));
                Duck(p, new Vector3(-0.7f, 1.0f, -0.4f), 0.2f, 200f);
            });
            Counter("Kitchen island", new Vector3(-5.6f, 0f, 19.2f), 0f, 3f, mTeal, p =>
            {
                Tray(p, new Vector3(-1f, 0.975f, -0.4f), 5f, 1);
                Tray(p, new Vector3(-0.3f, 0.975f, -0.4f), -8f, 0);
                Tray(p, new Vector3(0.4f, 0.975f, -0.4f), 12f, 2);
                Rod("RollingPin", p, new Vector3(0.9f, 1.02f, -0.3f), new Vector3(1.25f, 1.02f, -0.5f), 0.04f, mWood);
            });
            Fridge(new Vector3(-1.1f, 0f, 23.3f), 0f, false);
            Fridge(new Vector3(-0.1f - 1.95f, 0f, 23.3f), 0f, true);
            Shelves("Pantry shelves", new Vector3(0f, 0f, 21.6f), 90f, 2.2f, 33);
            OrderChart(new Vector3(-0.02f, 1.75f, 16.3f), 90f);
            Framed("Now wash your hands", new Vector3(-7.6f, 2f, 14.32f), 180f, "wash_hands", 1f, 0.6f, mSteel);
            Extinguisher(new Vector3(-8f, 0.8f, 23.28f), 0f);
            Bin(new Vector3(-0.6f, 0f, 14.9f));
            foreach (float x in new[] { -9f, -3.2f })
            {
                CeilingLamp(x, 3.6f, 18.6f, 3f, false);
                RoomLight(x, 3f, 18.6f, 1.2f, 9f);
            }
            Emergency(new Vector3(-0.02f, 3f, 20f), 90f, 1f, 10f);
            Emergency(new Vector3(-11.98f, 2.9f, 15.4f), -90f, 0.8f, 7f);
        }

        static void ColdStore()
        {
            Room("Cold Store", 0.3f, 16f, 6.3f, 22f, 3.2f, "room_cold", "floor_deck", Hole.Door('W', 19f));
            Doorway(new Vector3(0.15f, 0f, 19f), false, 2f, 2.5f, "cold", "kitchen", powered: true);
            Shelves("Freezer shelves", new Vector3(2.4f, 0f, 22f), 0f, 2.2f, 41);
            Shelves("Freezer shelves", new Vector3(4.9f, 0f, 22f), 0f, 2.2f, 47);
            Shelves("Freezer shelves", new Vector3(2.4f, 0f, 16f), 180f, 2.2f, 52);
            Prop("Hanging hams", new Vector3(5f, 3.1f, 18.6f), 0f, p =>
            {
                Rod("Rail", p, new Vector3(0f, 0f, -1.5f), new Vector3(0f, 0f, 1.7f), 0.03f, mSteel);
                for (int i = 0; i < 4; i++)
                {
                    float z = -1.2f + i * 0.8f;
                    Shape(MeshKit.Tube("MeatHook", 0.014f, new Vector3(0f, 0.03f, 0f), new Vector3(0.03f, -0.1f, 0f), new Vector3(0f, -0.3f, 0f), new Vector3(-0.04f, -0.4f, 0f)), "Hook", p, new Vector3(0f, 0f, z), mSteel);
                    Shape(MeshKit.SmoothLathe("Ham", V(0, -1.2f), V(0.1f, -1.17f), V(0.21f, -1f), V(0.2f, -0.8f), V(0.09f, -0.55f), V(0.05f, -0.38f), V(0.06f, -0.33f), V(0, -0.31f)), "Ham", p, new Vector3(0f, 0f, z), mPlunger, new Vector3(0f, i * 50f, 3f * (i % 2)));
                    for (int k = 0; k < 3; k++) Shape(MeshKit.Torus(0.17f + 0.03f * (k % 2), 0.008f), "String", p, new Vector3(0f, -0.75f - k * 0.15f, z), mPaper);
                }
            });
            Crate("Crate_J", "Frozen crate", new Vector3(5.5f, 0f, 16.7f), new Vector3(1.2f, 0.9f, 1.1f), "crate_b");
            Prop("Snowman", new Vector3(3.6f, 0f, 20.6f), 0f, p => // somebody got bored in here
            {
                Part(PrimitiveType.Sphere, "Base", p, new Vector3(0f, 0.3f, 0f), Vector3.one * 0.68f, mEye);
                Part(PrimitiveType.Sphere, "Middle", p, new Vector3(0f, 0.78f, 0f), Vector3.one * 0.5f, mEye);
                Part(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 1.14f, 0f), Vector3.one * 0.36f, mEye);
                Shape(MeshKit.Lathe("Carrot", V(0.035f, 0), V(0, 0.22f)), "Nose", p, new Vector3(0f, 1.14f, -0.17f), mOrange, new Vector3(-90f, 0f, 0f));
                foreach (int k in Both)
                {
                    Part(PrimitiveType.Sphere, "Eye", p, new Vector3(k * 0.07f, 1.2f, -0.155f), Vector3.one * 0.045f, mPupil);
                    Rod("Arm", p, new Vector3(k * 0.2f, 0.85f, 0f), new Vector3(k * 0.6f, 1.08f, -0.1f), 0.014f, mWood);
                }
                Shape(MeshKit.Lathe("SnowHat", V(0.24f, 0), V(0.24f, 0.02f), V(0.15f, 0.025f), V(0.14f, 0.2f), V(0, 0.2f)), "Hat", p, new Vector3(0f, 1.27f, 0f), mChar);
                Solid("SnowSolid", p, new Vector3(0f, 0.7f, 0f), new Vector3(0.5f, 1.4f, 0.5f));
            });
            CeilingLamp(3.3f, 3.2f, 19f, 2.4f, true);
            RoomLight(3.3f, 2.7f, 19f, 1.2f, 8f, C(190, 222, 255));
        }

        static void Washrooms()
        {
            Room("Washrooms", 12.3f, 0f, 18.3f, 8f, 3.2f, "room_wash", "floor_wash", Hole.Door('W', 4f));
            for (int i = 0; i < 3; i++)
            {
                Toilet(new Vector3(18.3f, 0f, 1.1f + i * 1.7f), 90f);
                Stall(new Vector3(18.3f, 0f, 1.95f + i * 1.7f), 90f);
            }
            for (int i = 0; i < 3; i++) Sink(new Vector3(13.6f + i * 1.2f, 0f, 8f), 0f, true);
            Framed("Now wash your hands", new Vector3(12.32f, 1.8f, 6.4f), -90f, "wash_hands", 1f, 0.6f, mSteel);
            Prop("Hand dryer", new Vector3(12.3f, 1.3f, 1.8f), -90f, p =>
            {
                Box("Case", p, new Vector3(0f, 0f, -0.1f), new Vector3(0.3f, 0.34f, 0.2f), mHelmet, 0.06f);
                Shape(MeshKit.Tube("DryerSpout", 0.04f, new Vector3(0f, -0.1f, -0.16f), new Vector3(0f, -0.16f, -0.22f), new Vector3(0f, -0.24f, -0.22f)), "Spout", p, Vector3.zero, mSteel);
                Shape(MeshKit.Lathe("DryerButton", V(0.05f, 0), V(0.045f, 0.02f), V(0, 0.022f)), "Button", p, new Vector3(0f, 0.05f, -0.2f), mBrass, new Vector3(-90f, 0f, 0f));
            });
            MopBucket(new Vector3(13.1f, 0f, 0.8f), 90f);
            Bin(new Vector3(17.7f, 0f, 7.4f));
            WetSign(new Vector3(14.4f, 0f, 3.2f), 70f);
            WallPipes(new Vector3(15.3f, 2.95f, 0.02f), 180f, 5.8f, mTeal, mBrass);
            CeilingLamp(15f, 3.2f, 4f, 3f, false);
            RoomLight(15f, 2.7f, 4f, 1.2f, 8f, C(214, 238, 255));
            Emergency(new Vector3(15.3f, 2.8f, 7.98f), 0f, 0.8f, 8f);
        }

        static void ManagersOffice()
        {
            Room("Manager's Office", 12.3f, 8.3f, 18.3f, 14f, 3.2f, "room_office", "floor_office", Hole.Door('W', 11f));
            Terminal(new Vector3(15.2f, 0f, 14f), 0f);
            Desk(new Vector3(18.3f, 0f, 11.2f), 90f);
            Chair(new Vector3(16.8f, 0f, 11.3f), 95f, mCloth2);
            Cabinet(new Vector3(17.2f, 0f, 14f), 0f, mRedPaint, "plant");
            Cabinet(new Vector3(17.75f, 0f, 14f), 0f, mRedPaint);
            Shelves("Office shelves", new Vector3(14.4f, 0f, 8.3f), 180f, 2.2f, 61);
            Framed("Poster", new Vector3(17f, 1.7f, 8.32f), 180f, "poster_smile", 0.8f, 1.12f);
            Framed("Cleaning rota", new Vector3(12.32f, 1.7f, 12.9f), -90f, "rota", 0.8f, 1.07f, mWood);
            CeilingLamp(15.3f, 3.2f, 11.2f, 2.4f, false);
            RoomLight(15.3f, 2.7f, 11f, 1.2f, 8f);
            Emergency(new Vector3(18.28f, 2.6f, 9.2f), 90f, 0.8f, 8f);
        }

        static void DinerGenerator()
        {
            Room("Generator Room", -20.3f, 3f, -12.3f, 11f, 3.6f, "room_machine", "floor_deck", Hole.Door('E', 7f));
            Generator(new Vector3(-16.6f, 0f, 10.9f), 0f);
            PowerPanel(new Vector3(-20.28f, 0f, 6.6f), -90f);
            Crate("Crate_K", "Parts crate", new Vector3(-13.3f, 0f, 4.2f), new Vector3(1.4f, 1f, 1.4f), "crate_b");
            Drum(new Vector3(-19.7f, 0f, 3.6f), mOrange, "drum_lemon", new Vector3(1f, 0f, 1f));
            Drum(new Vector3(-18.95f, 0f, 3.5f), mTeal, "drum_goo", new Vector3(0.2f, 0f, 1f));
            Shelves("Spare parts", new Vector3(-16.4f, 0f, 3f), 180f, 2.2f, 70);
            WallPipes(new Vector3(-16.3f, 3.3f, 3.02f), 180f, 7.8f, mRedPaint, mBrass);
            Extinguisher(new Vector3(-12.32f, 0.8f, 8.9f), 90f);
            CeilingLamp(-17.6f, 3.6f, 7f, 2.6f, false);
            CeilingLamp(-14.6f, 3.6f, 7f, 2.6f, false);
            RoomLight(-16.3f, 3f, 6.8f, 1.5f, 9f);
            Emergency(new Vector3(-20.28f, 3.0f, 9.6f), -90f, 1f, 9f);
        }
    }
}
