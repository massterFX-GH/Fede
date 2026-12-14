using System.Collections.Generic;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>
    /// Genera la distribución de un piso a partir de una semilla y la profundidad.
    /// Es C# puro y determinista: la misma semilla y profundidad dan siempre el mismo piso.
    /// </summary>
    public static class MazeGenerator
    {
        public const int FirstDepth = 6;

        public static FloorLayout Generate(int seed, int depth)
        {
            // Si algo sale mal (piso sin recorrer), se reintenta con otra semilla derivada.
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var layout = TryGenerate(seed + attempt * 7919, depth);
                if (layout != null) return layout;
            }
            Debug.LogError("[Sotano6] No se pudo generar un piso válido; se usa el último intento sin validar.");
            return TryGenerate(seed, depth, validate: false);
        }

        static FloorLayout TryGenerate(int seed, int depth, bool validate = true)
        {
            var rng = new System.Random(seed);
            int level = Mathf.Max(0, depth - FirstDepth);
            int size = Mathf.Min(8 + level, 20);
            var layout = new FloorLayout(size, size, seed, depth);

            CarveMaze(layout, rng);
            AddLoops(layout, rng, Mathf.RoundToInt(size * size * 0.12f));
            AddRooms(layout, rng, 1 + size / 6);

            // Llegada en una esquina al azar; el ascensor en la celda más lejana.
            var corners = new[]
            {
                new Vector2Int(0, 0), new Vector2Int(size - 1, 0),
                new Vector2Int(0, size - 1), new Vector2Int(size - 1, size - 1)
            };
            layout.Spawn = corners[rng.Next(corners.Length)];
            var fromSpawn = layout.DistanceMap(layout.Spawn);

            if (validate && !AllReachable(layout, fromSpawn)) return null;

            layout.Elevator = Farthest(layout, fromSpawn);

            int fuseCount = Mathf.Min(3 + level / 3, 6);
            PlaceSpread(layout, rng, fuseCount, new List<Vector2Int> { layout.Spawn, layout.Elevator }, layout.Fuses);

            PlaceHidingSpots(layout, rng, fromSpawn);
            PlaceClownSpawns(layout, fromSpawn);
            PlaceLights(layout, rng);
            return layout;
        }

        /// <summary>Laberinto perfecto con "recursive backtracker" iterativo.</summary>
        static void CarveMaze(FloorLayout l, System.Random rng)
        {
            var visited = new bool[l.Width, l.Height];
            var stack = new Stack<Vector2Int>();
            var start = new Vector2Int(rng.Next(l.Width), rng.Next(l.Height));
            visited[start.x, start.y] = true;
            stack.Push(start);
            var options = new List<Dir>(4);

            while (stack.Count > 0)
            {
                var c = stack.Peek();
                options.Clear();
                foreach (var d in DirUtil.Cardinals)
                {
                    var n = c + DirUtil.Offset(d);
                    if (l.InBounds(n) && !visited[n.x, n.y]) options.Add(d);
                }

                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                var pick = options[rng.Next(options.Count)];
                var next = c + DirUtil.Offset(pick);
                l.Connect(c, pick);
                visited[next.x, next.y] = true;
                stack.Push(next);
            }
        }

        /// <summary>Abre paredes extra para crear bucles: sin bucles no se puede escapar de una persecución.</summary>
        static void AddLoops(FloorLayout l, System.Random rng, int count)
        {
            int guard = count * 10;
            while (count > 0 && guard-- > 0)
            {
                var c = new Vector2Int(rng.Next(l.Width), rng.Next(l.Height));
                var d = DirUtil.Cardinals[rng.Next(4)];
                var n = c + DirUtil.Offset(d);
                if (!l.InBounds(n) || l.IsOpen(c, d)) continue;
                l.Connect(c, d);
                count--;
            }
        }

        /// <summary>Habitaciones de 2×2: se abren las paredes internas de cuatro celdas.</summary>
        static void AddRooms(FloorLayout l, System.Random rng, int count)
        {
            int guard = count * 20;
            while (count > 0 && guard-- > 0)
            {
                int x = rng.Next(l.Width - 1);
                int y = rng.Next(l.Height - 1);
                if (l.Room[x, y] || l.Room[x + 1, y] || l.Room[x, y + 1] || l.Room[x + 1, y + 1]) continue;

                var a = new Vector2Int(x, y);
                l.Connect(a, Dir.E);
                l.Connect(a, Dir.N);
                l.Connect(new Vector2Int(x + 1, y + 1), Dir.S);
                l.Connect(new Vector2Int(x + 1, y + 1), Dir.W);
                l.Room[x, y] = l.Room[x + 1, y] = l.Room[x, y + 1] = l.Room[x + 1, y + 1] = true;
                count--;
            }
        }

        static bool AllReachable(FloorLayout l, int[,] dist)
        {
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    if (dist[x, y] < 0) return false;
            return true;
        }

        static Vector2Int Farthest(FloorLayout l, int[,] dist)
        {
            var best = l.Spawn;
            int bestD = -1;
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    if (dist[x, y] > bestD)
                    {
                        bestD = dist[x, y];
                        best = new Vector2Int(x, y);
                    }
            return best;
        }

        /// <summary>
        /// Reparte <paramref name="count"/> celdas lo más lejos posible entre sí y de las ya ocupadas
        /// (muestreo del punto más lejano, con un poco de azar para que no sea predecible).
        /// </summary>
        static void PlaceSpread(FloorLayout l, System.Random rng, int count, List<Vector2Int> occupied, List<Vector2Int> output)
        {
            var minDist = new int[l.Width, l.Height];
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    minDist[x, y] = int.MaxValue;

            void Absorb(Vector2Int c)
            {
                var d = l.DistanceMap(c);
                for (int x = 0; x < l.Width; x++)
                    for (int y = 0; y < l.Height; y++)
                        if (d[x, y] >= 0 && d[x, y] < minDist[x, y]) minDist[x, y] = d[x, y];
            }

            foreach (var c in occupied) Absorb(c);

            for (int i = 0; i < count; i++)
            {
                Vector2Int best = l.Spawn;
                float bestScore = float.MinValue;
                for (int x = 0; x < l.Width; x++)
                    for (int y = 0; y < l.Height; y++)
                    {
                        if (minDist[x, y] == 0) continue;
                        float score = minDist[x, y] + (float)rng.NextDouble() * 2.5f;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = new Vector2Int(x, y);
                        }
                    }
                output.Add(best);
                Absorb(best);
            }
        }

        /// <summary>Escondites en callejones sin salida y habitaciones, nunca en la llegada ni en el ascensor.</summary>
        static void PlaceHidingSpots(FloorLayout l, System.Random rng, int[,] fromSpawn)
        {
            int target = Mathf.Max(3, l.Width * l.Height / 6);
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (c == l.Spawn || c == l.Elevator || l.Fuses.Contains(c)) continue;
                    // Hace falta al menos una pared para apoyar el casillero.
                    if (DirUtil.Count(l.Open[x, y]) >= 4) continue;
                    bool deadEnd = DirUtil.Count(l.Open[x, y]) == 1;
                    if (deadEnd || l.Room[x, y] || rng.NextDouble() < 0.15) candidates.Add(c);
                }

            Shuffle(candidates, rng);
            for (int i = 0; i < candidates.Count && l.HidingSpots.Count < target; i++)
                l.HidingSpots.Add(candidates[i]);
        }

        /// <summary>Los payasos aparecen en la mitad más lejana del piso.</summary>
        static void PlaceClownSpawns(FloorLayout l, int[,] fromSpawn)
        {
            int max = 0;
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    max = Mathf.Max(max, fromSpawn[x, y]);

            int threshold = Mathf.CeilToInt(max * 0.6f);
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    if (fromSpawn[x, y] >= threshold) l.ClownSpawns.Add(new Vector2Int(x, y));
        }

        static void PlaceLights(FloorLayout l, System.Random rng)
        {
            const int maxLights = 14;
            var cells = new List<Vector2Int>();
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    cells.Add(new Vector2Int(x, y));
            Shuffle(cells, rng);
            for (int i = 0; i < cells.Count && l.Lights.Count < maxLights; i++)
                l.Lights.Add(cells[i]);
        }

        static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
