using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// A meteor that comes through the roof, lands with a bang and glows until it has cooled down. There is one in
    /// the scene for every place where one can land. The host says which are here; this does the rest.
    /// </summary>
    public class SpaceRock : MonoBehaviour
    {
        public Interactable use;
        public Transform model;
        public Light glow;
        public Renderer hot;            // its skin, which cools
        [Tooltip("Where the roof is above it.")]
        public float roof = 4f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        bool here;
        float wait, fall, heat;
        Quaternion rest;

        void Awake() => rest = model.localRotation;

        /// <summary>delay: they don't all land at once.</summary>
        public void Show(bool now, float delay)
        {
            if (now == here) return;
            here = now;
            gameObject.SetActive(now);
            if (!now) return;
            wait = delay;
            fall = 0f;
            heat = 1f;
            model.gameObject.SetActive(false);
            use.gameObject.SetActive(false);
            glow.enabled = false;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (wait > 0f) { wait -= dt; return; }
            if (fall < 1f)
            {
                fall += dt / 0.32f;
                model.gameObject.SetActive(true);
                glow.enabled = true;
                float k = Mathf.Clamp01(fall);
                model.localPosition = Vector3.up * (roof * (1f - k));
                model.localRotation = Quaternion.Euler(k * 300f, k * 190f, 0f) * rest;
                var juice = JuiceDirector.Instance;
                if (juice != null) juice.Embers(model.position, 3);
                if (fall >= 1f)
                {
                    model.localPosition = Vector3.zero;
                    model.localRotation = rest;
                    use.gameObject.SetActive(true);
                    if (juice != null) juice.Impact(transform.position);
                }
            }
            else heat = Mathf.MoveTowards(heat, 0.12f, dt / 25f);
            glow.intensity = 1.6f * heat * (0.9f + 0.1f * Mathf.Sin(Time.time * 13f));
            block ??= new MaterialPropertyBlock();
            block.SetColor(Emission, new Color(1.9f, 0.62f, 0.12f) * (heat * heat * 1.5f));
            hot.SetPropertyBlock(block);
        }
    }
}
