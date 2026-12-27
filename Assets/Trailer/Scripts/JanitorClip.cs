#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>One janitor doing one thing: walking a path, spraying, waving, flying.</summary>
    public class JanitorClip : TrailerClip
    {
        public enum Who { Gus, Dot, Pip, Moe, Beep, Zib, Nan, Finn, Spike, Mitzi, Crispin, Gloop }
        public Who who;
        [Tooltip("Suit colour: 0 orange, 1 blue, 2 green, 3 pink, 4 yellow, 5 purple.")]
        public int suit;
        [Tooltip("Index into Wardrobe.Costumes. 0 is plain overalls.")]
        public int costume;
        [Tooltip("Where to walk. One point means standing still.")]
        public Vector3[] path = { Vector3.zero };
        [Tooltip("What to point the gun at, one after another. Empty means looking where they walk.")]
        public Vector3[] aim = new Vector3[0];
        [Tooltip("Which way to face when there is nothing to aim at. Zero means along the path.")]
        public Vector3 face;
        [Tooltip("Starts and stops moving gently.")]
        public bool ease;
        [Tooltip("Turns head over heels by this many degrees, for when the gravity is off.")]
        public Vector3 tumble;
        [Tooltip("Swings the spray from side to side by this many metres.")]
        public float weave;
        [Tooltip("Swings per second.")]
        public float weaveSpeed = 1f;
        public bool spray;
        [Tooltip("Seconds before the spray starts, and before the end when it stops.")]
        public float sprayAfter, sprayStop;
        [Tooltip("Size and strength of the wash, 1 is the gun you start with.")]
        public float power = 1.3f;
        public bool gun = true, jet, wave;
        [Tooltip("Which gun: 0 Squirt Gun, 1 Sudslinger, 2 Geyser, 3 Suds Cannon.")]
        public int holding = 1;
        [Tooltip("Uses the gun's alternative fire, for the looks of the water.")]
        public bool alt;
        [Tooltip("Seconds between bubbles, for the Suds Cannon and for balloons.")]
        public float shotEvery = 1f;
        [Tooltip("Index into Wardrobe.Emotes. -1 for none.")]
        public int emote = -1;
        [Tooltip("Seconds into the block when the emote starts. Below zero, it's already going at the cut.")]
        public float emoteAfter;
        [Tooltip("Seconds before the wave starts.")]
        public float waveAfter;
        [Tooltip("The empty hand reaches for this point.")]
        public Vector3 reach;
        [Tooltip("And pulls it over to here, this many seconds in.")]
        public Vector3 reachTo;
        public float reachAfter, reachFor, pullAt;
        [Tooltip("Look up or down by this many degrees.")]
        public float lookDown;
    }
}
#endif
