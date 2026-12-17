using Sotano6.AI;
using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Audio
{
    /// <summary>
    /// Música y ambiente según el momento del juego, con fundido entre pistas:
    /// menú, exploración, persecución (cuando un payaso te persigue), backrooms, victoria y atrapado.
    /// El ambiente cambia con la zona de la casa (casa de noche, jardín, búnker, backrooms).
    /// En la persecución, entre más cerca está el payaso, la música se acelera y sube, y entra una respiración agitada.
    /// Se crea solo al arrancar el juego; no hace falta ponerlo en la escena.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        [Range(0f, 1f)] public float musicVolume = 0.45f;
        [Range(0f, 1f)] public float ambienceVolume = 0.5f;
        public float fadeSeconds = 1.5f;
        [Tooltip("Segundos que sigue la música de persecución después de perderte.")]
        public float chaseHold = 5f;
        [Tooltip("Cuánto se acelera la música de persecución con el payaso encima (0.12 = 12 %).")]
        public float chaseSpeedUp = 0.12f;
        [Range(0f, 1f)] public float stressVolume = 0.55f;

        AudioSource[] _music;
        AudioSource[] _amb;
        int _musicCur, _ambCur;
        string _musicName, _ambName;
        float _musicTarget = 1f;
        float _chaseUntil = -1f;
        float _tick;
        float _intensity;
        AudioSource _stress;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<MusicDirector>() != null) return;
            var go = new GameObject("Sotano6_Musica");
            DontDestroyOnLoad(go);
            go.AddComponent<MusicDirector>();
        }

        void Awake()
        {
            _music = new[] { Source(true), Source(true) };
            _amb = new[] { Source(true), Source(true) };
            _stress = Source(true);
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.spatialBlend = 0f;
            s.loop = loop;
            s.playOnAwake = false;
            s.volume = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        void Update()
        {
            _tick -= Time.unscaledDeltaTime;
            if (_tick <= 0f)
            {
                _tick = 0.25f;
                Decide(out var music, out var musicLoop, out var musicLevel, out var amb);
                SwitchMusic(music, musicLoop);
                _musicTarget = musicLevel;
                SwitchAmbience(amb);
            }
            TickIntensity();
            Fade(_music, _musicCur, musicVolume * _musicTarget);
            Fade(_amb, _ambCur, ambienceVolume);
        }

        /// <summary>Entre más cerca el payaso que persigue: música más rápida y fuerte, y respiración agitada.</summary>
        void TickIntensity()
        {
            var gm = GameManager.Instance;
            float target = gm != null ? gm.ChaseIntensity : 0f;
            _intensity = Mathf.MoveTowards(_intensity, target, Time.unscaledDeltaTime * (target > _intensity ? 1.5f : 0.4f));

            bool chaseMusic = _musicName == "mus_persecucion";
            float pitch = chaseMusic ? 1f + chaseSpeedUp * _intensity : 1f;
            var cur = _music[_musicCur];
            cur.pitch = Mathf.MoveTowards(cur.pitch, pitch, Time.unscaledDeltaTime * 0.2f);
            if (chaseMusic) _musicTarget = 1.1f + 0.5f * _intensity;

            float stress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, _intensity)) * stressVolume;
            if (stress > 0.01f && !_stress.isPlaying)
            {
                _stress.clip = HorrorAudio.File("sfx_respiracion_miedo");
                if (_stress.clip != null) _stress.Play();
            }
            _stress.volume = Mathf.MoveTowards(_stress.volume, stress, Time.unscaledDeltaTime * 0.8f);
            _stress.pitch = 1f + 0.1f * _intensity;
            if (stress <= 0.01f && _stress.volume <= 0.01f && _stress.isPlaying) _stress.Stop();
        }

        void Decide(out string music, out bool loop, out float level, out string amb)
        {
            music = null; amb = null; loop = true; level = 1f;
            var gm = GameManager.Instance;
            if (gm == null) return;

            string scenario = gm.EscapeArea != null ? gm.EscapeArea.ScenarioId : null;
            amb = AmbienceFor(scenario, gm);

            switch (gm.State)
            {
                case GameManager.GameState.Menu:
                    music = "mus_menu";
                    amb = null;
                    return;
                case GameManager.GameState.GameOver:
                    loop = false;
                    music = gm.Escape != null && gm.Escape.Won ? "mus_escape_ganado" : "mus_game_over";
                    return;
            }

            bool chase = false;
            foreach (var c in gm.Clowns)
                if (c != null && c.Current == ClownBrain.State.Chase) chase = true;
            if (chase) _chaseUntil = Time.time + chaseHold;

            if (Time.time < _chaseUntil)
            {
                music = "mus_persecucion";
                level = 1.3f;
            }
            else if (scenario == "backrooms" || scenario == "piscinas")
            {
                music = "mus_backrooms";
                level = 0.8f;
            }
            else
            {
                music = "mus_exploracion";
                level = 0.7f;
            }
        }

        static string AmbienceFor(string scenario, GameManager gm)
        {
            switch (scenario)
            {
                case "fede_baja":
                case "fede_alta": return "amb_casa_noche";
                case "fede_patio":
                case "fede_azotea": return "amb_jardin_noche";
                case "fede_sotano": return "amb_bunker";
                case "backrooms":
                case "piscinas": return "amb_backrooms";
            }
            if (gm.IsPrologue) return "amb_casa_noche";
            return "amb_sotano";
        }

        void SwitchMusic(string name, bool loop)
        {
            if (name == _musicName) return;
            _musicName = name;
            _musicCur = 1 - _musicCur;
            _music[_musicCur].pitch = 1f;
            Begin(_music[_musicCur], name, loop);
        }

        void SwitchAmbience(string name)
        {
            if (name == _ambName) return;
            _ambName = name;
            _ambCur = 1 - _ambCur;
            Begin(_amb[_ambCur], name, true);
        }

        static void Begin(AudioSource s, string name, bool loop)
        {
            var clip = HorrorAudio.File(name);
            s.Stop();
            s.clip = clip;
            s.loop = loop;
            s.volume = 0f;
            if (clip != null) s.Play();
        }

        void Fade(AudioSource[] pair, int cur, float target)
        {
            float step = Time.unscaledDeltaTime / Mathf.Max(0.05f, fadeSeconds);
            for (int i = 0; i < pair.Length; i++)
            {
                var s = pair[i];
                float t = i == cur && s.clip != null ? target : 0f;
                s.volume = Mathf.MoveTowards(s.volume, t, step * Mathf.Max(target, 0.3f));
                if (i != cur && s.isPlaying && s.volume <= 0.001f) s.Stop();
            }
        }
    }
}
