using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>The four janitors the box monsters sell: a cactus, a cat, a slice of toast and a jelly.</summary>
    public static partial class PrototypeSetup
    {
        const int Cactus = 8, Cat = 9, Toast = 10, Jelly = 11;
        static Material mJelly, mJellyDeep, mPetal, mTerracotta, mCrumb, mButter, mCatEye;

        static void LoadFacePaint()
        {
            mPetal = Paint("Petal", C(246, 106, 150), 0f, 0.5f);
            mTerracotta = Paint("Terracotta", C(196, 98, 58), 0f, 0.25f, "wear");
            mCrumb = Paint("Crumb", C(246, 214, 150), 0f, 0.2f, "wear");
            mButter = Paint("Butter", C(255, 226, 110), 0f, 0.75f);
            mCatEye = Paint("CatEye", C(150, 214, 60), 0f, 0.85f);
            mJellyDeep = Paint("JellyDeep", C(96, 30, 130), 0f, 0.7f);
            mJelly = MakeMaterial("JellySkin", Shader.Find("Standard"));
            mJelly.CopyPropertiesFromMaterial(mBubble);
            mJelly.color = new Color(0.62f, 0.22f, 0.86f, 0.55f);
            mJelly.renderQueue = 2985; // behind the helmet's bubble
        }

        static void Smile(string key, Transform f, float w, float y, float z, float dip, float r, float curve = 0.012f) =>
            Shape(MeshKit.Tube(key, r, new Vector3(-w, y, z - curve), new Vector3(-w * 0.5f, y - dip, z), new Vector3(w * 0.5f, y - dip, z), new Vector3(w, y, z - curve)), "Mouth", f, Vector3.zero, mPupil);

        static void Brow(JanitorRig rig, Transform f, Vector3 at, float length, float tilt, Material m, float yaw = 0f) =>
            rig.brows.Add(Shape(MeshKit.Capsule(0.0095f, length), "Brow", f, at, m, new Vector3(0f, yaw, 90f + tilt)).transform);

        /// <summary>Spike: a cactus in a plant pot. He waters himself at work.</summary>
        static void BuildCactus(Transform f, JanitorRig rig)
        {
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, f, p, s, m);
            Material skin = mSkin[Cactus], dark = mHair[Cactus];
            // Pot, soil and gravel
            Shape(MeshKit.Lathe("FacePot", V(0, -0.245f), V(0.082f, -0.245f), V(0.118f, -0.165f), V(0.13f, -0.165f), V(0.13f, -0.128f), V(0.112f, -0.128f), V(0.108f, -0.14f), V(0, -0.14f)), "Pot", f, Vector3.zero, mTerracotta);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 2.4f, r = 0.088f + 0.016f * (i % 2);
                Ball("Pebble", new Vector3(Mathf.Cos(a) * r, -0.138f, Mathf.Sin(a) * r), Vector3.one * (0.018f + i % 3 * 0.005f), i % 4 == 0 ? mShell : mGravel);
            }
            // Ribbed body: one fat pillar with thirteen ribs round it
            Ball("Core", new Vector3(0f, 0.02f, -0.012f), new Vector3(0.27f, 0.36f, 0.27f), dark);
            const int ribs = 13;
            for (int i = 0; i < ribs; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / ribs - Mathf.PI / 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var rib = Part(PrimitiveType.Sphere, "Rib", f, new Vector3(0f, 0.02f, -0.012f) + d * 0.072f, new Vector3(0.155f, 0.372f, 0.062f), skin);
                rib.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                for (int k = 0; k < 6; k++) // little stars of spines, but not on the face
                {
                    float up = -0.62f + k * 0.26f, w = Mathf.Sqrt(1f - up * up);
                    var p = new Vector3(0f, 0.02f + up * 0.186f, -0.012f) + d * (0.072f + 0.0775f * w);
                    if (d.z > 0.35f && up > -0.5f && up < 0.62f) continue;
                    foreach (int e in Both)
                        Rod("Spine", f, p, p + (d * 0.02f + new Vector3(-d.z * e * 0.012f, 0.008f * (k % 2 == 0 ? 1f : -1f), d.x * e * 0.012f)), 0.0022f, mPaper);
                }
            }
            // Two short arms, always ready for a hug
            foreach (int k in Both)
            {
                Shape(MeshKit.Tube("CactusArm" + k, 0.034f, new Vector3(k * 0.125f, -0.03f, -0.02f), new Vector3(k * 0.19f, -0.028f, -0.02f), new Vector3(k * 0.204f, 0.01f + (k > 0 ? 0.02f : 0f), -0.02f), new Vector3(k * 0.202f, 0.05f + (k > 0 ? 0.03f : 0f), -0.02f)), "Arm", f, Vector3.zero, skin);
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(k * 0.234f, -0.01f + i * 0.02f, -0.02f + (i % 2 - 0.5f) * 0.03f);
                    Rod("Spine", f, p, p + new Vector3(k * 0.017f, 0.004f, 0f), 0.002f, mPaper);
                }
            }
            foreach (int k in Both)
            {
                var eye = RoundEye(rig, f, new Vector3(k * 0.062f, 0.05f, 0.124f), 0.082f, mTeal);
                eye.localRotation = Quaternion.Euler(0f, k * 12f, 0f);
                Brow(rig, f, new Vector3(k * 0.064f, 0.114f, 0.137f), 0.06f, k * -10f, dark, k * 18f);
                Ball("Cheek", new Vector3(k * 0.098f, -0.018f, 0.118f), new Vector3(0.05f, 0.032f, 0.026f), mPetal);
            }
            Smile("CactusSmile", f, 0.052f, -0.038f, 0.146f, 0.026f, 0.0068f);
            // A flower on top, the pride of the family
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 8; i++)
            {
                float a = (i + ring * 0.5f) * 0.785f;
                var petal = Part(PrimitiveType.Sphere, "Petal", f, new Vector3(0.05f, 0.196f + ring * 0.012f, -0.02f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.036f - ring * 0.012f), new Vector3(0.05f, 0.012f, 0.028f), ring == 0 ? mPetal : mCurler);
                petal.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 22f + ring * 20f);
            }
            Ball("Pollen", new Vector3(0.05f, 0.212f, -0.02f), new Vector3(0.026f, 0.022f, 0.026f), mYellow);
        }

        /// <summary>Mitzi: a tabby who would like everybody to know she is only here for the warm pipes.</summary>
        static void BuildCat(Transform f, JanitorRig rig)
        {
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, f, p, s, m);
            Material fur = mSkin[Cat], dark = mHair[Cat];
            Ball("Skull", new Vector3(0f, 0.004f, -0.005f), new Vector3(0.345f, 0.3f, 0.3f), fur);
            Ball("Neck", new Vector3(0f, -0.16f, -0.015f), new Vector3(0.2f, 0.17f, 0.19f), fur);
            foreach (int k in Both)
            {
                Ball("Jowl", new Vector3(k * 0.112f, -0.052f, 0.052f), new Vector3(0.13f, 0.12f, 0.14f), fur);
                // Ears: tall triangles with pink insides and a tuft
                var ear = Pivot("Ear", f, new Vector3(k * 0.098f, 0.108f, -0.012f));
                ear.localRotation = Quaternion.Euler(-4f, k * 14f, k * -20f);
                Squash(Shape(MeshKit.SmoothLathe("CatEar", V(0.066f, 0f), V(0.056f, 0.036f), V(0.032f, 0.082f), V(0.008f, 0.118f), V(0, 0.122f)), "Outer", ear, Vector3.zero, fur), 1f, 1f, 0.42f);
                Squash(Shape(MeshKit.SmoothLathe("CatEarIn", V(0.044f, 0f), V(0.036f, 0.03f), V(0.018f, 0.066f), V(0, 0.09f)), "Inner", ear, new Vector3(0f, 0.008f, 0.0125f), mCurler), 1f, 1f, 0.4f);
                for (int i = 0; i < 3; i++) Rod("Tuft", ear, new Vector3((i - 1) * 0.008f, 0f, 0.028f), new Vector3((i - 1) * 0.02f, 0.04f - Mathf.Abs(i - 1) * 0.008f, 0.03f), 0.0032f, mEye);

                // Eyes with slits, half closed because nothing here is impressive
                var eye = Pivot("Eye", f, new Vector3(k * 0.072f, 0.03f, 0.122f));
                eye.localRotation = Quaternion.Euler(0f, k * 14f, 0f);
                rig.eyes.Add(eye);
                Part(PrimitiveType.Sphere, "White", eye, Vector3.zero, new Vector3(0.092f, 0.084f, 0.06f), mCatEye);
                Part(PrimitiveType.Sphere, "Pupil", eye, new Vector3(k * -0.004f, 0f, 0.0245f), new Vector3(0.02f, 0.066f, 0.016f), mPupil);
                Part(PrimitiveType.Sphere, "Glint", eye, new Vector3(0.012f, 0.016f, 0.0305f), Vector3.one * 0.012f, mEye);
                var lid = MeshKit.Lathe("Lid", V(0.5f, 0), V(0.483f, 0.13f), V(0.433f, 0.25f), V(0.354f, 0.354f), V(0.25f, 0.433f), V(0.13f, 0.483f), V(0, 0.5f));
                Shape(lid, "UpperLid", eye, new Vector3(0f, 0.002f, -0.001f), fur, new Vector3(-10f, 0f, k * -10f)).transform.localScale = new Vector3(0.102f, 0.094f, 0.07f);
                Shape(MeshKit.Tube("CatLiner" + k, 0.0036f, new Vector3(k * 0.03f, 0.03f, 0.147f), new Vector3(k * 0.07f, 0.052f, 0.156f), new Vector3(k * 0.112f, 0.054f, 0.132f), new Vector3(k * 0.134f, 0.066f, 0.108f)), "Liner", f, Vector3.zero, mPupil);
                Brow(rig, f, new Vector3(k * 0.07f, 0.1f, 0.13f), 0.05f, k * 10f, dark, k * 20f);

                // Muzzle and whiskers
                Ball("Muzzle", new Vector3(k * 0.034f, -0.062f, 0.136f), new Vector3(0.086f, 0.066f, 0.062f), mEye);
                for (int i = 0; i < 3; i++)
                {
                    Rod("Whisker", f, new Vector3(k * 0.052f, -0.054f - i * 0.011f, 0.158f), new Vector3(k * (0.178f + i % 2 * 0.012f), -0.03f - i * 0.03f, 0.132f), 0.0018f, mPaper);
                    Ball("Dot", new Vector3(k * (0.036f + i % 2 * 0.014f), -0.052f - i * 0.01f, 0.1655f), Vector3.one * 0.006f, dark);
                    // Stripes on the cheeks
                    Shape(MeshKit.Tube($"CatStripe{k}{i}", 0.0062f, new Vector3(k * 0.168f, -0.004f - i * 0.03f, 0.03f), new Vector3(k * 0.158f, -0.01f - i * 0.03f, 0.066f), new Vector3(k * (0.136f + i * 0.008f), -0.012f - i * 0.03f, 0.1f)), "Stripe", f, Vector3.zero, dark);
                }
            }
            Ball("Chin", new Vector3(0f, -0.1f, 0.122f), new Vector3(0.072f, 0.044f, 0.05f), mEye);
            Ball("Nose", new Vector3(0f, -0.034f, 0.1645f), new Vector3(0.036f, 0.022f, 0.018f), mCurler);
            Rod("Lip", f, new Vector3(0f, -0.044f, 0.169f), new Vector3(0f, -0.062f, 0.167f), 0.003f, mPupil);
            foreach (int k in Both) Shape(MeshKit.Tube("CatSmile" + k, 0.0036f, new Vector3(0f, -0.062f, 0.1675f), new Vector3(k * 0.016f, -0.075f, 0.169f), new Vector3(k * 0.034f, -0.074f, 0.1655f), new Vector3(k * 0.046f, -0.062f, 0.157f)), "Mouth", f, Vector3.zero, mPupil);
            // The M that every tabby has, and stripes over the top
            for (int i = -2; i <= 2; i++)
                Shape(MeshKit.Tube($"CatTop{i}", 0.0066f, new Vector3(i * 0.024f, 0.098f + (Mathf.Abs(i) == 1 ? 0.012f : 0f), 0.131f - Mathf.Abs(i) * 0.005f), new Vector3(i * 0.026f, 0.13f, 0.1f), new Vector3(i * 0.028f, 0.156f, 0.03f - Mathf.Abs(i) * 0.008f)), "Stripe", f, Vector3.zero, dark);
            // Collar with a bell, worn under protest
            Squash(Shape(MeshKit.Torus(0.1f, 0.013f), "Collar", f, new Vector3(0f, -0.162f, 0.004f), mRedPaint, new Vector3(8f, 0f, 0f)), 1f, 1f, 0.95f);
            Ball("Bell", new Vector3(0f, -0.186f, 0.106f), Vector3.one * 0.038f, mBrass);
            Box("BellSlot", f, new Vector3(0f, -0.194f, 0.1235f), new Vector3(0.018f, 0.004f, 0.005f), mPupil, 0.001f);
        }

        /// <summary>Crispin: a slice of toast with a pat of butter on. The toaster comes with him.</summary>
        static void BuildToast(Transform f, JanitorRig rig)
        {
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, f, p, s, m);
            Material crust = mHair[Toast], face = mSkin[Toast];
            void Slice(float grow, float thick, float z, Material m, string n)
            {
                Box(n, f, new Vector3(0f, -0.012f, z), new Vector3(0.282f + grow, 0.236f + grow, thick), m, 0.03f);
                foreach (int k in Both)
                    Shape(MeshKit.Lathe($"ToastLobe{n}", V(0, -thick / 2f), V(0.082f + grow / 2f - 0.01f, -thick / 2f), V(0.082f + grow / 2f, -thick / 2f + 0.01f), V(0.082f + grow / 2f, thick / 2f - 0.01f), V(0.082f + grow / 2f - 0.01f, thick / 2f), V(0, thick / 2f)),
                        n, f, new Vector3(k * 0.066f, 0.1f, z), m, FaceForward);
            }
            Slice(0.034f, 0.086f, 0.018f, crust, "Crust");
            Slice(0f, 0.1f, 0.018f, face, "Crumb");
            // The odd hole, and toasted bits
            var rnd = new System.Random(11);
            for (int i = 0; i < 26; i++)
            {
                float x = (float)rnd.NextDouble() * 0.25f - 0.125f, y = (float)rnd.NextDouble() * 0.26f - 0.115f;
                if (Mathf.Abs(x) < 0.105f && y > -0.09f && y < 0.09f) continue;
                Ball("Bit", new Vector3(x, y, 0.0675f), new Vector3(0.012f + i % 3 * 0.004f, 0.01f + i % 2 * 0.004f, 0.004f), i % 3 == 0 ? crust : mCrumb);
            }
            foreach (int k in Both)
            {
                RoundEye(rig, f, new Vector3(k * 0.06f, 0.036f, 0.076f), 0.084f, mLeather);
                Brow(rig, f, new Vector3(k * 0.062f, 0.098f, 0.077f), 0.056f, k * -9f, crust);
                Ball("Cheek", new Vector3(k * 0.1f, -0.03f, 0.068f), new Vector3(0.044f, 0.03f, 0.012f), mNose[Toast]);
            }
            Smile("ToastSmile", f, 0.052f, -0.046f, 0.074f, 0.03f, 0.0075f, 0.003f);
            Box("Tongue", f, new Vector3(0.012f, -0.0745f, 0.0725f), new Vector3(0.028f, 0.018f, 0.008f), mPetal, 0.006f);
            // Butter, melting to one side like a hat
            Box("Butter", f, new Vector3(-0.052f, 0.166f, 0.062f), new Vector3(0.082f, 0.022f, 0.066f), mButter, 0.009f, new Vector3(16f, 0f, 9f));
            Shape(MeshKit.Tube("ButterDrip", 0.0095f, new Vector3(-0.082f, 0.152f, 0.088f), new Vector3(-0.087f, 0.128f, 0.0765f), new Vector3(-0.084f, 0.102f, 0.073f)), "Drip", f, Vector3.zero, mButter);
            Ball("DripEnd", new Vector3(-0.084f, 0.098f, 0.075f), new Vector3(0.026f, 0.032f, 0.018f), mButter);
            Shape(MeshKit.Tube("ButterDrip2", 0.0075f, new Vector3(-0.03f, 0.158f, 0.088f), new Vector3(-0.026f, 0.142f, 0.0775f), new Vector3(-0.027f, 0.128f, 0.0735f)), "Drip", f, Vector3.zero, mButter);

            // The toaster he stands in
            Shape(MeshKit.Loft("Toaster", 3.6f, new MeshKit.Section(-0.088f, 0.12f, 0.028f, -0.186f), new MeshKit.Section(-0.08f, 0.142f, 0.042f, -0.186f), new MeshKit.Section(0.096f, 0.142f, 0.042f, -0.186f), new MeshKit.Section(0.104f, 0.12f, 0.028f, -0.186f)), "Toaster", f, Vector3.zero, mChrome);
            Box("Slot", f, new Vector3(0f, -0.1455f, 0.016f), new Vector3(0.25f, 0.006f, 0.108f), mPupil, 0.002f);
            Box("ToasterStripe", f, new Vector3(0f, -0.19f, 0.103f), new Vector3(0.2f, 0.012f, 0.006f), mRedPaint, 0.002f);
            Box("Lever", f, new Vector3(0.147f, -0.176f, 0.02f), new Vector3(0.026f, 0.016f, 0.03f), mChar, 0.006f);
            Ball("Knob", new Vector3(-0.09f, -0.19f, 0.105f), new Vector3(0.026f, 0.026f, 0.014f), mChar);
        }

        /// <summary>Gloop: a jelly that turned up for work. There is fruit in it, and a missing screw.</summary>
        static void BuildJelly(Transform f, JanitorRig rig)
        {
            // Everything's on a pivot that can't keep still, so it wobbles
            var j = Pivot("Jelly", f, new Vector3(0f, 0.018f, 0.01f));
            rig.swimmers.Add(j);
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, j, p, s, m);
            // Straight out of the mould: a fluted dome that sags at the bottom
            var skin = Shape(MeshKit.SmoothLathe("JellyDome", V(0, -0.2f), V(0.13f, -0.2f), V(0.178f, -0.17f), V(0.172f, -0.09f), V(0.156f, 0.02f), V(0.138f, 0.11f), V(0.1f, 0.168f), V(0.04f, 0.182f), V(0, 0.182f)), "Skin", j, Vector3.zero, mJelly);
            skin.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 6f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Shape(MeshKit.Tube("JellyFlute" + i, 0.022f, d * 0.158f + Vector3.down * 0.158f, d * 0.153f + Vector3.down * 0.06f, d * 0.137f + Vector3.up * 0.04f, d * 0.104f + Vector3.up * 0.128f, d * 0.05f + Vector3.up * 0.165f), "Flute", j, Vector3.zero, mJelly)
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Ball("Heart", new Vector3(0f, -0.04f, -0.03f), new Vector3(0.19f, 0.24f, 0.17f), mJellyDeep);
            // What's inside
            Ball("Cherry", new Vector3(0.092f, -0.1f, 0.075f), Vector3.one * 0.046f, mRedPaint);
            Ball("Grape", new Vector3(-0.1f, 0.03f, 0.055f), new Vector3(0.036f, 0.044f, 0.036f), mLeaf);
            Shape(MeshKit.Torus(0.024f, 0.01f), "Peach", j, new Vector3(-0.074f, -0.118f, 0.088f), mOrange, new Vector3(64f, 20f, 0f));
            Bolt(j, new Vector3(0.085f, 0.052f, 0.066f), new Vector3(0.6f, 0.4f, 0.6f), 0.018f);
            for (int i = 0; i < 10; i++) Ball("Air", new Vector3(0.115f * Mathf.Sin(i * 2.4f), -0.13f + i * 0.027f, 0.07f * Mathf.Cos(i * 2.4f) + 0.03f), Vector3.one * (0.01f + i % 3 * 0.005f), mEye);

            foreach (int k in Both)
            {
                // The eyes float at slightly different heights, and nobody mentions it
                RoundEye(rig, j, new Vector3(k * 0.062f, 0.034f + k * 0.007f, 0.152f), k > 0 ? 0.092f : 0.08f, mCatEye);
                Brow(rig, j, new Vector3(k * 0.064f, 0.106f + k * 0.007f, 0.148f), 0.052f, k * -12f, mJellyDeep, k * 14f);
                Ball("Cheek", new Vector3(k * 0.104f, -0.03f, 0.152f), new Vector3(0.042f, 0.026f, 0.016f), mPetal);
            }
            Smile("JellySmile", j, 0.056f, -0.05f, 0.182f, 0.034f, 0.0075f);
            // Shine, and a cherry on top
            Ball("Shine", new Vector3(-0.07f, 0.137f, 0.094f), new Vector3(0.044f, 0.018f, 0.014f), mEye).transform.localRotation = Quaternion.Euler(-38f, -24f, 22f);
            Ball("TopCream", new Vector3(0f, 0.186f, 0f), new Vector3(0.1f, 0.036f, 0.1f), mEye);
            Ball("TopCherry", new Vector3(0f, 0.212f, 0f), Vector3.one * 0.046f, mRedPaint);
            // A drip that got away
            Part(PrimitiveType.Sphere, "Puddle", f, new Vector3(0.02f, -0.205f, 0.03f), new Vector3(0.34f, 0.03f, 0.32f), mJellyDeep);
        }
    }
}
