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
            float w = Screen.width, h = Screen.height;
            foreach (var (c, t, length) in now) Draw(c, t, length, w, h, Mathf.Min(w, h) / 1080f, h > w);
        }

        /// <summary>How wide a caption wants to be: on one line if it fits, or else on lines of much the same length.</summary>
        static Vector2 Fit(GUIStyle style, string text, float most)
        {
            var words = new GUIContent(text);
            style.wordWrap = false;
            var one = style.CalcSize(words);
            if (one.x <= most) return one;
            style.wordWrap = true;
            float high = style.CalcHeight(words, most), wide = most, step = most / 40f;
            while (wide - step > most * 0.4f && style.CalcHeight(words, wide - step) < high + 1f) wide -= step;
            return new Vector2(wide, high);
        }

        /// <summary>Draws in 1080p pixels times s. In a tall picture, words keep clear of the buttons that apps put along the bottom and the right.</summary>
        void Draw(CaptionClip c, float t, float length, float w, float h, float s, bool tall)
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
                    words.fontSize = Mathf.RoundToInt((tall ? 74 : 56) * s * c.size);
                    var room = Fit(words, c.text, (tall ? 850f : 1700f) * s);
                    float full = room.x + (tall ? 80f : 110f) * s, high = room.y + (tall ? 44f : 34f) * s;
                    float y = tall ? h * 0.2f - high / 2f - c.raise * s : h - (252f + c.raise) * s + 98f * s - high;
                    var band = new Rect(w / 2f - full * open / 2f, y, full * open, high);
                    Fill(band, new Color(Dark.r, Dark.g, Dark.b, 0.9f));
                    for (int i = 0; i < 3; i++) Fill(new Rect(band.x, band.yMax + i * 7f * s, band.width, 7f * s), Stripes[i]);
                    float a = Mathf.Clamp01((t - 0.1f) / 0.12f) * Mathf.Clamp01(left / 0.1f);
                    Text(new Rect(w / 2f - room.x / 2f - 2f, y + (1f - a) * 14f * s + 2f * s, room.x + 4f, high), c.text, words, new Color(Cream.r, Cream.g, Cream.b, a));
                    break;
                }

                case CaptionClip.Style.Counter:
                {
                    float clean = Application.isPlaying && StationRoot.Current != null ? CleaningJob.Progress(string.IsNullOrEmpty(c.text) ? null : c.text) : 0f;
                    int percent = clean > 0.997f ? 100 : Mathf.FloorToInt(clean * 100f);
                    words.wordWrap = false;
                    words.fontSize = Mathf.RoundToInt((tall ? 92 : 76) * s * (percent == 100 ? 1.12f : 1f));
                    float wide = Mathf.Max((tall ? 470f : 400f) * s, words.CalcSize(new GUIContent(percent + "% clean")).x + 70f * s), high = (tall ? 150f : 124f) * s;
                    var box = tall ? new Rect(w / 2f - wide / 2f, h * 0.7f, wide, high) : new Rect(w - wide - 96f * s, 84f * s, wide, high);
                    Fill(box, new Color(Dark.r, Dark.g, Dark.b, 0.9f));
                    Fill(new Rect(box.x, box.yMax, box.width, 16f * s), new Color(0.25f, 0.27f, 0.3f));
                    Fill(new Rect(box.x, box.yMax, box.width * clean, 16f * s), percent == 100 ? new Color(0.45f, 0.95f, 0.4f) : Stripes[1]);
                    Text(new Rect(box.x, box.y + 2f * s, box.width, box.height), percent + "% clean", words, percent == 100 ? new Color(0.62f, 1f, 0.55f) : Cream);
                    break;
                }

                case CaptionClip.Style.Heading:
                {
                    float pop = 1f + 0.18f * (1f - Out(Mathf.Clamp01(t / 0.13f)));
                    words.fontSize = Mathf.RoundToInt((tall ? 118 : 110) * s * pop * c.size);
                    words.wordWrap = false;
                    var room = words.CalcSize(new GUIContent(c.text));
                    if (tall && room.x > 780f * s)
                    {
                        words.fontSize = Mathf.FloorToInt(words.fontSize * 780f * s / room.x);
                        room = words.CalcSize(new GUIContent(c.text));
                    }
                    float y = h * 0.09f;
                    var band = new Rect(w / 2f - room.x / 2f - 50f * s, y, room.x + 100f * s, room.y + 20f * s);
                    Fill(band, Dark);
                    Fill(new Rect(band.x, band.yMax, band.width, 14f * s), c.color);
                    Text(new Rect(band.x, band.y + 4f * s, band.width, band.height), c.text, words, Cream);
                    break;
                }

                case CaptionClip.Style.Name:
                {
                    float pop = 1f + 0.22f * (1f - Out(Mathf.Clamp01(t / 0.13f)));
                    nameStyle.fontSize = Mathf.RoundToInt((c.text.Length > 8 ? 128 : 168) * s * pop * c.size);
                    float wide = nameStyle.CalcSize(new GUIContent(c.text)).x;
                    if (tall && wide > 720f * s * pop)
                    {
                        nameStyle.fontSize = Mathf.FloorToInt(nameStyle.fontSize * 720f * s * pop / wide);
                        wide = nameStyle.CalcSize(new GUIContent(c.text)).x;
                    }
                    float full = wide + 90f * s, high = 176f * s * pop;
                    float x = tall ? w / 2f - full / 2f : c.right ? w - full - 110f * s : 110f * s, y = tall ? h * 0.68f : h - 330f * s;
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
                    float lw = (tall ? 980f : 1250f) * s * size, lh = lw * logo.height / logo.width;
                    var old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, a);
                    GUI.DrawTexture(new Rect(w / 2f - lw / 2f, h * 0.41f - lh / 2f, lw, lh), logo);
                    GUI.color = old;
                    if (string.IsNullOrEmpty(c.text)) return;
                    words.wordWrap = false;
                    words.fontSize = Mathf.RoundToInt(74 * s);
                    float b = Mathf.Clamp01((t - 1f) / 0.2f), full = words.CalcSize(new GUIContent(c.text)).x;
                    Text(new Rect(w / 2f - full / 2f, h * (tall ? 0.56f : 0.80f) + (1f - b) * 16f * s, full, 80f * s), c.text, words, new Color(0.99f, 0.8f, 0.3f, b));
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
