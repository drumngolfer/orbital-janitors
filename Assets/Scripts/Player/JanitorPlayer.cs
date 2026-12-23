using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Networked first-person janitor: low-gravity movement, jetpack and a cleaning sprayer.
    ///
    /// Networking model (owner-authoritative, good enough for co-op with friends):
    /// - The owner moves locally and writes position/look/spraying/jetting into NetworkVariables.
    /// - Each spray tick is applied locally right away and sent to everyone else as a small
    ///   "stroke" RPC (where the water landed, radius, strength). Everyone washes the same spots,
    ///   so the dirt stays in sync without ever sending textures.
    /// - When someone joins late, or the crew flies back to a station they've been to, the host
    ///   sends what's clean already and the half-done masks in row chunks.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class JanitorPlayer : NetworkBehaviour
    {
        [Header("References")]
        public Transform cameraPivot;
        public Camera playerCamera;
        public AudioListener audioListener;
        [Tooltip("Jet, mist and droplets.")]
        public ParticleSystem[] sprayFx;
        public Transform sprayerModel;
        [Tooltip("Lit while the station has no power.")]
        public Light torch;
        public JanitorRig rig;
        public Transform jetpackNozzle;
        public ParticleSystem jetFx;
        public Renderer[] tintRenderers;
        [Tooltip("Body parts that would block your own view; they still cast shadows.")]
        public Renderer[] hideForOwner;

        [Header("Movement (low gravity)")]
        public float walkSpeed = 5f;
        public float airControl = 0.6f;
        public float gravity = -4f;
        public float jumpSpeed = 3.2f;
        public float lookSensitivity = 2f;

        [Header("Jetpack")]
        public float jetpackAccel = 9f;
        public float fuelMax = 2.5f;
        public float fuelRegen = 0.8f;

        [Header("Sprayer")]
        public float sprayRange = 7f;
        public float sprayRadius = 0.4f;
        [Range(0f, 1f)] public float sprayStrength = 0.45f;
        public float sprayInterval = 0.04f;

        [Header("Suds Cannon (right click)")]
        public float foamCooldown = 5f;
        public float foamRadius = 1.5f;
        public float foamRange = 14f;

        [Header("Feel")]
        public float baseFov = 75f;
        public float jetFovBoost = 6f;
        [Range(0f, 1f)] public float volume = 0.8f;

        public static JanitorPlayer Local { get; private set; }
        public float Fuel01 => FuelMax > 0 ? fuel / FuelMax : 0f;
        public float Foam01 => Mathf.Clamp01(1f - foamWait / foamCooldown);
        /// <summary>The name they typed, or else their janitor's own.</summary>
        public string PlayerName => netName.Value.Length > 0 ? netName.Value.ToString() : Cast.Names[Look];
        public Color Tint => Palette[Slot % Palette.Length];
        public Vector3 HeadTop => rig.head.position + Vector3.up * 0.36f;

        /// <summary>Their own upgrades and gear (see Kits). The host decides.</summary>
        public int Kit => netKit.Value;
        public void ServerSetKit(int kit) => netKit.Value = kit;

        int Slot => netSeat.Value & 7;
        int Look => (netSeat.Value >> 3) % Cast.Names.Length;

        // Base values above, plus your upgrades and what the crew has found.
        public float FuelMax => fuelMax + CrewState.ExtraFuel;
        public float SprayRange => sprayRange + CrewState.ExtraRange;
        float WalkSpeed => walkSpeed * CrewState.SpeedMult;

        /// <summary>The cleanable surface under the crosshair (owner only), or null.</summary>
        public DirtMaskSurface AimSurface { get; private set; }

        /// <summary>Something dirty you're spraying at that the water doesn't reach from here.</summary>
        public DirtMaskSurface FarSurface { get; private set; }

        /// <summary>What E would use right now (owner only), or null.</summary>
        public Interactable Target { get; private set; }

        /// <summary>The spray stops at everything except the rough boxes that keep feet out of props.</summary>
        public const int BodyOnlyLayer = 9, SprayOnlyLayer = 8;
        public const int SprayMask = ~(1 << BodyOnlyLayer | 1 << 2);

        // Dev hooks used by the automated test mode (AutoTest.cs). Not used in normal play.
        [System.NonSerialized] public bool DevAutoSpray, DevJet;
        [System.NonSerialized] public Vector3 DevWalk; // like pushing the stick this far, in this direction
        public void DevFoam() => FireFoam();
        public void DevAim(float newYaw, float newPitch)
        {
            yaw = newYaw;
            pitch = newPitch;
        }

        /// <summary>Test hook: a networked stroke anywhere, without aiming at it.</summary>
        public void DevStroke(Vector3 point, Vector3 normal, float radius, float strength)
        {
            ApplyStroke(point, normal, radius, strength);
            SprayStrokeRpc(point, normal, radius, strength);
        }

        public void DevTeleport(Vector3 to) => MoveTo(to);
        public void DevUse()
        {
            if (Target != null && CrewState.Instance != null) Use(Target, CrewState.Instance);
            else Debug.Log("[AutoTest] PROBLEM: nothing to use here");
        }

        static readonly Color[] Palette =
        {
            new Color(1f, 0.55f, 0.1f), new Color(0.2f, 0.75f, 1f),
            new Color(0.55f, 1f, 0.3f), new Color(1f, 0.35f, 0.7f),
            new Color(1f, 0.88f, 0.15f), new Color(0.62f, 0.42f, 1f),
        };

        /// <summary>Suit colours, in the order people join.</summary>
        public static Color Suit(int i) => Palette[i % Palette.Length];

        // ---------- Voice ----------

        VoiceEar ear;

        /// <summary>Speaking to the crew right now.</summary>
        public bool Talking => IsOwner ? VoiceChat.Sending : ear != null && ear.Talking && !Muted;
        public float VoiceLevel => IsOwner ? Mathf.InverseLerp(-50f, -15f, VoiceChat.Loudness) : ear != null ? Mathf.Clamp01(ear.Level * 2f) : 0f;
        public bool Muted => !IsOwner && VoiceChat.IsMuted(OwnerClientId);
        public VoiceEar DevEar => ear;

        public void SendVoice(byte[] packet) => VoiceRpc(packet);

        /// <summary>Unreliable on purpose: a word that arrives late is worth less than the next one on time.</summary>
        [Rpc(SendTo.NotMe, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        void VoiceRpc(byte[] packet)
        {
            if (IsOwner || Muted || GameSettings.VoiceMode == VoiceMode.Off) return;
            if (ear == null) ear = VoiceEar.On(rig.head, false);
            if (VoiceChat.DevBadNet) StartCoroutine(HearBadly(packet));
            else ear.Hear(packet);
        }

        /// <summary>Test hook: a poor connection, with one packet in twenty lost and the rest late by a different bit each time.</summary>
        IEnumerator HearBadly(byte[] packet)
        {
            if (Random.value < 0.05f) yield break;
            yield return new WaitForSecondsRealtime(Random.Range(0.02f, 0.1f));
            ear.Hear(packet);
        }

        const int SnapshotBytesPerMessage = 4096; // stays under the transport's default packet limit

        readonly NetworkVariable<Vector3> netPosition = new NetworkVariable<Vector3>(
            Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> netYaw = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<float> netPitch = new NetworkVariable<float>(
            0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> netSpraying = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> netJetting = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<FixedString32Bytes> netName = new NetworkVariable<FixedString32Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // From the host: slot (place and colour) in 3 bits, then the face. And what they own.
        readonly NetworkVariable<int> netSeat = new NetworkVariable<int>();
        readonly NetworkVariable<int> netKit = new NetworkVariable<int>();

        CharacterController controller;
        Vector3 velocity;
        float yaw, pitch, fuel, sprayTimer, showDirt;
        static readonly int ShowDirtId = Shader.PropertyToID("_ShowDirt");
        bool localSpraying, localJetting;
        float foamWait, nextNag;

        // Feel state
        AudioSource sprayAudio, scrubAudio, jetAudio;
        float scrubLevel, lastStrokeTime = -10f, landDip, recoil;
        Vector3 pivotBase, gunBase;
        RaycastHit aimHit;
        bool aimHasHit;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            fuel = fuelMax;
            pivotBase = cameraPivot.localPosition;
            if (sprayerModel != null) gunBase = sprayerModel.localPosition;

            Transform sprayAt = sprayFx.Length > 0 ? sprayFx[0].transform : transform;
            sprayAudio = MakeLoop(sprayAt, ProceduralAudio.SprayLoop);
            scrubAudio = MakeLoop(sprayAt, ProceduralAudio.ScrubLoop);
            jetAudio = MakeLoop(jetpackNozzle != null ? jetpackNozzle : transform, ProceduralAudio.JetLoop);
        }

        public override void OnNetworkSpawn()
        {
            all.Add(this);
            if (IsServer)
            {
                var (slot, look) = CrewDoor.Seat(OwnerClientId);
                netSeat.Value = slot | look << 3;
            }
            foreach (var r in tintRenderers)
                if (r != null) r.material.color = Tint;

            rig.SetLook(Look);
            rig.SetFirstPerson(IsOwner);

            if (IsOwner)
            {
                Local = this;
                netName.Value = GameSettings.PlayerName;
                foreach (var r in hideForOwner)
                    if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

                // Your own sounds play "in your head", not from a point in the world.
                sprayAudio.spatialBlend = scrubAudio.spatialBlend = jetAudio.spatialBlend = 0f;

                GoToSpawn();
                CleaningJob.StationApplied += GoToSpawn;

                playerCamera.enabled = true;
                playerCamera.fieldOfView = baseFov;
                audioListener.enabled = true;
                MenuCamera.Show(false);
                PushState();
            }
            else
            {
                playerCamera.enabled = false;
                audioListener.enabled = false;
                controller.enabled = false; // remote copies are moved by network state only
                transform.position = netPosition.Value;
                yaw = netYaw.Value;
                pitch = netPitch.Value;
            }

            // The host brings a late joiner up to date with everything cleaned so far.
            if (IsServer && !IsOwner)
            {
                CleaningJob.StationApplied += ResendMasks;
                ResendMasks();
            }
        }

        public override void OnNetworkDespawn()
        {
            all.Remove(this);
            CleaningJob.StationApplied -= GoToSpawn;
            CleaningJob.StationApplied -= ResendMasks;
            if (IsOwner)
            {
                Shader.SetGlobalFloat(ShowDirtId, 0f);
                if (Local == this) Local = null;
                MenuCamera.Show(true);
            }
        }

        void Update()
        {
            if (!IsSpawned) return;

            if (IsOwner) OwnerUpdate();
            else
            {
                RemoteUpdate();
                HideIfInside();
            }

            UpdateEffects();
        }

        // ---------- Owner ----------

        void OwnerUpdate()
        {
            float dt = Time.deltaTime;

            // GameUI owns the mouse: it's free while a menu or the crew terminal is open.
            bool locked = GameUI.GameplayInput;

            if (locked)
            {
                var turn = Controls.Turn(lookSensitivity);
                yaw += turn.x;
                pitch = Mathf.Clamp(pitch - turn.y, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            Vector2 input = locked ? Controls.Move : Vector2.zero;
            Vector3 wish = transform.TransformDirection(new Vector3(input.x, 0f, input.y)) * WalkSpeed;
            if (DevWalk != Vector3.zero) wish = DevWalk * WalkSpeed;

            bool grounded = controller.isGrounded;
            localJetting = false;
            if (grounded)
            {
                velocity.x = wish.x;
                velocity.z = wish.z;
                if (velocity.y < 0f) velocity.y = -0.5f;
                if ((locked && Controls.Down(Act.Jump)) || DevJet) velocity.y = jumpSpeed * CrewState.JumpMult;
                fuel = Mathf.Min(FuelMax, fuel + fuelRegen * CrewState.RefillMult * dt);
            }
            else
            {
                float k = 1f - Mathf.Exp(-airControl * 4f * dt);
                velocity.x = Mathf.Lerp(velocity.x, wish.x, k);
                velocity.z = Mathf.Lerp(velocity.z, wish.z, k);

                // Hold jump in the air to fly with the jetpack.
                if (((locked && Controls.Held(Act.Jump)) || DevJet) && fuel > 0f)
                {
                    velocity.y += jetpackAccel * dt;
                    fuel = Mathf.Max(0f, fuel - dt);
                    localJetting = true;
                }
            }

            velocity.y = Mathf.Clamp(velocity.y + gravity * dt, -20f, 6f);
            float fallSpeed = velocity.y;
            controller.Move((velocity + Elbows()) * dt);

            if (!grounded && controller.isGrounded && fallSpeed < -3f)
                Land(-fallSpeed);

            if (transform.position.y < -30f) // drifted off into space
            {
                GoToSpawn();
            }

            // What are we pointing at? (drives the HUD readout and the spray)
            Transform cam = playerCamera.transform;
            aimHasHit = Physics.Raycast(cam.position, cam.forward, out aimHit, SprayRange, SprayMask, QueryTriggerInteraction.Ignore);
            AimSurface = aimHasHit ? aimHit.collider.GetComponentInParent<DirtMaskSurface>() : null;
            FarSurface = !aimHasHit && localSpraying && Physics.Raycast(cam.position, cam.forward, out var far, 40f, SprayMask, QueryTriggerInteraction.Ignore)
                ? far.collider.GetComponentInParent<DirtMaskSurface>() : null;
            if (FarSurface != null && FarSurface.IsComplete) FarSurface = null;

            // Something to use?
            Target = Interactable.Find(cam);
            var crew = CrewState.Instance;
            if (Target != null && crew != null && locked && Controls.Down(Act.Use)) Use(Target, crew);
            showDirt = Mathf.MoveTowards(showDirt, locked && Controls.Held(Act.Dirt) ? 1f : 0f, dt * 5f);
            Shader.SetGlobalFloat(ShowDirtId, showDirt * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)));

            bool trigger = (locked && Controls.Held(Act.Spray)) || DevAutoSpray;
            localSpraying = trigger && CrewState.CanSpray;
            if (trigger && !localSpraying && Time.time > nextNag)
            {
                nextNag = Time.time + 4f;
                GameUI.Hint(CrewState.HasGun ? "The gun is dry. The water pumps need the station's power." : "You have no water gun yet. It is locked in the janitor's closet.");
                if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.5f, 0.6f);
            }
            foamWait = Mathf.Max(0f, foamWait - dt);
            if (locked && Controls.Down(Act.Foam) && CrewState.HasCannon) FireFoam();
            if (localSpraying)
            {
                sprayTimer -= dt;
                // A slow PC washes just as fast as a quick one: it does more at once instead.
                for (int i = 0; i < 4 && sprayTimer <= 0f; i++)
                {
                    sprayTimer += sprayInterval;
                    SprayTick();
                }
                sprayTimer = Mathf.Max(sprayTimer, 0f);
            }
            else
            {
                sprayTimer = 0f;
            }

            PushState();
        }

        /// <summary>
        /// Crewmates aren't solid, or somebody would get stuck behind somebody else in a doorway. They nudge
        /// you aside instead, so you don't end up standing inside one another.
        /// </summary>
        Vector3 Elbows()
        {
            const float Reach = 1.1f, Push = 3.5f;
            var push = Vector3.zero;
            foreach (var p in all)
            {
                if (p == this) continue;
                var d = transform.position - p.transform.position;
                if (Mathf.Abs(d.y) > 1.7f) continue;
                d.y = 0f;
                float far = d.magnitude;
                if (far >= Reach) continue;
                // Exactly on the same spot: each picks a different way out
                var away = far > 0.02f ? d / far : Quaternion.Euler(0f, Slot * 60f, 0f) * Vector3.forward;
                push += away * (Push * (1f - far / Reach));
            }
            return Vector3.ClampMagnitude(push, Push);
        }

        /// <summary>Hides a crewmate your eyes are inside of, rather than show you the back of their face.</summary>
        void HideIfInside()
        {
            if (Local == null) return;
            var d = Local.playerCamera.transform.position - transform.position;
            bool inside = d.y > -0.2f && d.y < 2.1f && new Vector2(d.x, d.z).sqrMagnitude < 0.42f * 0.42f;
            if (inside == hiddenNow) return;
            hiddenNow = inside;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) r.forceRenderingOff = inside;
        }
        bool hiddenNow;
        static readonly System.Collections.Generic.List<JanitorPlayer> all = new System.Collections.Generic.List<JanitorPlayer>();

        void SprayTick()
        {
            if (!aimHasHit) return;

            // Close up: small, strong spot. Far away: wide, weak spray.
            // Upgrades make it stronger and wider; tougher grime (later stations) resists.
            float t = aimHit.distance / SprayRange;
            float radius = sprayRadius * CrewState.RadiusMult * Mathf.Lerp(0.7f, 1.6f, t);
            float strength = sprayStrength * CrewState.StrengthMult / (CleaningJob.Def?.toughness ?? 1f) * Mathf.Lerp(1f, 0.35f, t);

            ApplyStroke(aimHit.point, aimHit.normal, radius, strength);
            SprayStrokeRpc(aimHit.point, aimHit.normal, radius, strength);
        }

        /// <summary>One big ball of foam: slow to reload, washes a patch as wide as a door.</summary>
        void FireFoam()
        {
            if (!CrewState.CanSpray || !CrewState.HasCannon || foamWait > 0f) return;
            var cam = playerCamera.transform;
            if (!Physics.Raycast(cam.position, cam.forward, out var hit, foamRange, SprayMask, QueryTriggerInteraction.Ignore)) return;
            foamWait = foamCooldown;
            Controls.Thump(0.7f, 0.35f, 0.16f);
            recoil = 6f;
            float strength = Mathf.Min(1f, 0.95f * CrewState.StrengthMult / (CleaningJob.Def?.toughness ?? 1f));
            Foam(hit.point, hit.normal, foamRadius, strength);
            FoamRpc(hit.point, hit.normal, foamRadius, strength);
        }

        [Rpc(SendTo.NotMe)]
        void FoamRpc(Vector3 point, Vector3 normal, float radius, float strength) => Foam(point, normal, radius, strength);

        void Foam(Vector3 point, Vector3 normal, float radius, float strength)
        {
            var from = sprayerModel.TransformPoint(new Vector3(0f, -0.05f, 0.4f));
            if (JuiceDirector.Instance == null) { ApplyStroke(point, normal, radius, strength); return; }
            JuiceDirector.Instance.FoamBall(from, point, normal, radius, () => { if (this != null) ApplyStroke(point, normal, radius, strength); });
        }

        /// <summary>Paints a stroke and plays its feedback. Same code for local and remote strokes.</summary>
        void ApplyStroke(Vector3 point, Vector3 normal, float radius, float strength)
        {
            long removed = CleaningJob.Splat(point, radius, strength, out var grime);
            lastStrokeTime = Time.time;
            scrubLevel = Mathf.Max(scrubLevel, Mathf.Clamp01(removed / 12000f));
            if (JuiceDirector.Instance != null)
                JuiceDirector.Instance.Splash(point, normal, radius, removed, grime);
        }

        void Land(float impactSpeed)
        {
            landDip = Mathf.Clamp(impactSpeed * 0.02f, 0.03f, 0.14f);
            Controls.Thump(landDip * 4f, 0f, 0.1f);
            if (JuiceDirector.Instance != null)
                JuiceDirector.Instance.PlayAt(ProceduralAudio.Thud, transform.position,
                    Mathf.Clamp01(impactSpeed / 8f) * volume, Random.Range(0.9f, 1.1f), 0f);
        }

        void PushState()
        {
            netPosition.Value = transform.position;
            netYaw.Value = yaw;
            netPitch.Value = pitch;
            netSpraying.Value = localSpraying;
            netJetting.Value = localJetting;
        }

        Vector3 SpawnPosition()
        {
            var spawn = StationRoot.Current != null ? StationRoot.Current.spawn : null;
            return spawn == null ? Vector3.up * 0.1f : spawn.TransformPoint(Slot < 4 ? new Vector3(-2.25f + Slot * 1.5f, 0.1f, 0f) : new Vector3(-1.5f + (Slot - 4) * 1.5f, 0.1f, -1.4f));
        }

        void GoToSpawn()
        {
            MoveTo(SpawnPosition());
            yaw = StationRoot.Current != null ? StationRoot.Current.spawn.eulerAngles.y : 0f;
            pitch = 0f;
        }

        void MoveTo(Vector3 p)
        {
            controller.enabled = false;
            transform.position = p;
            controller.enabled = true;
            velocity = Vector3.zero;
        }

        /// <summary>E on something. Screens open here; everything else is up to the host.</summary>
        void Use(Interactable it, CrewState crew)
        {
            it.Prompt(crew, out bool usable);
            if (!usable)
            {
                if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.5f, 0.6f);
                return;
            }
            if (it.kind == Interactable.Kind.Terminal) GameUI.OpenShop();
            else if (it.kind == Interactable.Kind.Ship) GameUI.OpenShip();
            else crew.RequestUse(it.kind, it.index);
        }

        // ---------- Remote copies ----------

        void RemoteUpdate()
        {
            float k = 1f - Mathf.Exp(-15f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, netPosition.Value, k);
            yaw = Mathf.LerpAngle(yaw, netYaw.Value, k);
            pitch = Mathf.LerpAngle(pitch, netPitch.Value, k);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // ---------- Sound, particles, camera feel (everyone) ----------

        void UpdateEffects()
        {
            float dt = Time.deltaTime;
            bool spraying = IsOwner ? localSpraying : netSpraying.Value;
            bool jetting = IsOwner ? localJetting : netJetting.Value;
            bool hitting = Time.time - lastStrokeTime < 0.15f;

            foreach (var fx in sprayFx)
            {
                var emission = fx.emission;
                emission.enabled = spraying;
            }
            if (jetFx != null)
            {
                var emission = jetFx.emission;
                emission.enabled = jetting;
            }

            scrubLevel = Mathf.MoveTowards(scrubLevel, 0f, dt * 2.5f);
            torch.enabled = CrewState.Instance != null && !CrewState.Instance.PowerOn;

            sprayAudio.volume = Mathf.MoveTowards(sprayAudio.volume, spraying ? 0.32f * volume : 0f, dt * 4f);
            sprayAudio.pitch = Mathf.Lerp(sprayAudio.pitch, hitting ? 0.92f : 1.08f, dt * 8f);
            scrubAudio.volume = scrubLevel * 0.5f * volume;
            scrubAudio.pitch = 0.9f + 0.3f * scrubLevel;
            jetAudio.volume = Mathf.MoveTowards(jetAudio.volume, jetting ? 0.45f * volume : 0f, dt * 3f);
            jetAudio.pitch = 0.95f + 0.08f * Mathf.PerlinNoise(Time.time * 2f, 0.3f);

            // Sprayer kicks a little while firing (everyone sees it).
            rig.Carry(Kits.Has(Kit, Gear.Sudslinger), Kits.Has(Kit, Gear.SudsCannon));
            recoil = Mathf.MoveTowards(recoil, spraying ? 1f : 0f, dt * (recoil > 1f ? 16f : 10f));
            if (sprayerModel != null)
            {
                float buzz = recoil * (0.006f + 0.006f * Mathf.Sin(Time.time * 70f));
                sprayerModel.localPosition = gunBase + new Vector3(0f, 0f, -buzz);
            }

            rig.pitch = pitch;
            rig.spraying = spraying;
            rig.talking = Talking ? VoiceLevel : 0f;

            if (!IsOwner) return;

            // Camera: gentle shake while spraying (more when scrubbing), dip on landing, FOV kick on jetpack.
            landDip = Mathf.MoveTowards(landDip, 0f, dt * 0.5f);
            float shake = (spraying ? 0.004f : 0f) + scrubLevel * 0.006f;
            float time = Time.time * 30f;
            var jitter = new Vector3(Mathf.PerlinNoise(time, 1.7f) - 0.5f, Mathf.PerlinNoise(2.3f, time) - 0.5f, 0f) * shake;
            cameraPivot.localPosition = pivotBase + Vector3.down * landDip + jitter;
            // The controller feels the hose, the grime coming loose and the jetpack.
            if (GameUI.GameplayInput)
            {
                if (spraying) Controls.Hum(0f, 0.08f + scrubLevel * 0.22f);
                if (jetting) Controls.Hum(0.22f, 0.05f);
            }
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, baseFov + (jetting ? jetFovBoost : 0f), dt * 4f);
        }

        AudioSource MakeLoop(Transform at, AudioClip clip)
        {
            var a = at.gameObject.AddComponent<AudioSource>();
            a.clip = clip;
            a.loop = true;
            a.playOnAwake = false;
            a.volume = 0f;
            a.spatialBlend = 1f;
            a.dopplerLevel = 0f;
            a.minDistance = 1.5f;
            a.maxDistance = 35f;
            a.time = Random.Range(0f, clip.length * 0.9f); // so two players don't phase together
            a.Play();
            return a;
        }

        // ---------- Networked cleaning ----------

        [Rpc(SendTo.NotMe)]
        void SprayStrokeRpc(Vector3 point, Vector3 normal, float radius, float strength) => ApplyStroke(point, normal, radius, strength);

        Coroutine sending;

        void ResendMasks()
        {
            if (sending != null) StopCoroutine(sending);
            sending = StartCoroutine(SendMaskSnapshot());
        }

        IEnumerator SendMaskSnapshot()
        {
            yield return new WaitForSecondsRealtime(0.4f); // the other side has to load the station first
            var done = new System.Collections.Generic.List<int>();
            var started = new System.Collections.Generic.List<DirtMaskSurface>();
            foreach (var s in CleaningJob.Surfaces)
            {
                if (s.IsComplete) done.Add(s.surfaceId);
                else if (s.HasBeenCleaned) started.Add(s);
            }
            for (int i = 0; i < done.Count; i += 200)
                SpotlessRpc(done.GetRange(i, Mathf.Min(200, done.Count - i)).ToArray());

            foreach (var surface in started)
            {
                int length = surface.RowLength, count = surface.RowCount;
                byte[] all = surface.Pixels;
                int rowsPerMessage = Mathf.Max(1, SnapshotBytesPerMessage / length);
                for (int row = 0; row < count; row += rowsPerMessage)
                {
                    int rows = Mathf.Min(rowsPerMessage, count - row);
                    var chunk = new byte[rows * length];
                    System.Buffer.BlockCopy(all, row * length, chunk, 0, chunk.Length);
                    MaskRowsRpc(surface.surfaceId, row, chunk);
                    if (row / rowsPerMessage % 8 == 7) yield return null; // spread it over a few frames
                }
                yield return null;
            }
            sending = null;
        }

        [Rpc(SendTo.Owner)]
        void SpotlessRpc(int[] ids)
        {
            foreach (int id in ids)
                if (CleaningJob.TryGet(id, out var surface)) surface.SetSpotless();
        }

        [Rpc(SendTo.Owner)]
        void MaskRowsRpc(int surfaceId, int rowStart, byte[] data)
        {
            if (CleaningJob.TryGet(surfaceId, out var surface))
                surface.ApplyRows(rowStart, data);
        }
    }
}
