using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// The janitor in the box monster's mirror: stands somewhere nobody can go, in front of a camera of its own,
    /// and tries on whatever you point at.
    /// </summary>
    public class Mannequin : MonoBehaviour
    {
        static readonly Vector3 Studio = new Vector3(0f, -500f, 0f);

        JanitorRig rig;
        Camera eye;
        int look = -1, costume = -1, emote = -1;
        Color colour;
        float again, lastAsked;

        public RenderTexture Picture { get; private set; }

        public static Mannequin Make(JanitorRig like)
        {
            var root = new GameObject("Mannequin");
            root.SetActive(false); // nothing wakes up until everything is in place
            root.transform.position = Studio;
            var m = root.AddComponent<Mannequin>();
            m.rig = Instantiate(like, root.transform);
            m.rig.transform.SetPositionAndRotation(Studio, Quaternion.identity);
            m.rig.gameObject.SetActive(true);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); // so it isn't flying
            floor.transform.SetParent(root.transform);
            floor.transform.position = Studio + Vector3.down * 0.05f;
            floor.transform.localScale = new Vector3(1.7f, 0.05f, 1.7f);
            floor.GetComponent<Renderer>().material.color = new Color(0.16f, 0.3f, 0.36f);

            m.Picture = new RenderTexture(420, 640, 24) { antiAliasing = 4 };
            m.eye = new GameObject("Eye").AddComponent<Camera>();
            m.eye.transform.SetParent(root.transform);
            m.eye.transform.position = Studio + new Vector3(0f, 1.3f, 4.6f);
            m.eye.transform.LookAt(Studio + Vector3.up * 1f);
            m.eye.fieldOfView = 31f;
            m.eye.farClipPlane = 12f;
            m.eye.clearFlags = CameraClearFlags.SolidColor;
            m.eye.backgroundColor = new Color(0.05f, 0.1f, 0.14f);
            m.eye.targetTexture = m.Picture;
            m.eye.renderingPath = RenderingPath.Forward; // for the smooth edges
            Lamp(root, new Vector3(1.6f, 2.6f, 2.6f), new Color(1f, 0.95f, 0.86f), 1.9f);
            Lamp(root, new Vector3(-2f, 1.4f, 1.8f), new Color(0.6f, 0.8f, 1f), 1f);
            Lamp(root, new Vector3(0.4f, 2.6f, -2f), new Color(1f, 0.7f, 0.5f), 1.2f);
            return m;
        }

        static void Lamp(GameObject root, Vector3 at, Color c, float power)
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(root.transform);
            l.transform.position = Studio + at;
            l.range = 7f;
            (l.color, l.intensity) = (c, power);
            l.renderMode = LightRenderMode.ForcePixel;
        }

        /// <summary>Call every frame it should be on screen. emote: -1 for just standing there.</summary>
        public void Show(int who, int clothes, int moves, Color suit)
        {
            lastAsked = Time.unscaledTime;
            if (!gameObject.activeSelf) { gameObject.SetActive(true); look = -1; }
            if (who != look || clothes != costume || suit != colour)
            {
                (look, costume, colour) = (who, clothes, suit);
                rig.SetLook(who);
                rig.Dress(clothes, suit);
                rig.Carry(-1);
            }
            if (moves != emote)
            {
                emote = moves;
                again = 0f;
                rig.Emote(-1);
            }
            if (emote >= 0 && Time.time > again)
            {
                rig.Emote(emote);
                again = Time.time + Wardrobe.Emotes[emote].seconds;
            }
        }

        void Update()
        {
            if (Time.unscaledTime - lastAsked > 0.3f) { gameObject.SetActive(false); return; }
            // Turns around slowly, so you can see the back of a cape.
            rig.transform.rotation = Quaternion.Euler(0f, emote >= 0 ? 0f : 20f + Time.time * 34f, 0f);
        }

        void OnDestroy()
        {
            if (Picture != null) Picture.Release();
        }
    }
}
