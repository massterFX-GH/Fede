using Sotano6.AI;
using Sotano6.Escape;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Escondites con riesgo (modo escape): si te quedas mucho tiempo escondido con un payaso cerca, tarde o
    /// temprano va a revisar tu armario o debajo de tu cama. Cuando viene, aguanta la respiración.
    /// </summary>
    public partial class GameManager
    {
        float _hiddenFor, _sniffTimer;

        /// <summary>Un payaso viene a revisar el escondite donde estás (para el aviso en pantalla).</summary>
        public bool EscapeHideThreat { get; private set; }

        static float SniffAfter(Difficulty d) => d == Difficulty.Easy ? 30f : d == Difficulty.Hard ? 12f : 20f;

        void EscapeTickHiding()
        {
            EscapeHideThreat = false;
            var p = _player;
            if (p == null || !p.IsHidden || p.HiddenIn == null)
            {
                _hiddenFor = 0f;
                return;
            }
            _hiddenFor += Time.deltaTime;

            foreach (var c in _clowns)
                if (c != null && c.IsComingFor(p.HiddenIn)) EscapeHideThreat = true;
            if (EscapeHideThreat)
            {
                Haptics.Heartbeat(0.85f);
                return;
            }

            // Mucho rato escondido con un payaso rondando: te huele.
            _sniffTimer -= Time.deltaTime;
            if (_hiddenFor < SniffAfter(_escapeRun.Difficulty) || _sniffTimer > 0f) return;
            _sniffTimer = 8f;
            foreach (var c in _clowns)
            {
                if (c == null || c.AreaId != _escapeRun.Area) continue;
                if (c.Current != ClownBrain.State.Patrol && c.Current != ClownBrain.State.Search) continue;
                if (Vector3.Distance(c.transform.position, p.HiddenIn.transform.position) > 16f) continue;
                if (Random.value > 0.5f) continue;
                c.CheckLocker(p.HiddenIn);
                Captions.Show("Pasos que se acercan", c.transform.position + Vector3.up * 1.2f, 3f);
                break;
            }
        }
    }
}
