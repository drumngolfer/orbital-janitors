using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Shared feedback effects: spray splashes and grime flecks, the sparkle + bell when a surface
    /// is finished, the all-clean fanfare, one-shot sounds and the station hum.
    /// Lives on the NetworkManager object in the Station scene.
    /// </summary>
    public class JuiceDirector : MonoBehaviour
    {
        public Material particleMaterial;
        [Tooltip("Soap bubble, and a flat ring for ripples.")]
        public Material bubbleMaterial, ringMaterial;
        public Material foamMaterial;
        [Range(0f, 1f)] public float masterVolume = 0.8f;

        public static JuiceDirector Instance { get; private set; }

        ParticleSystem particles, bubbles, rings, drips;
        float nextDrip;
        AudioSource[] pool;
        int poolIndex;

        void Awake()
        {
            Instance = this;
            BuildParticles();

            pool = new AudioSource[12];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Sfx" + i);
                go.transform.SetParent(transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.dopplerLevel = 0f;
                a.minDistance = 2f;
                a.maxDistance = 40f;
                pool[i] = a;
            }

            var hum = gameObject.AddComponent<AudioSource>();
            hum.clip = ProceduralAudio.Hum;
            hum.loop = true;
            hum.volume = 0.1f * masterVolume;
            hum.spatialBlend = 0f;
            hum.Play();
        }

        void OnEnable()
        {
            CleaningJob.SurfaceCompleted += OnSurfaceCompleted;
            CleaningJob.StationCompleted += OnStationCompleted;
            CrewState.Cued += OnCue;
        }

        void OnDisable()
        {
            CleaningJob.SurfaceCompleted -= OnSurfaceCompleted;
            CleaningJob.StationCompleted -= OnStationCompleted;
            CrewState.Cued -= OnCue;
        }

        // ---------- Sounds ----------

        public void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch = 1f, float spatial = 1f)
        {
            var a = pool[poolIndex++ % pool.Length];
            a.transform.position = position;
            a.clip = clip;
            a.volume = volume * masterVolume;
            a.pitch = pitch;
            a.spatialBlend = spatial;
            a.Play();
        }

        public void Play2D(AudioClip clip, float volume, float pitch = 1f) =>
            PlayAt(clip, transform.position, volume, pitch, 0f);

        // ---------- Particles ----------

        /// <summary>
        /// Water landing: spray thrown back off the surface, a ripple, soap bubbles where dirt is
        /// lifting, flecks of the actual grime, and now and then a dirty run down the wall.
        /// </summary>
        public void Splash(Vector3 point, Vector3 normal, float radius, long dirtRemoved, Color grime)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(side, normal);
            Vector3 Around(float r)
            {
                Vector2 q = Random.insideUnitCircle * r;
                return side * q.x + up * q.y;
            }
            bool dirty = dirtRemoved > 0;

            // Thrown back in a crown, mostly along the surface
            for (int i = 0; i < 5; i++)
            {
                Vector3 out2 = Around(1f);
                p.position = point + normal * 0.03f + out2 * radius * 0.25f;
                p.velocity = normal * Random.Range(0.5f, 1.8f) + out2 * Random.Range(1.5f, 3.6f);
                p.startSize = Random.Range(0.018f, 0.045f);
                p.startLifetime = Random.Range(0.25f, 0.55f);
                p.startColor = Color.Lerp(new Color(0.82f, 0.94f, 1f, 0.75f), new Color(grime.r * 1.6f, grime.g * 1.6f, grime.b * 1.6f, 0.8f), dirty ? Random.value * 0.55f : 0f);
                particles.Emit(p, 1);
            }
            // Mist hanging over the spot
            p.position = point + normal * 0.08f + Around(radius * 0.5f);
            p.velocity = normal * Random.Range(0.3f, 0.8f) + Around(0.5f);
            p.startSize = Random.Range(0.22f, 0.42f);
            p.startLifetime = Random.Range(0.35f, 0.6f);
            p.startColor = new Color(0.85f, 0.95f, 1f, 0.10f);
            particles.Emit(p, 1);

            if (Random.value < 0.4f)
            {
                rings.Emit(new ParticleSystem.EmitParams
                {
                    position = point + normal * 0.012f + Around(radius * 0.35f), velocity = normal * 0.0001f,
                    startSize = radius * Random.Range(0.7f, 1.2f), startLifetime = 0.32f, startColor = new Color(0.9f, 0.98f, 1f, 0.35f),
                    rotation3D = Quaternion.LookRotation(-normal).eulerAngles, applyShapeToPosition = false,
                }, 1);
            }

            int flecks = Mathf.Clamp((int)(dirtRemoved / 3000), 0, 5);
            for (int i = 0; i < flecks; i++)
            {
                p.position = point + normal * 0.02f + Around(radius * 0.5f);
                p.velocity = normal * Random.Range(1.2f, 3.2f) + Random.insideUnitSphere * 1.8f;
                p.startSize = Random.Range(0.02f, 0.055f);
                p.startLifetime = Random.Range(0.6f, 1.1f);
                var c = grime * Random.Range(0.8f, 1.2f);
                c.a = 1f;
                p.startColor = c;
                particles.Emit(p, 1);
            }

            // Suds: only where there's something to clean
            if (dirtRemoved > 400)
                for (int i = 0; i < 2; i++)
                {
                    p.position = point + normal * Random.Range(0.015f, 0.05f) + Around(radius * 0.75f);
                    p.velocity = normal * Random.Range(0.02f, 0.16f) + Vector3.up * Random.Range(0f, 0.12f);
                    p.startSize = Random.Range(0.025f, 0.085f);
                    p.startLifetime = Random.Range(0.7f, 1.9f);
                    p.startColor = new Color(1f, 1f, 1f, Random.Range(0.55f, 0.9f));
                    bubbles.Emit(p, 1);
                }

            // Dirty water running down the wall
            if (Mathf.Abs(normal.y) < 0.4f && Time.time > nextDrip)
            {
                nextDrip = Time.time + 0.07f;
                p.position = point + normal * 0.014f + side * Random.Range(-radius, radius) * 0.7f;
                p.velocity = Vector3.down * Random.Range(0.35f, 0.9f);
                p.startSize = Random.Range(0.02f, 0.035f);
                p.startLifetime = Random.Range(0.8f, 1.6f);
                p.startColor = dirty ? new Color(grime.r * 1.2f, grime.g * 1.2f, grime.b * 1.2f, 0.7f) : new Color(0.85f, 0.95f, 1f, 0.35f);
                drips.Emit(p, 1);
            }
        }

        void Sparkle(DirtMaskSurface s, int count)
        {
            var b = s.Bounds;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.position = new Vector3(
                    Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
                p.velocity = Vector3.up * Random.Range(0.5f, 2f) + Random.insideUnitSphere * 0.6f;
                p.startSize = Random.Range(0.06f, 0.16f);
                p.startLifetime = Random.Range(0.6f, 1.2f);
                p.startColor = Color.Lerp(new Color(0.5f, 0.95f, 1f), Color.white, Random.value);
                particles.Emit(p, 1);
            }
        }

        // ---------- Events ----------

        void OnSurfaceCompleted(DirtMaskSurface s)
        {
            s.Flash();
            int count = Mathf.Clamp(Mathf.RoundToInt(s.Area * 6f), 20, 160);
            Sparkle(s, count);
            PlayAt(ProceduralAudio.Ding, s.Center, 0.9f, Random.Range(0.94f, 1.12f), 0.35f);
        }

        void OnStationCompleted()
        {
            Play2D(ProceduralAudio.Fanfare, 1f);
            foreach (var s in CleaningJob.Surfaces) Sparkle(s, 8);
        }

        void OnPurchased()
        {
            // Two quick rising bells: "ka-ching".
            Play2D(ProceduralAudio.Ding, 0.7f, 1.5f);
            StartCoroutine(Delayed(0.09f, () => Play2D(ProceduralAudio.Ding, 0.7f, 2f)));
        }

        void OnCue(CrewState.Cue cue)
        {
            switch (cue)
            {
                case CrewState.Cue.Purchase: OnPurchased(); break;
                case CrewState.Cue.Pickup: Play2D(ProceduralAudio.Ding, 0.6f, 1.25f); break;
                case CrewState.Cue.Clunk: Play2D(ProceduralAudio.Clunk, 0.8f, Random.Range(0.95f, 1.05f)); break;
                case CrewState.Cue.Wrong: Play2D(ProceduralAudio.Buzz, 0.7f); break;
                case CrewState.Cue.PowerOn: Play2D(ProceduralAudio.PowerUp, 0.9f); StartCoroutine(Delayed(1.9f, () => Play2D(ProceduralAudio.Fanfare, 0.6f))); break;
                case CrewState.Cue.Repair: Play2D(ProceduralAudio.Clunk, 0.8f, 1.3f); StartCoroutine(Delayed(0.25f, () => Play2D(ProceduralAudio.Clunk, 0.8f, 1.6f))); StartCoroutine(Delayed(0.5f, () => Play2D(ProceduralAudio.Ding, 0.8f))); break;
                case CrewState.Cue.Wipe: Play2D(ProceduralAudio.ScrubLoop, 0.5f, 1.25f); StartCoroutine(Delayed(0.6f, () => Play2D(ProceduralAudio.Ding, 0.5f, 1.25f))); break;
                case CrewState.Cue.Step: Play2D(ProceduralAudio.Clunk, 0.6f, 1.4f); break;
                case CrewState.Cue.Gear: Bells(0.11f, 0.75f, 1f, 1.25f, 1.5f); break;
                case CrewState.Cue.Secret: Bells(0.09f, 1.5f, 1.26f, 1.5f, 2f, 2.52f); break;
                case CrewState.Cue.Mission: StartCoroutine(Delayed(0.8f, () => Play2D(ProceduralAudio.Fanfare, 0.55f, 1.2f))); break;
                case CrewState.Cue.Part: Play2D(ProceduralAudio.Clunk, 0.6f, 1.5f); Bells(0.1f, 1f, 1.33f); break;
                case CrewState.Cue.Burn:
                    var fire = StationRoot.Current != null ? StationRoot.Current.incinerator : null;
                    if (fire != null) { Flames(fire); PlayAt(ProceduralAudio.Whoosh, fire.position, 1f, Random.Range(0.92f, 1.08f), 0.7f); }
                    StartCoroutine(Delayed(0.35f, () => Play2D(ProceduralAudio.Ding, 0.45f, 1.5f)));
                    break;
                case CrewState.Cue.Fed:
                    if (StationRoot.Current != null && StationRoot.Current.monster != null) StationRoot.Current.monster.Chew();
                    Bells(0.12f, 1f, 1.2f, 1.5f, 1.8f);
                    break;
                case CrewState.Cue.TakeOff: Play2D(ProceduralAudio.PowerUp, 1f, 1.4f); break;
                // Things that go wrong (CrewEvents.cs)
                case CrewState.Cue.Alarm: Play2D(ProceduralAudio.Alarm, 0.55f); break;
                case CrewState.Cue.PowerCut: Play2D(ProceduralAudio.PowerDown, 0.9f); break;
                case CrewState.Cue.Float: Play2D(ProceduralAudio.Floaty, 0.6f); break;
                case CrewState.Cue.Surge: Play2D(ProceduralAudio.PowerUp, 0.8f, 1.8f); Bells(0.07f, 1f, 1.26f, 1.5f, 2f); break;
                case CrewState.Cue.Meteors: Play2D(ProceduralAudio.Rumble, 0.9f); break;
                case CrewState.Cue.Rock: Play2D(ProceduralAudio.Clunk, 0.6f, 0.8f); Bells(0.08f, 1.5f, 2f); break;
            }
        }

        /// <summary>Rustling, chewing, fire and the rest of it.</summary>
        public void Rustle(int pieces)
        {
            Play2D(ProceduralAudio.Rustle, 0.6f, Random.Range(0.9f, 1.15f));
            for (int i = 0; i < pieces; i++) StartCoroutine(Delayed(0.12f + i * 0.07f, () => Play2D(ProceduralAudio.Blip, 0.3f, 1.4f)));
        }

        /// <summary>What an emote sounds like, for everyone near it.</summary>
        public void EmoteSound(int which, Vector3 at, float spatial)
        {
            at += Vector3.up * 1.4f;
            void Note(float when, AudioClip clip, float volume, float pitch) => StartCoroutine(Delayed(when, () => PlayAt(clip, at, volume, pitch, spatial)));
            switch (which)
            {
                case 1: Note(0.05f, ProceduralAudio.Ding, 0.4f, 1.5f); Note(0.6f, ProceduralAudio.Ding, 0.4f, 1.7f); Note(1.15f, ProceduralAudio.Ding, 0.4f, 2f); break;
                case 3: Note(0.25f, ProceduralAudio.Blip, 0.5f, 1.2f); Note(2f, ProceduralAudio.Clunk, 0.5f, 1.6f); break;
                case 4: for (int i = 0; i < 12; i++) Note(i / 2.6f, ProceduralAudio.Blip, 0.35f, i % 2 == 0 ? 0.55f : 0.8f); break;
                case 5: for (int i = 0; i < 9; i++) Note(0.2f + i * 0.5f, ProceduralAudio.Buzz, 0.3f, new[] { 1f, 1.19f, 1.33f, 1f, 1.19f, 1.41f, 1.33f, 1.19f, 1f }[i]); break;
                case 6: for (int i = 0; i < 9; i++) Note(0.1f + i * 0.62f, ProceduralAudio.Ding, i % 3 == 0 ? 0.35f : 0.2f, i % 3 == 0 ? 0.75f : 1.12f); break;
                case 7: Note(0f, ProceduralAudio.PowerUp, 0.5f, 1.6f); Note(2.4f, ProceduralAudio.Blip, 0.5f, 0.5f); break;
            }
        }

        /// <summary>Flames shoot out of the incinerator, and a few sparks with them.</summary>
        void Flames(Transform at)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < 46; i++)
            {
                bool spark = i % 4 == 0;
                p.position = at.position + Random.insideUnitSphere * 0.16f;
                p.velocity = at.forward * Random.Range(0.4f, spark ? 3.2f : 1.7f) + Vector3.up * Random.Range(0.3f, 1.6f) + Random.insideUnitSphere * 0.4f;
                p.startSize = spark ? Random.Range(0.02f, 0.04f) : Random.Range(0.12f, 0.34f);
                p.startLifetime = Random.Range(0.3f, spark ? 1.2f : 0.75f);
                p.startColor = Color.Lerp(new Color(1f, 0.32f, 0.05f, 0.9f), new Color(1f, 0.85f, 0.3f, 0.9f), Random.value);
                particles.Emit(p, 1);
            }
        }

        /// <summary>A few sparks trailing off something hot.</summary>
        public void Embers(Vector3 at, int count)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                p.position = at + Random.insideUnitSphere * 0.2f;
                p.velocity = Vector3.up * Random.Range(0.2f, 1.2f) + Random.insideUnitSphere * 0.5f;
                p.startSize = Random.Range(0.04f, 0.2f);
                p.startLifetime = Random.Range(0.25f, 0.8f);
                p.startColor = Color.Lerp(new Color(1f, 0.32f, 0.05f, 0.9f), new Color(1f, 0.85f, 0.3f, 0.9f), Random.value);
                particles.Emit(p, 1);
            }
        }

        /// <summary>A space rock hitting the floor.</summary>
        public void Impact(Vector3 at)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < 54; i++)
            {
                bool dust = i % 3 == 0;
                var way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                p.position = at + way * 0.2f + Vector3.up * 0.08f;
                p.velocity = way * Random.Range(0.8f, dust ? 1.8f : 4.5f) + Vector3.up * Random.Range(0.3f, dust ? 0.9f : 3.4f);
                p.startSize = dust ? Random.Range(0.25f, 0.6f) : Random.Range(0.02f, 0.06f);
                p.startLifetime = dust ? Random.Range(0.6f, 1.3f) : Random.Range(0.4f, 1.1f);
                p.startColor = dust ? new Color(0.62f, 0.56f, 0.5f, 0.35f) : Color.Lerp(new Color(1f, 0.4f, 0.08f), new Color(1f, 0.9f, 0.4f), Random.value);
                particles.Emit(p, 1);
            }
            PlayAt(ProceduralAudio.Thud, at, 1f, Random.Range(0.6f, 0.75f), 0.75f);
            PlayAt(ProceduralAudio.Clunk, at, 0.6f, 0.6f, 0.85f);
        }

        void Bells(float gap, params float[] pitches)
        {
            for (int i = 0; i < pitches.Length; i++)
            {
                float p = pitches[i];
                StartCoroutine(Delayed(i * gap, () => Play2D(ProceduralAudio.Ding, 0.6f, p)));
            }
        }

        /// <summary>A small twinkle, for things worth a closer look.</summary>
        public void Glint(Vector3 at)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < 5; i++)
            {
                p.position = at + Random.insideUnitSphere * 0.13f;
                p.velocity = Vector3.up * Random.Range(0.1f, 0.35f);
                p.startSize = Random.Range(0.03f, 0.08f);
                p.startLifetime = Random.Range(0.4f, 0.8f);
                p.startColor = Color.Lerp(new Color(1f, 0.85f, 0.35f), Color.white, Random.value);
                particles.Emit(p, 1);
            }
        }

        /// <summary>A shot from a gun: a wobbling ball in an arc, then a great many bubbles. With a colour it's a water balloon.</summary>
        public void FoamBall(Vector3 from, Vector3 to, Vector3 normal, float radius, Color? balloon, System.Action landed)
        {
            PlayAt(ProceduralAudio.Thud, from, balloon != null ? 0.6f : 0.9f, balloon != null ? 2.4f : 1.8f, 0.5f);
            StartCoroutine(FoamFlight(from, to, normal, radius, balloon, landed));
        }

        System.Collections.IEnumerator FoamFlight(Vector3 from, Vector3 to, Vector3 normal, float radius, Color? balloon, System.Action landed)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(ball.GetComponent<Collider>());
            ball.name = "Foam";
            var r = ball.GetComponent<Renderer>();
            r.sharedMaterial = foamMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (balloon != null) r.material.color = balloon.Value;
            float big = Mathf.Lerp(0.2f, 0.4f, Mathf.InverseLerp(0.7f, 1.6f, radius));
            float far = Vector3.Distance(from, to), time = Mathf.Max(0.12f, far / (balloon != null ? 12f : 16f)), arc = balloon != null ? 0.14f : 0.06f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time, size = Mathf.Lerp(0.07f, big, k), wob = Mathf.Sin(t * 45f) * 0.14f;
                ball.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * far * arc);
                ball.transform.localScale = new Vector3(1f + wob, 1f - wob, 1f + wob) * size;
                if (balloon == null) Suds(ball.transform.position, Vector3.zero, size * 0.6f, 2);
                yield return null;
            }
            Destroy(ball);
            PlayAt(ProceduralAudio.Thud, to, 1f, 1.3f, 0.6f);
            PlayAt(ProceduralAudio.ScrubLoop, to, 0.5f, 1.1f, 0.6f);
            landed();
            Suds(to + normal * 0.08f, normal, radius * 0.8f, Mathf.RoundToInt(Mathf.Clamp(60f * radius * radius, 26f, 130f)));
        }

        void Suds(Vector3 at, Vector3 normal, float radius, int count)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                var out2 = Random.insideUnitSphere * radius;
                if (normal != Vector3.zero) out2 = Vector3.ProjectOnPlane(out2, normal) + normal * Random.Range(0f, 0.12f);
                p.position = at + out2;
                p.velocity = normal * Random.Range(0.1f, 0.7f) + Random.insideUnitSphere * 0.25f + Vector3.down * 0.1f;
                p.startSize = Random.Range(0.04f, 0.15f);
                p.startLifetime = Random.Range(0.5f, 2.2f);
                p.startColor = new Color(1f, 1f, 1f, Random.Range(0.6f, 0.95f));
                bubbles.Emit(p, 1);
            }
        }

        System.Collections.IEnumerator Delayed(float seconds, System.Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }

        void BuildParticles()
        {
            particles = MakeSystem("Splashes", particleMaterial, 4000, 0.35f, true);
            bubbles = MakeSystem("Suds", bubbleMaterial, 900, 0f, false);
            rings = MakeSystem("Ripples", ringMaterial, 60, 0f, false);
            drips = MakeSystem("Drips", particleMaterial, 300, 0.06f, false);

            var grow = rings.sizeOverLifetime;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.15f, 1f, 1f));
            rings.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
            var pop = bubbles.sizeOverLifetime;
            pop.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.15f, 1f), new Keyframe(0.93f, 1.05f), new Keyframe(1f, 1.35f)));
            var trail = drips.GetComponent<ParticleSystemRenderer>();
            trail.renderMode = ParticleSystemRenderMode.Stretch;
            trail.velocityScale = 0.16f;
            trail.lengthScale = 1.5f;
        }

        ParticleSystem MakeSystem(string name, Material material, int max, float gravity, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startSpeed = 0f;
            main.startRotation3D = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity; // low gravity, so flecks float a little
            main.maxParticles = max;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;

            if (collide)
            {
                var collision = ps.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.mode = ParticleSystemCollisionMode.Collision3D;
                collision.collidesWith = JanitorPlayer.SprayMask;
                collision.dampen = 0.5f;
                collision.bounce = 0.3f;
                collision.quality = ParticleSystemCollisionQuality.Low;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }
}
