using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Director de tensión: si el jugador lleva demasiado tiempo tranquilo, acerca a un payaso;
    /// si lleva mucho tiempo perseguido, le da un respiro. Así el miedo sube y baja.
    /// </summary>
    public class TensionDirector : MonoBehaviour
    {
        [Tooltip("Segundos de calma antes de mandar un payaso hacia la zona del jugador.")]
        public float maxCalmSeconds = 40f;
        [Tooltip("Segundos de persecución seguida antes de dar un respiro.")]
        public float maxChaseSeconds = 30f;

        float _calm;
        float _chase;

        public void ResetForFloor()
        {
            _calm = 0f;
            _chase = 0f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.EscapeTimeStopped) return;
            if (gm == null || gm.State != GameManager.GameState.Playing || gm.Floor == null) return;

            bool anyChasing = false, anyBusy = false;
            foreach (var c in gm.Clowns)
            {
                if (c == null) continue;
                if (c.Current == ClownBrain.State.Chase) anyChasing = true;
                if (c.Current == ClownBrain.State.Chase || c.Current == ClownBrain.State.Suspicious || c.Current == ClownBrain.State.Search || c.Current == ClownBrain.State.Stalk)
                    anyBusy = true;
            }

            _chase = anyChasing ? _chase + Time.deltaTime : 0f;
            _calm = anyBusy ? 0f : _calm + Time.deltaTime;

            // En la casa completa el sigilo tiene que rendir: se tarda más en mandar al payaso.
            float calmLimit = gm.EscapeActive ? maxCalmSeconds * 2f : maxCalmSeconds;
            if (_calm > calmLimit)
            {
                _calm = 0f;
                SendNearestClownNearPlayer(gm);
            }

            if (_chase > maxChaseSeconds)
            {
                // Respiro: un ruido lejos distrae a los payasos que persiguen.
                _chase = 0f;
                var layout = gm.Floor.Layout;
                // La casa está armada en su lugar real: las celdas se cuentan desde la esquina de la zona.
                var far = FloorBuilder.CellCenter(GridPath.RandomCell(layout)) + gm.Floor.Root.transform.position;
                foreach (var c in gm.Clowns)
                    if (c != null && c.Current == ClownBrain.State.Chase && !c.CanSeeNow)
                        c.ForceInvestigate(far);
            }
        }

        void SendNearestClownNearPlayer(GameManager gm)
        {
            ClownBrain nearest = null;
            float best = float.MaxValue;
            var p = gm.Player.transform.position;
            foreach (var c in gm.Clowns)
            {
                if (c == null) continue;
                float d = (c.transform.position - p).sqrMagnitude;
                if (d < best) { best = d; nearest = c; }
            }
            if (nearest == null) return;

            // Casa completa: si está en otra zona, solo se viene a la tuya a dar una vuelta (tarda en llegar).
            if (gm.EscapeActive && !nearest.SameAreaAsPlayer)
            {
                if (!nearest.Traveling && gm.EscapeArea != null) nearest.TravelTo(gm.EscapeArea.Id, null, false);
                return;
            }

            // No va directo al jugador: a una celda cercana, para que se oiga venir.
            var layout = gm.Floor.Layout;
            var origin = gm.Floor.Root.transform.position;
            var cell = FloorBuilder.WorldToCell(p - origin) + new Vector2Int(Random.Range(-2, 3), Random.Range(-2, 3));
            cell.x = Mathf.Clamp(cell.x, 0, layout.Width - 1);
            cell.y = Mathf.Clamp(cell.y, 0, layout.Height - 1);
            nearest.Investigate(FloorBuilder.CellCenter(cell) + origin);
        }
    }
}
