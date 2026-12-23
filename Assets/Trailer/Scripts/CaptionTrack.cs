#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Words, the logo and fades.</summary>
    [TrackClipType(typeof(CaptionClip))]
    [TrackColor(0.95f, 0.91f, 0.8f)]
    public class CaptionTrack : TrackAsset { }
}
#endif
