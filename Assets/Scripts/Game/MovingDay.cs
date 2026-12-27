using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Up to version 0.3.0 the game had no company name, so Windows kept its saves and settings under "DefaultCompany".
    /// Now they live under "Lost Mop Games". The first time this version starts, it copies the old ones over. The old ones
    /// stay where they are, and nothing that is already in the new place is ever replaced.
    /// </summary>
    public static class MovingDay
    {
        public const string OldCompany = "DefaultCompany";
        const string Note = "moved-in.txt", Done = "movedIn";

#if UNITY_EDITOR
        const string KeyStart = @"Software\Unity\UnityEditor\"; // the editor keeps its own settings
#else
        const string KeyStart = @"Software\";
#endif

        /// <summary>True when the settings came along just now, so the window can follow (see MoveWindow).</summary>
        static bool justMoved;

        static string OldFolder => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetFullPath(Application.persistentDataPath))), OldCompany, Application.productName);
        static string OldKey => KeyStart + OldCompany + @"\" + Application.productName;

        // Before anything reads a setting or a save
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnStart()
        {
            justMoved = false;
            if (Application.companyName == OldCompany) return;
            foreach (string a in Environment.GetCommandLineArgs()) if (a == "-autotest") return; // tests have their own
            MoveFiles(OldFolder, Application.persistentDataPath);
            if (PlayerPrefs.GetInt(Done, 0) == 1) return;
            justMoved = MoveSettings(OldKey, "") > 0;
            PlayerPrefs.SetInt(Done, 1);
            PlayerPrefs.Save();
        }

        /// <summary>Full screen or a window, and how big: Unity reads that before we get a say, so set it once more.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void MoveWindow()
        {
            if (!justMoved || Application.isEditor) return;
            foreach (string a in Environment.GetCommandLineArgs()) if (a.StartsWith("-screen-")) return;
            int w = 0, h = 0, mode = -1;
            Read(OldKey, (name, value) =>
            {
                if (!(value is int v)) return;
                if (name == "Screenmanager Resolution Width") w = v;
                if (name == "Screenmanager Resolution Height") h = v;
                if (name == "Screenmanager Fullscreen mode") mode = v;
            });
            if (w < 640 || h < 360 || mode < 0 || mode > 3) return;
            Screen.SetResolution(w, h, (FullScreenMode)mode);
        }

        /// <summary>Copies the saves. Returns how many. A note in the new folder says it has been done.</summary>
        public static int MoveFiles(string from, string to)
        {
            int moved = 0;
            try
            {
                if (!Directory.Exists(from) || File.Exists(Path.Combine(to, Note))) return 0;
                Directory.CreateDirectory(to);
                foreach (string file in Directory.GetFiles(from))
                {
                    string name = Path.GetFileName(file);
                    if (name.StartsWith("autotest-") || !(name.EndsWith(".json") || name.EndsWith(".json.old"))) continue;
                    string target = Path.Combine(to, name);
                    if (File.Exists(target)) continue;
                    File.Copy(file, target + ".moving", true); // so a crash halfway can't leave half a save
                    File.Move(target + ".moving", target);
                    moved++;
                }
                File.WriteAllText(Path.Combine(to, Note), $"Orbital Janitors now keeps its saves here. It copied {moved} of them from this folder, which it doesn't use any more:\r\n{from}\r\n");
                Debug.Log($"[MovingDay] copied {moved} saves");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't bring the old saves along ({e.Message}). The game tries again next time.");
            }
            return moved;
        }

        /// <summary>Copies the settings that aren't set yet. Returns how many.</summary>
        public static int MoveSettings(string fromKey, string prefix)
        {
            int moved = 0;
            Read(fromKey, (name, value) =>
            {
                // Unity's own, and the ones from tests
                if (name.StartsWith("unity", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Screenmanager") || name.StartsWith("autotest.")) return;
                if (PlayerPrefs.HasKey(prefix + name)) return;
                if (value is int i) PlayerPrefs.SetInt(prefix + name, i);
                else if (value is float f) PlayerPrefs.SetFloat(prefix + name, f);
                else PlayerPrefs.SetString(prefix + name, (string)value);
                moved++;
            });
            if (moved > 0) Debug.Log($"[MovingDay] copied {moved} settings");
            return moved;
        }

        /// <summary>
        /// Goes through everything Unity has kept under a registry key. It writes "name_h123456", with whole numbers as
        /// 4 bytes, fractions as 8 (both called DWORD) and text as bytes that end in a zero.
        /// </summary>
        static void Read(string key, Action<string, object> found)
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (RegOpenKeyExW(CurrentUser, key, 0, 0x20019 /* read only */, out IntPtr k) != 0) return;
            try
            {
                for (uint n = 0; n < 1000; n++)
                {
                    var name = new StringBuilder(16384);
                    uint nameLength = (uint)name.Capacity, size = 0;
                    int result = RegEnumValueW(k, n, name, ref nameLength, IntPtr.Zero, out uint type, null, ref size);
                    if (result != 0 && result != MoreData) break;
                    var data = new byte[size];
                    nameLength = (uint)name.Capacity;
                    if (RegEnumValueW(k, n, name, ref nameLength, IntPtr.Zero, out type, data, ref size) != 0) continue;
                    string plain = name.ToString();
                    int end = plain.LastIndexOf("_h", StringComparison.Ordinal);
                    if (end <= 0) continue;
                    plain = plain.Substring(0, end);
                    if (type == 4 && size == 4) found(plain, BitConverter.ToInt32(data, 0));
                    else if (type == 4 && size == 8) found(plain, (float)BitConverter.ToDouble(data, 0));
                    else if (type == 3) found(plain, Encoding.UTF8.GetString(data, 0, (int)size).TrimEnd('\0'));
                }
            }
            catch (Exception e) { Debug.LogWarning($"Couldn't bring the old settings along: {e.Message}"); }
            finally { RegCloseKey(k); }
#endif
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        static readonly IntPtr CurrentUser = new IntPtr(unchecked((int)0x80000001));
        const int MoreData = 234;
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyExW(IntPtr key, string sub, uint options, uint access, out IntPtr result);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegEnumValueW(IntPtr key, uint index, StringBuilder name, ref uint nameLength, IntPtr reserved, out uint type, byte[] data, ref uint size);
        [DllImport("advapi32.dll")] static extern int RegCloseKey(IntPtr key);
#endif
    }
}
