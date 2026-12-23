#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors.Trailer
{
    /// <summary>
    /// A janitor for the camera: the same body, gun and spray as in the game, but moved by a JanitorClip
    /// instead of a player. What they spray really washes the station.
    /// </summary>
    public class TrailerActor : MonoBehaviour
    {
        JanitorRig rig;
        Transform pivot;
        Light torch;
        ParticleSystem[] sprayFx;
        ParticleSystem jetFx;
        Renderer[] tint;
        AudioSource spraySound, jetSound;
        float strokeTimer, yaw, pitch;

        /// <summary>The janitor prefab with everything to do with networking and playing taken out.</summary>
        public static TrailerActor Make(GameObject prefab, Transform parent, int who)
        {
            var wings = new GameObject("Wings").transform; // off, so nothing wakes up before it's been taken out
            wings.gameObject.SetActive(false);
            var go = Instantiate(prefab, wings);
            go.name = Cast.Names[who];
            var p = go.GetComponent<JanitorPlayer>();
            var a = go.AddComponent<TrailerActor>();
            a.rig = p.rig;
            a.pivot = p.cameraPivot;
            a.torch = p.torch;
            a.sprayFx = p.sprayFx;
            a.jetFx = p.jetFx;
            a.tint = p.tintRenderers;
            DestroyImmediate(p.playerCamera.gameObject);
            DestroyImmediate(p);
            DestroyImmediate(go.GetComponent<NetworkObject>());
            DestroyImmediate(go.GetComponent<CharacterController>());
            a.spraySound = a.Loop(a.pivot, ProceduralAudio.SprayLoop);
            a.jetSound = a.Loop(a.pivot, ProceduralAudio.JetLoop);
            a.rig.SetLook(who);
            a.rig.SetFirstPerson(false);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            Destroy(wings.gameObject);
            return a;
        }

        AudioSource Loop(Transform at, AudioClip clip)
        {
            var s = at.gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = s.playOnAwake = true;
            s.volume = 0f;
            s.spatialBlend = 0.7f;
            s.dopplerLevel = 0f;
            s.minDistance = 2.5f;
            s.maxDistance = 30f;
            return s;
        }

        public void Drive(JanitorClip c, float t, float length, float dt, bool first, float sound)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(length, 0.01f)), step = c.ease ? k * k * (3f - 2f * k) : k;
            var station = StationRoot.Current.transform;
            Vector3 World(Vector3 p) => station.TransformPoint(p);
            var at = World(TrailerDirector.Along(c.path, step));

            bool spraying = c.spray && c.gun && t >= c.sprayAfter && t < length - c.sprayStop;
            var dir = transform.forward;
            float wantYaw = yaw, wantPitch = c.lookDown;
            if (c.aim.Length > 0)
            {
                var target = TrailerDirector.Weave(World(TrailerDirector.Along(c.aim, k)), at, t, c.weave, c.weaveSpeed);
                wantYaw = Mathf.Atan2(target.x - at.x, target.z - at.z) * Mathf.Rad2Deg;
                for (int i = 0; i < 3; i++) // the gun is held a little to the right
                {
                    var d = target - Shoulder(at, wantYaw);
                    wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    wantPitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                    dir = d.normalized;
                }
            }
            else
            {
                var ahead = c.face != Vector3.zero ? World(c.face) - at
                    : World(TrailerDirector.Along(c.path, step + 0.02f)) - World(TrailerDirector.Along(c.path, step - 0.02f));
                ahead.y = 0f;
                if (ahead.sqrMagnitude > 0.0001f) wantYaw = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
            }
            float follow = first ? 1f : 1f - Mathf.Exp(-(spraying ? 30f : 9f) * dt);
            yaw = Mathf.LerpAngle(yaw, wantYaw, follow);
            pitch = Mathf.Lerp(pitch, wantPitch, follow);

            if (first) gameObject.SetActive(false);
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            if (first)
            {
                foreach (var r in tint) if (r != null) r.material.color = JanitorPlayer.Suit(c.suit);
                strokeTimer = 0f;
                gameObject.SetActive(true); // after moving, or the legs would run to catch up
                foreach (var fx in sprayFx) fx.Clear();
                jetFx.Clear();
                spraySound.Play();
                jetSound.Play();
            }

            rig.Carry(c.gun, c.cannon);
            rig.pitch = pitch;
            rig.spraying = spraying;
            rig.wave = c.wave && t >= c.waveAfter ? 1f : 0f;
            rig.reachAt = World(Vector3.Lerp(c.reach, c.reachTo, Mathf.Clamp01((t - c.pullAt) / 0.24f)));
            rig.reach = c.reachFor <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - c.reachAfter) * 4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((c.reachAfter + c.reachFor - t) * 4f));
            if (first) rig.Snap();
            foreach (var fx in sprayFx) { var e = fx.emission; e.enabled = spraying; }
            { var e = jetFx.emission; e.enabled = c.jet; }
            torch.enabled = CrewState.Instance != null && !CrewState.Instance.PowerOn;
            spraySound.volume = Mathf.MoveTowards(spraySound.volume, spraying ? 0.3f * sound : 0f, dt * 3f);
            jetSound.volume = Mathf.MoveTowards(jetSound.volume, c.jet ? 0.4f * sound : 0f, dt * 3f);

            if (!spraying) return;
            strokeTimer -= dt;
            for (int i = 0; i < 8 && strokeTimer <= 0f; i++)
            {
                strokeTimer += 0.04f;
                if (!Physics.Raycast(Shoulder(at, yaw), dir, out var hit, 12f, JanitorPlayer.SprayMask, QueryTriggerInteraction.Ignore)) continue;
                float far = Mathf.Clamp01(hit.distance / 7f), radius = 0.4f * c.power * Mathf.Lerp(0.7f, 1.6f, far);
                long removed = CleaningJob.Splat(hit.point, radius, Mathf.Min(1f, 0.45f * c.power * Mathf.Lerp(1f, 0.6f, far)), out var grime);
                if (JuiceDirector.Instance != null) JuiceDirector.Instance.Splash(hit.point, hit.normal, radius, removed, grime);
            }
        }

        static Vector3 Shoulder(Vector3 at, float yaw) => at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.125f, 1.13f, 0.08f);

        public void Leave()
        {
            if (!gameObject.activeSelf) return;
            spraySound.volume = jetSound.volume = 0f;
            gameObject.SetActive(false);
        }
    }
}
#endif
