using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The small stuff: knobs, bolts, dials, ducks, and what's trying to get out of the crates.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static void Bolt(Transform p, Vector3 at, Vector3 normal, float r = 0.02f) =>
            Shape(MeshKit.Lathe($"Bolt_{r:0.###}", V(r, 0), V(r, r * 0.5f), V(r * 0.7f, r * 0.75f), V(0, r * 0.75f)), "Bolt", p, at, mSteel, Facing(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up));

        static void Dial(Transform p, Vector3 at, float r, Vector3 normal)
        {
            normal.Normalize();
            Shape(MeshKit.Lathe($"DialCup_{r:0.###}", V(r * 0.8f, -r * 0.5f), V(r * 1.12f, 0), V(r * 1.12f, r * 0.35f), V(r, r * 0.35f), V(r, r * 0.2f)), "DialCup", p, at, mBrass, Facing(normal, Vector3.up));
            Badge("Dial", p, at + normal * (r * 0.22f), r, Picture("gauge"), normal, Vector3.up);
        }

        static void Handwheel(Transform p, Vector3 at, float r, Vector3 normal, Material m)
        {
            var w = Pivot("Handwheel", p, at);
            w.localRotation = Quaternion.Euler(Facing(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up));
            Shape(MeshKit.Torus(r, r * 0.13f), "Rim", w, Vector3.zero, m);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI / 3f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                Rod("Spoke", w, -d, d, r * 0.08f, m);
            }
            Rod("Stem", w, Vector3.down * (r * 0.7f), Vector3.up * (r * 0.15f), r * 0.16f, mSteel);
        }

        static void Duck(Transform p, Vector3 at, float s, float yaw)
        {
            var d = Pivot("Duck", p, at);
            d.localRotation = Quaternion.Euler(0f, yaw, 0f);
            d.localScale = Vector3.one * s;
            Part(PrimitiveType.Sphere, "Body", d, new Vector3(0f, 0.3f, 0f), new Vector3(0.75f, 0.6f, 1f), mDuck);
            Part(PrimitiveType.Sphere, "Head", d, new Vector3(0f, 0.78f, 0.25f), Vector3.one * 0.56f, mDuck);
            Part(PrimitiveType.Sphere, "Tail", d, new Vector3(0f, 0.48f, -0.47f), new Vector3(0.3f, 0.2f, 0.32f), mDuck).transform.localRotation = Quaternion.Euler(35f, 0f, 0f);
            Part(PrimitiveType.Sphere, "Bill", d, new Vector3(0f, 0.73f, 0.55f), new Vector3(0.28f, 0.1f, 0.26f), mOrange);
            foreach (int k in new[] { -1, 1 })
            {
                Part(PrimitiveType.Sphere, "Wing", d, new Vector3(k * 0.35f, 0.34f, -0.06f), new Vector3(0.14f, 0.36f, 0.56f), mDuck);
                Part(PrimitiveType.Sphere, "Eye", d, new Vector3(k * 0.15f, 0.87f, 0.46f), Vector3.one * 0.09f, mPupil);
            }
        }

        static void Mug(Transform p, Vector3 at, Material m, float yaw)
        {
            var g = Pivot("Mug", p, at);
            g.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Shape(MeshKit.Lathe("Mug", V(0, 0), V(0.045f, 0), V(0.047f, 0.11f), V(0.041f, 0.11f), V(0.04f, 0.09f)), "Cup", g, Vector3.zero, m);
            Shape(MeshKit.Disc(0.041f), "Coffee", g, new Vector3(0f, 0.092f, 0f), mLeather);
            Shape(MeshKit.Tube("MugEar", 0.008f, new Vector3(0.044f, 0.09f, 0f), new Vector3(0.08f, 0.085f, 0f), new Vector3(0.08f, 0.035f, 0f), new Vector3(0.044f, 0.028f, 0f)), "Ear", g, Vector3.zero, m);
        }

        /// <summary>Edge rails and latches for every crate, plus whatever is trying to get out.</summary>
        static void CrateDetails(Transform crate, string name, Vector3 size)
        {
            const float w = 0.05f, o = 0.012f;
            float x = size.x / 2f - w / 2f + o, z = size.z / 2f - w / 2f + o;
            foreach (int a in new[] { -1, 1 })
            foreach (int b in new[] { -1, 1 })
            {
                Box("RailY", crate, new Vector3(a * x, size.y / 2f, b * z), new Vector3(w, size.y - 0.15f, w), mSteel, 0.012f);
                float y = b < 0 ? w / 2f : size.y - w / 2f + o;
                Box("RailX", crate, new Vector3(0f, y, a * z), new Vector3(size.x - 0.15f, w, w), mSteel, 0.012f);
                Box("RailZ", crate, new Vector3(a * x, y, 0f), new Vector3(w, w, size.z - 0.15f), mSteel, 0.012f);
                // Latches holding the lid on
                Box("Latch", crate, new Vector3(b * size.x * 0.28f, size.y - 0.075f, a * (size.z / 2f + 0.014f)), new Vector3(0.09f, 0.13f, 0.03f), mYellow, 0.01f);
                Box("LatchPin", crate, new Vector3(b * size.x * 0.28f, size.y - 0.1f, a * (size.z / 2f + 0.032f)), new Vector3(0.05f, 0.03f, 0.02f), mSteel, 0.006f);
            }

            if (name == "Crate_A") // noodles have started to escape
                for (int i = 0; i < 5; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f, d = 0.3f + 0.13f * (i * 3 % 5);
                    Shape(MeshKit.Tube($"Noodle{i}", 0.016f, new Vector3(0f, 0.02f, 0.05f), new Vector3(0f, 0.035f, -0.025f), new Vector3(0.03f * s, -d * 0.35f, -0.04f), new Vector3(-0.035f * s, -d * 0.7f, -0.035f), new Vector3(0.02f * s, -d, -0.04f)), "Noodle", crate, new Vector3(-0.35f + i * 0.062f, size.y, -size.z / 2f), mNoodle);
                }

            if (name == "Crate_C_Top") // the plants are doing well
            {
                var leaf = MeshKit.Loft("Leaf", 2f, new MeshKit.Section(0, 0.02f, 0.01f, 0), new MeshKit.Section(0.4f, 0.1f, 0.012f, 0.16f), new MeshKit.Section(1.0f, 0.01f, 0.008f, 0.1f));
                for (int i = 0; i < 7; i++)
                    Squash(Shape(leaf, "Leaf", crate, new Vector3(0.52f, size.y - 0.01f, -0.6f), mLeaf, new Vector3(-28f - i % 3 * 16f, 40f + i * 47f, 0f)), 0.75f, 0.6f, 0.3f + 0.05f * (i % 4));
                Shape(MeshKit.Tube("Vine", 0.013f, new Vector3(0.5f, size.y + 0.02f, -0.62f), new Vector3(0.52f, size.y + 0.02f, -0.79f), new Vector3(0.56f, size.y - 0.3f, -0.79f), new Vector3(0.5f, size.y - 0.62f, -0.785f), new Vector3(0.57f, size.y - 0.95f, -0.79f)), "Vine", crate, Vector3.zero, mLeaf);
                for (int i = 0; i < 6; i++)
                    Squash(Shape(leaf, "VineLeaf", crate, new Vector3(0.54f, size.y - 0.15f - i * 0.14f, -0.79f), mLeaf, new Vector3(35f, i % 2 == 0 ? 110f : -110f, 0f)), 0.55f, 0.5f, 0.17f);
            }

            if (name == "Crate_C") // whatever is in here, it is awake
            {
                float face = -size.z / 2f;
                var link = MeshKit.Torus(0.042f, 0.0125f);
                for (int i = 0; i < 44; i++)
                {
                    float k = i / 43f * 2f - 1f;
                    var go = Shape(link, "Chain", crate, new Vector3(k * 1.44f, 1.7f - 0.13f * (1f - k * k), face - 0.035f), mSteel, new Vector3(i % 2 == 0 ? 90f : 35f, 0f, 0f));
                    Squash(go, 1.25f, 1f, 0.85f);
                }
                Box("Padlock", crate, new Vector3(0f, 1.47f, face - 0.06f), new Vector3(0.2f, 0.17f, 0.075f), mBrass, 0.025f);
                Shape(MeshKit.Tube("Shackle", 0.017f, new Vector3(-0.062f, 0.07f, 0f), new Vector3(-0.06f, 0.15f, 0f), new Vector3(0f, 0.19f, 0f), new Vector3(0.06f, 0.15f, 0f), new Vector3(0.062f, 0.07f, 0f)), "Shackle", crate, new Vector3(0f, 1.47f, face - 0.06f), mSteel);
                Box("Keyhole", crate, new Vector3(0f, 1.46f, face - 0.099f), new Vector3(0.022f, 0.05f, 0.006f), mRubber, 0.002f);

                var vent = Pivot("Vent", crate, new Vector3(0.85f, 0.34f, face));
                Box("VentDark", vent, new Vector3(0f, 0f, -0.004f), new Vector3(0.6f, 0.26f, 0.02f), mRubber, 0.006f);
                foreach (int k in new[] { -1, 1 })
                {
                    Box("VentSide", vent, new Vector3(k * 0.31f, 0f, -0.025f), new Vector3(0.05f, 0.32f, 0.06f), mChar, 0.015f);
                    Box("VentEdge", vent, new Vector3(0f, k * 0.145f, -0.025f), new Vector3(0.66f, 0.05f, 0.06f), mChar, 0.015f);
                }
                for (int i = 0; i < 3; i++) Box("Bar", vent, new Vector3(-0.2f + i * 0.2f, 0f, -0.045f), new Vector3(0.022f, 0.27f, 0.02f), mSteel, 0.006f);
            }
        }
    }
}
