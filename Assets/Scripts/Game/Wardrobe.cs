using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>The janitors you can be. The faces are built in JanitorArt.cs and JanitorFaces.cs, in the same order.</summary>
    public static class Cast
    {
        public static readonly string[] Names = { "Gus", "Dot", "Pip", "Moe", "Beep", "Zib", "Nan", "Finn", "Spike", "Mitzi", "Crispin", "Gloop" };

        /// <summary>This many come with the job. The rest are sold by the box monsters.</summary>
        public const int Free = 8;
        static readonly string[] About =
        {
            "", "", "", "", "", "", "", "",
            "He is a cactus. He is very friendly, but nobody hugs him twice.",
            "She is a cat. She hates water, so this is a strange career choice.",
            "He is a slice of toast. He joined to get away from the breakfast table.",
            "Nobody hired this jelly. It turned up on the first day, and it has never been late.",
        };
        static readonly int[] Prices = { 0, 0, 0, 0, 0, 0, 0, 0, 30, 40, 50, 60 };
        public static string Blurb(int i) => About[i];
        public static int Price(int i) => Prices[i];
    }

    /// <summary>Something to wear over the overalls. The models are built in JanitorCostumes.cs, in the same order.</summary>
    public class CostumeDef
    {
        public string name, blurb;
        public int price;
        public Color? suit;             // instead of your own suit colour
        public float shine;             // 0 cloth, 1 polished metal
    }

    /// <summary>A little performance. The moves are in JanitorRig.cs, by index.</summary>
    public class EmoteDef
    {
        public string name;
        public int price;
        public float seconds;
    }

    /// <summary>
    /// What the box monsters sell for trash: characters, costumes and emotes. What you've bought belongs to you,
    /// not to a crew, so it's kept on your own PC and comes along to every crew you join.
    /// </summary>
    public static class Wardrobe
    {
        public enum Shelf { Costume, Character, Emote }

        public static readonly CostumeDef[] Costumes =
        {
            new CostumeDef { name = "Plain Overalls", blurb = "The overalls that came with the job. Something in the pocket is still damp." },
            new CostumeDef { name = "Bath Time", blurb = "A shower cap and a rubber duck ring. The ring is for safety, and the duck is for company.", price = 12 },
            new CostumeDef { name = "Captain Clean", blurb = "A cape and a mask. The cape is a bath towel, and please do not tell the others.", price = 16 },
            new CostumeDef { name = "Space Chef", blurb = "A tall white hat and an apron. The stains on the apron are decorative.", price = 20 },
            new CostumeDef { name = "Birthday Shift", blurb = "A party hat, a bow tie and two balloons. It is always somebody's birthday somewhere.", price = 24 },
            new CostumeDef { name = "Propeller Head", blurb = "A hat with a propeller and a very long scarf. The propeller does not help the jetpack at all.", price = 28 },
            new CostumeDef { name = "Bucket Knight", blurb = "A bucket for a helmet and a pan lid for a shield. Fear nothing, except rust.", price = 34 },
            new CostumeDef { name = "Busy Bee", blurb = "Stripes, wings and feelers. You will hum without noticing.", price = 40, suit = new Color(1f, 0.74f, 0.08f) },
            new CostumeDef { name = "Disco Fever", blurb = "A golden suit and very big hair. The floor is clean, so somebody has to dance on it.", price = 50, suit = new Color(1f, 0.72f, 0.2f), shine = 0.85f },
        };

        public static readonly EmoteDef[] Emotes =
        {
            new EmoteDef { name = "Wave", seconds = 2.6f },
            new EmoteDef { name = "Cheer", seconds = 2.8f },
            new EmoteDef { name = "Take a Bow", price = 6, seconds = 3f },
            new EmoteDef { name = "Salute", price = 6, seconds = 2.6f },
            new EmoteDef { name = "The Robot", price = 12, seconds = 5f },
            new EmoteDef { name = "Air Guitar", price = 14, seconds = 5f },
            new EmoteDef { name = "Mop Dance", price = 18, seconds = 6f },
            new EmoteDef { name = "Spin Cycle", price = 22, seconds = 3.2f },
        };

        public static int Count(Shelf s) => s == Shelf.Costume ? Costumes.Length : s == Shelf.Character ? Cast.Names.Length : Emotes.Length;
        public static string Name(Shelf s, int i) => s == Shelf.Costume ? Costumes[i].name : s == Shelf.Character ? Cast.Names[i] : Emotes[i].name;
        public static int Price(Shelf s, int i) => s == Shelf.Costume ? Costumes[i].price : s == Shelf.Character ? Cast.Price(i) : Emotes[i].price;
        public static bool Owns(Shelf s, int i) => Price(s, i) == 0 || (GameSettings.Bought(s) & (1 << i)) != 0;
        public static void Unlock(Shelf s, int i) => GameSettings.SetBought(s, GameSettings.Bought(s) | 1 << i);
    }
}
