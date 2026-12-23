using System;
using System.IO;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>What's been done on one station.</summary>
    [Serializable]
    public class StationSave
    {
        public int[] clean = new int[0];   // ids of everything that's spotless
        public int fusesFound, fusesIn;    // bit per fuse
        public bool power, bonusPaid;
        public int repairs;                // bit per ship repair
        public int finds;                  // secrets, closet gear and the chart (see Finds)
        public int missions;               // bit per mission that has paid out
    }

    /// <summary>What a friend owns on this crew, so it's waiting for them next time.</summary>
    [Serializable]
    public class MemberSave
    {
        public string id = "";
        public int kit;                    // see Kits
    }

    /// <summary>The crew's progress. Lives on the host's PC; whoever hosts brings their crew.</summary>
    [Serializable]
    public class CrewSaveData
    {
        public int version = 4;
        public int bank;
        public int kit;                                             // the host's own upgrades and gear (see Kits)
        public MemberSave[] members = new MemberSave[0];            // and everyone else's
        public int[] upgrades = new int[0];                         // version 3 and older, when upgrades were shared
        public int seed;                                            // dirt pattern, fuse spots and breaker order
        public int station, unlocked;                               // where you are, furthest you can go
        public StationSave[] stations = new StationSave[0];

        public bool Started => seed != 0;
        public int FindsOf(int s) => stations[s].finds;

        public void Normalize()
        {
            if (members == null) members = new MemberSave[0];
            if (stations == null) stations = new StationSave[0];
            if (stations.Length != CrewData.Stations.Length) Array.Resize(ref stations, CrewData.Stations.Length);
            for (int i = 0; i < stations.Length; i++)
            {
                if (stations[i] == null) stations[i] = new StationSave();
                if (stations[i].clean == null) stations[i].clean = new int[0];
            }
            if (version == 2) // from before the closets: anyone who had got going keeps their gun
                for (int i = 0; i < stations.Length; i++)
                    if (stations[i].power || stations[i].clean.Length > 0 || i < unlocked)
                        for (int g = 0; g < CrewData.Stations[i].gear.Length; g++) stations[i].finds |= Finds.GearBit(g);
            if (version < 4) // the host keeps what the whole crew used to share
            {
                for (int i = 0; upgrades != null && i < upgrades.Length && i < CrewData.Upgrades.Length; i++)
                    kit = Kits.WithLevel(kit, i, Mathf.Clamp(upgrades[i], 0, CrewData.Upgrades[i].MaxLevel));
                for (int i = 0; i < stations.Length; i++)
                    for (int g = 0; g < CrewData.Stations[i].gear.Length; g++)
                        if (Finds.HasGear(stations[i].finds, g) && Kits.IsPersonal(CrewData.Stations[i].gear[g].gear)) kit = Kits.With(kit, CrewData.Stations[i].gear[g].gear);
                upgrades = new int[0];
            }
            unlocked = Mathf.Clamp(unlocked, 0, stations.Length - 1);
            station = Mathf.Clamp(station, 0, unlocked);
            bank = Mathf.Max(0, bank);
            version = 4;
        }
    }

    public static class CrewSave
    {
        /// <summary>File name inside the game's save folder. The autotest uses its own.</summary>
        public static string FileName = "crew.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static CrewSaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var data = JsonUtility.FromJson<CrewSaveData>(File.ReadAllText(FilePath));
                    if (data != null && data.version < 2)
                    {
                        // From the old one-room version: nothing in it fits any more. Keep a copy, start again.
                        File.Copy(FilePath, FilePath + ".old", true);
                        data = null;
                    }
                    if (data != null)
                    {
                        data.Normalize();
                        return data;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read the crew save ({e.Message}); starting a new crew.");
            }
            var fresh = new CrewSaveData();
            fresh.Normalize();
            return fresh;
        }

        public static void Save(CrewSaveData data)
        {
            try
            {
                // Write to a temp file first so a crash mid-write can't corrupt the save.
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
                else File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't save the crew: {e.Message}");
            }
        }

        public static void Erase()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning($"Couldn't erase the crew save: {e.Message}"); }
        }
    }
}
