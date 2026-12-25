using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The film set for the stories between stations (see FlightSet.cs and Stories.cs): each station from outside,
    /// the cockpit, and everything that falls off, gets squashed or swims after the ship. Everything is modelled
    /// facing +Z; the whole set is turned round so that the sun is on it.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static FlightSet BuildFlight(Transform planet)
        {
            var root = new GameObject("Flight").transform;
            root.SetPositionAndRotation(new Vector3(0f, -3000f, 0f), Quaternion.Euler(0f, 180f, 0f));
            var set = root.gameObject.AddComponent<FlightSet>();

            var globe = UnityEngine.Object.Instantiate(planet.parent.gameObject, root);
            globe.name = "Planet";
            globe.transform.localPosition = new Vector3(-210f, 95f, -520f);
            globe.transform.localRotation = Quaternion.Euler(-14f, 0f, 24f);
            globe.transform.localScale = Vector3.one * 0.72f;
            set.planet = globe;

            var bay = Pivot("Bay 7", root, Vector3.zero);
            BaySevenOutside(bay);
            var spoon = Pivot("The Greasy Spoon", root, Vector3.zero);
            SpoonOutside(spoon);
            var mall = Pivot("The Gravity Galleria", root, Vector3.zero);
            set.cars = GalleriaOutside(mall);
            set.outsides = new[] { bay.gameObject, spoon.gameObject, mall.gameObject };

            Cockpit(root, set);
            FlightProps(root, set);

            set.key = Lamp("Key light", root, LightType.Point, Vector3.zero, Color.white, 1.5f, 12f);
            set.gameObject.SetActive(false);
            return set;
        }

        static void Bulb(Transform p, Vector3 at, float size, Material m) => Part(PrimitiveType.Sphere, "Bulb", p, at, Vector3.one * size, m);

        static Material Shining(string pic, float power = 1.1f) => Glow("Outside_" + pic, Color.white, power, Tex(pic));

        // ---------------- Bay 7: an old depot with a hangar on the front ----------------

        static void BaySevenOutside(Transform root)
        {
            var p = Pivot("Model", root, Vector3.zero);
            // The hangar. The ship comes out of it along +Z
            foreach (int k in Both)
            {
                Box("Side", p, new Vector3(k * 6f, 0.5f, -7f), new Vector3(2.6f, 9.4f, 14f), mCream, 0.3f);
                Box("Jamb", p, new Vector3(k * 4.6f, 0.4f, 0.1f), new Vector3(0.5f, 6.6f, 0.7f), mOrange, 0.08f);
                for (int i = 0; i < 6; i++) Bulb(p, new Vector3(k * 4.6f, -2.2f + i * 1.05f, 0.5f), 0.26f, i % 2 == 0 ? mLampWarm : mLampCool);
                Shape(MeshKit.Tube($"BayPipe{k}", 0.16f, new Vector3(k * 7.4f, -3f, -1f), new Vector3(k * 7.6f, 0f, -1.2f), new Vector3(k * 7.5f, 3.6f, -2.2f), new Vector3(k * 6f, 5.6f, -5f)), "Pipe", p, Vector3.zero, mBrass);
            }
            Box("Roof", p, new Vector3(0f, 5f, -7f), new Vector3(14.6f, 2.8f, 14.2f), mCream, 0.4f);
            Box("Floor", p, new Vector3(0f, -4f, -6.4f), new Vector3(14.6f, 2.2f, 15.4f), mSteel, 0.3f);
            Box("Lip", p, new Vector3(0f, -3f, 1.2f), new Vector3(9.6f, 0.3f, 1.6f), mChar, 0.06f);
            for (int i = 0; i < 9; i++) Box("Stripe", p, new Vector3(-4.2f + i * 1.05f, -2.84f, 1.2f), new Vector3(0.5f, 0.04f, 1.5f), mYellow, 0.01f, new Vector3(0f, 24f, 0f));
            Box("Head", p, new Vector3(0f, 3.85f, 0.1f), new Vector3(9.7f, 0.5f, 0.7f), mOrange, 0.08f);
            Box("Back", p, new Vector3(0f, 0.5f, -13.6f), new Vector3(10f, 7.4f, 0.6f), mChar, 0.05f);
            foreach (int k in Both) for (int i = 0; i < 3; i++) Box("Tube", p, new Vector3(k * 3f, 3.5f, -2.5f - i * 4f), new Vector3(0.24f, 0.12f, 2.6f), mLampWarm, 0.04f);
            Box("SignBack", p, new Vector3(0f, 5.35f, 0.28f), new Vector3(7.2f, 1.72f, 0.24f), mChar, 0.06f);
            Card("Sign", p, new Vector3(0f, 5.35f, 0.42f), V(6.9f, 1.55f), Shining("sign_bay", 0.75f), new Vector3(0f, 180f, 0f));

            // The part people used to live in
            var drum = MeshKit.SmoothLathe("BayDrum", V(0, -9.6f), V(3.4f, -9.2f), V(6.2f, -7.4f), V(7f, -5f), V(7f, 0f), V(7f, 5f), V(6.4f, 7.4f), V(4.4f, 9.4f), V(0, 10.2f));
            Shape(drum, "Drum", p, new Vector3(0f, 1.5f, -20f), mCream);
            foreach (var (y, m) in new[] { (-4.4f, mTeal), (4.4f, mOrange), (5.4f, mYellow) }) Shape(MeshKit.Torus(7.04f, 0.32f), "Band", p, new Vector3(0f, 1.5f + y, -20f), m);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 20; i++)
                {
                    var q = Quaternion.Euler(0f, i * 18f, 0f);
                    bool dark = (i * 7 + ring * 3) % 5 < 3;
                    Box("Window", p, new Vector3(0f, ring == 0 ? 9f - 1.9f : 3f, -20f) + q * new Vector3(0f, 0f, ring == 0 ? 6.95f : 7.02f), new Vector3(1f, 0.9f, 0.16f), dark ? mPupil : mWarmRoom, 0.06f, new Vector3(0f, i * 18f, 0f));
                }
            Rod("Mast", p, new Vector3(0f, 11f, -20f), new Vector3(0f, 19f, -20f), 0.14f, mSteel);
            for (int i = 0; i < 3; i++) Rod("Cross", p, new Vector3(-1.6f + i * 0.4f, 13f + i * 2f, -20f), new Vector3(1.6f - i * 0.4f, 13f + i * 2f, -20f), 0.06f, mSteel);
            Bulb(p, new Vector3(0f, 19.1f, -20f), 0.5f, mRed);
            var dish = MeshKit.SmoothLathe("BayDish", V(0, 0), V(0.9f, 0.2f), V(1.9f, 0.9f), V(2.4f, 1.9f), V(2.3f, 1.92f), V(0.9f, 0.4f), V(0, 0.24f));
            Shape(dish, "Dish", p, new Vector3(4.6f, 7.4f, -10f), mShell, new Vector3(38f, 24f, 0f));
            Rod("DishPost", p, new Vector3(4.6f, 5.8f, -10f), new Vector3(4.6f, 7.5f, -10f), 0.2f, mSteel);

            // Solar wings. One of them has had enough
            foreach (int k in Both)
            {
                Rod("Boom", p, new Vector3(k * 6.5f, 2f, -20f), new Vector3(k * 33f, 2f, -20f), 0.3f, mSteel);
                for (int i = 0; i < 2; i++)
                {
                    bool tired = k > 0 && i == 1;
                    var w = Pivot("Panel", p, new Vector3(k * (14.5f + i * 12.5f), tired ? -1.4f : 2f, -20f));
                    w.localRotation = Quaternion.Euler(-22f, 0f, tired ? -31f : 0f);
                    Box("Frame", w, Vector3.zero, new Vector3(11.4f, 7.2f, 0.24f), mSteel, 0.06f);
                    foreach (int side in Both) Card("Cells", w, new Vector3(0f, 0f, side * 0.13f), V(11f, 6.8f), Picture("solar", 0.95f, true), new Vector3(0f, side > 0 ? 180f : 0f, 0f));
                }
            }
            // The washing has been out since the station closed
            Rod("Line", p, new Vector3(-7f, 5.6f, -6f), new Vector3(-12f, 6.2f, -15f), 0.03f, mRubber);
            Rod("Post", p, new Vector3(-12f, 2f, -15f), new Vector3(-12f, 6.4f, -15f), 0.1f, mSteel);
            for (int i = 0; i < 5; i++) Box("Washing", p, Vector3.Lerp(new Vector3(-7f, 5.6f, -6f), new Vector3(-12f, 6.2f, -15f), 0.14f + i * 0.17f) + Vector3.down * 0.55f, new Vector3(0.05f, 1.1f, 0.8f), new[] { mCloth, mSheet, mPink, mTeal, mCloth2 }[i], 0.02f, new Vector3(6f - i * 4f, 29f, 0f));
            // Dirt, which even from here you can see
            var rnd = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                var q = Quaternion.Euler(0f, (float)rnd.NextDouble() * 200f - 100f, 0f);
                Part(PrimitiveType.Sphere, "Muck", p, new Vector3(0f, -4f + (float)rnd.NextDouble() * 10f, -20f) + q * new Vector3(0f, 0f, 6.86f), new Vector3(1f + (float)rnd.NextDouble() * 1.8f, 0.5f + (float)rnd.NextDouble(), 0.4f), mLeather).transform.localRotation = q;
            }
            for (int i = 0; i < 12; i++) Part(PrimitiveType.Sphere, "Muck", p, new Vector3((i % 2 == 0 ? -1f : 1f) * (5.1f + (float)rnd.NextDouble() * 2f), -3f + (float)rnd.NextDouble() * 7f, 0.02f), new Vector3(0.7f + (float)rnd.NextDouble(), 0.5f + (float)rnd.NextDouble() * 0.7f, 0.22f), mLeather);
            for (int i = 0; i < 9; i++) Box("Rubbish", p, new Vector3(-13f + i * 3.1f, -6f - (i * 5 % 4) * 1.1f, -3f + (i * 3 % 5) * 2f), Vector3.one * (0.5f + i % 3 * 0.35f), new[] { mWood, mTeal, mChar }[i % 3], 0.05f, new Vector3(i * 40f, i * 70f, i * 25f));
            Merge(p);
            Lamp("Hangar", root, LightType.Point, new Vector3(0f, 2f, -4.5f), C(255, 214, 160), 2.2f, 15f);
        }

        // ---------------- The Greasy Spoon: a diner on a rock ----------------

        static void SpoonOutside(Transform root)
        {
            var p = Pivot("Model", root, Vector3.zero);
            var rnd = new System.Random(5);
            for (int i = 0; i < 22; i++)
            {
                float a = i * 2.4f, r = 3f + i * 0.72f, s = 9f + (float)rnd.NextDouble() * 6f;
                Part(PrimitiveType.Sphere, "Rock", p, new Vector3(Mathf.Cos(a) * r * 1.15f, -s * 0.36f - 0.9f - r * 0.12f, -3f + Mathf.Sin(a) * r * 0.85f), new Vector3(s, s * 0.72f, s * 0.9f), mRock).transform.localRotation = Quaternion.Euler(i * 31f, i * 53f, 0f);
            }
            for (int i = 0; i < 7; i++) Part(PrimitiveType.Sphere, "Rock", p, new Vector3(-7f + i * 2.4f, -9f - (i % 3) * 2.6f, -4f + i % 2 * 3f), new Vector3(6f - i % 3, 8f, 6f), mRock);

            // Landing pad
            Shape(MeshKit.Lathe("SpoonPad", V(0, -1.4f), V(7f, -1.4f), V(7.6f, -0.3f), V(7.6f, 0f), V(0, 0f)), "Pad", p, new Vector3(0f, 0f, 6f), mSteel);
            Shape(MeshKit.Lathe("SpoonRing", V(6.2f, -0.01f), V(6.2f, 0.02f), V(5.7f, 0.02f), V(5.7f, -0.01f)), "Ring", p, new Vector3(0f, 0f, 6f), mYellow);
            for (int i = 0; i < 12; i++) Bulb(p, new Vector3(0f, 0.1f, 6f) + Quaternion.Euler(0f, i * 30f, 0f) * new Vector3(0f, 0f, 7.2f), 0.34f, i % 2 == 0 ? mLampWarm : mRed);

            // The diner
            Box("Base", p, new Vector3(0f, 0.2f, -8f), new Vector3(27f, 1.4f, 9.4f), mChar, 0.2f);
            Box("Body", p, new Vector3(0f, 3.2f, -8f), new Vector3(26f, 5.6f, 8.4f), mShell, 1.6f);
            Box("RedBand", p, new Vector3(0f, 1.75f, -8f), new Vector3(26.12f, 1f, 8.52f), mRedPaint, 0.45f);
            foreach (float y in new[] { 1.2f, 2.3f, 4.75f }) Box("Chrome", p, new Vector3(0f, y, -8f), new Vector3(26.2f, 0.14f, 8.62f), mChrome, 0.06f);
            for (int i = 0; i < 9; i++)
            {
                if (i == 4) continue;
                float x = (i - 4) * 2.75f;
                Box("Frame", p, new Vector3(x, 3.5f, -3.86f), new Vector3(2.4f, 1.9f, 0.16f), mChrome, 0.06f);
                Box("Window", p, new Vector3(x, 3.5f, -3.78f), new Vector3(2.1f, 1.6f, 0.12f), mWarmRoom, 0.05f);
                // Somebody is having breakfast
                if (i % 3 != 1) { Part(PrimitiveType.Sphere, "Customer", p, new Vector3(x + 0.3f, 3.3f, -3.72f), new Vector3(0.62f, 0.72f, 0.06f), mPupil); Part(PrimitiveType.Sphere, "Customer", p, new Vector3(x + 0.3f, 2.86f, -3.72f), new Vector3(1.05f, 0.6f, 0.06f), mPupil); }
            }
            Box("DoorFrame", p, new Vector3(0f, 2.3f, -3.85f), new Vector3(2.5f, 3.6f, 0.4f), mTeal, 0.12f);
            Box("Door", p, new Vector3(0f, 2.2f, -3.66f), new Vector3(1.7f, 3f, 0.14f), mWarmRoom, 0.05f);
            for (int i = 0; i < 3; i++) Box("Step", p, new Vector3(0f, 0.7f - i * 0.24f, -3f + i * 0.45f), new Vector3(3f, 0.26f, 0.7f), mSteel, 0.04f);
            for (int i = 0; i < 9; i++) Box("Awning", p, new Vector3((i - 4) * 0.42f, 4.35f, -3.3f), new Vector3(0.42f, 0.09f, 1.3f), i % 2 == 0 ? mRedPaint : mShell, 0.02f, new Vector3(18f, 0f, 0f));

            // The sign on the roof
            foreach (float x in new[] { -5.4f, 0f, 5.4f }) Rod("SignPost", p, new Vector3(x, 5.6f, -7.4f), new Vector3(x, 9.6f, -7.4f), 0.13f, mSteel);
            Box("SignBack", p, new Vector3(0f, 8.6f, -7.2f), new Vector3(15f, 3.9f, 0.4f), mChar, 0.12f);
            Card("Sign", p, new Vector3(0f, 8.6f, -6.98f), V(14.6f, 3.65f), Shining("sign_neon", 1.25f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < 16; i++) foreach (int k in Both) Bulb(p, new Vector3(-7.2f + i * 0.96f, 8.6f + k * 2.05f, -7f), 0.24f, mLampWarm);

            // The spoon the place is named after, or possibly the other way round
            Rod("Handle", p, new Vector3(10.6f, 5.4f, -8f), new Vector3(10.9f, 13f, -8f), 0.36f, mBrass);
            Part(PrimitiveType.Sphere, "Bowl", p, new Vector3(11f, 15.6f, -8f), new Vector3(4.4f, 6.4f, 1.5f), mBrass);
            Part(PrimitiveType.Sphere, "Grease", p, new Vector3(11f, 15.3f, -7.62f), new Vector3(3.6f, 5.2f, 1f), mLeather);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Capsule(0.3f, 1.4f + i % 2 * 1.1f), "Drip", p, new Vector3(9.9f + i * 0.72f, 12.9f - i % 2 * 0.5f, -7.45f), mLeather);
            // The chimney, and what comes out of it
            Shape(MeshKit.Lathe("SpoonChimney", V(0.7f, 0), V(0.7f, 2.6f), V(0.95f, 2.6f), V(0.95f, 3f), V(0, 3f)), "Chimney", p, new Vector3(-10f, 5.6f, -9.4f), mSteel);
            for (int i = 0; i < 7; i++) Part(PrimitiveType.Sphere, "Smoke", p, new Vector3(-10f - i * 0.55f, 9.2f + i * 1.15f, -9.4f - i * 0.3f), Vector3.one * (1.1f + i * 0.34f), i % 2 == 0 ? mChar : mRubber);
            // On the road
            foreach (int k in Both) Rod("BillPost", p, new Vector3(-13.6f + k * 1.9f, -1.6f, 4.6f - k * 0.7f), new Vector3(-13.6f + k * 1.9f, 4.4f, 4.6f - k * 0.7f), 0.14f, mWood);
            var bill = Pivot("Billboard", p, new Vector3(-13.6f, 4.2f, 4.7f));
            bill.localRotation = Quaternion.Euler(0f, 20f, 0f);
            Box("Board", bill, Vector3.zero, new Vector3(6.4f, 2.7f, 0.2f), mWood, 0.05f);
            Card("Poster", bill, new Vector3(0f, 0f, 0.11f), V(6.1f, 2.44f), Shining("last_food", 0.6f), new Vector3(0f, 180f, 0f));
            // Other people's ships
            foreach (var (x, z, yaw, m) in new[] { (11.5f, 3.6f, 205f, mSky), (12.6f, 7.6f, 190f, mYellow), (-9.4f, 0.4f, 160f, mPink) })
            {
                var c = Pivot("Car", p, new Vector3(x, x > 0f ? -0.55f : 0.1f, z));
                c.localRotation = Quaternion.Euler(0f, yaw, 0f);
                c.localScale = Vector3.one * 1.5f;
                CarBody(c, m);
            }
            Merge(p);
            Lamp("SignLight", root, LightType.Point, new Vector3(0f, 7.6f, -3.6f), C(255, 120, 80), 1.6f, 13f);
            Lamp("DoorLight", root, LightType.Point, new Vector3(0f, 3.4f, -0.6f), C(255, 206, 140), 1.5f, 11f);
        }

        // ---------------- The Gravity Galleria: two floors, one enormous sign ----------------

        static Transform[] GalleriaOutside(Transform root)
        {
            var p = Pivot("Model", root, Vector3.zero);
            // What it all stands on, and the car park out front
            Shape(MeshKit.SmoothLathe("MallKeel", V(0, -13f), V(2.4f, -12.4f), V(6f, -8f), V(14f, -4f), V(25f, -2.2f), V(25.5f, -1f), V(25f, -0.6f), V(0, -0.6f)), "Keel", p, new Vector3(0f, 0f, -2f), mSteel);
            Shape(MeshKit.Torus(25.2f, 0.42f), "KeelTrim", p, new Vector3(0f, -1f, -2f), mPink);
            for (int i = 0; i < 30; i++) Bulb(p, new Vector3(0f, -0.9f, -2f) + Quaternion.Euler(0f, i * 12f, 0f) * new Vector3(0f, 0f, 25.6f), 0.5f, i % 3 == 0 ? mNeonPink : mLampWarm);
            Box("CarPark", p, new Vector3(0f, -0.5f, 11f), new Vector3(24f, 0.8f, 17f), mChar, 0.2f);
            foreach (int k in Both)
                for (int i = 0; i < 6; i++) Box("Line", p, new Vector3((i - 2.5f) * 2.3f, -0.08f, 11f + k * 1.5f), new Vector3(0.12f, 0.03f, 2.6f), mSheet, 0.01f);
            var paints = new[] { mRedPaint, mYellow, mSky, mMint, mPink, mGrape, mOrange, mTeal, mShell, mSteel };
            int n = 0;
            foreach (int k in Both)
                for (int i = 0; i < 5; i++, n++)
                {
                    var c = Pivot("Car", p, new Vector3((i - 2f) * 2.3f, -0.1f, 11f + k * 1.55f));
                    c.localRotation = Quaternion.Euler(0f, (k > 0 ? 180f : 0f) + (n * 7 % 5 - 2) * 3f, 0f);
                    CarBody(c, paints[n]);
                }
            foreach (int k in Both) Rod("FullPost", p, new Vector3(-9.5f + k * 1.2f, 0f, 18.6f), new Vector3(-9.5f + k * 1.2f, 2.2f, 18.6f), 0.08f, mSteel);
            Box("FullBack", p, new Vector3(-9.5f, 2.9f, 18.6f), new Vector3(4.3f, 1.9f, 0.16f), mChar, 0.05f);
            Card("Full", p, new Vector3(-9.5f, 2.9f, 18.69f), V(4.1f, 1.74f), Shining("parking_full", 0.9f), new Vector3(0f, 180f, 0f));

            // Two floors of shops
            Box("Ground", p, new Vector3(0f, 2.4f, -10f), new Vector3(40f, 5.4f, 15f), mMint, 0.3f);
            Box("Slab", p, new Vector3(0f, 5.2f, -8.6f), new Vector3(42f, 0.5f, 19f), mMarble, 0.18f);
            Box("SlabTrim", p, new Vector3(0f, 5.2f, 0.95f), new Vector3(42.1f, 0.24f, 0.16f), mPink, 0.06f);
            Box("First", p, new Vector3(0f, 7.9f, -11f), new Vector3(34f, 5f, 12.4f), mPink, 0.3f);
            Box("Cornice", p, new Vector3(0f, 10.6f, -11f), new Vector3(35.4f, 0.6f, 13.8f), mTeal, 0.2f);
            string[] down = { "wash", "toys", null, "beds", "cinema" }, up = { "suits", "arcade", "food" };
            void Shop(float x, float y, float z, float w, string pic, Material glow)
            {
                Box("Frame", p, new Vector3(x, y, z), new Vector3(w, 3f, 0.3f), mShell, 0.08f);
                Box("Window", p, new Vector3(x, y - 0.1f, z + 0.1f), new Vector3(w - 0.5f, 2.5f, 0.3f), glow, 0.06f);
                foreach (int k in Both) Box("Dummy", p, new Vector3(x + k * w * 0.24f, y - 0.6f, z + 0.27f), new Vector3(0.5f, 1.3f, 0.04f), mPupil, 0.02f);
                Box("SignBack", p, new Vector3(x, y + 2f, z + 0.1f), new Vector3(w, 0.98f, 0.36f), mChar, 0.06f);
                Card("Sign", p, new Vector3(x, y + 2f, z + 0.29f), V(w - 0.3f, (w - 0.3f) * 216f / 1020f), Shining("front_" + pic, 1.05f), new Vector3(0f, 180f, 0f));
            }
            for (int i = 0; i < 5; i++) if (down[i] != null) Shop((i - 2) * 7.6f, 1.75f, -2.5f, 5f, down[i], mWarmRoom);
            for (int i = 0; i < 3; i++) Shop((i - 1) * 10.6f, 7.2f, -4.8f, 5f, up[i], mWarmRoom);
            // The way in
            Box("Arch", p, new Vector3(0f, 2.5f, -2.2f), new Vector3(6f, 5f, 1f), mGrape, 0.3f);
            Box("Doors", p, new Vector3(0f, 1.9f, -1.8f), new Vector3(4.6f, 3.7f, 0.4f), mWarmRoom, 0.1f);
            for (int i = -1; i <= 1; i++) Box("Mullion", p, new Vector3(i * 1.15f, 1.9f, -1.58f), new Vector3(0.12f, 3.7f, 0.08f), mChrome, 0.02f);
            Box("Mat", p, new Vector3(0f, -0.06f, 0.6f), new Vector3(4.6f, 0.06f, 3.4f), mRedPaint, 0.02f);
            // Balcony
            for (int i = 0; i <= 20; i++) Rod("Baluster", p, new Vector3((i - 10) * 2f, 5.4f, 0.6f), new Vector3((i - 10) * 2f, 6.5f, 0.6f), 0.05f, mBrass);
            Rod("Handrail", p, new Vector3(-20f, 6.5f, 0.6f), new Vector3(20f, 6.5f, 0.6f), 0.08f, mBrass);
            foreach (float x in new[] { -18.4f, -4.4f, 4.4f, 18.4f })
            {
                var t = Pivot("Palm", p, new Vector3(x, x * x < 40f ? -0.1f : 5.44f, x * x < 40f ? 0.6f : -1.4f));
                t.localScale = Vector3.one * 1.3f;
                PalmTree(t, 3f);
            }
            // The glass roof over the hall
            Shape(MeshKit.Lathe("MallVault", V(0, -9f), V(3.9f, -9f), V(3.9f, 9f), V(0, 9f)), "Vault", p, new Vector3(0f, 10.6f, -11.5f), mSky, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 9; i++) Shape(MeshKit.Torus(3.95f, 0.13f), "Rib", p, new Vector3(-8.8f + i * 2.2f, 10.6f, -11.5f), mShell, new Vector3(0f, 0f, 90f));
            // The sign, which can be seen from two galaxies away
            foreach (int k in Both) Rod("SignPost", p, new Vector3(k * 7f, 10.6f, -5f), new Vector3(k * 7f, 15f, -5f), 0.2f, mSteel);
            Box("SignBack", p, new Vector3(0f, 14.4f, -4.8f), new Vector3(20f, 5.2f, 0.5f), mChar, 0.16f);
            Card("Sign", p, new Vector3(0f, 14.4f, -4.53f), V(19.4f, 4.85f), Shining("sign_galleria", 1.25f), new Vector3(0f, 180f, 0f));
            for (int i = 0; i < 20; i++) foreach (int k in Both) Bulb(p, new Vector3(-9.5f + i, 14.4f + k * 2.75f, -4.6f), 0.34f, i % 2 == 0 ? mLampWarm : mNeonPink);
            Box("BannerBack", p, new Vector3(-12.4f, 10.4f, -4f), new Vector3(8.4f, 1.7f, 0.12f), mShell, 0.04f);
            Card("Banner", p, new Vector3(-12.4f, 10.4f, -3.92f), V(8.1f, 1.48f), Shining("sale_banner", 0.6f), new Vector3(0f, 180f, 0f));
            // A shopping bag for a very large customer
            var bag = Pivot("Bag", p, new Vector3(13.6f, 10.9f, -10f));
            bag.localRotation = Quaternion.Euler(0f, 16f, 5f);
            Box("Bag", bag, new Vector3(0f, 2.6f, 0f), new Vector3(4.4f, 5.2f, 2.4f), mYellow, 0.08f);
            foreach (int k in Both) Shape(MeshKit.Tube($"BagHandle{k}", 0.13f, new Vector3(-1.1f, 5.1f, k * 0.8f), new Vector3(-0.9f, 6.6f, k * 0.8f), new Vector3(0f, 7.2f, k * 0.8f), new Vector3(0.9f, 6.6f, k * 0.8f), new Vector3(1.1f, 5.1f, k * 0.8f)), "Handle", bag, Vector3.zero, mLeather);
            Part(PrimitiveType.Sphere, "Dot", bag, new Vector3(0f, 2.8f, 1.16f), new Vector3(2.6f, 2.6f, 0.2f), mPink);
            // Saucers
            foreach (var (at, r) in new[] { (new Vector3(-20f, 14f, -8f), 2.6f), (new Vector3(21f, 11f, -2f), 1.9f) })
            {
                var s = Pivot("Saucer", p, at);
                s.localRotation = Quaternion.Euler(9f, 0f, at.x > 0f ? -11f : 11f);
                Shape(MeshKit.SmoothLathe($"FlySaucer{r}", V(0, -0.5f * r), V(0.4f * r, -0.42f * r), V(r, -0.06f * r), V(r, 0.04f * r), V(0.5f * r, 0.2f * r), V(0.42f * r, 0.42f * r), V(0, 0.62f * r)), "Hull", s, Vector3.zero, at.x > 0f ? mOrange : mGrape);
                Shape(MeshKit.Torus(0.99f * r, 0.09f), "Glow", s, Vector3.zero, mNeonBlue);
            }
            Merge(p);
            Lamp("SignLight", root, LightType.Point, new Vector3(0f, 12.6f, 0.4f), C(255, 110, 190), 1.7f, 16f);
            Lamp("DoorLight", root, LightType.Point, new Vector3(0f, 3f, 2.6f), C(255, 214, 160), 1.6f, 12f);
            Lamp("BlueLight", root, LightType.Point, new Vector3(-12f, 5f, 4f), C(90, 210, 255), 1.1f, 14f);

            // Still looking for a space
            var loop = Pivot("Cars", root, new Vector3(0f, 0f, 11f));
            var cars = new Transform[4];
            for (int i = 0; i < cars.Length; i++)
            {
                cars[i] = Pivot("Car", loop, Vector3.zero);
                CarBody(cars[i], new[] { mGrape, mYellow, mRedPaint, mMint }[i]);
                Merge(cars[i]);
            }
            return cars;
        }

        // ---------------- The cockpit ----------------

        /// <summary>Seen from where the windscreen would be, looking back at whoever is flying.</summary>
        static void Cockpit(Transform root, FlightSet set)
        {
            var cab = Pivot("Cockpit", root, Vector3.zero);
            set.cockpit = cab.gameObject;
            set.seat = Pivot("Seat mark", cab, new Vector3(0f, -0.06f, 0f));
            var p = Pivot("Model", cab, Vector3.zero);
            Box("Floor", p, new Vector3(0f, -0.1f, -0.2f), new Vector3(3.8f, 0.2f, 3.6f), mChar, 0.03f);
            Box("Ceiling", p, new Vector3(0f, 2.56f, -0.3f), new Vector3(3.8f, 0.24f, 3f), mCream, 0.05f);
            Box("BackWall", p, new Vector3(0f, 1.25f, -1.6f), new Vector3(3.8f, 2.6f, 0.2f), mCream, 0.04f);
            Box("BackBand", p, new Vector3(0f, 0.98f, -1.49f), new Vector3(3.5f, 0.12f, 0.04f), mOrange, 0.015f);
            Box("BackBand", p, new Vector3(0f, 0.86f, -1.49f), new Vector3(3.5f, 0.07f, 0.04f), mTeal, 0.015f);
            foreach (int k in Both)
            {
                Box("Side", p, new Vector3(k * 1.78f, 0.5f, -0.2f), new Vector3(0.22f, 1.2f, 3f), mCream, 0.05f);
                Box("SideTop", p, new Vector3(k * 1.78f, 2.3f, -0.2f), new Vector3(0.22f, 0.5f, 3f), mCream, 0.05f);
                foreach (float z in new[] { -1.45f, 1.1f }) Box("Pillar", p, new Vector3(k * 1.78f, 1.5f, z), new Vector3(0.24f, 1.4f, 0.42f), mCream, 0.06f);
                Box("Sill", p, new Vector3(k * 1.72f, 1.1f, -0.2f), new Vector3(0.2f, 0.07f, 2.4f), mOrange, 0.03f);
                Rod("Rail", p, new Vector3(k * 1.62f, 2.02f, -1.3f), new Vector3(k * 1.62f, 2.02f, 0.9f), 0.025f, mBrass);
                for (int i = 0; i < 5; i++) Bolt(p, new Vector3(k * 1.665f, 2.28f, -1.2f + i * 0.5f), new Vector3(-k, 0f, 0f), 0.024f);
            }
            // The seat
            Box("SeatBack", p, new Vector3(0f, 1f, -0.42f), new Vector3(0.74f, 1.1f, 0.18f), mOrange, 0.08f, new Vector3(-5f, 0f, 0f));
            Box("Headrest", p, new Vector3(0f, 1.72f, -0.5f), new Vector3(0.5f, 0.3f, 0.16f), mOrange, 0.07f);
            foreach (int k in Both) { Rod("HeadPost", p, new Vector3(k * 0.13f, 1.4f, -0.48f), new Vector3(k * 0.13f, 1.68f, -0.5f), 0.018f, mSteel); Box("Arm", p, new Vector3(k * 0.48f, 0.74f, -0.08f), new Vector3(0.13f, 0.09f, 0.62f), mLeather, 0.035f); }
            Box("Cushion", p, new Vector3(0f, 0.46f, -0.06f), new Vector3(0.74f, 0.18f, 0.7f), mOrange, 0.07f);
            Rod("SeatPost", p, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0.4f, -0.1f), 0.12f, mSteel);
            // On the back wall: everything a captain needs
            foreach (int i in new[] { 0, 1 })
            {
                float x = -1.22f + i * 0.56f;
                Box("Locker", p, new Vector3(x, 1.72f, -1.36f), new Vector3(0.52f, 1.1f, 0.3f), i == 0 ? mTeal : mYellow, 0.03f);
                for (int j = 0; j < 3; j++) Box("Vent", p, new Vector3(x, 2.08f - j * 0.06f, -1.205f), new Vector3(0.26f, 0.018f, 0.02f), mChar, 0.005f);
                Box("Latch", p, new Vector3(x + 0.18f, 1.66f, -1.2f), new Vector3(0.04f, 0.13f, 0.03f), mSteel, 0.01f);
            }
            Card("Poster", p, new Vector3(0.58f, 1.84f, -1.495f), V(0.52f, 0.72f), Picture("poster_smile"), new Vector3(0f, 180f, 4f));
            Rod("Mop", p, new Vector3(1.2f, 0.2f, -1.32f), new Vector3(1.32f, 2.0f, -1.4f), 0.02f, mWood);
            for (int i = 0; i < 9; i++) Shape(MeshKit.Tube($"CabMop{i}", 0.02f, new Vector3(0f, 0f, 0f), new Vector3((i - 4) * 0.026f, 0.1f, 0.02f), new Vector3((i - 4) * 0.045f, -0.05f, 0.05f), new Vector3((i - 4) * 0.05f, -0.26f - i % 3 * 0.04f, 0.03f)), "Strand", p, new Vector3(1.32f, 2.0f, -1.38f), mSheet);
            Box("Shelf", p, new Vector3(0.95f, 1.34f, -1.4f), new Vector3(1.1f, 0.04f, 0.24f), mWood, 0.012f);
            Mug(p, new Vector3(0.62f, 1.365f, -1.38f), mRedPaint, 60f);
            Duck(p, new Vector3(0.95f, 1.36f, -1.38f), 0.17f, 20f);
            // The dashboard, from behind
            Box("Dash", p, new Vector3(0f, 0.62f, 1f), new Vector3(3.5f, 0.62f, 0.5f), mTeal, 0.1f);
            Box("DashTop", p, new Vector3(0f, 0.95f, 0.98f), new Vector3(3.5f, 0.06f, 0.6f), mShell, 0.025f);
            for (int i = 0; i < 7; i++) Bulb(p, new Vector3(-0.95f + i * 0.13f, 0.99f, 0.86f), 0.06f, new[] { mRed, mLampWarm, mLampCool }[i % 3]);
            foreach (float x in new[] { 0.8f, 1.02f, 1.24f }) { Rod("Lever", p, new Vector3(x, 0.96f, 0.95f), new Vector3(x + 0.02f, 1.16f, 0.9f - (x - 0.8f) * 0.3f), 0.012f, mSteel); Bulb(p, new Vector3(x + 0.02f, 1.17f, 0.9f - (x - 0.8f) * 0.3f), 0.055f, mRedPaint); }
            Duck(p, new Vector3(-0.5f, 0.98f, 0.96f), 0.15f, 25f);
            Box("Sandwich", p, new Vector3(-1.3f, 1f, 1f), new Vector3(0.24f, 0.05f, 0.2f), mWood, 0.02f, new Vector3(0f, 24f, 0f));
            Box("Filling", p, new Vector3(-1.3f, 1.035f, 1f), new Vector3(0.26f, 0.018f, 0.22f), mLeaf, 0.008f, new Vector3(0f, 28f, 0f));
            Box("Sandwich", p, new Vector3(-1.3f, 1.066f, 1f), new Vector3(0.24f, 0.05f, 0.2f), mWood, 0.02f, new Vector3(0f, 21f, 0f));
            Rod("Column", p, new Vector3(0f, 0.72f, 0.78f), new Vector3(0f, 1.0f, 0.46f), 0.03f, mSteel);
            Merge(p);

            var wheel = Pivot("Wheel", cab, new Vector3(0f, 1.02f, 0.44f));
            wheel.localRotation = Quaternion.Euler(-62f, 0f, 0f);
            SteeringWheel(wheel, 0.19f);
            Merge(wheel);
            set.wheel = wheel;

            set.dice = Pivot("Dice", cab, new Vector3(0.86f, 2.3f, 0.62f));
            foreach (int k in Both)
            {
                Rod("String", set.dice, Vector3.zero, new Vector3(k * 0.07f, -0.3f - k * 0.05f, 0f), 0.004f, mRubber);
                var die = Pivot("Die", set.dice, new Vector3(k * 0.07f, -0.37f - k * 0.05f, 0f));
                die.localRotation = Quaternion.Euler(12f, k * 25f, k * 9f);
                Box("Cube", die, Vector3.zero, Vector3.one * 0.13f, mPink, 0.028f);
                for (int i = 0; i < 5; i++) Bulb(die, new Vector3(i == 4 ? 0f : (i % 2 * 2 - 1) * 0.034f, i == 4 ? 0f : (i / 2 * 2 - 1) * 0.034f, 0.064f), 0.02f, mPupil);
            }

            var computer = Pivot("Flight computer", cab, new Vector3(-0.86f, 1.44f, 0.5f));
            computer.localRotation = Quaternion.Euler(0f, 28f, 0f);
            Box("Case", computer, new Vector3(0f, 0f, -0.06f), new Vector3(0.78f, 0.58f, 0.14f), mShell, 0.05f);
            Rod("Stalk", computer, new Vector3(0f, -0.26f, -0.06f), new Vector3(0f, -0.52f, 0.2f), 0.025f, mSteel);
            for (int i = 0; i < 3; i++) Bulb(computer, new Vector3(0.26f - i * 0.07f, -0.265f, 0.014f), 0.03f, new[] { mRed, mLampWarm, mLampCool }[i]);
            set.route = Pivot("Route", computer, Vector3.zero).gameObject;
            Card("Screen", set.route.transform, new Vector3(0f, 0.015f, 0.014f), V(0.68f, 0.476f), Shining("route", 0.95f), new Vector3(0f, 180f, 0f));
            Card("Off", computer, new Vector3(0f, 0.015f, 0.0125f), V(0.68f, 0.476f), Picture("screen_off", 0.8f), new Vector3(0f, 180f, 0f));

            var post = Pivot("Post", cab, Vector3.zero);
            Card("Screen", post, cab.InverseTransformPoint(computer.TransformPoint(new Vector3(0f, 0.015f, 0.014f))), V(0.68f, 0.476f), Shining("route_mall", 0.95f), Vector3.zero).transform.rotation = computer.rotation * Quaternion.Euler(0f, 180f, 0f);
            var letter = Pivot("Letter", post, new Vector3(0.46f, 1.4f, 0.52f));
            letter.localRotation = Quaternion.Euler(-4f, 12f, -5f);
            Box("Sheet", letter, Vector3.zero, new Vector3(0.39f, 0.52f, 0.004f), mPaper, 0.002f);
            Card("Print", letter, new Vector3(0f, 0f, 0.0035f), V(0.38f, 0.507f), Picture("letter_mall"), new Vector3(0f, 180f, 0f));
            set.letter = post.gameObject;
            set.letterHold = Pivot("Hold", letter, new Vector3(-0.03f, -0.25f, -0.03f));

            Lamp("Cabin light", cab, LightType.Point, new Vector3(0.35f, 2.1f, 1.15f), C(255, 226, 186), 1.15f, 4.6f);
            Lamp("Screen light", cab, LightType.Point, new Vector3(-0.75f, 1.45f, 0.95f), C(120, 235, 170), 0.5f, 2f);
            Lamp("Back light", cab, LightType.Point, new Vector3(1.1f, 2.1f, -1f), C(120, 180, 255), 0.8f, 3f);
            foreach (int k in Both) StarStreaks(cab, new Vector3(k * 7f, 1.6f, 16f));
        }

        static void SteeringWheel(Transform p, float r)
        {
            Shape(MeshKit.Torus(r, r * 0.12f), "Rim", p, Vector3.zero, mLeather);
            for (int i = 0; i < 3; i++) { var d = Quaternion.Euler(0f, i * 120f + 30f, 0f) * Vector3.forward * r; Rod("Spoke", p, d * 0.1f, d, r * 0.07f, mChrome); }
            Shape(MeshKit.SmoothLathe($"Horn{r:0.00}", V(0, -0.2f * r), V(0.26f * r, -0.16f * r), V(0.28f * r, 0f), V(0.18f * r, 0.12f * r), V(0, 0.15f * r)), "Horn", p, Vector3.zero, mRedPaint);
        }

        /// <summary>Stars going past a side window.</summary>
        static void StarStreaks(Transform p, Vector3 at)
        {
            var go = new GameObject("Stars going past");
            go.transform.SetParent(p, false);
            go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.prewarm = true;
            main.startLifetime = 1.6f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(0.85f, 0.93f, 1f, 0.9f);
            main.maxParticles = 200;
            main.useUnscaledTime = true;
            var em = ps.emission;
            em.rateOverTime = 34f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7f, 8f, 0.1f);
            var speed = ps.velocityOverLifetime;
            speed.enabled = true;
            speed.space = ParticleSystemSimulationSpace.Local;
            speed.x = speed.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            speed.z = new ParticleSystem.MinMaxCurve(-26f, -18f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.05f;
            r.lengthScale = 1f;
            r.sharedMaterial = mDot;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------- Everything else ----------------

        static void FlightProps(Transform root, FlightSet set)
        {
            // Both of them were decorative
            var engine = Pivot("Scrap engine", root, Vector3.zero);
            Engine(engine, Vector3.zero, new Vector3(40f, 0f, 20f));
            for (int i = 0; i < 3; i++) Shape(MeshKit.Tube($"ScrapWire{i}", 0.02f, new Vector3(0.3f, 0.4f, 0f), new Vector3(0.7f, 0.5f + i * 0.12f, 0.1f * i), new Vector3(0.9f + i * 0.1f, 0.2f, 0.2f * i - 0.1f), new Vector3(1.2f, 0.35f - i * 0.2f, 0.1f)), "Wire", engine, Vector3.zero, new[] { mRedPaint, mYellow, mTeal }[i]);
            Merge(engine);
            var wheel = Pivot("Scrap wheel", root, Vector3.zero);
            SteeringWheel(wheel, 0.55f);
            Rod("Column", wheel, new Vector3(0f, -0.9f, 0f), Vector3.zero, 0.06f, mSteel);
            Merge(wheel);
            set.scraps = new[] { engine, wheel };

            set.ducks = new Transform[5];
            for (int i = 0; i < set.ducks.Length; i++)
            {
                set.ducks[i] = Pivot("Space duck", root, Vector3.zero);
                Duck(set.ducks[i], Vector3.down * 0.4f, i == 0 ? 1.5f : 0.95f - i * 0.08f, 0f);
                Merge(set.ducks[i]);
            }

            var stand = Pivot("Hot dog stand", root, new Vector3(0f, 0.02f, 6f));
            var s = Pivot("Model", stand, Vector3.zero);
            Box("Cart", s, new Vector3(0f, 0.72f, 0f), new Vector3(2f, 0.9f, 1.1f), mRedPaint, 0.08f);
            Box("Counter", s, new Vector3(0f, 1.2f, 0f), new Vector3(2.2f, 0.08f, 1.3f), mChrome, 0.03f);
            foreach (int k in Both)
            {
                Shape(MeshKit.Torus(0.27f, 0.07f), "Wheel", s, new Vector3(k * 0.72f, 0.3f, 0.56f), mRubber, FaceForward);
                Shape(MeshKit.Torus(0.27f, 0.07f), "Wheel", s, new Vector3(k * 0.72f, 0.3f, -0.56f), mRubber, FaceForward);
                foreach (int j in Both) Rod("Post", s, new Vector3(k * 1f, 1.2f, j * 0.55f), new Vector3(k * 1f, 2.2f, j * 0.55f), 0.03f, mBrass);
                Card("Sign", s, new Vector3(0f, 0.74f, k * 0.556f), V(1.6f, 0.457f), Picture("hot_dogs"), new Vector3(0f, k > 0 ? 180f : 0f, 0f));
            }
            for (int i = 0; i < 6; i++) Box("Awning", s, new Vector3(-1.02f + i * 0.408f, 2.26f, 0f), new Vector3(0.408f, 0.1f, 1.5f), i % 2 == 0 ? mRedPaint : mShell, 0.03f);
            Shape(MeshKit.Capsule(0.2f, 1.9f), "Bun", s, new Vector3(0f, 2.5f, -0.15f), mWood, new Vector3(0f, 0f, 90f));
            Shape(MeshKit.Capsule(0.2f, 1.9f), "Bun", s, new Vector3(0f, 2.5f, 0.15f), mWood, new Vector3(0f, 0f, 90f));
            Shape(MeshKit.Capsule(0.15f, 2.3f), "Sausage", s, new Vector3(0f, 2.64f, 0f), mPlunger, new Vector3(0f, 0f, 90f));
            var mustard = new List<Vector3>();
            for (int i = 0; i <= 14; i++) mustard.Add(new Vector3(-0.95f + i * 0.136f, 2.79f, (i % 2 * 2 - 1) * 0.07f));
            Shape(MeshKit.Tube("Mustard", 0.032f, mustard.ToArray()), "Mustard", s, Vector3.zero, mYellow);
            for (int i = 0; i < 5; i++) Shape(MeshKit.Capsule(0.045f, 0.4f), "Sausage", s, new Vector3(-0.6f + i * 0.13f, 1.28f, 0.2f), mPlunger, FaceForward);
            Shape(MeshKit.Lathe("Ketchup", V(0, 0), V(0.07f, 0), V(0.07f, 0.2f), V(0.02f, 0.28f), V(0, 0.3f)), "Ketchup", s, new Vector3(0.6f, 1.24f, 0.3f), mRedPaint);
            Shape(MeshKit.Lathe("Ketchup", V(0, 0), V(0.07f, 0), V(0.07f, 0.2f), V(0.02f, 0.28f), V(0, 0.3f)), "MustardBottle", s, new Vector3(0.8f, 1.24f, 0.3f), mYellow);
            Merge(s);
            set.stand = stand;

            set.sausages = new Transform[9];
            for (int i = 0; i < set.sausages.Length; i++) set.sausages[i] = Shape(MeshKit.Capsule(0.1f, 0.75f), "Flying sausage", root, Vector3.zero, i % 4 == 3 ? mWood : mPlunger).transform;

            // What comes out of the engines, behind the ship (-Z)
            var flames = Pivot("Flames", root, Vector3.zero);
            var cone = MeshKit.SmoothLathe("Flame", V(0.25f, 0), V(0.3f, 0.35f), V(0.24f, 0.9f), V(0.11f, 1.6f), V(0, 2.3f));
            var hot = MeshKit.SmoothLathe("FlameCore", V(0.16f, 0), V(0.18f, 0.25f), V(0.12f, 0.7f), V(0, 1.35f));
            var blue = MakeMaterial("FlameBlue", Shader.Find("OrbitalJanitors/UnlitBlend"));
            blue.color = new Color(0.25f, 0.7f, 1f, 0.55f);
            blue.SetFloat("_Dst", 1f);
            var white = MakeMaterial("FlameWhite", Shader.Find("OrbitalJanitors/UnlitBlend"));
            white.color = new Color(1f, 0.95f, 0.85f, 0.9f);
            white.SetFloat("_Dst", 1f);
            foreach (int k in Both)
            {
                var f = Pivot("Flame", flames, new Vector3(k * 1.38f, -0.05f, -2.12f));
                foreach (var g in new[] { Shape(cone, "Cone", f, Vector3.zero, blue, new Vector3(-90f, 0f, 0f)), Shape(hot, "Core", f, Vector3.zero, white, new Vector3(-90f, 0f, 0f)) })
                    g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            flames.gameObject.SetActive(false);
            set.flames = flames.gameObject;
        }
    }
}
