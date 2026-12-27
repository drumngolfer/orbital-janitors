using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Builds the prototype from code: textures, materials, the networked player prefab and the
    /// "Station" scene. Re-run any time from the menu: Orbital Janitors > Rebuild Prototype Scene.
    /// Batch mode: -executeMethod OrbitalJanitors.EditorTools.PrototypeSetup.Build
    /// </summary>
    public static partial class PrototypeSetup
    {
        const string TexDir = "Assets/Textures";
        const string MatDir = "Assets/Materials";
        const string PrefabDir = "Assets/Prefabs";
        const string SceneDir = "Assets/Scenes";
        const string ScenePath = SceneDir + "/Station.unity";
        const string PlayerPrefabPath = PrefabDir + "/Janitor.prefab";
        const string CrewPrefabPath = PrefabDir + "/CrewState.prefab";

        /// <summary>
        /// Player settings, Active Input Handling: Both. Controllers come in through the Input System package, keyboard
        /// and mouse through the classic one. The editor itself only starts listening after it has been restarted.
        /// </summary>
        static void ListenForControllers()
        {
            var settings = new SerializedObject(Resources.FindObjectsOfTypeAll<PlayerSettings>()[0]);
            var handler = settings.FindProperty("activeInputHandler");
            if (handler == null || handler.intValue == 2) return;
            handler.intValue = 2;
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Orbital Janitors/Rebuild Prototype Scene")]
        public static void Build()
        {
            foreach (var dir in new[] { TexDir, MatDir, PrefabDir, SceneDir })
                Directory.CreateDirectory(dir);

            PlayerSettings.colorSpace = ColorSpace.Linear; // physically sensible lighting
            ListenForControllers();
            if (Shader.Find("OrbitalJanitors/Dirtable") == null)
            {
                Debug.LogError("[Setup] Shader OrbitalJanitors/Dirtable not found. Did it compile?");
                return;
            }
            var dot = SaveTexture(TexDir + "/SoftDot.png", MakeSoftDot(64), repeat: false);
            var sprayMat = MakeMaterial("Spray", Shader.Find("Sprites/Default"));
            sprayMat.mainTexture = dot;
            mDot = sprayMat;
            MeshKit.Begin();
            LoadTheme(); // StationArt.cs

            // ---- Player prefab ----
            var playerPrefab = BuildPlayerPrefab(sprayMat);
            var crewPrefab = BuildCrewPrefab();

            // ---- Scene ----
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            usedIds.Clear();

            // Menu camera (shown until you join)
            var menuCamGo = new GameObject("MenuCamera");
            menuCamGo.tag = "MainCamera";
            var menuCam = menuCamGo.AddComponent<Camera>();
            menuCam.farClipPlane = 1500f;
            menuCamGo.AddComponent<AudioListener>();
            menuCamGo.AddComponent<MenuCamera>();
            AddPost(menuCam);

            // Networking
            var netGo = new GameObject("NetworkManager");
            var nm = netGo.AddComponent<NetworkManager>();
            var transport = netGo.AddComponent<UnityTransport>();
            nm.NetworkConfig.NetworkTransport = transport;
            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            nm.NetworkConfig.EnableSceneManagement = false; // everyone starts in this one scene
            var ui = netGo.AddComponent<GameUI>();
            ui.crewStatePrefab = crewPrefab;
            ui.intro = netGo.AddComponent<IntroDirector>();
            var juice = netGo.AddComponent<JuiceDirector>();
            juice.particleMaterial = sprayMat;
            juice.bubbleMaterial = FxMaterial("Bubble", MakeBubble(64));
            juice.foamMaterial = mEye;
            juice.ringMaterial = FxMaterial("Ring", MakeRing(128));

            // ---- The stations ----
            Sun();
            var planet = Outside();
            var one = BuildStationOne();
            one.planet = planet;
            var stationOne = st;
            BuildStationTwo().planet = planet;
            BuildStationThree().planet = planet;

            // The rookie on the title screen, who also stars in the intro
            var rookie = BuildRookie();
            rookie.transform.SetPositionAndRotation(stationOne.rookieSpot.position, stationOne.rookieSpot.rotation);
            menuCamGo.GetComponent<MenuCamera>().rookie = rookie;
            menuCamGo.transform.position = stationOne.menuView.from;
            menuCamGo.transform.LookAt(stationOne.menuView.at);
            menuCam.fieldOfView = stationOne.menuView.fov;
            ui.intro.stage = menuCam;
            ui.intro.rookie = rookie;
            ui.intro.humCrate = GameObject.Find("Crate_C").transform;
            ui.intro.flight = BuildFlight(planet); // FlightArt.cs

            MeshKit.Keep(scene.GetRootGameObjects());
            EditorSceneManager.SaveScene(scene, ScenePath);
            WorkOutWhatHidesWhat(); // StationSpeed.cs; needs the saved scene
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = Company;
            PlayerSettings.productName = "Orbital Janitors";
            SetIcon();
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.runInBackground = true; // needed to run two copies side by side
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.enableFrameTimingStats = true; // for the bench test

            AssetDatabase.SaveAssets();
            Debug.Log($"[Setup] Prototype built: {usedIds.Count} cleanable surfaces, scene {ScenePath}");
        }

        /// <summary>
        /// Windows keeps the saves and settings under this name, so changing it leaves everybody's behind, unless
        /// MovingDay.cs also learns to fetch them from the old one.
        /// </summary>
        public const string Company = "Lost Mop Games";

        /// <summary>The planet from the logo, drawn by Tools/make_icon.py. Each size has its own picture.</summary>
        static void SetIcon()
        {
            var target = UnityEditor.Build.NamedBuildTarget.Standalone;
            var sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                string path = $"{TexDir}/Icon/icon_{sizes[i]}.png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) { Debug.LogError($"[Setup] Missing {path}. Run: python Tools/make_icon.py"); return; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed || imp.mipmapEnabled || !imp.alphaIsTransparency)
                {
                    imp.alphaIsTransparency = true;
                    imp.mipmapEnabled = false;
                    imp.npotScale = TextureImporterNPOTScale.None;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
                icons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
            Debug.Log($"[Setup] Icon set in {sizes.Length} sizes: {string.Join(", ", sizes)}");
        }

        /// <summary>Shown on the title screen. Friends can only play together with the same one, so raise it for every release.</summary>
        public const string Version = "0.3.1";

        [MenuItem("Orbital Janitors/Build Windows Game")]
        public static void BuildWindows()
        {
            // DirectX 11 first: with a scene like ours it runs faster than 12, hitches less and takes less memory.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11, UnityEngine.Rendering.GraphicsDeviceType.Direct3D12 });
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/OrbitalJanitors.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Build] {report.summary.result}: {report.summary.outputPath} ({report.summary.totalErrors} errors)");
            if (Application.isBatchMode && report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        // ---------------- Player ----------------

        static GameObject BuildPlayerPrefab(Material spray)
        {
            var root = new GameObject("Janitor");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;
            root.AddComponent<NetworkObject>();
            var player = root.AddComponent<JanitorPlayer>();

            var look = BuildJanitorBody(root.transform); // JanitorArt.cs

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 1.6f, 0f);

            var camGo = new GameObject("PlayerCamera");
            camGo.transform.SetParent(pivot, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            cam.fieldOfView = 75f;
            cam.enabled = false;
            AddPost(cam);
            var listener = camGo.AddComponent<AudioListener>();
            listener.enabled = false;

            var gun = new GameObject("Sprayer").transform;
            gun.SetParent(pivot, false);
            gun.localPosition = new Vector3(0.28f, -0.25f, 0.45f);
            var own = new System.Collections.Generic.List<Renderer>();
            BuildGuns(look.rig, gun, look.tint, own); // JanitorGuns.cs
            BuildCostumes(look.rig); // JanitorCostumes.cs
            MergeJanitor(look, gun, own);
            player.rig = look.rig;

            // Torch on the shoulder: on by itself until the station has power
            var torch = Lamp("Torch", pivot, LightType.Spot, new Vector3(-0.22f, 0.02f, 0.12f), C(255, 238, 206), 2.1f, 17f);
            torch.transform.localRotation = Quaternion.Euler(3f, 2f, 0f);
            torch.spotAngle = 74f;
            torch.enabled = false;
            player.torch = torch;

            var tip = new GameObject("Nozzle");
            tip.transform.SetParent(gun, false);
            tip.transform.localPosition = new Vector3(0f, 0f, 0.36f);
            var fx = BuildSprayFx(tip, spray);
            var twin = Pivot("TwinNozzle", tip.transform, Vector3.zero); // from the closet on the third station
            TwinNozzle(twin);
            Merge(twin);
            twin.gameObject.SetActive(false);
            player.nozzle = twin.gameObject;

            var jetNozzle = new GameObject("JetNozzle");
            jetNozzle.transform.SetParent(root.transform, false);
            jetNozzle.transform.localPosition = new Vector3(0f, 0.74f, -0.34f);
            jetNozzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // fire downwards
            var jetFx = BuildJetFlame(jetNozzle, spray);

            player.cameraPivot = pivot;
            player.playerCamera = cam;
            player.audioListener = listener;
            player.sprayFx = fx;
            player.sprayerModel = gun;
            player.jetpackNozzle = jetNozzle.transform;
            player.jetFx = jetFx;
            player.hideForOwner = look.all.ToArray();

            MeshKit.Keep(root);
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);

            // Re-save once it exists as an asset so NetworkObject gets its stable prefab hash.
            AssetDatabase.ImportAsset(PlayerPrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            EditorUtility.SetDirty(prefab);
            PrefabUtility.SavePrefabAsset(prefab);
            return prefab;
        }

        static GameObject BuildCrewPrefab()
        {
            var root = new GameObject("CrewState");
            root.AddComponent<NetworkObject>();
            root.AddComponent<CrewState>();
            PrefabUtility.SaveAsPrefabAsset(root, CrewPrefabPath);
            Object.DestroyImmediate(root);

            AssetDatabase.ImportAsset(CrewPrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CrewPrefabPath);
            EditorUtility.SetDirty(prefab);
            PrefabUtility.SavePrefabAsset(prefab);
            return prefab;
        }

        /// <summary>
        /// The spray in four layers: a bright core of stretched water, a cone of streaks round it, soft
        /// mist, and stray drops that fall away. JanitorPlayer switches them all together.
        /// </summary>
        static ParticleSystem[] BuildSprayFx(GameObject tip, Material mat)
        {
            ParticleSystem Layer(string name, float rate, float life, float speed0, float speed1, float size0, float size1, Color c, float angle, float gravity, float stretch, float grow)
            {
                var go = new GameObject(name);
                go.transform.SetParent(tip.transform, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.duration = 1f;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.8f, life);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed0, speed1);
                main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
                main.startColor = c;
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 700;
                var emission = ps.emission;
                emission.rateOverTime = rate;
                emission.enabled = false; // JanitorPlayer switches it on while spraying
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = angle;
                shape.radius = 0.008f;
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, grow));
                var fade = ps.colorOverLifetime;
                fade.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
                fade.color = g;
                var collision = ps.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.mode = ParticleSystemCollisionMode.Collision3D;
                collision.collidesWith = JanitorPlayer.SprayMask;
                collision.dampen = 0.7f;
                collision.bounce = 0.15f;
                collision.lifetimeLoss = stretch > 0f ? 0.9f : 0.5f;
                collision.quality = ParticleSystemCollisionQuality.Low;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = mat;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (stretch > 0f)
                {
                    renderer.renderMode = ParticleSystemRenderMode.Stretch;
                    renderer.velocityScale = stretch;
                    renderer.lengthScale = 1f;
                }
                return ps;
            }
            return new[]
            {
                Layer("Jet", 150f, 0.42f, 17f, 18f, 0.035f, 0.05f, new Color(0.88f, 0.97f, 1f, 0.75f), 0.7f, 0.05f, 0.045f, 2.2f),
                Layer("Streaks", 190f, 0.4f, 13f, 17f, 0.012f, 0.026f, new Color(0.8f, 0.94f, 1f, 0.8f), 5.5f, 0.2f, 0.03f, 1f),
                Layer("Mist", 70f, 0.5f, 8f, 12f, 0.05f, 0.09f, new Color(0.82f, 0.94f, 1f, 0.13f), 4f, 0f, 0f, 6f),
                Layer("Drops", 34f, 0.9f, 7f, 12f, 0.014f, 0.03f, new Color(0.85f, 0.96f, 1f, 0.9f), 9f, 0.7f, 0f, 0.8f),
            };
        }

        static ParticleSystem BuildJetFlame(GameObject go, Material mat)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;

            var emission = ps.emission;
            emission.rateOverTime = 90f;
            emission.enabled = false; // JanitorPlayer switches it on while thrusting

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.06f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.4f), new GradientColorKey(new Color(0.4f, 0.4f, 0.45f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = g;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        // ---------------- Pieces ----------------

        static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // ---------------- Assets ----------------

        static Material MakeMaterial(string name, Shader shader)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else
            {
                m.shader = shader;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D SaveTexture(string path, Texture2D tex, bool repeat)
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.alphaIsTransparency = !repeat;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material FxMaterial(string name, Texture2D tex)
        {
            var m = MakeMaterial(name, Shader.Find("Sprites/Default"));
            m.mainTexture = SaveTexture($"{TexDir}/{name}.png", tex, repeat: false);
            return m;
        }

        /// <summary>Soap bubble: thin bright rim, rainbow tint, a window-shaped glint.</summary>
        static Texture2D MakeBubble(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - c) / c, v = (y - c) / c, d = Mathf.Sqrt(u * u + v * v);
                float rim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.12f), glint = Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.35f) * (u + 0.35f) + (v - 0.4f) * (v - 0.4f)) / 0.2f);
                float inside = d < 0.9f ? 0.16f + 0.2f * d * d : 0f;
                var tint = Color.Lerp(Color.white, Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(v, u) / 6.283f + 0.5f, 1f), 0.35f, 1f), 0.7f * (1f - glint));
                tint.a = Mathf.Clamp01(Mathf.Max(inside, rim * 0.85f) + glint);
                t.SetPixel(x, y, tint);
            }
            t.Apply();
            return t;
        }

        static Texture2D MakeRing(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.14f) + 0.4f * Mathf.Clamp01(1f - Mathf.Abs(d - 0.5f) / 0.1f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
            }
            t.Apply();
            return t;
        }

        static Texture2D MakeSoftDot(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            t.Apply();
            return t;
        }
    }
}
