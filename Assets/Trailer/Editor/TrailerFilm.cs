using UnityEngine;
using OrbitalJanitors.Trailer;
using V = UnityEngine.Vector3;
using Who = OrbitalJanitors.Trailer.JanitorClip.Who;
using Do = OrbitalJanitors.Trailer.PlayerClip.Do;
using Cue = OrbitalJanitors.Trailer.PlayerClip.Cue;

namespace OrbitalJanitors.EditorTools
{
    /// <summary>The trailer, shot by shot. Lengths are in beats: four to a bar, and every cut is on one.</summary>
    public static partial class TrailerBuilder
    {
        public static readonly Reel Trailer = new Reel { name = "Trailer", music = "TrailerMusic", shots = TrailerShots };

        static void TrailerShots()
        {
            // ---- Bars 1 to 4: a very big mess and a very small gun ----
            var s = Shot("The mess", 8, 0);
            s.litter = true; s.sound = 0.6f;
            Cam(P(-8.7f, 5.2f, -8.7f), P(1.5f, 1.8f, 1.5f), P(-7.9f, 3.6f, -8.3f), P(1.5f, 1.9f, 1.5f), 70f, ease: 0.6f);
            var j = Janitor(Who.Gus, 0, Line(P(-0.6f, 0, -9.0f), P(-3.4f, 0, -5.4f)));
            j.gun = false;
            Say("This is the dirtiest space station in the galaxy.", 0.7f);
            Fade(0f, 0.6f, 1f, 0f, Black);

            s = Shot("Your gun", 4, 0);
            s.sound = 0.6f;
            Cam(P(-4.75f, 1.5f, -3.6f), P(-3.45f, 1.2f, -5.4f), P(-4.55f, 1.35f, -3.85f), P(-3.45f, 1.14f, -5.4f), 46f, ease: 0f, shake: 0.3f);
            j = Janitor(Who.Gus, 0, Line(P(-3.4f, 0, -5.4f)), Line(P(-5.6f, 1.5f, -3.0f)));
            j.holding = Armory.Squirt;
            Say("This is your water gun.");

            s = Shot("First squirt", 4, 0);
            s.sound = 0.9f;
            Cam(P(-3.6f, 1.5f, -3.6f), P(-9.4f, 2.5f, -0.6f), P(-3.3f, 1.55f, -3.9f), P(-9.4f, 2.6f, -0.6f), 58f, ease: 0f);
            j = Sprayer(Who.Gus, 0, Line(P(-6.6f, 0, -1.6f)), Line(P(-10f, 1.6f, -1.2f)), 0.25f, 0.5f, Armory.Squirt);
            j.sprayAfter = 0.2f; j.sprayStop = 0.7f;
            Say("It gets better.", 1.5f * Beat);

            // ---- Bars 5 to 10: better, and better, and better ----
            s = Shot("Sudslinger", 4, 0);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Slinger; s.upgrades = new[] { 4, 5, 3 }; s.sound = 1.5f;
            var p = Player(Line(P(0.2f, 0, 4.6f), P(0.5f, 0, 4.9f)), Line(P(-2.6f, 3.3f, 10f), P(3.2f, 3.3f, 10f), P(3.2f, 2.3f, 10f), P(-2.2f, 2.2f, 10f)), true);
            p.ease = false;
            Label("Sudslinger", Orange);

            s = Shot("Floor Sweeper", 4, 0);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Slinger; s.maxed = true; s.sound = 1.5f;
            p = Player(Line(P(-7.8f, 0, -7.2f), P(-2.6f, 0, -7.2f)), Line(P(-4.9f, 0, -7.2f), P(0.4f, 0, -7.2f)), true);
            p.ease = false; p.alt = true;
            Label("Floor Sweeper", Yellow, right: true);

            s = Shot("Geyser", 4, 1);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Geyser; s.maxed = true; s.sound = 1.5f;
            p = Player(Line(P(-5.6f, 0, 19.9f), P(-5.0f, 0, 19.9f)), Line(P(-8.6f, 2.7f, 23.3f), P(-2.0f, 2.7f, 23f), P(-2.0f, 1.4f, 23f), P(-7.4f, 1.3f, 23f)), true);
            p.ease = false;
            Label("Geyser", Teal);

            s = Shot("Pinpoint Jet", 4, 0);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Geyser; s.maxed = true; s.sound = 1.5f;
            p = Player(Line(P(-3.8f, 0, 4.2f), P(-3.5f, 0, 4.2f)), Line(P(-5.4f, 7.9f, 10f), P(-1.4f, 7.9f, 10f), P(-1.4f, 7.2f, 10f), P(-5.2f, 7.2f, 10f), P(-5.2f, 6.5f, 10f), P(-1.6f, 6.5f, 10f)), true);
            p.ease = false; p.alt = true;
            Label("Pinpoint Jet", Orange, right: true);

            s = Shot("Suds Cannon", 4, 1);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Cannon; s.maxed = true; s.sound = 1.0f;
            p = Player(Line(P(-8.0f, 0, 5.4f), P(-8.0f, 0, 6.0f)), Line(P(-12f, 1.9f, 4.4f), P(-12f, 1.9f, 5.0f), P(-12f, 1.9f, 8.0f), P(-12f, 1.9f, 8.6f)));
            p.cues = new[] { new Cue { at = 0.1f, what = Do.Shoot }, new Cue { at = 3f * Beat + 0.18f, what = Do.Shoot } };
            Label("Suds Cannon", Yellow);

            s = Shot("Bubble Barrage", 4, 0);
            s.firstPerson = true; s.hud = false; s.gun = Armory.Cannon; s.maxed = true; s.sound = 0.5f;
            p = Player(Line(P(-4.6f, 0, 0.4f), P(-4.8f, 0, 0.4f)), Line(P(-10f, 2.5f, 0.6f)));
            p.cues = new[] { new Cue { at = 0.45f, what = Do.ShootAlt } };
            Label("Bubble Barrage", Teal, right: true);

            // ---- Bars 11 and 12: the shop ----
            s = Shot("The terminal", 8, 0, "*");
            s.firstPerson = true; s.gun = Armory.Geyser; s.upgrades = new[] { 2, 1, 0, 1 }; s.money = 9450; s.rank = 14; s.text = 1.3f;
            p = Player(Line(P(3.5f, 0, 16.6f), P(3.5f, 0, 17.3f)), Line(P(3.5f, 1.5f, 19.1f)));
            const int G = Armory.Geyser * Armory.Slots;
            p.cues = new[]
            {
                new Cue { at = 0f, what = Do.Tab, number = Armory.Geyser }, new Cue { at = 2f * Beat, what = Do.OpenShop },
                new Cue { at = 3f * Beat, what = Do.Buy, number = G }, new Cue { at = 4f * Beat, what = Do.Buy, number = G + 1 }, new Cue { at = 5f * Beat, what = Do.Buy, number = G + 2 },
                new Cue { at = 5.5f * Beat, what = Do.Buy, number = G }, new Cue { at = 6f * Beat, what = Do.Buy, number = G + 1 }, new Cue { at = 6.5f * Beat, what = Do.Buy, number = G + 3 }, new Cue { at = 7f * Beat, what = Do.Buy, number = G + 2 },
            };
            Say("The terminal sells 124 upgrades.", 0.05f, 3f * Beat);

            // ---- Bars 13 to 16: scrub a dub ----
            s = Shot("Wall", 2, 1);
            s.sound = 0.35f;
            Cam(P(-0.6f, 2.2f, 5.4f), P(-1.4f, 1.9f, 14f), P(-0.2f, 2.2f, 5.6f), P(-1.0f, 1.9f, 14f), 52f, shake: 0f);
            WashFor(0.08f, 0.8f, P(-9f, 3f, 14f), 0.6f, 0.7f, "Diner");
            Say("You clean the walls, the floors and, yes, the toilets.", 0.1f, 7.6f * Beat);

            s = Shot("Floor", 2, 1);
            s.sound = 0.35f;
            Cam(P(6.5f, 3.7f, 1.0f), P(2.2f, 0, 3.4f), P(6.3f, 3.7f, 1.1f), P(2.2f, 0, 3.4f), 60f, shake: 0f);
            WashFor(0.08f, 0.8f, P(6f, 0, 1f), 0.6f, 0.7f, "Diner/Diner floor");

            s = Shot("Toilet", 4, 1);
            s.sound = 0.9f;
            Cam(P(15.3f, 1.5f, 1.6f), P(18f, 0.75f, 2.8f), P(15.5f, 1.45f, 1.7f), P(18f, 0.75f, 2.8f), 48f, shake: 0.2f);
            Sprayer(Who.Dot, 1, Line(P(16.1f, 0, 3.4f)), Line(P(18f, 1.0f, 2.9f), P(17.8f, 0.4f, 2.8f), P(18f, 1.2f, 2.6f)), 0.35f, 1.2f, Armory.Geyser);

            s = Shot("Time lapse", 8, 0);
            s.sound = 0.32f;
            Cam(P(8.8f, 4.8f, 8.8f), P(-1.5f, 1.6f, -1f), P(8.4f, 4.4f, 8.6f), P(-1.5f, 1.7f, -1f), 74f, shake: 0f);
            Wash(P(8f, 0, 8f), 0.28f, 0.75f, "Hangar");
            Sprayer(Who.Moe, 3, Line(P(6f, 0, 6f), P(7.4f, 0, 1f), P(7f, 0, -5f), P(2f, 0, -7f)), Line(P(9f, 1f, 7f), P(10f, 1.5f, -1f), P(4f, 2f, -10f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Zib, 5, Line(P(3f, 0, 7f), P(-2.5f, 0, 5.4f), P(-6f, 0, 2.5f), P(-6f, 0, -4f)), Line(P(0f, 2f, 10f), P(-9f, 1.5f, 4f), P(-10f, 1.5f, -6f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Pip, 2, Line(P(4f, 0, 3.6f), P(4.2f, 0, -1f), P(3f, 0, -4f)), Line(P(0.6f, 1.2f, 1f), P(0f, 1.5f, -1f)), 0.8f, 2f);
            Counter("Hangar");

            // ---- Bars 17 to 20: something else is hungry ----
            s = Shot("Trash", 4, 0, "*");
            s.firstPerson = true; s.hud = true; s.litter = true; s.trash = 9; s.gun = Armory.Slinger; s.sound = 1.2f;
            p = Player(Line(P(-6.7f, 0, 4.9f), P(-7.9f, 0, 5.0f)), Line(P(-7.4f, 0.25f, 6.4f), P(-8.8f, 0.15f, 6.2f), P(-9.3f, 0.15f, 5.4f)));
            p.fov = 58f;
            p.cues = new[] { new Cue { at = Beat, what = Do.PickUp, number = 14 }, new Cue { at = 2f * Beat, what = Do.PickUp, number = 9 }, new Cue { at = 3f * Beat, what = Do.PickUp, number = 8 } };
            Say("There is trash on every floor.").raise = -60f;

            s = Shot("Something's hungry", 4, 0, "*");
            s.sound = 1.4f;
            Cam(P(5.2f, 1.15f, -6.9f), P(5.6f, 0.85f, -3f), P(5.6f, 1.0f, -5.3f), P(5.6f, 0.7f, -3f), 44f, ease: 0.7f, shake: 0.3f);
            Say("This crate would like to eat it.", 0.3f);

            s = Shot("Lunch", 4, 0, "*");
            s.sound = 1.4f; s.chewAt = 0.35f;
            Cam(P(6.7f, 1.2f, -7.3f), P(4.95f, 0.98f, -3.2f), P(6.6f, 1.15f, -7.0f), P(4.95f, 0.98f, -3.2f), 40f, ease: 0f, shake: 0.4f);
            j = Janitor(Who.Pip, 2, Line(P(3.95f, 0, -4.0f)));
            j.gun = false; j.face = P(5.6f, 0, -3f); j.reach = P(4.75f, 0.7f, -3.3f); j.reachTo = P(4.35f, 1.15f, -3.7f); j.reachAfter = -1f; j.reachFor = 1.7f; j.pullAt = 0.45f;
            Say("It pays you in costumes.");

            s = Shot("The mirror", 4, 0, "*");
            s.firstPerson = true; s.trash = 64; s.gun = Armory.Slinger; s.sound = 1.1f; s.text = 1.3f;
            p = Player(Line(P(5.6f, 0, -5.4f)), Line(P(5.6f, 0.9f, -3f)));
            p.cues = new[] { new Cue { at = 0f, what = Do.Tab, number = 0 }, new Cue { at = 0.001f, what = Do.OpenMonster }, new Cue { at = 0.002f, what = Do.Try, number = 2 }, new Cue { at = Beat, what = Do.Try, number = 3 }, new Cue { at = 2f * Beat, what = Do.Try, number = 4 }, new Cue { at = 3f * Beat, what = Do.Try, number = 7 } };

            // ---- Bars 21 to 26: the wardrobe ----
            Portrait("Bath Time", Who.Dot, 1, 1, 0, P(-3.6f, 0, -4.4f), P(-1.2f, 1.25f, -6.0f), false);
            Portrait("Captain Clean", Who.Gus, 0, 2, 1, P(3.8f, 0, -4.6f), P(5.6f, 1.2f, -6.2f), true, 3);
            Portrait("Space Chef", Who.Moe, 3, 3, 1, P(-8.4f, 0, 19.8f), P(-9.6f, 1.2f, 17.8f), false);
            Portrait("Birthday Shift", Who.Nan, 5, 4, 0, P(-5.2f, 0, 15.6f), P(-3.6f, 1.2f, 14.3f), true, 1);
            Portrait("Propeller Head", Who.Zib, 5, 5, 0, P(11.0f, 0, 18.4f), P(9.4f, 1.3f, 16.8f), false);
            Portrait("Bucket Knight", Who.Pip, 2, 6, 1, P(-2.6f, 0, 8.6f), P(-4.4f, 1.1f, 7.2f), true);
            Portrait("Busy Bee", Who.Beep, 4, 7, 1, P(15.0f, 0, 5.2f), P(13.8f, 1.2f, 3.2f), false, 0);
            Portrait("Disco Fever", Who.Finn, 1, 8, 0, P(-4.4f, 0, -6.4f), P(-2.4f, 1.2f, -4.6f), true, 5);

            Newcomer(Who.Spike, 2, 0, 0, P(-3.6f, 0, -4.4f), P(-1.2f, 1.25f, -6.0f), 0);
            Say("You can be a cactus, a cat, a slice of toast or a jelly.", 0.05f, 7.7f * Beat);
            Newcomer(Who.Mitzi, 3, 0, 1, P(-2.6f, 0, 8.6f), P(-4.4f, 1.1f, 7.2f), 0);
            Newcomer(Who.Crispin, 1, 0, 0, P(-5.2f, 0, 15.6f), P(-3.6f, 1.2f, 14.3f), 3);
            Newcomer(Who.Gloop, 5, 0, 1, P(3.8f, 0, -4.6f), P(5.6f, 1.2f, -6.2f), 1);

            s = Shot("Dance", 8, 0, "*");
            s.repairs = 7; s.sound = 0.25f;
            Cam(P(-6.4f, 1.0f, -9.3f), P(-1.4f, 1.05f, -4.6f), P(-3.4f, 1.15f, -9.6f), P(-1.2f, 1.05f, -4.6f), 48f, ease: 0f, shake: 0.3f);
            var see = P(-4.4f, 0, -12f);
            Dancer(Who.Gloop, 5, 8, P(-1.4f, 0, -6.4f), see, 5);
            Dancer(Who.Mitzi, 3, 1, P(-3.0f, 0, -5.6f), see, 1);
            Dancer(Who.Crispin, 1, 2, P(0.2f, 0, -5.6f), see, 4);
            Dancer(Who.Beep, 4, 7, P(-4.4f, 0, -4.6f), see, 6);
            Dancer(Who.Spike, 2, 0, P(1.7f, 0, -4.8f), see, 0);
            Dancer(Who.Nan, 5, 4, P(-1.4f, 0, -4.2f), see, 1, 0.5f);
            Say("The floor is finally clean enough to dance on.", 0.3f);

            // ---- Bars 27 and 28: friends ----
            s = Shot("Six in the diner", 8, 1);
            s.sound = 0.3f;
            Cam(P(-11.0f, 3.3f, 2.2f), P(1f, 0.9f, 8.6f), P(-9.8f, 3.0f, 2.5f), P(1f, 1.0f, 8.6f), 66f);
            Wash(P(-10f, 0, 3f), 0.4f, 0.75f, "Diner");
            DinerCrew();
            Say("You can clean alone, or bring up to five friends.");
            Counter("Diner");

            // ---- Bars 29 to 32: the way out ----
            FoundPart("Fan belt", 16, 3, P(8.2f, 0, 4.9f), P(9.35f, 0.2f, 6.05f));
            Say("Find the missing parts of your ship.", 0.05f, 5.7f * Beat).raise = -60f;
            FoundPart("Ship's manual", 16, 5, P(-14.8f, 0, 5.5f), P(-15.2f, 0.2f, 3.95f));
            FoundPart("Space glue", 6, 1, P(-8.3f, 0, -8.2f), P(-9.4f, 0.2f, -9.2f));

            s = Shot("Fix the ship", 4, 0, "*");
            s.repairAt = new[] { 0f * Beat + 0.02f, Beat, 2f * Beat }; s.sound = 0.8f;
            Cam(P(-4.6f, 2.1f, -4.4f), P(0f, 1.1f, 0f), P(-3.6f, 1.9f, -5.1f), P(0f, 1.1f, 0f), 50f);
            Say("Then fly to the next dirty station.", 1.2f * Beat, 8.6f * Beat);

            s = Shot("The Greasy Spoon", 6, 1);
            s.litter = true;
            Cam(P(-5.4f, 1.0f, -12.6f), P(-0.1f, 2.9f, -4f), P(-4.5f, 1.1f, -11.7f), P(-0.1f, 3.1f, -4f), 50f);

            // ---- Bars 33 to 40: a whole mall ----
            TheMall();

            // ---- Bars 41 and 42: everybody at once ----
            s = Shot("The mural", 8, 0, "*");
            s.dirty = new[] { "Hangar/Hangar south wall" }; s.repairs = 7; s.sound = 0.9f;
            Cam(P(-1.2f, 3.6f, -0.2f), P(-1.2f, 2.7f, -10f), P(-1.2f, 4.1f, 2.2f), P(-1.2f, 2.75f, -10f), 40f, ease: 0.2f, shake: 0.25f);
            Sprayer(Who.Mitzi, 3, Line(P(-5.8f, 0, -6.6f), P(-4.8f, 0, -6.6f)), Line(P(-6.4f, 3.6f, -10f), P(-3.4f, 3.6f, -10f), P(-6f, 2.4f, -10f), P(-3.6f, 1.6f, -10f)), 0.5f, 1.8f, Armory.Geyser);
            j = Sprayer(Who.Gus, 0, Line(P(-3.3f, 0, -5.8f)), Line(P(-3.6f, 3.0f, -10f), P(-1f, 2.2f, -10f)), 0f, 1.1f, Armory.Cannon);
            j.shotEvery = 2f * Beat; j.sprayAfter = Beat;
            Sprayer(Who.Spike, 2, Line(P(-0.9f, 0, -6.5f), P(-0.4f, 0, -6.5f)), Line(P(-2f, 3.7f, -10f), P(1.2f, 3.6f, -10f), P(-2f, 2.6f, -10f), P(0.6f, 2.0f, -10f)), 0.5f, 1.8f, Armory.Geyser);
            j = Sprayer(Who.Crispin, 1, Line(P(1.3f, 0, -5.8f)), Line(P(1.6f, 2.0f, -10f), P(3.6f, 3.4f, -10f)), 0f, 1.1f, Armory.Cannon);
            j.shotEvery = 2f * Beat; j.sprayAfter = 2f * Beat;
            Sprayer(Who.Moe, 4, Line(P(3.0f, 0, -6.6f), P(3.6f, 0, -6.6f)), Line(P(1.4f, 3.6f, -10f), P(4.6f, 4.2f, -10f), P(2.2f, 2.8f, -10f), P(4.6f, 2.0f, -10f)), 0.5f, 1.8f, Armory.Geyser);
            WashFor(3.5f * Beat, 3.5f * Beat, P(-6.5f, 4f, -10f), 0.45f, 0.7f, "Hangar/Hangar south wall");

            // ---- Bars 43 and 44: the name of the game ----
            s = Shot("Logo", 8, 0, "*");
            s.repairs = 7; s.sound = 0.3f;
            Cam(P(-0.6f, 5.6f, 2.4f), P(-2.2f, 6.9f, 10f), P(-0.8f, 5.9f, 3.4f), P(-2.2f, 6.9f, 10f), 60f, shake: 0.2f);
            Fade(0f, 0.15f, 0f, 0.62f, Black);
            Fade(0.15f, length - 0.55f, 0.62f, 0.62f, Black);
            Fade(length - 0.4f, 0.4f, 0.62f, 1f, Black);
            Say(GameUI.Tagline, 0f, length - 0.2f, CaptionClip.Style.Logo);

            // ---- Bars 45 and 46: one more thing ----
            HeadInTheCrate(8);
        }

        const float Upstairs = 4.5f;

        static void TheMall()
        {
            var s = Shot("The Gravity Galleria", 8, 2);
            s.litter = true; s.sound = 0.4f;
            Cam(P(1.2f, 6.1f, 0.9f), P(-0.4f, 5.0f, 9f), P(-1.4f, 7.0f, 3.4f), P(0.2f, 4.4f, 12f), 72f, ease: 0.5f, shake: 0.2f);
            Say("The one after that is a whole shopping mall.", 0.2f, 6.6f * Beat);

            s = Shot("Second floor", 4, 2);
            s.sound = 0.8f;
            Cam(P(-4.2f, 0.9f, 4.7f), P(-4.3f, 1.5f, 9f), P(-4.1f, 1.4f, 4.9f), P(-3.9f, 6.0f, 9.8f), 66f, ease: 0.1f, shake: 0.3f);
            var j = Janitor(Who.Mitzi, 3, Line(P(-4.75f, 0.3f, 8.6f), P(-4.6f, 3.6f, 9.0f), P(-4.5f, 6.6f, 9.7f)));
            j.jet = true; j.holding = Armory.Geyser; j.face = P(-2f, 0, 3f);
            j = Janitor(Who.Gus, 0, Line(P(-3.7f, 0.2f, 11.6f), P(-3.5f, 1.6f, 11.4f), P(-3.0f, 5.4f, 11.2f)));
            j.face = P(-4f, 0, 3f);
            j.jet = true;
            Say("It has two floors, so bring your jetpack.");

            s = Shot("Toy shop", 2, 2, "*");
            s.dirty = new[] { "Toy Shop/Very large bear" }; s.sound = 0.6f;
            Cam(P(-13.0f, 1.9f, 17.3f), P(-17.4f, 1.35f, 18.7f), P(-13.3f, 1.85f, 17.4f), P(-17.4f, 1.35f, 18.7f), 52f, ease: 0f, shake: 0.2f);
            Sprayer(Who.Dot, 1, Line(P(-15.2f, 0, 17.3f)), Line(P(-17.6f, 2.4f, 18.6f), P(-17.8f, 1.2f, 18.6f), P(-17.4f, 0.6f, 18.4f)), 0.6f, 2.4f, Armory.Geyser);
            Say("It has a toy shop, a cinema and no customers.", 0.05f, 3.8f * Beat);

            s = Shot("Cinema", 2, 2, "*");
            s.dirty = new[] { "Cinema/Cinema screen" }; s.sound = 0.35f;
            Cam(P(0.4f, 2.6f, 26.2f), P(0f, 3.1f, 34f), P(0.2f, 2.65f, 26.8f), P(0f, 3.1f, 34f), 60f, ease: 0f, shake: 0.2f);
            WashFor(0.02f, 0.75f, P(-3f, 5f, 34f), 0.7f, 0.7f, "Cinema/Cinema screen");

            s = Shot("No gravity", 8, 2, "*");
            s.floatAt = 0.5f; s.sound = 0.9f;
            Cam(P(-11.0f, 1.75f, 11.8f), P(-16.0f, 1.35f, 17.0f), P(-11.3f, 1.6f, 12.1f), P(-16.0f, 1.75f, 17.0f), 70f, ease: 0.2f, shake: 0.2f);
            Floater(Who.Gus, 0, P(-14.7f, 0, 13.0f), 1.15f, P(-11f, 0, 12f), P(-205f, 0, 20f));
            Floater(Who.Spike, 2, P(-13.0f, 0, 15.6f), 1.0f, P(-11f, 0, 13f), P(60f, 0, -70f));
            Floater(Who.Crispin, 1, P(-11.9f, 0, 17.0f), 0.8f, P(-12f, 0, 12f), P(-30f, 60f, 100f));
            Say("Sometimes the gravity takes a day off.", 1.2f * Beat);

            s = Shot("Wash a mall", 8, 2);
            s.sound = 0.32f;
            Cam(P(-8.8f, 8.9f, 20.9f), P(3.4f, 2.9f, 6f), P(-8.0f, 8.6f, 20.4f), P(3.0f, 3.1f, 6f), 76f, shake: 0f);
            WashFor(0f, 7.2f * Beat, P(-9f, 5f, 21f), 0.3f, 0.8f, "Main Hall");
            Sprayer(Who.Gus, 0, Line(P(-8.7f, Upstairs, 13.4f), P(-8.7f, Upstairs, 9f)), Line(P(-10f, 6.5f, 12f), P(-10f, 6f, 5f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Mitzi, 3, Line(P(-3.6f, Upstairs, 13.9f), P(2.8f, Upstairs, 13.9f)), Line(P(-2f, 4.5f, 11f), P(4f, 5f, 3f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Crispin, 1, Line(P(8.5f, Upstairs, 17.4f), P(8.5f, Upstairs, 12f)), Line(P(10f, 6.6f, 14f), P(10f, 6f, 8f)), 1f, 2f);
            Sprayer(Who.Spike, 2, Line(P(-1.8f, Upstairs, 20.6f), P(2.6f, Upstairs, 20.4f)), Line(P(2f, 4.5f, 19.6f), P(8f, 5f, 21f)), 1f, 2f);
            j = Sprayer(Who.Beep, 4, Line(P(3.2f, 6.2f, 10.6f), P(4.4f, 7.2f, 6.6f)), Line(P(9f, 9f, 6f), P(6f, 9f, 0f)), 1f, 2f, Armory.Geyser);
            j.jet = true;
            Sprayer(Who.Gloop, 5, Line(P(1.8f, 0, 17.8f), P(3.2f, 0, 16.4f)), Line(P(4f, 0, 15f), P(5f, 1f, 17f)), 1f, 2f);
            Say("All of it needs a wash.", 0.1f, 5f * Beat);
            Counter("Main Hall");
        }

        /// <summary>Somebody who was standing on the floor a moment ago.</summary>
        static void Floater(Who who, int suit, V stand, float up, V face, V tumble)
        {
            var j = Janitor(who, suit, Line(stand, stand + P(0, up, 0)));
            j.ease = true;
            j.face = face;
            j.tumble = tumble;
        }

        /// <summary>The last thing you see. The mouth shuts on the sixth beat.</summary>
        static CaptionClip HeadInTheCrate(float beats, float shutAt = 5.35f)
        {
            var s = Shot("Head in the crate", beats, 0, "*");
            s.repairs = 7; s.sound = 1.5f; s.jaw = 118f; s.chewAt = (shutAt - 0.35f) * Beat;
            float shut = shutAt * Beat;
            Cam(P(5.6f, 1.25f, -6.6f), P(5.6f, 0.75f, -3f), P(5.6f, 0.45f, -2.75f), P(5.6f, 0.4f, -1f), 56f, fovTo: 80f, ease: 1f, shake: 0.35f);
            var warning = Say("Please do not put your head in the crate.", 0.2f, shut - 0.35f);
            Fade(shut, length - shut, 1f, 1f, Color.black);
            Say("We did warn you.", shut + 0.85f * Beat, length - shut - 0.95f * Beat);
            return warning;
        }

        /// <summary>One beat of somebody in a costume, with its name.</summary>
        static void Portrait(string name, Who who, int suit, int costume, int station, V stand, V camera, bool right, int emote = -1)
        {
            Pose(name, 1, who, suit, costume, station, stand, camera, right ? 1f : -1f, emote);
            Label(name, JanitorPlayer.Suit(suit), right: right).size = 0.8f;
        }

        static void Newcomer(Who who, int suit, int costume, int station, V stand, V camera, int emote) =>
            Pose(who.ToString(), 2, who, suit, costume, station, stand, camera, 0f, emote);

        static JanitorClip Pose(string name, float beats, Who who, int suit, int costume, int station, V stand, V camera, float aside, int emote, float fov = 50f, float lift = 0f)
        {
            var s = Shot(name, beats, station, "*");
            s.repairs = station == 0 ? 7 : 0; s.sound = 0.3f;
            var face = P(camera.x, 0, camera.z);
            // Whoever it is stands on the other side from their name.
            var side = V.Cross(V.up, (stand - face).normalized) * (aside * 0.42f);
            var look = stand + P(0, (costume > 0 ? 1.28f : 1.18f) + lift, 0) - side * 0.9f;
            Cam(camera, look, V.Lerp(camera, look, 0.04f * beats), look, fov, ease: 0f, shake: 0.2f);
            if (emote >= 0) return Dancer(who, suit, costume, stand, face, emote, 0.45f);
            var j = Janitor(who, suit, Line(stand));
            j.costume = costume;
            j.face = face;
            j.gun = false;
            return j;
        }

        static void FoundPart(string name, int seed, int part, V from, V where)
        {
            var s = Shot(name, 2, 0, "*");
            s.seed = seed; s.parts = true; s.firstPerson = true; s.hud = true; s.sound = 1.1f;
            var p = Player(Line(from, V.Lerp(from, P(where.x, 0, where.z), 0.2f)), Line(where));
            p.cues = new[] { new Cue { at = 1.1f * Beat, what = Do.FindPart, number = part } };
        }

        static void DinerCrew()
        {
            Sprayer(Who.Gus, 0, Line(P(-7.6f, 0, 3.4f), P(-5.2f, 0, 3.2f)), Line(P(-9f, 0, 6.4f), P(-4f, 0, 5.5f)), 1f, 2f);
            Sprayer(Who.Mitzi, 3, Line(P(-8.6f, 0, 8.6f), P(-6.6f, 0, 8.9f)), Line(P(-7f, 1.6f, 14f), P(-2f, 2.2f, 14f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Spike, 2, Line(P(-2.4f, 0, 2.6f), P(-0.8f, 0, 2.8f)), Line(P(-2f, 1f, 0.6f), P(3f, 1f, 0.6f)), 1f, 2f);
            Sprayer(Who.Crispin, 1, Line(P(-0.6f, 0, 9.0f), P(1.6f, 0, 9.0f)), Line(P(-1f, 1.2f, 10.6f), P(3f, 2f, 14f)), 1f, 2f, Armory.Geyser);
            Sprayer(Who.Gloop, 5, Line(P(3.4f, 0, 5.0f), P(4.8f, 0, 4.4f)), Line(P(7f, 4.2f, 5f), P(9f, 3f, 0f)), 1f, 2f);
            Sprayer(Who.Beep, 4, Line(P(4.4f, 0, 10.2f), P(6.4f, 0, 10.4f)), Line(P(8f, 1.5f, 14f), P(12f, 1.5f, 11f)), 1f, 2f, Armory.Geyser);
        }
    }
}
