using System;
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
    /// Plays the trailer and films the Game view with Unity Recorder, picture and sound, one frame at a
    /// time, so it comes out smooth however slow the computer is.
    /// </summary>
    public static class TrailerRecorder
    {
        static RecorderController controller;
        static RecorderControllerSettings settings;
        static TrailerDirector filming;
        static float fps = 60f;
        static int width = 1920, height = 1080;
        static double from, to = double.MaxValue;
        static string output;
        static bool quitAfter;
        static int tail;

        [MenuItem("Orbital Janitors/Trailer/Record the Trailer", priority = 101)]
        public static void Record()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            fps = 60f; width = 1920; height = 1080; from = 0; to = double.MaxValue; quitAfter = false;
            output = Path.GetFullPath("Recordings/OrbitalJanitors_Trailer");
            Go();
        }

        /// <summary>From the command line, with -trailerOut, -trailerFps, -trailerFrom, -trailerTo and -trailerHeight.</summary>
        public static void FromCommandLine()
        {
            fps = Arg("-trailerFps", 60f);
            height = (int)Arg("-trailerHeight", 1080f);
            width = height * 16 / 9;
            from = Arg("-trailerFrom", 0f);
            to = Arg("-trailerTo", 100000f);
            output = Path.GetFullPath(Text("-trailerOut", "Recordings/OrbitalJanitors_Trailer"));
            quitAfter = true;
            bool watch = Array.IndexOf(Environment.GetCommandLineArgs(), "-trailerWatch") >= 0;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-trailerBuild") >= 0) TrailerBuilder.Build();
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
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            EditorSceneManager.OpenScene(TrailerBuilder.ScenePath, OpenSceneMode.Single);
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
            settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Trailer";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings { EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.Custom, TargetBitRate = height >= 1080 ? 32f : 12f, KeyframeDistance = (uint)fps, EncodingProfile = CoreEncoderSettings.H264EncodingProfile.High, Codec = CoreEncoderSettings.OutputCodec.MP4 };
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
            if (quitAfter) EditorApplication.update += () => EditorApplication.Exit(0);
            else if (File.Exists(output + ".mp4")) EditorUtility.RevealInFinder(output + ".mp4");
        }
    }
}
