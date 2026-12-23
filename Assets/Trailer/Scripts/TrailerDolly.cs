#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>
    /// A camera move from one spot to another. It always lasts exactly as long as this camera's block on
    /// the Cinemachine track, so you can drag blocks about without touching the move.
    /// </summary>
    public class TrailerDolly : MonoBehaviour
    {
        public Vector3 from, lookFrom, to, lookTo;
        public float fovFrom = 45f, fovTo = 45f;
        [Tooltip("0: steady all the way. 1: eases in and out.")]
        [Range(0f, 1f)] public float ease = 0.6f;
        [Tooltip("Leans the picture, in degrees.")]
        public float roll;

        public void Place(float k)
        {
            k = Mathf.Clamp01(k);
            k = Mathf.Lerp(k, k * k * (3f - 2f * k), ease);
            var at = Vector3.Lerp(from, to, k);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.Lerp(lookFrom, lookTo, k) - at) * Quaternion.Euler(0f, 0f, roll));
            if (TryGetComponent<Unity.Cinemachine.CinemachineCamera>(out var cam)) cam.Lens.FieldOfView = Mathf.Lerp(fovFrom, fovTo, k);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawLine(from, to);
            Gizmos.DrawWireSphere(from, 0.1f);
            Gizmos.DrawWireCube(to, Vector3.one * 0.2f);
            Gizmos.color = new Color(0.2f, 0.75f, 1f);
            Gizmos.DrawLine(from, lookFrom);
            Gizmos.DrawLine(to, lookTo);
        }
    }
}
#endif
