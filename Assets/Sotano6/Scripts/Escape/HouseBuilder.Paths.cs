using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Arma los pasos de verdad entre zonas (escaleras, escotillas y el túnel del búnker) y abre los huecos
    /// en los muros de cada zona para que se puedan cruzar caminando.
    /// </summary>
    public static partial class HouseBuilder
    {
        const float Grid = 0.1f;

        /// <summary>Hueco en el muro de la zona donde empieza un paso de verdad (en vez del adorno con "Usar").</summary>
        static void BuildWalkableLink(AreaLink link, LinkModule m, Transform root, ScenarioDefinition s)
        {
            var fwd = DirUtil.Forward(link.Side);
            var wallPos = FloorBuilder.CellCenter(link.Cell) + Vector3.up * (WallH / 2f) + fwd * (Cell / 2f);
            var shell = root.Find("Provisional");
            bool removed = false;
            if (shell != null)
                foreach (Transform t in shell)
                    if (t.name == "Pared" && (t.localPosition - wallPos).sqrMagnitude < 0.01f)
                    {
                        Object.Destroy(t.gameObject);
                        removed = true;
                    }
            if (!removed) Debug.LogWarning($"[Sotano6] No encontré el muro para abrir el paso {link.Id}.");

            float gap = 2.2f;
            foreach (var d in m.Doors)
            {
                var local = d.Center - HouseArea.OriginOf(AreaOf(link));
                local.y = 0f;
                var mid = FloorBuilder.CellCenter(link.Cell) + fwd * (Cell / 2f);
                if ((local - mid).sqrMagnitude < 1f) gap = d.Gap;
            }
            if (link.Style == LinkStyle.GlassDoor) gap = 2.2f;

            var frame = new GameObject("Paso: " + link.Prompt).transform;
            frame.SetParent(root, false);
            frame.SetPositionAndRotation(FloorBuilder.CellCenter(link.Cell) + fwd * (Cell / 2f), Quaternion.LookRotation(fwd));
            float stub = (Cell + WallT - gap) / 2f;
            var wallMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(stub, WallH), s.wall);
            float side = gap / 2f + stub / 2f;
            Placeholder.Box("Pared", frame, new Vector3(-side, WallH / 2f, 0f), new Vector3(stub, WallH, WallT + FloorBuilder.ZOffset * 4f), wallMat);
            Placeholder.Box("Pared", frame, new Vector3(side, WallH / 2f, 0f), new Vector3(stub, WallH, WallT + FloorBuilder.ZOffset * 4f), wallMat);
            float lintel = WallH - 2.2f;
            Placeholder.Box("Dintel", frame, new Vector3(0f, 2.2f + lintel / 2f, 0f), new Vector3(gap, lintel, WallT - FloorBuilder.ZOffset),
                SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(gap, lintel), s.wall));
            var trim = Placeholder.Mat(link.Style == LinkStyle.GlassDoor ? "alu_frame" : "door_trim",
                link.Style == LinkStyle.GlassDoor ? new Color(0.55f, 0.56f, 0.58f) : new Color(0.18f, 0.12f, 0.08f));
            Placeholder.Box("Marco", frame, new Vector3(-gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(0f, 2.22f, 0f), new Vector3(gap + 0.08f, 0.08f, WallT + 0.04f + FloorBuilder.ZOffset * 2f), trim, collider: false);
            if (link.Style == LinkStyle.GlassDoor)
            {
                // Cancel corredizo abierto: el vidrio queda a un lado.
                var glass = SurfaceMaterials.Additive("cancel_vidrio", new Color(0.6f, 0.75f, 0.8f, 0.08f));
                Placeholder.Box("Vidrio", frame, new Vector3(-gap / 2f - 0.5f, 1.1f, -0.14f), new Vector3(1.1f, 2.15f, 0.03f), glass, collider: false);
            }
        }

        static string AreaOf(AreaLink link)
        {
            foreach (var a in HouseArea.All)
                if (a.Links.Contains(link)) return a.Id;
            return HouseArea.Ground;
        }

        /// <summary>Arma todos los pasos de verdad de la casa (en coordenadas del mundo).</summary>
        public static GameObject BuildWalkableLinks()
        {
            var root = new GameObject("Casa de Fede · Escaleras y pasos").transform;
            foreach (var m in LinkModule.All) BuildModule(m, root);
            return root.gameObject;
        }

        static void BuildModule(LinkModule m, Transform parent)
        {
            var go = new GameObject($"Paso {m.LinkA} ↔ {m.LinkB}").transform;
            go.SetParent(parent, false);
            var s = ScenarioFor(HouseArea.Get(m.Look));
            var wallMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(Cell, WallH), s.wall);
            var floorMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Floor, new Vector2(Cell, Cell), s.floor);
            var ceilMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Ceiling, new Vector2(Cell, Cell), s.ceiling);
            var wood = Placeholder.Mat("stairs", new Color(0.35f, 0.25f, 0.17f), smoothness: 0.3f);
            var metal = Placeholder.Mat("rail_metal", new Color(0.2f, 0.2f, 0.22f), smoothness: 0.6f);

            foreach (var b in m.Solids) Placeholder.Box("Umbral", go, b.center, b.size, floorMat);

            // Pisos y techos de cada rectángulo.
            foreach (var z in m.Zones)
            {
                var c = new Vector3((z.X0 + z.X1) / 2f, 0f, (z.Z0 + z.Z1) / 2f);
                var size = new Vector3(z.X1 - z.X0, 0.2f, z.Z1 - z.Z0);
                if (!z.Ramp) Placeholder.Box("Piso", go, c + Vector3.up * (z.Floor - 0.1f), size, floorMat);
                Placeholder.Box("Techo", go, c + Vector3.up * (z.WallTop + 0.1f), size, ceilMat);
            }

            // Rampas (con colisión) y escalones encima (solo se ven).
            foreach (var r in m.Ramps)
            {
                var dir = r.B - r.A;
                var flat = new Vector3(dir.x, 0f, dir.z);
                var rot = Quaternion.LookRotation(dir);
                var ramp = Placeholder.Box("Rampa", go, (r.A + r.B) / 2f - rot * Vector3.up * 0.1f, new Vector3(r.Width, 0.2f, dir.magnitude + 0.1f), wood);
                ramp.transform.rotation = rot;
                ramp.GetComponent<Renderer>().enabled = false;
                float rise = Mathf.Abs(dir.y);
                int n = Mathf.Max(2, Mathf.CeilToInt(rise / 0.2f));
                float run = flat.magnitude / n, step = dir.y / n;
                var stepRot = Quaternion.LookRotation(flat);
                for (int i = 0; i < n; i++)
                {
                    // Cada escalón ocupa su tramo y llega hasta la altura del siguiente.
                    float top = dir.y > 0 ? r.A.y + step * (i + 1) : r.A.y + step * i;
                    var at = r.A + flat.normalized * (run * (i + 0.5f));
                    float h = Mathf.Max(0.2f, Mathf.Abs(step) * 1.5f);
                    var st = Placeholder.Box("Escalon", go, new Vector3(at.x, top - h / 2f, at.z), new Vector3(r.Width, h, run + 0.01f), wood, collider: false);
                    st.transform.rotation = stepRot;
                }
            }

            foreach (var (a, b) in m.Rails) BuildRail(go, a, b, metal);
            BuildModuleWalls(m, go, wallMat);
            if (m.Hatch) BuildHatchFrame(m, go, wood);

            var lampMat = Placeholder.Mat("lamp_bulb", Color.white, new Color(1f, 0.85f, 0.6f) * 2f);
            foreach (var p in m.Lights)
            {
                var l = new GameObject("Foco").AddComponent<Light>();
                l.transform.SetParent(go, false);
                l.transform.position = p;
                l.type = LightType.Point;
                l.range = 7f;
                l.intensity = 1.6f;
                l.color = new Color(1f, 0.82f, 0.6f);
                l.shadows = LightShadows.None;
                Placeholder.Shape(PrimitiveType.Sphere, "Foco", go, p + Vector3.up * 0.15f, Vector3.one * 0.12f, lampMat);
            }
        }

        static void BuildRail(Transform parent, Vector3 a, Vector3 b, Material metal)
        {
            var dir = b - a;
            var rot = Quaternion.LookRotation(dir);
            var mid = (a + b) / 2f;
            // Barandal que se ve y una pared invisible de 1 m para no caerse por el hueco.
            var bar = Placeholder.Box("Barandal", parent, mid + Vector3.up * 0.95f, new Vector3(0.05f, 0.05f, dir.magnitude), metal, collider: false);
            bar.transform.rotation = rot;
            var block = Placeholder.Box("Barandal (choque)", parent, mid + Vector3.up * 0.55f, new Vector3(0.1f, 1.1f, dir.magnitude), metal);
            block.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
            block.GetComponent<Renderer>().enabled = false;
            int posts = Mathf.Max(2, Mathf.CeilToInt(dir.magnitude / 1.2f) + 1);
            for (int i = 0; i < posts; i++)
            {
                var p = Vector3.Lerp(a, b, i / (posts - 1f));
                Placeholder.Box("Poste", parent, p + Vector3.up * 0.48f, new Vector3(0.04f, 0.95f, 0.04f), metal, collider: false);
            }
        }

        /// <summary>Marco y tapa abierta de la escotilla, arriba de la escalera empinada.</summary>
        static void BuildHatchFrame(LinkModule m, Transform parent, Material wood)
        {
            if (m.Ramps.Count == 0) return;
            var r = m.Ramps[0];
            var top = r.A.y > r.B.y ? r.A : r.B;
            var down = (r.A.y > r.B.y ? r.B - r.A : r.A - r.B);
            var flat = new Vector3(down.x, 0f, down.z).normalized;
            var side = Vector3.Cross(Vector3.up, flat);
            float w = r.Width;
            var c = top + flat * 0.6f;
            Placeholder.Box("Marco escotilla", parent, c + side * (w / 2f - 0.04f) + Vector3.up * 0.02f, new Vector3(0.08f, 0.04f, 1.2f), wood, collider: false).transform.rotation = Quaternion.LookRotation(flat);
            Placeholder.Box("Marco escotilla", parent, c - side * (w / 2f - 0.04f) + Vector3.up * 0.02f, new Vector3(0.08f, 0.04f, 1.2f), wood, collider: false).transform.rotation = Quaternion.LookRotation(flat);
            Placeholder.Box("Marco escotilla", parent, top + Vector3.up * 0.02f, new Vector3(w, 0.04f, 0.08f), wood, collider: false).transform.rotation = Quaternion.LookRotation(flat);
            // La tapa, abierta y recargada contra el muro de afuera (no tapa la vista hacia abajo).
            var outward = new Vector3(Mathf.Sign(top.x - 14f), 0f, 0f);
            var lid = Placeholder.Box("Tapa escotilla", parent, c + outward * (w / 2f - 0.05f) + Vector3.up * 0.55f, new Vector3(0.05f, 1.0f, 1.15f), wood);
            lid.transform.rotation = Quaternion.LookRotation(flat);
        }

        // ---------- Muros: donde termina el paso, y escalones entre pisos de distinta altura ----------

        static void BuildModuleWalls(LinkModule m, Transform parent, Material wallMat)
        {
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var z in m.Zones)
            {
                minX = Mathf.Min(minX, z.X0); minZ = Mathf.Min(minZ, z.Z0);
                maxX = Mathf.Max(maxX, z.X1); maxZ = Mathf.Max(maxZ, z.Z1);
            }
            if (m.Zones.Count == 0) return;
            int nx = Mathf.RoundToInt((maxX - minX) / Grid), nz = Mathf.RoundToInt((maxZ - minZ) / Grid);
            var owner = new int[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    owner[i, j] = -1;
                    float x = minX + (i + 0.5f) * Grid, z = minZ + (j + 0.5f) * Grid;
                    for (int k = 0; k < m.Zones.Count; k++)
                    {
                        var zz = m.Zones[k];
                        if (x > zz.X0 && x < zz.X1 && z > zz.Z0 && z < zz.Z1) { owner[i, j] = k; break; }
                    }
                }

            // Pedazos de muro: (línea vertical u horizontal, coordenada de la línea, altura de abajo y de arriba, hacia afuera) → tramos.
            var pieces = new Dictionary<(bool alongZ, int line, float y0, float y1, int outward), List<int>>();
            void Add(bool alongZ, int line, int t, float y0, float y1, int outward)
            {
                if (y1 - y0 < 0.05f) return;
                var key = (alongZ, line, Mathf.Round(y0 * 100f) / 100f, Mathf.Round(y1 * 100f) / 100f, outward);
                if (!pieces.TryGetValue(key, out var l)) pieces[key] = l = new List<int>();
                l.Add(t);
            }

            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    int k = owner[i, j];
                    if (k < 0) continue;
                    var zone = m.Zones[k];
                    // Vecinos: oeste, este, sur, norte.
                    for (int d = 0; d < 4; d++)
                    {
                        int ni = i + (d == 0 ? -1 : d == 1 ? 1 : 0), nj = j + (d == 2 ? -1 : d == 3 ? 1 : 0);
                        bool alongZ = d < 2; // muro paralelo al eje z (lado oeste o este)
                        int line = d == 0 ? i : d == 1 ? i + 1 : d == 2 ? j : j + 1;
                        int t = alongZ ? j : i;
                        int outward = d == 0 || d == 2 ? -1 : 1;
                        int other = ni >= 0 && nj >= 0 && ni < nx && nj < nz ? owner[ni, nj] : -1;
                        if (other < 0)
                        {
                            // Borde: muro completo, salvo el hueco de una puerta (ahí solo dintel y lo de abajo).
                            float lx = minX + line * Grid, lz = minZ + line * Grid;
                            float px = alongZ ? lx : minX + (i + 0.5f) * Grid, pz = alongZ ? minZ + (j + 0.5f) * Grid : lz;
                            if (DoorAt(m, alongZ, px, pz, out float floor))
                            {
                                Add(alongZ, line, t, zone.WallBottom, floor, outward);
                                Add(alongZ, line, t, floor + 2.2f, zone.WallTop, outward);
                            }
                            else Add(alongZ, line, t, zone.WallBottom, zone.WallTop, outward);
                        }
                        else if (other != k && (d == 1 || d == 3))
                        {
                            // Entre dos rectángulos: tapa la diferencia de techos y de pisos (no en las rampas).
                            var o = m.Zones[other];
                            if (Mathf.Abs(o.WallTop - zone.WallTop) > 0.05f)
                                Add(alongZ, line, t, Mathf.Min(o.WallTop, zone.WallTop), Mathf.Max(o.WallTop, zone.WallTop), 0);
                            if (!o.Ramp && !zone.Ramp && Mathf.Abs(o.Floor - zone.Floor) > 0.05f)
                                Add(alongZ, line, t, Mathf.Min(o.Floor, zone.Floor), Mathf.Max(o.Floor, zone.Floor), 0);
                        }
                    }
                }

            foreach (var kv in pieces)
            {
                var (alongZ, line, y0, y1, outward) = kv.Key;
                var ts = kv.Value;
                ts.Sort();
                int start = ts[0], prev = ts[0];
                for (int n = 1; n <= ts.Count; n++)
                {
                    if (n < ts.Count && ts[n] == prev + 1) { prev = ts[n]; continue; }
                    // Tramo de start a prev.
                    float a = start * Grid, b = (prev + 1) * Grid, len = b - a;
                    // Los muros del borde quedan 1 cm hacia afuera: donde el paso va pegado a la casa, el muro de la
                    // casa tapa este y no parpadean las dos caras juntas.
                    float thick = outward != 0 ? 0.1f : 0.2f;
                    float lineCoord = (alongZ ? minX : minZ) + line * Grid + outward * 0.06f;
                    float along = (alongZ ? minZ : minX) + (a + b) / 2f;
                    float ext = outward != 0 ? 0.12f : 0f;
                    var pos = alongZ ? new Vector3(lineCoord, (y0 + y1) / 2f, along) : new Vector3(along, (y0 + y1) / 2f, lineCoord);
                    var size = alongZ ? new Vector3(thick, y1 - y0, len + ext) : new Vector3(len + ext, y1 - y0, thick);
                    Placeholder.Box("Muro del paso", parent, pos, size, wallMat);
                    if (n < ts.Count) { start = ts[n]; prev = ts[n]; }
                }
            }
        }

        static bool DoorAt(LinkModule m, bool alongZ, float x, float z, out float floor)
        {
            foreach (var d in m.Doors)
            {
                if (alongZ)
                {
                    if (Mathf.Abs(x - d.Center.x) > 0.06f || Mathf.Abs(z - d.Center.z) > d.Gap / 2f) continue;
                }
                else if (Mathf.Abs(z - d.Center.z) > 0.06f || Mathf.Abs(x - d.Center.x) > d.Gap / 2f) continue;
                floor = d.Center.y;
                return true;
            }
            floor = 0f;
            return false;
        }
    }
}
