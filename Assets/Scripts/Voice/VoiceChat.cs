using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    public enum VoiceMode { Off, HoldToTalk, OpenMic }

    /// <summary>
    /// Your microphone. It is only switched on while you're in a crew, or while the voice page is open, and never when
    /// you play alone. What you say goes to the host, who passes it on to the others; nothing is stored anywhere.
    /// </summary>
    public class VoiceChat : MonoBehaviour
    {
        /// <summary>Something is going out to the crew at the moment.</summary>
        public static bool Sending { get; private set; }

        /// <summary>How loud your microphone is, in decibels: 0 is as loud as it gets, -60 is silence.</summary>
        public static float Loudness { get; private set; } = -80f;

        /// <summary>Why it isn't working, in words, or null.</summary>
        public static string Problem { get; private set; }

        /// <summary>The voice page is open, so the meter should move even on the title screen.</summary>
        public static bool PageOpen;

        /// <summary>Plays your own voice back to you, to check how you sound.</summary>
        public static bool PlayBack;

        /// <summary>In a crew with voice chat switched on.</summary>
        public static bool InCrew => GameSettings.VoiceMode != VoiceMode.Off && !GameUI.Solo && !GameUI.Staged && JanitorPlayer.Local != null;

        public static bool MicOn => instance != null && instance.clip != null;

        // Test hooks (AutoTest): never open a real microphone unless the test names one.
        public static string DevMic;
        public static float[] DevSound; // at 16,000 samples a second, instead of a microphone
        public static bool DevTalk, DevBadNet;
        public static VoiceEar DevOwnEar => instance.ownEar;

        const int TailFrames = 5, HangFrames = 12; // how long it stays open after you let go, or go quiet
        const int ClipSeconds = 2;

        static VoiceChat instance;
        static readonly HashSet<ulong> muted = new HashSet<ulong>();

        AudioClip clip;
        string device;
        int readAt;
        float retryAt;
        float[] chunk;
        Resampler down;
        VoiceEar ownEar;
        double devClock;

        float[] frame = new float[VoiceCodec.Frame], previous = new float[VoiceCodec.Frame];
        int filled, open;
        float lowIn, lowOut, boost = 2f;
        double power;
        ushort number;
        VoiceCodec.State coder;
        bool sentLast = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            muted.Clear();
            Sending = PageOpen = PlayBack = false;
            Problem = null;
            var go = new GameObject("VoiceChat");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VoiceChat>();
        }

        void OnDestroy() => Close();

        // ---------- Who you hear ----------

        public static bool IsMuted(ulong client) => muted.Contains(client);
        public static void Mute(ulong client, bool on) { if (on) muted.Add(client); else muted.Remove(client); }
        public static void NewCrew() => muted.Clear();

        // ---------- Microphones ----------

        public static string[] Microphones => Microphone.devices;

        /// <summary>The chosen one if it's plugged in, otherwise Windows' own choice (null).</summary>
        static string Chosen => DevMic ?? (Array.IndexOf(Microphone.devices, GameSettings.MicName) >= 0 ? GameSettings.MicName : null);

        /// <summary>Picked another one: switch over now.</summary>
        public static void Restart()
        {
            instance.Close();
            instance.retryAt = 0f;
        }

        void Open()
        {
            retryAt = Time.unscaledTime + 3f;
            if (Microphone.devices.Length == 0)
            {
                Problem = "No microphone was found. Plug one in, or check that Windows lets desktop apps use it.";
                return;
            }
            device = Chosen;
            Microphone.GetDeviceCaps(device, out int low, out int high);
            int rate = high == 0 ? 48000 : Mathf.Clamp(48000, low, high);
            clip = Microphone.Start(device, true, ClipSeconds, rate);
            if (clip == null)
            {
                Problem = "That microphone wouldn't start. Another program may be using it, so try a different one.";
                return;
            }
            Problem = null;
            down = new Resampler(clip.frequency, VoiceCodec.Rate);
            chunk = new float[clip.frequency / 100 * clip.channels];
            readAt = 0;
        }

        void Close()
        {
            if (clip != null)
            {
                Microphone.End(device);
                Destroy(clip);
                clip = null;
            }
            Sending = false;
            Loudness = -80f;
            filled = open = 0;
        }

        void Update()
        {
            if (!PageOpen) PlayBack = false;
            bool wanted = InCrew || (PageOpen && GameSettings.VoiceMode != VoiceMode.Off);
            if (!wanted) { if (clip != null || Sending) Close(); Problem = null; return; }

            if (DevSound != null) { FeedDevSound(); return; }
            if (GameSettings.Prefix != "" && DevMic == null) return; // a test copy that wasn't given a microphone

            if (clip != null && !Microphone.IsRecording(device)) Close(); // unplugged
            if (clip == null)
            {
                if (Time.unscaledTime >= retryAt) Open();
                return;
            }

            int here = Microphone.GetPosition(device), step = chunk.Length / clip.channels;
            int ready = (here - readAt + clip.samples) % clip.samples;
            for (; ready >= step; ready -= step)
            {
                clip.GetData(chunk, readAt);
                readAt = (readAt + step) % clip.samples;
                for (int i = 0; i < chunk.Length; i += clip.channels)
                {
                    float v = 0f;
                    for (int c = 0; c < clip.channels; c++) v += chunk[i + c];
                    down.Put(v);
                    while (!down.Hungry) Sample(down.Take());
                }
            }
        }

        void FeedDevSound()
        {
            double until = Time.realtimeSinceStartupAsDouble * VoiceCodec.Rate;
            if (until - devClock > VoiceCodec.Rate / 2) devClock = until; // just started
            for (; devClock < until; devClock++) Sample(DevSound[(long)devClock % DevSound.Length]);
        }

        // ---------- From the microphone to the crew ----------

        void Sample(float v)
        {
            // Takes out rumble and any constant offset
            lowOut = 0.965f * (lowOut + v - lowIn);
            lowIn = v;
            frame[filled] = lowOut;
            power += lowOut * lowOut;
            if (++filled < VoiceCodec.Frame) return;
            filled = 0;
            float loud = 10f * Mathf.Log10((float)(power / VoiceCodec.Frame) + 1e-9f);
            power = 0;
            Loudness = loud > Loudness ? loud : Mathf.Lerp(Loudness, loud, 0.35f);
            Send(loud);
            (previous, frame) = (frame, previous);
        }

        /// <summary>Forty milliseconds are in: do they go out?</summary>
        void Send(float loud)
        {
            bool talk = GameSettings.VoiceMode == VoiceMode.OpenMic ? loud > GameSettings.VoiceThreshold : (Controls.Focused && Controls.Held(Act.Talk)) || DevTalk;
            bool was = open > 0;
            if (talk) open = GameSettings.VoiceMode == VoiceMode.OpenMic ? HangFrames : TailFrames;
            else open = Mathf.Max(0, open - 1);
            bool crew = open > 0 && InCrew, own = PlayBack && PageOpen;
            Sending = crew;

            // Quiet microphones are turned up and loud ones down, slowly, going by speech only.
            if (loud > -48f)
            {
                float want = Mathf.Clamp(Mathf.Pow(10f, (-22f - loud) / 20f), 0.3f, 9f);
                boost = Mathf.Lerp(boost, want, want < boost ? 0.15f : 0.03f);
            }

            if (crew || own)
            {
                if (!was && crew && !own) Out(previous, false, true, false); // the start of the first word, from just before
                Out(frame, open <= 1 && !own, crew, own);
            }
            else sentLast = true;
        }

        readonly float[] louder = new float[VoiceCodec.Frame];

        void Out(float[] sound, bool last, bool crew, bool own)
        {
            for (int i = 0; i < louder.Length; i++)
            {
                float v = sound[i] * boost;
                louder[i] = v / (1f + Mathf.Max(0f, Mathf.Abs(v) - 0.8f)); // bends rather than cracks
            }
            if (sentLast) coder = default;
            sentLast = last;
            var packet = VoiceCodec.Encode(louder, number++, last, ref coder);
            if (crew) JanitorPlayer.Local.SendVoice(packet);
            if (!own) return;
            if (ownEar == null) ownEar = VoiceEar.On(transform, true);
            ownEar.Hear(packet);
        }
    }
}
