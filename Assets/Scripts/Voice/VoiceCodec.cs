using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Squeezes speech to four bits a sample (IMA ADPCM), so somebody talking costs about 75 kbit/s and it needs no
    /// extra library. Every packet can be read by itself, so a lost one never spoils the next.
    /// A packet: its number (2 bytes), 1 if it's the last one of a sentence, where the sound starts (2), step (1), the sound.
    /// </summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000;
        public const int Frame = 640; // samples in a packet: 40 ms
        const int Header = 6;
        public const int PacketSize = Header + Frame / 2;

        static readonly int[] Steps =
        {
            7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371,
            408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132,
            7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767,
        };
        static readonly int[] Moves = { -1, -1, -1, -1, 2, 4, 6, 8 };

        /// <summary>Where the last packet left off, so the sound carries on smoothly.</summary>
        public struct State { public int value, step; }

        public static byte[] Encode(float[] sound, ushort number, bool last, ref State s)
        {
            var p = new byte[PacketSize];
            p[0] = (byte)number;
            p[1] = (byte)(number >> 8);
            p[2] = (byte)(last ? 1 : 0);
            p[3] = (byte)s.value;
            p[4] = (byte)(s.value >> 8);
            p[5] = (byte)s.step;
            for (int i = 0; i < Frame; i++)
            {
                int want = Mathf.Clamp(Mathf.RoundToInt(sound[i] * 32767f), -32768, 32767), d = want - s.value, step = Steps[s.step], code = 0;
                if (d < 0) { code = 8; d = -d; }
                if (d >= step) { code |= 4; d -= step; }
                if (d >= step >> 1) { code |= 2; d -= step >> 1; }
                if (d >= step >> 2) code |= 1;
                Step(ref s, code);
                p[Header + i / 2] |= (byte)(i % 2 == 0 ? code : code << 4);
            }
            return p;
        }

        /// <summary>False if it isn't one of our packets.</summary>
        public static bool Decode(byte[] p, float[] sound, out ushort number, out bool last)
        {
            number = 0;
            last = false;
            if (p == null || p.Length != PacketSize || p[5] >= Steps.Length) return false;
            number = (ushort)(p[0] | p[1] << 8);
            last = p[2] == 1;
            var s = new State { value = (short)(p[3] | p[4] << 8), step = p[5] };
            for (int i = 0; i < Frame; i++)
            {
                Step(ref s, i % 2 == 0 ? p[Header + i / 2] & 15 : p[Header + i / 2] >> 4);
                sound[i] = s.value / 32768f;
            }
            return true;
        }

        static void Step(ref State s, int code)
        {
            int step = Steps[s.step], d = step >> 3;
            if ((code & 4) != 0) d += step;
            if ((code & 2) != 0) d += step >> 1;
            if ((code & 1) != 0) d += step >> 2;
            s.value = Math.Max(-32768, Math.Min(32767, s.value + ((code & 8) != 0 ? -d : d)));
            s.step = Math.Max(0, Math.Min(Steps.Length - 1, s.step + Moves[code & 7]));
        }
    }

    /// <summary>Changes the speed of a sound without changing its pitch: 48,000 samples a second to 16,000 and back.
    /// Keeps the last few samples, so it can be fed bit by bit.</summary>
    public class Resampler
    {
        const int Phases = 64;
        readonly float[] table, past;
        readonly int taps;
        readonly double step; // input samples per output sample
        double due = 1.0;
        int at;

        public Resampler(int from, int to)
        {
            step = (double)from / to;
            double cut = Math.Min(1.0, (double)to / from) * 0.92; // above this the new rate can't carry it
            taps = (int)Math.Ceiling(16 / cut) / 2 * 2;
            past = new float[taps];
            table = new float[(Phases + 1) * taps];
            for (int p = 0; p <= Phases; p++)
            {
                double sum = 0;
                for (int i = 0; i < taps; i++)
                {
                    double x = i - taps / 2 + 1 - (double)p / Phases, w = 0.5 + 0.5 * Math.Cos(Math.PI * x / (taps / 2));
                    double v = Math.Abs(x) >= taps / 2 ? 0 : (Math.Abs(x) < 1e-9 ? cut : Math.Sin(Math.PI * x * cut) / (Math.PI * x)) * w;
                    table[p * taps + i] = (float)v;
                    sum += v;
                }
                for (int i = 0; i < taps; i++) table[p * taps + i] /= (float)sum;
            }
        }

        /// <summary>Put samples in while this is true, then take one out.</summary>
        public bool Hungry => due >= 1.0;

        public void Put(float v)
        {
            past[at] = v;
            at = (at + 1) % taps;
            due -= 1.0;
        }

        public float Take()
        {
            int row = (int)Math.Round(due * Phases) * taps, k = at;
            float v = 0f;
            for (int i = 0; i < taps; i++)
            {
                v += past[k] * table[row + i];
                if (++k == taps) k = 0;
            }
            due += step;
            return v;
        }
    }
}
