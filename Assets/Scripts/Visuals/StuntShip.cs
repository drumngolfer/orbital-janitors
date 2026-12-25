using System.Collections.Generic;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// A double of the crew's ship for the stories: looks exactly like the one on the pad, down to the last bit
    /// of dirt and the duck on its nose, but it can fly about without the real one leaving the station.
    /// </summary>
    public class StuntShip : MonoBehaviour
    {
        static readonly int VolumeMatrixId = Shader.PropertyToID("_WorldToVolume");

        struct Dirty { public Renderer r; public MaterialPropertyBlock block; public Matrix4x4 toVolume; }
        readonly List<Dirty> dirty = new List<Dirty>();
        Transform flames;

        public static StuntShip Double(GameObject ship, GameObject flames, Transform parent)
        {
            var s = new GameObject("Stunt ship").AddComponent<StuntShip>();
            s.transform.SetParent(parent, false);
            s.Copy(ship.transform, s.transform, ship.transform.localToWorldMatrix);
            s.flames = Instantiate(flames, s.transform).transform;
            s.flames.localPosition = Vector3.zero;
            s.flames.localRotation = Quaternion.identity;
            return s;
        }

        void Copy(Transform from, Transform to, Matrix4x4 ship)
        {
            if (from.TryGetComponent(out MeshRenderer r) && r.enabled)
            {
                to.gameObject.AddComponent<MeshFilter>().sharedMesh = from.GetComponent<MeshFilter>().sharedMesh;
                var copy = to.gameObject.AddComponent<MeshRenderer>();
                copy.sharedMaterials = r.sharedMaterials;
                copy.shadowCastingMode = r.shadowCastingMode;
                if (r.HasPropertyBlock())
                {
                    var block = new MaterialPropertyBlock();
                    r.GetPropertyBlock(block);
                    if (block.HasMatrix(VolumeMatrixId)) dirty.Add(new Dirty { r = copy, block = block, toVolume = block.GetMatrix(VolumeMatrixId) * ship });
                    else copy.SetPropertyBlock(block);
                }
            }
            foreach (Transform child in from)
            {
                if (!child.gameObject.activeSelf) continue;
                var c = new GameObject(child.name).transform;
                c.SetParent(to, false);
                c.localPosition = child.localPosition;
                c.localRotation = child.localRotation;
                c.localScale = child.localScale;
                Copy(child, c, ship);
            }
        }

        /// <summary>How hard the engines are working, 0 to 1 or a little more.</summary>
        [System.NonSerialized] public float thrust;

        void LateUpdate()
        {
            foreach (var d in dirty)
            {
                d.block.SetMatrix(VolumeMatrixId, d.toVolume * transform.worldToLocalMatrix);
                d.r.SetPropertyBlock(d.block);
            }
            float k = thrust * (0.85f + 0.3f * Mathf.PerlinNoise(Time.unscaledTime * 18f, 0.2f));
            flames.gameObject.SetActive(k > 0.02f);
            foreach (Transform f in flames) f.localScale = new Vector3(0.6f + 0.4f * Mathf.Min(k, 1f), 0.6f + 0.4f * Mathf.Min(k, 1f), k);
        }
    }
}
