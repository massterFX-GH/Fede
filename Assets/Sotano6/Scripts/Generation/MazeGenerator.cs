using System.Collections.Generic;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>
    /// Genera la distribución de un piso a partir de una semilla, la profundidad y el escenario.
    /// Es C# puro y determinista: la misma semilla y profundidad dan siempre el mismo piso.
    /// </summary>
    public static class MazeGenerator
    {
        public const int FirstDepth = ScenarioLibrary.PrologueDepth;

        struct StyleParams
        {
            public float loops;        // fracción de celdas con un atajo extra
            public float rooms;        // cuartos de 2×2 por cada 10 celdas
            public float straightBias; // 0..1, tendencia a seguir recto (pasillos largos)
            public int sizeBonus;      // celdas extra de lado
            public int arena;          // lado de la sala central (0 = no hay)
        }

        static StyleParams ParamsFor(LayoutStyle style)
        {
            switch (style)
            {
                case LayoutStyle.Tunnels: return new StyleParams { loops = 0.05f, rooms = 0f, straightBias = 0.55f };
                case LayoutStyle.Rooms: return new StyleParams { loops = 0.14f, rooms = 1.4f, straightBias = 0.2f };
                case LayoutStyle.Corridors: return new StyleParams { loops = 0.08f, rooms = 1.2f, straightBias = 0.85f };
                case LayoutStyle.House: return new StyleParams { loops = 0.2f, rooms = 2f, straightBias = 0.3f, sizeBonus = -1 };
                case LayoutStyle.Arena: return new StyleParams { loops = 0.18f, rooms = 0.3f, straightBias = 0.4f, sizeBonus = 2, arena = 4 };
                default: return new StyleParams { loops = 0.12f, rooms = 0.6f, straightBias = 0.3f };
            }
        }

        public static FloorLayout Generate(int seed, int depth, ScenarioDefinition scenario)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                var layout = TryGenerate(seed + attempt * 7919, depth, scenario, validate: true);
                if (layout != null) return layout;
            }
            Debug.LogError("[Sotano6] No se pudo generar un piso válido; se usa el último intento sin validar.");
            return TryGenerate(seed, depth, scenario, validate: false);
        }

        static FloorLayout TryGenerate(int seed, int depth, ScenarioDefinition scenario, bool validate)
        {
            var rng = new System.Random(seed);
            var p = ParamsFor(scenario.layout);
            int level = Mathf.Max(0, depth - 6);
            int size = Mathf.Clamp(8 + level / 2 + p.sizeBonus, 6, 20);
            var layout = new FloorLayout(size, size, seed, depth);

            CarveMaze(layout, rng, p.straightBias);
            AddLoops(layout, rng, Mathf.RoundToInt(size * size * p.loops));
            AddRooms(layout, rng, Mathf.RoundToInt(size * size / 10f * p.rooms));
            if (p.arena > 0) AddArena(layout, Mathf.Min(p.arena + level / 8, size - 4));

            var corners = new[]
            {
                new Vector2Int(0, 0), new Vector2Int(size - 1, 0),
                new Vector2Int(0, size - 1), new Vector2Int(size - 1, size - 1)
            };
            layout.Spawn = corners[rng.Next(corners.Length)];
            var fromSpawn = layout.DistanceMap(layout.Spawn);
            if (validate && !AllReachable(layout, fromSpawn)) return null;

            layout.Elevator = FarthestOutsideArena(layout, fromSpawn);

            var occupied = new List<Vector2Int> { layout.Spawn, layout.Elevator };
            int items = ObjectiveCount(scenario.objective, level);
            PlaceSpread(layout, rng, items, occupied, layout.Fuses, avoidArena: scenario.objective == ObjectiveType.Balls);
            occupied.AddRange(layout.Fuses);

            // Generadores: uno cada ~50 celdas, salvo en la casa.
            if (scenario.objective != ObjectiveType.FindExit)
            {
                PlaceSpread(layout, rng, Mathf.Max(1, size * size / 50), occupied, layout.Generators, avoidArena: true);
                occupied.AddRange(layout.Generators);
            }

            // Acertijo: desde el piso -8, uno de cada dos pisos normales tiene candado con código.
            bool special = scenario.layout == LayoutStyle.Arena || scenario.objective == ObjectiveType.FindExit;
            if (!special && depth >= 8 && rng.NextDouble() < 0.5)
            {
                layout.Code = $"{rng.Next(1, 10)}{rng.Next(0, 10)}{rng.Next(0, 10)}";
                PlaceSpread(layout, rng, 3, occupied, layout.CodeMarks, avoidArena: true);
                occupied.AddRange(layout.CodeMarks);
            }

            PlaceTraps(layout, rng, scenario.traps, level, occupied);
            PlaceHidingSpots(layout, rng, occupied);
            PlaceClownSpawns(layout, fromSpawn);
            PlaceLights(layout, rng);
            return layout;
        }

        static int ObjectiveCount(ObjectiveType type, int level)
        {
            switch (type)
            {
                case ObjectiveType.FindExit: return 0;
                case ObjectiveType.Candles: return 4;
                case ObjectiveType.Balls: return Mathf.Min(6 + level / 6, 10);
                default: return Mathf.Min(3 + level / 4, 6);
            }
        }

        /// <summary>Laberinto perfecto con "recursive backtracker". Con straightBias tiende a seguir recto.</summary>
        static void CarveMaze(FloorLayout l, System.Random rng, float straightBias)
        {
            var visited = new bool[l.Width, l.Height];
            var stack = new Stack<(Vector2Int cell, Dir from)>();
            var start = new Vector2Int(rng.Next(l.Width), rng.Next(l.Height));
            visited[start.x, start.y] = true;
            stack.Push((start, Dir.None));
            var options = new List<Dir>(4);

            while (stack.Count > 0)
            {
                var (c, lastDir) = stack.Peek();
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

                Dir pick = options[rng.Next(options.Count)];
                if (lastDir != Dir.None && options.Contains(lastDir) && rng.NextDouble() < straightBias) pick = lastDir;

                var next = c + DirUtil.Offset(pick);
                l.Connect(c, pick);
                visited[next.x, next.y] = true;
                stack.Push((next, pick));
            }
        }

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

        static void AddRooms(FloorLayout l, System.Random rng, int count)
        {
            int guard = count * 20;
            while (count > 0 && guard-- > 0)
            {
                int x = rng.Next(l.Width - 1);
                int y = rng.Next(l.Height - 1);
                if (l.Room[x, y] || l.Room[x + 1, y] || l.Room[x, y + 1] || l.Room[x + 1, y + 1]) continue;
                OpenBlock(l, new RectInt(x, y, 2, 2));
                count--;
            }
        }

        /// <summary>Sala grande en el centro: escenario del show o carpa del templo.</summary>
        static void AddArena(FloorLayout l, int side)
        {
            side = Mathf.Max(2, side);
            int x = (l.Width - side) / 2, y = (l.Height - side) / 2;
            l.Arena = new RectInt(x, y, side, side);
            OpenBlock(l, l.Arena);
        }

        static void OpenBlock(FloorLayout l, RectInt r)
        {
            for (int x = r.xMin; x < r.xMax; x++)
                for (int y = r.yMin; y < r.yMax; y++)
                {
                    var c = new Vector2Int(x, y);
                    l.Room[x, y] = true;
                    if (x + 1 < r.xMax) l.Connect(c, Dir.E);
                    if (y + 1 < r.yMax) l.Connect(c, Dir.N);
                }
        }

        static bool InArena(FloorLayout l, Vector2Int c) => l.Arena.width > 0 && l.Arena.Contains(c);

        static bool AllReachable(FloorLayout l, int[,] dist)
        {
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                    if (dist[x, y] < 0) return false;
            return true;
        }

        static Vector2Int FarthestOutsideArena(FloorLayout l, int[,] dist)
        {
            var best = l.Spawn;
            int bestD = -1;
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (InArena(l, c)) continue;
                    if (dist[x, y] > bestD)
                    {
                        bestD = dist[x, y];
                        best = c;
                    }
                }
            return best;
        }

        /// <summary>Reparte celdas lo más lejos posible entre sí y de las ocupadas, con algo de azar.</summary>
        static void PlaceSpread(FloorLayout l, System.Random rng, int count, List<Vector2Int> occupied, List<Vector2Int> output, bool avoidArena)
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
                Vector2Int best = new Vector2Int(-1, -1);
                float bestScore = float.MinValue;
                for (int x = 0; x < l.Width; x++)
                    for (int y = 0; y < l.Height; y++)
                    {
                        var c = new Vector2Int(x, y);
                        if (minDist[x, y] == 0) continue;
                        if (avoidArena && InArena(l, c)) continue;
                        float score = Mathf.Min(minDist[x, y], 12) + (float)rng.NextDouble() * 3f;
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = c;
                        }
                    }
                if (best.x < 0) break;
                output.Add(best);
                Absorb(best);
            }
        }

        static void PlaceTraps(FloorLayout l, System.Random rng, TrapKinds kinds, int level, List<Vector2Int> occupied)
        {
            if (kinds == TrapKinds.None) return;
            var available = new List<TrapKinds>();
            foreach (TrapKinds k in new[] { TrapKinds.Cameras, TrapKinds.Balloons, TrapKinds.MusicBoxes })
                if ((kinds & k) != 0) available.Add(k);

            int count = Mathf.Min(2 + level / 2 + l.Width / 4, 14);
            int guard = count * 20;
            var used = new HashSet<Vector2Int>(occupied);
            while (count > 0 && guard-- > 0)
            {
                var c = new Vector2Int(rng.Next(l.Width), rng.Next(l.Height));
                if (used.Contains(c)) continue;
                var kind = available[rng.Next(available.Count)];
                // Cámaras: necesitan una pared. Globos y cajas: mejor en pasillos.
                if (kind == TrapKinds.Cameras && DirUtil.Count(l.Open[c.x, c.y]) >= 4) continue;
                if (kind != TrapKinds.Cameras && l.Room[c.x, c.y]) continue;
                l.Traps.Add((c, kind));
                used.Add(c);
                count--;
            }
        }

        static void PlaceHidingSpots(FloorLayout l, System.Random rng, List<Vector2Int> occupied)
        {
            int target = Mathf.Max(3, l.Width * l.Height / 6);
            var candidates = new List<Vector2Int>();
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (occupied.Contains(c) || InArena(l, c)) continue;
                    if (DirUtil.Count(l.Open[x, y]) >= 4) continue;
                    bool deadEnd = DirUtil.Count(l.Open[x, y]) == 1;
                    if (deadEnd || l.Room[x, y] || rng.NextDouble() < 0.15) candidates.Add(c);
                }

            Shuffle(candidates, rng);
            for (int i = 0; i < candidates.Count && l.HidingSpots.Count < target; i++)
                l.HidingSpots.Add(candidates[i]);
        }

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
            // Una lámpara cada ~5 celdas (mínimo 14, máximo 40; sin sombras, Forward+ las aguanta): pisos grandes no se quedan a oscuras.
            int maxLights = Mathf.Clamp(l.Width * l.Height / 5, 14, 40);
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
