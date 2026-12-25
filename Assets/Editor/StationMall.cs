using System;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// What The Gravity Galleria is furnished with: escalators that gave up, saucers to land on, little space
    /// cars, arcade machines, cinema seats and tailor's dummies. StationThree.cs puts it all in its place.
    /// A lot of the rest (sofas, beds, washing machines, bears) comes from the hotel's furniture.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static Material mMint, mSky, mGrape, mTint, mDummy, mSkylight;

        static void LoadMallPaint()
        {
            mMint = Paint("MintPaint", C(134, 208, 190), 0f, 0.6f, "wear");
            mSky = Paint("SkyPaint", C(92, 170, 206), 0f, 0.65f, "wear");
            mGrape = Paint("GrapePaint", C(104, 66, 140), 0.05f, 0.6f, "wear");
            mDummy = Paint("ShopDummy", C(232, 214, 196), 0f, 0.55f);
            mTint = MakeMaterial("TintedGlass", Shader.Find("OrbitalJanitors/UnlitBlend"));
            mTint.color = new Color(0.16f, 0.5f, 0.5f, 0.12f);
            mTint.SetFloat("_Dst", 10f);
            mSkylight = MakeMaterial("Skylight", Shader.Find("OrbitalJanitors/DirtyGlass"));
            mSkylight.SetVector("_Runs", new Vector4(1.9f, 1.7f, 0f, 0f)); // nothing runs down a ceiling
        }

        /// <summary>Something printed that lights up when there is power. It gets dirty either way. `p` is the prop itself.</summary>
        static void Lit(Transform p, Vector3 at, Vector2 size, string pic, float power = 1.1f, Vector3 euler = default)
        {
            Card("Print", p, at, size, Picture(pic, 0.5f), euler);
            neons.Add(Card("Lit " + pic, Keep(p), at + Quaternion.Euler(euler) * Vector3.back * 0.004f, size, Glow("Lit_" + pic, Color.white, power, Tex(pic)), euler));
        }

        // ---------------- The hall ----------------

        /// <summary>The sign over a shop, against its wall.</summary>
        static void ShopSign(string pic, Vector3 at, float yaw) => Prop("Shop sign", at, yaw, p =>
        {
            Box("Back", p, new Vector3(0f, 0f, -0.06f), new Vector3(3.54f, 0.84f, 0.12f), mChar, 0.04f);
            Lit(p, new Vector3(0f, 0f, -0.124f), V(3.4f, 0.72f), "front_" + pic, 1.05f);
            foreach (int k in Both) for (int i = 0; i < 9; i++) Part(PrimitiveType.Sphere, "Bulb", p, new Vector3((i - 4) * 0.42f, k * 0.39f, -0.13f), Vector3.one * 0.05f, mBrass);
        });

        /// <summary>
        /// An escalator that gave up, going up towards +Z: `rise` high, `run` long and 2 m wide, starting at `at`.
        /// It is a perfectly good staircase now.
        /// </summary>
        static void Escalator(Vector3 at, float rise, float run)
        {
            const int n = 17;
            var slope = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
            float along = Mathf.Sqrt(rise * rise + run * run);
            var mid = new Vector3(0f, rise / 2f, run / 2f);
            Prop("Escalator", at, 0f, p =>
            {
                for (int i = 0; i < n; i++)
                {
                    float y = (i + 1) * rise / n, z = (i + 0.5f) * run / n;
                    Box("Step", p, new Vector3(0f, y - 0.16f, z), new Vector3(1.4f, 0.32f, run / n + 0.004f), mSteel, 0.012f);
                    Box("Lip", p, new Vector3(0f, y + 0.002f, z - run / n / 2f + 0.03f), new Vector3(1.4f, 0.012f, 0.05f), mYellow, 0.004f);
                    for (int k = 0; k < 6; k++) Box("Groove", p, new Vector3(-0.575f + k * 0.23f, y + 0.002f, z + 0.03f), new Vector3(0.05f, 0.012f, run / n - 0.12f), mChar, 0.004f);
                }
                foreach (int k in Both)
                {
                    Box("Side", p, mid + new Vector3(k * 0.84f, -0.02f, 0f), new Vector3(0.24f, 0.62f, along + 0.1f), k < 0 ? mTeal : mPink, 0.04f, slope.eulerAngles);
                    Box("Deck", p, mid + new Vector3(k * 0.84f, 0f, 0f) + slope * Vector3.up * 0.3f, new Vector3(0.26f, 0.05f, along + 0.1f), mBrass, 0.015f, slope.eulerAngles);
                    Box("Panel", p, mid + new Vector3(k * 0.84f, 0f, 0f) + slope * Vector3.up * 0.62f, new Vector3(0.035f, 0.62f, along - 0.5f), k < 0 ? mMint : mSheet, 0.01f, slope.eulerAngles);
                    // The rubber rail, which goes round the ends
                    Vector3 a = slope * new Vector3(0f, 0.98f, -along / 2f + 0.1f), b = slope * new Vector3(0f, 0.98f, along / 2f - 0.1f), x = mid + new Vector3(k * 0.84f, 0f, 0f);
                    Shape(MeshKit.Tube($"EscalatorRail{rise:0.0}", 0.055f, a + new Vector3(0f, -0.52f, 0.16f), a + new Vector3(0f, -0.3f, -0.12f), a, b, b + new Vector3(0f, -0.2f, 0.22f), b + new Vector3(0f, -0.5f, 0.1f)), "Rail", p, x, mRubber);
                    Solid("RailSolid", p, x + slope * Vector3.up * 0.45f, new Vector3(0.24f, 1f, along - 0.2f)).transform.localRotation = slope;
                }
                Box("Plate", p, new Vector3(0f, 0.012f, -0.22f), new Vector3(1.44f, 0.03f, 0.46f), mSteel, 0.01f);
                Box("Belly", p, mid + slope * Vector3.down * 0.42f, new Vector3(1.7f, 0.18f, along - 0.2f), mChar, 0.04f, slope.eulerAngles);
                Solid("Ramp", p, mid - slope * new Vector3(0f, 0.2f, 0f), new Vector3(1.9f, 0.4f, along + 0.1f)).transform.localRotation = slope;
                for (int i = 1; i < 6; i++) Solid("Under", p, new Vector3(0f, rise * i / 12f - 0.1f, run * (i + 0.5f) / 6f), new Vector3(1.9f, rise * i / 6f - 0.2f, run / 6f));
            });
        }

        /// <summary>A glass railing along x, `w` long, standing on `at`. 1.1 m high, so a good jump clears it.</summary>
        static void GlassRail(Vector3 at, float w, float yaw = 0f) => Prop("Glass railing", at, yaw, p =>
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.5f));
            Rod("Rail", p, new Vector3(-w / 2f, 1.05f, 0f), new Vector3(w / 2f, 1.05f, 0f), 0.045f, mBrass);
            Box("Foot", p, new Vector3(0f, 0.06f, 0f), new Vector3(w, 0.12f, 0.1f), mPink, 0.02f);
            for (int i = 0; i <= n; i++) Box("Post", p, new Vector3(-w / 2f + 0.04f + i * (w - 0.08f) / n, 0.53f, 0f), new Vector3(0.07f, 1.04f, 0.09f), mBrass, 0.02f);
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2f + (i + 0.5f) * w / n;
                Card("Pane", p, new Vector3(x, 0.57f, 0f), V(w / n - 0.12f, 0.8f), mTint, Vector3.zero);
                Box("Band", p, new Vector3(x, 0.78f, 0f), new Vector3(w / n - 0.1f, 0.05f, 0.02f), mTeal, 0.006f);
            }
            Solid("RailSolid", p, new Vector3(0f, 0.55f, 0f), new Vector3(w, 1.1f, 0.12f));
        });

        /// <summary>A lamp shaped like a flying saucer, which flies. `at` is the middle of its flat top, and you can stand on it.</summary>
        static void Saucer(Vector3 at, float r, Material hull)
        {
            Prop("Flying saucer lamp", at, 0f, p =>
            {
                Shape(MeshKit.SmoothLathe($"SaucerHull{r:0.0}", V(0.3f * r, -0.36f), V(0.62f * r, -0.28f), V(0.96f * r, -0.14f), V(r, -0.08f), V(0.94f * r, -0.03f), V(0.8f * r, -0.012f)), "Hull", p, Vector3.zero, hull);
                Shape(MeshKit.Lathe($"SaucerTop{r:0.0}", V(0.82f * r, -0.02f), V(0.8f * r, 0f), V(0, 0f)), "Top", p, Vector3.zero, mMarble);
                Shape(MeshKit.Lathe($"SaucerRing{r:0.0}", V(0.56f * r, -0.01f), V(0.56f * r, 0.008f), V(0.48f * r, 0.008f), V(0.48f * r, -0.01f)), "Mark", p, Vector3.zero, mOrange);
                Shape(MeshKit.Torus(r, 0.03f), "Rim", p, new Vector3(0f, -0.08f, 0f), mBrass);
                for (int i = 0; i < 10; i++) Part(PrimitiveType.Sphere, "Rivet", p, Quaternion.Euler(0f, i * 36f, 0f) * new Vector3(0f, -0.2f, 0.83f * r), Vector3.one * 0.09f, i % 2 == 0 ? mYellow : mBrass);
                foreach (float turn in new[] { 0f, 45f }) Solid("Stand", p, new Vector3(0f, -0.1f, 0f), new Vector3(1.5f * r, 0.2f, 1.5f * r)).transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            });
            lamps.Add(Shape(MeshKit.SmoothLathe($"SaucerLamp{r:0.0}", V(0, -0.24f), V(0.2f * r, -0.2f), V(0.3f * r, -0.08f), V(0.32f * r, 0f)), "SaucerLamp", dressing, at + Vector3.down * 0.34f, mLampWarm).GetComponent<Renderer>());
            Neon(MeshKit.Torus(0.72f * r, 0.022f), dressing, at + Vector3.down * 0.3f, mNeonBlue);
        }

        /// <summary>The information desk: a square of counters under a flat roof. The way in is at the back (+Z).</summary>
        static void Kiosk(Vector3 at) => Prop("Information desk", at, 0f, p =>
        {
            void Side(float x, float z, float yaw, float w, Material m)
            {
                var t = Pivot("Side", p, new Vector3(x, 0f, z));
                t.localRotation = Quaternion.Euler(0f, yaw, 0f);
                Box("Body", t, new Vector3(0f, 0.46f, 0f), new Vector3(w, 0.88f, 0.4f), m, 0.03f, solid: true);
                Box("Top", t, new Vector3(0f, 0.94f, 0f), new Vector3(w + 0.1f, 0.07f, 0.54f), mShell, 0.025f);
                Box("Kick", t, new Vector3(0f, 0.06f, -0.03f), new Vector3(w - 0.04f, 0.12f, 0.4f), mChar, 0.02f);
                for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.17f, 0.02f), "Hoop", t, new Vector3((i - 1.5f) * w / 4f, 0.52f, -0.205f), i % 2 == 0 ? mYellow : mPink, FaceForward);
            }
            Side(0f, -1f, 0f, 3f, mTeal);
            Side(-1.3f, 0.1f, 90f, 1.8f, mTeal);
            Side(1.3f, 0.1f, -90f, 1.8f, mTeal);
            foreach (int a in Both) foreach (int b in Both) Rod("Post", p, new Vector3(a * 1.36f, 0f, b * 1f), new Vector3(a * 1.36f, 2.3f, b * 1f), 0.05f, mBrass);
            Box("Roof", p, new Vector3(0f, 2.4f, 0f), new Vector3(3.4f, 0.2f, 2.7f), mSky, 0.05f, solid: true);
            foreach (int k in Both)
            {
                Card("Sign", p, new Vector3(0f, 2.62f, k * 1.28f), V(1.6f, 0.36f), Picture("sign_info"), new Vector3(0f, k > 0 ? 180f : 0f, 0f));
                Box("SignBack", p, new Vector3(0f, 2.62f, k * 1.25f), new Vector3(1.68f, 0.44f, 0.04f), mChar, 0.012f);
            }
            Mug(p, new Vector3(-0.9f, 0.975f, -1.02f), mOrange, 40f);
            for (int i = 0; i < 7; i++) Box("Leaflet", p, new Vector3(0.95f, 0.982f + i * 0.007f, -1f), new Vector3(0.2f, 0.006f, 0.28f), i % 2 == 0 ? mPaper : mMint, 0.002f, new Vector3(0f, i * 9f % 23f - 8f, 0f));
            Duck(p, new Vector3(1.3f, 0.975f, 0.3f), 0.3f, 250f);
        });

        /// <summary>A palm tree that has never needed water. `h` is how high its leaves start.</summary>
        static void Palm(Vector3 at, float h) => Prop("Plastic palm tree", at, 0f, p =>
        {
            PalmTree(p, h);
            Solid("PotSolid", p, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.5f, 1.1f));
            Solid("TrunkSolid", p, new Vector3(0.06f, h / 2f, 0f), new Vector3(0.22f, h, 0.22f));
        });

        static void PalmTree(Transform p, float h)
        {
            Shape(MeshKit.SmoothLathe("PalmPot", V(0.42f, 0), V(0.6f, 0.05f), V(0.68f, 0.3f), V(0.66f, 0.5f), V(0.56f, 0.5f), V(0.54f, 0.42f), V(0, 0.42f)), "Pot", p, Vector3.zero, mMarble);
            Shape(MeshKit.Torus(0.675f, 0.03f), "PotTrim", p, new Vector3(0f, 0.3f, 0f), mPink);
            Vector3 On(float t) => new Vector3(0.34f * t * t, 0.4f + (h - 0.4f) * t, -0.12f * t * t);
            Shape(MeshKit.Tube($"PalmTrunk{h:0.0}", 0.1f, On(0f), On(0.25f), On(0.5f), On(0.75f), On(1f)), "Trunk", p, Vector3.zero, mWood);
            int rings = Mathf.RoundToInt(h * 3.2f);
            for (int i = 1; i < rings; i++) Shape(MeshKit.Torus(0.1f, 0.022f), "Ring", p, On(i / (float)rings), mLeather);
            var leaf = MeshKit.Loft("PalmLeaf", 2f, new MeshKit.Section(0, 0.05f, 0.02f, 0), new MeshKit.Section(0.35f, 0.2f, 0.014f, 0.2f), new MeshKit.Section(0.85f, 0.22f, 0.012f, 0.24f),
                new MeshKit.Section(1.3f, 0.13f, 0.012f, 0.02f), new MeshKit.Section(1.6f, 0.02f, 0.01f, -0.3f));
            for (int i = 0; i < 9; i++) Shape(leaf, "Leaf", p, On(1f), mLeaf, new Vector3(-12f + i % 3 * 13f, i * 40f, 0f));
            for (int i = 0; i < 3; i++) Part(PrimitiveType.Sphere, "Coconut", p, On(1f) + Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, -0.08f, 0.15f), Vector3.one * 0.19f, mLeather);
        }

        static void MallBench(Vector3 at, float yaw, float w = 2f) => Loose(Prop("Bench", at, yaw, p =>
        {
            foreach (int k in Both) Box("End", p, new Vector3(k * (w / 2f - 0.16f), 0.2f, -0.3f), new Vector3(0.18f, 0.4f, 0.5f), mMarble, 0.05f);
            for (int i = 0; i < 5; i++) Box("Slat", p, new Vector3(0f, 0.43f, -0.1f - i * 0.1f), new Vector3(w, 0.045f, 0.08f), i % 2 == 0 ? mWood : mOrange, 0.015f);
            Solid("BenchSolid", p, new Vector3(0f, 0.23f, -0.3f), new Vector3(w, 0.46f, 0.52f));
        }));

        /// <summary>A notice on a stand.</summary>
        static void SignStand(Vector3 at, float yaw, string pic, float w, float h) => Loose(Prop("Notice", at, yaw, p =>
        {
            Shape(MeshKit.Lathe("NoticeFoot", V(0.24f, 0), V(0.24f, 0.03f), V(0.05f, 0.06f), V(0, 0.06f)), "Foot", p, Vector3.zero, mChar);
            Rod("Pole", p, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.05f, 0f), 0.022f, mBrass);
            Box("Board", p, new Vector3(0f, 1.05f + h / 2f, 0f), new Vector3(w + 0.06f, h + 0.06f, 0.03f), mChar, 0.01f);
            Card("Print", p, new Vector3(0f, 1.05f + h / 2f, -0.017f), V(w, h), Picture(pic), Vector3.zero);
            Solid("PoleSolid", p, new Vector3(0f, 0.7f, 0f), new Vector3(0.2f, 1.4f, 0.2f));
        }));

        static void PriceTag(Vector3 at, float yaw, int which) => SignStand(at, yaw, "price_" + which, 0.5f, 0.34f);

        /// <summary>It wants to go left. It always wants to go left.</summary>
        static void ShoppingTrolley(Vector3 at, float yaw, int seed) => Loose(Prop("Shopping trolley", at, yaw, p =>
        {
            Vector3 C0(int a, int b, float y) { float s = Mathf.InverseLerp(0.42f, 0.95f, y); return new Vector3(a * (0.2f + 0.06f * s), y, b < 0 ? -0.32f - 0.1f * s : 0.3f); }
            foreach (float y in new[] { 0.42f, 0.6f, 0.78f, 0.95f })
            {
                foreach (int a in Both) Rod("Wire", p, C0(a, -1, y), C0(a, 1, y), y > 0.9f ? 0.014f : 0.007f, mSteel);
                foreach (int b in Both) Rod("Wire", p, C0(-1, b, y), C0(1, b, y), y > 0.9f ? 0.014f : 0.007f, mSteel);
            }
            for (int i = 0; i <= 5; i++)
            {
                float t = i / 5f;
                foreach (int a in Both) Rod("Wire", p, Vector3.Lerp(C0(a, -1, 0.42f), C0(a, 1, 0.42f), t), Vector3.Lerp(C0(a, -1, 0.95f), C0(a, 1, 0.95f), t), 0.007f, mSteel);
                foreach (int b in Both) Rod("Wire", p, Vector3.Lerp(C0(-1, b, 0.42f), C0(1, b, 0.42f), t), Vector3.Lerp(C0(-1, b, 0.95f), C0(1, b, 0.95f), t), 0.007f, mSteel);
            }
            Box("Floor", p, new Vector3(0f, 0.42f, -0.01f), new Vector3(0.4f, 0.015f, 0.62f), mSteel, 0.005f);
            foreach (int a in Both)
            {
                Rod("Leg", p, new Vector3(a * 0.2f, 0.42f, 0.28f), new Vector3(a * 0.22f, 0.14f, 0.32f), 0.014f, mSteel);
                Rod("Rail", p, new Vector3(a * 0.22f, 0.14f, 0.32f), new Vector3(a * 0.22f, 0.14f, -0.4f), 0.014f, mSteel);
                Rod("Leg", p, new Vector3(a * 0.22f, 0.14f, -0.3f), new Vector3(a * 0.2f, 0.42f, -0.1f), 0.014f, mSteel);
                foreach (float z in new[] { 0.3f, -0.36f }) Part(PrimitiveType.Sphere, "Wheel", p, new Vector3(a * 0.22f, 0.055f, z), new Vector3(0.05f, 0.11f, 0.11f), mRubber).transform.localRotation = Quaternion.Euler(0f, a > 0 && z < 0f ? 55f : 0f, 0f);
                Rod("Arm", p, new Vector3(a * 0.26f, 0.95f, 0.3f), new Vector3(a * 0.26f, 1.02f, 0.42f), 0.014f, mSteel);
            }
            Rod("Handle", p, new Vector3(-0.28f, 1.02f, 0.42f), new Vector3(0.28f, 1.02f, 0.42f), 0.024f, mRedPaint);
            Material[] box = { mPink, mYellow, mMint, mOrange, mSky };
            for (int i = 0; i < 3 + seed % 3; i++) Box("Shopping", p, new Vector3((i % 2 - 0.5f) * 0.18f, 0.54f + i / 2 * 0.18f, (i % 3 - 1) * 0.17f), new Vector3(0.17f, 0.2f, 0.15f), box[(i + seed) % 5], 0.02f, new Vector3(i * 11f, i * 37f, 0f));
            if (seed % 2 == 0) Duck(p, new Vector3(0f, 0.66f, 0.1f), 0.28f, 140f);
            Solid("TrolleySolid", p, new Vector3(0f, 0.5f, -0.02f), new Vector3(0.52f, 1f, 0.8f));
        }));

        /// <summary>A rocket that small children used to sit on for one coin. It faces -X and goes nowhere.</summary>
        static void RocketRide(Vector3 at, float yaw) => Prop("Rocket ride", at, yaw, p =>
        {
            Box("Base", p, new Vector3(0f, 0.16f, 0f), new Vector3(1.5f, 0.32f, 0.8f), mGrape, 0.06f, solid: true);
            Box("Stripe", p, new Vector3(0f, 0.17f, -0.405f), new Vector3(1.3f, 0.1f, 0.02f), mYellow, 0.006f);
            Rod("Post", p, new Vector3(0f, 0.3f, 0f), new Vector3(0f, 0.62f, 0f), 0.08f, mSteel);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.1f, 0.02f), "Spring", p, new Vector3(0f, 0.36f + i * 0.06f, 0f), mBrass);
            var r = Pivot("Rocket", p, new Vector3(0f, 0.86f, 0f));
            r.localRotation = Quaternion.Euler(0f, 0f, 78f); // nose towards -X and a little up
            Shape(MeshKit.SmoothLathe("RideHull", V(0.16f, -0.72f), V(0.25f, -0.5f), V(0.29f, 0f), V(0.24f, 0.45f), V(0.12f, 0.74f), V(0, 0.86f)), "Hull", r, Vector3.zero, mSheet);
            Shape(MeshKit.SmoothLathe("RideNose", V(0.215f, 0.52f), V(0.13f, 0.74f), V(0, 0.88f)), "Nose", r, Vector3.zero, mRedPaint);
            Shape(MeshKit.Lathe("RideJet", V(0.13f, -0.72f), V(0.2f, -0.86f), V(0.17f, -0.86f), V(0, -0.76f)), "Jet", r, Vector3.zero, mChar);
            for (int i = 0; i < 3; i++) Box("Fin", r, Quaternion.Euler(0f, i * 120f + 30f, 0f) * new Vector3(0f, -0.58f, 0.32f), new Vector3(0.04f, 0.42f, 0.3f), mRedPaint, 0.018f, new Vector3(0f, i * 120f + 30f, 0f));
            Box("Saddle", p, new Vector3(0.14f, 1.15f, 0f), new Vector3(0.42f, 0.12f, 0.32f), mVelvet, 0.05f, new Vector3(0f, 0f, -12f));
            Handwheel(p, new Vector3(-0.22f, 1.36f, 0f), 0.15f, new Vector3(1f, 0.5f, 0f), mYellow);
            Box("CoinBox", p, new Vector3(0.95f, 0.5f, 0f), new Vector3(0.26f, 1f, 0.3f), mTeal, 0.04f, solid: true);
            Box("Slot", p, new Vector3(0.95f, 0.8f, -0.155f), new Vector3(0.03f, 0.1f, 0.01f), mPupil, 0.003f);
            Box("SlotPlate", p, new Vector3(0.95f, 0.8f, -0.15f), new Vector3(0.13f, 0.17f, 0.01f), mBrass, 0.004f);
            Solid("RocketSolid", p, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 0.7f, 0.5f));
        });

        // ---------------- The parking deck ----------------

        /// <summary>
        /// A small space car, 2.4 m long, nose towards -Z. `tilt` turns it over, for the walls and the ceiling;
        /// its wheels (which are not wheels) stay at `at`.
        /// </summary>
        static void SpaceCar(Vector3 at, float yaw, Material paint, bool ticket = false, Quaternion? tilt = null)
        {
            var s = Prop("Parked car", at, yaw, root =>
            {
                var p = Pivot("Tilt", root, Vector3.zero);
                p.localRotation = tilt ?? Quaternion.identity;
                CarBody(p, paint);
                if (ticket) Card("Ticket", p, new Vector3(0.12f, 0.98f, -0.53f), V(0.3f, 0.42f), Picture("parking_ticket"), new Vector3(48f, 0f, 6f));
                Solid("CarSolid", p, new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.76f, 2.3f));
                Solid("CanopySolid", p, new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.3f, 0.9f));
            });
            if (tilt == null) Loose(s);
        }

        static void CarBody(Transform p, Material paint)
        {
            Shape(MeshKit.Loft("CarBody", 3f, new MeshKit.Section(-1.2f, 0.02f, 0.02f, 0.44f), new MeshKit.Section(-1.19f, 0.4f, 0.1f, 0.44f), new MeshKit.Section(-1f, 0.54f, 0.19f, 0.46f), new MeshKit.Section(-0.3f, 0.62f, 0.25f, 0.5f),
                new MeshKit.Section(0.6f, 0.62f, 0.26f, 0.52f), new MeshKit.Section(1.02f, 0.52f, 0.2f, 0.56f), new MeshKit.Section(1.14f, 0.36f, 0.1f, 0.58f), new MeshKit.Section(1.15f, 0.02f, 0.02f, 0.58f)), "Body", p, Vector3.zero, paint);
            Shape(MeshKit.Loft("CarTrim", 3f, new MeshKit.Section(-1.17f, 0.42f, 0.045f, 0.4f), new MeshKit.Section(-0.98f, 0.565f, 0.05f, 0.4f), new MeshKit.Section(-0.3f, 0.645f, 0.05f, 0.42f), new MeshKit.Section(0.6f, 0.645f, 0.05f, 0.44f), new MeshKit.Section(1.03f, 0.54f, 0.05f, 0.48f)), "Trim", p, Vector3.zero, mChrome);
            Part(PrimitiveType.Sphere, "Canopy", p, new Vector3(0f, 0.74f, -0.02f), new Vector3(0.92f, 0.78f, 1.24f), mVisor);
            Shape(MeshKit.Torus(0.5f, 0.026f), "CanopyRim", p, new Vector3(0f, 0.735f, -0.02f), mChrome).transform.localScale = new Vector3(0.92f, 1f, 1.24f);
            foreach (int k in Both)
            {
                Shape(MeshKit.SmoothLathe("CarPod", V(0.06f, 0), V(0.17f, 0.03f), V(0.2f, 0.1f), V(0.13f, 0.2f)), "Pod", p, new Vector3(k * 0.42f, 0.02f, -0.66f), mChar);
                Shape(MeshKit.SmoothLathe("CarPod", V(0.06f, 0), V(0.17f, 0.03f), V(0.2f, 0.1f), V(0.13f, 0.2f)), "Pod", p, new Vector3(k * 0.42f, 0.02f, 0.66f), mChar);
                Rod("Strut", p, new Vector3(k * 0.42f, 0.16f, -0.66f), new Vector3(k * 0.36f, 0.4f, -0.62f), 0.05f, mSteel);
                Rod("Strut", p, new Vector3(k * 0.42f, 0.16f, 0.66f), new Vector3(k * 0.36f, 0.42f, 0.62f), 0.05f, mSteel);
                Shape(MeshKit.Lathe("CarLight", V(0.1f, 0), V(0.105f, 0.05f), V(0.085f, 0.06f), V(0, 0.09f)), "Headlight", p, new Vector3(k * 0.32f, 0.5f, -1.1f), mSheet, new Vector3(-90f, 0f, 0f));
                Shape(MeshKit.Torus(0.1f, 0.016f), "HeadlightRim", p, new Vector3(k * 0.32f, 0.5f, -1.12f), mChrome, FaceForward);
                Box("Fin", p, new Vector3(k * 0.5f, 0.84f, 0.9f), new Vector3(0.05f, 0.34f, 0.56f), paint, 0.022f, new Vector3(-16f, 0f, k * -12f));
                Shape(MeshKit.SmoothLathe("CarJet", V(0.09f, 0), V(0.13f, 0.1f), V(0.15f, 0.24f), V(0.12f, 0.24f), V(0, 0.12f)), "Jet", p, new Vector3(k * 0.24f, 0.56f, 1.06f), mSteel, FaceForward);
                Part(PrimitiveType.Sphere, "TailLight", p, new Vector3(k * 0.5f, 0.68f, 1.12f), Vector3.one * 0.09f, mRedPaint);
            }
            Rod("Aerial", p, new Vector3(0.3f, 0.7f, 0.9f), new Vector3(0.34f, 1.42f, 1.06f), 0.008f, mSteel);
            Part(PrimitiveType.Sphere, "Bobble", p, new Vector3(0.34f, 1.43f, 1.06f), Vector3.one * 0.08f, mYellow);
        }

        // ---------------- The arcade ----------------

        static void ArcadeCabinet(Vector3 at, float yaw, int which) => Prop("Arcade machine", at, yaw, p =>
        {
            Material[] paint = { mSky, mOrange, mTeal, mPlumPaint };
            var m = paint[which % 4];
            Box("Body", p, new Vector3(0f, 0.5f, -0.4f), new Vector3(0.68f, 0.96f, 0.7f), mChar, 0.02f);
            Box("Back", p, new Vector3(0f, 1.42f, -0.2f), new Vector3(0.68f, 0.94f, 0.36f), mChar, 0.02f);
            foreach (int k in Both)
            {
                Box("Side", p, new Vector3(k * 0.36f, 0.5f, -0.42f), new Vector3(0.05f, 1f, 0.8f), m, 0.015f);
                Box("SideTop", p, new Vector3(k * 0.36f, 1.45f, -0.27f), new Vector3(0.05f, 0.98f, 0.5f), m, 0.015f);
                Box("Slash", p, new Vector3(k * 0.388f, 0.9f, -0.4f), new Vector3(0.008f, 0.1f, 0.8f), mYellow, 0.003f, new Vector3(-32f, 0f, 0f));
            }
            Box("Marquee", p, new Vector3(0f, 1.82f, -0.4f), new Vector3(0.68f, 0.22f, 0.2f), mChar, 0.02f);
            Lit(p, new Vector3(0f, 1.82f, -0.503f), V(0.64f, 0.17f), $"marquee_{which % 4}", 1.3f);
            Box("Bezel", p, new Vector3(0f, 1.4f, -0.42f), new Vector3(0.66f, 0.56f, 0.04f), mRubber, 0.01f, new Vector3(14f, 0f, 0f));
            var q = Quaternion.Euler(14f, 0f, 0f);
            Lit(p, new Vector3(0f, 1.4f, -0.42f) + q * new Vector3(0f, 0f, -0.023f), V(0.56f, 0.42f), $"game_{which % 4}", 1.25f, new Vector3(14f, 0f, 0f));
            Box("Controls", p, new Vector3(0f, 1.02f, -0.66f), new Vector3(0.68f, 0.07f, 0.36f), m, 0.02f, new Vector3(-10f, 0f, 0f));
            Rod("Stick", p, new Vector3(-0.17f, 1.05f, -0.68f), new Vector3(-0.16f, 1.16f, -0.69f), 0.011f, mSteel);
            Part(PrimitiveType.Sphere, "Ball", p, new Vector3(-0.16f, 1.18f, -0.69f), Vector3.one * 0.065f, mRedPaint);
            for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, "Button", p, new Vector3(0.05f + i % 2 * 0.1f + i / 2 * 0.03f, 1.065f + (i / 2) * 0.012f, -0.72f + i / 2 * 0.09f), new Vector3(0.05f, 0.03f, 0.05f), i % 2 == 0 ? mYellow : mPink);
            Box("CoinDoor", p, new Vector3(0f, 0.5f, -0.755f), new Vector3(0.34f, 0.42f, 0.02f), mSteel, 0.01f);
            foreach (int k in Both) Box("Slot", p, new Vector3(k * 0.07f, 0.58f, -0.768f), new Vector3(0.05f, 0.08f, 0.01f), mRedPaint, 0.004f);
            Solid("CabinetSolid", p, new Vector3(0f, 0.95f, -0.4f), new Vector3(0.76f, 1.9f, 0.76f));
        });

        /// <summary>A glass box of prizes. The claw itself belongs to a secret, which hangs it inside.</summary>
        static void ClawMachine(Vector3 at, float yaw) => Prop("Claw machine", at, yaw, p =>
        {
            Box("Base", p, new Vector3(0f, 0.42f, -0.55f), new Vector3(1.24f, 0.84f, 1.04f), mPink, 0.05f, solid: true);
            Box("Tray", p, new Vector3(0f, 0.86f, -0.55f), new Vector3(1.24f, 0.06f, 1.04f), mBrass, 0.02f);
            foreach (int a in Both) foreach (float z in new[] { -0.07f, -1.03f }) Rod("Post", p, new Vector3(a * 0.58f, 0.86f, z), new Vector3(a * 0.58f, 1.98f, z), 0.035f, mBrass);
            Box("Head", p, new Vector3(0f, 2.12f, -0.55f), new Vector3(1.26f, 0.3f, 1.06f), mPink, 0.05f);
            Lit(p, new Vector3(0f, 2.12f, -1.085f), V(1.1f, 0.264f), "claw_sign", 1.2f);
            Card("Pane", p, new Vector3(0f, 1.42f, -1.03f), V(1.14f, 1.1f), mTint, Vector3.zero);
            foreach (int a in Both) Card("Pane", p, new Vector3(a * 0.58f, 1.42f, -0.55f), V(0.94f, 1.1f), mTint, new Vector3(0f, 90f, 0f));
            Box("BackPanel", p, new Vector3(0f, 1.42f, -0.05f), new Vector3(1.14f, 1.12f, 0.03f), mGrape, 0.01f);
            Rod("Track", p, new Vector3(-0.56f, 1.93f, -0.55f), new Vector3(0.56f, 1.93f, -0.55f), 0.02f, mSteel);
            Material[] fur = { mWood, mTeal, mYellow, mLeaf, mOrange, mSky };
            for (int i = 0; i < 11; i++)
            {
                var c = new Vector3(-0.44f + i % 5 * 0.22f, 0.88f + (i % 3 == 0 ? 0.07f : 0f), -0.84f + i / 5 * 0.3f + i % 2 * 0.06f);
                if (i % 3 == 1) Duck(p, c, 0.27f, i * 50f);
                else Teddy(p, c, i * 63f, 0.6f, fur[i % 6], mPaper);
            }
            Box("Controls", p, new Vector3(0f, 0.86f, -1.14f), new Vector3(0.7f, 0.08f, 0.2f), mChar, 0.025f);
            Rod("Stick", p, new Vector3(-0.18f, 0.9f, -1.15f), new Vector3(-0.17f, 1.02f, -1.16f), 0.012f, mSteel);
            Part(PrimitiveType.Sphere, "Ball", p, new Vector3(-0.17f, 1.04f, -1.16f), Vector3.one * 0.07f, mYellow);
            Part(PrimitiveType.Sphere, "Button", p, new Vector3(0.18f, 0.91f, -1.15f), new Vector3(0.12f, 0.06f, 0.12f), mRedPaint);
            Box("Chute", p, new Vector3(0.34f, 0.36f, -1.075f), new Vector3(0.36f, 0.34f, 0.02f), mPupil, 0.01f);
            Solid("GlassSolid", p, new Vector3(0f, 1.5f, -0.55f), new Vector3(1.2f, 1.4f, 1f));
        });

        /// <summary>The claw, holding nothing. Hangs down from `p`.</summary>
        static void Claw(Transform p)
        {
            Box("Carriage", p, new Vector3(0f, 0.02f, 0f), new Vector3(0.16f, 0.07f, 0.12f), mSteel, 0.02f);
            Rod("Cable", p, Vector3.zero, new Vector3(0f, -0.3f, 0f), 0.008f, mRubber);
            Shape(MeshKit.SmoothLathe("ClawHub", V(0.02f, 0.08f), V(0.055f, 0.05f), V(0.06f, 0f), V(0, -0.02f)), "Hub", p, new Vector3(0f, -0.36f, 0f), mChrome);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f, 0f);
                Shape(MeshKit.Tube("ClawFinger" + i, 0.012f, q * new Vector3(0f, -0.36f, 0.04f), q * new Vector3(0f, -0.4f, 0.13f), q * new Vector3(0f, -0.5f, 0.13f), q * new Vector3(0f, -0.57f, 0.05f)), "Finger", p, Vector3.zero, mChrome);
            }
        }

        /// <summary>A table for knocking a puck about, 2.2 m long, along x.</summary>
        static void HockeyTable(Vector3 at, float yaw) => Prop("Air hockey table", at, yaw, p =>
        {
            Box("Bed", p, new Vector3(0f, 0.72f, 0f), new Vector3(2.2f, 0.16f, 1.15f), mGrape, 0.04f, solid: true);
            Box("Ice", p, new Vector3(0f, 0.805f, 0f), new Vector3(2.02f, 0.012f, 0.98f), mSheet, 0.005f);
            Box("Line", p, new Vector3(0f, 0.813f, 0f), new Vector3(0.03f, 0.006f, 0.98f), mRedPaint, 0.002f);
            Shape(MeshKit.Torus(0.2f, 0.009f), "Circle", p, new Vector3(0f, 0.812f, 0f), mSky);
            foreach (int k in Both)
            {
                Box("Rail", p, new Vector3(0f, 0.84f, k * 0.54f), new Vector3(2.2f, 0.08f, 0.08f), mNeonOff, 0.02f);
                Box("EndRail", p, new Vector3(k * 1.07f, 0.84f, 0f), new Vector3(0.08f, 0.08f, 1.15f), mNeonOff, 0.02f);
                Box("Goal", p, new Vector3(k * 1.03f, 0.83f, 0f), new Vector3(0.02f, 0.05f, 0.36f), mPupil, 0.004f);
                Shape(MeshKit.SmoothLathe("Mallet", V(0.075f, 0), V(0.08f, 0.02f), V(0.06f, 0.035f), V(0.024f, 0.045f), V(0.026f, 0.1f), V(0, 0.11f)), "Mallet", p, new Vector3(k * 0.62f, 0.812f, k * 0.17f), k < 0 ? mOrange : mTeal);
                foreach (int j in Both) Box("Leg", p, new Vector3(k * 0.86f, 0.33f, j * 0.38f), new Vector3(0.13f, 0.66f, 0.13f), mChar, 0.03f);
            }
            Shape(MeshKit.Lathe("Puck", V(0.045f, 0), V(0.045f, 0.012f), V(0, 0.012f)), "Puck", p, new Vector3(0.28f, 0.812f, -0.24f), mYellow);
            Solid("LegSolid", p, new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 0.7f, 0.9f));
        });

        static Material mNeonOff => Paint("NeonPlastic", C(255, 120, 180), 0f, 0.8f);

        // ---------------- The cinema ----------------

        /// <summary>`n` seats in a row along x. They face -Z.</summary>
        static void CinemaSeats(Vector3 at, float yaw, int n) => Prop("Cinema seats", at, yaw, p =>
        {
            const float w = 0.62f;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * w;
                bool up = (i * 5 + n) % 3 != 0; // most of them have folded themselves up
                Box("Seat", p, up ? new Vector3(x, 0.6f, -0.2f) : new Vector3(x, 0.44f, -0.34f), up ? new Vector3(0.5f, 0.46f, 0.13f) : new Vector3(0.5f, 0.13f, 0.48f), mVelvet, 0.055f, new Vector3(up ? -8f : 0f, 0f, 0f));
                Box("Back", p, new Vector3(x, 0.8f, -0.04f), new Vector3(0.52f, 0.74f, 0.13f), mVelvet, 0.06f, new Vector3(8f, 0f, 0f));
                Box("Number", p, new Vector3(x, 1.0f, 0.06f), new Vector3(0.09f, 0.06f, 0.012f), mBrass, 0.004f, new Vector3(8f, 0f, 0f));
            }
            for (int i = 0; i <= n; i++)
            {
                float x = (i - n / 2f) * w;
                Box("Side", p, new Vector3(x, 0.32f, -0.22f), new Vector3(0.05f, 0.64f, 0.34f), mPlumPaint, 0.018f);
                Box("Arm", p, new Vector3(x, 0.66f, -0.28f), new Vector3(0.075f, 0.05f, 0.44f), mWood, 0.02f);
                if (i % 2 == 1) Shape(MeshKit.Lathe("CupHolder", V(0.045f, 0), V(0.05f, 0.03f), V(0.036f, 0.03f), V(0, 0.01f)), "Cup", p, new Vector3(x, 0.68f, -0.42f), mBrass);
            }
            Solid("SeatSolid", p, new Vector3(0f, 0.55f, -0.18f), new Vector3(n * w, 1.1f, 0.42f));
        });

        static void PopcornMachine(Vector3 at, float yaw) => Prop("Popcorn machine", at, yaw, p =>
        {
            Box("Cart", p, new Vector3(0f, 0.5f, -0.36f), new Vector3(0.84f, 0.76f, 0.6f), mRedPaint, 0.04f);
            for (int i = 0; i < 5; i++) Box("Stripe", p, new Vector3(-0.32f + i * 0.16f, 0.5f, -0.664f), new Vector3(0.07f, 0.68f, 0.01f), mSheet, 0.004f);
            foreach (int k in Both)
            {
                Shape(MeshKit.Torus(0.26f, 0.025f), "Wheel", p, new Vector3(k * 0.46f, 0.28f, -0.4f), mBrass, new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 4; i++) { var d = Quaternion.Euler(i * 45f, 0f, 0f) * Vector3.up * 0.25f; Rod("Spoke", p, new Vector3(k * 0.46f, 0.28f, -0.4f) - d, new Vector3(k * 0.46f, 0.28f, -0.4f) + d, 0.01f, mBrass); }
                foreach (float z in new[] { -0.1f, -0.62f }) Rod("Post", p, new Vector3(k * 0.37f, 0.88f, z), new Vector3(k * 0.37f, 1.6f, z), 0.022f, mBrass);
            }
            var rnd = new System.Random(5);
            float R(float a) => ((float)rnd.NextDouble() - 0.5f) * a;
            for (int i = 0; i < 46; i++) Part(PrimitiveType.Sphere, "Popcorn", p, new Vector3(R(0.62f), 0.92f + (float)rnd.NextDouble() * 0.22f, -0.36f + R(0.42f)), Vector3.one * (0.06f + 0.05f * (float)rnd.NextDouble()), i % 4 == 0 ? mNoodle : mPaper);
            Shape(MeshKit.SmoothLathe("Kettle", V(0.1f, 0), V(0.14f, 0.03f), V(0.14f, 0.14f), V(0.05f, 0.18f), V(0, 0.18f)), "Kettle", p, new Vector3(0f, 1.3f, -0.36f), mChrome, new Vector3(0f, 0f, 24f));
            Card("Pane", p, new Vector3(0f, 1.24f, -0.63f), V(0.72f, 0.7f), mTint, Vector3.zero);
            Box("Roof", p, new Vector3(0f, 1.66f, -0.36f), new Vector3(0.94f, 0.14f, 0.7f), mRedPaint, 0.04f);
            Shape(MeshKit.SmoothLathe("PopcornTop", V(0.2f, 0), V(0.12f, 0.1f), V(0.03f, 0.14f), V(0.05f, 0.19f), V(0, 0.23f)), "Top", p, new Vector3(0f, 1.72f, -0.36f), mBrass);
            Solid("CartSolid", p, new Vector3(0f, 0.85f, -0.36f), new Vector3(0.95f, 1.7f, 0.62f));
        });

        /// <summary>A film projector on legs, pointing towards -Z.</summary>
        static void Projector(Vector3 at, float yaw) => Prop("Film projector", at, yaw, p =>
        {
            for (int i = 0; i < 3; i++) Rod("Leg", p, new Vector3(0f, 0.96f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, 0f, 0.42f), 0.025f, mBrass);
            Box("Body", p, new Vector3(0f, 1.14f, 0f), new Vector3(0.28f, 0.4f, 0.56f), mTeal, 0.05f);
            Shape(MeshKit.Lathe("ProjectorLens", V(0.05f, 0), V(0.06f, 0.14f), V(0.08f, 0.16f), V(0.08f, 0.22f), V(0.06f, 0.22f), V(0, 0.18f)), "Lens", p, new Vector3(0f, 1.16f, -0.27f), mChrome, new Vector3(-90f, 0f, 0f));
            foreach (int k in Both)
            {
                var c = new Vector3(0.02f, 1.52f + (k > 0 ? 0.12f : 0f), k * 0.24f);
                Shape(MeshKit.Torus(0.21f, 0.014f), "Reel", p, c, mBrass, new Vector3(0f, 0f, 90f));
                Shape(MeshKit.Lathe("FilmRoll", V(0.15f, -0.02f), V(0.15f, 0.02f), V(0, 0.02f)), "Film", p, c + Vector3.left * 0.01f, mPupil, new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 3; i++) { var d = Quaternion.Euler(i * 60f, 0f, 0f) * Vector3.up * 0.2f; Rod("Spoke", p, c - d, c + d, 0.012f, mBrass); }
            }
            Shape(MeshKit.Tube("ProjectorCrank", 0.014f, new Vector3(0.14f, 1.1f, 0.1f), new Vector3(0.22f, 1.1f, 0.1f), new Vector3(0.22f, 0.98f, 0.1f), new Vector3(0.3f, 0.98f, 0.1f)), "Crank", p, Vector3.zero, mRedPaint);
            Solid("ProjectorSolid", p, new Vector3(0f, 0.8f, 0f), new Vector3(0.4f, 1.6f, 0.6f));
        });

        // ---------------- The suit shop ----------------

        /// <summary>A tailor's dummy in one of the costumes that the box monster sells. It faces -Z.</summary>
        static void Mannequin(Vector3 at, float yaw, Action<Transform, Transform> costume) => Prop("Shop dummy", at, yaw, p =>
        {
            Shape(MeshKit.Lathe("DummyFoot", V(0.3f, 0), V(0.3f, 0.03f), V(0.05f, 0.05f), V(0, 0.05f)), "Foot", p, Vector3.zero, mBrass);
            var b = Pivot("Body", p, Vector3.up * 0.03f);
            b.localRotation = Quaternion.Euler(0f, 180f, 0f); // costumes are made facing +Z
            Rod("Pole", b, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.7f, 0f), 0.022f, mBrass);
            Squash(Shape(MeshKit.SmoothLathe("DummyTorso", V(0, 0.64f), V(0.15f, 0.66f), V(0.21f, 0.74f), V(0.245f, 0.86f), V(0.25f, 0.98f), V(0.235f, 1.12f), V(0.2f, 1.24f), V(0.1f, 1.33f), V(0.07f, 1.4f), V(0, 1.42f)), "Torso", b, Vector3.zero, mDummy), 1f, 1f, 0.86f);
            foreach (int k in Both)
            {
                Shape(MeshKit.Capsule(0.055f, 0.52f), "Arm", b, new Vector3(k * 0.29f, 1f, 0f), mDummy, new Vector3(0f, 0f, k * 10f));
                Part(PrimitiveType.Sphere, "Hand", b, new Vector3(k * 0.335f, 0.72f, 0f), new Vector3(0.1f, 0.14f, 0.08f), mDummy);
                Shape(MeshKit.Capsule(0.08f, 0.62f), "Leg", b, new Vector3(k * 0.11f, 0.38f, 0f), mDummy, new Vector3(0f, 0f, k * 2f));
            }
            Part(PrimitiveType.Sphere, "Head", b, new Vector3(0f, 1.6f, 0f), new Vector3(0.36f, 0.42f, 0.38f), mDummy);
            costume(b, Pivot("Hat", b, new Vector3(0f, 1.595f, 0.005f)));
            Solid("DummySolid", p, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.5f));
        });

        /// <summary>A rail of boiler suits along x, `w` long.</summary>
        static void SuitRail(Vector3 at, float yaw, float w) => Loose(Prop("Rail of suits", at, yaw, p =>
        {
            Rod("Rail", p, new Vector3(-w / 2f, 1.62f, -0.4f), new Vector3(w / 2f, 1.62f, -0.4f), 0.022f, mBrass);
            foreach (int k in Both)
            {
                Rod("Post", p, new Vector3(k * w / 2f, 0.06f, -0.4f), new Vector3(k * w / 2f, 1.66f, -0.4f), 0.026f, mBrass);
                Rod("Foot", p, new Vector3(k * w / 2f, 0.05f, -0.1f), new Vector3(k * w / 2f, 0.05f, -0.7f), 0.026f, mBrass);
                Solid("PostSolid", p, new Vector3(k * w / 2f, 0.8f, -0.4f), new Vector3(0.1f, 1.6f, 0.6f));
            }
            Material[] cloth = { mSuit, mCloth, mVelvet2, mAqua, mVelvet, mSheet, mTowel };
            int n = Mathf.RoundToInt(w / 0.24f);
            for (int i = 0; i < n; i++)
            {
                var s = Pivot("Suit", p, new Vector3(-w / 2f + (i + 0.5f) * w / n, 1.62f, -0.4f));
                s.localRotation = Quaternion.Euler(0f, 90f + (i * 7 % 5 - 2) * 6f, 0f);
                Shape(MeshKit.Tube("HangerHook", 0.006f, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.02f, 0f), new Vector3(0.02f, 0.03f, 0f), new Vector3(-0.02f, 0.03f, 0f)), "Hook", s, Vector3.zero, mSteel);
                var m = cloth[i * 3 % 7];
                Box("Chest", s, new Vector3(0f, -0.36f, 0f), new Vector3(0.44f, 0.52f, 0.12f), m, 0.055f);
                foreach (int k in Both)
                {
                    Shape(MeshKit.Capsule(0.055f, 0.6f), "Sleeve", s, new Vector3(k * 0.25f, -0.42f, 0f), m, new Vector3(0f, 0f, k * 9f));
                    Shape(MeshKit.Capsule(0.075f, 0.68f), "Trouser", s, new Vector3(k * 0.1f, -0.88f, 0f), m, new Vector3(0f, 0f, k * 2f));
                }
                Box("Label", s, new Vector3(0.12f, -0.3f, -0.064f), new Vector3(0.07f, 0.04f, 0.008f), mYellow, 0.003f);
            }
            Solid("SuitSolid", p, new Vector3(0f, 0.95f, -0.4f), new Vector3(w, 1.2f, 0.36f));
        }));

        static void FullMirror(Vector3 at, float yaw) => Prop("Tall mirror", at, yaw, p =>
        {
            Box("Frame", p, new Vector3(0f, 1.15f, -0.03f), new Vector3(1.1f, 2f, 0.05f), Gold, 0.02f);
            Box("Glass", p, new Vector3(0f, 1.15f, -0.052f), new Vector3(0.94f, 1.84f, 0.02f), mChrome, 0.008f);
            for (int i = 0; i < 5; i++) foreach (int k in Both) Part(PrimitiveType.Sphere, "Bulb", p, new Vector3(k * 0.51f, 0.4f + i * 0.375f, -0.07f), Vector3.one * 0.075f, mSheet);
        });

        /// <summary>A changing room against a wall. The front is a curtain that is half drawn, so you can walk in on the right.</summary>
        static void ChangingRoom(Vector3 at, float yaw) => Prop("Changing room", at, yaw, p =>
        {
            foreach (int k in Both) Box("Side", p, new Vector3(k * 0.86f, 1.1f, -0.75f), new Vector3(0.06f, 2.1f, 1.5f), mWood, 0.02f, solid: true);
            Box("Crown", p, new Vector3(0f, 2.18f, -1.46f), new Vector3(1.86f, 0.12f, 0.1f), Gold, 0.03f);
            Rod("CurtainRail", p, new Vector3(-0.84f, 2.06f, -1.42f), new Vector3(0.84f, 2.06f, -1.42f), 0.02f, mBrass);
            for (int i = 0; i < 5; i++) Shape(MeshKit.SmoothLathe("ChangingCurtain", V(0.09f, 0), V(0.075f, 0.8f), V(0.06f, 1.5f), V(0.05f, 1.92f)), "Fold", p, new Vector3(0.76f - i * 0.14f, 0.1f, -1.42f), i % 2 == 0 ? mVelvet : mPlumPaint);
            Box("Bench", p, new Vector3(0f, 0.44f, -0.22f), new Vector3(1.64f, 0.06f, 0.4f), mWood, 0.02f, solid: true);
            foreach (int k in Both) Box("BenchLeg", p, new Vector3(k * 0.7f, 0.21f, -0.22f), new Vector3(0.06f, 0.42f, 0.34f), mBrass, 0.015f);
            for (int i = 0; i < 3; i++) Rod("Peg", p, new Vector3(-0.5f + i * 0.5f, 1.7f, 0f), new Vector3(-0.5f + i * 0.5f, 1.75f, -0.12f), 0.016f, mBrass);
            Solid("CurtainSolid", p, new Vector3(0.48f, 1.05f, -1.42f), new Vector3(0.72f, 2.1f, 0.12f));
        });

        // ---------------- Things to find ----------------

        /// <summary>A gold coin with a duck on it, 26 cm across. It stands on its edge, or lies flat.</summary>
        static void LoyaltyToken(Transform p, float s = 1f, bool lying = false)
        {
            var t = Pivot("Token", p, new Vector3(0f, (lying ? 0.018f : 0.128f) * s, 0f));
            t.localRotation = Quaternion.Euler(lying ? 0f : 82f, 0f, 0f); // leaning back a touch
            t.localScale = Vector3.one * s;
            Shape(MeshKit.Lathe("TokenDisc", V(0, -0.011f), V(0.112f, -0.011f), V(0.112f, 0.011f), V(0, 0.011f)), "Disc", t, Vector3.zero, Gold);
            Shape(MeshKit.Torus(0.118f, 0.014f), "Rim", t, Vector3.zero, Gold);
            foreach (int f in Both)
            {
                float y = f * 0.012f;
                Part(PrimitiveType.Sphere, "Body", t, new Vector3(-0.012f, y, -0.026f), new Vector3(0.108f, 0.014f, 0.07f), mBrass);
                Part(PrimitiveType.Sphere, "Head", t, new Vector3(0.03f, y, 0.03f), new Vector3(0.056f, 0.018f, 0.056f), mBrass);
                Part(PrimitiveType.Sphere, "Bill", t, new Vector3(0.064f, y, 0.026f), new Vector3(0.034f, 0.014f, 0.016f), mRedPaint);
                Shape(MeshKit.Torus(0.094f, 0.003f), "Ring", t, new Vector3(0f, y, 0f), mBrass);
            }
        }

        /// <summary>A pair of running shoes with wings on. Toes towards -Z.</summary>
        static void WingedTrainers(Transform p)
        {
            foreach (int k in Both)
            {
                var b = Pivot("Shoe", p, new Vector3(k * 0.1f, 0f, k * 0.03f));
                b.localRotation = Quaternion.Euler(0f, k * 8f, 0f);
                Box("Sole", b, new Vector3(0f, 0.025f, -0.02f), new Vector3(0.115f, 0.045f, 0.31f), mSheet, 0.02f);
                Box("SoleStripe", b, new Vector3(0f, 0.022f, -0.02f), new Vector3(0.119f, 0.012f, 0.3f), mOrange, 0.005f);
                Shape(MeshKit.Loft("Trainer", 2.4f, new MeshKit.Section(-0.17f, 0.02f, 0.015f, 0.05f), new MeshKit.Section(-0.14f, 0.046f, 0.03f, 0.065f), new MeshKit.Section(-0.04f, 0.053f, 0.045f, 0.08f), new MeshKit.Section(0.04f, 0.052f, 0.07f, 0.11f), new MeshKit.Section(0.11f, 0.046f, 0.075f, 0.12f), new MeshKit.Section(0.125f, 0.02f, 0.03f, 0.12f)), "Shoe", b, Vector3.zero, mTeal);
                for (int i = 0; i < 3; i++) Rod("Lace", b, new Vector3(-0.03f, 0.115f + i * 0.02f, -0.055f + i * 0.026f), new Vector3(0.03f, 0.115f + i * 0.02f, -0.055f + i * 0.026f), 0.006f, mSheet);
                for (int i = 0; i < 3; i++) Box("Feather", b, new Vector3(k * 0.075f, 0.13f + i * 0.034f, 0.08f + i * 0.018f), new Vector3(0.012f, 0.03f, 0.13f - i * 0.024f), mYellow, 0.005f, new Vector3(-28f, k * 26f, 0f));
            }
        }

        /// <summary>A tin of elbow grease, with an elbow in it.</summary>
        static void ElbowGrease(Transform p)
        {
            Shape(MeshKit.Lathe("GreaseTin", V(0, 0), V(0.11f, 0), V(0.115f, 0.01f), V(0.115f, 0.17f), V(0.11f, 0.18f), V(0.1f, 0.18f), V(0.1f, 0.15f), V(0, 0.15f)), "Tin", p, Vector3.zero, mYellow);
            foreach (float y in new[] { 0.012f, 0.172f }) Shape(MeshKit.Torus(0.114f, 0.008f), "Bead", p, new Vector3(0f, y, 0f), mBrass);
            Card("Label", p, new Vector3(0f, 0.092f, -0.119f), V(0.2f, 0.08f), Picture("elbow_grease"), Vector3.zero);
            Shape(MeshKit.SmoothLathe("Grease", V(0.1f, 0), V(0.085f, 0.035f), V(0.05f, 0.05f), V(0, 0.055f)), "Grease", p, new Vector3(0f, 0.15f, 0f), mNoodle);
            Shape(MeshKit.Tube("Elbow", 0.026f, new Vector3(-0.05f, 0.16f, 0f), new Vector3(-0.03f, 0.3f, 0f), new Vector3(0.05f, 0.33f, 0f), new Vector3(0.09f, 0.24f, 0f)), "Elbow", p, Vector3.zero, mGlove);
        }
    }
}
