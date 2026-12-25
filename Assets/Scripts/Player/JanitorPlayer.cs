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
        [Tooltip("The Twin Nozzle, on the tip of whichever gun is out.")]
        public GameObject nozzle;
        [Tooltip("Lit while the station has no power.")]
        public Light torch;
        public JanitorRig rig;
        public Transform jetpackNozzle;
        public ParticleSystem jetFx;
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

        [Header("Guns (their numbers are in Armory.cs)")]
        public float sprayInterval = 0.04f;

        [Header("Feel")]
        public float baseFov = 75f;
        public float jetFovBoost = 6f;
        [Range(0f, 1f)] public float volume = 0.8f;

        public static JanitorPlayer Local { get; private set; }
        public float Fuel01 => FuelMax > 0 ? fuel / FuelMax : 0f;
        /// <summary>How far a gun that fires shots has got with loading the next one.</summary>
        public float Loaded01(int gun) => gun < 0 || waitFor[gun] <= 0f ? 1f : Mathf.Clamp01(1f - wait[gun] / waitFor[gun]);
        /// <summary>The name they typed, or else their janitor's own.</summary>
        public string PlayerName => netName.Value.Length > 0 ? netName.Value.ToString() : Cast.Names[Look];
        public Color Tint => Palette[Slot % Palette.Length];
        public Vector3 HeadTop => rig.head.position + Vector3.up * 0.36f;

        /// <summary>Their own guns and upgrades. The host decides.</summary>
        public Locker Kit => netKit.Value;
        public void ServerSetKit(Locker kit) => netKit.Value = kit;

        /// <summary>Pieces in their bin bag. The host counts them.</summary>
        public int Trash => netTrash.Value;
        public void ServerSetTrash(int pieces) => netTrash.Value = pieces;

        /// <summary>Which gun is in their hands, or -1.</summary>
        public int Held => IsOwner ? held : netHeld.Value;

        int Slot => netSeat.Value & 7;
        public int Look => Mathf.Min((netSeat.Value >> 3) & 31, Cast.Names.Length - 1);
        public int Costume => Mathf.Min((netSeat.Value >> 8) & 31, Wardrobe.Costumes.Length - 1);
        public void ServerSeat()
        {
            var (slot, look, costume) = CrewDoor.Seat(OwnerClientId);
            netSeat.Value = slot | look << 3 | costume << 8;
        }

        // Base values above, plus your upgrades and what the crew has found.
        public float FuelMax => fuelMax + CrewState.ExtraFuel;
        public float SprayRange => RangeOf(altFire);
        float RangeOf(bool alt) => (held < 0 ? Armory.Guns[Armory.Squirt].range : Armory.Of(Kit, held, alt).range) + CrewState.ExtraRange;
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
        [System.NonSerialized] public bool DevAutoSpray, DevAutoAlt, DevJet;
        [System.NonSerialized] public Vector3 DevWalk; // like pushing the stick this far, in this direction
        public Vector3 DevVelocity => velocity;
        public void DevFoam() => Shoot(Kit.Owns(Armory.Cannon) ? Armory.Cannon : held, !Kit.Owns(Armory.Cannon));
        public void DevHold(int gun) => Swap(gun);
#if UNITY_EDITOR
        /// <summary>For filming: this gun is already up and loaded, and nobody is dancing.</summary>
        public void DevReady(int gun)
        {
            if (emoting >= 0) StartEmote(-1);
            seenKit = Kit;
            held = Kit.Owns(gun) ? gun : -1;
            altFire = false;
            dip = 1f;
            recoil = 0f;
            System.Array.Clear(wait, 0, wait.Length);
            ShapeFx(held, false);
            foreach (var fx in sprayFx) fx.Clear();
            fuel = FuelMax;
        }
        public void DevShoot(bool alt) => Shoot(held, alt);
        public void DevGunAt(Vector3 shift) => gunShift = shift;
        Vector3 gunShift;
#else
        static readonly Vector3 gunShift = Vector3.zero;
