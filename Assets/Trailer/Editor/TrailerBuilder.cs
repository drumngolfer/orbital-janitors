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
    /// Lays the trailer and the short clips out, each as a scene and a Timeline. After that you can edit them by
    /// hand in the Timeline window; rebuilding from here starts over and loses those edits.
    /// The shots are in TrailerFilm.cs and ShortFilms.cs.
    /// </summary>
    public static partial class TrailerBuilder
    {
        public const string Folder = "Assets/Trailer";
        const string LogoPath = Folder + "/TrailerLogo.png";

        /// <summary>One video. Tall ones are for phones.</summary>
        public class Reel
        {
            public string name, music;
            public bool tall;
            public System.Action shots;
            public string Scene => tall ? $"{Folder}/Shorts/{name}.unity" : $"{Folder}/{name}.unity";
            public string Timeline => tall ? $"{Folder}/Shorts/{name}.playable" : $"{Folder}/{name}.playable";
        }

        [MenuItem("Orbital Janitors/Trailer/Open the Trailer", priority = 100)]
        public static void Open() => Open(Trailer);

        static void Open(Reel reel)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(reel.Scene)) Build(reel);
            EditorSceneManager.OpenScene(reel.Scene, OpenSceneMode.Single);
            EditorSceneManager.OpenScene(TrailerDirector.StationScene, OpenSceneMode.Additive); // so there's something to see while you scrub
            var director = Object.FindAnyObjectByType<PlayableDirector>();
            if (director != null) Selection.activeGameObject = director.gameObject;
            EditorApplication.ExecuteMenuItem("Window/Sequencing/Timeline");
        }

        [MenuItem("Orbital Janitors/Trailer/Rebuild the Trailer (loses hand edits)", priority = 120)]
        public static void RebuildMenu()
        {
            if (!EditorUtility.DisplayDialog("Rebuild the trailer?", "This lays the trailer out again from TrailerFilm.cs. Anything you changed by hand in the Timeline or the Trailer scene is lost.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build(Trailer);
            Open();
        }

        [MenuItem("Orbital Janitors/Trailer/Rebuild the Short Clips (loses hand edits)", priority = 121)]
        public static void RebuildShorts()
        {
            if (!EditorUtility.DisplayDialog("Rebuild the short clips?", "This lays all the short clips out again from ShortFilms.cs. Anything you changed by hand in their Timelines or scenes is lost.", "Rebuild", "Cancel")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var reel in Shorts) Build(reel);
            AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<SceneAsset>(Shorts[0].Scene));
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
        static V[] Line(params V[] points) => points;

        /// <summary>All the music runs at one speed: a beat is 28 frames, so cuts on the beat are exact.</summary>
        const float Beat = 28f / 60f;

        /// <summary>The next shot: how many beats it lasts and which station it's on.</summary>
        static StageClip Shot(string name, float beats, int station, params string[] clean)
        {
            at += length;
            length = beats * Beat;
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
        static JanitorClip Sprayer(Who who, int suit, V[] path, V[] aim, float weave, float power = 1.4f, int gun = Armory.Slinger)
        {
            var j = Janitor(who, suit, path, aim);
            j.holding = gun;
            j.spray = true;
            j.weave = weave;
            j.power = power;
            return j;
        }

        static JanitorClip Dancer(Who who, int suit, int costume, V stand, V face, int emote, float into = 0f)
        {
            var j = Janitor(who, suit, Line(stand));
            j.costume = costume;
            j.face = face;
            j.gun = false;
            j.emote = emote;
            j.emoteAfter = -0.01f - into;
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

        /// <summary>A name or a big word with the crew's colours under it, for the whole shot.</summary>
        static CaptionClip Label(string text, Color stripe, CaptionClip.Style style = CaptionClip.Style.Name, bool right = false, float from = 0f)
        {
            var c = Say(text, from, length - from, style);
            c.color = stripe;
            c.right = right;
            return c;
        }

        /// <summary>How clean a room is, counting up while it's washed. No name means the whole station.</summary>
        static void Counter(string room, float from = 0f)
        {
            var c = Add<CaptionClip>(overlays, from, length - from, "Clean: " + room);
            c.style = CaptionClip.Style.Counter;
            c.text = room;
        }

        static readonly Color Black = new Color(0.02f, 0.02f, 0.03f), Orange = new Color(0.87f, 0.36f, 0.12f), Yellow = new Color(0.94f, 0.69f, 0.17f), Teal = new Color(0.09f, 0.45f, 0.46f);

        // ---------------- Putting it together ----------------

        /// <summary>Makes the scene and the Timeline from scratch.</summary>
        public static void Build(Reel reel)
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Path.GetDirectoryName(reel.Scene));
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
            AssetDatabase.DeleteAsset(reel.Timeline);
            AssetDatabase.CreateAsset(film, reel.Timeline);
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
            at = length = 0f;
            reel.shots();

            var song = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Folder}/{reel.music}.wav");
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
                clip.displayName = "Music";
            }
            EditorUtility.SetDirty(film);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, reel.Scene);
            Debug.Log($"TRAILER: built {reel.name}, {at + length:0.0} seconds, {cameras.childCount} cameras.");
        }
    }
}
