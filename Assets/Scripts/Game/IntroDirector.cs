using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// The opening story: a handful of camera moves around the real first station with typed captions.
    /// Plays when you start a new game. Click or Space moves on, Esc skips. To change the story, edit
    /// Shots below.
    /// </summary>
    public class IntroDirector : MonoBehaviour
    {
        class Shot
        {
            public Vector3 from, to, lookFrom, lookTo;
            public float fov = 60f;
            public string[] lines;
            public Action<IntroDirector, float> act; // called every frame with seconds since the shot began
        }

        static readonly Shot[] Shots =
        {
            // The big window in the bay
            new Shot { from = V(1.5f, 4.6f, -1f), to = V(0.6f, 5.2f, 0.6f), lookFrom = V(-2.2f, 6.9f, 10f), lookTo = V(-2.2f, 6.9f, 10f), fov = 58f,
                lines = new[] { "In the year 2974, humanity finally reached the stars.", "Within a week, the stars needed a wash." } },

            // You
            new Shot { from = V(0.35f, 1.5f, -7.4f), to = V(0.75f, 1.55f, -6.6f), lookFrom = V(1.5f, 1.3f, -4.6f), lookTo = V(1.5f, 1.42f, -4.6f), fov = 44f,
                lines = new[] { "You studied for six years to become a starship captain.", "Then you spilled soup on the examiner, so now you are a janitor." },
                act = (d, t) => d.rookie.wave = t > 6f ? 1f : 0f },

            // The ship
            new Shot { from = V(-4.4f, 2.3f, -5.2f), to = V(-3.2f, 1.9f, -5.0f), lookFrom = V(0f, 1.1f, 0f), lookTo = V(0f, 1.2f, 0f), fov = 56f,
                lines = new[] { "The good news is that every janitor gets a free spaceship.", "The bad news is that this is the spaceship." } },

            // The whole filthy bay
            new Shot { from = V(-8.8f, 4.5f, -8.8f), to = V(-7.2f, 3.6f, -7.6f), lookFrom = V(2f, 1.8f, 2f), lookTo = V(2f, 1.6f, 1f), fov = 74f,
                lines = new[] { "It broke down here, on a station nobody has cleaned for forty-three years.", "The crew did have a cleaning rota. We are fairly sure it is under the dirt." } },

            // Canteen
            new Shot { from = V(-1.4f, 2.5f, 14.4f), to = V(-2.4f, 2.1f, 15.2f), lookFrom = V(-6.5f, 0.9f, 20f), lookTo = V(-6.8f, 0.9f, 20f), fov = 66f,
                lines = new[] { "This is the canteen. The food here was always a bit strange.", "They finally closed it when the soup learned how to open the fridge." } },

            // The crate that hums
            new Shot { from = V(4.1f, 1.25f, -6.6f), to = V(5.2f, 0.8f, -4.9f), lookFrom = V(5.6f, 1.25f, -3f), lookTo = V(5.6f, 0.85f, -3f), fov = 50f,
                lines = new[] { "Please do not open this crate. It started humming on Tuesday.", "By Wednesday it was taking requests." },
                act = (d, t) => d.Shake(t) },

            // Generator
            new Shot { from = V(8.2f, 2.2f, 14.4f), to = V(8.8f, 1.9f, 15.4f), lookFrom = V(12.4f, 1.1f, 19.4f), lookTo = V(12.4f, 1.1f, 19.6f), fov = 62f,
                lines = new[] { "The power is off, because somebody borrowed the generator's fuses.", "They used them to hold a door open. The door has since been stolen." } },

            // The closet
            new Shot { from = V(12.6f, 1.7f, 13f), to = V(12.35f, 1.65f, 12.2f), lookFrom = V(12.1f, 1.55f, 10f), lookTo = V(12.1f, 1.6f, 9f), fov = 46f,
                lines = new[] { "Your water gun is in the janitor's closet, behind an electric lock.", "The lock only opens when the power is on, and that makes the fuses your problem." } },

            // Off you go
            new Shot { from = V(0.9f, 0.55f, -6.5f), to = V(0.55f, 0.75f, -6.8f), lookFrom = V(1.5f, 1.35f, -4.6f), lookTo = V(1.55f, 1.4f, -4.6f), fov = 50f,
                lines = new[] { "So here is the plan. You turn on the power, and then you clean the station.", "Cleaning pays for the ship, and the ship will take you somewhere nicer to clean." },
                act = (d, t) => { d.rookie.wave = t > 1f && t < 4f ? 1f : 0f; d.rookie.pitch = -8f; } },
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public Camera stage;
        public JanitorRig rookie;
        public Transform humCrate;

        public bool Playing { get; private set; }

        const float TypeSpeed = 34f, Fade = 0.35f, CardSeconds = 3.4f;

        Action finished;
        int shot, line, blips;
        float shotTime, lineTime, camTime, black, cardTime;
        bool leaving;
        Vector3 crateHome, stageHome;
        Quaternion stageHomeRot;
        float stageFov;
        AudioSource music;
        GUIStyle caption, hint, card, cardSmall;

        public void Play(Action onFinished)
        {
            if (Playing) return;
            finished = onFinished;
            Playing = true;
            stageHome = stage.transform.position;
            stageHomeRot = stage.transform.rotation;
            stageFov = stage.fieldOfView;
            crateHome = humCrate.localPosition;
            cardTime = -1f;
            black = 1f;
            Begin(0);

            if (music == null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.loop = true;
                music.spatialBlend = 0f;
                music.volume = 0.32f;
            }
            music.clip = ProceduralAudio.LiftMusic;
            music.Play();
        }

        void Begin(int i)
        {
            shot = i;
            line = 0;
            lineTime = shotTime = camTime = 0f;
            blips = 0;
            leaving = false;
            Rest();
        }

        /// <summary>Puts the actors back the way they stand on the title screen.</summary>
        void Rest()
        {
            rookie.wave = 0f;
            rookie.spraying = false;
            rookie.pitch = 0f;
            humCrate.localPosition = crateHome;
        }

        void Shake(float t)
        {
            float k = Mathf.PerlinNoise(t * 1.3f, 0.5f) > 0.5f ? 0.012f : 0.003f;
            humCrate.localPosition = crateHome + new Vector3(Mathf.Sin(t * 41f), Mathf.Abs(Mathf.Sin(t * 33f)) * 0.7f, 0f) * k;
        }

        void Update()
        {
            if (!Playing) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.1f) dt = 0.1f;

            if (Controls.Down(Act.Menu)) { Controls.Eat(); End(); return; }
            bool next = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || Controls.Down(Act.Select);

            if (cardTime >= 0f)
            {
                cardTime += dt;
                if (cardTime > CardSeconds || next && cardTime > 0.5f) End();
                return;
            }

            var s = Shots[shot];
            shotTime += dt;
            camTime += dt;
            black = Mathf.MoveTowards(black, leaving ? 1f : 0f, dt / Fade);
            s.act?.Invoke(this, shotTime);

            // Slow push that never quite stops, however long you take to read.
            float k = 1f - Mathf.Exp(-camTime * 0.22f);
            stage.transform.position = Vector3.Lerp(s.from, s.to, k);
            stage.transform.LookAt(Vector3.Lerp(s.lookFrom, s.lookTo, k));
            stage.fieldOfView = s.fov;

            if (leaving)
            {
                if (black >= 1f)
                {
                    if (shot + 1 < Shots.Length) Begin(shot + 1);
                    else
                    {
                        cardTime = 0f;
                        Rest();
                        music.Stop();
                        if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Fanfare, 0.9f);
                    }
                }
                return;
            }

            lineTime += dt;
            string text = s.lines[line];
            int shown = Mathf.Min(text.Length, Mathf.FloorToInt(lineTime * TypeSpeed));
            if (shown / 3 > blips && shown < text.Length)
            {
                blips = shown / 3;
                if (JuiceDirector.Instance != null && char.IsLetter(text[shown]))
                    JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.22f, 0.85f + (text[shown] % 9) * 0.045f);
            }
            bool typed = shown >= text.Length;
            float hold = 1.3f + text.Length * 0.022f;
            if (next && !typed) lineTime = text.Length / TypeSpeed;
            else if (next || lineTime > text.Length / TypeSpeed + hold)
            {
                if (line + 1 < s.lines.Length) { line++; lineTime = 0f; blips = 0; }
                else leaving = true;
            }
        }

        void End()
        {
            Playing = false;
            Rest();
            music.Stop();
            stage.transform.SetPositionAndRotation(stageHome, stageHomeRot);
            stage.fieldOfView = stageFov;
            var done = finished;
            finished = null;
            done?.Invoke();
        }

        void OnGUI()
        {
            if (!Playing) return;
            GUI.depth = -10;
            float w = Screen.width, h = Screen.height, scale = Mathf.Max(0.4f, Mathf.Min(h / 720f, w / 1100f)), reading = scale * Mathf.Clamp(GameSettings.TextSize, 0.85f, 1.5f);
            if (caption == null)
            {
                caption = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
                hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
                card = new GUIStyle(caption) { wordWrap = false };
                cardSmall = new GUIStyle(caption);
            }
            caption.fontSize = Mathf.RoundToInt(25 * reading);
            hint.fontSize = Mathf.RoundToInt(12 * reading);
            card.fontSize = Mathf.RoundToInt(64 * scale);
            cardSmall.fontSize = Mathf.RoundToInt(20 * reading);

            float bar = Mathf.Max(h * 0.15f, 108f * reading);
            Fill(new Rect(0, 0, w, h * 0.07f), new Color(0.04f, 0.045f, 0.06f, 1f));
            Fill(new Rect(0, h - bar, w, bar), new Color(0.04f, 0.045f, 0.06f, 1f));
            // The station's three stripes along the caption bar
            Fill(new Rect(0, h - bar - 9 * scale, w, 3 * scale), new Color(0.87f, 0.36f, 0.12f));
            Fill(new Rect(0, h - bar - 6 * scale, w, 3 * scale), new Color(0.94f, 0.69f, 0.17f));
            Fill(new Rect(0, h - bar - 3 * scale, w, 3 * scale), new Color(0.09f, 0.45f, 0.46f));
            Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.03f, cardTime >= 0f ? 1f : black));

            var cream = new Color(0.95f, 0.91f, 0.8f);
            if (cardTime >= 0f)
            {
                float a = Mathf.Clamp01(cardTime * 3f) * Mathf.Clamp01((CardSeconds - cardTime) * 2f);
                for (int i = 0; i < 3; i++)
                {
                    float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cardTime * 1.6f - i * 0.15f)) * w;
                    var c = i == 0 ? new Color(0.87f, 0.36f, 0.12f) : i == 1 ? new Color(0.94f, 0.69f, 0.17f) : new Color(0.09f, 0.45f, 0.46f);
                    c.a = a;
                    Fill(new Rect(0, h * 0.62f + i * 13 * scale, grow, 10 * scale), c);
                }
                Text(new Rect(0, h * 0.34f, w, 90 * scale), "ORBITAL JANITORS", card, new Color(cream.r, cream.g, cream.b, a));
                Text(new Rect(0, h * 0.34f + 92 * scale, w, 34 * reading), "No job too spacey.", cardSmall, new Color(0.94f, 0.69f, 0.17f, a));
                return;
            }

            string text = Shots[shot].lines[line];
            int shown = leaving ? text.Length : Mathf.Min(text.Length, Mathf.FloorToInt(lineTime * TypeSpeed));
            // Lay the whole line out from the start (rest transparent) so words don't jump about.
            caption.richText = true;
            string typing = shown >= text.Length ? text : text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
            Text(new Rect(w * 0.08f, h - bar, w * 0.84f, bar - 22f * reading), typing, caption, new Color(cream.r, cream.g, cream.b, 1f - black));
            if (Controls.PadActive)
            {
                const string keys = "{select} next     {menu} skip the story";
                hint.normal.textColor = Color.white;
                var was = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
                float kw = Glyphs.Line(new Rect(0, 0, w, 20), keys, hint, false);
                Glyphs.Line(new Rect(w - kw - 14 * reading, h - 26 * reading, kw, 20 * reading), keys, hint);
                GUI.color = was;
            }
            else Text(new Rect(0, h - 24 * reading, w - 14 * reading, 20 * reading), "Click or Space: next     Esc: skip the story", hint, new Color(1f, 1f, 1f, 0.45f));
        }

        static void Text(Rect r, string s, GUIStyle style, Color c)
        {
            style.normal.textColor = style.hover.textColor = Color.white;
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(r, s, style);
            GUI.color = old;
        }

        static void Fill(Rect r, Color c)
        {
            if (c.a <= 0f) return;
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Test hook (AutoTest): jump to one shot's last line, fully typed.</summary>
        public void DevShow(int i)
        {
            if (i >= Shots.Length) { shot = Shots.Length - 1; line = 0; leaving = true; black = 1f; return; }
            Begin(i);
            black = 0f;
            line = Shots[i].lines.Length - 1;
            lineTime = Shots[i].lines[line].Length / TypeSpeed;
            shotTime = camTime = 5f;
        }

        public static int ShotCount => Shots.Length;
    }
}