#endif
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
        readonly NetworkVariable<byte> netSpraying = new NetworkVariable<byte>( // 1: the gun, 2: its alternative fire
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<bool> netJetting = new NetworkVariable<bool>(
            false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<FixedString32Bytes> netName = new NetworkVariable<FixedString32Bytes>(
            default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        readonly NetworkVariable<int> netHeld = new NetworkVariable<int>(
            -1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // From the host: slot (place and colour) in 3 bits, then the face in 5 and the costume in 5. And what they own.
        readonly NetworkVariable<int> netSeat = new NetworkVariable<int>();
        readonly NetworkVariable<Locker> netKit = new NetworkVariable<Locker>();
        readonly NetworkVariable<int> netTrash = new NetworkVariable<int>();

        CharacterController controller;
        Vector3 velocity;
        float yaw, pitch, fuel, sprayTimer, showDirt;
        static readonly int ShowDirtId = Shader.PropertyToID("_ShowDirt");
        bool localSpraying, localJetting, altFire;
        float nextNag;
        int held = -1;
        Locker seenKit;
        readonly float[] wait = new float[Armory.Guns.Length], waitFor = new float[Armory.Guns.Length]; // seconds until each can fire again

        // Feel state
        AudioSource sprayAudio, scrubAudio, jetAudio;
        float scrubLevel, lastStrokeTime = -10f, landDip, recoil;
        Vector3 pivotBase, gunBase, cameraBase;
        Quaternion gunTurn;
        float dip = 1f; // 1 = the gun is up; lower while changing guns
        RaycastHit aimHit;
        bool aimHasHit;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            fuel = fuelMax;
            pivotBase = cameraPivot.localPosition;
            cameraBase = playerCamera.transform.localPosition;
            if (sprayerModel != null) (gunBase, gunTurn) = (sprayerModel.localPosition, sprayerModel.localRotation);
            fxBase = RememberFx(sprayFx);

            Transform sprayAt = sprayFx.Length > 0 ? sprayFx[0].transform : transform;
            sprayAudio = MakeLoop(sprayAt, ProceduralAudio.SprayLoop);
            scrubAudio = MakeLoop(sprayAt, ProceduralAudio.ScrubLoop);
            jetAudio = MakeLoop(jetpackNozzle != null ? jetpackNozzle : transform, ProceduralAudio.JetLoop);
        }

        public override void OnNetworkSpawn()
        {
            all.Add(this);
            if (IsServer) ServerSeat();
            Dress();
            netSeat.OnValueChanged += OnSeatChanged;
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
            netSeat.OnValueChanged -= OnSeatChanged;
            CleaningJob.StationApplied -= GoToSpawn;
            CleaningJob.StationApplied -= ResendMasks;
            if (IsOwner)
            {
                Shader.SetGlobalFloat(ShowDirtId, 0f);
                if (Local == this) Local = null;
                MenuCamera.Show(true);
            }
        }

        void OnSeatChanged(int was, int now) => Dress();

        /// <summary>Face, clothes and suit colour.</summary>
        void Dress()
        {
            rig.SetLook(Look);
            rig.Dress(Costume, Tint);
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
            OwnerEmote(locked);
            locked &= emoting < 0;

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
            if (Floating)
            {
                // No up, no down: you go where you look, slowly, and keep going for a while.
                if (!wasFloating) velocity.y = Mathf.Max(velocity.y, 1.1f);
                var way = cameraPivot.TransformDirection(new Vector3(input.x, 0f, input.y));
                if (DevWalk != Vector3.zero) way = DevWalk;
                bool up = (locked && Controls.Held(Act.Jump)) || DevJet;
                if (up) way += Vector3.up;
                way = Vector3.ClampMagnitude(way, 1f) * (WalkSpeed * 0.8f);
                velocity = Vector3.Lerp(velocity, way, 1f - Mathf.Exp(-(way == Vector3.zero ? 0.45f : 1.9f) * dt));
                if (way == Vector3.zero) velocity.y += 0.12f * Mathf.Sin(Time.time * 1.3f) * dt;
                fuel = Mathf.Min(FuelMax, fuel + fuelRegen * CrewState.RefillMult * dt);
                localJetting = up;
            }
            else if (grounded)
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

            wasFloating = Floating;
            // It comes back bit by bit, and until it's all there nobody falls faster than a feather duster.
            float weight = 1f - CrewState.Weightless;
            if (!Floating) velocity.y = Mathf.Clamp(velocity.y + gravity * weight * dt, weight < 1f ? -1.7f : -20f, 6f);
            float fallSpeed = velocity.y;
            var bumped = controller.Move((velocity + Elbows()) * dt);
            if ((bumped & CollisionFlags.Above) != 0 && velocity.y > 0f) velocity.y = 0f; // heads don't stick to ceilings

            if (!grounded && controller.isGrounded && fallSpeed < -3f)
                Land(-fallSpeed);

            if (transform.position.y < -30f) // drifted off into space
            {
                GoToSpawn();
            }

            if (!controller.isGrounded || !Floating) { }
            else if (velocity.y < 0f) velocity.y = 0.3f; // off the floor again

            // What are we pointing at? (drives the HUD readout and the spray)
            Transform cam = playerCamera.transform;
            OwnerSwap(locked);
            aimHasHit = Physics.Raycast(cam.position, cam.forward, out aimHit, SprayRange, SprayMask, QueryTriggerInteraction.Ignore);
            AimSurface = aimHasHit ? aimHit.collider.GetComponentInParent<DirtMaskSurface>() : null;
            FarSurface = !aimHasHit && localSpraying && Physics.Raycast(cam.position, cam.forward, out var far, 40f, SprayMask, QueryTriggerInteraction.Ignore)
                ? far.collider.GetComponentInParent<DirtMaskSurface>() : null;
            if (FarSurface != null && FarSurface.IsComplete) FarSurface = null;

            // Something to use?
            Target = emoting >= 0 ? null : Interactable.Find(cam);
            if (emoting >= 0) AimSurface = null;
            var crew = CrewState.Instance;
            if (Target != null && crew != null && locked && Controls.Down(Act.Use)) Use(Target, crew);
            showDirt = Mathf.MoveTowards(showDirt, locked && Controls.Held(Act.Dirt) ? 1f : 0f, dt * 5f);
            Shader.SetGlobalFloat(ShowDirtId, showDirt * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f)));

            OwnerFire(locked, dt);

            PushState();
        }

        /// <summary>The gravity is off, near enough.</summary>
        static bool Floating => CrewState.Weightless > 0.5f;
        bool wasFloating;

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
            if (Local == null || offstage) return;
            var d = Local.playerCamera.transform.position - transform.position;
            bool inside = d.y > -0.2f && d.y < 2.1f && new Vector2(d.x, d.z).sqrMagnitude < 0.42f * 0.42f;
            if (inside == hiddenNow) return;
            hiddenNow = inside;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) r.forceRenderingOff = inside;
        }
        bool hiddenNow;
        static bool offstage;

        /// <summary>Nobody is in shot while a story is being told in the station.</summary>
        public static void Offstage(bool on)
        {
            offstage = on;
            foreach (var p in all)
            {
                p.hiddenNow = false;
                foreach (var r in p.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on;
            }
        }
        static readonly System.Collections.Generic.List<JanitorPlayer> all = new System.Collections.Generic.List<JanitorPlayer>();

        // ---------- Guns ----------

        /// <summary>Puts a gun in your hands. The one you had goes on your back, still loading.</summary>
        void Swap(int gun)
        {
            if (gun == held || !Kit.Owns(gun)) return;
            held = gun;
            altFire = false;
            dip = 0f;
            if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Clunk, 0.35f, 1.7f);
        }

        void OwnerSwap(bool locked)
        {
            var kit = Kit;
            if (!kit.Equals(seenKit))
            {
                // A new gun goes straight into your hands. When you arrive with several, that's the best one.
                for (int g = 0; g < Armory.Guns.Length; g++) if (kit.Owns(g) && !seenKit.Owns(g) && (seenKit.Known || g != Armory.Cannon || held < 0)) Swap(g);
                seenKit = kit;
            }
            if (!kit.Owns(held)) held = -1;
            if (!locked || held < 0) return;
            int key = Controls.NumberKey(), step = Controls.Down(Act.Next) ? 1 : Controls.Down(Act.Previous) ? -1 : 0;
            if (key >= 0 && key < Armory.Guns.Length) Swap(key);
            else if (step != 0)
                for (int i = 1; i < Armory.Guns.Length; i++)
                {
                    int g = (held + step * i + Armory.Guns.Length * 2) % Armory.Guns.Length;
                    if (kit.Owns(g)) { Swap(g); break; }
                }
        }

        void OwnerFire(bool locked, float dt)
        {
            for (int i = 0; i < wait.Length; i++) wait[i] = Mathf.Max(0f, wait[i] - dt);
            bool main = (locked && Controls.Held(Act.Spray)) || DevAutoSpray, alt = (locked && Controls.Held(Act.Foam)) || DevAutoAlt;
            bool pressed = locked && (Controls.Down(Act.Spray) || Controls.Down(Act.Foam));
            localSpraying = false;
            if ((main || alt) && !CrewState.CanSpray)
                Nag(CrewState.HasGun && CrewState.Instance.Blackout ? $"The pumps have stopped. Reset the breakers in the {CleaningJob.Def.powerRoom}." : CrewState.HasGun ? "The gun is dry. The water pumps need the station's power." : "You have no water gun yet. It is locked in the janitor's closet.");
            else if ((main || alt) && held >= 0)
            {
                var gun = Armory.Guns[held];
                if (alt && !Kit.HasAlt(held))
                {
                    if (!main) Nag($"The {gun.altName} for this gun is sold at the upgrade terminal.");
                    alt = false;
                }
                altFire = alt;
                if (main || alt)
                {
                    var mode = alt ? gun.alt : gun.mode;
                    if (mode == FireMode.Stream || mode == FireMode.Sweep || mode == FireMode.Pinpoint) localSpraying = true;
                    else if (wait[held] <= 0f) Shoot(held, alt);
                    else if (pressed && JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.25f, 0.8f);
                }
            }
            else altFire = false;

            if (!localSpraying) { sprayTimer = 0f; return; }
            var specs = Boosted(Armory.Of(Kit, held, altFire));
            if (Floating) velocity -= playerCamera.transform.forward * (0.9f * dt); // every action has a wet reaction
            sprayTimer -= dt;
            // A slow PC washes just as fast as a quick one: it does more at once instead.
            for (int i = 0; i < 4 && sprayTimer <= 0f; i++)
            {
                sprayTimer += specs.mode == FireMode.Sweep ? sprayInterval * 2f : sprayInterval;
                if (specs.mode == FireMode.Sweep) SweepTick(specs);
                else SprayTick(specs);
            }
            sprayTimer = Mathf.Max(sprayTimer, 0f);
        }

        void Nag(string hint)
        {
            if (Time.time <= nextNag) return;
            nextNag = Time.time + 4f;
            GameUI.Hint(hint);
            if (JuiceDirector.Instance != null) JuiceDirector.Instance.Play2D(ProceduralAudio.Blip, 0.5f, 0.6f);
        }

        /// <summary>With what the crew has found, and twice as strong while the pumps have gone wild.</summary>
        static Armory.Specs Boosted(Armory.Specs s)
        {
            s.radius *= CrewState.WidthMult;
            s.strength *= CrewState.PowerMult;
            if (CrewState.Surging) s.reload *= 0.5f;
            return s;
        }

        static float Toughness => CleaningJob.Def?.toughness ?? 1f;

        void SprayTick(in Armory.Specs s)
        {
            if (!aimHasHit) return;

            // Close up: small, strong spot. Far away: wide, weak spray. A pinpoint jet stays thin and strong all the way.
            // Tougher grime (later stations) resists.
            float t = aimHit.distance / SprayRange;
            bool thin = s.mode == FireMode.Pinpoint;
            float radius = s.radius * (thin ? 1f : Mathf.Lerp(0.7f, 1.6f, t));
            float strength = Mathf.Min(1f, s.strength / Toughness * (thin ? 1f : Mathf.Lerp(1f, 0.35f, t)));

            ApplyStroke(aimHit.point, aimHit.normal, radius, strength);
            SprayStrokeRpc(aimHit.point, aimHit.normal, radius, strength);
        }

        const int SweepPoints = 5;
        readonly System.Collections.Generic.List<Vector3> sweep = new System.Collections.Generic.List<Vector3>();

        /// <summary>A row of brushes side by side, never quite in the same places, so it leaves no stripes.</summary>
        void SweepTick(in Armory.Specs s)
        {
            var cam = playerCamera.transform;
            float half = 25f * s.radius / Armory.Guns[held].altRadius, gap = half * 2f / SweepPoints, shift = Random.value;
            sweep.Clear();
            for (int i = 0; i < SweepPoints; i++)
            {
                var way = Quaternion.AngleAxis(-half + gap * (i + shift), cam.up) * cam.forward;
                if (!Physics.Raycast(cam.position, way, out var hit, SprayRange, SprayMask, QueryTriggerInteraction.Ignore)) continue;
                sweep.Add(hit.point);
                sweep.Add(hit.normal);
            }
            if (sweep.Count == 0) return;
            float strength = Mathf.Min(1f, s.strength / Toughness);
            var row = sweep.ToArray();
            Sweep(row, s.radius, strength);
            SweepRpc(row, s.radius, strength);
        }

        void Sweep(Vector3[] row, float radius, float strength)
        {
            for (int i = 0; i + 1 < row.Length; i += 2) ApplyStroke(row[i], row[i + 1], radius, strength);
        }

        [Rpc(SendTo.NotMe)]
        void SweepRpc(Vector3[] row, float radius, float strength) => Sweep(row, radius, strength);

        /// <summary>Balloons and bubbles: one big wash where they land, then a wait for the next.</summary>
        void Shoot(int gun, bool alt)
        {
            if (!CrewState.CanSpray || !Kit.Owns(gun) || (alt && !Kit.HasAlt(gun)) || wait[gun] > 0f) return;
            var s = Boosted(Armory.Of(Kit, gun, alt));
            if (s.mode != FireMode.Balloon && s.mode != FireMode.Bubble && s.mode != FireMode.Barrage) return;
            var cam = playerCamera.transform;
            float strength = Mathf.Min(1f, s.strength / Toughness);
            int fired = 0;
            for (int i = 0; i < s.count && (i == 0 || s.mode == FireMode.Barrage); i++)
            {
                // The first goes straight ahead and the rest fan out to either side.
                float side = s.mode == FireMode.Barrage ? (i + 1) / 2 * (i % 2 == 0 ? 11f : -11f) : 0f;
                var way = Quaternion.AngleAxis(side, cam.up) * cam.forward;
                if (!Physics.Raycast(cam.position, way, out var hit, s.range + CrewState.ExtraRange, SprayMask, QueryTriggerInteraction.Ignore)) continue;
                Shot(hit.point, hit.normal, s.radius, strength, s.mode == FireMode.Balloon);
                ShotRpc(hit.point, hit.normal, s.radius, strength, s.mode == FireMode.Balloon);
                fired++;
            }
            if (fired == 0) return;
            wait[gun] = waitFor[gun] = s.reload;
            Controls.Thump(0.7f, 0.35f, 0.16f);
            recoil = s.mode == FireMode.Barrage ? 9f : 6f;
            if (Floating) velocity -= cam.forward * 1.4f;
        }

        [Rpc(SendTo.NotMe)]
        void ShotRpc(Vector3 point, Vector3 normal, float radius, float strength, bool balloon) => Shot(point, normal, radius, strength, balloon);

        void Shot(Vector3 point, Vector3 normal, float radius, float strength, bool balloon)
        {
            var from = Muzzle.position;
            if (JuiceDirector.Instance == null) { ApplyStroke(point, normal, radius, strength); return; }
            JuiceDirector.Instance.FoamBall(from, point, normal, radius, balloon ? Tint : (Color?)null, () => { if (this != null) ApplyStroke(point, normal, radius, strength); });
        }

        // ---------- The look of the water ----------

        Transform Muzzle => sprayFx[0].transform.parent;
        public struct FxBase { public float angle, rate, speed0, speed1, size0, size1, stretch; }
        FxBase[] fxBase;
        int shownFx = -1;
        bool shownWild;

        public static FxBase[] RememberFx(ParticleSystem[] sprayFx)
        {
            var fxBase = new FxBase[sprayFx.Length];
            for (int i = 0; i < fxBase.Length; i++)
            {
                var main = sprayFx[i].main;
                fxBase[i] = new FxBase { angle = sprayFx[i].shape.angle, rate = sprayFx[i].emission.rateOverTime.constant, speed0 = main.startSpeed.constantMin, speed1 = main.startSpeed.constantMax, size0 = main.startSize.constantMin, size1 = main.startSize.constantMax, stretch = sprayFx[i].GetComponent<ParticleSystemRenderer>().velocityScale };
            }
            return fxBase;
        }

        /// <summary>A small gun squirts and a big one roars. Same water, different amounts.</summary>
        void ShapeFx(int gun, bool alt)
        {
            int want = gun < 0 ? 0 : gun * 2 + (alt ? 1 : 0);
            bool wild = CrewState.Surging;
            if (shownFx != want || shownWild != wild) ShapeFx(sprayFx, fxBase, shownFx = want, shownWild = wild);
            // The sweeper's nozzle whips from side to side, too fast to see.
            bool fan = gun >= 0 && alt && Armory.Guns[gun].alt == FireMode.Sweep;
            Muzzle.localRotation = fan ? Quaternion.Euler(0f, 25f * Mathf.Sin(Time.time * 47f), 0f) : Quaternion.identity;
        }

        /// <summary>The same for any set of nozzles. want: a gun times two, plus one for its alternative fire. wild: the pumps are.</summary>
        public static void ShapeFx(ParticleSystem[] sprayFx, FxBase[] fxBase, int want, bool wild = false)
        {
            int gun = want / 2;
            bool alt = want % 2 == 1;
            var def = Armory.Guns[gun];
            sprayFx[0].transform.parent.localPosition = def.muzzle;
            bool thin = alt && def.alt == FireMode.Pinpoint, wide = alt && def.alt == FireMode.Sweep;
            float size = gun == Armory.Squirt ? 0.62f : gun == Armory.Geyser ? 1.55f : 1f;
            float angle = gun == Armory.Squirt ? 0.7f : gun == Armory.Geyser ? 1.35f : 1f, rate = gun == Armory.Squirt ? 0.7f : gun == Armory.Geyser ? 1.4f : 1f, speed = gun == Armory.Squirt ? 0.72f : 1.05f;
            if (thin) (size, angle, speed) = (0.8f, 0.12f, 1.9f);
            if (wild) (size, angle, rate) = (size * 1.6f, angle * 1.35f, rate * 2f);
            for (int i = 0; i < sprayFx.Length; i++)
            {
                var f = fxBase[i];
                var main = sprayFx[i].main;
                main.startSpeed = new ParticleSystem.MinMaxCurve(f.speed0 * speed, f.speed1 * speed);
                main.startSize = new ParticleSystem.MinMaxCurve(f.size0 * size, f.size1 * size);
                var shape = sprayFx[i].shape;
                shape.angle = f.angle * angle;
                var emission = sprayFx[i].emission;
                emission.rateOverTime = f.rate * rate * (wide ? 1.6f : 1f);
                // Long drops look like a jet, but sideways ones would stick out behind the gun.
                sprayFx[i].GetComponent<ParticleSystemRenderer>().velocityScale = f.stretch * (wide ? 0.22f : 1f);
            }
        }

        // ---------- Emotes ----------

        int emoting = -1;
        float emoteUntil;
        public bool Emoting => emoting >= 0;

        /// <summary>Shows off for everybody. You see yourself from the front while it lasts.</summary>
        public void Emote(int which)
        {
            if (!IsOwner || which < 0 || which >= Wardrobe.Emotes.Length) return;
            EmoteRpc(which);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Owner)]
        void EmoteRpc(int which)
        {
            if (which < 0 || which >= Wardrobe.Emotes.Length) return;
            StartEmote(which);
            if (JuiceDirector.Instance != null) JuiceDirector.Instance.EmoteSound(which, transform.position, IsOwner ? 0.3f : 1f);
        }

        void StartEmote(int which)
        {
            emoting = which;
            emoteUntil = which < 0 ? 0f : Time.time + Wardrobe.Emotes[which].seconds;
            rig.Emote(which);
            if (!IsOwner) return;
            bool show = which >= 0;
            if (show) FrameEmote();
            foreach (var r in hideForOwner)
                if (r != null) r.shadowCastingMode = show ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            rig.SetFirstPerson(!show);
            if (show) return;
            playerCamera.transform.localPosition = cameraBase;
            playerCamera.transform.localRotation = Quaternion.identity;
            sprayerModel.localRotation = gunTurn;
            dip = 0f;
        }

        [Rpc(SendTo.NotMe, InvokePermission = RpcInvokePermission.Owner)]
        void EmoteOverRpc() => StartEmote(-1);

        void OwnerEmote(bool locked)
        {
            if (emoting < 0) return;
            // Walking off, jumping or reaching for the gun ends it early.
            bool enough = locked && (Controls.Move.sqrMagnitude > 0.1f || Controls.Down(Act.Jump) || Controls.Down(Act.Spray) || Controls.Down(Act.Use) || Controls.Down(Act.Back));
            if (enough) { StartEmote(-1); EmoteOverRpc(); return; }
            var cam = playerCamera.transform;
            cam.position = transform.position + EmoteHead + emoteView;
            cam.LookAt(transform.position + Vector3.up * 1.12f);
        }

        static readonly Vector3 EmoteHead = Vector3.up * 1.35f;
        static readonly float[] EmoteAngles = { 16f, -16f, 45f, -45f, 80f, -80f, 120f, -120f, 180f };
        Vector3 emoteView;

        /// <summary>Finds a place to film from: in front if there's room, or else wherever there's most of it.</summary>
        void FrameEmote()
        {
            const float Far = 2.6f;
            float best = 0f;
            foreach (float angle in EmoteAngles)
            {
                var way = Quaternion.AngleAxis(angle, Vector3.up) * transform.forward + Vector3.up * 0.13f;
                float far = Far;
                if (Physics.SphereCast(transform.position + EmoteHead, 0.2f, way.normalized, out var hit, Far, SprayMask & ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore)) far = Mathf.Max(0.8f, hit.distance);
                if (far <= best + 0.1f) continue;
                best = far;
                emoteView = way.normalized * far;
                if (far > Far * 0.85f) return;
            }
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
            netSpraying.Value = (byte)(!localSpraying ? 0 : altFire ? 2 : 1);
            netHeld.Value = held;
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
            else if (it.kind == Interactable.Kind.Monster) GameUI.OpenMonster();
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
            bool spraying = IsOwner ? localSpraying : netSpraying.Value != 0, alt = IsOwner ? altFire : netSpraying.Value == 2;
            bool jetting = IsOwner ? localJetting : netJetting.Value;
            bool hitting = Time.time - lastStrokeTime < 0.15f;

            if (emoting >= 0 && Time.time > emoteUntil) StartEmote(-1);
            ShapeFx(Held, alt);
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
            torch.enabled = CrewState.Instance != null && !CrewState.Instance.Lit;
            if (nozzle != null && nozzle.activeSelf != Kit.Nozzle) nozzle.SetActive(Kit.Nozzle);

            sprayAudio.volume = Mathf.MoveTowards(sprayAudio.volume, spraying ? 0.32f * volume : 0f, dt * 4f);
            float voice = Held == Armory.Squirt ? 1.3f : Held == Armory.Geyser ? 0.76f : 1f; // small guns hiss, big ones roar
            sprayAudio.pitch = Mathf.Lerp(sprayAudio.pitch, (hitting ? 0.92f : 1.08f) * voice * (alt ? 1.12f : 1f), dt * 8f);
            scrubAudio.volume = scrubLevel * 0.5f * volume;
            scrubAudio.pitch = 0.9f + 0.3f * scrubLevel;
            jetAudio.volume = Mathf.MoveTowards(jetAudio.volume, jetting ? 0.45f * volume : 0f, dt * 3f);
            jetAudio.pitch = 0.95f + 0.08f * Mathf.PerlinNoise(Time.time * 2f, 0.3f);

            // Sprayer kicks a little while firing (everyone sees it).
            rig.Carry(emoting >= 0 ? -1 : Held);
            recoil = Mathf.MoveTowards(recoil, spraying ? 1f : 0f, dt * (recoil > 1f ? 16f : 10f));
            if (sprayerModel != null)
            {
                float buzz = recoil * (0.006f + 0.006f * Mathf.Sin(Time.time * 70f));
                dip = Mathf.MoveTowards(dip, 1f, dt * 4.5f);
                sprayerModel.localPosition = gunBase + gunShift + new Vector3(0f, -0.22f * (1f - Mathf.SmoothStep(0f, 1f, dip)), -buzz);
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
            if (CrewState.Shaking > 0f)
            {
                jitter += new Vector3(Mathf.PerlinNoise(time * 0.7f, 9.1f) - 0.5f, Mathf.PerlinNoise(5.9f, time * 0.7f) - 0.5f, 0f) * (0.05f * CrewState.Shaking);
                if (GameUI.GameplayInput) Controls.Hum(0.3f * CrewState.Shaking, 0f);
            }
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
