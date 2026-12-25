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
        public long finds;                 // secrets, closet gear and the chart (see Finds)
        public int missions;               // bit per mission that has paid out
        public int parts;                  // bit per ship part that has been found
        public long trashGone;             // bit per trash pile that has been picked up
        public int cleaned;                // the most of it that was ever clean, in thousandths
    }

    /// <summary>What a friend owns on this crew, so it's waiting for them next time.</summary>
    [Serializable]
    public class MemberSave
    {
        public string id = "";
        public int kit;                    // version 4 and older (see OldKit)
        public LockerSave locker = new LockerSave();
    }

    /// <summary>The crew's progress. Lives on the host's PC; whoever hosts brings their crew.</summary>
    [Serializable]
    public class CrewSaveData
    {
        public int version = 5;
        public int bank;
        public LockerSave locker = new LockerSave();                // the host's own guns, upgrades and trash
        public MemberSave[] members = new MemberSave[0];            // and everyone else's
        public int refund;                                          // paid back for the old upgrades; told once
        public int kit;                                             // version 4 and older, like members[].kit
        public int[] upgrades = new int[0];                         // version 3 and older, when upgrades were shared
        public int seed;                                            // dirt pattern, fuse spots and breaker order
        public int station, unlocked;                               // where you are, furthest you can go
        public StationSave[] stations = new StationSave[0];

        public bool Started => seed != 0;
        public long FindsOf(int s) => stations[s].finds;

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
                for (int i = 0; upgrades != null && i < upgrades.Length && i < OldKit.Costs.Length; i++) kit |= Mathf.Clamp(upgrades[i], 0, OldKit.Costs[i].Length) << (i * 3);
                for (int i = 0; i < stations.Length; i++)
                    for (int g = 0; g < CrewData.Stations[i].gear.Length; g++)
                        if (Finds.HasGear(stations[i].finds, g) && Locker.IsPersonal(CrewData.Stations[i].gear[g].gear)) kit |= 1 << (OldKit.GearShift + (int)CrewData.Stations[i].gear[g].gear);
                upgrades = new int[0];
            }
            if (locker == null) locker = new LockerSave();
            foreach (var m in members) if (m.locker == null) m.locker = new LockerSave();
            if (version < 5) // guns got trees of their own: everybody keeps their guns, and the old upgrades are paid back
            {
                refund = OldKit.Convert(ref kit, locker);
                foreach (var m in members) refund += OldKit.Convert(ref m.kit, m.locker);
                bank += refund;
                foreach (var s in stations) // repairs that are done had their parts
                    for (int r = 0; r < 8; r++)
                        if ((s.repairs & (1 << r)) != 0) s.parts |= ((1 << CrewData.PartsPerRepair) - 1) << (r * CrewData.PartsPerRepair);
            }
            for (int i = 0; i + 1 < stations.Length; i++) // a crew that got everything ready before the next station was built
                if (i <= unlocked && stations[i].repairs == (1 << CrewData.Stations[i].repairs.Length) - 1) unlocked = Mathf.Max(unlocked, i + 1);
            unlocked = Mathf.Clamp(unlocked, 0, stations.Length - 1);
            station = Mathf.Clamp(station, 0, unlocked);
            bank = Mathf.Max(0, bank);
            version = 5;
        }
    }

    /// <summary>
    /// Version 4 and older kept what somebody owns in one int: three bits for each of five upgrades, then
    /// a bit for the Sudslinger and one for the cannon.
    /// </summary>
    static class OldKit
    {
        public const int GearShift = 20;
        public static readonly int[][] Costs =
        {
            new[] { 120, 260, 450, 700 }, new[] { 100, 220, 400, 650 }, new[] { 80, 180, 320 }, new[] { 90, 200, 350 }, new[] { 70, 160, 300 },
        };

        /// <summary>Moves the guns to the new locker and returns what the upgrades had cost.</summary>
        public static int Convert(ref int kit, LockerSave to)
        {
            var k = to.Open();
            int back = 0;
            if ((kit & (1 << GearShift)) != 0) k = k.WithGun(Armory.Squirt).WithGun(Armory.Slinger);
            if ((kit & (2 << GearShift)) != 0) k = k.WithGun(Armory.Cannon);
            for (int i = 0; i < Costs.Length; i++)
                for (int l = 0; l < Mathf.Min((kit >> (i * 3)) & 7, Costs[i].Length); l++) back += Costs[i][l];
            to.Put(k);
            kit = 0;
            return back;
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
