using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Everything on a station that isn't screwed down: chairs, suitcases, trash. While the gravity is off it
    /// floats about, and when it comes back everything settles exactly where it stood. Every PC works out the
    /// same path from the same clock, so a crew sees (and washes) the same suitcase in the same place.
    /// </summary>
    public class LooseThings : MonoBehaviour
    {
        [Serializable] public struct Thing
        {
            public Transform what;
            public DirtMaskSurface washable;    // told where it is, or its dirt would stay behind
            [Tooltip("How high it goes, in metres.")]
            public float rise;
        }

        public Thing[] things = new Thing[0];
        /// <summary>Everything goes up this much faster. A film has less time than a game.</summary>
        [NonSerialized] public float hurry = 1f;

        Vector3[] home;
        Quaternion[] turn;
        float lift, since;

        void Awake()
        {
            home = Array.ConvertAll(things, t => t.what.localPosition);
            turn = Array.ConvertAll(things, t => t.what.localRotation);
        }

        void OnDisable()
        {
            if (lift <= 0f) return;
            lift = 0f;
            for (int i = 0; i < things.Length; i++) Put(i, 0f);
        }

        void Update()
        {
            bool off = CrewState.Weightless > 0.05f && CrewState.Instance != null && CrewState.Instance.EventPhase == CrewState.Phase.On;
            if (lift <= 0f && !off) return;
            since = lift <= 0f ? 0f : since + Time.deltaTime;
            lift = Mathf.MoveTowards(lift, off ? 1f : 0f, Time.deltaTime * hurry / (off ? 5f : 4f));
            for (int i = 0; i < things.Length; i++) Put(i, lift);
        }

        void Put(int i, float k)
        {
            var t = things[i];
            if (t.what == null) return;
            // Each one leaves at its own moment, and drifts and turns at its own pace.
            float own = Mathf.Repeat(i * 0.618f, 1f), late = own * 0.35f, up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - late) / (1f - late)));
            float s = since * (0.5f + own * 0.5f);
            t.what.localPosition = home[i] + new Vector3(Mathf.Sin(s * 0.5f + i) - Mathf.Sin(i), 0f, Mathf.Cos(s * 0.4f + i * 2f) - Mathf.Cos(i * 2f)) * (0.22f * up)
                + Vector3.up * (up * (t.rise * (0.65f + 0.35f * own) + 0.12f * Mathf.Sin(s * 0.9f + i)));
            t.what.localRotation = Quaternion.Euler(up * 28f * Mathf.Sin(s * 0.45f + i), up * 60f * Mathf.Sin(s * 0.23f + i * 1.7f), up * 28f * Mathf.Cos(s * 0.38f + i * 2.3f)) * turn[i];
            if (t.washable != null) t.washable.Moved();
        }
    }
}
