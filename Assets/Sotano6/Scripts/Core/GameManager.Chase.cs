using Sotano6.AI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Datos de la persecución para la música, el ambiente y la interfaz.
    /// </summary>
    public partial class GameManager
    {
        /// <summary>
        /// Un payaso acaba de ver al jugador (el momento del golpe estridente). El nombre está en clown.profile.displayName.
        /// Quien se suscriba tiene que desuscribirse en su OnDisable.
        /// </summary>
        public event System.Action<ClownBrain> ClownSpotted;

        public void NotifyClownSpotted(ClownBrain clown) => ClownSpotted?.Invoke(clown);

        /// <summary>
        /// Qué tan intensa está la persecución, de 0 (nadie te persigue) a 1 (lo tienes encima).
        /// Sube entre más cerca está el payaso que te persigue.
        /// </summary>
        public float ChaseIntensity
        {
            get
            {
                if (State != GameState.Playing || _player == null) return 0f;
                float best = 0f;
                var p = _player.transform.position;
                foreach (var c in _clowns)
                {
                    if (c == null || c.Current != ClownBrain.State.Chase) continue;
                    float d = Vector3.Distance(c.transform.position, p);
                    best = Mathf.Max(best, 0.15f + 0.85f * (1f - Mathf.Clamp01((d - 2f) / 18f)));
                }
                return best;
            }
        }
    }
}
