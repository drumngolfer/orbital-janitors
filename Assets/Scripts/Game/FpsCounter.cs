using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Settings, Show the FPS counter: pictures per second in the top right corner, on every screen, and under it the
    /// lowest of the last few seconds, because that is where stutter shows. (How long the graphics card takes would be
    /// nice to know too, but with VSync that includes waiting for the screen. For that there is the bench test.)
    /// </summary>
    public class FpsCounter : MonoBehaviour
    {
        const float Every = 0.5f;
        /// <summary>How much of the corner it takes, for things that would sit there otherwise.</summary>
        public static float Room => GameSettings.FpsCounter ? 50f : 0f;

        readonly float[] slow = new float[6]; // the slowest picture of each half second, for three seconds
        int frames, slot;
        float since;
        string fps = "", detail = "";
        Color colour = Color.white;
        GUIStyle big, small;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var go = new GameObject("FPS counter");
            DontDestroyOnLoad(go);
            go.AddComponent<FpsCounter>();
        }

        void Update()
        {
            if (!GameSettings.FpsCounter) { frames = 0; fps = ""; return; }
            if (frames == 0 && fps == "") { since = Time.realtimeSinceStartup; System.Array.Clear(slow, 0, slow.Length); }
            if (frames++ == 0) slow[slot] = 0f;
            slow[slot] = Mathf.Max(slow[slot], Time.unscaledDeltaTime);
            float now = Time.realtimeSinceStartup;
            if (now - since < Every) return;
            float rate = frames / (now - since);
            fps = $"{rate:0} FPS";
            detail = $"lowest {Mathf.Min(rate, 1f / Mathf.Max(0.0001f, Mathf.Max(slow))):0}";
            colour = rate >= 55f ? new Color(0.62f, 0.95f, 0.62f) : rate >= 30f ? new Color(1f, 0.8f, 0.35f) : new Color(1f, 0.5f, 0.42f);
            (since, frames, slot) = (now, 0, (slot + 1) % slow.Length);
        }

        void OnGUI()
        {
            GUI.depth = -20; // over menus and stories; Unity only looks at this during the layout event
            if (fps == "" || Event.current.type != EventType.Repaint) return;
            if (big == null)
            {
                big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold, wordWrap = false };
                small = new GUIStyle(big) { fontStyle = FontStyle.Normal };
            }
            float k = Ui.Scale;
            big.fontSize = Mathf.RoundToInt(17f * k);
            small.fontSize = Mathf.RoundToInt(11f * k);
            big.normal.textColor = colour;
            small.normal.textColor = new Color(0.9f, 0.9f, 0.86f);
            float w = 84f * k, h = 42f * k, x = Screen.width - w - 6f * k, y = 5f * k;
            var was = GUI.color;
            GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.72f);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = was;
            GUI.Label(new Rect(x, y + 1f * k, w - 7f * k, 24f * k), fps, big);
            GUI.Label(new Rect(x, y + 23f * k, w - 7f * k, 18f * k), detail, small);
        }
    }
}
