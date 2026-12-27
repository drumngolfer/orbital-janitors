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
        [Tooltip("0 = Bay 7, 1 = The Greasy Spoon, 2 = The Gravity Galleria.")]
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
        [Tooltip("The player's gun: 0 Squirt Gun, 1 Sudslinger, 2 Geyser, 3 Suds Cannon. They own the smaller ones too.")]
        public int gun = 1;
        [Tooltip("Upgrade levels for that gun, in the terminal's order.")]
        public int[] upgrades = new int[0];
        [Tooltip("Every upgrade there is for that gun.")]
        public bool maxed;
        [Tooltip("They own the alternative fire of their guns.")]
        public bool alts = true;
        public int money = 640, rank = 12;
        [Tooltip("Pieces of trash in the player's bag.")]
        public int trash;
        [Tooltip("Trash is lying about.")]
        public bool litter;
        [Tooltip("The ship's missing parts are still in their hiding places.")]
        public bool parts;
        [Tooltip("Seconds into the shot when the box monster gets fed. Below zero: never.")]
        public float chewAt = -1f;
        [Tooltip("Seconds into the shot when the gravity goes off. Below zero: never.")]
        public float floatAt = -1f;
        [Tooltip("How far the box monster's mouth can open, in degrees.")]
        public float jaw = 62f;
        [Tooltip("Show the shot through the player's own eyes.")]
        public bool firstPerson;
        public bool hud = true;
        [Tooltip("Size of the text in the game's own menus.")]
        public float text = 1f;
        [Tooltip("How loud the game's own sounds are.")]
        [Range(0f, 1.5f)] public float sound = 0.6f;
        [Tooltip("How loud the janitors' water is next to everything else.")]
        public float water = 1f;
    }
}
#endif
