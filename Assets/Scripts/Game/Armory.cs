using System;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>What one more level of something does.</summary>
    public enum Stat { Power, Width, Reach, AltSize, Reload, AltCount, Fuel, Walk, Grab }

    /// <summary>How a gun, or its alternative fire, throws water.</summary>
    public enum FireMode { Stream, Sweep, Pinpoint, Balloon, Bubble, Barrage }

    /// <summary>One line on a workbench: many small levels, each a bit dearer than the last.</summary>
    public class PartDef
    {
        public string name, effect;     // "Pump Pressure", "+8% cleaning power"
        public Stat stat;
        public float step;              // share per level; metres, seconds or a count for Reach, Fuel, Grab and AltCount
        public int levels, cost;        // cost of the first level
        public float growth = 1.3f;
        public int rank;                // cleaning rank for the first level
        public float every = 2f;        // and one rank more every so many levels
        public bool forAlt;             // only useful once the alternative fire is unlocked

        public int CostOf(int level) => Mathf.RoundToInt(cost * Mathf.Pow(growth, level) / 5f) * 5;
        public int RankFor(int level) => rank + Mathf.FloorToInt(level / every);
    }

    /// <summary>A gun: how it cleans before any upgrades, its alternative fire and its own upgrades.</summary>
    public class GunDef
    {
        public string name, blurb;
        public int price, rank;         // at the terminal; price 0 means it's found, not sold
        public string found;            // where, for the ones that aren't sold
        public FireMode mode = FireMode.Stream;
        public float radius, strength, range;
        public float reload;            // seconds between shots, for the ones that fire shots

        public string altName, altBlurb;
        public int altPrice, altRank;
        public FireMode alt;
        public float altRadius, altStrength, altRange, altReload;

        public PartDef[] parts;
        public Vector3 muzzle;          // on the model, for the water
    }

    /// <summary>All the guns and everything the terminal sells. Tune numbers here.</summary>
    public static class Armory
    {
        public const int Squirt = 0, Slinger = 1, Geyser = 2, Cannon = 3;
        public const int Suit = 4, Slots = 6; // the tab after the guns; upgrades per tab

        public static readonly GunDef[] Guns =
        {
            new GunDef
            {
                name = "Squirt Gun", blurb = "It is small, it is plastic, and it was in the lost property box. Everybody starts somewhere.", found = "It is in the closet on Bay 7.",
                radius = 0.3f, strength = 0.4f, range = 5.5f, muzzle = new Vector3(0f, 0.012f, 0.21f),
                alt = FireMode.Balloon, altName = "Water Balloon", altBlurb = "Lobs a balloon that washes a patch as wide as a chair. It takes a few seconds to blow up the next one.",
                altPrice = 150, altRank = 1, altRadius = 0.75f, altStrength = 0.8f, altRange = 11f, altReload = 4f,
                parts = new[]
                {
                    new PartDef { name = "Pump Pressure", effect = "+8% cleaning power", stat = Stat.Power, step = 0.08f, levels = 6, cost = 40, growth = 1.35f },
                    new PartDef { name = "Wider Nozzle", effect = "+6% spray width", stat = Stat.Width, step = 0.06f, levels = 6, cost = 45, growth = 1.35f },
                    new PartDef { name = "Longer Squirt", effect = "+0.4 m range", stat = Stat.Reach, step = 0.4f, levels = 4, cost = 35, growth = 1.4f },
                    new PartDef { name = "Bigger Balloons", effect = "+8% balloon size", stat = Stat.AltSize, step = 0.08f, levels = 5, cost = 50, growth = 1.35f, rank = 1, forAlt = true },
                    new PartDef { name = "Stronger Lungs", effect = "6% less waiting between balloons", stat = Stat.Reload, step = 0.06f, levels = 5, cost = 45, growth = 1.35f, rank = 1, forAlt = true },
                },
            },
            new GunDef
            {
                name = "Sudslinger", blurb = "A proper water blaster with a proper motor. It has only been recalled twice.",
                price = 500, rank = 2, radius = 0.38f, strength = 0.45f, range = 7f, muzzle = new Vector3(0f, 0f, 0.35f),
                alt = FireMode.Sweep, altName = "Floor Sweeper", altBlurb = "Hold it to spray a fan as wide as a broom. It is weaker, but floors have never been so nervous.",
                altPrice = 400, altRank = 4, altRadius = 0.32f, altStrength = 0.34f, altRange = 5.5f,
                parts = new[]
                {
                    new PartDef { name = "Motor Pressure", effect = "+8% cleaning power", stat = Stat.Power, step = 0.08f, levels = 8, cost = 90, rank = 2 },
                    new PartDef { name = "Fan Tip", effect = "+6% spray width", stat = Stat.Width, step = 0.06f, levels = 8, cost = 95, rank = 2 },
                    new PartDef { name = "Hose Extension", effect = "+0.5 m range", stat = Stat.Reach, step = 0.5f, levels = 5, cost = 80, growth = 1.35f, rank = 2 },
                    new PartDef { name = "Wider Sweep", effect = "+8% sweep width", stat = Stat.AltSize, step = 0.08f, levels = 5, cost = 100, growth = 1.35f, rank = 4, forAlt = true },
                },
            },
            new GunDef
            {
                name = "Geyser", blurb = "It was built to put out rocket fires. Please hold on to it with both hands.",
                price = 2200, rank = 9, radius = 0.5f, strength = 0.6f, range = 8f, muzzle = new Vector3(0f, 0.004f, 0.44f),
                alt = FireMode.Pinpoint, altName = "Pinpoint Jet", altBlurb = "Hold it for a thin, fierce jet that reaches the highest corners from the floor.",
                altPrice = 1000, altRank = 11, altRadius = 0.26f, altStrength = 0.95f, altRange = 15f,
                parts = new[]
                {
                    new PartDef { name = "Turbine Pressure", effect = "+8% cleaning power", stat = Stat.Power, step = 0.08f, levels = 8, cost = 220, growth = 1.25f, rank = 9 },
                    new PartDef { name = "Bigger Barrel", effect = "+6% spray width", stat = Stat.Width, step = 0.06f, levels = 8, cost = 230, growth = 1.25f, rank = 9 },
                    new PartDef { name = "Fire Hose", effect = "+0.5 m range", stat = Stat.Reach, step = 0.5f, levels = 5, cost = 180, growth = 1.3f, rank = 9 },
                    new PartDef { name = "Thicker Jet", effect = "+10% jet width", stat = Stat.AltSize, step = 0.1f, levels = 5, cost = 220, growth = 1.3f, rank = 11, forAlt = true },
                },
            },
            new GunDef
            {
                name = "Suds Cannon", blurb = "One shot, one enormous bubble, one very clean wall.", found = "It is in the closet at The Greasy Spoon.",
                mode = FireMode.Bubble, radius = 1.1f, strength = 0.9f, range = 14f, reload = 2.6f, muzzle = new Vector3(0f, 0.01f, 0.36f),
                alt = FireMode.Barrage, altName = "Bubble Barrage", altBlurb = "Fires three bubbles at once in a wide spread. Nobody has ever needed this, and everybody has wanted it.",
                altPrice = 900, altRank = 12, altRadius = 0.85f, altStrength = 0.8f, altRange = 12f, altReload = 5f,
                parts = new[]
                {
                    new PartDef { name = "Bigger Bubbles", effect = "+6% bubble size", stat = Stat.Width, step = 0.06f, levels = 8, cost = 180, growth = 1.25f, rank = 10 },
                    new PartDef { name = "Stronger Soap", effect = "+8% cleaning power", stat = Stat.Power, step = 0.08f, levels = 6, cost = 160, growth = 1.25f, rank = 10 },
                    new PartDef { name = "Quicker Reload", effect = "5% less waiting between shots", stat = Stat.Reload, step = 0.05f, levels = 8, cost = 170, growth = 1.25f, rank = 10 },
                    new PartDef { name = "Long Throw", effect = "+1 m range", stat = Stat.Reach, step = 1f, levels = 4, cost = 120, rank = 10 },
                    new PartDef { name = "Extra Bubble", effect = "one more bubble in a barrage", stat = Stat.AltCount, step = 1f, levels = 3, cost = 450, growth = 1.5f, rank = 12, every = 1f, forAlt = true },
                },
            },
        };

        /// <summary>Not a gun, but sold at the same counter.</summary>
        public static readonly PartDef[] SuitParts =
        {
            new PartDef { name = "Jetpack Tank", effect = "+0.4 seconds in the air", stat = Stat.Fuel, step = 0.4f, levels = 8, cost = 60 },
            new PartDef { name = "Moon Boots", effect = "+5% walking speed", stat = Stat.Walk, step = 0.05f, levels = 6, cost = 60, growth = 1.35f },
            new PartDef { name = "Litter Picker", effect = "pick up trash from 0.7 m further away", stat = Stat.Grab, step = 0.7f, levels = 3, cost = 50, growth = 1.5f },
        };

        public static readonly int Tabs = Guns.Length + 1;
        public static PartDef[] PartsOf(int tab) => tab < Guns.Length ? Guns[tab].parts : SuitParts;
        public static string TabName(int tab) => tab < Guns.Length ? Guns[tab].name : "Suit";

        /// <summary>The gun you get for a piece of gear from a closet, or -1.</summary>
        public static int GunOf(Gear g) => g == Gear.SquirtGun ? Squirt : g == Gear.SudsCannon ? Cannon : -1;

        /// <summary>What the Twin Nozzle from the mall's closet does to every gun you own.</summary>
        public const float NozzleWidth = 1.15f;

        // ---------- What a gun does with somebody's upgrades on it ----------

        /// <summary>Everything one kind of upgrade adds up to.</summary>
        public static float Sum(in Locker kit, int tab, Stat stat)
        {
            float sum = 0f;
            var parts = PartsOf(tab);
            for (int i = 0; i < parts.Length; i++) if (parts[i].stat == stat) sum += parts[i].step * kit.Level(tab, i);
            return sum;
        }

        /// <summary>One gun in one person's hands.</summary>
        public struct Specs
        {
            public FireMode mode;
            public float radius, strength, range, reload;
            public int count;
        }

        public static Specs Of(in Locker kit, int gun, bool alt)
        {
            var g = Guns[gun];
            float power = 1f + Sum(kit, gun, Stat.Power), more = kit.Nozzle ? NozzleWidth : 1f, width = (1f + Sum(kit, gun, Stat.Width)) * more, reach = Sum(kit, gun, Stat.Reach), quick = 1f - Sum(kit, gun, Stat.Reload);
            // The alternative fire shares the gun's pressure, and has its own size.
            return alt
                ? new Specs { mode = g.alt, radius = g.altRadius * (1f + Sum(kit, gun, Stat.AltSize)) * more, strength = g.altStrength * power, range = g.altRange + reach, reload = g.altReload * quick, count = 3 + Mathf.RoundToInt(Sum(kit, gun, Stat.AltCount)) }
                : new Specs { mode = g.mode, radius = g.radius * width, strength = g.strength * power, range = g.range + reach, reload = g.reload * quick, count = 1 };
        }

        // ---------- Cleaning rank ----------

        /// <summary>One rank for every tenth of a station the crew has ever cleaned.</summary>
        public const int PermillePerRank = 100;
        public static int RankAt(int career) => career / PermillePerRank;

        static readonly string[] RankNames =
        {
            "Trainee", "Puddle Pusher", "Smudge Spotter", "Grime Fighter", "Stain Tamer", "Suds Sergeant", "Mould Buster", "Captain Clean", "Dust Detective", "Polish Professor",
            "Pride of Bay 7", "Grease Wrestler", "Gravy Graduate", "Spill Specialist", "Crumb Commander", "Sauce Surgeon", "Fryer Tamer", "Duke of Drains", "Baron of Bleach", "Grand Mopmaster",
            "Lobby Legend", "Pillow Plumper", "Towel Folder", "Lord of the Linen", "Bath Bomb Expert", "Minibar Inspector", "Chandelier Climber", "Five-Star Scrubber", "Keeper of the Keys", "Gravity's Favourite",
            "Cleanest Being in Space",
        };
        public static string RankName(int rank) => RankNames[Mathf.Clamp(rank, 0, RankNames.Length - 1)];
        public static int TopRank => CrewData.Stations.Length * 1000 / PermillePerRank;
    }

    /// <summary>
    /// What one janitor owns: guns, alternative fires and upgrade levels. Money and secrets are shared by the
    /// crew, but this is your own. Small enough to travel as it is.
    /// </summary>
    public struct Locker : INetworkSerializeByMemcpy, IEquatable<Locker>
    {
        ulong low, high;        // four bits for each upgrade's level
        int flags, unused;      // guns, then alternative fires, then add-ons, then whether the host has filled this in

        const int AltShift = 8, NozzleBit = 1 << 16, KnownBit = 1 << 30;

        /// <summary>Set once the host has said what somebody owns.</summary>
        public bool Known => (flags & KnownBit) != 0;
        public Locker AsKnown() { var k = this; k.flags |= KnownBit; return k; }

        public bool Owns(int gun) => gun >= 0 && (flags & (1 << gun)) != 0;
        public bool HasAlt(int gun) => gun >= 0 && (flags & (1 << (AltShift + gun))) != 0;
        public bool Armed => (flags & 255) != 0;
        public bool Nozzle => (flags & NozzleBit) != 0;
        public bool Has(Gear g) => g == Gear.TwinNozzle ? Nozzle : Owns(Armory.GunOf(g));
        public Locker WithGear(Gear g)
        {
            if (g != Gear.TwinNozzle) return WithGun(Armory.GunOf(g));
            var k = this;
            k.flags |= NozzleBit;
            return k;
        }

        public int Level(int tab, int slot)
        {
            int n = tab * Armory.Slots + slot;
            return (int)((n < 16 ? low >> (n * 4) : high >> ((n - 16) * 4)) & 15);
        }

        public Locker WithGun(int gun) { var k = this; if (gun >= 0) k.flags |= 1 << gun; return k; }
        public Locker WithAlt(int gun) { var k = this; k.flags |= 1 << (AltShift + gun); return k; }
        public Locker WithLevel(int tab, int slot, int level)
        {
            var k = this;
            int n = tab * Armory.Slots + slot;
            if (n < 16) k.low = (k.low & ~(15UL << (n * 4))) | (ulong)level << (n * 4);
            else k.high = (k.high & ~(15UL << ((n - 16) * 4))) | (ulong)level << ((n - 16) * 4);
            return k;
        }

        public bool Equals(Locker o) => low == o.low && high == o.high && flags == o.flags;
        public override bool Equals(object o) => o is Locker l && Equals(l);
        public override int GetHashCode() => (low, high, flags).GetHashCode();

        /// <summary>The ship's decorations are everybody's, because the ship is.</summary>
        public static bool IsPersonal(Gear g) => !IsForShip(g);
        public static bool IsForShip(Gear g) => g == Gear.ShipDuck || g == Gear.ShipNeon;
    }

    /// <summary>A locker the way it's written to disk.</summary>
    [Serializable]
    public class LockerSave
    {
        public int guns, alts, addons;          // a bit each
        public int[] levels = new int[0];       // tab by tab, see Armory.Slots
        public int trash;                       // pieces in the bin bag

        public Locker Open()
        {
            var k = new Locker();
            if ((addons & 1) != 0) k = k.WithGear(Gear.TwinNozzle);
            for (int g = 0; g < Armory.Guns.Length; g++)
            {
                if ((guns & (1 << g)) != 0) k = k.WithGun(g);
                if ((alts & (1 << g)) != 0) k = k.WithAlt(g);
            }
            for (int t = 0; t < Armory.Tabs; t++)
                for (int s = 0; s < Armory.PartsOf(t).Length; s++)
                {
                    int n = t * Armory.Slots + s;
                    if (levels != null && n < levels.Length) k = k.WithLevel(t, s, Mathf.Clamp(levels[n], 0, Armory.PartsOf(t)[s].levels));
                }
            return k;
        }

        public void Put(Locker k)
        {
            guns = alts = 0;
            addons = k.Nozzle ? 1 : 0;
            for (int g = 0; g < Armory.Guns.Length; g++)
            {
                if (k.Owns(g)) guns |= 1 << g;
                if (k.HasAlt(g)) alts |= 1 << g;
            }
            levels = new int[Armory.Tabs * Armory.Slots];
            for (int t = 0; t < Armory.Tabs; t++)
                for (int s = 0; s < Armory.PartsOf(t).Length; s++) levels[t * Armory.Slots + s] = k.Level(t, s);
        }
    }

    /// <summary>What the terminal sells, as one number, and whether it will sell it to you right now.</summary>
    public static class Counter
    {
        public enum No { None, Full, NoGun, NoAlt, Rank, Money, Ship }

        public static int Part(int tab, int slot) => tab * Armory.Slots + slot;
        public static int Gun(int gun) => 100 + gun;
        public static int Alt(int gun) => 200 + gun;

        /// <summary>Name, price before discounts and the rank it takes. False if there's no such thing.</summary>
        public static bool Find(int item, in Locker kit, out string name, out int cost, out int rank, out No no)
        {
            name = "";
            cost = rank = 0;
            no = No.None;
            if (item >= 200)
            {
                int g = item - 200;
                if (g >= Armory.Guns.Length) return false;
                (name, cost, rank) = (Armory.Guns[g].altName, Armory.Guns[g].altPrice, Armory.Guns[g].altRank);
                no = kit.HasAlt(g) ? No.Full : !kit.Owns(g) ? No.NoGun : No.None;
                return true;
            }
            if (item >= 100)
            {
                int g = item - 100;
                if (g >= Armory.Guns.Length) return false;
                (name, cost, rank) = (Armory.Guns[g].name, Armory.Guns[g].price, Armory.Guns[g].rank);
                no = kit.Owns(g) ? No.Full : cost == 0 ? No.NoGun : No.None;
                return true;
            }
            int tab = item / Armory.Slots, slot = item % Armory.Slots;
            if (item < 0 || tab >= Armory.Tabs || slot >= Armory.PartsOf(tab).Length) return false;
            var p = Armory.PartsOf(tab)[slot];
            int level = kit.Level(tab, slot);
            name = $"{p.name} {level + 1}";
            if (level >= p.levels) { no = No.Full; return true; }
            (cost, rank) = (p.CostOf(level), p.RankFor(level));
            if (tab < Armory.Guns.Length) no = !kit.Owns(tab) ? No.NoGun : p.forAlt && !kit.HasAlt(tab) ? No.NoAlt : No.None;
            return true;
        }

        /// <summary>The kit with one more of it.</summary>
        public static Locker Add(int item, in Locker kit)
        {
            if (item >= 200) return kit.WithAlt(item - 200);
            if (item >= 100) return kit.WithGun(item - 100);
            int tab = item / Armory.Slots, slot = item % Armory.Slots;
            return kit.WithLevel(tab, slot, kit.Level(tab, slot) + 1);
        }
    }
}
