#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>What the station looks like for a shot. It is set up again from scratch at every cut.</summary>
    public class StageClip : TrailerClip
    {
        [Tooltip("0 = Bay 7, 1 = The Greasy Spoon.")]
        public int station;
        [Tooltip("Dirt pattern, and which breaker comes last.")]
        public int seed = 1;
        public bool power = true;
        [Tooltip("How many of the four breakers are up at the start.")]
        public int breakers;
        [Tooltip("Seconds into the shot when the last breaker goes up and the lights come on. Below zero: never.")]
        public float powerAt = -1f;
        [Tooltip("How far up the lights already are when that happens.")]
        [Range(0f, 1f)] public float lights;
        [Tooltip("Already clean: a room, or Room/Thing. A star means everything.")]
        public string[] clean = new string[0];
        [Tooltip("And these are dirty after all.")]
        public string[] dirty = new string[0];
        [Tooltip("Leaves just one round patch of dirt, this big, on the things that are dirty. Zero: all of it.")]
        public float spotSize;
        public Vector3 spot;
        [Tooltip("Ship repairs that are done at the start, one bit each.")]
        public int repairs;
        [Tooltip("When each remaining repair happens, in seconds.")]
        public float[] repairAt = new float[0];
        [Tooltip("The hidden things that have been found.")]
        public bool duck;
        [Tooltip("Upgrade levels: pressure, fan tip, hose, tank, boots.")]
        public int[] upgrades = new int[5];
        public bool cannon;
        public int money = 640;
        [Tooltip("Show the shot through the player's own eyes.")]
        public bool firstPerson;
        public bool hud = true;
        [Tooltip("How loud the game's own sounds are.")]
        [Range(0f, 1.5f)] public float sound = 0.6f;
    }
}
#endif
