using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Furniture for The Grand Gravity (HotelLevel.cs and StationThree.cs), part two: the guest rooms, the laundry, the boiler room,
    /// the shuttle bay and the gift shop. Also the space rocks that come through the roof.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static readonly List<SpaceRock> rocks = new List<SpaceRock>();

        /// <summary>A place where a meteor can land. It starts out empty.</summary>
        static void Rock(float x, float z, float roof)
        {
            var root = Pivot("Space rock", stRoot, new Vector3(x, 0f, z));
            var model = Pivot("Model", root, Vector3.zero);
            model.localRotation = Quaternion.Euler(0f, rocks.Count * 67f, 0f);
            var rnd = new System.Random(400 + rocks.Count);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f, r = i == 0 ? 0f : 0.11f;
                Part(PrimitiveType.Sphere, "Lump", model, new Vector3(Mathf.Cos(a) * r, 0.17f + (i % 3 - 1) * 0.06f, Mathf.Sin(a) * r), Vector3.one * (i == 0 ? 0.36f : 0.17f + 0.1f * (float)rnd.NextDouble()), mRock);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + 0.4f;
                Box("Edge", model, new Vector3(Mathf.Cos(a) * 0.14f, 0.18f + (i % 2) * 0.09f, Mathf.Sin(a) * 0.14f), Vector3.one * 0.13f, mRock, 0.012f, new Vector3(i * 41f, i * 77f, i * 23f));
            }
            Merge(model);
            var rock = root.gameObject.AddComponent<SpaceRock>();
            rock.use = Use(root, Vector3.up * 0.25f, Interactable.Kind.Rock, rocks.Count, 2.8f);
            rock.model = model;
            rock.glow = Lamp("RockGlow", model, LightType.Point, Vector3.up * 0.45f, C(255, 120, 40), 1.6f, 3.6f);
            rock.glow.renderMode = LightRenderMode.Auto;
            rock.hot = model.GetComponentInChildren<Renderer>();
            rock.roof = roof;
            root.gameObject.SetActive(false);
            rocks.Add(rock);
        }

        // ---------------- Beds and bedside tables ----------------

        static void Pillow(Transform p, Vector3 at, float yaw, Material m) => Box("Pillow", p, at, new Vector3(0.6f, 0.16f, 0.4f), m, 0.075f, new Vector3(-16f, yaw, 0f));

        /// <summary>The head is against the wall (z = 0). It is bolted to the floor, for reasons.</summary>
        static void HotelBed(Vector3 at, float yaw, float w, Material cloth, bool pillows = true) => Prop("Bed", at, yaw, p =>
        {
            Box("Headboard", p, new Vector3(0f, 0.75f, -0.06f), new Vector3(w + 0.3f, 1.2f, 0.1f), cloth, 0.05f);
            for (int i = 0; i < 5; i++) for (int k = 0; k < 2; k++) Part(PrimitiveType.Sphere, "Button", p, new Vector3((i - 2) * (w + 0.1f) / 5f, 0.85f + k * 0.26f, -0.115f), Vector3.one * 0.04f, mBrass);
            Box("HeadTrim", p, new Vector3(0f, 1.36f, -0.06f), new Vector3(w + 0.36f, 0.05f, 0.13f), mBrass, 0.02f);
            Box("Frame", p, new Vector3(0f, 0.2f, -1.12f), new Vector3(w + 0.06f, 0.22f, 2.06f), mWood, 0.03f);
            Box("Mattress", p, new Vector3(0f, 0.43f, -1.1f), new Vector3(w, 0.28f, 2f), mSheet, 0.09f);
            Box("Cover", p, new Vector3(0f, 0.455f, -1.42f), new Vector3(w + 0.1f, 0.27f, 1.44f), cloth, 0.09f);
            Box("Fold", p, new Vector3(0f, 0.59f, -0.74f), new Vector3(w + 0.08f, 0.035f, 0.26f), mSheet, 0.015f);
            foreach (int k in Both)
            {
                if (pillows && (w > 1.3f || k < 0)) Pillow(p, new Vector3(w > 1.3f ? k * w / 4f : 0f, 0.65f, -0.34f), k * 4f, mSheet);
                Box("Strap", p, new Vector3(0f, 0.594f, -1.3f + k * 0.4f), new Vector3(w + 0.12f, 0.02f, 0.07f), mLeather, 0.008f); // for sleeping when the gravity is off
                Box("Bracket", p, new Vector3(k * (w / 2f + 0.06f), 0.06f, -1.8f), new Vector3(0.12f, 0.12f, 0.12f), mSteel, 0.02f);
                Bolt(p, new Vector3(k * (w / 2f + 0.09f), 0.12f, -1.8f), Vector3.up, 0.02f);
            }
            Solid("BedSolid", p, new Vector3(0f, 0.3f, -1.12f), new Vector3(w + 0.08f, 0.6f, 2.06f));
            Solid("HeadSolid", p, new Vector3(0f, 0.7f, -0.06f), new Vector3(w + 0.3f, 1.4f, 0.12f));
        });

        /// <summary>A heart, two and a half metres across, on a round platform with a neon rim.</summary>
        static void HeartBed(Vector3 at, float yaw)
        {
            Prop("Heart-shaped bed", at, yaw, p =>
            {
                Shape(MeshKit.Lathe("HeartPlinth", V(1.72f, 0), V(1.74f, 0.02f), V(1.74f, 0.13f), V(1.7f, 0.16f), V(0, 0.16f)), "Plinth", p, new Vector3(0f, 0f, -1.75f), mPink);
                void Heart(string n, float y, float h, float s, Material m)
                {
                    var t = Pivot(n, p, new Vector3(0f, y, -1.7f));
                    Box(n, t, new Vector3(0f, 0f, -0.05f), new Vector3(1.24f * s, h, 1.24f * s), m, Mathf.Min(0.09f, h * 0.45f), new Vector3(0f, 45f, 0f));
                    foreach (int k in Both) Shape(MeshKit.SmoothLathe($"Heart{h:0.00}{s:0.00}", V(0.52f * s, -h / 2f), V(0.62f * s, -h * 0.26f), V(0.62f * s, h * 0.26f), V(0.52f * s, h / 2f), V(0, h / 2f)), n, t, new Vector3(k * 0.44f * s, 0f, 0.39f * s), m);
                }
                Heart("Mattress", 0.32f, 0.34f, 1f, mVelvet);
                Heart("Cover", 0.5f, 0.12f, 0.97f, mSheet);
                Heart("Blanket", 0.555f, 0.1f, 0.78f, mPink);
                Pillow(p, new Vector3(-0.42f, 0.68f, -1.12f), 12f, mVelvet);
                Pillow(p, new Vector3(0.42f, 0.68f, -1.12f), -12f, mVelvet);
                Duck(p, new Vector3(-0.16f, 0.62f, -1.75f), 0.24f, 60f); // folded towels, but better
                Duck(p, new Vector3(0.16f, 0.62f, -1.75f), 0.24f, -60f);
                Box("Headboard", p, new Vector3(0f, 0.95f, -0.08f), new Vector3(3f, 1.6f, 0.12f), mVelvet, 0.05f);
                foreach (int k in Both) Shape(MeshKit.Torus(0.4f, 0.03f), "Trim", p, new Vector3(k * 0.36f, 1.2f, -0.16f), mBrass, FaceForward);
                Solid("HeartSolid", p, new Vector3(0f, 0.3f, -1.75f), new Vector3(2.1f, 0.6f, 2.1f));
                Solid("HeartHead", p, new Vector3(0f, 0.85f, -0.08f), new Vector3(3f, 1.7f, 0.14f));
            });
            var rim = Pivot("Bed neon", dressing, at);
            rim.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Neon(MeshKit.Torus(1.745f, 0.018f), rim, new Vector3(0f, 0.075f, -1.75f), mNeonPink);
        }

        static void Nightstand(Vector3 at, float yaw, Material m) => Prop("Bedside table", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 0.3f, -0.25f), new Vector3(0.5f, 0.56f, 0.44f), m, 0.03f, solid: true);
            Box("Top", p, new Vector3(0f, 0.59f, -0.25f), new Vector3(0.55f, 0.04f, 0.48f), mWood, 0.015f);
            for (int i = 0; i < 2; i++)
            {
                Box("Drawer", p, new Vector3(0f, 0.18f + i * 0.25f, -0.475f), new Vector3(0.43f, 0.21f, 0.02f), m, 0.01f);
                Part(PrimitiveType.Sphere, "Knob", p, new Vector3(0f, 0.18f + i * 0.25f, -0.5f), Vector3.one * 0.04f, mBrass);
            }
            Shape(MeshKit.SmoothLathe("BedLampFoot", V(0.08f, 0.005f), V(0.09f, 0.05f), V(0.03f, 0.14f), V(0.018f, 0.24f), V(0, 0.24f)), "LampFoot", p, new Vector3(0f, 0.61f, -0.22f), mBrass);
            Shape(MeshKit.Lathe("BedLampShade", V(0.16f, 0), V(0.165f, 0.01f), V(0.1f, 0.2f), V(0, 0.2f)), "Shade", p, new Vector3(0f, 0.82f, -0.22f), mYellow);
            Box("Book", p, new Vector3(0.12f, 0.63f, -0.4f), new Vector3(0.14f, 0.03f, 0.1f), mTeal, 0.006f, new Vector3(0f, 20f, 0f));
        });

        static void GuestWardrobe(Vector3 at, float yaw, Material m) => Prop("Wardrobe", at, yaw, p =>
        {
            Box("Body", p, new Vector3(0f, 1.1f, -0.32f), new Vector3(1.4f, 2.1f, 0.6f), m, 0.03f, solid: true);
            Box("Crown", p, new Vector3(0f, 2.19f, -0.33f), new Vector3(1.52f, 0.1f, 0.68f), mWood, 0.03f);
            foreach (int k in Both)
            {
                Box("Door", p, new Vector3(k * 0.345f, 1.12f, -0.63f), new Vector3(0.66f, 1.94f, 0.03f), m, 0.012f);
                Box("Inlay", p, new Vector3(k * 0.345f, 1.4f, -0.65f), new Vector3(0.46f, 1.1f, 0.012f), mWood, 0.004f);
                Rod("Handle", p, new Vector3(k * 0.06f, 0.95f, -0.68f), new Vector3(k * 0.06f, 1.2f, -0.68f), 0.013f, mBrass);
                Box("Foot", p, new Vector3(k * 0.6f, 0.025f, -0.32f), new Vector3(0.12f, 0.05f, 0.5f), mWood, 0.015f);
            }
        });

        /// <summary>A long low cupboard with the television on it.</summary>
        static void Television(Vector3 at, float yaw, Material m) => Prop("Television", at, yaw, p =>
        {
            Box("Dresser", p, new Vector3(0f, 0.4f, -0.27f), new Vector3(1.7f, 0.64f, 0.5f), m, 0.03f, solid: true);
            Box("Top", p, new Vector3(0f, 0.74f, -0.27f), new Vector3(1.76f, 0.04f, 0.54f), mWood, 0.015f);
            for (int i = 0; i < 6; i++)
            {
                var c = new Vector3(-0.56f + i % 3 * 0.56f, 0.25f + i / 3 * 0.3f, -0.53f);
                Box("Drawer", p, c, new Vector3(0.52f, 0.26f, 0.02f), m, 0.01f);
                Rod("Pull", p, c + new Vector3(-0.08f, 0f, -0.03f), c + new Vector3(0.08f, 0f, -0.03f), 0.011f, mBrass);
            }
            Box("Set", p, new Vector3(-0.1f, 1.08f, -0.27f), new Vector3(0.98f, 0.64f, 0.38f), mOrange, 0.08f);
            Box("Bezel", p, new Vector3(-0.18f, 1.09f, -0.465f), new Vector3(0.74f, 0.54f, 0.03f), mChar, 0.012f);
            Card("Picture", p, new Vector3(-0.18f, 1.09f, -0.483f), V(0.66f, 0.47f), Glow("HotelTv", Color.white, 0.8f, Tex("hotel_tv")), Vector3.zero);
            for (int i = 0; i < 3; i++) Shape(MeshKit.Lathe("TvKnob", V(0.035f, 0), V(0.03f, 0.03f), V(0, 0.032f)), "Knob", p, new Vector3(0.28f, 1.24f - i * 0.13f, -0.465f), mBrass, new Vector3(-90f, 0f, 0f));
            foreach (int k in Both)
            {
                Rod("Leg", p, new Vector3(k * 0.75f, 0f, -0.3f), new Vector3(k * 0.72f, 0.1f, -0.3f), 0.025f, mBrass);
                Rod("Aerial", p, new Vector3(-0.1f + k * 0.03f, 1.4f, -0.25f), new Vector3(-0.1f + k * 0.26f, 1.78f, -0.2f), 0.007f, mSteel);
            }
            Plant(p, new Vector3(0.64f, 0.76f, -0.27f), 0.6f);
        });

        /// <summary>A guest room's door that stays shut. `number` is a picture, `extra` hangs on the handle.</summary>
        static void GuestDoor(Vector3 at, float yaw, string number, string extra = null, Material paint = null) => Prop("Guest room door", at, yaw, p =>
        {
            var m = paint != null ? paint : mPlumPaint;
            Box("Slab", p, new Vector3(0f, 1.05f, -0.03f), new Vector3(0.92f, 2.08f, 0.05f), m, 0.012f);
            foreach (int k in Both)
            {
                Box("Jamb", p, new Vector3(k * 0.52f, 1.08f, -0.05f), new Vector3(0.12f, 2.18f, 0.1f), mWood, 0.02f);
                Box("Panel", p, new Vector3(0f, 1.05f + k * 0.5f, -0.06f), new Vector3(0.62f, 0.72f, 0.018f), m, 0.006f);
                Box("PanelIn", p, new Vector3(0f, 1.05f + k * 0.5f, -0.069f), new Vector3(0.5f, 0.6f, 0.012f), mWood, 0.004f);
            }
            Box("Lintel", p, new Vector3(0f, 2.2f, -0.05f), new Vector3(1.24f, 0.14f, 0.12f), mWood, 0.03f);
            Card("Number", p, new Vector3(0f, 1.7f, -0.082f), V(0.34f, 0.17f), Picture("door_" + number), Vector3.zero);
            Part(PrimitiveType.Sphere, "Peephole", p, new Vector3(0f, 1.5f, -0.076f), new Vector3(0.03f, 0.03f, 0.012f), mBrass);
            Part(PrimitiveType.Sphere, "Handle", p, new Vector3(0.38f, 1.02f, -0.11f), Vector3.one * 0.075f, mBrass);
            Rod("HandleStem", p, new Vector3(0.38f, 1.02f, -0.05f), new Vector3(0.38f, 1.02f, -0.11f), 0.016f, mBrass);
            if (extra != null) Card("Hanger", p, new Vector3(0.36f, 0.88f, -0.155f), V(0.17f, 0.35f), Picture(extra), new Vector3(-4f, 0f, 3f));
            Box("Mat", p, new Vector3(0f, 0.012f, -0.42f), new Vector3(0.8f, 0.022f, 0.44f), mLeather, 0.01f);
        });

        static void Curtains(Vector3 at, float yaw, float w, float h, Material m) => Prop("Curtains", at, yaw, p =>
        {
            Rod("Rail", p, new Vector3(-w / 2f - 0.3f, h + 0.1f, -0.16f), new Vector3(w / 2f + 0.3f, h + 0.1f, -0.16f), 0.03f, mBrass);
            foreach (int k in Both)
            {
                Part(PrimitiveType.Sphere, "Finial", p, new Vector3(k * (w / 2f + 0.34f), h + 0.1f, -0.16f), Vector3.one * 0.11f, mBrass);
                for (int i = 0; i < 4; i++) Shape(MeshKit.SmoothLathe($"Curtain{h:0.0}", V(0.1f, 0), V(0.09f, h * 0.3f), V(0.055f, h * 0.42f), V(0.09f, h * 0.7f), V(0.085f, h)), "Fold", p, new Vector3(k * (w / 2f + 0.22f - i * 0.13f), 0.05f, -0.16f), m);
                Shape(MeshKit.Torus(0.2f, 0.022f), "Tie", p, new Vector3(k * (w / 2f + 0.02f), 0.05f + h * 0.42f, -0.17f), mBrass, new Vector3(8f, 0f, 0f)).transform.localScale = new Vector3(1.2f, 1f, 0.45f);
            }
        });

        /// <summary>A brass key on a big plastic tag, lying flat, about 25 cm long. Along x.</summary>
        static void HotelKey(Transform p, Material metal, Material tag, float s = 1f)
        {
            var k = Pivot("HotelKey", p, Vector3.zero);
            k.localScale = Vector3.one * s;
            Shape(MeshKit.Torus(0.032f, 0.009f), "Bow", k, new Vector3(-0.01f, 0.014f, 0f), metal);
            Rod("Shank", k, new Vector3(0.02f, 0.014f, 0f), new Vector3(0.15f, 0.014f, 0f), 0.009f, metal);
            Box("Bit", k, new Vector3(0.13f, 0.014f, 0.024f), new Vector3(0.022f, 0.012f, 0.034f), metal, 0.003f);
            Box("Bit", k, new Vector3(0.1f, 0.014f, 0.019f), new Vector3(0.014f, 0.012f, 0.026f), metal, 0.003f);
            Shape(MeshKit.Torus(0.022f, 0.005f), "KeyRing", k, new Vector3(-0.055f, 0.016f, 0f), mSteel);
            Box("Tag", k, new Vector3(-0.125f, 0.014f, 0.012f), new Vector3(0.11f, 0.018f, 0.075f), tag, 0.008f, new Vector3(0f, 14f, 0f));
            Box("TagPaper", k, new Vector3(-0.125f, 0.0235f, 0.012f), new Vector3(0.078f, 0.004f, 0.045f), mPaper, 0.0015f, new Vector3(0f, 14f, 0f));
        }

        // ---------------- Bathrooms, laundry, boilers ----------------

        /// <summary>A bath with feet, full of foam. Long side along x.</summary>
        static void Bathtub(Vector3 at, float yaw) => Prop("Bathtub", at, yaw, p =>
        {
            var wide = new Vector3(1.75f, 1f, 1f);
            Shape(MeshKit.SmoothLathe("Tub", V(0.02f, 0.1f), V(0.3f, 0.1f), V(0.42f, 0.18f), V(0.47f, 0.4f), V(0.5f, 0.6f), V(0.54f, 0.64f), V(0.5f, 0.66f), V(0.46f, 0.6f), V(0.42f, 0.4f), V(0, 0.36f)), "Tub", p, Vector3.zero, mPink).transform.localScale = wide;
            Shape(MeshKit.Torus(0.52f, 0.03f), "Rim", p, new Vector3(0f, 0.645f, 0f), mBrass).transform.localScale = wide;
            foreach (int k in Both)
            {
                foreach (int j in Both) Shape(MeshKit.SmoothLathe("ClawFoot", V(0.07f, 0f), V(0.075f, 0.03f), V(0.035f, 0.08f), V(0.05f, 0.18f)), "Foot", p, new Vector3(k * 0.5f, 0f, j * 0.24f), mBrass);
                Handwheel(p, new Vector3(-0.94f, 0.62f, k * 0.1f), 0.04f, Vector3.right, k > 0 ? mTeal : mRedPaint);
            }
            var rnd = new System.Random(3);
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.4f, r = 0.4f * Mathf.Sqrt(i / 34f);
                Part(PrimitiveType.Sphere, "Foam", p, new Vector3(Mathf.Cos(a) * r * 1.7f, 0.58f + 0.07f * (float)rnd.NextDouble(), Mathf.Sin(a) * r), Vector3.one * (0.14f + 0.12f * (float)rnd.NextDouble()), mEye);
            }
            Duck(p, new Vector3(0.24f, 0.68f, 0.04f), 0.26f, 200f);
            Shape(MeshKit.Tube("BathTap", 0.026f, new Vector3(-0.98f, 0f, 0f), new Vector3(-0.98f, 0.8f, 0f), new Vector3(-0.9f, 0.96f, 0f), new Vector3(-0.72f, 0.9f, 0f), new Vector3(-0.7f, 0.8f, 0f)), "Tap", p, Vector3.zero, mBrass);
            Solid("TubSolid", p, new Vector3(0f, 0.34f, 0f), new Vector3(1.9f, 0.68f, 1.05f));
        });

        /// <summary>`open`: leaves out the glass door, because somebody else brings that.</summary>
        static void WashingMachine(Vector3 at, float yaw, bool open = false) => Prop("Washing machine", at, yaw, p =>
        {
            Box("Case", p, new Vector3(0f, 0.46f, -0.35f), new Vector3(0.72f, 0.92f, 0.64f), mHelmet, 0.03f, solid: true);
            Card("Front", p, new Vector3(0f, 0.46f, -0.673f), V(0.7f, 0.9f), Picture("washer", 0.6f), Vector3.zero);
            Shape(MeshKit.Disc(0.2f), "Drum", p, new Vector3(0f, 0.4f, -0.677f), mPupil, new Vector3(-90f, 0f, 0f));
            Shape(MeshKit.Torus(0.22f, 0.03f), "Ring", p, new Vector3(0f, 0.4f, -0.68f), mSteel, FaceForward);
            if (!open) WasherDoor(p, new Vector3(0f, 0.4f, -0.68f));
            Box("Top", p, new Vector3(0f, 0.935f, -0.35f), new Vector3(0.74f, 0.03f, 0.68f), mSteel, 0.01f);
            foreach (int k in Both) Box("Foot", p, new Vector3(k * 0.28f, 0.01f, -0.6f), new Vector3(0.08f, 0.04f, 0.08f), mRubber, 0.01f);
        });

        static void WasherDoor(Transform p, Vector3 at)
        {
            Shape(MeshKit.SmoothLathe("WasherGlass", V(0.2f, 0), V(0.16f, 0.05f), V(0.08f, 0.075f), V(0, 0.08f)), "Glass", p, at, mVisor, new Vector3(-90f, 0f, 0f));
            Shape(MeshKit.Torus(0.2f, 0.018f), "GlassRing", p, at + Vector3.back * 0.012f, mChrome, FaceForward);
            Box("Latch", p, at + new Vector3(0.23f, 0f, -0.02f), new Vector3(0.05f, 0.1f, 0.04f), mChar, 0.012f);
        }

        static void LaundryBasket(Vector3 at, float yaw, int seed) => Loose(Prop("Laundry basket", at, yaw, p =>
        {
            Shape(MeshKit.Loft("BasketBody", 5f, new MeshKit.Section(0f, 0.02f, 0.02f, 0f), new MeshKit.Section(0f, 0.36f, 0.24f, 0f), new MeshKit.Section(0.5f, 0.44f, 0.3f, 0f), new MeshKit.Section(0.52f, 0.46f, 0.32f, 0f), new MeshKit.Section(0.54f, 0.4f, 0.27f, 0f), new MeshKit.Section(0.4f, 0.02f, 0.02f, 0f)), "Basket", p, new Vector3(0f, 0.12f, 0f), mWood, new Vector3(-90f, 0f, 0f));
            foreach (int k in Both) foreach (int j in Both) Part(PrimitiveType.Sphere, "Wheel", p, new Vector3(k * 0.28f, 0.06f, j * 0.17f), Vector3.one * 0.12f, mRubber);
            Material[] cloth = { mSheet, mAqua, mPink, mVelvet };
            for (int i = 0; i < 7; i++) Box("Washing", p, new Vector3((i % 3 - 1) * 0.2f, 0.66f + i % 2 * 0.07f, (i / 3 - 1) * 0.12f), new Vector3(0.34f, 0.16f, 0.28f), cloth[(i + seed) % 4], 0.075f, new Vector3(i * 17f % 24f - 12f, i * 47f, i * 13f % 20f - 10f));
            Solid("BasketSolid", p, new Vector3(0f, 0.36f, 0f), new Vector3(0.84f, 0.72f, 0.58f));
        }));

        static void IroningBoard(Vector3 at, float yaw) => Loose(Prop("Ironing board", at, yaw, p =>
        {
            Shape(MeshKit.Loft("IronBoard", 3f, new MeshKit.Section(-0.75f, 0.02f, 0.02f, 0f), new MeshKit.Section(-0.68f, 0.12f, 0.025f, 0f), new MeshKit.Section(-0.35f, 0.2f, 0.025f, 0f), new MeshKit.Section(0.5f, 0.2f, 0.025f, 0f), new MeshKit.Section(0.52f, 0.02f, 0.02f, 0f)), "Board", p, new Vector3(0f, 0.9f, 0f), mAqua);
            foreach (int k in Both)
            {
                Rod("Leg", p, new Vector3(k * 0.06f, 0f, k * 0.5f), new Vector3(k * 0.06f, 0.88f, k * -0.35f), 0.018f, mSteel);
                Rod("Foot", p, new Vector3(-0.2f, 0.02f, k * 0.5f), new Vector3(0.2f, 0.02f, k * 0.5f), 0.018f, mSteel);
            }
            Shape(MeshKit.Loft("IronSole", 2.6f, new MeshKit.Section(-0.14f, 0.01f, 0.01f, 0f), new MeshKit.Section(-0.08f, 0.05f, 0.03f, 0.01f), new MeshKit.Section(0.08f, 0.06f, 0.045f, 0.02f), new MeshKit.Section(0.1f, 0.01f, 0.01f, 0.02f)), "Iron", p, new Vector3(0f, 0.965f, 0.3f), mOrange);
            Shape(MeshKit.Tube("IronGrip", 0.014f, new Vector3(0f, 0.04f, -0.05f), new Vector3(0f, 0.1f, -0.03f), new Vector3(0f, 0.1f, 0.06f), new Vector3(0f, 0.05f, 0.08f)), "Grip", p, new Vector3(0f, 0.97f, 0.3f), mChar);
            Solid("BoardSolid", p, new Vector3(0f, 0.5f, 0f), new Vector3(0.4f, 1f, 1.2f));
        }));

        /// <summary>Sheets on a line along x, `w` long, hung at `at`. Walk right through them.</summary>
        static void WashingLine(Vector3 at, float yaw, float w, float up) => Prop("Washing line", at, yaw, p =>
        {
            Shape(MeshKit.Tube($"Line{w:0.0}", 0.01f, new Vector3(-w / 2f, 0f, 0f), new Vector3(0f, -0.08f, 0f), new Vector3(w / 2f, 0f, 0f)), "Line", p, Vector3.zero, mPaper);
            foreach (int k in Both) Rod("Post", p, new Vector3(k * w / 2f, 0f, 0f), new Vector3(k * w / 2f, up, 0f), 0.02f, mBrass);
            Material[] cloth = { mSheet, mAqua, mSheet, mPink, mSheet, mVelvet2 };
            int n = Mathf.RoundToInt(w / 0.85f);
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2f + (i + 0.5f) * w / n, len = i % 2 == 0 ? 1.15f : 0.7f;
                for (int j = 0; j < 3; j++) Box("Sheet", p, new Vector3(x + (j - 1) * 0.22f, -len / 2f - 0.07f, (j % 2 - 0.5f) * 0.03f), new Vector3(0.25f, len, 0.025f), cloth[i % 6], 0.012f, new Vector3(0f, (j - 1) * 9f, 0f));
                foreach (int k in Both) Box("Peg", p, new Vector3(x + k * 0.24f, -0.06f, 0f), new Vector3(0.025f, 0.1f, 0.04f), mWood, 0.006f);
            }
        });

        /// <summary>The boiler, 3.5 m tall with a fire door at -Z. `at` is the middle of its wall side; `h` is the ceiling its pipes go into.</summary>
        static void BigBoiler(Vector3 at, float yaw, float h) => Prop("Big boiler", at, yaw, p =>
        {
            var c = new Vector3(0f, 0f, -1.35f);
            Shape(MeshKit.SmoothLathe("BoilerTank", V(1.05f, 0.24f), V(1.18f, 0.4f), V(1.2f, 1.6f), V(1.18f, 2.8f), V(0.98f, 3.2f), V(0.5f, 3.42f), V(0, 3.46f)), "Tank", p, c, mRedPaint);
            Shape(MeshKit.Lathe("BoilerFoot", V(1.1f, 0), V(1.12f, 0.24f), V(0.9f, 0.26f)), "Foot", p, c, mChar);
            foreach (float y in new[] { 0.62f, 1.7f, 2.72f })
            {
                Shape(MeshKit.Lathe("BoilerBand", V(1.19f, 0), V(1.23f, 0.02f), V(1.23f, 0.12f), V(1.19f, 0.14f)), "Band", p, c + Vector3.up * y, mBrass);
                for (int i = 0; i < 18; i++) { var d = Quaternion.Euler(0f, i * 20f, 0f) * Vector3.forward; Bolt(p, c + d * 1.23f + Vector3.up * (y + 0.07f), d, 0.025f); }
            }
            Shape(MeshKit.Lathe("FireDoor", V(0.3f, 0f), V(0.3f, 0.035f), V(0.275f, 0.05f), V(0.23f, 0.05f), V(0.22f, 0.02f), V(0, 0.02f)), "Door", p, c + new Vector3(0f, 1.18f, -1.17f), mSteel, new Vector3(-90f, 0f, 0f)).transform.localScale = new Vector3(1.35f, 1f, 1.35f);
            for (int i = 0; i < 6; i++) Rod("Bar", p, c + new Vector3(-0.2f + i * 0.08f, 1.0f, -1.235f), c + new Vector3(-0.2f + i * 0.08f, 1.36f, -1.235f), 0.014f, mChar);
            Dial(p, c + new Vector3(-0.34f, 2.15f, -1.17f), 0.17f, new Vector3(-0.25f, 0f, -1f));
            Dial(p, c + new Vector3(0.1f, 2.25f, -1.2f), 0.13f, Vector3.back);
            Dial(p, c + new Vector3(0.44f, 2.12f, -1.13f), 0.1f, new Vector3(0.35f, 0f, -1f));
            Handwheel(p, c + new Vector3(0.7f, 1.3f, -1.05f), 0.19f, new Vector3(0.6f, 0f, -1f), mYellow);
            Shape(MeshKit.Tube($"BoilerPipe{h:0.0}", 0.13f, new Vector3(1.05f, 0.7f, 0f), new Vector3(1.6f, 0.7f, 0f), new Vector3(1.7f, 0.9f, 0f), new Vector3(1.7f, h - 1f, 0f), new Vector3(1.7f, h - 0.1f, 0f)), "Pipe", p, c, mTeal);
            Shape(MeshKit.Tube($"BoilerPipeB{h:0.0}", 0.1f, new Vector3(-1.05f, 1.2f, 0f), new Vector3(-1.5f, 1.2f, 0f), new Vector3(-1.62f, 1.4f, 0f), new Vector3(-1.62f, h - 1f, 0f), new Vector3(-1.62f, h - 0.1f, 0f)), "Pipe", p, c, mBrass);
            foreach (float y in new[] { 1.4f, 2.6f, 3.8f }) { Shape(MeshKit.Torus(0.135f, 0.025f), "Collar", p, c + new Vector3(1.7f, y, 0f), mBrass); Shape(MeshKit.Torus(0.105f, 0.02f), "Collar", p, c + new Vector3(-1.62f, y, 0f), mChar); }
            Solid("BoilerSolid", p, c + new Vector3(0f, 1.6f, 0f), new Vector3(1.9f, 3.2f, 1.9f));
            Solid("BoilerSolid", p, c + new Vector3(0f, 1.6f, 0f), new Vector3(1.9f, 3.2f, 1.9f)).transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            Solid("BoilerLid", p, c + new Vector3(0f, 3.3f, 0f), new Vector3(1.2f, 0.28f, 1.2f));
        });

        // ---------------- The shuttle bay and the shop ----------------

        /// <summary>A luggage belt that stopped with everything still on it. `w` long, along x, 2 m across.</summary>
        static void Carousel(Vector3 at, float yaw, float w) => Prop("Luggage belt", at, yaw, p =>
        {
            void Oval(string n, float r, float y, float h, Material m)
            {
                Box(n, p, new Vector3(0f, y + h / 2f, 0f), new Vector3(w - 2f, h, r * 2f), m, 0.004f);
                foreach (int k in Both) Shape(MeshKit.Lathe($"{n}End{r:0.00}{h:0.00}", V(r, 0), V(r, h), V(0, h)), n, p, new Vector3(k * (w / 2f - 1f), y, 0f), m);
            }
            Oval("Base", 1f, 0f, 0.34f, mPlumPaint);
            Oval("Rail", 1.04f, 0.3f, 0.05f, mBrass);
            Oval("Belt", 0.96f, 0.34f, 0.04f, mRubber);
            Oval("Island", 0.36f, 0.36f, 0.34f, mPlumPaint);
            Oval("IslandTop", 0.4f, 0.7f, 0.04f, mBrass);
            int n2 = Mathf.RoundToInt((w - 2f) / 0.4f);
            foreach (int k in Both)
            {
                for (int i = 0; i <= n2; i++) Box("Slat", p, new Vector3(-(w - 2f) / 2f + i * 0.4f, 0.384f, k * 0.66f), new Vector3(0.02f, 0.01f, 0.58f), mSteel, 0.003f, new Vector3(0f, k * 14f, 0f));
                Card("SignPrint", p, new Vector3(0f, 2.05f, k * 0.053f), V(1.24f, 0.34f), Picture("sign_luggage"), new Vector3(0f, k > 0 ? 180f : 0f, 0f));
                Solid("BeltEnd", p, new Vector3(k * (w / 2f - 0.7f), 0.19f, 0f), new Vector3(1.2f, 0.38f, 1.5f));
            }
            Rod("SignPole", p, new Vector3(0f, 0.7f, 0f), new Vector3(0f, 1.9f, 0f), 0.04f, mBrass);
            Box("Sign", p, new Vector3(0f, 2.05f, 0f), new Vector3(1.3f, 0.4f, 0.1f), mChar, 0.03f);
            Solid("BeltSolid", p, new Vector3(0f, 0.19f, 0f), new Vector3(w - 2f, 0.38f, 2f));
            Solid("IslandSolid", p, new Vector3(0f, 0.5f, 0f), new Vector3(w - 1.2f, 0.5f, 0.74f));
        });

        /// <summary>A cuddly toy: a bear, more or less. Sits facing -Z.</summary>
        static void Teddy(Transform parent, Vector3 at, float yaw, float s, Material fur, Material belly)
        {
            var p = Pivot("Teddy", parent, at);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            p.localScale = Vector3.one * s;
            Part(PrimitiveType.Sphere, "Body", p, new Vector3(0f, 0.17f, 0f), new Vector3(0.32f, 0.34f, 0.28f), fur);
            Part(PrimitiveType.Sphere, "Belly", p, new Vector3(0f, 0.17f, -0.06f), new Vector3(0.22f, 0.24f, 0.2f), belly);
            Part(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 0.42f, -0.01f), new Vector3(0.28f, 0.25f, 0.25f), fur);
            Part(PrimitiveType.Sphere, "Snout", p, new Vector3(0f, 0.39f, -0.12f), new Vector3(0.12f, 0.09f, 0.09f), belly);
            Part(PrimitiveType.Sphere, "Nose", p, new Vector3(0f, 0.41f, -0.165f), new Vector3(0.045f, 0.03f, 0.025f), mPupil);
            foreach (int k in Both)
            {
                Part(PrimitiveType.Sphere, "Ear", p, new Vector3(k * 0.11f, 0.53f, 0f), new Vector3(0.1f, 0.1f, 0.06f), fur);
                Part(PrimitiveType.Sphere, "Eye", p, new Vector3(k * 0.055f, 0.455f, -0.115f), Vector3.one * 0.028f, mPupil);
                Shape(MeshKit.Capsule(0.05f, 0.2f), "Arm", p, new Vector3(k * 0.17f, 0.22f, -0.07f), fur, new Vector3(50f, 0f, k * 30f));
                Shape(MeshKit.Capsule(0.06f, 0.2f), "Leg", p, new Vector3(k * 0.1f, 0.06f, -0.15f), fur, new Vector3(82f, k * -18f, 0f));
                Part(PrimitiveType.Sphere, "Sole", p, new Vector3(k * 0.128f, 0.06f, -0.25f), new Vector3(0.08f, 0.08f, 0.02f), belly);
            }
        }

        static void ToyShelf(Vector3 at, float yaw, float w) => Prop("Shelf of cuddly toys", at, yaw, p =>
        {
            foreach (int k in Both) Box("Side", p, new Vector3(k * w / 2f, 0.95f, -0.25f), new Vector3(0.06f, 1.9f, 0.5f), mTeal, 0.02f);
            Box("Back", p, new Vector3(0f, 0.95f, -0.02f), new Vector3(w, 1.9f, 0.03f), mOrange, 0.01f);
            Material[] fur = { mWood, mPink, mTeal, mYellow, mPlumPaint, mLeaf, mOrange };
            for (int s = 0; s < 3; s++)
            {
                float y = 0.14f + s * 0.62f;
                Box("Shelf", p, new Vector3(0f, y, -0.25f), new Vector3(w, 0.05f, 0.5f), mWood, 0.015f);
                Box("Edge", p, new Vector3(0f, y, -0.505f), new Vector3(w, 0.07f, 0.02f), mBrass, 0.006f);
                int n = Mathf.RoundToInt(w / 0.46f);
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2f + (i + 0.5f) * w / n;
                    if ((i + s) % 4 == 3) Duck(p, new Vector3(x, y + 0.025f, -0.27f), 0.42f, 0f);
                    else Teddy(p, new Vector3(x, y + 0.025f, -0.22f), i * 23f % 30f - 15f, 0.82f, fur[(i * 2 + s * 3) % 7], mPaper);
                }
            }
            Solid("ToySolid", p, new Vector3(0f, 0.95f, -0.25f), new Vector3(w, 1.9f, 0.5f));
        });

        static void PostcardRack(Vector3 at, float yaw) => Loose(Prop("Postcard stand", at, yaw, p =>
        {
            Shape(MeshKit.Lathe("RackFoot", V(0.26f, 0), V(0.25f, 0.03f), V(0.03f, 0.06f), V(0.025f, 1.75f), V(0, 1.76f)), "Foot", p, Vector3.zero, mChar);
            for (int f = 0; f < 4; f++)
            {
                var side = Pivot("Side", p, Vector3.zero);
                side.localRotation = Quaternion.Euler(0f, f * 90f, 0f);
                for (int j = 0; j < 3; j++)
                {
                    Card("Cards", side, new Vector3(0f, 0.72f + j * 0.42f, -0.2f), V(0.42f, 0.28f), Picture("postcards"), new Vector3(8f, 0f, 0f));
                    Box("Lip", side, new Vector3(0f, 0.57f + j * 0.42f, -0.22f), new Vector3(0.44f, 0.05f, 0.03f), mSteel, 0.008f);
                    foreach (int k in Both) Rod("Wire", side, new Vector3(k * 0.21f, 0.55f + j * 0.42f, -0.21f), new Vector3(k * 0.21f, 0.88f + j * 0.42f, -0.17f), 0.006f, mSteel);
                }
            }
            Solid("RackSolid", p, new Vector3(0f, 0.9f, 0f), new Vector3(0.44f, 1.8f, 0.44f));
        }));

        /// <summary>A glass ball with a tiny hotel in it. The snow falls upwards.</summary>
        static void SnowGlobe(Transform p, Vector3 at, Material m)
        {
            Shape(MeshKit.Lathe("GlobeFoot", V(0.09f, 0), V(0.075f, 0.05f), V(0, 0.05f)), "GlobeFoot", p, at, mWood);
            Box("TinyHotel", p, at + new Vector3(0f, 0.09f, 0f), new Vector3(0.05f, 0.08f, 0.04f), m, 0.006f);
            for (int i = 0; i < 6; i++) Part(PrimitiveType.Sphere, "Snow", p, at + new Vector3(Mathf.Cos(i * 1.9f) * 0.045f, 0.09f + i * 0.014f, Mathf.Sin(i * 1.9f) * 0.045f), Vector3.one * 0.012f, mEye);
            Part(PrimitiveType.Sphere, "Globe", p, at + new Vector3(0f, 0.12f, 0f), Vector3.one * 0.17f, mBubble).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void Balloons(Vector3 at, float up) => Prop("Balloons", at, 0f, p =>
        {
            Box("Weight", p, new Vector3(0f, 0.06f, 0f), new Vector3(0.18f, 0.12f, 0.18f), mChar, 0.02f);
            Material[] m = { mRedPaint, mYellow, mTeal, mPink, mOrange };
            for (int i = 0; i < 5; i++)
            {
                var top = new Vector3(Mathf.Cos(i * 1.257f) * 0.24f, up - 0.3f + i % 2 * 0.2f, Mathf.Sin(i * 1.257f) * 0.24f);
                Rod("String", p, new Vector3(0f, 0.1f, 0f), top + Vector3.down * 0.18f, 0.004f, mPaper);
                Shape(MeshKit.SmoothLathe("Balloon", V(0.02f, -0.19f), V(0.09f, -0.12f), V(0.15f, 0.02f), V(0.12f, 0.14f), V(0, 0.19f)), "Balloon", p, top, m[i]);
            }
        });
    }
}
