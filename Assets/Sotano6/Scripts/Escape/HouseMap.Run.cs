using System.Collections.Generic;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Lo que cambia en la casa cada noche:
    /// - la puerta pintada con gis (la entrada a los backrooms) aparece en una pared distinta;
    /// - los backrooms se generan al azar: cuartos de distintos tamaños, pasillos, oficina y el cuarto de toboganes.
    /// </summary>
    public partial class HouseArea
    {
        public const string ChalkLinkId = "puerta_gis";
        public const string ChalkBackId = "gis_regreso";

        /// <summary>Paredes exteriores de la casa donde puede aparecer la puerta de gis.</summary>
        static void ChalkSpot(int i, out string area, out Vector2Int cell, out Dir side)
        {
            switch (i)
            {
                case 0: area = Basement; cell = new Vector2Int(4, 0); side = Dir.E; break;  // búnker, donde estaba el elevador
                case 1: area = Upper; cell = new Vector2Int(4, 4); side = Dir.N; break;     // cuarto secreto
                case 2: area = Ground; cell = new Vector2Int(0, 2); side = Dir.W; break;    // cuarto de lavado
                default: area = Basement; cell = new Vector2Int(0, 1); side = Dir.W; break; // cimientos
            }
        }

        /// <summary>Arma lo que cambia en esta noche. Llamar antes de repartir acertijos y objetos.</summary>
        public static void SetupRun(int seed)
        {
            var rng = new System.Random(seed ^ 0x6A15);
            foreach (var a in All) a.Links.RemoveAll(l => l.Style == LinkStyle.ChalkDoor);

            ChalkSpot(rng.Next(4), out var areaId, out var cell, out var side);
            Get(areaId).AddLink(ChalkLinkId, cell.x, cell.y, side, Backrooms, ChalkBackId,
                "Cruzar la puerta pintada con gis", LinkStyle.ChalkDoor);

            RandomizeBackrooms(Get(Backrooms), rng, areaId);
        }

        /// <summary>Nombre de la zona donde quedó la puerta de gis esta noche.</summary>
        public static string ChalkArea
        {
            get
            {
                foreach (var a in All)
                    foreach (var l in a.Links)
                        if (l.Id == ChalkLinkId) return a.Id;
                return Basement;
            }
        }

        static void RandomizeBackrooms(HouseArea area, System.Random rng, string houseArea)
        {
            const int W = 7, H = 5;
            var grid = new char[W, H];
            const string letters = "YACOSMNGKFDE";
            int next = 0;

            // Cuartos rectangulares de tamaños al azar hasta llenar el plano.
            var order = new List<Vector2Int>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    order.Add(new Vector2Int(x, y));
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            foreach (var c in order)
            {
                if (grid[c.x, c.y] != '\0') continue;
                int w = 1 + rng.Next(3), h = 1 + rng.Next(3);
                if (rng.NextDouble() < 0.3) { if (rng.Next(2) == 0) { w = 4; h = 1; } else { w = 1; h = 3; } } // pasillos largos
                char key = next < letters.Length ? letters[next++] : '\0';
                for (int x = c.x; x < Mathf.Min(W, c.x + w); x++)
                    for (int y = c.y; y < Mathf.Min(H, c.y + h); y++)
                        if (grid[x, y] == '\0') grid[x, y] = key;
                if (key == '\0') grid[c.x, c.y] = '\0';
            }
            // Celdas que quedaron sueltas (o sin letra) se unen al cuarto vecino.
            bool changed = true;
            while (changed)
            {
                changed = false;
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                    {
                        if (grid[x, y] != '\0') continue;
                        foreach (var d in DirUtil.Cardinals)
                        {
                            var n = new Vector2Int(x, y) + DirUtil.Offset(d);
                            if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || grid[n.x, n.y] == '\0') continue;
                            grid[x, y] = grid[n.x, n.y];
                            changed = true;
                            break;
                        }
                    }
            }
            // Un cuarto puede haber quedado partido en dos pedazos: cada pedazo suelto se une a un vecino.
            FixSplitRooms(grid, W, H);
            // Si aun así quedó algún cuarto partido (al unir pedazos se puede partir otro), cada pedazo extra pasa a ser
            // un cuarto propio. Así todos los cuartos son de una pieza y el árbol de puertas llega a todos (antes
            // podía quedar un cuarto cerrado, sin salida).
            SplitLeftoverPieces(grid, W, H);

            var rows = new string[H];
            for (int y = 0; y < H; y++)
            {
                var chars = new char[W];
                for (int x = 0; x < W; x++) chars[x] = grid[x, y];
                rows[H - 1 - y] = new string(chars);
            }

            area.Rows = rows;
            area.Rooms.Clear();
            area.Doors.Clear();
            area.Links.Clear();

            var keys = new List<char>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    if (!keys.Contains(grid[x, y])) keys.Add(grid[x, y]);

            // Nombres y tipos: el cuarto más grande es el Nivel 0; uno es la oficina y otro el de toboganes.
            keys.Sort((a, b) => area.CellsOf(b).Count.CompareTo(area.CellsOf(a).Count));
            var names = new List<(string, RoomType)>
            {
                ("Nivel 0", RoomType.Backrooms), ("Cuarto de toboganes", RoomType.Slides), ("Oficina abandonada", RoomType.BackroomsOffice),
                ("Cuarto amarillo", RoomType.Backrooms), ("Pasillo infinito", RoomType.Backrooms), ("Sala de juntas", RoomType.BackroomsOffice),
                ("Pasillo húmedo", RoomType.Backrooms), ("Cuarto de las columnas", RoomType.Backrooms), ("Cuarto que zumba", RoomType.Backrooms),
                ("Pasillo sin fin", RoomType.Backrooms), ("Cuarto vacío", RoomType.Backrooms), ("Cuarto mojado", RoomType.Backrooms),
            };
            for (int i = 0; i < keys.Count; i++)
            {
                var (n, t) = names[Mathf.Min(i, names.Count - 1)];
                area.Room(keys[i], n, t);
            }

            // Puertas: un árbol que une todos los cuartos, más un par de atajos.
            var adj = new Dictionary<char, HashSet<char>>();
            foreach (var k in keys) adj[k] = new HashSet<char>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (x + 1 < W && grid[x + 1, y] != grid[x, y]) { adj[grid[x, y]].Add(grid[x + 1, y]); adj[grid[x + 1, y]].Add(grid[x, y]); }
                    if (y + 1 < H && grid[x, y + 1] != grid[x, y]) { adj[grid[x, y]].Add(grid[x, y + 1]); adj[grid[x, y + 1]].Add(grid[x, y]); }
                }
            var seen = new HashSet<char> { keys[0] };
            var frontier = new List<(char, char)>();
            foreach (var b in adj[keys[0]]) frontier.Add((keys[0], b));
            var pairs = new HashSet<(char, char)>();
            while (frontier.Count > 0)
            {
                int i = rng.Next(frontier.Count);
                var (a, b) = frontier[i];
                frontier.RemoveAt(i);
                if (seen.Contains(b)) continue;
                seen.Add(b);
                AddDoor(area, a, b, rng, pairs);
                foreach (var c in adj[b]) if (!seen.Contains(c)) frontier.Add((b, c));
            }
            int extra = 2;
            foreach (var a in keys)
                foreach (var b in adj[a])
                {
                    if (extra <= 0) break;
                    if (pairs.Contains((a, b)) || pairs.Contains((b, a)) || rng.NextDouble() > 0.25) continue;
                    AddDoor(area, a, b, rng, pairs);
                    extra--;
                }

            // Pasos: la puerta de gis de regreso y el tobogán a la alberca, en paredes exteriores de cuartos distintos.
            var edges = new List<(Vector2Int, Dir)>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    foreach (var d in DirUtil.Cardinals)
                    {
                        var n = new Vector2Int(x, y) + DirUtil.Offset(d);
                        if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H) edges.Add((new Vector2Int(x, y), d));
                    }
            var (backCell, backSide) = edges[rng.Next(edges.Count)];
            (Vector2Int, Dir) slide = edges[0];
            float bestD = -1f;
            foreach (var e in edges)
            {
                if (grid[e.Item1.x, e.Item1.y] == grid[backCell.x, backCell.y]) continue;
                float dd = (e.Item1 - backCell).sqrMagnitude + (float)rng.NextDouble() * 4f;
                if (dd > bestD) { bestD = dd; slide = e; }
            }
            area.AddLink(ChalkBackId, backCell.x, backCell.y, backSide, houseArea, ChalkLinkId, "Cruzar la puerta de gis de regreso a la casa", LinkStyle.ChalkDoor);
            area.AddLink("tobogan_azul", slide.Item1.x, slide.Item1.y, slide.Item2, Pools, "salida_piscinas", "Tirarse por el tobogán azul", LinkStyle.Slide);
            // El cuarto del tobogán es el cuarto de toboganes.
            char slideRoom = grid[slide.Item1.x, slide.Item1.y];
            foreach (var r in area.Rooms.Values)
                if (r.Type == RoomType.Slides && r.Key != slideRoom) { r.Type = RoomType.Backrooms; r.Name = "Cuarto amarillo"; }
            area.Rooms[slideRoom].Type = RoomType.Slides;
            area.Rooms[slideRoom].Name = "Cuarto de toboganes";
        }

        static void AddDoor(HouseArea area, char a, char b, System.Random rng, HashSet<(char, char)> pairs)
        {
            double r = rng.NextDouble();
            var kind = r < 0.55 ? DoorKind.Arch : r < 0.8 ? DoorKind.Open : DoorKind.Door;
            area.Door(a, b, kind);
            pairs.Add((a, b));
        }

        static void SplitLeftoverPieces(char[,] grid, int w, int h)
        {
            const string spare = "abcdefghijklmnopqrstuvwxyz0123456789";
            var used = new HashSet<char>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    used.Add(grid[x, y]);
            int s = 0;
            var visited = new bool[w, h];
            var firstPiece = new HashSet<char>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (visited[x, y]) continue;
                    char k = grid[x, y];
                    var piece = new List<Vector2Int>();
                    var q = new Queue<Vector2Int>();
                    q.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue();
                        piece.Add(c);
                        foreach (var d in DirUtil.Cardinals)
                        {
                            var n = c + DirUtil.Offset(d);
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || visited[n.x, n.y] || grid[n.x, n.y] != k) continue;
                            visited[n.x, n.y] = true;
                            q.Enqueue(n);
                        }
                    }
                    if (firstPiece.Add(k)) continue;
                    while (s < spare.Length && used.Contains(spare[s])) s++;
                    if (s >= spare.Length) break;
                    char nk = spare[s++];
                    used.Add(nk);
                    foreach (var c in piece) grid[c.x, c.y] = nk;
                }
        }

        static void FixSplitRooms(char[,] grid, int w, int h)
        {
            var visited = new bool[w, h];
            var firstPiece = new HashSet<char>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (visited[x, y]) continue;
                    char k = grid[x, y];
                    var piece = new List<Vector2Int>();
                    var q = new Queue<Vector2Int>();
                    q.Enqueue(new Vector2Int(x, y));
                    visited[x, y] = true;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue();
                        piece.Add(c);
                        foreach (var d in DirUtil.Cardinals)
                        {
                            var n = c + DirUtil.Offset(d);
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || visited[n.x, n.y] || grid[n.x, n.y] != k) continue;
                            visited[n.x, n.y] = true;
                            q.Enqueue(n);
                        }
                    }
                    if (firstPiece.Add(k)) continue;
                    // Segundo pedazo de la misma letra: se lo queda un cuarto vecino.
                    char other = '\0';
                    foreach (var c in piece)
                        foreach (var d in DirUtil.Cardinals)
                        {
                            var n = c + DirUtil.Offset(d);
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h) continue;
                            if (grid[n.x, n.y] != k && other == '\0') other = grid[n.x, n.y];
                        }
                    if (other == '\0') continue;
                    foreach (var c in piece) grid[c.x, c.y] = other;
                }
        }
    }
}
