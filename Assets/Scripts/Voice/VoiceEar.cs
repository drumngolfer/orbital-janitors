using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Plays one crewmate's voice from their helmet. Packets wait here for a moment, so ones that arrive late or in the
    /// wrong order still fit, and a lost one is papered over with a fading echo of the one before.
    /// Voices are helmet radio: they get quieter with distance, but you can hear each other all over the station.
    /// </summary>
    public class VoiceEar : MonoBehaviour
    {
        const int Slots = 32, MostBehind = 8; // packets
        const float ShortestWait = 0.07f, LongestWait = 0.24f; // seconds

        readonly float[][] slots = new float[Slots][];
        readonly int[] numbers = new int[Slots];
        readonly bool[] ends = new bool[Slots];
        float[] now = new float[VoiceCodec.Frame], before = new float[VoiceCodec.Frame];
        readonly object door = new object(); // the sound card reads on its own thread

        int next, newest = -1, at, lost, waiting;
        bool playing, echo, ending;
        float wait = ShortestWait, tail, level;
        Resampler up;
        AudioSource source;
        volatile float gain = 1f;
        float heardAt = -10f;

        /// <summary>They are speaking right now.</summary>
        public bool Talking => Time.unscaledTime - heardAt < 0.2f;

        /// <summary>How loud, 0 to 1.</summary>
        public float Level => level;

        /// <summary>Test hooks: what came in, and what went to the speakers.</summary>
        [NonSerialized] public int DevPackets, DevLost, DevLate, DevDry;
        [NonSerialized] public System.Collections.Generic.List<float> DevTape;

        /// <summary>inHead: your own voice being played back, not a crewmate somewhere on the station.</summary>
        public static VoiceEar On(Transform head, bool inHead)
        {
            var go = new GameObject("Voice");
            go.transform.SetParent(head, false);
            var ear = go.AddComponent<VoiceEar>();
            ear.Begin(inHead);
            return ear;
        }

        void Begin(bool inHead)
        {
            for (int i = 0; i < Slots; i++) { slots[i] = new float[VoiceCodec.Frame]; numbers[i] = -1; }
            int rate = AudioSettings.outputSampleRate;
            up = new Resampler(VoiceCodec.Rate, rate);

            // Unity works out left, right and distance for a clip that is all ones; the voice is then multiplied in.
            var ones = AudioClip.Create("Voice", rate, 1, rate, false);
            var full = new float[rate];
            Array.Fill(full, 1f);
            ones.SetData(full, 0);

            source = gameObject.AddComponent<AudioSource>();
            source.clip = ones;
            source.loop = true;
            source.playOnAwake = false;
            source.priority = 0; // never dropped to make room for a hose
            source.dopplerLevel = 0f;
            source.spatialBlend = inHead ? 0f : 1f;
            source.spread = 70f;
            source.maxDistance = 40f;
            source.rolloffMode = AudioRolloffMode.Custom;
            source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.08f, 1f), new Keyframe(0.6f, 0.5f), new Keyframe(1f, 0.42f)));
            source.Play();
        }

        void Update()
        {
            gain = GameSettings.VoiceVolume;
            if (!source.isPlaying) source.Play(); // Windows switched to other headphones
        }

        void OnDestroy()
        {
            if (source != null) Destroy(source.clip);
        }

        public void Hear(byte[] packet)
        {
            lock (door)
            {
                if (packet == null || packet.Length != VoiceCodec.PacketSize) return;
                ushort raw = (ushort)(packet[0] | packet[1] << 8);
                int number = newest < 0 ? raw : newest + (short)(raw - (ushort)newest);
                if (number < 0) number = raw;
                if (playing ? number < next : number <= newest && newest - number < 50) { DevLate++; return; }
                int slot = number % Slots;
                if (!VoiceCodec.Decode(packet, slots[slot], out _, out ends[slot])) return;
                numbers[slot] = number;
                DevPackets++;
                if (!playing)
                {
                    playing = true;
                    next = newest = number;
                    at = lost = 0;
                    ending = false;
                    waiting = (int)(wait * VoiceCodec.Rate);
                }
                newest = Math.Max(newest, number);
                if (newest - next > MostBehind) next = newest - 2; // fell behind: jump to what they're saying now
            }
            heardAt = Time.unscaledTime;
        }

        /// <summary>The next sample of speech, or silence.</summary>
        float Next()
        {
            if (!playing || (waiting > 0 && waiting-- > 0)) return tail *= 0.97f; // no click when it stops
            if (at == 0)
            {
                int slot = next % Slots;
                if (numbers[slot] == next)
                {
                    (before, now) = (now, before);
                    Array.Copy(slots[slot], now, VoiceCodec.Frame);
                    numbers[slot] = -1;
                    ending = ends[slot];
                    echo = false;
                    lost = 0;
                    wait = Mathf.Max(ShortestWait, wait - 0.0004f);
                }
                else if (newest > next) { echo = true; lost++; DevLost++; }
                else
                {
                    // Nothing left. If they weren't finished the network is slow: wait longer next time.
                    if (!ending) { wait = Mathf.Min(LongestWait, wait + 0.04f); DevDry++; }
                    playing = false;
                    return tail *= 0.97f;
                }
                next++;
            }
            // The echo is the last bit played backwards, so it starts exactly where the sound stopped.
            float v = !echo ? now[at] : lost > 2 ? 0f : now[VoiceCodec.Frame - 1 - at] * (1f - (float)at / VoiceCodec.Frame) * (lost == 1 ? 0.8f : 0.3f);
            if (++at == VoiceCodec.Frame) at = 0;
            return tail = v;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (up == null) return;
            float g = gain, peak = 0f;
            lock (door)
            {
                for (int i = 0; i < data.Length; i += channels)
                {
                    while (up.Hungry) up.Put(Next());
                    float v = up.Take() * g;
                    v /= 1f + Mathf.Max(0f, Mathf.Abs(v) - 0.85f); // bends rather than cracks when turned right up
                    for (int c = 0; c < channels; c++) data[i + c] *= v;
                    peak = Mathf.Max(peak, Mathf.Abs(v));
                    DevTape?.Add(v);
                }
            }
            level = Mathf.Max(peak, level * 0.8f);
        }
    }
}
