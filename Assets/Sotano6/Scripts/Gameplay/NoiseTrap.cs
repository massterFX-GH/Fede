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
    /// </summary>
    public class NoiseTrap : Interactable
    {
        public enum Kind { Balloons, MusicBox }

        public Kind kind;
        public GameObject visual;
        public float triggerRadius = 0.9f;
        [Tooltip("Centro de la zona que activa la trampa (la baldosa). Vacío = este objeto.")]
        public Transform triggerCenter;

        bool _sprung;
        float _playing;
        float _emitTimer;
        AudioSource _src;

        void Awake() => _src = HorrorAudio.Make3DSource(gameObject, 25f);

        public override string Prompt => kind == Kind.MusicBox && _playing > 0f ? "Cerrar la caja de música" : "";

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
                bool avoided = kind == Kind.Balloons && player.IsCrouching;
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
                HorrorAudio.PlayOn(_src, HorrorAudio.Clip.Pop, 1f);
                NoiseSystem.Emit(transform.position, 16f, this);
                GameUI.Toast("¡POP! Agáchate para pasar bajo los globos");
                if (visual != null) Destroy(visual);
            }
            else
            {
                _src.clip = HorrorAudio.Get(HorrorAudio.Clip.MusicBox);
                _src.loop = true;
                _src.Play();
                _playing = 12f;
                GameUI.Toast("Pisaste una baldosa suelta: ¡cierra la caja de música!");
            }
        }
    }
}
