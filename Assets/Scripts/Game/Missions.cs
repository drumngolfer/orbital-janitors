using System.Collections.Generic;

namespace OrbitalJanitors
{
    /// <summary>
    /// The missions on the station you're on, worked out from the crew's state. They come one after
    /// another and are the same on every station: power, closet, terminal, ship, fly on. They are the
    /// crew's, except that everyone has to fetch their own gear.
    /// </summary>
    public static class Missions
    {
        public class Mission
        {
            public string name;
            public int reward;
            public bool done;
            public readonly List<(string text, bool done)> steps = new List<(string, bool)>();

            public Mission Step(string text, bool isDone)
            {
                steps.Add((text, isDone));
                return this;
            }

            public Mission Finish()
            {
                done = true;
                foreach (var s in steps) done &= s.done;
                return this;
            }
        }

        /// <summary>mine: as this player sees them. Otherwise the crew's, where one of you having the gear will do.</summary>
        public static List<Mission> For(CrewState crew, bool mine)
        {
            var list = new List<Mission>();
            if (crew == null || crew.Station < 0) return list;
            var def = CrewData.Stations[crew.Station];
            bool on = crew.PowerOn;
            int found = on ? CrewState.FuseCount : CrewState.BitCount(crew.FusesFound), fitted = on ? CrewState.FuseCount : CrewState.BitCount(crew.FusesIn);

            list.Add(new Mission { name = "Turn On the Power", reward = 60 }
                .Step($"Find the generator's fuses ({found} of {CrewState.FuseCount})", found == CrewState.FuseCount)
                .Step($"Fit them in the {def.powerRoom} ({fitted} of {CrewState.FuseCount})", fitted == CrewState.FuseCount)
                .Step($"Read the start-up chart in the {def.chartRoom}", on || crew.ChartWiped)
                .Step("Throw the breakers in that order", on).Finish());

            var closet = new Mission { name = crew.Station == 0 ? "Tools of the Trade" : "Something in the Closet", reward = 40 };
            for (int i = 0; i < def.gear.Length; i++)
            {
                bool own = Locker.IsPersonal(def.gear[i].gear);
                closet.Step($"Take {(own ? "your" : "the")} {def.gear[i].name} from the closet", own && mine ? CrewState.MyKit.Has(def.gear[i].gear) : Finds.HasGear(crew.FindsHere, i));
            }
            list.Add(closet.Finish());

            list.Add(new Mission { name = "Open for Business", reward = 60 }
                .Step($"Wash the terminal in the {def.terminalRoom}", on && crew.TerminalClean).Finish());

            list.Add(new Mission { name = "Fixer-Upper", reward = 100 }
                .Step($"Find the ship's missing parts ({CrewState.BitCount(crew.PartsFound)} of {crew.PartCount})", crew.ShipReady || CrewState.BitCount(crew.PartsFound) >= crew.PartCount)
                .Step($"Earn credits and repair the ship ({CrewState.BitCount(crew.Repairs)} of {def.repairs.Length})", crew.ShipReady).Finish());

            bool more = crew.Station + 1 < CrewData.Stations.Length;
            if (more)
                list.Add(new Mission { name = "Moving On" }
                    .Step($"Fly to {CrewData.Stations[crew.Station + 1].name}{(CleaningJob.IsComplete ? "" : ", or stay and clean")}", crew.Visited(crew.Station + 1)).Finish());
            if (!more || list[list.Count - 1].done)
                list.Add(new Mission { name = "Spotless" }
                    .Step("Clean every last thing on the station", CleaningJob.IsComplete).Finish());
            return list;
        }

        /// <summary>The first one that isn't done, or the last.</summary>
        public static int Current(List<Mission> list)
        {
            for (int i = 0; i < list.Count; i++) if (!list[i].done) return i;
            return list.Count - 1;
        }
    }
}
