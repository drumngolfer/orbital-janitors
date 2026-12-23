#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>
    /// One block on a trailer track. It only holds the settings you see in the Inspector: TrailerDirector
    /// reads whichever blocks are under the playhead and makes them happen. Points are station coordinates.
    /// </summary>
    public abstract class TrailerClip : PlayableAsset, ITimelineClipAsset
    {
        public ClipCaps clipCaps => ClipCaps.None;
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => Playable.Create(graph);
    }
}
#endif
