using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// The look: materials, basic building blocks, sunlight and the view outside. Stations are put
    /// together in StationOne.cs and StationTwo.cs from StationKit.cs (rooms) and StationProps.cs.
    /// Painted artwork comes from Tools/make_textures.py. The janitor model is in JanitorArt.cs.
    /// </summary>
    public static partial class PrototypeSetup
    {
        const string Theme = TexDir + "/Theme/";

        // Palette (matches Tools/make_textures.py)
        static readonly Color Cream = C(232, 221, 194), Orange = C(222, 92, 30), Yellow = C(240, 176, 44),
            Teal = C(22, 116, 118), Charcoal = C(44, 47, 56), Steel = C(122, 130, 140);

        static Material mCream, mShell, mOrange, mYellow, mTeal, mChar, mSteel, mBrass, mRubber, mGlass, mSuit, mVisor, mBottle,
            mLampWarm, mLampCool, mAmber, mRed, mWarmRoom,
            mLeather, mPaper, mPlunger, mWood, mGlove, mHose, mBubble, mEye, mPupil, mRedPaint, mDuck, mLeaf, mNoodle, mHelmet, mLampDead, mWindow, mDot, mCloth, mCloth2, mLipstick, mCurler, mGravel, mWater;
        static Material[] mSkin, mNose, mHair;

        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------- Materials ----------------

        static Texture2D Tex(string name, bool normal = false, bool repeat = false, bool mips = true)
        {
            string path = Theme + name + ".png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(path);
                imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null)
                {
                    Debug.LogError($"[Setup] Missing {path}. Run: python Tools/make_textures.py");
                    return null;
                }
            }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (imp.textureType != type || imp.wrapMode != wrap || imp.maxTextureSize != 4096 || imp.mipmapEnabled != mips || imp.anisoLevel != 8)
            {
                imp.textureType = type;
                imp.wrapMode = wrap;
                imp.maxTextureSize = 4096;
                imp.mipmapEnabled = mips;
                imp.anisoLevel = 8;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Solid colour, optionally over a tiling texture: "metal" panels, "wear" or "fabric".</summary>
        static Material Paint(string name, Color c, float metal, float smooth, string tex = null)
        {
            var m = MakeMaterial(name, Shader.Find("OrbitalJanitors/Prop"));
            m.color = c;
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Glossiness", smooth);
            m.SetTexture("_MainTex", tex != null ? Tex(tex, repeat: true) : null);
            m.SetTexture("_BumpMap", tex != null ? Tex(tex + "_n", normal: true, repeat: true) : null);
            m.mainTextureScale = Vector2.one * (tex == null ? 1f : tex == "metal" ? 0.5f : 1.6f); // meshes carry UVs in metres
            m.SetFloat("_GlossFromAlpha", tex != null && tex != "fabric" ? 1f : 0f); // those store shininess in alpha, so scratches look dull
            m.SetColor("_EmissionColor", Color.black);
            m.SetTexture("_EmissionMap", null);
            m.SetFloat("_HasVolume", 0f);
            return m;
        }

        static Material Glow(string name, Color c, float power, Texture tex = null)
        {
            var m = Paint(name, tex != null ? Color.black : c, 0f, 0.6f);
            m.SetColor("_EmissionColor", c * power);
            m.SetTexture("_EmissionMap", tex);
            return m;
        }

        /// <summary>Something printed. `bumpy` if it also has a normal map and shine (crate sides).</summary>
        static Material Picture(string name, float smooth = 0.35f, bool bumpy = false)
        {
            var m = Paint("Pic_" + name, Color.white, 0f, smooth);
            m.SetTexture("_MainTex", Tex(name));
            if (!bumpy) return m;
            m.SetTexture("_BumpMap", Tex(name + "_n", normal: true));
            m.SetFloat("_GlossFromAlpha", 1f);
            return m;
        }

        static Material Dirty(string tex, Color grimeA, Color grimeB, float streak, float smooth, float metal,
            float cover = 0.94f, float grimeGloss = 0.12f, float bump = 1f, bool repeat = false, bool flat = false)
        {
            var m = MakeMaterial("Dirt_" + tex, Shader.Find("OrbitalJanitors/Dirtable"));
            m.SetTexture("_MainTex", Tex(tex, repeat: repeat));
            m.SetTexture("_BumpMap", flat ? null : Tex(tex + "_n", normal: true, repeat: repeat));
            m.SetColor("_Color", Color.white);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            m.SetColor("_DirtColor", grimeA);
            m.SetColor("_DirtColor2", grimeB);
            m.SetFloat("_Streak", streak);
            m.SetFloat("_DirtCover", cover);
            m.SetFloat("_DirtGloss", grimeGloss);
            m.SetFloat("_DirtBump", bump);
            return m;
        }

        static void LoadTheme()
        {
            mCream = Paint("Cream", Cream, 0.05f, 0.45f, "metal");
            mShell = Paint("Shell", Cream, 0.05f, 0.6f, "wear"); // cream without panel lines, for small things
            mHelmet = Paint("Helmet", C(238, 230, 208), 0f, 0.8f);
            mOrange = Paint("Orange", Orange, 0.05f, 0.55f, "wear");
            mYellow = Paint("Yellow", Yellow, 0.05f, 0.55f, "wear");
            mTeal = Paint("Teal", Teal, 0.05f, 0.6f, "wear");
            mChar = Paint("Charcoal", Charcoal, 0.3f, 0.45f, "wear");
            mSteel = Paint("Steel", Steel, 0.75f, 0.6f, "wear");
            mBrass = Paint("Brass", C(214, 160, 70), 0.9f, 0.7f);
            mRubber = Paint("Rubber", C(26, 27, 31), 0f, 0.25f);
            mSuit = Paint("JanitorSuit", Color.white, 0f, 0.3f, "fabric");
            mLeather = Paint("Leather", C(92, 56, 34), 0f, 0.4f, "wear");
            mPaper = Paint("Paper", C(240, 234, 220), 0f, 0.15f);
            mPlunger = Paint("Plunger", C(170, 52, 34), 0f, 0.5f);
            mWood = Paint("Wood", C(178, 126, 74), 0f, 0.3f, "wear");
            mGlove = Paint("RubberGlove", C(255, 200, 36), 0f, 0.62f);
            mHose = Paint("Hose", C(58, 62, 70), 0f, 0.5f);
            mEye = Paint("EyeWhite", C(250, 248, 242), 0f, 0.85f);
            mPupil = Paint("Pupil", C(24, 18, 16), 0f, 0.85f);
            mRedPaint = Paint("RedPaint", C(196, 40, 30), 0.05f, 0.6f, "wear");
            mDuck = Paint("Duck", C(255, 206, 40), 0f, 0.75f);
            mLeaf = Paint("Leaf", C(74, 140, 60), 0f, 0.45f);
            mNoodle = Paint("Noodle", C(244, 208, 120), 0f, 0.6f);
            Color[] skin = { C(226, 170, 134), C(150, 96, 64), C(238, 194, 160), C(104, 66, 46), C(200, 204, 206), C(126, 186, 84), C(236, 200, 178), C(244, 128, 36),
                C(92, 170, 82), C(150, 154, 168), C(232, 184, 110), C(150, 70, 200) };
            Color[] hair = { C(120, 74, 44), C(38, 26, 24), C(196, 92, 38), C(150, 144, 140), C(60, 62, 70), C(64, 122, 66), C(196, 186, 214), C(255, 196, 70),
                C(50, 112, 58), C(76, 80, 98), C(150, 88, 42), C(96, 30, 130) };
            mSkin = new Material[skin.Length];
            mNose = new Material[skin.Length];
            mHair = new Material[skin.Length];
            for (int i = 0; i < skin.Length; i++)
            {
                mSkin[i] = Paint("Skin" + (i + 1), skin[i], 0f, 0.35f);
                mNose[i] = Paint("Blush" + (i + 1), Color.Lerp(skin[i], C(214, 84, 66), 0.3f), 0f, 0.35f);
                mHair[i] = Paint("Hair" + (i + 1), hair[i], 0f, 0.3f);
            }

            mLipstick = Paint("Lipstick", C(206, 44, 74), 0f, 0.7f);
            mCurler = Paint("Curler", C(240, 128, 160), 0f, 0.55f);
            mGravel = Paint("Gravel", C(196, 160, 116), 0f, 0.2f, "wear");

            // Helmet bubble: nearly clear, but still catches lamps and reflections
            mBubble = MakeMaterial("HelmetBubble", Shader.Find("Standard"));
            mBubble.color = new Color(0.7f, 0.92f, 0.95f, 0.07f);
            mBubble.SetFloat("_Glossiness", 0.96f);
            mBubble.SetFloat("_Mode", 3f);
            mBubble.SetOverrideTag("RenderType", "Transparent");
            mBubble.SetFloat("_SrcBlend", (float)BlendMode.One);
            mBubble.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mBubble.SetFloat("_ZWrite", 0f);
            mBubble.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mBubble.renderQueue = 3000;
            mWater = MakeMaterial("HelmetWater", Shader.Find("Standard"));
            mWater.CopyPropertiesFromMaterial(mBubble);
            mWater.color = new Color(0.16f, 0.62f, 0.8f, 0.26f);
            mWater.renderQueue = 2990;
            mVisor = Paint("Visor", C(10, 20, 30), 0.4f, 0.96f);
            mBottle = Glow("Bottle", C(40, 190, 200), 0.35f);
            mLampWarm = Glow("LampWarm", C(255, 234, 200), 2.4f);
            mLampCool = Glow("LampCool", C(110, 240, 235), 1.8f);
            mLampDead = Paint("LampDead", C(150, 142, 126), 0f, 0.5f);
            mWindow = MakeMaterial("WindowPane", Shader.Find("OrbitalJanitors/DirtyGlass"));
            mCloth = Paint("BedCloth", C(204, 96, 48), 0f, 0.2f, "fabric");
            mCloth2 = Paint("SeatCloth", C(178, 44, 36), 0f, 0.55f, "fabric");
            mAmber = Glow("LampAmber", C(255, 140, 20), 3f);
            mRed = Glow("LampRed", C(255, 50, 24), 2.5f);
            mWarmRoom = Glow("ControlRoom", C(255, 196, 120), 0.9f);
            mGlass = MakeMaterial("Glass", Shader.Find("OrbitalJanitors/UnlitBlend"));
            mGlass.color = new Color(0.35f, 0.75f, 0.8f, 0.05f);
            mGlass.SetFloat("_Dst", 10f);
            LoadGunPaint();     // JanitorGuns.cs
            LoadFacePaint();    // JanitorFaces.cs
            LoadCostumePaint(); // JanitorCostumes.cs
            LoadLitterPaint(); // StationLitter.cs
            LoadHotelPaint();  // StationHotel.cs
            LoadMallPaint();   // StationMall.cs
            AssetDatabase.SaveAssets();
        }

        static void AddPost(Camera cam)
        {
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.gameObject.AddComponent<StationPost>().shader = Shader.Find("Hidden/OrbitalJanitors/StationPost");
        }

        // ---------------- Building blocks ----------------

        static GameObject Shape(Mesh mesh, string name, Transform parent, Vector3 pos, Material mat, Vector3 euler = default, bool solid = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (solid)
            {
                go.layer = JanitorPlayer.BodyOnlyLayer;
                var c = go.AddComponent<BoxCollider>();
                c.center = mesh.bounds.center;
                c.size = mesh.bounds.size;
            }
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, float r = 0.03f, Vector3 euler = default, bool solid = false) =>
            Shape(MeshKit.RoundedBox(size, r, r > 0.06f ? 5 : 2), name, parent, pos, mat, euler, solid);

        static GameObject Rod(string name, Transform parent, Vector3 a, Vector3 b, float r, Material mat)
        {
            float len = Mathf.Round(Vector3.Distance(a, b) * 1000f) / 1000f;
            var mesh = MeshKit.Lathe($"Rod_{r:0.###}_{len:0.###}", V(0, -len / 2), V(r, -len / 2), V(r, len / 2), V(0, len / 2));
            var go = Shape(mesh, name, parent, (a + b) / 2f, mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            return go;
        }

        static GameObject Card(string name, Transform parent, Vector3 pos, Vector2 size, Material mat, Vector3 euler)
        {
            var go = Part(PrimitiveType.Quad, name, parent, pos, new Vector3(size.x, size.y, 1f), mat);
            go.transform.localRotation = Quaternion.Euler(euler);
            return go;
        }

        /// <summary>Invisible box that keeps feet out. Spray goes through it.</summary>
        static GameObject Solid(string name, Transform parent, Vector3 pos, Vector3 size)
        {
            var go = new GameObject(name) { layer = JanitorPlayer.BodyOnlyLayer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static Light Lamp(string name, Transform parent, LightType type, Vector3 pos, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.renderMode = LightRenderMode.ForcePixel;
            return l;
        }

        // ---------------- Light, air and the view ----------------

        /// <summary>Sunlight, shared by every station.</summary>
        static void Sun()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = C(98, 112, 132);
            RenderSettings.ambientEquatorColor = C(118, 108, 98);
            RenderSettings.ambientGroundColor = C(66, 58, 54);
            var sun = Lamp("Sun", null, LightType.Directional, Vector3.up * 20f, C(255, 238, 214), 1.15f, 10f);
            sun.transform.localRotation = Quaternion.Euler(54f, -35f, 0f); // in through the skylight
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.92f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.3f;
            RenderSettings.sun = sun;
        }

        /// <summary>Dust drifting in the light.</summary>
        static void Motes(Vector3 centre, Vector3 size)
        {
            var go = new GameObject("DustMotes");
            go.transform.SetParent(stRoot, false);
            go.transform.localPosition = centre;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.prewarm = true;
            main.startLifetime = 14f;
            main.startSpeed = 0.03f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.034f);
            main.startColor = new Color(1f, 0.93f, 0.8f, 0.5f);
            main.maxParticles = 320;
            var em = ps.emission;
            em.rateOverTime = 20f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.1f;
            noise.frequency = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mDot;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Transform Outside()
        {
            var sky = MakeMaterial("SpaceSky", Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", Tex("space_sky", mips: false));
            sky.SetFloat("_Mapping", 1f);
            sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            sky.SetFloat("_ImageType", 0f);
            sky.SetFloat("_Exposure", 1.5f);
            sky.SetFloat("_Rotation", 200f);
            RenderSettings.skybox = sky;

            var pm = MakeMaterial("Planet", Shader.Find("OrbitalJanitors/Planet"));
            pm.mainTexture = Tex("planet", repeat: true);
            pm.SetVector("_SunDir", new Vector4(0.75f, 0.5f, -0.55f, 0f));

            var root = new GameObject("Planet").transform;
            root.position = new Vector3(-165f, 262f, 650f);
            root.rotation = Quaternion.Euler(16f, 0f, 21f);
            var ball = Part(PrimitiveType.Sphere, "Globe", root, Vector3.zero, Vector3.one * 270f, pm);
            ball.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var rm = MakeMaterial("PlanetRing", Shader.Find("OrbitalJanitors/UnlitBlend"));
            rm.mainTexture = Tex("planet_ring");
            rm.color = new Color(1.1f, 1.05f, 0.95f, 0.85f);
            rm.SetFloat("_Dst", 10f);
            var ring = Shape(MeshKit.FlatRing(178f, 290f), "Ring", root, Vector3.zero, rm);
            ring.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return ball.transform;
        }
    }
}
