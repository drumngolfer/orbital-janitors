#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>Words and graphics on top of the picture.</summary>
    public class CaptionClip : TrailerClip
    {
        /// <summary>Counter: how clean the room in the text is (or the whole station), live. Heading: a big word at the top.</summary>
        public enum Style { Caption, Name, Logo, Fade, Bars, Counter, Heading }
        public Style style;
        [TextArea] public string text;
        [Tooltip("The colour of the name's stripe, or what the picture fades to.")]
        public Color color = Color.black;
        [Tooltip("Fade: how covered the picture is at the start and at the end.")]
        [Range(0f, 1f)] public float from = 1f, to = 0f;
        [Tooltip("Name: which side it stands on.")]
        public bool right;
        [Tooltip("Caption: moves it up (or down, below zero), in 1080p pixels.")]
        public float raise;
        [Tooltip("Caption: smaller or bigger letters.")]
        public float size = 1f;
    }
}
#endif
