using System.Collections.Generic;
using UnityEngine;

namespace Sotano6.Audio
{
    /// <summary>
    /// Audio real del juego (ElevenLabs), por nombre de archivo:
    /// Resources/Sotano6/Audio/sfx, /ambientes y /musica (p. ej. "sfx_puerta_abrir", "amb_sotano", "mus_menu").
    /// Si un archivo no está, no suena nada (o se usa el sonido generado, en el caso de los <see cref="Clip"/>).
    /// </summary>
    public static partial class HorrorAudio
    {
        // Sin "static readonly" con inicializador: el generador de AutoStaticsCleanup no lo admite.
        const string Folders = "sfx/|ambientes/|musica/";
        static Dictionary<string, AudioClip> _files;

        /// <summary>Archivo de audio por nombre, o null si no existe.</summary>
        public static AudioClip File(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_files == null) _files = new Dictionary<string, AudioClip>();
            if (_files.TryGetValue(name, out var clip)) return clip;
            foreach (var f in Folders.Split('|'))
            {
                clip = Resources.Load<AudioClip>("Sotano6/Audio/" + f + name);
                if (clip != null) break;
            }
            _files[name] = clip;
            return clip;
        }

        /// <summary>Archivo que sustituye a cada sonido generado (null = se queda el generado).</summary>
        static string FileFor(Clip c)
        {
            switch (c)
            {
                case Clip.Laugh: return "sfx_payaso_risa_cerca";
                case Clip.Step: return "sfx_paso_madera";
                case Clip.Pop: return "sfx_globo_explota";
                case Clip.MusicBox: return "sfx_caja_musical";
                case Clip.Mimic: return "sfx_payaso_susurro";
                case Clip.Stinger: return "sfx_payaso_atrapa";
                case Clip.Blackout: return "sfx_apagon";
                default: return null;
            }
        }

        /// <summary>Paso del jugador según el piso de la zona donde está.</summary>
        public static string StepFile()
        {
            var gm = Core.GameManager.Instance;
            var area = gm != null ? gm.EscapeArea : null;
            if (area == null) return "sfx_paso_concreto";
            switch (area.ScenarioId)
            {
                case "fede_patio":
                case "fede_azotea": return "sfx_paso_pasto";
                case "fede_alta": return "sfx_paso_alfombra";
                case "fede_baja": return "sfx_paso_madera";
                default: return "sfx_paso_concreto";
            }
        }

        public static void Play2D(string name, float volume = 1f)
        {
            var clip = File(name);
            if (clip == null) return;
            EnsureUi();
            _ui.PlayOneShot(clip, volume);
        }

        public static void PlayAt(string name, Vector3 pos, float volume = 1f, float maxDistance = 25f)
        {
            var clip = File(name);
            if (clip == null) return;
            var go = new GameObject("Sfx_" + name);
            go.transform.position = pos;
            var s = Make3DSource(go, maxDistance);
            s.pitch = Random.Range(0.95f, 1.05f);
            s.PlayOneShot(clip, volume);
            Object.Destroy(go, clip.length + 0.2f);
        }

        public static void PlayOn(AudioSource s, string name, float volume)
        {
            var clip = File(name);
            if (s == null || clip == null) return;
            s.pitch = Random.Range(0.94f, 1.06f);
            s.PlayOneShot(clip, volume);
        }

        static void EnsureUi()
        {
            if (_ui != null) return;
            var go = new GameObject("Sfx_UI");
            Object.DontDestroyOnLoad(go);
            _ui = go.AddComponent<AudioSource>();
            _ui.spatialBlend = 0f;
            _ui.ignoreListenerPause = true;
        }
    }
}
