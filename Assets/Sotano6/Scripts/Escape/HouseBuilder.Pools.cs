using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Cuartos de alberca al estilo "Poolrooms": todo de azulejo blanco, arcos redondeados, columnas,
    /// pisos encharcados y albercas hundidas de agua verdosa con escalones para salir. Mucha luz, sin muebles.
    /// </summary>
    public static partial class HouseBuilder
    {
        const float PoolDepth = 0.9f;
        const float PoolWaterY = -0.14f;

        static Color PoolTileColor => new Color(0.9f, 0.93f, 0.93f);

        /// <summary>Qué lleva cada cuarto de la zona de albercas (por la letra del plano).</summary>
        static void PoolStyle(char key, out bool pool, out bool flood, out bool pillars, out bool skylight)
        {
            pool = key == 'A' || key == 'S' || key == 'W' || key == 'P';
            flood = key == 'C' || key == 'T';
            pillars = key == 'C' || key == 'T';
            skylight = key == 'S' || key == 'T';
        }

        static void Poolrooms(HouseArea area, EscapeRun run, Transform root, List<Vector3> items)
        {
            var group = new GameObject("Poolrooms").transform;
            group.SetParent(root, false);

            // Donde no puede ir una alberca: enfrente de puertas y pasos, las celdas de los pasos y los objetos.
            var keep = new List<Rect>();
            foreach (var z in ClearZones(area, run)) keep.Add(new Rect(z.min.x, z.min.z, z.size.x, z.size.z));
            foreach (var l in area.Links) keep.Add(new Rect(l.Cell.x * Cell, l.Cell.y * Cell, Cell, Cell));
            foreach (var p in items) keep.Add(new Rect(p.x - 1.1f, p.z - 1.1f, 2.2f, 2.2f));

            var tile = PoolTileColor;
            var pools = new List<Rect>();
            foreach (var room in area.Rooms.Values)
            {
                var cells = area.CellsOf(room.Key);
                if (cells.Count == 0) continue;
                PoolStyle(room.Key, out bool pool, out bool flood, out bool pillars, out bool skylight);
                var box = RoomRect(cells);
                var rt = new GameObject(room.Name).transform;
                rt.SetParent(group, false);

                Rect? basin = null;
                if (pool)
                {
                    basin = FitPool(Inset(box, 1.1f), keep);
                    if (basin.HasValue)
                    {
                        pools.Add(basin.Value);
                        Basin(rt, basin.Value, room.Key == 'P' ? 2 : 1);
                    }
                }
                if (flood) Flood(rt, box);
                if (pillars) Pillars(rt, cells, keep);
                if (skylight) Skylight(rt, box);
                if (room.Key == 'A') PoolToys(rt, box, basin, keep);
            }

            if (pools.Count > 0) FloorWithHoles(root, group, area.Width * Cell, area.Height * Cell, pools);
            Arches(area, root, group);
        }

        static Rect RoomRect(List<Vector2Int> cells)
        {
            int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
            foreach (var c in cells)
            {
                x0 = Mathf.Min(x0, c.x); y0 = Mathf.Min(y0, c.y);
                x1 = Mathf.Max(x1, c.x); y1 = Mathf.Max(y1, c.y);
            }
            return Rect.MinMaxRect(x0 * Cell, y0 * Cell, (x1 + 1) * Cell, (y1 + 1) * Cell);
        }

        static Rect Inset(Rect r, float k) => Rect.MinMaxRect(r.xMin + k, r.yMin + k, r.xMax - k, r.yMax - k);

        /// <summary>Encoge la alberca hasta que no toque ninguna zona prohibida (o no cabe).</summary>
        static Rect? FitPool(Rect r, List<Rect> keep)
        {
            for (int guard = 0; guard < 24; guard++)
            {
                Rect? hit = null;
                foreach (var k in keep)
                    if (k.Overlaps(r)) { hit = k; break; }
                if (!hit.HasValue) break;
                var k2 = hit.Value;
                const float m = 0.25f;
                var options = new[]
                {
                    Rect.MinMaxRect(r.xMin, r.yMin, k2.xMin - m, r.yMax),
                    Rect.MinMaxRect(k2.xMax + m, r.yMin, r.xMax, r.yMax),
                    Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, k2.yMin - m),
                    Rect.MinMaxRect(r.xMin, k2.yMax + m, r.xMax, r.yMax),
                };
                Rect best = default;
                float bestArea = 0f;
                foreach (var o in options)
                {
                    if (o.width <= 0f || o.height <= 0f) continue;
                    // Mejor una alberca menos larga pero no un listón.
                    float score = o.width * o.height * Mathf.Min(1f, Mathf.Min(o.width, o.height) / 2.4f);
                    if (score > bestArea) { bestArea = score; best = o; }
                }
                if (bestArea <= 0f) return null;
                r = best;
            }
            if (r.width < 2.4f || r.height < 2.4f) return null;
            foreach (var k in keep) if (k.Overlaps(r)) return null;
            return r;
        }

        static Material TileMat(Vector2 size, float gain = 1f) =>
            SurfaceMaterials.Textured("pool_tile", size, PoolTileColor, 0.75f, gain);

        static Material PoolWater => SurfaceMaterials.Glass("poolrooms_water", new Color(0.42f, 0.78f, 0.66f, 0.5f), 0.98f);

        /// <summary>Alberca hundida: fondo y paredes de azulejo, agua verdosa, escalones y luces bajo el agua.</summary>
        static void Basin(Transform parent, Rect r, int stairs)
        {
            var go = new GameObject("Alberca hundida").transform;
            go.SetParent(parent, false);
            float w = r.width, d = r.height, D = PoolDepth;
            var c = new Vector3(r.center.x, 0f, r.center.y);
            const float t = 0.1f;

            Placeholder.Box("Fondo", go, c + Vector3.down * (D + 0.05f), new Vector3(w, 0.1f, d), TileMat(new Vector2(w, d), 0.95f));
            Placeholder.Box("Pared", go, c + new Vector3(0f, -D / 2f, d / 2f - t / 2f), new Vector3(w, D, t), TileMat(new Vector2(w, D)));
            Placeholder.Box("Pared", go, c + new Vector3(0f, -D / 2f, -d / 2f + t / 2f), new Vector3(w, D, t), TileMat(new Vector2(w, D)));
            Placeholder.Box("Pared", go, c + new Vector3(w / 2f - t / 2f, -D / 2f, 0f), new Vector3(t, D, d - 2f * t), TileMat(new Vector2(d, D)));
            Placeholder.Box("Pared", go, c + new Vector3(-w / 2f + t / 2f, -D / 2f, 0f), new Vector3(t, D, d - 2f * t), TileMat(new Vector2(d, D)));

            // Orilla: un borde de azulejo un poco más claro alrededor (encima del piso, sin tocar las paredes).
            var lip = Placeholder.Mat("poolrooms_lip", new Color(0.96f, 0.98f, 0.98f), smoothness: 0.8f);
            const float lw = 0.22f, lh = 0.035f;
            Placeholder.Box("Orilla", go, c + new Vector3(0f, lh / 2f, d / 2f + lw / 2f), new Vector3(w + 2f * lw, lh, lw), lip, collider: false);
            Placeholder.Box("Orilla", go, c + new Vector3(0f, lh / 2f, -d / 2f - lw / 2f), new Vector3(w + 2f * lw, lh, lw), lip, collider: false);
            Placeholder.Box("Orilla", go, c + new Vector3(w / 2f + lw / 2f, lh / 2f, 0f), new Vector3(lw, lh, d), lip, collider: false);
            Placeholder.Box("Orilla", go, c + new Vector3(-w / 2f - lw / 2f, lh / 2f, 0f), new Vector3(lw, lh, d), lip, collider: false);

            // Escalones para salir del agua (en el lado corto; en la de escalones, en los dos).
            bool alongX = w >= d;
            for (int s = 0; s < stairs; s++)
            {
                float sign = s == 0 ? -1f : 1f;
                const int n = 4;
                const float run = 0.36f;
                float span = (alongX ? d : w) - 2f * t;
                for (int i = 0; i < n; i++)
                {
                    float top = -D + (i + 1) * (D - 0.18f) / n;
                    float h = top + D;
                    float depth = run * (n - i);
                    var pos = alongX
                        ? c + new Vector3(sign * ((w / 2f - t) - depth / 2f), -D + h / 2f, 0f)
                        : c + new Vector3(0f, -D + h / 2f, sign * ((d / 2f - t) - depth / 2f));
                    var size = alongX ? new Vector3(depth, h, span) : new Vector3(span, h, depth);
                    Placeholder.Box("Escalón", go, pos, size, TileMat(new Vector2(span, depth)));
                }
            }

            Placeholder.Box("Agua", go, c + Vector3.up * PoolWaterY, new Vector3(w - 2f * t - 0.01f, 0.02f, d - 2f * t - 0.01f), PoolWater, collider: false);

            // Luces bajo el agua: dan el brillo turquesa de las albercas de noche.
            var glow = Placeholder.Mat("poolrooms_lamp", new Color(0.7f, 1f, 0.95f), new Color(0.6f, 1.6f, 1.4f), 0.6f);
            int lamps = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(w, d) / 3f), 1, 3);
            for (int i = 0; i < lamps; i++)
            {
                float f = (i + 0.5f) / lamps - 0.5f;
                var at = alongX ? c + new Vector3(f * w, -D * 0.55f, d / 2f - t - 0.006f) : c + new Vector3(w / 2f - t - 0.006f, -D * 0.55f, f * d);
                var size = alongX ? new Vector3(0.28f, 0.16f, 0.01f) : new Vector3(0.01f, 0.16f, 0.28f);
                Placeholder.Box("Foco de la alberca", go, at, size, glow, collider: false);
            }
            var lt = new GameObject("Luz bajo el agua").AddComponent<Light>();
            lt.transform.SetParent(go, false);
            lt.transform.localPosition = c + Vector3.down * (D * 0.5f);
            lt.type = LightType.Point;
            lt.color = new Color(0.45f, 1f, 0.85f);
            lt.intensity = 1.6f;
            lt.range = Mathf.Max(w, d) * 0.9f + 2f;
            lt.shadows = LightShadows.None;
        }

        /// <summary>Piso encharcado: una capa fina de agua sobre todo el cuarto.</summary>
        static void Flood(Transform parent, Rect box)
        {
            var water = SurfaceMaterials.Glass("poolrooms_puddle", new Color(0.55f, 0.85f, 0.75f, 0.28f), 0.99f);
            Placeholder.Box("Agua encharcada", parent, new Vector3(box.center.x, 0.035f, box.center.y), new Vector3(box.width - 0.22f, 0.01f, box.height - 0.22f), water, collider: false);
        }

        /// <summary>Columnas cuadradas de azulejo, lejos del centro de cada celda (por ahí caminan los payasos).</summary>
        static void Pillars(Transform parent, List<Vector2Int> cells, List<Rect> keep)
        {
            const float s = 0.5f;
            foreach (var cell in cells)
            {
                var mid = FloorBuilder.CellCenter(cell);
                for (int i = 0; i < 4; i++)
                {
                    var p = mid + new Vector3(i % 2 == 0 ? -1.3f : 1.3f, 0f, i < 2 ? -1.3f : 1.3f);
                    var foot = new Rect(p.x - 0.6f, p.z - 0.6f, 1.2f, 1.2f);
                    bool blocked = false;
                    foreach (var k in keep) if (k.Overlaps(foot)) { blocked = true; break; }
                    if (blocked) continue;
                    Placeholder.Box("Columna", parent, p + Vector3.up * (WallH / 2f), new Vector3(s, WallH - 0.002f, s), TileMat(new Vector2(s, WallH)));
                }
            }
        }

        /// <summary>Tragaluz: un recuadro de luz blanca en el techo que ilumina el cuarto desde arriba.</summary>
        static void Skylight(Transform parent, Rect box)
        {
            var sky = Placeholder.Mat("poolrooms_sky", new Color(0.95f, 1f, 1f), new Color(2.4f, 2.6f, 2.6f), 0.2f);
            var frame = Placeholder.Mat("poolrooms_lip", new Color(0.96f, 0.98f, 0.98f), smoothness: 0.8f);
            var c = new Vector3(box.center.x, WallH - 0.02f, box.center.y);
            float size = Mathf.Min(2.6f, Mathf.Min(box.width, box.height) - 1.4f);
            Placeholder.Box("Tragaluz", parent, c, new Vector3(size, 0.02f, size), sky, collider: false);
            Placeholder.Box("Marco del tragaluz", parent, c + new Vector3(0f, -0.03f, size / 2f + 0.06f), new Vector3(size + 0.24f, 0.06f, 0.12f), frame, collider: false);
            Placeholder.Box("Marco del tragaluz", parent, c + new Vector3(0f, -0.03f, -size / 2f - 0.06f), new Vector3(size + 0.24f, 0.06f, 0.12f), frame, collider: false);
            Placeholder.Box("Marco del tragaluz", parent, c + new Vector3(size / 2f + 0.06f, -0.03f, 0f), new Vector3(0.12f, 0.06f, size), frame, collider: false);
            Placeholder.Box("Marco del tragaluz", parent, c + new Vector3(-size / 2f - 0.06f, -0.03f, 0f), new Vector3(0.12f, 0.06f, size), frame, collider: false);
            var l = new GameObject("Luz del tragaluz").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = c + Vector3.down * 0.1f;
            l.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            l.type = LightType.Spot;
            l.spotAngle = 110f;
            l.range = 7f;
            l.intensity = 2.6f;
            l.color = new Color(0.92f, 1f, 1f);
            l.shadows = LightShadows.None;
        }

        /// <summary>La columna rosa y el tobogán de caracol azul de antes, en esquinas libres del cuarto grande.</summary>
        static void PoolToys(Transform parent, Rect box, Rect? basin, List<Rect> keep)
        {
            var spots = new List<Vector3>();
            foreach (var corner in new[] { new Vector2(box.xMin + 1.3f, box.yMax - 1.3f), new Vector2(box.xMax - 1.3f, box.yMax - 1.3f),
                         new Vector2(box.xMax - 1.3f, box.yMin + 1.3f), new Vector2(box.xMin + 1.3f, box.yMin + 1.3f) })
            {
                var foot = new Rect(corner.x - 1.1f, corner.y - 1.1f, 2.2f, 2.2f);
                bool ok = !(basin.HasValue && basin.Value.Overlaps(foot));
                foreach (var k in keep) if (ok && k.Overlaps(foot)) ok = false;
                if (ok) spots.Add(new Vector3(corner.x, 0f, corner.y));
            }
            if (spots.Count > 0)
                Placeholder.Shape(PrimitiveType.Cylinder, "Columna rosa", parent, spots[0] + Vector3.up * (WallH / 2f), new Vector3(0.6f, WallH / 2f, 0.6f),
                    Plain("pink_column", new Color(0.95f, 0.55f, 0.7f), 0.5f), collider: true);
            if (spots.Count > 1)
            {
                var blue = Plain("slide_blue", new Color(0.2f, 0.4f, 0.95f), 0.6f);
                var c = spots[1];
                for (int i = 0; i < 14; i++)
                {
                    float a = i * 0.55f;
                    var seg = Placeholder.Box("Tobogán", parent, c + new Vector3(Mathf.Cos(a) * 0.8f, 2.6f - i * 0.17f, Mathf.Sin(a) * 0.8f), new Vector3(0.7f, 0.06f, 0.45f), blue, collider: false);
                    seg.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 8f);
                }
                Placeholder.Shape(PrimitiveType.Cylinder, "Poste", parent, c + Vector3.up * 1.5f, new Vector3(0.15f, 1.5f, 0.15f), Plain("white_steel", new Color(0.85f, 0.85f, 0.83f), 0.5f), collider: true);
            }
        }

        /// <summary>
        /// El piso de una pieza no deja ver las albercas: se cambia por uno con huecos. Se ve como una sola
        /// superficie (el azulejo sigue alineado) y abajo lleva cajas de colisión por tramos.
        /// </summary>
        static void FloorWithHoles(Transform root, Transform group, float W, float H, List<Rect> holes)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Suelo" && t != root && t.GetComponent<Renderer>() != null && t.GetComponent<Renderer>().bounds.size.x > W - 0.5f)
                {
                    t.gameObject.SetActive(false);
                    Object.Destroy(t.gameObject);
                    break;
                }

            var xs = new List<float> { 0f, W };
            var zs = new List<float> { 0f, H };
            foreach (var h in holes) { xs.Add(h.xMin); xs.Add(h.xMax); zs.Add(h.yMin); zs.Add(h.yMax); }
            xs.Sort(); zs.Sort();
            var rects = new List<Rect>();
            for (int j = 0; j + 1 < zs.Count; j++)
            {
                if (zs[j + 1] - zs[j] < 0.001f) continue;
                float runStart = -1f, runEnd = -1f;
                for (int i = 0; i + 1 < xs.Count; i++)
                {
                    if (xs[i + 1] - xs[i] < 0.001f) continue;
                    var mid = new Vector2((xs[i] + xs[i + 1]) / 2f, (zs[j] + zs[j + 1]) / 2f);
                    bool hole = false;
                    foreach (var h in holes) if (h.Contains(mid)) { hole = true; break; }
                    if (!hole)
                    {
                        if (runStart < 0f) runStart = xs[i];
                        runEnd = xs[i + 1];
                    }
                    else if (runStart >= 0f)
                    {
                        rects.Add(Rect.MinMaxRect(runStart, zs[j], runEnd, zs[j + 1]));
                        runStart = -1f;
                    }
                }
                if (runStart >= 0f) rects.Add(Rect.MinMaxRect(runStart, zs[j], runEnd, zs[j + 1]));
            }

            var floor = new GameObject("Suelo con albercas");
            floor.transform.SetParent(group, false);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var r in rects)
            {
                int b = verts.Count;
                verts.Add(new Vector3(r.xMin, 0f, r.yMin));
                verts.Add(new Vector3(r.xMin, 0f, r.yMax));
                verts.Add(new Vector3(r.xMax, 0f, r.yMax));
                verts.Add(new Vector3(r.xMax, 0f, r.yMin));
                foreach (var v in verts.GetRange(b, 4)) uvs.Add(new Vector2(v.x, v.z) / 2f);
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);

                var col = new GameObject("Colisión del piso");
                col.transform.SetParent(floor.transform, false);
                var bc = col.AddComponent<BoxCollider>();
                bc.center = new Vector3(r.center.x, -0.1f, r.center.y);
                bc.size = new Vector3(r.width, 0.2f, r.height);
            }
            var mesh = new Mesh { name = "Suelo con albercas" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            floor.AddComponent<MeshFilter>().sharedMesh = mesh;
            floor.AddComponent<MeshRenderer>().sharedMaterial = TileMat(new Vector2(2f, 2f));
        }

        /// <summary>Arcos redondeados en los pasos entre cuartos, del mismo azulejo (sin marco de madera).</summary>
        static void Arches(HouseArea area, Transform root, Transform group)
        {
            foreach (Transform t in root)
                if (t.name == "Arco")
                    foreach (Transform c in t)
                        if (c.name == "Marco") c.gameObject.SetActive(false);

            const float gap = 2.2f, top = 2.2f, rise = 0.55f;
            float half = gap / 2f;
            float R = (half * half + rise * rise) / (2f * rise);
            float cy = top - R;
            var mat = TileMat(new Vector2(gap, rise));
            foreach (var d in area.DoorSides())
            {
                if (d.Kind != DoorKind.Arch) continue;
                var fwd = DirUtil.Forward(d.Side);
                var arch = new GameObject("Arco redondo").transform;
                arch.SetParent(group, false);
                arch.localPosition = FloorBuilder.CellCenter(d.Cell) + fwd * (Cell / 2f);
                arch.localRotation = Quaternion.LookRotation(fwd);
                const int n = 18;
                float sw = gap / n;
                for (int i = 0; i < n; i++)
                {
                    float x = -half + (i + 0.5f) * sw;
                    float y = cy + Mathf.Sqrt(Mathf.Max(0f, R * R - x * x));
                    float h = top - y;
                    if (h < 0.01f) continue;
                    Placeholder.Box("Arco", arch, new Vector3(x, y + h / 2f, 0f), new Vector3(sw + 0.002f, h, WallT + 0.02f), mat, collider: false);
                }
            }
        }
    }
}
