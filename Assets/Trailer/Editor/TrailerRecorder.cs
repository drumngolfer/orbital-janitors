using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEditor.SceneManagement;
using UnityEngine;
using OrbitalJanitors.Trailer;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Plays the trailer or the short clips and films the Game view with Unity Recorder, picture and sound,
    /// one frame at a time, so it comes out smooth however slow the computer is.
    /// </summary>
    public static class TrailerRecorder
    {
        static RecorderController controller;
        static RecorderControllerSettings settings;
        static TrailerDirector filming;
        static float fps = 60f;
        static int size = 1080; // the short side
        static TrailerBuilder.Reel reel;
        static readonly Queue<TrailerBuilder.Reel> queue = new Queue<TrailerBuilder.Reel>();
        static double from, to = double.MaxValue;
        static string folder, output;
        static bool quitAfter;

        /// <summary>Every version of the game keeps its own films.</summary>
        static string Home => "Recordings/" + Application.version;

        static int tail;

        [MenuItem("Orbital Janitors/Trailer/Record the Trailer", priority = 101)]
        public static void Record() => RecordAll(TrailerBuilder.Trailer);

        [MenuItem("Orbital Janitors/Trailer/Record the Short Clips", priority = 102)]
        public static void RecordShorts() => RecordAll(TrailerBuilder.Shorts);

        static void RecordAll(params TrailerBuilder.Reel[] reels)
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            fps = 60f; size = 1080; from = 0; to = double.MaxValue; quitAfter = false;
            folder = Path.GetFullPath(Home);
            queue.Clear();
            foreach (var r in reels) queue.Enqueue(r);
            Go();
        }

        /// <summary>
        /// From the command line, with -trailerFilm (names with commas between them, Trailer if you leave it out),
        /// -trailerBuild, -trailerOut (a folder), -trailerFps, -trailerFrom, -trailerTo and -trailerSize (the short side).
        /// </summary>
        public static void FromCommandLine()
        {
            fps = Arg("-trailerFps", 60f);
            size = (int)Arg("-trailerSize", 1080f);
            from = Arg("-trailerFrom", 0f);
            to = Arg("-trailerTo", 100000f);
            folder = Path.GetFullPath(Text("-trailerOut", Home));
            quitAfter = true;
            queue.Clear();
            foreach (var name in Text("-trailerFilm", "Trailer").Split(','))
            {
                if (name == TrailerBuilder.Trailer.name) queue.Enqueue(TrailerBuilder.Trailer);
                foreach (var r in TrailerBuilder.Shorts) if (name == r.name || name == "Shorts") queue.Enqueue(r);
            }
            bool watch = Array.IndexOf(Environment.GetCommandLineArgs(), "-trailerWatch") >= 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trailerBuild") >= 0) foreach (var r in queue) TrailerBuilder.Build(r);
            Debug.Log("TRAILER: starting");
            EditorApplication.update += watch ? JustWatch : Once;
        }

        /// <summary>Plays it the way you would from the menu, without recording, to check that works too.</summary>
        static void JustWatch()
        {
            EditorApplication.update -= JustWatch;
            TrailerBuilder.Open();
            TrailerDirector.StartAt = from;
            Application.runInBackground = true;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.EnterPlaymode();
        }

        static void Once()
        {
            EditorApplication.update -= Once;
            Go();
        }

        static string Text(string name, string otherwise)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : otherwise;
        }

        static float Arg(string name, float otherwise) => float.TryParse(Text(name, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : otherwise;

        static void Go()
        {
            reel = queue.Dequeue();
            output = Path.Combine(folder, reel.tall ? "Shorts" : "", "OrbitalJanitors_" + reel.name);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorSceneManager.OpenScene(reel.Scene, OpenSceneMode.Single);
            Application.runInBackground = true;
            TrailerDirector.StartAt = from;
            TrailerDirector.WhenReady = Begin;
            tail = 0;
            EditorApplication.playModeStateChanged += Changed;
            EditorApplication.EnterPlaymode();
        }

        static void Begin(TrailerDirector director)
        {
            filming = director;
            int far = size * 16 / 9 / 2 * 2, width = reel.tall ? size : far, height = reel.tall ? far : size;
            settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Trailer";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings { EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom, TargetBitRate = size >= 1080 ? 32f : 12f, KeyframeDistance = (uint)fps, EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High, Codec = CoreEncoderSettings.OutputCodec.MP4 };
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = height };
            movie.CaptureAudio = true;
            movie.OutputFile = output;
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRate = fps;
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.CapFrameRate = false;
            RecorderOptions.VerboseMode = false;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            if (!controller.StartRecording()) { Debug.LogError("TRAILER: the recorder would not start"); EditorApplication.ExitPlaymode(); return; }
            EditorApplication.update += Watch;
            director.Play();
            Debug.Log($"TRAILER: recording {width}x{height} at {fps} to {output}.mp4");
        }

        static void Watch()
        {
            if (filming != null && !filming.Finished && filming.timeline.time < to && tail == 0) return;
            if (tail++ < 2) return; // the last frame is still on its way
            EditorApplication.update -= Watch;
            controller.StopRecording();
            Debug.Log("TRAILER: done");
            EditorApplication.ExitPlaymode();
        }

        static void Changed(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode && controller != null && controller.IsRecording())
            {
                EditorApplication.update -= Watch;
                controller.StopRecording();
            }
            if (change != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= Changed;
            controller = null;
            if (queue.Count > 0) EditorApplication.update += Once;
            else if (quitAfter) EditorApplication.update += () => EditorApplication.Exit(0);
            else if (File.Exists(output + ".mp4")) EditorUtility.RevealInFinder(output + ".mp4");
        }
    }
}
