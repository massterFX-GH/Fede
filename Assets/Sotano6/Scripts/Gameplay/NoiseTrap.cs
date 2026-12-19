using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Trampas de ruido.
    /// Globos (Colorín): si pasas de pie, explotan; agachado pasas por debajo.
    /// Caja de música: una baldosa suelta la hace sonar; suena hasta que la cierras.
    /// Cascabeles (los deja el payaso): suenan si pasas de pie; agachado pasas despacito sin que suenen.
    /// Juguete chillón (los deja el payaso): suena si lo pisas, hay que rodearlo.
    /// </summary>
    public class NoiseTrap : Interactable
    {
        public enum Kind { Balloons, MusicBox, Bells, Toy }

        public Kind kind;
        public GameObject visual;
        public float triggerRadius = 0.9f;
        [Tooltip("Centro de la zona que activa la trampa (la baldosa). Vacío = este objeto.")]
        public Transform triggerCenter;
        [Tooltip("Sonido propio (vacío = el de siempre). Los juguetes de Bufo tocan la bocina.")]
        public string sound;

        bool _sprung;
        float _playing;
        float _emitTimer;
        AudioSource _src;

        void Awake() => _src = HorrorAudio.Make3DSource(gameObject, 25f);

        public override string Prompt => kind == Kind.MusicBox && _playing > 0f ? Loc.T("Cerrar la caja de música") : "";

        public override bool CanInteract(PlayerController player) => kind == Kind.MusicBox && _playing > 0f;

        public override void Interact(PlayerController player)
        {
            _playing = 0f;
            _src.Stop();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing) return;
            var player = gm.Player;

            if (!_sprung && player != null && !player.IsHidden)
            {
                var d = player.transform.position - (triggerCenter != null ? triggerCenter.position : transform.position);
                d.y = 0f;
                bool inside = d.magnitude < triggerRadius;
                bool avoided = (kind == Kind.Balloons || kind == Kind.Bells) && player.IsCrouching;
                if (inside && !avoided) Spring();
            }

            if (_playing > 0f)
            {
                _playing -= Time.deltaTime;
                _emitTimer -= Time.deltaTime;
                if (_emitTimer <= 0f)
                {
                    _emitTimer = 1f;
                    NoiseSystem.Emit(transform.position, 14f, this);
                }
                if (_playing <= 0f) _src.Stop();
            }
        }

        void Spring()
        {
            _sprung = true;
            if (kind == Kind.Balloons)
            {
                HorrorAudio.Play2D(HorrorAudio.Clip.Pop, 1f); // revienta junto al jugador: fuerte y en los dos oidos
                NoiseSystem.Emit(transform.position, 16f, this);
                GameUI.Toast(Loc.T("¡POP! Agáchate para pasar bajo los globos"));
                Captions.Show("Globo reventado", transform.position);
                if (visual != null) Destroy(visual);
            }
            else if (kind == Kind.Bells)
            {
                HorrorAudio.PlayOn(_src, "sfx_cascabeles", 1f);
                NoiseSystem.Emit(transform.position, 18f, this);
                GameUI.Toast(Loc.T("¡Cascabeles! Agachado pasas sin que suenen"));
                Captions.Show("Cascabeles", transform.position);
                Destroy(gameObject, 2.5f);
            }
            else if (kind == Kind.Toy)
            {
                HorrorAudio.PlayOn(_src, string.IsNullOrEmpty(sound) ? "sfx_trampa" : sound, 1f);
                NoiseSystem.Emit(transform.position, 14f, this);
                GameUI.Toast(Loc.T("¡Pisaste un juguete chillón! Fíjate dónde pisas"));
                Captions.Show("Juguete chillón", transform.position);
                if (visual != null) visual.transform.localScale = new Vector3(1.3f, 0.5f, 1.3f);
                Destroy(gameObject, 3f);
            }
            else
            {
                _src.clip = HorrorAudio.Get(HorrorAudio.Clip.MusicBox);
                _src.loop = true;
                _src.Play();
                _playing = 12f;
                GameUI.Toast(Loc.T("Pisaste una baldosa suelta: ¡cierra la caja de música!"));
                Captions.Show("Caja de música", transform.position, 6f);
            }
        }
    }
}
