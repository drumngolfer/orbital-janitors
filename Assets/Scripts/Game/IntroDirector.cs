using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Tells the stories: the opening when you start a new game, and one for every trip to another station.
    /// A story is a handful of camera moves with typed captions. Click or Space moves on, Esc skips. To change
    /// a story, edit Stories.cs. Trips are filmed on the FlightSet, or in the station you have just reached.
    /// </summary>
    public partial class IntroDirector : MonoBehaviour
    {
        public Camera stage;
        public JanitorRig rookie;
        public Transform humCrate;
        public FlightSet flight;

        public bool Playing { get; private set; }
        /// <summary>A story is on somewhere, so nothing should go wrong meanwhile.</summary>
        public static bool Busy { get; private set; }

        const float TypeSpeed = 34f, Fade = 0.35f, CardSeconds = 3.4f;

        Shot[] shots = Opening;
        Action finished;
        int shot, line, blips, destination;
        float shotTime, lineTime, camTime, black, cardTime, crashed;
        bool leaving, trip, ready;
        Vector3 crateHome, stageHome;
        Quaternion stageHomeRot;
        float stageFov, stageNear;
        AudioSource music;
        GUIStyle caption, hint, card, cardSmall;
        StuntShip stunt;
        readonly HashSet<int> happened = new HashSet<int>();

        // ---------- Starting and stopping ----------

        /// <summary>The opening story, from the title screen.</summary>
        public void Play(Action onFinished)
        {
            if (Playing) return;
            trip = false;
            Tell(Opening, onFinished, ProceduralAudio.LiftMusic, 0.32f);
        }

        /// <summary>
        /// The ship is on its way: the whole story the first time, and one quick shot after that. The station
        /// changes while the screen is still black, so the ship is copied right away.
        /// </summary>
        public void PlayTrip(int from, int to, bool first, Action onFinished)
        {
            var me = JanitorPlayer.Local;
            if (Playing && trip) { finished = null; End(); } // somebody skipped, looked round and flew on already
            if (Playing || flight == null || me == null) { onFinished?.Invoke(); return; }
            trip = true;
            destination = to;
            flight.gameObject.SetActive(true);
            flight.Show(-2);
            stunt = StuntShip.Double(StationRoot.All[from].ship, flight.flames, flight.transform);
            MenuCamera.Lend(true);
            me.playerCamera.enabled = false;
            rookie.gameObject.SetActive(true);
            rookie.Carry(-1);
            rookie.SetLook(GameSettings.Look);
            rookie.Dress(GameSettings.Costume, me.Tint);
            Tell(first && First[to] != null ? First[to] : Back[to], onFinished, ProceduralAudio.RoadMusic, 0.3f);
        }

        void Tell(Shot[] story, Action onFinished, AudioClip song, float volume)
        {
            shots = story;
            finished = onFinished;
            Playing = Busy = true;
            stageHome = stage.transform.position;
            stageHomeRot = stage.transform.rotation;
            stageFov = stage.fieldOfView;
            stageNear = stage.nearClipPlane;
            crateHome = humCrate.localPosition;
            cardTime = -1f;
            Begin(0);
            black = trip ? 2f : 1f; // a moment longer in the dark while the station changes

            if (music == null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.loop = true;
                music.spatialBlend = 0f;
            }
            music.volume = volume;
            music.clip = song;
            music.Play();
        }

        void Begin(int i)
        {
            shot = i;
            line = 0;
            lineTime = shotTime = camTime = crashed = 0f;
            blips = 0;
            leaving = false;
            happened.Clear();
            Rest();
            if (CanFilm) SetScene();
        }

        /// <summary>A shot in the station has to wait until the station is there.</summary>
        bool CanFilm => !trip || shots[shot].at == At.Space || StationRoot.Current.index == destination;

        void SetScene()
        {
            ready = true;
            var s = shots[shot];
            stage.nearClipPlane = trip ? s.near : stageNear;
            if (trip && s.at == At.Station) StationRoot.Current.Relight();
            s.begin?.Invoke(this);
        }

        /// <summary>Puts the actors back the way they stand on the title screen.</summary>
        void Rest()
        {
            ready = false;
            rookie.wave = rookie.reach = 0f;
            rookie.spraying = false;
            rookie.pitch = 0f;
            humCrate.localPosition = crateHome;
            if (!trip) return;
            rookie.gameObject.SetActive(false);
            stunt.gameObject.SetActive(true);
            stunt.thrust = 0f;
            stunt.transform.localPosition = V(0f, -400f, 0f);
        }

        void End()
        {
            Playing = Busy = false;
            Rest();
            music.Stop();
            stage.transform.SetPositionAndRotation(stageHome, stageHomeRot);
            stage.fieldOfView = stageFov;
            stage.nearClipPlane = stageNear;
            if (trip)
            {
                trip = false;
                Destroy(stunt.gameObject);
                flight.Show(-2);
                flight.gameObject.SetActive(false);
                JanitorPlayer.Offstage(false);
                ShowPad(true);
                StationRoot.Current.Relight();
                MenuCamera.Lend(false);
                if (JanitorPlayer.Local != null) JanitorPlayer.Local.playerCamera.enabled = true;
                else // the game ended while the story was on, so the title screen wants its camera and its rookie
                {
                    MenuCamera.Show(true);
                    MenuCamera.Place();
                    finished = null;
                }
            }
            var then = finished;
            finished = null;
            then?.Invoke();
        }

        // ---------- What the shots can do ----------

        void Shake(float t)
        {
            float k = Mathf.PerlinNoise(t * 1.3f, 0.5f) > 0.5f ? 0.012f : 0.003f;
            humCrate.localPosition = crateHome + new Vector3(Mathf.Sin(t * 41f), Mathf.Abs(Mathf.Sin(t * 33f)) * 0.7f, 0f) * k;
        }

        /// <summary>From a place on the film set to a place in the world.</summary>
        Vector3 Space(Vector3 p) => flight.transform.TransformPoint(p);

        /// <summary>Seconds since the second line began, or -1 while it hasn't.</summary>
        float SecondLine => line > 0 ? lineTime : -1f;

        void Sound(AudioClip clip, float volume, float pitch = 1f)
        {
            if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(clip, volume, pitch);
        }

        /// <summary>Does something once in this shot, as soon as `t` gets to `when`.</summary>
        void Once(int id, float t, float when, Action what)
        {
            if (t >= when && happened.Add(id)) what();
        }

        void Fly(Vector3 at, Vector3 way, float bank, float thrust = 1f)
        {
            stunt.transform.localPosition = at;
            stunt.transform.localRotation = Quaternion.LookRotation(way, Vector3.up) * Quaternion.Euler(0f, 0f, bank);
            stunt.thrust = thrust;
        }

        /// <summary>A piece comes off the ship and drifts away, turning over and over.</summary>
        void Fall(int which, float t, Vector3 offset, Vector3 drift, Vector3 spin)
        {
            if (t < 0f) return;
            var s = flight.scraps[which];
            if (!s.gameObject.activeSelf)
            {
                s.gameObject.SetActive(true);
                s.localPosition = stunt.transform.localPosition + offset;
                s.localRotation = Quaternion.identity;
            }
            float slowing = Mathf.Exp(-t * 0.55f), dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            s.localPosition += drift * (slowing * dt);
            s.localRotation *= Quaternion.Euler(spin * ((0.35f + slowing) * dt));
        }

        void Quake(float t, float size)
        {
            if (t < 0f) return;
            float k = size * Mathf.Exp(-t * 3.5f);
            stage.transform.position += new Vector3(Mathf.PerlinNoise(t * 27f, 0f) - 0.5f, Mathf.PerlinNoise(t * 31f, 5f) - 0.5f, 0f) * (2f * k);
        }

        /// <summary>Sausages, in every direction.</summary>
        void Splat(float t)
        {
            for (int i = 0; i < flight.sausages.Length; i++)
            {
                var s = flight.sausages[i];
                s.gameObject.SetActive(t > 0f);
                if (t <= 0f) continue;
                float a = i * 2.4f + 0.7f, fast = 2.6f + i % 3 * 0.8f, up = 5.2f + i % 4 * 0.7f, land = up / 4.5f, k = Mathf.Min(t, land);
                s.localPosition = V(Mathf.Cos(a) * fast * k, 0.14f + up * k - 4.5f * k * k, 6f + Mathf.Sin(a) * fast * k);
                s.localRotation = t < land ? Quaternion.Euler(k * 400f + i * 40f, i * 77f, 90f) : Quaternion.Euler(0f, i * 77f, 90f);
            }
        }

        /// <summary>Into the pilot's seat.</summary>
        void Board(bool letter)
        {
            flight.Show(-1);
            flight.route.SetActive(!letter);
            flight.letter.SetActive(letter);
            stunt.gameObject.SetActive(false);
            rookie.gameObject.SetActive(true);
            rookie.transform.SetPositionAndRotation(flight.seat.position, flight.seat.rotation);
            rookie.reach = 1f;
        }

        void Drive(float t)
        {
            bool reading = flight.letter.activeSelf;
            stage.transform.position += Vector3.up * (0.006f * Mathf.Sin(t * 9f) * Mathf.PerlinNoise(t * 1.5f, 0.4f));
            flight.wheel.localRotation = Quaternion.Euler(-62f, 0f, 0f) * Quaternion.Euler(0f, Mathf.Sin(t * 1.3f) * 14f, 0f);
            rookie.reachAt = reading ? flight.letterHold.position : flight.wheel.TransformPoint(0.17f, 0.02f, 0f);
            rookie.pitch = reading && SecondLine < 0f ? 14f : 0f;
            rookie.wave = !reading && SecondLine > 0.8f ? 1f : 0f;
        }

        /// <summary>A shot in the station: nobody in the way, and the real ship on its pad or not there yet.</summary>
        void Clear(bool shipOnPad)
        {
            flight.Show(-2);
            JanitorPlayer.Offstage(true);
            ShowPad(shipOnPad);
            stunt.gameObject.SetActive(!shipOnPad);
        }

        void ShowPad(bool ship)
        {
            foreach (var r in StationRoot.All[destination].ship.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !ship;
        }

        // ---------- Every frame ----------

        void Update()
        {
            if (!Playing) return;
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.1f) dt = 0.1f;

            if (trip && JanitorPlayer.Local == null) { End(); return; }
            if (Controls.Down(Act.Menu)) { Controls.Eat(); End(); return; }
            bool next = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || Controls.Down(Act.Select);

            if (cardTime >= 0f)
            {
                cardTime += dt;
                if (cardTime > CardSeconds || next && cardTime > 0.5f) End();
                return;
            }

            if (!ready)
            {
                if (!CanFilm) return;
                SetScene();
            }
            black = Mathf.MoveTowards(black, leaving ? 1f : 0f, dt / Fade);
            if (black > 1f) return; // nothing has begun yet
            var s = shots[shot];
            shotTime += dt;
            camTime += dt;

            // Slow push that never quite stops, however long you take to read.
            float k = 1f - Mathf.Exp(-camTime * 0.22f);
            var origin = !trip ? null : s.at == At.Space ? flight.transform : StationRoot.Current.transform;
            Vector3 World(Vector3 p) => origin == null ? p : origin.TransformPoint(p);
            stage.transform.position = World(Vector3.Lerp(s.from, s.to, k));
            stage.transform.LookAt(World(Vector3.Lerp(s.lookFrom, s.lookTo, k)));
            stage.fieldOfView = s.fov;
            s.act?.Invoke(this, shotTime);

            if (leaving)
            {
                if (black >= 1f)
                {
                    if (shot + 1 < shots.Length) Begin(shot + 1);
                    else if (trip) End();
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
            float hold = 1.3f + text.Length * 0.022f + (line == s.lines.Length - 1 ? s.linger : 0f);
            if (next && !typed) lineTime = Mathf.Max(lineTime, text.Length / TypeSpeed);
            else if (next || lineTime > text.Length / TypeSpeed + hold)
            {
                if (line + 1 < s.lines.Length) { line++; lineTime = 0f; blips = 0; }
                else leaving = true;
            }
        }

        void LateUpdate()
        {
            if (!Playing || !trip || !ready || shots[shot].at != At.Space) return;
            // Out there it is neither as dark as a station without power nor as bright as one with it.
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.38f, 0.48f);
            RenderSettings.ambientEquatorColor = new Color(0.3f, 0.29f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.17f, 0.2f);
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

            float bar = Mathf.Max(h * 0.15f, 108f * reading), dark = ready ? Mathf.Clamp01(black) : 1f;
            Fill(new Rect(0, 0, w, h * 0.07f), new Color(0.04f, 0.045f, 0.06f, 1f));
            Fill(new Rect(0, h - bar, w, bar), new Color(0.04f, 0.045f, 0.06f, 1f));
            // The station's three stripes along the caption bar
            Fill(new Rect(0, h - bar - 9 * scale, w, 3 * scale), new Color(0.87f, 0.36f, 0.12f));
            Fill(new Rect(0, h - bar - 6 * scale, w, 3 * scale), new Color(0.94f, 0.69f, 0.17f));
            Fill(new Rect(0, h - bar - 3 * scale, w, 3 * scale), new Color(0.09f, 0.45f, 0.46f));
            Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.03f, cardTime >= 0f ? 1f : dark));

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

            string text = shots[shot].lines[line];
            int shown = leaving ? text.Length : Mathf.Min(text.Length, Mathf.FloorToInt(lineTime * TypeSpeed));
            // Lay the whole line out from the start (rest transparent) so words don't jump about.
            caption.richText = true;
            string typing = shown >= text.Length ? text : text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
            Text(new Rect(w * 0.08f, h - bar, w * 0.84f, bar - 22f * reading), typing, caption, new Color(cream.r, cream.g, cream.b, 1f - dark));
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

        // ---------- Test hooks (AutoTest) ----------

        /// <summary>Jump to one shot's last line, fully typed.</summary>
        public void DevShow(int i)
        {
            if (i >= shots.Length) { shot = shots.Length - 1; line = 0; leaving = true; black = 1f; return; }
            Begin(i);
            black = 0f;
            line = shots[i].lines.Length - 1;
            lineTime = shots[i].lines[line].Length / TypeSpeed;
            shotTime = camTime = 5f;
        }

        /// <summary>Jump to the beginning of a shot in the story that is on.</summary>
        public void DevJump(int i)
        {
            if (!Playing) return;
            Begin(Mathf.Min(i, shots.Length - 1));
            black = 0f;
        }

        public static int ShotCount => Opening.Length;
    }
}
