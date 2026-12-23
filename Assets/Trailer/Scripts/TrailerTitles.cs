#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Draws the captions, names, logo and fades. Works while you scrub the Timeline too.</summary>
    [ExecuteAlways]
    public class TrailerTitles : MonoBehaviour
    {
        public TrailerDirector director;
        public Texture2D logo;

        static readonly Color Cream = new Color(0.97f, 0.93f, 0.82f), Dark = new Color(0.045f, 0.05f, 0.065f);
        static readonly Color[] Stripes = { new Color(0.87f, 0.36f, 0.12f), new Color(0.94f, 0.69f, 0.17f), new Color(0.09f, 0.45f, 0.46f) };

        GUIStyle words, nameStyle;
        Font font;
        readonly List<(CaptionClip clip, float t, float length)> now = new List<(CaptionClip, float, float)>();

        void OnGUI()
        {
            if (director == null || Event.current.type != EventType.Repaint) return;
            GUI.depth = -100;
            if (font == null || words == null)
            {
                font = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Trebuchet MS", "Arial" }, 64);
                words = new GUIStyle { font = font, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
                nameStyle = new GUIStyle(words) { alignment = TextAnchor.MiddleLeft };
            }
            director.Captions(now);
            foreach (var (c, t, length) in now) Draw(c, t, length, Screen.width, Screen.height, Screen.height / 1080f);
        }

        void Draw(CaptionClip c, float t, float length, float w, float h, float s)
        {
            float left = length - t;
            switch (c.style)
            {
                case CaptionClip.Style.Fade:
                    Fill(new Rect(0, 0, w, h), new Color(c.color.r, c.color.g, c.color.b, Mathf.Lerp(c.from, c.to, Mathf.Clamp01(t / length))));
                    break;

                case CaptionClip.Style.Bars:
                {
                    float bar = 96f * s * Out(Mathf.Clamp01(left / 0.22f));
                    Fill(new Rect(0, 0, w, bar), Dark);
                    Fill(new Rect(0, h - bar, w, bar), Dark);
                    break;
                }

                case CaptionClip.Style.Caption:
                {
                    float open = Out(Mathf.Clamp01(t / 0.2f)) * Out(Mathf.Clamp01(left / 0.14f));
                    words.fontSize = Mathf.RoundToInt(56 * s);
                    float full = words.CalcSize(new GUIContent(c.text)).x + 110f * s, high = 98f * s, y = h - (252f + c.raise) * s;
                    var band = new Rect(w / 2f - full * open / 2f, y, full * open, high);
                    Fill(band, new Color(Dark.r, Dark.g, Dark.b, 0.9f));
                    for (int i = 0; i < 3; i++) Fill(new Rect(band.x, band.yMax + i * 7f * s, band.width, 7f * s), Stripes[i]);
                    float a = Mathf.Clamp01((t - 0.1f) / 0.12f) * Mathf.Clamp01(left / 0.1f);
                    Text(new Rect(w / 2f - full / 2f, y + (1f - a) * 14f * s + 2f * s, full, high), c.text, words, new Color(Cream.r, Cream.g, Cream.b, a));
                    break;
                }

                case CaptionClip.Style.Name:
                {
                    float pop = 1f + 0.22f * (1f - Out(Mathf.Clamp01(t / 0.13f)));
                    nameStyle.fontSize = Mathf.RoundToInt(168 * s * pop);
                    float full = nameStyle.CalcSize(new GUIContent(c.text)).x + 90f * s, high = 176f * s * pop;
                    float x = c.right ? w - full - 110f * s : 110f * s, y = h - 330f * s;
                    var turn = GUI.matrix;
                    GUIUtility.RotateAroundPivot(-4f, new Vector2(x + full / 2f, y + high / 2f));
                    Fill(new Rect(x + 14f * s, y + 14f * s, full, high), new Color(0f, 0f, 0f, 0.35f));
                    Fill(new Rect(x, y, full, high), Dark);
                    Fill(new Rect(x, y + high, full, 16f * s), c.color);
                    Text(new Rect(x + 45f * s, y + 6f * s, full, high), c.text, nameStyle, Cream);
                    GUI.matrix = turn;
                    break;
                }

                case CaptionClip.Style.Logo:
                {
                    if (logo == null) return;
                    float a = Mathf.Clamp01(t / 0.12f), size = 1f + 0.16f * Mathf.Pow(1f - Mathf.Clamp01(t / 0.35f), 3f) + 0.012f * t;
                    float lw = 1250f * s * size, lh = lw * logo.height / logo.width;
                    var old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, a);
                    GUI.DrawTexture(new Rect(w / 2f - lw / 2f, h * 0.41f - lh / 2f, lw, lh), logo);
                    GUI.color = old;
                    if (string.IsNullOrEmpty(c.text)) return;
                    words.fontSize = Mathf.RoundToInt(74 * s);
                    float b = Mathf.Clamp01((t - 1f) / 0.2f), full = words.CalcSize(new GUIContent(c.text)).x;
                    Text(new Rect(w / 2f - full / 2f, h * 0.80f + (1f - b) * 16f * s, full, 80f * s), c.text, words, new Color(0.99f, 0.8f, 0.3f, b));
                    break;
                }
            }
        }

        static float Out(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        static void Text(Rect r, string s, GUIStyle style, Color c)
        {
            float d = Mathf.Max(1f, style.fontSize * 0.045f);
            style.normal.textColor = new Color(0f, 0f, 0f, c.a * 0.55f);
            style.Draw(new Rect(r.x + d, r.y + d, r.width, r.height), s, false, false, false, false);
            style.normal.textColor = c;
            style.Draw(r, s, false, false, false, false);
        }

        static void Fill(Rect r, Color c)
        {
            if (c.a <= 0f || r.width <= 0f || r.height <= 0f) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
#endif
