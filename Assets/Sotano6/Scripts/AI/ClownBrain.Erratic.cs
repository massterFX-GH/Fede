using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Personalidad de los payasos finales (18 dic, pedido del usuario: "en todos incluye el comportamiento errático"):
    /// - Arranques erráticos: de vez en cuando se sacude (toma Erratic_move), se frena y se lanza a tirones.
    ///   Bufo, el espasmódico, los tiene muy seguido y también mientras te persigue (ahí solo frena: nunca pasa su tope).
    /// - Los muy altos (Mini Mini, 2.45 m) se agachan al pasar bajo un dintel, con la pose de acecho.
    /// </summary>
    public partial class ClownBrain
    {
        float _erraticNext = -1f;
        float _erraticUntil;
        float _erraticSeed;
        float _stoop;
        float _stoopHold;

        bool ErraticNow => Time.time < _erraticUntil;

        void TickErratic()
        {
            if (profile == null || profile.erraticEvery <= 0f) return;
            if (_erraticNext < 0f)
            {
                _erraticNext = Time.time + profile.erraticEvery * Random.Range(0.3f, 1f);
                _erraticSeed = Random.value * 100f;
            }
            bool allowed = Current == State.Patrol || Current == State.Search || Current == State.Suspicious || Current == State.Travel ||
                           (profile.erraticInChase && Current == State.Chase);
            if (!allowed) _erraticUntil = 0f;
            else if (!ErraticNow && Time.time >= _erraticNext)
            {
                _erraticUntil = Time.time + Random.Range(1.6f, 3.2f);
                _erraticNext = _erraticUntil + profile.erraticEvery * Random.Range(0.6f, 1.4f);
            }
            if (_animCache != null) _animCache.Erratic = ErraticNow;
        }

        /// <summary>Multiplicador de velocidad durante un arranque errático: frenones y tirones.</summary>
        float ErraticSpeedMul()
        {
            if (!ErraticNow) return 1f;
            float n = Mathf.PerlinNoise(_erraticSeed, Time.time * 3.5f);
            float mul = n < 0.38f ? 0.08f : Mathf.Lerp(0.6f, 1.9f, (n - 0.38f) / 0.62f);
            // Persiguiendo nunca más rápido de lo normal (pedido del usuario: corriendo no te alcanzan).
            return Current == State.Chase ? Mathf.Min(mul, 1f) : mul;
        }

        /// <summary>Payasos más altos que las puertas: se agachan cuando tienen un dintel encima o enfrente.</summary>
        void TickStoop()
        {
            if (_animCache == null || profile == null) return;
            float tall = profile.modelHeight * profile.scale;
            if (tall < 2.15f) return;
            bool low = false;
            var fwd = transform.forward;
            for (int i = 0; i < 3 && !low; i++)
            {
                var from = transform.position + fwd * (i * 0.45f) + Vector3.up * 1.2f;
                if (Physics.Raycast(from, Vector3.up, out var hit, tall - 1.1f, ~0, QueryTriggerInteraction.Ignore) &&
                    !hit.collider.transform.IsChildOf(transform))
                    low = true;
            }
            if (low) _stoopHold = 0.5f;
            else _stoopHold -= Time.deltaTime;
            _stoop = Mathf.MoveTowards(_stoop, _stoopHold > 0f ? 1f : 0f, Time.deltaTime * 4f);
            _animCache.Stoop = _stoop;
        }
    }
}
