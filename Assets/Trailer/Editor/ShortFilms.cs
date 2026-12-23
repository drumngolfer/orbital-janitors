using UnityEngine;
using OrbitalJanitors.Trailer;
using V = UnityEngine.Vector3;
using Who = OrbitalJanitors.Trailer.JanitorClip.Who;
using Do = OrbitalJanitors.Trailer.PlayerClip.Do;
using Cue = OrbitalJanitors.Trailer.PlayerClip.Cue;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>
    /// Tall clips for social media. Each one says what it's about in its first second, and keeps its words away
    /// from the bottom and the right, where the apps put their own buttons. Lengths are in beats.
    /// </summary>
    public static partial class TrailerBuilder
    {
        public static readonly Reel[] Shorts =
        {
            Short("HiddenSunset", HiddenSunset), Short("HungryCrate", HungryCrate), Short("SmallGunBigGun", SmallGunBigGun), Short("SixJanitors", SixJanitors),
            Short("BirthMonth", BirthMonth), Short("RuleNumberOne", RuleNumberOne), Short("CleanTheFloor", CleanTheFloor),
        };

        static Reel Short(string name, System.Action shots) => new Reel { name = name, music = "Shorts/" + name, tall = true, shots = shots };

        /// <summary>The name of the game over whatever the shot shows.</summary>
        static void EndCard(float from)
        {
            Fade(from, 0.15f, 0f, 0.62f, Black);
            Fade(from + 0.15f, length - from - 0.15f, 0.62f, 0.62f, Black);
            Say("No job too spacey.", from, length - from, CaptionClip.Style.Logo);
        }

        static void HiddenSunset()
        {
            var s = Shot("Under the dirt", 32, 0);
            s.sound = 0.8f; s.water = 3.4f;
            Cam(P(-3.6f, 3.1f, 3.4f), P(-10f, 2.1f, 3.3f), P(-2.7f, 3.3f, 3.4f), P(-10f, 2.2f, 3.3f), 58f, ease: 0.3f, shake: 0.2f);
            var rows = new System.Collections.Generic.List<V>();
            for (int i = 0; i < 7; i++)
            {
                float y = 3.8f - i * 0.58f;
                rows.Add(P(-10f, y, i % 2 == 0 ? 0.9f : 5.7f));
                rows.Add(P(-10f, y, i % 2 == 0 ? 5.7f : 0.9f));
            }
            var j = Sprayer(Who.Gus, 0, Line(P(-7.5f, 0, 4.3f)), rows.ToArray(), 0f, 1.75f, Armory.Geyser);
            j.sprayAfter = 0.1f; j.sprayStop = 6f * Beat;
            WashFor(25.2f * Beat, 0.8f * Beat, P(-10f, 0, 3f), 0.9f, 0.7f, "Hangar/Hangar west wall");
            Say("There is something under this dirt.", 0.05f, 5f * Beat);
            Say("Nobody has seen it for years.", 12f * Beat, 5f * Beat);
            Say("It was a sunset the whole time.", 23f * Beat, 4.8f * Beat);
            EndCard(28f * Beat);
        }

        static void HungryCrate()
        {
            var s = Shot("Something lives here", 6, 0, "*");
            s.sound = 1.4f;
            Cam(P(5.6f, 1.35f, -8.4f), P(5.6f, 1.2f, -3f), P(5.6f, 1.2f, -6.7f), P(5.6f, 1.1f, -3f), 62f, ease: 0.3f, shake: 0.3f);
            Say("There is something living in this crate.", 0.05f);

            s = Shot("Mouth", 4, 0, "*");
            s.sound = 1.4f; s.jaw = 100f;
            Cam(P(5.6f, 1.0f, -5.7f), P(5.6f, 1.0f, -3f), P(5.6f, 0.95f, -5.1f), P(5.6f, 0.95f, -3f), 62f, ease: 0.3f, shake: 0.3f);
            Say("It only eats trash.");

            s = Shot("Lunch", 4, 0, "*");
            s.sound = 1.5f; s.chewAt = 0.3f;
            Cam(P(6.4f, 1.35f, -7.8f), P(4.75f, 1.05f, -3.3f), P(6.3f, 1.3f, -7.5f), P(4.75f, 1.05f, -3.3f), 60f, ease: 0f, shake: 0.4f);
            var j = Janitor(Who.Pip, 2, Line(P(4.15f, 0, -3.95f)));
            j.gun = false; j.face = P(5.6f, 0, -3f); j.reach = P(4.85f, 0.7f, -3.3f); j.reachTo = P(4.5f, 1.15f, -3.7f); j.reachAfter = -1f; j.reachFor = 1.7f; j.pullAt = 0.4f;
            Say("It says thank you with costumes.");

            Tall("Bath Time", 1, Who.Mitzi, 3, 1, 0, 1);
            Tall("Captain Clean", 1, Who.Gus, 0, 2, 1, 3);
            Tall("Space Chef", 1, Who.Moe, 1, 3, 2, 0);
            Tall("Birthday Shift", 1, Who.Nan, 5, 4, 3, 1);
            Tall("Propeller Head", 1, Who.Zib, 5, 5, 4, 0);
            Tall("Bucket Knight", 1, Who.Pip, 2, 6, 5, 3);
            Tall("Busy Bee", 1, Who.Beep, 4, 7, 6, 0);
            Tall("Disco Fever", 1, Who.Gloop, 5, 8, 0, 5);

            s = Shot("Still hungry", 8, 0, "*");
            s.sound = 1.4f; s.jaw = 100f; s.chewAt = 4f * Beat;
            Cam(P(5.6f, 1.05f, -5.6f), P(5.6f, 0.9f, -3f), P(5.6f, 0.85f, -4.6f), P(5.6f, 0.75f, -3f), 66f, ease: 0.3f, shake: 0.3f);
            Say("It is still hungry.", 0.05f, 3.8f * Beat);
            EndCard(4f * Beat);
        }

        static void SmallGunBigGun()
        {
            void Gun(string name, string says, int gun, bool maxed, Color stripe, float strokes)
            {
                var s = Shot(name, 6, 0);
                s.firstPerson = true; s.hud = false; s.gun = gun; s.maxed = maxed; s.sound = gun != Armory.Cannon ? 1.5f : maxed ? 0.5f : 1f;
                var p = Player(Line(P(0.7f, 0, 5.2f), P(0.7f, 0, 5.5f)), Line(P(-0.4f, 3.2f, 10f), P(1.9f, 3.2f, 10f), P(1.9f, 2.5f, 10f), P(-0.4f, 2.4f, 10f), P(-0.4f, 1.8f, 10f), P(1.9f, 1.7f, 10f)), gun != Armory.Cannon);
                p.ease = false; p.fov = 88f; p.gunShift = P(-0.1f, 0, 0.02f);
                if (gun == Armory.Cannon)
                {
                    p.aim = maxed ? Line(P(0.7f, 2.3f, 10f)) : Line(P(0f, 2.6f, 10f), P(0f, 2.6f, 10.01f), P(1.6f, 2.0f, 10f));
                    p.cues = maxed ? new[] { new Cue { at = Beat, what = Do.ShootAlt } } : new[] { new Cue { at = 0.4f * Beat, what = Do.Shoot } };
                }
                Label(name, stripe, CaptionClip.Style.Heading);
                Say(says, 0.05f).raise = -190f;
            }
            Gun("Squirt Gun", "This is the first gun you get.", Armory.Squirt, false, Orange, 1f);
            Gun("Sudslinger", "This one has a proper motor.", Armory.Slinger, false, Yellow, 1f);
            Gun("Geyser", "This one was built to put out rocket fires.", Armory.Geyser, true, Teal, 1f);
            Gun("Suds Cannon", "This one fires a giant bubble.", Armory.Cannon, false, Orange, 1f);
            Gun("Bubble Barrage", "This one fires six of them.", Armory.Cannon, true, Yellow, 1f);

            var last = Shot("Pick one", 10, 0, "*");
            last.repairs = 7; last.sound = 0.4f;
            Cam(P(-1.5f, 1.25f, -9.6f), P(-1.5f, 1.3f, -4.6f), P(-1.5f, 1.2f, -9.3f), P(-1.5f, 1.3f, -4.6f), 64f, ease: 0f, shake: 0.2f);
            var who = new[] { Who.Gus, Who.Mitzi, Who.Spike, Who.Dot };
            var suits = new[] { 0, 3, 2, 1 };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.5f + (1.5f - i) * 0.72f;
                var j = Janitor(who[i], suits[i], Line(P(x, 0, -4.7f)), Line(P(x * 0.7f - 0.5f, 1.1f, -9.5f)));
                j.holding = i;
            }
            Say("Which one would you pick?", 0.05f, 5.8f * Beat);
            EndCard(6f * Beat);
        }

        static void SixJanitors()
        {
            var s = Shot("Before", 4, 1);
            s.sound = 0.5f; s.litter = true;
            Cam(P(-11.2f, 2.6f, 4.4f), P(0f, 1.0f, 7.0f), P(-10.6f, 2.5f, 4.5f), P(0f, 1.0f, 7.0f), 72f);
            Say("This diner has not been cleaned in years.", 0.05f).size = 0.94f;
            Counter("Diner");

            s = Shot("Six janitors", 4, 1);
            s.sound = 0.5f;
            Cam(P(-10.9f, 1.7f, 7.0f), P(-4f, 1.25f, 7.0f), P(-11.2f, 1.7f, 7.0f), P(-4f, 1.25f, 7.0f), 62f, ease: 0f);
            var crew = new[] { Who.Mitzi, Who.Gus, Who.Spike, Who.Gloop, Who.Beep, Who.Crispin };
            var suits = new[] { 3, 0, 2, 5, 4, 1 };
            for (int i = 0; i < 6; i++)
            {
                float z = 6.8f + (i % 3 - 1) * 0.9f + (i / 3) * 0.45f, x = i < 3 ? 0f : 1.5f;
                var j = Janitor(crew[i], suits[i], Line(P(-4.6f + x, 0, z), P(-7.4f + x, 0, z)));
                j.holding = i % 2 == 0 ? Armory.Geyser : Armory.Slinger;
            }
            Say("Six janitors have ten seconds.", 0.05f);

            s = Shot("Ten seconds", 22, 1);
            s.sound = 0.35f;
            Cam(P(-11.2f, 3.0f, 4.2f), P(0f, 1.0f, 7.0f), P(-10.0f, 2.8f, 4.5f), P(0f, 1.1f, 7.0f), 74f, ease: 0f);
            WashFor(0.1f, 20.4f * Beat, P(-11f, 0, 4f), 0.3f, 0.7f, "Diner");
            DinerCrew();
            Counter("Diner");

            s = Shot("Done", 4, 1, "*");
            s.dirty = new[] { "Kitchen" }; s.sound = 0.4f;
            Cam(P(-10.2f, 1.1f, 7.0f), P(-5f, 1.3f, 6.8f), P(-10.0f, 1.1f, 7.0f), P(-5f, 1.3f, 6.8f), 64f, ease: 0f);
            for (int i = 0; i < 3; i++) Dancer(crew[i], suits[i], 0, P(-5.4f, 0, 6.8f + (i - 1) * 0.95f), P(-9.6f, 0, 7f), 1, i * 0.12f);
            Say("They did it!", 0.05f);

            s = Shot("The kitchen", 8, 1, "*");
            s.dirty = new[] { "Kitchen" }; s.sound = 0.4f;
            Cam(P(-10.6f, 2.0f, 15.4f), P(-4f, 1.1f, 21.5f), P(-10.0f, 1.9f, 15.9f), P(-4f, 1.1f, 21.5f), 70f);
            Say("Nobody has told them about the kitchen.", 0.05f, 3.9f * Beat);
            EndCard(4f * Beat);
        }

        static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

        static V InTheCrowd(int i) => P(-1.4f + (i % 3 - 1) * 0.88f + (i / 3 % 2 == 1 ? 0.4f : -0.04f), 0, -6.0f + i / 3 * 0.85f);

        static void BirthMonth()
        {
            var s = Shot("Everybody", 4, 0, "*");
            s.repairs = 7; s.sound = 0.3f;
            Cam(P(-1.4f, 2.5f, -9.7f), P(-1.4f, 1.15f, -4.9f), P(-1.4f, 2.4f, -9.5f), P(-1.4f, 1.15f, -4.9f), 62f, ease: 0f, shake: 0.2f);
            var suits = new[] { 0, 1, 2, 3, 4, 5, 3, 1, 2, 3, 1, 5 };
            for (int i = 0; i < 12; i++) Dancer((Who)i, suits[i], 0, InTheCrowd(i), P(-1.4f, 0, -12f), i % 3 == 0 ? 1 : 0, i * 0.13f);
            Say("Your birth month is your janitor.", 0.05f);
            int[] moves = { 3, 0, 1, 5, 4, 1, 3, 0, 1, 0, 3, 5 };
            for (int i = 0; i < 12; i++)
            {
                Tall(((Who)i).ToString(), 3, (Who)i, suits[i], 0, i, moves[i]);
                Label(Months[i], JanitorPlayer.Suit(suits[i]), CaptionClip.Style.Heading);
            }
            s = Shot("Who did you get", 8, 0, "*");
            s.repairs = 7; s.sound = 0.3f;
            Cam(P(-1.4f, 2.4f, -9.5f), P(-1.4f, 1.15f, -4.9f), P(-1.4f, 2.5f, -9.7f), P(-1.4f, 1.15f, -4.9f), 62f, ease: 0f, shake: 0.2f);
            for (int i = 0; i < 12; i++) Dancer((Who)i, suits[i], 0, InTheCrowd(i), P(-1.4f, 0, -12f), i % 2 == 0 ? 1 : 0, i * 0.17f);
            Say("Who did you get?", 0.05f, 3.9f * Beat);
            EndCard(4f * Beat);
        }

        static void RuleNumberOne()
        {
            var s = Shot("The rule", 5, 0, "*");
            s.repairs = 7; s.sound = 1.2f;
            Cam(P(2.7f, 1.35f, -7.4f), P(3.7f, 1.25f, -4.4f), P(2.8f, 1.35f, -7.1f), P(3.7f, 1.25f, -4.4f), 52f, ease: 0f, shake: 0.2f);
            var j = Janitor(Who.Nan, 3, Line(P(3.5f, 0, -4.9f)));
            j.gun = false; j.face = P(2.7f, 0, -7.4f); j.emote = 3; j.emoteAfter = 0.1f;
            Say("This station has only one rule.", 0.05f);
            var warning = HeadInTheCrate(11, 8f);
            warning.size = 0.92f; warning.raise = 100f;
            s = Shot("Next", 8, 0, "*");
            s.repairs = 7; s.sound = 1.2f; s.chewAt = 0.01f;
            Cam(P(5.6f, 1.2f, -7.2f), P(5.6f, 1.1f, -3f), P(5.6f, 1.2f, -7.0f), P(5.6f, 1.1f, -3f), 62f, ease: 0f, shake: 0.2f);
            Say("The station is looking for a new janitor.", 0.05f, 3.9f * Beat);
            EndCard(4f * Beat);
        }

        static void CleanTheFloor()
        {
            var s = Shot("Orders", 5, 0);
            s.litter = true; s.sound = 0.4f;
            Cam(P(-4.4f, 1.2f, -10f + 0.6f), P(-3.6f, 1.05f, -4.6f), P(-4.3f, 1.2f, -9.1f), P(-3.6f, 1.05f, -4.6f), 60f, ease: 0f);
            Dancer(Who.Gus, 0, 0, P(-3.7f, 0, -5.6f), P(-4.4f, 0, -9.4f), 3, 0.1f);
            Say("The boss told us to clean the floor.", 0.05f);

            s = Shot("The mop", 6, 0);
            s.litter = true; s.sound = 0.4f;
            Cam(P(-4.9f, 0.9f, -8.9f), P(-3.7f, 1.05f, -5.6f), P(-3.0f, 0.95f, -9.0f), P(-3.7f, 1.05f, -5.6f), 58f, ease: 0f);
            Dancer(Who.Gus, 0, 0, P(-3.7f, 0, -5.6f), P(-4.4f, 0, -9.4f), 6, 0.3f);
            Say("He gave us one mop.", 0.05f);

            s = Shot("Three hours", 9, 0);
            s.litter = true; s.sound = 0.3f;
            Cam(P(-4.4f, 1.5f, -9.7f), P(-3.6f, 1.15f, -4.6f), P(-2.8f, 1.5f, -9.7f), P(-3.6f, 1.15f, -4.6f), 70f, ease: 0f);
            var see = P(-3.6f, 0, -12f);
            Dancer(Who.Gus, 0, 0, P(-3.6f, 0, -6.4f), see, 6, 0.2f);
            Dancer(Who.Gloop, 5, 8, P(-4.45f, 0, -5.5f), see, 5);
            Dancer(Who.Mitzi, 3, 1, P(-2.75f, 0, -5.5f), see, 1);
            Dancer(Who.Beep, 4, 7, P(-3.6f, 0, -4.6f), see, 4);
            Dancer(Who.Crispin, 1, 0, P(-4.95f, 0, -4.0f), see, 0);
            Dancer(Who.Spike, 2, 5, P(-2.25f, 0, -4.0f), see, 1, 0.4f);
            Say("That was three hours ago.", 0.05f);

            s = Shot("The floor", 8, 0);
            s.litter = true; s.sound = 0.3f;
            Cam(P(-7.0f, 2.5f, -9.2f), P(-3.5f, 0.55f, -4.4f), P(-6.7f, 2.3f, -9.0f), P(-3.5f, 0.55f, -4.4f), 64f, ease: 0f);
            Dancer(Who.Gus, 0, 0, P(-3.6f, 0, -5.4f), see, 6, 0.2f);
            Dancer(Who.Gloop, 5, 8, P(-4.6f, 0, -4.6f), see, 5);
            Dancer(Who.Mitzi, 3, 1, P(-2.6f, 0, -4.6f), see, 1);
            Dancer(Who.Beep, 4, 7, P(-3.6f, 0, -3.6f), see, 4);
            Say("The floor is still dirty.", 0.05f, 3.9f * Beat);
            EndCard(4f * Beat);
        }

        static readonly (V stand, V camera, int station)[] Sets =
        {
            (P(-3.6f, 0, -4.4f), P(-1.2f, 1.25f, -6.0f), 0), (P(3.8f, 0, -4.6f), P(5.6f, 1.2f, -6.2f), 1), (P(-8.4f, 0, 19.8f), P(-9.6f, 1.2f, 17.8f), 1), (P(-5.2f, 0, 15.6f), P(-3.6f, 1.2f, 14.3f), 0),
            (P(11.0f, 0, 18.4f), P(9.4f, 1.3f, 16.8f), 0), (P(-2.6f, 0, 8.6f), P(-4.4f, 1.1f, 7.2f), 1), (P(15.0f, 0, 5.2f), P(13.8f, 1.2f, 3.2f), 1),
        };

        /// <summary>Somebody from head to toe in a tall picture, with their name (or their costume's) at their feet.</summary>
        static void Tall(string name, float beats, Who who, int suit, int costume, int set, int emote)
        {
            var (stand, camera, station) = Sets[set % Sets.Length];
            var flat = P(camera.x, 0, camera.z);
            Pose(name, beats, who, suit, costume, station, stand, stand + (flat - stand).normalized * 3.05f + P(0, 1.25f, 0), 0f, emote, 60f, costume > 0 ? 0.04f : 0.12f);
            Label(name, JanitorPlayer.Suit(suit));
        }
    }
}
