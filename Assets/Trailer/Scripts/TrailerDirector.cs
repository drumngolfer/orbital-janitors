#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace OrbitalJanitors.Trailer
{
    /// <summary>
    /// Runs the trailer. Unity's Timeline is the script: this reads the blocks under the playhead and
    /// makes the real game act them out, with Cinemachine cameras or through the player's own eyes.
    /// Press Play in the Trailer scene to watch it. It uses its own save file, so your game is never touched.
    /// </summary>
    [ExecuteAlways, DefaultExecutionOrder(-500)]
    public class TrailerDirector : MonoBehaviour
    {
        public const string StationScene = "Assets/Scenes/Station.unity", SaveName = "trailer-crew.json";

        public PlayableDirector timeline;
        public Camera stageCamera;
        [Tooltip("Where the sound is heard from: always the camera you're looking through.")]
        public Transform ears;
        public GameObject janitorPrefab;

        /// <summary>The recorder takes over from here once everything is standing ready. Otherwise it just plays.</summary>
        public static Action<TrailerDirector> WhenReady;
        /// <summary>Start here instead of at the beginning.</summary>
        public static double StartAt;

        public bool Ready { get; private set; }
        public bool Finished => begun && timeline.time >= timeline.duration - 0.001;
        bool begun;
        float afterwards;
        CinemachineBrain brain;

        TrailerActor[] cast;
        TimelineClip stageNow, playerNow;
        readonly HashSet<TimelineClip> acting = new HashSet<TimelineClip>();
        readonly Dictionary<TimelineClip, List<Wash>> washing = new Dictionary<TimelineClip, List<Wash>>();
        float lastStageTime, lastPlayerTime;
        int repairs;

        class Wash { public DirtMaskSurface what; public float start; public Vector3[] strokes; public Vector3 normal; public float radius; public int done; }

        // ---------- Before and after ----------

        /// <summary>Statics outlive play mode in this project, so always start by putting them back.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void PutBack()
        {
            GameUI.Staged = GameUI.HideHud = false;
            if (CrewSave.FileName != SaveName) return;
            CrewSave.FileName = "crew.json";
            GameSettings.Prefix = "";
            GameSettings.LookOverride = null;
            GameSettings.NameOverride = null;
        }

        void Awake()
        {
            if (!Application.isPlaying) return;
            CrewSave.FileName = SaveName;
            GameSettings.Prefix = "trailer.";
            GameSettings.LookOverride = 0;
            GameSettings.NameOverride = "Gus";
            GameUI.Staged = GameUI.HideHud = true;
            CrewSave.Erase();
            ears.GetComponent<AudioListener>().enabled = false; // the station's own does until everything's ready
        }

        void OnDestroy()
        {
            if (CrewSave.FileName != SaveName) return;
            CrewSave.Erase();
            PutBack();
            GameSettings.ApplyOnStart();
            WhenReady = null;
            StartAt = 0;
        }

        IEnumerator Start()
        {
            if (!Application.isPlaying) yield break;
            timeline.Stop();
            if (janitorPrefab == null) janitorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Janitor.prefab");
            var scene = SceneManager.GetSceneByPath(StationScene);
            if (!scene.IsValid())
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode(StationScene, new LoadSceneParameters(LoadSceneMode.Additive));
                scene = SceneManager.GetSceneByPath(StationScene);
            }
            while (!scene.isLoaded) yield return null;
            SceneManager.SetActiveScene(scene); // its ambient light and sky
            yield return null;
            AudioListener.volume = 0.66f; // leaves room for the music and the splashing together
            FindAnyObjectByType<GameUI>().DevSolo(false);
            while (JanitorPlayer.Local == null || CrewState.Instance == null || CrewState.Instance.Station < 0 || !JanitorPlayer.Local.Kit.Known) yield return null;
            PictureQuality.Override = PictureQuality.Film;
            PictureQuality.Apply();
            QualitySettings.antiAliasing = 8;
            QualitySettings.shadowDistance = 60f;

            var wings = new GameObject("Cast").transform;
            cast = new TrailerActor[Cast.Names.Length];
            for (int i = 0; i < cast.Length; i++) cast[i] = TrailerActor.Make(janitorPrefab, wings, i);
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsInactive.Include)) l.enabled = l.transform == ears;

            timeline.time = StartAt;
            Ready = true;
            for (int i = 0; i < 20; i++) yield return null; // shaders, reflections and shadows get ready
            stageNow = null; // the first shot starts afresh
            if (WhenReady != null) WhenReady(this);
            else Play();
        }

        public void Play()
        {
            timeline.time = StartAt;
            timeline.Play();
            begun = true;
        }

        // ---------- Every frame ----------

        void LateUpdate()
        {
            if (timeline == null || timeline.playableAsset == null) return;
            float t = (float)timeline.time;
            PlaceCameras(t);
            if (Application.isPlaying && Finished && WhenReady == null)
            {
                if ((afterwards += Time.unscaledDeltaTime) > 1f) UnityEditor.EditorApplication.ExitPlaymode(); // that's all, folks
                return;
            }
            if (Application.isPlaying && Ready && JanitorPlayer.Local != null && StationRoot.Current != null) Act(t, Time.deltaTime);
        }

        IEnumerable<TimelineClip> Under<T>(float t) where T : TrackAsset
        {
            foreach (var track in ((TimelineAsset)timeline.playableAsset).GetOutputTracks())
                if (track is T && !track.muted)
                    foreach (var c in track.GetClips())
                        if (t >= c.start - 0.0001 && t < c.end - 0.0001) yield return c;
        }

        /// <summary>
        /// In Play the stage camera goes where the block under the playhead says straight away. Cinemachine's own brain cuts
        /// a frame late, and then every cut showed the new scene through the old camera for a moment.
        /// </summary>
        void PlaceCameras(float t)
        {
            if (Application.isPlaying && brain == null && stageCamera.TryGetComponent(out brain)) brain.enabled = false;
            foreach (var c in Under<CinemachineTrack>(t))
            {
                var cam = ((CinemachineShot)c.asset).VirtualCamera.Resolve(timeline);
                if (cam == null) continue;
                if (cam.TryGetComponent<TrailerDolly>(out var dolly)) dolly.Place((float)((t - c.start) / c.duration));
                if (!Application.isPlaying) continue;
                cam.InternalUpdateCameraState(Vector3.up, Time.deltaTime);
                var state = cam.State;
                stageCamera.transform.SetPositionAndRotation(state.GetFinalPosition(), state.GetFinalOrientation());
                stageCamera.fieldOfView = state.Lens.FieldOfView;
            }
        }

        public void Captions(List<(CaptionClip, float, float)> into)
        {
            into.Clear();
            if (timeline == null || timeline.playableAsset == null) return;
            if (Application.isPlaying && (!begun || Finished))
            {
                if (curtain == null) { curtain = ScriptableObject.CreateInstance<CaptionClip>(); curtain.style = CaptionClip.Style.Fade; curtain.to = 1f; }
                into.Add((curtain, 0f, 1f));
                return;
            }
            float t = (float)timeline.time;
            foreach (var c in Under<CaptionTrack>(t)) into.Add(((CaptionClip)c.asset, t - (float)c.start, (float)c.duration));
        }
        static CaptionClip curtain;

        void Act(float t, float dt)
        {
            bool cut = false;
            foreach (var c in Under<StageTrack>(t))
            {
                if (c != stageNow) { SetStage(c); cut = true; }
                KeepStage((StageClip)c.asset, t - (float)c.start);
            }
            if (stageNow == null) return;
            var stage = (StageClip)stageNow.asset;

            // The cast
            var busy = new HashSet<int>();
            var still = new HashSet<TimelineClip>();
            foreach (var c in Under<JanitorTrack>(t))
            {
                var j = (JanitorClip)c.asset;
                busy.Add((int)j.who);
                still.Add(c);
                cast[(int)j.who].Drive(j, t - (float)c.start, (float)c.duration, dt, !acting.Contains(c), stage.sound * stage.water);
            }
            for (int i = 0; i < cast.Length; i++) if (!busy.Contains(i)) cast[i].Leave();
            acting.Clear();
            acting.UnionWith(still);

            // The player
            TimelineClip player = null;
            foreach (var c in Under<PlayerTrack>(t)) player = c;
            if (stage.firstPerson && player != null) DrivePlayer(player, t - (float)player.start);
            else JanitorPlayer.Local.DevAutoSpray = JanitorPlayer.Local.DevAutoAlt = JanitorPlayer.Local.DevJet = false;

            foreach (var c in Under<WashTrack>(t)) KeepWashing(c, (float)((t - c.start) / c.duration));

            if (cut) // these had their turn this frame before the cut: the lights, the terminal's screen, the gun in hand and the missions
            {
                CrewState.Instance.SendMessage("Update");
                StationRoot.Current.SendMessage("Update");
                if (stage.firstPerson)
                {
                    JanitorPlayer.Local.SendMessage("UpdateEffects");
                    FindAnyObjectByType<GameUI>().SendMessage("Update");
                    GameUI.DevClear(); // and no messages about the washing before the cut
                }
            }

            var view = stage.firstPerson ? JanitorPlayer.Local.playerCamera.transform : stageCamera.transform;
            ears.SetPositionAndRotation(view.position, view.rotation);
        }

        // ---------- The station ----------

        static bool Matches(string[] patterns, DirtMaskSurface s)
        {
            foreach (var p in patterns)
            {
                if (p == "*") return true;
                int slash = p.IndexOf('/');
                if (slash < 0 ? s.room == p : (slash == 0 || s.room == p.Substring(0, slash)) && s.DisplayName.StartsWith(p.Substring(slash + 1))) return true;
            }
            return false;
        }

        void SetStage(TimelineClip c)
        {
            stageNow = c;
            playerNow = null;
            lastStageTime = -1f;
            acting.Clear();
            washing.Clear();
            var s = (StageClip)c.asset;
            UnityEngine.Random.InitState((int)(c.start * 100)); // the same take every time
            StationRoot.Activate(s.station); // so its things are known
            foreach (var loose in StationRoot.Current.GetComponentsInChildren<LooseThings>())
            {
                loose.enabled = false; // back where they stood
                loose.enabled = true;
                loose.hurry = 3f;
            }
            var clean = new List<int>();
            foreach (var d in CleaningJob.Surfaces) if (Matches(s.clean, d) && !Matches(s.dirty, d)) clean.Add(d.surfaceId);
            long finds = s.station == 0 ? Finds.GearBit(0) : 0;
            var kit = new Locker();
            for (int g = 0; g <= s.gun; g++) { kit = kit.WithGun(g); if (s.alts) kit = kit.WithAlt(g); }
            var fitted = Armory.PartsOf(s.gun);
            for (int i = 0; i < fitted.Length; i++) kit = kit.WithLevel(s.gun, i, s.maxed ? fitted[i].levels : i < s.upgrades.Length ? s.upgrades[i] : 0);
            if (s.gun == Armory.Cannon && s.station == 1) finds |= Finds.GearBit(0);
            if (s.duck && s.station == 1) finds |= Finds.GearBit(1);
            repairs = s.repairs;
            CrewState.Instance.Stage(s.station, s.seed, clean.ToArray(), s.power, s.breakers, s.repairs, finds, kit, s.money, s.trash, s.litter, s.parts, s.rank);
            foreach (Wardrobe.Shelf shelf in Enum.GetValues(typeof(Wardrobe.Shelf))) GameSettings.SetBought(shelf, 0); // nothing on, nothing bought
            GameSettings.Costume = 0;
            if (JanitorPlayer.Local.Costume != 0 || JanitorPlayer.Local.Look != 0) CrewState.Instance.RequestWear(0, 0);
            GameUI.DevTrying = -1;
            if (s.spotSize > 0f) foreach (var d in CleaningJob.Surfaces) if (!d.IsComplete && !d.volume) OneSpot(d, StationRoot.Current.transform.TransformPoint(s.spot), s.spotSize);
            GameUI.DevClear();
            GameUI.HideHud = !s.firstPerson || !s.hud;
            GameSettings.TextSize = s.text;
            if (StationRoot.Current.monster != null) StationRoot.Current.monster.jawDrop = s.jaw;

            var juice = JuiceDirector.Instance;
            juice.masterVolume = s.sound;
            foreach (var hum in juice.GetComponents<AudioSource>()) hum.volume = 0.1f * s.sound;
            foreach (var ps in juice.GetComponentsInChildren<ParticleSystem>()) ps.Clear();

            // The player is either behind the camera or out of the way
            var me = JanitorPlayer.Local;
            me.enabled = s.firstPerson;
            me.DevReady(s.gun);
            me.playerCamera.enabled = s.firstPerson;
            stageCamera.enabled = !s.firstPerson;
            foreach (var a in me.GetComponentsInChildren<AudioSource>(true)) a.volume = 0f;
            me.volume = 0.8f * s.sound;
            me.torch.enabled = false;
            if (!s.firstPerson) me.DevTeleport(StationRoot.Current.transform.position + Vector3.down * 20f);

            // Reflections of the new state, straight away
            foreach (var probe in StationRoot.Current.GetComponentsInChildren<ReflectionProbe>(true))
            {
                probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                probe.RenderProbe();
            }
        }

        /// <summary>Wipes all of a flat surface but one splodge.</summary>
        static void OneSpot(DirtMaskSurface s, Vector3 middle, float size)
        {
            var left = (byte[])s.Pixels.Clone();
            for (int i = 0; i < left.Length; i++)
            {
                var at = s.transform.TransformPoint(new Vector3((i % s.RowLength + 0.5f) / s.RowLength - 0.5f, (i / s.RowLength + 0.5f) / s.RowCount - 0.5f, 0f)) - middle;
                float edge = size * (0.75f + 0.5f * Mathf.PerlinNoise(at.x * 5f + at.z * 5f + 9f, at.y * 5f + 4f));
                left[i] = (byte)(Mathf.Clamp01((edge - at.magnitude) / 0.12f) * 250f);
            }
            s.ApplyRows(0, left);
        }

        void KeepStage(StageClip s, float t)
        {
            float before = lastStageTime;
            lastStageTime = t;
            bool Passed(float at) => at >= 0f && before < at && t >= at;
            var juice = JuiceDirector.Instance;
            if (Passed(s.powerAt))
            {
                CrewState.Instance.StageWorks(true, 4, repairs);
                StationRoot.Current.DevLights(s.lights);
                if (s.lights > 0f) return;
                juice.Play2D(ProceduralAudio.Clunk, 1f);
                juice.Play2D(ProceduralAudio.PowerUp, 0.9f);
            }
            if (Passed(s.floatAt)) CrewState.Instance.StageEvent(Happening.Gravity);
            if (Passed(s.chewAt) && StationRoot.Current.monster != null) StationRoot.Current.monster.Chew();
            for (int i = 0; i < s.repairAt.Length; i++)
            {
                if (!Passed(s.repairAt[i])) continue;
                int bit = 0;
                while ((repairs & (1 << bit)) != 0) bit++;
                repairs |= 1 << bit;
                CrewState.Instance.StageWorks(s.power, 4, repairs);
                juice.Play2D(ProceduralAudio.Clunk, 0.9f, 1.3f);
                juice.Play2D(ProceduralAudio.Ding, 0.6f, 1f + 0.25f * i);
            }
        }

        // ---------- The player ----------

        void DrivePlayer(TimelineClip clip, float t)
        {
            var c = (PlayerClip)clip.asset;
            var me = JanitorPlayer.Local;
            bool first = clip != playerNow;
            playerNow = clip;
            float length = (float)clip.duration, k = Mathf.Clamp01(t / length), step = c.ease ? k * k * (3f - 2f * k) : k;
            var station = StationRoot.Current.transform;
            var at = station.TransformPoint(Along(c.path, step));
            var target = Weave(station.TransformPoint(Along(c.aim, step)), at, t, c.weave, c.weaveSpeed);
            var d = target - (at + Vector3.up * 1.6f);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            me.DevTeleport(at);
            me.DevAim(yaw, pitch);
            me.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            me.cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            bool wet = c.spray && t >= c.sprayAfter && t < length - c.sprayStop;
            (me.DevAutoSpray, me.DevAutoAlt) = (wet && !c.alt, wet && c.alt);
            me.DevJet = c.jet;
            if (first)
            {
                lastPlayerTime = -1f;
                me.playerCamera.fieldOfView = me.baseFov = c.fov > 0f ? c.fov : 75f;
                me.DevGunAt(c.gunShift);
                me.sprayerModel.gameObject.SetActive(true);
                GameUI.DevClear(); // counts the room they're in now
            }
            foreach (var cue in c.cues)
            {
                if (lastPlayerTime >= cue.at || t < cue.at) continue;
                switch (cue.what)
                {
                    case PlayerClip.Do.Shoot: me.DevShoot(false); break;
                    case PlayerClip.Do.ShootAlt: me.DevShoot(true); break;
                    case PlayerClip.Do.Use: me.DevUse(); break;
                    case PlayerClip.Do.PickUp: CrewState.Instance.RequestUse(Interactable.Kind.Trash, cue.number); break;
                    case PlayerClip.Do.FindPart: CrewState.Instance.RequestUse(Interactable.Kind.Part, cue.number); break;
                    case PlayerClip.Do.OpenShop: GameUI.DevOpen(0); break;
                    case PlayerClip.Do.OpenShip: GameUI.DevOpen(1); break;
                    case PlayerClip.Do.OpenMonster: GameUI.DevOpen(4); break;
                    case PlayerClip.Do.Close: GameUI.DevOpen(-1); break;
                    case PlayerClip.Do.Tab: GameUI.DevTab(cue.number); break;
                    case PlayerClip.Do.Try: GameUI.DevTrying = cue.number; break;
                    case PlayerClip.Do.Feed: CrewState.Instance.RequestFeed((Wardrobe.Shelf)(cue.number / 100), cue.number % 100); break;
                    case PlayerClip.Do.Emote: me.Emote(cue.number); break;
                    case PlayerClip.Do.Buy: CrewState.Instance.RequestBuy(cue.number); break;
                    case PlayerClip.Do.Repair: CrewState.Instance.RequestRepair(cue.number); break;
                }
            }
            lastPlayerTime = t;
        }

        // ---------- Time lapses ----------

        void KeepWashing(TimelineClip clip, float k)
        {
            var c = (WashClip)clip.asset;
            if (!washing.TryGetValue(clip, out var list))
            {
                washing[clip] = list = new List<Wash>();
                var from = StationRoot.Current.transform.TransformPoint(c.from);
                float far = 0.1f;
                foreach (var s in CleaningJob.Surfaces) if (!s.IsComplete && Matches(c.what, s)) far = Mathf.Max(far, Vector3.Distance(from, s.Center));
                foreach (var s in CleaningJob.Surfaces)
                    if (!s.IsComplete && Matches(c.what, s)) list.Add(Plan(s, Vector3.Distance(from, s.Center) / far * (1f - c.each), c.radius));
            }
            foreach (var w in list)
            {
                if (w.what.IsComplete) continue;
                float share = (k - w.start) / c.each;
                int upTo = Mathf.Min(w.strokes.Length, Mathf.CeilToInt(share * w.strokes.Length));
                for (; w.done < upTo; w.done++)
                {
                    long removed = CleaningJob.Splat(w.strokes[w.done], w.radius, 1f, out var grime);
                    if (w.done % 3 == 0) JuiceDirector.Instance.Splash(w.strokes[w.done], w.normal, w.radius, removed, grime);
                }
                if (share >= 1f) w.what.DevFinish();
            }
        }

        /// <summary>Strokes to and fro across a surface, the way somebody tidy would do it.</summary>
        static Wash Plan(DirtMaskSurface s, float start, float radius)
        {
            var w = new Wash { what = s, start = start, radius = radius, normal = s.Facing };
            var strokes = new List<Vector3>();
            void Rows(Vector3 corner, Vector3 along, Vector3 across)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(along.magnitude / (radius * 0.7f))), rows = Mathf.Max(1, Mathf.CeilToInt(across.magnitude / (radius * 1.15f)));
                for (int r = 0; r < rows; r++)
                for (int i = 0; i < n; i++)
                    strokes.Add(corner + across * ((r + 0.5f) / rows) + along * (((r % 2 == 0 ? i : n - 1 - i) + 0.5f) / n));
            }
            if (!s.volume)
            {
                var t = s.transform;
                Vector3 corner = t.TransformPoint(new Vector3(-0.5f, 0.5f, 0f));
                Rows(corner, t.TransformPoint(new Vector3(0.5f, 0.5f, 0f)) - corner, t.TransformPoint(new Vector3(-0.5f, -0.5f, 0f)) - corner);
            }
            else
            {
                var b = s.Bounds;
                w.normal = Vector3.up;
                bool alongX = b.size.x >= b.size.z;
                Vector3 along = alongX ? Vector3.right * b.size.x : Vector3.forward * b.size.z, deep = alongX ? Vector3.forward * b.size.z : Vector3.right * b.size.x;
                int layers = Mathf.Clamp(Mathf.CeilToInt(deep.magnitude / (radius * 1.6f)), 1, 3);
                for (int i = 0; i < layers; i++)
                    Rows(new Vector3(b.min.x, b.max.y, b.min.z) + deep * ((i + 0.5f) / layers), along, Vector3.down * b.size.y);
            }
            w.strokes = strokes.ToArray();
            return w;
        }

        // ---------- Helpers ----------

        /// <summary>A point part of the way along a path, at an even speed.</summary>
        public static Vector3 Along(Vector3[] path, float k)
        {
            if (path.Length == 0) return Vector3.zero;
            float total = 0f;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            float want = Mathf.Clamp01(k) * total;
            for (int i = 1; i < path.Length; i++)
            {
                float leg = Vector3.Distance(path[i - 1], path[i]);
                if (want <= leg) return Vector3.Lerp(path[i - 1], path[i], leg > 0f ? want / leg : 1f);
                want -= leg;
            }
            return path[path.Length - 1];
        }

        /// <summary>Swings an aim point from side to side, with a slower drift up and down.</summary>
        public static Vector3 Weave(Vector3 target, Vector3 from, float t, float size, float speed)
        {
            if (size <= 0f) return target;
            var side = Vector3.Cross(Vector3.up, target - from).normalized;
            return target + side * (Mathf.Sin(t * speed * Mathf.PI * 2f) * size) + Vector3.up * (Mathf.Sin(t * speed * Mathf.PI * 2f * 0.37f + 0.6f) * size * 0.3f);
        }
    }
}
#endif
