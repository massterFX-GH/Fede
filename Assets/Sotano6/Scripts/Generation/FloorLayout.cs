using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>Direcciones de la cuadrícula. N = +Z, E = +X, S = -Z, W = -X.</summary>
    [Flags]
    public enum Dir
    {
        None = 0,
        N = 1,
        E = 2,
        S = 4,
        W = 8,
        All = N | E | S | W
    }

    public static class DirUtil
    {
        public static readonly Dir[] Cardinals = { Dir.N, Dir.E, Dir.S, Dir.W };

        public static Vector2Int Offset(Dir d)
        {
            switch (d)
            {
                case Dir.N: return new Vector2Int(0, 1);
                case Dir.E: return new Vector2Int(1, 0);
                case Dir.S: return new Vector2Int(0, -1);
                case Dir.W: return new Vector2Int(-1, 0);
                default: return Vector2Int.zero;
            }
        }

        public static Dir Opposite(Dir d)
        {
            switch (d)
            {
                case Dir.N: return Dir.S;
                case Dir.E: return Dir.W;
                case Dir.S: return Dir.N;
                case Dir.W: return Dir.E;
                default: return Dir.None;
            }
        }

        /// <summary>Gira una máscara de aberturas 90° en sentido horario (N→E→S→W→N).</summary>
        public static Dir RotateCW(Dir mask)
        {
            Dir r = Dir.None;
            if ((mask & Dir.N) != 0) r |= Dir.E;
            if ((mask & Dir.E) != 0) r |= Dir.S;
            if ((mask & Dir.S) != 0) r |= Dir.W;
            if ((mask & Dir.W) != 0) r |= Dir.N;
            return r;
        }

        public static int Count(Dir mask)
        {
            int c = 0;
            foreach (var d in Cardinals) if ((mask & d) != 0) c++;
            return c;
        }

        public static Vector3 Forward(Dir d)
        {
            var o = Offset(d);
            return new Vector3(o.x, 0f, o.y);
        }
    }

    /// <summary>Datos puros de un piso generado. No crea nada en la escena.</summary>
    public class FloorLayout
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int Seed;
        public readonly int Depth;

        /// <summary>Aberturas de cada celda hacia sus vecinas.</summary>
        public readonly Dir[,] Open;

        /// <summary>Celdas que forman parte de una habitación grande.</summary>
        public readonly bool[,] Room;

        public Vector2Int Spawn;
        public Vector2Int Elevator;
        public readonly List<Vector2Int> Fuses = new List<Vector2Int>();
        public readonly List<Vector2Int> HidingSpots = new List<Vector2Int>();
        public readonly List<Vector2Int> ClownSpawns = new List<Vector2Int>();
        public readonly List<Vector2Int> Lights = new List<Vector2Int>();

        /// <summary>Celdas de los objetos del objetivo (fusibles, velas o pelotas).</summary>
        public List<Vector2Int> ObjectiveItems => Fuses;

        /// <summary>Generadores manuales: dan energía pero hacen mucho ruido.</summary>
        public readonly List<Vector2Int> Generators = new List<Vector2Int>();

        /// <summary>Trampas por celda.</summary>
        public readonly List<(Vector2Int cell, TrapKinds kind)> Traps = new List<(Vector2Int, TrapKinds)>();

        /// <summary>Gran sala central (show, templo). Ancho 0 = no hay.</summary>
        public RectInt Arena;

        /// <summary>Código de 3 cifras para el candado del ascensor. Vacío = sin candado.</summary>
        public string Code = "";
        public readonly List<Vector2Int> CodeMarks = new List<Vector2Int>();

        public FloorLayout(int width, int height, int seed, int depth)
        {
            Width = width;
            Height = height;
            Seed = seed;
            Depth = depth;
            Open = new Dir[width, height];
            Room = new bool[width, height];
        }

        public bool InBounds(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < Width && c.y < Height;

        public bool IsOpen(Vector2Int c, Dir d) => InBounds(c) && (Open[c.x, c.y] & d) != 0;

        public void Connect(Vector2Int a, Dir d)
        {
            var b = a + DirUtil.Offset(d);
            if (!InBounds(a) || !InBounds(b)) return;
            Open[a.x, a.y] |= d;
            Open[b.x, b.y] |= DirUtil.Opposite(d);
        }

        public IEnumerable<Vector2Int> Neighbours(Vector2Int c)
        {
            foreach (var d in DirUtil.Cardinals)
                if (IsOpen(c, d)) yield return c + DirUtil.Offset(d);
        }

        /// <summary>Distancia en celdas desde <paramref name="from"/> a todas las demás (-1 = inalcanzable).</summary>
        public int[,] DistanceMap(Vector2Int from)
        {
            var dist = new int[Width, Height];
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    dist[x, y] = -1;

            var q = new Queue<Vector2Int>();
            dist[from.x, from.y] = 0;
            q.Enqueue(from);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                foreach (var n in Neighbours(c))
                {
                    if (dist[n.x, n.y] >= 0) continue;
                    dist[n.x, n.y] = dist[c.x, c.y] + 1;
                    q.Enqueue(n);
                }
            }
            return dist;
        }
    }
}
