using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// What's lying about on every station, and who wants it: trash piles, the box monster who trades them for
    /// costumes, the incinerator that pays for them, and the missing parts of the ship.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static readonly List<Transform> hiding = new List<Transform>();
        static Material mThroat, mTongue, mBinBag, mEmber, mHotCoal, mCoal, mBanana, mCan, mCarton;

        // ---------------- The box monster ----------------

        /// <summary>
        /// A crate with somebody in it: eyes behind a vent, and a mouth cut out of the front. The crate can be washed
        /// like any other. The mouth can't, because it won't keep still. `art` names its textures; the front is on -Z.
        /// </summary>
        static DirtMaskSurface MonsterCrate(string display, Vector3 at, float yaw, float scale, string art)
        {
            var size = new Vector3(3f, 2f, 2f);
            const float face = -1f, mouth = 0.75f, low = 0.14f, high = 0.68f; // the mouth's half width, bottom and top
            var skin = Picture(art + "_face", 0.7f, true);
            void Piece(Transform p, float x0, float x1, float y0, float y1, Vector3 offset) =>
                Shape(MeshKit.Pane(x1 - x0, y1 - y0, (x0 + 1.5f) / 3f, y0 / 2f, (x1 + 1.5f) / 3f, y1 / 2f), "Front", p, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, face) + offset, skin);

            var crate = Prop(display, at, yaw, root =>
            {
                var c = Pivot("Crate", root, Vector3.zero);
                c.localScale = Vector3.one * scale;
                Card("Top", c, new Vector3(0f, 2f, 0f), V(3f, 2f), Picture(art + "_top", 0.7f, true), new Vector3(90f, 0f, 0f));
                Card("Behind", c, new Vector3(0f, 1f, 1f), V(3f, 2f), Picture(art + "_front", 0.7f, true), new Vector3(0f, 180f, 0f));
                Card("Right", c, new Vector3(1.5f, 1f, 0f), V(2f, 2f), Picture(art + "_side", 0.7f, true), new Vector3(0f, -90f, 0f));
                Card("Left", c, new Vector3(-1.5f, 1f, 0f), V(2f, 2f), Picture(art + "_side", 0.7f, true), new Vector3(0f, 90f, 0f));
                Piece(c, -1.5f, 1.5f, high, 2f, Vector3.zero);
                Piece(c, -1.5f, 1.5f, 0f, low, Vector3.zero);
                Piece(c, -1.5f, -mouth, low, high, Vector3.zero);
                Piece(c, mouth, 1.5f, low, high, Vector3.zero);
                Solid("CrateSolid", c, new Vector3(0f, 1f, 0f), size * 0.99f);
                for (int i = 0; i < 8; i++)
                    Box("Corner", c, new Vector3(((i & 1) == 0 ? -1 : 1) * 1.465f, (i & 2) == 0 ? 0.05f : 1.965f, ((i & 4) == 0 ? -1 : 1) * 0.965f), Vector3.one * 0.1f, mChar, 0.015f);
                CrateDetails(c, "", size); // StationDetails.cs

                // A chain that isn't stopping anybody
                var link = MeshKit.Torus(0.042f, 0.0125f);
                for (int i = 0; i < 44; i++)
                {
                    float k = i / 43f * 2f - 1f;
                    Squash(Shape(link, "Chain", c, new Vector3(k * 1.44f, 1.8f - 0.1f * (1f - k * k), face - 0.035f), mSteel, new Vector3(i % 2 == 0 ? 90f : 35f, 0f, 0f)), 1.25f, 1f, 0.85f);
                }
                Box("Padlock", c, new Vector3(0f, 1.6f, face - 0.06f), new Vector3(0.18f, 0.15f, 0.075f), mBrass, 0.025f);
                Shape(MeshKit.Tube("Shackle", 0.017f, new Vector3(-0.055f, 0.06f, 0f), new Vector3(-0.053f, 0.13f, 0f), new Vector3(0f, 0.165f, 0f), new Vector3(0.053f, 0.13f, 0f), new Vector3(0.055f, 0.06f, 0f)), "Shackle", c, new Vector3(0f, 1.6f, face - 0.06f), mSteel);
                Box("Keyhole", c, new Vector3(0f, 1.59f, face - 0.099f), new Vector3(0.022f, 0.05f, 0.006f), mRubber, 0.002f);

                // The vent it looks out of
                var vent = Pivot("Vent", c, new Vector3(0f, 0.925f, face));
                Box("VentDark", vent, new Vector3(0f, 0f, -0.004f), new Vector3(0.6f, 0.26f, 0.02f), mRubber, 0.006f);
                foreach (int k in Both)
                {
                    Box("VentSide", vent, new Vector3(k * 0.31f, 0f, -0.025f), new Vector3(0.05f, 0.32f, 0.06f), mChar, 0.015f);
                    Box("VentEdge", vent, new Vector3(0f, k * 0.145f, -0.025f), new Vector3(0.66f, 0.05f, 0.06f), mChar, 0.015f);
                }
                for (int i = 0; i < 3; i++) Box("Bar", vent, new Vector3(-0.2f + i * 0.2f, 0f, -0.045f), new Vector3(0.022f, 0.27f, 0.02f), mSteel, 0.006f);
            });

            // ---- Everything that's alive ----
            var live = Pivot("Monster", crate.transform, Vector3.zero);
            live.localScale = Vector3.one * scale;
            var inside = Pivot("Mouth", live, Vector3.zero);
            Box("Back", inside, new Vector3(0f, 0.45f, -0.45f), new Vector3(1.7f, 0.8f, 0.05f), mPupil, 0.01f);
            Box("Floor", inside, new Vector3(0f, 0.1f, -0.7f), new Vector3(1.7f, 0.06f, 0.56f), mThroat, 0.02f);
            Box("Roof", inside, new Vector3(0f, 0.85f, -0.7f), new Vector3(1.7f, 0.06f, 0.56f), mThroat, 0.02f);
            foreach (int k in Both)
            {
                Box("Cheek", inside, new Vector3(k * 0.82f, 0.45f, -0.7f), new Vector3(0.06f, 0.8f, 0.56f), mThroat, 0.02f);
                Shape(MeshKit.Capsule(0.032f, high - low + 0.07f), "Lip", inside, new Vector3(k * (mouth + 0.012f), (low + high) / 2f, face - 0.012f), mPlunger);
            }
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.36f - i * 0.05f, 0.03f), "Throat", inside, new Vector3(0f, 0.45f, -0.72f + i * 0.07f), mThroat, FaceForward).transform.localScale = new Vector3(1.9f, 1f, 1f);
            Shape(MeshKit.Capsule(0.036f, mouth * 2f + 0.08f), "Lip", inside, new Vector3(0f, high + 0.012f, face - 0.014f), mPlunger, new Vector3(0f, 0f, 90f));
            var fang = MeshKit.SmoothLathe("Fang", V(0.05f, 0f), V(0.056f, 0.03f), V(0.042f, 0.09f), V(0.014f, 0.145f), V(0, 0.155f));
            for (int i = 0; i < 9; i++)
            {
                float x = -0.62f + i * 0.155f, tall = i == 1 || i == 7 ? 1.35f : i % 2 == 0 ? 0.82f : 1f;
                if (i == 5) tall = 0.45f; // that one met a bowling ball
                Shape(fang, "Fang", inside, new Vector3(x, high + 0.006f, face - 0.052f), mPaper, new Vector3(180f, 0f, i % 3 * 5f - 5f)).transform.localScale = new Vector3(1.1f, tall, 0.5f);
            }
            Merge(inside);
            // Water stops here, so nobody can hose the shelves inside
            var plate = new GameObject("MouthPlate") { layer = JanitorPlayer.SprayOnlyLayer };
            plate.transform.SetParent(live, false);
            var stop = plate.AddComponent<BoxCollider>();
            stop.center = new Vector3(0f, (low + high) / 2f, face + 0.03f);
            stop.size = new Vector3(mouth * 2f, high - low, 0.04f);

            var jaw = Pivot("Jaw", live, new Vector3(0f, low, face + 0.022f));
            Piece(jaw, -mouth, mouth, low, high, new Vector3(0f, -low, -face - 0.0225f));
            Box("Board", jaw, new Vector3(0f, (high - low) / 2f, 0f), new Vector3(mouth * 2f - 0.01f, high - low - 0.006f, 0.04f), mChar, 0.008f);
            Box("Lining", jaw, new Vector3(0f, (high - low) / 2f - 0.02f, 0.03f), new Vector3(mouth * 2f - 0.12f, high - low - 0.08f, 0.03f), mThroat, 0.014f);
            Shape(MeshKit.Capsule(0.032f, mouth * 2f - 0.06f), "Gum", jaw, new Vector3(0f, high - low - 0.024f, 0.034f), mPlunger, new Vector3(0f, 0f, 90f));
            for (int i = 0; i < 8; i++)
                Shape(fang, "LowFang", jaw, new Vector3(-0.56f + i * 0.16f, high - low - 0.02f, 0.034f), mPaper, new Vector3(0f, 0f, i % 3 * 6f - 6f)).transform.localScale = new Vector3(1f, i % 3 == 0 ? 0.9f : 0.62f, 0.55f);
            foreach (int k in Both) Rod("HingePin", jaw, new Vector3(k * 0.5f - 0.09f, 0f, -0.024f), new Vector3(k * 0.5f + 0.09f, 0f, -0.024f), 0.018f, mBrass);
            Merge(jaw);
            var tongue = Pivot("Tongue", jaw, new Vector3(0f, 0f, 0.05f));
            Part(PrimitiveType.Sphere, "Root", tongue, new Vector3(0f, 0.13f, 0.03f), new Vector3(0.62f, 0.4f, 0.11f), mTongue);
            Part(PrimitiveType.Sphere, "Tip", tongue, new Vector3(0.02f, 0.31f, 0.036f), new Vector3(0.5f, 0.4f, 0.1f), mTongue);
            Shape(MeshKit.Tube("TongueLine", 0.012f, new Vector3(0f, 0.05f, 0.08f), new Vector3(0.012f, 0.2f, 0.086f), new Vector3(0.02f, 0.4f, 0.078f)), "Line", tongue, Vector3.zero, mThroat);
            Merge(tongue);

            var eyes = new List<Transform>();
            foreach (int k in Both)
            {
                var eye = Pivot("SomethingsEye", live, new Vector3(k * 0.1f, 0.93f, face - 0.017f));
                Part(PrimitiveType.Sphere, "Glow", eye, Vector3.zero, new Vector3(0.135f, 0.155f, 0.012f), mAmber);
                Part(PrimitiveType.Sphere, "Slit", eye, new Vector3(0f, 0f, -0.005f), new Vector3(0.03f, 0.115f, 0.012f), mPupil);
                eyes.Add(eye);
            }
            // Its advertising
            var note = Pivot("Note", live, new Vector3(-1.13f, 0.62f, face - 0.006f));
            note.localRotation = Quaternion.Euler(0f, 0f, 6f);
            Card("Paper", note, Vector3.zero, V(0.54f, 0.4f), Picture("sign_monster", 0.2f), Vector3.zero);
            foreach (int k in Both) Box("Tape", note, new Vector3(k * 0.23f, 0.185f, -0.003f), new Vector3(0.12f, 0.045f, 0.004f), mYellow, 0.0015f, new Vector3(0f, 0f, k * -38f));

            var monster = crate.gameObject.AddComponent<BoxMonster>();
            monster.eyes = eyes.ToArray();
            monster.jaw = jaw;
            monster.tongue = tongue;
            st.monster = monster;
            Use(live, new Vector3(0f, 0.85f, face - 0.1f), Interactable.Kind.Monster, 0, 3.1f);
            return crate;
        }

        // ---------------- The incinerator ----------------

        /// <summary>An iron furnace against a wall. Trash goes in at the top, and money comes out somehow.</summary>
        static void Incinerator(Vector3 at, float yaw)
        {
            Transform hopper = null;
            Prop("Incinerator", at, yaw, p =>
            {
                Shape(MeshKit.Loft("FurnaceBody", 5f, new MeshKit.Section(0f, 0.5f, 0.42f, 0f), new MeshKit.Section(0.05f, 0.53f, 0.45f, 0f), new MeshKit.Section(0.92f, 0.53f, 0.45f, 0f), new MeshKit.Section(0.97f, 0.48f, 0.4f, 0f), new MeshKit.Section(0.972f, 0.01f, 0.01f, 0f)), "Body", p, new Vector3(0f, 0.16f, -0.5f), mChar, new Vector3(-90f, 0f, 0f));
                Solid("FurnaceSolid", p, new Vector3(0f, 0.65f, -0.5f), new Vector3(1.06f, 1.3f, 0.9f));
                foreach (int k in Both)
                foreach (float z in new[] { -0.16f, -0.84f })
                    Shape(MeshKit.SmoothLathe("ClawFoot", V(0.07f, 0f), V(0.075f, 0.03f), V(0.035f, 0.08f), V(0.05f, 0.18f)), "Foot", p, new Vector3(k * 0.42f, 0f, z), mBrass);
                foreach (float y in new[] { 0.24f, 1.06f }) Shape(MeshKit.Loft("FurnaceBand", 5f, new MeshKit.Section(0f, 0.53f, 0.45f, 0f), new MeshKit.Section(0.01f, 0.548f, 0.468f, 0f), new MeshKit.Section(0.05f, 0.548f, 0.468f, 0f), new MeshKit.Section(0.06f, 0.53f, 0.45f, 0f)), "Band", p, new Vector3(0f, y, -0.5f), mRedPaint, new Vector3(-90f, 0f, 0f));
                for (int i = 0; i < 6; i++) Bolt(p, new Vector3(-0.44f + i * 0.176f, 1.09f, -0.968f), Vector3.back, 0.018f);
                // Hopper on top, hinged at the back
                Shape(MeshKit.Loft("Hopper", 5f, new MeshKit.Section(0f, 0.22f, 0.18f, 0f), new MeshKit.Section(0.08f, 0.22f, 0.18f, 0f), new MeshKit.Section(0.28f, 0.42f, 0.32f, 0f), new MeshKit.Section(0.33f, 0.42f, 0.32f, 0f), new MeshKit.Section(0.33f, 0.38f, 0.28f, 0f), new MeshKit.Section(0.28f, 0.37f, 0.27f, 0f), new MeshKit.Section(0.1f, 0.17f, 0.13f, 0f), new MeshKit.Section(0.09f, 0.01f, 0.01f, 0f)), "Hopper", p, new Vector3(0f, 1.12f, -0.55f), mSteel, new Vector3(-90f, 0f, 0f));
                for (int i = 0; i < 7; i++) Box("Hazard", p, new Vector3(-0.33f + i * 0.11f, 1.425f, -0.876f), new Vector3(0.055f, 0.042f, 0.006f), i % 2 == 0 ? mYellow : mPupil, 0.002f, new Vector3(0f, 0f, 24f));
                // Fire door
                Shape(MeshKit.Lathe("FireDoor", V(0.3f, 0f), V(0.3f, 0.035f), V(0.275f, 0.05f), V(0.23f, 0.05f), V(0.22f, 0.02f)), "DoorRing", p, new Vector3(0f, 0.66f, -0.94f), mSteel, new Vector3(-90f, 0f, 0f));
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    Bolt(p, new Vector3(Mathf.Cos(a) * 0.252f, 0.66f + Mathf.Sin(a) * 0.252f, -0.99f), Vector3.back, 0.013f);
                }
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.144f + i * 0.072f, h = Mathf.Sqrt(0.225f * 0.225f - x * x);
                    Rod("Grate", p, new Vector3(x, 0.66f - h, -0.978f), new Vector3(x, 0.66f + h, -0.978f), 0.014f, mChar);
                }
                Rod("Grate", p, new Vector3(-0.225f, 0.66f, -0.985f), new Vector3(0.225f, 0.66f, -0.985f), 0.014f, mChar);
                Box("DoorHandle", p, new Vector3(0.345f, 0.66f, -0.985f), new Vector3(0.12f, 0.045f, 0.05f), mBrass, 0.014f);
                foreach (float y in new[] { 0.52f, 0.8f }) Rod("DoorHinge", p, new Vector3(-0.32f, y - 0.05f, -0.97f), new Vector3(-0.32f, y + 0.05f, -0.97f), 0.02f, mBrass);
                Box("AshTray", p, new Vector3(0f, 0.31f, -0.965f), new Vector3(0.5f, 0.08f, 0.04f), mSteel, 0.012f);
                Box("TrayPull", p, new Vector3(0f, 0.31f, -0.995f), new Vector3(0.14f, 0.02f, 0.03f), mBrass, 0.007f);
                // Chimney, pressure gauge and a valve that is never touched
                Shape(MeshKit.Tube("Chimney", 0.115f, new Vector3(0.33f, 1.08f, -0.24f), new Vector3(0.33f, 1.7f, -0.24f), new Vector3(0.33f, 2.4f, -0.24f), new Vector3(0.33f, 2.62f, -0.14f), new Vector3(0.33f, 2.66f, 0.06f)), "Chimney", p, Vector3.zero, mSteel);
                foreach (float y in new[] { 1.2f, 1.68f, 2.2f }) Shape(MeshKit.Torus(0.118f, 0.02f), "Collar", p, new Vector3(0.33f, y, -0.24f), mBrass);
                Shape(MeshKit.Torus(0.13f, 0.024f), "WallCollar", p, new Vector3(0.33f, 2.665f, -0.015f), mBrass, FaceForward);
                Dial(p, new Vector3(-0.36f, 1.2f, -0.86f), 0.075f, new Vector3(0f, 0.35f, -1f));
                Rod("DialPipe", p, new Vector3(-0.36f, 1.08f, -0.83f), new Vector3(-0.36f, 1.2f, -0.84f), 0.016f, mBrass);
                Handwheel(p, new Vector3(0.545f, 0.72f, -0.4f), 0.1f, Vector3.right, mRedPaint);
                // Somebody's forgotten marshmallow
                Rod("Fork", p, new Vector3(0.47f, 0.42f, -1.0f), new Vector3(0.5f, 1.02f, -0.975f), 0.007f, mSteel);
                Shape(MeshKit.Capsule(0.028f, 0.075f), "Marshmallow", p, new Vector3(0.5f, 1.05f, -0.974f), mPaper);
                Box("SignBack", p, new Vector3(-0.42f, 1.98f, -0.03f), new Vector3(1.26f, 0.48f, 0.05f), mChar, 0.02f);
                Card("Sign", p, new Vector3(-0.42f, 1.98f, -0.058f), V(1.2f, 0.42f), Picture("sign_incinerator", 0.4f), Vector3.zero);
            });
            // A bed of coals behind the grate. It never quite goes out.
            var extra = Pivot("IncineratorFire", dressing, at);
            extra.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Shape(MeshKit.Disc(0.222f), "Glow", extra, new Vector3(0f, 0.66f, -0.94f), mEmber, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 15; i++)
            {
                int row = i < 7 ? 0 : i < 12 ? 1 : 2;
                float x = row == 0 ? (i - 3) * 0.052f : row == 1 ? (i - 9) * 0.058f : (i - 13) * 0.06f;
                Shape(MeshKit.SmoothLathe("Coal", V(0.02f, -0.022f), V(0.036f, -0.006f), V(0.03f, 0.018f), V(0, 0.028f)), "Coal", extra, new Vector3(x, 0.525f + row * 0.042f + (i * 37 % 5) * 0.003f, -0.953f), i % 3 == 1 ? mCoal : mHotCoal, new Vector3(i * 47f, i * 71f, i * 29f));
            }
            hopper = Pivot("Flames", extra, new Vector3(0f, 1.42f, -0.55f));
            hopper.localRotation = Quaternion.Euler(-90f, 0f, 0f); // forward is up
            st.incinerator = hopper;
            Use(extra, new Vector3(0f, 1.05f, -1f), Interactable.Kind.Incinerator, 0, 2.6f);
        }

        // ---------------- Parts of the ship ----------------

        static void HidingSpot(float x, float y, float z, float yaw)
        {
            var t = Pivot("Hiding place", stRoot, new Vector3(x, y, z));
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            hiding.Add(t);
        }

        static void PartItem(int i, string name, System.Action<Transform> build)
        {
            var p = Pivot("Ship part: " + name, stRoot, stRoot.InverseTransformPoint(hiding[i].position)); // it may be upstairs
            p.localRotation = hiding[i].rotation;
            build(p);
            // Lost property always has a tag on it
            Rod("TagString", p, new Vector3(0.07f, 0.13f, -0.09f), new Vector3(0.115f, 0.075f, -0.14f), 0.003f, mPaper);
            Box("Tag", p, new Vector3(0.125f, 0.052f, -0.147f), new Vector3(0.075f, 0.05f, 0.004f), mOrange, 0.0015f, new Vector3(18f, -20f, 24f));
            Merge(p);
            var use = p.gameObject.AddComponent<Interactable>();
            use.kind = Interactable.Kind.Part;
            use.index = i;
            use.range = 2.8f;
            st.partItems[i] = use;
        }

        static void PartItems()
        {
            var names = new List<string>();
            foreach (var r in CrewData.Stations[st.index].repairs) names.AddRange(r.parts);
            st.partItems = new Interactable[names.Count];
            var one = new System.Action<Transform>[] { HullPlate, SpaceGlue, SparkPlug, FanBelt, CircuitBoard, Manual };
            var two = new System.Action<Transform>[] { PipeBend, GiantPlunger, SteelSpring, WeldingTorch, FuelCap, PressureGauge };
            var three = new System.Action<Transform>[] { SheetOfGlass, Wiper, CarJack, BoxOfRivets, CopperCoil, GiantMagnet };
            for (int i = 0; i < names.Count; i++) PartItem(i, names[i], (st.index == 0 ? one : st.index == 1 ? two : three)[i]);
            st.partSpots = hiding.ToArray();
            hiding.Clear();
        }

        static void HullPlate(Transform p)
        {
            var t = Pivot("Tilt", p, new Vector3(0f, 0.21f, 0.03f));
            t.localRotation = Quaternion.Euler(16f, 0f, 0f);
            Box("Plate", t, Vector3.zero, new Vector3(0.5f, 0.4f, 0.03f), mShell, 0.012f);
            Box("Stripe", t, new Vector3(0f, -0.05f, -0.001f), new Vector3(0.502f, 0.07f, 0.034f), mOrange, 0.01f);
            foreach (int k in Both) foreach (int e in Both) Bolt(t, new Vector3(k * 0.215f, e * 0.165f, -0.015f), Vector3.back, 0.018f);
        }

        static void SpaceGlue(Transform p)
        {
            Shape(MeshKit.Lathe("GlueTub", V(0, 0), V(0.13f, 0f), V(0.14f, 0.012f), V(0.15f, 0.25f), V(0.16f, 0.255f), V(0.16f, 0.275f), V(0, 0.28f)), "Tub", p, Vector3.zero, mYellow);
            Shape(MeshKit.Lathe("GlueLabel", V(0.1445f, 0.07f), V(0.149f, 0.19f)), "Label", p, Vector3.zero, mPaper);
            Card("Soap", p, new Vector3(0f, 0.13f, -0.151f), V(0.1f, 0.1f), Picture("soap_sticker"), Vector3.zero);
            Shape(MeshKit.Tube("GlueDrip", 0.018f, new Vector3(0.12f, 0.28f, -0.08f), new Vector3(0.14f, 0.24f, -0.1f), new Vector3(0.132f, 0.15f, -0.095f)), "Drip", p, Vector3.zero, mShell);
            Rod("Brush", p, new Vector3(-0.02f, 0.27f, 0f), new Vector3(-0.1f, 0.42f, 0.04f), 0.014f, mWood);
        }

        static void SparkPlug(Transform p)
        {
            var t = Pivot("Lying", p, new Vector3(-0.2f, 0.075f, 0f));
            t.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Shape(MeshKit.Lathe("PlugWhite", V(0.045f, 0.2f), V(0.055f, 0.21f), V(0.05f, 0.24f), V(0.055f, 0.25f), V(0.048f, 0.28f), V(0.052f, 0.29f), V(0.034f, 0.38f), V(0, 0.38f)), "China", t, Vector3.zero, mPaper);
            Shape(MeshKit.Lathe("PlugNut", V(0.05f, 0.12f), V(0.075f, 0.125f), V(0.075f, 0.195f), V(0.05f, 0.205f)), "Nut", t, Vector3.zero, mBrass);
            for (int i = 0; i < 6; i++) Shape(MeshKit.Torus(0.046f, 0.008f), "Thread", t, new Vector3(0f, 0.03f + i * 0.016f, 0f), mSteel);
            Rod("Core", t, new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0.12f, 0f), 0.04f, mSteel);
            Shape(MeshKit.Tube("PlugHook", 0.011f, new Vector3(0.036f, 0f, 0f), new Vector3(0.036f, -0.055f, 0f), new Vector3(0f, -0.065f, 0f)), "Hook", t, Vector3.zero, mSteel);
            Rod("Tip", t, new Vector3(0f, 0.37f, 0f), new Vector3(0f, 0.42f, 0f), 0.02f, mBrass);
        }

        static void FanBelt(Transform p)
        {
            for (int i = 0; i < 2; i++) Shape(MeshKit.Torus(0.17f - i * 0.02f, 0.028f), "Belt", p, new Vector3(i * 0.05f, 0.03f + i * 0.045f, i * 0.02f), mRubber, new Vector3(i * 9f, 0f, 0f));
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10f;
                Box("Rib", p, new Vector3(Mathf.Cos(a) * 0.197f, 0.03f, Mathf.Sin(a) * 0.197f), new Vector3(0.008f, 0.045f, 0.022f), mYellow, 0.003f, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }
        }

        static void CircuitBoard(Transform p)
        {
            var t = Pivot("Tilt", p, new Vector3(0f, 0.13f, 0f));
            t.localRotation = Quaternion.Euler(28f, 0f, 0f);
            Box("Board", t, Vector3.zero, new Vector3(0.4f, 0.27f, 0.014f), mLeaf, 0.004f);
            Card("Tracks", t, new Vector3(0f, 0f, -0.0085f), V(0.39f, 0.26f), Picture("circuit", 0.5f), Vector3.zero);
            Box("Chip", t, new Vector3(-0.05f, 0.03f, -0.016f), new Vector3(0.11f, 0.1f, 0.02f), mPupil, 0.004f);
            Box("Chip", t, new Vector3(0.1f, -0.05f, -0.014f), new Vector3(0.08f, 0.045f, 0.016f), mPupil, 0.004f);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Lathe("Capacitor", V(0.016f, 0), V(0.016f, 0.036f), V(0, 0.037f)), "Capacitor", t, new Vector3(0.075f + i * 0.036f, 0.09f, -0.007f), i % 2 == 0 ? mTeal : mOrange, new Vector3(-90f, 0f, 0f));
            for (int i = 0; i < 9; i++) Box("Pin", t, new Vector3(-0.14f + i * 0.035f, -0.142f, 0f), new Vector3(0.018f, 0.022f, 0.01f), mBrass, 0.002f);
        }

        static void Manual(Transform p)
        {
            var t = Pivot("Tilt", p, new Vector3(0f, 0.16f, 0.02f));
            t.localRotation = Quaternion.Euler(20f, 0f, -4f);
            Box("Pages", t, Vector3.zero, new Vector3(0.23f, 0.32f, 0.05f), mPaper, 0.004f);
            foreach (int k in Both) Box("Cover", t, new Vector3(0f, 0f, k * 0.029f), new Vector3(0.25f, 0.34f, 0.008f), mTeal, 0.003f);
            Box("Spine", t, new Vector3(-0.123f, 0f, 0f), new Vector3(0.01f, 0.34f, 0.064f), mTeal, 0.003f);
            Card("Front", t, new Vector3(0f, 0f, -0.034f), V(0.24f, 0.33f), Picture("manual", 0.4f), Vector3.zero);
            for (int i = 0; i < 3; i++) Box("Marker", t, new Vector3(0.122f, 0.1f - i * 0.07f, 0f), new Vector3(0.03f, 0.022f, 0.003f), i == 1 ? mPlunger : mYellow, 0.001f);
        }

        static void PipeBend(Transform p)
        {
            Shape(MeshKit.Tube("PipeBend", 0.062f, new Vector3(-0.17f, 0.085f, 0f), new Vector3(0f, 0.085f, 0f), new Vector3(0.085f, 0.12f, 0f), new Vector3(0.11f, 0.2f, 0f), new Vector3(0.11f, 0.32f, 0f)), "Bend", p, Vector3.zero, mTeal);
            Shape(MeshKit.Lathe("PipeFlange", V(0.062f, 0f), V(0.09f, 0.004f), V(0.09f, 0.03f), V(0.062f, 0.034f)), "Flange", p, new Vector3(0.11f, 0.3f, 0f), mBrass);
            Shape(MeshKit.Lathe("PipeFlange", V(0.062f, 0f), V(0.09f, 0.004f), V(0.09f, 0.03f), V(0.062f, 0.034f)), "Flange", p, new Vector3(-0.15f, 0.085f, 0f), mBrass, new Vector3(0f, 0f, 90f));
            Badge("Hole", p, new Vector3(0.11f, 0.388f, 0f), 0.045f, mPupil, Vector3.up, Vector3.forward);
        }

        static void GiantPlunger(Transform p)
        {
            Shape(MeshKit.SmoothLathe("BigPlunger", V(0.17f, 0f), V(0.18f, 0.03f), V(0.15f, 0.1f), V(0.07f, 0.15f), V(0.035f, 0.18f)), "Cup", p, Vector3.zero, mPlunger);
            Shape(MeshKit.Torus(0.17f, 0.016f), "Rim", p, new Vector3(0f, 0.014f, 0f), mPlunger);
            Rod("Stick", p, new Vector3(0f, 0.15f, 0f), new Vector3(0.05f, 0.72f, 0.03f), 0.022f, mWood);
            Part(PrimitiveType.Sphere, "Knob", p, new Vector3(0.05f, 0.73f, 0.03f), Vector3.one * 0.06f, mRedPaint);
        }

        static void SteelSpring(Transform p)
        {
            var coil = new List<Vector3>();
            for (int i = 0; i <= 48; i++) { float a = i * 0.785f; coil.Add(new Vector3(0.1f * Mathf.Cos(a), 0.03f + i * 0.0072f, 0.1f * Mathf.Sin(a))); }
            Shape(MeshKit.Tube("PartSpring", 0.019f, coil.ToArray()), "Spring", p, Vector3.zero, mChrome);
            foreach (float y in new[] { 0.015f, 0.385f }) Shape(MeshKit.Lathe("SpringCap", V(0, -0.015f), V(0.13f, -0.012f), V(0.13f, 0.012f), V(0, 0.015f)), "Cap", p, new Vector3(0f, y, 0f), mRedPaint);
        }

        static void WeldingTorch(Transform p)
        {
            Shape(MeshKit.SmoothLathe("GasBottle", V(0, 0), V(0.085f, 0.004f), V(0.09f, 0.03f), V(0.09f, 0.24f), V(0.06f, 0.3f), V(0.025f, 0.315f), V(0.025f, 0.34f)), "Bottle", p, new Vector3(-0.08f, 0f, 0f), mOrange);
            Handwheel(p, new Vector3(-0.08f, 0.365f, 0f), 0.035f, Vector3.up, mChar);
            Shape(MeshKit.Tube("TorchHose", 0.012f, new Vector3(-0.055f, 0.34f, 0f), new Vector3(0.05f, 0.33f, -0.05f), new Vector3(0.13f, 0.16f, -0.09f), new Vector3(0.1f, 0.05f, -0.05f)), "Hose", p, Vector3.zero, mRubber);
            Rod("TorchHandle", p, new Vector3(0.1f, 0.05f, -0.05f), new Vector3(0.18f, 0.06f, 0.1f), 0.022f, mTeal);
            Shape(MeshKit.Tube("TorchTip", 0.012f, new Vector3(0.18f, 0.06f, 0.1f), new Vector3(0.2f, 0.07f, 0.16f), new Vector3(0.19f, 0.11f, 0.19f)), "Tip", p, Vector3.zero, mBrass);
        }

        static void FuelCap(Transform p)
        {
            var t = Pivot("Tilt", p, new Vector3(0f, 0.12f, 0.02f));
            t.localRotation = Quaternion.Euler(-68f, 0f, 0f);
            Shape(MeshKit.Lathe("FuelCap", V(0.12f, -0.03f), V(0.15f, -0.025f), V(0.15f, 0.025f), V(0.13f, 0.035f), V(0.06f, 0.035f), V(0.055f, 0.045f), V(0, 0.045f)), "Cap", t, Vector3.zero, mRedPaint);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI / 7f;
                Box("Grip", t, new Vector3(Mathf.Cos(a) * 0.15f, 0f, Mathf.Sin(a) * 0.15f), new Vector3(0.016f, 0.05f, 0.026f), mRedPaint, 0.005f, new Vector3(0f, -a * Mathf.Rad2Deg, 0f));
            }
            Box("Bar", t, new Vector3(0f, 0.055f, 0f), new Vector3(0.2f, 0.03f, 0.035f), mChrome, 0.012f);
            Shape(MeshKit.Torus(0.11f, 0.012f), "Seal", t, new Vector3(0f, -0.032f, 0f), mRubber);
        }

        static void PressureGauge(Transform p)
        {
            Dial(p, new Vector3(0f, 0.2f, -0.02f), 0.13f, new Vector3(0f, 0.3f, -1f));
            Shape(MeshKit.Lathe("GaugeFoot", V(0, 0), V(0.075f, 0f), V(0.075f, 0.02f), V(0.03f, 0.03f), V(0.03f, 0.09f)), "Foot", p, new Vector3(0f, 0f, 0.02f), mBrass);
        }

        // ---------------- Trash ----------------

        static void SheetOfGlass(Transform p)
        {
            var t = Pivot("Tilt", p, new Vector3(0f, 0.23f, 0.05f));
            t.localRotation = Quaternion.Euler(18f, 0f, 0f);
            Box("Glass", t, Vector3.zero, new Vector3(0.52f, 0.4f, 0.016f), mAqua, 0.006f);
            foreach (int k in Both)
            {
                Box("Edge", t, new Vector3(k * 0.262f, 0f, 0f), new Vector3(0.024f, 0.43f, 0.034f), mWood, 0.006f);
                Box("Edge", t, new Vector3(0f, k * 0.205f, 0f), new Vector3(0.54f, 0.024f, 0.034f), mWood, 0.006f);
                Box("Shine", t, new Vector3(-0.08f + k * 0.045f, 0f, -0.009f), new Vector3(0.03f, 0.3f, 0.004f), mEye, 0.0015f, new Vector3(0f, 0f, -32f));
            }
            Box("Tape", t, new Vector3(0.12f, -0.08f, -0.011f), new Vector3(0.2f, 0.045f, 0.004f), mRedPaint, 0.0015f, new Vector3(0f, 0f, 14f));
        }

        static void Wiper(Transform p)
        {
            Rod("Arm", p, new Vector3(-0.3f, 0.03f, 0.03f), new Vector3(0.02f, 0.06f, 0f), 0.013f, mSteel);
            Shape(MeshKit.Lathe("WiperHub", V(0.04f, 0), V(0.045f, 0.03f), V(0.02f, 0.05f), V(0, 0.05f)), "Hub", p, new Vector3(-0.3f, 0f, 0.03f), mChar);
            Rod("Bridge", p, new Vector3(-0.2f, 0.045f, -0.08f), new Vector3(0.26f, 0.045f, 0.08f), 0.012f, mSteel);
            Box("Blade", p, new Vector3(0.03f, 0.02f, 0f), new Vector3(0.62f, 0.034f, 0.014f), mRubber, 0.005f, new Vector3(0f, -19f, 0f));
        }

        static void CarJack(Transform p)
        {
            Box("Foot", p, new Vector3(0f, 0.015f, 0f), new Vector3(0.24f, 0.03f, 0.15f), mRedPaint, 0.01f);
            foreach (int k in Both)
            {
                Rod("Low", p, new Vector3(k * 0.03f, 0.04f, 0f), new Vector3(k * 0.17f, 0.16f, 0f), 0.017f, mRedPaint);
                Rod("High", p, new Vector3(k * 0.17f, 0.16f, 0f), new Vector3(k * 0.03f, 0.28f, 0f), 0.017f, mRedPaint);
                Part(PrimitiveType.Sphere, "Joint", p, new Vector3(k * 0.17f, 0.16f, 0f), Vector3.one * 0.055f, mSteel);
            }
            Rod("Screw", p, new Vector3(-0.24f, 0.16f, 0f), new Vector3(0.24f, 0.16f, 0f), 0.011f, mChrome);
            Shape(MeshKit.Tube("JackCrank", 0.01f, new Vector3(0.24f, 0.16f, 0f), new Vector3(0.29f, 0.16f, 0f), new Vector3(0.3f, 0.22f, 0f), new Vector3(0.38f, 0.23f, 0f)), "Crank", p, Vector3.zero, mChar);
            Box("Head", p, new Vector3(0f, 0.3f, 0f), new Vector3(0.14f, 0.035f, 0.1f), mChar, 0.01f);
        }

        static void BoxOfRivets(Transform p)
        {
            Box("Box", p, new Vector3(0f, 0.09f, 0f), new Vector3(0.36f, 0.18f, 0.26f), mWood, 0.012f);
            Card("Label", p, new Vector3(0f, 0.09f, -0.132f), V(0.2f, 0.12f), Picture("patched"), Vector3.zero);
            foreach (int k in Both)
            {
                Box("Flap", p, new Vector3(k * 0.215f, 0.215f, 0f), new Vector3(0.12f, 0.012f, 0.25f), mWood, 0.004f, new Vector3(0f, 0f, k * 48f));
                Box("Tape", p, new Vector3(k * 0.1f, 0.09f, -0.1315f), new Vector3(0.03f, 0.18f, 0.003f), mPaper, 0.001f);
            }
            var rnd = new System.Random(5);
            for (int i = 0; i < 26; i++) Shape(MeshKit.Lathe("Rivet", V(0.012f, -0.05f), V(0.012f, 0f), V(0.027f, 0f), V(0.02f, 0.018f), V(0, 0.022f)), "Rivet", p, new Vector3((i % 6 - 2.5f) * 0.053f, 0.19f + 0.03f * (float)rnd.NextDouble(), (i / 6 - 2) * 0.05f), i % 3 == 0 ? mBrass : mSteel, new Vector3(rnd.Next(-50, 50), 0f, rnd.Next(-50, 50)));
        }

        static void CopperCoil(Transform p)
        {
            var copper = Paint("Copper", C(214, 112, 62), 0.95f, 0.78f);
            var coil = new List<Vector3>();
            for (int i = 0; i <= 80; i++) { float a = i * 0.7f; coil.Add(new Vector3(0.125f * Mathf.Cos(a), 0.05f + i * 0.0035f, 0.125f * Mathf.Sin(a))); }
            Shape(MeshKit.Tube("CopperCoil", 0.014f, coil.ToArray()), "Coil", p, Vector3.zero, copper);
            Shape(MeshKit.Lathe("CoilCore", V(0.09f, 0.03f), V(0.09f, 0.36f), V(0, 0.36f)), "Core", p, Vector3.zero, mChar);
            foreach (float y in new[] { 0.02f, 0.36f }) Shape(MeshKit.Lathe("CoilEnd", V(0, -0.016f), V(0.17f, -0.014f), V(0.17f, 0.014f), V(0, 0.016f)), "End", p, new Vector3(0f, y, 0f), mWood);
            Shape(MeshKit.Tube("CoilTail", 0.009f, new Vector3(0.12f, 0.32f, 0f), new Vector3(0.2f, 0.36f, -0.04f), new Vector3(0.23f, 0.2f, -0.07f), new Vector3(0.28f, 0.03f, -0.05f)), "Tail", p, Vector3.zero, copper);
        }

        static void GiantMagnet(Transform p)
        {
            var bend = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10f; bend.Add(new Vector3(0.15f * Mathf.Cos(a), 0.26f + 0.15f * Mathf.Sin(a), 0f)); }
            Shape(MeshKit.Tube("MagnetBend", 0.062f, bend.ToArray()), "Bend", p, Vector3.zero, mRedPaint);
            foreach (int k in Both)
            {
                Rod("Arm", p, new Vector3(k * 0.15f, 0.1f, 0f), new Vector3(k * 0.15f, 0.27f, 0f), 0.062f, mRedPaint);
                Rod("Pole", p, new Vector3(k * 0.15f, 0.005f, 0f), new Vector3(k * 0.15f, 0.11f, 0f), 0.064f, mChrome);
                for (int i = 0; i < 3; i++) Shape(MeshKit.Lathe("StuckNut", V(0.012f, 0), V(0.026f, 0.001f), V(0.026f, 0.014f), V(0.012f, 0.015f)), "Nut", p, new Vector3(k * 0.15f + (i - 1) * 0.04f, 0.03f + i * 0.02f, -0.07f), i == 1 ? mBrass : mSteel, new Vector3(-80f, i * 40f, 0f));
            }
        }

        static readonly int[] TrashWorth = { 1, 1, 2, 2, 2, 3 };

        static void TrashShape(int kind, Transform p)
        {
            void Can(Vector3 at, float yaw, Material m, float squash)
            {
                var c = Pivot("Can", p, at);
                c.localRotation = Quaternion.Euler(0f, yaw, 90f);
                c.localScale = new Vector3(1f, squash, 1f);
                Shape(MeshKit.Lathe("SodaCan", V(0, -0.075f), V(0.034f, -0.075f), V(0.042f, -0.062f), V(0.042f, -0.02f), V(0.036f, 0f), V(0.042f, 0.022f), V(0.042f, 0.062f), V(0.034f, 0.075f), V(0, 0.075f)), "Can", c, Vector3.zero, m);
                foreach (int k in Both) Shape(MeshKit.Torus(0.034f, 0.004f), "Rim", c, new Vector3(0f, k * 0.075f, 0f), mSteel);
            }
            void Ball(Vector3 at, float size, Material m, int seed) // screwed-up paper
            {
                for (int i = 0; i < 3; i++) Box("Paper", p, at, Vector3.one * size, m, size * 0.12f, new Vector3(seed * 37f + i * 31f, seed * 53f + i * 29f, i * 30f));
            }
            switch (kind)
            {
                case 0: // cans
                    Can(new Vector3(0f, 0.042f, 0f), 24f, mCan, 1f);
                    Can(new Vector3(0.12f, 0.04f, 0.09f), 110f, mTeal, 0.62f);
                    Part(PrimitiveType.Sphere, "Puddle", p, new Vector3(-0.1f, 0.002f, 0.03f), new Vector3(0.17f, 0.006f, 0.12f), mCarton);
                    break;
                case 1: // a banana skin, the classic
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 90f + 20f, 0f);
                        Shape(MeshKit.Loft("Peel" + i % 2, 2f, new MeshKit.Section(0f, 0.016f, 0.008f, 0.075f), new MeshKit.Section(0.05f, 0.026f, 0.007f, 0.07f), new MeshKit.Section(0.12f, 0.03f, 0.006f, 0.022f), new MeshKit.Section(0.19f, 0.018f, 0.005f, 0.012f + i % 2 * 0.012f), new MeshKit.Section(0.215f, 0.003f, 0.003f, 0.02f)), "Peel", p, Vector3.zero, mBanana, q.eulerAngles);
                    }
                    Rod("Stalk", p, new Vector3(0f, 0.07f, 0f), new Vector3(0.012f, 0.118f, 0.006f), 0.011f, mLeather);
                    break;
                case 2: // paperwork
                    Ball(new Vector3(0f, 0.06f, 0f), 0.1f, mPaper, 1);
                    Ball(new Vector3(0.14f, 0.05f, 0.05f), 0.08f, mYellow, 2);
                    Ball(new Vector3(0.03f, 0.045f, 0.15f), 0.07f, mPaper, 3);
                    Box("Receipt", p, new Vector3(-0.12f, 0.004f, 0.08f), new Vector3(0.075f, 0.003f, 0.2f), mPaper, 0.001f, new Vector3(0f, 34f, 0f));
                    break;
                case 3: // pizza box, slightly open
                    Box("BoxBase", p, new Vector3(0f, 0.022f, 0f), new Vector3(0.38f, 0.04f, 0.38f), mCarton, 0.006f);
                    var lid = Pivot("Lid", p, new Vector3(0f, 0.044f, 0.19f));
                    lid.localRotation = Quaternion.Euler(17f, 0f, 0f);
                    Box("LidBoard", lid, new Vector3(0f, 0.012f, -0.19f), new Vector3(0.385f, 0.02f, 0.385f), mCarton, 0.005f);
                    Card("LidPrint", lid, new Vector3(0f, 0.0235f, -0.19f), V(0.37f, 0.37f), Picture("pizza_box", 0.2f), new Vector3(90f, 0f, 0f));
                    Shape(MeshKit.Tube("Crust", 0.017f, new Vector3(-0.08f, 0.02f, 0f), new Vector3(0f, 0.03f, 0.03f), new Vector3(0.08f, 0.02f, 0f)), "Crust", p, new Vector3(0.05f, 0f, -0.29f), mWood);
                    break;
                case 4: // takeaway cup and noodle box
                    var cup = Pivot("Cup", p, new Vector3(-0.09f, 0.055f, 0f));
                    cup.localRotation = Quaternion.Euler(0f, 30f, 96f);
                    Shape(MeshKit.Lathe("PaperCup", V(0, -0.09f), V(0.042f, -0.09f), V(0.058f, 0.08f), V(0.062f, 0.085f), V(0, 0.09f)), "Cup", cup, Vector3.zero, mCan);
                    Shape(MeshKit.Lathe("CupLid", V(0.062f, 0.08f), V(0.064f, 0.095f), V(0.05f, 0.1f), V(0, 0.1f)), "Lid", cup, Vector3.zero, mPaper);
                    Rod("Straw", cup, new Vector3(0f, 0.09f, 0f), new Vector3(0.02f, 0.17f, 0f), 0.006f, mPaper);
                    Box("Carton", p, new Vector3(0.1f, 0.06f, 0.05f), new Vector3(0.13f, 0.12f, 0.12f), mPaper, 0.012f, new Vector3(0f, -22f, 0f));
                    for (int i = 0; i < 4; i++) Shape(MeshKit.Tube("SadNoodle" + i, 0.007f, new Vector3(0f, 0.12f, 0f), new Vector3(0.03f + i * 0.014f, 0.13f, -0.03f), new Vector3(0.05f + i * 0.02f, 0.06f, -0.06f - i * 0.008f), new Vector3(0.06f + i * 0.03f, 0.008f, -0.09f)), "Noodle", p, new Vector3(0.08f, 0f, 0.03f), mCan);
                    break;
                default: // a bin bag somebody nearly took out
                    Shape(MeshKit.SmoothLathe("LitterBag", V(0.05f, 0f), V(0.17f, 0.02f), V(0.2f, 0.11f), V(0.16f, 0.22f), V(0.07f, 0.29f), V(0.026f, 0.315f)), "Bag", p, Vector3.zero, mBinBag);
                    foreach (int k in Both) Shape(MeshKit.Loft("BagEar", 2f, new MeshKit.Section(0f, 0.012f, 0.012f, 0f), new MeshKit.Section(0.05f, 0.03f, 0.008f, 0.012f), new MeshKit.Section(0.1f, 0.006f, 0.004f, 0.02f)), "Ear", p, new Vector3(0f, 0.315f, 0f), mBinBag, new Vector3(-42f, k * 74f, 0f));
                    Shape(MeshKit.Torus(0.03f, 0.009f), "Tie", p, new Vector3(0f, 0.31f, 0f), mYellow);
                    for (int i = 0; i < 6; i++) Part(PrimitiveType.Sphere, "Lump", p, new Vector3(Mathf.Cos(i * 1.05f) * 0.145f, 0.07f + i % 3 * 0.05f, Mathf.Sin(i * 1.05f) * 0.145f), Vector3.one * (0.09f + i % 2 * 0.03f), mBinBag);
                    Can(new Vector3(0.24f, 0.042f, -0.07f), 70f, mCan, 1f);
                    Ball(new Vector3(-0.22f, 0.04f, -0.08f), 0.065f, mPaper, 5);
                    break;
            }
        }

        static void LoadLitterPaint()
        {
            mThroat = Paint("Throat", C(116, 20, 38), 0f, 0.75f);
            mTongue = Paint("Tongue", C(232, 96, 122), 0f, 0.8f);
            mEmber = Glow("Ember", C(214, 62, 8), 0.75f);
            mHotCoal = Glow("HotCoal", C(255, 132, 24), 1.1f);
            mCoal = Paint("Coal", C(46, 24, 20), 0f, 0.2f);
            mBinBag = Paint("BinBag", C(34, 38, 52), 0f, 0.82f);
            mBanana = Paint("Banana", C(250, 216, 60), 0f, 0.4f);
            mCan = Paint("SodaCan", C(230, 60, 40), 0.35f, 0.7f);
            mCarton = Paint("Carton", C(196, 160, 110), 0f, 0.15f, "wear");
        }

        /// <summary>
        /// Puts the ship's parts in and drops trash on every floor: against walls and furniture more often than not,
        /// never under anything, and always the same way so saved games still fit.
        /// </summary>
        static void ScatterLitter()
        {
            Physics.SyncTransforms();
            PartItems();
            int piles = st.index == 2 ? 58 : 46;
            var rnd = new System.Random(77 + st.index * 31);
            float Range(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            var busy = new List<Vector3> { st.spawn.position };
            foreach (var u in stRoot.GetComponentsInChildren<Interactable>(true)) busy.Add(u.transform.position);
            foreach (var h in st.partSpots) busy.Add(h.position);

            var first = new GameObject[TrashWorth.Length];
            var list = new List<Interactable>();
            float area = 0f;
            foreach (var r in rooms) area += Mathf.Sqrt(r.bounds.size.x * r.bounds.size.z);
            int solid = ~(1 << 2);
            foreach (var r in rooms)
            {
                var floors = new List<float> { r.bounds.min.y + 0.2f };
                foreach (var d in decks) if (d.room == r.name) floors.Add(stRoot.position.y + d.y);
                int want = Mathf.Max(2, Mathf.RoundToInt(piles * Mathf.Sqrt(r.bounds.size.x * r.bounds.size.z) / area));
                for (int n = 0; n < want && list.Count < 60; n++)
                {
                    Vector3 best = default;
                    float bestAt = float.MaxValue, level = floors[n % floors.Count];
                    for (int tries = 0, ok = 0; tries < 400 && ok < 5; tries++)
                    {
                        var at = new Vector3(Range(r.bounds.min.x + 0.45f, r.bounds.max.x - 0.45f), level, Range(r.bounds.min.z + 0.45f, r.bounds.max.z - 0.45f));
                        if (!Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out var floor, 2.2f, solid) || Mathf.Abs(floor.point.y - at.y) > 0.03f) continue;
                        if (Physics.CheckBox(at + Vector3.up * 0.32f, new Vector3(0.3f, 0.24f, 0.3f), Quaternion.identity, solid)) continue;
                        bool taken = false;
                        foreach (var b in busy) taken |= Mathf.Abs(b.y - at.y) < 2.5f && new Vector2(b.x - at.x, b.z - at.z).sqrMagnitude < 0.95f * 0.95f;
                        if (taken) continue;
                        ok++;
                        // How far to the nearest thing to lie against
                        float gap = 3f;
                        for (int i = 0; i < 8; i++)
                            if (Physics.Raycast(at + Vector3.up * 0.3f, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, out var h, 3f, solid)) gap = Mathf.Min(gap, h.distance);
                        gap += Range(0f, 0.9f);
                        if (gap < bestAt) { bestAt = gap; best = at; }
                    }
                    if (bestAt == float.MaxValue) continue; // no room left here
                    busy.Add(best);
                    int kind = rnd.Next(TrashWorth.Length);
                    var p = Pivot("Trash", stRoot, stRoot.InverseTransformPoint(best));
                    p.localRotation = Quaternion.Euler(0f, Range(0f, 360f), 0f);
                    if (first[kind] == null)
                    {
                        var model = first[kind] = Pivot("Model", p, Vector3.zero).gameObject;
                        TrashShape(kind, model.transform);
                        Merge(model.transform);
                        foreach (var x in model.GetComponentsInChildren<Renderer>()) x.shadowCastingMode = ShadowCastingMode.Off;
                    }
                    else Object.Instantiate(first[kind], p, false).name = "Model";
                    var use = p.gameObject.AddComponent<Interactable>();
                    use.kind = Interactable.Kind.Trash;
                    use.index = list.Count;
                    use.pieces = TrashWorth[kind];
                    use.range = 2.4f;
                    list.Add(use);
                    if (st.index == 2) Loose(p, null, Mathf.Min(4f, r.bounds.size.y - 0.4f));
                }
            }
            st.trash = list.ToArray();
            int pieces = 0;
            foreach (var t in list) pieces += t.pieces;
            Debug.Log($"[Setup] {stRoot.name}: {list.Count} piles of trash worth {pieces} pieces, {st.partItems.Length} ship parts and {st.partSpots.Length} places to hide them");
        }
    }
}
