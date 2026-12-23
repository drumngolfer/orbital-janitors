#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Time lapses.</summary>
    [TrackClipType(typeof(WashClip))]
    [TrackColor(0.36f, 0.86f, 0.82f)]
    public class WashTrack : TrackAsset { }
}
#endif
