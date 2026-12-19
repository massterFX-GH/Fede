using System.Collections;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Personalidad de los payasos finales (pedido del usuario, 19 dic): cada uno se oye, asusta y caza distinto,
    /// así que cambia la forma de jugar.
    /// - Bufo: lleva cascabeles. Se le oye venir y, si dejan de sonar cerca, está quieto acechando. Al verte toca
    ///   la bocina. Si te pierde, hace una rabieta (golpes) y luego busca más rápido.
    /// - Mini Mini: gigante en zancos. Sus pisadas retumban y se sienten (vibración) aunque esté en otro piso.
    ///   Imita la voz de un amigo desde otro lado para atraerte.
    /// - Roxy: se le oye una cajita de música cuando anda en tu piso. Al verte te apaga la linterna un momento.
    /// Además, todo lo que suena desde otra zona se oye apagado, como a través del techo o del piso.
    /// </summary>
    public partial class ClownBrain
    {
        float _personaTimer;
        float _stompTimer;
        float _rageUntil;
        float _rageSearchBoost;
        State _prevState;
        AudioLowPassFilter _feetMuffle;
        bool _muffled;

        string PersonaId => profile != null ? profile.id : "";
        public bool IsBufo => PersonaId == "Bufo";
        public bool IsMiniMini => PersonaId == "MiniMini";
        public bool IsRoxy => PersonaId == "Roxy";

        /// <summary>Búsqueda más rápida tras la rabieta de Bufo (multiplica la velocidad al buscar).</summary>
        float RageSpeedMul => Time.time < _rageSearchBoost ? 1.35f : 1f;

        void InitPersonality()
        {
            _personaTimer = Random.Range(3f, 7f);
            _prevState = Current;
            // Se oye desde el piso de arriba o de abajo (3.4 m por piso), pero apagado: ver TickMuffle.
            if (_feet != null) { _feet.maxDistance = IsMiniMini ? 26f : 22f; _feetMuffle = _feet.gameObject.AddComponent<AudioLowPassFilter>(); }
            if (_voice != null) _voice.maxDistance = 26f;
            // Un solo filtro por objeto: _feet y _voice viven en el mismo GameObject, así que el filtro apaga a los dos.
            if (_feetMuffle != null) _feetMuffle.cutoffFrequency = 22000f;
        }

        void TickPersonality()
        {
            if (profile == null || _player == null) return;
            TickMuffle();
            OnStateChanged();

            bool moving = Current == State.Chase || Current == State.Patrol || Current == State.Search || Current == State.Suspicious ||
                          Current == State.Travel;
            float dist = Vector3.Distance(transform.position, _player.transform.position);

            if (IsBufo) TickBufo(moving, dist);
            else if (IsMiniMini) TickMiniMini(moving, dist);
            else if (IsRoxy) TickRoxy(dist);
        }

        /// <summary>Lo que viene de otra zona (otro piso) se oye apagado y más bajo; en tu zona, claro.</summary>
        void TickMuffle()
        {
            if (_feetMuffle == null) return;
            bool muffle = ElsewhereInHouse || Crossing;
            float target = muffle ? 650f : 22000f;
            _feetMuffle.cutoffFrequency = Mathf.Lerp(_feetMuffle.cutoffFrequency, target, Time.deltaTime * 4f);
            if (muffle != _muffled)
            {
                _muffled = muffle;
                _feetMuffle.lowpassResonanceQ = muffle ? 1.4f : 1f;
            }
        }

        void OnStateChanged()
        {
            if (Current == _prevState) return;
            var was = _prevState;
            _prevState = Current;
            // Bufo te perdió: rabieta (golpes y bocinazo) y después busca más rápido.
            if (IsBufo && was == State.Chase && Current == State.Search && !ElsewhereInHouse)
            {
                _rageUntil = Time.time + 2.2f;
                _rageSearchBoost = Time.time + 14f;
                StartCoroutine(BufoTantrum());
            }
        }

        IEnumerator BufoTantrum()
        {
            HorrorAudio.PlayOn(_voice, "sfx_bocina_payaso", 0.7f);
            Caption("Bufo hace una rabieta", 26f, 2.5f);
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(Random.Range(0.35f, 0.6f));
                HorrorAudio.PlayOn(_voice, i == 1 ? "sfx_objeto_cae" : "sfx_tabla_suelo", 0.9f);
                if (_player != null && Vector3.Distance(transform.position, _player.transform.position) < 9f) Haptics.Pulse(0.3f, 60);
            }
        }

        /// <summary>Bufo está en plena rabieta: se queda en su lugar golpeando.</summary>
        bool Raging => Time.time < _rageUntil;

        void TickBufo(bool moving, float dist)
        {
            // Cascabeles mientras camina: se le oye venir. Si dejan de sonar cerca, está quieto (acechando).
            if (!moving || Current == State.Stalk) return;
            _personaTimer -= Time.deltaTime;
            if (_personaTimer > 0f) return;
            _personaTimer = Current == State.Chase ? Random.Range(1.2f, 2.2f) : Random.Range(3f, 6f);
            HorrorAudio.PlayOn(_voice, "sfx_cascabeles", Current == State.Chase ? 0.75f : 0.45f);
            Caption("Cascabeles", 18f, 1.5f);
        }

        void TickMiniMini(bool moving, float dist)
        {
            // Pisadas que retumban: se oyen y se sienten aunque esté arriba o abajo.
            if (moving && dist < 16f)
            {
                _stompTimer -= Time.deltaTime;
                if (_stompTimer <= 0f)
                {
                    _stompTimer = Current == State.Chase && _fastChase ? 0.55f : 0.95f;
                    HorrorAudio.PlayOn(_voice, "sfx_tabla_suelo", ElsewhereInHouse ? 0.5f : 0.3f);
                    float near = 1f - dist / 16f;
                    if (near > 0.35f) Haptics.Pulse(0.5f, Mathf.RoundToInt(Mathf.Lerp(25f, 70f, near)));
                    if (ElsewhereInHouse && dist < 9f)
                        Captions.Show(transform.position.y > _player.transform.position.y ? "Pisadas pesadas arriba" : "Pisadas pesadas abajo", null, 1.2f);
                }
            }
        }

        void TickRoxy(float dist)
        {
            // Cajita de música cuando anda en tu piso y no te persigue: avisa que está cerca.
            if (Current == State.Chase || !SameAreaAsPlayer) return;
            _personaTimer -= Time.deltaTime;
            if (_personaTimer > 0f) return;
            _personaTimer = Random.Range(20f, 34f);
            HorrorAudio.PlayOn(_voice, "sfx_caja_musical", 0.55f);
            Caption("Una cajita de música", 24f, 3f);
        }

        /// <summary>El sonido con que cada uno te descubre (antes era la bocina para todos).</summary>
        void PersonalSpottedSound()
        {
            if (IsRoxy)
            {
                HorrorAudio.Play2D("sfx_payaso_susurro", 1f);
                Caption("Roxy te encontró", 40f, 3f);
                StartCoroutine(RoxyKillsFlashlight());
            }
            else if (IsMiniMini)
            {
                HorrorAudio.Play2D("sfx_tabla_suelo", 1f);
                HorrorAudio.Play2D("sfx_payaso_atrapa", 0.45f);
                Caption("¡Mini Mini te vio!", 40f, 3f);
                Haptics.Pulse(0.2f, 180);
            }
            else
            {
                HorrorAudio.Play2D("sfx_bocina_payaso", 0.9f);
                Caption("¡Bocina! Te vio", 40f, 3f);
                Haptics.Pulse(0.2f, 120);
            }
        }

        /// <summary>Roxy te apaga la linterna con la mente: parpadea y se apaga un momento.</summary>
        IEnumerator RoxyKillsFlashlight()
        {
            var light = _player != null ? _player.Flashlight : null;
            if (light == null || !light.enabled) yield break;
            Haptics.Pulse(0.2f, 90);
            for (int i = 0; i < 5; i++)
            {
                if (light == null) yield break;
                light.enabled = i % 2 == 1;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.12f));
            }
            if (light == null) yield break;
            light.enabled = false;
            GameUI.Toast(Loc.T("Roxy te apagó la linterna"));
            yield return new WaitForSeconds(1.4f);
            if (light != null) light.enabled = true;
        }
    }
}
