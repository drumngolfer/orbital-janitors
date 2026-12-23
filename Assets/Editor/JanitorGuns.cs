using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The guns, in the order of Armory.Guns. Each runs along +Z with its grip and foregrip in the same two
    /// places, so the janitor's hands (JanitorRig.cs) fit all of them. The Sudslinger is in JanitorArt.cs.
    /// </summary>
    public static partial class PrototypeSetup
    {
        static Material mToy, mToyDark, mChrome, mSoapPink;

        static void LoadGunPaint()
        {
            mToy = Paint("ToyGreen", C(116, 208, 58), 0f, 0.78f);
            mToyDark = Paint("ToyBlue", C(38, 110, 214), 0f, 0.78f);
            mChrome = Paint("Chrome", C(206, 212, 220), 0.95f, 0.86f);
            mSoapPink = Glow("SoapPink", C(246, 120, 170), 0.3f);
        }

        /// <summary>All the guns under `gun`, and the first-person hands that hold them.</summary>
        static void BuildGuns(JanitorRig rig, Transform gun, List<Renderer> tint, List<Renderer> own)
        {
            var builders = new System.Action<Transform>[] { BuildSquirtGun, BuildSudslinger, BuildGeyser, BuildSudsCannon };
            rig.guns = new GameObject[builders.Length];
            for (int i = 0; i < builders.Length; i++)
            {
                var g = Pivot("Gun: " + Armory.Guns[i].name, gun, Vector3.zero);
                builders[i](g);
                rig.guns[i] = g.gameObject;
            }
            OwnHands(gun, tint, own);
            foreach (var r in gun.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The hands and sleeves only the player holding the gun sees (everyone else sees the real arms).</summary>
        static void OwnHands(Transform gun, List<Renderer> tint, List<Renderer> own)
        {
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
            for (int i = before; i < gun.childCount; i++) own.AddRange(gun.GetChild(i).GetComponentsInChildren<Renderer>());
        }

        /// <summary>Pistol grip, trigger, guard and hose port: the same on every gun.</summary>
        static void GunHandle(Transform gun, Material grip, Material trigger, Material guard, Material port)
        {
            Box("Grip", gun, new Vector3(0f, -0.085f, -0.085f), new Vector3(0.042f, 0.12f, 0.055f), grip, 0.016f, new Vector3(14f, 0f, 0f));
            Box("Trigger", gun, new Vector3(0f, -0.062f, -0.028f), new Vector3(0.014f, 0.038f, 0.012f), trigger, 0.005f, new Vector3(-16f, 0f, 0f));
            Shape(MeshKit.Tube("Guard", 0.0055f, new Vector3(0f, -0.045f, 0.008f), new Vector3(0f, -0.085f, 0f), new Vector3(0f, -0.1f, -0.03f), new Vector3(0f, -0.098f, -0.065f)), "Guard", gun, Vector3.zero, guard);
            Shape(MeshKit.Lathe("HosePort", V(0.022f, 0), V(0.022f, 0.02f), V(0.014f, 0.024f), V(0.014f, 0.036f), V(0, 0.036f)), "HosePort", gun, new Vector3(0f, -0.012f, -0.138f), port, new Vector3(-90f, 0f, 0f));
            foreach (int k in Both)
                for (int i = 0; i < 4; i++) Box("GripRib", gun, new Vector3(k * 0.0205f, -0.053f - i * 0.0165f, -0.076f - i * 0.0042f), new Vector3(0.005f, 0.0065f, 0.042f), mRubber, 0.002f, new Vector3(14f, 0f, 0f));
        }

        /// <summary>The Squirt Gun: a bright little toy with a pump and a lost property tag.</summary>
        static void BuildSquirtGun(Transform gun)
        {
            // Two fat plastic halves with a seam round the middle
            Shape(MeshKit.Loft("SquirtBody", 2.7f, new MeshKit.Section(-0.142f, 0.012f, 0.014f, -0.004f), new MeshKit.Section(-0.136f, 0.026f, 0.032f, -0.004f), new MeshKit.Section(-0.09f, 0.033f, 0.044f, 0f), new MeshKit.Section(0.02f, 0.034f, 0.046f, 0f),
                new MeshKit.Section(0.09f, 0.03f, 0.036f, 0.006f), new MeshKit.Section(0.118f, 0.024f, 0.026f, 0.01f), new MeshKit.Section(0.124f, 0.01f, 0.012f, 0.012f)), "Body", gun, Vector3.zero, mToy);
            Shape(MeshKit.Loft("SquirtSeam", 2.7f, new MeshKit.Section(-0.146f, 0.003f, 0.018f, -0.004f), new MeshKit.Section(-0.138f, 0.003f, 0.036f, -0.004f), new MeshKit.Section(-0.09f, 0.003f, 0.048f, 0f), new MeshKit.Section(0.02f, 0.003f, 0.05f, 0f),
                new MeshKit.Section(0.09f, 0.003f, 0.04f, 0.006f), new MeshKit.Section(0.126f, 0.003f, 0.02f, 0.01f)), "Seam", gun, Vector3.zero, mToyDark);
            foreach (int k in Both)
            {
                // Moulded lightning bolt, and screws that hold the halves together
                Box("Bolt1", gun, new Vector3(k * 0.034f, 0.012f, 0.012f), new Vector3(0.006f, 0.013f, 0.05f), mYellow, 0.002f, new Vector3(28f, 0f, 0f));
                Box("Bolt2", gun, new Vector3(k * 0.034f, -0.004f, -0.018f), new Vector3(0.006f, 0.013f, 0.05f), mYellow, 0.002f, new Vector3(28f, 0f, 0f));
                foreach (var at in new[] { new Vector3(0f, 0.022f, -0.105f), new Vector3(0f, -0.026f, 0.05f), new Vector3(0f, 0.02f, 0.078f) })
                    Shape(MeshKit.Lathe("ToyScrew", V(0.006f, 0), V(0.006f, 0.0025f), V(0.003f, 0.0025f), V(0, 0.001f)), "Screw", gun, at + new Vector3(k * 0.0325f, 0f, 0f), mSteel, new Vector3(0f, 0f, k * -90f));
            }
            // A see-through tank, half full
            Shape(MeshKit.SmoothLathe("SquirtTank", V(0, -0.062f), V(0.024f, -0.058f), V(0.03f, -0.03f), V(0.03f, 0.03f), V(0.022f, 0.052f), V(0.013f, 0.056f)), "Tank", gun, new Vector3(0f, 0.071f, -0.042f), mBottle, FaceForward);
            Shape(MeshKit.Lathe("SquirtCap", V(0.016f, 0), V(0.018f, 0.004f), V(0.018f, 0.016f), V(0.013f, 0.02f), V(0, 0.02f)), "Cap", gun, new Vector3(0f, 0.071f, 0.012f), mOrange, FaceForward);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 0.785f;
                Box("CapRib", gun, new Vector3(0.0175f * Mathf.Cos(a), 0.071f + 0.0175f * Mathf.Sin(a), 0.021f), new Vector3(0.004f, 0.004f, 0.013f), mOrange, 0.001f);
            }
            foreach (float z in new[] { -0.08f, -0.012f }) Shape(MeshKit.Torus(0.0305f, 0.004f), "TankStrap", gun, new Vector3(0f, 0.071f, z), mToyDark, FaceForward);
            for (int i = 0; i < 5; i++) Part(PrimitiveType.Sphere, "Fizz", gun, new Vector3(0.01f * Mathf.Sin(i * 2.1f), 0.096f - i % 2 * 0.006f, -0.085f + i * 0.019f), Vector3.one * (0.007f + i % 3 * 0.002f), mEye);

            // Barrel: ridged neck and a big safe orange tip
            Shape(MeshKit.Lathe("SquirtBarrel", V(0.02f, 0), V(0.02f, 0.012f), V(0.014f, 0.016f), V(0.014f, 0.05f), V(0, 0.05f)), "Barrel", gun, new Vector3(0f, 0.012f, 0.112f), mToy, FaceForward);
            for (int i = 0; i < 3; i++) Shape(MeshKit.Torus(0.0145f, 0.0035f), "BarrelRing", gun, new Vector3(0f, 0.012f, 0.134f + i * 0.009f), mToyDark, FaceForward);
            Shape(MeshKit.Lathe("SquirtTip", V(0.0145f, 0), V(0.021f, 0.004f), V(0.021f, 0.034f), V(0.014f, 0.042f), V(0.006f, 0.042f), V(0.005f, 0.03f), V(0, 0.03f)), "Tip", gun, new Vector3(0f, 0.012f, 0.16f), mOrange, FaceForward);
            Box("Sight", gun, new Vector3(0f, 0.037f, 0.182f), new Vector3(0.005f, 0.012f, 0.012f), mOrange, 0.0018f);

            // Pump handle under the barrel: more elbow grease than engineering
            Rod("PumpRail", gun, new Vector3(0f, -0.036f, 0.01f), new Vector3(0f, -0.036f, 0.15f), 0.0085f, mChrome);
            Shape(MeshKit.Lathe("PumpGrip", V(0.012f, -0.04f), V(0.021f, -0.036f), V(0.023f, -0.02f), V(0.021f, 0f), V(0.023f, 0.02f), V(0.021f, 0.036f), V(0.012f, 0.04f)), "Pump", gun, new Vector3(0f, -0.044f, 0.075f), mOrange, FaceForward);
            Box("PumpFoot", gun, new Vector3(0f, -0.078f, 0.073f), new Vector3(0.036f, 0.06f, 0.044f), mOrange, 0.014f);
            for (int i = 0; i < 3; i++) Box("PumpRib", gun, new Vector3(0f, -0.062f - i * 0.016f, 0.073f), new Vector3(0.0395f, 0.005f, 0.0475f), mToyDark, 0.002f);
            Shape(MeshKit.Lathe("PumpStop", V(0.013f, 0), V(0.013f, 0.008f), V(0, 0.01f)), "PumpStop", gun, new Vector3(0f, -0.036f, 0.148f), mToyDark, FaceForward);

            GunHandle(gun, mToyDark, mRedPaint, mToy, mBrass);

            // The tag it had on in the lost property box
            Shape(MeshKit.Tube("TagString", 0.0012f, new Vector3(-0.03f, 0.026f, -0.11f), new Vector3(-0.044f, 0.012f, -0.116f), new Vector3(-0.043f, -0.008f, -0.118f)), "TagString", gun, Vector3.zero, mPaper);
            Card("LostTag", gun, new Vector3(-0.0445f, -0.028f, -0.118f), V(0.068f, 0.041f), Picture("lost_tag", 0.15f), new Vector3(4f, 78f, -8f));
            Card("LostTagBack", gun, new Vector3(-0.0435f, -0.028f, -0.118f), V(0.068f, 0.041f), mPaper, new Vector3(-4f, 258f, 8f));
        }

        /// <summary>The Geyser: a red fire engine of a gun with a turbine in it.</summary>
        static void BuildGeyser(Transform gun)
        {
            // Turbine housing
            Shape(MeshKit.Lathe("GeyserDrum", V(0.018f, 0), V(0.05f, 0.004f), V(0.058f, 0.018f), V(0.058f, 0.24f), V(0.052f, 0.262f), V(0.04f, 0.268f), V(0, 0.268f)), "Drum", gun, new Vector3(0f, 0.004f, -0.13f), mRedPaint, FaceForward);
            foreach (float z in new[] { -0.105f, -0.02f, 0.105f }) Shape(MeshKit.Torus(0.058f, 0.0055f), "Band", gun, new Vector3(0f, 0.004f, z), mBrass, FaceForward);
            foreach (int k in Both)
            {
                // Air scoops with blades behind them
                Box("Scoop", gun, new Vector3(k * 0.055f, 0.016f, -0.062f), new Vector3(0.018f, 0.034f, 0.06f), mChar, 0.007f);
                for (int i = 0; i < 4; i++) Box("Blade", gun, new Vector3(k * 0.0635f, 0.016f, -0.082f + i * 0.0135f), new Vector3(0.005f, 0.028f, 0.005f), mChrome, 0.0015f, new Vector3(0f, 0f, 14f));
                for (int i = 0; i < 4; i++) Box("Hazard", gun, new Vector3(k * 0.0585f, 0.004f, 0.02f + i * 0.02f), new Vector3(0.005f, 0.052f, 0.009f), i % 2 == 0 ? mYellow : mChar, 0.0015f, new Vector3(24f, 0f, 0f));
                // Water tubes along the barrel
                Shape(MeshKit.Tube("GeyserPipe" + k, 0.0095f, new Vector3(k * 0.044f, -0.014f, 0.1f), new Vector3(k * 0.052f, -0.012f, 0.16f), new Vector3(k * 0.05f, -0.004f, 0.3f), new Vector3(k * 0.034f, 0.002f, 0.352f)), "Pipe", gun, Vector3.zero, mTeal);
                foreach (float z in new[] { 0.175f, 0.29f }) Shape(MeshKit.Torus(0.0105f, 0.004f), "PipeClip", gun, new Vector3(k * 0.0515f, -0.0085f, z), mBrass, FaceForward);
                foreach (float z in new[] { -0.115f, 0.09f }) Bolt(gun, new Vector3(k * 0.0545f, 0.028f, z), new Vector3(k, 0.42f, 0f), 0.0055f);
            }

            // Barrel with a perforated jacket, and a fire-brigade nozzle
            Shape(MeshKit.Lathe("GeyserBarrel", V(0.042f, 0), V(0.042f, 0.02f), V(0.032f, 0.03f), V(0.032f, 0.2f), V(0, 0.2f)), "Barrel", gun, new Vector3(0f, 0.004f, 0.136f), mChrome, FaceForward);
            for (int ring = 0; ring < 5; ring++)
            for (int i = 0; i < 8; i++)
            {
                float a = (i + ring % 2 * 0.5f) * 0.785f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                Badge("Hole", gun, new Vector3(0f, 0.004f, 0.182f + ring * 0.03f) + d * 0.0325f, 0.0065f, mPupil, d, Vector3.forward);
            }
            Shape(MeshKit.Lathe("GeyserNozzle", V(0.034f, 0), V(0.042f, 0.006f), V(0.042f, 0.03f), V(0.03f, 0.04f), V(0.034f, 0.076f), V(0.045f, 0.098f), V(0.047f, 0.106f), V(0.039f, 0.106f), V(0.024f, 0.07f), V(0, 0.066f)), "Nozzle", gun, new Vector3(0f, 0.004f, 0.33f), mBrass, FaceForward);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.6283f;
                Box("NozzleRib", gun, new Vector3(0.042f * Mathf.Cos(a), 0.004f + 0.042f * Mathf.Sin(a), 0.348f), new Vector3(0.008f, 0.008f, 0.022f), mBrass, 0.002f, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
            }

            // On top: carrying handle, valve wheel and a gauge that is always in the red
            Shape(MeshKit.Tube("GeyserHandle", 0.0095f, new Vector3(0f, 0.058f, -0.07f), new Vector3(0f, 0.098f, -0.05f), new Vector3(0f, 0.102f, 0.04f), new Vector3(0f, 0.058f, 0.07f)), "CarryHandle", gun, Vector3.zero, mChar);
            Shape(MeshKit.Capsule(0.0135f, 0.07f), "HandleGrip", gun, new Vector3(0f, 0.1035f, -0.004f), mRubber, FaceForward);
            Handwheel(gun, new Vector3(0f, 0.067f, 0.108f), 0.026f, Vector3.up, mYellow);
            var back = Quaternion.Euler(-62f, 0f, 0f);
            var gaugeAt = new Vector3(-0.026f, 0.066f, -0.112f);
            Shape(MeshKit.Lathe("GaugeCup", V(0, 0), V(0.022f, 0), V(0.026f, 0.012f), V(0.026f, 0.018f), V(0.023f, 0.018f)), "Gauge", gun, gaugeAt, mBrass, back.eulerAngles);
            Badge("GaugeFace", gun, gaugeAt + back * new Vector3(0f, 0.0165f, 0f), 0.0235f, Picture("gauge"), back * Vector3.up, back * Vector3.forward);
            Shape(MeshKit.SmoothLathe("GeyserLamp", V(0.012f, 0), V(0.012f, 0.01f), V(0.008f, 0.019f), V(0, 0.022f)), "Lamp", gun, new Vector3(0.026f, 0.064f, -0.105f), mAmber);

            Box("Belly", gun, new Vector3(0f, -0.05f, -0.03f), new Vector3(0.05f, 0.03f, 0.16f), mChar, 0.01f);
            Box("ForeGrip", gun, new Vector3(0f, -0.08f, 0.075f), new Vector3(0.042f, 0.08f, 0.05f), mChar, 0.016f);
            for (int i = 0; i < 3; i++) Box("ForeRib", gun, new Vector3(0f, -0.06f - i * 0.018f, 0.075f), new Vector3(0.0455f, 0.006f, 0.0535f), mRubber, 0.002f);
            GunHandle(gun, mChar, mYellow, mChrome, mBrass);
        }

        /// <summary>The Suds Cannon: a brass trumpet that blows foam, with a see-through tank of pink soap.</summary>
        static void BuildSudsCannon(Transform gun)
        {
            Shape(MeshKit.SmoothLathe("SudsHorn", V(0.03f, 0), V(0.046f, 0.012f), V(0.05f, 0.05f), V(0.048f, 0.2f), V(0.05f, 0.3f), V(0.062f, 0.38f), V(0.08f, 0.42f)), "Horn", gun, new Vector3(0f, 0.01f, -0.09f), mTeal, FaceForward);
            Shape(MeshKit.Lathe("SudsHornIn", V(0.079f, 0.42f), V(0.064f, 0.39f), V(0.046f, 0.34f), V(0.04f, 0.26f), V(0, 0.26f)), "HornInside", gun, new Vector3(0f, 0.01f, -0.09f), mChar, FaceForward);
            Shape(MeshKit.Torus(0.08f, 0.0075f), "Mouth", gun, new Vector3(0f, 0.01f, 0.33f), mBrass, FaceForward);
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.0495f, 0.0055f), "Band", gun, new Vector3(0f, 0.01f, -0.045f + i * 0.075f), i % 2 == 0 ? mBrass : mOrange, FaceForward);
            // The next bubble, already on its way
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f, r = 0.0115f * Mathf.Sqrt(i);
                Part(PrimitiveType.Sphere, "Foam", gun, new Vector3(r * Mathf.Cos(a), 0.01f + r * Mathf.Sin(a), 0.27f - 0.25f * r + i % 3 * 0.006f), Vector3.one * (0.034f + i % 4 * 0.005f), mEye);
            }

            // Soap tank on top, lying in a cradle
            Shape(MeshKit.Capsule(0.042f, 0.19f), "SoapTank", gun, new Vector3(0f, 0.107f, 0.0f), mSoapPink, FaceForward);
            foreach (int k in Both)
            {
                Shape(MeshKit.Lathe("GeyserTankCap", V(0.044f, 0), V(0.044f, 0.024f), V(0.03f, 0.036f), V(0.012f, 0.038f), V(0, 0.038f)), "TankCap", gun, new Vector3(0f, 0.107f, k * 0.064f), mBrass, new Vector3(k * 90f, 0f, 0f));
                Box("Cradle", gun, new Vector3(0f, 0.066f, k * 0.045f), new Vector3(0.05f, 0.026f, 0.018f), mChar, 0.006f);
            }
            for (int i = 0; i < 9; i++) Part(PrimitiveType.Sphere, "Fizz", gun, new Vector3(0.028f * Mathf.Sin(i * 2.4f), 0.1385f - 0.006f * (i % 3), -0.05f + i * 0.0125f), Vector3.one * (0.009f + i % 3 * 0.004f), mEye);
            Shape(MeshKit.Tube("SoapFeed", 0.008f, new Vector3(0f, 0.107f, 0.102f), new Vector3(0f, 0.106f, 0.135f), new Vector3(0f, 0.085f, 0.155f), new Vector3(0f, 0.055f, 0.15f)), "Feed", gun, Vector3.zero, mBrass);
            // Bellows at the back, for the puff
            for (int i = 0; i < 4; i++) Shape(MeshKit.Torus(0.036f - i * 0.003f, 0.0085f), "Bellows", gun, new Vector3(0f, 0.01f, -0.098f - i * 0.0115f), mPlunger, FaceForward);

            foreach (int k in Both)
            {
                Dial(gun, new Vector3(k * 0.05f, 0.012f, 0.067f), 0.02f, new Vector3(k, 0f, 0f));
                Shape(MeshKit.Tube("SudsPipe" + k, 0.0055f, new Vector3(k * 0.034f, 0.052f, -0.06f), new Vector3(k * 0.054f, 0.036f, -0.02f), new Vector3(k * 0.056f, 0.034f, 0.12f), new Vector3(k * 0.044f, 0.04f, 0.17f)), "Pipe", gun, Vector3.zero, mBrass);
            }
            Box("Belly", gun, new Vector3(0f, -0.046f, -0.02f), new Vector3(0.04f, 0.03f, 0.19f), mChar, 0.01f);
            Box("ForeGrip", gun, new Vector3(0f, -0.08f, 0.075f), new Vector3(0.042f, 0.08f, 0.05f), mOrange, 0.016f);
            for (int i = 0; i < 3; i++) Box("ForeRib", gun, new Vector3(0f, -0.06f - i * 0.018f, 0.075f), new Vector3(0.0455f, 0.006f, 0.0535f), mChar, 0.002f);
            GunHandle(gun, mChar, mRedPaint, mBrass, mBrass);
            Duck(gun, new Vector3(0f, 0.143f, 0.052f), 0.045f, 180f); // it doubles as a sight
        }

        /// <summary>A gun on a closet rack, side on, hanging from two hooks.</summary>
        static void OnHooks(Transform p, System.Action<Transform> build, float size, float drop)
        {
            var g = Pivot("Gun", p, new Vector3(-0.1f * size, 0f, 0f));
            g.localRotation = Quaternion.Euler(0f, 90f, 0f);
            g.localScale = Vector3.one * size;
            build(g);
            foreach (int k in Both) Rod("Hook", p, new Vector3(k * 0.13f, -drop, 0.14f), new Vector3(k * 0.13f, -drop, -0.1f), 0.012f, mBrass);
        }
    }
}
