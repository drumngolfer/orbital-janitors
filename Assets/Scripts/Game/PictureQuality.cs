using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// What the quality setting means. Everything is drawn once and then lit by all the lamps together (deferred), with
    /// FXAA for the edges. Drawing it again for every lamp (forward) is what made the game slow; only the trailer still
    /// does that, for its MSAA. Shadows are never switched off: without them the sun would shine through the walls.
    /// </summary>
    public static class PictureQuality
    {
        public static readonly string[] Names = { "Low", "Medium", "High" };
        public const int Low = 0, Medium = 1, High = 2, Film = 3;

        struct Recipe
        {
            public float scale;         // how much of the screen's sharpness is really drawn
            public bool forward;
            public int msaa, cascades, anisotropic, glow;
            public ShadowQuality shadows;
            public ShadowResolution shadowMap;
            public float reflections;   // seconds between looks at the room you're in, while it is changing
            public bool plainGrime;     // leaves out the lumps in the dirt
        }

        static readonly Recipe[] recipes =
        {
            new Recipe { scale = 0.65f, cascades = 1, anisotropic = 2, glow = 4, shadows = ShadowQuality.HardOnly, shadowMap = ShadowResolution.High, reflections = 25f, plainGrime = true },
            new Recipe { scale = 0.85f, cascades = 2, anisotropic = 4, glow = 5, shadows = ShadowQuality.All, shadowMap = ShadowResolution.High, reflections = 12f },
            new Recipe { scale = 1f, cascades = 4, anisotropic = 16, glow = 6, shadows = ShadowQuality.All, shadowMap = ShadowResolution.VeryHigh, reflections = 5f },
            new Recipe { scale = 1f, forward = true, msaa = 4, cascades = 4, anisotropic = 16, glow = 6, shadows = ShadowQuality.All, shadowMap = ShadowResolution.VeryHigh, reflections = 5f },
        };

        /// <summary>For filming and tests: this level, whatever the settings say.</summary>
        public static int? Override;

        /// <summary>Goes up with every change, so cameras know to look again.</summary>
        public static int Version { get; private set; } = 1;

        public static int Level => Mathf.Clamp(Override ?? GameSettings.Quality, 0, recipes.Length - 1);
        static Recipe Now => recipes[Level];

        public static int GlowSteps => Now.glow;
        public static float ReflectionPause => Now.reflections;
        /// <summary>Edges are smoothed afterwards, because the picture was drawn without MSAA.</summary>
        public static bool SmoothAfterwards => !Now.forward;
        public static float Scale => DevScale > 0f ? DevScale : Now.scale;
        public static float DevScale;

        /// <summary>What suits this PC, until the player picks something.</summary>
        public static int Suggested
        {
            get
            {
                string card = SystemInfo.graphicsDeviceName;
                bool builtIn = SystemInfo.graphicsDeviceVendorID == 0x8086 && !card.Contains("Arc") // Intel, part of the processor
                    || card.EndsWith("Radeon(TM) Graphics") || card.EndsWith("Radeon Graphics");    // AMD, the same
                int memory = SystemInfo.graphicsMemorySize;
                return builtIn || memory < 3000 ? Low : memory < 5500 ? Medium : High;
            }
        }

        public static void Apply()
        {
            var r = Now;
            QualitySettings.pixelLightCount = 6;
            QualitySettings.antiAliasing = r.msaa;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.shadows = r.shadows;
            QualitySettings.shadowCascades = r.cascades;
            QualitySettings.shadowResolution = r.shadowMap;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            Texture.SetGlobalAnisotropicFilteringLimits(r.anisotropic, r.anisotropic);
            Shader.SetGlobalFloat("_PlainGrime", r.plainGrime ? 1f : 0f);
            Version++;
        }

        /// <summary>Sets up a camera that shows the game (see StationPost).</summary>
        public static void Dress(Camera cam)
        {
            var r = Now;
            cam.renderingPath = r.forward ? RenderingPath.Forward : RenderingPath.DeferredShading;
            cam.allowMSAA = r.forward;
        }
    }
}
