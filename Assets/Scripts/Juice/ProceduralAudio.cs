using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// All prototype sound effects, synthesized in code at startup: no audio files and no licensing
    /// to worry about. Swap any of these for recorded sounds later.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 44100;
        const float TwoPi = Mathf.PI * 2f;

        static AudioClip sprayLoop, scrubLoop, jetLoop, hum, ding, fanfare, thud, blip, liftMusic, clunk, buzz, powerUp, generatorLoop, rustle, whoosh, chomp, alarm, rumble, powerDown, floaty;
        static System.Random rng = new System.Random(12345);

        public static AudioClip SprayLoop => sprayLoop != null ? sprayLoop : sprayLoop = MakeSprayLoop();
        public static AudioClip ScrubLoop => scrubLoop != null ? scrubLoop : scrubLoop = MakeScrubLoop();
        public static AudioClip JetLoop => jetLoop != null ? jetLoop : jetLoop = MakeJetLoop();
        public static AudioClip Hum => hum != null ? hum : hum = MakeHum();
        public static AudioClip Ding => ding != null ? ding : ding = MakeDing();
        public static AudioClip Fanfare => fanfare != null ? fanfare : fanfare = MakeFanfare();
        public static AudioClip Thud => thud != null ? thud : thud = MakeThud();

        public static AudioClip Blip => blip != null ? blip : blip = MakeBlip();
        /// <summary>For the trips between stations: a cheerful little road song with a twang.</summary>
        public static AudioClip RoadMusic => roadMusic != null ? roadMusic : roadMusic = MakeRoadMusic();
        static AudioClip roadMusic;
        public static AudioClip LiftMusic => liftMusic != null ? liftMusic : liftMusic = MakeLiftMusic();

        public static AudioClip Clunk => clunk != null ? clunk : clunk = MakeClunk();
        public static AudioClip Buzz => buzz != null ? buzz : buzz = MakeBuzz();
        public static AudioClip GeneratorLoop => generatorLoop != null ? generatorLoop : generatorLoop = MakeGeneratorLoop();
        public static AudioClip PowerUp => powerUp != null ? powerUp : powerUp = MakePowerUp();

        public static AudioClip Rustle => rustle != null ? rustle : rustle = MakeRustle();
        public static AudioClip Whoosh => whoosh != null ? whoosh : whoosh = MakeWhoosh();
        public static AudioClip Chomp => chomp != null ? chomp : chomp = MakeChomp();

        public static AudioClip Alarm => alarm != null ? alarm : alarm = MakeAlarm();
        public static AudioClip Rumble => rumble != null ? rumble : rumble = MakeRumble();
        public static AudioClip PowerDown => powerDown != null ? powerDown : powerDown = MakePowerDown();
        public static AudioClip Floaty => floaty != null ? floaty : floaty = MakeFloaty();

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        // ---------- Loops ----------

        /// High-pressure hiss with a slight wobble.
        static AudioClip MakeSprayLoop()
        {
            int n = Rate * 2, fade = 2048;
            var src = new float[n + fade];
            float lp = 0f, hpIn = 0f, hp = 0f;
            for (int i = 0; i < src.Length; i++)
            {
                lp += 0.45f * (Noise() - lp);
                hp = 0.96f * (hp + lp - hpIn);
                hpIn = lp;
                float wobble = 1f + 0.1f * Mathf.Sin(TwoPi * 6f * i / n);
                src[i] = hp * wobble;
            }
            return Clip("SprayLoop", Seamless(src, n, fade), 0.7f);
        }

        /// Gritty, pulsing scrub: plays louder while dirt is actually coming off.
        static AudioClip MakeScrubLoop()
        {
            int n = Rate * 2, fade = 2048;
            var src = new float[n + fade];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < src.Length; i++)
            {
                lp += 0.12f * (Noise() - lp);
                lp2 += 0.05f * (lp - lp2);
                float pulse = 0.55f + 0.45f * Mathf.Sin(TwoPi * 14f * i / n * 2f);
                float crackle = rng.NextDouble() < 0.002 ? Noise() * 0.8f : 0f;
                src[i] = (lp - lp2) * 3f * pulse + crackle;
            }
            return Clip("ScrubLoop", Seamless(src, n, fade), 0.6f);
        }

        /// Deep rumbling thrust for the jetpack.
        static AudioClip MakeJetLoop()
        {
            int n = Rate * 2, fade = 4096;
            var src = new float[n + fade];
            float brown = 0f, lp = 0f;
            for (int i = 0; i < src.Length; i++)
            {
                brown = Mathf.Clamp(brown * 0.995f + Noise() * 0.06f, -1f, 1f);
                lp += 0.25f * (Noise() - lp);
                src[i] = brown * 1.6f + lp * 0.25f;
            }
            return Clip("JetLoop", Seamless(src, n, fade), 0.75f);
        }

        /// Low station hum in the background.
        static AudioClip MakeHum()
        {
            int n = Rate * 4;
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float beat = 1f + 0.25f * Mathf.Sin(TwoPi * 0.5f * t);
                d[i] = (0.5f * Mathf.Sin(TwoPi * 55f * t)
                      + 0.3f * Mathf.Sin(TwoPi * 110f * t) * beat
                      + 0.12f * Mathf.Sin(TwoPi * 165f * t)
                      + 0.05f * Mathf.Sin(TwoPi * 330f * t) * beat);
            }
            return Clip("Hum", d, 0.5f);
        }

        /// A big old generator chugging along.
        static AudioClip MakeGeneratorLoop()
        {
            int n = Rate * 2, fade = 2048;
            var src = new float[n + fade];
            float lp = 0f;
            for (int i = 0; i < src.Length; i++)
            {
                float t = (float)i / Rate, chug = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(TwoPi * 11f * t), 3f);
                lp += 0.1f * (Noise() - lp);
                src[i] = 0.5f * Mathf.Sin(TwoPi * 55f * t) + 0.35f * Mathf.Sin(TwoPi * 110f * t) * chug + 0.1f * Mathf.Sin(TwoPi * 440f * t) + lp * (0.4f + 1.2f * chug);
            }
            return Clip("GeneratorLoop", Seamless(src, n, fade), 0.6f);
        }

        // ---------- One-shots ----------

        /// Bright bell for a surface reaching 100%.
        static AudioClip MakeDing()
        {
            int n = (int)(Rate * 1.4f);
            var d = new float[n];
            float f = 1046.5f; // C6
            float[] ratios = { 1f, 2f, 2.76f, 5.4f };
            float[] amps = { 1f, 0.45f, 0.25f, 0.1f };
            float[] decay = { 3.5f, 5f, 7f, 11f };
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float attack = Mathf.Clamp01(t / 0.004f);
                float s = 0f;
                for (int k = 0; k < ratios.Length; k++)
                    s += amps[k] * Mathf.Exp(-t * decay[k]) * Mathf.Sin(TwoPi * f * ratios[k] * t);
                d[i] = s * attack;
            }
            return Clip("Ding", d, 0.8f);
        }

        /// Rising arpeggio for finishing the whole job.
        static AudioClip MakeFanfare()
        {
            int n = (int)(Rate * 2.2f);
            var d = new float[n];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(Rate * 0.11f * k);
                float len = k == notes.Length - 1 ? 1.6f : 0.6f;
                for (int i = start; i < n; i++)
                {
                    float t = (float)(i - start) / Rate;
                    if (t > len) break;
                    float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * (k == notes.Length - 1 ? 2.2f : 5f));
                    float ph = TwoPi * notes[k] * t;
                    d[i] += env * (Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 3f) + 0.15f * Mathf.Sin(ph * 2f));
                }
            }
            return Clip("Fanfare", d, 0.8f);
        }

        /// Boots hitting the deck after a jetpack flight.
        static AudioClip MakeThud()
        {
            int n = (int)(Rate * 0.35f);
            var d = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float freq = Mathf.Lerp(95f, 40f, t / 0.35f);
                phase += TwoPi * freq / Rate;
                d[i] = Mathf.Sin(phase) * Mathf.Exp(-t * 14f) + Noise() * 0.35f * Mathf.Exp(-t * 40f);
            }
            return Clip("Thud", d, 0.9f);
        }

        /// A heavy lever going over.
        static AudioClip MakeClunk()
        {
            int n = (int)(Rate * 0.4f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, late = Mathf.Max(0f, t - 0.055f);
                float ring = Mathf.Sin(TwoPi * 310f * t) + 0.6f * Mathf.Sin(TwoPi * 743f * t) + 0.35f * Mathf.Sin(TwoPi * 1290f * t);
                d[i] = Noise() * 0.5f * Mathf.Exp(-t * 90f) + ring * 0.3f * Mathf.Exp(-t * 22f)
                     + (t > 0.055f ? (Mathf.Sin(TwoPi * 88f * late) * 0.9f + Noise() * 0.3f * Mathf.Exp(-late * 60f)) * Mathf.Exp(-late * 18f) : 0f);
            }
            return Clip("Clunk", d, 0.85f);
        }

        /// A bin bag being opened, and something dropped into it.
        static AudioClip MakeRustle()
        {
            int n = (int)(Rate * 0.34f);
            var d = new float[n];
            float lp = 0f, grain = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                if (rng.NextDouble() < 0.012) grain = 0.35f + 0.65f * (float)rng.NextDouble(); // crinkles
                grain *= 0.9965f;
                lp += 0.55f * (Noise() - lp);
                d[i] = (Noise() - lp) * grain * Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 5f);
            }
            return Clip("Rustle", d, 0.6f);
        }

        /// The incinerator's flames.
        static AudioClip MakeWhoosh()
        {
            int n = (int)(Rate * 1.1f);
            var d = new float[n];
            float lp = 0f, brown = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, swell = Mathf.Clamp01(t / 0.12f) * Mathf.Exp(-t * 3.2f);
                lp += Mathf.Lerp(0.06f, 0.22f, swell) * (Noise() - lp);
                brown = Mathf.Clamp(brown * 0.996f + Noise() * 0.05f, -1f, 1f);
                d[i] = (lp * 2.2f + brown * (0.7f + 0.3f * Mathf.Sin(TwoPi * 17f * t))) * swell;
            }
            return Clip("Whoosh", d, 0.8f);
        }

        /// One bite of a box monster: teeth, then a wet sort of crunch.
        static AudioClip MakeChomp()
        {
            int n = (int)(Rate * 0.28f);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, late = Mathf.Max(0f, t - 0.03f);
                lp += 0.2f * (Noise() - lp);
                float crunch = rng.NextDouble() < 0.02 ? Noise() : 0f;
                d[i] = Mathf.Sin(TwoPi * (140f - 260f * t) * t) * Mathf.Exp(-t * 24f) + Noise() * 0.4f * Mathf.Exp(-t * 130f) + (lp * 1.4f + crunch * 0.6f) * Mathf.Exp(-late * 16f) * (t > 0.03f ? 1f : 0f);
            }
            return Clip("Chomp", d, 0.85f);
        }

        /// Wrong breaker.
        static AudioClip MakeBuzz()
        {
            int n = (int)(Rate * 0.55f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, saw = 2f * (t * 118f % 1f) - 1f, saw2 = 2f * (t * 124f % 1f) - 1f;
                d[i] = (saw + saw2) * 0.5f * Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.55f - t) / 0.08f) + Noise() * 0.12f * Mathf.Exp(-t * 8f);
            }
            return Clip("Buzz", d, 0.45f);
        }

        /// The generator winding up to speed.
        static AudioClip MakePowerUp()
        {
            int n = (int)(Rate * 2.8f);
            var d = new float[n];
            float a = 0f, b = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, k = Mathf.SmoothStep(0f, 1f, t / 2.2f);
                a += TwoPi * Mathf.Lerp(28f, 110f, k) / Rate;
                b += TwoPi * Mathf.Lerp(90f, 880f, k * k) / Rate;
                lp += 0.08f * (Noise() - lp);
                float env = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((2.8f - t) / 0.6f);
                d[i] = (Mathf.Sin(a) + 0.5f * Mathf.Sin(a * 2f) + 0.16f * k * Mathf.Sin(b) + lp * 1.4f * k) * env;
            }
            return Clip("PowerUp", d, 0.8f);
        }

        /// The power giving up.
        static AudioClip MakePowerDown()
        {
            int n = (int)(Rate * 2.2f);
            var d = new float[n];
            float a = 0f, b = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, k = Mathf.Exp(-t * 1.5f);
                a += TwoPi * Mathf.Lerp(24f, 112f, k) / Rate;
                b += TwoPi * Mathf.Lerp(60f, 900f, k * k) / Rate;
                float env = Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((2.2f - t) / 1.2f);
                d[i] = (Mathf.Sin(a) + 0.45f * Mathf.Sin(a * 2f) + 0.2f * k * Mathf.Sin(b)) * env + Noise() * 0.8f * Mathf.Exp(-t * 55f);
            }
            return Clip("PowerDown", d, 0.8f);
        }

        /// Three calls of an alarm that has seen better days.
        static AudioClip MakeAlarm()
        {
            const float call = 0.8f;
            int n = (int)(Rate * call * 3f);
            var d = new float[n];
            float ph = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate % call, k = t / call;
                ph += TwoPi * Mathf.Lerp(430f, 660f, Mathf.Sin(k * Mathf.PI)) * (1f + 0.006f * Mathf.Sin(TwoPi * 27f * t)) / Rate;
                float honk = Mathf.Clamp(Mathf.Sin(ph) * 2.4f, -1f, 1f) + 0.4f * Mathf.Sin(ph * 0.5f);
                lp += 0.22f * (honk - lp);
                d[i] = lp * Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((call - 0.14f - t) / 0.06f);
            }
            return Clip("Alarm", d, 0.6f);
        }

        /// Something large, coming closer.
        static AudioClip MakeRumble()
        {
            int n = (int)(Rate * 4.5f);
            var d = new float[n];
            float brown = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, swell = Mathf.Clamp01(t / 1.4f) * Mathf.Clamp01((4.5f - t) / 2f);
                brown = Mathf.Clamp(brown * 0.997f + Noise() * 0.05f, -1f, 1f);
                lp += 0.05f * (Noise() - lp);
                d[i] = (brown * 1.5f + lp * 1.2f * (0.5f + 0.5f * Mathf.Sin(TwoPi * 7f * t)) + 0.25f * Mathf.Sin(TwoPi * (41f + 3f * Mathf.Sin(t * 5f)) * t)) * swell;
            }
            return Clip("Rumble", d, 0.85f);
        }

        /// Your stomach, when the floor stops holding on to you.
        static AudioClip MakeFloaty()
        {
            int n = (int)(Rate * 2.4f);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, k = Mathf.SmoothStep(0f, 1f, t / 1.7f);
                ph += TwoPi * Mathf.Lerp(196f, 587f, k) * (1f + 0.02f * k * Mathf.Sin(TwoPi * 5.5f * t)) / Rate;
                d[i] = (Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 2f) + 0.12f * Mathf.Sin(ph * 3f)) * Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((2.4f - t) / 0.9f);
            }
            return Clip("Floaty", d, 0.5f);
        }

        /// Tiny typewriter voice for captions.
        static AudioClip MakeBlip()
        {
            int n = (int)(Rate * 0.06f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate, ph = TwoPi * 420f * t;
                d[i] = (Mathf.Sin(ph) + 0.35f * Mathf.Sin(ph * 3f)) * Mathf.Clamp01(t / 0.004f) * Mathf.Exp(-t * 55f);
            }
            return Clip("Blip", d, 0.6f);
        }

        /// Eight bars of easy-listening for the intro: electric piano, bass, a shaker and a small bell.
        static AudioClip MakeLiftMusic()
        {
            const float beat = 60f / 104f;
            int n = (int)(Rate * beat * 32);
            var d = new float[n];
            void Note(float at, int midi, float len, float amp, float bright, float decay)
            {
                float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
                int start = (int)(at * beat * Rate), count = (int)(len * beat * Rate);
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / Rate, ph = TwoPi * f * t;
                    float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * decay) * Mathf.Clamp01((count - i) / 900f);
                    d[(start + i) % n] += amp * env * (Mathf.Sin(ph) + bright * Mathf.Sin(ph * 2f) * Mathf.Exp(-t * 6f) + bright * 0.4f * Mathf.Sin(ph * 4f) * Mathf.Exp(-t * 12f));
                }
            }
            // Cmaj7 - Am7 - Dm7 - G7, twice
            int[][] chords = { new[] { 60, 64, 67, 71 }, new[] { 60, 64, 67, 69 }, new[] { 60, 62, 65, 69 }, new[] { 59, 62, 65, 67 } };
            int[] roots = { 36, 45, 38, 43 };
            for (int bar = 0; bar < 8; bar++)
            {
                int c = bar % 4;
                float at = bar * 4f;
                foreach (float hit in new[] { 0f, 1.5f, 2.5f })
                    foreach (int m in chords[c]) Note(at + hit, m, 1.1f, 0.13f, 0.35f, 2.6f);
                Note(at, roots[c], 1.4f, 0.5f, 0.2f, 1.6f);
                Note(at + 1.5f, roots[c] + 7, 0.5f, 0.35f, 0.2f, 2f);
                Note(at + 2f, roots[c] + 12, 1.2f, 0.4f, 0.2f, 1.8f);
                Note(at + 3.5f, roots[c] + 7, 0.5f, 0.32f, 0.2f, 2f);
            }
            float[] when = { 0f, 1f, 1.5f, 3f, 4.5f, 5f, 6f, 8f, 9f, 9.5f, 11f, 12.5f, 13f, 14f };
            int[] tune = { 79, 76, 79, 83, 81, 79, 76, 77, 81, 77, 74, 79, 77, 74 };
            for (int half = 0; half < 2; half++)
                for (int i = 0; i < when.Length; i++)
                    Note(when[i] + half * 16f, tune[i] + (half == 1 && i > 10 ? 12 : 0), 1.6f, 0.17f, 0.5f, 4f);
            float hp = 0f, last = 0f;
            for (int i = 0; i < n; i++) // shaker on the off-beats
            {
                float b = i / (float)Rate / beat * 2f, into = (b - Mathf.Floor(b)) * beat * 0.5f;
                float x = Noise();
                hp = 0.6f * (hp + x - last);
                last = x;
                d[i] += hp * (Mathf.FloorToInt(b) % 2 == 1 ? 0.10f : 0.045f) * Mathf.Exp(-into * 45f);
            }
            return Clip("LiftMusic", d, 0.75f);
        }

        /// Two chords and the truth: boom-chick bass, strummed off-beats and a plucked tune, 8 bars.
        static AudioClip MakeRoadMusic()
        {
            const float beat = 60f / 132f;
            int n = (int)(Rate * beat * 32);
            var d = new float[n];
            void Pluck(float at, int midi, float len, float amp, float bright, float bend)
            {
                float f = 440f * Mathf.Pow(2f, (midi - 69) / 12f), ph = 0f;
                int start = (int)(at * beat * Rate), count = (int)(len * beat * Rate);
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / Rate;
                    ph += TwoPi * f * (1f - bend * Mathf.Exp(-t * 16f)) / Rate; // slides up into the note
                    float env = Mathf.Clamp01(t / 0.003f) * Mathf.Exp(-t * 4.2f) * Mathf.Clamp01((count - i) / 700f), tone = 0f;
                    for (int h = 1; h <= 6; h++) tone += Mathf.Sin(ph * h) / h * Mathf.Exp(-t * h * bright);
                    d[(start + i) % n] += amp * env * tone;
                }
            }
            // G G C G, G G D G
            int[] roots = { 43, 43, 36, 43, 43, 43, 38, 43 };
            for (int bar = 0; bar < 8; bar++)
            {
                float at = bar * 4f;
                int r = roots[bar];
                Pluck(at, r, 1f, 0.42f, 5f, 0f);
                Pluck(at + 2f, r + (r == 38 ? 7 : r == 36 ? 7 : -5), 1f, 0.38f, 5f, 0f);
                foreach (float off in new[] { 1f, 3f, 3.5f })
                    foreach (int m in new[] { 12, 16, 19 }) Pluck(at + off + m * 0.002f, r + m + 12, 0.4f, 0.085f, 3f, 0f);
            }
            float[] when = { 0f, 0.66f, 1f, 2f, 3f, 4f, 4.66f, 5f, 6f, 8f, 8.66f, 9f, 10f, 11f, 12f, 14f };
            int[] first = { 74, 71, 74, 76, 74, 71, 69, 71, 67, 72, 71, 72, 76, 79, 74, 71 };
            int[] second = { 74, 71, 74, 76, 79, 76, 74, 71, 74, 78, 76, 74, 72, 69, 67, 67 };
            for (int half = 0; half < 2; half++)
                for (int i = 0; i < when.Length; i++) Pluck(when[i] + half * 16f, (half == 0 ? first : second)[i], 1.5f, 0.2f, 1.6f, 0.05f);
            float hp = 0f, last = 0f;
            for (int i = 0; i < n; i++) // brushes
            {
                float b = i / (float)Rate / beat, into = (b - Mathf.Floor(b)) * beat;
                float x = Noise();
                hp = 0.6f * (hp + x - last);
                last = x;
                d[i] += hp * (Mathf.FloorToInt(b) % 2 == 1 ? 0.12f : 0.04f) * Mathf.Exp(-into * 30f);
            }
            return Clip("RoadMusic", d, 0.75f);
        }

        // ---------- Helpers ----------

        /// Crossfades the extra tail into the start so the loop has no click.
        static float[] Seamless(float[] src, int n, int fade)
        {
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = src[i];
            for (int i = 0; i < fade; i++)
            {
                float t = (float)i / fade;
                d[i] = src[i] * t + src[n + i] * (1f - t);
            }
            return d;
        }

        static AudioClip Clip(string name, float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
            float gain = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= gain;

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
