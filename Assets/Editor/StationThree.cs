using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Station three, The Gravity Galleria: a small mall on two floors round one tall hall, and about twice the
    /// size of The Greasy Spoon. Downstairs: parking deck (the ship), laundromat (breaker chart), toy shop, bed
    /// shop, plant room (power) and cinema. Upstairs: suit shop, arcade, food court and the mall office (upgrade
    /// terminal). Everything you need can be walked to over the dead escalators; the jetpack is quicker, and the
    /// flying saucers and most of what is on top of things can only be reached with it.
    /// The furniture is in StationMall.cs, StationHotel.cs and StationHotelRooms.cs.
    /// </summary>
    public static partial class PrototypeSetup
    {
        const float Upper = 4.5f; // how high the upper floor is

        static StationVisuals BuildStationThree()
        {
            BeginStation(2, "The Gravity Galleria", new Vector3(400f, 0f, 0f));
            decks.Add(("Main Hall", Upper));
            decks.Add(("Cinema", Upper));
            ParkingDeck(out var watchers);
            MainHall();
            Laundromat();
            ToyShop();
            BedShop();
            PlantRoom();
            Cinema(out var screen);
            Upstairs(Upper, () =>
            {
                SuitShop();
                Arcade();
                FoodCourt();
                MallOffice();
            });
            ClosetThree();
            SecretsThree(screen);
            NothingIsScrewedDown();

            // An odd number, so that three of them (every other one) are always different ones
            FuseSpot(new Vector3(7.2f, 0.062f, -14.6f), new Vector3(90f, 20f, 0f));                    // parking deck, behind a car
            FuseSpot(new Vector3(0.4f, 0.975f + 0.062f, 16.2f), new Vector3(90f, 80f, 0f));            // hall, on the information desk
            FuseSpot(new Vector3(-9.1f, Upper + 0.062f, 20.9f), new Vector3(90f, 35f, 0f));            // hall, upstairs in the corner
            FuseSpot(new Vector3(-18.95f, 0.95f + 0.062f, 6.75f), new Vector3(90f, 0f, 0f));           // laundromat, on a washing machine
            FuseSpot(new Vector3(-13.4f, 0.975f + 0.062f, 10.9f), new Vector3(90f, 70f, 0f));          // toy shop, on the counter
            FuseSpot(new Vector3(18.8f, 0.062f, 10.9f), new Vector3(90f, 25f, 0f));                    // bed shop, in the corner
            FuseSpot(new Vector3(-3.4f, 0.51f + 0.062f, 34.3f), new Vector3(90f, 55f, 0f));            // cinema, on the stage
            FuseSpot(new Vector3(-10.9f, Upper + 0.062f, 11.1f), new Vector3(90f, 10f, 0f));           // arcade, by the door
            FuseSpot(new Vector3(14.4f, Upper + 0.975f + 0.062f, 9.5f), new Vector3(90f, 75f, 0f));    // food court, on the bagel counter

            HidingSpot(-7.3f, 0f, -14.6f, -140f);          // parking deck, in the corner
            HidingSpot(7.4f, 0f, -4.6f, 60f);              // parking deck, by the wall
            HidingSpot(9.2f, 0f, 0.8f, 130f);              // hall, by the way in
            HidingSpot(-9.3f, 0f, 20.9f, -40f);            // hall, behind the rocket ride
            HidingSpot(9.3f, Upper, 20.9f, 40f);           // hall, upstairs
            HidingSpot(-9.3f, Upper, 0.9f, -130f);         // hall, upstairs over the way in
            HidingSpot(-10.8f, 0f, 9f, 40f);               // laundromat
            HidingSpot(-11f, 0f, 11.2f, 130f);             // toy shop
            HidingSpot(11f, 0f, 2.2f, -140f);              // bed shop
            HidingSpot(10.9f, 0f, 19.8f, -40f);            // plant room
            HidingSpot(-6.3f, 0f, 26.6f, -80f);            // cinema, at the end of a row
            HidingSpot(6.3f, 0f, 32.3f, 60f);              // cinema, by the stage
            HidingSpot(-18.7f, Upper, 2.1f, -140f);        // suit shop
            HidingSpot(-18.6f, Upper, 19.8f, -45f);        // arcade
            HidingSpot(21.7f, Upper, 5.1f, 90f);           // food court, by the window
            HidingSpot(18.7f, Upper, 15.1f, 140f);         // mall office
            HidingSpot(-8.8f, 0f, -5.5f, 140f);            // in the closet

            foreach (var (x, z, roof) in new[]
            {
                (-3.9f, -12.9f, 7f), (4.9f, -9.6f, 7f), (-5.4f, -5f, 7f), (3.4f, -1.9f, 7f),
                (-3.9f, 3.3f, 10.5f), (3.2f, 3.2f, 10.5f), (-4.5f, 11.8f, 10.5f), (4.4f, 11.8f, 10.5f), (-5.9f, 16.2f, 10.5f), (5.8f, 16.2f, 10.5f),
                (0f, 28.6f, 7.5f), (0f, 31.8f, 7.5f), (-5.2f, 32f, 7.5f), (4.4f, 32.2f, 7.5f),
            }) Rock(x, z, roof);
            Upstairs(Upper, () =>
            {
                foreach (var (x, z, roof) in new[]
                {
                    (-12.2f, 3.4f, 3.4f), (-17.6f, 3.9f, 3.4f), (-12.2f, 13f, 3.5f), (-12.6f, 18.6f, 3.5f), (12f, 8.9f, 3.6f), (19.4f, 7.9f, 3.6f), (12f, 4f, 3.6f), (12.1f, 16f, 3.2f), (17.6f, 18f, 3.2f),
                }) Rock(x, z, roof);
            });

            st.spawn = Pivot("Spawn", stRoot, new Vector3(0f, 0f, -13.9f));
            st.menuView = new StationRoot.View { from = new Vector3(-1.6f, 1.7f, -14.3f), at = new Vector3(0.5f, 2.3f, -5.6f), fov = 62f };
            st.rookieSpot = Pivot("RookieSpot", stRoot, new Vector3(1.4f, 0f, -12.1f));
            st.rookieSpot.localRotation = Quaternion.Euler(0f, 200f, 0f);
            StationRoot.View Shot(string n, float x, float y, float z, float tx, float ty, float tz, float fov = 75f) => new StationRoot.View { name = n, from = new Vector3(x, y, z), at = new Vector3(tx, ty, tz), fov = fov };
            st.photoSpots = new[]
            {
                Shot("deck", -7f, 3.6f, -14.4f, 2f, 1.8f, -4f), Shot("deck-back", 6.9f, 3.2f, -1f, -4f, 2.6f, -12f), Shot("deck-roof", -4f, 1.7f, -12.6f, 0f, 6.8f, -5f),
                Shot("hall", 0f, 2.2f, 0.6f, 0f, 4.4f, 12f, 88f), Shot("hall-up", 0f, 6.3f, 0.7f, 0f, 4.6f, 14f, 86f), Shot("hall-high", -8.8f, 8.8f, 20.8f, 4f, 2.4f, 5f, 82f), Shot("hall-left", 8.6f, 2f, 1f, -8f, 2.2f, 12f, 80f),
                Shot("hall-back", 0f, 2.6f, 21.4f, 0f, 4.6f, 6f, 86f), Shot("hall-bridge", 6.4f, 6.2f, 13.9f, -9f, 5.6f, 8f, 80f), Shot("hall-roof", 2.4f, 6.2f, 13.8f, -1f, 10.4f, 8f, 80f), Shot("hall-under", -8.8f, 2f, 12.4f, -4f, 1.6f, 1f, 80f),
                Shot("laundromat", -10.8f, 2.4f, 2.2f, -17f, 1f, 7f), Shot("laundromat-back", -18.3f, 2.4f, 9f, -12.6f, 1.2f, 2f), Shot("toys", -10.8f, 2.3f, 11.4f, -17f, 1.2f, 17.4f), Shot("toys-back", -18.6f, 2.4f, 15f, -12f, 1.2f, 12f),
                Shot("beds", 10.8f, 2.4f, 2.2f, 17f, 0.8f, 7.6f), Shot("beds-back", 18.6f, 2.5f, 2f, 12f, 1f, 9f), Shot("plant", 10.9f, 2.4f, 13.2f, 16f, 1.5f, 19f), Shot("plant-back", 18.7f, 2.4f, 13.2f, 12f, 1.2f, 18.6f),
                Shot("cinema", 0f, 2.4f, 24.6f, 0f, 3f, 34f, 80f), Shot("cinema-back", 5.6f, 2.6f, 33.4f, -2f, 3f, 24f, 80f), Shot("cinema-balcony", -5.6f, 6.4f, 22.9f, 1.6f, 3.6f, 33f, 80f),
                Shot("suits", -10.8f, 6.8f, 8.8f, -17f, 5.6f, 4f), Shot("suits-back", -18.6f, 6.8f, 2.1f, -12f, 5.4f, 7.6f), Shot("arcade", -10.8f, 6.8f, 11.2f, -17f, 5.6f, 17f), Shot("arcade-back", -18f, 6.9f, 19.6f, -13f, 5.4f, 12f),
                Shot("food", 10.8f, 6.8f, 2.2f, 18f, 5.4f, 8f), Shot("food-back", 21.6f, 6.9f, 9f, 14f, 5.4f, 3f), Shot("office", 10.9f, 6.7f, 15.2f, 15.6f, 5.4f, 19.6f), Shot("office-back", 18.6f, 6.7f, 19.9f, 13f, 5.6f, 15f),
                Shot("closet", -8.8f, 1.9f, -2.7f, -11f, 1.2f, -4.7f), Shot("closet-door", -4.8f, 1.7f, -5f, -8.1f, 1.5f, -3.8f),
            };

            var fx = EndStation(C(158, 148, 150), C(80, 78, 100));
            fx.watchers = watchers;
            return fx;
        }

        /// <summary>
        /// What else floats off when the gravity fails. Not the counters, and nothing with a secret or a fuse on it.
        /// Tall things rise less, so that they don't go through the ceiling.
        /// </summary>
        static void NothingIsScrewedDown()
        {
            var names = new HashSet<string>
            {
                "Bin", "Wet floor sign", "Stool", "Chair", "Canteen table", "Pot plant", "Shop dummy", "Very large bear", "Toy table", "Tower of ducks",
                "Bed", "Heart-shaped bed", "Bedside table", "Drum", "Parts crate", "Popcorn machine", "Filing cabinet", "Loudspeaker", "Air hockey table",
            };
            int n = 0;
            foreach (var s in surfaces)
            {
                if (!names.Contains(s.displayName) || loose.Exists(t => t.what == s.transform)) continue;
                if (s.displayName == "Bed" && Mathf.Abs(s.transform.localPosition.z - 6f) < 0.5f) continue; // there is something under its pillow
                var box = s.GetComponentInChildren<Renderer>().bounds;
                foreach (var r in s.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
                float floor = box.min.y > Upper - 0.5f ? Upper : 0f, ceiling = s.room == "Main Hall" && floor > 0f || s.room == "Parking Deck" || s.room == "Cinema" && floor == 0f ? 7f : floor > 0f ? 3.2f : 4f;
                loose.Add(new LooseThings.Thing { what = s.transform, washable = s, rise = Mathf.Clamp(ceiling - 0.4f - (box.max.y - floor), 0.2f, 2.2f) });
                n++;
            }
            Debug.Log($"[Setup] {n} more things float when the gravity is off, {loose.Count} in all");
        }

        // ---------------- The parking deck ----------------

        static void ParkingDeck(out Transform[] watchers)
        {
            const float x0 = -8f, x1 = 8f, z0 = -15.3f, z1 = -0.3f, h = 7f, pad = -7.9f;
            roomTop = h;
            TallRoom("Parking Deck", x0, z0, x1, z1, h, "room_shuttle", "upper_mall", "floor_deck",
                new[] { Hole.Door('N', 0f, 3f, 3f), Hole.Door('W', -4f), Hole.Window('E', -10.6f, 5f, 1.5f, 3.6f) });
            ElectricLock(new Vector3(x0, 1.45f, -2.62f), -90f, new Vector3(x0 + 0.1f, 1.4f, -4f));
            Doorway(new Vector3(0f, 0f, -0.15f), true, 3f, 3f, "hall", "deck");

            Ship(new Vector3(0f, 1.17f, pad), 160f, 2);
            Prop("Landing pad", new Vector3(0f, 0f, pad), 0f, PadRings);
            // The one you landed on
            Prop("Other landing pad", new Vector3(0f, h, pad), 0f, p =>
            {
                var t = Pivot("Down", p, Vector3.zero);
                t.localRotation = Quaternion.Euler(180f, 0f, 0f);
                PadRings(t);
                foreach (int k in Both) Box("Skid mark", t, new Vector3(k * 0.62f, 0.012f, 0.1f), new Vector3(0.17f, 0.012f, 2.3f), mRubber, 0.004f);
            });
            Prop("Bay doors", new Vector3(0f, 0f, z0), 180f, p =>
            {
                for (int i = 0; i < 10; i++) Box("Slat", p, new Vector3(0f, 0.3f + i * 0.58f, -0.09f), new Vector3(9f, 0.55f, 0.12f), i % 4 == 1 ? mYellow : mTeal, 0.04f);
                foreach (int k in Both)
                {
                    Box("Rail", p, new Vector3(k * 4.65f, 3f, -0.16f), new Vector3(0.34f, 6f, 0.32f), mChar, 0.05f, solid: true);
                    for (int i = 0; i < 7; i++) Bolt(p, new Vector3(k * 4.65f, 0.4f + i * 0.88f, -0.32f), Vector3.back, 0.045f);
                }
                Box("Drum", p, new Vector3(0f, 6.1f, -0.3f), new Vector3(9.7f, 0.6f, 0.6f), mPink, 0.1f);
                Solid("DoorSolid", p, new Vector3(0f, 2.9f, -0.08f), new Vector3(9.2f, 5.8f, 0.16f));
            });

            // The name over the way in
            Prop("Mall sign", new Vector3(0f, 5.2f, z1), 0f, p =>
            {
                Box("Back", p, new Vector3(0f, 0f, -0.07f), new Vector3(6.3f, 1.8f, 0.14f), mChar, 0.05f);
                Lit(p, new Vector3(0f, 0f, -0.144f), V(6f, 1.5f), "sign_galleria", 1.6f);
            });
            RoomLight(0f, 5f, -2.3f, 0.7f, 9f, C(255, 120, 190));

            Prop("Parking board", new Vector3(x0, 3.3f, -10.6f), -90f, p =>
            {
                Box("Case", p, new Vector3(0f, 0f, -0.13f), new Vector3(4.2f, 1.9f, 0.26f), mGrape, 0.04f);
                Lit(p, new Vector3(0f, 0f, -0.264f), V(4f, 1.7f), "parking_full", 0.95f);
                foreach (int k in Both)
                {
                    Box("Trim", p, new Vector3(0f, k * 0.92f, -0.27f), new Vector3(4.24f, 0.07f, 0.04f), mBrass, 0.012f);
                    Box("TrimSide", p, new Vector3(k * 2.07f, 0f, -0.27f), new Vector3(0.07f, 1.9f, 0.04f), mBrass, 0.012f);
                }
            });

            // The floor is full, the walls are full, and the ceiling had one space left
            SpaceCar(new Vector3(-5.9f, 0f, -13f), 140f, mMint, ticket: true);
            SpaceCar(new Vector3(5.8f, 0f, -13.1f), 214f, mPink, ticket: true);
            SpaceCar(new Vector3(6.1f, 0f, -2.6f), 100f, mYellow);
            SpaceCar(new Vector3(x1, 5.1f, -5f), 90f, mSky, true, Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 150f, 0f));
            SpaceCar(new Vector3(x0, 5.2f, -5.2f), -90f, mOrange, true, Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 204f, 0f));
            SpaceCar(new Vector3(-4.7f, h, -1.9f), 84f, mPlumPaint, true, Quaternion.Euler(180f, 0f, 0f));
            SpaceCar(new Vector3(4.8f, h, -13.2f), 40f, mTeal, true, Quaternion.Euler(180f, 0f, 0f));

            ShoppingTrolley(new Vector3(-7.3f, 0f, -7.2f), 80f, 0);
            ShoppingTrolley(new Vector3(-7.1f, 0f, -8.1f), 96f, 1);
            ShoppingTrolley(new Vector3(2.6f, 0f, -1.3f), 200f, 2);
            Incinerator(new Vector3(-4.75f, 0f, z1), 0f);
            Drum(new Vector3(7.4f, 0f, -0.9f), mGrape, "drum_goo", new Vector3(-0.6f, 0f, -1f));
            Extinguisher(new Vector3(2.4f, 1f, z1 - 0.02f), 0f);
            Framed("Film poster", new Vector3(4.4f, 1.9f, z1 - 0.02f), 0f, "film_1", 1f, 1.4f, mBrass);
            WetSign(new Vector3(3.6f, 0f, -4.4f), -20f);
            MopBucket(new Vector3(-7.3f, 0f, -0.9f), 30f);
            WallPipes(new Vector3(x1 - 0.02f, 6.5f, pad), 90f, 14.4f, mTeal, mBrass);
            WallPipes(new Vector3(x0 + 0.02f, 6.5f, pad), -90f, 14.4f, mPink, mBrass);
            foreach (int k in Both)
            {
                foreach (float z in new[] { -10.2f, -4.6f }) CeilingLamp(k * 5.2f, h - 0.02f, z, 2.6f, false);
                foreach (float z in new[] { -12f, -4.2f }) RoomLight(k * 4.6f, 5.4f, z, 1.2f, 11f);
            }
            Emergency(new Vector3(-6.6f, 3.7f, z0 + 0.02f), 180f, 1.1f, 11f);
            Emergency(new Vector3(7.2f, 3.6f, z1 - 0.02f), 0f, 1.1f, 11f);
            Emergency(new Vector3(x1 - 0.02f, 3.4f, -7.2f), 90f, 1f, 10f);
            Motes(new Vector3(0f, 3.4f, pad), new Vector3(15f, 6.2f, 14f));
            watchers = new[] { SecurityCamera(new Vector3(-7.6f, 4.9f, -0.9f), -0.3f) };
        }

        // ---------------- The hall ----------------

        static void MainHall()
        {
            const float x0 = -10f, x1 = 10f, z0 = 0f, z1 = 22f, h = 10.5f, a = 7.2f, b0 = 2.8f, b1 = 19.2f, c0 = 12.6f, c1 = 15.2f;
            RoomInfo("Main Hall", x0, z0, x1, z1, h);
            Material low = Grimy("room_mall", true), mid = Grimy("room_mall2", true), top = Grimy("upper_mall", true), ceiling = Grimy("ceiling", false);
            Walls("Main Hall", x0, z0, x1, z1, Upper, yaw => low, false,
                new[] { Hole.Door('S', 0f, 3f, 3f), Hole.Door('N', 0f, 3f, 3f), Hole.Door('W', 5.5f, 4f, 3f), Hole.Door('W', 15.5f, 4f, 3f), Hole.Door('E', 6.5f, 4f, 3f), Hole.Door('E', 16.5f) });
            Walls("Upper walkway", x0, z0, x1, z1, Upper, yaw => mid, false,
                new[] { Hole.Door('N', -5f), Hole.Door('W', 5.5f, 4f, 2.8f), Hole.Door('W', 15.5f, 4f, 2.8f), Hole.Door('E', 6.5f, 4f, 2.8f), Hole.Door('E', 17.5f) }, Upper);
            Walls("Main Hall upper", x0, z0, x1, z1, h - 2f * Upper, yaw => top, false, new Hole[0], 2f * Upper);
            Tiles("Main Hall floor", x0, z0, x1, z1, 0f, false, Grimy("floor_mall", false));

            // The upper walkway: a ring and a bridge
            var tiles = Grimy("floor_mall2", false);
            foreach (var (p0, q0, p1, q1) in new[] { (x0, z0, x1, b0), (x0, b1, x1, z1), (x0, b0, -a, b1), (a, b0, x1, b1), (-a, c0, a, c1) })
            {
                Tiles("Upper walkway floor", p0, q0, p1, q1, Upper, false, tiles);
                Tiles("Ceiling under the walkway", p0, q0, p1, q1, Upper - 0.3f, true, ceiling);
                Solid("WalkwaySolid", stRoot, new Vector3((p0 + p1) / 2f, Upper - 0.15f, (q0 + q1) / 2f), new Vector3(p1 - p0, 0.28f, q1 - q0));
            }
            void Edge(float x, float z, float yaw, float w) => Prop("Walkway edge", new Vector3(x, Upper - 0.15f, z), yaw, p =>
            {
                Box("Band", p, new Vector3(0f, 0f, 0f), new Vector3(w, 0.36f, 0.07f), mTeal, 0.02f);
                Box("Trim", p, new Vector3(0f, 0.17f, -0.01f), new Vector3(w, 0.05f, 0.1f), mBrass, 0.012f);
                Box("Trim", p, new Vector3(0f, -0.17f, -0.01f), new Vector3(w, 0.05f, 0.1f), mPink, 0.012f);
            });
            Edge(0f, b0 + 0.03f, 180f, 2f * a);
            Edge(0f, b1 - 0.03f, 0f, 2f * a);
            Edge(0f, c0 - 0.03f, 0f, 2f * a);
            Edge(0f, c1 + 0.03f, 180f, 2f * a);
            foreach (int k in Both)
            {
                Edge(k * (a - 0.03f), (b0 + c0) / 2f, k * 90f, c0 - b0);
                Edge(k * (a - 0.03f), (c1 + b1) / 2f, k * 90f, b1 - c1);
                GlassRail(new Vector3(k * (a + 0.08f), Upper, (b0 + c0) / 2f), c0 - b0, 90f);
                GlassRail(new Vector3(k * (a + 0.08f), Upper, (c1 + b1) / 2f), b1 - c1, 90f);
                Escalator(new Vector3(k * 6.2f, 0f, 4.6f), Upper, c0 - 4.6f);
                SignStand(new Vector3(k * 4.75f, 0f, 4f), k * -12f, "escalator_sorry", 0.8f, 0.6f);
                foreach (float z in new[] { 2.95f, 11f, 18.9f }) Column(new Vector3(k * 7.75f, 0f, z), Upper - 0.3f);
                Palm(new Vector3(k * 4.4f, 0f, 17.4f), k < 0 ? 5.1f : 4.6f);
                MallBench(new Vector3(k * 2.4f, 0f, 14.2f), 0f);
                MallBench(new Vector3(k * 9.4f, Upper, k < 0 ? 10.6f : 12.4f), k * 90f, 1.8f);
                Prop("Pot plant", new Vector3(k * 9.3f, Upper, 1.9f), 0f, p => Plant(p, Vector3.zero, 2.1f));
                Prop("Pot plant", new Vector3(k * 9.3f, 0f, 11f), 0f, p => Plant(p, Vector3.zero, 2.3f));
            }
            GlassRail(new Vector3(0f, Upper, b0 - 0.08f), 2f * a);
            GlassRail(new Vector3(0f, Upper, b1 + 0.08f), 2f * a);
            GlassRail(new Vector3(0f, Upper, c0 + 0.08f), 2f * 5.15f);
            GlassRail(new Vector3(0f, Upper, c1 - 0.08f), 2f * a);

            // A glass roof, with the ordinary sort round it
            const float g = 7f, g0 = 3f, g1 = 19f;
            Tiles("Main Hall ceiling", x0, z0, x1, g0, h, true, ceiling);
            Tiles("Main Hall ceiling", x0, g1, x1, z1, h, true, ceiling);
            Tiles("Main Hall ceiling", x0, g0, -g, g1, h, true, ceiling);
            Tiles("Main Hall ceiling", g, g0, x1, g1, h, true, ceiling);
            for (int i = 0; i < 4; i++) Glass("Skylight", new Vector3(0f, h + 0.08f, g0 + 2f + i * 4f), Quaternion.Euler(-90f, 0f, 0f), 2f * g, 4f, mSkylight);
            Prop("Skylight frame", new Vector3(0f, h, (g0 + g1) / 2f), 0f, p =>
            {
                for (int i = 0; i <= 4; i++) Box("Beam", p, new Vector3(0f, 0f, i * 4f - 8f), new Vector3(2f * g + 0.2f, 0.24f, 0.16f), i % 2 == 0 ? mTeal : mPink, 0.03f);
                for (int i = 0; i <= 3; i++) Box("Bar", p, new Vector3(-g + i * 2f * g / 3f, 0f, 0f), new Vector3(0.14f, 0.2f, 16f), mBrass, 0.03f);
            });
            Solid("UnderFloor", stRoot, new Vector3(0f, -0.11f, 11f), new Vector3(20.6f, 0.2f, 22.6f));
            Solid("Lid", stRoot, new Vector3(0f, h + 0.2f, 11f), new Vector3(20.6f, 0.2f, 22.6f));
            void Roof(float p0, float q0, float p1, float q1) => Box("Roof", dressing, new Vector3((p0 + p1) / 2f, h + 0.12f, (q0 + q1) / 2f), new Vector3(p1 - p0, 0.2f, q1 - q0), mCream, 0.05f);
            Roof(x0 - 0.15f, z0 - 0.15f, x1 + 0.15f, g0);
            Roof(x0 - 0.15f, g1, x1 + 0.15f, z1 + 0.15f);
            Roof(x0 - 0.15f, g0, -g, g1);
            Roof(g, g0, x1 + 0.15f, g1);
            Underside(x0, z0, x1, z1);

            // The ways in
            Doorway(new Vector3(-10.15f, 0f, 5.5f), false, 4f, 3f, "hall", null);
            Doorway(new Vector3(-10.15f, 0f, 15.5f), false, 4f, 3f, "hall", null);
            Doorway(new Vector3(10.15f, 0f, 6.5f), false, 4f, 3f, null, "hall");
            Doorway(new Vector3(10.15f, 0f, 16.5f), false, 2f, 2.5f, "plant", "hall");
            Doorway(new Vector3(0f, 0f, 22.15f), true, 3f, 3f, null, "hall");
            Doorway(new Vector3(-10.15f, Upper, 5.5f), false, 4f, 2.8f, "hall", null);
            Doorway(new Vector3(-10.15f, Upper, 15.5f), false, 4f, 2.8f, "hall", null);
            Doorway(new Vector3(10.15f, Upper, 6.5f), false, 4f, 2.8f, null, "hall");
            Doorway(new Vector3(10.15f, Upper, 17.5f), false, 2f, 2.5f, "mall_office", "hall");
            Doorway(new Vector3(-5f, Upper, 22.15f), true, 2f, 2.5f, "balcony", "hall");
            ShopSign("wash", new Vector3(x0, 3.62f, 5.5f), -90f);
            ShopSign("toys", new Vector3(x0, 3.62f, 15.5f), -90f);
            ShopSign("beds", new Vector3(x1, 3.62f, 6.5f), 90f);
            ShopSign("cinema", new Vector3(0f, 3.62f, z1), 0f);
            ShopSign("suits", new Vector3(x0, Upper + 3.45f, 5.5f), -90f);
            ShopSign("arcade", new Vector3(x0, Upper + 3.45f, 15.5f), -90f);
            ShopSign("food", new Vector3(x1, Upper + 3.45f, 6.5f), 90f);

            // The famous floating fountain, and the things that float round it
            FloatingPool(new Vector3(0f, 0f, 7.6f), 2.2f, 4.1f);
            Saucer(new Vector3(-4.6f, 6.3f, 10f), 0.95f, mTeal);
            Saucer(new Vector3(4.6f, 6.3f, 5f), 0.95f, mPink);
            Saucer(new Vector3(0f, 6.3f, 17.6f), 0.95f, mGrape);
            Saucer(new Vector3(0f, 8f, 7.6f), 1.1f, mOrange);
            Kiosk(new Vector3(0f, 0f, 17.2f));
            Prop("Sale banner", new Vector3(0f, 9f, 15f), 0f, p =>
            {
                Box("Cloth", p, Vector3.zero, new Vector3(6f, 1.1f, 0.03f), mRedPaint, 0.01f);
                foreach (int k in Both)
                {
                    Card("Print", p, new Vector3(0f, 0f, k * 0.019f), V(6f, 1.1f), Picture("sale_banner"), new Vector3(0f, k > 0 ? 180f : 0f, 0f));
                    Rod("Bar", p, new Vector3(-3.1f, k * 0.56f, 0f), new Vector3(3.1f, k * 0.56f, 0f), 0.035f, mBrass);
                    Rod("Rope", p, new Vector3(k * 2.4f, 0.56f, 0f), new Vector3(k * 2.4f, 1.42f, 0f), 0.018f, mBrass);
                }
            });

            roomTop = h;
            MonsterCrate("Lost property box", new Vector3(-6.3f, 0f, 0.9f), 180f, 0.8f, "crate_g"); // StationLitter.cs
            RocketRide(new Vector3(-7.4f, 0f, 21.1f), 0f);
            Framed("Mall map", new Vector3(3.6f, 1.75f, z0 + 0.02f), 180f, "mall_map", 1.8f, 1.2f, mBrass);
            Framed("Film poster", new Vector3(-3f, 1.9f, z1 - 0.02f), 0f, "film_0", 1f, 1.4f, mBrass);
            Framed("Film poster", new Vector3(3f, 1.9f, z1 - 0.02f), 0f, "film_2", 1f, 1.4f, mBrass);
            Framed("Film poster", new Vector3(4.4f, 1.9f, z1 - 0.02f), 0f, "film_1", 1f, 1.4f, mBrass);
            Vending(new Vector3(7.6f, 0f, z1), 0f, "vending", "Snack machine");
            Bin(new Vector3(6.4f, 0f, 21.5f));
            Bin(new Vector3(-3.1f, 0f, 0.5f));
            WetSign(new Vector3(-1.4f, 0f, 12.1f), 24f);
            WetSign(new Vector3(2.6f, Upper, 14f), -30f);
            ShoppingTrolley(new Vector3(6.4f, 0f, 1.2f), 250f, 2);
            ShoppingTrolley(new Vector3(8.9f, 0f, 19.7f), 20f, 3);
            ShoppingTrolley(new Vector3(-8.6f, Upper, 12.6f), 160f, 4);
            Extinguisher(new Vector3(5.6f, 0.9f, z0 + 0.02f), 180f);
            Balloons(new Vector3(2.1f, 0f, 19.3f), 2.4f);

            RoomLight(0f, 6.9f, 9f, 1.4f, 13f, C(150, 224, 255));
            RoomLight(0f, 3.2f, 1.7f, 0.9f, 8f);
            RoomLight(0f, 3.4f, 20.3f, 1f, 8.5f, C(255, 214, 180));
            foreach (int k in Both)
            {
                foreach (float z in new[] { 1.5f, 6.4f, 15.6f, 20.6f }) CeilingLamp(k * 8.7f, Upper - 0.3f, z, 1.8f, false);
                foreach (float z in new[] { 5f, 15.6f }) { RoomLight(k * 8.3f, 3.3f, z, 1.05f, 8.5f); RoomLight(k * 8.2f, 8.1f, z, 1.15f, 10f, C(255, 226, 200)); }
                foreach (float z in new[] { 1.6f, 7f, 15f, 20.4f }) CeilingLamp(k * 8.6f, h, z, 2.4f, false);
            }
            Emergency(new Vector3(-8.6f, 3.5f, z0 + 0.02f), 180f, 1f, 11f);
            Emergency(new Vector3(x1 - 0.02f, 3.5f, 11.6f), 90f, 1f, 11f);
            Emergency(new Vector3(-6f, 3.6f, z1 - 0.02f), 0f, 1f, 11f);
            Emergency(new Vector3(0f, Upper + 3.2f, z0 + 0.02f), 180f, 1.1f, 13f);
            Emergency(new Vector3(x0 + 0.02f, Upper + 3.2f, 11f), -90f, 1.1f, 13f);
            Emergency(new Vector3(x1 - 0.02f, Upper + 3.2f, 13f), 90f, 1.1f, 13f);
            Motes(new Vector3(0f, 5f, 11f), new Vector3(19f, 9.4f, 21f));
        }

        // ---------------- Shops downstairs ----------------

        static void Laundromat()
        {
            const float x0 = -19.3f, x1 = -10.3f, z0 = 1.5f, z1 = 9.5f, h = 3.6f;
            roomTop = h;
            Room("Laundromat", x0, z0, x1, z1, h, "room_wash", "floor_wash", Hole.Door('E', 5.5f, 4f, 3f), Hole.Window('S', -17.5f, 2.6f, 1.2f, 2.5f));
            for (int i = 0; i < 8; i++) WashingMachine(new Vector3(x0, 0f, 2.25f + i * 0.9f), -90f, open: i == 3);
            WashingLine(new Vector3(-14.6f, 2.35f, 8.7f), 0f, 4.4f, h - 2.35f);
            WashingLine(new Vector3(-14.6f, 2.35f, 7.6f), 0f, 4.4f, h - 2.35f);
            MallBench(new Vector3(-15.4f, 0f, 5.6f), -90f, 2.2f);
            LaundryBasket(new Vector3(-17.2f, 0f, 3.2f), 100f, 0);
            LaundryBasket(new Vector3(-17.1f, 0f, 8.6f), 40f, 1);
            LaundryBasket(new Vector3(-12.6f, 0f, 3.1f), 10f, 2);
            IroningBoard(new Vector3(-11.6f, 0f, 8.6f), 60f);
            OrderChart(new Vector3(-14.9f, 1.75f, z0 + 0.02f), 180f);
            SoapShelves(new Vector3(-11.9f, 0f, z0), 180f);
            WetSign(new Vector3(-13.4f, 0f, 6.4f), 40f);
            WallPipes(new Vector3(x0 + 0.02f, 3.1f, 5.5f), -90f, 7.6f, mTeal, mBrass);
            foreach (float z in new[] { 3.6f, 7.4f }) CeilingLamp(-14.8f, h, z, 2.8f, true);
            RoomLight(-14.8f, 2.9f, 3.6f, 1.1f, 7.5f, C(226, 240, 255));
            RoomLight(-14.8f, 2.9f, 7.6f, 1.1f, 7.5f, C(226, 240, 255));
            Emergency(new Vector3(-17f, 3f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        static void ToyShop()
        {
            const float x0 = -19.3f, x1 = -10.3f, z0 = 10.5f, z1 = 20.5f, h = 3.7f;
            roomTop = h;
            Room("Toy Shop", x0, z0, x1, z1, h, "room_gift", "floor_diner", Hole.Door('E', 15.5f, 4f, 3f));
            ToyShelf(new Vector3(x0, 0f, 13.7f), -90f, 3f);
            ToyShelf(new Vector3(-13.9f, 0f, z1), 0f, 3f);
            Counter("Toy shop counter", new Vector3(-14.4f, 0f, z0), 180f, 3.6f, mPink, p =>
            {
                Box("Till", p, new Vector3(1.3f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mTeal, 0.04f);
                Box("TillTop", p, new Vector3(1.3f, 1.3f, -0.26f), new Vector3(0.36f, 0.16f, 0.1f), mChar, 0.02f);
                for (int i = 0; i < 4; i++) SnowGlobe(p, new Vector3(-0.35f + i * 0.3f, 0.975f, -0.3f - i % 2 * 0.14f), i % 2 == 0 ? mPlumPaint : mOrange);
            });
            // The bear nobody could get through the door again
            Prop("Very large bear", new Vector3(-17.7f, 0f, 18.8f), -48f, p =>
            {
                Teddy(p, Vector3.zero, 0f, 4.6f, mWood, mNoodle);
                Shape(MeshKit.Torus(0.5f, 0.09f), "Collar", p, new Vector3(0f, 1.45f, -0.03f), mRedPaint, new Vector3(8f, 0f, 0f));
                foreach (int k in Both) Part(PrimitiveType.Sphere, "Bow", p, new Vector3(k * 0.24f, 1.42f, -0.6f), new Vector3(0.4f, 0.3f, 0.12f), mRedPaint);
                Part(PrimitiveType.Sphere, "Knot", p, new Vector3(0f, 1.42f, -0.62f), Vector3.one * 0.16f, mYellow);
                Solid("BearSolid", p, new Vector3(0f, 1.1f, 0f), new Vector3(1.5f, 2.2f, 1.2f));
                Solid("PawSolid", p, new Vector3(0f, 0.3f, -0.8f), new Vector3(1.5f, 0.6f, 0.9f));
            });
            Prop("Toy table", new Vector3(-14.7f, 0f, 15.6f), 20f, p =>
            {
                Shape(MeshKit.Lathe("SouvenirTable", V(0.75f, 0), V(0.78f, 0.05f), V(0.7f, 0.1f), V(0.7f, 0.62f), V(0.86f, 0.68f), V(0.86f, 0.74f), V(0, 0.74f)), "Table", p, Vector3.zero, mMint);
                Shape(MeshKit.Lathe("SouvenirTier", V(0.42f, 0), V(0.42f, 0.26f), V(0, 0.26f)), "Tier", p, new Vector3(0f, 0.74f, 0f), mBrass);
                Material[] fur = { mPink, mSky, mYellow, mOrange, mTeal };
                for (int i = 0; i < 10; i++)
                {
                    var at = Quaternion.Euler(0f, i * 36f, 0f) * new Vector3(0f, 0.74f, 0.63f);
                    if (i % 2 == 0) Duck(p, at, 0.3f, i * 36f); else Teddy(p, at, i * 36f + 180f, 0.7f, fur[i / 2], mPaper);
                }
                Teddy(p, new Vector3(0f, 1f, 0f), 160f, 1.3f, mGrape, mPaper);
                Solid("TableSolid", p, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.8f, 1.4f));
            });
            Prop("Tower of ducks", new Vector3(-11.4f, 0f, 19.4f), 200f, p =>
            {
                for (int y = 0, n = 4; n > 0; n--, y++)
                    for (int i = 0; i < n; i++) for (int k = 0; k < n; k++)
                        if (i == 0 || k == 0 || i == n - 1 || k == n - 1) Duck(p, new Vector3((i - (n - 1) / 2f) * 0.36f, y * 0.38f, (k - (n - 1) / 2f) * 0.36f), 0.42f, (i * 5 + k * 3) % 7 * 6f - 18f);
                Solid("DuckSolid", p, new Vector3(0f, 0.6f, 0f), new Vector3(1.4f, 1.2f, 1.4f));
            });
            PriceTag(new Vector3(-13.3f, 0f, 14.2f), 60f, 3);
            PriceTag(new Vector3(-12.6f, 0f, 19f), 20f, 2);
            RubberRing(new Vector3(-16.6f, 0f, 12.4f), 40f, mOrange);
            BeachBall(new Vector3(-11.3f, 0f, 12f));
            Balloons(new Vector3(-15.8f, 0f, 19.6f), 2.6f);
            foreach (float z in new[] { 13.2f, 17.8f }) CeilingLamp(-14.6f, h, z, 3f, true);
            RoomLight(-14.4f, 3f, 13.4f, 1.2f, 8f);
            RoomLight(-14.6f, 3f, 17.8f, 1.2f, 8f);
            Emergency(new Vector3(x0 + 0.02f, 3f, 16.2f), -90f, 0.9f, 9f);
        }

        static void BedShop()
        {
            const float x0 = 10.3f, x1 = 19.3f, z0 = 1.5f, z1 = 11.5f, h = 3.7f;
            roomTop = h;
            Room("Bed Shop", x0, z0, x1, z1, h, "room_guest", "floor_guest", Hole.Door('W', 6.5f, 4f, 3f), Hole.Window('S', 15f, 3.4f, 1.1f, 2.6f));
            Material[] cloth = { mTeal, mOrange, mGrape };
            for (int i = 0; i < 3; i++)
            {
                HotelBed(new Vector3(x1, 0f, 3f + i * 3f), 90f, 1.7f, cloth[i], pillows: i != 1);
                PriceTag(new Vector3(16.6f, 0f, 2f + i * 3f), 80f - i * 8f, i);
            }
            Nightstand(new Vector3(x1, 0f, 4.5f), 90f, mOrange);
            Nightstand(new Vector3(x1, 0f, 7.5f), 90f, mTeal);
            HeartBed(new Vector3(13.3f, 0f, z1), 0f);
            GuestWardrobe(new Vector3(16.1f, 0f, z1), 0f, mPink);
            Curtains(new Vector3(15f, 0f, z0), 180f, 3.4f, 2.7f, mPink);
            Framed("Poster", new Vector3(12.2f, 1.9f, z0 + 0.02f), 180f, "poster_beds", 1f, 1.4f, mBrass);
            Sofa(new Vector3(11.3f, 0f, 2.6f), -60f, 1f, mVelvet2);
            Rug(new Vector3(14.2f, 0f, 5.4f), 1.6f, mGrape, mPink, mSheet);
            Prop("Pot plant", new Vector3(10.9f, 0f, 9.4f), 0f, p => Plant(p, Vector3.zero, 2f));
            foreach (float z in new[] { 4f, 8.6f }) CeilingLamp(14.6f, h, z, 2.8f, true);
            RoomLight(14.4f, 3f, 4.2f, 1.15f, 8.5f, C(255, 220, 190));
            RoomLight(14.8f, 3f, 8.8f, 1.15f, 8.5f, C(255, 206, 214));
            Emergency(new Vector3(18f, 3f, z0 + 0.02f), 180f, 0.9f, 9f);
        }

        static void PlantRoom()
        {
            const float x0 = 10.3f, x1 = 19.3f, z0 = 12.5f, z1 = 20.5f, h = 3.9f;
            roomTop = h;
            Room("Plant Room", x0, z0, x1, z1, h, "room_machine", "floor_deck", Hole.Door('W', 16.5f));
            Generator(new Vector3(14.4f, 0f, z1 - 0.1f), 0f);
            PowerPanel(new Vector3(x1 - 0.02f, 0f, 14.4f), 90f);
            BigBoiler(new Vector3(x1, 0f, 18.6f), 90f, h);
            Shelves("Spare parts", new Vector3(12.2f, 0f, z0), 180f, 2.2f, 91);
            Crate("Crate_L", "Parts crate", new Vector3(14.6f, 0f, 13.3f), new Vector3(1.4f, 1f, 1.3f), "crate_b", 6f);
            Drum(new Vector3(16.1f, 0f, 13f), mOrange, "drum_lemon", new Vector3(-0.3f, 0f, 1f));
            Drum(new Vector3(16.9f, 0f, 12.95f), mTeal, "drum_goo", new Vector3(0.2f, 0f, 1f));
            // It is a plant room, after all
            Prop("Pot plant", new Vector3(10.9f, 0f, 13.7f), 0f, p => Plant(p, Vector3.zero, 2.2f));
            Prop("Pot plant", new Vector3(11f, 0f, 18.6f), 0f, p => Plant(p, Vector3.zero, 1.7f));
            Framed("Days in a row", new Vector3(16f, 2.4f, z0 + 0.02f), 180f, "days_since", 1.4f, 0.9f, mBrass);
            Extinguisher(new Vector3(x0 + 0.02f, 0.8f, 14.8f), -90f);
            WallPipes(new Vector3(13.8f, 3.4f, z0 + 0.02f), 180f, 6.6f, mRedPaint, mBrass);
            CeilingLamp(13.2f, h, 16.4f, 2.8f, false);
            CeilingLamp(16.4f, h, 15.6f, 2.8f, false);
            RoomLight(12.8f, 3.2f, 16.4f, 1.3f, 8.5f);
            RoomLight(16.2f, 3.2f, 16.2f, 1.2f, 8.5f, C(255, 206, 160));
            Emergency(new Vector3(x0 + 0.02f, 3.1f, 18.9f), -90f, 0.9f, 9f);
            Emergency(new Vector3(17.9f, 3.1f, z0 + 0.02f), 180f, 0.9f, 9f);
        }

        // ---------------- The cinema ----------------

        static void Cinema(out DirtMaskSurface screen)
        {
            const float x0 = -7f, x1 = 7f, z0 = 22.3f, z1 = 35.3f, h = 7.5f, edge = 25.3f;
            roomTop = h;
            TallRoom("Cinema", x0, z0, x1, z1, h, "room_ballroom", "upper_hotel", "floor_carpet", new[] { Hole.Door('S', 0f, 3f, 3f) },
                new Hole { side = 'S', at = -5f, width = 2f, bottom = Upper - 4f, top = Upper - 1.5f, open = true });

            // The balcony, for people who arrived by the wrong door
            Tiles("Balcony floor", x0, z0, x1, edge, Upper, false, Grimy("floor_carpet", false));
            Tiles("Ceiling under the balcony", x0, z0, x1, edge, Upper - 0.3f, true, Grimy("ceiling", false));
            Solid("BalconySolid", stRoot, new Vector3(0f, Upper - 0.15f, (z0 + edge) / 2f), new Vector3(x1 - x0, 0.28f, edge - z0));
            Prop("Balcony edge", new Vector3(0f, Upper - 0.15f, edge + 0.03f), 180f, p =>
            {
                Box("Band", p, Vector3.zero, new Vector3(14f, 0.4f, 0.09f), mPlumPaint, 0.02f);
                for (int i = 0; i < 14; i++) Shape(MeshKit.Torus(0.11f, 0.02f), "Ring", p, new Vector3(-6.5f + i, 0f, -0.05f), mBrass, FaceForward);
            });
            GlassRail(new Vector3(0f, Upper, edge - 0.08f), 14f);
            CinemaSeats(new Vector3(3.6f, Upper, 23.4f), 180f, 6);
            Projector(new Vector3(-0.6f, Upper, 24.2f), 180f);

            Stage(new Vector3(0f, 0f, z1), 0f, 12f, 2f, 5.5f);
            screen = Prop("Cinema screen", new Vector3(0f, 3.5f, z1 - 0.5f), 0f, p =>
            {
                Box("Frame", p, new Vector3(0f, 0f, 0.05f), new Vector3(7.3f, 3.5f, 0.08f), mPiano, 0.02f);
                Card("Print", p, new Vector3(0f, 0f, 0.004f), V(7f, 3.2f), Picture("cinema_screen", 0.2f), Vector3.zero);
                foreach (int k in Both) Rod("Leg", p, new Vector3(k * 2.6f, -1.7f, 0.05f), new Vector3(k * 2.6f, -3f, 0.05f), 0.05f, mChar);
            });
            for (int r = 0; r < 4; r++) foreach (int k in Both) CinemaSeats(new Vector3(k * 3.4f, 0f, 26.4f + r * 1.45f), 180f, 7 - r % 2);
            foreach (int k in Both)
            {
                Prop("Loudspeaker", new Vector3(k * 6.3f, 0f, 34.9f), k * 14f, p =>
                {
                    Box("Case", p, new Vector3(0f, 1f, -0.3f), new Vector3(0.8f, 2f, 0.56f), mPiano, 0.04f, solid: true);
                    foreach (float y in new[] { 0.5f, 1.2f }) { Shape(MeshKit.Lathe("Cone", V(0, 0.1f), V(0.09f, 0.08f), V(0.26f, 0.02f), V(0.29f, 0f)), "Cone", p, new Vector3(0f, y, -0.585f), mChar, new Vector3(90f, 0f, 0f)); Shape(MeshKit.Torus(0.28f, 0.02f), "Rim", p, new Vector3(0f, y, -0.585f), mBrass, FaceForward); }
                    Shape(MeshKit.Torus(0.12f, 0.015f), "Tweeter", p, new Vector3(0f, 1.7f, -0.585f), mBrass, FaceForward);
                });
                foreach (float z in new[] { 27f, 31f }) WallLamp(new Vector3(k * 6.98f, 2.6f, z), k * 90f);
            }
            PopcornMachine(new Vector3(4.2f, 0f, z0), 180f);
            Framed("Film poster", new Vector3(-3.2f, 1.9f, z0 + 0.02f), 180f, "film_2", 1f, 1.4f, mBrass);
            Framed("Film poster", new Vector3(-4.7f, 1.9f, z0 + 0.02f), 180f, "film_1", 1f, 1.4f, mBrass);
            Bin(new Vector3(6.4f, 0f, 22.9f));
            foreach (int k in Both)
            {
                CeilingLamp(k * 3.6f, h, 28.8f, 3f, false);
                CeilingLamp(k * 3.6f, Upper - 0.3f, 23.8f, 1.8f, true);
                RoomLight(k * 3.4f, 5f, 29f, 1.1f, 10f, C(255, 196, 190));
            }
            RoomLight(0f, 3.6f, 32.4f, 1.1f, 8f, C(255, 232, 200));
            RoomLight(0f, 3.4f, 24f, 0.8f, 6.5f, C(255, 210, 170));
            RoomLight(0f, 6.7f, 24f, 0.8f, 7f, C(255, 200, 190));
            Emergency(new Vector3(x0 + 0.02f, 3.4f, 29f), -90f, 1f, 11f);
            Emergency(new Vector3(x1 - 0.02f, 3.4f, 29f), 90f, 1f, 11f);
            Emergency(new Vector3(2f, 6.9f, z0 + 0.02f), 180f, 0.9f, 9f);
            Motes(new Vector3(0f, 3.8f, 29f), new Vector3(13f, 6.6f, 12f));
        }

        // ---------------- Shops upstairs (these count from the upper floor) ----------------

        static void SuitShop()
        {
            const float x0 = -19.3f, x1 = -10.3f, z0 = 1.5f, z1 = 9.5f, h = 3.4f;
            roomTop = h;
            Room("Suit Shop", x0, z0, x1, z1, h, "room_suits", "floor_lobby", Hole.Door('E', 5.5f, 4f, 2.8f));
            Prop("Podium", new Vector3(-15.4f, 0f, 5.5f), 0f, p =>
            {
                Box("Step", p, new Vector3(0f, 0.1f, 0f), new Vector3(1.2f, 0.2f, 5f), mMarble, 0.03f, solid: true);
                Box("Edge", p, new Vector3(0f, 0.17f, 0f), new Vector3(1.24f, 0.04f, 5.04f), mBrass, 0.012f);
            });
            var wears = new System.Action<Transform, Transform>[] { SpaceChef, CaptainClean, BucketKnight, DiscoFever };
            for (int i = 0; i < 4; i++) Mannequin(new Vector3(-15.4f, 0.2f, 3.6f + i * 1.27f), -90f + (i * 7 % 3 - 1) * 9f, wears[i]);
            SuitRail(new Vector3(-13.4f, 0f, z0 + 0.1f), 180f, 2.6f);
            SuitRail(new Vector3(-13.4f, 0f, z1 - 0.1f), 0f, 2.6f);
            SuitRail(new Vector3(-16.6f, 0f, z1 - 0.1f), 0f, 2.2f);
            ChangingRoom(new Vector3(x0, 0f, 7.4f), -90f);
            FullMirror(new Vector3(x0 + 0.02f, 0f, 5.2f), -90f);
            Counter("Suit shop counter", new Vector3(-17.2f, 0f, z0), 180f, 2.4f, mWood, p =>
            {
                Box("Till", p, new Vector3(-0.8f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mBrass, 0.04f);
                for (int i = 0; i < 4; i++) Box("Folded suit", p, new Vector3(0.4f, 1f + i * 0.06f, -0.36f), new Vector3(0.42f, 0.055f, 0.34f), i % 2 == 0 ? mVelvet2 : mSuit, 0.022f, new Vector3(0f, i * 7f % 11f - 4f, 0f));
            });
            Framed("Poster", new Vector3(x0 + 0.02f, 1.9f, 3.4f), -90f, "poster_suits", 1f, 1.4f, Gold);
            PriceTag(new Vector3(-14.2f, 0f, 7.9f), 70f, 1);
            Rug(new Vector3(-12.6f, 0f, 5.5f), 1.4f, mVelvet2, Gold, mVelvet2);
            foreach (float z in new[] { 3.6f, 7.4f }) CeilingLamp(-14.4f, h, z, 2.8f, true);
            RoomLight(-13.2f, 2.8f, 5.5f, 1.25f, 8f, C(255, 228, 196));
            RoomLight(-17.4f, 2.8f, 5f, 1f, 7f, C(255, 228, 196));
            Emergency(new Vector3(-11f, 2.9f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        static void Arcade()
        {
            const float x0 = -19.3f, x1 = -10.3f, z0 = 10.5f, z1 = 20.5f, h = 3.5f;
            roomTop = h;
            Room("Arcade", x0, z0, x1, z1, h, "room_arcade", "floor_carpet", Hole.Door('E', 15.5f, 4f, 2.8f));
            for (int i = 0; i < 5; i++) ArcadeCabinet(new Vector3(x0, 0f, 12f + i * 1.25f), -90f, i);
            for (int i = 0; i < 3; i++) ArcadeCabinet(new Vector3(-16.4f + i * 1.25f, 0f, z1), 0f, i + 2);
            foreach (float z in new[] { 13.25f, 15.75f }) Stool(new Vector3(-17.75f, 0f, z), mPink);
            Stool(new Vector3(-15.15f, 0f, 18.95f), mTeal);
            ClawMachine(new Vector3(-16.4f, 0f, z0), 180f);
            Vending(new Vector3(-14.4f, 0f, z0), 180f, "change_machine", "Change machine");
            HockeyTable(new Vector3(-14f, 0f, 15.8f), 90f);
            GlitterBall(new Vector3(-14f, 2.72f, 15.8f), 0.36f, h - 2.72f);
            Neon(MeshKit.Tube("NeonSquiggle", 0.024f, new Vector3(-1.1f, 0f, 0f), new Vector3(-0.8f, 0.3f, 0f), new Vector3(-0.4f, -0.3f, 0f), new Vector3(0f, 0.3f, 0f), new Vector3(0.4f, -0.3f, 0f), new Vector3(0.8f, 0.3f, 0f), new Vector3(1.1f, 0f, 0f)),
                dressing, new Vector3(-12.3f, 2.9f, z0 + 0.05f), mNeonPink, new Vector3(0f, 180f, 0f));
            Neon(MeshKit.Torus(0.3f, 0.024f), dressing, new Vector3(-11.6f, 2.5f, z1 - 0.05f), mNeonBlue, FaceForward);
            Bin(new Vector3(-10.9f, 0f, 19.9f));
            foreach (float z in new[] { 13.4f, 18.2f }) CeilingLamp(-14.4f, h, z, 2.4f, true);
            RoomLight(-17f, 2.6f, 14f, 1.1f, 7.5f, C(150, 210, 255));
            RoomLight(-12.6f, 2.8f, 13.2f, 1f, 7f, C(255, 150, 210));
            RoomLight(-14f, 2.6f, 18.2f, 1.1f, 7.5f, C(255, 190, 230));
            Emergency(new Vector3(-18.4f, 2.9f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        static void FoodCourt()
        {
            const float x0 = 10.3f, x1 = 22.3f, z0 = 1.5f, z1 = 11.5f, h = 3.6f;
            roomTop = h;
            Room("Food Court", x0, z0, x1, z1, h, "room_food", "floor_canteen", Hole.Door('W', 6.5f, 4f, 2.8f), Hole.Window('E', 6.5f, 6f, 1.1f, 2.8f));
            Counter("Noodle counter", new Vector3(16f, 0f, 3.3f), 180f, 4.6f, mRedPaint, p =>
            {
                SoupPot(p, new Vector3(-0.2f, 0.975f, -0.36f), true);
                for (int i = 0; i < 4; i++)
                {
                    var c = new Vector3(-1.9f + i * 0.36f, 0.975f, -0.34f);
                    Shape(MeshKit.SmoothLathe("NoodleBowl", V(0.05f, 0), V(0.05f, 0.012f), V(0.13f, 0.06f), V(0.15f, 0.11f), V(0.14f, 0.11f), V(0.1f, 0.06f), V(0, 0.05f)), "Bowl", p, c, i % 2 == 0 ? mSheet : mTeal);
                    for (int k = 0; k < 3; k++) Shape(MeshKit.Torus(0.05f + k * 0.022f, 0.014f), "Noodle", p, c + new Vector3(0.008f * k, 0.095f, 0.006f * k), mNoodle, new Vector3(k * 5f, 0f, 4f));
                    foreach (int k in Both) Rod("Chopstick", p, c + new Vector3(k * 0.02f - 0.06f, 0.12f, 0.05f), c + new Vector3(k * 0.03f + 0.12f, 0.16f, -0.12f), 0.005f, mWood);
                }
                Box("Till", p, new Vector3(1.8f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mTeal, 0.04f);
            });
            for (int i = 0; i < 3; i++) Stove(new Vector3(15f + i * 1.05f, 0f, z0), 180f, i);
            Framed("Noodle menu", new Vector3(16f, 2.65f, z0 + 0.02f), 180f, "menu_noodles", 2.6f, 1f, mWood);
            Counter("Bagel counter", new Vector3(16f, 0f, 9.8f), 0f, 4.6f, mGrape, p =>
            {
                for (int s = 0; s < 2; s++)
                {
                    var c = new Vector3(0.2f + s * 1.1f, 0.975f, -0.36f);
                    Shape(MeshKit.Lathe("CakeStand", V(0, 0), V(0.1f, 0), V(0.03f, 0.03f), V(0.03f, 0.12f), V(0.2f, 0.14f), V(0.2f, 0.155f), V(0, 0.155f)), "CakeStand", p, c, mSteel);
                    for (int k = 0; k < 5; k++) Shape(MeshKit.Torus(0.05f, 0.026f), "Bagel", p, c + new Vector3(0.1f * Mathf.Cos(k * 1.256f), 0.18f, 0.1f * Mathf.Sin(k * 1.256f)), k % 2 == 0 ? mWood : mPupil);
                }
                CoffeeMachine(p, new Vector3(2f, 0.975f, -0.36f));
            });
            Fridge(new Vector3(18.6f, 0f, z1), 0f, true);
            Counter("Back counter", new Vector3(15.4f, 0f, z1), 0f, 3f, mTeal, p =>
            {
                Box("BagelBox", p, new Vector3(-0.8f, 1.13f, -0.36f), new Vector3(0.8f, 0.3f, 0.44f), mWood, 0.03f);
                for (int i = 0; i < 4; i++) Mug(p, new Vector3(0.3f + i * 0.17f, 0.975f, -0.3f - i % 2 * 0.14f), i % 2 == 0 ? mOrange : mShell, i * 70f);
            });
            Framed("Bagel menu", new Vector3(15.4f, 2.65f, z1 - 0.02f), 0f, "menu_bagels", 2.6f, 1f, mWood);
            Prop("Giant bagel", new Vector3(12.2f, 2.6f, 10.4f), 30f, p =>
            {
                Shape(MeshKit.Torus(0.42f, 0.19f), "Bagel", p, Vector3.zero, mWood, FaceForward);
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 2.4f, t = 0.6f + i * 7 % 11 / 11f * 1.9f;
                    var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    Part(PrimitiveType.Sphere, "Seed", p, d * (0.42f + 0.19f * Mathf.Cos(t)) + Vector3.back * (0.19f * Mathf.Sin(t)), Vector3.one * 0.035f, mPaper);
                }
                Rod("Chain", p, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 1f, 0f), 0.012f, mBrass);
            });
            CanteenTable(new Vector3(14.6f, 0f, 6.5f), 90f, 1);
            CanteenTable(new Vector3(17.6f, 0f, 6.5f), 90f, 2);
            Booth(new Vector3(x1, 0f, 2.85f), 90f, 0);
            Booth(new Vector3(x1, 0f, 10.15f), 90f, 1);
            Bin(new Vector3(10.9f, 0f, 2.1f));
            Vending(new Vector3(x0, 0f, 10.2f), -90f, "jukebox", "Jukebox");
            Prop("Pot plant", new Vector3(20f, 0f, 2.1f), 0f, p => Plant(p, Vector3.zero, 2f));
            WetSign(new Vector3(12.6f, 0f, 4f), 35f);
            foreach (float x in new[] { 13.2f, 19f }) foreach (float z in new[] { 4.6f, 8.4f }) CeilingLamp(x, h, z, 2.2f, true);
            RoomLight(13.4f, 3f, 6.5f, 1.2f, 8.5f, C(255, 222, 180));
            RoomLight(19f, 3f, 6.5f, 1.2f, 8.5f, C(255, 222, 180));
            RoomLight(16f, 2.8f, 2.6f, 0.8f, 5.5f, C(255, 200, 160));
            RoomLight(16f, 2.8f, 10.6f, 0.8f, 5.5f, C(255, 210, 190));
            Emergency(new Vector3(11.8f, 3f, z0 + 0.02f), 180f, 0.9f, 9f);
            Emergency(new Vector3(20.4f, 3f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        static void MallOffice()
        {
            const float x0 = 10.3f, x1 = 19.3f, z0 = 14.5f, z1 = 20.5f, h = 3.2f;
            roomTop = h;
            Room("Mall Office", x0, z0, x1, z1, h, "room_office", "floor_office", Hole.Door('W', 17.5f), Hole.Window('E', 17.5f, 2.8f, 1.1f, 2.5f));
            Terminal(new Vector3(13.2f, 0f, z1), 0f);
            Prop("Security screens", new Vector3(16f, 1.75f, z1), 0f, p =>
            {
                Box("Case", p, new Vector3(0f, 0f, -0.14f), new Vector3(1.4f, 1.1f, 0.28f), mChar, 0.05f);
                Lit(p, new Vector3(0f, 0f, -0.284f), V(1.2f, 0.9f), "cctv", 1.2f);
            });
            Desk(new Vector3(16.6f, 0f, z0), 180f);
            Chair(new Vector3(16.5f, 0f, 16.1f), 185f, mVelvet2);
            Cabinet(new Vector3(18.3f, 0f, z1), 0f, mTeal, "plant");
            Cabinet(new Vector3(18.85f, 0f, z1), 0f, mOrange);
            Framed("Cleaning rota", new Vector3(x0 + 0.02f, 1.7f, 15.5f), -90f, "rota", 0.8f, 1.07f, mWood);
            Prop("Pot plant", new Vector3(10.9f, 0f, 19.9f), 0f, p => Plant(p, Vector3.zero, 2f));
            Bin(new Vector3(15.2f, 0f, 15f));
            CeilingLamp(14.8f, h, 17.5f, 2.4f, true);
            RoomLight(13.4f, 2.7f, 17.4f, 1.15f, 7.5f);
            RoomLight(17f, 2.7f, 17.6f, 0.9f, 6.5f);
            Emergency(new Vector3(11.6f, 2.7f, z0 + 0.02f), 180f, 0.8f, 8f);
        }

        // ---------------- The closet, and what goes on the gun ----------------

        static void ClosetThree()
        {
            roomTop = 3f;
            Room("Janitor's Closet", -11.3f, -6f, -8.3f, -2.1f, 3f, "room_machine", "floor_deck", Hole.Door('E', -4f));
            Doorway(new Vector3(-8.15f, 0f, -4f), false, 2f, 2.5f, null, "closet", powered: true, window: true);
            GearRack(new Vector3(-11.3f, 0f, -4f), -90f);
            GearOnRack(0, new Vector3(-11.08f, 1.6f, -4f), -90f, p => OnHooks(p, TwinNozzle, 3.4f, 0.12f));
            GearOnRack(1, new Vector3(-11.06f, 0.92f, -4.45f), -90f, p => { p = Pivot("Turn", p, Vector3.zero); p.localRotation = Quaternion.Euler(0f, 90f, 0f); Underglow(p, 0.13f); });
            SoapShelves(new Vector3(-9.9f, 0f, -2.1f), 0f);
            MopRack(new Vector3(-9.8f, 0f, -6f), 180f);
            Drum(new Vector3(-10.9f, 0f, -2.55f), mPink, "drum_soap", new Vector3(1f, 0f, -0.6f));
            CeilingLamp(-9.8f, 3f, -4f, 1.8f, false);
            RoomLight(-9.8f, 2.5f, -4f, 1.2f, 7f);
            Emergency(new Vector3(-11.28f, 2.55f, -5.4f), -90f, 0.7f, 6f);
        }

        /// <summary>Two rings on the floor with ticks round them. Also fits a ceiling.</summary>
        static void PadRings(Transform p)
        {
            Shape(MeshKit.Lathe("PadRing", V(3f, 0.002f), V(2.98f, 0.018f), V(2.7f, 0.018f), V(2.68f, 0.002f)), "Ring", p, Vector3.zero, mOrange);
            Shape(MeshKit.Lathe("PadRing2", V(2.6f, 0.002f), V(2.59f, 0.014f), V(2.5f, 0.014f), V(2.49f, 0.002f)), "Ring", p, Vector3.zero, mShell);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                Box("Tick", p, q * new Vector3(0f, 0.009f, 3.35f), new Vector3(0.14f, 0.018f, 0.5f), mYellow, 0.006f, new Vector3(0f, i * 45f + 22.5f, 0f));
            }
        }

        /// <summary>Two brass spouts from one collar. Points along +Z, with the collar at the back.</summary>
        static void TwinNozzle(Transform p)
        {
            Shape(MeshKit.Lathe("TwinCollar", V(0.02f, -0.03f), V(0.027f, -0.028f), V(0.027f, 0.002f), V(0.02f, 0.006f), V(0, 0.006f)), "Collar", p, Vector3.zero, mBrass, FaceForward);
            foreach (int k in Both)
            {
                Shape(MeshKit.Tube($"TwinPipe{k}", 0.0105f, new Vector3(0f, 0f, 0f), new Vector3(k * 0.018f, 0f, 0.012f), new Vector3(k * 0.034f, 0f, 0.03f), new Vector3(k * 0.036f, 0f, 0.055f)), "Pipe", p, Vector3.zero, mBrass);
                Shape(MeshKit.Lathe("TwinTip", V(0.013f, 0), V(0.018f, 0.004f), V(0.017f, 0.034f), V(0.011f, 0.038f), V(0.009f, 0.02f), V(0, 0.02f)), "Tip", p, new Vector3(k * 0.036f, 0f, 0.05f), mOrange, FaceForward);
            }
            Part(PrimitiveType.Sphere, "Knob", p, new Vector3(0f, 0.02f, 0.012f), Vector3.one * 0.018f, mRedPaint);
        }

        // ---------------- Twelve secrets ----------------

        static void SecretsThree(DirtMaskSurface screen)
        {
            room = "Parking Deck";
            SecretPickup(0, new Vector3(-7.87f, 4.26f, -9.6f), -90f, "Pick up the loyalty token", p => LoyaltyToken(p));

            // On top of the highest saucer
            SecretPickup(1, new Vector3(0.1f, 8.005f, 7.6f), 20f, "Put on the shoes with wings", WingedTrainers, 0.1f);

            // One washing machine still has something in it
            room = "Laundromat";
            var wash = Secret(2);
            var turn = Quaternion.Euler(0f, -90f, 0f);
            Vector3 InWasher(float x, float y, float z) => new Vector3(-19.3f, 0f, 2.25f + 3 * 0.9f) + turn * new Vector3(x, y, z);
            var door = Pivot("Washer door", wash.transform, InWasher(-0.22f, 0.4f, -0.68f));
            door.localRotation = turn;
            WasherDoor(door, new Vector3(0.22f, 0f, 0f));
            Merge(door);
            wash.moves = new[] { new SecretSpot.Move { what = door, turn = new Vector3(0f, 118f, 0f) } };
            var sock = Pivot("Prize", wash.transform, InWasher(0f, 0.36f, -0.7f));
            sock.localRotation = turn;
            Shape(MeshKit.Tube("Sock", 0.034f, new Vector3(-0.02f, 0.13f, 0.02f), new Vector3(-0.02f, 0.03f, 0f), new Vector3(0f, -0.03f, -0.012f), new Vector3(0.09f, -0.05f, -0.015f)), "Sock", sock, Vector3.zero, mOrange);
            foreach (var (at, m) in new[] { (new Vector3(-0.02f, 0.115f, 0.018f), mPaper), (new Vector3(-0.02f, 0.075f, 0.01f), mTeal), (new Vector3(-0.02f, 0.04f, 0.003f), mPaper) }) Shape(MeshKit.Torus(0.031f, 0.009f), "Stripe", sock, at, m);
            Part(PrimitiveType.Sphere, "Toe", sock, new Vector3(0.1f, -0.05f, -0.015f), Vector3.one * 0.072f, mTeal);
            Merge(sock);
            wash.prize = sock.gameObject;
            SecretUse(wash, 0, InWasher(0f, 0.42f, -0.76f), "Open the washing machine");
            SecretUse(wash, 1, InWasher(0f, 0.42f, -0.76f), "Take the other sock");
            wash.inOrder = true;

            // A bear that is hiding something
            room = "Toy Shop";
            Prop("Toy box", new Vector3(-18.4f, 0f, 11.4f), -135f, p =>
            {
                Box("Box", p, new Vector3(0f, 0.24f, 0f), new Vector3(0.8f, 0.48f, 0.7f), mTeal, 0.04f, solid: true);
                Box("Lid", p, new Vector3(0f, 0.5f, 0f), new Vector3(0.86f, 0.06f, 0.76f), mYellow, 0.02f);
                Teddy(p, new Vector3(0f, 0.53f, 0.08f), 0f, 1.7f, mPlumPaint, mPink);
            });
            SecretPickup(3, new Vector3(-18.134f, 0.535f, 11.666f), 40f, "Pull the token out from under the bear", p => LoyaltyToken(p, 1f, true), 0.06f);

            // Under the pillow, which moves over
            room = "Bed Shop";
            var sleep = SecretPickup(4, new Vector3(18.82f, 0.585f, 5.92f), 100f, "Look under the pillow", p => LoyaltyToken(p, 1f, true), 0.14f);
            var pillow = Pivot("Pillow", sleep.transform, new Vector3(18.96f, 0.65f, 6f));
            pillow.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Pillow(pillow, Vector3.zero, 4f, mSheet);
            sleep.moves = new[] { new SecretSpot.Move { what = pillow, slide = new Vector3(0f, 0.02f, 0.46f), turn = new Vector3(0f, 24f, 0f) } };

            room = "Plant Room";
            SecretPickup(5, new Vector3(17.6f, 3.45f, 18.25f), 60f, "Pick up the warm token", p => LoyaltyToken(p))
                .GetComponentInChildren<Interactable>().range = 3.2f; // it is a long way up

            SecretWash(6, screen, true);

            Upstairs(Upper, () =>
            {
                // The claw machine: two shoves sideways and one down
                room = "Arcade";
                var claw = Secret(7);
                Vector3 InBox(float x, float y, float z) => new Vector3(-16.4f, 0f, 10.5f) + new Vector3(-x, y, -z);
                Transform one = Pivot("Shove one", claw.transform, InBox(0.36f, 1.92f, -0.55f)), two = Pivot("Shove two", one, Vector3.zero), three = Pivot("Shove three", two, Vector3.zero);
                Claw(three);
                Merge(three);
                claw.moves = new[]
                {
                    new SecretSpot.Move { what = one, slide = new Vector3(0.3f, 0f, 0f), turn = new Vector3(0f, 8f, 0f) },
                    new SecretSpot.Move { what = two, slide = new Vector3(0.26f, 0f, 0f), turn = new Vector3(0f, -14f, 0f) },
                    new SecretSpot.Move { what = three, slide = new Vector3(0f, -0.2f, 0f), turn = new Vector3(0f, 90f, 0f) },
                };
                claw.bell = one;
                for (int i = 0; i < 3; i++) SecretUse(claw, i, InBox(0f, 1.05f, -1.2f), i == 0 ? "Give the machine a push" : i == 1 ? "Give it a bigger push" : "Give it one last push");
                claw.inOrder = true;

                room = "Suit Shop";
                SecretPickup(8, new Vector3(-19.06f, 0.475f, 7f), -90f, "Open the tin of elbow grease", ElbowGrease, 0.14f);

                room = "Food Court";
                var ring = Secret(9);
                var bell = Pivot("Bell", ring.transform, new Vector3(16.7f, 0.975f, 3.85f));
                Shape(MeshKit.Lathe("BellFoot", V(0.085f, 0), V(0.085f, 0.015f), V(0.07f, 0.02f)), "Foot", bell, Vector3.zero, mChar);
                Shape(MeshKit.SmoothLathe("BellDome", V(0.078f, 0.02f), V(0.076f, 0.04f), V(0.055f, 0.075f), V(0.02f, 0.09f), V(0, 0.092f)), "Dome", bell, Vector3.zero, Gold);
                Rod("Push", bell, new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.112f, 0f), 0.012f, mRedPaint);
                Merge(bell);
                ring.bell = bell;
                for (int i = 0; i < 3; i++) SecretUse(ring, i, new Vector3(16.7f, 1.06f, 3.85f), i == 0 ? "Ring the bell" : i == 1 ? "Ring the bell again" : "Ring the bell and wait politely");
                ring.inOrder = true;

                TokenCabinet(10, new Vector3(13.4f, 1.65f, 14.5f), 180f);
            });

            room = "Janitor's Closet";
            SecretPickup(11, new Vector3(-10.3f, 2.045f, -2.32f), 0f, "Pick up the closet token", p => LoyaltyToken(p));
        }

        /// <summary>A flat cupboard of tokens on a wall. Open it, then help yourself.</summary>
        static void TokenCabinet(int index, Vector3 at, float yaw)
        {
            room = "Mall Office";
            var safe = Secret(index);
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Transform Piece(string name, Vector3 local) { var t = Pivot(name, safe.transform, at + turn * local); t.localRotation = turn; return t; }
            var box = Piece("Token cabinet", Vector3.zero);
            Box("Back", box, new Vector3(0f, 0f, -0.012f), new Vector3(0.76f, 0.9f, 0.02f), mVelvet, 0.005f);
            foreach (int k in Both)
            {
                Box("Side", box, new Vector3(k * 0.37f, 0f, -0.08f), new Vector3(0.04f, 0.9f, 0.16f), mBrass, 0.01f);
                Box("Top", box, new Vector3(0f, k * 0.44f, -0.08f), new Vector3(0.78f, 0.04f, 0.16f), mBrass, 0.01f);
            }
            for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
                if (i != 1 || j != 1) // the space in the middle is taken, for now
                {
                    var c = new Vector3((i - 1) * 0.23f, (j - 1) * 0.28f, -0.03f);
                    Shape(MeshKit.Torus(0.09f, 0.008f), "Place", box, c, mBrass, FaceForward);
                    if ((i + j) % 2 == 0) Shape(MeshKit.Lathe("DullToken", V(0.078f, 0), V(0.075f, 0.012f), V(0, 0.012f)), "Token", box, c, mSteel, new Vector3(-90f, 0f, 0f));
                }
            Merge(box);
            var prize = Piece("Prize", new Vector3(0f, -0.12f, -0.05f));
            LoyaltyToken(prize, 0.9f);
            Merge(prize);
            safe.prize = prize.gameObject;
            var flap = Piece("Cabinet door", new Vector3(-0.39f, 0f, -0.165f));
            Box("Panel", flap, new Vector3(0.39f, 0f, 0f), new Vector3(0.78f, 0.92f, 0.025f), mTeal, 0.008f);
            Box("Inlay", flap, new Vector3(0.39f, 0f, -0.014f), new Vector3(0.6f, 0.72f, 0.01f), mWood, 0.004f);
            Card("Label", flap, new Vector3(0.39f, 0.1f, -0.021f), V(0.34f, 0.34f), Picture("token"), Vector3.zero);
            Part(PrimitiveType.Sphere, "Knob", flap, new Vector3(0.71f, 0f, -0.035f), Vector3.one * 0.045f, mBrass);
            Merge(flap);
            safe.moves = new[] { new SecretSpot.Move { what = flap, turn = new Vector3(0f, 122f, 0f) } };
            SecretUse(safe, 0, at + turn * new Vector3(0f, 0f, -0.2f), "Open the token cabinet");
            SecretUse(safe, 1, at + turn * new Vector3(0f, 0f, -0.12f), "Take the golden token");
            safe.inOrder = true;
        }
    }
}
