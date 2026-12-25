using System;

namespace OrbitalJanitors
{
    /// <summary>Things waiting in a janitor's closet.</summary>
    public enum Gear { SquirtGun, SudsCannon, ShipDuck, TwinNozzle, ShipNeon }

    /// <summary>Lasting extras from secrets and from finding every secret on a station.</summary>
    public enum Perk { None, Jump, Refill, Thrust, Range, Pay, Discount, Speed, Power, Shine }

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
    /// What's been found on one station, in one number: three bits per secret (one per step) for the first
    /// eight, the closet's gear, whether somebody wiped the start-up chart, whether anyone has been here,
    /// and from bit 32 the rest of the secrets. (It was an int once, so the first 32 bits never change.)
    /// </summary>
    public static class Finds
    {
        public const int GearShift = 24, Most = 18;
        public const long ChartWiped = 1L << 27, BeenHere = 1L << 28;

        static int Shift(int secret) => secret < 8 ? secret * 3 : 32 + (secret - 8) * 3;

        public static long StepBit(int secret, int step) => 1L << (Shift(secret) + step);
        public static long GearBit(int slot) => 1L << (GearShift + slot);
        public static int Steps(long finds, int secret) => (int)(finds >> Shift(secret)) & 7;
        public static bool HasGear(long finds, int slot) => (finds & GearBit(slot)) != 0;

        public static bool Found(long finds, int station, int secret)
        {
            int all = (1 << CrewData.Stations[station].secrets[secret].steps) - 1;
            return (Steps(finds, secret) & all) == all;
        }

        public static int Count(long finds, int station)
        {
            int n = 0;
            for (int i = 0; i < CrewData.Stations[station].secrets.Length; i++) if (Found(finds, station, i)) n++;
            return n;
        }

        public static bool FoundAll(long finds, int station) => Count(finds, station) == CrewData.Stations[station].secrets.Length;

        /// <summary>Does this crew own it? `of` gives the finds of each station.</summary>
        public static bool Owns(Gear g, Func<int, long> of)
        {
            for (int s = 0; s < CrewData.Stations.Length; s++)
            {
                var list = CrewData.Stations[s].gear;
                for (int i = 0; i < list.Length; i++) if (list[i].gear == g && HasGear(of(s), i)) return true;
            }
            return false;
        }

        public static bool Has(Perk p, Func<int, long> of)
        {
            for (int s = 0; s < CrewData.Stations.Length; s++)
            {
                var def = CrewData.Stations[s];
                long f = of(s);
                if (f == 0) continue;
                for (int i = 0; i < def.secrets.Length; i++) if (def.secrets[i].perk == p && Found(f, s, i)) return true;
                if (def.buff.perk == p && FoundAll(f, s)) return true;
            }
            return false;
        }
    }
}
