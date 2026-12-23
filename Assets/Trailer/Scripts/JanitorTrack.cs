#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Janitors who walk about in front of the camera. Two on one track must not overlap.</summary>
    [TrackClipType(typeof(JanitorClip))]
    [TrackColor(1f, 0.55f, 0.1f)]
    public class JanitorTrack : TrackAsset { }
}
#endif
