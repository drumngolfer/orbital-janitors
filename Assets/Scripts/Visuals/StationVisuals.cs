using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Runtime upkeep for a station's look: spinning warning beacons, watching cameras, and
    /// reflections that refresh as rooms get cleaner.
    /// </summary>
    public class StationVisuals : MonoBehaviour
    {
        public Transform[] beacons;
        public Transform planet;
        public ReflectionProbe[] probes; // one per room, in the same order as StationRoot.rooms

        public Transform fan;
        public Transform[] watchers;   // security cameras that follow whoever is watching

        float nextProbe;
        float[] seen;       // how clean each room was at its last picture, plus 1 with the lights on
        int catchUp;
        StationRoot rooms;

        void Awake()
        {
            rooms = GetComponent<StationRoot>();
            Physics.IgnoreLayerCollision(0, JanitorPlayer.SprayOnlyLayer); // exact shapes are for water; feet use the simple boxes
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

        void LateUpdate() => DirtMaskSurface.UploadAll();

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

            // One room's reflections at a time: every room after a big change, then just the one you're in,
            // and only if something in it looks different. Each time costs as much as drawing the room six times.
            if (probes.Length > 0 && t >= nextProbe)
            {
                int which = -1;
                if (catchUp > 0) which = --catchUp % probes.Length;
                else
                    for (int i = 0; i < probes.Length; i++)
                        if (probes[i].bounds.Contains(you)) which = i;
                nextProbe = t + (catchUp > 0 ? 0.35f : PictureQuality.ReflectionPause);
                if (which < 0) return;
                if (seen == null) seen = new float[probes.Length];
                float now = CleaningJob.Progress(rooms.rooms[which].name) + (rooms.Lit ? 1f : 0f);
                if (catchUp == 0 && Mathf.Abs(now - seen[which]) < 0.004f) return;
                seen[which] = now;
                probes[which].RenderProbe(); // spread over several frames (time slicing)
            }
        }
    }
}
