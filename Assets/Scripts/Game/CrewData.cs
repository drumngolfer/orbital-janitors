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
        public string chartRoom, terminalRoom, powerRoom = "Generator Room";  // where the missions send you
        public bool events;            // things go wrong here now and then (CrewEvents.cs)
        public GearDef[] gear;         // locked in the janitor's closet until the power is on
        public SecretDef[] secrets;    // one per room (at most Finds.Most); StationOne.cs and so on place them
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
            new StationDef
            {
                name = "The Gravity Galleria",
                brief = "This mall has had a closing down sale for nineteen years, and now the dirt must go too. The power is out, so there is no water yet. If an alarm goes off, something is about to go wrong.",
                outro = "The Gravity Galleria is spotless. To celebrate, the closing down sale has been extended by nineteen years.",
                toughness = 1.8f, payMultiplier = 1.7f, bonus = 1500, events = true,
                repairs = new[]
                {
                    new RepairDef { name = "Replace the windscreen", cost = 2400, parts = new[] { "sheet of glass", "windscreen wiper" }, blurb = "The car park was full, so you parked on the ceiling. Then the gravity came back, and so did you." },
                    new RepairDef { name = "Straighten the tail", cost = 3200, parts = new[] { "car jack", "box of rivets" }, blurb = "Both fins are pointing at things that fins should not point at." },
                    new RepairDef { name = "Build a gravity drive", cost = 4200, parts = new[] { "copper coil", "giant magnet" }, blurb = "The next station is so far away that the map has given up." },
                },
                chartRoom = "Laundromat", terminalRoom = "Mall Office", powerRoom = "Plant Room",
                gear = new[]
                {
                    new GearDef { gear = Gear.TwinNozzle, name = "Twin Nozzle", blurb = "It fits on every gun you own, and all of them now spray 15% wider." },
                    new GearDef { gear = Gear.ShipNeon, name = "Neon Underglow", blurb = "Your ship now lights up the floor below it. It is no faster, but it feels a lot faster." },
                },
                secrets = new[]
                {
                    new SecretDef { room = "Parking Deck", kind = SecretKind.Collectible, name = "The Parking Token",
                        hint = "Somebody left a loyalty token on top of the parking board.", found = "It is worth one free hour of parking, if anybody ever leaves." },
                    new SecretDef { room = "Main Hall", kind = SecretKind.SuitUpgrade, name = "Winged Trainers", perk = Perk.Speed,
                        hint = "Something is waiting on the highest flying saucer, and the escalators do not go there.", found = "Suit upgrade: you now move 10% faster." },
                    new SecretDef { room = "Laundromat", kind = SecretKind.Collectible, name = "The Other Sock", steps = 2,
                        hint = "One washing machine has kept something for itself since the day it opened.", found = "Scientists have always said that the other sock could not exist." },
                    new SecretDef { room = "Toy Shop", kind = SecretKind.Collectible, name = "The Bear's Token",
                        hint = "One of the cuddly toys is sitting on a loyalty token.", found = "The bear was saving it for a rainy day, and it never rains in space." },
                    new SecretDef { room = "Bed Shop", kind = SecretKind.Collectible, name = "The Sleepy Token",
                        hint = "Somebody tested a bed and left something under the pillow.", found = "It was under the pillow. The tooth fairy refused to touch it." },
                    new SecretDef { room = "Plant Room", kind = SecretKind.Collectible, name = "The Warm Token",
                        hint = "It is lovely and warm on top of the big boiler.", found = "The token is still warm. The boiler had grown very fond of it." },
                    new SecretDef { room = "Cinema", kind = SecretKind.Objective, name = "The Main Feature",
                        hint = "Nobody has washed the cinema screen since the last film was shown on it.", found = "The film can start now. It is only nineteen years late." },
                    new SecretDef { room = "Arcade", kind = SecretKind.Objective, name = "One More Go", steps = 3,
                        hint = "The claw machine is stuck. A push might help, and so might two more.", found = "The claw has let go of its grudge. It has not let go of anything else." },
                    new SecretDef { room = "Suit Shop", kind = SecretKind.SuitUpgrade, name = "Tin of Elbow Grease", perk = Perk.Power,
                        hint = "Somebody left a tin behind in the changing room.", found = "Suit upgrade: every gun now cleans 10% harder." },
                    new SecretDef { room = "Food Court", kind = SecretKind.Objective, name = "Order Up", steps = 3,
                        hint = "There is a bell on the noodle counter. It wants to be rung more than once.", found = "Nobody came, but the noodles feel appreciated." },
                    new SecretDef { room = "Mall Office", kind = SecretKind.Collectible, name = "The Golden Token", steps = 2,
                        hint = "There is a token cabinet on the office wall, and nobody has locked it.", found = "It is worth one free mall. The paperwork takes nineteen years." },
                    new SecretDef { room = "Janitor's Closet", kind = SecretKind.Collectible, name = "The Closet Token",
                        hint = "Even the janitor collected loyalty tokens. Look on the shelves.", found = "The janitor came here every day for years. That is what loyalty looks like." },
                },
                buff = new BuffDef { name = "Platinum Loyalty Card", perk = Perk.Shine, blurb = "Every gun sprays 10% wider and cleans 10% harder, on every station." },
                monster = new MonsterDef { name = "Hiccup", hello = "Hiccup was handed in at the lost property desk nine years ago, and nobody has ever come to collect it." },
            },
        };

        /// <summary>
        /// A hotel that is finished but not in the game: it is being kept for a later level. HotelLevel.cs in Assets/Editor
        /// builds it, and says how to put it back.
        /// </summary>
        public static readonly StationDef Hotel = new StationDef
        {
            name = "The Grand Gravity",
            brief = "This hotel promises gravity in every room, and most of the time it keeps that promise. The power is out, so there is no water yet. If an alarm goes off, something is about to go wrong.",
            outro = "The Grand Gravity is spotless. The guests on the ceiling gave it five stars.",
            toughness = 1.8f, payMultiplier = 1.7f, bonus = 1500, events = true,
            repairs = new[]
            {
                new RepairDef { name = "Replace the windscreen", cost = 2400, parts = new[] { "sheet of glass", "windscreen wiper" }, blurb = "You parked on the ceiling. Then the gravity came back, and so did you." },
                new RepairDef { name = "Straighten the tail", cost = 3200, parts = new[] { "car jack", "box of rivets" }, blurb = "Both fins are pointing at things that fins should not point at." },
                new RepairDef { name = "Build a gravity drive", cost = 4200, parts = new[] { "copper coil", "giant magnet" }, blurb = "The next station is so far away that the map has given up." },
            },
            chartRoom = "Laundry", terminalRoom = "Front Office", powerRoom = "Boiler Room",
            gear = new[]
            {
                new GearDef { gear = Gear.TwinNozzle, name = "Twin Nozzle", blurb = "It fits on every gun you own, and all of them now spray 15% wider." },
                new GearDef { gear = Gear.ShipNeon, name = "Neon Underglow", blurb = "Your ship now lights up the floor below it. It is no faster, but it feels a lot faster." },
            },
            secrets = new[]
            {
                new SecretDef { room = "Shuttle Bay", kind = SecretKind.Collectible, name = "Key to Room 9",
                    hint = "Somebody left a room key on top of the arrivals board.", found = "The guest in Room 9 checked out by falling upwards." },
                new SecretDef { room = "Grand Lobby", kind = SecretKind.Objective, name = "Is Anybody There?", steps = 3,
                    hint = "There is a bell on the reception desk. It wants to be rung more than once.", found = "Nobody came, but the bell feels heard." },
                new SecretDef { room = "Ballroom", kind = SecretKind.Objective, name = "One Last Dance",
                    hint = "The glitter ball has not sparkled for years. It would love a wash.", found = "The glitter ball sparkles again, and it still remembers the tune." },
                new SecretDef { room = "Floating Pool", kind = SecretKind.SuitUpgrade, name = "Racing Flippers", perk = Perk.Speed,
                    hint = "Somebody left their footwear at the top of the diving tower.", found = "Suit upgrade: you now move 10% faster." },
                new SecretDef { room = "Guest Corridor", kind = SecretKind.Objective, name = "The Bigger Picture", steps = 3,
                    hint = "Three pictures in the corridor are hanging crooked.", found = "The pictures are straight now. It turns out that the corridor is not." },
                new SecretDef { room = "Room 101", kind = SecretKind.Collectible, name = "Key to Room 101",
                    hint = "Somebody in Room 101 kept their key where they sleep.", found = "It was under the pillow. The tooth fairy refused to touch it." },
                new SecretDef { room = "Honeymoon Suite", kind = SecretKind.SuitUpgrade, name = "Bath Bombs", perk = Perk.Power,
                    hint = "Something next to the bath still has some fizz in it.", found = "Suit upgrade: every gun now cleans 10% harder." },
                new SecretDef { room = "Laundry", kind = SecretKind.Collectible, name = "The Other Sock", steps = 2,
                    hint = "One washing machine has kept something for itself since the day it opened.", found = "Scientists have always said that the other sock could not exist." },
                new SecretDef { room = "Gift Shop", kind = SecretKind.Collectible, name = "Key to Room 404",
                    hint = "One of the cuddly toys in the gift shop is sitting on a key.", found = "People have looked for years, but Room 404 cannot be found." },
                new SecretDef { room = "Front Office", kind = SecretKind.Collectible, name = "The Master Key", steps = 2,
                    hint = "There is a key cabinet on the office wall, and nobody has locked it.", found = "It opens every door in the hotel. Every door was already open." },
                new SecretDef { room = "Boiler Room", kind = SecretKind.Collectible, name = "Key to Room 12 and a Half",
                    hint = "It is lovely and warm on top of the big boiler.", found = "The room is halfway between two floors, and the lift never stops there." },
                new SecretDef { room = "Janitor's Closet", kind = SecretKind.Collectible, name = "Key to This Closet",
                    hint = "The closet has a key of its own. Guess where it is.", found = "It was locked inside the closet. That explains the electric lock." },
            },
            buff = new BuffDef { name = "Five-Star Service", perk = Perk.Shine, blurb = "Every gun sprays 10% wider and cleans 10% harder, on every station." },
            monster = new MonsterDef { name = "Hiccup", hello = "Hiccup checked in as luggage nine years ago, and nobody has ever come to collect it." },
        };

        /// <summary>What a space rock is worth to the first person who picks it up.</summary>
        public const int RockPay = 40;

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
