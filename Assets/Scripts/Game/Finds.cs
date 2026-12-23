using System;

namespace OrbitalJanitors
{
    /// <summary>Things waiting in a janitor's closet.</summary>
    public enum Gear { Sudslinger, SudsCannon, ShipDuck }

    /// <summary>Lasting extras from secrets and from finding every secret on a station.</summary>
    public enum Perk { None, Jump, Refill, Thrust, Range, Pay, Discount }

    public enum SecretKind { Collectible, SuitUpgrade, Objective }

    public class GearDef
    {
        public Gear gear;
        public string name, blurb;
    }

    /// <summary>One hidden thing per room. Hints show in the notebook until it's found.</summary>
    public class SecretDef
    {
        public string room, name, hint, found;
        public SecretKind kind;
        public Perk perk;
        public int steps = 1;   // up to 3: valves to shut, songs to play
    }

    /// <summary>What you get, for good, for finding every secret on a station.</summary>
    public class BuffDef
    {
        public string name, blurb;
        public Perk perk;
    }

    /// <summary>
    /// What's been found on one station, in one int: three bits per secret (one per step), then the
    /// closet's gear, then whether somebody wiped the start-up chart, then whether anyone has been here.
    /// </summary>
    public static class Finds
    {
        public const int GearShift = 24, ChartWiped = 1 << 27, BeenHere = 1 << 28;

        public static int StepBit(int secret, int step) => 1 << (secret * 3 + step);
        public static int GearBit(int slot) => 1 << (GearShift + slot);
        public static int Steps(int finds, int secret) => (finds >> (secret * 3)) & 7;
        public static bool HasGear(int finds, int slot) => (finds & GearBit(slot)) != 0;

        public static bool Found(int finds, int station, int secret)
        {
            int all = (1 << CrewData.Stations[station].secrets[secret].steps) - 1;
            return (Steps(finds, secret) & all) == all;
        }

        public static int Count(int finds, int station)
        {
            int n = 0;
            for (int i = 0; i < CrewData.Stations[station].secrets.Length; i++) if (Found(finds, station, i)) n++;
            return n;
        }

        public static bool FoundAll(int finds, int station) => Count(finds, station) == CrewData.Stations[station].secrets.Length;

        /// <summary>Does this crew own it? `of` gives the finds of each station.</summary>
        public static bool Owns(Gear g, Func<int, int> of)
        {
            for (int s = 0; s < CrewData.Stations.Length; s++)
            {
                var list = CrewData.Stations[s].gear;
                for (int i = 0; i < list.Length; i++) if (list[i].gear == g && HasGear(of(s), i)) return true;
            }
            return false;
        }

        public static bool Has(Perk p, Func<int, int> of)
        {
            for (int s = 0; s < CrewData.Stations.Length; s++)
            {
                var def = CrewData.Stations[s];
                int f = of(s);
                if (f == 0) continue;
                for (int i = 0; i < def.secrets.Length; i++) if (def.secrets[i].perk == p && Found(f, s, i)) return true;
                if (def.buff.perk == p && FoundAll(f, s)) return true;
            }
            return false;
        }
    }
}
