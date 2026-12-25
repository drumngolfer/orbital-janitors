using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>Per-PC settings, kept in PlayerPrefs.</summary>
    public static class GameSettings
    {
        /// <summary>Set by the autotest so test runs never change your own settings.</summary>
        public static string Prefix = "";

        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat(Prefix + "sensitivity", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "sensitivity", Mathf.Clamp(value, 0.2f, 4f));
        }

        public static float Volume
        {
            get => PlayerPrefs.GetFloat(Prefix + "volume", 0.8f);
            set
            {
                PlayerPrefs.SetFloat(Prefix + "volume", Mathf.Clamp01(value));
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(Prefix + "invertY", 0) == 1;
            set => PlayerPrefs.SetInt(Prefix + "invertY", value ? 1 : 0);
        }

        /// <summary>The player's choice on top of the automatic size: 1 is normal.</summary>
        public static float TextSize
        {
            get => PlayerPrefs.GetFloat(Prefix + "textSize", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "textSize", Mathf.Clamp(value, 0.7f, 2f));
        }

        /// <summary>Picture quality (see PictureQuality). Until you pick one, whatever suits the graphics card.</summary>
        public static int Quality
        {
            get
            {
                int q = PlayerPrefs.GetInt(Prefix + "quality", -1);
                return q < 0 ? PictureQuality.Suggested : q;
            }
            set
            {
                PlayerPrefs.SetInt(Prefix + "quality", Mathf.Clamp(value, 0, PictureQuality.Names.Length - 1));
                PictureQuality.Apply();
            }
        }

        public static bool FpsCounter
        {
            get => PlayerPrefs.GetInt(Prefix + "fpsCounter", 0) == 1;
            set => PlayerPrefs.SetInt(Prefix + "fpsCounter", value ? 1 : 0);
        }

        // ---- Controllers ----

        public static float StickSensitivity
        {
            get => PlayerPrefs.GetFloat(Prefix + "stickSensitivity", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "stickSensitivity", Mathf.Clamp(value, 0.3f, 2.5f));
        }

        public static bool InvertStick
        {
            get => PlayerPrefs.GetInt(Prefix + "invertStick", 0) == 1;
            set => PlayerPrefs.SetInt(Prefix + "invertStick", value ? 1 : 0);
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(Prefix + "vibration", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "vibration", value ? 1 : 0);
        }

        /// <summary>Power cuts, floating and so on, on stations that have them. The host's setting counts for everyone.</summary>
        public static bool StationEvents
        {
            get => PlayerPrefs.GetInt(Prefix + "stationEvents", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "stationEvents", value ? 1 : 0);
        }

        /// <summary>Set by the autotest.</summary>
        public static ButtonNames? ButtonNamesOverride;

        public static ButtonNames ButtonNames
        {
            get => ButtonNamesOverride ?? (ButtonNames)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "buttonNames", 0), 0, 3);
            set => PlayerPrefs.SetInt(Prefix + "buttonNames", (int)value);
        }

        // ---- Playing together ----

        public static VoiceMode VoiceMode
        {
            get => (VoiceMode)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "voiceMode", (int)VoiceMode.HoldToTalk), 0, 2);
            set => PlayerPrefs.SetInt(Prefix + "voiceMode", (int)value);
        }

        /// <summary>How loud the others are, on top of the main volume.</summary>
        public static float VoiceVolume
        {
            get => PlayerPrefs.GetFloat(Prefix + "voiceVolume", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "voiceVolume", Mathf.Clamp(value, 0f, 2f));
        }

        /// <summary>With an open microphone: anything louder than this goes out (decibels).</summary>
        public static float VoiceThreshold
        {
            get => PlayerPrefs.GetFloat(Prefix + "voiceThreshold", -42f);
            set => PlayerPrefs.SetFloat(Prefix + "voiceThreshold", Mathf.Clamp(value, -60f, 0f));
        }

        /// <summary>Empty for whichever one Windows uses.</summary>
        public static string MicName
        {
            get => PlayerPrefs.GetString(Prefix + "micName", "");
            set => PlayerPrefs.SetString(Prefix + "micName", value);
        }

        /// <summary>When hosting: ask the router to let friends in from the internet.</summary>
        public static bool OpenToInternet
        {
            get => PlayerPrefs.GetInt(Prefix + "openToInternet", 0) == 1;
            set => PlayerPrefs.SetInt(Prefix + "openToInternet", value ? 1 : 0);
        }

        /// <summary>Set by the autotest so test runs don't change your saved name.</summary>
        public static string NameOverride;

        /// <summary>Empty if you haven't typed one: then you go by your janitor's name.</summary>
        public static string PlayerName
        {
            get => string.IsNullOrEmpty(NameOverride) ? RawPlayerName.Trim() : NameOverride;
            set => PlayerPrefs.SetString(Prefix + "playerName", Clean(value));
        }

        public static string RawPlayerName => PlayerPrefs.GetString(Prefix + "playerName", "");

        /// <summary>Which janitor you are (see Cast). One you no longer own turns back into the first.</summary>
        public static int Look
        {
            get
            {
                int look = LookOverride ?? Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "look", 0), 0, Cast.Names.Length - 1);
                return LookOverride != null || Wardrobe.Owns(Wardrobe.Shelf.Character, look) ? look : 0;
            }
            set => PlayerPrefs.SetInt(Prefix + "look", value);
        }

        /// <summary>What you wear over your overalls (see Wardrobe).</summary>
        public static int Costume
        {
            get
            {
                int c = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "costume", 0), 0, Wardrobe.Costumes.Length - 1);
                return Wardrobe.Owns(Wardrobe.Shelf.Costume, c) ? c : 0;
            }
            set => PlayerPrefs.SetInt(Prefix + "costume", value);
        }

        /// <summary>What you've bought from the box monsters: a bit each.</summary>
        public static int Bought(Wardrobe.Shelf s) => PlayerPrefs.GetInt(Prefix + "bought" + s, 0);
        public static void SetBought(Wardrobe.Shelf s, int bits)
        {
            PlayerPrefs.SetInt(Prefix + "bought" + s, bits);
            Save();
        }

        /// <summary>Set by the autotest.</summary>
        public static int? LookOverride;

        /// <summary>How a host recognises you next time. Made up once, and says nothing about you or your PC.</summary>
        public static string CrewId
        {
            get
            {
                if (!string.IsNullOrEmpty(NameOverride)) return "test-" + NameOverride;
                string id = PlayerPrefs.GetString(Prefix + "crewId", "");
                if (id == "")
                {
                    PlayerPrefs.SetString(Prefix + "crewId", id = System.Guid.NewGuid().ToString("N"));
                    Save();
                }
                return id;
            }
        }

        /// <summary>Names travel as a 32-byte string, so keep them short and plain.</summary>
        public static string Clean(string name)
        {
            if (name == null) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in name)
                if (c >= 32 && c < 127 && sb.Length < 16) sb.Append(c);
            return sb.ToString();
        }

        public static void ApplyOnStart()
        {
            AudioListener.volume = Volume;
            PictureQuality.Apply();
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
