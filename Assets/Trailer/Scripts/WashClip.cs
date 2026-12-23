#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Time lapse: everything here goes from dirty to clean while the block lasts, starting from one point.</summary>
    public class WashClip : TrailerClip
    {
        [Tooltip("A room, or Room/Thing. A star means everything.")]
        public string[] what = { "*" };
        public Vector3 from;
        [Tooltip("How long each thing takes, as a share of the block.")]
        [Range(0.05f, 1f)] public float each = 0.35f;
        public float radius = 0.6f;
    }
}
#endif
