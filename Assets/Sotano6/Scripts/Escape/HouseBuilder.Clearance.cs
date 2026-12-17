using System.Collections.Generic;
using Sotano6.Gameplay;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Ningún mueble, caja o adorno puede quedar enfrente de una puerta: la puerta de gis, las salidas (puerta
    /// blindada, portón, radio), los pasos entre pisos ni las puertas entre cuartos. Después de amueblar una zona
    /// se quita lo que estorbe (lo del centro del cuarto se recorre; lo pegado a la pared se quita).
    /// </summary>
    public static partial class HouseBuilder
    {
        /// <summary>Espacio libre enfrente de cada puerta de la zona (coordenadas de la zona).</summary>
        public static List<Bounds> ClearZones(HouseArea area, EscapeRun run)
        {
            var zones = new List<Bounds>();
            void Front(Vector2Int cell, Dir side, float width, float depth, bool bothSides)
            {
                var fwd = DirUtil.Forward(side);
                var wall = FloorBuilder.CellCenter(cell) + fwd * (Cell / 2f);
                var across = new Vector3(Mathf.Abs(fwd.z), 0f, Mathf.Abs(fwd.x));
                var size = across * width + new Vector3(Mathf.Abs(fwd.x), 0f, Mathf.Abs(fwd.z)) * depth + Vector3.up * 2f;
                zones.Add(new Bounds(wall - fwd * (depth / 2f) + Vector3.up * 1f, size));
                if (bothSides) zones.Add(new Bounds(wall + fwd * (depth / 2f) + Vector3.up * 1f, size));
            }
            foreach (var l in area.Links) Front(l.Cell, l.Side, 2.2f, l.Style == LinkStyle.ChalkDoor ? 2f : 1.6f, false);
            if (area.HasFrontDoor) Front(area.FrontDoorCell, area.FrontDoorSide, 2.2f, 1.8f, false);
            if (run != null)
                foreach (var e in run.Exits)
                    if (e.Area == area.Id) Front(e.Cell, e.Side, 2.6f, 2f, false);
            foreach (var d in area.DoorSides()) Front(d.Cell, d.Side, d.Kind == DoorKind.Door ? 1.6f : 2.4f, 1.3f, true);
            return zones;
        }

        static void ClearDoorways(HouseArea area, EscapeRun run, Transform root, BuiltFloor built)
        {
            var zones = ClearZones(area, run);
            int removed = 0, moved = 0;

            // Muebles pegados a la pared y escondites: si estorban, se quitan.
            var furniture = root.Find("Muebles");
            if (furniture != null)
                foreach (Transform t in Children(furniture))
                    if (Blocks(t, zones, out _))
                    {
                        foreach (var spot in t.GetComponentsInChildren<HidingSpot>(true)) built.HidingSpots.Remove(spot);
                        Object.Destroy(t.gameObject);
                        removed++;
                    }

            // Lo del centro de cada cuarto (mesas, coche, cajas sueltas): se recorre hacia adentro; si no cabe, se quita.
            var decor = root.Find("Detalles de la casa real");
            if (decor != null)
                foreach (Transform room in decor)
                    foreach (Transform t in Children(room))
                    {
                        if (!Blocks(t, zones, out var zone)) continue;
                        var b = BoundsOf(t);
                        // Muy grande o casi plano (recubrimientos, pisos, pérgola): no es un estorbo.
                        if (b.size.y < 0.25f || Mathf.Max(b.size.x, b.size.z) > 3.6f) continue;
                        var push = Flat(b.center - zone.center);
                        if (push.sqrMagnitude < 0.01f) push = Vector3.forward;
                        t.position += push.normalized * 1.6f;
                        if (Blocks(t, zones, out _)) { Object.Destroy(t.gameObject); removed++; }
                        else moved++;
                    }
            if (removed + moved > 0) Debug.Log($"[Sotano6] {area.Name}: se quitaron {removed} y se recorrieron {moved} cosas que tapaban puertas.");
        }

        static List<Transform> Children(Transform t)
        {
            var list = new List<Transform>();
            foreach (Transform c in t) list.Add(c);
            return list;
        }

        static bool Blocks(Transform t, List<Bounds> zones, out Bounds hit)
        {
            hit = default;
            var b = BoundsOf(t);
            if (b.size == Vector3.zero) return false;
            // Un poco más chico: rozar el marco no cuenta.
            b.Expand(-0.1f);
            foreach (var z in zones)
                if (z.Intersects(b)) { hit = z; return true; }
            return false;
        }

        static Bounds BoundsOf(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
