using System;
using UnityEngine;

namespace OrbitalJanitors
{
    /// <summary>
    /// The secret in one room: something to pick up, something to put right in up to three steps, or
    /// something that wants a wash. CrewState says how far along it is; this shows it.
    /// </summary>
    public class SecretSpot : MonoBehaviour
    {
        [Serializable] public struct Move { public Transform what; public Vector3 slide, turn; }

        public int index;
        [Tooltip("One per step.")]
        public Interactable[] uses = new Interactable[0];
        [Tooltip("Steps come one after another, rather than in any order.")]
        public bool inOrder;
        [Tooltip("Gone once it's found.")]
        public GameObject prize;
        [Tooltip("What moves when each step is done.")]
        public Move[] moves = new Move[0];
        [Tooltip("What stops when each step is done.")]
        public ParticleSystem[] drips = new ParticleSystem[0];
        [Tooltip("Plays a different tune for each step.")]
        public AudioSource music;
        [Tooltip("Dings for each step.")]
        public Transform bell;
        [Tooltip("Found by washing this.")]
        public DirtMaskSurface wash;

        int steps = -1;
        Vector3[] restAt;
        Quaternion[] restTurn;
        float glint, musicEnds, nextDrip;

        void Awake()
        {
            restAt = Array.ConvertAll(moves, m => m.what.localPosition);
            restTurn = Array.ConvertAll(moves, m => m.what.localRotation);
            glint = UnityEngine.Random.Range(1f, 4f);
        }

        public void Show(int done, bool found, bool instantly)
        {
            if (music != null && !instantly && steps >= 0)
                for (int i = 0; i < 3; i++)
                    if ((done & ~steps & (1 << i)) != 0)
                    {
                        music.clip = ProceduralAudio.LiftMusic;
                        music.pitch = i == 0 ? 1f : i == 1 ? 0.75f : 1.33f;
                        music.time = 0f;
                        music.Play();
                        musicEnds = Time.time + 14f;
                    }
            if (bell != null && !instantly && steps >= 0 && done != steps && JuiceDirector.Instance != null)
                JuiceDirector.Instance.PlayAt(ProceduralAudio.Ding, bell.position, 0.9f, 1.34f, 0.8f);
            steps = done;
            for (int i = 0; i < uses.Length; i++)
            {
                bool ready = !inOrder || (done & ((1 << i) - 1)) == (1 << i) - 1;
                uses[i].gameObject.SetActive(!found && ready && (done & (1 << i)) == 0);
            }
            if (prize != null) prize.SetActive(!found);
            for (int i = 0; i < drips.Length; i++)
            {
                var e = drips[i].emission;
                e.enabled = (done & (1 << i)) == 0;
            }
            if (instantly) for (int i = 0; i < moves.Length; i++) Place(i, 1000f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < moves.Length; i++) Place(i, dt);
            if (music != null && music.isPlaying)
            {
                music.volume = 0.7f * Mathf.Clamp01((musicEnds - Time.time) * 0.5f);
                if (Time.time > musicEnds) music.Stop();
            }

            if (drips.Length > 0 && Time.time > nextDrip) // you hear a drip before you see it
            {
                nextDrip = Time.time + UnityEngine.Random.Range(0.35f, 0.8f);
                int i = UnityEngine.Random.Range(0, drips.Length);
                if (drips[i].emission.enabled && JuiceDirector.Instance != null)
                    JuiceDirector.Instance.PlayAt(ProceduralAudio.Blip, drips[i].transform.position, 0.22f, UnityEngine.Random.Range(1.7f, 2.3f));
            }

            // Things you can pick up catch the light now and then
            if (prize == null || !prize.activeInHierarchy || JanitorPlayer.Local == null) return;
            glint -= dt;
            if (glint > 0f) return;
            glint = UnityEngine.Random.Range(2.5f, 4.5f);
            if ((JanitorPlayer.Local.transform.position - prize.transform.position).sqrMagnitude < 64f && JuiceDirector.Instance != null)
                JuiceDirector.Instance.Glint(prize.transform.position + Vector3.up * 0.12f);
        }

        void Place(int i, float dt)
        {
            bool moved = steps >= 0 && (steps & (1 << i)) != 0;
            var t = moves[i].what;
            t.localPosition = Vector3.MoveTowards(t.localPosition, restAt[i] + (moved ? moves[i].slide : Vector3.zero), 1.2f * dt);
            t.localRotation = Quaternion.RotateTowards(t.localRotation, restTurn[i] * Quaternion.Euler(moved ? moves[i].turn : Vector3.zero), 220f * dt);
        }
    }
}
