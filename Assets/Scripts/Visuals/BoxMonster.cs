using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Whoever lives in the DO NOT OPEN crate. Watches you through the vent, opens its mouth when somebody
    /// comes near with trash, and chews when it's fed.
    /// </summary>
    public class BoxMonster : MonoBehaviour
    {
        public Transform[] eyes;        // each has the white first and the slit second
        public Transform jaw, tongue;
        public float jawDrop = 62f;     // degrees when wide open

        float eyesUntil, eyesOpen, open, chewUntil, nextBite;
        bool awake = true;
        Quaternion jawRest;
        Vector3 tongueRest;

        void Awake()
        {
            jawRest = jaw.localRotation;
            tongueRest = tongue.localPosition;
        }

        /// <summary>Somebody fed it.</summary>
        public void Chew()
        {
            chewUntil = Time.time + 1.9f;
            nextBite = Time.time + 0.25f;
        }

        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            var cam = Camera.main != null ? Camera.main : JanitorPlayer.Local != null ? JanitorPlayer.Local.playerCamera : null;
            if (cam == null) return;
            var you = cam.transform.position;
            float near = Vector3.Distance(you, jaw.position);
            bool chewing = t < chewUntil, customer = near < 3.4f;

            // Awake for a while, then a blink or a nap. No naps in front of a customer.
            if (t > eyesUntil)
            {
                awake = !awake;
                eyesUntil = t + (awake ? Random.Range(2f, 6f) : customer || Random.value < 0.75f ? 0.14f : 2.5f);
            }
            eyesOpen = Mathf.MoveTowards(eyesOpen, chewing ? 0.3f : awake ? 1f : 0.04f, dt * 9f);
            foreach (var e in eyes)
            {
                e.localScale = new Vector3(1f, eyesOpen, 1f);
                var slit = e.GetChild(1);
                float side = Mathf.Clamp(e.InverseTransformPoint(you).x * 0.02f, -0.026f, 0.026f);
                slit.localPosition = new Vector3(side, slit.localPosition.y, slit.localPosition.z);
            }

            // Mouth: a crack while it waits, hopeful when you come close, up and down while it chews.
            float want = chewing ? 0.12f + 0.5f * Mathf.Abs(Mathf.Sin((t - chewUntil) * 9f)) : customer ? 0.62f + 0.05f * Mathf.Sin(t * 2.4f) : 0.07f;
            if (chewing && t > nextBite)
            {
                nextBite += 0.35f;
                if (JuiceDirector.Instance != null) JuiceDirector.Instance.PlayAt(ProceduralAudio.Chomp, jaw.position, 0.9f, Random.Range(0.75f, 0.95f), 0.8f);
            }
            open = Mathf.MoveTowards(open, want, dt * (chewing ? 6f : 1.8f));
            jaw.localRotation = jawRest * Quaternion.Euler(-jawDrop * open, 0f, 0f);
            tongue.localPosition = tongueRest + new Vector3(0.05f * Mathf.Sin(t * 3f) * open, 0f, 0f);
        }
    }
}
