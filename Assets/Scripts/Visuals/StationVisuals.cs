using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Runtime upkeep for a station's look: quality settings the lighting relies on, spinning
    /// warning beacons, watching cameras, and reflections that refresh as rooms get cleaner.
    /// </summary>
    public class StationVisuals : MonoBehaviour
    {
        public Transform[] beacons;
        public Transform planet;
        public ReflectionProbe[] probes; // one per room, in the same order as StationRoot.rooms

        public Transform fan;
        public Transform[] watchers;   // security cameras that follow whoever is watching
        public Transform[] crateEyes;  // the thing in the DO NOT OPEN crate

        float nextProbe, eyesUntil, eyesOpen;
        int catchUp;
        bool eyesAwake = true;

        void Awake()
        {
            Physics.IgnoreLayerCollision(0, JanitorPlayer.SprayOnlyLayer); // exact shapes are for water; feet use the simple boxes
            QualitySettings.pixelLightCount = 6;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
        }

        void OnEnable()
        {
            CleaningJob.StationApplied += RefreshAll;
            StationRoot.PoweredUp += RefreshAll;
            RefreshAll();
        }

        void OnDisable()
        {
            CleaningJob.StationApplied -= RefreshAll;
            StationRoot.PoweredUp -= RefreshAll;
        }

        void RefreshAll() => catchUp = probes.Length * 2; // round them all twice: the light may still be coming up

        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            if (beacons != null)
                foreach (var b in beacons) if (b != null) b.Rotate(0f, 150f * dt, 0f, Space.Self);
            if (planet != null) planet.Rotate(0f, -0.35f * dt, 0f, Space.Self);

            if (fan != null) fan.Rotate(95f * dt, 0f, 0f, Space.Self);

            var cam = Camera.main != null ? Camera.main : JanitorPlayer.Local != null ? JanitorPlayer.Local.playerCamera : null;
            if (cam == null) return;
            Vector3 you = cam.transform.position;
            if (watchers != null)
                foreach (var w in watchers)
                    w.rotation = Quaternion.RotateTowards(w.rotation, Quaternion.LookRotation(you - w.position), 35f * dt);
            if (crateEyes != null && crateEyes.Length > 0)
            {
                // Awake for a while, then a blink or a nap. Goes shy if you get too close.
                if (t > eyesUntil)
                {
                    eyesAwake = !eyesAwake;
                    eyesUntil = t + (eyesAwake ? Random.Range(2f, 6f) : Random.value < 0.75f ? 0.14f : 2.5f);
                }
                bool shy = (you - crateEyes[0].position).sqrMagnitude < 1.7f;
                eyesOpen = Mathf.MoveTowards(eyesOpen, eyesAwake && !shy ? 1f : 0.04f, dt * 9f);
                foreach (var e in crateEyes)
                {
                    e.localScale = new Vector3(1f, eyesOpen, 1f);
                    var slit = e.GetChild(1);
                    float side = Mathf.Clamp(e.InverseTransformPoint(you).x * 0.02f, -0.026f, 0.026f);
                    slit.localPosition = new Vector3(side, slit.localPosition.y, slit.localPosition.z);
                }
            }

            // One room's reflections at a time: every room after a big change, then just the one you're in.
            if (probes.Length > 0 && t >= nextProbe)
            {
                int which = -1;
                if (catchUp > 0) which = --catchUp % probes.Length;
                else
                    for (int i = 0; i < probes.Length; i++)
                        if (probes[i].bounds.Contains(you)) which = i;
                nextProbe = t + (catchUp > 0 ? 0.35f : 5f);
                if (which >= 0) probes[which].RenderProbe(); // spread over several frames (time slicing)
            }
        }
    }
}
