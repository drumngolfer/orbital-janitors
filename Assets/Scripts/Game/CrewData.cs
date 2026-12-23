namespace OrbitalJanitors
{
    /// <summary>One thing wrong with the ship. Fix them all and it flies to the next station.</summary>
    public class RepairDef
    {
        public string name, blurb;
        public int cost;
        public string[] parts;         // CrewData.PartsPerRepair of them, lying about somewhere on the station
    }

    /// <summary>The box monster who buys trash and sells things to wear.</summary>
    public class MonsterDef
    {
        public string name, hello;
    }

    /// <summary>A space station: one level.</summary>
    public class StationDef
    {
        public string name;
        public string brief;           // shown on arrival
        public string outro;           // shown when every last thing is spotless
        public float toughness;        // spray strength is divided by this
        public float payMultiplier;    // on top of each surface's credits per square metre
        public int bonus;              // for a completely spotless station
        public RepairDef[] repairs;
        public string chartRoom, terminalRoom;  // where the missions send you
        public GearDef[] gear;         // locked in the janitor's closet until the power is on
        public SecretDef[] secrets;    // one per room (at most 8); StationOne.cs and StationTwo.cs place them
        public BuffDef buff;           // for finding every secret
        public MonsterDef monster;
    }

    /// <summary>All the stations and repairs. Tune numbers here (guns and upgrades are in Armory.cs).</summary>
    public static class CrewData
    {
        /// <summary>Every repair needs this many parts found first.</summary>
        public const int PartsPerRepair = 2;

        /// <summary>What the incinerator pays for a piece of trash, and how many it takes at once.</summary>
        public const int BurnPay = 8, BurnAtOnce = 5;

        public static readonly StationDef[] Stations =
        {
            new StationDef
            {
                name = "Bay 7 Station",
                brief = "The power is out, and your water gun is locked in the janitor's closet. Find three fuses for the generator and get the lights back on.",
                outro = "Every inch of Bay 7 is spotless. Nobody at head office believes the photos.",
                toughness = 1f, payMultiplier = 1f, bonus = 500,
                repairs = new[]
                {
                    new RepairDef { name = "Patch the hull", cost = 600, parts = new[] { "hull plate", "tub of space glue" }, blurb = "There is a hole in the side, and it whistles." },
                    new RepairDef { name = "Refit the left engine", cost = 900, parts = new[] { "spark plug", "fan belt" }, blurb = "It fell off during parking and has been sulking since." },
                    new RepairDef { name = "Replace the flight computer", cost = 1300, parts = new[] { "circuit board", "instruction manual" }, blurb = "The old one only knows how to play chess." },
                },
                chartRoom = "Canteen", terminalRoom = "Supply Office",
                gear = new[]
                {
                    new GearDef { gear = Gear.SquirtGun, name = "Squirt Gun", blurb = "Hold {spray} to spray. It is a small start, and the terminal sells better ones." },
                },
                secrets = new[]
                {
                    new SecretDef { room = "Hangar", kind = SecretKind.Objective, name = "The Singing Crate",
                        hint = "The humming crate feels sticky. It would love a proper wash.", found = "The crate is clean, and now it hums in tune." },
                    new SecretDef { room = "Corridor", kind = SecretKind.Objective, name = "Drip, Drip, Stop", steps = 3,
                        hint = "Something in here is dripping. There are three valves to shut.", found = "The dripping has stopped. You can finally hear all the other noises." },
                    new SecretDef { room = "Canteen", kind = SecretKind.Collectible, name = "Snack Gnome",
                        hint = "A gnome is looking down on the snacks.", found = "He says the soup is safe, as long as nobody makes eye contact." },
                    new SecretDef { room = "Supply Office", kind = SecretKind.Collectible, name = "Office Gnome",
                        hint = "A gnome has been hiding from the paperwork for years.", found = "He has been under this desk since the last inspection." },
                    new SecretDef { room = "Generator Room", kind = SecretKind.SuitUpgrade, name = "Turbo Pump", perk = Perk.Refill,
                        hint = "Somebody left a jetpack part on the shelf above the spare parts.", found = "Suit upgrade: your jetpack now refills 50% faster." },
                    new SecretDef { room = "Crew Quarters", kind = SecretKind.SuitUpgrade, name = "Spring Heels", perk = Perk.Jump,
                        hint = "Somebody kept their best shoes under the bed.", found = "Suit upgrade: you now jump much higher." },
                    new SecretDef { room = "Janitor's Closet", kind = SecretKind.Collectible, name = "Night Shift Gnome",
                        hint = "One gnome is guarding the cleaning products.", found = "He has been on shift for forty-three years, and he would like a break." },
                },
                buff = new BuffDef { name = "Gnome Luck", perk = Perk.Pay, blurb = "Everything you clean pays 15% more, on every station." },
                monster = new MonsterDef { name = "Gulp", hello = "Gulp lives in this crate and eats trash. Gulp also has a surprisingly good eye for fashion." },
            },
            new StationDef
            {
                name = "The Greasy Spoon",
                brief = "This is a truck stop for spaceships. The food is famous for all the wrong reasons, and most of it is on the walls. The power is out here too, so there is no water yet.",
                outro = "The Greasy Spoon is spotless. The regulars say the food has lost its flavour.",
                toughness = 1.4f, payMultiplier = 1.5f, bonus = 900,
                repairs = new[]
                {
                    new RepairDef { name = "Unblock the fuel line", cost = 1300, parts = new[] { "pipe bend", "giant plunger" }, blurb = "It is full of gravy. Do not ask how." },
                    new RepairDef { name = "Weld the landing skids", cost = 1700, parts = new[] { "steel spring", "welding torch" }, blurb = "They bent when you landed on somebody's hot dog stand." },
                    new RepairDef { name = "Fit a long-range tank", cost = 2200, parts = new[] { "fuel cap", "pressure gauge" }, blurb = "The next station is a very long way away." },
                },
                chartRoom = "Kitchen", terminalRoom = "Manager's Office",
                gear = new[]
                {
                    new GearDef { gear = Gear.SudsCannon, name = "Suds Cannon", blurb = "Hold {spray} to fire big bubbles of foam. Press {next} to change guns, and find its upgrades at the terminal." },
                    new GearDef { gear = Gear.ShipDuck, name = "Ship's Duck", blurb = "It is now on the front of your ship. It does nothing, and it does it beautifully." },
                },
                secrets = new[]
                {
                    new SecretDef { room = "Ship Dock", kind = SecretKind.Collectible, name = "Golden Teaspoon",
                        hint = "Something gold is lying on top of the big dock doors.", found = "It must have been one very wild tea party." },
                    new SecretDef { room = "Diner", kind = SecretKind.Objective, name = "Three Song Night", steps = 3,
                        hint = "Nobody has played the jukebox for years. It would like to play three songs.", found = "They were all the same song. The jukebox is very proud of it." },
                    new SecretDef { room = "Kitchen", kind = SecretKind.Objective, name = "The Lost Recipe",
                        hint = "Nobody has ever washed the extractor hood. You could be the first.", found = "There was a recipe under the grease. The main ingredient is grease." },
                    new SecretDef { room = "Cold Store", kind = SecretKind.SuitUpgrade, name = "Thermal Tank Cover", perk = Perk.Thrust,
                        hint = "The snowman is hiding something warm behind his back.", found = "Suit upgrade: your jetpack now runs for one second longer." },
                    new SecretDef { room = "Washrooms", kind = SecretKind.Collectible, name = "Golden Ladle",
                        hint = "Somebody dropped something gold in the last cubicle.", found = "You washed your hands twice afterwards, and nobody blames you." },
                    new SecretDef { room = "Manager's Office", kind = SecretKind.Collectible, name = "Golden Soup Spoon", steps = 2,
                        hint = "One picture in this office is strangely clean.", found = "The manager reported this spoon stolen, and then hid it." },
                    new SecretDef { room = "Generator Room", kind = SecretKind.Collectible, name = "Golden Ice Cream Spoon",
                        hint = "Something gold is sitting on top of the generator's exhaust.", found = "It is still warm. The ice cream did not survive." },
                    new SecretDef { room = "Janitor's Closet", kind = SecretKind.SuitUpgrade, name = "Extra Long Gloves", perk = Perk.Range,
                        hint = "There is more than soap on the top shelf of the closet.", found = "Suit upgrade: your spray now reaches 1.5 metres further." },
                },
                buff = new BuffDef { name = "The Golden Spoon Club", perk = Perk.Discount, blurb = "Upgrades and ship repairs cost 15% less, on every station." },
                monster = new MonsterDef { name = "Burp", hello = "Burp is Gulp's cousin. Burp has eaten here every day for nine years and has only complained once." },
            },
        };

        /// <summary>What the breakers are called, in the order they sit on the panel.</summary>
        public static readonly string[] BreakerNames = { "orange", "yellow", "teal", "red" };

        /// <summary>Possible start-up orders. Each has a matching picture (power_order_N.png).</summary>
        public static readonly int[][] BreakerOrders =
        {
            new[] { 2, 0, 3, 1 }, new[] { 3, 1, 0, 2 }, new[] { 1, 3, 2, 0 },
            new[] { 0, 3, 1, 2 }, new[] { 2, 1, 3, 0 }, new[] { 3, 0, 2, 1 },
        };
    }
}
