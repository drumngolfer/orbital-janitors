using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// What happens in the stories, shot by shot. IntroDirector.cs plays them. Every line is a whole sentence
    /// that makes sense by itself.
    /// </summary>
    public partial class IntroDirector
    {
        enum At { Station, Space }

        class Shot
        {
            public At at;                             // what the positions are measured from: the station you're on, or the film set
            public Vector3 from, to, lookFrom, lookTo;
            public float fov = 60f, near = 0.3f;
            public float linger;                      // how much longer the last line stays than it takes to read
            public string[] lines;
            public Action<IntroDirector> begin;       // sets the scene while the screen is black
            public Action<IntroDirector, float> act;  // called every frame, after the camera, with seconds since the shot began
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float s = 1f - t;
            return s * s * s * a + 3f * s * s * t * b + 3f * s * t * t * c + t * t * t * d;
        }

        // ---------- A new game ----------

        static readonly Shot[] Opening =
        {
            // The big window in the bay
            new Shot { from = V(1.5f, 4.6f, -1f), to = V(0.6f, 5.2f, 0.6f), lookFrom = V(-2.2f, 6.9f, 10f), lookTo = V(-2.2f, 6.9f, 10f), fov = 58f,
                lines = new[] { "In the year 2974, humanity finally reached the stars.", "Within a week, the stars needed a wash." } },

            // You
            new Shot { from = V(0.35f, 1.5f, -7.4f), to = V(0.75f, 1.55f, -6.6f), lookFrom = V(1.5f, 1.3f, -4.6f), lookTo = V(1.5f, 1.42f, -4.6f), fov = 44f,
                lines = new[] { "You studied for six years to become a starship captain.", "Then you spilled soup on the examiner, so now you are a janitor." },
                act = (d, t) => d.rookie.wave = t > 6f ? 1f : 0f },

            // The ship
            new Shot { from = V(-4.4f, 2.3f, -5.2f), to = V(-3.2f, 1.9f, -5.0f), lookFrom = V(0f, 1.1f, 0f), lookTo = V(0f, 1.2f, 0f), fov = 56f,
                lines = new[] { "The good news is that every janitor gets a free spaceship.", "The bad news is that this is the spaceship." } },

            // The whole filthy bay
            new Shot { from = V(-8.8f, 4.5f, -8.8f), to = V(-7.2f, 3.6f, -7.6f), lookFrom = V(2f, 1.8f, 2f), lookTo = V(2f, 1.6f, 1f), fov = 74f,
                lines = new[] { "It broke down here, on a station nobody has cleaned for forty-three years.", "The crew did have a cleaning rota. We are fairly sure it is under the dirt." } },

            // Canteen
            new Shot { from = V(-1.4f, 2.5f, 14.4f), to = V(-2.4f, 2.1f, 15.2f), lookFrom = V(-6.5f, 0.9f, 20f), lookTo = V(-6.8f, 0.9f, 20f), fov = 66f,
                lines = new[] { "This is the canteen. The food here was always a bit strange.", "They finally closed it when the soup learned how to open the fridge." } },

            // The crate that hums
            new Shot { from = V(4.1f, 1.25f, -6.6f), to = V(5.2f, 0.8f, -4.9f), lookFrom = V(5.6f, 1.25f, -3f), lookTo = V(5.6f, 0.85f, -3f), fov = 50f,
                lines = new[] { "Please do not open this crate. It started humming on Tuesday.", "By Wednesday it was taking requests." },
                act = (d, t) => d.Shake(t) },

            // Generator
            new Shot { from = V(8.2f, 2.2f, 14.4f), to = V(8.8f, 1.9f, 15.4f), lookFrom = V(12.4f, 1.1f, 19.4f), lookTo = V(12.4f, 1.1f, 19.6f), fov = 62f,
                lines = new[] { "The power is off, because somebody borrowed the generator's fuses.", "They used them to hold a door open. The door has since been stolen." } },

            // The closet
            new Shot { from = V(12.6f, 1.7f, 13f), to = V(12.35f, 1.65f, 12.2f), lookFrom = V(12.1f, 1.55f, 10f), lookTo = V(12.1f, 1.6f, 9f), fov = 46f,
                lines = new[] { "Your water gun is in the janitor's closet, behind an electric lock.", "The lock only opens when the power is on, and that makes the fuses your problem." } },

            // Off you go
            new Shot { from = V(0.9f, 0.55f, -6.5f), to = V(0.55f, 0.75f, -6.8f), lookFrom = V(1.5f, 1.35f, -4.6f), lookTo = V(1.55f, 1.4f, -4.6f), fov = 50f,
                lines = new[] { "So here is the plan. You turn on the power, and then you clean the station.", "Cleaning pays for the ship, and the ship will take you somewhere nicer to clean." },
                act = (d, t) => { d.rookie.wave = t > 1f && t < 4f ? 1f : 0f; d.rookie.pitch = -8f; } },
        };

        // ---------- Bay 7 to The Greasy Spoon ----------

        static readonly Shot[] ToSpoon =
        {
            new Shot { at = At.Space, from = V(8.5f, 3.4f, 31f), to = V(6.8f, 2.6f, 27f), fov = 52f,
                lines = new[] { "The ship flies again, and only two pieces fell off during take-off.", "Head office says that both of them were decorative." },
                begin = d => d.flight.Show(0),
                act = (d, t) =>
                {
                    d.Fly(V(0f, 0.1f, -8f + 1.55f * t * t), Vector3.forward, Mathf.Sin(t * 2.3f) * 5f);
                    d.Once(0, t, 0.1f, () => d.Sound(ProceduralAudio.Rumble, 0.9f));
                    d.Fall(0, t - 2.9f, V(-0.9f, -0.3f, -1.5f), V(-0.1f, 0.15f, 5.6f), V(70f, 25f, 110f));
                    d.Fall(1, t - 3.3f, V(0.6f, 0.4f, 0.5f), V(1.5f, 0.5f, 4.2f), V(-40f, 95f, 60f));
                    d.Once(1, t, 2.9f, () => d.Sound(ProceduralAudio.Clunk, 0.9f));
                    d.Once(2, t, 3.3f, () => d.Sound(ProceduralAudio.Clunk, 0.8f, 1.5f));
                    d.Once(3, t, 4.3f, () => d.Sound(ProceduralAudio.Whoosh, 0.8f, 0.8f));
                    d.stage.transform.LookAt(Vector3.Lerp(d.stunt.transform.position, d.Space(V(1f, 0.6f, 13f)), Mathf.SmoothStep(0f, 1f, (t - 3.7f) / 1f)));
                } },

            new Shot { at = At.Space, from = V(0.75f, 1.62f, 2.5f), to = V(0.45f, 1.56f, 2.15f), lookFrom = V(-0.12f, 1.33f, 0f), lookTo = V(-0.16f, 1.35f, 0f), fov = 46f, near = 0.05f,
                lines = new[] { "You asked the flight computer to find you somewhere nicer to clean.", "It thought you said somewhere greasier." },
                begin = d => d.Board(letter: false),
                act = (d, t) => d.Drive(t) },

            new Shot { at = At.Space, from = V(-17f, 6.5f, 31f), to = V(-11f, 4.6f, 26f), lookFrom = V(1f, 4.2f, 0f), lookTo = V(1.5f, 4.4f, 0f), fov = 56f,
                lines = new[] { "This is The Greasy Spoon, the best known truck stop in nine galaxies.", "The last health inspector gave it one star, and then moved to that star to get away." },
                begin = d => d.flight.Show(1),
                act = (d, t) =>
                {
                    float a = 0.9f - t * 0.16f;
                    d.Fly(V(Mathf.Cos(a) * 24f, 10f - t * 0.25f, 4f + Mathf.Sin(a) * 13f), V(Mathf.Sin(a) * 24f, -0.8f, -Mathf.Cos(a) * 13f), 12f);
                } },

            new Shot { at = At.Space, from = V(-9.5f, 2.4f, 17f), to = V(-7.2f, 2f, 14.6f), lookFrom = V(0f, 3f, 6f), lookTo = V(0f, 1.6f, 6f), fov = 54f, linger = 0.8f,
                lines = new[] { "You found a very good parking space. There was only one hot dog stand in it.", "It is a pancake stand now." },
                begin = d => d.flight.Show(1),
                act = (d, t) =>
                {
                    float y = 1.35f + 14f * Mathf.Pow(Mathf.Clamp01(1f - t / 3.4f), 1.25f);
                    d.Fly(V(0f, y, 6f), V(0.45f, 0f, 1f), Mathf.Sin(t * 3f) * 3f * Mathf.Clamp01(3.4f - t), t < 3.4f ? 0.75f : 0f);
                    float flat = Mathf.Clamp((y - 1.17f) / 2.9f, 0.06f, 1f);
                    d.flight.stand.localScale = V(1.45f - 0.45f * flat, flat, 1.45f - 0.45f * flat);
                    d.Once(0, t, 0.2f, () => d.Sound(ProceduralAudio.Rumble, 0.7f, 0.8f));
                    d.Once(1, t, 2.5f, () => { d.Sound(ProceduralAudio.Thud, 1f, 0.7f); d.Sound(ProceduralAudio.Rustle, 1f, 0.7f); });
                    d.Once(2, t, 3.2f, () => d.Sound(ProceduralAudio.Clunk, 0.9f, 0.6f));
                    d.Quake(t - 2.5f, 0.05f);
                    d.Splat(t - 2.5f);
                } },
        };

        // ---------- The Greasy Spoon to The Gravity Galleria ----------

        static readonly Shot[] ToGalleria =
        {
            new Shot { at = At.Space, from = V(9f, 3.4f, 33f), to = V(7f, 3f, 30f), fov = 54f,
                lines = new[] { "The new tank lets you fly for three weeks without stopping.", "The ship still smells of gravy, and the local ducks have noticed." },
                begin = d =>
                {
                    d.flight.Show(1);
                    d.flight.stand.localScale = V(1.42f, 0.06f, 1.42f);
                },
                act = (d, t) =>
                {
                    Vector3 On(float s) => Curve(V(0f, 1.42f, 6f), V(0f, 9f, 5f), V(-1f, 7f, 20f), V(-6f, 5f, 46f), Mathf.Pow(Mathf.Clamp01(s / 8.5f), 1.35f));
                    var here = On(t);
                    d.Fly(here, On(t + 0.08f) - here + V(0f, 0f, 0.02f), Mathf.Sin(t * 1.7f) * 5f);
                    d.Once(0, t, 0.1f, () => d.Sound(ProceduralAudio.Rumble, 0.8f));
                    for (int i = 0; i < d.flight.ducks.Length; i++)
                    {
                        float s = t - 1.35f - i * 0.42f;
                        var duck = d.flight.ducks[i];
                        duck.gameObject.SetActive(s > 0f);
                        if (s <= 0f) continue;
                        duck.localPosition = On(s) + V(0f, 0.5f + 0.18f * Mathf.Sin(t * 5f + i * 1.3f), 0f);
                        duck.localRotation = Quaternion.LookRotation(On(s + 0.08f) - On(s) + V(0f, 0f, 0.02f)) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f + i) * 12f);
                    }
                    d.stage.transform.LookAt(Vector3.Lerp(d.stunt.transform.position, d.flight.ducks[1].position, Mathf.SmoothStep(0f, 1f, (t - 4.6f) / 1.4f)));
                    d.flight.Light(d.stage.transform.position + d.stage.transform.up * 3f, 1.6f, 34f, new Color(1f, 0.95f, 0.85f));
                } },

            new Shot { at = At.Space, from = V(0.95f, 1.6f, 2.35f), to = V(0.62f, 1.5f, 1.85f), lookFrom = V(0.12f, 1.36f, 0f), lookTo = V(0.24f, 1.36f, 0.1f), fov = 46f, near = 0.05f,
                lines = new[] { "Head office is so pleased with you that they are sending you to the shops.", "The small print says that you should bring a mop." },
                begin = d => d.Board(letter: true),
                act = (d, t) => d.Drive(t) },

            new Shot { at = At.Space, from = V(-25f, 11f, 43f), to = V(-18f, 8.5f, 36f), lookFrom = V(1f, 4.4f, -2f), lookTo = V(0f, 4.8f, -2f), fov = 52f,
                lines = new[] { "The Gravity Galleria is the only mall in space with its own gravity.", "They bought the gravity in a sale, so it did not come with a guarantee." },
                begin = d => d.flight.Show(2),
                act = (d, t) =>
                {
                    float a = 0.5f + t * 0.24f;
                    d.Fly(V(Mathf.Cos(a) * 13f, 6f + Mathf.Sin(t) * 0.3f, 11f + Mathf.Sin(a) * 9f), V(-Mathf.Sin(a) * 13f, 0f, Mathf.Cos(a) * 9f), -14f, 0.5f);
                } },

            // On the ceiling of the parking deck, filmed upside down so that nobody notices at first
            new Shot { from = V(4.6f, 5.2f, -13.4f), to = V(4.1f, 5f, -12.9f), lookFrom = V(0f, 5.75f, -8f), lookTo = V(0f, 5.6f, -8f), fov = 58f, linger = 2.2f,
                lines = new[] { "The car park was full, so you found a nice quiet space on the ceiling.", "Then the gravity came back on." },
                begin = d => d.Clear(shipOnPad: false),
                act = (d, t) =>
                {
                    const float floor = 1.62f; // how high the middle of the ship is when it lies on its roof
                    float u = d.SecondLine, turn = u < 0f ? 0f : Mathf.SmoothStep(0f, 1f, (u - 0.5f) / 1.1f), drop = Mathf.Max(0f, u - 1.9f), y = 5.83f - 4.5f * drop * drop;
                    bool down = y < floor;
                    var here = StationRoot.Current.transform;
                    var home = here.InverseTransformPoint(StationRoot.Current.ship.transform.position);
                    d.stunt.thrust = 0f;
                    d.stunt.transform.SetPositionAndRotation(here.TransformPoint(home.x, down ? floor : y, home.z), here.rotation * Quaternion.Euler(0f, 160f, 0f) * Quaternion.Euler(down ? 5f : drop * 5f, 0f, 180f + (down ? 9f : drop * 9f)));
                    float follow = Mathf.SmoothStep(0f, 1f, drop / 0.9f);
                    d.stage.transform.position += Vector3.down * (2.6f * follow);
                    d.stage.transform.LookAt(here.TransformPoint(home.x, Mathf.Lerp(5.7f, 1.7f, follow), home.z));
                    d.stage.transform.rotation *= Quaternion.Euler(0f, 0f, 180f * (1f - turn));
                    d.flight.Light(d.stage.transform.position + Vector3.up * 0.3f, 2.6f, 16f, new Color(1f, 0.9f, 0.78f));
                    d.Once(0, u, 0.5f, () => d.Sound(ProceduralAudio.PowerUp, 0.8f));
                    if (!down) return;
                    d.Once(1, 1f, 0f, () =>
                    {
                        d.crashed = d.shotTime;
                        if (JuiceDirector.Instance != null) JuiceDirector.Instance.Impact(here.TransformPoint(home.x, 0.1f, home.z));
                        d.Sound(ProceduralAudio.Thud, 1f, 0.55f);
                        d.Sound(ProceduralAudio.Clunk, 1f, 0.5f);
                        d.Sound(ProceduralAudio.Rumble, 0.9f, 1.2f);
                    });
                    d.Quake(d.shotTime - d.crashed, 0.12f);
                } },

            new Shot { from = V(3.9f, 1.5f, -14.1f), to = V(3.4f, 1.45f, -13.4f), lookFrom = V(1f, 1.3f, -9.6f), lookTo = V(0.9f, 1.35f, -9.6f), fov = 52f,
                lines = new[] { "On the bright side, the ship is parked on the floor now.", "It is in a few more pieces than before, but it is a lovely space." },
                begin = d =>
                {
                    d.Clear(shipOnPad: true);
                    var s = StationRoot.Current.transform;
                    d.rookie.gameObject.SetActive(true);
                    d.rookie.transform.SetPositionAndRotation(s.TransformPoint(3f, 0f, -10.5f), s.rotation * Quaternion.Euler(0f, 176f, 0f));
                },
                act = (d, t) =>
                {
                    d.rookie.wave = t > 4f ? 1f : 0f;
                    d.flight.Light(d.stage.transform.position + Vector3.up * 0.8f, 2.1f, 14f, new Color(1f, 0.9f, 0.78f));
                } },
        };

        /// <summary>The first trip to each station, in the order of CrewData.Stations. Everybody starts on the first one.</summary>
        static readonly Shot[][] First = { null, ToSpoon, ToGalleria };

        // ---------- Back to somewhere you've been: one short shot each ----------

        static readonly Shot[][] Back =
        {
            new[] { new Shot { at = At.Space, from = V(10f, 3.6f, 32f), to = V(7.5f, 3f, 28f), lookFrom = V(0f, 1.4f, 0f), lookTo = V(0f, 1.2f, 0f), fov = 54f,
                lines = new[] { "Welcome back to Bay 7. The crate has learned a new song for you." },
                begin = d => d.flight.Show(0),
                act = (d, t) => d.Fly(V(0f, 0.1f + 3f * Mathf.Exp(-t), 24f - 32f * Mathf.SmoothStep(0f, 1f, t / 4.5f)), Vector3.back, Mathf.Sin(t * 2f) * 6f, 0.6f) } },

            new[] { new Shot { at = At.Space, from = V(-13f, 5f, 27f), to = V(-10f, 4f, 24f), lookFrom = V(1f, 4.4f, 0f), lookTo = V(1f, 4.2f, 0f), fov = 56f,
                lines = new[] { "Welcome back to The Greasy Spoon. The hot dog stand saw you coming and moved." },
                begin = d =>
                {
                    d.flight.Show(1);
                    d.flight.stand.localPosition = V(-7.5f, 6.1f, -8f); // on the roof
                },
                act = (d, t) => d.Fly(V(0f, 1.2f + 11f * Mathf.Pow(Mathf.Clamp01(1f - t / 4f), 1.4f), 6f + 7f * Mathf.Clamp01(1f - t / 4f)), V(0.4f, 0f, -1f), Mathf.Sin(t * 2f) * 4f * Mathf.Clamp01(4f - t), t < 4f ? 0.7f : 0f) } },

            new[] { new Shot { at = At.Space, from = V(-22f, 9f, 38f), to = V(-18f, 7.5f, 34f), lookFrom = V(0f, 4.4f, 0f), lookTo = V(0f, 4.4f, 0f), fov = 52f,
                lines = new[] { "Welcome back to The Gravity Galleria. This time you parked on the floor." },
                begin = d => d.flight.Show(2),
                act = (d, t) => d.Fly(V(0f, 1.3f + 9f * Mathf.Pow(Mathf.Clamp01(1f - t / 4f), 1.4f), 11f + 9f * Mathf.Clamp01(1f - t / 4f)), V(-0.3f, 0f, -1f), Mathf.Sin(t * 2f) * 4f * Mathf.Clamp01(4f - t), t < 4f ? 0.7f : 0f) } },
        };
    }
}
