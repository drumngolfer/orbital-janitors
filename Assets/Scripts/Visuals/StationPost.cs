using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Camera effect: glow around bright things, a filmic tone curve and a soft vignette, then smooth edges where the
    /// quality setting asks for it. Also sets its camera up for that setting.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class StationPost : MonoBehaviour
    {
        public Shader shader;
        [Range(0f, 4f)] public float threshold = 1.25f;
        [Range(0f, 1f)] public float bloom = 0.13f;
        [Range(0.2f, 3f)] public float exposure = 0.95f;
        [Range(0f, 1f)] public float vignette = 0.45f;
        [Range(0f, 2f)] public float saturation = 1.08f;

        Material mat;
        readonly RenderTexture[] chain = new RenderTexture[6];
        Camera cam;
        int dressed;

        void OnEnable() => LateUpdate();

        void LateUpdate()
        {
            if (dressed == PictureQuality.Version) return;
            dressed = PictureQuality.Version;
            if (cam == null) cam = GetComponent<Camera>();
            PictureQuality.Dress(cam);
        }

        // Drawing with less sharpness than the screen has: into a smaller picture, which the last step stretches over
        // the screen. Only while drawing, so that everything else still finds the camera looking at the whole screen.
        RenderTexture smaller;

        void OnPreRender()
        {
            float k = PictureQuality.Scale;
            if (k >= 1f || cam.targetTexture != null || shader == null || !shader.isSupported) return;
            smaller = RenderTexture.GetTemporary(Mathf.RoundToInt(Screen.width * k), Mathf.RoundToInt(Screen.height * k), 24, RenderTextureFormat.DefaultHDR);
            cam.targetTexture = smaller;
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (smaller != null)
            {
                cam.targetTexture = null;
                Develop(src, null);
                Graphics.Blit(Texture2D.blackTexture, dst); // Unity wants something in there too
                RenderTexture.ReleaseTemporary(smaller);
                smaller = null;
            }
            else Develop(src, dst);
        }

        void Develop(RenderTexture src, RenderTexture dst)
        {
            if (shader == null || !shader.isSupported) { Graphics.Blit(src, dst); return; }
            if (mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_Bloom", bloom);
            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_Vignette", vignette);
            mat.SetFloat("_Saturation", saturation);

            int w = src.width / 2, h = src.height / 2, n = 0;
            for (; n < PictureQuality.GlowSteps && w > 8 && h > 8; n++, w /= 2, h /= 2)
            {
                chain[n] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
                chain[n].filterMode = FilterMode.Bilinear;
                Graphics.Blit(n == 0 ? src : chain[n - 1], chain[n], mat, n == 0 ? 0 : 1);
            }
            for (int i = n - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], mat, 2);
            mat.SetTexture("_BloomTex", n > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
            if (PictureQuality.SmoothAfterwards)
            {
                // Tone first, then smooth the edges (that has to see the picture the way eyes do), straight onto the screen.
                var toned = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                toned.filterMode = FilterMode.Bilinear;
                Graphics.Blit(src, toned, mat, 3);
                mat.SetVector("_Pixel", new Vector4(1f / src.width, 1f / src.height, smaller != null ? 0.35f : 0f, 0f));
                Graphics.Blit(toned, dst, mat, 4);
                RenderTexture.ReleaseTemporary(toned);
            }
            else Graphics.Blit(src, dst, mat, 3);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
