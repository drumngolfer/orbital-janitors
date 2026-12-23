using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Menu buttons, sliders, switches and text boxes that work with a mouse and with a controller. Each control
    /// notes where it was drawn; the stick or D-pad then moves a highlight to the nearest one in that direction.
    /// What a control does always runs in the next Update, never in the middle of drawing.
    /// </summary>
    public static class Ui
    {
        struct Item
        {
            public int id;
            public string text;
            public Rect rect;
            public bool enabled;
            public Action press;
            public Action<int> nudge; // left and right, for sliders
            public bool inPage;       // inside a page that can scroll...
            public float top, bottom; // ...and where in it
        }

        static List<Item> items = new List<Item>(), drawing = new List<Item>();
        static readonly Dictionary<int, int> seen = new Dictionary<int, int>();
        static readonly List<Action> pending = new List<Action>();
        static int focus;
        static string want;
        static GUIStyle quiet, chosen;
        static Texture2D line;

        static bool Pad => Controls.PadActive;

        // ---------- Size ----------

        /// <summary>
        /// Everything is laid out for a window of about 1280 x 720 and scaled up with the real one, so it looks the
        /// same on a laptop and on a 4K TV. The player's own text size goes on top, as long as things still fit.
        /// </summary>
        public static float Scale { get; private set; } = 1f;

        /// <summary>The size of the screen in the units everything is laid out in.</summary>
        public static float W => Screen.width / Scale;
        public static float H => Screen.height / Scale;

        static float ScaleFor(float width, float height, float textSize)
        {
            float grow = Mathf.Min(width / 1440f, height / 810f);
            if (grow < 1f) grow = Mathf.Min(1f, Mathf.Min(width / 1240f, height / 700f));
            return Mathf.Max(0.4f, Mathf.Min(grow * textSize, Mathf.Min(width / 800f, height / 450f)));
        }

        /// <summary>Call first in OnGUI.</summary>
        public static void Begin()
        {
            if (Event.current.type == EventType.Layout) Scale = ScaleFor(Screen.width, Screen.height, GameSettings.TextSize);
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            inPage = false;
            seen.Clear();
            if (Event.current.type == EventType.Repaint) drawing.Clear();
        }

        /// <summary>Call last in OnGUI: draws the highlight.</summary>
        public static void End()
        {
            if (Event.current.type != EventType.Repaint) return;
            (items, drawing) = (drawing, items);
            if (!Pad) return;
            foreach (var i in items)
                if (i.id == focus && (!i.inPage || (i.bottom > scroll.y + 4f && i.top < scroll.y + bodyShown - 4f))) Outline(i.rect);
        }

        /// <summary>From inside a panel to the whole screen, in laid-out units: Unity scales
        /// the position inside the panel but not where the panel is, so only the second part is of use.</summary>
        static Rect ToScreen(Rect r)
        {
            return new Rect(GUIUtility.GUIToScreenPoint(Vector2.zero) + r.position, r.size);
        }

        // ---------- Pages ----------
        // A page is a panel as tall as what's in it. If that is taller than the screen, the middle part scrolls:
        // with the wheel, the right stick, or by itself when the highlight moves to something out of sight.

        static string page;
        static float pageHeight, bodyNeeds, bodyShown;
        static Vector2 scroll;
        static bool inPage, showFocus;

        /// <summary>True when the page on screen is too tall and scrolls.</summary>
        public static bool Scrolls { get; private set; }

        /// <summary>Starts a panel in the middle, or at x from the left. guess: its height, for the very first frame.</summary>
        public static void BeginPage(string name, float width, float guess, float x = -1f)
        {
            if (page != name)
            {
                page = name;
                pageHeight = guess;
                scroll = Vector2.zero;
            }
            if (Event.current.type == EventType.Layout) Scrolls = pageHeight > H - 20f;
            float h = Mathf.Min(pageHeight, H - 20f);
            width = Mathf.Min(width, W - 20f);
            var box = new Rect(x < 0f ? W / 2f - width / 2f : Mathf.Min(x, W - width - 10f), H / 2f - h / 2f, width, h);
            GUI.Box(box, GUIContent.none);
            GUILayout.BeginArea(new Rect(box.x + 18f, box.y + 12f, box.width - 36f, box.height - 24f));
        }

        /// <summary>The part of the page that scrolls. What comes before and after it always stays on screen.</summary>
        public static void BeginBody()
        {
            scroll = GUILayout.BeginScrollView(scroll, false, Scrolls, GUIStyle.none, Scrolls ? GUI.skin.verticalScrollbar : GUIStyle.none);
            GUILayout.BeginVertical();
            inPage = true;
        }

        public static void EndBody()
        {
            inPage = false;
            GUILayout.EndVertical();
            bool drawn = Event.current.type == EventType.Repaint;
            if (drawn) bodyNeeds = GUILayoutUtility.GetLastRect().height + 6f; // the last button's margin
            GUILayout.EndScrollView();
            if (!drawn) return;
            bodyShown = GUILayoutUtility.GetLastRect().height;
            if (!showFocus) return;
            showFocus = false;
            foreach (var i in drawing)
            {
                if (i.id != focus || !i.inPage) continue;
                if (i.top < scroll.y + 24f) scroll.y = Mathf.Max(0f, i.top - 24f); // with a bit of what's above it
                else if (i.bottom > scroll.y + bodyShown - 8f) scroll.y = i.bottom - bodyShown + 8f;
            }
        }

        public static void EndPage()
        {
            GUILayout.EndArea();
            if (Event.current.type != EventType.Repaint) return;
            float h = Mathf.Min(pageHeight, H - 20f);
            pageHeight = Mathf.Max(80f, Mathf.Ceil(h - bodyShown + bodyNeeds));
        }

        /// <summary>Nothing is on screen, so there is nothing to choose.</summary>
        public static void None() => items.Clear();

        /// <summary>Next time a button with this text shows up, highlight it.</summary>
        public static void Want(string text) => want = text;

        public static string Focused
        {
            get
            {
                foreach (var i in items) if (i.id == focus) return i.text;
                return "-";
            }
        }

        /// <summary>Call first in Update: does what was clicked, then moves the highlight.</summary>
        public static void Tick()
        {
            if (pending.Count > 0)
            {
                var todo = pending.ToArray();
                pending.Clear();
                foreach (var a in todo) a();
                return;
            }
            if (!Pad || items.Count == 0) return;
            if (Scrolls) scroll.y = Mathf.Clamp(scroll.y - Controls.Scroll * 600f * Time.unscaledDeltaTime, 0f, Mathf.Max(0f, bodyNeeds - bodyShown));

            int at = items.FindIndex(i => i.id == focus);
            if (want != null)
            {
                int w = items.FindIndex(i => i.text == want);
                if (w >= 0) { at = w; want = null; }
            }
            if (at < 0) at = items.FindIndex(i => i.enabled); // a new panel: start at the first thing that works
            if (at < 0) at = 0;

            var step = Controls.MenuStep;
            if (step.x != 0 && items[at].nudge != null) items[at].nudge(step.x);
            else if (step != Vector2Int.zero)
            {
                int next = Nearest(items[at].rect, step);
                if (next >= 0 && next != at)
                {
                    at = next;
                    if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.18f, 1.4f);
                }
            }
            if (focus != items[at].id) showFocus = true;
            focus = items[at].id;

            if (!Controls.Down(Act.Select)) return;
            Controls.Eat();
            if (items[at].enabled) items[at].press?.Invoke();
        }

        /// <summary>The closest control in that direction, or round to the far end if there is none.</summary>
        static int Nearest(Rect from, Vector2Int step)
        {
            int best = -1, far = -1;
            float bestScore = float.MaxValue, farScore = float.MaxValue;
            for (int i = 0; i < items.Count; i++)
            {
                if (!items[i].enabled) continue; // skip what can't be pressed
                var r = items[i].rect;
                bool sideways = step.x != 0;
                float along = sideways ? (r.center.x - from.center.x) * step.x : (from.center.y - r.center.y) * step.y;
                float gap = sideways ? Mathf.Max(0f, Mathf.Max(r.yMin - from.yMax, from.yMin - r.yMax)) : Mathf.Max(0f, Mathf.Max(r.xMin - from.xMax, from.xMin - r.xMax));
                float off = sideways ? Mathf.Abs(r.center.y - from.center.y) : Mathf.Abs(r.center.x - from.center.x);
                float score = along + gap * 3f + off * 0.05f;
                if (along > 4f) { if (score < bestScore && (!sideways || gap <= 0f)) { bestScore = score; best = i; } }
                else if (!sideways && along < -4f && along + off * 0.05f < farScore) { farScore = along + off * 0.05f; far = i; }
            }
            return best >= 0 ? best : far;
        }

        // ---------- Controls ----------

        /// <summary>A different panel is opening: start at its first button, not wherever the last one left off.</summary>
        public static void Restart() => focus = -1;

        static int Id(int line)
        {
            seen.TryGetValue(line, out int n);
            seen[line] = n + 1;
            return line * 100 + n;
        }

        /// <summary>The control drawn last is the one the controller's highlight is on.</summary>
        public static bool OnIt { get; private set; }

        static void Note(int id, string text, Rect r, Action press, Action<int> nudge = null)
        {
            OnIt = Pad && id == focus;
            if (Event.current.type != EventType.Repaint) return;
            drawing.Add(new Item { id = id, text = text, rect = ToScreen(r), enabled = GUI.enabled, press = press, nudge = nudge, inPage = inPage, top = r.yMin, bottom = r.yMax });
        }

        static GUIStyle Look(int id)
        {
            var s = GUI.skin.button;
            if (!Pad) return s;
            if (quiet == null)
            {
                // The mouse pointer is hidden but still somewhere, so it must not light things up.
                quiet = new GUIStyle(s);
                quiet.hover.background = quiet.focused.background = s.normal.background;
                chosen = new GUIStyle(s);
                chosen.normal.background = s.hover.background;
            }
            var look = id == focus ? chosen : quiet;
            look.fontSize = s.fontSize;
            return look;
        }

        static GUILayoutOption[] Options(float width, float height)
        {
            if (width > 0f && height > 0f) return new[] { GUILayout.Width(width), GUILayout.Height(height) };
            if (width > 0f) return new[] { GUILayout.Width(width) };
            return height > 0f ? new[] { GUILayout.Height(height) } : Array.Empty<GUILayoutOption>();
        }

        public static void Button(string text, Action press, float height = 0f, float width = 0f, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            if (GUILayout.Button(text, Look(id), Options(width, height))) pending.Add(press);
            Note(id, text, GUILayoutUtility.GetLastRect(), press);
        }

        public static void Button(Rect r, string text, Action press, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            if (GUI.Button(r, text, Look(id))) pending.Add(press);
            Note(id, text, r, press);
        }

        /// <summary>How the chosen one of a few options looks. GameUI sets it.</summary>
        public static GUIStyle Picked;

        /// <summary>A row of buttons to pick one from.</summary>
        public static void Pick(string[] names, int at, Action<int> set, float height, [CallerLineNumber] int line = 0)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < names.Length; i++)
            {
                int id = Id(line), which = i;
                if (GUILayout.Button(names[i], i == at ? Picked : Look(id), GUILayout.Height(height))) pending.Add(() => set(which));
                Note(id, names[i], GUILayoutUtility.GetLastRect(), () => set(which));
            }
            GUILayout.EndHorizontal();
        }

        /// <summary>A value with an arrow on each side. With a controller: left and right.</summary>
        public static void Stepper(string text, Action<int> step, float height, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<", Look(id), GUILayout.Width(34f), GUILayout.Height(height))) pending.Add(() => step(-1));
            GUILayout.Label(text, Middle, GUILayout.Height(height));
            if (GUILayout.Button(">", Look(id), GUILayout.Width(34f), GUILayout.Height(height))) pending.Add(() => step(1));
            GUILayout.EndHorizontal();
            Note(id, text, GUILayoutUtility.GetLastRect(), null, step);
        }

        static GUIStyle middle;
        static GUIStyle Middle => middle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        public static void Toggle(string text, bool value, Action<bool> set, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            if (GUILayout.Toggle(value, " " + text) != value) pending.Add(() => set(!value));
            Note(id, text, GUILayoutUtility.GetLastRect(), () => set(!value));
        }

        public static void Slider(string text, float value, float min, float max, float step, Action<float> set, GUIStyle label, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            GUILayout.BeginVertical();
            GUILayout.Label(text, label);
            float moved = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndVertical();
            if (!Mathf.Approximately(moved, value)) set(moved);
            Note(id, text, GUILayoutUtility.GetLastRect(), null, d => set(Mathf.Clamp(Mathf.Round(value / step + d) * step, min, max)));
        }

        /// <summary>A text box. With a controller, choosing it opens the on-screen keyboard.</summary>
        public static void Field(string name, string value, int longest, bool numbersOnly, Action<string> set, float width = 0f, [CallerLineNumber] int line = 0)
        {
            int id = Id(line);
            string typed = GUILayout.TextField(value, longest, Options(width, 0f));
            if (typed != value) set(typed);
            Note(id, name, GUILayoutUtility.GetLastRect(), () =>
            {
                keysFor = name;
                keysText = value;
                keysLongest = longest;
                keysNumbers = numbersOnly;
                keysSet = set;
                keysReturn = id;
                Want(numbersOnly ? "1" : "Q");
            });
        }

        // ---------- On-screen keyboard ----------

        static string keysFor, keysText;
        static int keysLongest, keysReturn;
        static bool keysNumbers, keysSmall;
        static Action<string> keysSet;

        public static bool KeysOpen => keysFor != null;

        public static void CloseKeys()
        {
            if (keysFor == null) return;
            keysFor = null;
            focus = keysReturn;
        }

        public static void EraseKey() => Type(keysText.Length > 0 ? keysText.Substring(0, keysText.Length - 1) : "");

        static void Type(string s)
        {
            if (s.Length > keysLongest) return;
            keysText = s;
            keysSet(s);
        }

        /// <summary>Draw this last: while it's open it is the only thing the highlight can reach.</summary>
        public static void DrawKeys(GUIStyle title, GUIStyle small)
        {
            if (keysFor == null) return;
            if (!Pad) { keysFor = null; return; } // there's a real keyboard after all
            if (Event.current.type == EventType.Repaint) drawing.Clear();

            string[] rows = keysNumbers ? new[] { "1234567890." } : new[] { "1234567890", "QWERTYUIOP", "ASDFGHJKL.", "ZXCVBNM-'!" };
            const float key = 46f, gap = 5f;
            float w = rows[0].Length * (key + gap) + 40f, h = 132f + rows.Length * (key + gap);
            var box = new Rect(W / 2f - w / 2f, H - h - Mathf.Min(24f, (H - h) / 2f), w, h);
            GUI.Box(box, GUIContent.none);
            GUI.Label(new Rect(box.x + 20f, box.y + 10f, w - 40f, 26f), $"{keysFor}:  {keysText}_", title);
            float y = box.y + 44f;
            foreach (var row in rows)
            {
                for (int i = 0; i < row.Length; i++)
                {
                    string c = keysSmall ? row[i].ToString().ToLowerInvariant() : row[i].ToString();
                    Button(new Rect(box.x + 20f + i * (key + gap), y, key, key), c, () => Type(keysText + c));
                }
                y += key + gap;
            }
            float x = box.x + 20f;
            if (!keysNumbers)
            {
                Button(new Rect(x, y, 110f, 40f), keysSmall ? "Capitals" : "Small letters", () => { keysSmall = !keysSmall; });
                Button(new Rect(x + 116f, y, 90f, 40f), "Space", () => Type(keysText + " "));
                x += 212f;
            }
            Button(new Rect(x, y, 90f, 40f), "Erase", EraseKey);
            Button(new Rect(x + 96f, y, 90f, 40f), "Done", CloseKeys);
            Glyphs.Line(new Rect(box.x + 20f, box.yMax - 28f, w - 40f, 22f), "{select} type   {erase} erase   {back} done", small);
        }

        // ---------- Looks ----------

        static void Outline(Rect r)
        {
            if (line == null) line = Texture2D.whiteTexture;
            var old = GUI.color;
            GUI.color = new Color(1f, 0.93f, 0.72f, 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 5f));
            r = new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), line);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), line);
            GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), line);
            GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), line);
            GUI.color = old;
        }
    }

    /// <summary>
    /// Button symbols drawn into a line of text: "{use} Take the fuse" shows a blue X on an Xbox controller, a pink
    /// square on a PlayStation one and [E] on a keyboard. All drawn in code.
    /// </summary>
    public static class Glyphs
    {
        static readonly Dictionary<Act, Texture2D> shapes = new Dictionary<Act, Texture2D>();
        static Texture2D disc, pill;
        static GUIStyle letter;

        static readonly Color Plate = new Color(0.13f, 0.14f, 0.17f), Cream = new Color(0.95f, 0.91f, 0.8f);

        static bool IsFace(Act a) => a == Act.Use || a == Act.Erase || a == Act.Jump || a == Act.Select || a == Act.Back || a == Act.Talk;

        static Color Tint(Act a, bool ps)
        {
            switch (a)
            {
                case Act.Jump: case Act.Select: return ps ? new Color(0.55f, 0.7f, 1f) : new Color(0.45f, 0.85f, 0.4f);
                case Act.Back: return ps ? new Color(1f, 0.45f, 0.42f) : new Color(1f, 0.42f, 0.36f);
                case Act.Talk: return ps ? new Color(0.35f, 0.85f, 0.72f) : new Color(1f, 0.8f, 0.25f);
                default: return ps ? new Color(1f, 0.6f, 0.85f) : new Color(0.4f, 0.68f, 1f);
            }
        }

        /// <summary>Draws a line, or only measures it. Returns its width.</summary>
        public static float Line(Rect r, string text, GUIStyle style, bool draw = true)
        {
            var anchor = style.alignment;
            bool wrapped = style.wordWrap;
            if (!Controls.PadActive)
            {
                // Keys stay as plain words: [E]  Take the fuse
                text = Bracketed(text);
                if (style.alignment == TextAnchor.UpperCenter) style.alignment = TextAnchor.UpperLeft;
                style.wordWrap = false;
                var clip = style.clipping;
                style.clipping = TextClipping.Overflow;
                if (draw) GUI.Label(r, text, style);
                style.clipping = clip;
                float wide = style.CalcSize(new GUIContent(text)).x;
                style.alignment = anchor;
                style.wordWrap = wrapped;
                return wide;
            }
            Prepare();
            style.alignment = TextAnchor.MiddleLeft;
            style.wordWrap = false;
            float x = r.x, size = Mathf.Round(style.fontSize * 1.55f);
            int at = 0;
            while (at < text.Length)
            {
                int open = text.IndexOf('{', at);
                if (open < 0) open = text.Length;
                if (open > at)
                {
                    var bit = new GUIContent(text.Substring(at, open - at));
                    float w = style.CalcSize(bit).x - style.padding.horizontal;
                    // Trailing spaces count too
                    int spaces = 0;
                    while (open - 1 - spaces >= at && text[open - 1 - spaces] == ' ') spaces++;
                    if (draw) GUI.Label(new Rect(x - style.padding.left, r.y, w + 40f, r.height), bit, style);
                    x += w;
                    at = open;
                    continue;
                }
                int close = text.IndexOf('}', at);
                if (close > 0 && Controls.Token(text.Substring(at, close - at + 1), out var act)) x += Symbol(act, x, r.center.y, size, draw) + 5f;
                at = close < 0 ? text.Length : close + 1;
                while (at < text.Length && text[at] == ' ' && at + 1 < text.Length && text[at + 1] == ' ') at++; // the symbol brings its own gap
            }
            style.alignment = anchor;
            style.wordWrap = wrapped;
            return x - r.x;
        }

        static string Bracketed(string s)
        {
            for (int open = s.IndexOf('{'); open >= 0; open = s.IndexOf('{'))
            {
                int close = s.IndexOf('}', open);
                if (close < 0 || !Controls.Token(s.Substring(open, close - open + 1), out var a)) return s;
                s = s.Substring(0, open) + "[" + Controls.Short(a) + "]" + s.Substring(close + 1);
            }
            return s;
        }

        static float Symbol(Act a, float x, float middle, float size, bool draw)
        {
            bool ps = Controls.Names == ButtonNames.PlayStation;
            var old = GUI.color;
            float fade = old.a, width = size;
            if (IsFace(a))
            {
                if (!draw) return width;
                var r = new Rect(x, middle - size / 2f, size, size);
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.DrawTexture(r, disc);
                var tint = Controls.Names == ButtonNames.Steam ? Cream : Tint(a, ps);
                GUI.color = new Color(tint.r, tint.g, tint.b, fade);
                if (ps) GUI.DrawTexture(r, shapes[a == Act.Jump ? Act.Select : a == Act.Erase ? Act.Use : a]);
                else
                {
                    letter.fontSize = Mathf.RoundToInt(size * 0.62f);
                    GUI.Label(r, Controls.Name(a), letter);
                }
            }
            else
            {
                string name = Controls.Short(a);
                letter.fontSize = Mathf.RoundToInt(size * 0.52f);
                width = Mathf.Max(size * 1.3f, letter.CalcSize(new GUIContent(name)).x + size * 0.6f);
                if (!draw) return width;
                var r = new Rect(x, middle - size * 0.44f, width, size * 0.88f);
                GUI.color = new Color(Plate.r, Plate.g, Plate.b, fade);
                GUI.DrawTexture(r, pill, ScaleMode.StretchToFill, true, 0f, new Color(0.42f, 0.42f, 0.44f, fade), 0f, 5f);
                GUI.DrawTexture(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), pill, ScaleMode.StretchToFill, true, 0f, new Color(Plate.r, Plate.g, Plate.b, fade), 0f, 4f);
                GUI.color = new Color(Cream.r, Cream.g, Cream.b, fade);
                GUI.Label(r, name, letter);
            }
            GUI.color = old;
            return width;
        }

        static void Prepare()
        {
            if (disc != null) return;
            pill = Texture2D.whiteTexture;
            letter = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset(), clipping = TextClipping.Overflow };
            letter.normal.textColor = letter.hover.textColor = Color.white;
            disc = Draw(p =>
            {
                float d = p.magnitude;
                float a = Mathf.Clamp01((0.98f - d) * 32f);
                var c = d > 0.88f ? new Color(0.42f, 0.42f, 0.44f) : Plate;
                return new Color(c.r, c.g, c.b, a);
            });
            Color Ink(float d) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - (Mathf.Abs(d) - 0.075f) * 32f)); // d: distance to the line
            shapes[Act.Select] = Draw(p =>
            {
                float u = Mathf.Abs(p.x), v = Mathf.Abs(p.y); // two crossed strokes
                float along = (u + v) * 0.7071f, off = Mathf.Abs(u - v) * 0.7071f;
                return Ink(along > 0.58f ? new Vector2(off, along - 0.58f).magnitude : off);
            });
            shapes[Act.Back] = Draw(p => Ink(p.magnitude - 0.5f));
            shapes[Act.Talk] = Draw(p =>
            {
                float d = Mathf.Max(-p.y - 0.36f, Mathf.Abs(p.x) * 0.866f + p.y * 0.5f - 0.3f); // a triangle, pointing up
                return Ink(d);
            });
            shapes[Act.Use] = Draw(p => Ink(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.43f));
        }

        static Texture2D Draw(Func<Vector2, Color> at)
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                t.SetPixel(x, y, at(new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f)));
            t.Apply();
            return t;
        }
    }
}
