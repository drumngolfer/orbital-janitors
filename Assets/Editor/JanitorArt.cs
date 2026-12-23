using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The janitors and their water blaster, built from MeshKit shapes. Every joint is a transform
    /// that JanitorRig.cs poses at runtime. Eight heads are built in (see Cast); each player gets a different one.
    /// </summary>
    public static partial class PrototypeSetup
    {
        class BodyParts
        {
            public readonly List<Renderer> tint = new List<Renderer>(); // take the player's colour
            public readonly List<Renderer> all = new List<Renderer>();  // hidden from the player wearing them
            public JanitorRig rig;
            public Renderer hose;
        }

        static Transform Pivot(string n, Transform p, Vector3 at)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = at;
            return t;
        }

        static GameObject Squash(GameObject go, float x, float y, float z)
        {
            go.transform.localScale = new Vector3(x, y, z);
            return go;
        }

        /// <summary>Round picture (dial, crew patch) facing along `normal`.</summary>
        static GameObject Badge(string name, Transform parent, Vector3 pos, float r, Material mat, Vector3 normal, Vector3 up) =>
            Shape(MeshKit.Disc(r), name, parent, pos, mat, Facing(normal, up));

        /// <summary>Rotation that points a lathed shape's axis (Y) along `normal`.</summary>
        static Vector3 Facing(Vector3 normal, Vector3 up)
        {
            normal.Normalize();
            return Quaternion.LookRotation(up - normal * Vector3.Dot(up, normal), normal).eulerAngles;
        }

        static readonly Vector3 FaceForward = new Vector3(90f, 0f, 0f); // lathed shapes: Y becomes forward

        static BodyParts BuildJanitorBody(Transform root)
        {
            var parts = new BodyParts();
            var rig = parts.rig = root.gameObject.AddComponent<JanitorRig>();
            GameObject Add(GameObject go, bool tint = false)
            {
                parts.all.AddRange(go.GetComponentsInChildren<Renderer>(true));
                if (tint) parts.tint.Add(go.GetComponent<Renderer>());
                return go;
            }

            // ---- Body: a pear-shaped boiler suit ----
            var body = rig.body = Pivot("Body", root, Vector3.zero);
            var torso = MeshKit.SmoothLathe("Torso", V(0, 0.66f), V(0.13f, 0.665f), V(0.215f, 0.72f), V(0.262f, 0.85f), V(0.268f, 0.98f), V(0.25f, 1.12f), V(0.215f, 1.24f), V(0.15f, 1.33f), V(0, 1.36f));
            Add(Squash(Shape(torso, "Torso", body, Vector3.zero, mSuit), 1f, 1f, 0.86f), true);
            Add(Shape(MeshKit.Tube("Zip", 0.007f, new Vector3(0f, 1.27f, 0.178f), new Vector3(0f, 1.12f, 0.217f), new Vector3(0f, 0.98f, 0.232f), new Vector3(0f, 0.88f, 0.231f)), "Zip", body, Vector3.zero, mBrass));
            Add(Box("ZipPull", body, new Vector3(0.004f, 1.215f, 0.2f), new Vector3(0.018f, 0.045f, 0.01f), mBrass, 0.004f, new Vector3(-16f, 0f, 8f)));
            var patchOut = new Vector3(-0.42f, 0.2f, 1f);
            Add(Badge("Patch", body, new Vector3(-0.115f, 1.13f, 0.203f), 0.062f, Picture("patch"), patchOut, Vector3.up));
            Add(Shape(MeshKit.Torus(0.062f, 0.006f), "PatchStitch", body, new Vector3(-0.115f, 1.13f, 0.202f), mYellow, Facing(patchOut, Vector3.up)));

            // Seams, piping, a collar flap and a name tag
            foreach (int k in Both)
            {
                Add(Shape(MeshKit.Tube("SideSeam", 0.0045f, new Vector3(0.232f, 1.2f, 0f), new Vector3(0.258f, 1.08f, 0f), new Vector3(0.271f, 0.98f, 0f), new Vector3(0.266f, 0.87f, 0f)), "SideSeam", body, Vector3.zero, mShell, k > 0 ? Vector3.zero : new Vector3(0f, 180f, 0f)));
                Add(Shape(MeshKit.Tube("Yoke" + k, 0.0055f, new Vector3(k * 0.02f, 1.245f, 0.186f), new Vector3(k * 0.1f, 1.225f, 0.176f), new Vector3(k * 0.17f, 1.215f, 0.128f), new Vector3(k * 0.218f, 1.23f, 0.05f)), "Yoke", body, Vector3.zero, mShell));
                var pad = Quaternion.Euler(0f, 0f, k * -38f);
                Add(Shape(MeshKit.SmoothLathe("ShoulderPad", V(0.1f, 0f), V(0.108f, 0.014f), V(0.094f, 0.05f), V(0.05f, 0.077f), V(0, 0.084f)), "ShoulderPad", body, new Vector3(k * 0.205f, 1.232f, -0.005f), mShell, pad.eulerAngles));
                Add(Shape(MeshKit.Torus(0.1055f, 0.007f), "PadTrim", body, new Vector3(k * 0.207f, 1.236f, -0.005f), mOrange, pad.eulerAngles));
                for (int i = 0; i < 3; i++)
                {
                    var q = pad * Quaternion.Euler(0f, i * 45f - 45f, 0f);
                    Bolt(body, new Vector3(k * 0.205f, 1.232f, -0.005f) + q * new Vector3(0f, 0.034f, 0.1f), q * Vector3.forward, 0.0075f);
                }
                // Pockets with flaps and buttons
                var pocket = Pivot("Pocket", body, new Vector3(k * 0.122f, 0.965f, 0.21f));
                pocket.localRotation = Quaternion.Euler(3f, k * 27f, 0f);
                Add(Box("PocketBag", pocket, Vector3.zero, new Vector3(0.1f, 0.095f, 0.022f), mSuit, 0.01f), true);
                Add(Box("PocketFlap", pocket, new Vector3(0f, 0.043f, 0.008f), new Vector3(0.108f, 0.036f, 0.02f), mSuit, 0.008f), true);
                Add(Badge("Button", pocket, new Vector3(0f, 0.036f, 0.0195f), 0.007f, mBrass, Vector3.forward, Vector3.up));
                Add(Shape(MeshKit.Tube("PocketStitch", 0.0022f, new Vector3(-0.043f, 0.02f, 0.012f), new Vector3(-0.043f, -0.038f, 0.012f), new Vector3(0.043f, -0.038f, 0.012f), new Vector3(0.043f, 0.02f, 0.012f)), "Stitch", pocket, Vector3.zero, mShell));
                if (k > 0) // a pen, a pencil and a small brush for corners
                {
                    Add(Rod("Pen", pocket, new Vector3(-0.026f, 0.02f, 0f), new Vector3(-0.026f, 0.096f, 0f), 0.0062f, mTeal));
                    Add(Rod("Pencil", pocket, new Vector3(-0.007f, 0.02f, 0f), new Vector3(-0.004f, 0.108f, 0f), 0.0055f, mYellow));
                    Add(Rod("Brush", pocket, new Vector3(0.022f, 0.02f, 0f), new Vector3(0.024f, 0.086f, 0f), 0.0065f, mWood));
                    Add(Box("Bristles", pocket, new Vector3(0.025f, 0.104f, 0f), new Vector3(0.022f, 0.036f, 0.014f), mPaper, 0.004f));
                }
            }
            rig.tags = new GameObject[Cast.Names.Length];
            for (int i = 0; i < rig.tags.Length; i++)
            {
                var tag = Pivot("Tag" + (i + 1), body, new Vector3(-0.112f, 1.045f, 0.2245f));
                tag.localRotation = Quaternion.LookRotation(new Vector3(0.45f, -0.06f, -1f));
                Add(Card("NameTag", tag, new Vector3(0f, 0f, -0.002f), V(0.105f, 0.044f), Picture("name_" + (i + 1)), Vector3.zero));
                rig.tags[i] = tag.gameObject;
                tag.gameObject.SetActive(i == 0);
            }
            // Creases where the suit folds above the belt
            for (int i = 0; i < 3; i++)
                Add(Squash(Shape(MeshKit.Torus(0.2645f - i * 0.0015f, 0.0055f), "Fold", body, new Vector3(0f, 0.889f + i * 0.021f, 0f), mSuit, new Vector3(i * 2f - 2f, 0f, 1.5f - i * 1.5f)), 1f, 1f, 0.865f), true);

            // Life-support box with a dial, a light and three switches nobody has explained
            var box = Pivot("ChestBox", body, new Vector3(0.115f, 1.1f, 0.205f));
            box.localRotation = Quaternion.Euler(-10f, 22f, 0f);
            Add(Box("Case", box, Vector3.zero, new Vector3(0.15f, 0.13f, 0.05f), mShell, 0.018f));
            Add(Badge("Dial", box, new Vector3(-0.034f, 0.018f, 0.0262f), 0.031f, Picture("gauge"), Vector3.forward, Vector3.up));
            Add(Shape(MeshKit.Torus(0.031f, 0.005f), "DialRim", box, new Vector3(-0.034f, 0.018f, 0.025f), mBrass, FaceForward));
            Add(Box("Light", box, new Vector3(0.036f, 0.03f, 0.026f), new Vector3(0.03f, 0.022f, 0.012f), mLampCool, 0.005f));
            for (int i = 0; i < 3; i++)
                Add(Box("Switch", box, new Vector3(0.012f + i * 0.024f, -0.034f, 0.028f), new Vector3(0.011f, 0.026f, 0.014f), i == 1 ? mOrange : mChar, 0.004f));

            // Tool belt: spray bottle, a plunger, a spare loo roll, a cloth
            Add(Squash(Shape(MeshKit.Lathe("BeltL", V(0.255f, 0), V(0.279f, 0.008f), V(0.279f, 0.062f), V(0.255f, 0.07f)), "Belt", body, new Vector3(0f, 0.8f, 0f), mLeather), 1f, 1f, 0.87f));
            Add(Box("Buckle", body, new Vector3(0f, 0.835f, 0.243f), new Vector3(0.09f, 0.075f, 0.016f), mBrass, 0.008f));
            Add(Badge("BucklePatch", body, new Vector3(0f, 0.835f, 0.2515f), 0.026f, Picture("patch"), Vector3.forward, Vector3.up));
            foreach (float x in new[] { -0.14f, 0.15f }) Add(Box("Pouch", body, new Vector3(x, 0.79f, 0.215f), new Vector3(0.09f, 0.1f, 0.06f), mLeather, 0.02f, new Vector3(0f, x * 200f, 0f)));
            Add(Shape(MeshKit.SmoothLathe("SprayBottle", V(0, 0), V(0.04f, 0.003f), V(0.043f, 0.03f), V(0.042f, 0.1f), V(0.016f, 0.14f), V(0.014f, 0.16f)), "SprayBottle", body, new Vector3(-0.305f, 0.71f, 0.04f), mBottle));
            Add(Box("SprayTrigger", body, new Vector3(-0.305f, 0.885f, 0.055f), new Vector3(0.03f, 0.032f, 0.075f), mOrange, 0.01f));
            Add(Shape(MeshKit.Lathe("BottleLabel", V(0.0445f, 0), V(0.0445f, 0.05f)), "BottleLabel", body, new Vector3(-0.305f, 0.745f, 0.04f), mPaper));
            Add(Shape(MeshKit.Torus(0.05f, 0.008f), "BottleLoop", body, new Vector3(-0.3f, 0.815f, 0.04f), mLeather));
            // A ring of keys that open nothing on this station
            Add(Shape(MeshKit.Torus(0.024f, 0.003f), "KeyRing", body, new Vector3(0.235f, 0.765f, 0.165f), mSteel, new Vector3(90f, 40f, 0f)));
            for (int i = 0; i < 3; i++)
            {
                var key = Pivot("Key", body, new Vector3(0.235f, 0.742f, 0.166f));
                key.localRotation = Quaternion.Euler(0f, 40f, i * 24f - 24f);
                Add(Box("Shaft", key, new Vector3(0f, -0.038f, 0f), new Vector3(0.007f, 0.05f, 0.004f), i == 1 ? mSteel : mBrass, 0.0015f));
                Add(Box("Teeth", key, new Vector3(0.006f, -0.055f, 0f), new Vector3(0.01f, 0.014f, 0.004f), i == 1 ? mSteel : mBrass, 0.001f));
            }
            Add(Shape(MeshKit.Lathe("Roll", V(0.02f, -0.045f), V(0.05f, -0.045f), V(0.05f, 0.045f), V(0.02f, 0.045f), V(0.02f, -0.045f)), "LooRoll", body, new Vector3(0.315f, 0.79f, 0.02f), mPaper, FaceForward));
            Add(Box("LooRollTail", body, new Vector3(0.362f, 0.73f, 0.02f), new Vector3(0.004f, 0.12f, 0.085f), mPaper, 0.002f, new Vector3(0f, 0f, 4f)));
            Add(Shape(MeshKit.SmoothLathe("Plunger", V(0.05f, 0), V(0.052f, 0.012f), V(0.035f, 0.045f), V(0.012f, 0.055f), V(0.011f, 0.07f)), "PlungerCup", body, new Vector3(0.23f, 0.6f, -0.17f), mPlunger));
            Add(Rod("PlungerStick", body, new Vector3(0.23f, 0.65f, -0.17f), new Vector3(0.255f, 0.95f, -0.19f), 0.011f, mWood));
            Add(Box("Cloth", body, new Vector3(-0.15f, 0.72f, -0.215f), new Vector3(0.1f, 0.17f, 0.018f), mYellow, 0.008f, new Vector3(-8f, 20f, 5f)));

            // ---- Head: fishbowl helmet with a proper face inside ----
            const float R = 0.292f;
            var head = rig.head = Pivot("Head", body, new Vector3(0f, 1.595f, 0.005f));
            Add(Squash(Shape(MeshKit.Torus(0.165f, 0.036f), "Collar", body, new Vector3(0f, 1.345f, 0f), mChar), 1f, 1f, 0.92f));
            Add(Shape(MeshKit.Torus(0.182f, 0.016f), "CollarLock", body, new Vector3(0f, 1.375f, 0f), mBrass));
            var shell = new List<Vector2>();
            for (int i = 0; i <= 16; i++) { float a = Mathf.Lerp(-90f, 14f, i / 16f) * Mathf.Deg2Rad; shell.Add(V(R * Mathf.Cos(a), R * Mathf.Sin(a))); }
            for (int i = 16; i >= 0; i--) { float a = Mathf.Lerp(-90f, 14f, i / 16f) * Mathf.Deg2Rad; shell.Add(V((R - 0.022f) * Mathf.Cos(a), (R - 0.022f) * Mathf.Sin(a))); }
            shell[0] = V(0, -R);
            shell[shell.Count - 1] = V(0, -(R - 0.022f));
            var tipped = new Vector3(82f, 0f, 0f); // the opening looks very slightly up
            Add(Shape(MeshKit.Lathe("HelmetShell", shell.ToArray()), "HelmetShell", head, Vector3.zero, mHelmet, tipped));
            Add(Shape(MeshKit.Torus(R * 0.975f, 0.021f), "HelmetRim", head, Quaternion.Euler(tipped) * new Vector3(0f, R * 0.24f, 0f), mSuit, tipped), true);
            Add(Part(PrimitiveType.Sphere, "Bubble", head, Vector3.zero, Vector3.one * (R - 0.008f) * 2f, mBubble)).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var stripe = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float a = Mathf.Lerp(-4f, 150f, i / 8f) * Mathf.Deg2Rad; stripe.Add(new Vector3(0f, (R + 0.002f) * Mathf.Cos(a), -(R + 0.002f) * Mathf.Sin(a))); }
            Add(Squash(Shape(MeshKit.Tube("Crest", 0.013f, stripe.ToArray()), "Crest", head, Vector3.zero, mSuit), 2.6f, 1f, 1f), true);
            var ear = MeshKit.Lathe("Ear", V(0.084f, -0.02f), V(0.084f, 0.02f), V(0.066f, 0.036f), V(0.05f, 0.036f), V(0.046f, 0.026f), V(0, 0.026f));
            foreach (int k in new[] { -1, 1 })
            {
                Add(Shape(ear, "Ear", head, new Vector3(k * 0.278f, 0f, -0.045f), mChar, new Vector3(0f, 0f, k * -90f)));
                Add(Shape(MeshKit.Lathe("EarCap", V(0.036f, 0), V(0.03f, 0.012f), V(0, 0.014f)), "EarCap", head, new Vector3(k * 0.303f, 0f, -0.045f), mOrange, new Vector3(0f, 0f, k * -90f)));
            }
            Add(Rod("Antenna", head, new Vector3(-0.29f, 0.05f, -0.06f), new Vector3(-0.32f, 0.3f, -0.1f), 0.006f, mSteel));
            Add(Part(PrimitiveType.Sphere, "AntennaTip", head, new Vector3(-0.32f, 0.305f, -0.1f), Vector3.one * 0.034f, mRed));
            Add(Shape(MeshKit.Lathe("HeadLamp", V(0, -0.05f), V(0.022f, -0.045f), V(0.034f, 0f), V(0.034f, 0.035f), V(0.028f, 0.035f)), "HeadLamp", head, new Vector3(0.262f, 0.135f, 0.02f), mChar, FaceForward));
            Add(Shape(MeshKit.Disc(0.029f), "HeadLampGlass", head, new Vector3(0.262f, 0.135f, 0.051f), mLampWarm, FaceForward));

            rig.heads = new GameObject[Cast.Names.Length];
            for (int i = 0; i < rig.heads.Length; i++)
            {
                var face = Pivot("Face" + (i + 1), head, new Vector3(0f, -0.022f, 0.012f));
                if (i == Robot) BuildRobot(face, rig);
                else if (i == Alien) BuildAlien(face, rig);
                else if (i == Goldfish) BuildGoldfish(face, rig);
                else BuildFace(i, face, rig);
                Add(face.gameObject);
                rig.heads[i] = face.gameObject;
                face.gameObject.SetActive(i == 0);
            }

            // ---- Backpack: a vacuum canister that also flies ----
            var pack = Pivot("Pack", body, new Vector3(0f, 1.06f, -0.3f));
            Add(Box("Frame", pack, new Vector3(0f, 0f, 0.035f), new Vector3(0.4f, 0.46f, 0.1f), mChar, 0.04f));
            Add(Box("Case", pack, new Vector3(0f, 0.02f, -0.03f), new Vector3(0.36f, 0.4f, 0.15f), mShell, 0.055f));
            Add(Card("BackLabel", pack, new Vector3(0f, 0.075f, -0.1075f), V(0.26f, 0.13f), Picture("back_label"), Vector3.zero));
            for (int i = 0; i < 4; i++) Add(Box("Louvre", pack, new Vector3(0f, -0.035f - i * 0.028f, -0.105f), new Vector3(0.17f, 0.012f, 0.014f), mChar, 0.005f));
            Add(Shape(MeshKit.Tube("PackHandle", 0.012f, new Vector3(-0.07f, 0.21f, -0.02f), new Vector3(-0.055f, 0.262f, -0.02f), new Vector3(0.055f, 0.262f, -0.02f), new Vector3(0.07f, 0.21f, -0.02f)), "PackHandle", pack, Vector3.zero, mRubber));
            Add(Shape(MeshKit.Lathe("Valve", V(0.026f, 0), V(0.026f, 0.012f), V(0.01f, 0.014f), V(0.01f, 0.03f), V(0.022f, 0.03f), V(0.022f, 0.04f), V(0, 0.04f)), "Valve", pack, new Vector3(0.105f, 0.17f, -0.1f), mRedPaint, new Vector3(-90f, 0f, 0f)));
            for (int i = 0; i < 3; i++) Add(Box("PackLight", pack, new Vector3(-0.13f + i * 0.026f, 0.172f, -0.104f), new Vector3(0.016f, 0.016f, 0.01f), i == 0 ? mLampCool : i == 1 ? mYellow : mRed, 0.004f));
            foreach (int k in Both)
            {
                foreach (float y in new[] { -0.145f, 0.185f }) Bolt(pack, new Vector3(k * 0.155f, y, -0.1f), Vector3.back, 0.011f);
                Add(Shape(MeshKit.Tube("PackHose" + k, 0.012f, new Vector3(k * 0.225f, 0.265f, -0.03f), new Vector3(k * 0.2f, 0.305f, -0.04f), new Vector3(k * 0.13f, 0.29f, -0.05f), new Vector3(k * 0.1f, 0.215f, -0.05f)), "PackHose", pack, Vector3.zero, k > 0 ? mHose : mRubber));
                Dial(pack, new Vector3(k * 0.225f, 0.05f, -0.104f), 0.024f, Vector3.back);
                Add(Rod("Fuel", pack, new Vector3(k * 0.225f, -0.2f, -0.03f), new Vector3(k * 0.12f, -0.23f, -0.03f), 0.01f, mBrass));
            }
            // A feather duster in a clip: zero gravity, plenty of dust
            Add(Rod("DusterStick", pack, new Vector3(-0.315f, -0.2f, 0.01f), new Vector3(-0.325f, 0.2f, 0.01f), 0.0095f, mWood));
            for (int i = 0; i < 11; i++)
            {
                var q = Quaternion.Euler(i % 2 * 18f - 6f, i * 33f, 0f);
                Add(Shape(MeshKit.Capsule(0.019f, 0.135f), "Feather", pack, new Vector3(-0.326f, 0.265f + i % 3 * 0.014f, 0.01f) + q * new Vector3(0f, 0f, 0.024f), i % 3 == 0 ? mTeal : mPlunger, (q * Quaternion.Euler(20f, 0f, 0f)).eulerAngles));
            }
            foreach (float y in new[] { -0.1f, 0.08f }) Add(Shape(MeshKit.Torus(0.013f, 0.006f), "DusterClip", pack, new Vector3(-0.319f, y, 0.01f), mChar));
            var thruster = MeshKit.Lathe("Thruster", V(0.068f, -0.1f), V(0.08f, -0.1f), V(0.06f, -0.04f), V(0.038f, 0.02f), V(0, 0.02f));
            var strap = MeshKit.Tube("Strap", 0.018f, new Vector3(0.14f, 0.21f, 0.06f), new Vector3(0.15f, 0.262f, 0.2f), new Vector3(0.155f, 0.235f, 0.37f), new Vector3(0.165f, 0.08f, 0.47f), new Vector3(0.195f, -0.08f, 0.45f), new Vector3(0.245f, -0.17f, 0.32f));
            foreach (int k in new[] { -1, 1 })
            {
                Add(Shape(MeshKit.Capsule(0.074f, 0.44f), "WaterTank", pack, new Vector3(k * 0.225f, 0.02f, -0.03f), mTeal));
                foreach (float y in new[] { -0.1f, 0.13f }) Add(Shape(MeshKit.Torus(0.0755f, 0.008f), "TankBand", pack, new Vector3(k * 0.225f, y, -0.03f), mBrass));
                Add(Shape(MeshKit.Lathe("TankCap", V(0.03f, 0), V(0.03f, 0.025f), V(0.014f, 0.03f), V(0, 0.03f)), "TankCap", pack, new Vector3(k * 0.225f, 0.235f, -0.03f), mBrass));
                Add(Shape(thruster, "Thruster", pack, new Vector3(k * 0.11f, -0.215f, -0.03f), mSteel));
                Add(Shape(MeshKit.Torus(0.074f, 0.009f), "ThrusterLip", pack, new Vector3(k * 0.11f, -0.313f, -0.03f), mChar));
                Add(Squash(Shape(strap, "Strap", pack, Vector3.zero, mLeather), k, 1f, 1f));
            }

            // ---- Limbs. Each bone hangs down its own -Y; JanitorRig bends them. ----
            Transform Bone(string side, string n, float r0, float r1, float len, bool joint)
            {
                var b = Pivot(side + n, root, Vector3.zero);
                Add(Shape(MeshKit.SmoothLathe("Limb" + n, V(0, -len - r1 * 0.8f), V(r1 * 0.8f, -len - r1 * 0.45f), V(r1, -len), V(r0 * 1.02f, -len * 0.45f), V(r0, 0), V(r0 * 0.8f, r0 * 0.5f), V(0, r0 * 0.85f)), "Suit", b, Vector3.zero, mSuit), true);
                if (joint) // concertina knees and elbows
                    for (int i = -1; i <= 1; i++) Add(Shape(MeshKit.Torus(r0 * 0.93f, 0.013f), "Bellows", b, new Vector3(0f, -0.028f + i * 0.024f, 0f), mChar));
                return b;
            }
            JanitorRig.Limb Arm(int k)
            {
                string s = k < 0 ? "L" : "R";
                var arm = new JanitorRig.Limb { upper = Bone(s, "UpperArm", 0.09f, 0.075f, JanitorRig.UpperArm, false), lower = Bone(s, "ForeArm", 0.075f, 0.06f, JanitorRig.ForeArm, true) };
                Add(Shape(MeshKit.Torus(0.089f, 0.012f), "SleeveBand", arm.upper, new Vector3(0f, -0.1f, 0f), mShell));
                Add(Shape(MeshKit.Torus(0.0885f, 0.006f), "SleeveTrim", arm.upper, new Vector3(0f, -0.122f, 0f), mChar));
                Add(Badge("ArmPatch", arm.upper, new Vector3(k * 0.0905f, -0.05f, 0f), 0.032f, Picture("patch"), new Vector3(k, 0.1f, 0f), Vector3.up));
                Add(Shape(MeshKit.Torus(0.032f, 0.0035f), "ArmPatchStitch", arm.upper, new Vector3(k * 0.09f, -0.05f, 0f), mYellow, Facing(new Vector3(k, 0.1f, 0f), Vector3.up)));
                Add(Box("ElbowPatch", arm.lower, new Vector3(0f, -0.015f, -0.072f), new Vector3(0.072f, 0.085f, 0.02f), mLeather, 0.01f));
                for (int i = 0; i < 2; i++) Add(Shape(MeshKit.Torus(0.0715f - i * 0.004f, 0.006f), "ArmFold", arm.lower, new Vector3(0f, -0.085f - i * 0.028f, 0f), mSuit, new Vector3(6f - i * 11f, 0f, 5f)), true);
                for (int i = 0; i < 3; i++) Add(Shape(MeshKit.Torus(0.0585f + i * 0.0045f, 0.0045f), "CuffRib", arm.lower, new Vector3(0f, -JanitorRig.ForeArm + 0.004f + i * 0.015f, 0f), mGlove));
                if (k < 0) // a watch, always wrong
                {
                    Add(Shape(MeshKit.Torus(0.069f, 0.009f), "WatchStrap", arm.lower, new Vector3(0f, -JanitorRig.ForeArm + 0.1f, 0f), mLeather));
                    Dial(arm.lower, new Vector3(0f, -JanitorRig.ForeArm + 0.1f, 0.075f), 0.024f, Vector3.forward);
                }
                Add(Shape(MeshKit.SmoothLathe("GloveCuff", V(0.05f, -0.03f), V(0.058f, 0f), V(0.07f, 0.045f), V(0.092f, 0.085f), V(0.086f, 0.085f), V(0.06f, 0.04f)), "GloveCuff", arm.lower, new Vector3(0f, -JanitorRig.ForeArm, 0f), mGlove));
                arm.end = Pivot(s + "Hand", root, Vector3.zero);
                var fist = Pivot("Fist", arm.end, Vector3.zero);
                BuildFist(fist, k);
                Add(fist.gameObject);
                if (k < 0)
                {
                    var open = Pivot("OpenHand", arm.end, Vector3.zero);
                    BuildOpenHand(open);
                    Add(open.gameObject);
                    open.gameObject.SetActive(false);
                    rig.leftFist = fist.gameObject;
                    rig.leftOpen = open.gameObject;
                }
                return arm;
            }
            MeshKit.Section[] Sole(float k, float h) => new[] // foot-shaped, heel to toe
            {
                new MeshKit.Section(-0.13f * k, 0.03f, h, 0f), new MeshKit.Section(-0.122f * k, 0.068f * k, h, 0f), new MeshKit.Section(-0.08f, 0.098f * k, h, 0f),
                new MeshKit.Section(0f, 0.1f * k, h, 0f), new MeshKit.Section(0.1f, 0.113f * k, h, 0f), new MeshKit.Section(0.18f, 0.111f * k, h, 0f),
                new MeshKit.Section(0.225f * k, 0.09f * k, h, 0f), new MeshKit.Section(0.25f * k, 0.055f, h, 0f), new MeshKit.Section(0.257f * k, 0.02f, h, 0f),
            };
            JanitorRig.Limb Leg(int k)
            {
                string s = k < 0 ? "L" : "R";
                var leg = new JanitorRig.Limb { upper = Bone(s, "Thigh", 0.118f, 0.1f, JanitorRig.Thigh, false), lower = Bone(s, "Shin", 0.1f, 0.095f, JanitorRig.Shin, true) };
                Add(Box("KneePad", leg.lower, new Vector3(0f, -0.015f, 0.088f), new Vector3(0.13f, 0.13f, 0.045f), mYellow, 0.022f));
                Add(Box("KneeInset", leg.lower, new Vector3(0f, -0.015f, 0.108f), new Vector3(0.075f, 0.075f, 0.014f), mChar, 0.006f));
                foreach (int e in Both) Add(Shape(MeshKit.Torus(0.1f, 0.0075f), "KneeStrap", leg.lower, new Vector3(0f, -0.015f + e * 0.043f, 0f), mLeather));
                Add(Shape(MeshKit.Torus(0.0995f, 0.011f), "LegBand", leg.lower, new Vector3(0f, -0.19f, 0f), mShell));
                Add(Shape(MeshKit.Torus(0.0995f, 0.0055f), "LegTrim", leg.lower, new Vector3(0f, -0.212f, 0f), mChar));
                for (int i = 0; i < 2; i++) Add(Shape(MeshKit.Torus(0.0985f - i * 0.001f, 0.007f), "LegFold", leg.lower, new Vector3(0f, -JanitorRig.Shin + 0.115f + i * 0.026f, 0f), mSuit, new Vector3(5f - i * 9f, 0f, 4f)), true);
                var cargo = Pivot("Cargo", leg.upper, new Vector3(k * 0.108f, -0.19f, 0.012f));
                cargo.localRotation = Quaternion.Euler(0f, k * 82f, 0f);
                Add(Box("CargoBag", cargo, Vector3.zero, new Vector3(0.11f, 0.13f, 0.034f), mSuit, 0.014f), true);
                Add(Box("CargoFlap", cargo, new Vector3(0f, 0.056f, 0.007f), new Vector3(0.12f, 0.045f, 0.032f), mSuit, 0.01f), true);
                foreach (int e in Both) Add(Badge("CargoButton", cargo, new Vector3(e * 0.034f, 0.047f, 0.0245f), 0.008f, mBrass, Vector3.forward, Vector3.up));
                leg.end = Pivot(s + "Foot", root, Vector3.zero);
                Add(Shape(MeshKit.SmoothLathe("BootShaft", V(0.098f, -0.06f), V(0.1f, 0f), V(0.105f, 0.09f), V(0.118f, 0.125f), V(0.105f, 0.13f), V(0.09f, 0.1f)), "BootShaft", leg.end, new Vector3(0f, 0f, -0.01f), mChar));
                Add(Shape(MeshKit.Loft("BootFoot", 3f, new MeshKit.Section(-0.122f, 0.03f, 0.03f, -0.055f), new MeshKit.Section(-0.112f, 0.075f, 0.06f, -0.04f), new MeshKit.Section(-0.05f, 0.098f, 0.09f, -0.02f), new MeshKit.Section(0.04f, 0.1f, 0.082f, -0.025f), new MeshKit.Section(0.12f, 0.104f, 0.06f, -0.043f), new MeshKit.Section(0.19f, 0.092f, 0.046f, -0.056f), new MeshKit.Section(0.225f, 0.06f, 0.03f, -0.068f), new MeshKit.Section(0.235f, 0.01f, 0.01f, -0.07f)), "Boot", leg.end, Vector3.zero, mChar));
                Add(Shape(MeshKit.Loft("BootToe", 2.6f, new MeshKit.Section(0.146f, 0.1f, 0.052f, -0.047f), new MeshKit.Section(0.152f, 0.106f, 0.058f, -0.047f), new MeshKit.Section(0.18f, 0.102f, 0.053f, -0.051f), new MeshKit.Section(0.215f, 0.083f, 0.042f, -0.06f), new MeshKit.Section(0.242f, 0.045f, 0.024f, -0.07f), new MeshKit.Section(0.248f, 0.01f, 0.01f, -0.072f)), "ToeCap", leg.end, Vector3.zero, mOrange));
                Add(Shape(MeshKit.Loft("BootWelt", 2.4f, Sole(1f, 0.011f)), "Welt", leg.end, new Vector3(0f, -0.09f, 0f), mYellow));
                Add(Shape(MeshKit.Loft("BootSole", 3.4f, Sole(0.96f, 0.014f)), "Sole", leg.end, new Vector3(0f, -0.108f, 0f), mRubber));
                for (int i = 0; i < 4; i++) // laces: a bar and two eyelets each
                {
                    float y = 0.058f - i * 0.026f, z = 0.088f + i * 0.017f - (i == 0 ? 0.004f : 0f);
                    Add(Rod("Lace", leg.end, new Vector3(-0.042f, y, z), new Vector3(0.042f, y - 0.006f, z), 0.0055f, mPaper));
                    foreach (int e in Both) Add(Badge("Eyelet", leg.end, new Vector3(e * 0.046f, y - 0.003f, z + 0.002f), 0.008f, mBrass, new Vector3(e * 0.4f, 0.5f, 1f), Vector3.up));
                }
                foreach (int e in Both) Add(Shape(MeshKit.Tube("Bow", 0.004f, new Vector3(0f, 0f, 0f), new Vector3(0.03f, 0.018f, 0.008f), new Vector3(0.046f, 0.002f, 0.004f), new Vector3(0.026f, -0.008f, 0.006f), new Vector3(0f, 0f, 0f)), "Bow", leg.end, new Vector3(0f, 0.062f, 0.09f), mPaper, new Vector3(0f, e > 0 ? 0f : 180f, 0f)));
                Add(Shape(MeshKit.Tube("PullTab", 0.007f, new Vector3(-0.018f, 0.11f, -0.118f), new Vector3(-0.015f, 0.165f, -0.128f), new Vector3(0.015f, 0.165f, -0.128f), new Vector3(0.018f, 0.11f, -0.118f)), "PullTab", leg.end, Vector3.zero, mLeather));
                return leg;
            }
            rig.leftArm = Arm(-1);
            rig.rightArm = Arm(1);
            rig.leftLeg = Leg(-1);
            rig.rightLeg = Leg(1);

            // Hose from the pack to the blaster; the rig bends it every frame.
            var hose = new GameObject("Hose").AddComponent<MeshFilter>();
            hose.transform.SetParent(root, false);
            var hoseSkin = hose.gameObject.AddComponent<MeshRenderer>();
            hoseSkin.sharedMaterial = mHose;
            rig.hose = hose;
            parts.hose = hoseSkin;
            parts.all.Add(hoseSkin);
            return parts;
        }

        static Renderer[] Append(Renderer[] list, Renderer r)
        {
            ArrayUtility.Add(ref list, r);
            return list;
        }

        /// <summary>
        /// All those buttons and bolts would be hundreds of draws, so everything that moves together and
        /// shares a material becomes one mesh. Lists are updated to match.
        /// </summary>
        static void MergeJanitor(BodyParts look, Transform gun, List<Renderer> own)
        {
            var rig = look.rig;
            var joints = new HashSet<Transform> { rig.body, rig.head, gun, rig.leftFist.transform, rig.leftOpen.transform };
            foreach (var l in new[] { rig.leftArm, rig.rightArm, rig.leftLeg, rig.rightLeg }) { joints.Add(l.upper); joints.Add(l.lower); joints.Add(l.end); }
            foreach (var h in rig.heads) joints.Add(h.transform);
            foreach (var t in rig.tags) joints.Add(t.transform);
            joints.UnionWith(rig.eyes);
            joints.UnionWith(rig.brows);
            joints.UnionWith(rig.swimmers);
            joints.Add(rig.cannon);
            Transform JointOf(Transform t)
            {
                while (!joints.Contains(t)) t = t.parent;
                return t;
            }

            var tint = new HashSet<Renderer>(look.tint);
            var mine = new HashSet<Renderer>(own);
            look.all.RemoveAll(r => r != look.hose);
            look.tint.Clear();
            own.Clear();
            foreach (var joint in joints)
            {
                var groups = new Dictionary<(Material, bool, bool, ShadowCastingMode), List<CombineInstance>>();
                foreach (var r in joint.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (JointOf(r.transform) != joint) continue;
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var m = joint.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    var key = (r.sharedMaterial, tint.Contains(r), mine.Contains(r), r.shadowCastingMode);
                    if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = m.determinant < 0f ? MeshKit.Mirrored(mesh) : mesh, transform = m });
                    Object.DestroyImmediate(r.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(r);
                }
                foreach (var g in groups)
                {
                    var (mat, tinted, ownOnly, shadows) = g.Key;
                    var go = new GameObject(mat.name);
                    go.transform.SetParent(joint, false);
                    go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Combine("Janitor " + joint.name + " " + mat.name, g.Value);
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = shadows;
                    if (tinted) look.tint.Add(r);
                    if (ownOnly) own.Add(r);
                    if (joint == gun && !ownOnly) rig.gunParts = Append(rig.gunParts, r);
                    else if (joint == rig.cannon) rig.cannonParts = Append(rig.cannonParts, r);
                    else if (joint != gun) look.all.Add(r);
                }
            }
            void Tidy(Transform t)
            {
                for (int i = t.childCount - 1; i >= 0; i--) Tidy(t.GetChild(i));
                if (t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !joints.Contains(t)) Object.DestroyImmediate(t.gameObject);
            }
            foreach (var joint in joints)
                if (joint != null) for (int i = joint.childCount - 1; i >= 0; i--) Tidy(joint.GetChild(i));
        }

        static void BuildFist(Transform t, int k)
        {
            Box("Palm", t, new Vector3(k * 0.012f, 0f, -0.012f), new Vector3(0.082f, 0.1f, 0.085f), mGlove, 0.034f);
            for (int i = 0; i < 4; i++)
                Shape(MeshKit.Capsule(0.0155f, 0.085f), "Finger", t, new Vector3(-k * 0.004f, 0.036f - i * 0.025f, 0.034f - (i == 3 ? 0.005f : 0f)), mGlove, new Vector3(0f, k * 10f, 90f));
            Shape(MeshKit.Capsule(0.017f, 0.075f), "Thumb", t, new Vector3(-k * 0.036f, 0.034f, 0f), mGlove, new Vector3(64f, 0f, 0f));
            for (int i = 0; i < 4; i++) // knuckles, and grippy pads on the finger joints
            {
                Part(PrimitiveType.Sphere, "Knuckle", t, new Vector3(k * 0.036f, 0.036f - i * 0.025f, 0.022f), new Vector3(0.024f, 0.023f, 0.026f), mGlove);
                Box("Grip", t, new Vector3(-k * 0.004f, 0.036f - i * 0.025f, 0.0475f - (i == 3 ? 0.005f : 0f)), new Vector3(0.034f, 0.013f, 0.007f), mOrange, 0.003f, new Vector3(0f, k * 10f, 0f));
            }
            Box("BackPad", t, new Vector3(k * 0.051f, 0f, -0.018f), new Vector3(0.012f, 0.062f, 0.046f), mOrange, 0.005f);
        }

        static void BuildOpenHand(Transform t) // fingers point up (+Y), palm faces +Z
        {
            Box("Palm", t, new Vector3(0f, 0.035f, 0f), new Vector3(0.095f, 0.1f, 0.045f), mGlove, 0.022f);
            for (int i = 0; i < 4; i++)
                Shape(MeshKit.Capsule(0.0155f, i == 0 || i == 3 ? 0.085f : 0.1f), "Finger", t, new Vector3(-0.037f + i * 0.0247f, 0.112f, 0f), mGlove, new Vector3(0f, 0f, 12f - i * 8f));
            Shape(MeshKit.Capsule(0.017f, 0.08f), "Thumb", t, new Vector3(0.062f, 0.042f, 0.005f), mGlove, new Vector3(0f, 0f, -48f));
            Box("PalmPad", t, new Vector3(0f, 0.026f, 0.021f), new Vector3(0.066f, 0.05f, 0.012f), mOrange, 0.005f);
            for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, "Tip", t, new Vector3(-0.05f + i * 0.0335f, i == 0 || i == 3 ? 0.143f : 0.153f, 0.009f), new Vector3(0.022f, 0.028f, 0.016f), mOrange);
        }

        const int Robot = 4, Alien = 5, Granny = 6, Goldfish = 7;

        /// <summary>The human ones: the old hand, the keen one, the clever one, the grumpy one and the one who has seen it all.</summary>
        static void BuildFace(int who, Transform f, JanitorRig rig)
        {
            var hair = mHair[who];
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, f, p, s, m);

            Ball("Skin", Vector3.zero, new Vector3(0.33f, 0.365f, 0.325f), mSkin[who]);
            Ball("Neck", new Vector3(0f, -0.17f, -0.01f), Vector3.one * 0.17f, mSkin[who]);
            Ball("Nose", new Vector3(0f, -0.022f, 0.166f), who == 0 ? new Vector3(0.082f, 0.072f, 0.07f) : new Vector3(0.056f, 0.052f, 0.055f), mNose[who]);
            foreach (int k in new[] { -1, 1 })
            {
                Ball("Cheek", new Vector3(k * 0.092f, -0.048f, 0.112f), new Vector3(0.062f, 0.045f, 0.045f), mNose[who]);
                var eye = Pivot("Eye", f, new Vector3(k * 0.062f, 0.034f, 0.136f));
                Part(PrimitiveType.Sphere, "White", eye, Vector3.zero, new Vector3(0.076f, 0.086f, 0.06f), mEye);
                Part(PrimitiveType.Sphere, "Iris", eye, new Vector3(k * -0.004f, 0f, 0.022f), new Vector3(0.04f, 0.046f, 0.0195f), who % 2 == 0 ? mTeal : mLeather);
                Part(PrimitiveType.Sphere, "Pupil", eye, new Vector3(k * -0.004f, 0f, 0.0262f), new Vector3(0.023f, 0.027f, 0.015f), mPupil);
                Part(PrimitiveType.Sphere, "Glint", eye, new Vector3(0.007f, 0.011f, 0.0325f), Vector3.one * 0.01f, mEye);
                // Lids: a dome over the top of the eye, lower on the sleepy and the grumpy
                var dome = MeshKit.Lathe("Lid", V(0.5f, 0), V(0.483f, 0.13f), V(0.433f, 0.25f), V(0.354f, 0.354f), V(0.25f, 0.433f), V(0.13f, 0.483f), V(0, 0.5f));
                float droop = who == 3 ? 4f : who == 0 || who == Granny ? -16f : -38f;
                Shape(dome, "UpperLid", eye, new Vector3(0f, 0.002f, -0.001f), mSkin[who], new Vector3(droop, 0f, who == 3 ? k * 12f : 0f)).transform.localScale = new Vector3(0.086f, 0.094f, 0.07f);
                rig.eyes.Add(eye);
                float tilt = who == 3 ? k * 14f : k * -8f; // the grumpy one frowns
                var brow = Shape(MeshKit.Capsule(who == 0 || who == 3 ? 0.0135f : 0.009f, 0.075f), "Brow", f, new Vector3(k * 0.062f, who == 3 ? 0.092f : 0.102f, 0.147f), hair, new Vector3(0f, k * 18f, 90f + tilt));
                rig.brows.Add(brow.transform);
            }
            // Ears, chin and laughter lines
            foreach (int k in Both)
            {
                Ball("EarLobe", new Vector3(k * 0.168f, 0f, -0.012f), new Vector3(0.034f, 0.078f, 0.056f), mSkin[who]);
                Ball("EarInner", new Vector3(k * 0.178f, 0.002f, -0.006f), new Vector3(0.022f, 0.05f, 0.034f), mNose[who]);
                Ball("Nostril", new Vector3(k * 0.021f, -0.034f, 0.166f), new Vector3(0.032f, 0.028f, 0.034f), mNose[who]);
                if (who == 0 || who == 3 || who == Granny)
                    for (int i = 0; i < 2; i++)
                        Shape(MeshKit.Tube($"Crow{k}{i}", 0.0026f, new Vector3(k * 0.112f, 0.04f - i * 0.012f, 0.122f), new Vector3(k * 0.126f, 0.043f - i * 0.018f, 0.108f), new Vector3(k * 0.137f, 0.049f - i * 0.026f, 0.092f)), "Wrinkle", f, Vector3.zero, mNose[who]);
            }
            Ball("Chin", new Vector3(0f, -0.142f, 0.1f), new Vector3(0.105f, 0.07f, 0.08f), mSkin[who]);
            if (who != 0)
            {
                float mid = who == 3 ? 0.012f : -0.014f;
                Shape(MeshKit.Tube($"Mouth{who}", 0.0068f, new Vector3(-0.046f, -0.084f, 0.137f), new Vector3(-0.02f, -0.084f + mid, 0.151f), new Vector3(0.02f, -0.084f + mid, 0.151f), new Vector3(0.046f, who == 1 ? -0.072f : -0.084f, 0.137f)), "Mouth", f, Vector3.zero, who == Granny ? mLipstick : mPupil);
                Ball("Lip", new Vector3(0f, -0.1f + mid * 0.6f, 0.139f), new Vector3(0.052f, 0.02f, 0.024f), who == Granny ? mLipstick : mNose[who]);
                if (who == 1) foreach (int k in Both) Box("Tooth", f, new Vector3(k * 0.0065f, -0.0985f, 0.1515f), new Vector3(0.012f, 0.012f, 0.006f), mEye, 0.002f);
            }

            switch (who)
            {
                case 0: // walrus moustache, and a cap worn since the beginning of time
                    var tache = MeshKit.SmoothLathe("Tache", V(0, -0.075f), V(0.012f, -0.06f), V(0.027f, -0.02f), V(0.03f, 0.02f), V(0.018f, 0.045f), V(0, 0.05f));
                    foreach (int k in new[] { -1, 1 })
                    {
                        Shape(tache, "Moustache", f, new Vector3(k * 0.036f, -0.068f, 0.152f), hair, new Vector3(-12f, k * 20f, k * 66f));
                        Ball("Sideburn", new Vector3(k * 0.15f, 0f, 0.02f), new Vector3(0.04f, 0.13f, 0.09f), hair);
                    }
                    Shape(MeshKit.SmoothLathe("Cap", V(0.172f, 0), V(0.174f, 0.04f), V(0.15f, 0.095f), V(0.08f, 0.125f), V(0, 0.13f)), "Cap", f, new Vector3(0f, 0.092f, -0.008f), mTeal, new Vector3(-7f, 0f, 0f));
                    Shape(MeshKit.Torus(0.172f, 0.009f), "CapBand", f, new Vector3(0f, 0.098f, -0.008f), mOrange, new Vector3(-7f, 0f, 0f));
                    Part(PrimitiveType.Sphere, "CapButton", f, new Vector3(0f, 0.222f, -0.024f), new Vector3(0.026f, 0.016f, 0.026f), mOrange);
                    for (int i = 0; i < 5; i++) Ball("BackHair", new Vector3(-0.1f + i * 0.05f, 0.03f, -0.145f + Mathf.Abs(i - 2) * 0.016f), new Vector3(0.062f, 0.12f, 0.05f), hair);
                    Ball("Peak", new Vector3(0f, 0.114f, 0.12f), new Vector3(0.24f, 0.018f, 0.19f), mChar);
                    Badge("CapPatch", f, new Vector3(0f, 0.152f, 0.158f), 0.028f, Picture("patch"), new Vector3(0f, 0.35f, 1f), Vector3.up);
                    break;
                case 1: // top bun, freckles, lopsided grin
                    Ball("Hair", new Vector3(0f, 0.03f, -0.026f), new Vector3(0.362f, 0.366f, 0.335f), hair);
                    Ball("Fringe", new Vector3(-0.05f, 0.142f, 0.085f), new Vector3(0.21f, 0.08f, 0.13f), hair).transform.localRotation = Quaternion.Euler(30f, 0f, 16f);
                    for (int i = 0; i < 7; i++) // strands combed back over the top
                        Shape(MeshKit.Tube($"Strand{i}", 0.0055f, new Vector3(-0.11f + i * 0.036f, 0.142f, 0.12f - Mathf.Abs(i - 3) * 0.012f), new Vector3(-0.1f + i * 0.033f, 0.196f, 0.04f), new Vector3(-0.06f + i * 0.02f, 0.216f, -0.03f)), "Strand", f, Vector3.zero, hair);
                    foreach (int k in Both) Ball("Earring", new Vector3(k * 0.176f, -0.046f, -0.008f), Vector3.one * 0.016f, mBrass);
                    Ball("Bun", new Vector3(0f, 0.215f, -0.05f), new Vector3(0.12f, 0.1f, 0.12f), hair);
                    Shape(MeshKit.Torus(0.045f, 0.012f), "Bobble", f, new Vector3(0f, 0.186f, -0.046f), mYellow);
                    foreach (int k in new[] { -1, 1 })
                    for (int i = 0; i < 3; i++) Ball("Freckle", new Vector3(k * (0.07f + i * 0.017f), -0.018f - i % 2 * 0.013f, 0.1515f - i * 0.0085f), Vector3.one * 0.0085f, mHair[0]);
                    break;
                case 2: // round glasses and an explosion of curls
                    var rnd = new System.Random(4);
                    for (int i = 0; i < 46; i++)
                    {
                        float a = (float)rnd.NextDouble() * 6.283f, h = (float)rnd.NextDouble(), w = Mathf.Sqrt(1f - h * h);
                        var d = new Vector3(Mathf.Cos(a) * w, h, Mathf.Sin(a) * w);
                        if (d.z > 0.35f && d.y < 0.72f) continue;
                        Ball("Curl", Vector3.Scale(d, new Vector3(0.158f, 0.178f, 0.152f)) + new Vector3(0f, -0.005f, -0.012f), Vector3.one * (0.075f + 0.035f * (float)rnd.NextDouble()), hair);
                    }
                    foreach (int k in new[] { -1, 1 })
                    {
                        Shape(MeshKit.Torus(0.053f, 0.0065f), "Glasses", f, new Vector3(k * 0.063f, 0.032f, 0.176f), mBrass, FaceForward);
                        Rod("GlassesArm", f, new Vector3(k * 0.115f, 0.04f, 0.17f), new Vector3(k * 0.162f, 0.045f, 0.02f), 0.005f, mBrass);
                    }
                    Rod("Bridge", f, new Vector3(-0.012f, 0.04f, 0.178f), new Vector3(0.012f, 0.04f, 0.178f), 0.005f, mBrass);
                    break;
                case Granny: // curlers in, cat-eye glasses on, ready for anything
                    Ball("Hair", new Vector3(0f, 0.042f, -0.03f), new Vector3(0.352f, 0.345f, 0.32f), hair);
                    foreach (int k in Both) Ball("SideHair", new Vector3(k * 0.158f, 0.02f, 0.01f), new Vector3(0.05f, 0.15f, 0.12f), hair);
                    for (int ring = 0; ring < 4; ring++) // rolled up in rows, front to back
                    {
                        float a = (-22f + ring * 34f) * Mathf.Deg2Rad;
                        var at = new Vector3(0f, 0.04f + 0.172f * Mathf.Cos(a), -0.03f - 0.165f * Mathf.Sin(a));
                        for (int i = -1; i <= 1; i++)
                        {
                            var p = at + new Vector3(i * 0.092f, -Mathf.Abs(i) * 0.034f, 0f);
                            var roll = new Vector3(0f, 0f, 90f - i * 26f);
                            Shape(MeshKit.Capsule(0.03f, 0.086f), "Lock", f, p, hair, roll);
                            foreach (int e in Both) Shape(MeshKit.Torus(0.026f, 0.0075f), "Curler", f, p + Quaternion.Euler(roll) * new Vector3(0f, e * 0.036f, 0f), (ring + i) % 2 == 0 ? mCurler : mTeal, roll);
                        }
                    }
                    foreach (int k in Both)
                    {
                        Squash(Shape(MeshKit.Torus(0.052f, 0.0075f), "Glasses", f, new Vector3(k * 0.063f, 0.03f, 0.177f), mLipstick, FaceForward), 1f, 1f, 0.86f);
                        Rod("GlassesWing", f, new Vector3(k * 0.094f, 0.062f, 0.177f), new Vector3(k * 0.132f, 0.092f, 0.168f), 0.0085f, mLipstick);
                        Rod("GlassesArm", f, new Vector3(k * 0.114f, 0.045f, 0.17f), new Vector3(k * 0.166f, 0.045f, 0.02f), 0.005f, mLipstick);
                        Ball("Pearl", new Vector3(k * 0.176f, -0.052f, -0.008f), Vector3.one * 0.026f, mEye);
                    }
                    Rod("Bridge", f, new Vector3(-0.013f, 0.036f, 0.179f), new Vector3(0.013f, 0.036f, 0.179f), 0.005f, mLipstick);
                    for (int i = 0; i < 9; i++) Ball("Necklace", new Vector3((i - 4) * 0.025f, -0.196f - 0.012f * (1f - Mathf.Abs(i - 4) / 4f), 0.075f + 0.024f * Mathf.Cos((i - 4) * 0.36f)), Vector3.one * 0.023f, mEye);
                    break;
                default: // a beard you could lose a spanner in
                    Ball("Beard", new Vector3(0f, -0.115f, 0.045f), new Vector3(0.31f, 0.2f, 0.245f), hair);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Ball("BeardSide", new Vector3(k * 0.135f, -0.045f, 0.04f), new Vector3(0.075f, 0.18f, 0.15f), hair);
                        Shape(MeshKit.Capsule(0.017f, 0.075f), "Moustache", f, new Vector3(k * 0.03f, -0.062f, 0.158f), hair, new Vector3(0f, k * 16f, 90f - k * 18f));
                    }
                    for (int i = 0; i < 9; i++) // locks in the beard
                    {
                        float a = (i - 4) * 0.29f;
                        Shape(MeshKit.Capsule(0.021f, 0.12f), "Lock", f, new Vector3(Mathf.Sin(a) * 0.128f, -0.143f + Mathf.Abs(i - 4) * 0.009f, 0.045f + Mathf.Cos(a) * 0.105f), hair, new Vector3(-10f, 0f, (i - 4) * 7f));
                    }
                    Ball("Hair", new Vector3(0f, 0.045f, -0.036f), new Vector3(0.352f, 0.345f, 0.315f), hair);
                    Squash(Shape(MeshKit.Lathe("Headband", V(0.171f, -0.02f), V(0.177f, -0.016f), V(0.177f, 0.016f), V(0.171f, 0.02f)), "Headband", f, new Vector3(0f, 0.108f, 0f), mRedPaint, new Vector3(-8f, 0f, 0f)), 0.95f, 1f, 0.92f);
                    break;
            }
        }

        static Transform RoundEye(JanitorRig rig, Transform f, Vector3 at, float size, Material iris)
        {
            var eye = Pivot("Eye", f, at);
            Part(PrimitiveType.Sphere, "White", eye, Vector3.zero, new Vector3(size, size, size * 0.72f), mEye);
            Part(PrimitiveType.Sphere, "Iris", eye, new Vector3(0f, 0f, size * 0.27f), new Vector3(size * 0.54f, size * 0.54f, size * 0.24f), iris);
            Part(PrimitiveType.Sphere, "Pupil", eye, new Vector3(0f, 0f, size * 0.325f), new Vector3(size * 0.31f, size * 0.31f, size * 0.18f), mPupil);
            Part(PrimitiveType.Sphere, "Glint", eye, new Vector3(size * 0.1f, size * 0.14f, size * 0.4f), Vector3.one * size * 0.13f, mEye);
            rig.eyes.Add(eye);
            return eye;
        }

        /// <summary>Beep: an old cleaning robot. It's wearing the helmet to be polite.</summary>
        static void BuildRobot(Transform f, JanitorRig rig)
        {
            Box("Skull", f, new Vector3(0f, 0.012f, -0.012f), new Vector3(0.3f, 0.26f, 0.25f), mSteel, 0.05f);
            Box("FacePlate", f, new Vector3(0f, 0.022f, 0.108f), new Vector3(0.256f, 0.205f, 0.034f), mShell, 0.03f);
            Box("Jaw", f, new Vector3(0f, -0.128f, 0.012f), new Vector3(0.21f, 0.062f, 0.2f), mChar, 0.022f);
            Shape(MeshKit.Lathe("RobotNeck", V(0.06f, -0.06f), V(0.06f, 0f), V(0.05f, 0.03f)), "Neck", f, new Vector3(0f, -0.185f, 0f), mChar);
            foreach (int k in Both)
            {
                Shape(MeshKit.Lathe("Socket", V(0.05f, 0f), V(0.05f, 0.022f), V(0.041f, 0.026f), V(0.039f, 0.006f), V(0, 0.006f)), "Socket", f, new Vector3(k * 0.064f, 0.046f, 0.122f), mBrass, FaceForward);
                var eye = Pivot("Eye", f, new Vector3(k * 0.064f, 0.046f, 0.136f));
                Part(PrimitiveType.Sphere, "Lens", eye, Vector3.zero, new Vector3(0.074f, 0.074f, 0.028f), mLampCool);
                Part(PrimitiveType.Sphere, "Pupil", eye, new Vector3(-k * 0.004f, 0f, 0.0105f), new Vector3(0.026f, 0.026f, 0.012f), mPupil);
                rig.eyes.Add(eye);
                rig.brows.Add(Box("Brow", f, new Vector3(k * 0.064f, 0.109f, 0.134f), new Vector3(0.078f, 0.014f, 0.02f), mChar, 0.005f, new Vector3(0f, 0f, k * -7f)).transform);
                Shape(MeshKit.Lathe("RobotEar", V(0.044f, 0), V(0.044f, 0.014f), V(0.026f, 0.02f), V(0.026f, 0.034f), V(0, 0.034f)), "Ear", f, new Vector3(k * 0.148f, 0.01f, -0.01f), mOrange, new Vector3(0f, 0f, k * -90f));
                foreach (int e in Both) Bolt(f, new Vector3(k * 0.112f, 0.022f + e * 0.086f, 0.1255f), Vector3.forward, 0.008f);
                Part(PrimitiveType.Sphere, "Blush", f, new Vector3(k * 0.097f, -0.028f, 0.123f), new Vector3(0.036f, 0.026f, 0.01f), mPlunger);
            }
            // A speaker for a mouth, under a moustache made from a scrubbing brush
            Box("Speaker", f, new Vector3(0f, -0.07f, 0.121f), new Vector3(0.12f, 0.036f, 0.016f), mPupil, 0.006f);
            for (int i = 0; i < 6; i++) Box("Slot", f, new Vector3(-0.045f + i * 0.018f, -0.07f, 0.1295f), new Vector3(0.006f, 0.034f, 0.005f), mBrass, 0.002f);
            Box("BrushBack", f, new Vector3(0f, -0.018f, 0.138f), new Vector3(0.124f, 0.014f, 0.024f), mWood, 0.005f);
            for (int i = 0; i < 13; i++) Shape(MeshKit.Capsule(0.0062f, 0.036f), "Bristle", f, new Vector3(-0.054f + i * 0.009f, -0.037f - i % 2 * 0.002f, 0.139f + i % 3 * 0.003f), mPaper, new Vector3(-6f, 0f, (i - 6) * 3.2f));
            // A warning light and a spring on top
            Shape(MeshKit.Lathe("LightBase", V(0.042f, 0), V(0.042f, 0.012f), V(0.034f, 0.018f), V(0, 0.018f)), "LightBase", f, new Vector3(0f, 0.14f, -0.02f), mChar);
            Shape(MeshKit.SmoothLathe("LightDome", V(0.029f, 0f), V(0.03f, 0.022f), V(0.021f, 0.044f), V(0, 0.052f)), "LightDome", f, new Vector3(0f, 0.156f, -0.02f), mAmber);
            var spring = new List<Vector3>();
            for (int i = 0; i <= 36; i++) { float a = i * 0.7f; spring.Add(new Vector3(0.095f + 0.012f * Mathf.Cos(a), 0.136f + i * 0.0017f, -0.02f + 0.012f * Mathf.Sin(a))); }
            Shape(MeshKit.Tube("Spring", 0.0028f, spring.ToArray()), "Spring", f, Vector3.zero, mBrass);
            Part(PrimitiveType.Sphere, "SpringTip", f, new Vector3(0.095f, 0.207f, -0.02f), Vector3.one * 0.026f, mRed);
        }

        /// <summary>Zib: came to the station as a stain, stayed for the pay.</summary>
        static void BuildAlien(Transform f, JanitorRig rig)
        {
            GameObject Ball(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, f, p, s, m);
            Material skin = mSkin[Alien], dark = mHair[Alien];
            Ball("Skull", new Vector3(0f, 0.03f, -0.012f), new Vector3(0.375f, 0.32f, 0.32f), skin);
            Ball("Muzzle", new Vector3(0f, -0.085f, 0.03f), new Vector3(0.27f, 0.2f, 0.24f), skin);
            Ball("Neck", new Vector3(0f, -0.18f, -0.01f), Vector3.one * 0.13f, skin);
            // Three eyes, so nothing is ever missed
            var lid = MeshKit.Lathe("Lid", V(0.5f, 0), V(0.483f, 0.13f), V(0.433f, 0.25f), V(0.354f, 0.354f), V(0.25f, 0.433f), V(0.13f, 0.483f), V(0, 0.5f));
            for (int i = -1; i <= 1; i++)
            {
                float size = i == 0 ? 0.094f : 0.08f;
                var eye = RoundEye(rig, f, new Vector3(i * 0.09f, i == 0 ? 0.092f : 0.03f, i == 0 ? 0.13f : 0.127f), size, i == 0 ? mPlunger : mTeal);
                Shape(lid, "UpperLid", eye, new Vector3(0f, 0.002f, -0.001f), dark, new Vector3(-34f, 0f, i * -10f)).transform.localScale = new Vector3(size * 1.13f, size * 1.1f, size * 0.84f);
            }
            // A wide grin with one tooth in it
            Shape(MeshKit.Tube("AlienGrin", 0.0075f, new Vector3(-0.088f, -0.052f, 0.124f), new Vector3(-0.05f, -0.092f, 0.145f), new Vector3(0f, -0.104f, 0.152f), new Vector3(0.05f, -0.092f, 0.145f), new Vector3(0.088f, -0.052f, 0.124f)), "Mouth", f, Vector3.zero, mPupil);
            Box("Tooth", f, new Vector3(0.03f, -0.107f, 0.152f), new Vector3(0.018f, 0.022f, 0.008f), mEye, 0.003f, new Vector3(0f, 0f, 9f));
            foreach (int k in Both)
            {
                Ball("Nostril", new Vector3(k * 0.012f, -0.022f, 0.147f), new Vector3(0.009f, 0.014f, 0.008f), dark);
                Shape(MeshKit.Tube("Feeler" + k, 0.0085f, new Vector3(k * 0.07f, 0.165f, 0f), new Vector3(k * 0.095f, 0.2f, 0.015f), new Vector3(k * 0.125f, 0.212f, 0.045f)), "Feeler", f, Vector3.zero, skin);
                Ball("FeelerTip", new Vector3(k * 0.129f, 0.212f, 0.052f), Vector3.one * 0.036f, mYellow);
                Squash(Shape(MeshKit.SmoothLathe("AlienEar", V(0.045f, 0f), V(0.04f, 0.03f), V(0.018f, 0.062f), V(0, 0.07f)), "Ear", f, new Vector3(k * 0.172f, 0.01f, -0.01f), skin, new Vector3(0f, 0f, k * -78f)), 1f, 1f, 0.45f);
                for (int i = 0; i < 3; i++) Ball("Spot", new Vector3(k * (0.142f + i % 2 * 0.018f), 0.062f - i * 0.052f + (k > 0 ? 0.012f : 0f), 0.1f - i % 2 * 0.026f), Vector3.one * (0.036f - i * 0.006f), dark);
            }
            for (int i = 0; i < 4; i++) Ball("CrownSpot", new Vector3(-0.055f + i * 0.036f, 0.18f - i % 2 * 0.006f, -0.02f + i % 3 * 0.024f), Vector3.one * (0.034f - i % 2 * 0.01f), dark);
        }

        /// <summary>Finn: a goldfish in a helmet full of water. Nobody asks how the arms work.</summary>
        static void BuildGoldfish(Transform f, JanitorRig rig)
        {
            Part(PrimitiveType.Sphere, "Water", f, new Vector3(0f, 0.022f, -0.012f), Vector3.one * 0.52f, mWater).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            Part(PrimitiveType.Sphere, "Gravel", f, new Vector3(0f, -0.19f, 0f), new Vector3(0.33f, 0.075f, 0.33f), mGravel);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.4f, r = 0.03f + 0.0075f * i;
                Part(PrimitiveType.Sphere, "Pebble", f, new Vector3(Mathf.Cos(a) * r, -0.157f - r * 0.1f, Mathf.Sin(a) * r), Vector3.one * (0.022f + i % 3 * 0.007f), i % 4 == 0 ? mTeal : i % 4 == 2 ? mPlunger : mGravel);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -0.125f + i * 0.026f, h = 0.17f - Mathf.Abs(i - 1.4f) * 0.036f;
                Shape(MeshKit.Tube($"Weed{i}", 0.008f, new Vector3(x, -0.165f, -0.05f), new Vector3(x + 0.014f, -0.165f + h * 0.4f, -0.055f), new Vector3(x - 0.012f, -0.165f + h * 0.75f, -0.048f), new Vector3(x + 0.008f, -0.165f + h, -0.055f)), "Weed", f, Vector3.zero, mLeaf);
            }
            // A tiny toilet instead of the usual tiny castle
            Shape(MeshKit.SmoothLathe("TinyLoo", V(0.014f, 0f), V(0.012f, 0.014f), V(0.024f, 0.034f), V(0.026f, 0.04f), V(0.018f, 0.04f), V(0, 0.03f)), "TinyLoo", f, new Vector3(0.105f, -0.166f, 0.03f), mEye);
            Box("TinyTank", f, new Vector3(0.112f, -0.12f, 0.002f), new Vector3(0.04f, 0.04f, 0.018f), mEye, 0.005f, new Vector3(0f, -14f, 0f));

            var fish = Pivot("Fish", f, new Vector3(0f, 0.018f, 0.01f));
            rig.swimmers.Add(fish);
            GameObject Bit(string n, Vector3 p, Vector3 s, Material m) => Part(PrimitiveType.Sphere, n, fish, p, s, m);
            Material gold = mSkin[Goldfish], light = mHair[Goldfish];
            Bit("Body", Vector3.zero, new Vector3(0.2f, 0.215f, 0.27f), gold);
            Bit("Belly", new Vector3(0f, -0.035f, 0.016f), new Vector3(0.168f, 0.16f, 0.226f), light);
            Bit("Rump", new Vector3(0f, 0.005f, -0.112f), new Vector3(0.09f, 0.115f, 0.13f), gold);
            var fin = MeshKit.SmoothLathe("Fin", V(0.012f, 0f), V(0.036f, 0.035f), V(0.05f, 0.075f), V(0.034f, 0.1f), V(0, 0.106f));
            Squash(Shape(fin, "TopFin", fish, new Vector3(0f, 0.082f, -0.02f), light, new Vector3(-26f, 0f, 0f)), 0.2f, 0.9f, 1.25f);
            foreach (int k in Both)
            {
                Squash(Shape(fin, "TailFin", fish, new Vector3(0f, 0.005f, -0.15f), light, new Vector3(-90f + k * 34f, 0f, 0f)), 0.18f, 0.9f, 0.95f);
                Squash(Shape(fin, "SideFin", fish, new Vector3(k * 0.086f, -0.03f, 0f), light, new Vector3(-24f, 0f, k * -112f)), 0.95f, 0.72f, 0.2f);
                // Eyes that see everything except the glass
                var eye = RoundEye(rig, fish, new Vector3(k * 0.068f, 0.045f, 0.094f), 0.082f, mTeal);
                eye.localRotation = Quaternion.Euler(-4f, k * 24f, 0f);
                Bit("Cheek", new Vector3(k * 0.066f, -0.024f, 0.098f), new Vector3(0.036f, 0.026f, 0.02f), mPlunger);
            }
            Shape(MeshKit.Torus(0.019f, 0.0095f), "Lips", fish, new Vector3(0f, -0.032f, 0.132f), mPlunger, FaceForward);
            Part(PrimitiveType.Sphere, "MouthHole", fish, new Vector3(0f, -0.032f, 0.127f), new Vector3(0.03f, 0.03f, 0.014f), mPupil);
            // A very small cap, for working hours
            Shape(MeshKit.SmoothLathe("TinyCap", V(0.056f, 0), V(0.057f, 0.014f), V(0.042f, 0.034f), V(0, 0.042f)), "TinyCap", fish, new Vector3(0f, 0.094f, 0.04f), mTeal, new Vector3(14f, 0f, 0f));
            Bit("TinyPeak", new Vector3(0f, 0.09f, 0.09f), new Vector3(0.09f, 0.008f, 0.07f), mChar).transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            for (int i = 0; i < 5; i++) Part(PrimitiveType.Sphere, "AirBubble", f, new Vector3(0.1f + i % 2 * 0.018f, -0.05f + i * 0.045f, 0.08f - i * 0.008f), Vector3.one * (0.012f + i % 3 * 0.004f), mBubble);
        }

        /// <summary>
        /// The Sudslinger water blaster. `tint` takes the player's colour; `ownOnly` are the hands and
        /// sleeves only the player holding it sees (everyone else sees the real arms).
        /// </summary>
        static void BuildSprayer(Transform gun, List<Renderer> tint, List<Renderer> ownOnly)
        {
            Box("Body", gun, Vector3.zero, new Vector3(0.078f, 0.09f, 0.28f), mShell, 0.026f);
            Box("Stripe", gun, new Vector3(0f, 0f, 0.075f), new Vector3(0.082f, 0.094f, 0.03f), mOrange, 0.026f);
            Box("Spine", gun, new Vector3(0f, 0.044f, -0.01f), new Vector3(0.05f, 0.02f, 0.25f), mChar, 0.008f);
            foreach (int k in new[] { -1, 1 })
            {
                Card("Label", gun, new Vector3(k * 0.0396f, 0.004f, -0.025f), V(0.135f, 0.035f), Picture("blaster_label", 0.6f), new Vector3(0f, k * -90f, 0f));
                foreach (float z in new[] { -0.12f, 0.112f })
                    Shape(MeshKit.Lathe("Screw", V(0.0065f, 0), V(0.0065f, 0.002f), V(0, 0.003f)), "Screw", gun, new Vector3(k * 0.0385f, 0.022f, z), mSteel, new Vector3(0f, 0f, k * -90f));
                for (int i = 0; i < 3; i++) Box("Vent", gun, new Vector3(k * 0.0385f, -0.026f, -0.06f + i * 0.02f), new Vector3(0.004f, 0.016f, 0.009f), mRubber, 0.0015f);
            }

            // Water bottle clipped on top, with a pressure line to the barrel
            Shape(MeshKit.Capsule(0.037f, 0.19f), "Bottle", gun, new Vector3(0f, 0.09f, -0.03f), mBottle, FaceForward);
            foreach (float z in new[] { -0.085f, 0.025f })
            {
                Shape(MeshKit.Torus(0.038f, 0.0055f), "Clip", gun, new Vector3(0f, 0.09f, z), mChar, FaceForward);
                Box("ClipFoot", gun, new Vector3(0f, 0.052f, z), new Vector3(0.03f, 0.016f, 0.014f), mChar, 0.004f);
            }
            Shape(MeshKit.Lathe("BottleCap", V(0.02f, 0), V(0.02f, 0.022f), V(0.012f, 0.028f), V(0, 0.028f)), "BottleCap", gun, new Vector3(0f, 0.09f, 0.058f), mOrange, FaceForward);
            Shape(MeshKit.Tube("Feed", 0.0075f, new Vector3(0f, 0.09f, 0.085f), new Vector3(0f, 0.088f, 0.12f), new Vector3(0f, 0.06f, 0.15f), new Vector3(0f, 0.022f, 0.165f)), "Feed", gun, Vector3.zero, mBrass);

            // Gauge on the back, where the user can read it
            var back = Quaternion.Euler(-62f, 0f, 0f);
            var gaugeAt = new Vector3(-0.03f, 0.062f, -0.125f);
            Shape(MeshKit.Lathe("GaugeCup", V(0, 0), V(0.022f, 0), V(0.026f, 0.012f), V(0.026f, 0.018f), V(0.023f, 0.018f)), "Gauge", gun, gaugeAt, mBrass, back.eulerAngles);
            Badge("GaugeFace", gun, gaugeAt + back * new Vector3(0f, 0.0165f, 0f), 0.0235f, Picture("gauge"), back * Vector3.up, back * Vector3.forward);

            // Barrel with cooling fins and a brass nozzle
            Shape(MeshKit.Lathe("Barrel", V(0.032f, 0), V(0.032f, 0.02f), V(0.019f, 0.03f), V(0.019f, 0.16f), V(0.026f, 0.165f), V(0.031f, 0.21f), V(0.021f, 0.21f), V(0.016f, 0.18f), V(0, 0.18f)), "Barrel", gun, new Vector3(0f, 0f, 0.14f), mChar, FaceForward);
            for (int i = 0; i < 5; i++) Shape(MeshKit.Torus(0.0215f, 0.0045f), "Fin", gun, new Vector3(0f, 0f, 0.225f + i * 0.014f), mSteel, FaceForward);
            Shape(MeshKit.Torus(0.0295f, 0.006f), "TipRing", gun, new Vector3(0f, 0f, 0.338f), mBrass, FaceForward);

            // Grip, trigger, guard, foregrip
            Box("Grip", gun, new Vector3(0f, -0.085f, -0.085f), new Vector3(0.042f, 0.12f, 0.055f), mChar, 0.016f, new Vector3(14f, 0f, 0f));
            Box("Trigger", gun, new Vector3(0f, -0.062f, -0.028f), new Vector3(0.014f, 0.038f, 0.012f), mRedPaint, 0.005f, new Vector3(-16f, 0f, 0f));
            Shape(MeshKit.Tube("Guard", 0.0055f, new Vector3(0f, -0.045f, 0.008f), new Vector3(0f, -0.085f, 0f), new Vector3(0f, -0.1f, -0.03f), new Vector3(0f, -0.098f, -0.065f)), "Guard", gun, Vector3.zero, mChar);
            Box("ForeGrip", gun, new Vector3(0f, -0.075f, 0.075f), new Vector3(0.04f, 0.075f, 0.05f), mOrange, 0.016f);
            Shape(MeshKit.Lathe("HosePort", V(0.022f, 0), V(0.022f, 0.02f), V(0.014f, 0.024f), V(0.014f, 0.036f), V(0, 0.036f)), "HosePort", gun, new Vector3(0f, -0.012f, -0.138f), mBrass, new Vector3(-90f, 0f, 0f));

            // Regulator knob, coiled pipe, sights, heat shield, tape and a sticker
            Shape(MeshKit.Lathe("Regulator", V(0.017f, 0), V(0.019f, 0.004f), V(0.019f, 0.016f), V(0.012f, 0.019f), V(0, 0.019f)), "Regulator", gun, new Vector3(0.039f, 0.018f, -0.092f), mRedPaint, new Vector3(0f, 0f, -90f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Box("KnobRib", gun, new Vector3(0.049f, 0.018f + 0.0185f * Mathf.Sin(a), -0.092f + 0.0185f * Mathf.Cos(a)), new Vector3(0.011f, 0.005f, 0.005f), mRedPaint, 0.002f, new Vector3(-i * 45f, 0f, 0f));
            }
            var coil = new List<Vector3>();
            for (int i = 0; i <= 40; i++) { float a = i * 0.785f; coil.Add(new Vector3(0.0245f * Mathf.Cos(a), 0.0245f * Mathf.Sin(a), 0.155f + i * 0.00125f)); }
            Shape(MeshKit.Tube("Coil", 0.0032f, coil.ToArray()), "Coil", gun, Vector3.zero, mBrass);
            Box("Sight", gun, new Vector3(0f, 0.034f, 0.315f), new Vector3(0.006f, 0.022f, 0.012f), mOrange, 0.002f);
            foreach (int k in Both)
            {
                Box("HeatShield", gun, new Vector3(k * 0.031f, 0f, 0.245f), new Vector3(0.006f, 0.034f, 0.1f), mShell, 0.0025f);
                for (int i = 0; i < 4; i++) Box("ShieldSlot", gun, new Vector3(k * 0.0337f, 0f, 0.21f + i * 0.023f), new Vector3(0.002f, 0.02f, 0.009f), mPupil, 0.0008f);
                foreach (int e in Both) Rod("ShieldStay", gun, new Vector3(k * 0.012f, 0f, 0.245f + e * 0.042f), new Vector3(k * 0.031f, 0f, 0.245f + e * 0.042f), 0.004f, mSteel);
                for (int i = 0; i < 4; i++) Box("GripRib", gun, new Vector3(k * 0.0205f, -0.053f - i * 0.0165f, -0.076f - i * 0.0042f), new Vector3(0.005f, 0.0065f, 0.042f), mRubber, 0.002f, new Vector3(14f, 0f, 0f));
            }
            for (int i = 0; i < 3; i++) Box("ForeRib", gun, new Vector3(0f, -0.055f - i * 0.018f, 0.075f), new Vector3(0.0435f, 0.006f, 0.0535f), mChar, 0.002f);
            for (int i = 0; i < 6; i++) Part(PrimitiveType.Sphere, "Fizz", gun, new Vector3(0.012f * Mathf.Sin(i * 2.4f), 0.1225f - i % 2 * 0.004f, -0.1f + i * 0.026f), Vector3.one * (0.008f + i % 3 * 0.003f), mEye); // bubbles in the bottle
            Shape(MeshKit.Lathe("BottleBand", V(0.0375f, 0), V(0.0375f, 0.034f)), "BottleBand", gun, new Vector3(0f, 0.09f, -0.047f), mShell, FaceForward);
            Card("Soap", gun, new Vector3(-0.0396f, -0.022f, -0.108f), V(0.03f, 0.03f), Picture("soap_sticker"), new Vector3(0f, 90f, -9f));
            Box("Tape", gun, new Vector3(0f, -0.008f, 0.118f), new Vector3(0.0815f, 0.093f, 0.017f), mPaper, 0.008f, new Vector3(0f, 0f, 1.5f));
            // Lucky duck on a chain
            Rod("DuckChain", gun, new Vector3(-0.034f, -0.046f, 0.1f), new Vector3(-0.036f, -0.074f, 0.1f), 0.0014f, mBrass);
            Duck(gun, new Vector3(-0.036f, -0.102f, 0.1f), 0.036f, -40f);

            // First-person hands
            int before = gun.childCount;
            void OwnHand(int k, Vector3 at, Vector3 wrist, Vector3 elbow)
            {
                var h = Pivot("OwnHand", gun, at);
                h.localRotation = Quaternion.Euler(14f, 0f, 0f);
                BuildFist(h, k);
                var dir = Quaternion.FromToRotation(Vector3.up, elbow - wrist).eulerAngles;
                Shape(MeshKit.SmoothLathe("OwnCuff", V(0.034f, -0.03f), V(0.042f, 0f), V(0.05f, 0.03f), V(0.066f, 0.06f), V(0.06f, 0.06f), V(0.045f, 0.03f)), "OwnCuff", gun, wrist, mGlove, dir);
                tint.Add(Rod("OwnSleeve", gun, wrist, elbow, 0.047f, mSuit).GetComponent<Renderer>());
                for (int i = 0; i < 3; i++)
                    tint.Add(Shape(MeshKit.Torus(0.047f, 0.009f), "OwnFold", gun, Vector3.Lerp(wrist, elbow, 0.3f + i * 0.055f), mSuit, dir).GetComponent<Renderer>());
            }
            OwnHand(1, new Vector3(0f, -0.092f, -0.088f), new Vector3(0.012f, -0.115f, -0.15f), new Vector3(0.1f, -0.33f, -0.52f));
            OwnHand(-1, new Vector3(0f, -0.085f, 0.073f), new Vector3(-0.035f, -0.12f, 0.03f), new Vector3(-0.3f, -0.38f, -0.32f));
            Shape(MeshKit.Tube("OwnHose", 0.0135f, new Vector3(0f, -0.012f, -0.17f), new Vector3(0.02f, -0.03f, -0.24f), new Vector3(0.1f, -0.15f, -0.3f), new Vector3(0.22f, -0.42f, -0.34f)), "OwnHose", gun, Vector3.zero, mHose);
            for (int i = before; i < gun.childCount; i++) ownOnly.AddRange(gun.GetChild(i).GetComponentsInChildren<Renderer>());
            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void AddCannon(JanitorRig rig, Transform gun)
        {
            rig.cannon = Pivot("Cannon", gun, Vector3.zero);
            BuildCannon(rig.cannon); // StationSecrets.cs
            foreach (var r in rig.cannon.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The rookie: a janitor with no player attached, for the title screen and the intro.</summary>
        static JanitorRig BuildRookie()
        {
            var root = new GameObject("Rookie").transform;
            root.position = new Vector3(1.5f, 0f, -3.2f);
            root.rotation = Quaternion.Euler(0f, 196f, 0f);
            var look = BuildJanitorBody(root);
            var gun = Pivot("Sprayer", root, new Vector3(0.1f, 1.1f, 0.35f));
            var own = new List<Renderer>();
            BuildSprayer(gun, look.tint, own);
            AddCannon(look.rig, gun);
            MergeJanitor(look, gun, own);
            foreach (var r in own) r.enabled = false;
            look.rig.gun = gun;
            look.rig.ownHands = own.ToArray();
            var suit = Paint("RookieSuit", new Color(1f, 0.55f, 0.1f), 0f, 0.4f, "fabric");
            foreach (var r in look.tint) r.sharedMaterial = suit;
            look.rig.PoseStill();
            return look.rig;
        }
    }
}
