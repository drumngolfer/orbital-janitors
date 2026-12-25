using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>Title-screen camera: a slow handheld sway, with the rookie standing by. Hidden while you play.</summary>
    public class MenuCamera : MonoBehaviour
    {
        public JanitorRig rookie;
        public float sway = 1.1f;

        static MenuCamera instance;
        IntroDirector intro;
        Camera cam;
        Quaternion home;
        float nextWave = 2.5f;

        void Awake()
        {
            instance = this;
            cam = GetComponent<Camera>();
            intro = FindAnyObjectByType<IntroDirector>();
        }

        /// <summary>Stands in the current station, looking at whichever janitor is on duty.</summary>
        public static void Place()
        {
            var s = StationRoot.Current;
            if (instance == null || s == null) return;
            var t = instance.transform;
            t.position = s.transform.TransformPoint(s.menuView.from);
            t.LookAt(s.transform.TransformPoint(s.menuView.at));
            instance.cam.fieldOfView = s.menuView.fov;
            instance.home = t.rotation;
            if (instance.rookie != null) instance.rookie.transform.SetPositionAndRotation(s.rookieSpot.position, s.rookieSpot.rotation);
        }

        /// <summary>Lends the camera and the rookie to a story during play, or takes them back.</summary>
        public static void Lend(bool on)
        {
            if (instance == null) return;
            instance.GetComponent<AudioListener>().enabled = !on; // you still hear things from where you stand
            instance.cam.depth = on ? 10f : 0f;
            Show(on);
        }

        public static void Show(bool visible)
        {
            if (instance == null) return;
            instance.gameObject.SetActive(visible);
            if (instance.rookie != null) instance.rookie.gameObject.SetActive(visible);
        }

        void Update()
        {
            if (intro != null && intro.Playing) return; // the intro is driving
            float t = Time.time;
            transform.rotation = home * Quaternion.Euler(Mathf.Sin(t * 0.31f) * sway * 0.5f, Mathf.Sin(t * 0.23f) * sway, 0f);
            if (rookie == null) return;
            if (t > nextWave + 2.6f) nextWave = t + Random.Range(6f, 11f);
            rookie.wave = t > nextWave ? 1f : 0f;
        }
    }
}
