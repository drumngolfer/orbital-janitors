using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// NOT IN THE GAME: put aside for a later level. To use it, put CrewData.Hotel in CrewData.Stations and call
    /// BuildHotel(its place in that list, somewhere empty) in PrototypeSetup.Build. A playable copy of the game from
    /// when this was station three is in E:\ClaudeCode\orbital-janitors-hotel-backup.
    ///
    /// The Grand Gravity: a hotel that sells gravity by the night, and about twice the size of The Greasy Spoon.
    /// Shuttle bay, grand lobby with a gallery, ballroom, a pool that floats, guest rooms, laundry (breaker
    /// chart), boiler room (power), front office (upgrade terminal) and a gift shop. The furniture is in
    /// StationHotel.cs and StationHotelRooms.cs. What isn't screwed down floats when the gravity fails.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static StationVisuals BuildHotel(int index, Vector3 where)
        {
            BeginStation(index, "The Grand Gravity", where);
            ShuttleBay(out var watchers);
            GrandLobby();
            Ballroom(out var ball);
            PoolRoom();
            FrontOffice();
            GiftShop();
            GuestCorridor();
            RoomOhOne();
            HoneymoonSuite();
            LaundryRoom();
            BoilerRoom();
            HotelCloset();
            HotelSecrets(ball);

            // An odd number, so that three of them (every other one) are always different ones
            FuseSpot(new Vector3(6.9f, 0.74f + 0.062f, -13.6f), new Vector3(90f, 20f, 0f));    // shuttle bay, on the luggage belt
            FuseSpot(new Vector3(12.2f, 1.11f + 0.062f, 8.85f), new Vector3(90f, 80f, 0f));    // lobby, on the reception desk
            FuseSpot(new Vector3(-5.7f, 0.51f + 0.062f, 23.2f), new Vector3(90f, 35f, 0f));    // ballroom, on the stage
            FuseSpot(new Vector3(14.9f, 0.975f + 0.062f, -7.9f), new Vector3(90f, 70f, 0f));   // gift shop, on the counter
            FuseSpot(new Vector3(-12.6f, 4.03f + 0.062f, 17.3f), new Vector3(90f, 10f, 0f));   // lobby, up on the gallery
            FuseSpot(new Vector3(-33.8f, 0.062f, 8.5f), new Vector3(90f, 55f, 0f));            // corridor, under the window
            FuseSpot(new Vector3(-14.65f, 0.95f + 0.062f, 12.75f), new Vector3(90f, 0f, 0f));  // laundry, on a washing machine
            FuseSpot(new Vector3(31.7f, 0.062f, 7.1f), new Vector3(90f, 25f, 0f));             // pool, in the corner
            FuseSpot(new Vector3(-23.7f, 0.062f, 2.9f), new Vector3(90f, 75f, 0f));            // honeymoon suite, by the bath

            HidingSpot(-9.4f, 0f, -5.3f, -70f);        // shuttle bay, near the closet
            HidingSpot(9.4f, 0f, -17.6f, 130f);        // shuttle bay, in the corner
            HidingSpot(13.5f, 0f, 10.2f, 60f);         // behind the reception desk
            HidingSpot(-13.5f, 0f, 16.9f, -50f);       // lobby, under the gallery
            HidingSpot(13.2f, 4.02f, 17.3f, 40f);      // up on the gallery
            HidingSpot(13.4f, 0f, 32.9f, 70f);         // behind the ballroom bar
            HidingSpot(-8.4f, 0f, 33.7f, -30f);        // ballroom, past the stage
            HidingSpot(31.6f, 0f, 21.4f, 40f);         // pool, by the towels
            HidingSpot(15f, 0f, 7f, 200f);             // pool, by the office wall
            HidingSpot(14.9f, 0f, 5.4f, -30f);         // front office
            HidingSpot(17.7f, 0f, -7.6f, 120f);        // gift shop
            HidingSpot(-33.8f, 0f, 10.9f, -60f);       // the far end of the corridor
            HidingSpot(-14.9f, 0f, 7.1f, 45f);         // room 101
            HidingSpot(-33.7f, 0f, 7.1f, -45f);        // honeymoon suite
            HidingSpot(-22.4f, 0f, 19.1f, -40f);       // laundry
            HidingSpot(-33.7f, 0f, 21.1f, -45f);       // behind the generator
            HidingSpot(-10.8f, 0f, -3.7f, 140f);       // in the closet

            foreach (var (x, z, roof) in new[]
            {
                (-3.4f, -3.6f, 7.5f), (4.6f, -16.4f, 7.5f), (-6.4f, -12.6f, 7.5f), (-3.8f, 4.1f, 8.4f), (5.2f, 3.6f, 8.4f), (4.6f, 13f, 8.4f), (-11.6f, 10.6f, 8.4f),
                (2.4f, 23.6f, 6f), (6.8f, 27.2f, 6f), (-1.8f, 30.2f, 6f), (17.2f, 10.4f, 7f), (29.6f, 9.4f, 7f), (22.6f, 20.4f, 7f), (17.4f, 2.8f, 3.2f), (14.2f, -4.2f, 3.4f),
                (-22.4f, 9.6f, 3.2f), (-30.4f, 9.8f, 3.2f), (-17.6f, 4.8f, 3.2f), (-28.2f, 5f, 3.4f), (-19.6f, 13.9f, 3.4f), (-29.2f, 16.4f, 5f),
            }) Rock(x, z, roof);

            st.spawn = Pivot("Spawn", stRoot, new Vector3(0f, 0f, -16.4f));
            st.menuView = new StationRoot.View { from = new Vector3(-1.6f, 1.7f, -16.8f), at = new Vector3(0.5f, 2.3f, -8f), fov = 62f };
            st.rookieSpot = Pivot("RookieSpot", stRoot, new Vector3(1.4f, 0f, -14.4f));
            st.rookieSpot.localRotation = Quaternion.Euler(0f, 200f, 0f);
            StationRoot.View Shot(string n, float x, float y, float z, float tx, float ty, float tz, float fov = 75f) => new StationRoot.View { name = n, from = new Vector3(x, y, z), at = new Vector3(tx, ty, tz), fov = fov };
            st.photoSpots = new[]
            {
                Shot("bay", -9.2f, 4f, -17.4f, 2f, 1.8f, -6f), Shot("bay-back", 8.8f, 3.4f, -1.2f, -4f, 2.2f, -14f), Shot("bay-roof", -8.8f, 1.7f, -13f, 1f, 7.4f, -9f),
                Shot("lobby", 0f, 2.6f, 0.7f, 0f, 3f, 12f, 86f), Shot("lobby-left", 12.8f, 3f, 1f, -6f, 1.6f, 10f), Shot("lobby-gallery", -9.4f, 6.2f, 16.9f, 4f, 1f, 5f, 80f), Shot("lobby-desk", 6.4f, 2f, 4.8f, 13.4f, 1.3f, 8f), Shot("lobby-lounge", -4.4f, 2f, 1.4f, -11f, 0.8f, 5f),
                Shot("ballroom", 12.8f, 3.4f, 19.6f, -2f, 1.6f, 28f), Shot("ballroom-back", -4.2f, 2.6f, 24.4f, 9f, 2f, 28f), Shot("ballroom-stage", 4f, 2f, 23.4f, -8f, 1.7f, 27f),
                Shot("pool", 15.2f, 2.6f, 21.4f, 25f, 2.6f, 12f, 80f), Shot("pool-back", 31.4f, 4.8f, 7.4f, 20f, 2f, 16f, 80f), Shot("office", 14.9f, 2.2f, 0.7f, 19f, 1f, 4.6f), Shot("shop", 10.9f, 2.2f, -7.6f, 16f, 1f, -2.4f), Shot("shop-back", 17.7f, 2.2f, -0.9f, 12f, 1f, -7f),
                Shot("corridor", -15f, 1.9f, 9.7f, -30f, 1.3f, 9.7f), Shot("room101", -15f, 2.2f, 1.6f, -21f, 0.8f, 5.6f), Shot("room101-back", -22.2f, 2.2f, 7f, -16f, 0.9f, 3f), Shot("suite", -23.8f, 2.4f, 7f, -31.6f, 0.8f, 1.6f), Shot("suite-back", -33.6f, 2.3f, 6.8f, -25f, 0.8f, 1.6f),
                Shot("laundry", -22.4f, 2.4f, 12.4f, -16f, 1f, 17.6f), Shot("laundry-back", -15.6f, 2.3f, 19f, -22f, 1.2f, 13f), Shot("boiler", -33.4f, 2.6f, 12.6f, -26f, 1.7f, 19.6f), Shot("boiler-back", -26.2f, 2.4f, 13f, -33f, 1.2f, 19f),
                Shot("closet", -10.8f, 1.9f, -0.9f, -13f, 1.2f, -2.9f), Shot("closet-door", -6.6f, 1.7f, -3.6f, -10.1f, 1.5f, -2f),
            };

            var fx = EndStation(C(158, 144, 142), C(80, 78, 100));
            fx.watchers = watchers;
            return fx;
        }

        // ---------------- The shuttle bay ----------------

        static void ShuttleBay(out Transform[] watchers)
        {
            const float x0 = -10f, x1 = 10f, z0 = -18.3f, z1 = -0.3f, h = 7.5f;
            roomTop = h;
            TallRoom("Shuttle Bay", x0, z0, x1, z1, h, "room_shuttle", "upper_hotel", "floor_deck",
                new[] { Hole.Door('N', 0f, 3f, 3f), Hole.Door('E', -4.65f), Hole.Door('W', -2.2f), Hole.Window('E', -13.5f, 7f, 1.5f, 3.6f) });
            ElectricLock(new Vector3(x0, 1.45f, -0.82f), -90f, new Vector3(x0 + 0.1f, 1.4f, -2.2f));
            Doorway(new Vector3(0f, 0f, -0.15f), true, 3f, 3f, "lobby", "shuttle");
            Doorway(new Vector3(10.15f, 0f, -4.65f), false, 2f, 2.5f, "gift", "shuttle");

            Ship(new Vector3(0f, 1.17f, -9.3f), 160f, 2);
            Prop("Landing pad", new Vector3(0f, 0f, -9.3f), 0f, PadRings);
            // The one you landed on
            Prop("Other landing pad", new Vector3(0f, h, -9.3f), 0f, p =>
            {
                var t = Pivot("Down", p, Vector3.zero);
                t.localRotation = Quaternion.Euler(180f, 0f, 0f);
                PadRings(t);
                foreach (int k in Both) Box("Skid mark", t, new Vector3(k * 0.62f, 0.012f, 0.1f), new Vector3(0.17f, 0.012f, 2.3f), mRubber, 0.004f);
            });
            Prop("Bay doors", new Vector3(0f, 0f, z0), 180f, p =>
            {
                for (int i = 0; i < 10; i++) Box("Slat", p, new Vector3(0f, 0.3f + i * 0.58f, -0.09f), new Vector3(9f, 0.55f, 0.12f), i % 4 == 1 ? mBrass : mPlumPaint, 0.04f);
                foreach (int k in Both)
                {
                    Box("Rail", p, new Vector3(k * 4.65f, 3f, -0.16f), new Vector3(0.34f, 6f, 0.32f), mChar, 0.05f, solid: true);
                    for (int i = 0; i < 7; i++) Bolt(p, new Vector3(k * 4.65f, 0.4f + i * 0.88f, -0.32f), Vector3.back, 0.045f);
                }
                Box("Drum", p, new Vector3(0f, 6.1f, -0.3f), new Vector3(9.7f, 0.6f, 0.6f), mBrass, 0.1f);
                Solid("DoorSolid", p, new Vector3(0f, 2.9f, -0.08f), new Vector3(9.2f, 5.8f, 0.16f));
            });

            // The name over the way in
            Card("Neon", dressing, new Vector3(0f, 5.25f, z1 - 0.13f), V(6.4f, 1.6f), Glow("HotelSign", Color.white, 1.6f, Tex("sign_gravity")), Vector3.zero);
            Box("NeonBack", dressing, new Vector3(0f, 5.25f, z1 - 0.06f), new Vector3(6.6f, 1.76f, 0.1f), mChar, 0.04f);
            Lamp("NeonLight", stRoot, LightType.Point, new Vector3(0f, 5.1f, -2.2f), C(255, 96, 160), 1.2f, 10f);

            Prop("Arrivals board", new Vector3(x0, 3f, -9.3f), -90f, p =>
            {
                Box("Case", p, new Vector3(0f, 0f, -0.13f), new Vector3(4.2f, 1.9f, 0.26f), mPlumPaint, 0.04f);
                Card("Print", p, new Vector3(0f, 0f, -0.268f), V(4f, 1.7f), Picture("arrivals", 0.5f), Vector3.zero);
                foreach (int k in Both)
                {
                    Box("Trim", p, new Vector3(0f, k * 0.92f, -0.27f), new Vector3(4.24f, 0.07f, 0.04f), mBrass, 0.012f);
                    Box("TrimSide", p, new Vector3(k * 2.07f, 0f, -0.27f), new Vector3(0.07f, 1.9f, 0.04f), mBrass, 0.012f);
                }
            });
            foreach (var (z, w) in new[] { (-11.6f, 1.8f), (-7f, 1.8f) }) RopeBarrier(new Vector3(-7.6f, 0f, z), 0f, w);

            // Luggage. Nobody has come back for it
            Carousel(new Vector3(6.9f, 0f, -12.4f), 90f, 6.4f);
            Suitcase(new Vector3(6.22f, 0.385f, -10.9f), 90f, 0);
            Suitcase(new Vector3(6.2f, 0.385f, -12.7f), 78f, 3, true);
            Suitcase(new Vector3(7.6f, 0.385f, -11.5f), -84f, 1);
            Suitcase(new Vector3(7.58f, 0.385f, -13.9f), -96f, 4);
            LuggageTrolley(new Vector3(8.9f, 0f, -8f), 8f, 1);
            LuggageTrolley(new Vector3(-8.7f, 0f, -14.6f), -70f, 2);
            Suitcase(new Vector3(-7.4f, 0f, -15.9f), 30f, 2);
            Suitcase(new Vector3(8.8f, 0f, -1.4f), 200f, 5);
            Suitcase(new Vector3(9.2f, 0f, -2.1f), 150f, 0, true);

            Incinerator(new Vector3(-4.75f, 0f, z1), 0f);
            Drum(new Vector3(-9.4f, 0f, -17.6f), mPlumPaint, "drum_goo", new Vector3(1f, 0f, 1f));
            Drum(new Vector3(-8.6f, 0f, -17.75f), mTeal, "drum_soap", new Vector3(0.2f, 0f, 1f));
            Extinguisher(new Vector3(3.2f, 1f, z1 - 0.02f), 0f);
            Framed("Poster", new Vector3(5.2f, 1.9f, z1 - 0.02f), 0f, "poster_gravity", 1f, 1.4f, mBrass);
            WetSign(new Vector3(3.4f, 0f, -4.2f), -20f);
            MopBucket(new Vector3(-8.2f, 0f, -4.4f), 30f);
            WallPipes(new Vector3(x1 - 0.02f, 6.7f, -9.3f), 90f, 17.4f, mPlumPaint, mBrass);
            WallPipes(new Vector3(x0 + 0.02f, 6.7f, -9.3f), -90f, 17.4f, mTeal, mBrass);
            foreach (float z in new[] { -14f, -4.6f })
            {
                Prop("Roof beam", Vector3.zero, 0f, p => Box("Beam", p, new Vector3(0f, h - 0.2f, z), new Vector3(19.9f, 0.36f, 0.3f), mPlumPaint, 0.05f));
                foreach (int k in Both)
                {
                    CeilingLamp(k * 6f, h - 0.02f, z + 1.6f, 2.6f, true);
                    RoomLight(k * 5.4f, 6f, z + 0.6f, 1.25f, 12f);
                }
            }
            Emergency(new Vector3(-7.4f, 3.7f, z1 - 0.02f), 0f, 1.1f, 11f);
            Emergency(new Vector3(7f, 3.7f, z0 + 0.02f), 180f, 1.1f, 11f);
            Emergency(new Vector3(x1 - 0.02f, 3.7f, -7.4f), 90f, 1f, 10f);
            Motes(new Vector3(0f, 3.6f, -9.3f), new Vector3(19f, 6.6f, 17f));
            watchers = new[] { SecurityCamera(new Vector3(-9.6f, 5.8f, -0.9f), -0.3f) };
        }

        // ---------------- The lobby ----------------

        static void GrandLobby()
        {
            const float h = 8.4f;
            roomTop = h;
            TallRoom("Grand Lobby", -14f, 0f, 14f, 18f, h, "room_lobby", "upper_hotel", "floor_lobby",
                new[] { Hole.Door('S', 0f, 3f, 3f), Hole.Door('N', 0f, 3f, 3f), Hole.Door('E', 3f), Hole.Door('E', 13f), Hole.Door('W', 9.7f) },
                Hole.Window('W', 4.4f, 5f, 0.8f, 3.6f), Hole.Window('W', 13.2f, 5f, 0.8f, 3.6f));
            Doorway(new Vector3(0f, 0f, 18.15f), true, 3f, 3f, "ballroom", "lobby");
            Doorway(new Vector3(14.15f, 0f, 3f), false, 2f, 2.5f, "front", "lobby");
            Doorway(new Vector3(14.15f, 0f, 13f), false, 2f, 2.5f, "pool", "lobby");
            Doorway(new Vector3(-14.15f, 0f, 9.7f), false, 2f, 2.5f, "lobby", "rooms");

            Fountain(new Vector3(0f, 0f, 9f));
            Chandelier(new Vector3(0f, 5.9f, 9f), 1.9f, h - 5.9f);

            // Two staircases up to a gallery with nowhere to go
            foreach (int k in Both)
            {
                Staircase(new Vector3(k * 8.5f, 0f, 8.5f), 4f, 7.1f, 2.4f);
                for (int i = 0; i < 2; i++)
                {
                    float x = k * (3.5f + i * 7f);
                    Prop("Gallery", new Vector3(x, 3.85f, 16.8f), 0f, p =>
                    {
                        Box("Slab", p, Vector3.zero, new Vector3(7f, 0.3f, 2.4f), mMarble, 0.02f, solid: true);
                        Box("Edge", p, new Vector3(0f, 0f, -1.21f), new Vector3(7f, 0.34f, 0.06f), mBrass, 0.015f);
                        Box("Runner", p, new Vector3(0f, 0.158f, 0.1f), new Vector3(7f, 0.02f, 1.5f), mVelvet, 0.005f);
                    });
                }
                Balustrade(new Vector3(k * 3.65f, 4f, 15.68f), 7.2f);
                Balustrade(new Vector3(k * 11.88f, 4f, 15.68f), 4.1f);
                foreach (float x in new[] { 2.5f, 6.7f, 12.4f }) Column(new Vector3(k * x, 0f, 16.1f), 3.7f);
                LiftDoors(new Vector3(k * 4.6f, 0f, 18f), 0f);
                GuestDoor(new Vector3(k * 4.4f, 4.02f, 18f), 0f, k < 0 ? "202" : "203", k > 0 ? "do_not_disturb" : null);
                GuestDoor(new Vector3(k * 11.2f, 4.02f, 18f), 0f, k < 0 ? "201" : "204");
                WallLamp(new Vector3(k * 2.2f, 5.9f, 17.98f), 0f);
                WallLamp(new Vector3(k * 7.8f, 5.9f, 17.98f), 0f);
                foreach (float z in new[] { 1f, 5.6f }) if (k < 0 || z > 4.5f) WallLamp(new Vector3(k * 13.98f, 2.5f, z), k * 90f);
            }
            Framed("Closed", new Vector3(0f, 5.7f, 17.98f), 0f, "upstairs_closed", 1.8f, 0.64f, mBrass);
            RopeBarrier(new Vector3(0f, 4.01f, 16.9f), 90f, 1.5f);

            // Reception
            ReceptionDesk(new Vector3(12.3f, 0f, 7.6f), 90f, 4.2f);
            KeyRack(new Vector3(13.98f, 2.1f, 8f), 90f);
            Suitcase(new Vector3(10.7f, 0f, 5.2f), 100f, 1);
            Suitcase(new Vector3(10.6f, 0f, 4.5f), 60f, 4);
            LuggageTrolley(new Vector3(9.6f, 0f, 1.5f), 84f, 0);
            Framed("Days in a row", new Vector3(6.4f, 2.1f, 0.02f), 180f, "days_since", 1.54f, 1f, mBrass);
            Bin(new Vector3(13.5f, 0f, 0.6f));
            foreach (float z in new[] { 7.2f, 9.6f }) RopeBarrier(new Vector3(10.2f, 0f, z), 0f, 1.7f);

            // Somewhere to wait
            Rug(new Vector3(-9.6f, 0f, 4.2f), 2.7f, mVelvet, mBrass, mTeal, mPink);
            Sofa(new Vector3(-9.6f, 0f, 7f), 0f, 2.4f, mVelvet);
            Sofa(new Vector3(-9.6f, 0f, 1.4f), 180f, 2.4f, mVelvet);
            Sofa(new Vector3(-12.7f, 0f, 4.2f), -90f, 1f, mVelvet2);
            Sofa(new Vector3(-6.5f, 0f, 4.2f), 90f, 1f, mVelvet2);
            CoffeeTable(new Vector3(-9.6f, 0f, 4.2f), 90f);
            Prop("Pot plant", new Vector3(-13.3f, 0f, 0.7f), 0f, p => Plant(p, Vector3.zero, 2.4f));
            Prop("Pot plant", new Vector3(-13.3f, 0f, 7.6f), 0f, p => Plant(p, Vector3.zero, 2f));
            Prop("Pot plant", new Vector3(13.3f, 0f, 15.2f), 0f, p => Plant(p, Vector3.zero, 2.2f));
            Framed("Painting", new Vector3(-13.98f, 2.2f, 4.2f), -90f, "painting_1", 1.54f, 1.12f, Gold);
            Framed("Poster", new Vector3(-4.4f, 1.9f, 0.02f), 180f, "poster_pool", 1f, 1.4f, mBrass);
            Framed("Room service", new Vector3(3.2f, 1.7f, 0.02f), 180f, "room_service", 0.6f, 0.84f, mBrass);
            MonsterCrate("Lost trunk", new Vector3(-14f, 0f, 13.7f), -90f, 0.8f, "crate_t"); // StationLitter.cs
            WetSign(new Vector3(2.9f, 0f, 5.8f), 24f);

            RoomLight(0f, 5.2f, 9f, 2f, 15f, C(255, 214, 160));
            foreach (int k in Both)
            {
                foreach (float z in new[] { 4f, 12.6f }) CeilingLamp(k * 8.8f, h, z, 2.8f, true);
                RoomLight(k * 9.4f, 4.4f, 3.6f, 1.3f, 11f, C(255, 222, 182));
                RoomLight(k * 9.6f, 6.4f, 13f, 1.3f, 11f, C(255, 222, 182));
                RoomLight(k * 4.4f, 3f, 16.6f, 0.8f, 6f, C(255, 210, 160));
            }
            Emergency(new Vector3(-7f, 3.6f, 0.02f), 180f, 1.1f, 12f);
            Emergency(new Vector3(9.4f, 3.6f, 0.02f), 180f, 1.1f, 12f);
            Emergency(new Vector3(13.98f, 3.3f, 14.6f), 90f, 1f, 11f);
            Emergency(new Vector3(-13.98f, 3.3f, 11.6f), -90f, 1f, 11f);
            Motes(new Vector3(0f, 4f, 9f), new Vector3(27f, 7.4f, 17f));
        }

        // ---------------- The ballroom ----------------

        /// <summary>A dinner table and the chairs that are still standing round it.</summary>
        static void DinnerFor(float x, float z, int chairs, int seed)
        {
            RoundTable(new Vector3(x, 0f, z), seed * 40f, seed);
            for (int i = 0; i < chairs; i++)
            {
                float a = seed * 50f + i * 360f / chairs + (i * 7 + seed) % 3 * 6f;
                var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                GiltChair(new Vector3(x, 0f, z) + d * 1.12f, a + (i + seed) % 3 * 9f - 9f, (i + seed) % 2 == 0 ? mVelvet : mVelvet2);
            }
        }

        static void Ballroom(out DirtMaskSurface ball)
        {
            const float h = 6f;
            roomTop = h;
            TallRoom("Ballroom", -9f, 18.3f, 14f, 34.3f, h, "room_ballroom", "upper_hotel", "floor_ballroom",
                new[] { Hole.Door('S', 0f, 3f, 3f), Hole.Door('E', 20.3f), Hole.Window('N', -2.6f, 5.6f, 0.9f, 3.6f), Hole.Window('N', 7f, 5.6f, 0.9f, 3.6f) });
            Doorway(new Vector3(14.15f, 0f, 20.3f), false, 2f, 2.5f, "pool", "ballroom");

            ball = GlitterBall(new Vector3(3.6f, 4.3f, 26f), 0.72f, h - 4.3f);
            Stage(new Vector3(-9f, 0f, 26.3f), -90f, 8f, 4f, 3.1f);
            Piano(new Vector3(-6.7f, 0.51f, 27.7f), 24f);
            Microphone(new Vector3(-5.6f, 0.51f, 25f));
            DinnerFor(-4.4f, 20.6f, 3, 0);
            DinnerFor(4.4f, 20.7f, 4, 1);
            DinnerFor(9.4f, 22.6f, 3, 2);
            DinnerFor(8.8f, 30.9f, 4, 3);
            DinnerFor(2f, 31.6f, 3, 4);
            DinnerFor(-3.4f, 31.9f, 3, 5);
            foreach (float x in new[] { -2.6f, 7f }) Curtains(new Vector3(x, 0f, 34.3f), 0f, 5.6f, 3.72f, mVelvet);
            foreach (float x in new[] { -2.5f, 2.5f }) Column(new Vector3(x, 0f, 18.9f), h);
            foreach (float x in new[] { 2.2f, 13.4f }) Column(new Vector3(x, 0f, 33.7f), h);

            // The bar, with a barman's worth of room behind it
            Counter("Ballroom bar", new Vector3(12.5f, 0f, 28f), 90f, 4.6f, mPlumPaint, p =>
            {
                Material[] drink = { mBottle, mRedPaint, mYellow, mTeal, mPink };
                for (int i = 0; i < 6; i++) Shape(MeshKit.SmoothLathe("BarBottle", V(0, 0), V(0.045f, 0.003f), V(0.05f, 0.03f), V(0.048f, 0.17f), V(0.018f, 0.24f), V(0.016f, 0.32f), V(0, 0.325f)), "Bottle", p, new Vector3(-1.9f + i * 0.14f, 0.975f, -0.22f + i % 2 * 0.09f), drink[i % 5]);
                Shape(MeshKit.SmoothLathe("PunchBowl", V(0.1f, 0), V(0.06f, 0.05f), V(0.2f, 0.11f), V(0.27f, 0.22f), V(0.25f, 0.22f), V(0.17f, 0.13f), V(0, 0.12f)), "PunchBowl", p, new Vector3(0f, 0.975f, -0.38f), mChrome);
                Shape(MeshKit.Disc(0.235f), "Punch", p, new Vector3(0f, 1.165f, -0.38f), mPink);
                Duck(p, new Vector3(0.03f, 1.15f, -0.36f), 0.17f, 140f);
                for (int i = 0; i < 5; i++) Shape(MeshKit.SmoothLathe("Goblet", V(0.035f, 0), V(0.034f, 0.006f), V(0.006f, 0.02f), V(0.006f, 0.07f), V(0.036f, 0.11f), V(0.033f, 0.16f), V(0.028f, 0.16f), V(0, 0.09f)), "Goblet", p, new Vector3(0.7f + i * 0.13f, 0.975f, -0.42f + i % 2 * 0.12f), mBrass);
                Box("Till", p, new Vector3(1.9f, 1.09f, -0.32f), new Vector3(0.42f, 0.24f, 0.38f), mBrass, 0.05f);
            });
            Shelves("Bar shelves", new Vector3(14f, 0f, 28f), 90f, 3.2f, 88);
            roomTop = h;
            for (int i = 0; i < 4; i++) Stool(new Vector3(11.1f, 0f, 26.3f + i * 1.15f), i % 2 == 0 ? mVelvet : mVelvet2);
            Balloons(new Vector3(-8.2f, 0f, 19.2f), 2.6f);
            Balloons(new Vector3(13.2f, 0f, 23.6f), 2.8f);
            Framed("Painting", new Vector3(13.98f, 2f, 25.3f), 90f, "painting_2", 1.54f, 1.12f, Gold);
            Extinguisher(new Vector3(13.98f, 0.8f, 18.7f), 90f);

            foreach (float x in new[] { -4f, 3f, 10f }) foreach (float z in new[] { 21.6f, 31f }) CeilingLamp(x, h, z, 2.4f, true);
            RoomLight(-5.8f, 4f, 26.3f, 1.4f, 9f, C(255, 120, 190));
            RoomLight(3.6f, 3.4f, 26f, 1.3f, 12f, C(255, 206, 150));
            RoomLight(10.4f, 3.6f, 28.4f, 1.1f, 9f, C(140, 214, 255));
            RoomLight(4f, 4f, 21f, 1.1f, 10f, C(255, 214, 170));
            RoomLight(2f, 4f, 31.6f, 1.1f, 10f, C(255, 214, 170));
            Emergency(new Vector3(-6f, 3.6f, 18.32f), 180f, 1f, 11f);
            Emergency(new Vector3(7f, 3.6f, 18.32f), 180f, 1f, 11f);
            Emergency(new Vector3(13.98f, 3.4f, 31.4f), 90f, 1f, 11f);
            Motes(new Vector3(2.5f, 3f, 26.3f), new Vector3(22f, 5f, 15f));
        }

        // ---------------- The pool ----------------

        static void PoolRoom()
        {
            const float h = 7f;
            roomTop = h;
            TallRoom("Floating Pool", 14.3f, 6.3f, 32.3f, 22.3f, h, "room_pool", "upper_hotel", "floor_pool",
                new[] { Hole.Door('W', 13f), Hole.Door('W', 20.3f), Hole.Window('N', 23.3f, 10f, 1.2f, 3.6f), Hole.Window('E', 9.4f, 4.4f, 1.2f, 3.6f), Hole.Window('E', 19.2f, 4.4f, 1.2f, 3.6f) },
                Hole.Window('E', 14.3f, 9f, 0.5f, 2.4f));
            FloatingPool(new Vector3(23.3f, 0f, 14.3f), 2.7f, 3.7f);
            DivingTower(new Vector3(32f, 0f, 14.3f), 90f);
            LifeguardChair(new Vector3(16.4f, 0f, 17.4f), -70f);
            Material[] cloth = { mTeal, mOrange, mPink, mYellow };
            for (int i = 0; i < 4; i++) Lounger(new Vector3(17.6f + i * 2.5f, 0f, 7.6f), 180f + (i * 7 % 3 - 1) * 5f, cloth[i]);
            Parasol(new Vector3(18.85f, 0f, 7.3f), mOrange);
            Parasol(new Vector3(23.85f, 0f, 7.3f), mTeal);
            RubberRing(new Vector3(19.6f, 0f, 20.4f), 40f, mPink);
            RubberRing(new Vector3(28.6f, 0f, 20.2f), -30f, mOrange);
            RubberRing(new Vector3(29.2f, 0f, 11.2f), 110f, mYellow);
            BeachBall(new Vector3(17.6f, 0f, 14.6f));
            BeachBall(new Vector3(26.4f, 0f, 20.9f));
            Counter("Towel desk", new Vector3(30.4f, 0f, 22.3f), 0f, 2.6f, mTeal, p =>
            {
                Material[] towel = { mAqua, mSheet, mPink };
                for (int i = 0; i < 3; i++) for (int j = 0; j < 5 - i; j++) Box("Towel", p, new Vector3(-0.85f + i * 0.62f, 1.005f + j * 0.062f, -0.36f), new Vector3(0.5f, 0.058f, 0.4f), towel[(i + j) % 3], 0.024f, new Vector3(0f, (j * 5 + i * 3) % 7 - 3f, 0f));
                Duck(p, new Vector3(0.95f, 0.975f, -0.36f), 0.36f, 160f);
            });
            Framed("Pool rules", new Vector3(14.32f, 2f, 16.6f), -90f, "pool_rules", 1.76f, 1.21f, mBrass);
            Framed("Poster", new Vector3(14.32f, 1.9f, 9.6f), -90f, "poster_pool", 1f, 1.4f, mBrass);
            WetSign(new Vector3(18f, 0f, 11.6f), 60f);
            WetSign(new Vector3(28.4f, 0f, 17.6f), -40f);
            MopBucket(new Vector3(15f, 0f, 21.7f), 20f);
            Prop("Pot plant", new Vector3(16.6f, 0f, 21.6f), 0f, p => Plant(p, Vector3.zero, 2.2f));
            Prop("Pot plant", new Vector3(28.4f, 0f, 7f), 0f, p => Plant(p, Vector3.zero, 2.4f));
            WallPipes(new Vector3(23.3f, 5.9f, 6.32f), 180f, 17.4f, mTeal, mBrass);
            foreach (float x in new[] { 17.4f, 29.2f }) foreach (float z in new[] { 10f, 18.6f }) CeilingLamp(x, h, z, 2.8f, false);
            RoomLight(23.3f, 3.6f, 14.3f, 1.8f, 13f, C(130, 220, 255));
            foreach (float x in new[] { 17.6f, 29f }) foreach (float z in new[] { 9f, 19.6f }) RoomLight(x, 4.6f, z, 0.95f, 9.5f, C(214, 238, 255));
            Emergency(new Vector3(14.32f, 3.5f, 11.2f), -90f, 1f, 11f);
            Emergency(new Vector3(20f, 3.6f, 6.32f), 180f, 1f, 11f);
            Emergency(new Vector3(30.6f, 3.6f, 22.28f), 0f, 1f, 11f);
            Motes(new Vector3(23.3f, 3.5f, 14.3f), new Vector3(17f, 6f, 15f));
        }

        // ---------------- Office and shop ----------------

        static void FrontOffice()
        {
            roomTop = 3.2f;
            Room("Front Office", 14.3f, 0f, 21.3f, 6f, 3.2f, "room_office", "floor_office", Hole.Door('W', 3f), Hole.Window('E', 3f, 2.6f, 1.2f, 2.6f));
            Terminal(new Vector3(17.4f, 0f, 6f), 0f);
            Desk(new Vector3(18.9f, 0f, 0f), 180f);
            Chair(new Vector3(18.8f, 0f, 1.5f), 185f, mVelvet);
            Cabinet(new Vector3(20.35f, 0f, 6f), 0f, mPlumPaint, "plant");
            Cabinet(new Vector3(20.9f, 0f, 6f), 0f, mPlumPaint);
            Framed("Cleaning rota", new Vector3(14.32f, 1.7f, 1f), -90f, "rota", 0.8f, 1.07f, mWood);
            Suitcase(new Vector3(20.8f, 0f, 0.7f), 220f, 3);
            Bin(new Vector3(17f, 0f, 0.5f));
            CeilingLamp(17.8f, 3.2f, 3f, 2.4f, false);
            RoomLight(17.8f, 2.7f, 3f, 1.2f, 8f);
            Emergency(new Vector3(21.28f, 2.8f, 5.2f), 90f, 0.8f, 8f);
        }

        static void GiftShop()
        {
            roomTop = 3.4f;
            Room("Gift Shop", 10.3f, -8.3f, 18.3f, -0.3f, 3.4f, "room_gift", "floor_carpet", Hole.Door('W', -4.65f), Hole.Window('E', -4.9f, 4.4f, 1.1f, 2.8f));
            ToyShelf(new Vector3(12.4f, 0f, -0.3f), 0f, 3f);
            ToyShelf(new Vector3(15.7f, 0f, -0.3f), 0f, 3f);
            Counter("Gift shop counter", new Vector3(14.4f, 0f, -8.3f), 180f, 3.6f, mPink, p =>
            {
                Box("Till", p, new Vector3(-1.4f, 1.1f, -0.36f), new Vector3(0.46f, 0.26f, 0.42f), mTeal, 0.04f);
                Box("TillTop", p, new Vector3(-1.4f, 1.3f, -0.26f), new Vector3(0.36f, 0.16f, 0.1f), mChar, 0.02f);
                for (int i = 0; i < 4; i++) SnowGlobe(p, new Vector3(0.35f + i * 0.3f, 0.975f, -0.3f - i % 2 * 0.14f), i % 2 == 0 ? mPlumPaint : mOrange);
            });
            Prop("Souvenir table", new Vector3(14.4f, 0f, -4.7f), 20f, p =>
            {
                Shape(MeshKit.Lathe("SouvenirTable", V(0.75f, 0), V(0.78f, 0.05f), V(0.7f, 0.1f), V(0.7f, 0.62f), V(0.86f, 0.68f), V(0.86f, 0.74f), V(0, 0.74f)), "Table", p, Vector3.zero, mPlumPaint);
                Shape(MeshKit.Lathe("SouvenirTier", V(0.42f, 0), V(0.42f, 0.26f), V(0, 0.26f)), "Tier", p, new Vector3(0f, 0.74f, 0f), mBrass);
                for (int i = 0; i < 9; i++) SnowGlobe(p, Quaternion.Euler(0f, i * 40f, 0f) * new Vector3(0f, 0.74f, 0.62f), i % 3 == 0 ? mTeal : i % 3 == 1 ? mPlumPaint : mOrange);
                for (int i = 0; i < 5; i++) Mug(p, Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 1f, 0.26f), i % 2 == 0 ? mPink : mTeal, i * 60f);
                Teddy(p, new Vector3(0f, 1f, 0f), 160f, 0.9f, mWood, mPaper);
                Solid("TableSolid", p, new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.8f, 1.4f));
            });
            PostcardRack(new Vector3(11.3f, 0f, -7.1f), 25f);
            PostcardRack(new Vector3(17.2f, 0f, -2.9f), 0f);
            Balloons(new Vector3(11f, 0f, -2.4f), 2.5f);
            Framed("Poster", new Vector3(16.9f, 1.9f, -8.28f), 180f, "poster_gravity", 0.9f, 1.26f, mBrass);
            CeilingLamp(14.3f, 3.4f, -6.2f, 3f, true);
            CeilingLamp(14.3f, 3.4f, -2.8f, 3f, true);
            RoomLight(14.3f, 2.8f, -4.4f, 1.4f, 9f);
            Emergency(new Vector3(10.32f, 2.95f, -1.6f), -90f, 0.9f, 9f);
        }

        // ---------------- Guest rooms ----------------

        static void GuestCorridor()
        {
            const float x0 = -34.3f, x1 = -14.3f, z0 = 8f, z1 = 11.4f, h = 3.2f;
            roomTop = h;
            Room("Guest Corridor", x0, z0, x1, z1, h, "room_rooms", "floor_carpet",
                Hole.Door('E', 9.7f), Hole.Door('S', -20f), Hole.Door('S', -27f), Hole.Door('N', -20f), Hole.Door('N', -28f), Hole.Window('W', 9.7f, 1.8f, 1.1f, 2.5f));
            Doorway(new Vector3(-20f, 0f, 7.85f), true, 2f, 2.5f, "rooms", "room101");
            Doorway(new Vector3(-27f, 0f, 7.85f), true, 2f, 2.5f, "rooms", "suite");
            Doorway(new Vector3(-20f, 0f, 11.55f), true, 2f, 2.5f, "laundry", "rooms");
            Doorway(new Vector3(-28f, 0f, 11.55f), true, 2f, 2.5f, "boiler", "rooms");
            GuestDoor(new Vector3(-16.5f, 0f, z1), 0f, "102", "do_not_disturb");
            GuestDoor(new Vector3(-24f, 0f, z1), 0f, "104", null, mVelvet2);
            GuestDoor(new Vector3(-32.4f, 0f, z1), 0f, "106");
            GuestDoor(new Vector3(-15.9f, 0f, z0), 180f, "103", null, mVelvet2);
            GuestDoor(new Vector3(-31.4f, 0f, z0), 180f, "105", "do_not_disturb");
            Vending(new Vector3(-22.3f, 0f, z1), 0f, "vending", "Snack machine");
            foreach (float x in new[] { -18.1f, -25.8f }) WallLamp(new Vector3(x, 2.05f, z1 - 0.02f), 0f);
            foreach (float x in new[] { -22.2f, -29.8f }) WallLamp(new Vector3(x, 2.05f, z0 + 0.02f), 180f);
            Loose(Prop("Room service trolley", new Vector3(-30.2f, 0f, 9f), 12f, p =>
            {
                foreach (int a in Both) foreach (int b in Both)
                {
                    Rod("Post", p, new Vector3(a * 0.4f, 0.1f, b * 0.24f), new Vector3(a * 0.4f, 0.92f, b * 0.24f), 0.018f, mBrass);
                    Part(PrimitiveType.Sphere, "Wheel", p, new Vector3(a * 0.4f, 0.05f, b * 0.24f), Vector3.one * 0.1f, mRubber);
                }
                foreach (float y in new[] { 0.3f, 0.86f }) Box("Shelf", p, new Vector3(0f, y, 0f), new Vector3(0.9f, 0.04f, 0.56f), mWood, 0.015f);
                Rod("Handle", p, new Vector3(0.46f, 0.92f, -0.24f), new Vector3(0.46f, 0.92f, 0.24f), 0.02f, mBrass);
                Box("Cloth", p, new Vector3(-0.04f, 0.885f, 0f), new Vector3(0.7f, 0.014f, 0.6f), mSheet, 0.005f);
                Shape(MeshKit.SmoothLathe("Cloche", V(0.19f, 0), V(0.18f, 0.08f), V(0.1f, 0.15f), V(0.02f, 0.165f), V(0.03f, 0.19f), V(0, 0.2f)), "Cloche", p, new Vector3(-0.18f, 0.9f, 0f), mChrome);
                Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, new Vector3(0.2f, 0.895f, 0.08f), mPaper);
                Duck(p, new Vector3(0.2f, 0.9f, 0.08f), 0.16f, 40f);
                for (int i = 0; i < 4; i++) Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, new Vector3(-0.1f, 0.325f + i * 0.02f, 0f), mPaper);
                Solid("TrolleySolid", p, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.56f));
            }));
            Suitcase(new Vector3(-24.9f, 0f, 8.5f), 190f, 2);
            foreach (float x in new[] { -17f, -22f, -27f, -32f })
            {
                CeilingLamp(x, h, 9.7f, 1.8f, true);
                if (x != -22f) RoomLight(x - 1.4f, 2.7f, 9.7f, 1f, 7.5f, C(255, 214, 160));
            }
            Emergency(new Vector3(x1 - 0.02f, 2.95f, 8.3f), 90f, 0.9f, 9f);
            Emergency(new Vector3(-29.8f, 2.85f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        static void RoomOhOne()
        {
            const float x0 = -22.9f, x1 = -14.3f, z0 = 1f, z1 = 7.7f, h = 3.2f;
            roomTop = h;
            Room("Room 101", x0, z0, x1, z1, h, "room_guest", "floor_guest", Hole.Door('N', -20f), Hole.Window('S', -18.2f, 3f, 1f, 2.5f));
            HotelBed(new Vector3(x0, 0f, 3.7f), -90f, 1.7f, mTeal, pillows: false);
            Nightstand(new Vector3(x0, 0f, 2.2f), -90f, mOrange);
            Nightstand(new Vector3(x0, 0f, 5.2f), -90f, mOrange);
            Rug(new Vector3(-18.4f, 0f, 4.4f), 1.6f, mOrange, mYellow, mTeal);
            Television(new Vector3(x1, 0f, 4.4f), 90f, mOrange);
            GuestWardrobe(new Vector3(-16.5f, 0f, z1), 0f, mTeal);
            Sofa(new Vector3(-15.4f, 0f, 1.9f), 150f, 1f, mVelvet2);
            Curtains(new Vector3(-18.2f, 0f, z0), 180f, 3f, 2.6f, mOrange);
            Framed("Painting", new Vector3(x0 + 0.02f, 2.1f, 3.7f), -90f, "painting_0", 1.1f, 0.8f, Gold);
            Sink(new Vector3(-22f, 0f, z1), 0f, true);
            Suitcase(new Vector3(-20.6f, 0f, 1.6f), 160f, 5);
            CeilingLamp(-18.4f, h, 4.4f, 2f, true);
            RoomLight(-18.4f, 2.7f, 4.4f, 1.3f, 8f, C(255, 220, 176));
            Emergency(new Vector3(x1 - 0.02f, 2.8f, 6.6f), 90f, 0.8f, 8f);
        }

        /// <summary>A loop of neon in the shape of a heart, facing -Z.</summary>
        static Mesh NeonHeart(float s, float r)
        {
            var line = new List<Vector3>();
            for (int i = 0; i <= 32; i++)
            {
                float a = i * Mathf.PI / 16f, k = Mathf.Sin(a);
                line.Add(new Vector3(16f * k * k * k, 13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a), 0f) * (s / 32f));
            }
            return MeshKit.Tube($"NeonHeart{s:0.00}", r, line.ToArray());
        }

        static void HoneymoonSuite()
        {
            const float x0 = -34.3f, x1 = -23.2f, z0 = 0f, z1 = 7.7f, h = 3.4f;
            roomTop = h;
            Room("Honeymoon Suite", x0, z0, x1, z1, h, "room_suite", "floor_suite", Hole.Door('N', -27f), Hole.Window('W', 4.6f, 3.2f, 1f, 2.7f));
            HeartBed(new Vector3(-30.6f, 0f, z0), 180f);
            Box("HeartBoard", dressing, new Vector3(-30.6f, 2.5f, z0 + 0.03f), new Vector3(2.5f, 1.2f, 0.05f), mChar, 0.02f);
            foreach (var (x, s, y) in new[] { (-30.92f, 0.9f, 2.56f), (-30.28f, 0.7f, 2.44f) }) Neon(NeonHeart(s, 0.022f), dressing, new Vector3(x, y, z0 + 0.09f), mNeonPink, new Vector3(0f, 180f, 0f));
            Nightstand(new Vector3(-32.7f, 0f, z0), 180f, mPink);
            Nightstand(new Vector3(-28.5f, 0f, z0), 180f, mPink);
            Bathtub(new Vector3(-25.2f, 0f, 1.2f), 0f);
            Rug(new Vector3(-28.4f, 0f, 5.1f), 1.5f, mPink, mVelvet, mPink);
            Sofa(new Vector3(-23.7f, 0f, 5.2f), 90f, 1.9f, mVelvet);
            GuestWardrobe(new Vector3(-31f, 0f, z1), 0f, mPink);
            Curtains(new Vector3(x0, 0f, 4.6f), -90f, 3.2f, 2.8f, mPink);
            Balloons(new Vector3(-33.6f, 0f, 1.2f), 2.5f);
            Framed("Painting", new Vector3(x1 - 0.02f, 2.1f, 5.2f), 90f, "painting_2", 1.1f, 0.8f, Gold);
            CeilingLamp(-28.4f, h, 4.4f, 2.4f, true);
            RoomLight(-28.8f, 2.8f, 4.2f, 1.3f, 9f, C(255, 190, 196));
            RoomLight(-25f, 2.6f, 2.2f, 0.8f, 6f, C(255, 214, 200));
            Emergency(new Vector3(-24.6f, 2.95f, z1 - 0.02f), 0f, 0.9f, 9f);
        }

        // ---------------- Below stairs ----------------

        static void LaundryRoom()
        {
            const float x0 = -23f, x1 = -14.3f, z0 = 11.7f, z1 = 19.7f, h = 3.4f;
            roomTop = h;
            Room("Laundry", x0, z0, x1, z1, h, "room_wash", "floor_wash", Hole.Door('S', -20f), Hole.Door('W', 16f), Hole.Window('N', -18.4f, 4f, 1.3f, 2.6f));
            Doorway(new Vector3(-23.15f, 0f, 16f), false, 2f, 2.5f, "laundry", "boiler");
            for (int i = 0; i < 7; i++) WashingMachine(new Vector3(x1, 0f, 12.75f + i * 0.9f), 90f, open: i == 3);
            WashingLine(new Vector3(-18.6f, 2.35f, 17.4f), 0f, 4.4f, h - 2.35f);
            WashingLine(new Vector3(-18.6f, 2.35f, 15.7f), 0f, 4.4f, h - 2.35f);
            LaundryBasket(new Vector3(-16.4f, 0f, 14.2f), 100f, 0);
            LaundryBasket(new Vector3(-16.2f, 0f, 18.9f), 40f, 1);
            LaundryBasket(new Vector3(-20.2f, 0f, 18.8f), 10f, 2);
            IroningBoard(new Vector3(-21.7f, 0f, 18.1f), 60f);
            OrderChart(new Vector3(x0 + 0.02f, 1.75f, 13.4f), -90f);
            SoapShelves(new Vector3(-16.9f, 0f, z0), 180f);
            Drum(new Vector3(-22.5f, 0f, 14.55f), mYellow, "drum_soap", new Vector3(1f, 0f, 0f));
            WetSign(new Vector3(-20.8f, 0f, 14.4f), 40f);
            WallPipes(new Vector3(x1 - 0.02f, 3f, 15.7f), 90f, 7.6f, mTeal, mBrass);
            foreach (float z in new[] { 13.6f, 17.8f }) CeilingLamp(-18.6f, h, z, 2.8f, true);
            RoomLight(-18.8f, 2.8f, 13.8f, 1.1f, 7.5f, C(226, 240, 255));
            RoomLight(-18.8f, 2.8f, 18.4f, 1.1f, 7.5f, C(226, 240, 255));
            Emergency(new Vector3(x0 + 0.02f, 2.95f, 18.4f), -90f, 0.9f, 9f);
        }

        static void BoilerRoom()
        {
            const float x0 = -34.3f, x1 = -23.3f, z0 = 11.7f, z1 = 21.7f, h = 5f;
            roomTop = h;
            Room("Boiler Room", x0, z0, x1, z1, h, "room_machine", "floor_deck", Hole.Door('S', -28f), Hole.Door('E', 16f));
            Generator(new Vector3(-30.7f, 0f, z1 - 0.1f), 0f);
            PowerPanel(new Vector3(x0 + 0.02f, 0f, 16.4f), -90f);
            BigBoiler(new Vector3(x1, 0f, 19.4f), 90f, h);
            Shelves("Spare parts", new Vector3(-31.6f, 0f, z0), 180f, 2.2f, 91);
            Crate("Crate_L", "Parts crate", new Vector3(-24.4f, 0f, 12.7f), new Vector3(1.4f, 1f, 1.3f), "crate_b", 6f);
            Drum(new Vector3(-33.7f, 0f, 12.4f), mOrange, "drum_lemon", new Vector3(1f, 0f, 1f));
            Drum(new Vector3(-33.7f, 0f, 13.25f), mTeal, "drum_goo", new Vector3(1f, 0f, 0.2f));
            Framed("Days in a row", new Vector3(-26f, 2.5f, z0 + 0.02f), 180f, "days_since", 1.4f, 0.9f, mBrass);
            Extinguisher(new Vector3(-23.32f, 0.8f, 14.3f), 90f);
            WallPipes(new Vector3(x0 + 0.02f, 4.4f, 16.7f), -90f, 9.6f, mRedPaint, mBrass);
            WallPipes(new Vector3(-28.8f, 4.4f, z0 + 0.02f), 180f, 10.6f, mTeal, mBrass);
            CeilingLamp(-31f, h, 16.7f, 2.8f, false);
            CeilingLamp(-26.4f, h, 15.4f, 2.8f, false);
            RoomLight(-31f, 3.8f, 16.6f, 1.4f, 9.5f);
            RoomLight(-26.4f, 3.8f, 16f, 1.3f, 9.5f, C(255, 206, 160));
            Emergency(new Vector3(x0 + 0.02f, 3.4f, 19.6f), -90f, 1f, 10f);
            Emergency(new Vector3(x1 - 0.02f, 3.5f, 14.2f), 90f, 0.9f, 9f);
        }

        static void HotelCloset()
        {
            roomTop = 3f;
            Room("Janitor's Closet", -13.3f, -4.2f, -10.3f, -0.3f, 3f, "room_machine", "floor_deck", Hole.Door('E', -2.2f));
            Doorway(new Vector3(-10.15f, 0f, -2.2f), false, 2f, 2.5f, null, "closet", powered: true, window: true);
            GearRack(new Vector3(-13.3f, 0f, -2.2f), -90f);
            GearOnRack(0, new Vector3(-13.08f, 1.6f, -2.2f), -90f, p => OnHooks(p, TwinNozzle, 3.4f, 0.12f));
            GearOnRack(1, new Vector3(-13.06f, 0.92f, -2.65f), -90f, p => { p = Pivot("Turn", p, Vector3.zero); p.localRotation = Quaternion.Euler(0f, 90f, 0f); Underglow(p, 0.13f); });
            SoapShelves(new Vector3(-11.9f, 0f, -0.3f), 0f);
            MopRack(new Vector3(-11.8f, 0f, -4.2f), 180f);
            Drum(new Vector3(-12.9f, 0f, -0.75f), mPlumPaint, "drum_soap", new Vector3(1f, 0f, -0.6f));
            CeilingLamp(-11.8f, 3f, -2.2f, 1.8f, false);
            RoomLight(-11.8f, 2.5f, -2.2f, 1.2f, 7f);
            Emergency(new Vector3(-13.28f, 2.55f, -3.6f), -90f, 0.7f, 6f);
        }

        // ---------------- Twelve secrets ----------------

        /// <summary>A pair of rubber flippers, side by side, toes towards -Z.</summary>
        static void Flippers(Transform p)
        {
            foreach (int k in Both)
            {
                var f = Pivot("Flipper", p, new Vector3(k * 0.13f, 0.02f, 0f));
                f.localRotation = Quaternion.Euler(0f, k * -7f, 0f);
                Shape(MeshKit.Loft("FlipperBlade", 4f, new MeshKit.Section(-0.34f, 0.115f, 0.006f, 0.004f), new MeshKit.Section(-0.2f, 0.1f, 0.01f, 0.004f), new MeshKit.Section(-0.02f, 0.06f, 0.018f, 0.006f), new MeshKit.Section(0f, 0.05f, 0.018f, 0.006f)), "Blade", f, Vector3.zero, mOrange);
                foreach (int j in Both) Rod("Rib", f, new Vector3(j * 0.035f, 0.016f, 0f), new Vector3(j * 0.085f, 0.008f, -0.33f), 0.008f, mYellow);
                Shape(MeshKit.SmoothLathe("FlipperFoot", V(0.05f, 0f), V(0.062f, 0.06f), V(0.058f, 0.14f), V(0.048f, 0.17f), V(0.044f, 0.17f), V(0, 0.06f)), "Foot", f, new Vector3(0f, 0.045f, -0.03f), mChar, new Vector3(80f, 0f, 0f));
                Shape(MeshKit.Tube("FlipperStrap", 0.009f, new Vector3(-0.05f, 0.04f, 0.11f), new Vector3(-0.04f, 0.07f, 0.18f), new Vector3(0.04f, 0.07f, 0.18f), new Vector3(0.05f, 0.04f, 0.11f)), "Strap", f, Vector3.zero, mRedPaint);
            }
        }

        /// <summary>Three fizzy balls in a dish.</summary>
        static void BathBombs(Transform p)
        {
            Shape(MeshKit.SmoothLathe("BombDish", V(0.08f, 0), V(0.13f, 0.02f), V(0.17f, 0.07f), V(0.155f, 0.07f), V(0.1f, 0.03f), V(0, 0.025f)), "Dish", p, Vector3.zero, mBrass);
            Material[] m = { mPink, mAqua, mYellow };
            for (int i = 0; i < 3; i++)
            {
                var c = Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0.095f, 0.072f);
                Part(PrimitiveType.Sphere, "Bomb", p, c, Vector3.one * 0.13f, m[i]);
                Shape(MeshKit.Torus(0.0655f, 0.005f), "Seam", p, c, m[(i + 1) % 3], new Vector3(i * 40f, 0f, 20f));
                Rod("Fuse", p, c + new Vector3(0f, 0.06f, 0f), c + new Vector3(0.012f, 0.1f, 0.01f), 0.006f, mPaper);
            }
        }

        static void HotelSecrets(DirtMaskSurface ball)
        {
            room = "Shuttle Bay";
            SecretPickup(0, new Vector3(-9.87f, 3.965f, -8.2f), 80f, "Pick up the room key", p => HotelKey(p, mBrass, mKeyTag, 1.5f), 0.05f);

            room = "Grand Lobby";
            var ring = Secret(1);
            var bell = Pivot("Bell", ring.transform, new Vector3(12.1f, 1.11f, 7.15f));
            Shape(MeshKit.Lathe("BellFoot", V(0.085f, 0), V(0.085f, 0.015f), V(0.07f, 0.02f)), "Foot", bell, Vector3.zero, mChar);
            Shape(MeshKit.SmoothLathe("BellDome", V(0.078f, 0.02f), V(0.076f, 0.04f), V(0.055f, 0.075f), V(0.02f, 0.09f), V(0, 0.092f)), "Dome", bell, Vector3.zero, Gold);
            Rod("Push", bell, new Vector3(0f, 0.09f, 0f), new Vector3(0f, 0.112f, 0f), 0.012f, mRedPaint);
            Merge(bell);
            ring.bell = bell;
            for (int i = 0; i < 3; i++) SecretUse(ring, i, new Vector3(12.1f, 1.2f, 7.15f), i == 0 ? "Ring the bell" : i == 1 ? "Ring the bell again" : "Ring the bell and wait politely");
            ring.inOrder = true;

            SecretWash(2, ball, true);
            SecretPickup(3, new Vector3(31.45f, 4.3f, 14.3f), 90f, "Put on the flippers", Flippers, 0.12f);

            // Three pictures that hang crooked
            room = "Guest Corridor";
            var art = Secret(4);
            int n = 0;
            foreach (var (x, z, yaw, tilt) in new[] { (-17.75f, 8f, 180f, 15f), (-23.8f, 8f, 180f, -19f), (-30.4f, 11.4f, 0f, 12f) })
            {
                var frame = Pivot("Crooked picture", art.transform, new Vector3(x, 1.75f, z));
                frame.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, tilt);
                Box("Frame", frame, new Vector3(0f, 0f, -0.025f), new Vector3(1.0f, 0.76f, 0.04f), Gold, 0.012f);
                Card("Print", frame, new Vector3(0f, 0f, -0.047f), V(0.88f, 0.64f), Picture("painting_" + n, 0.5f), Vector3.zero);
                Merge(frame);
                ArrayUtility.Add(ref art.moves, new SecretSpot.Move { what = frame, turn = new Vector3(0f, 0f, -tilt) });
                SecretUse(art, n++, new Vector3(x, 1.75f, z + (yaw == 0f ? -0.1f : 0.1f)), "Straighten the picture");
            }

            // Under the pillow, which moves over
            room = "Room 101";
            var sleep = SecretPickup(5, new Vector3(-22.42f, 0.585f, 3.62f), 100f, "Look under the pillow", p => HotelKey(p, Gold, mKeyTag, 1.2f), 0.14f);
            var pillow = Pivot("Pillow", sleep.transform, new Vector3(-22.56f, 0.65f, 3.7f));
            pillow.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Pillow(pillow, Vector3.zero, 4f, mSheet);
            sleep.moves = new[] { new SecretSpot.Move { what = pillow, slide = new Vector3(0f, 0.02f, 0.42f), turn = new Vector3(0f, 24f, 0f) } };

            SecretPickup(6, new Vector3(-26.55f, 0f, 1.5f), 0f, "Take the bath bombs", BathBombs, 0.15f);

            // One washing machine still has something in it
            room = "Laundry";
            var wash = Secret(7);
            const float wz = 12.75f + 3 * 0.9f;
            var door = Pivot("Washer door", wash.transform, new Vector3(-14.98f, 0.4f, wz + 0.22f));
            door.localRotation = Quaternion.Euler(0f, 90f, 0f);
            WasherDoor(door, new Vector3(0.22f, 0f, 0f));
            Merge(door);
            wash.moves = new[] { new SecretSpot.Move { what = door, turn = new Vector3(0f, 118f, 0f) } };
            var sock = Pivot("Prize", wash.transform, new Vector3(-15.0f, 0.36f, wz));
            sock.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Shape(MeshKit.Tube("Sock", 0.034f, new Vector3(-0.02f, 0.13f, 0.02f), new Vector3(-0.02f, 0.03f, 0f), new Vector3(0f, -0.03f, -0.012f), new Vector3(0.09f, -0.05f, -0.015f)), "Sock", sock, Vector3.zero, mOrange);
            foreach (var (at, m) in new[] { (new Vector3(-0.02f, 0.115f, 0.018f), mPaper), (new Vector3(-0.02f, 0.075f, 0.01f), mTeal), (new Vector3(-0.02f, 0.04f, 0.003f), mPaper) }) Shape(MeshKit.Torus(0.031f, 0.009f), "Stripe", sock, at, m);
            Part(PrimitiveType.Sphere, "Toe", sock, new Vector3(0.1f, -0.05f, -0.015f), Vector3.one * 0.072f, mTeal);
            Merge(sock);
            wash.prize = sock.gameObject;
            SecretUse(wash, 0, new Vector3(-15.06f, 0.42f, wz), "Open the washing machine");
            SecretUse(wash, 1, new Vector3(-15.06f, 0.42f, wz), "Take the other sock");
            wash.inOrder = true;

            // A bear that is hiding something
            room = "Gift Shop";
            Prop("Toy box", new Vector3(17.5f, 0f, -1.1f), 40f, p =>
            {
                Box("Box", p, new Vector3(0f, 0.24f, 0f), new Vector3(0.8f, 0.48f, 0.7f), mTeal, 0.04f, solid: true);
                Box("Lid", p, new Vector3(0f, 0.5f, 0f), new Vector3(0.86f, 0.06f, 0.76f), mYellow, 0.02f);
                Teddy(p, new Vector3(0f, 0.53f, 0.08f), 0f, 1.7f, mPlumPaint, mPink);
            });
            SecretPickup(8, new Vector3(17.26f, 0.535f, -1.39f), 120f, "Pull the key out from under the bear", p => HotelKey(p, mBrass, mTeal, 1.2f), 0.06f);

            // The key cabinet: open it, then help yourself
            room = "Front Office";
            var safe = Secret(9);
            var at9 = new Vector3(16f, 1.65f, 0f);
            var box = Pivot("Key cabinet", safe.transform, at9);
            box.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box("Back", box, new Vector3(0f, 0f, -0.012f), new Vector3(0.76f, 0.9f, 0.02f), mVelvet, 0.005f);
            foreach (int k in Both)
            {
                Box("Side", box, new Vector3(k * 0.37f, 0f, -0.08f), new Vector3(0.04f, 0.9f, 0.16f), mBrass, 0.01f);
                Box("Top", box, new Vector3(0f, k * 0.44f, -0.08f), new Vector3(0.78f, 0.04f, 0.16f), mBrass, 0.01f);
            }
            for (int j = 0; j < 2; j++) for (int i = 0; i < 5; i++)
                if (j != 0 || i != 2)
                {
                    var c = new Vector3(-0.24f + i * 0.12f, 0.26f - j * 0.36f, -0.035f);
                    Shape(MeshKit.Torus(0.014f, 0.004f), "Hook", box, c, mSteel, FaceForward);
                    if ((i + j) % 2 != 0) continue;
                    Rod("KeyRod", box, c + new Vector3(0f, -0.015f, -0.012f), c + new Vector3(0f, -0.11f, -0.012f), 0.006f, mSteel);
                    Box("Tag", box, c + new Vector3(0f, -0.15f, -0.014f), new Vector3(0.04f, 0.07f, 0.01f), mKeyTag, 0.004f);
                }
            Merge(box);
            var master = Pivot("Prize", safe.transform, at9 + new Vector3(0f, 0.12f, 0.07f));
            master.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f);
            HotelKey(master, Gold, mVelvet2, 1.35f);
            Merge(master);
            safe.prize = master.gameObject;
            var flap = Pivot("Cabinet door", safe.transform, at9 + new Vector3(0.39f, 0f, 0.165f));
            flap.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box("Panel", flap, new Vector3(0.39f, 0f, 0f), new Vector3(0.78f, 0.92f, 0.025f), mPlumPaint, 0.008f);
            Box("Inlay", flap, new Vector3(0.39f, 0f, -0.014f), new Vector3(0.6f, 0.72f, 0.01f), mWood, 0.004f);
            Card("Label", flap, new Vector3(0.39f, 0.16f, -0.021f), V(0.42f, 0.0945f), Picture("sign_front"), Vector3.zero);
            Part(PrimitiveType.Sphere, "Knob", flap, new Vector3(0.71f, 0f, -0.035f), Vector3.one * 0.045f, mBrass);
            Merge(flap);
            safe.moves = new[] { new SecretSpot.Move { what = flap, turn = new Vector3(0f, 122f, 0f) } };
            SecretUse(safe, 0, at9 + new Vector3(0f, 0f, 0.2f), "Open the key cabinet");
            SecretUse(safe, 1, at9 + new Vector3(0f, 0f, 0.12f), "Take the master key");
            safe.inOrder = true;

            SecretPickup(10, new Vector3(-24.95f, 3.45f, 19.0f), 30f, "Pick up the warm key", p => HotelKey(p, mBrass, mYellow, 1.5f), 0.05f)
                .GetComponentInChildren<Interactable>().range = 3.2f; // it is a long way up
            SecretPickup(11, new Vector3(-12.3f, 2.045f, -0.52f), 0f, "Pick up the closet key", p => HotelKey(p, mBrass, mKeyTag, 1.4f), 0.05f);
        }
    }
}
