using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// The film set for the trips between stations, a long way below everything else: the outside of each
    /// station, the inside of the ship's cockpit, and the props the stories need. Only one place is there at a time.
    /// Built by the setup tool (FlightArt.cs) and driven by IntroDirector.
    /// </summary>
    public class FlightSet : MonoBehaviour
    {
        [Tooltip("The stations from outside, in the order of CrewData.Stations.")]
        public GameObject[] outsides;
        public GameObject cockpit, planet;
        public Transform seat, wheel, dice;
        public GameObject route, letter;
        [Tooltip("Where the letter is held.")]
        public Transform letterHold;
        [Tooltip("What fell off during the first take-off.")]
        public Transform[] scraps;
        public Transform[] ducks;
        public Transform stand;
        public Transform[] sausages;
        [Tooltip("Cars going round and round, looking for a space.")]
        public Transform[] cars;
        [Tooltip("Behind the ship's two engines.")]
        public GameObject flames;
        [Tooltip("A lamp that goes where the camera needs it.")]
        public Light key;

        Vector3 standHome;
        Quaternion standTurn;

        void Awake()
        {
            standHome = stand.localPosition;
            standTurn = stand.localRotation;
        }

        /// <summary>Clears the set and puts up one place: a station's outside, the cockpit (-1) or nothing (-2).</summary>
        public void Show(int place)
        {
            for (int i = 0; i < outsides.Length; i++) outsides[i].SetActive(i == place);
            cockpit.SetActive(place == -1);
            planet.SetActive(place > -2);
            foreach (var s in scraps) s.gameObject.SetActive(false);
            foreach (var d in ducks) d.gameObject.SetActive(false);
            foreach (var s in sausages) s.gameObject.SetActive(false);
            stand.gameObject.SetActive(place == 1);
            stand.localPosition = standHome;
            stand.localRotation = standTurn;
            stand.localScale = Vector3.one;
            key.gameObject.SetActive(false);
        }

        public void Light(Vector3 at, float power, float range, Color colour)
        {
            key.gameObject.SetActive(true);
            key.transform.position = at;
            (key.intensity, key.range, key.color) = (power, range, colour);
        }

        void Update()
        {
            float t = Time.unscaledTime;
            for (int i = 0; i < cars.Length; i++)
            {
                float a = t * 0.35f + i * Mathf.PI * 2f / cars.Length, next = a + 0.02f;
                Vector3 On(float k) => new Vector3(Mathf.Cos(k) * 8.5f, 0.35f + 0.12f * Mathf.Sin(k * 5f), Mathf.Sin(k) * 5.2f);
                cars[i].localPosition = On(a);
                cars[i].localRotation = Quaternion.LookRotation(On(a) - On(next), Vector3.up); // cars are modelled nose first towards -Z
            }
            if (dice != null) dice.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.1f) * 9f, 0f, Mathf.Sin(t * 1.6f) * 14f);
        }
    }
}
