using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>Camera effect: glow around bright things, a filmic tone curve and a soft vignette.</summary>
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

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            if (shader == null || !shader.isSupported) { Graphics.Blit(src, dst); return; }
            if (mat == null) mat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            mat.SetFloat("_Threshold", threshold);
            mat.SetFloat("_Bloom", bloom);
            mat.SetFloat("_Exposure", exposure);
            mat.SetFloat("_Vignette", vignette);
            mat.SetFloat("_Saturation", saturation);

            int w = src.width / 2, h = src.height / 2, n = 0;
            for (; n < chain.Length && w > 8 && h > 8; n++, w /= 2, h /= 2)
            {
                chain[n] = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.DefaultHDR);
                chain[n].filterMode = FilterMode.Bilinear;
                Graphics.Blit(n == 0 ? src : chain[n - 1], chain[n], mat, n == 0 ? 0 : 1);
            }
            for (int i = n - 1; i > 0; i--) Graphics.Blit(chain[i], chain[i - 1], mat, 2);
            mat.SetTexture("_BloomTex", n > 0 ? (Texture)chain[0] : Texture2D.blackTexture);
            Graphics.Blit(src, dst, mat, 3);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(chain[i]); chain[i] = null; }
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
