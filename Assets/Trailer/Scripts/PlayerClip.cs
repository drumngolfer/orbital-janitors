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
        public enum Do { Foam, Use, OpenShop, OpenShip, Close, Buy, Repair }
        [Serializable] public struct Cue { public float at; public Do what; public int number; }

        public Vector3[] path = { Vector3.zero };
        public Vector3[] aim = { Vector3.forward };
        public bool ease = true;
        public float weave, weaveSpeed = 1f;
        public bool spray, jet;
        public float sprayAfter, sprayStop;
        public Cue[] cues = new Cue[0];
    }
}
#endif
