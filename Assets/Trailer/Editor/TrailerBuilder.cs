using System.Collections.Generic;
using System.IO;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using OrbitalJanitors.Trailer;
using V = UnityEngine.Vector3;
using Who = OrbitalJanitors.Trailer.JanitorClip.Who;
using Do = OrbitalJanitors.Trailer.PlayerClip.Do;
using Cue = OrbitalJanitors.Trailer.PlayerClip.Cue;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Lays the whole trailer out as a scene and a Timeline. After that you can edit it by hand in the
    /// Timeline window; rebuilding it from here starts over and loses those edits.
    /// </summary>
    public static class TrailerBuilder
    {
        public const string Folder = "Assets/Trailer", ScenePath = Folder + "/Trailer.unity", TimelinePath = Folder + "/Trailer.playable";
        const string MusicPath = Folder + "/TrailerMusic.wav", LogoPath = Folder + "/TrailerLogo.png";

        [MenuItem("Orbital Janitors/Trailer/Open the Trailer", priority = 100)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) Build();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(TrailerDirector.StationScene, OpenSceneMode.Additive); // so there's something to see while you scrub
            var director = Object.FindAnyObjectByType<PlayableDirector>();
            if (director != null) Selection.activeGameObject = director.gameObject;
            EditorApplication.ExecuteMenuItem("Window/Sequencing/Timeline");
        }

        [MenuItem("Orbital Janitors/Trailer/Rebuild the Trailer (loses hand edits)", priority = 120)]
        public static void RebuildMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild the trailer?", "This lays the trailer out again from TrailerBuilder.cs. Anything you changed by hand in the Timeline or the Trailer scene is lost.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
            Open();
        }

        // ---------------- Building blocks ----------------

        static TimelineAsset film;
        static PlayableDirector director;
        static Transform cameras;
        static CinemachineTrack cameraTrack;
        static StageTrack stageTrack;
        static PlayerTrack playerTrack;
        static WashTrack washTrack;
        static CaptionTrack words, overlays;
        static GroupTrack castGroup;
        static readonly Dictionary<Who, JanitorTrack> castTracks = new Dictionary<Who, JanitorTrack>();
        static NoiseSettings handheld;
        static float at, length;
        static string shot;
        static V origin;

        static V P(float x, float y, float z) => new V(x, y, z);
        static V[] Path(params V[] points) => points;

        /// <summary>The next shot: how long it lasts and which station it's on.</summary>
        static StageClip Shot(string name, float seconds, int station, params string[] clean)
        {
            at += length;
            length = seconds;
            shot = name;
            origin = station == 1 ? P(200, 0, 0) : V.zero;
            var s = Add<StageClip>(stageTrack);
            s.station = station;
            s.clean = clean;
            return s;
        }

        static T Add<T>(TrackAsset track, float from = 0f, float seconds = -1f, string name = null) where T : TrailerClip
        {
            var clip = track.CreateClip<T>();
            clip.start = at + from;
            clip.duration = seconds > 0f ? seconds : length - from;
            clip.displayName = name ?? shot;
            clip.asset.name = clip.displayName;
            return (T)clip.asset;
        }

        static void Cam(V from, V look, V to, V lookTo, float fov, float fovTo = 0f, float ease = 0.35f, float shake = 0.5f, float roll = 0f)
        {
            var go = new GameObject($"{at:00.0}s {shot}");
            go.transform.SetParent(cameras, false);
            var cam = go.AddComponent<CinemachineCamera>();
            cam.Lens = new LensSettings { FieldOfView = fov, NearClipPlane = 0.05f, FarClipPlane = 1500f, ModeOverride = LensSettings.OverrideModes.None };
            var dolly = go.AddComponent<TrailerDolly>();
            dolly.from = origin + from;
            dolly.lookFrom = origin + look;
            dolly.to = origin + to;
            dolly.lookTo = origin + lookTo;
            dolly.fovFrom = fov;
            dolly.fovTo = fovTo > 0f ? fovTo : fov;
            dolly.ease = ease;
            dolly.roll = roll;
            dolly.Place(0f);
            if (shake > 0f)
            {
                var noise = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
                noise.NoiseProfile = handheld;
                noise.AmplitudeGain = shake;
                noise.FrequencyGain = 0.8f;
            }
            var clip = cameraTrack.CreateClip<CinemachineShot>();
            clip.start = at;
            clip.duration = length;
            clip.displayName = shot;
            var asset = (CinemachineShot)clip.asset;
            asset.DisplayName = shot;
            asset.VirtualCamera.exposedName = GUID.Generate().ToString();
            director.SetReferenceValue(asset.VirtualCamera.exposedName, cam);
        }

        static JanitorClip Janitor(Who who, int suit, V[] path, V[] aim = null, float from = 0f, float seconds = -1f)
        {
            if (!castTracks.TryGetValue(who, out var track)) castTracks[who] = track = film.CreateTrack<JanitorTrack>(castGroup, who.ToString());
            var j = Add<JanitorClip>(track, from, seconds);
            j.who = who;
            j.suit = suit;
            j.path = path;
            j.aim = aim ?? new V[0];
            return j;
        }

        /// <summary>A janitor who stands or walks and sprays.</summary>
        static JanitorClip Sprayer(Who who, int suit, V[] path, V[] aim, float weave, float power = 1.4f)
        {
            var j = Janitor(who, suit, path, aim);
            j.spray = true;
            j.weave = weave;
            j.power = power;
            return j;
        }

        static PlayerClip Player(V[] path, V[] aim, bool spray = false)
        {
            var p = Add<PlayerClip>(playerTrack);
            p.path = path;
            p.aim = aim;
            p.spray = spray;
            return p;
        }

        static void Wash(V from, float each, float radius, params string[] what) => WashFor(0f, -1f, from, each, radius, what);

        static void WashFor(float start, float seconds, V from, float each, float radius, params string[] what)
        {
            var w = Add<WashClip>(washTrack, start, seconds);
            w.from = from;
            w.each = each;
            w.radius = radius;
            w.what = what;
        }

        static CaptionClip Say(string text, float from = 0.15f, float seconds = -1f, CaptionClip.Style style = CaptionClip.Style.Caption)
        {
            var c = Add<CaptionClip>(words, from, seconds > 0f ? seconds : length - from - 0.1f, text);
            c.text = text;
            c.style = style;
            return c;
        }

        static void Fade(float from, float seconds, float a, float b, Color colour)
        {
            var c = Add<CaptionClip>(overlays, from, seconds, "Fade");
            c.style = CaptionClip.Style.Fade;
            c.from = a;
            c.to = b;
            c.color = colour;
        }

        static readonly Color Black = new Color(0.02f, 0.02f, 0.03f);

        // ---------------- The film ----------------
        // The music runs at 120 beats a minute, so a beat is half a second and a bar is two. Every cut is on a beat.

        static void Film()
        {
            at = length = 0f;

            // 0:00 A dead, filthy station
            var s = Shot("Dark hangar", 3f, 0);
            s.power = false; s.sound = 0.5f;
            Cam(P(3.6f, 3.0f, -4.6f), P(-2.2f, 6.4f, 10f), P(2.4f, 3.7f, -2.4f), P(-2.2f, 6.8f, 10f), 60f);
            Say("In the year 2974, humanity finally reached the stars.", 0.35f);
            Fade(0f, 0.7f, 1f, 0f, Black);
            Add<CaptionClip>(overlays, 0.7f, 7.3f, "Cinema bars").style = CaptionClip.Style.Bars;

            s = Shot("Dark canteen", 3f, 0);
            s.power = false; s.sound = 0.5f;
            Cam(P(-1.4f, 2.1f, 14.7f), P(-6.2f, 0.9f, 19f), P(-1.9f, 1.9f, 15.2f), P(-6.6f, 0.9f, 19f), 60f);
            var j = Janitor(Who.Gus, 0, Path(P(-3.6f, 0, 15.0f), P(-5.6f, 0, 16.3f)), Path(P(-9f, 0.6f, 17f), P(-7.5f, 1.4f, 22f), P(-3.5f, 1.0f, 22f)));
            j.gun = false;
            Say("Within a week, the stars needed a wash.");

            s = Shot("Breaker", 1f, 0);
            s.power = false; s.breakers = 3; s.powerAt = 0.5f; s.sound = 0.8f;
            Cam(P(13.95f, 1.72f, 14.75f), P(13.95f, 1.44f, 15.95f), P(13.95f, 1.70f, 14.85f), P(13.95f, 1.42f, 15.95f), 52f);
            j = Janitor(Who.Gus, 0, Path(P(13.55f, 0, 16.05f)));
            j.gun = false;
            j.face = P(14.5f, 0, 16.0f);
            j.reach = P(14.2f, 1.52f, 15.86f);
            j.reachTo = P(14.18f, 1.3f, 15.86f);
            j.reachAfter = -1f; j.reachFor = 5f; j.pullAt = 0.38f;

            s = Shot("Lights on", 1f, 0);
            s.power = false; s.breakers = 4; s.powerAt = 0f; s.lights = 0.42f; s.sound = 0.7f;
            Cam(P(-8.6f, 3.9f, -8.6f), P(1f, 2.4f, 1f), P(-8.3f, 3.8f, -8.3f), P(1f, 2.4f, 1f), 66f);

            // 0:08 The drop
            s = Shot("First wash", 6f, 0);
            s.firstPerson = true; s.upgrades = new[] { 3, 2, 2, 2, 0 }; s.money = 145; s.sound = 1.2f;
            var p = Player(Path(P(0.2f, 0, 4.3f), P(0.5f, 0, 4.9f)),
                Path(P(-3.6f, 3.5f, 10f), P(3.4f, 3.6f, 10f), P(3.4f, 2.85f, 10f), P(-3.6f, 2.8f, 10f), P(-3.5f, 2.1f, 10f), P(3.4f, 2.1f, 10f)), true);
            p.ease = false; p.sprayAfter = 0.1f;
            Say("That is where you come in.", 0.3f, 3.2f);

            s = Shot("Dot on the wall", 1f, 0);
            s.sound = 1.1f;
            Cam(P(-6.1f, 1.55f, 9.1f), P(-8.5f, 1.45f, 6.4f), P(-6.3f, 1.55f, 9.0f), P(-8.6f, 1.45f, 6.4f), 54f);
            Sprayer(Who.Dot, 1, Path(P(-6.6f, 0, 6.8f)), Path(P(-10f, 2.1f, 6.9f), P(-10f, 1.7f, 5.4f)), 0.7f, 2f);

            s = Shot("Beep on the ship", 1f, 0);
            s.sound = 1.1f;
            Cam(P(-3.4f, 1.55f, -5.8f), P(-2.75f, 1.2f, -1.8f), P(-3.2f, 1.5f, -5.7f), P(-2.65f, 1.2f, -1.8f), 58f);
            Sprayer(Who.Beep, 4, Path(P(-4.4f, 0, -3.0f)), Path(P(-0.8f, 1.7f, -0.6f), P(0.2f, 0.9f, -0.6f)), 0.8f, 2f);

            s = Shot("Pip on the panel", 1f, 0);
            s.sound = 1.1f;
            Cam(P(0.9f, 1.5f, 3.7f), P(3.9f, 1.3f, 4.9f), P(1.1f, 1.5f, 3.6f), P(3.9f, 1.3f, 4.9f), 54f);
            Sprayer(Who.Pip, 2, Path(P(3.6f, 0, 3.2f)), Path(P(4.8f, 2.1f, 6.4f), P(3.6f, 1.3f, 6.0f)), 0.7f, 2f);

            s = Shot("Nan on the floor", 1f, 0);
            s.sound = 1.1f;
            Cam(P(0.2f, 5.2f, -7.6f), P(0.2f, 0, -6.4f), P(0.4f, 4.9f, -7.5f), P(0.4f, 0, -6.4f), 52f, roll: 6f);
            Sprayer(Who.Nan, 3, Path(P(-2.0f, 0, -6.6f), P(-1.5f, 0, -6.6f)), Path(P(0.6f, 0, -6.6f), P(2.6f, 0, -6.4f)), 0.9f, 2f);

            // 0:18 Everything can be washed
            s = Shot("Every wall", 1f, 0);
            s.sound = 0.3f;
            Cam(P(-3.4f, 3.0f, 3f), P(-10f, 2.5f, 3f), P(-3.6f, 3.0f, 3f), P(-10f, 2.5f, 3f), 56f, shake: 0f);
            WashFor(0.1f, 0.75f, P(-10f, 5f, 6f), 0.75f, 0.7f, "Hangar/Hangar west wall");
            Say("You can wash every wall, every floor and every ceiling.", 0.1f, 3.8f);

            s = Shot("Every floor", 1f, 1);
            s.sound = 0.3f;
            Cam(P(6.5f, 3.7f, 1.0f), P(2.2f, 0, 3.4f), P(6.3f, 3.7f, 1.1f), P(2.2f, 0, 3.4f), 60f, shake: 0f);
            WashFor(0.1f, 0.75f, P(6f, 0, 1f), 0.6f, 0.7f, "Diner/Diner floor");

            s = Shot("Every ceiling", 1f, 0);
            s.sound = 0.3f;
            Cam(P(0.4f, 1.3f, -7.6f), P(0f, 9f, 2.2f), P(0.4f, 1.4f, -7.3f), P(0f, 9f, 2.2f), 72f, shake: 0f);
            WashFor(0.1f, 0.75f, P(0, 9f, -9f), 0.5f, 0.8f, "Hangar/Hangar roof", "Hangar/Skylight", "Hangar/Roof rib", "Hangar/Hanging cable");

            s = Shot("Jukebox", 0.5f, 1);
            s.sound = 0.15f;
            Cam(P(9.2f, 1.5f, 6.5f), P(12f, 1.05f, 7.4f), P(9.4f, 1.5f, 6.6f), P(12f, 1.05f, 7.4f), 46f, shake: 0f);
            WashFor(0.08f, 0.34f, P(12f, 3f, 7f), 0.8f, 0.6f, "Diner/Jukebox", "Diner/Diner east wall");

            s = Shot("Toilet", 0.5f, 1);
            s.sound = 0.12f;
            Cam(P(15.6f, 1.6f, 2.8f), P(18f, 0.7f, 2.8f), P(15.8f, 1.5f, 2.8f), P(18f, 0.7f, 2.8f), 46f, shake: 0f);
            WashFor(0.08f, 0.34f, P(18f, 3f, 3f), 0.8f, 0.6f, "Washrooms");

            s = Shot("Time lapse", 4f, 0);
            s.sound = 0.32f;
            Cam(P(-8.8f, 4.4f, -8.8f), P(1f, 2.0f, 1f), P(-8.5f, 4.2f, -8.5f), P(1f, 2.1f, 1f), 74f, shake: 0f);
            Wash(P(-8f, 0, -8f), 0.28f, 0.75f, "Hangar");
            Sprayer(Who.Moe, 3, Path(P(-3f, 0, -6f), P(-5f, 0, 0f), P(-7f, 0, 5f), P(-1f, 0, 7f)), Path(P(-9f, 0, -3f), P(-10f, 2f, 5f), P(-2f, 3f, 10f)), 1f, 2f);
            Sprayer(Who.Zib, 5, Path(P(0f, 0, -8f), P(5f, 0, -6f), P(8.2f, 0, -3f), P(7.5f, 0, 3f)), Path(P(4f, 0, -7f), P(10f, 1f, -4f), P(9f, 1f, 7f)), 1f, 2f);
            Sprayer(Who.Pip, 2, Path(P(-4f, 0, -3.5f), P(-3.5f, 0, 2f), P(1f, 0, 5f)), Path(P(0f, 1.5f, 0f), P(1f, 1.5f, 1f), P(4f, 1.5f, 6f)), 0.8f, 2f);

            // 0:26 Better gear
            s = Shot("Upgrade", 3f, 0, "*");
            s.firstPerson = true; s.upgrades = new[] { 1, 1, 0, 0, 0 }; s.money = 1240;
            p = Player(Path(P(3.5f, 0, 16.2f), P(3.5f, 0, 17.3f)), Path(P(3.5f, 1.5f, 19.1f)));
            p.cues = new[] { new Cue { at = 0.35f, what = Do.OpenShop }, new Cue { at = 1.0f, what = Do.Buy, number = 0 }, new Cue { at = 1.5f, what = Do.Buy, number = 1 }, new Cue { at = 2.0f, what = Do.Buy, number = 0 } };
            Say("Get paid, and buy a better water gun.").raise = -98f;

            s = Shot("Stronger spray", 1.5f, 1);
            s.firstPerson = true; s.upgrades = new[] { 4, 4, 3, 3, 0 }; s.sound = 1.2f;
            p = Player(Path(P(-5.6f, 0, 20.1f), P(-5.0f, 0, 20.1f)), Path(P(-8.6f, 2.7f, 23.3f), P(-2.0f, 2.7f, 23f), P(-2.0f, 1.5f, 23f), P(-7.4f, 1.4f, 23f)), true);
            p.ease = false;

            s = Shot("Suds Cannon", 1.5f, 1);
            s.firstPerson = true; s.cannon = true; s.upgrades = new[] { 4, 4, 3, 3, 0 }; s.sound = 1.2f;
            p = Player(Path(P(-8.0f, 0, 5.4f), P(-8.0f, 0, 6.0f)), Path(P(-12f, 1.9f, 4.4f), P(-12f, 1.9f, 5.2f), P(-12f, 1.9f, 7.6f), P(-12f, 1.9f, 8.6f)));
            p.cues = new[] { new Cue { at = 0.15f, what = Do.Foam }, new Cue { at = 0.9f, what = Do.Foam } };

            // 0:32 Up we go
            s = Shot("Jetpack", 2f, 0);
            s.sound = 1.1f;
            Cam(P(-5.6f, 0.9f, -4.4f), P(-8.3f, 1.6f, -1.2f), P(-5.4f, 3.0f, -3.4f), P(-8.6f, 6.2f, 0.4f), 58f, ease: 0.2f);
            j = Sprayer(Who.Zib, 5, Path(P(-7.6f, 0.1f, -1.6f), P(-7.6f, 5.0f, 0.2f)), Path(P(-10f, 2.2f, -0.6f), P(-10f, 7.4f, 1.0f)), 1f, 2f);
            j.jet = true;
            Say("Use your jetpack to reach the high bits.", 0.15f, 3.7f);

            s = Shot("Window", 2f, 0);
            s.firstPerson = true; s.upgrades = new[] { 4, 4, 3, 3, 0 }; s.sound = 1.2f;
            p = Player(Path(P(-2.4f, 4.5f, 5.4f), P(-2.0f, 5.0f, 5.6f)), Path(P(-5.4f, 7.9f, 10f), P(-1.8f, 7.8f, 10f), P(-1.8f, 7.0f, 10f), P(-5.2f, 7.0f, 10f), P(-5.2f, 6.2f, 10f), P(-2.2f, 6.2f, 10f)), true);
            p.jet = true; p.ease = false;

            // 0:36 Secrets
            s = Shot("Gnome", 2f, 0, "Canteen");
            Cam(P(-3.4f, 2.5f, 16.6f), P(-1.6f, 1.9f, 14.1f), P(-2.2f, 2.35f, 15.3f), P(-1.6f, 2.12f, 14.1f), 42f);
            Say("Every room hides a secret.");

            s = Shot("Humming crate", 2f, 0, "*");
            s.dirty = new[] { "Hangar/Humming crate" }; s.sound = 1.4f;
            Cam(P(7.3f, 1.35f, -6.7f), P(5.2f, 1.05f, -3.5f), P(7.2f, 1.35f, -6.5f), P(5.3f, 1.05f, -3.5f), 50f);
            j = Sprayer(Who.Pip, 2, Path(P(4.2f, 0, -5.1f)), Path(P(4.6f, 1.5f, -3f), P(6.6f, 1.2f, -3f), P(4.8f, 0.7f, -3f)), 0.3f, 2.2f);
            j.sprayStop = 0.45f;
            Say("Please do not open this crate.", 0.6f, 3.2f);

            s = Shot("Something's eyes", 2f, 0, "*");
            s.sound = 1.5f;
            Cam(P(6.2f, 0.95f, -5.4f), P(6.45f, 0.6f, -3f), P(6.35f, 0.8f, -4.75f), P(6.45f, 0.55f, -3f), 34f, ease: 0.8f, shake: 0.3f);

            // 0:42 Friends
            s = Shot("The crew", 4f, 0, "*");
            s.repairs = 7;
            Cam(P(5.6f, 0.7f, -6.1f), P(-2f, 1.2f, -6.1f), P(6.4f, 0.8f, -6.1f), P(-2f, 1.2f, -6.1f), 40f, ease: 0f);
            var line = new[] { Who.Beep, Who.Dot, Who.Gus, Who.Pip, Who.Zib, Who.Moe };
            var suits = new[] { 4, 1, 0, 2, 5, 3 };
            for (int i = 0; i < 6; i++)
            {
                float z = -8.5f + i * 0.95f, back = Mathf.Abs(i - 2.5f) * 0.42f;
                j = Janitor(line[i], suits[i], Path(P(-4.0f - back, 0, z), P(2.6f - back, 0, z)));
                if (i == 1 || i == 4) { j.gun = false; j.wave = true; j.waveAfter = i == 1 ? 2.0f : 2.5f; }
            }
            Say("Clean alone, or bring up to five friends.");

            RollCall("Gus", Who.Gus, 0, 0, P(-3.6f, 0, -4.4f), P(-1.2f, 1.25f, -6.0f), false, 0);
            RollCall("Dot", Who.Dot, 1, 0, P(-5.2f, 0, 15.6f), P(-3.6f, 1.2f, 14.3f), true, 1);
            RollCall("Pip", Who.Pip, 2, 1, P(-2.6f, 0, 8.6f), P(-4.4f, 1.1f, 7.2f), false, 2);
            RollCall("Moe", Who.Moe, 3, 0, P(11.0f, 0, 18.4f), P(9.4f, 1.3f, 16.8f), true, 3);
            RollCall("Beep", Who.Beep, 4, 1, P(-8.4f, 0, 19.8f), P(-9.6f, 1.2f, 17.8f), false, 0);
            RollCall("Zib", Who.Zib, 5, 0, P(1.5f, 2.6f, 5.8f), P(-0.3f, 3.0f, 3.8f), true, 4);
            RollCall("Nan", Who.Nan, 3, 1, P(3.8f, 0, -4.6f), P(5.6f, 1.2f, -6.2f), false, 1);
            RollCall("Finn", Who.Finn, 1, 1, P(15.0f, 0, 5.2f), P(13.8f, 1.2f, 3.2f), true, 2);

            s = Shot("Six in the diner", 4f, 1);
            s.sound = 0.3f;
            Cam(P(-11.0f, 3.3f, 2.2f), P(1f, 0.9f, 8.6f), P(-9.6f, 3.0f, 2.6f), P(1f, 1.0f, 8.6f), 66f);
            Wash(P(-10f, 0, 3f), 0.4f, 0.75f, "Diner");
            Sprayer(Who.Gus, 0, Path(P(-7.6f, 0, 3.4f), P(-5.2f, 0, 3.2f)), Path(P(-9f, 0, 6.4f), P(-4f, 0, 5.5f)), 1f, 2f);
            Sprayer(Who.Dot, 1, Path(P(-8.6f, 0, 8.6f), P(-6.6f, 0, 8.9f)), Path(P(-7f, 1.6f, 14f), P(-2f, 2.2f, 14f)), 1f, 2f);
            Sprayer(Who.Pip, 2, Path(P(-2.4f, 0, 2.6f), P(-0.8f, 0, 2.8f)), Path(P(-2f, 1f, 0.6f), P(3f, 1f, 0.6f)), 1f, 2f);
            Sprayer(Who.Moe, 3, Path(P(-0.6f, 0, 9.0f), P(1.6f, 0, 9.0f)), Path(P(-1f, 1.2f, 10.6f), P(3f, 2f, 14f)), 1f, 2f);
            Sprayer(Who.Zib, 5, Path(P(3.4f, 0, 5.0f), P(4.8f, 0, 4.4f)), Path(P(7f, 4.2f, 5f), P(9f, 3f, 0f)), 1f, 2f);
            Sprayer(Who.Beep, 4, Path(P(4.4f, 0, 10.2f), P(6.4f, 0, 10.4f)), Path(P(8f, 1.5f, 14f), P(12f, 1.5f, 11f)), 1f, 2f);

            // 0:54 Onwards
            s = Shot("Fix the ship", 2f, 0, "*");
            s.repairAt = new[] { 0.45f, 0.95f, 1.45f }; s.sound = 0.8f;
            Cam(P(-4.6f, 2.1f, -4.4f), P(0f, 1.1f, 0f), P(-3.4f, 1.9f, -5.2f), P(0f, 1.1f, 0f), 50f);
            Say("Fix your ship, and fly to the next dirty station.", 0.15f, 3.7f);

            s = Shot("The Greasy Spoon", 2f, 1);
            Cam(P(-5.4f, 1.0f, -12.6f), P(-0.1f, 2.9f, -4f), P(-4.9f, 1.05f, -12.1f), P(-0.1f, 3.0f, -4f), 50f);

            // 0:58 The big reveal
            s = Shot("The mural", 4f, 0, "*");
            s.dirty = new[] { "Hangar/Hangar south wall" }; s.repairs = 7;
            Cam(P(-1.2f, 4.0f, 1.2f), P(-1.2f, 2.75f, -10f), P(-1.2f, 4.1f, 2.4f), P(-1.2f, 2.75f, -10f), 36f, ease: 0.2f, shake: 0.25f);
            Sprayer(Who.Dot, 1, Path(P(-5.6f, 0, -6.6f), P(-4.6f, 0, -6.6f)), Path(P(-6.4f, 3.6f, -10f), P(-3.4f, 3.6f, -10f), P(-6f, 2.6f, -10f), P(-3.6f, 2.0f, -10f)), 0.5f, 2.2f);
            Sprayer(Who.Gus, 0, Path(P(-2.4f, 0, -6.4f), P(-1.8f, 0, -6.4f)), Path(P(-3.2f, 3.7f, -10f), P(0.4f, 3.6f, -10f), P(-3f, 2.6f, -10f), P(0f, 2.0f, -10f)), 0.5f, 2.2f);
            Sprayer(Who.Moe, 3, Path(P(2.4f, 0, -6.4f), P(2.8f, 0, -6.4f)), Path(P(0.8f, 3.6f, -10f), P(4.4f, 4.2f, -10f), P(2.2f, 2.8f, -10f), P(4.4f, 2.2f, -10f)), 0.5f, 2.2f);
            WashFor(1.2f, 2.0f, P(-6.5f, 4f, -10f), 0.45f, 0.7f, "Hangar/Hangar south wall");

            s = Shot("Logo", 4f, 0, "*");
            s.repairs = 7; s.sound = 0.3f;
            Cam(P(-0.6f, 5.6f, 2.4f), P(-2.2f, 6.9f, 10f), P(-0.8f, 5.9f, 3.4f), P(-2.2f, 6.9f, 10f), 60f, shake: 0.2f);
            Fade(0f, 0.15f, 0f, 0.62f, Black);
            Fade(0.15f, 3.45f, 0.62f, 0.62f, Black);
            Fade(3.6f, 0.4f, 0.62f, 1f, Black);
            Say("No job too spacey.", 0f, 3.8f, CaptionClip.Style.Logo);

            // 1:06 One more thing
            s = Shot("Missed a spot", 4f, 0, "*");
            s.dirty = new[] { "Hangar/Hangar floor" }; s.spot = P(-3.5f, 0, -6.5f); s.spotSize = 0.66f; s.repairs = 7; s.sound = 0.9f;
            Cam(P(-3.9f, 1.55f, -9.5f), P(-3.3f, -0.55f, -4.2f), P(-3.85f, 1.5f, -9.35f), P(-3.3f, -0.55f, -4.2f), 54f, shake: 0.3f);
            j = Janitor(Who.Gus, 0, Path(P(-3.3f, 0, -4.35f)), Path(P(-3.5f, 0.0f, -6.5f)));
            j.spray = true; j.sprayAfter = 1.75f; j.sprayStop = 0.75f; j.weave = 0.5f; j.weaveSpeed = 1.6f; j.power = 0.62f;
            Say("You missed a spot.", 0.2f, 2.6f);
            Fade(3.4f, 0.6f, 0f, 1f, Black);
        }

        static void RollCall(string name, Who who, int suit, int station, V stand, V camera, bool right, int pose)
        {
            var s = Shot(name, 0.5f, station, "*");
            s.repairs = station == 0 ? 7 : 0;
            var face = P(camera.x, 0, camera.z);
            // Whoever it is stands on the other side from their name.
            var side = V.Cross(V.up, (stand - face).normalized) * (right ? 0.42f : -0.42f);
            var look = stand + P(0, 1.12f, 0) - side * 0.9f;
            Cam(camera, look, V.Lerp(camera, look, 0.08f), look, 44f, ease: 0f, shake: 0.2f);
            var j = Janitor(who, suit, Path(stand));
            j.face = face;
            j.gun = pose != 1;
            j.wave = pose == 1 || pose == 2;
            j.waveAfter = -1f;
            j.jet = pose == 4;
            if (pose == 3) { j.cannon = true; j.aim = Path(P(camera.x, 1.0f, camera.z) + side * 3f); }
            var c = Say(name, 0f, 0.5f, CaptionClip.Style.Name);
            c.color = JanitorPlayer.Suit(suit);
            c.right = right;
        }

        // ---------------- Putting it together ----------------

        /// <summary>Makes the scene and the Timeline from scratch.</summary>
        public static void Build()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            handheld = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset");

            var root = new GameObject("Trailer");
            director = root.AddComponent<PlayableDirector>();
            director.playOnAwake = false;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            var run = root.AddComponent<TrailerDirector>();
            var titles = root.AddComponent<TrailerTitles>();

            var camGo = new GameObject("Trailer Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.allowHDR = cam.allowMSAA = true;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 1500f;
            cam.depth = 5f;
            camGo.AddComponent<StationPost>().shader = Shader.Find("Hidden/OrbitalJanitors/StationPost");
            var brain = camGo.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate;
            var ears = new GameObject("Ears");
            ears.AddComponent<AudioListener>().enabled = false; // switched on once everything's ready
            cameras = new GameObject("Cameras").transform;

            run.timeline = director;
            run.stageCamera = cam;
            run.ears = ears.transform;
            run.janitorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Janitor.prefab");
            titles.director = run;
            titles.logo = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);

            film = ScriptableObject.CreateInstance<TimelineAsset>();
            film.editorSettings.frameRate = 60;
            AssetDatabase.DeleteAsset(TimelinePath);
            AssetDatabase.CreateAsset(film, TimelinePath);
            director.playableAsset = film;
            overlays = film.CreateTrack<CaptionTrack>(null, "Fades and bars");
            words = film.CreateTrack<CaptionTrack>(null, "Captions");
            cameraTrack = film.CreateTrack<CinemachineTrack>(null, "Cameras");
            director.SetGenericBinding(cameraTrack, brain);
            stageTrack = film.CreateTrack<StageTrack>(null, "Stage");
            playerTrack = film.CreateTrack<PlayerTrack>(null, "Player (first person)");
            washTrack = film.CreateTrack<WashTrack>(null, "Time lapse washing");
            castGroup = film.CreateTrack<GroupTrack>(null, "Janitors");
            castTracks.Clear();
            Film();

            var song = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            if (song != null)
            {
                var track = film.CreateTrack<AudioTrack>(null, "Music");
                var source = root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                director.SetGenericBinding(track, source);
                var clip = track.CreateClip(song);
                clip.start = 0;
                clip.duration = Mathf.Min(song.length, at + length);
                clip.displayName = "Trailer music";
            }
            EditorUtility.SetDirty(film);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Trailer built: {at + length:0.0} seconds, {cameras.childCount} cameras.");
        }
    }
}
