using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Furniture and machines used on more than one station. Everything is modelled facing -Z with its
    /// back on z = 0, so against a wall it takes that wall's yaw (see StationKit.cs). Every one of these
    /// is cleanable all over.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static readonly int[] Both = { -1, 1 };

        // ---------------- Things on walls ----------------

        static void Framed(string display, Vector3 at, float yaw, string pic, float w, float h, Material frame = null) => Prop(display, at, yaw, p =>
        {
            Box("Frame", p, new Vector3(0f, 0f, -0.012f), new Vector3(w + 0.08f, h + 0.08f, 0.04f), frame != null ? frame : mChar, 0.01f);
            Card("Print", p, new Vector3(0f, 0f, -0.035f), V(w, h), Picture(pic, 0.4f), Vector3.zero);
            foreach (int a in Both) foreach (int b in Both) Bolt(p, new Vector3(a * w * 0.5f, b * h * 0.5f, -0.032f), Vector3.back, 0.012f);
        });

        /// <summary>The start-up order for the generator. Too dirty to read until someone cleans it.</summary>
        static void OrderChart(Vector3 at, float yaw)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Prop("Chart frame", at, yaw, p =>
            {
                foreach (int k in Both)
                {
                    Box("Side", p, new Vector3(k * 0.94f, 0f, -0.02f), new Vector3(0.09f, 1.36f, 0.07f), mOrange, 0.02f);
                    Box("Top", p, new Vector3(0f, k * 0.64f, -0.02f), new Vector3(1.9f, 0.09f, 0.07f), mOrange, 0.02f);
                    Bolt(p, new Vector3(k * 0.94f, 0.64f, -0.055f), Vector3.back, 0.02f);
                    Bolt(p, new Vector3(k * 0.94f, -0.64f, -0.055f), Vector3.back, 0.02f);
                }
            });
            var s = Flat("Generator start-up chart", stRoot, at + rot * new Vector3(0f, 0f, -0.03f), rot, 1.8f, 1.2f,
                Dirty("power_order_0", C(44, 38, 32), C(92, 66, 44), 0.5f, 0.5f, 0f, 0.99f, flat: true), new Vector4(0f, 0f, 1f, 1f), new Vector2(200f, 30f));
            s.finishAt = 0.95f;
            st.orderChart = s;
            st.chartWipe = Use(stRoot, at + rot * new Vector3(0f, 0f, -0.05f), Interactable.Kind.Chart, 0, 2.8f);
        }

        static void Extinguisher(Vector3 at, float yaw) => Prop("Fire extinguisher", at, yaw, q =>
        {
            var p = Pivot("Turn", q, new Vector3(0f, 0f, -0.12f));
            p.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Box("Plate", q, new Vector3(0f, 0.3f, -0.01f), new Vector3(0.24f, 0.7f, 0.02f), mYellow, 0.008f);
            Shape(MeshKit.SmoothLathe("Extinguisher", V(0, 0), V(0.075f, 0.004f), V(0.082f, 0.04f), V(0.082f, 0.4f), V(0.06f, 0.47f), V(0.022f, 0.5f), V(0.022f, 0.54f)), "Extinguisher", p, Vector3.zero, mRedPaint);
            Box("ExtHead", p, new Vector3(0f, 0.56f, 0.01f), new Vector3(0.05f, 0.05f, 0.09f), mChar, 0.012f);
            Box("ExtLever", p, new Vector3(0f, 0.6f, 0.035f), new Vector3(0.028f, 0.016f, 0.14f), mSteel, 0.006f, new Vector3(-14f, 0f, 0f));
            Shape(MeshKit.Tube("ExtHose", 0.012f, new Vector3(0.02f, 0.56f, 0.03f), new Vector3(0.12f, 0.5f, 0.05f), new Vector3(0.12f, 0.28f, 0.05f), new Vector3(0.09f, 0.14f, 0.05f)), "ExtHose", p, Vector3.zero, mRubber);
            foreach (float y in new[] { 0.12f, 0.36f }) Shape(MeshKit.Torus(0.084f, 0.008f), "ExtBand", p, Vector3.up * y, mSteel);
        });

        static void Clipboard(Vector3 at, float yaw, string pic = "todo") => Prop("Clipboard", at, yaw, p =>
        {
            Box("Board", p, new Vector3(0f, 0f, -0.012f), new Vector3(0.36f, 0.5f, 0.02f), mWood, 0.01f);
            Card("Paper", p, new Vector3(0f, -0.02f, -0.024f), V(0.31f, 0.434f), Picture(pic, 0.1f), Vector3.zero);
            Box("Clip", p, new Vector3(0f, 0.23f, -0.03f), new Vector3(0.14f, 0.05f, 0.03f), mSteel, 0.01f);
        });

        /// <summary>Two pipes and brackets running along a wall just under the ceiling (local x).</summary>
        static void WallPipes(Vector3 at, float yaw, float length, Material a, Material b) => Prop("Pipes", at, yaw, p =>
        {
            float h = length / 2f;
            Rod("Pipe", p, new Vector3(-h, 0f, -0.16f), new Vector3(h, 0f, -0.16f), 0.09f, a);
            Rod("Pipe", p, new Vector3(-h, -0.22f, -0.11f), new Vector3(h, -0.22f, -0.11f), 0.05f, b);
            int n = Mathf.Max(2, Mathf.RoundToInt(length / 1.8f));
            var flange = MeshKit.Lathe("FlangeS", V(0.09f, -0.04f), V(0.13f, -0.04f), V(0.13f, 0.04f), V(0.09f, 0.04f));
            for (int i = 0; i < n; i++)
            {
                float x = -h + (i + 0.5f) * length / n;
                Box("Bracket", p, new Vector3(x + 0.3f, -0.08f, -0.05f), new Vector3(0.08f, 0.46f, 0.1f), mChar, 0.02f);
                Shape(flange, "Flange", p, new Vector3(x - 0.2f, 0f, -0.16f), mSteel, new Vector3(0f, 0f, 90f));
            }
            Handwheel(p, new Vector3(0.1f, -0.22f, -0.24f), 0.1f, Vector3.back, mRedPaint);
        });

        // ---------------- Furniture ----------------

        static void Tray(Transform p, Vector3 at, float yaw, int what)
        {
            var t = Pivot("Tray", p, at);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box("Base", t, new Vector3(0f, 0.012f, 0f), new Vector3(0.46f, 0.02f, 0.34f), mTeal, 0.01f);
            Shape(MeshKit.Lathe("Plate", V(0.07f, 0), V(0.12f, 0.018f), V(0.115f, 0.02f), V(0.06f, 0.006f), V(0, 0.006f)), "Plate", t, new Vector3(-0.07f, 0.022f, 0f), mPaper);
            if (what == 0) Part(PrimitiveType.Sphere, "Mash", t, new Vector3(-0.07f, 0.035f, 0f), new Vector3(0.12f, 0.06f, 0.1f), mNoodle);
            else if (what == 1) Shape(MeshKit.SmoothLathe("Burger", V(0, 0), V(0.05f, 0.002f), V(0.055f, 0.02f), V(0.05f, 0.03f), V(0.055f, 0.045f), V(0.035f, 0.07f), V(0, 0.078f)), "Burger", t, new Vector3(-0.07f, 0.03f, 0f), mWood);
            else Part(PrimitiveType.Sphere, "Peas", t, new Vector3(-0.07f, 0.03f, 0f), new Vector3(0.13f, 0.035f, 0.12f), mLeaf);
            Mug(t, new Vector3(0.14f, 0.022f, 0.07f), what == 1 ? mYellow : mOrange, 60f * what);
            Rod("Fork", t, new Vector3(0.1f, 0.028f, -0.1f), new Vector3(0.2f, 0.028f, 0f), 0.005f, mSteel);
        }

        static void CanteenTable(Vector3 at, float yaw, int seed) => Prop("Canteen table", at, yaw, p =>
        {
            Box("Top", p, new Vector3(0f, 0.75f, 0f), new Vector3(1.9f, 0.06f, 0.84f), mShell, 0.025f, solid: true);
            Box("Edge", p, new Vector3(0f, 0.74f, 0f), new Vector3(1.93f, 0.035f, 0.87f), mSteel, 0.015f);
            foreach (int k in Both)
            {
                Box("Leg", p, new Vector3(k * 0.62f, 0.37f, 0f), new Vector3(0.08f, 0.74f, 0.4f), mChar, 0.03f);
                Box("Foot", p, new Vector3(k * 0.62f, 0.03f, 0f), new Vector3(0.14f, 0.06f, 1.5f), mChar, 0.025f);
                Box("Seat", p, new Vector3(0f, 0.46f, k * 0.78f), new Vector3(1.8f, 0.07f, 0.34f), mOrange, 0.03f, solid: true);
                foreach (int j in Both) Box("SeatLeg", p, new Vector3(j * 0.62f, 0.23f, k * 0.74f), new Vector3(0.07f, 0.45f, 0.1f), mChar, 0.02f);
            }
            Tray(p, new Vector3(-0.5f, 0.78f, -0.18f), 8f, seed % 3);
            Tray(p, new Vector3(0.45f, 0.78f, 0.2f), 172f, (seed + 1) % 3);
            Shape(MeshKit.SmoothLathe("Sauce", V(0, 0), V(0.03f, 0.002f), V(0.032f, 0.02f), V(0.03f, 0.1f), V(0.01f, 0.14f), V(0.004f, 0.18f), V(0, 0.18f)), "Sauce", p, new Vector3(0.02f, 0.78f, 0.05f), seed % 2 == 0 ? mRedPaint : mYellow);
        });

        /// <summary>Booth: two padded benches and a table between them, end-on to the wall.</summary>
        static void Booth(Vector3 at, float yaw, int seed) => Prop("Booth", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Box("Base", p, new Vector3(k * 0.92f, 0.2f, -0.75f), new Vector3(0.5f, 0.4f, 1.46f), mChar, 0.03f, solid: true);
                Box("Cushion", p, new Vector3(k * 0.9f, 0.45f, -0.75f), new Vector3(0.54f, 0.14f, 1.46f), mCloth2, 0.06f);
                Box("Back", p, new Vector3(k * 1.16f, 0.72f, -0.75f), new Vector3(0.16f, 0.9f, 1.46f), mCloth2, 0.07f, new Vector3(0f, 0f, k * -5f), solid: true);
                Box("BackTrim", p, new Vector3(k * 1.2f, 1.18f, -0.75f), new Vector3(0.12f, 0.05f, 1.48f), mBrass, 0.02f);
                for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, "Button", p, new Vector3(k * 1.07f, 0.82f, -0.25f - i * 0.33f), Vector3.one * 0.035f, mBrass);
            }
            Box("Table", p, new Vector3(0f, 0.76f, -0.72f), new Vector3(0.86f, 0.05f, 1.36f), mShell, 0.02f, solid: true);
            Box("TableEdge", p, new Vector3(0f, 0.755f, -0.72f), new Vector3(0.89f, 0.03f, 1.39f), mSteel, 0.012f);
            Rod("Post", p, new Vector3(0f, 0f, -0.9f), new Vector3(0f, 0.74f, -0.9f), 0.05f, mSteel);
            Shape(MeshKit.Lathe("PostFoot", V(0, 0), V(0.24f, 0), V(0.22f, 0.03f), V(0.06f, 0.06f), V(0, 0.06f)), "PostFoot", p, new Vector3(0f, 0f, -0.9f), mSteel);
            Tray(p, new Vector3(-0.18f, 0.786f, -0.95f), 84f, seed % 3);
            Shape(MeshKit.Lathe("Shaker", V(0, 0), V(0.025f, 0), V(0.022f, 0.06f), V(0.018f, 0.08f), V(0, 0.085f)), "Shaker", p, new Vector3(0.05f, 0.786f, -0.2f), mSteel);
            Shape(MeshKit.SmoothLathe("Sauce", V(0, 0), V(0.03f, 0.002f), V(0.032f, 0.02f), V(0.03f, 0.1f), V(0.01f, 0.14f), V(0.004f, 0.18f), V(0, 0.18f)), "Sauce", p, new Vector3(-0.06f, 0.786f, -0.18f), mRedPaint);
            Box("Napkins", p, new Vector3(0.16f, 0.84f, -0.18f), new Vector3(0.1f, 0.11f, 0.12f), mSteel, 0.02f);
        });

        static void Stool(Vector3 at, Material seat) => Prop("Stool", at, 0f, p =>
        {
            Shape(MeshKit.Lathe("StoolFoot", V(0, 0), V(0.21f, 0), V(0.2f, 0.025f), V(0.05f, 0.05f), V(0.03f, 0.08f), V(0.03f, 0.6f), V(0, 0.6f)), "Foot", p, Vector3.zero, mSteel);
            Shape(MeshKit.Torus(0.14f, 0.012f), "Rest", p, new Vector3(0f, 0.26f, 0f), mBrass);
            Shape(MeshKit.SmoothLathe("StoolSeat", V(0, 0.58f), V(0.18f, 0.585f), V(0.2f, 0.62f), V(0.18f, 0.67f), V(0, 0.69f)), "Seat", p, Vector3.zero, seat);
            Solid("StoolSolid", p, new Vector3(0f, 0.34f, 0f), new Vector3(0.32f, 0.68f, 0.32f));
        });

        /// <summary>Serving counter, `w` metres long. Fronts face -Z.</summary>
        static void Counter(string display, Vector3 at, float yaw, float w, Material front, System.Action<Transform> onTop = null) => Prop(display, at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 0.46f, -0.36f), new Vector3(w, 0.88f, 0.62f), front, 0.03f, solid: true);
            Box("Kick", p, new Vector3(0f, 0.06f, -0.4f), new Vector3(w - 0.04f, 0.12f, 0.6f), mChar, 0.02f);
            Box("Top", p, new Vector3(0f, 0.94f, -0.38f), new Vector3(w + 0.08f, 0.07f, 0.76f), mShell, 0.025f);
            Box("Trim", p, new Vector3(0f, 0.935f, -0.76f), new Vector3(w + 0.1f, 0.04f, 0.03f), mSteel, 0.012f);
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.7f));
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2f + (i + 0.5f) * w / n;
                Box("Panel", p, new Vector3(x, 0.5f, -0.675f), new Vector3(w / n - 0.08f, 0.62f, 0.025f), front, 0.012f);
                Rod("Pull", p, new Vector3(x - 0.09f, 0.74f, -0.71f), new Vector3(x + 0.09f, 0.74f, -0.71f), 0.012f, mBrass);
            }
            onTop?.Invoke(p);
        });

        static void SoupPot(Transform p, Vector3 at, bool alive)
        {
            Shape(MeshKit.Lathe("SoupPot", V(0, 0), V(0.17f, 0), V(0.18f, 0.02f), V(0.18f, 0.24f), V(0.19f, 0.25f), V(0.17f, 0.25f), V(0.165f, 0.2f)), "SoupPot", p, at, mSteel);
            Shape(MeshKit.Disc(0.17f), "Soup", p, at + Vector3.up * 0.205f, mLeaf);
            foreach (int k in Both) Shape(MeshKit.Torus(0.04f, 0.01f), "PotEar", p, at + new Vector3(k * 0.2f, 0.19f, 0f), mBrass);
            if (!alive) return;
            foreach (int k in Both) // the soup is looking at you
            {
                Part(PrimitiveType.Sphere, "SoupEye", p, at + new Vector3(k * 0.05f, 0.24f, -0.04f), Vector3.one * 0.065f, mEye);
                Part(PrimitiveType.Sphere, "SoupPupil", p, at + new Vector3(k * 0.05f, 0.245f, -0.068f), Vector3.one * 0.03f, mPupil);
            }
        }

        static void Fridge(Vector3 at, float yaw, bool chained) => Prop("Fridge", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 1.02f, -0.36f), new Vector3(0.9f, 1.96f, 0.68f), mShell, 0.09f, solid: true);
            Box("DoorTop", p, new Vector3(0f, 1.62f, -0.715f), new Vector3(0.86f, 0.68f, 0.06f), mTeal, 0.05f);
            Box("DoorLow", p, new Vector3(0f, 0.68f, -0.715f), new Vector3(0.86f, 1.14f, 0.06f), mTeal, 0.05f);
            foreach (float y in new[] { 1.42f, 1.08f }) Rod("Handle", p, new Vector3(0.33f, y - 0.12f, -0.79f), new Vector3(0.33f, y + 0.12f, -0.79f), 0.018f, mSteel);
            Badge("FridgePatch", p, new Vector3(-0.2f, 1.74f, -0.748f), 0.09f, Picture("patch"), Vector3.back, Vector3.up);
            Card("FridgeNote", p, new Vector3(-0.12f, 0.95f, -0.75f), V(0.22f, 0.22f), Picture("note", 0.1f), new Vector3(0f, 0f, 5f));
            foreach (int a in Both) foreach (int b in Both) Rod("Foot", p, new Vector3(a * 0.36f, 0f, -0.36f + b * 0.26f), new Vector3(a * 0.36f, 0.06f, -0.36f + b * 0.26f), 0.03f, mChar);
            if (chained)
                for (int i = 0; i < 15; i++)
                    Squash(Shape(MeshKit.Torus(0.042f, 0.0125f), "Chain", p, new Vector3(-0.44f + i * 0.063f, 1.24f - 0.05f * Mathf.Sin(i / 14f * Mathf.PI), -0.775f), mSteel, new Vector3(i % 2 == 0 ? 90f : 35f, 0f, 0f)), 1.25f, 1f, 0.85f);
        });

        static DirtMaskSurface Vending(Vector3 at, float yaw, string pic, string display) => Prop(display, at, yaw, p =>
        {
            Box("Case", p, new Vector3(0f, 1.0f, -0.36f), new Vector3(1.0f, 1.98f, 0.66f), pic == "vending" ? mRedPaint : mTeal, 0.05f, solid: true);
            Card("Front", p, new Vector3(0f, 1.0f, -0.695f), V(0.9f, 1.8f), Picture(pic, 0.6f), Vector3.zero);
            foreach (int k in Both)
            {
                Box("Trim", p, new Vector3(k * 0.475f, 1.0f, -0.7f), new Vector3(0.05f, 1.88f, 0.04f), mSteel, 0.015f);
                Box("TrimTop", p, new Vector3(0f, 1.0f + k * 0.925f, -0.7f), new Vector3(1.0f, 0.05f, 0.04f), mSteel, 0.015f);
            }
            for (int i = 0; i < 6; i++) Box("SideVent", p, new Vector3(0.503f, 0.3f + i * 0.06f, -0.3f), new Vector3(0.012f, 0.03f, 0.3f), mRubber, 0.005f);
            Box("Slot", p, new Vector3(0.31f, 0.78f, -0.7f), new Vector3(0.09f, 0.05f, 0.04f), mBrass, 0.01f);
        });

        static void Shelves(string display, Vector3 at, float yaw, float w, int seed) => Prop(display, at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Box("Upright", p, new Vector3(k * w / 2f, 0.98f, -0.42f), new Vector3(0.05f, 1.96f, 0.05f), mChar, 0.012f);
                Box("Upright", p, new Vector3(k * w / 2f, 0.98f, -0.06f), new Vector3(0.05f, 1.96f, 0.05f), mChar, 0.012f);
            }
            Solid("ShelfSolid", p, new Vector3(0f, 0.98f, -0.24f), new Vector3(w, 1.96f, 0.44f));
            var rnd = new System.Random(seed);
            Material[] paint = { mOrange, mTeal, mYellow, mShell, mWood, mRedPaint };
            for (int s = 0; s < 4; s++)
            {
                float y = 0.16f + s * 0.57f;
                Box("Shelf", p, new Vector3(0f, y, -0.24f), new Vector3(w, 0.04f, 0.42f), mSteel, 0.012f);
                float x = -w / 2f + 0.12f;
                while (s < 4 && x < w / 2f - 0.25f)
                {
                    float bw = 0.18f + 0.2f * (float)rnd.NextDouble(), bh = 0.14f + 0.24f * (float)rnd.NextDouble();
                    if (x + bw > w / 2f - 0.06f) break;
                    var m = paint[rnd.Next(paint.Length)];
                    var c = new Vector3(x + bw / 2f, y + 0.02f, -0.25f);
                    int kind = rnd.Next(4);
                    if (kind == 0) Shape(MeshKit.Lathe($"Tin_{bh:0.00}", V(0, 0), V(0.085f, 0), V(0.09f, 0.01f), V(0.085f, 0.02f), V(0.085f, bh - 0.02f), V(0.09f, bh - 0.01f), V(0.085f, bh), V(0, bh)), "Tin", p, c, m);
                    else if (kind == 1) for (int i = 0; i < 3; i++) Box("Folded", p, c + Vector3.up * (0.035f + i * 0.062f), new Vector3(bw, 0.055f, 0.28f), i == 1 ? m : mPaper, 0.025f);
                    else
                    {
                        Box("Box", p, c + Vector3.up * bh / 2f, new Vector3(bw, bh, 0.3f), m, 0.015f, new Vector3(0f, (float)rnd.NextDouble() * 10f - 5f, 0f));
                        Box("Tape", p, c + Vector3.up * bh / 2f + Vector3.back * 0.155f, new Vector3(bw * 0.5f, 0.05f, 0.006f), mPaper, 0.002f);
                    }
                    x += bw + 0.05f;
                }
            }
        });

        static void Desk(Vector3 at, float yaw) => Prop("Desk", at, yaw, p =>
        {
            Box("Top", p, new Vector3(0f, 0.76f, -0.42f), new Vector3(1.7f, 0.05f, 0.78f), mWood, 0.02f, solid: true);
            foreach (int k in Both)
            {
                Box("Drawers", p, new Vector3(k * 0.62f, 0.37f, -0.42f), new Vector3(0.4f, 0.72f, 0.68f), mTeal, 0.02f, solid: true);
                for (int i = 0; i < 3; i++)
                {
                    Box("Drawer", p, new Vector3(k * 0.62f, 0.15f + i * 0.23f, -0.768f), new Vector3(0.35f, 0.2f, 0.02f), mTeal, 0.01f);
                    Rod("Pull", p, new Vector3(k * 0.62f - 0.06f, 0.15f + i * 0.23f, -0.795f), new Vector3(k * 0.62f + 0.06f, 0.15f + i * 0.23f, -0.795f), 0.01f, mBrass);
                }
            }
            for (int i = 0; i < 7; i++) Box("Paperwork", p, new Vector3(-0.55f + i % 3 * 0.02f, 0.795f + i * 0.02f, -0.4f), new Vector3(0.24f, 0.018f, 0.32f), i % 3 == 1 ? mYellow : mPaper, 0.006f, new Vector3(0f, i * 23f % 17f - 8f, 0f));
            Mug(p, new Vector3(0.1f, 0.785f, -0.55f), mOrange, 20f);
            Mug(p, new Vector3(0.24f, 0.785f, -0.5f), mTeal, 140f);
            Mug(p, new Vector3(0.18f, 0.785f, -0.36f), mShell, 260f);
            // Desk lamp
            Shape(MeshKit.Lathe("LampFoot", V(0, 0), V(0.09f, 0), V(0.08f, 0.02f), V(0, 0.025f)), "LampFoot", p, new Vector3(0.6f, 0.785f, -0.22f), mChar);
            Rod("LampArm", p, new Vector3(0.6f, 0.8f, -0.22f), new Vector3(0.5f, 1.12f, -0.2f), 0.012f, mBrass);
            Rod("LampArm2", p, new Vector3(0.5f, 1.12f, -0.2f), new Vector3(0.42f, 1.18f, -0.42f), 0.012f, mBrass);
            Shape(MeshKit.Lathe("LampShade", V(0.1f, 0), V(0.105f, 0.005f), V(0.04f, 0.1f), V(0, 0.11f)), "LampShade", p, new Vector3(0.41f, 1.08f, -0.45f), mYellow, new Vector3(-20f, 0f, 0f));
        });

        static void Chair(Vector3 at, float yaw, Material seat) => Prop("Chair", at, yaw, p =>
        {
            for (int i = 0; i < 5; i++)
            {
                var d = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.27f;
                Rod("Leg", p, new Vector3(0f, 0.1f, 0f), d + Vector3.up * 0.07f, 0.02f, mChar);
                Part(PrimitiveType.Sphere, "Castor", p, d + Vector3.up * 0.035f, Vector3.one * 0.07f, mRubber);
            }
            Rod("Post", p, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.46f, 0f), 0.03f, mSteel);
            Box("Seat", p, new Vector3(0f, 0.5f, 0f), new Vector3(0.48f, 0.09f, 0.46f), seat, 0.04f);
            Box("Back", p, new Vector3(0f, 0.85f, 0.22f), new Vector3(0.44f, 0.46f, 0.08f), seat, 0.04f, new Vector3(8f, 0f, 0f));
            Rod("BackPost", p, new Vector3(0f, 0.48f, 0.18f), new Vector3(0f, 0.75f, 0.27f), 0.02f, mSteel);
            Solid("ChairSolid", p, new Vector3(0f, 0.5f, 0.05f), new Vector3(0.44f, 1f, 0.44f));
        });

        static void Cabinet(Vector3 at, float yaw, Material m, string label = null) => Prop("Filing cabinet", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 0.66f, -0.3f), new Vector3(0.5f, 1.32f, 0.56f), m, 0.02f, solid: true);
            for (int i = 0; i < 4; i++)
            {
                float open = i == 2 && label == null ? 0.16f : 0f;
                Box("Drawer", p, new Vector3(0f, 0.18f + i * 0.32f, -0.585f - open / 2f), new Vector3(0.45f, 0.29f, 0.03f + open), m, 0.01f);
                Rod("Pull", p, new Vector3(-0.07f, 0.2f + i * 0.32f, -0.62f - open), new Vector3(0.07f, 0.2f + i * 0.32f, -0.62f - open), 0.011f, mSteel);
                Box("Tag", p, new Vector3(0f, 0.27f + i * 0.32f, -0.602f - open), new Vector3(0.12f, 0.045f, 0.006f), mPaper, 0.002f);
            }
            if (label != null) Plant(p, new Vector3(0f, 1.32f, -0.3f), 0.75f);
        });

        static void Plant(Transform p, Vector3 at, float s)
        {
            var t = Pivot("Plant", p, at);
            t.localScale = Vector3.one * s;
            Shape(MeshKit.Lathe("PlantPot", V(0, 0), V(0.13f, 0), V(0.17f, 0.24f), V(0.185f, 0.25f), V(0.185f, 0.29f), V(0.16f, 0.29f), V(0.155f, 0.24f), V(0, 0.24f)), "Pot", t, Vector3.zero, mOrange);
            var leaf = MeshKit.Loft("Leaf", 2f, new MeshKit.Section(0, 0.02f, 0.01f, 0), new MeshKit.Section(0.4f, 0.1f, 0.012f, 0.16f), new MeshKit.Section(1.0f, 0.01f, 0.008f, 0.1f));
            for (int i = 0; i < 9; i++)
                Squash(Shape(leaf, "Leaf", t, new Vector3(0f, 0.24f, 0f), mLeaf, new Vector3(-30f - i % 3 * 18f, i * 43f, 0f)), 1.1f, 1f, 0.5f + 0.08f * (i % 4));
        }

        static void Bunk(Vector3 at, float yaw, Material blanket) => Prop("Bunk bed", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                foreach (float z in new[] { -0.06f, -0.94f }) Box("Post", p, new Vector3(k * 1.02f, 0.95f, z), new Vector3(0.08f, 1.9f, 0.08f), mOrange, 0.025f);
                foreach (float y in new[] { 0.62f, 1.75f }) Box("End", p, new Vector3(k * 1.02f, y, -0.5f), new Vector3(0.05f, 0.24f, 0.86f), mTeal, 0.02f);
            }
            foreach (float y in new[] { 0.38f, 1.42f })
            {
                Box("Base", p, new Vector3(0f, y, -0.5f), new Vector3(2f, 0.09f, 0.88f), mChar, 0.02f, solid: true);
                Box("Mattress", p, new Vector3(0f, y + 0.12f, -0.5f), new Vector3(1.94f, 0.16f, 0.82f), mPaper, 0.06f);
                Box("Blanket", p, new Vector3(0.28f, y + 0.135f, -0.5f), new Vector3(1.36f, 0.17f, 0.86f), blanket, 0.06f);
                Box("Fold", p, new Vector3(-0.42f, y + 0.215f, -0.5f), new Vector3(0.2f, 0.04f, 0.85f), mPaper, 0.018f);
                Box("Pillow", p, new Vector3(-0.72f, y + 0.24f, -0.5f), new Vector3(0.36f, 0.13f, 0.56f), mPaper, 0.06f);
            }
            for (int i = 0; i < 5; i++) Rod("Rung", p, new Vector3(0.62f, 0.3f + i * 0.28f, -0.99f), new Vector3(0.94f, 0.3f + i * 0.28f, -0.99f), 0.016f, mSteel);
            foreach (float x in new[] { 0.62f, 0.94f }) Rod("Ladder", p, new Vector3(x, 0.05f, -0.99f), new Vector3(x, 1.75f, -0.99f), 0.02f, mSteel);
            foreach (int k in Both) Part(PrimitiveType.Sphere, "Slipper", p, new Vector3(-0.5f + k * 0.09f, 0.045f, -1.1f), new Vector3(0.11f, 0.09f, 0.26f), mDuck);
        });

        static void Sink(Vector3 at, float yaw, bool mirror) => Prop("Sink", at, yaw, p =>
        {
            Shape(MeshKit.SmoothLathe("Basin", V(0.05f, 0.62f), V(0.14f, 0.66f), V(0.25f, 0.8f), V(0.27f, 0.9f), V(0.25f, 0.9f), V(0.2f, 0.82f), V(0.05f, 0.78f), V(0, 0.78f)), "Basin", p, new Vector3(0f, 0f, -0.28f), mHelmet);
            Shape(MeshKit.SmoothLathe("Pedestal", V(0.14f, 0), V(0.12f, 0.1f), V(0.08f, 0.4f), V(0.1f, 0.68f), V(0, 0.7f)), "Pedestal", p, new Vector3(0f, 0f, -0.24f), mHelmet);
            Shape(MeshKit.Tube("Tap", 0.018f, new Vector3(0f, 0.9f, -0.06f), new Vector3(0f, 1.08f, -0.08f), new Vector3(0f, 1.1f, -0.18f), new Vector3(0f, 1.03f, -0.22f)), "Tap", p, Vector3.zero, mSteel);
            foreach (int k in Both) Handwheel(p, new Vector3(k * 0.13f, 0.98f, -0.05f), 0.035f, Vector3.back, k > 0 ? mTeal : mRedPaint);
            Solid("SinkSolid", p, new Vector3(0f, 0.45f, -0.26f), new Vector3(0.46f, 0.9f, 0.48f));
            if (!mirror) return;
            Box("MirrorFrame", p, new Vector3(0f, 1.62f, -0.015f), new Vector3(0.62f, 0.8f, 0.04f), mSteel, 0.02f);
            Box("Mirror", p, new Vector3(0f, 1.62f, -0.032f), new Vector3(0.54f, 0.72f, 0.02f), mVisor, 0.008f);
            Shape(MeshKit.SmoothLathe("Soap", V(0, 0), V(0.035f, 0.003f), V(0.037f, 0.1f), V(0.012f, 0.13f), V(0.01f, 0.16f), V(0, 0.16f)), "Soap", p, new Vector3(0.21f, 0.89f, -0.14f), mBottle);
        });

        static void Toilet(Vector3 at, float yaw) => Prop("Toilet", at, yaw, p =>
        {
            Shape(MeshKit.SmoothLathe("Bowl", V(0.16f, 0), V(0.13f, 0.08f), V(0.13f, 0.2f), V(0.2f, 0.36f), V(0.21f, 0.4f), V(0.15f, 0.4f), V(0.08f, 0.26f), V(0, 0.24f)), "Bowl", p, new Vector3(0f, 0f, -0.42f), mHelmet);
            Shape(MeshKit.Torus(0.18f, 0.03f), "Seat", p, new Vector3(0f, 0.415f, -0.42f), mOrange);
            Box("Tank", p, new Vector3(0f, 0.72f, -0.11f), new Vector3(0.46f, 0.4f, 0.2f), mHelmet, 0.05f);
            Box("TankLid", p, new Vector3(0f, 0.935f, -0.11f), new Vector3(0.5f, 0.05f, 0.24f), mHelmet, 0.02f);
            Box("Lid", p, new Vector3(0f, 0.63f, -0.23f), new Vector3(0.36f, 0.42f, 0.035f), mOrange, 0.015f, new Vector3(-8f, 0f, 0f));
            Rod("Flush", p, new Vector3(-0.17f, 0.85f, -0.22f), new Vector3(-0.08f, 0.83f, -0.24f), 0.012f, mSteel);
            foreach (int k in Both) Rod("GrabRail", p, new Vector3(k * 0.42f, 0.7f, -0.02f), new Vector3(k * 0.42f, 0.7f, -0.55f), 0.02f, mSteel); // it's low gravity, hold on
            Shape(MeshKit.Lathe("Roll", V(0.02f, -0.045f), V(0.05f, -0.045f), V(0.05f, 0.045f), V(0.02f, 0.045f), V(0.02f, -0.045f)), "Roll", p, new Vector3(0.42f, 0.62f, -0.45f), mPaper, FaceForward);
            Solid("ToiletSolid", p, new Vector3(0f, 0.45f, -0.34f), new Vector3(0.44f, 0.9f, 0.6f));
        });

        static void Stall(Vector3 at, float yaw) => Prop("Cubicle", at, yaw, p =>
        {
            Box("Wall", p, new Vector3(0f, 1.15f, -0.8f), new Vector3(0.06f, 1.9f, 1.6f), mTeal, 0.02f, solid: true);
            Box("Cap", p, new Vector3(0f, 2.12f, -0.8f), new Vector3(0.09f, 0.05f, 1.64f), mSteel, 0.015f);
            foreach (float z in new[] { -0.1f, -1.5f }) Rod("Foot", p, new Vector3(0f, 0f, z), new Vector3(0f, 0.22f, z), 0.025f, mSteel);
        });

        static void Drum(Vector3 at, Material m, string label, Vector3 face) => Prop("Drum", at, 0f, p =>
        {
            Shape(MeshKit.Lathe("Drum", V(0, 0), V(0.33f, 0), V(0.33f, 0.28f), V(0.35f, 0.3f), V(0.33f, 0.32f), V(0.33f, 0.6f), V(0.35f, 0.62f), V(0.33f, 0.64f), V(0.33f, 0.93f), V(0.3f, 0.93f), V(0.3f, 0.9f), V(0, 0.9f)), "Drum", p, Vector3.zero, m);
            Solid("DrumSolid", p, Vector3.up * 0.46f, new Vector3(0.58f, 0.93f, 0.58f));
            var n = face.normalized;
            Card("DrumLabel", p, n * 0.342f + Vector3.up * 0.46f, V(0.28f, 0.2f), Picture(label), Quaternion.LookRotation(-n).eulerAngles);
            Shape(MeshKit.Lathe("Bung", V(0.045f, 0), V(0.045f, 0.03f), V(0.03f, 0.036f), V(0, 0.036f)), "Bung", p, new Vector3(0.14f, 0.9f, 0.08f), mBrass);
            Shape(MeshKit.Lathe("Vent", V(0.022f, 0), V(0.022f, 0.022f), V(0, 0.024f)), "Vent", p, new Vector3(-0.17f, 0.9f, -0.06f), mSteel);
        });

        static void WetSign(Vector3 at, float yaw) => Prop("Wet floor sign", at, yaw, p =>
        {
            foreach (int k in Both)
            {
                Box("Leaf", p, new Vector3(0f, 0.32f, k * 0.1f), new Vector3(0.36f, 0.64f, 0.025f), mYellow, 0.012f, new Vector3(k * -15f, 0f, 0f));
                Card("Print", p, new Vector3(0f, 0.324f, k * 0.117f), V(0.32f, 0.54f), Picture("sign_wet"), new Vector3(15f, k > 0 ? 180f : 0f, 0f));
            }
            Solid("SignSolid", p, new Vector3(0f, 0.3f, 0f), new Vector3(0.34f, 0.6f, 0.3f));
        });

        static void Bin(Vector3 at) => Prop("Bin", at, 0f, p =>
        {
            Shape(MeshKit.Lathe("BinCan", V(0, 0), V(0.2f, 0), V(0.24f, 0.62f), V(0.255f, 0.63f), V(0.255f, 0.66f), V(0.22f, 0.66f), V(0.215f, 0.6f)), "Can", p, Vector3.zero, mSteel);
            Shape(MeshKit.SmoothLathe("BinBag", V(0.21f, 0.6f), V(0.2f, 0.7f), V(0.12f, 0.78f), V(0.04f, 0.8f), V(0.05f, 0.88f), V(0, 0.86f)), "Bag", p, Vector3.zero, mRubber);
            Shape(MeshKit.Capsule(0.03f, 0.2f), "Banana", p, new Vector3(0.18f, 0.68f, -0.12f), mDuck, new Vector3(40f, 30f, 60f));
            Solid("BinSolid", p, new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.8f, 0.4f));
        });

        static void MopBucket(Vector3 at, float yaw) => Prop("Mop bucket", at, yaw, p =>
        {
            Box("Bucket", p, new Vector3(0f, 0.36f, 0f), new Vector3(0.78f, 0.46f, 0.5f), mYellow, 0.09f);
            Box("BucketRim", p, new Vector3(0f, 0.6f, 0f), new Vector3(0.84f, 0.06f, 0.56f), mYellow, 0.03f);
            Box("BucketWater", p, new Vector3(0.12f, 0.625f, 0f), new Vector3(0.46f, 0.03f, 0.42f), mBottle, 0.01f);
            Box("Wringer", p, new Vector3(-0.24f, 0.68f, 0f), new Vector3(0.28f, 0.2f, 0.46f), mChar, 0.04f);
            for (int i = 0; i < 4; i++)
            {
                Shape(MeshKit.Torus(0.055f, 0.03f), "Wheel", p, new Vector3((i & 1) == 0 ? -0.3f : 0.3f, 0.085f, (i & 2) == 0 ? -0.19f : 0.19f), mRubber, FaceForward);
                Box("Fork", p, new Vector3((i & 1) == 0 ? -0.3f : 0.3f, 0.12f, (i & 2) == 0 ? -0.19f : 0.19f), new Vector3(0.05f, 0.08f, 0.085f), mSteel, 0.01f);
            }
            Rod("MopHandle", p, new Vector3(0.1f, 0.5f, 0f), new Vector3(0.42f, 2.0f, -0.55f), 0.02f, mShell);
            Shape(MeshKit.Lathe("MopHead", V(0, 0), V(0.17f, 0.02f), V(0.12f, 0.2f), V(0.03f, 0.3f), V(0, 0.3f)), "MopHead", p, new Vector3(0.09f, 0.5f, 0.01f), mPaper, new Vector3(-20f, 0f, -12f));
            Duck(p, new Vector3(0.2f, 0.622f, 0.06f), 0.17f, 55f);
            Shape(MeshKit.Tube("BucketHandle", 0.014f, new Vector3(0.36f, 0.56f, -0.29f), new Vector3(0.52f, 0.68f, -0.26f), new Vector3(0.56f, 0.72f, 0f), new Vector3(0.52f, 0.68f, 0.26f), new Vector3(0.36f, 0.56f, 0.29f)), "BucketHandle", p, Vector3.zero, mSteel);
            Rod("WringerLever", p, new Vector3(-0.3f, 0.75f, 0.24f), new Vector3(-0.52f, 1.12f, 0.24f), 0.017f, mSteel);
            Part(PrimitiveType.Sphere, "LeverKnob", p, new Vector3(-0.52f, 1.12f, 0.24f), Vector3.one * 0.06f, mRedPaint);
            Badge("BucketPatch", p, new Vector3(0f, 0.37f, 0.2515f), 0.12f, Picture("patch"), Vector3.forward, Vector3.up);
            Solid("BucketSolid", p, new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.52f));
        });

        // ---------------- Power ----------------

        static Transform FuseModel(Transform parent, Vector3 at, Vector3 euler, float s)
        {
            var f = Pivot("Fuse", parent, at);
            f.localRotation = Quaternion.Euler(euler);
            f.localScale = Vector3.one * s;
            Shape(MeshKit.Capsule(0.05f, 0.28f), "Tube", f, Vector3.zero, mAmber);
            foreach (int k in Both)
            {
                Shape(MeshKit.Lathe("FuseCap", V(0, 0), V(0.062f, 0), V(0.062f, 0.07f), V(0.05f, 0.08f), V(0, 0.08f)), "Cap", f, new Vector3(0f, k * 0.1f, 0f), mBrass, new Vector3(k > 0 ? 0f : 180f, 0f, 0f));
                Shape(MeshKit.Torus(0.055f, 0.008f), "Ring", f, new Vector3(0f, k * 0.085f, 0f), mChar);
            }
            return f;
        }

        /// <summary>A place a fuse might be hiding. The game picks three of these each time.</summary>
        static void FuseSpot(Vector3 at, Vector3 euler)
        {
            var f = FuseModel(stRoot, at, euler, 1f);
            var i = f.gameObject.AddComponent<Interactable>();
            i.kind = Interactable.Kind.Fuse;
            i.range = 2.4f;
            var glow = Lamp("FuseGlow", f, LightType.Point, Vector3.zero, C(255, 160, 60), 0.7f, 1.4f);
            glow.renderMode = LightRenderMode.Auto;
            fuses.Add(i);
        }

        /// <summary>The generator with its flywheel, 3.4 m long, running along x, facing -Z.</summary>
        static void Generator(Vector3 at, float yaw)
        {
            var s = Prop("Generator", at, yaw, p =>
            {
                Box("Bed", p, new Vector3(0f, 0.12f, -0.8f), new Vector3(3.5f, 0.24f, 1.4f), mChar, 0.05f, solid: true);
                var drum = MeshKit.Lathe("GenDrum", V(0, -0.8f), V(0.42f, -0.8f), V(0.56f, -0.7f), V(0.56f, 0.7f), V(0.42f, 0.8f), V(0, 0.8f));
                Shape(drum, "Drum", p, new Vector3(-0.55f, 0.98f, -0.8f), mTeal, new Vector3(0f, 0f, 90f));
                for (int i = 0; i < 7; i++) Shape(MeshKit.Torus(0.565f, 0.022f), "Rib", p, new Vector3(-1.13f + i * 0.19f, 0.98f, -0.8f), i % 3 == 0 ? mOrange : mChar, new Vector3(0f, 0f, 90f));
                Box("Block", p, new Vector3(0.75f, 0.78f, -0.8f), new Vector3(0.9f, 1.1f, 0.95f), mOrange, 0.08f);
                for (int i = 0; i < 4; i++)
                {
                    float x = 0.45f + i * 0.2f;
                    Shape(MeshKit.Lathe("Cylinder", V(0.09f, 0), V(0.09f, 0.18f), V(0.11f, 0.19f), V(0.11f, 0.24f), V(0.06f, 0.27f), V(0, 0.27f)), "Cylinder", p, new Vector3(x, 1.32f, -0.8f), mSteel);
                    Shape(MeshKit.Tube($"Exhaust{i}", 0.04f, new Vector3(x, 1.2f, -0.36f), new Vector3(x, 1.24f, -0.2f), new Vector3(x, 1.5f, -0.14f), new Vector3(0.75f + (x - 0.75f) * 0.4f, 1.8f, -0.14f)), "Exhaust", p, Vector3.zero, mBrass);
                    Rod("PlugLead", p, new Vector3(x, 1.58f, -0.8f), new Vector3(x - 0.05f, 1.3f, -1.29f), 0.012f, mRubber);
                    Bolt(p, new Vector3(x, 0.4f, -1.29f), Vector3.back, 0.03f);
                }
                Box("Stack", p, new Vector3(0.75f, 1.98f, -0.14f), new Vector3(0.46f, 0.4f, 0.2f), mSteel, 0.05f);
                foreach (int k in Both) Box("Saddle", p, new Vector3(-0.55f + k * 0.5f, 0.38f, -0.8f), new Vector3(0.16f, 0.4f, 1f), mChar, 0.03f);
                Dial(p, new Vector3(0.52f, 1.05f, -1.29f), 0.09f, Vector3.back);
                Dial(p, new Vector3(0.78f, 1.05f, -1.29f), 0.07f, Vector3.back);
                Box("Label", p, new Vector3(0.82f, 0.68f, -1.285f), new Vector3(0.5f, 0.14f, 0.02f), mChar, 0.01f);
                Handwheel(p, new Vector3(-0.55f, 1.62f, -0.8f), 0.16f, Vector3.up, mRedPaint);
                Rod("AxleHousing", p, new Vector3(-1.35f, 0.98f, -0.8f), new Vector3(-1.5f, 0.98f, -0.8f), 0.12f, mSteel);
                Solid("GenSolid", p, new Vector3(-0.1f, 0.9f, -0.75f), new Vector3(3f, 1.7f, 1.3f));
            });
            var wheel = Pivot("Flywheel", s.transform, new Vector3(-1.58f, 0.98f, -0.8f));
            wheel.localRotation = Quaternion.Euler(0f, 0f, 90f); // spins about its own Y
            Shape(MeshKit.Torus(0.55f, 0.07f), "Rim", wheel, Vector3.zero, mRedPaint);
            Shape(MeshKit.Lathe("GenHub", V(0, -0.08f), V(0.12f, -0.08f), V(0.12f, 0.08f), V(0, 0.08f)), "Hub", wheel, Vector3.zero, mSteel);
            for (int i = 0; i < 5; i++) Rod("Spoke", wheel, Vector3.zero, Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.52f, 0.035f, mRedPaint);
            spinners.Add(wheel);

            var sound = new GameObject("GeneratorSound");
            sound.transform.SetParent(s.transform, false);
            sound.transform.localPosition = new Vector3(0f, 1f, -0.8f);
            var a = sound.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.minDistance = 2f;
            a.maxDistance = 14f;
            a.rolloffMode = AudioRolloffMode.Linear;
            st.generator = a;
        }

        /// <summary>The control board: three fuse sockets on the left, four coloured breakers on the right.</summary>
        static void PowerPanel(Vector3 at, float yaw)
        {
            Material[] colour = { mOrange, mYellow, mTeal, mRedPaint };
            float X(int i) => 0.12f + i * 0.36f;
            var s = Prop("Power panel", at, yaw, p =>
            {
                Box("Case", p, new Vector3(0f, 1.45f, -0.08f), new Vector3(2.7f, 1.2f, 0.16f), mChar, 0.04f);
                Box("Face", p, new Vector3(0f, 1.45f, -0.165f), new Vector3(2.56f, 1.06f, 0.02f), mShell, 0.01f);
                Box("FuseBay", p, new Vector3(-0.72f, 1.42f, -0.18f), new Vector3(0.92f, 0.62f, 0.02f), mRubber, 0.01f);
                Card("FuseLabel", p, new Vector3(-0.72f, 1.84f, -0.1785f), V(0.6f, 0.15f), Picture("fuse_label"), Vector3.zero);
                for (int i = 0; i < 3; i++)
                    foreach (int k in Both) Box("Clip", p, new Vector3(-1.02f + i * 0.3f, 1.42f + k * 0.17f, -0.205f), new Vector3(0.13f, 0.05f, 0.06f), mBrass, 0.012f);
                for (int i = 0; i < 4; i++)
                {
                    Box("Slot", p, new Vector3(X(i), 1.42f, -0.18f), new Vector3(0.09f, 0.52f, 0.02f), mRubber, 0.01f);
                    Box("Pad", p, new Vector3(X(i), 1.42f, -0.175f), new Vector3(0.26f, 0.62f, 0.015f), colour[i], 0.006f);
                    Card("BreakerLabel", p, new Vector3(X(i), 1.84f, -0.1785f), V(0.3f, 0.1f), Picture("breaker_" + i), Vector3.zero);
                }
                foreach (int a in Both) foreach (int b in Both) Bolt(p, new Vector3(a * 1.3f, 1.45f + b * 0.55f, -0.16f), Vector3.back, 0.025f);
                foreach (float x in new[] { -0.9f, 0f, 0.9f }) Rod("Conduit", p, new Vector3(x, 2.05f, -0.08f), new Vector3(x, 3.3f, -0.08f), 0.04f, mSteel);
            });
            Use(s.transform, new Vector3(-0.72f, 1.42f, -0.2f), Interactable.Kind.FuseBox);
            st.fittedFuses = new GameObject[3];
            for (int i = 0; i < 3; i++) st.fittedFuses[i] = FuseModel(s.transform, new Vector3(-1.02f + i * 0.3f, 1.42f, -0.225f), Vector3.zero, 1.05f).gameObject;
            st.levers = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var lever = Pivot("Breaker " + CrewData.BreakerNames[i], s.transform, new Vector3(X(i), 1.42f, -0.19f));
                lever.localRotation = Quaternion.Euler(-140f, 0f, 0f); // hangs down; 100 degrees more points it up
                Rod("Arm", lever, Vector3.zero, new Vector3(0f, 0.24f, 0f), 0.02f, mSteel);
                Shape(MeshKit.Capsule(0.038f, 0.15f), "Grip", lever, new Vector3(0f, 0.27f, 0f), colour[i], new Vector3(0f, 0f, 90f));
                st.levers[i] = lever;
                Use(s.transform, new Vector3(X(i), 1.42f, -0.22f), Interactable.Kind.Breaker, i);
            }
        }

        // ---------------- The terminal ----------------

        static void Terminal(Vector3 at, float yaw)
        {
            Renderer screen = null;
            var on = Glow("KioskScreen", Color.white, 1.5f, Tex("screen_terminal"));
            var off = Glow("KioskScreenOff", Color.white, 0.5f, Tex("screen_off"));
            var s = Prop("Upgrade terminal", at, yaw, q =>
            {
                var t = Pivot("Turn", q, new Vector3(0f, 0f, -0.42f)); // modelled facing +Z
                t.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Box("KioskBase", t, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.6f), mTeal, 0.08f, solid: true);
                Box("KioskHead", t, new Vector3(0f, 1.42f, -0.05f), new Vector3(1.36f, 0.96f, 0.3f), mShell, 0.1f, new Vector3(-12f, 0f, 0f), solid: true);
                var keep = Pivot("Turn", Keep(q), new Vector3(0f, 0f, -0.42f));
                keep.localRotation = Quaternion.Euler(0f, 180f, 0f);
                screen = Card("KioskScreen", keep, new Vector3(0f, 1.452f, 0.104f), V(1.16f, 0.76f), off, new Vector3(12f, 180f, 0f)).GetComponent<Renderer>();
                Box("KioskKeys", t, new Vector3(0f, 0.93f, 0.36f), new Vector3(0.8f, 0.05f, 0.26f), mChar, 0.02f, new Vector3(20f, 0f, 0f));

                var head = Pivot("KioskFace", t, new Vector3(0f, 1.42f, -0.05f));
                head.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                foreach (int k in Both)
                {
                    Box("BezelSide", head, new Vector3(k * 0.605f, 0f, 0.158f), new Vector3(0.05f, 0.86f, 0.04f), mChar, 0.015f);
                    Box("BezelTop", head, new Vector3(0f, k * 0.405f, 0.158f), new Vector3(1.26f, 0.05f, 0.04f), mChar, 0.015f);
                    Rod("RabbitEar", head, new Vector3(k * 0.06f, 0.48f, 0f), new Vector3(k * 0.34f, 0.92f, -0.05f), 0.008f, mSteel);
                    Part(PrimitiveType.Sphere, "EarTip", head, new Vector3(k * 0.34f, 0.92f, -0.05f), Vector3.one * 0.04f, mOrange);
                    for (int i = 0; i < 5; i++) Box("SideVent", head, new Vector3(k * 0.682f, 0.2f - i * 0.06f, 0f), new Vector3(0.012f, 0.025f, 0.18f), mRubber, 0.004f);
                    Box("BaseTrim", t, new Vector3(k * 0.36f, 0.5f, 0.302f), new Vector3(0.05f, 0.8f, 0.02f), mYellow, 0.008f);
                    foreach (float y in new[] { 0.18f, 0.82f }) Bolt(t, new Vector3(k * 0.36f, y, 0.311f), Vector3.forward);
                }
                Shape(MeshKit.SmoothLathe("EarBase", V(0.1f, 0), V(0.085f, 0.03f), V(0.03f, 0.05f), V(0, 0.052f)), "EarBase", head, new Vector3(0f, 0.475f, 0f), mChar);
                Card("Note", head, new Vector3(0.52f, -0.33f, 0.185f), V(0.15f, 0.15f), Picture("note", 0.1f), new Vector3(0f, 180f, 7f));
                var keys = Pivot("Keys", t, new Vector3(0f, 0.93f, 0.36f));
                keys.localRotation = Quaternion.Euler(20f, 0f, 0f);
                for (int r = 0; r < 3; r++)
                for (int i = 0; i < 11; i++)
                    Box("Key", keys, new Vector3(-0.33f + i * 0.066f, 0.032f, 0.075f - r * 0.066f), new Vector3(0.052f, 0.026f, 0.052f), (i + r * 3) % 13 == 5 ? mOrange : mShell, 0.01f);
                Mug(t, new Vector3(-0.33f, 1.1f, 0.21f), mShell, 200f);
                for (int i = 0; i < 5; i++) Box("BaseLouvre", t, new Vector3(0f, 0.28f + i * 0.055f, 0.302f), new Vector3(0.46f, 0.022f, 0.02f), mRubber, 0.008f);
            });
            Use(s.transform, new Vector3(0f, 1.42f, -0.5f), Interactable.Kind.Terminal, 0, 2.8f);
            st.terminal = s;
            st.terminalScreen = screen;
            st.screenOn = on;
            st.screenOff = off;
            mainLights.Add(Lamp("TerminalGlow", s.transform, LightType.Point, new Vector3(0f, 1.6f, -1.3f), C(90, 235, 225), 0.7f, 3.5f));
        }

        // ---------------- Cargo ----------------

        /// <summary>A cargo crate with painted sides. `art` names its textures (crate_a, crate_b, crate_c, crate_ctop).</summary>
        static DirtMaskSurface Crate(string name, string display, Vector3 at, Vector3 size, string art, float yaw = 0f) => Prop(display, at, yaw, crate =>
        {
            float h = size.y / 2f;
            var front = Picture(art + "_front", 0.7f, true);
            var side = art == "crate_c" ? Picture("crate_c_side", 0.7f, true) : front;
            Card("Top", crate, new Vector3(0f, size.y, 0f), V(size.x, size.z), Picture(art + "_top", 0.7f, true), new Vector3(90f, 0f, 0f));
            Card("Front", crate, new Vector3(0f, h, size.z / 2f), V(size.x, size.y), front, new Vector3(0f, 180f, 0f));
            Card("Back", crate, new Vector3(0f, h, -size.z / 2f), V(size.x, size.y), front, Vector3.zero);
            Card("Right", crate, new Vector3(size.x / 2f, h, 0f), V(size.z, size.y), side, new Vector3(0f, -90f, 0f));
            Card("Left", crate, new Vector3(-size.x / 2f, h, 0f), V(size.z, size.y), side, new Vector3(0f, 90f, 0f));
            Solid("CrateSolid", crate, new Vector3(0f, h, 0f), size * 0.99f);
            for (int i = 0; i < 8; i++)
            {
                float kx = (i & 1) == 0 ? -1 : 1, kz = (i & 4) == 0 ? -1 : 1;
                Box("Corner", crate, new Vector3(kx * (size.x / 2f - 0.035f), (i & 2) == 0 ? 0.05f : size.y - 0.035f, kz * (size.z / 2f - 0.035f)), Vector3.one * 0.1f, mChar, 0.015f);
            }
            CrateDetails(crate, name, size); // StationDetails.cs
        });
    }
}
