using System.Collections.Generic;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Caminos sobre la cuadrícula del piso. Como el laberinto es una cuadrícula, una búsqueda en anchura basta
    /// y no hace falta NavMesh.
    /// </summary>
    public static class GridPath
    {
        public static bool Find(FloorLayout l, Vector2Int from, Vector2Int to, List<Vector2Int> path)
        {
            path.Clear();
            if (!l.InBounds(from) || !l.InBounds(to)) return false;
            if (from == to)
            {
                path.Add(to);
                return true;
            }

            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var q = new Queue<Vector2Int>();
            q.Enqueue(from);
            prev[from] = from;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (c == to) break;
                foreach (var n in l.Neighbours(c))
                {
                    if (prev.ContainsKey(n)) continue;
                    prev[n] = c;
                    q.Enqueue(n);
                }
            }

            if (!prev.ContainsKey(to)) return false;
            for (var c = to; c != from; c = prev[c]) path.Add(c);
            path.Reverse();
            return true;
        }

        public static Vector2Int RandomCell(FloorLayout l) => new Vector2Int(Random.Range(0, l.Width), Random.Range(0, l.Height));
    }
}
