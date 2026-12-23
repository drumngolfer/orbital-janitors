using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The costumes the box monsters sell, in the order of Wardrobe.Costumes, and the mop for the Mop Dance.
    /// Each has one part on the body and one on the helmet. JanitorRig.Dress switches them on and off.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static Material mTowel, mWhiteCloth, mWing, mShades, mAfro, mGold, mConfetti, mBalloon;

        static void LoadCostumePaint()
        {
            mTowel = Paint("Towel", C(206, 34, 48), 0f, 0.12f, "fabric");
            mWhiteCloth = Paint("WhiteCloth", C(246, 246, 242), 0f, 0.15f, "fabric");
            mAfro = Paint("Afro", C(58, 34, 24), 0f, 0.08f);
            mGold = Paint("Gold", C(255, 196, 64), 0.9f, 0.82f);
            mConfetti = Paint("Confetti", C(86, 70, 220), 0f, 0.6f);
            mBalloon = Paint("Balloon", C(238, 60, 128), 0f, 0.9f);
            mWing = SeeThrough("Wing", new Color(0.82f, 0.94f, 1f, 0.36f), 2995);
            mShades = SeeThrough("Shades", new Color(0.95f, 0.36f, 0.05f, 0.5f), 3010); // in front of the helmet's bubble
        }

        static Material SeeThrough(string name, Color c, int queue)
        {
            var m = MakeMaterial(name, Shader.Find("Standard"));
            m.CopyPropertiesFromMaterial(mBubble);
            m.color = c;
            m.renderQueue = queue;
            return m;
        }

        static void BuildCostumes(JanitorRig rig)
        {
            var on = new System.Action<Transform, Transform>[] { null, BathTime, CaptainClean, SpaceChef, BirthdayShift, null, BucketKnight, null, DiscoFever };
            rig.outfits = new JanitorRig.Outfit[Wardrobe.Costumes.Length];
            for (int i = 0; i < rig.outfits.Length; i++)
            {
                rig.outfits[i] = new JanitorRig.Outfit();
                if (i == 0) continue;
                var b = Pivot("Costume: " + Wardrobe.Costumes[i].name, rig.body, Vector3.zero);
                var h = Pivot("Hat: " + Wardrobe.Costumes[i].name, rig.head, Vector3.zero);
                if (i == 5) PropellerHead(b, h, rig);
                else if (i == 7) BusyBee(b, h, rig);
                else on[i](b, h);
                rig.outfits[i].body = b.gameObject;
                rig.outfits[i].head = h.gameObject;
            }
            rig.mop = Pivot("DancingMop", rig.body, Vector3.zero).gameObject;
            DancingMop(rig.mop.transform);
        }

        /// <summary>Boxes laid end to end along a path, in turning colours: scarves and ribbons.</summary>
        static void Ribbon(Transform p, float width, float thick, Material[] colours, params Vector3[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                var d = path[i + 1] - path[i];
                var flat = Vector3.ProjectOnPlane(new Vector3(path[i].x, 0f, path[i].z), d);
                if (flat.sqrMagnitude < 1e-5f) flat = Vector3.back;
                Box("Ribbon", p, (path[i] + path[i + 1]) / 2f, new Vector3(width, thick, d.magnitude * 1.12f), colours[i % colours.Length], thick * 0.4f, Quaternion.LookRotation(d, flat).eulerAngles);
            }
        }

        static void BathTime(Transform b, Transform h)
        {
            var cap = Pivot("Cap", h, new Vector3(0f, 0.045f, -0.035f));
            cap.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            Shape(MeshKit.SmoothLathe("ShowerCap", V(0.3f, 0f), V(0.345f, 0.055f), V(0.352f, 0.13f), V(0.3f, 0.225f), V(0.17f, 0.292f), V(0, 0.31f)), "Cap", cap, Vector3.zero, mCurler);
            Shape(MeshKit.Torus(0.306f, 0.017f), "Band", cap, Vector3.zero, mPetal);
            for (int i = 0; i < 30; i++)
            {
                float a = i * Mathf.PI / 15f;
                Part(PrimitiveType.Sphere, "Frill", cap, new Vector3(Mathf.Cos(a) * 0.326f, -0.012f, Mathf.Sin(a) * 0.326f), new Vector3(0.05f, 0.034f, 0.05f), mCurler);
            }
            Vector2[] dome = { V(0.345f, 0.055f), V(0.354f, 0.12f), V(0.3f, 0.225f), V(0.17f, 0.292f), V(0.02f, 0.311f) };
            for (int row = 0; row < 4; row++) // dots
            for (int i = 0; i < 11 - row * 3; i++)
            {
                var on = Vector2.Lerp(dome[row], dome[row + 1], 0.5f);
                var along = (dome[row + 1] - dome[row]).normalized;
                float a = (i + row * 0.5f) * Mathf.PI * 2f / (11 - row * 3);
                Vector3 round = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), out_ = round * along.y + Vector3.down * along.x;
                Shape(MeshKit.Lathe("Dot", V(0.036f, -0.012f), V(0.031f, 0.008f), V(0, 0.012f)), "Dot", cap, round * (on.x + 0.004f) + Vector3.up * on.y, mWhiteCloth, Facing(out_, Mathf.Abs(out_.y) > 0.9f ? Vector3.forward : Vector3.up));
            }
            // The duck ring
            Shape(MeshKit.Torus(0.33f, 0.077f), "Ring", b, new Vector3(0f, 0.92f, 0.01f), mDuck);
            var stripes = MeshKit.Lathe("RingStripe", V(0.0775f, -0.022f), V(0.0785f, 0f), V(0.0775f, 0.022f));
            for (int i = 0; i < 7; i++)
            {
                float a = (i * 51.4f + 18f) * Mathf.Deg2Rad;
                Shape(stripes, "Stripe", b, new Vector3(Mathf.Cos(a) * 0.33f, 0.92f, 0.01f + Mathf.Sin(a) * 0.33f), mOrange, new Vector3(90f, -a * Mathf.Rad2Deg, 0f));
            }
            var duck = Pivot("DuckHead", b, new Vector3(-0.25f, 0.97f, 0.27f));
            duck.localRotation = Quaternion.Euler(0f, -28f, 0f);
            Part(PrimitiveType.Sphere, "Neck", duck, new Vector3(0f, 0.035f, 0f), new Vector3(0.11f, 0.14f, 0.11f), mDuck);
            Part(PrimitiveType.Sphere, "Head", duck, new Vector3(0f, 0.115f, 0.015f), Vector3.one * 0.15f, mDuck);
            Part(PrimitiveType.Sphere, "BillTop", duck, new Vector3(0f, 0.107f, 0.095f), new Vector3(0.08f, 0.026f, 0.075f), mOrange);
            Part(PrimitiveType.Sphere, "BillLow", duck, new Vector3(0f, 0.09f, 0.088f), new Vector3(0.062f, 0.02f, 0.055f), mOrange);
            Shape(MeshKit.Capsule(0.014f, 0.06f), "Quiff", duck, new Vector3(0f, 0.198f, -0.005f), mDuck, new Vector3(-30f, 0f, 0f));
            foreach (int k in Both)
            {
                Part(PrimitiveType.Sphere, "Eye", duck, new Vector3(k * 0.044f, 0.137f, 0.067f), new Vector3(0.034f, 0.042f, 0.026f), mEye);
                Part(PrimitiveType.Sphere, "Pupil", duck, new Vector3(k * 0.045f, 0.137f, 0.077f), new Vector3(0.017f, 0.024f, 0.014f), mPupil);
            }
            Shape(MeshKit.Lathe("AirValve", V(0.012f, 0), V(0.012f, 0.02f), V(0.008f, 0.022f), V(0.008f, 0.032f), V(0, 0.032f)), "Valve", b, new Vector3(0.24f, 0.985f, 0.235f), mWhiteCloth);
        }

        static void CaptainClean(Transform b, Transform h)
        {
            // The cape is a bath towel: sampled down its length, so stripes can sit on top of it
            float[] down = { 0f, 0.035f, 0.08f, 0.14f, 0.3f, 0.5f, 0.72f, 0.94f };
            float[] back = { 0f, 0.13f, 0.235f, 0.262f, 0.272f, 0.292f, 0.328f, 0.38f };
            float[] wide = { 0.15f, 0.2f, 0.245f, 0.272f, 0.3f, 0.326f, 0.352f, 0.375f };
            float At(float[] v, float t)
            {
                int i = 0;
                while (i < down.Length - 2 && down[i + 1] < t) i++;
                return Mathf.Lerp(v[i], v[i + 1], Mathf.InverseLerp(down[i], down[i + 1], t));
            }
            void Towel(string key, float from, float to, float grow, Material m)
            {
                var s = new List<MeshKit.Section>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = Mathf.Lerp(from, to, i / 12f);
                    s.Add(new MeshKit.Section(t, At(wide, t) + grow * 0.4f, 0.013f + grow, -At(back, t) + 0.006f * Mathf.Sin(t * 13f)));
                }
                Shape(MeshKit.Loft(key, 5f, s.ToArray()), key, b, new Vector3(0f, 1.335f, -0.17f), m, new Vector3(90f, 0f, 0f));
            }
            Towel("Cape", 0f, 0.94f, 0f, mTowel);
            Towel("CapeStripe1", 0.735f, 0.775f, 0.003f, mWhiteCloth);
            Towel("CapeStripe2", 0.8f, 0.86f, 0.003f, mYellow);
            Towel("CapeHem", 0.915f, 0.945f, 0.004f, mWhiteCloth);
            for (int i = 0; i < 17; i++)
            {
                float x = -0.352f + i * 0.044f;
                Rod("Fringe", b, new Vector3(x, 0.4f, -0.55f), new Vector3(x + 0.006f * (i % 3 - 1), 0.36f, -0.556f), 0.0055f, mWhiteCloth);
            }
            Badge("CapeBadge", b, new Vector3(0f, 0.94f, -0.468f), 0.15f, mYellow, new Vector3(0f, 0.09f, -1f), Vector3.up);
            Card("CapeSoap", b, new Vector3(0f, 0.94f, -0.471f), V(0.22f, 0.22f), Picture("soap_sticker"), new Vector3(5f, 0f, 0f));
            Squash(Shape(MeshKit.Torus(0.19f, 0.028f), "Neck", b, new Vector3(0f, 1.325f, 0.005f), mTowel, new Vector3(10f, 0f, 0f)), 1f, 1f, 0.95f);
            Shape(MeshKit.Lathe("Clasp", V(0.03f, 0), V(0.034f, 0.006f), V(0.026f, 0.014f), V(0, 0.018f)), "Clasp", b, new Vector3(0f, 1.285f, 0.2f), mGold, new Vector3(68f, 0f, 0f));
            // A towel this good comes with its label still on
            Card("TowelLabel", b, new Vector3(0.27f, 0.46f, -0.545f), V(0.06f, 0.035f), mPaper, new Vector3(8f, 0f, -6f));

            // A mask, worn over the helmet because the helmet doesn't open
            for (int e = 0; e < 2; e++)
            {
                int k = Both[e];
                var out_ = new Vector3(k * 0.082f, 0.016f, 0.278f).normalized;
                var ring = Shape(MeshKit.Torus(0.064f, 0.0165f), "MaskEye", h, out_ * 0.29f, mTowel, Facing(out_, Vector3.up));
                ring.transform.localScale = new Vector3(1.12f, 0.5f, 0.86f);
                var band = new List<Vector3>();
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Lerp(28f, 172f, i / 8f) * Mathf.Deg2Rad;
                    band.Add(new Vector3(k * Mathf.Sin(a) * 0.301f, 0.018f - 0.012f * i / 8f, Mathf.Cos(a) * 0.301f));
                }
                Squash(Shape(MeshKit.Tube("MaskBand" + k, 0.017f, band.ToArray()), "Band", h, Vector3.zero, mTowel), 1f, 1.25f, 1f);
                Ribbon(h, 0.045f, 0.007f, new[] { mTowel }, new Vector3(k * 0.012f, 0.01f, -0.31f), new Vector3(k * 0.05f, -0.035f, -0.345f), new Vector3(k * 0.075f, -0.1f, -0.36f), new Vector3(k * 0.112f, -0.16f, -0.356f));
                // Raised eyebrow points, for drama
                Shape(MeshKit.Tube("MaskPoint" + k, 0.0125f, new Vector3(k * 0.05f, 0.062f, 0.283f), new Vector3(k * 0.112f, 0.083f, 0.262f), new Vector3(k * 0.176f, 0.118f, 0.218f)), "Point", h, Vector3.zero, mTowel);
            }
            Part(PrimitiveType.Sphere, "MaskNose", h, new Vector3(0f, 0.012f, 0.292f), new Vector3(0.05f, 0.045f, 0.022f), mTowel);
            Part(PrimitiveType.Sphere, "Knot", h, new Vector3(0f, 0.008f, -0.312f), new Vector3(0.05f, 0.05f, 0.04f), mTowel);
        }

        static void SpaceChef(Transform b, Transform h)
        {
            var hat = Pivot("ChefHat", h, new Vector3(0f, 0.232f, -0.035f));
            hat.localRotation = Quaternion.Euler(-9f, 0f, 5f);
            Shape(MeshKit.Lathe("HatBand", V(0.172f, -0.02f), V(0.178f, 0f), V(0.178f, 0.13f), V(0.165f, 0.14f), V(0, 0.14f)), "Band", hat, Vector3.zero, mWhiteCloth);
            for (int i = 0; i < 18; i++) // pleats
            {
                float a = i * Mathf.PI / 9f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Shape(MeshKit.Capsule(0.0085f, 0.13f), "Pleat", hat, d * 0.177f + Vector3.up * 0.065f, mWhiteCloth);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f;
                Part(PrimitiveType.Sphere, "Puff", hat, new Vector3(Mathf.Cos(a) * 0.135f, 0.215f + i % 2 * 0.02f, Mathf.Sin(a) * 0.135f), new Vector3(0.21f, 0.19f, 0.21f), mWhiteCloth);
            }
            Part(PrimitiveType.Sphere, "Top", hat, new Vector3(0f, 0.27f, 0f), new Vector3(0.28f, 0.19f, 0.28f), mWhiteCloth);
            Card("HatPatch", hat, new Vector3(0f, 0.066f, 0.1905f), V(0.085f, 0.085f), Picture("soap_sticker"), new Vector3(0f, 180f, 0f));
            Part(PrimitiveType.Sphere, "Sauce", hat, new Vector3(0.1f, 0.2f, 0.205f), new Vector3(0.05f, 0.034f, 0.012f), mRedPaint);

            // Apron wrapped round the front of the belly
            void Strips(string name, float low, float high, float reach, float grow, Material m)
            {
                int n = Mathf.RoundToInt(reach / 11f);
                for (int i = -n; i <= n; i++)
                {
                    float a = i * 11f * Mathf.Deg2Rad;
                    Box(name, b, new Vector3((0.292f + grow) * Mathf.Sin(a), (low + high) / 2f, (0.258f + grow) * Mathf.Cos(a)), new Vector3(0.06f, high - low, 0.01f), m, 0.004f, new Vector3(0f, i * 11f, 0f));
                }
            }
            Strips("Apron", 0.6f, 0.9f, 55f, 0.026f, mWhiteCloth);
            Strips("Bib", 0.88f, 1.02f, 33f, 0.02f, mWhiteCloth);
            Strips("ApronHem", 0.605f, 0.625f, 55f, 0.029f, mRedPaint);
            Strips("ApronHem", 0.645f, 0.655f, 55f, 0.029f, mRedPaint);
            Strips("ApronPocket", 0.7f, 0.82f, 11f, 0.036f, mWhiteCloth);
            Strips("PocketHem", 0.81f, 0.825f, 11f, 0.039f, mRedPaint);
            foreach (int k in Both)
            {
                Shape(MeshKit.Tube("ApronStrap" + k, 0.0095f, new Vector3(k * 0.16f, 1.015f, 0.243f), new Vector3(k * 0.185f, 1.17f, 0.2f), new Vector3(k * 0.175f, 1.33f, 0.05f), new Vector3(k * 0.13f, 1.345f, -0.13f)), "Strap", b, Vector3.zero, mRedPaint);
                Shape(MeshKit.Tube("ApronTie" + k, 0.0085f, new Vector3(k * 0.24f, 0.885f, 0.145f), new Vector3(k * 0.292f, 0.88f, 0.02f), new Vector3(k * 0.25f, 0.875f, -0.13f), new Vector3(k * 0.1f, 0.87f, -0.24f)), "Tie", b, Vector3.zero, mRedPaint);
            }
            // Wooden spoon and whisk, for emergencies
            Rod("Spoon", b, new Vector3(0.03f, 0.73f, 0.311f), new Vector3(0.045f, 0.9f, 0.317f), 0.0075f, mWood);
            Part(PrimitiveType.Sphere, "SpoonBowl", b, new Vector3(0.048f, 0.928f, 0.317f), new Vector3(0.04f, 0.058f, 0.018f), mWood);
            Rod("Whisk", b, new Vector3(-0.035f, 0.73f, 0.311f), new Vector3(-0.04f, 0.845f, 0.315f), 0.008f, mChar);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, i * 45f, 0f);
                var c = new Vector3(-0.04f, 0.845f, 0.315f);
                Shape(MeshKit.Tube("Whisk" + i, 0.0018f, q * new Vector3(0.004f, 0f, 0f), q * new Vector3(0.026f, 0.045f, 0f), q * new Vector3(0f, 0.09f, 0f), q * new Vector3(-0.026f, 0.045f, 0f), q * new Vector3(-0.004f, 0f, 0f)), "Wire", b, c, mSteel);
            }
            // Decorative stains
            var stains = new[] { (new Vector3(-0.11f, 0.965f, 0.269f), 0.05f, mRedPaint, -20f), (new Vector3(-0.065f, 0.94f, 0.279f), 0.022f, mRedPaint, -13f), (new Vector3(0.145f, 0.74f, 0.259f), 0.055f, mLeaf, 27f), (new Vector3(-0.19f, 0.71f, 0.236f), 0.04f, mDuck, -36f), (new Vector3(0.1f, 0.97f, 0.273f), 0.025f, mDuck, 17f) };
            foreach (var (at, size, m, yaw) in stains) Part(PrimitiveType.Sphere, "Stain", b, at, new Vector3(size, size * 0.8f, 0.008f), m).transform.localRotation = Quaternion.Euler(0f, yaw, 20f);
        }

        static void BirthdayShift(Transform b, Transform h)
        {
            var hat = Pivot("PartyHat", h, new Vector3(0.02f, 0.255f, -0.02f));
            hat.localRotation = Quaternion.Euler(-4f, 0f, -9f);
            Shape(MeshKit.Lathe("PartyCone", V(0.135f, 0f), V(0.128f, 0.012f), V(0.004f, 0.36f), V(0, 0.36f)), "Cone", hat, Vector3.zero, mConfetti);
            Shape(MeshKit.Torus(0.132f, 0.013f), "Trim", hat, new Vector3(0f, 0.004f, 0f), mGold);
            var dots = new[] { mYellow, mPetal, mTeal, mOrange };
            for (int i = 0; i < 26; i++)
            {
                float t = 0.05f + 0.83f * (i + 0.5f) / 26f, a = i * 2.4f, r = 0.13f * (1f - t);
                Part(PrimitiveType.Sphere, "Confetti", hat, new Vector3(Mathf.Cos(a) * r, 0.012f + 0.35f * t, Mathf.Sin(a) * r), Vector3.one * (0.026f - 0.009f * t), dots[i % 4]);
            }
            for (int i = 0; i < 14; i++)
            {
                float up = 1f - 2f * (i + 0.5f) / 14f, a = i * 2.4f, w = Mathf.Sqrt(1f - up * up);
                Part(PrimitiveType.Sphere, "PomPom", hat, new Vector3(0f, 0.375f, 0f) + new Vector3(Mathf.Cos(a) * w, up, Mathf.Sin(a) * w) * 0.028f, Vector3.one * 0.036f, i % 2 == 0 ? mYellow : mPetal);
            }
            var elastic = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float a = Mathf.Lerp(26f, -206f, i / 10f) * Mathf.Deg2Rad; elastic.Add(new Vector3(0.301f * Mathf.Cos(a), 0.301f * Mathf.Sin(a), 0.045f)); }
            Shape(MeshKit.Tube("Elastic", 0.0035f, elastic.ToArray()), "Elastic", h, Vector3.zero, mWhiteCloth);

            // Bow tie, big enough for the occasion
            var bow = Pivot("BowTie", b, new Vector3(0f, 1.285f, 0.212f));
            bow.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            foreach (int k in Both)
            {
                Shape(MeshKit.Loft("BowWing", 2.6f, new MeshKit.Section(0f, 0.012f, 0.018f, 0f), new MeshKit.Section(0.05f, 0.02f, 0.045f, 0f), new MeshKit.Section(0.105f, 0.022f, 0.062f, 0f), new MeshKit.Section(0.115f, 0.012f, 0.054f, 0f), new MeshKit.Section(0.116f, 0.001f, 0.002f, 0f)), "Wing", bow, Vector3.zero, mRedPaint, new Vector3(0f, k * 90f, 0f));
                for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, "Spot", bow, new Vector3(k * (0.048f + i / 2 * 0.036f), i % 2 == 0 ? 0.021f : -0.021f, 0.0195f), new Vector3(0.016f, 0.016f, 0.007f), mWhiteCloth);
            }
            Box("Knot", bow, Vector3.zero, new Vector3(0.034f, 0.044f, 0.044f), mRedPaint, 0.012f);

            // Balloons tied to the backpack
            var from = new Vector3(0.05f, 1.31f, -0.33f);
            var kinds = new[] { (new Vector3(0.27f, 2.13f, -0.42f), mBalloon, -9f), (new Vector3(-0.06f, 2.3f, -0.52f), mYellow, 6f) };
            for (int i = 0; i < 2; i++)
            {
                var (at, m, tilt) = kinds[i];
                var o = Pivot("BalloonTop", b, at);
                o.localRotation = Quaternion.Euler(8f, 0f, tilt);
                Shape(MeshKit.SmoothLathe("Balloon", V(0.012f, -0.17f), V(0.045f, -0.145f), V(0.115f, -0.05f), V(0.132f, 0.03f), V(0.11f, 0.1f), V(0.05f, 0.148f), V(0, 0.155f)), "Balloon", o, Vector3.zero, m);
                Shape(MeshKit.Lathe("BalloonKnot", V(0, 0), V(0.024f, -0.024f), V(0.018f, -0.026f), V(0, -0.012f)), "Knot", o, new Vector3(0f, -0.165f, 0f), m);
                Part(PrimitiveType.Sphere, "Shine", o, new Vector3(-0.055f, 0.075f, 0.09f), new Vector3(0.03f, 0.05f, 0.015f), mWhiteCloth).transform.localRotation = Quaternion.Euler(-20f, -30f, 24f);
                var end = at + o.localRotation * new Vector3(0f, -0.185f, 0f);
                Shape(MeshKit.Tube("String" + i, 0.0028f, from, Vector3.Lerp(from, end, 0.35f) + new Vector3(i == 0 ? 0.03f : -0.04f, 0f, -0.05f), Vector3.Lerp(from, end, 0.7f) + new Vector3(i == 0 ? -0.02f : 0.03f, 0f, -0.02f), end), "String", b, Vector3.zero, mWhiteCloth);
            }
            // Streamers that will never come out of the vents again
            foreach (int k in Both)
                Ribbon(b, 0.022f, 0.004f, new[] { k > 0 ? mTeal : mPetal }, new Vector3(k * 0.2f, 1.33f, -0.03f), new Vector3(k * 0.3f, 1.27f, -0.1f), new Vector3(k * 0.32f, 1.16f, -0.13f), new Vector3(k * 0.35f, 1.07f, -0.11f), new Vector3(k * 0.33f, 0.97f, -0.15f));
        }

        static void PropellerHead(Transform b, Transform h, JanitorRig rig)
        {
            var hat = Pivot("Beanie", h, new Vector3(0f, 0.165f, -0.025f));
            hat.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            Shape(MeshKit.SmoothLathe("Beanie", V(0.262f, 0f), V(0.263f, 0.035f), V(0.236f, 0.1f), V(0.165f, 0.155f), V(0.07f, 0.182f), V(0, 0.186f)), "Cap", hat, Vector3.zero, mRedPaint);
            Shape(MeshKit.Torus(0.262f, 0.014f), "Brim", hat, new Vector3(0f, 0.004f, 0f), mTeal);
            for (int i = 0; i < 6; i++) // coloured panels, a hair above the cap
                if (i % 3 != 0)
                    Shape(MeshKit.Slice("BeaniePanel" + i, i * 60f, i * 60f + 60f, V(0.267f, 0.012f), V(0.267f, 0.035f), V(0.257f, 0.07f), V(0.24f, 0.102f), V(0.209f, 0.133f), V(0.168f, 0.159f), V(0.12f, 0.176f), V(0.07f, 0.187f), V(0.01f, 0.191f)),
                        "Panel", hat, Vector3.zero, i % 3 == 1 ? mYellow : mTeal);
            Shape(MeshKit.Lathe("PropButton", V(0.03f, 0), V(0.034f, 0.01f), V(0.012f, 0.022f), V(0.009f, 0.07f), V(0, 0.07f)), "Stem", hat, new Vector3(0f, 0.182f, 0f), mGold);
            var prop = Pivot("Propeller", hat, new Vector3(0f, 0.256f, 0f));
            foreach (int k in Both)
            {
                Box("Blade", prop, new Vector3(k * 0.105f, 0f, 0f), new Vector3(0.17f, 0.007f, 0.056f), k > 0 ? mYellow : mOrange, 0.003f, new Vector3(k * 20f, 0f, 0f));
                Part(PrimitiveType.Sphere, "Tip", prop, new Vector3(k * 0.19f, 0f, 0f), new Vector3(0.05f, 0.009f, 0.056f), k > 0 ? mYellow : mOrange).transform.localRotation = Quaternion.Euler(k * 20f, 0f, 0f);
            }
            Part(PrimitiveType.Sphere, "Hub", prop, Vector3.zero, new Vector3(0.04f, 0.03f, 0.04f), mRedPaint);
            rig.spinners = new[] { prop };

            // The scarf: twice round the neck, and a tail that wants to be a cape
            var wool = new[] { mTeal, mYellow, mOrange };
            for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 18; i++)
            {
                float a0 = i * 20f * Mathf.Deg2Rad, a1 = (i + 1) * 20f * Mathf.Deg2Rad, r = 0.2f + ring * 0.02f, y = 1.352f - ring * 0.055f;
                Shape(MeshKit.Tube($"Scarf{ring}_{i}", 0.036f, new Vector3(Mathf.Cos(a0) * r, y + 0.01f * Mathf.Sin(a0 * 2f + ring), Mathf.Sin(a0) * r), new Vector3(Mathf.Cos(a1) * r, y + 0.01f * Mathf.Sin(a1 * 2f + ring), Mathf.Sin(a1) * r)), "Scarf", b, Vector3.zero, wool[i / 2 % 3]);
            }
            Ribbon(b, 0.13f, 0.024f, wool, new Vector3(0.09f, 1.36f, -0.2f), new Vector3(0.1f, 1.375f, -0.31f), new Vector3(0.105f, 1.33f, -0.43f), new Vector3(0.11f, 1.2f, -0.455f), new Vector3(0.115f, 1.07f, -0.462f), new Vector3(0.12f, 0.94f, -0.47f),
                new Vector3(0.12f, 0.81f, -0.48f), new Vector3(0.125f, 0.68f, -0.5f), new Vector3(0.125f, 0.55f, -0.53f));
            Ribbon(b, 0.115f, 0.024f, wool, new Vector3(-0.07f, 1.33f, 0.205f), new Vector3(-0.078f, 1.23f, 0.262f), new Vector3(-0.08f, 1.12f, 0.272f), new Vector3(-0.08f, 1.02f, 0.277f), new Vector3(-0.078f, 0.93f, 0.28f));
            for (int i = 0; i < 7; i++)
            {
                Rod("Fringe", b, new Vector3(0.07f + i * 0.018f, 0.548f, -0.53f), new Vector3(0.068f + i * 0.019f, 0.49f, -0.545f), 0.006f, wool[i % 3]);
                Rod("Fringe", b, new Vector3(-0.126f + i * 0.016f, 0.928f, 0.28f), new Vector3(-0.128f + i * 0.0165f, 0.875f, 0.282f), 0.0055f, wool[i % 3]);
            }
        }

        static void BucketKnight(Transform b, Transform h)
        {
            var bucket = Pivot("Bucket", h, new Vector3(0f, 0.035f, -0.055f));
            bucket.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            Shape(MeshKit.Lathe("KnightBucket", V(0.332f, 0.004f), V(0.352f, 0f), V(0.352f, 0.022f), V(0.338f, 0.028f), V(0.318f, 0.17f), V(0.322f, 0.178f), V(0.316f, 0.186f), V(0.288f, 0.35f), V(0.278f, 0.358f), V(0.262f, 0.35f), V(0, 0.35f)), "Bucket", bucket, Vector3.zero, mSteel);
            Shape(MeshKit.Torus(0.349f, 0.011f), "Rim", bucket, new Vector3(0f, 0.01f, 0f), mBrass);
            foreach (int k in Both) Shape(MeshKit.Lathe("BucketEar", V(0.034f, 0), V(0.034f, 0.01f), V(0.018f, 0.018f), V(0, 0.018f)), "HandleEar", bucket, new Vector3(k * 0.336f, 0.055f, 0f), mBrass, new Vector3(0f, 0f, k * -90f));
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 6f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Bolt(bucket, d * 0.32f + Vector3.up * 0.16f, d, 0.01f);
            }
            // The handle makes a fine chin strap
            Shape(MeshKit.Tube("ChinStrap", 0.0095f, new Vector3(-0.345f, 0.085f, -0.075f), new Vector3(-0.31f, -0.13f, 0.03f), new Vector3(-0.17f, -0.285f, 0.1f), new Vector3(0f, -0.335f, 0.115f), new Vector3(0.17f, -0.285f, 0.1f), new Vector3(0.31f, -0.13f, 0.03f), new Vector3(0.345f, 0.085f, -0.075f)), "Handle", h, Vector3.zero, mChrome);
            Shape(MeshKit.Capsule(0.02f, 0.13f), "HandleGrip", h, new Vector3(0f, -0.334f, 0.115f), mWood, new Vector3(0f, 0f, 90f));
            Card("BucketSticker", bucket, new Vector3(0f, 0.112f, 0.3385f), V(0.12f, 0.12f), Picture("soap_sticker"), new Vector3(-7f, 180f, 0f));
            // A plume, made from what was left of the feather duster
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f, a = Mathf.Lerp(58f, -34f, t) * Mathf.Deg2Rad;
                var at = new Vector3(0f, 0.35f + 0.17f * Mathf.Cos(a) - 0.05f, -0.02f + 0.2f * Mathf.Sin(a) - 0.05f);
                Shape(MeshKit.SmoothLathe("Plume", V(0, -0.085f), V(0.026f, -0.05f), V(0.034f, 0.01f), V(0.022f, 0.06f), V(0, 0.09f)), "Plume", bucket, at, i % 2 == 0 ? mTowel : mPlunger, new Vector3(a * Mathf.Rad2Deg, 0f, i % 2 * 16f - 8f));
            }
            Shape(MeshKit.Lathe("PlumeCup", V(0.03f, 0), V(0.034f, 0.02f), V(0.02f, 0.05f), V(0, 0.05f)), "PlumeCup", bucket, new Vector3(0f, 0.35f, -0.05f), mBrass);

            void Lid(Transform p, float r, Vector3 at, Vector3 normal, string key)
            {
                var l = Pivot("Lid", p, at);
                l.localRotation = Quaternion.Euler(Facing(normal, Mathf.Abs(normal.y) > 0.8f ? Vector3.forward : Vector3.up));
                Shape(MeshKit.SmoothLathe(key, V(r, -r * 0.05f), V(r * 0.97f, r * 0.05f), V(r * 0.72f, r * 0.15f), V(r * 0.4f, r * 0.22f), V(0, r * 0.25f)), "Dome", l, Vector3.zero, mSteel);
                Shape(MeshKit.Torus(r * 0.985f, r * 0.045f), "Rim", l, Vector3.zero, mBrass);
                Shape(MeshKit.Torus(r * 0.6f, r * 0.02f), "Groove", l, new Vector3(0f, r * 0.17f, 0f), mChrome);
                Shape(MeshKit.Lathe(key + "Knob", V(r * 0.05f, 0), V(r * 0.05f, r * 0.08f), V(r * 0.12f, r * 0.12f), V(r * 0.12f, r * 0.18f), V(0, r * 0.2f)), "Knob", l, new Vector3(0f, r * 0.23f, 0f), mChar);
            }
            Lid(b, 0.29f, new Vector3(0f, 1.06f, -0.45f), Vector3.back, "ShieldLid");
            foreach (int k in Both)
            {
                Lid(b, 0.115f, new Vector3(k * 0.235f, 1.27f, -0.005f), new Vector3(k * 0.75f, 1f, 0f), "ShoulderLid");
                Shape(MeshKit.Tube("TinStrap" + k, 0.009f, new Vector3(k * 0.14f, 1.1f, 0.25f), new Vector3(k * 0.185f, 1.22f, 0.17f), new Vector3(k * 0.18f, 1.32f, 0.02f)), "Strap", b, Vector3.zero, mLeather);
            }
            // Breastplate: a muffin tin
            var tin = Pivot("MuffinTin", b, new Vector3(0f, 1.0f, 0.263f));
            tin.localRotation = Quaternion.Euler(-4f, 0f, 0f);
            Box("Tin", tin, Vector3.zero, new Vector3(0.33f, 0.225f, 0.014f), mSteel, 0.006f);
            for (int i = 0; i < 6; i++)
            {
                var at = new Vector3((i % 3 - 1) * 0.1f, i / 3 * 0.1f - 0.05f, 0.006f);
                Shape(MeshKit.Torus(0.039f, 0.005f), "CupRim", tin, at, mChrome, FaceForward);
                if (i == 4) Shape(MeshKit.SmoothLathe("MuffinTop", V(0.04f, 0), V(0.046f, 0.012f), V(0.034f, 0.032f), V(0, 0.04f)), "Muffin", tin, at, mWood, FaceForward); // one got stuck
                else Shape(MeshKit.Disc(0.038f), "Cup", tin, at + new Vector3(0f, 0f, 0.0022f), mChar, FaceForward);
            }
        }

        static void BusyBee(Transform b, Transform h, JanitorRig rig)
        {
            // Stripes that follow the belly
            var bands = new[] { (0.765f, 0.238f, -2f), (0.93f, 0.268f, 1f), (1.045f, 0.262f, -1f), (1.155f, 0.243f, 2f) };
            foreach (var (y, r, tilt) in bands)
                Squash(Shape(MeshKit.SmoothLathe($"BeeBand{y:0.00}", V(r - 0.006f, -0.032f), V(r + 0.0075f, -0.016f), V(r + 0.0085f, 0.012f), V(r - 0.006f, 0.032f)), "Stripe", b, new Vector3(0f, y, 0f), mPupil, new Vector3(tilt, 0f, 0f)), 1f, 1f, 0.875f);
            Shape(MeshKit.SmoothLathe("BeeRear", V(0.13f, 0f), V(0.12f, 0.05f), V(0.08f, 0.1f), V(0.03f, 0.13f)), "Rear", b, new Vector3(0f, 0.735f, -0.17f), mYellow, new Vector3(-104f, 0f, 0f));
            Shape(MeshKit.Lathe("Sting", V(0.032f, 0f), V(0.026f, 0.02f), V(0, 0.14f)), "Sting", b, new Vector3(0f, 0.704f, -0.292f), mPupil, new Vector3(-104f, 0f, 0f));
            // A fluffy collar
            for (int i = 0; i < 22; i++)
            {
                float a = i * Mathf.PI / 11f;
                Part(PrimitiveType.Sphere, "Fluff", b, new Vector3(Mathf.Cos(a) * 0.205f, 1.325f + 0.014f * (i % 2), Mathf.Sin(a) * 0.195f), Vector3.one * (0.074f + i % 3 * 0.008f), mWhiteCloth);
            }
            // Wings, on a harness on the backpack
            rig.flaps = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int k = i == 0 ? 1 : -1;
                var w = rig.flaps[i] = Pivot("WingHinge", b, new Vector3(k * 0.055f, 1.215f, -0.45f));
                Shape(MeshKit.Capsule(0.022f, 0.1f), "Hinge", w, Vector3.zero, mBrass);
                foreach (var (at, size, tilt) in new[] { (new Vector3(0.29f, 0.1f, 0f), new Vector3(0.56f, 0.24f, 0.012f), 16f), (new Vector3(0.21f, -0.085f, 0.012f), new Vector3(0.4f, 0.17f, 0.012f), -18f) })
                {
                    var wing = Pivot("Wing", w, new Vector3(k * at.x, at.y, at.z));
                    wing.localRotation = Quaternion.Euler(0f, 0f, k * tilt);
                    Part(PrimitiveType.Sphere, "Skin", wing, Vector3.zero, size, mWing).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    var edge = Shape(MeshKit.Torus(0.5f, 0.014f), "Edge", wing, Vector3.zero, mPaper, FaceForward);
                    edge.transform.localScale = new Vector3(size.x, 0.4f, size.y);
                    foreach (float v in new[] { -0.45f, 0f, 0.45f })
                        Rod("Vein", wing, new Vector3(-k * size.x * 0.44f, 0f, 0f), new Vector3(k * size.x * 0.4f * Mathf.Cos(v), size.y * 0.42f * Mathf.Sin(v), 0f), 0.0035f, mPaper);
                }
            }
            // Feelers on springs
            Shape(MeshKit.Tube("FeelerBand", 0.013f, new Vector3(-0.297f, 0.07f, -0.02f), new Vector3(-0.22f, 0.21f, -0.02f), new Vector3(0f, 0.306f, -0.02f), new Vector3(0.22f, 0.21f, -0.02f), new Vector3(0.297f, 0.07f, -0.02f)), "Band", h, Vector3.zero, mPupil);
            foreach (int k in Both)
            {
                var spring = new List<Vector3>();
                for (int i = 0; i <= 36; i++)
                {
                    float t = i / 36f, a = i * 0.9f;
                    var c = Vector3.Lerp(new Vector3(k * 0.1f, 0.285f, -0.02f), new Vector3(k * 0.19f, 0.51f, 0.03f), t);
                    spring.Add(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.014f);
                }
                Shape(MeshKit.Tube("BeeSpring" + k, 0.0038f, spring.ToArray()), "Spring", h, Vector3.zero, mSteel);
                Part(PrimitiveType.Sphere, "FeelerBall", h, new Vector3(k * 0.194f, 0.54f, 0.034f), Vector3.one * 0.085f, mYellow);
                Shape(MeshKit.Torus(0.038f, 0.008f), "BallStripe", h, new Vector3(k * 0.194f, 0.54f, 0.034f), mPupil, new Vector3(0f, 0f, k * -22f));
            }
        }

        static void DiscoFever(Transform b, Transform h)
        {
            // Hair with its own weather
            for (int i = 0; i < 64; i++)
            {
                float up = 1f - 1.5f * (i + 0.5f) / 64f, a = i * 2.39996f, w = Mathf.Sqrt(1f - up * up);
                var d = new Vector3(Mathf.Cos(a) * w, up, Mathf.Sin(a) * w);
                if (d.z > 0.34f && up < 0.72f) continue; // leave the face free
                Part(PrimitiveType.Sphere, "Curl", h, d * 0.335f + new Vector3(0f, 0.055f, -0.035f), Vector3.one * (0.185f + i % 4 * 0.012f), mAfro);
            }
            var comb = Pivot("Comb", h, new Vector3(0.24f, 0.42f, -0.06f));
            comb.localRotation = Quaternion.Euler(12f, 20f, -38f);
            Box("Back", comb, new Vector3(0f, 0.06f, 0f), new Vector3(0.13f, 0.036f, 0.014f), mPetal, 0.006f);
            for (int i = 0; i < 8; i++) Box("Tooth", comb, new Vector3(-0.056f + i * 0.016f, 0.008f, 0f), new Vector3(0.006f, 0.09f, 0.009f), mPetal, 0.002f);
            // Tinted glasses
            foreach (int k in Both)
            {
                var out_ = new Vector3(k * 0.086f, 0.012f, 0.276f).normalized;
                var lens = Pivot("Lens", h, out_ * 0.297f);
                lens.localRotation = Quaternion.Euler(Facing(out_, Vector3.up));
                Shape(MeshKit.Disc(0.068f), "Glass", lens, Vector3.zero, mShades).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Shape(MeshKit.Torus(0.07f, 0.0085f), "Rim", lens, Vector3.zero, mGold);
                Shape(MeshKit.Tube("GlassesArm" + k, 0.007f, new Vector3(k * 0.155f, 0.026f, 0.258f), new Vector3(k * 0.24f, 0.03f, 0.19f), new Vector3(k * 0.303f, 0.03f, 0.05f)), "Arm", h, Vector3.zero, mGold);
                // A star on each side, because one was not enough
                for (int i = 0; i < 5; i++) Box("Star", h, new Vector3(k * 0.155f, 0.06f, 0.262f) + Quaternion.Euler(0f, k * 30f, i * 72f) * new Vector3(0f, 0.01f, 0f), new Vector3(0.009f, 0.02f, 0.006f), mGold, 0.002f, new Vector3(0f, k * 30f, i * 72f));
            }
            Shape(MeshKit.Tube("GlassesBridge", 0.0065f, new Vector3(-0.024f, 0.026f, 0.297f), new Vector3(0f, 0.034f, 0.303f), new Vector3(0.024f, 0.026f, 0.297f)), "Bridge", h, Vector3.zero, mGold);

            // Collar points that could take an eye out
            foreach (int k in Both)
            {
                var c = Pivot("CollarPoint", b, new Vector3(k * 0.092f, 1.285f, 0.165f));
                c.localRotation = Quaternion.Euler(-24f, k * 22f, k * 26f);
                Shape(MeshKit.Loft("CollarPoint", 7f, new MeshKit.Section(-0.075f, 0.07f, 0.007f, 0f), new MeshKit.Section(0.02f, 0.056f, 0.009f, 0f), new MeshKit.Section(0.13f, 0.012f, 0.006f, 0f)), "Point", c, Vector3.zero, mWhiteCloth, new Vector3(90f, 0f, 0f));
            }
            Squash(Shape(MeshKit.Torus(0.178f, 0.026f), "CollarRing", b, new Vector3(0f, 1.33f, 0f), mWhiteCloth), 1f, 1.3f, 0.95f);
            // Chain with a mirror ball
            Shape(MeshKit.Tube("Chain", 0.0055f, new Vector3(-0.14f, 1.3f, 0.13f), new Vector3(-0.095f, 1.2f, 0.236f), new Vector3(0f, 1.07f, 0.262f), new Vector3(0.095f, 1.2f, 0.236f), new Vector3(0.14f, 1.3f, 0.13f)), "Chain", b, Vector3.zero, mGold);
            var ball = Pivot("MirrorBall", b, new Vector3(0f, 1.01f, 0.285f));
            Part(PrimitiveType.Sphere, "Core", ball, Vector3.zero, Vector3.one * 0.094f, mChar);
            Shape(MeshKit.Lathe("BallCap", V(0.014f, 0), V(0.014f, 0.014f), V(0.006f, 0.02f), V(0, 0.02f)), "Cap", ball, new Vector3(0f, 0.044f, 0f), mGold);
            for (int ring = -3; ring <= 3; ring++)
            {
                float lat = ring * 23f * Mathf.Deg2Rad, r = Mathf.Cos(lat);
                int n = Mathf.Max(5, Mathf.RoundToInt(14 * r));
                for (int i = 0; i < n; i++)
                {
                    float a = (i + ring * 0.3f) * Mathf.PI * 2f / n;
                    var d = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(lat), Mathf.Sin(a) * r);
                    Box("Mirror", ball, d * 0.0475f, new Vector3(0.0165f, 0.0165f, 0.004f), (i + ring) % 5 == 0 ? mGold : mChrome, 0.001f, Quaternion.LookRotation(d).eulerAngles);
                }
            }
            // Flared cuffs would be too much. A sash is just enough.
            Squash(Shape(MeshKit.Lathe("Sash", V(0.262f, 0), V(0.29f, 0.01f), V(0.29f, 0.06f), V(0.262f, 0.07f)), "Sash", b, new Vector3(0f, 0.8f, 0f), mBalloon), 1f, 1f, 0.88f);
        }

        /// <summary>The partner for the Mop Dance. She has done this before.</summary>
        static void DancingMop(Transform p)
        {
            Rod("Stick", p, new Vector3(0f, 0.32f, 0.36f), new Vector3(0f, 1.62f, 0.36f), 0.014f, mWood);
            Shape(MeshKit.Lathe("MopFoot", V(0, 0), V(0.024f, 0.004f), V(0.026f, 0.03f), V(0.016f, 0.05f), V(0, 0.05f)), "Foot", p, new Vector3(0f, 0.3f, 0.36f), mRedPaint);
            Part(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 1.68f, 0.36f), new Vector3(0.16f, 0.17f, 0.14f), mWood);
            for (int i = 0; i < 34; i++) // hair
            {
                float a = i * Mathf.PI / 17f, long_ = 0.2f + 0.05f * (i % 3);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (d.z < -0.5f) long_ = 0.06f; // a fringe, so she can see her partner
                Shape(MeshKit.Tube("MopHair" + i, 0.0125f, new Vector3(0f, 1.77f, 0.36f), new Vector3(0f, 1.76f, 0.36f) + d * 0.075f, new Vector3(0f, 1.68f, 0.36f) + d * 0.108f, new Vector3(0f, 1.7f - long_, 0.36f) + d * (0.118f + i % 2 * 0.014f)), "Hair", p, Vector3.zero, i % 5 == 0 ? mPaper : mWhiteCloth);
            }
            foreach (int k in Both)
            {
                Part(PrimitiveType.Sphere, "Eye", p, new Vector3(k * 0.032f, 1.695f, 0.294f), new Vector3(0.036f, 0.044f, 0.02f), mEye);
                Part(PrimitiveType.Sphere, "Pupil", p, new Vector3(k * 0.031f, 1.693f, 0.2855f), new Vector3(0.018f, 0.024f, 0.012f), mPupil);
                Rod("Lash", p, new Vector3(k * 0.044f, 1.712f, 0.29f), new Vector3(k * 0.062f, 1.726f, 0.286f), 0.0026f, mPupil);
                Shape(MeshKit.Loft("MopBow", 2.6f, new MeshKit.Section(0f, 0.008f, 0.012f, 0f), new MeshKit.Section(0.06f, 0.014f, 0.036f, 0f), new MeshKit.Section(0.066f, 0.004f, 0.028f, 0f)), "Bow", p, new Vector3(0f, 1.585f, 0.33f), mPetal, new Vector3(0f, k * 90f, 0f));
            }
            Shape(MeshKit.Tube("MopSmile", 0.0055f, new Vector3(-0.026f, 1.654f, 0.296f), new Vector3(-0.01f, 1.642f, 0.29f), new Vector3(0.01f, 1.642f, 0.29f), new Vector3(0.026f, 1.654f, 0.296f)), "Smile", p, Vector3.zero, mLipstick);
        }
    }
}
