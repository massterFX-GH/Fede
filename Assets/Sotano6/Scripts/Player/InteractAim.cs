using Sotano6.Gameplay;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Player
{
    /// <summary>
    /// Ayuda para apuntar al usar cosas: no hace falta mirar el objeto exacto. Busca lo que se puede usar
    /// cerca de la línea de la mirada (o del punto que tocaste en el teléfono) y elige lo más centrado,
    /// siempre que no haya una pared en medio.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class InteractAim
    {
        /// <summary>Alcance mínimo para usar cosas, en metros.</summary>
        public const float MinRange = 3.3f;
        /// <summary>Qué tan lejos de la mira puede estar algo (grados).</summary>
        public const float ConeDegrees = 24f;

        static Collider[] _buffer;

        public static Interactable Find(Ray ray, float range)
        {
            range = Mathf.Max(range, MinRange);

            // 1) Lo que está justo en la mira.
            if (RaycastIgnoringPlayer(ray, range, QueryTriggerInteraction.Collide, out var hit))
            {
                var direct = hit.collider.GetComponentInParent<Interactable>();
                if (direct != null && direct.isActiveAndEnabled) return direct;
            }

            // 2) Lo más cercano a la mira dentro de un cono.
            if (_buffer == null) _buffer = new Collider[64];
            int n = Physics.OverlapSphereNonAlloc(ray.origin, range, _buffer, ~0, QueryTriggerInteraction.Collide);
            Interactable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var col = _buffer[i];
                if (col == null) continue;
                var it = col.GetComponentInParent<Interactable>();
                if (it == null || !it.isActiveAndEnabled) continue;

                // Punto del objeto más cercano a la línea de la mira.
                var along = Vector3.Dot(col.bounds.center - ray.origin, ray.direction);
                var onRay = ray.origin + ray.direction * Mathf.Clamp(along, 0f, range);
                var target = col.ClosestPoint(onRay);
                var to = target - ray.origin;
                float dist = to.magnitude;
                if (dist > range) continue;
                float angle = dist < 0.05f ? 0f : Vector3.Angle(ray.direction, to);
                if (angle > ConeDegrees) continue;
                if (!Visible(ray.origin, target, it)) continue;

                float score = angle + dist * 2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = it;
                }
            }
            return best;
        }

        static RaycastHit[] _hits;

        /// <summary>
        /// Como Physics.Raycast, pero sin chocar con el propio jugador: al mirar hacia abajo el rayo
        /// salía de la cámara y pegaba en la cápsula del jugador, y no se podía usar nada del piso.
        /// </summary>
        static bool RaycastIgnoringPlayer(Ray ray, float maxDistance, QueryTriggerInteraction triggers, out RaycastHit best)
        {
            if (_hits == null) _hits = new RaycastHit[32];
            int n = Physics.RaycastNonAlloc(ray, _hits, maxDistance, ~0, triggers);
            best = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = _hits[i];
                if (h.collider == null || h.distance >= bestDist) continue;
                if (h.collider.GetComponentInParent<PlayerController>() != null) continue;
                best = h;
                bestDist = h.distance;
            }
            return bestDist < float.MaxValue;
        }

        static bool Visible(Vector3 from, Vector3 target, Interactable it)
        {
            var d = target - from;
            float len = d.magnitude;
            if (len < 0.1f) return true;
            if (!RaycastIgnoringPlayer(new Ray(from, d / len), len - 0.05f, QueryTriggerInteraction.Ignore, out var hit)) return true;
            // Chocó con el propio objeto (o con algo suyo): se ve.
            return hit.collider.GetComponentInParent<Interactable>() == it;
        }
    }
}
