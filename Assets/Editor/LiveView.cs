using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Live view: while the project is open in the editor, waits for Logs/live-request.txt (written by
    /// Tools/live.sh push "what changed"), then imports the changed files, rebuilds the scene and shows the
    /// message. Holds off while you are in Play mode. Reports back in Logs/live-status.txt.
    /// Turn it off with the menu Orbital Janitors > Live Updates.
    /// </summary>
    [InitializeOnLoad]
    static class LiveView
    {
        const string RequestPath = "Logs/live-request.txt", StatusPath = "Logs/live-status.txt";
        const string Pending = "OJ.Live.Pending", Refreshed = "OJ.Live.Refreshed", Held = "OJ.Live.Held", Look = "OJ.Live.Look";
        const string OffPref = "OJ.Live.Off", MenuPath = "Orbital Janitors/Live Updates";

        static double nextCheck;
        static bool locked;

        static LiveView()
        {
            if (Application.isBatchMode) return; // builds and tests don't listen
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayMode;
            if (SessionState.GetString(Pending, "") == "") Report("ready", "");
        }

        /// <summary>New code must not swap in under a running game, so hold it until Play mode ends.</summary>
        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && !locked)
            {
                locked = true;
                EditorApplication.LockReloadAssemblies();
            }
            else if (change == PlayModeStateChange.EnteredEditMode && locked)
            {
                locked = false;
                EditorApplication.UnlockReloadAssemblies();
            }
        }

        static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextCheck) return;
            nextCheck = EditorApplication.timeSinceStartup + 0.5;
            if (EditorPrefs.GetBool(OffPref, false)) return;

            try
            {
                if (File.Exists(RequestPath))
                {
                    // First line: the message. Optional second line: where to look from and at, "x y z x y z".
                    var lines = File.ReadAllText(RequestPath).Trim().Split('\n');
                    string asked = lines[0].Trim();
                    SessionState.SetString(Look, lines.Length > 1 ? lines[1].Trim() : "");
                    File.Delete(RequestPath);
                    SessionState.SetString(Pending, asked == "" ? "Updated" : asked);
                    SessionState.SetBool(Refreshed, false);
                    SessionState.SetBool(Held, false);
                }
            }
            catch (IOException) { return; } // still being written, try again next tick

            string what = SessionState.GetString(Pending, "");
            if (what == "") return;

            if (EditorApplication.isPlayingOrWillChangePlaymode) { Hold("waiting for you to stop playing", what); return; }
            var open = EditorSceneManager.GetActiveScene();
            if (open.isDirty && !string.IsNullOrEmpty(open.path) && !open.path.EndsWith("/Station.unity"))
            {
                Hold("another scene has unsaved changes", what);
                return;
            }
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            if (!SessionState.GetBool(Refreshed, false))
            {
                SessionState.SetBool(Refreshed, true);
                Report("importing", what);
                UnityEditor.PackageManager.Client.Resolve(); // in case an update brings a new Unity package
                AssetDatabase.Refresh(); // may reload this class; the pending request survives that
                return;
            }

            SessionState.SetString(Pending, "");
            if (EditorUtility.scriptCompilationFailed)
            {
                Report("failed", "code did not compile: " + what);
                return;
            }
            try
            {
                PrototypeSetup.Build();
                Report("done", what);
                PointViewAt(SessionState.GetString(Look, ""));
                Notify(what);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Report("failed", e.Message);
            }
        }

        static void Hold(string why, string what)
        {
            if (SessionState.GetBool(Held, false)) return;
            SessionState.SetBool(Held, true);
            Report("holding", why + ": " + what);
            Debug.Log("[Live] An update is ready, but " + why + ".");
        }

        static void Report(string state, string what)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(StatusPath, $"{state} | {DateTime.Now:HH:mm:ss} | {what}\n");
        }

        static void Notify(string what)
        {
            Debug.Log("[Live] " + what);
            foreach (SceneView view in SceneView.sceneViews)
            {
                view.ShowNotification(new GUIContent(what), 4);
                view.Repaint();
            }
        }

        [MenuItem("Orbital Janitors/Stand Inside the Hangar")]
        static void StandInside() => PointViewAt("-1.5 2.6 -8.5 1 2 2");

        /// <summary>Moves the Scene view camera. Left alone when the update doesn't name a place.</summary>
        static void PointViewAt(string six)
        {
            var part = six.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var view = SceneView.lastActiveSceneView;
            if (part.Length != 6 || view == null) return;
            var n = new float[6];
            for (int i = 0; i < 6; i++)
                if (!float.TryParse(part[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n[i])) return;
            Vector3 from = new Vector3(n[0], n[1], n[2]), at = new Vector3(n[3], n[4], n[5]);
            view.showGrid = false;
            view.drawGizmos = false;
            float size = (at - from).magnitude * Mathf.Sin(view.cameraSettings.fieldOfView * 0.5f * Mathf.Deg2Rad);
            view.LookAt(at, Quaternion.LookRotation(at - from), size, false, true);
        }

        [MenuItem(MenuPath)]
        static void Toggle() => EditorPrefs.SetBool(OffPref, !EditorPrefs.GetBool(OffPref, false));

        [MenuItem(MenuPath, true)]
        static bool ToggleCheck()
        {
            Menu.SetChecked(MenuPath, !EditorPrefs.GetBool(OffPref, false));
            return true;
        }
    }
}
