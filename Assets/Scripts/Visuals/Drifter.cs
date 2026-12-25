using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>Something that slowly turns and bobs where it hangs: the pool's ball of water, a glitter ball.</summary>
    public class Drifter : MonoBehaviour
    {
        [Tooltip("Degrees per second.")]
        public Vector3 turn;
        [Tooltip("Metres up and down.")]
        public float bob;
        public float pace = 1f;
        [Tooltip("Only moves while the lights are on.")]
        public bool powered;

        Vector3 home;
        float going, at;

        void Awake() => home = transform.localPosition;

        void Update()
        {
            float dt = Time.deltaTime;
            var st = StationRoot.Current;
            going = Mathf.MoveTowards(going, !powered || (st != null && st.Lit) ? 1f : 0f, dt * 0.6f);
            if (going <= 0f) return;
            at += dt * going * pace;
            transform.Rotate(turn * (dt * going), Space.Self);
            if (bob > 0f) transform.localPosition = home + Vector3.up * (Mathf.Sin(at) * bob);
        }
    }
}
