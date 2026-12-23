using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Janitor's closets with their electric locks, what's waiting inside them, and one secret per room.
    /// The words for all of it (names, hints, what it does) are in CrewData.cs, in the same order.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static Material Gold => Paint("Gold", C(255, 196, 64), 0.95f, 0.86f);

        // ---------------- Secrets ----------------

        static SecretSpot Secret(int index)
        {
            var def = CrewData.Stations[st.index].secrets[index];
            var go = new GameObject("Secret: " + def.name);
            go.transform.SetParent(stRoot, false);
            var s = go.AddComponent<SecretSpot>();
            s.index = index;
            st.secrets[index] = s;
            return s;
        }

        static Interactable SecretUse(SecretSpot s, int step, Vector3 at, string prompt, float range = 2.4f)
        {
            var use = Use(s.transform, at, Interactable.Kind.Secret, s.index * 4 + step, range);
            use.prompt = prompt;
            ArrayUtility.Add(ref s.uses, use);
            return use;
        }

        /// <summary>Something to pick up. `build` makes it, with its feet at `at`.</summary>
        static SecretSpot SecretPickup(int index, Vector3 at, float yaw, string prompt, System.Action<Transform> build, float middle = 0.18f)
        {
            var s = Secret(index);
            var p = Pivot("Prize", s.transform, at);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            build(p);
            Merge(p);
            s.prize = p.gameObject;
            SecretUse(s, 0, at + Vector3.up * middle, prompt);
            return s;
        }

        static AudioSource SecretMusic(SecretSpot s, Vector3 at)
        {
            var go = new GameObject("Music");
            go.transform.SetParent(s.transform, false);
            go.transform.localPosition = at;
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 1f;
            a.minDistance = 3f;
            a.maxDistance = 18f;
            a.rolloffMode = AudioRolloffMode.Linear;
            s.music = a;
            return a;
        }

        static void SecretWash(int index, DirtMaskSurface surface, bool sings)
        {
            var s = Secret(index);
            s.wash = surface;
            if (sings) SecretMusic(s, surface.transform.localPosition + Vector3.up);
        }

        /// <summary>One of the corridor's dripping valves: a pipe stub, a wheel that turns, and the drip.</summary>
        static void DrippingValve(SecretSpot s, int step, Vector3 at, float yaw)
        {
            Prop("Leaky valve", at, yaw, p =>
            {
                Shape(MeshKit.Lathe("ValvePlate", V(0, 0), V(0.15f, 0), V(0.14f, 0.025f), V(0, 0.025f)), "Plate", p, Vector3.zero, mChar, new Vector3(-90f, 0f, 0f));
                for (int i = 0; i < 6; i++) Bolt(p, Quaternion.Euler(0f, 0f, i * 60f) * new Vector3(0f, 0.12f, -0.025f), Vector3.back, 0.014f);
                Rod("Stub", p, new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0f, -0.2f), 0.05f, mTeal);
                Part(PrimitiveType.Sphere, "Body", p, new Vector3(0f, 0f, -0.2f), Vector3.one * 0.17f, mBrass);
                Rod("Spout", p, new Vector3(0f, -0.04f, -0.2f), new Vector3(0f, -0.17f, -0.2f), 0.03f, mBrass);
                Shape(MeshKit.Torus(0.032f, 0.009f), "SpoutRim", p, new Vector3(0f, -0.17f, -0.2f), mSteel);
            });
            var rot = Quaternion.Euler(0f, yaw, 0f);
            var wheel = Pivot("Valve wheel", s.transform, at + rot * new Vector3(0f, 0f, -0.33f));
            wheel.localRotation = rot;
            Handwheel(wheel, Vector3.zero, 0.13f, Vector3.back, mRedPaint);
            ArrayUtility.Add(ref s.moves, new SecretSpot.Move { what = wheel, turn = new Vector3(0f, 0f, 170f) });
            SecretUse(s, step, at + rot * new Vector3(0f, 0f, -0.33f), "Shut the valve");
            ArrayUtility.Add(ref s.drips, Drip(s.transform, at + rot * new Vector3(0f, -0.19f, -0.2f)));
        }

        static ParticleSystem Drip(Transform parent, Vector3 at)
        {
            var go = new GameObject("Drip");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.055f);
            main.startColor = new Color(0.65f, 0.95f, 1f, 0.95f);
            main.gravityModifier = 0.35f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 20;
            var emission = ps.emission;
            emission.rateOverTime = 2.4f;
            var shape = ps.shape;
            shape.enabled = false;
            var hit = ps.collision;
            hit.enabled = true;
            hit.type = ParticleSystemCollisionType.World;
            hit.collidesWith = JanitorPlayer.SprayMask;
            hit.bounce = 0.25f;
            hit.dampen = 0.5f;
            hit.lifetimeLoss = 0.6f;
            hit.quality = ParticleSystemCollisionQuality.Low;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mDot;
            return ps;
        }

        // ---------------- Things to find ----------------

        /// <summary>A garden gnome who went to space and got a job. About 45 cm tall, facing -Z.</summary>
        static void Gnome(Transform p, Material coat)
        {
            foreach (int k in Both)
            {
                Part(PrimitiveType.Sphere, "Boot", p, new Vector3(k * 0.045f, 0.028f, -0.025f), new Vector3(0.075f, 0.06f, 0.13f), mChar);
                Shape(MeshKit.Capsule(0.026f, 0.13f), "Arm", p, new Vector3(k * 0.1f, 0.155f, -0.03f), coat, new Vector3(35f, 0f, k * 18f));
                Part(PrimitiveType.Sphere, "Mitten", p, new Vector3(k * 0.108f, 0.1f, -0.07f), Vector3.one * 0.05f, mYellow);
            }
            Shape(MeshKit.SmoothLathe("GnomeBody", V(0, 0.035f), V(0.08f, 0.04f), V(0.108f, 0.1f), V(0.1f, 0.17f), V(0.07f, 0.23f), V(0, 0.25f)), "Body", p, Vector3.zero, coat);
            Shape(MeshKit.Torus(0.106f, 0.011f), "Belt", p, new Vector3(0f, 0.115f, 0f), mLeather);
            Box("Buckle", p, new Vector3(0f, 0.115f, -0.113f), new Vector3(0.04f, 0.032f, 0.012f), mBrass, 0.004f);
            Part(PrimitiveType.Sphere, "Head", p, new Vector3(0f, 0.255f, 0f), Vector3.one * 0.135f, mPlunger);
            Part(PrimitiveType.Sphere, "Beard", p, new Vector3(0f, 0.205f, -0.052f), new Vector3(0.14f, 0.16f, 0.075f), mPaper);
            foreach (int k in Both) Part(PrimitiveType.Sphere, "Moustache", p, new Vector3(k * 0.03f, 0.243f, -0.078f), new Vector3(0.062f, 0.028f, 0.036f), mEye);
            Part(PrimitiveType.Sphere, "Nose", p, new Vector3(0f, 0.262f, -0.082f), Vector3.one * 0.042f, mPlunger);
            foreach (int k in Both) Part(PrimitiveType.Sphere, "Eye", p, new Vector3(k * 0.03f, 0.281f, -0.062f), Vector3.one * 0.017f, mPupil);
            Shape(MeshKit.SmoothLathe("GnomeHat", V(0.078f, 0.27f), V(0.083f, 0.285f), V(0.066f, 0.33f), V(0.035f, 0.41f), V(0.012f, 0.47f), V(0, 0.48f)), "Hat", p, Vector3.zero, mRedPaint, new Vector3(4f, 0f, 0f));
            Shape(MeshKit.Torus(0.081f, 0.008f), "HatBand", p, new Vector3(0f, 0.292f, -0.02f), mYellow, new Vector3(4f, 0f, 0f));
            // Every gnome here is on the cleaning staff
            Rod("Mop", p, new Vector3(0.12f, 0.02f, -0.08f), new Vector3(0.115f, 0.36f, -0.08f), 0.008f, mWood);
            Shape(MeshKit.Lathe("TinyMop", V(0, 0), V(0.045f, 0.004f), V(0.032f, 0.05f), V(0.008f, 0.07f), V(0, 0.07f)), "MopHead", p, new Vector3(0.12f, 0f, -0.08f), mPaper);
        }

        /// <summary>A golden spoon lying along x. `deep`: how much of a bowl it has.</summary>
        static void Spoon(Transform p, float length, float bowl, float deep)
        {
            var g = Gold;
            Rod("Handle", p, new Vector3(-length * 0.5f, 0.02f, 0f), new Vector3(length * 0.5f - bowl, 0.03f, 0f), 0.011f, g);
            Part(PrimitiveType.Sphere, "End", p, new Vector3(-length * 0.5f, 0.02f, 0f), new Vector3(0.05f, 0.03f, 0.04f), g);
            Part(PrimitiveType.Sphere, "Gem", p, new Vector3(-length * 0.5f, 0.034f, 0f), Vector3.one * 0.022f, mRedPaint);
            Squash(Shape(MeshKit.SmoothLathe($"SpoonBowl{deep:0.00}", V(0, 0), V(0.7f, 0.12f * deep), V(1f, 0.55f * deep), V(0.94f, 0.55f * deep), V(0.6f, 0.2f * deep), V(0, 0.1f * deep)), "Bowl", p, new Vector3(length * 0.5f - bowl * 0.2f, 0.006f, 0f), g), bowl, bowl, bowl * 0.72f);
        }

        static void TurboPump(Transform p)
        {
            Shape(MeshKit.Lathe("PumpBody", V(0, 0), V(0.12f, 0), V(0.13f, 0.02f), V(0.13f, 0.22f), V(0.1f, 0.26f), V(0.05f, 0.28f), V(0, 0.28f)), "Body", p, Vector3.zero, mOrange);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.132f, 0.01f), "Fin", p, new Vector3(0f, 0.05f + i * 0.045f, 0f), mSteel);
            Shape(MeshKit.Lathe("PumpTop", V(0.05f, 0), V(0.065f, 0.02f), V(0.03f, 0.06f), V(0, 0.06f)), "Top", p, new Vector3(0f, 0.28f, 0f), mBrass);
            Dial(p, new Vector3(0f, 0.15f, -0.145f), 0.06f, Vector3.back);
            foreach (int k in Both) Shape(MeshKit.Tube($"PumpPipe{k}", 0.02f, new Vector3(k * 0.1f, 0.05f, 0f), new Vector3(k * 0.21f, 0.06f, 0f), new Vector3(k * 0.22f, 0.24f, 0f), new Vector3(k * 0.1f, 0.3f, 0f), new Vector3(k * 0.03f, 0.3f, 0f)), "Pipe", p, Vector3.zero, mBrass);
        }

        static void SpringHeels(Transform p)
        {
            foreach (int k in Both)
            {
                var b = Pivot("Boot", p, new Vector3(k * 0.1f, 0.12f, 0f));
                var coil = new List<Vector3>();
                for (int i = 0; i <= 44; i++) { float a = i * 0.7f; coil.Add(new Vector3(0.045f * Mathf.Cos(a), -0.115f + i * 0.0026f, 0.045f * Mathf.Sin(a))); }
                Shape(MeshKit.Tube("HeelSpring", 0.008f, coil.ToArray()), "Spring", b, new Vector3(0f, 0f, 0.03f), mSteel);
                Box("Sole", b, new Vector3(0f, 0.005f, -0.02f), new Vector3(0.11f, 0.03f, 0.27f), mRubber, 0.013f);
                Box("Foot", b, new Vector3(0f, 0.055f, -0.02f), new Vector3(0.105f, 0.09f, 0.25f), mRedPaint, 0.04f);
                Shape(MeshKit.Lathe("BootLeg", V(0.052f, 0), V(0.054f, 0.12f), V(0.064f, 0.13f), V(0.064f, 0.155f), V(0.045f, 0.155f), V(0.04f, 0.03f)), "Leg", b, new Vector3(0f, 0.07f, 0.045f), mRedPaint);
                Shape(MeshKit.Torus(0.062f, 0.012f), "Cuff", b, new Vector3(0f, 0.215f, 0.045f), mYellow);
            }
        }

        static void TankCover(Transform p)
        {
            Material[] stripe = { mOrange, mPaper, mTeal, mPaper };
            for (int i = 0; i < 8; i++)
            {
                float r = i < 6 ? 0.15f : i == 6 ? 0.125f : 0.08f;
                Shape(MeshKit.Torus(r, 0.028f), "Knit", p, new Vector3(0f, 0.03f + i * 0.046f, 0f), stripe[i % 4]);
                if (i < 6) Shape(MeshKit.Lathe("KnitWall", V(0.15f, 0), V(0.15f, 0.05f)), "Wall", p, new Vector3(0f, 0.01f + i * 0.046f, 0f), stripe[i % 4]);
            }
            Shape(MeshKit.SmoothLathe("KnitTop", V(0.13f, 0), V(0.08f, 0.06f), V(0, 0.08f)), "Top", p, new Vector3(0f, 0.31f, 0f), mOrange);
            Part(PrimitiveType.Sphere, "Bobble", p, new Vector3(0f, 0.42f, 0f), Vector3.one * 0.11f, mPaper);
            Box("Label", p, new Vector3(0f, 0.17f, -0.182f), new Vector3(0.08f, 0.05f, 0.012f), mPaper, 0.004f);
        }

        /// <summary>A pair of very long rubber gloves, lying along x.</summary>
        static void LongGloves(Transform p)
        {
            foreach (int k in Both)
            {
                var g = Pivot("Glove", p, new Vector3(k * 0.02f, 0.045f + (k > 0 ? 0.035f : 0f), k * 0.055f));
                g.localRotation = Quaternion.Euler(0f, k * 7f, 0f);
                Shape(MeshKit.Lathe("LongCuff", V(0.05f, 0), V(0.056f, 0.01f), V(0.043f, 0.05f), V(0.034f, 0.4f), V(0, 0.4f)), "Sleeve", g, new Vector3(-0.3f, 0f, 0f), mYellow, new Vector3(0f, 0f, -90f));
                Box("Palm", g, new Vector3(0.14f, 0f, 0f), new Vector3(0.1f, 0.036f, 0.088f), mYellow, 0.016f);
                for (int i = 0; i < 4; i++) Shape(MeshKit.Capsule(0.0125f, 0.1f), "Finger", g, new Vector3(0.225f, 0f, -0.033f + i * 0.022f), mYellow, new Vector3(0f, (i - 1.5f) * -6f, 90f));
                Shape(MeshKit.Capsule(0.013f, 0.08f), "Thumb", g, new Vector3(0.13f, 0f, 0.055f), mYellow, new Vector3(0f, -40f, 90f));
            }
        }

        // ---------------- The closet ----------------

        /// <summary>The box beside a closet door that says no. Its light goes green with the power.</summary>
        static void ElectricLock(Vector3 at, float yaw, Vector3 door)
        {
            var s = Prop("Electric lock", at, yaw, p =>
            {
                Box("Case", p, new Vector3(0f, 0f, -0.06f), new Vector3(0.36f, 0.52f, 0.12f), mYellow, 0.03f);
                Box("Face", p, new Vector3(0f, -0.06f, -0.125f), new Vector3(0.28f, 0.28f, 0.02f), mChar, 0.01f);
                for (int i = 0; i < 9; i++) Box("Key", p, new Vector3(-0.08f + i % 3 * 0.08f, 0.02f - i / 3 * 0.08f, -0.14f), new Vector3(0.055f, 0.055f, 0.02f), i == 4 ? mOrange : mShell, 0.008f);
                foreach (int a in Both) foreach (int b in Both) Bolt(p, new Vector3(a * 0.15f, b * 0.23f, -0.12f), Vector3.back, 0.013f);
                Rod("Conduit", p, new Vector3(0f, 0.25f, -0.06f), new Vector3(0f, 1.25f, -0.06f), 0.025f, mSteel);
                Shape(MeshKit.Torus(0.055f, 0.014f), "LightRim", p, new Vector3(0f, 0.17f, -0.125f), mSteel, FaceForward);
            });
            st.lockShut = Glow("LockShut", C(255, 50, 36), 2.2f);
            st.lockOpen = Glow("LockOpen", C(70, 255, 110), 2f);
            st.lockLight = Part(PrimitiveType.Sphere, "LockLight", s.transform, new Vector3(0f, 0.17f, -0.125f), new Vector3(0.095f, 0.095f, 0.06f), st.lockShut).GetComponent<Renderer>();
            st.closetLock = Use(stRoot, door, Interactable.Kind.Lock, 0, 2.8f);
        }

        /// <summary>Shelves of things that smell of lemon. The left half of the top one is kept clear.</summary>
        static void SoapShelves(Vector3 at, float yaw) => Prop("Cleaning shelves", at, yaw, p =>
        {
            foreach (int k in Both) foreach (float z in new[] { -0.05f, -0.37f }) Box("Upright", p, new Vector3(k * 0.8f, 1.04f, z), new Vector3(0.05f, 2.08f, 0.05f), mChar, 0.012f);
            Solid("ShelfSolid", p, new Vector3(0f, 1.04f, -0.21f), new Vector3(1.6f, 2.08f, 0.4f));
            Material[] soap = { mBottle, mRedPaint, mYellow, mLeaf, mOrange };
            for (int s = 0; s < 4; s++)
            {
                float y = 0.16f + s * 0.62f;
                Box("Shelf", p, new Vector3(0f, y, -0.21f), new Vector3(1.6f, 0.04f, 0.4f), mSteel, 0.012f);
                for (int i = s == 3 ? 4 : 0; i < 8; i++)
                {
                    float x = -0.68f + i * 0.194f;
                    var c = new Vector3(x, y + 0.02f, -0.2f);
                    int kind = (i * 2 + s) % 4;
                    if (kind == 0)
                        for (int j = 0; j < 3; j++) Shape(MeshKit.Lathe("PaperRoll", V(0.02f, 0), V(0.07f, 0), V(0.07f, 0.11f), V(0.02f, 0.11f)), "Roll", p, c + Vector3.up * j * 0.112f, mPaper);
                    else if (kind == 1)
                    {
                        Shape(MeshKit.SmoothLathe("BigSoap", V(0, 0), V(0.065f, 0.004f), V(0.07f, 0.03f), V(0.066f, 0.2f), V(0.03f, 0.25f), V(0.02f, 0.27f), V(0, 0.27f)), "Soap", p, c, soap[(i + s) % 5]);
                        Shape(MeshKit.Lathe("SoapCap", V(0.026f, 0), V(0.024f, 0.035f), V(0, 0.035f)), "Cap", p, c + Vector3.up * 0.265f, mShell);
                    }
                    else if (kind == 2)
                    {
                        Box("Tub", p, c + Vector3.up * 0.1f, new Vector3(0.16f, 0.2f, 0.2f), soap[(i + s * 2) % 5], 0.02f);
                        Box("TubLid", p, c + Vector3.up * 0.21f, new Vector3(0.17f, 0.03f, 0.21f), mShell, 0.01f);
                    }
                    else for (int j = 0; j < 4; j++) Box("Sponge", p, c + new Vector3(0f, 0.03f + j * 0.055f, 0f), new Vector3(0.13f, 0.05f, 0.18f), j % 2 == 0 ? mYellow : mLeaf, 0.015f, new Vector3(0f, j * 7f - 10f, 0f));
                }
            }
        });

        static void MopRack(Vector3 at, float yaw) => Prop("Mop rack", at, yaw, p =>
        {
            Box("Rail", p, new Vector3(0f, 1.75f, -0.04f), new Vector3(1.5f, 0.12f, 0.06f), mWood, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.54f + i * 0.36f;
                Box("Clip", p, new Vector3(x, 1.75f, -0.09f), new Vector3(0.09f, 0.07f, 0.06f), mBrass, 0.015f);
                Rod("Handle", p, new Vector3(x, 0.4f, -0.12f), new Vector3(x, 1.95f, -0.1f), 0.018f, i % 2 == 0 ? mWood : mOrange);
                if (i % 2 == 0) Shape(MeshKit.Lathe("MopHead", V(0, 0), V(0.17f, 0.02f), V(0.12f, 0.2f), V(0.03f, 0.3f), V(0, 0.3f)), "MopHead", p, new Vector3(x, 0.14f, -0.18f), mPaper);
                else
                {
                    Box("Broom", p, new Vector3(x, 0.36f, -0.12f), new Vector3(0.3f, 0.07f, 0.09f), mRedPaint, 0.02f);
                    for (int j = 0; j < 7; j++) Box("Bristle", p, new Vector3(x - 0.12f + j * 0.04f, 0.26f, -0.12f), new Vector3(0.026f, 0.17f, 0.07f), mNoodle, 0.008f);
                }
            }
        });

        /// <summary>Lit board on the closet's far wall, where the prize hangs.</summary>
        static void GearRack(Vector3 at, float yaw) => Prop("Equipment rack", at, yaw, p =>
        {
            Box("Board", p, new Vector3(0f, 1.5f, -0.03f), new Vector3(1.5f, 1.1f, 0.05f), mTeal, 0.02f);
            foreach (int k in Both)
            {
                Box("SideTrim", p, new Vector3(k * 0.77f, 1.5f, -0.04f), new Vector3(0.07f, 1.2f, 0.08f), mOrange, 0.02f);
                Box("TopTrim", p, new Vector3(0f, 1.5f + k * 0.58f, -0.04f), new Vector3(1.6f, 0.07f, 0.08f), mOrange, 0.02f);
            }
            for (int i = 0; i < 9; i++) for (int j = 0; j < 6; j++) Part(PrimitiveType.Sphere, "PegHole", p, new Vector3(-0.6f + i * 0.15f, 1.12f + j * 0.15f, -0.055f), new Vector3(0.024f, 0.024f, 0.006f), mPupil);
            Box("Ledge", p, new Vector3(0f, 0.86f, -0.18f), new Vector3(1.6f, 0.06f, 0.34f), mWood, 0.02f, solid: true);
            foreach (int k in Both) Box("Bracket", p, new Vector3(k * 0.6f, 0.72f, -0.12f), new Vector3(0.05f, 0.24f, 0.2f), mSteel, 0.012f);
            Box("LampHood", p, new Vector3(0f, 2.2f, -0.2f), new Vector3(0.9f, 0.07f, 0.16f), mChar, 0.02f);
            foreach (int k in Both) Rod("LampArm", p, new Vector3(k * 0.3f, 2.1f, -0.03f), new Vector3(k * 0.3f, 2.2f, -0.18f), 0.012f, mSteel);
        });

        /// <summary>What hangs on the rack. `build` makes it centred on `at`, facing the rack's -Z.</summary>
        static void GearOnRack(int slot, Vector3 at, float yaw, System.Action<Transform> build)
        {
            var def = CrewData.Stations[st.index].gear[slot];
            var p = Pivot("Gear: " + def.name, stRoot, at);
            p.localRotation = Quaternion.Euler(0f, yaw, 0f);
            build(p);
            Merge(p);
            var use = Use(p, Vector3.back * 0.06f, Interactable.Kind.Gear, slot, 2.6f);
            use.prompt = "Take the " + def.name;
            var glow = Lamp("GearGlow", p, LightType.Point, new Vector3(0f, 0.35f, -0.5f), C(150, 235, 255), 1.1f, 2.6f);
            glow.renderMode = LightRenderMode.Auto;
            st.gear[slot] = p.gameObject;
        }

        static void SudslingerOnRack(Transform p)
        {
            var g = Pivot("Gun", p, Vector3.zero);
            g.localRotation = Quaternion.Euler(0f, 90f, 0f);
            g.localScale = Vector3.one * 1.7f;
            var own = new List<Renderer>();
            BuildSprayer(g, new List<Renderer>(), own);
            foreach (var r in own) if (r != null) Object.DestroyImmediate(r.gameObject);
            foreach (int k in Both) Rod("Hook", p, new Vector3(k * 0.13f, -0.09f, 0.14f), new Vector3(k * 0.13f, -0.09f, -0.1f), 0.012f, mBrass);
        }

        /// <summary>
        /// The Suds Cannon: a fat brass-mouthed barrel with a foam canister, clipped under the
        /// Sudslinger. Also used for the one on the rack. Runs along +Z like the gun.
        /// </summary>
        static void BuildCannon(Transform c)
        {
            Shape(MeshKit.Lathe("CannonTube", V(0, 0), V(0.024f, 0), V(0.03f, 0.012f), V(0.03f, 0.12f), V(0.027f, 0.13f), V(0.03f, 0.15f), V(0.044f, 0.19f), V(0.047f, 0.2f), V(0.041f, 0.2f), V(0.028f, 0.16f), V(0, 0.155f)), "Tube", c, new Vector3(0f, -0.062f, 0.125f), mTeal, FaceForward);
            Shape(MeshKit.Torus(0.046f, 0.0055f), "Mouth", c, new Vector3(0f, -0.062f, 0.325f), mBrass, FaceForward);
            for (int i = 0; i < 3; i++) Shape(MeshKit.Torus(0.031f, 0.0045f), "Band", c, new Vector3(0f, -0.062f, 0.155f + i * 0.036f), i == 1 ? mOrange : mSteel, FaceForward);
            foreach (float z in new[] { 0.15f, 0.215f }) Box("Clamp", c, new Vector3(0f, -0.028f, z), new Vector3(0.034f, 0.03f, 0.016f), mChar, 0.005f);
            Shape(MeshKit.Capsule(0.021f, 0.1f), "Canister", c, new Vector3(0.05f, -0.052f, 0.17f), mPlunger, FaceForward);
            Shape(MeshKit.Lathe("CanCap", V(0.012f, 0), V(0.012f, 0.014f), V(0, 0.016f)), "CanCap", c, new Vector3(0.05f, -0.052f, 0.219f), mBrass, FaceForward);
            Shape(MeshKit.Tube("FoamFeed", 0.005f, new Vector3(0.05f, -0.052f, 0.23f), new Vector3(0.048f, -0.05f, 0.25f), new Vector3(0.034f, -0.055f, 0.258f), new Vector3(0.022f, -0.06f, 0.25f)), "Feed", c, Vector3.zero, mBrass);
            for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, "Foam", c, new Vector3(-0.014f + i * 0.0095f, -0.062f + (i % 2) * 0.012f, 0.292f), Vector3.one * (0.02f + i % 3 * 0.004f), mEye);
        }

        /// <summary>Joins up a model's many shapes, one mesh per material, for things that aren't washable.</summary>
        static void Merge(Transform root)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var gone = new List<GameObject>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var m = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                if (!groups.TryGetValue(r.sharedMaterial, out var list)) groups[r.sharedMaterial] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = m.determinant < 0f ? MeshKit.Mirrored(mesh) : mesh, transform = m });
                gone.Add(r.gameObject);
            }
            foreach (var go in gone)
            {
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(go.GetComponent<MeshFilter>());
            }
            for (int i = root.childCount - 1; i >= 0; i--) Prune(root.GetChild(i));
            foreach (var g in groups)
            {
                var go = new GameObject(g.Key.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = MeshKit.Combine(root.name + " " + g.Key.name, g.Value);
                go.AddComponent<MeshRenderer>().sharedMaterial = g.Key;
            }
        }

        // ---------------- Bay 7 ----------------

        static void ClosetOne()
        {
            Room("Janitor's Closet", 10.3f, 6.3f, 13.9f, 10f, 3f, "room_machine", "floor_deck", Hole.Door('N', 12.1f));
            Doorway(new Vector3(12.1f, 0f, 10.15f), true, 2f, 2.5f, null, "closet", powered: true, window: true);
            GearRack(new Vector3(12.1f, 0f, 6.3f), 180f);
            GearOnRack(0, new Vector3(12.1f, 1.5f, 6.52f), 180f, SudslingerOnRack);
            SoapShelves(new Vector3(10.3f, 0f, 8.3f), -90f);
            MopRack(new Vector3(13.9f, 0f, 8f), 90f);
            MopBucket(new Vector3(10.85f, 0f, 6.85f), 0f);
            Drum(new Vector3(13.5f, 0f, 6.7f), mYellow, "drum_soap", new Vector3(-1f, 0f, 0.7f));
            CeilingLamp(12.1f, 3f, 8.2f, 1.8f, true);
            RoomLight(12.1f, 2.5f, 8.3f, 1.2f, 7f);
            Emergency(new Vector3(13.88f, 2.55f, 7f), 90f, 0.7f, 6f);
        }

        static void SecretsOne(DirtMaskSurface hummingCrate)
        {
            SecretWash(0, hummingCrate, true);

            room = "Corridor";
            var drips = Secret(1);
            DrippingValve(drips, 0, new Vector3(-10f, 1.15f, 11.2f), -90f);
            DrippingValve(drips, 1, new Vector3(0.95f, 0.62f, 10.3f), 180f);
            DrippingValve(drips, 2, new Vector3(14f, 1.3f, 12.3f), 90f);

            SecretPickup(2, new Vector3(-1.6f, 1.99f, 14.08f), 200f, "Pick up the gnome", p => Gnome(p, mTeal));
            SecretPickup(3, new Vector3(5.98f, 0f, 16f), 90f, "Pick up the gnome", p => Gnome(p, mSuit));

            room = "Generator Room";
            Prop("High shelf", new Vector3(7.5f, 2.42f, 16.8f), -90f, p =>
            {
                Box("Plank", p, new Vector3(0f, 0f, -0.2f), new Vector3(0.9f, 0.04f, 0.4f), mWood, 0.012f);
                foreach (int k in Both) Box("Bracket", p, new Vector3(k * 0.32f, -0.09f, -0.12f), new Vector3(0.035f, 0.15f, 0.22f), mSteel, 0.01f);
                for (int i = 0; i < 3; i++) Shape(MeshKit.Torus(0.09f, 0.02f), "Gasket", p, new Vector3(0.28f, 0.04f + i * 0.04f, -0.2f), mRubber);
            });
            SecretPickup(4, new Vector3(7.72f, 2.44f, 16.7f), -90f, "Fit the Turbo Pump to your jetpack", TurboPump);
            // The toes stick out, or the bed is in the way unless you stand at just the right distance
            SecretPickup(5, new Vector3(-13.85f, 0f, 4.42f), 180f, "Put on the Spring Heels", SpringHeels, 0.14f);
            SecretPickup(6, new Vector3(13.45f, 0f, 9.55f), 45f, "Pick up the gnome", p => Gnome(p, mOrange));
        }

        // ---------------- The Greasy Spoon ----------------

        static void ClosetTwo()
        {
            Room("Janitor's Closet", -12.3f, -4.2f, -9.3f, -0.3f, 3f, "room_machine", "floor_deck", Hole.Door('E', -2.2f));
            Doorway(new Vector3(-9.15f, 0f, -2.2f), false, 2f, 2.5f, null, "closet", powered: true, window: true);
            GearRack(new Vector3(-12.3f, 0f, -2.2f), -90f);
            GearOnRack(0, new Vector3(-12.08f, 1.62f, -2.2f), -90f, p =>
            {
                var c = Pivot("Cannon", p, new Vector3(0f, 0.16f, 0f));
                c.localRotation = Quaternion.Euler(0f, 90f, 0f);
                c.localScale = Vector3.one * 2.3f;
                c.localPosition = new Vector3(-0.52f, 0.14f, 0f);
                BuildCannon(c);
                foreach (int k in Both) Rod("Hook", p, new Vector3(k * 0.13f, -0.08f, 0.16f), new Vector3(k * 0.13f, -0.08f, -0.08f), 0.012f, mBrass);
            });
            GearOnRack(1, new Vector3(-12.08f, 0.89f, -2.65f), -90f, p => ShipDuck(p, 0.34f, 180f));
            SoapShelves(new Vector3(-10.9f, 0f, -0.3f), 0f);
            MopRack(new Vector3(-10.8f, 0f, -4.2f), 180f);
            Drum(new Vector3(-11.9f, 0f, -0.75f), mTeal, "drum_soap", new Vector3(1f, 0f, -0.6f));
            CeilingLamp(-10.8f, 3f, -2.2f, 1.8f, false);
            RoomLight(-10.8f, 2.5f, -2.2f, 1.2f, 7f);
            Emergency(new Vector3(-12.28f, 2.55f, -3.6f), -90f, 0.7f, 6f);
        }

        /// <summary>A duck on a spring. It goes on the front of the ship.</summary>
        static void ShipDuck(Transform p, float size, float yaw)
        {
            Shape(MeshKit.Lathe("DuckBase", V(0, 0), V(0.32f, 0), V(0.3f, 0.06f), V(0.16f, 0.1f), V(0, 0.1f)), "Base", p, Vector3.zero, mBrass).transform.localScale = Vector3.one * size;
            var coil = new List<Vector3>();
            for (int i = 0; i <= 32; i++) { float a = i * 0.8f; coil.Add(new Vector3(0.12f * Mathf.Cos(a), 0.08f + i * 0.0085f, 0.12f * Mathf.Sin(a))); }
            Shape(MeshKit.Tube("DuckSpring", 0.022f, coil.ToArray()), "Spring", p, Vector3.zero, mSteel).transform.localScale = Vector3.one * size;
            Duck(p, Vector3.up * (0.32f * size), size, yaw);
        }

        static void SecretsTwo(DirtMaskSurface hood)
        {
            SecretPickup(0, new Vector3(2.4f, 5.86f, -16f), 0f, "Pick up the golden teaspoon", p => Spoon(p, 0.4f, 0.09f, 0.7f), 0.03f);

            var songs = Secret(1);
            for (int i = 0; i < 3; i++) SecretUse(songs, i, new Vector3(11.2f, 1.15f, 7.4f), i == 0 ? "Play a song" : i == 1 ? "Play another song" : "Play one last song");
            songs.inOrder = true;
            SecretMusic(songs, new Vector3(11.3f, 1.2f, 7.4f));

            SecretWash(2, hood, false);
            SecretPickup(3, new Vector3(3.62f, 0f, 21.12f), 0f, "Put the cover on your jetpack", TankCover, 0.25f);

            // Handle up, bowl down, in the last toilet
            SecretPickup(4, new Vector3(17.84f, 0.27f, 4.5f), 0f, "Fish out the golden ladle", p =>
            {
                var t = Pivot("Tilt", p, new Vector3(0f, 0.33f, 0f));
                t.localRotation = Quaternion.Euler(0f, 0f, -80f);
                Spoon(t, 0.62f, 0.1f, 1.3f);
            }, 0.45f);

            // A picture that swings open, and what's behind it
            var safe = Secret(5);
            var at = new Vector3(12.3f, 1.65f, 9.15f);
            var behind = Pivot("Safe", safe.transform, at);
            behind.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Box("Case", behind, new Vector3(0f, 0f, -0.02f), new Vector3(0.56f, 0.5f, 0.04f), mChar, 0.01f);
            Box("Dark", behind, new Vector3(0f, 0f, -0.042f), new Vector3(0.44f, 0.38f, 0.01f), mPupil, 0.004f);
            foreach (int k in Both)
            {
                Box("RimX", behind, new Vector3(k * 0.25f, 0f, -0.06f), new Vector3(0.05f, 0.5f, 0.06f), mSteel, 0.01f);
                Box("RimY", behind, new Vector3(0f, k * 0.22f, -0.06f), new Vector3(0.54f, 0.05f, 0.06f), mSteel, 0.01f);
            }
            Merge(behind);
            var spoon = Pivot("Prize", safe.transform, at + new Vector3(0.075f, -0.02f, 0f));
            spoon.localRotation = Quaternion.Euler(0f, -90f, 0f) * Quaternion.Euler(-80f, 0f, 0f) * Quaternion.Euler(0f, -35f, 0f);
            Spoon(spoon, 0.36f, 0.075f, 1f);
            Merge(spoon);
            safe.prize = spoon.gameObject;
            var picture = Pivot("Picture", safe.transform, at + new Vector3(0.11f, 0f, -0.36f));
            picture.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Box("Frame", picture, new Vector3(-0.36f, 0f, 0f), new Vector3(0.74f, 0.96f, 0.03f), Gold, 0.012f);
            Card("Print", picture, new Vector3(-0.36f, 0f, -0.018f), V(0.62f, 0.84f), Picture("poster_smile", 0.6f), Vector3.zero);
            safe.moves = new[] { new SecretSpot.Move { what = picture, turn = new Vector3(0f, -115f, 0f) } };
            SecretUse(safe, 0, at + Vector3.right * 0.1f, "Look behind the picture");
            SecretUse(safe, 1, at + Vector3.right * 0.1f, "Take the golden soup spoon");
            safe.inOrder = true;

            SecretPickup(6, new Vector3(-15.86f, 2.185f, 10.74f), 0f, "Pick up the golden ice cream spoon", p => Spoon(p, 0.38f, 0.085f, 1.5f), 0.03f);
            SecretPickup(7, new Vector3(-11.3f, 2.045f, -0.52f), 0f, "Put on the extra long gloves", LongGloves, 0.06f);
        }
    }
}
