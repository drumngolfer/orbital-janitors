#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>How the station looks in each shot.</summary>
    [TrackClipType(typeof(StageClip))]
    [TrackColor(0.55f, 0.42f, 0.25f)]
    public class StageTrack : TrackAsset { }
}
#endif
