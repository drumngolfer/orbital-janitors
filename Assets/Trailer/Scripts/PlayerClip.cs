#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>The real first-person player: where they stand, what they look at and what they press.</summary>
    public class PlayerClip : TrailerClip
    {
        public enum Do { Shoot, ShootAlt, Use, PickUp, FindPart, OpenShop, OpenShip, OpenMonster, Close, Tab, Try, Buy, Repair, Feed, Emote }
        [Serializable] public struct Cue { public float at; public Do what; public int number; }

        public Vector3[] path = { Vector3.zero };
        public Vector3[] aim = { Vector3.forward };
        public bool ease = true;
        public float weave, weaveSpeed = 1f;
        public bool spray, jet;
        [Tooltip("Sprays with the gun's alternative fire.")]
        public bool alt;
        [Tooltip("Zero: the game's own. Tall videos need a wider one.")]
        public float fov;
        [Tooltip("Moves the gun in the picture.")]
        public Vector3 gunShift;
        public float sprayAfter, sprayStop;
        public Cue[] cues = new Cue[0];
    }
}
#endif
