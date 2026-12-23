#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>The first-person player.</summary>
    [TrackClipType(typeof(PlayerClip))]
    [TrackColor(0.2f, 0.75f, 1f)]
    public class PlayerTrack : TrackAsset { }
}
#endif
