using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Audio
{
    /// <summary>
    /// Sonidos de terror generados por código (zumbido, latido, risa, pasos, globo, caja de música, voz imitada,
    /// golpe de susto). Sirven hasta que haya audio real: si existe un AudioClip en Resources/Sotano6/Audio/&lt;Clip&gt;,
    /// se usa ese en su lugar.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class HorrorAudio
    {
        public enum Clip { Drone, Heartbeat, Laugh, Step, Pop, MusicBox, Mimic, Stinger, Generator, Alarm, Candle, Blackout }

        const int Rate = 22050;
        static Dictionary<Clip, AudioClip> _clips;
        static AudioSource _ui;

        public static AudioClip Get(Clip c)
        {
            if (_clips == null) _clips = new Dictionary<Clip, AudioClip>();
            if (_clips.TryGetValue(c, out var clip) && clip != null) return clip;
            clip = Resources.Load<AudioClip>("Sotano6/Audio/" + c) ?? Generate(c);
            _clips[c] = clip;
            return clip;
        }

        /// <summary>Fuente 3D para un payaso u objeto.</summary>
        public static AudioSource Make3DSource(GameObject go, float maxDistance)
        {
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1.5f;
            s.maxDistance = maxDistance;
            s.playOnAwake = false;
            s.dopplerLevel = 0f;
            return s;
        }

        public static void PlayOn(AudioSource s, Clip c, float volume)
        {
            if (s == null) return;
            s.pitch = Random.Range(0.92f, 1.08f);
            s.PlayOneShot(Get(c), volume);
        }

        /// <summary>Sonido en un punto del mundo.</summary>
        public static void PlayAt(Clip c, Vector3 pos, float volume = 1f, float maxDistance = 25f)
        {
            var go = new GameObject("Sfx_" + c);
            go.transform.position = pos;
            var s = Make3DSource(go, maxDistance);
            s.PlayOneShot(Get(c), volume);
            Object.Destroy(go, Get(c).length + 0.2f);
        }

        /// <summary>Sonido de interfaz, sin posición.</summary>
        public static void Play2D(Clip c, float volume = 1f)
        {
            if (_ui == null)
            {
                var go = new GameObject("Sfx_UI");
                Object.DontDestroyOnLoad(go);
                _ui = go.AddComponent<AudioSource>();
                _ui.spatialBlend = 0f;
                _ui.ignoreListenerPause = true;
            }
            _ui.PlayOneShot(Get(c), volume);
        }

        // ---------- Síntesis ----------

        static AudioClip Generate(Clip c)
        {
            switch (c)
            {
                case Clip.Drone: return Make("drone", 6f, Drone, loop: true);
                case Clip.Heartbeat: return Make("heartbeat", 0.9f, Heartbeat);
                case Clip.Laugh: return Make("laugh", 1.6f, Laugh);
                case Clip.Step: return Make("step", 0.18f, Step);
                case Clip.Pop: return Make("pop", 0.35f, Pop);
                case Clip.MusicBox: return Make("musicbox", 3.2f, MusicBox);
                case Clip.Mimic: return Make("mimic", 1.4f, Mimic);
                case Clip.Stinger: return Make("stinger", 1.6f, Stinger);
                case Clip.Generator: return Make("generator", 0.8f, GeneratorSnd);
                case Clip.Alarm: return Make("alarm", 1.2f, Alarm);
                case Clip.Candle: return Make("candle", 0.6f, CandleSnd);
                default: return Make("blackout", 1.4f, BlackoutSnd);
            }
        }

        delegate float Synth(float t, float dur, System.Random r);

        static AudioClip Make(string name, float seconds, Synth f, bool loop = false)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var r = new System.Random(name.GetHashCode());
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, seconds, r), -1f, 1f);
            if (loop)
            {
                // Funde el final con el principio para que el bucle no haga clic.
                int fade = Rate / 4;
                for (int i = 0; i < fade; i++)
                {
                    float k = i / (float)fade;
                    data[i] = data[i] * k + data[n - fade + i] * (1f - k);
                }
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(System.Random r) => (float)r.NextDouble() * 2f - 1f;
        static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        static float _lp;
        static float Drone(float t, float d, System.Random r)
        {
            _lp += (Noise(r) - _lp) * 0.02f;
            return 0.25f * Sin(55f, t) * (0.6f + 0.4f * Sin(0.17f, t)) + 0.12f * Sin(82.4f, t) + 0.35f * _lp;
        }

        static float Heartbeat(float t, float d, System.Random r)
        {
            float a = Env(t, 0.01f, 0.07f) * Sin(48f, t);
            float t2 = t - 0.28f;
            float b = t2 > 0 ? Env(t2, 0.01f, 0.09f) * Sin(42f, t2) * 0.8f : 0f;
            return (a + b) * 0.9f;
        }

        static float Laugh(float t, float d, System.Random r)
        {
            // "Ja ja ja" agudo y desafinado.
            float syll = (t * 7f) % 1f;
            float env = syll < 0.6f ? Mathf.Sin(syll / 0.6f * Mathf.PI) : 0f;
            float pitch = 420f + 120f * Mathf.Sin(t * 3f) - t * 60f;
            float voice = Sin(pitch, t) + 0.5f * Sin(pitch * 2.01f, t) + 0.3f * Sin(pitch * 3.03f, t);
            return env * voice * 0.3f * (1f - t / d * 0.5f) + Noise(r) * 0.03f * env;
        }

        static float Step(float t, float d, System.Random r) => Noise(r) * Env(t, 0.003f, 0.03f) * 0.6f + Sin(70f, t) * Env(t, 0.003f, 0.05f) * 0.5f;

        static float Pop(float t, float d, System.Random r) => Noise(r) * Env(t, 0.001f, 0.04f) + Sin(180f, t) * Env(t, 0.001f, 0.08f) * 0.5f;

        static readonly float[] Melody = { 784f, 659f, 523f, 659f, 784f, 1046f, 988f, 784f, 659f, 587f, 523f, 494f };
        static float MusicBox(float t, float d, System.Random r)
        {
            float step = 0.26f;
            int i = Mathf.FloorToInt(t / step) % Melody.Length;
            float lt = t % step;
            float detune = 1f + 0.01f * Mathf.Sin(t * 1.3f);
            return (Sin(Melody[i] * detune, lt) + 0.3f * Sin(Melody[i] * 2f * detune, lt)) * Env(lt, 0.002f, 0.12f) * 0.35f;
        }

        static float Mimic(float t, float d, System.Random r)
        {
            // Una voz que llama "¡Fe-de!" pero suena mal: dos sílabas con formantes que se deforman.
            float s1 = t < 0.45f ? Mathf.Sin(t / 0.45f * Mathf.PI) : 0f;
            float t2 = t - 0.55f;
            float s2 = t2 > 0 && t2 < 0.7f ? Mathf.Sin(t2 / 0.7f * Mathf.PI) : 0f;
            float f0 = t < 0.5f ? 240f : 200f - t2 * 80f;
            float formant = Sin(f0, t) * (0.6f + 0.4f * Sin(f0 * (t < 0.5f ? 2.2f : 3.1f), t));
            return (s1 + s2) * formant * 0.35f + Noise(r) * 0.02f;
        }

        static float Stinger(float t, float d, System.Random r)
        {
            float env = Env(t, 0.005f, 0.5f);
            float screech = Sin(900f + 600f * Mathf.Sin(t * 37f), t) + 0.6f * Sin(1240f + 300f * Mathf.Sin(t * 53f), t);
            return (screech * 0.35f + Noise(r) * 0.5f) * env + Sin(40f, t) * Env(t, 0.005f, 0.6f) * 0.6f;
        }

        static float GeneratorSnd(float t, float d, System.Random r)
        {
            float chug = 0.5f + 0.5f * Mathf.Sign(Sin(12f, t));
            return (Noise(r) * 0.4f + Sin(60f, t) * 0.6f) * chug * Env(t, 0.05f, 0.5f);
        }

        static float Alarm(float t, float d, System.Random r) => Mathf.Sign(Sin(t % 0.4f < 0.2f ? 880f : 660f, t)) * 0.18f;

        static float CandleSnd(float t, float d, System.Random r) => Noise(r) * Env(t, 0.02f, 0.15f) * 0.3f;

        static float BlackoutSnd(float t, float d, System.Random r)
        {
            float hz = Mathf.Lerp(120f, 20f, t / d);
            return (Sin(hz, t) * 0.6f + Noise(r) * 0.15f) * (1f - t / d);
        }
    }
}
