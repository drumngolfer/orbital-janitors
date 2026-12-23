using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// OJ-07, the crew's battered little ship. It stands on the pad at every station, with different
    /// bits broken each time. Parts under "Swap" change when you pay for the repair.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static void Engine(Transform p, Vector3 at, Vector3 euler)
        {
            var engine = MeshKit.Lathe("Engine", V(0, -0.7f), V(0.28f, -0.7f), V(0.34f, -0.85f), V(0.38f, -0.85f), V(0.42f, -0.5f), V(0.42f, 0.35f), V(0.34f, 0.6f), V(0.18f, 0.72f), V(0, 0.75f));
            var pod = Shape(engine, "Engine", p, at, mOrange, euler);
            Shape(MeshKit.Torus(0.43f, 0.04f), "EngineRing", pod.transform, new Vector3(0f, 0.2f, 0f), mChar);
            Shape(MeshKit.Torus(0.425f, 0.018f), "EngineTrim", pod.transform, new Vector3(0f, -0.35f, 0f), mBrass);
            Shape(MeshKit.Lathe("EngineGlow", V(0, 0), V(0.27f, 0)), "EngineGlow", pod.transform, new Vector3(0f, -0.71f, 0f), mLampCool);
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                Bolt(pod.transform, d * 0.42f + Vector3.up * 0.32f, d, 0.02f);
                Rod("Vane", pod.transform, d * 0.05f + Vector3.up * -0.78f, d * 0.32f + Vector3.up * -0.78f, 0.012f, mSteel);
            }
        }

        static void Skid(Transform p, int k)
        {
            Box("Skid", p, new Vector3(k * 0.62f, -1.12f, 0f), new Vector3(0.16f, 0.1f, 2.4f), mChar, 0.04f);
            foreach (float z in new[] { -0.8f, 0.8f }) Rod("Leg", p, new Vector3(k * 0.55f, -0.7f, z), new Vector3(k * 0.62f, -1.1f, z), 0.045f, mSteel);
        }

        /// <summary>`broken`: which set of damage, 0 or 1 (one per station).</summary>
        static void Ship(Vector3 pos, float yaw, int broken)
        {
            st.brokenParts = new GameObject[3];
            st.repairedParts = new GameObject[3];
            var s = Prop("The ship", pos, yaw, ship =>
            {
                MeshKit.Section S(float z, float w, float h, float y) => new MeshKit.Section(z, w, h, y);
                Shape(MeshKit.Loft("TugTail", 4f, S(-2.1f, 0.02f, 0.02f, 0f), S(-2.1f, 0.72f, 0.5f, 0f), S(-2.0f, 0.82f, 0.6f, 0f), S(-1.5f, 0.95f, 0.72f, 0f)), "Tail", ship, Vector3.zero, mChar);
                Shape(MeshKit.Loft("TugBody", 4f, S(-1.5f, 0.98f, 0.75f, 0f), S(-0.8f, 1.08f, 0.82f, 0f), S(0.1f, 1.08f, 0.82f, 0f)), "Body", ship, Vector3.zero, mCream);
                Shape(MeshKit.Loft("TugBand", 4f, S(0.1f, 1.1f, 0.84f, 0f), S(0.5f, 1.1f, 0.84f, 0f)), "Band", ship, Vector3.zero, mOrange);
                Shape(MeshKit.Loft("TugNose", 3.4f, S(0.5f, 1.07f, 0.81f, 0f), S(1.2f, 1.0f, 0.72f, -0.05f), S(1.8f, 0.8f, 0.54f, -0.14f), S(2.15f, 0.52f, 0.34f, -0.2f), S(2.28f, 0.2f, 0.14f, -0.22f), S(2.3f, 0.01f, 0.01f, -0.22f)), "Nose", ship, Vector3.zero, mCream);
                Shape(MeshKit.Loft("TugCanopy", 2.8f, S(0.45f, 0.02f, 0.02f, 0.62f), S(0.6f, 0.62f, 0.36f, 0.6f), S(1.0f, 0.72f, 0.42f, 0.5f), S(1.5f, 0.6f, 0.34f, 0.32f), S(1.95f, 0.02f, 0.02f, 0.1f)), "Canopy", ship, Vector3.zero, mVisor);

                var name = Picture("tug_name");
                var headlight = MeshKit.Lathe("Headlight", V(0, 0), V(0.13f, 0), V(0.15f, 0.12f), V(0.11f, 0.13f), V(0, 0.13f));
                foreach (int k in new[] { -1, 1 })
                {
                    Card("Name", ship, new Vector3(k * 1.095f, 0.12f, -0.55f), V(1.3f, 0.36f), name, new Vector3(0f, k * -90f, 0f));
                    if (k > 0 || broken != 0) Engine(ship, new Vector3(k * 1.38f, -0.05f, -1.35f), FaceForward);
                    Box("Fin", ship, new Vector3(k * 0.62f, 0.95f, -1.6f), new Vector3(0.08f, 0.7f, 0.6f), mTeal, 0.03f, new Vector3(-18f, 0f, k * -14f));
                    if (k < 0 || broken != 1) Skid(ship, k);
                    Shape(headlight, "Headlight", ship, new Vector3(k * 0.42f, -0.3f, 2.02f), mLampWarm, new Vector3(75f, k * 14f, 0f));
                }
                Shape(MeshKit.Torus(0.17f, 0.045f), "TowHook", ship, new Vector3(0f, -0.42f, 2.2f), mBrass, new Vector3(0f, 0f, 90f));
                // Stickers and paperwork on the back
                Card("Bumper", ship, new Vector3(0f, 0.2f, -2.112f), V(0.95f, 0.253f), Picture("bumper"), Vector3.zero);
                Card("RookieSign", ship, new Vector3(-0.42f, -0.2f, -2.112f), V(0.34f, 0.34f), Picture("rookie"), Vector3.zero);
                for (int i = 0; i < 5; i++) Box("TailVent", ship, new Vector3(0.25f, -0.08f - i * 0.055f, -2.108f), new Vector3(0.5f, 0.022f, 0.03f), mSteel, 0.008f);
                foreach (int k in new[] { -1, 1 })
                {
                    Part(PrimitiveType.Sphere, "TailLight", ship, new Vector3(k * 0.6f, 0.2f, -2.1f), new Vector3(0.13f, 0.13f, 0.06f), mRed);
                    Part(PrimitiveType.Sphere, "NavLight", ship, new Vector3(k * 0.72f, 1.3f, -1.75f), Vector3.one * 0.09f, k > 0 ? mRed : mLampCool);
                    // Porthole
                    var o = new Vector3(k, 0f, 0.1f);
                    var at = new Vector3(k * 1.035f, 0.12f, 0.85f);
                    Shape(MeshKit.Torus(0.17f, 0.035f), "PortRim", ship, at, mBrass, Facing(o, Vector3.up));
                    Shape(MeshKit.Lathe("PortGlass", V(0.17f, 0), V(0.1f, 0.025f), V(0, 0.035f)), "PortGlass", ship, at, mVisor, Facing(o, Vector3.up));
                    // Riveted repair plates
                    Box("Plate", ship, new Vector3(k * 1.082f, -0.38f, -0.35f), new Vector3(0.03f, 0.3f, 0.5f), k > 0 ? mTeal : mSteel, 0.01f, new Vector3(0f, 0f, k * 6f));
                    for (int i = 0; i < 4; i++) Bolt(ship, new Vector3(k * 1.1f, (i & 1) == 0 ? -0.49f : -0.27f, (i & 2) == 0 ? -0.55f : -0.15f), new Vector3(k, 0f, 0f), 0.022f);
                    Rod("RoofRail", ship, new Vector3(k * 0.62f, 0.93f, -1.0f), new Vector3(k * 0.62f, 0.93f, 0.25f), 0.022f, mSteel);
                    // Exhaust plumbing
                    var plumbing = Pivot("Plumbing", ship, Vector3.zero);
                    plumbing.localScale = new Vector3(k, 1f, 1f);
                    Shape(MeshKit.Tube("TugPipe", 0.035f, new Vector3(0.95f, 0.5f, -0.75f), new Vector3(1.16f, 0.5f, -0.95f), new Vector3(1.3f, 0.42f, -1.15f), new Vector3(1.38f, 0.32f, -1.3f)), "TugPipe", plumbing, Vector3.zero, mBrass);
                }
                // Wiper, dish and roof box
                Rod("Wiper", ship, new Vector3(0.05f, 0.44f, 1.86f), new Vector3(0.3f, 0.83f, 1.42f), 0.013f, mRubber);
                Shape(MeshKit.SmoothLathe("Dish", V(0, 0), V(0.12f, 0.03f), V(0.24f, 0.12f), V(0.3f, 0.24f), V(0.285f, 0.24f), V(0.11f, 0.05f), V(0, 0.02f)), "Dish", ship, new Vector3(0.1f, 1.1f, -0.95f), mShell, new Vector3(42f, 20f, 0f));
                Rod("DishPost", ship, new Vector3(0.1f, 0.78f, -0.95f), new Vector3(0.1f, 1.12f, -0.95f), 0.03f, mSteel);

                Solid("ShipSolid", ship, new Vector3(0f, -0.1f, 0f), new Vector3(2.1f, 1.75f, 4.2f));
                Solid("ShipLegs", ship, new Vector3(0f, -1f, 0f), new Vector3(1.3f, 0.3f, 2.3f));
                Solid("ShipEngines", ship, new Vector3(0f, -0.05f, -1.35f), new Vector3(broken == 0 ? 2.2f : 3.5f, 0.8f, 1.3f));
                // Hull plating
                foreach (int k in Both)
                foreach (float z in new[] { -1.42f, -0.78f, 0.02f })
                for (int i = 0; i < 6; i++) Bolt(ship, new Vector3(k * (z < -1f ? 1.0f : 1.085f), -0.45f + i * 0.18f, z), new Vector3(k, 0f, 0f), 0.014f);

                Transform Swap(int part, bool ok)
                {
                    var t = Pivot("Swap " + (ok ? "fixed " : "broken ") + part, Keep(ship), Vector3.zero);
                    (ok ? st.repairedParts : st.brokenParts)[part] = t.gameObject;
                    return t;
                }
                // From the closet on The Greasy Spoon, and on the ship ever after
                var duck = Pivot("Swap duck", Keep(ship), new Vector3(0f, 0.12f, 2.08f));
                ShipDuck(duck, 0.42f, 0f);
                st.shipDuck = duck.gameObject;

                // The patch on the hull, once it's done
                void Patch(Transform p)
                {
                    Box("Patch", p, new Vector3(1.11f, -0.3f, 0.42f), new Vector3(0.035f, 0.56f, 0.66f), mSteel, 0.012f, new Vector3(0f, 0f, 3f));
                    Card("PatchPrint", p, new Vector3(1.1295f, -0.3f, 0.42f), V(0.36f, 0.216f), Picture("patched"), new Vector3(0f, -90f, 0f));
                    for (int i = 0; i < 8; i++) Bolt(p, new Vector3(1.128f, -0.3f + (i % 2 == 0 ? 0.23f : -0.23f), 0.16f + i / 2 * 0.175f), Vector3.right, 0.022f);
                }

                if (broken == 0)
                {
                    var hole = Swap(0, false);
                    Shape(MeshKit.Disc(0.25f), "Hole", hole, new Vector3(1.107f, -0.3f, 0.42f), mPupil, new Vector3(0f, 0f, -90f));
                    for (int i = 0; i < 9; i++) // torn metal
                    {
                        var q = Quaternion.Euler(i * 40f, 0f, 0f);
                        Box("Torn", hole, new Vector3(1.13f, -0.3f, 0.42f) + q * new Vector3(0f, 0.25f, 0f), new Vector3(0.012f, 0.13f + 0.05f * (i % 3), 0.15f), mSteel, 0.004f, (q * Quaternion.Euler(0f, 0f, -38f - i % 2 * 22f)).eulerAngles);
                    }
                    Patch(Swap(0, true));

                    var off = Swap(1, false);
                    Engine(off, new Vector3(-2.25f, -0.76f, -1.0f), new Vector3(90f, 38f, 0f));
                    Shape(MeshKit.Lathe("EngineStub", V(0, 0), V(0.2f, 0), V(0.2f, 0.08f), V(0.14f, 0.1f), V(0, 0.1f)), "Stub", off, new Vector3(-0.98f, -0.05f, -1.3f), mSteel, new Vector3(0f, 0f, 90f));
                    foreach (var (dz, m) in new[] { (-0.09f, mRedPaint), (0f, mYellow), (0.09f, mLampCool) })
                        Shape(MeshKit.Tube($"Wire{dz}", 0.014f, new Vector3(0f, 0f, 0f), new Vector3(-0.16f, 0.02f, dz), new Vector3(-0.26f, -0.16f, dz * 1.6f), new Vector3(-0.2f, -0.36f, dz * 2f)), "Wire", off, new Vector3(-1.05f, -0.05f, -1.3f), m);
                    Engine(Swap(1, true), new Vector3(-1.38f, -0.05f, -1.35f), FaceForward);

                    var computer = Swap(2, false);
                    Box("Bay", computer, new Vector3(0.93f, -0.02f, 1.3f), new Vector3(0.08f, 0.32f, 0.42f), mPupil, 0.01f, new Vector3(0f, -14f, 0f));
                    Box("Hatch", computer, new Vector3(1.09f, -0.26f, 1.32f), new Vector3(0.02f, 0.32f, 0.42f), mCream, 0.008f, new Vector3(0f, -14f, 52f));
                    for (int i = 0; i < 4; i++)
                        Shape(MeshKit.Tube($"Lead{i}", 0.012f, Vector3.zero, new Vector3(0.1f, 0.03f, 0.01f), new Vector3(0.15f, -0.1f - i * 0.03f, 0.03f), new Vector3(0.12f, -0.22f - i * 0.05f, 0.02f)), "Lead", computer, new Vector3(0.96f, 0.04f, 1.17f + i * 0.085f), i % 2 == 0 ? mRedPaint : mYellow);
                    var good = Swap(2, true);
                    Box("Panel", good, new Vector3(0.955f, -0.02f, 1.3f), new Vector3(0.06f, 0.32f, 0.42f), mTeal, 0.02f, new Vector3(0f, -14f, 0f));
                    for (int i = 0; i < 3; i++) Box("Light", good, new Vector3(0.99f - i * 0.024f, 0.06f, 1.2f + i * 0.1f), new Vector3(0.02f, 0.05f, 0.05f), mLampCool, 0.008f, new Vector3(0f, -14f, 0f));
                }
                else
                {
                    Patch(ship);
                    var gravy = Swap(0, false);
                    Shape(MeshKit.Tube("BadHose", 0.045f, new Vector3(1.0f, -0.55f, -0.9f), new Vector3(1.25f, -0.62f, -0.6f), new Vector3(1.3f, -0.95f, -0.35f), new Vector3(1.42f, -1.1f, 0.05f)), "BadHose", gravy, Vector3.zero, mRubber);
                    for (int i = 0; i < 6; i++) Part(PrimitiveType.Sphere, "Gravy", gravy, new Vector3(1.45f + i % 3 * 0.09f, -1.14f, 0.12f + i * 0.07f), new Vector3(0.24f - i * 0.02f, 0.06f, 0.2f), mLeather);
                    var line = Swap(0, true);
                    Shape(MeshKit.Tube("FuelLine", 0.045f, new Vector3(1.0f, -0.55f, -0.9f), new Vector3(1.16f, -0.6f, -0.6f), new Vector3(1.17f, -0.62f, 0.1f), new Vector3(1.02f, -0.55f, 0.7f)), "FuelLine", line, Vector3.zero, mBrass);
                    foreach (float z in new[] { -0.45f, 0f }) Shape(MeshKit.Torus(0.05f, 0.016f), "Clamp", line, new Vector3(1.165f, -0.61f, z), mSteel, FaceForward);

                    var bent = Swap(1, false);
                    Box("BentSkid", bent, new Vector3(0.78f, -1.08f, -0.7f), new Vector3(0.16f, 0.1f, 1.1f), mChar, 0.04f, new Vector3(4f, 22f, 0f));
                    Box("BentSkid", bent, new Vector3(0.72f, -0.95f, 0.45f), new Vector3(0.16f, 0.1f, 1.2f), mChar, 0.04f, new Vector3(-18f, -16f, 14f));
                    foreach (float z in new[] { -0.8f, 0.8f }) Rod("BentLeg", bent, new Vector3(0.55f, -0.7f, z), new Vector3(0.76f, -0.98f, z * 0.8f), 0.045f, mSteel);
                    Skid(Swap(1, true), 1);

                    var tank = Swap(2, true);
                    Shape(MeshKit.Capsule(0.3f, 1.5f), "LongTank", tank, new Vector3(0f, 1.24f, -0.2f), mOrange, FaceForward);
                    foreach (float z in new[] { -0.6f, 0.2f }) Shape(MeshKit.Torus(0.302f, 0.02f), "TankStrap", tank, new Vector3(0f, 1.24f, z), mChar, FaceForward);
                    Card("TankLabel", tank, new Vector3(0.305f, 1.24f, -0.2f), V(0.3f, 0.3f), Picture("spicy"), new Vector3(0f, -90f, 0f));
                    foreach (float z in new[] { -0.6f, 0.2f }) Box("Cradle", ship, new Vector3(0f, 0.9f, z), new Vector3(0.7f, 0.12f, 0.1f), mSteel, 0.02f);
                }
                if (broken != 0) return;
                Box("RoofBox", ship, new Vector3(0f, 0.95f, -0.1f), new Vector3(0.7f, 0.24f, 0.55f), mTeal, 0.05f);
                foreach (float z in new[] { -0.25f, 0.05f }) Box("RoofStrap", ship, new Vector3(0f, 0.95f, z), new Vector3(0.72f, 0.255f, 0.05f), mLeather, 0.015f);
            }, 3.2f);
            Use(s.transform, new Vector3(0f, 0f, 0f), Interactable.Kind.Ship, 0, 4.2f);
        }
    }
}
