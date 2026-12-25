using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Something that can be cleaned. Two kinds:
    /// - Flat: a Quad (wall panel, floor tile, crate side) with a 2D dirt mask.
    /// - Volume: a whole prop (locker, bunk, ship) with a small 3D dirt mask around it.
    /// Dirt is 255 = filthy, 0 = clean, and the Dirtable shaders read it. Water is a sphere in the
    /// world, so one squirt cleans across panel seams, corners and props together. Painting is
    /// deterministic: everyone who applies the same squirts ends up with the same dirt.
    /// </summary>
    public class DirtMaskSurface : MonoBehaviour
    {
        [Tooltip("Stable id, set by the setup tool. Used to sync and save what's been cleaned.")]
        public int surfaceId;
        public string displayName;
        [Tooltip("Room it belongs to, for the room-by-room progress.")]
        public string room = "";
        public float creditsPerSquareMetre = 1f;
        [Tooltip("Once this clean, the last specks vanish.")]
        public float finishAt = 0.97f;

        [Header("Flat")]
        [Tooltip("Which part of the clean texture this panel shows: x, y, width, height in UV.")]
        public Vector4 textureRect = new Vector4(0f, 0f, 1f, 1f);
        public Vector2 noiseOffset;
        public float pixelsPerMetre = 24f;

        [Header("Volume")]
        public bool volume;
        public Vector3 volumeMin, volumeSize; // box around the prop, in local metres
        public Vector3Int voxels;
        public float volumeArea;
        public Renderer[] parts;

        [Header("Baked by the setup tool")]
        [Tooltip("1 = a sprayer can reach this bit, so it counts. Coarse grid for flats, voxels for volumes.")]
        [HideInInspector] public byte[] reachable;
        [HideInInspector] public int reachW, reachH;

        const byte CleanSnap = 24; // below this a pixel snaps to fully clean

        static readonly int MaskTexId = Shader.PropertyToID("_MaskTex");
        static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        static readonly int MainTexStId = Shader.PropertyToID("_MainTex_ST");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int DirtColorId = Shader.PropertyToID("_DirtColor");
        static readonly int VolumeId = Shader.PropertyToID("_DirtVolume");
        static readonly int VolumeMatrixId = Shader.PropertyToID("_WorldToVolume"), VolumeHomeId = Shader.PropertyToID("_VolumeToHome");
        static readonly int HasVolumeId = Shader.PropertyToID("_HasVolume");

        Texture2D mask;
        Texture3D mask3;
        byte[] pixels;
        bool[] counts;
        bool queued;
        static readonly List<DirtMaskSurface> changed = new List<DirtMaskSurface>();
        bool upload
        {
            get => queued;
            set
            {
                if (value && !queued) changed.Add(this);
                queued = value;
            }
        }

        /// <summary>Once a frame: sends whatever got wet to the graphics card. (Asking all 700 surfaces themselves costs more.)</summary>
        public static void UploadAll()
        {
            foreach (var s in changed) if (s != null) s.Upload();
            changed.Clear();
        }
        int width, height, depth;
        Vector2 size;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        Bounds bounds;

        public long InitialDirt { get; private set; }
        public long CurrentDirt { get; private set; }
        public float Clean01 => IsComplete ? 1f : InitialDirt > 0 ? 1f - (float)CurrentDirt / InitialDirt : 1f;
        public bool HasBeenCleaned => CurrentDirt != InitialDirt;
        public bool IsComplete { get; private set; }
        public int RowLength => width;
        public int RowCount => height * depth;
        public byte[] Pixels => pixels;
        public float Area => volume ? volumeArea : size.x > 0f ? size.x * size.y : Mathf.Abs(transform.lossyScale.x * transform.lossyScale.y); // the last for stations nobody has woken up yet
        public float CreditsWhenClean => Area * creditsPerSquareMetre;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Color GrimeColor { get; private set; } = new Color(0.24f, 0.19f, 0.12f);
        public Bounds Bounds => bounds;
        public Vector3 Center => bounds.center;
        public Vector3 Facing => volume ? Vector3.up : -transform.forward;

        /// <summary>Clean texture swapped in at runtime (the breaker chart).</summary>
        public void SetPicture(Texture t)
        {
            block.SetTexture("_MainTex", t);
            Push();
        }

        void Awake()
        {
            renderers = volume ? parts : new Renderer[] { GetComponent<MeshRenderer>() };
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            block = new MaterialPropertyBlock();
            if (volume)
            {
                width = voxels.x; height = voxels.y; depth = voxels.z;
                mask3 = new Texture3D(width, height, depth, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                block.SetTexture(VolumeId, mask3);
                toVolume = Matrix4x4.Scale(new Vector3(1f / volumeSize.x, 1f / volumeSize.y, 1f / volumeSize.z)) * Matrix4x4.Translate(-volumeMin);
                block.SetMatrix(VolumeMatrixId, toVolume * transform.worldToLocalMatrix);
                block.SetMatrix(VolumeHomeId, (toVolume * transform.worldToLocalMatrix).inverse); // the grain of the dirt goes by where it stands at home
                block.SetFloat(HasVolumeId, 1f);
            }
            else
            {
                Vector3 s = transform.lossyScale;
                size = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
                width = Side(size.x);
                height = Side(size.y);
                depth = 1;
                mask = new Texture2D(width, height, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                block.SetTexture(MaskTexId, mask);
                // Grime noise runs on across neighbouring panels, in metres.
                block.SetVector(NoiseScaleId, new Vector4(size.x * 1.5f, size.y * 1.5f, noiseOffset.x * 1.5f, noiseOffset.y * 1.5f));
                block.SetVector(MainTexStId, new Vector4(textureRect.z, textureRect.w, textureRect.x, textureRect.y));
            }
            pixels = new byte[width * height * depth];
            BuildCounts();
            Push();

            var mat = renderers[0].sharedMaterial;
            if (mat != null && mat.HasProperty(DirtColorId)) GrimeColor = mat.GetColor(DirtColorId);
        }

        int Side(float metres) => Mathf.Clamp(Mathf.CeilToInt(metres * pixelsPerMetre), 8, 512);

        void BuildCounts()
        {
            counts = new bool[pixels.Length];
            bool all = reachable == null || reachable.Length == 0;
            for (int i = 0; i < counts.Length; i++)
            {
                if (all) { counts[i] = true; continue; }
                if (volume) { counts[i] = reachable[i] != 0; continue; }
                int cx = (i % width) * reachW / width, cy = (i / width) * reachH / height;
                counts[i] = reachable[cy * reachW + cx] != 0;
            }
        }

        void OnEnable() => CleaningJob.Register(this);
        void OnDisable() => CleaningJob.Unregister(this);

        void OnDestroy()
        {
            if (mask != null) Destroy(mask);
            if (mask3 != null) Destroy(mask3);
        }

        /// <summary>Fills in patchy dirt. Same seed, same dirt, for everyone.</summary>
        public void GenerateDirt(int seed)
        {
            // Panels carry their place along the wall in noiseOffset, so patches run on across the seams.
            int id = volume ? surfaceId & 1023 : 0, s = seed % 97;
            float ox = id * 1.37f + 5.1f + s * 3.173f, oy = id * 0.91f + 2.3f + s * 2.419f;
            float cell = volume ? volumeSize.x / width : size.x / width;
            long total = 0;
            int i = 0;
            for (int z = 0; z < depth; z++)
            for (int y = 0; y < height; y++)
            {
                float v = (y + z * 0.7f) * cell + noiseOffset.y;
                for (int x = 0; x < width; x++, i++)
                {
                    float u = (x + z * 0.4f) * cell + noiseOffset.x;
                    float big = Mathf.PerlinNoise(ox + u * 0.35f, oy + v * 0.35f);
                    float fine = Mathf.PerlinNoise(ox * 4f + u * 1.4f, oy * 4f + v * 1.4f);
                    float amount = volume ? 0.72f + 0.3f * big : Mathf.Clamp01(0.5f + 0.65f * big + 0.3f * (fine - 0.5f));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(amount) * 255f);
                    pixels[i] = b;
                    if (counts[i]) total += b;
                }
            }
            InitialDirt = CurrentDirt = total;
            IsComplete = total == 0;
            upload = true;
            Upload();
        }

        /// <summary>Spotless straight away: already cleaned before (saved game, joining late).</summary>
        public void SetSpotless()
        {
            System.Array.Clear(pixels, 0, pixels.Length);
            CurrentDirt = 0;
            if (InitialDirt == 0) InitialDirt = 1;
            IsComplete = true;
            upload = true;
            Upload();
        }

        /// <summary>
        /// Washes everything inside a soft-edged ball of water. Returns how much dirt came off,
        /// scaled so a square metre is worth about the same on any surface.
        /// </summary>
        public long Splat(Vector3 point, float radius, float strength)
        {
            if (IsComplete) return 0;
            long removed = volume ? SplatVolume(point, radius, strength) : SplatFlat(point, radius, strength);
            if (removed != 0) upload = true;
            if (removed > 0) CheckComplete(true);
            return volume ? removed * 12 : removed;
        }

        long SplatFlat(Vector3 point, float radius, float strength)
        {
            Vector3 p = transform.InverseTransformPoint(point);
            float front = -p.z * transform.lossyScale.z; // quads face -Z
            if (front < -0.04f || front > radius * 0.95f) return 0;
            float r = Mathf.Sqrt(radius * radius - front * front);
            float ru = r / size.x, rv = r / size.y, u = p.x + 0.5f, v = p.y + 0.5f;
            if (u < -ru || v < -rv || u > 1f + ru || v > 1f + rv) return 0;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((u - ru) * width)), x1 = Mathf.Min(width - 1, Mathf.CeilToInt((u + ru) * width));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((v - rv) * height)), y1 = Mathf.Min(height - 1, Mathf.CeilToInt((v + rv) * height));
            long removed = 0;
            for (int y = y0; y <= y1; y++)
            {
                float dy = ((y + 0.5f) / height - v) / rv;
                for (int x = x0; x <= x1; x++)
                {
                    float dx = ((x + 0.5f) / width - u) / ru;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < 1f) removed += Rub(y * width + x, strength * (1f - d2));
                }
            }
            return removed;
        }

        long SplatVolume(Vector3 point, float radius, float strength)
        {
            Vector3 p = transform.InverseTransformPoint(point) - volumeMin;
            Vector3 c = new Vector3(volumeSize.x / width, volumeSize.y / height, volumeSize.z / depth);
            float r = Mathf.Max(radius, 0.3f) / Mathf.Abs(transform.lossyScale.x); // a voxel or two at least
            int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r) / c.x)), x1 = Mathf.Min(width - 1, Mathf.CeilToInt((p.x + r) / c.x));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((p.y - r) / c.y)), y1 = Mathf.Min(height - 1, Mathf.CeilToInt((p.y + r) / c.y));
            int z0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r) / c.z)), z1 = Mathf.Min(depth - 1, Mathf.CeilToInt((p.z + r) / c.z));
            long removed = 0;
            for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var d = new Vector3((x + 0.5f) * c.x - p.x, (y + 0.5f) * c.y - p.y, (z + 0.5f) * c.z - p.z) / r;
                float d2 = d.sqrMagnitude;
                if (d2 < 1f) removed += Rub((z * height + y) * width + x, strength * (1f - d2));
            }
            return removed;
        }

        int Rub(int i, float amount)
        {
            byte old = pixels[i];
            if (old == 0) return 0;
            int next = old - Mathf.CeilToInt(amount * 255f);
            if (next < CleanSnap) next = 0;
            pixels[i] = (byte)next;
            upload = true;
            if (!counts[i]) return 0;
            CurrentDirt -= old - next;
            return old - next;
        }

        /// <summary>Overwrites whole rows of the mask (brings late joiners up to date).</summary>
        public void ApplyRows(int rowStart, byte[] data)
        {
            int start = rowStart * width, count = Mathf.Min(data.Length, pixels.Length - start);
            for (int i = 0; i < count; i++)
            {
                if (counts[start + i]) CurrentDirt += data[i] - pixels[start + i];
                pixels[start + i] = data[i];
            }
            upload = true;
            CheckComplete(false); // catching up: no dings
        }

        /// <summary>Test hook: where every bit that counts is, in the world, with its place in Pixels.</summary>
        public void DevSpots(List<(Vector3 at, int pixel)> into)
        {
            into.Clear();
            int step = volume ? 1 : 2;
            for (int z = 0; z < depth; z++)
            for (int y = 0; y < height; y += step)
            for (int x = 0; x < width; x += step)
            {
                int i = (z * height + y) * width + x;
                if (!counts[i]) continue;
                into.Add((transform.TransformPoint(volume
                    ? volumeMin + new Vector3((x + 0.5f) / width * volumeSize.x, (y + 0.5f) / height * volumeSize.y, (z + 0.5f) / depth * volumeSize.z)
                    : new Vector3((x + 0.5f) / width - 0.5f, (y + 0.5f) / height - 0.5f, 0f)), i));
            }
        }

        /// <summary>Test hook: finish it in one go.</summary>
        public void DevFinish()
        {
            if (IsComplete) return;
            CurrentDirt = 0;
            CheckComplete(true);
        }

        void CheckComplete(bool announce)
        {
            if (IsComplete || 1f - (float)CurrentDirt / InitialDirt < finishAt) return;
            System.Array.Clear(pixels, 0, pixels.Length);
            CurrentDirt = 0;
            IsComplete = true;
            upload = true;
            if (announce) CleaningJob.NotifyCompleted(this);
        }

        /// <summary>Bright pulse when it's finished.</summary>
        public void Flash()
        {
            if (isActiveAndEnabled) StartCoroutine(FlashRoutine());
        }

        IEnumerator FlashRoutine()
        {
            const float duration = 0.8f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = 1f - t / duration;
                block.SetFloat(FlashId, 0.9f * k * k);
                Push();
                yield return null;
            }
            block.SetFloat(FlashId, 0f);
            Push();
        }

        void Push()
        {
            foreach (var r in renderers) r.SetPropertyBlock(block);
        }

        /// <summary>It has floated off somewhere: take the dirt along.</summary>
        public void Moved()
        {
            if (!volume || block == null) return;
            block.SetMatrix(VolumeMatrixId, toVolume * transform.worldToLocalMatrix);
            Push();
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        }
        Matrix4x4 toVolume;

        void Upload()
        {
            if (!upload) return;
            upload = false;
            if (mask != null) { mask.SetPixelData(pixels, 0); mask.Apply(false, false); }
            if (mask3 != null) { mask3.SetPixelData(pixels, 0); mask3.Apply(false, false); }
        }
    }
}
