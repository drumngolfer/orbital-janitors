using System;
using System.Collections.Generic;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// Procedural body language: feet step, knees and elbows bend, both hands stay on the blaster, the
    /// head looks where the player looks, eyes blink. Works from how the object actually moves plus the
    /// look angle, so nothing extra is networked.
    /// </summary>
    public class JanitorRig : MonoBehaviour
    {
        /// <summary>Two bones and what's on the end. Bones hang down their own -Y.</summary>
        [Serializable]
        public class Limb { public Transform upper, lower, end; }

        public const float UpperArm = 0.27f, ForeArm = 0.27f, Thigh = 0.33f, Shin = 0.31f;

        public Transform body, head, gun;
        public Limb leftArm, rightArm, leftLeg, rightLeg;
        public GameObject[] heads;
        [Tooltip("Name tag for each head.")]
        public GameObject[] tags;
        public GameObject leftFist, leftOpen;
        public List<Transform> eyes = new List<Transform>();
        public List<Transform> brows = new List<Transform>();
        [Tooltip("Whoever lives in the helmet and can't keep still.")]
        public List<Transform> swimmers = new List<Transform>();
        public MeshFilter hose;
        public Renderer[] ownHands = new Renderer[0];
        [Tooltip("One model per gun, in the order of Armory.Guns.")]
        public GameObject[] guns = new GameObject[0];

        /// <summary>One costume: what goes on the body and what goes on the helmet.</summary>
        [Serializable]
        public class Outfit { public GameObject body, head; }
        [Tooltip("In the order of Wardrobe.Costumes. The first is empty.")]
        public Outfit[] outfits = new Outfit[0];
        [Tooltip("Everything in the suit's own colour.")]
        public Renderer[] suit = new Renderer[0];
        [Tooltip("Things on costumes that go round, and things that flap.")]
        public Transform[] spinners = new Transform[0], flaps = new Transform[0];
        [Tooltip("For the Mop Dance.")]
        public GameObject mop;

        // Set by whoever drives this janitor
        [NonSerialized] public float pitch;
        [NonSerialized] public bool spraying, firstPerson;
        [NonSerialized] public float wave; // 0..1, the left hand lets go and waves
        [NonSerialized] public float talking; // how loud they're speaking, 0..1: they nod along to it
        float nod;
        [NonSerialized] public float reach; // 0..1, the empty right hand reaches for reachAt
        [NonSerialized] public Vector3 reachAt;

        Vector3 last, stride;
        float phase, swing, air, ready, blinkAt = 2f, wavePose;
        float[] browY;
        bool armed = true;
        int holding = Armory.Slinger, emote = -1;
        float emoteStart, hop, whirl;

        void Awake()
        {
            ShowGun();
            browY = new float[brows.Count];
            for (int i = 0; i < browY.Length; i++) browY[i] = brows[i].localPosition.y;
        }

        void OnEnable() => last = transform.position;

        public void SetLook(int who)
        {
            for (int i = 0; i < heads.Length; i++)
            {
                heads[i].SetActive(i == who % heads.Length);
                tags[i].SetActive(i == who % heads.Length);
            }
        }

        /// <summary>First person: you see the hands on the gun, not the body's own arms.</summary>
        public void SetFirstPerson(bool on)
        {
            firstPerson = on;
            ShowGun();
        }

        /// <summary>Which gun to hold: an index into Armory.Guns, or -1 for empty hands.</summary>
        public void Carry(int which)
        {
            if (armed == which >= 0 && (which < 0 || holding == which)) return;
            armed = which >= 0;
            if (armed) holding = which;
            ShowGun();
        }

        void ShowGun()
        {
            for (int i = 0; i < guns.Length; i++) if (guns[i] != null) guns[i].SetActive(armed && i == holding);
            foreach (var r in ownHands) if (r != null) r.enabled = armed && firstPerson;
            if (hose != null) hose.GetComponent<Renderer>().enabled = armed;
        }

        static readonly int ColorId = Shader.PropertyToID("_Color"), MetalId = Shader.PropertyToID("_Metallic"), GlossId = Shader.PropertyToID("_Glossiness");
        MaterialPropertyBlock paint;

        /// <summary>Puts a costume on, over a suit of the given colour.</summary>
        public void Dress(int costume, Color colour)
        {
            for (int i = 0; i < outfits.Length; i++)
            {
                if (outfits[i].body != null) outfits[i].body.SetActive(i == costume);
                if (outfits[i].head != null) outfits[i].head.SetActive(i == costume);
            }
            var def = Wardrobe.Costumes[Mathf.Clamp(costume, 0, Wardrobe.Costumes.Length - 1)];
            if (paint == null) paint = new MaterialPropertyBlock();
            paint.Clear();
            paint.SetColor(ColorId, def.suit ?? colour);
            if (def.shine > 0f) { paint.SetFloat(MetalId, def.shine); paint.SetFloat(GlossId, 0.78f); }
            foreach (var r in suit) if (r != null) r.SetPropertyBlock(paint);
        }

        /// <summary>Starts one of Wardrobe.Emotes, or stops with -1.</summary>
        public void Emote(int which)
        {
            emote = which;
            emoteStart = Time.time;
            if (mop != null) mop.SetActive(which == 6);
        }

        /// <summary>Stands the janitor up in the editor, where nothing is animating yet.</summary>
        public void PoseStill()
        {
            SetLook(0);
            foreach (var o in outfits) { if (o.body != null) o.body.SetActive(false); if (o.head != null) o.head.SetActive(false); }
            if (mop != null) mop.SetActive(false);
            ShowGun();
            last = transform.position;
            Pose();
        }

        void LateUpdate()
        {
            Pose();
            Face();
        }

        /// <summary>For filming: the emote has already been going on for this long.</summary>
        public void EmoteFrom(float seconds) => emoteStart = Time.time - seconds;

        /// <summary>For filming: strikes the pose now rather than on the next frame.</summary>
        public void Snap() => LateUpdate();

        const int HoseSides = 8;
        const float HoseRadius = 0.017f;
        readonly Vector3[] hosePath = new Vector3[18], hoseVerts = new Vector3[18 * HoseSides], hoseNormals = new Vector3[18 * HoseSides];
        Mesh hoseMesh;

        /// <summary>Wraps a rubber tube round hosePath.</summary>
        void BendHose()
        {
            int n = hosePath.Length;
            if (hoseMesh == null)
            {
                hoseMesh = new Mesh { name = "Hose", hideFlags = HideFlags.DontSave };
                hoseMesh.MarkDynamic();
                var tris = new int[(n - 1) * HoseSides * 6];
                for (int i = 0, k = 0; i < n - 1; i++)
                for (int j = 0; j < HoseSides; j++)
                {
                    int p = i * HoseSides + j, q = i * HoseSides + (j + 1) % HoseSides;
                    tris[k++] = p; tris[k++] = q; tris[k++] = p + HoseSides;
                    tris[k++] = q; tris[k++] = q + HoseSides; tris[k++] = p + HoseSides;
                }
                hoseMesh.vertices = hoseVerts;
                hoseMesh.normals = hoseNormals;
                hoseMesh.triangles = tris;
                hose.sharedMesh = hoseMesh;
            }
            Vector3 side = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var along = (hosePath[Mathf.Min(i + 1, n - 1)] - hosePath[Mathf.Max(i - 1, 0)]).normalized;
                if (along == Vector3.zero) along = Vector3.forward;
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right);
                side = Vector3.ProjectOnPlane(side, along).normalized; // carried along, so it never twists
                var up = Vector3.Cross(along, side);
                for (int j = 0; j < HoseSides; j++)
                {
                    float a = j * Mathf.PI * 2f / HoseSides;
                    var d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    hoseNormals[i * HoseSides + j] = d;
                    hoseVerts[i * HoseSides + j] = hosePath[i] + d * HoseRadius;
                }
            }
            hoseMesh.vertices = hoseVerts;
            hoseMesh.normals = hoseNormals;
            hoseMesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (hoseMesh != null) DestroyImmediate(hoseMesh);
        }

        void Pose()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 v = transform.InverseTransformDirection(transform.position - last) / dt;
            last = transform.position;
            v.y = 0f;
            float speed = Mathf.Min(v.magnitude, 8f);
            bool flying = transform.position.y > 0.25f && !Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.3f);

            float ease = 1f - Mathf.Exp(-10f * dt);
            air = Mathf.MoveTowards(air, flying ? 1f : 0f, dt * 4f);
            swing = Mathf.Lerp(swing, Mathf.Clamp01(speed / 4f) * (1f - air), ease);
            if (speed > 0.2f) stride = Vector3.Lerp(stride, v / speed, ease);
            phase += speed * 2.3f * dt;
            ready = Mathf.MoveTowards(ready, spraying ? 1f : 0f, dt * (spraying ? 8f : 0.9f));
            wavePose = Mathf.MoveTowards(wavePose, wave, dt * 3f);
            float idle = Mathf.Sin(Time.time * 1.8f);

            // Body: bob, lean into the walk, left shoulder forward while holding the blaster
            if (emote >= 0) Perform();
            else hop = whirl = 0f;
            float twist = armed ? 16f * (1f - wavePose) : 0f;
            body.localPosition = Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * 0.035f * swing - 0.012f + idle * 0.005f);
            var lean = Quaternion.Euler(stride.z * 7f * swing + air * 9f, 0f, -stride.x * 5f * swing + Mathf.Sin(phase) * 1.8f * swing);
            body.localRotation = lean * Quaternion.Euler(0f, twist, 0f);
            if (emote >= 0)
            {
                body.localPosition += Vector3.up * hop;
                body.localRotation = Quaternion.Euler(0f, whirl, 0f) * Quaternion.Euler(sway);
            }
            nod = Mathf.MoveTowards(nod, talking > 0f ? 0.4f + talking : 0f, Time.deltaTime * 5f);
            head.localRotation = Quaternion.Euler(Mathf.Clamp(pitch, -50f, 50f) * 0.55f + idle * 0.8f + nod * 3.5f * Mathf.Sin(Time.time * 11f), -twist, Mathf.Sin(Time.time * 0.7f) * 1.5f + wavePose * 7f);
            if (emote >= 0) head.localRotation = Quaternion.Euler(gaze);

            Leg(leftLeg, -1, 0f, idle);
            Leg(rightLeg, 1, Mathf.PI, idle);
            Arms();
        }

        Vector3 OnBody(Vector3 p) => body.localPosition + body.localRotation * p;

        void Leg(Limb leg, int side, float offset, float idle)
        {
            float ph = phase + offset;
            var hip = OnBody(new Vector3(side * 0.118f, 0.75f, 0f));
            var foot = new Vector3(side * 0.135f, 0.128f, 0f) + stride * (Mathf.Sin(ph) * 0.3f * swing);
            float lift = Mathf.Max(0f, Mathf.Cos(ph)) * swing;
            foot.y += lift * 0.15f;
            var dangle = hip + new Vector3(side * 0.03f, -0.54f, side > 0 ? 0.06f + 0.03f * idle : -0.2f - 0.03f * idle);
            foot = Vector3.Lerp(foot, dangle, air);
            var turned = Quaternion.Euler(0f, whirl, 0f);
            if (emote >= 0) foot = turned * (foot + new Vector3(0f, side < 0 ? kick.x : kick.y, 0f)) + Vector3.up * hop;
            foot = Solve(leg, hip, foot, Thigh, Shin, turned * new Vector3(side * 0.18f, 0f, 1f));
            leg.end.localPosition = foot;
            leg.end.localRotation = turned * Quaternion.Euler(lift * 22f * Mathf.Sign(stride.z + 0.01f) + air * 32f, side * 9f, 0f);
        }

        void Arms()
        {
            if (gun == null) return;
            if (emote >= 0)
            {
                Open(palms);
                Hand(leftArm, -1, OnBody(Vector3.Lerp(new Vector3(-0.34f, 0.74f, 0.03f), leftAt, ease01)), body.localRotation * Quaternion.Slerp(Quaternion.Euler(-50f, 0f, -8f), Quaternion.Euler(leftTurn), ease01));
                Hand(rightArm, 1, OnBody(Vector3.Lerp(new Vector3(0.34f, 0.74f, 0.03f), rightAt, ease01)), body.localRotation * Quaternion.Slerp(Quaternion.Euler(-50f, 0f, 8f), Quaternion.Euler(rightTurn), ease01));
                return;
            }
            if (!armed)
            {
                foreach (int side in Sides) // hands swing by the sides
                {
                    float s = Mathf.Sin(phase) * side;
                    var at = OnBody(Vector3.Lerp(new Vector3(side * 0.34f, 0.74f + 0.04f * Mathf.Abs(s) * swing, 0.03f + s * 0.2f * swing), new Vector3(side * 0.52f, 0.92f, 0.08f), air));
                    var turn = Quaternion.Euler(-50f + 25f * s * swing, 0f, side * 8f);
                    if (side < 0) Wave(at, turn);
                    else Hand(rightArm, 1, reach > 0f ? Vector3.Lerp(at, transform.InverseTransformPoint(reachAt), reach) : at, reach > 0f ? Quaternion.Slerp(turn, Quaternion.Euler(-80f, 0f, 0f), reach) : turn);
                }
                return;
            }
            if (!firstPerson)
            {
                // Held across the body at rest, brought up to aim when spraying.
                float down = Mathf.Lerp(Mathf.Clamp(pitch * 0.4f + 24f, 8f, 46f), pitch, ready);
                var aim = Quaternion.Euler(down, Mathf.Lerp(-26f, 0f, ready) * (1f - wavePose * 0.6f), 0f);
                var at = body.localPosition + new Vector3(0.125f, Mathf.Lerp(1.08f, 1.14f, ready), 0.08f) + aim * new Vector3(0f, 0f, 0.29f);
                gun.position = transform.TransformPoint(at);
                gun.rotation = transform.rotation * aim;
            }
            var gunRot = Quaternion.Inverse(transform.rotation) * gun.rotation;
            Vector3 OnGun(Vector3 p) => transform.InverseTransformPoint(gun.TransformPoint(p));
            var grip = gunRot * Quaternion.Euler(14f, 0f, 0f);

            Hand(rightArm, 1, OnGun(new Vector3(0f, -0.092f, -0.088f)), grip);

            Wave(OnGun(new Vector3(0f, -0.085f, 0.073f)), grip);

            if (hose != null)
            {
                var a = OnBody(new Vector3(0.17f, 0.92f, -0.36f));
                var d = OnGun(new Vector3(0f, -0.012f, -0.17f));
                var b = a + new Vector3(0.24f, -0.24f, -0.06f);
                var c = d + gunRot * new Vector3(0.06f, -0.1f, -0.26f);
                for (int i = 0; i < hosePath.Length; i++)
                {
                    float t = i / (hosePath.Length - 1f), u = 1f - t;
                    hosePath[i] = u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
                }
                BendHose();
            }
        }

        static readonly int[] Sides = { -1, 1 };

        // Where an emote wants everything this frame. Hands and head are relative to the body.
        Vector3 leftAt, rightAt, leftTurn, rightTurn, sway, gaze;
        Vector2 kick;       // how far each foot is off the floor
        bool palms;         // left hand open rather than a fist
        float ease01;       // hands on their way there, or back

        /// <summary>One frame of the emote, in the order of Wardrobe.Emotes.</summary>
        void Perform()
        {
            float t = Time.time - emoteStart, length = Wardrobe.Emotes[emote].seconds;
            ease01 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(t / 0.28f, (length - t) / 0.28f)));
            hop = whirl = 0f;
            sway = gaze = Vector3.zero;
            kick = Vector2.zero;
            palms = false;
            (leftAt, rightAt) = (new Vector3(-0.34f, 0.74f, 0.03f), new Vector3(0.34f, 0.74f, 0.03f));
            (leftTurn, rightTurn) = (new Vector3(-50f, 0f, -8f), new Vector3(-50f, 0f, 8f));
            switch (emote)
            {
                case 0: // wave
                    float w = Mathf.Sin(t * 8f);
                    palms = true;
                    leftAt = new Vector3(-0.48f + 0.06f * w, 1.54f, 0.14f);
                    leftTurn = new Vector3(0f, 0f, 6f - 17f * w);
                    gaze = new Vector3(-3f, 0f, 7f);
                    sway.z = 2.5f * Mathf.Sin(t * 4f);
                    break;
                case 1: // cheer: three jumps with both arms up
                    float up = Mathf.Abs(Mathf.Sin(t * 5.6f));
                    palms = true;
                    hop = 0.3f * up * ease01;
                    leftAt = new Vector3(-0.36f - 0.05f * up, 1.68f + 0.08f * up, 0.05f);
                    rightAt = new Vector3(0.36f + 0.05f * up, 1.68f + 0.08f * up, 0.05f);
                    leftTurn = new Vector3(0f, 0f, 14f);
                    rightTurn = new Vector3(-90f, 0f, -14f);
                    gaze = new Vector3(-12f, 0f, 0f);
                    break;
                case 2: // bow
                    float low = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min((t - 0.2f) / 0.6f, (length - 0.3f - t) / 0.6f)));
                    sway.x = 52f * low;
                    gaze.x = 16f * low;
                    rightAt = new Vector3(0.02f, 1.0f, 0.29f);
                    rightTurn = new Vector3(-20f, -70f, 80f);
                    palms = true;
                    leftAt = new Vector3(-0.52f, 1.12f + 0.12f * low, -0.12f);
                    leftTurn = new Vector3(0f, 0f, 62f);
                    break;
                case 3: // salute, a bit too keen
                    float snap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.16f));
                    rightAt = Vector3.Lerp(rightAt, new Vector3(0.33f, 1.6f, 0.2f), snap) + Vector3.up * (0.012f * Mathf.Sin(t * 60f) * Mathf.Clamp01(1f - (t - 0.3f) * 3f) * snap);
                    rightTurn = new Vector3(-30f, -40f, 70f);
                    leftAt = new Vector3(-0.3f, 0.72f, 0f);
                    sway.x = -4f * snap;
                    gaze.x = -4f * snap;
                    kick.y = 0.2f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01((t - 1.7f) / 0.35f) * Mathf.PI)); // heels together
                    break;
                case 4: // the robot: everything moves in jerks
                    int beat = Mathf.FloorToInt(t * 2.6f);
                    float j = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t * 2.6f - beat) * 5f));
                    float Step(int n, float a, float b, float c, float d) => (n & 3) == 0 ? a : (n & 3) == 1 ? b : (n & 3) == 2 ? c : d;
                    float Jerk(float a, float b, float c, float d) => Mathf.Lerp(Step(beat + 3, a, b, c, d), Step(beat, a, b, c, d), j);
                    leftAt = new Vector3(-0.38f, Jerk(1.42f, 0.86f, 1.1f, 1.42f), Jerk(0.2f, 0.12f, 0.34f, 0.1f));
                    rightAt = new Vector3(0.38f, Jerk(0.86f, 1.42f, 1.1f, 0.8f), Jerk(0.12f, 0.2f, 0.34f, 0.1f));
                    leftTurn = new Vector3(Jerk(0f, -90f, -90f, 0f), 0f, 0f);
                    rightTurn = new Vector3(Jerk(-90f, 0f, -90f, -40f), 0f, 0f);
                    whirl = Jerk(-22f, 22f, 0f, 14f);
                    gaze = new Vector3(0f, Jerk(30f, -30f, 0f, -24f), Jerk(0f, 0f, 14f, 0f));
                    break;
                case 5: // air guitar
                    float strum = Mathf.Sin(t * 21f), rock = Mathf.Sin(t * 7f);
                    leftAt = new Vector3(-0.42f + 0.05f * Mathf.Sin(t * 3.1f), 1.24f, 0.3f);
                    leftTurn = new Vector3(-20f, 30f, 30f);
                    rightAt = new Vector3(0.1f, 0.96f + 0.075f * strum, 0.31f);
                    rightTurn = new Vector3(-60f, -30f, 50f);
                    sway = new Vector3(-9f + 7f * rock, 14f, 6f);
                    gaze = new Vector3(14f * rock, -10f, 8f);
                    kick.x = 0.13f * Mathf.Max(0f, rock);
                    break;
                case 6: // the mop dance: one, two, three, dip
                    float waltz = t * 3.4f, side = Mathf.Sin(waltz), dipDown = Mathf.Clamp01(Mathf.Sin(waltz * 0.5f) - 0.55f) * 2.2f;
                    leftAt = new Vector3(-0.02f, 1.36f, 0.36f);
                    rightAt = new Vector3(0.02f, 1.02f, 0.36f);
                    leftTurn = rightTurn = new Vector3(-8f, 0f, 90f);
                    sway = new Vector3(4f + 16f * dipDown, 0f, -8f * side);
                    whirl = 65f * waltz * ease01;
                    gaze = new Vector3(6f, 0f, 10f * side);
                    kick = new Vector2(0.09f * Mathf.Max(0f, side), 0.09f * Mathf.Max(0f, -side));
                    break;
                default: // spin cycle: winds up, spins far too fast, stops dizzy
                    float fast = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.3f));
                    whirl = 360f * 5f * fast * fast;
                    float out01 = Mathf.Sin(Mathf.Clamp01(t / 2.3f) * Mathf.PI);
                    leftAt = new Vector3(-0.42f - 0.12f * out01, 0.95f + 0.35f * out01, 0.05f);
                    rightAt = new Vector3(0.42f + 0.12f * out01, 0.95f + 0.35f * out01, 0.05f);
                    float dizzy = Mathf.Clamp01((t - 2.3f) * 4f);
                    sway = new Vector3(0f, 0f, 9f * dizzy * Mathf.Sin((t - 2.3f) * 9f));
                    gaze = new Vector3(6f * dizzy * Mathf.Cos(t * 9f), 0f, 13f * dizzy * Mathf.Sin(t * 9f));
                    hop = 0.05f * out01;
                    break;
            }
        }

        void Open(bool open)
        {
            if (leftOpen == null || leftOpen.activeSelf == open) return;
            leftOpen.SetActive(open);
            leftFist.SetActive(!open);
        }

        /// <summary>The left hand: where it's meant to be, or up in the air waving.</summary>
        void Wave(Vector3 hold, Quaternion grip)
        {
            Open(wavePose > 0.35f);
            float w = Mathf.Sin(Time.time * 7.5f);
            var hello = OnBody(new Vector3(-0.5f + 0.055f * w, 1.52f, 0.13f));
            float k = Mathf.SmoothStep(0f, 1f, wavePose);
            Hand(leftArm, -1, Vector3.Lerp(hold, hello, k) + Vector3.left * (0.16f * Mathf.Sin(k * Mathf.PI)),
                Quaternion.Slerp(grip, Quaternion.Euler(0f, 0f, 6f - 17f * w), k));
        }

        void Hand(Limb arm, int side, Vector3 at, Quaternion rot)
        {
            var shoulder = OnBody(new Vector3(side * 0.235f, 1.2f, 0f));
            // The wrist sits a little short of the palm, on the shoulder's side of it.
            var gap = (shoulder - at).normalized * 0.045f;
            var got = Solve(arm, shoulder, at + gap, UpperArm, ForeArm, new Vector3(side * 0.75f, -1f, -0.35f));
            arm.end.localPosition = got - gap;
            arm.end.localRotation = rot;
        }

        /// <summary>Bends a two-bone limb so its end reaches `to`. Returns where it actually got.</summary>
        static Vector3 Solve(Limb l, Vector3 from, Vector3 to, float a, float b, Vector3 bendTowards)
        {
            Vector3 d = to - from;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.002f);
            Vector3 dir = d.normalized;
            Vector3 perp = (bendTowards - dir * Vector3.Dot(bendTowards, dir)).normalized;
            float cos = (a * a + dist * dist - b * b) / (2f * a * dist);
            Vector3 joint = from + a * (dir * cos + perp * Mathf.Sqrt(Mathf.Max(0f, 1f - cos * cos)));
            Vector3 end = from + dir * dist;
            Place(l.upper, from, joint - from, bendTowards);
            Place(l.lower, joint, end - joint, bendTowards);
            return end;
        }

        static void Place(Transform t, Vector3 at, Vector3 along, Vector3 front)
        {
            along.Normalize();
            t.localPosition = at;
            t.localRotation = Quaternion.LookRotation(front - along * Vector3.Dot(front, along), -along);
        }

        void Face()
        {
            float now = Time.time;
            foreach (var s in swimmers)
            {
                s.localRotation = Quaternion.Euler(5f * Mathf.Sin(now * 1.3f), 24f * Mathf.Sin(now * 0.9f) + 5f * Mathf.Sin(now * 9f), 0f);
                s.localPosition = new Vector3(0.014f * Mathf.Sin(now * 0.9f), 0.018f + 0.01f * Mathf.Sin(now * 1.7f), 0.01f);
            }
            foreach (var f in spinners) if (f != null) f.Rotate(0f, 620f * Time.deltaTime, 0f, Space.Self);
            for (int i = 0; i < flaps.Length; i++)
                if (flaps[i] != null) flaps[i].localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (14f + 16f * Mathf.Sin(now * 38f)));
            if (now > blinkAt + 0.13f) blinkAt = now + UnityEngine.Random.Range(1.2f, 4.5f);
            float open = now >= blinkAt ? 0.12f : spraying ? 0.72f : 1f; // squint while spraying
            foreach (var e in eyes)
                e.localScale = new Vector3(1f, Mathf.MoveTowards(e.localScale.y, open, Time.deltaTime * 14f), 1f);
            for (int i = 0; i < brows.Count; i++)
            {
                var p = brows[i].localPosition;
                p.y = browY[i] + wavePose * 0.014f - (spraying ? 0.009f : 0f);
                brows[i].localPosition = p;
            }
        }
    }
}
