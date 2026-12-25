using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Furniture for The Grand Gravity (HotelLevel.cs and StationThree.cs), part one: the lobby, the ballroom and the pool.
    /// Whatever isn't screwed down goes through Loose(), and floats off when the gravity fails.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static Material mVelvet, mVelvet2, mPlumPaint, mPink, mSheet, mNeonPink, mNeonBlue, mMarble, mRock, mAqua, mKeyTag, mPoolWater, mPiano;
        static readonly List<LooseThings.Thing> loose = new List<LooseThings.Thing>();
        static readonly List<GameObject> neons = new List<GameObject>();
        static float roomTop = 4f; // the height of the room being furnished

        static void LoadHotelPaint()
        {
            mVelvet = Paint("Velvet", C(150, 34, 74), 0f, 0.35f, "fabric");
            mVelvet2 = Paint("Velvet2", C(26, 104, 110), 0f, 0.35f, "fabric");
            mPlumPaint = Paint("PlumPaint", C(104, 40, 70), 0.05f, 0.65f, "wear");
            mPink = Paint("PinkPaint", C(240, 150, 166), 0f, 0.6f, "wear");
            mSheet = Paint("BedSheet", C(246, 240, 228), 0f, 0.2f, "fabric");
            mAqua = Paint("AquaCloth", C(120, 200, 204), 0f, 0.1f, "fabric");
            mMarble = Paint("Marble", C(236, 228, 214), 0f, 0.88f, "wear");
            mPiano = Paint("PianoBlack", C(20, 17, 24), 0.1f, 0.95f);
            mNeonPink = Glow("NeonPink", C(255, 70, 160), 2.6f);
            mNeonBlue = Glow("NeonBlue", C(60, 220, 255), 2.2f);
            mRock = Paint("SpaceRock", C(92, 74, 66), 0.1f, 0.3f, "wear");
            mKeyTag = Paint("KeyTag", C(214, 60, 44), 0f, 0.7f);
            mPoolWater = MakeMaterial("PoolWater", Shader.Find("Standard"));
            mPoolWater.CopyPropertiesFromMaterial(mWater);
            mPoolWater.color = new Color(0.12f, 0.6f, 0.82f, 0.34f);
            mPoolWater.renderQueue = 2985;
        }

        /// <summary>This floats when the gravity is off.</summary>
        static DirtMaskSurface Loose(DirtMaskSurface s)
        {
            Loose(s.transform, s, roomTop);
            return s;
        }

        static void Loose(Transform t, DirtMaskSurface s, float ceiling) =>
            loose.Add(new LooseThings.Thing { what = t, washable = s, rise = Mathf.Clamp(ceiling - 2f, 0.5f, 2.6f) });

        /// <summary>A coloured tube that is only alight while there is power, over a dull one that is always there.</summary>
        static void Neon(Mesh mesh, Transform parent, Vector3 at, Material m, Vector3 euler = default)
        {
            Shape(mesh, "NeonTube", parent, at, mLampDead, euler).transform.localScale = Vector3.one * 0.999f;
            var on = Shape(mesh, "Neon", parent, at, m, euler);
            on.transform.localScale = Vector3.one * 1.002f;
            neons.Add(on);
            movers.Add(on.transform);
        }

        /// <summary>See-through and never dirty.</summary>
        static GameObject Water(Mesh mesh, Transform parent, Vector3 at)
        {
            var go = Shape(mesh, "Water", parent, at, mPoolWater);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        static Drifter Drift(Transform t, Vector3 turn, float bob, bool powered)
        {
            var d = t.gameObject.AddComponent<Drifter>();
            d.turn = turn;
            d.bob = bob;
            d.powered = powered;
            movers.Add(t);
            return d;
        }

        // ---------------- Sitting about ----------------

        static DirtMaskSurface Sofa(Vector3 at, float yaw, float w, Material cloth) => Loose(Prop(w > 1.2f ? "Sofa" : "Armchair", at, yaw, p =>
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((w - 0.3f) / 0.75f));
            Box("Base", p, new Vector3(0f, 0.2f, -0.44f), new Vector3(w, 0.2f, 0.82f), cloth, 0.05f);
            Box("Back", p, new Vector3(0f, 0.58f, -0.13f), new Vector3(w, 0.66f, 0.22f), cloth, 0.1f, new Vector3(-7f, 0f, 0f));
            Rod("BackRail", p, new Vector3(-w / 2f + 0.06f, 0.92f, -0.07f), new Vector3(w / 2f - 0.06f, 0.92f, -0.07f), 0.026f, mBrass);
            for (int i = 0; i < n; i++)
            {
                float x = -(w - 0.32f) / 2f + (i + 0.5f) * (w - 0.32f) / n;
                Box("Cushion", p, new Vector3(x, 0.38f, -0.5f), new Vector3((w - 0.32f) / n - 0.02f, 0.18f, 0.66f), cloth, 0.07f);
                for (int k = 0; k < 2; k++) Part(PrimitiveType.Sphere, "Button", p, new Vector3(x + (k - 0.5f) * 0.28f, 0.66f, -0.245f), Vector3.one * 0.032f, mBrass);
            }
            foreach (int k in Both)
            {
                Box("Arm", p, new Vector3(k * (w / 2f - 0.07f), 0.44f, -0.46f), new Vector3(0.18f, 0.34f, 0.84f), cloth, 0.08f);
                Shape(MeshKit.Capsule(0.1f, 0.86f), "ArmRoll", p, new Vector3(k * (w / 2f - 0.05f), 0.62f, -0.46f), cloth, FaceForward);
                foreach (float z in new[] { -0.1f, -0.8f }) Shape(MeshKit.SmoothLathe("SofaFoot", V(0.02f, 0), V(0.035f, 0.02f), V(0.03f, 0.06f), V(0.045f, 0.12f)), "Foot", p, new Vector3(k * (w / 2f - 0.1f), 0f, z), mBrass);
            }
            Solid("SofaSolid", p, new Vector3(0f, 0.45f, -0.44f), new Vector3(w, 0.9f, 0.84f));
        }));

        static void CoffeeTable(Vector3 at, float yaw) => Loose(Prop("Coffee table", at, yaw, p =>
        {
            Shape(MeshKit.Lathe("RoundTop", V(0, 0.4f), V(0.55f, 0.4f), V(0.57f, 0.415f), V(0.57f, 0.435f), V(0.55f, 0.45f), V(0, 0.45f)), "Top", p, Vector3.zero, mMarble);
            Shape(MeshKit.Torus(0.565f, 0.014f), "Edge", p, new Vector3(0f, 0.425f, 0f), mBrass);
            for (int i = 0; i < 3; i++)
            {
                var d = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
                Shape(MeshKit.Tube("TableLeg" + i, 0.018f, d * 0.14f + Vector3.up * 0.4f, d * 0.3f + Vector3.up * 0.22f, d * 0.42f), "Leg", p, Vector3.zero, mBrass);
            }
            Box("Magazine", p, new Vector3(-0.18f, 0.456f, 0.1f), new Vector3(0.22f, 0.012f, 0.3f), mOrange, 0.004f, new Vector3(0f, 24f, 0f));
            Box("Magazine", p, new Vector3(-0.14f, 0.468f, 0.08f), new Vector3(0.22f, 0.012f, 0.3f), mTeal, 0.004f, new Vector3(0f, -12f, 0f));
            Duck(p, new Vector3(0.22f, 0.45f, -0.12f), 0.2f, 150f);
            Mug(p, new Vector3(0.12f, 0.45f, 0.26f), mShell, 60f);
            Solid("TableSolid", p, new Vector3(0f, 0.22f, 0f), new Vector3(0.9f, 0.45f, 0.9f));
        }));

        /// <summary>A round rug, in rings.</summary>
        static void Rug(Vector3 at, float r, params Material[] rings) => Prop("Rug", at, 0f, p =>
        {
            for (int i = 0; i < rings.Length; i++)
            {
                float k = r * (1f - i / (float)rings.Length), y = 0.012f + i * 0.003f;
                Shape(MeshKit.Lathe($"Rug{k:0.00}{y:0.000}", V(k, 0.002f), V(k - 0.01f, y), V(0, y)), "Ring", p, Vector3.zero, rings[i]);
            }
        });

        // ---------------- The lobby ----------------

        static void Fountain(Vector3 at)
        {
            Prop("Fountain", at, 0f, p =>
            {
                Shape(MeshKit.Lathe("FountainBasin", V(2.3f, 0), V(2.34f, 0.05f), V(2.26f, 0.12f), V(2.26f, 0.42f), V(2.36f, 0.48f), V(2.36f, 0.56f), V(2.02f, 0.56f), V(2.0f, 0.5f), V(2.0f, 0.16f), V(0, 0.14f)), "Basin", p, Vector3.zero, mMarble);
                Shape(MeshKit.Torus(2.27f, 0.03f), "BasinTrim", p, new Vector3(0f, 0.27f, 0f), mBrass);
                for (int i = 0; i < 16; i++)
                {
                    var q = Quaternion.Euler(0f, i * 22.5f, 0f);
                    Box("Tile", p, q * new Vector3(0f, 0.27f, 2.265f), new Vector3(0.4f, 0.17f, 0.03f), i % 2 == 0 ? mPlumPaint : mTeal, 0.012f, new Vector3(0f, i * 22.5f, 0f));
                }
                Shape(MeshKit.SmoothLathe("FountainStem", V(0.62f, 0.1f), V(0.5f, 0.26f), V(0.22f, 0.5f), V(0.18f, 0.9f), V(0.3f, 1.12f), V(1.0f, 1.28f), V(1.16f, 1.42f), V(1.1f, 1.42f), V(0.9f, 1.32f), V(0.16f, 1.28f), V(0.13f, 1.7f), V(0.2f, 1.86f), V(0.56f, 1.98f), V(0.64f, 2.08f), V(0.6f, 2.08f), V(0.1f, 2.0f), V(0, 2.0f)), "Stem", p, Vector3.zero, mMarble);
                // A golden planet, balanced on top
                Part(PrimitiveType.Sphere, "Planet", p, new Vector3(0f, 2.62f, 0f), Vector3.one * 0.78f, mBrass);
                foreach (int k in Both) Shape(MeshKit.FlatRing(0.5f, 0.74f), "Ring", p, new Vector3(0f, 2.62f, 0f), mOrange, new Vector3(k > 0 ? 18f : 198f, 0f, k * 14f));
                Shape(MeshKit.Torus(0.75f, 0.02f), "RingEdge", p, new Vector3(0f, 2.62f, 0f), mBrass, new Vector3(18f, 0f, 14f));
                Rod("Pole", p, new Vector3(0f, 1.98f, 0f), new Vector3(0f, 2.3f, 0f), 0.05f, mBrass);
                for (int i = 0; i < 9; i++) Shape(MeshKit.Lathe("Coin", V(0.035f, 0), V(0.035f, 0.008f), V(0, 0.008f)), "Coin", p, Quaternion.Euler(0f, i * 53f, 0f) * new Vector3(0f, 0.16f, 0.8f + i * 0.12f), mBrass);
                for (int i = 0; i < 3; i++) Duck(p, Quaternion.Euler(0f, i * 120f + 30f, 0f) * new Vector3(0f, 0.36f, 1.6f), 0.3f, i * 80f);
                Solid("BasinSolid", p, new Vector3(0f, 0.28f, 0f), new Vector3(4.2f, 0.56f, 2.6f));
                Solid("BasinSolid", p, new Vector3(0f, 0.28f, 0f), new Vector3(2.6f, 0.56f, 4.2f));
                Solid("BasinSolid", p, new Vector3(0f, 0.28f, 0f), new Vector3(3.5f, 0.56f, 3.5f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
                Solid("StemSolid", p, new Vector3(0f, 1.4f, 0f), new Vector3(0.9f, 2.4f, 0.9f));
            });
            var wet = Pivot("Fountain water", dressing, at);
            Water(MeshKit.Lathe("BasinWater", V(2.0f, 0.4f), V(0, 0.4f)), wet, Vector3.zero);
            Water(MeshKit.Lathe("BowlWater", V(1.08f, 1.38f), V(0, 1.38f)), wet, Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0f, i * 45f, 0f);
                Water(MeshKit.Tube("Fall" + i, 0.035f, q * new Vector3(0f, 1.42f, 1.12f), q * new Vector3(0f, 1.38f, 1.3f), q * new Vector3(0f, 1f, 1.46f), q * new Vector3(0f, 0.42f, 1.52f)), wet, Vector3.zero);
            }
        }

        static void Chandelier(Vector3 at, float r, float drop)
        {
            Prop("Chandelier", at, 0f, p =>
            {
                Rod("Chain", p, new Vector3(0f, 0.3f, 0f), new Vector3(0f, drop, 0f), 0.03f, mBrass);
                Shape(MeshKit.Lathe("ChandelierRose", V(0.06f, 0), V(0.26f, 0.05f), V(0.3f, 0.1f)), "Rose", p, new Vector3(0f, drop - 0.1f, 0f), mBrass);
                Shape(MeshKit.SmoothLathe("ChandelierHeart", V(0, -0.5f), V(0.05f, -0.46f), V(0.16f, -0.3f), V(0.1f, -0.1f), V(0.2f, 0.06f), V(0.08f, 0.22f), V(0.05f, 0.34f), V(0, 0.36f)), "Heart", p, Vector3.zero, mBrass);
                for (int ring = 0; ring < 2; ring++)
                {
                    float rr = r * (1f - ring * 0.45f), y = ring * 0.42f - 0.1f;
                    int n = ring == 0 ? 12 : 6;
                    Shape(MeshKit.Torus(rr, 0.03f), "Hoop", p, new Vector3(0f, y, 0f), mBrass);
                    for (int i = 0; i < n; i++)
                    {
                        var q = Quaternion.Euler(0f, (i + ring * 0.5f) * 360f / n, 0f);
                        Shape(MeshKit.Tube($"Arm{ring}_{i}_{r:0.0}", 0.016f, q * new Vector3(0f, 0.06f, 0.08f), q * new Vector3(0f, y - 0.16f, rr * 0.5f), q * new Vector3(0f, y, rr)), "Arm", p, Vector3.zero, mBrass);
                        Shape(MeshKit.Lathe("CandleCup", V(0, 0), V(0.05f, 0.01f), V(0.075f, 0.04f), V(0.03f, 0.045f), V(0.03f, 0.15f), V(0, 0.15f)), "Cup", p, q * new Vector3(0f, y + 0.02f, rr), mPaper);
                        for (int k = 0; k < 3; k++) Part(PrimitiveType.Sphere, "Crystal", p, q * new Vector3(0f, y - 0.09f - k * 0.075f, rr), new Vector3(0.05f, 0.08f, 0.05f) * (1f - k * 0.15f), mChrome);
                    }
                }
            });
            var glow = Pivot("Chandelier bulbs", dressing, at);
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0, n = ring == 0 ? 12 : 6; i < n; i++)
                lamps.Add(Part(PrimitiveType.Sphere, "Bulb", glow, Quaternion.Euler(0f, (i + ring * 0.5f) * 360f / n, 0f) * new Vector3(0f, ring * 0.42f + 0.11f, r * (1f - ring * 0.45f)), new Vector3(0.09f, 0.14f, 0.09f), mLampWarm).GetComponent<Renderer>());
        }

        /// <summary>Front desk, `w` long. Staff stand at the back (+Z), guests at the front (-Z).</summary>
        static void ReceptionDesk(Vector3 at, float yaw, float w) => Prop("Reception desk", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 0.52f, 0f), new Vector3(w, 1.02f, 0.7f), mPlumPaint, 0.05f, solid: true);
            foreach (int k in Both) Shape(MeshKit.Lathe("DeskEnd", V(0.35f, 0), V(0.35f, 1.03f), V(0, 1.03f)), "End", p, new Vector3(k * w / 2f, 0f, 0f), mPlumPaint);
            Box("Top", p, new Vector3(0f, 1.07f, -0.04f), new Vector3(w + 0.5f, 0.08f, 0.9f), mMarble, 0.035f);
            Box("Kick", p, new Vector3(0f, 0.07f, -0.02f), new Vector3(w + 0.1f, 0.14f, 0.72f), mChar, 0.02f);
            int n = Mathf.RoundToInt(w / 0.62f);
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2f + (i + 0.5f) * w / n;
                Shape(MeshKit.Capsule(0.05f, 0.76f), "Rib", p, new Vector3(x - w / n / 2f, 0.56f, -0.36f), mBrass);
                Shape(MeshKit.Torus(0.17f, 0.016f), "Deco", p, new Vector3(x, 0.6f, -0.36f), mBrass, FaceForward);
                Part(PrimitiveType.Sphere, "DecoDot", p, new Vector3(x, 0.6f, -0.355f), new Vector3(0.12f, 0.12f, 0.05f), mPink);
            }
            // What's on it
            Box("BookSpine", p, new Vector3(-0.5f, 1.12f, -0.1f), new Vector3(0.66f, 0.03f, 0.46f), mLeather, 0.012f, new Vector3(0f, 6f, 0f));
            Box("Book", p, new Vector3(-0.5f, 1.14f, -0.1f), new Vector3(0.62f, 0.05f, 0.42f), mPaper, 0.015f, new Vector3(0f, 6f, 0f));
            Shape(MeshKit.Lathe("PenPot", V(0.05f, 0), V(0.05f, 0.03f), V(0, 0.03f)), "PenPot", p, new Vector3(-0.05f, 1.11f, 0f), mChar);
            Rod("Pen", p, new Vector3(-0.05f, 1.13f, 0f), new Vector3(0.03f, 1.3f, 0.05f), 0.008f, mBrass);
            Box("Monitor", p, new Vector3(1.3f, 1.34f, 0.12f), new Vector3(0.5f, 0.42f, 0.36f), mShell, 0.06f);
            Box("MonitorFoot", p, new Vector3(1.3f, 1.13f, 0.12f), new Vector3(0.24f, 0.06f, 0.24f), mChar, 0.02f);
            Box("Screen", p, new Vector3(1.3f, 1.36f, 0.305f), new Vector3(0.38f, 0.28f, 0.01f), mVisor, 0.004f);
            Plant(p, new Vector3(-w / 2f + 0.25f, 1.11f, 0f), 0.7f);
            for (int i = 0; i < 6; i++) Box("Leaflet", p, new Vector3(w / 2f - 0.3f + i % 3 * 0.13f, 1.19f, -0.2f + i / 3 * 0.1f), new Vector3(0.11f, 0.16f, 0.012f), i % 2 == 0 ? mOrange : mTeal, 0.003f, new Vector3(18f, 0f, 0f));
        });

        /// <summary>Rows of hooks behind the desk. Most of the keys have left with their guests.</summary>
        static void KeyRack(Vector3 at, float yaw) => Prop("Key rack", at, yaw, p =>
        {
            Box("Board", p, new Vector3(0f, 0f, -0.03f), new Vector3(2.6f, 1.2f, 0.06f), mWood, 0.02f);
            foreach (int k in Both)
            {
                Box("Side", p, new Vector3(k * 1.32f, 0f, -0.06f), new Vector3(0.07f, 1.3f, 0.12f), mBrass, 0.02f);
                Box("Top", p, new Vector3(0f, k * 0.63f, -0.06f), new Vector3(2.7f, 0.07f, 0.12f), mBrass, 0.02f);
            }
            for (int j = 0; j < 4; j++)
            for (int i = 0; i < 11; i++)
            {
                var c = new Vector3(-1.15f + i * 0.23f, 0.42f - j * 0.28f, -0.065f);
                Shape(MeshKit.Torus(0.018f, 0.005f), "Hook", p, c, mBrass, FaceForward);
                Box("Slot", p, c + new Vector3(0f, 0.075f, 0f), new Vector3(0.14f, 0.05f, 0.01f), mPaper, 0.003f);
                if ((i * 7 + j * 5) % 6 != 0) continue;
                Rod("KeyRod", p, c + new Vector3(0f, -0.02f, -0.012f), c + new Vector3(0f, -0.1f, -0.014f), 0.006f, mBrass);
                Box("KeyTag", p, c + new Vector3(0f, -0.15f, -0.016f), new Vector3(0.05f, 0.09f, 0.014f), mKeyTag, 0.006f);
            }
        });

        static void SuitcaseShape(Transform parent, Vector3 at, Vector3 euler, Vector3 size, int tint)
        {
            Material[] paint = { mLeather, mTeal, mPlumPaint, mOrange, mYellow, mVelvet2 };
            var m = paint[tint % paint.Length];
            var p = Pivot("Case", parent, at);
            p.localRotation = Quaternion.Euler(euler);
            Box("Shell", p, new Vector3(0f, size.y / 2f, 0f), size, m, 0.05f);
            Box("Seam", p, new Vector3(0f, size.y / 2f, 0f), new Vector3(size.x + 0.012f, size.y + 0.012f, 0.03f), mChar, 0.012f);
            foreach (int k in Both)
            {
                Box("Belt", p, new Vector3(k * size.x * 0.28f, size.y / 2f, 0f), new Vector3(0.045f, size.y + 0.02f, size.z + 0.02f), mLeather, 0.01f);
                Box("Buckle", p, new Vector3(k * size.x * 0.28f, size.y * 0.7f, -size.z / 2f - 0.014f), new Vector3(0.07f, 0.05f, 0.015f), mBrass, 0.006f);
                foreach (int j in Both) foreach (int e in Both) Part(PrimitiveType.Sphere, "Corner", p, new Vector3(k * (size.x / 2f - 0.03f), size.y / 2f + j * (size.y / 2f - 0.03f), e * (size.z / 2f - 0.03f)), Vector3.one * 0.085f, mBrass);
            }
            Shape(MeshKit.Tube($"CaseHandle{size.x:0.00}", 0.014f, new Vector3(-0.09f, 0f, 0f), new Vector3(-0.08f, 0.05f, 0f), new Vector3(0.08f, 0.05f, 0f), new Vector3(0.09f, 0f, 0f)), "Handle", p, new Vector3(0f, size.y, 0f), mChar);
        }

        /// <summary>`kind` picks its size and colour. Lying: flat on its back.</summary>
        static void Suitcase(Vector3 at, float yaw, int kind, bool lying = false) => Loose(Prop("Suitcase", at, yaw, p =>
        {
            var size = new Vector3(0.62f + 0.08f * (kind % 3), 0.44f + 0.07f * (kind % 2), 0.2f + 0.03f * (kind % 4));
            SuitcaseShape(p, lying ? new Vector3(0f, size.z / 2f, -size.y / 2f) : Vector3.zero, lying ? new Vector3(90f, 0f, 0f) : Vector3.zero, size, kind);
            Solid("CaseSolid", p, new Vector3(0f, lying ? size.z / 2f : size.y / 2f, 0f), lying ? new Vector3(size.x, size.z, size.y) : size);
        }));

        /// <summary>A bellhop's brass trolley, loaded by somebody with no plans to unload it.</summary>
        static void LuggageTrolley(Vector3 at, float yaw, int seed) => Loose(Prop("Luggage trolley", at, yaw, p =>
        {
            Box("Deck", p, new Vector3(0f, 0.24f, 0f), new Vector3(1.3f, 0.07f, 0.66f), mVelvet, 0.025f);
            Box("DeckTrim", p, new Vector3(0f, 0.225f, 0f), new Vector3(1.36f, 0.05f, 0.72f), mBrass, 0.02f);
            foreach (int k in Both)
            foreach (int j in Both)
            {
                Shape(MeshKit.Torus(0.075f, 0.03f), "Wheel", p, new Vector3(k * 0.5f, 0.1f, j * 0.25f), mRubber, new Vector3(0f, 0f, 90f));
                Shape(MeshKit.Tube($"TrolleyHoop{k}{j}", 0.022f, new Vector3(k * 0.62f, 0.25f, j * 0.3f), new Vector3(k * 0.62f, 1.2f, j * 0.3f), new Vector3(k * 0.55f, 1.72f, j * 0.16f), new Vector3(0f, 1.92f, 0f)), "Hoop", p, Vector3.zero, mBrass);
            }
            Part(PrimitiveType.Sphere, "Knob", p, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.1f, mBrass);
            SuitcaseShape(p, new Vector3(-0.28f, 0.28f, 0f), new Vector3(0f, 88f, 0f), new Vector3(0.6f, 0.46f, 0.24f), seed);
            SuitcaseShape(p, new Vector3(0.02f, 0.28f, 0f), new Vector3(0f, 92f, 0f), new Vector3(0.56f, 0.54f, 0.22f), seed + 1);
            SuitcaseShape(p, new Vector3(0.32f, 0.28f, 0.02f), new Vector3(0f, 84f, 0f), new Vector3(0.5f, 0.4f, 0.2f), seed + 3);
            SuitcaseShape(p, new Vector3(-0.06f, 0.95f, -0.2f), new Vector3(90f, 14f, 0f), new Vector3(0.6f, 0.42f, 0.2f), seed + 4);
            Solid("TrolleySolid", p, new Vector3(0f, 0.6f, 0f), new Vector3(1.36f, 1.2f, 0.72f));
        }));

        static void LiftDoors(Vector3 at, float yaw) => Prop("Lift", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Box("Jamb", p, new Vector3(k * 0.98f, 1.2f, -0.07f), new Vector3(0.2f, 2.4f, 0.16f), mBrass, 0.03f);
                Box("Door", p, new Vector3(k * 0.44f, 1.15f, -0.035f), new Vector3(0.86f, 2.28f, 0.05f), mPlumPaint, 0.012f);
                for (int i = 0; i < 3; i++) Shape(MeshKit.Torus(0.36f - i * 0.1f, 0.012f), "Deco", p, new Vector3(k * 0.44f, 1.3f, -0.065f), mBrass, FaceForward);
                Box("Edge", p, new Vector3(k * 0.02f, 1.15f, -0.055f), new Vector3(0.02f, 2.28f, 0.03f), mBrass, 0.006f);
                Part(PrimitiveType.Sphere, "Button", p, new Vector3(1.3f, 1.2f + k * 0.07f, -0.045f), new Vector3(0.07f, 0.07f, 0.03f), k > 0 ? mAmber : mPaper);
            }
            Box("Lintel", p, new Vector3(0f, 2.46f, -0.08f), new Vector3(2.2f, 0.26f, 0.18f), mBrass, 0.05f);
            Shape(MeshKit.Disc(0.3f), "Dial", p, new Vector3(0f, 2.8f, -0.05f), mPaper, new Vector3(-90f, 0f, 0f));
            Shape(MeshKit.Torus(0.31f, 0.03f), "DialRim", p, new Vector3(0f, 2.8f, -0.05f), mBrass, FaceForward);
            Rod("Hand", p, new Vector3(0f, 2.78f, -0.07f), new Vector3(0.12f, 3.0f, -0.07f), 0.012f, mRedPaint);
            Card("Sorry", p, new Vector3(0f, 1.55f, -0.082f), V(0.8f, 0.5f), Picture("lift_sorry"), new Vector3(0f, 0f, 2f));
            Box("Buttons", p, new Vector3(1.3f, 1.2f, -0.02f), new Vector3(0.16f, 0.34f, 0.04f), mBrass, 0.02f);
        });

        /// <summary>A flight of stairs going up towards +Z, `rise` high and `run` long, starting at `at`.</summary>
        static void Staircase(Vector3 at, float rise, float run, float w)
        {
            const int n = 16;
            var slope = Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f);
            float along = Mathf.Sqrt(rise * rise + run * run);
            Prop("Grand staircase", at, 0f, p =>
            {
                for (int i = 0; i < n; i++)
                {
                    float y = (i + 1) * rise / n, z = (i + 0.5f) * run / n;
                    Box("Step", p, new Vector3(0f, y / 2f, z), new Vector3(w, y, run / n + 0.002f), i % 2 == 0 ? mMarble : mPlumPaint, 0.012f);
                    Box("Carpet", p, new Vector3(0f, y + 0.006f, z), new Vector3(w * 0.62f, 0.014f, run / n + 0.012f), mVelvet, 0.004f);
                    Rod("CarpetRod", p, new Vector3(-w * 0.33f, y - rise / n + 0.02f, z - run / n / 2f - 0.012f), new Vector3(w * 0.33f, y - rise / n + 0.02f, z - run / n / 2f - 0.012f), 0.01f, mBrass);
                    foreach (int k in Both) Rod("Baluster", p, new Vector3(k * (w / 2f - 0.07f), y, z), new Vector3(k * (w / 2f - 0.07f), y + 0.86f, z), 0.016f, mBrass);
                }
                foreach (int k in Both)
                {
                    var a = new Vector3(k * (w / 2f - 0.07f), rise / n + 0.88f, run / n / 2f);
                    Rod("Rail", p, a, a + new Vector3(0f, rise * (n - 1) / n, run * (n - 1) / n), 0.04f, mWood);
                    Shape(MeshKit.SmoothLathe("Newel", V(0.09f, 0), V(0.1f, 0.05f), V(0.06f, 0.12f), V(0.06f, 1f), V(0.1f, 1.08f), V(0, 1.12f)), "Newel", p, new Vector3(k * (w / 2f - 0.02f), 0f, -0.06f), mBrass);
                    Part(PrimitiveType.Sphere, "NewelBall", p, new Vector3(k * (w / 2f - 0.02f), 1.22f, -0.06f), Vector3.one * 0.24f, mBrass);
                    Solid("RailSolid", p, new Vector3(k * (w / 2f - 0.04f), rise / 2f + 0.5f, run / 2f), new Vector3(0.1f, 0.8f, along - 0.3f)).transform.localRotation = slope;
                }
                Solid("Ramp", p, new Vector3(0f, rise / 2f, run / 2f) - slope * new Vector3(0f, 0.2f, 0f), new Vector3(w, 0.4f, along + 0.1f)).transform.localRotation = slope;
                for (int i = 1; i < 6; i++) Solid("Under", p, new Vector3(0f, rise * i / 12f - 0.1f, run * (i + 0.5f) / 6f), new Vector3(w, rise * i / 6f - 0.2f, run / 6f));
            });
        }

        /// <summary>Railing along x, `w` long, standing on `at`.</summary>
        static void Balustrade(Vector3 at, float w, float yaw = 0f) => Prop("Balustrade", at, yaw, p =>
        {
            Rod("Rail", p, new Vector3(-w / 2f, 1f, 0f), new Vector3(w / 2f, 1f, 0f), 0.05f, mWood);
            Box("Foot", p, new Vector3(0f, 0.05f, 0f), new Vector3(w, 0.1f, 0.14f), mPlumPaint, 0.02f);
            int n = Mathf.RoundToInt(w / 0.32f);
            for (int i = 0; i <= n; i++)
                if (i % 5 == 0 || i == n) Box("Post", p, new Vector3(-w / 2f + i * w / n, 0.52f, 0f), new Vector3(0.1f, 1.02f, 0.1f), mBrass, 0.03f);
                else
                {
                    Rod("Baluster", p, new Vector3(-w / 2f + i * w / n, 0.1f, 0f), new Vector3(-w / 2f + i * w / n, 1f, 0f), 0.014f, mBrass);
                    Part(PrimitiveType.Sphere, "Bead", p, new Vector3(-w / 2f + i * w / n, 0.55f, 0f), new Vector3(0.07f, 0.11f, 0.07f), mBrass);
                }
            Solid("RailSolid", p, new Vector3(0f, 0.55f, 0f), new Vector3(w, 1.1f, 0.12f));
        });

        static void WallLamp(Vector3 at, float yaw)
        {
            var p = Pivot("WallLamp", dressing, at);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Shape(MeshKit.Lathe("WallLampPlate", V(0.09f, 0), V(0.08f, 0.02f), V(0, 0.03f)), "Plate", p, Vector3.zero, mBrass, new Vector3(-90f, 0f, 0f));
            Shape(MeshKit.Tube("WallLampArm", 0.014f, new Vector3(0f, 0f, -0.02f), new Vector3(0f, -0.07f, -0.1f), new Vector3(0f, 0.04f, -0.16f)), "Arm", p, Vector3.zero, mBrass);
            lamps.Add(Shape(MeshKit.SmoothLathe("WallLampGlobe", V(0.03f, 0), V(0.085f, 0.05f), V(0.09f, 0.12f), V(0.05f, 0.19f), V(0, 0.2f)), "Globe", p, new Vector3(0f, 0.04f, -0.16f), mLampWarm).GetComponent<Renderer>());
        }

        /// <summary>Two brass posts with a velvet rope between them, `w` metres apart along x.</summary>
        static void RopeBarrier(Vector3 at, float yaw, float w) => Prop("Rope barrier", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Shape(MeshKit.SmoothLathe("RopePost", V(0.16f, 0), V(0.15f, 0.03f), V(0.03f, 0.06f), V(0.026f, 0.86f), V(0.05f, 0.9f), V(0, 0.95f)), "Post", p, new Vector3(k * w / 2f, 0f, 0f), mBrass);
                Solid("PostSolid", p, new Vector3(k * w / 2f, 0.45f, 0f), new Vector3(0.2f, 0.9f, 0.2f));
            }
            Shape(MeshKit.Tube($"Rope{w:0.0}", 0.028f, new Vector3(-w / 2f, 0.8f, 0f), new Vector3(-w / 4f, 0.6f, 0f), new Vector3(0f, 0.52f, 0f), new Vector3(w / 4f, 0.6f, 0f), new Vector3(w / 2f, 0.8f, 0f)), "Rope", p, Vector3.zero, mVelvet);
        });

        static void Column(Vector3 at, float h) => Prop("Column", at, 0f, p =>
        {
            Shape(MeshKit.SmoothLathe("ColumnFoot", V(0.42f, 0), V(0.42f, 0.14f), V(0.33f, 0.2f), V(0.33f, 0.26f), V(0.27f, 0.32f)), "Foot", p, Vector3.zero, mMarble);
            Shape(MeshKit.Lathe($"Column{h:0.0}", V(0.27f, 0.3f), V(0.25f, h - 0.5f)), "Shaft", p, Vector3.zero, mPlumPaint);
            for (int i = 0; i < 12; i++) Rod("Flute", p, Quaternion.Euler(0f, i * 30f, 0f) * new Vector3(0f, 0.34f, 0.268f), Quaternion.Euler(0f, i * 30f, 0f) * new Vector3(0f, h - 0.52f, 0.248f), 0.014f, mBrass);
            Shape(MeshKit.SmoothLathe("ColumnTop", V(0.25f, 0), V(0.32f, 0.12f), V(0.3f, 0.2f), V(0.46f, 0.42f), V(0.46f, 0.5f)), "Top", p, new Vector3(0f, h - 0.5f, 0f), mBrass);
            Solid("ColumnSolid", p, new Vector3(0f, h / 2f, 0f), new Vector3(0.52f, h, 0.52f));
        });

        // ---------------- The ballroom ----------------

        static void RoundTable(Vector3 at, float yaw, int seed) => Loose(Prop("Dinner table", at, yaw, p =>
        {
            Shape(MeshKit.SmoothLathe("TableCloth", V(0, 0.715f), V(0.71f, 0.715f), V(0.735f, 0.66f), V(0.8f, 0.4f), V(0.842f, 0.185f), V(0.86f, 0.18f), V(0.82f, 0.4f), V(0.77f, 0.66f), V(0.76f, 0.735f), V(0.72f, 0.75f), V(0, 0.75f)), "Cloth", p, Vector3.zero, seed % 2 == 0 ? mSheet : mVelvet);
            Shape(MeshKit.Torus(0.862f, 0.014f), "Hem", p, new Vector3(0f, 0.185f, 0f), mBrass);
            Shape(MeshKit.Lathe("TableFoot", V(0, 0), V(0.34f, 0), V(0.32f, 0.04f), V(0.06f, 0.08f), V(0.05f, 0.5f)), "Foot", p, Vector3.zero, mBrass);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, i * 90f + 45f, 0f);
                Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", p, q * new Vector3(0f, 0.752f, 0.5f), mPaper);
                Rod("Fork", p, q * new Vector3(-0.17f, 0.757f, 0.42f), q * new Vector3(-0.17f, 0.757f, 0.58f), 0.006f, mSteel);
                Shape(MeshKit.SmoothLathe("WineGlass", V(0.035f, 0.002f), V(0.006f, 0.02f), V(0.006f, 0.09f), V(0.04f, 0.13f), V(0.034f, 0.2f), V(0.03f, 0.2f), V(0.034f, 0.14f), V(0, 0.1f)), "Glass", p, q * new Vector3(0.18f, 0.752f, 0.44f), mChrome);
                if ((i + seed) % 3 == 0) Shape(MeshKit.Torus(0.05f, 0.024f), "Donut", p, q * new Vector3(0f, 0.785f, 0.5f), mPlunger);
            }
            Shape(MeshKit.SmoothLathe("Vase", V(0.06f, 0.004f), V(0.085f, 0.07f), V(0.03f, 0.18f), V(0.045f, 0.24f), V(0.035f, 0.24f), V(0, 0.1f)), "Vase", p, new Vector3(0f, 0.75f, 0f), mTeal);
            for (int i = 0; i < 5; i++)
            {
                var tip = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0f, 1.2f + i % 2 * 0.07f, 0.13f);
                Rod("Stem", p, new Vector3(0f, 0.95f, 0f), tip, 0.006f, mLeaf);
                Part(PrimitiveType.Sphere, "Flower", p, tip, new Vector3(0.08f, 0.05f, 0.08f), i % 2 == 0 ? mPink : mYellow);
            }
            Solid("DinnerSolid", p, new Vector3(0f, 0.38f, 0f), new Vector3(1.3f, 0.76f, 1.3f));
        }));

        static void GiltChair(Vector3 at, float yaw, Material seat) => Loose(Prop("Gilt chair", at, yaw, p =>
        {
            Box("Seat", p, new Vector3(0f, 0.46f, 0f), new Vector3(0.44f, 0.08f, 0.44f), seat, 0.035f);
            foreach (int k in Both)
            {
                Rod("FrontLeg", p, new Vector3(k * 0.18f, 0f, -0.18f), new Vector3(k * 0.19f, 0.43f, -0.19f), 0.018f, mBrass);
                Shape(MeshKit.Tube("BackLeg" + k, 0.018f, new Vector3(k * 0.18f, 0f, 0.22f), new Vector3(k * 0.19f, 0.45f, 0.19f), new Vector3(k * 0.19f, 0.98f, 0.26f)), "BackLeg", p, Vector3.zero, mBrass);
            }
            Box("Back", p, new Vector3(0f, 0.78f, 0.235f), new Vector3(0.32f, 0.3f, 0.04f), seat, 0.018f, new Vector3(8f, 0f, 0f));
            Rod("TopRail", p, new Vector3(-0.2f, 0.98f, 0.26f), new Vector3(0.2f, 0.98f, 0.26f), 0.024f, mBrass);
            Solid("ChairSolid", p, new Vector3(0f, 0.48f, 0.03f), new Vector3(0.42f, 0.96f, 0.46f));
        }));

        /// <summary>A grand piano, keys towards -Z.</summary>
        static void Piano(Vector3 at, float yaw) => Prop("Grand piano", at, yaw, p =>
        {
            Box("Case", p, new Vector3(0f, 0.86f, 0.1f), new Vector3(1.5f, 0.3f, 0.7f), mPiano, 0.04f);
            Shape(MeshKit.Slice("PianoCurve", 0f, 180f, V(0, -0.15f), V(0.75f, -0.15f), V(0.75f, 0.15f), V(0, 0.15f)), "Curve", p, new Vector3(0f, 0.86f, 0.44f), mPiano).transform.localScale = new Vector3(1f, 1f, 1.55f);
            Box("KeyBed", p, new Vector3(0f, 0.75f, -0.4f), new Vector3(1.5f, 0.1f, 0.34f), mPiano, 0.02f);
            for (int i = 0; i < 26; i++) Box("Key", p, new Vector3(-0.65f + i * 0.052f, 0.815f, -0.42f), new Vector3(0.048f, 0.03f, 0.24f), mPaper, 0.005f);
            for (int i = 0; i < 25; i++) if (i % 7 != 2 && i % 7 != 6) Box("BlackKey", p, new Vector3(-0.624f + i * 0.052f, 0.84f, -0.37f), new Vector3(0.028f, 0.03f, 0.14f), mPupil, 0.005f);
            foreach (int k in Both)
            {
                Box("Cheek", p, new Vector3(k * 0.72f, 0.86f, -0.4f), new Vector3(0.08f, 0.16f, 0.34f), mPiano, 0.03f);
                Box("Score", p, new Vector3(k * 0.12f, 1.19f, -0.182f), new Vector3(0.22f, 0.28f, 0.004f), mPaper, 0.001f, new Vector3(18f, 0f, 0f));
                foreach (int j in Both) Rod("BenchLeg", p, new Vector3(k * 0.38f, 0f, -1f + j * 0.13f), new Vector3(k * 0.38f, 0.42f, -1f + j * 0.13f), 0.022f, mPiano);
            }
            Box("MusicStand", p, new Vector3(0f, 1.18f, -0.16f), new Vector3(0.7f, 0.32f, 0.02f), mPiano, 0.008f, new Vector3(18f, 0f, 0f));
            var lid = Pivot("Lid", p, new Vector3(-0.75f, 1.03f, 0.7f));
            lid.localRotation = Quaternion.Euler(0f, 0f, 34f);
            Box("LidBoard", lid, new Vector3(0.75f, 0f, 0f), new Vector3(1.5f, 0.03f, 1.6f), mPiano, 0.012f);
            Rod("LidStick", p, new Vector3(0.62f, 1f, 0.5f), new Vector3(0.45f, 1.82f, 0.5f), 0.012f, mBrass);
            foreach (var l in new[] { new Vector3(-0.6f, 0f, -0.1f), new Vector3(0.6f, 0f, -0.1f), new Vector3(0f, 0f, 1.3f) })
            {
                Shape(MeshKit.SmoothLathe("PianoLeg", V(0.03f, 0.05f), V(0.04f, 0.2f), V(0.07f, 0.55f), V(0.09f, 0.72f)), "Leg", p, l, mPiano);
                Part(PrimitiveType.Sphere, "Castor", p, l + Vector3.up * 0.035f, Vector3.one * 0.07f, mBrass);
            }
            for (int i = 0; i < 3; i++) Rod("Pedal", p, new Vector3(-0.08f + i * 0.08f, 0.1f, -0.1f), new Vector3(-0.08f + i * 0.08f, 0.05f, -0.24f), 0.012f, mBrass);
            Box("Lyre", p, new Vector3(0f, 0.38f, -0.05f), new Vector3(0.24f, 0.62f, 0.05f), mPiano, 0.02f);
            Box("Bench", p, new Vector3(0f, 0.46f, -1f), new Vector3(0.9f, 0.1f, 0.36f), mVelvet, 0.04f);
            Solid("PianoSolid", p, new Vector3(0f, 0.6f, 0.5f), new Vector3(1.5f, 1.2f, 2f));
            Solid("BenchSolid", p, new Vector3(0f, 0.25f, -1f), new Vector3(0.9f, 0.5f, 0.36f));
        });

        /// <summary>The stage, with velvet curtains behind it. The front is at -Z.</summary>
        static void Stage(Vector3 at, float yaw, float w, float d, float h) => Prop("Stage", at, yaw, p =>
        {
            Box("Deck", p, new Vector3(0f, 0.26f, -d / 2f), new Vector3(w, 0.5f, d), mWood, 0.03f, solid: true);
            Box("Front", p, new Vector3(0f, 0.25f, -d - 0.01f), new Vector3(w, 0.42f, 0.05f), mPlumPaint, 0.015f);
            for (int i = 0; i < 9; i++) Shape(MeshKit.SmoothLathe("Shell", V(0.14f, 0), V(0.12f, 0.05f), V(0.05f, 0.1f), V(0, 0.11f)), "Footlight", p, new Vector3((i - 4) * w / 9.5f, 0.51f, -d + 0.16f), mBrass);
            foreach (int k in Both)
            {
                Box("Step", p, new Vector3(k * (w / 2f - 0.6f), 0.13f, -d - 0.26f), new Vector3(0.9f, 0.26f, 0.46f), mWood, 0.03f, solid: true);
                for (int i = 0; i < 5; i++) Shape(MeshKit.SmoothLathe($"Drape{h:0.0}", V(0.17f, 0), V(0.15f, h * 0.35f), V(0.1f, h * 0.55f), V(0.16f, h * 0.8f), V(0.15f, h)), "Drape", p, new Vector3(k * (w / 2f - 0.15f - i * 0.24f), 0.5f, -0.24f), i % 2 == 0 ? mVelvet : mPlumPaint);
                Shape(MeshKit.Torus(0.16f, 0.03f), "Tie", p, new Vector3(k * (w / 2f - 0.62f), 0.5f + h * 0.55f, -0.3f), mBrass);
            }
            for (int i = 0; i < 9; i++) Part(PrimitiveType.Sphere, "Swag", p, new Vector3((i - 4) * w / 9f, 0.5f + h, -0.26f), new Vector3(w / 8.2f, 0.7f, 0.3f), i % 2 == 0 ? mVelvet : mPlumPaint);
            Box("Pelmet", p, new Vector3(0f, 0.5f + h + 0.3f, -0.2f), new Vector3(w + 0.2f, 0.16f, 0.4f), mBrass, 0.05f);
        });

        static void Microphone(Vector3 at) => Loose(Prop("Microphone", at, 0f, p =>
        {
            Shape(MeshKit.Lathe("MicFoot", V(0.17f, 0), V(0.16f, 0.025f), V(0.02f, 0.04f), V(0.014f, 1.4f), V(0, 1.4f)), "Stand", p, Vector3.zero, mSteel);
            Shape(MeshKit.Capsule(0.05f, 0.17f), "Head", p, new Vector3(0f, 1.47f, -0.03f), mChrome, new Vector3(-55f, 0f, 0f));
            Shape(MeshKit.Torus(0.052f, 0.008f), "Band", p, new Vector3(0f, 1.47f, -0.03f), mChar, new Vector3(-55f, 0f, 0f));
        }));

        /// <summary>Hundreds of little mirrors. Hangs from the ceiling, which is `drop` above its middle.</summary>
        static DirtMaskSurface GlitterBall(Vector3 at, float r, float drop) => Prop("Glitter ball", at, 0f, p =>
        {
            Part(PrimitiveType.Sphere, "Core", p, Vector3.zero, Vector3.one * (r * 1.96f), mChar);
            const int rows = 13;
            for (int j = 1; j < rows; j++)
            {
                float a = j * Mathf.PI / rows, y = Mathf.Cos(a), s = Mathf.Sin(a);
                int n = Mathf.Max(6, Mathf.RoundToInt(26 * s));
                for (int i = 0; i < n; i++)
                {
                    float b = (i + j % 2 * 0.5f) * Mathf.PI * 2f / n;
                    var d = new Vector3(s * Mathf.Cos(b), y, s * Mathf.Sin(b));
                    Box("Mirror", p, d * r, new Vector3(r * 0.215f, r * 0.215f, 0.02f), (i * 7 + j * 3) % 11 == 0 ? mPink : mChrome, 0.004f, Quaternion.LookRotation(d).eulerAngles);
                }
            }
            Rod("Rope", p, new Vector3(0f, r, 0f), new Vector3(0f, drop, 0f), 0.02f, mBrass);
            Shape(MeshKit.Lathe("BallCap", V(0.14f, 0), V(0.12f, 0.06f), V(0.03f, 0.1f)), "Cap", p, new Vector3(0f, r - 0.03f, 0f), mBrass);
        });

        // ---------------- The pool ----------------

        static Mesh Bubble => MeshKit.SmoothLathe("PoolBubble", V(0, -0.1f), V(0.07f, -0.07f), V(0.1f, 0f), V(0.07f, 0.07f), V(0, 0.1f));

        /// <summary>A pool that is a ball: the water floats over a ring of machines, with a few ducks in it.</summary>
        static void FloatingPool(Vector3 at, float r, float high)
        {
            Prop("Pool basin", at, 0f, p =>
            {
                Shape(MeshKit.Lathe("PoolRim", V(4f, 0), V(4.02f, 0.3f), V(3.96f, 0.36f), V(3.66f, 0.36f), V(3.6f, 0.3f), V(3.6f, 0.03f), V(0, 0.03f)), "Rim", p, Vector3.zero, mMarble);
                Shape(MeshKit.Torus(4.01f, 0.035f), "Trim", p, new Vector3(0f, 0.17f, 0f), mTeal);
                Shape(MeshKit.Lathe("PoolDrain", V(0.4f, 0.03f), V(0.4f, 0.05f), V(0, 0.05f)), "Drain", p, Vector3.zero, mSteel);
                for (int i = 0; i < 6; i++) Box("Slot", p, new Vector3((i - 2.5f) * 0.11f, 0.055f, 0f), new Vector3(0.04f, 0.012f, 0.5f), mPupil, 0.004f);
                for (int i = 0; i < 8; i++)
                {
                    var arm = Pivot("Emitter", p, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0f, 3f));
                    arm.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                    Box("Foot", arm, new Vector3(0f, 0.16f, 0f), new Vector3(0.5f, 0.3f, 0.6f), mYellow, 0.06f);
                    Shape(MeshKit.SmoothLathe("EmitterHorn", V(0.1f, 0), V(0.12f, 0.08f), V(0.2f, 0.26f), V(0.26f, 0.3f), V(0.2f, 0.28f), V(0, 0.1f)), "Horn", arm, new Vector3(0f, 0.3f, -0.02f), mSteel, new Vector3(-32f, 0f, 0f));
                    for (int k = 0; k < 3; k++) Shape(MeshKit.Torus(0.13f + k * 0.02f, 0.014f), "Coil", arm, new Vector3(0f, 0.36f + k * 0.045f, -0.05f - k * 0.03f), mBrass, new Vector3(-32f, 0f, 0f));
                }
                for (int i = 0; i < 16; i++) Solid("RimSolid", p, Quaternion.Euler(0f, i * 22.5f, 0f) * new Vector3(0f, 0.18f, 3.82f), new Vector3(1.6f, 0.36f, 0.4f)).transform.localRotation = Quaternion.Euler(0f, i * 22.5f, 0f);
            });
            var fx = Pivot("Floating water", dressing, at);
            for (int i = 0; i < 8; i++)
                Neon(MeshKit.Torus(0.2f, 0.024f), fx, Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0.55f, 2.83f), mNeonBlue, (Quaternion.Euler(0f, i * 45f, 0f) * Quaternion.Euler(-32f, 0f, 0f)).eulerAngles);
            var ball = Pivot("Water ball", fx, Vector3.up * high);
            Water(MeshKit.SmoothLathe("WaterBall", V(0, -r), V(r * 0.5f, -r * 0.88f), V(r * 0.87f, -r * 0.52f), V(r * 1.02f, 0f), V(r * 0.88f, r * 0.5f), V(r * 0.5f, r * 0.85f), V(0, r * 0.95f)), ball, Vector3.zero);
            var rnd = new System.Random(8);
            float R() => (float)rnd.NextDouble();
            for (int i = 0; i < 34; i++)
                Water(Bubble, ball, new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f).normalized * (r * (0.25f + 0.6f * R()))).transform.localScale = Vector3.one * (0.5f + R());
            foreach (var d in new[] { new Vector3(0.5f, r * 0.9f, 0.2f), new Vector3(-0.9f, r * 0.74f, -0.8f), new Vector3(1.2f, -r * 0.2f, 0.9f), new Vector3(-0.4f, -r * 0.55f, 0.7f), new Vector3(-1.4f, 0.3f, 0.6f) })
            {
                var duck = Pivot("Swimmer", ball, d);
                duck.localRotation = Quaternion.Euler(d.x * 40f, d.z * 90f, d.y > 0f ? 0f : 150f);
                Duck(duck, Vector3.zero, 0.42f, 0f);
            }
            Drift(ball, new Vector3(3f, 9f, 2f), 0.12f, false);
            for (int i = 0; i < 5; i++) // blobs that got away
            {
                var blob = Pivot("Blob", fx, Quaternion.Euler(0f, i * 71f, 0f) * new Vector3(0f, high + (i % 3 - 1) * 1.3f, r + 0.6f + i % 2 * 0.4f));
                Water(Bubble, blob, Vector3.zero).transform.localScale = Vector3.one * (1.6f + i % 3);
                Drift(blob, new Vector3(0f, 20f, 0f), 0.1f + 0.05f * i, false).pace = 0.6f + i * 0.13f;
            }
        }

        /// <summary>A diving tower, 4.3 m up to the board, ladder at the back (z = 0), board towards -Z.</summary>
        static void DivingTower(Vector3 at, float yaw) => Prop("Diving tower", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                foreach (float z in new[] { -0.15f, -1.15f })
                {
                    Rod("Leg", p, new Vector3(k * 0.62f, 0f, z), new Vector3(k * 0.5f, 4.2f, z), 0.06f, mShell);
                    Shape(MeshKit.Lathe("TowerFoot", V(0.17f, 0), V(0.15f, 0.05f), V(0.07f, 0.08f)), "Foot", p, new Vector3(k * 0.62f, 0f, z), mSteel);
                }
                for (int i = 0; i < 3; i++) Rod("Brace", p, new Vector3(k * 0.6f, 0.3f + i * 1.3f, -0.15f), new Vector3(k * 0.56f, 1.5f + i * 1.3f, -1.15f), 0.025f, mTeal);
                Rod("LadderSide", p, new Vector3(k * 0.22f, 0f, -0.08f), new Vector3(k * 0.22f, 5.2f, -0.08f), 0.025f, mSteel);
                Rod("Rail", p, new Vector3(k * 0.6f, 5.2f, -0.1f), new Vector3(k * 0.6f, 5.2f, -1.25f), 0.028f, mYellow);
                foreach (float z in new[] { -0.1f, -1.25f }) Rod("RailPost", p, new Vector3(k * 0.6f, 4.28f, z), new Vector3(k * 0.6f, 5.2f, z), 0.025f, mYellow);
            }
            for (int i = 0; i < 14; i++) Rod("Rung", p, new Vector3(-0.22f, 0.3f + i * 0.3f, -0.08f), new Vector3(0.22f, 0.3f + i * 0.3f, -0.08f), 0.018f, mSteel);
            Box("Deck", p, new Vector3(0f, 4.24f, -0.65f), new Vector3(1.3f, 0.12f, 1.3f), mTeal, 0.03f, solid: true);
            Box("Board", p, new Vector3(0f, 4.33f, -2f), new Vector3(0.6f, 0.07f, 2.7f), mShell, 0.025f, solid: true);
            for (int i = 0; i < 6; i++) Box("Grip", p, new Vector3(0f, 4.37f, -1.1f - i * 0.38f), new Vector3(0.52f, 0.01f, 0.2f), mOrange, 0.004f);
            Solid("TowerSolid", p, new Vector3(0f, 1.2f, -0.65f), new Vector3(1.3f, 2.4f, 1.1f));

            // The board for beginners, which is also how you get to the top with a small jetpack
            Box("LowDeck", p, new Vector3(1.32f, 2.04f, -0.65f), new Vector3(1.3f, 0.12f, 1.3f), mOrange, 0.03f, solid: true);
            Box("LowBoard", p, new Vector3(1.32f, 2.13f, -1.8f), new Vector3(0.56f, 0.07f, 1.7f), mShell, 0.025f, solid: true);
            foreach (float z in new[] { -0.15f, -1.15f })
            {
                Rod("LowLeg", p, new Vector3(1.86f, 0f, z), new Vector3(1.8f, 2f, z), 0.05f, mShell);
                Shape(MeshKit.Lathe("TowerFoot", V(0.17f, 0), V(0.15f, 0.05f), V(0.07f, 0.08f)), "Foot", p, new Vector3(1.86f, 0f, z), mSteel);
            }
            Rod("LowBrace", p, new Vector3(1.86f, 0.3f, -0.15f), new Vector3(1.81f, 1.8f, -1.15f), 0.025f, mTeal);
            foreach (int k in Both) Rod("LowSide", p, new Vector3(1.32f + k * 0.2f, 0f, -1.42f), new Vector3(1.32f + k * 0.2f, 2.05f, -1.32f), 0.022f, mSteel);
            for (int i = 0; i < 6; i++) Rod("LowRung", p, new Vector3(1.12f, 0.3f + i * 0.3f, -1.405f + i * 0.015f), new Vector3(1.52f, 0.3f + i * 0.3f, -1.405f + i * 0.015f), 0.016f, mSteel);
        });

        /// <summary>The head end is at +Z.</summary>
        static void Lounger(Vector3 at, float yaw, Material cloth) => Loose(Prop("Sun lounger", at, yaw, p =>
        {
            Box("Seat", p, new Vector3(0f, 0.32f, -0.25f), new Vector3(0.62f, 0.07f, 1.3f), cloth, 0.03f);
            Box("Back", p, new Vector3(0f, 0.55f, 0.62f), new Vector3(0.62f, 0.07f, 0.72f), cloth, 0.03f, new Vector3(-42f, 0f, 0f));
            for (int i = 0; i < 4; i++) Box("Stripe", p, new Vector3(0f, 0.357f, -0.75f + i * 0.32f), new Vector3(0.6f, 0.008f, 0.12f), mShell, 0.003f);
            foreach (int k in Both)
            {
                Rod("Side", p, new Vector3(k * 0.33f, 0.3f, -0.9f), new Vector3(k * 0.33f, 0.3f, 0.4f), 0.024f, mBrass);
                Rod("SideUp", p, new Vector3(k * 0.33f, 0.3f, 0.36f), new Vector3(k * 0.33f, 0.8f, 0.9f), 0.024f, mBrass);
                foreach (float z in new[] { -0.75f, 0.3f }) Rod("Leg", p, new Vector3(k * 0.33f, 0f, z), new Vector3(k * 0.33f, 0.3f, z), 0.022f, mBrass);
            }
            Box("Towel", p, new Vector3(0.05f, 0.375f, -0.55f), new Vector3(0.44f, 0.04f, 0.34f), mAqua, 0.018f, new Vector3(0f, 12f, 0f));
            Solid("LoungerSolid", p, new Vector3(0f, 0.25f, -0.05f), new Vector3(0.66f, 0.5f, 1.7f));
        }));

        static void Parasol(Vector3 at, Material m) => Loose(Prop("Parasol", at, 0f, p =>
        {
            Shape(MeshKit.Lathe("ParasolFoot", V(0.26f, 0), V(0.25f, 0.06f), V(0.04f, 0.1f)), "Foot", p, Vector3.zero, mChar);
            Rod("Pole", p, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 2.3f, 0f), 0.025f, mShell);
            for (int i = 0; i < 8; i++)
            {
                Shape(MeshKit.Slice("ParasolPanel" + i, i * 45f, i * 45f + 45f, V(1.05f, 1.86f), V(1.02f, 1.9f), V(0.6f, 2.16f), V(0, 2.3f)), "Panel", p, Vector3.zero, i % 2 == 0 ? m : mShell);
                Shape(MeshKit.Slice("ParasolUnder" + i, i * 45f, i * 45f + 45f, V(0, 2.28f), V(0.6f, 2.14f), V(1.02f, 1.88f), V(1.05f, 1.86f)), "Under", p, Vector3.zero, i % 2 == 0 ? m : mShell);
            }
            Part(PrimitiveType.Sphere, "Tip", p, new Vector3(0f, 2.33f, 0f), Vector3.one * 0.08f, mBrass);
            Solid("PoleSolid", p, new Vector3(0f, 1.1f, 0f), new Vector3(0.16f, 2.2f, 0.16f));
        }));

        static void RubberRing(Vector3 at, float yaw, Material m) => Loose(Prop("Rubber ring", at, yaw, p =>
        {
            Shape(MeshKit.Torus(0.36f, 0.13f), "Ring", p, new Vector3(0f, 0.13f, 0f), m);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.128f, 0.012f), "Band", p, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0.13f, 0.36f), mShell, new Vector3(0f, i * 90f, 90f));
            Duck(p, new Vector3(0f, 0.2f, -0.36f), 0.36f, 0f);
        }));

        static void BeachBall(Vector3 at) => Loose(Prop("Beach ball", at, 20f, p =>
        {
            Material[] m = { mRedPaint, mShell, mYellow, mShell, mTeal, mShell };
            for (int i = 0; i < 6; i++) Shape(MeshKit.Slice("BallSlice" + i, i * 60f, i * 60f + 60f, V(0, -0.3f), V(0.15f, -0.26f), V(0.26f, -0.15f), V(0.3f, 0f), V(0.26f, 0.15f), V(0.15f, 0.26f), V(0, 0.3f)), "Slice", p, new Vector3(0f, 0.3f, 0f), m[i], new Vector3(24f, 0f, 14f));
        }));

        static void LifeguardChair(Vector3 at, float yaw) => Prop("Lifeguard's chair", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Rod("FrontLeg", p, new Vector3(k * 0.45f, 0f, -0.55f), new Vector3(k * 0.3f, 1.7f, -0.35f), 0.04f, mShell);
                Rod("BackLeg", p, new Vector3(k * 0.45f, 0f, 0.35f), new Vector3(k * 0.3f, 2.6f, 0.1f), 0.04f, mShell);
                Rod("Arm", p, new Vector3(k * 0.32f, 2.0f, -0.4f), new Vector3(k * 0.32f, 2.0f, 0.15f), 0.03f, mRedPaint);
            }
            for (int i = 0; i < 5; i++) Rod("Rung", p, new Vector3(-0.42f + i * 0.02f, 0.28f + i * 0.3f, -0.52f + i * 0.035f), new Vector3(0.42f - i * 0.02f, 0.28f + i * 0.3f, -0.52f + i * 0.035f), 0.022f, mSteel);
            Box("Seat", p, new Vector3(0f, 1.7f, -0.12f), new Vector3(0.7f, 0.07f, 0.56f), mRedPaint, 0.02f);
            Box("Back", p, new Vector3(0f, 2.2f, 0.14f), new Vector3(0.66f, 0.6f, 0.05f), mRedPaint, 0.02f, new Vector3(6f, 0f, 0f));
            Shape(MeshKit.Torus(0.24f, 0.07f), "Ring", p, new Vector3(0.44f, 1.1f, -0.1f), mOrange, new Vector3(0f, 0f, 84f));
            Solid("ChairSolid", p, new Vector3(0f, 1.1f, -0.1f), new Vector3(0.9f, 2.2f, 0.9f));
        });
    }
}
