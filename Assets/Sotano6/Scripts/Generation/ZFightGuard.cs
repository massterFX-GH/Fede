using System.Collections.Generic;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>
    /// Desfase contra el "parpadeo" (z-fighting). Pedido del usuario (18 dic): "asegúrate de desfasar un poco todo";
    /// en el iPhone se veían manchas en escalera en una pared.
    /// Busca caras de piezas distintas que miran hacia el mismo lado, están en el mismo plano (a menos de
    /// <see cref="Fight"/>) y se enciman; la pieza de cara más chica (calcomanía, zoclo, marco, dintel) se adelanta
    /// unos milímetros hacia donde mira. Revisa paredes, pisos, techos, muebles, arte y letreros: todo lo que se arma
    /// al construir la zona. No toca lo que es a propósito (pantallas, albercas, objetos, payasos, puertas que giran).
    /// </summary>
    [AutoStaticsCleanup]
    public static class ZFightGuard
    {
        public static bool Enabled = true;
        public static bool Log = true;

        /// <summary>Dos caras paralelas a menos de esto pelean por verse (en el teléfono, la profundidad es menos precisa).</summary>
        public const float Fight = 0.0025f;
        /// <summary>Separación con la que queda la pieza adelantada.</summary>
        public const float Nudge = 0.006f;
        const float MinOverlap = 0.01f;   // las caras deben encimarse al menos 1 cm por lado
        const int MaxTris = 3000;         // mallas más grandes se revisan como caja

        public struct Pair
        {
            public Renderer a, b;          // a = la que se movería (cara más chica)
            public float gap;              // separación actual entre los planos (m)
            public Vector3 normal, at;
            public Vector2 overlap;
        }

        struct LocalPlane { public Vector3 n, c0, c1, c2, c3; }

        struct Face
        {
            public int r;
            public Vector3 n;
            public float d, area;
            public Vector2 min, max;
            public Vector3 u, v;
        }

        static readonly Dictionary<Mesh, LocalPlane[]> _cache = new Dictionary<Mesh, LocalPlane[]>();

        static readonly string[] SkipNames =
        {
            "Pantalla de cámaras", "Rondana", "Por dentro", "Escalera de bomberos", "Pantalla del cuarto donde despiertas",
            "Poolrooms", "Suelo con albercas", "Cono de luz", "Bisagra", "Haz"
        };

        static bool Skip(Transform t, HashSet<Transform> roots)
        {
            for (; t != null; t = t.parent)
            {
                if (roots.Contains(t)) return false;
                // Lo apagado también cuenta: los pasos entre zonas se prenden y apagan durante el juego.
                string n = t.name;
                foreach (var s in SkipNames) if (n == s) return true;
                if (n.StartsWith("Puesto:") || n.StartsWith("Objeto") || n.StartsWith("Item") || n.StartsWith("Payaso") || n.StartsWith("Clown")) return true;
            }
            return false;
        }

        /// <summary>Busca y corrige (hasta seis pasadas). Devuelve cuántas piezas se movieron.</summary>
        public static int Run(params Transform[] roots)
        {
            if (!Enabled || roots == null) return 0;
            _cache.Clear();
            var sb = Log ? new StringBuilder() : null;
            int moved = 0;
            for (int pass = 0; pass < 6; pass++)
            {
                var pairs = Scan(roots, Fight, false);
                var done = new HashSet<Renderer>();
                foreach (var p in pairs)
                {
                    if (done.Contains(p.a) || done.Contains(p.b)) continue;
                    Fix(p);
                    done.Add(p.a);
                    moved++;
                    if (sb != null && moved <= 30)
                        sb.Append("  ").Append(PathOf(p.a.transform)).Append("  vs  ").Append(PathOf(p.b.transform))
                          .Append($"  ({p.gap * 1000f:+0.0;-0.0} mm)\n");
                }
                if (done.Count == 0) break;
            }
            if (sb != null && moved > 0)
                Debug.Log($"[ZFight] {(roots.Length > 0 && roots[0] != null ? roots[0].name : "?")}: {moved} piezas desfasadas\n{sb}");
            return moved;
        }

        /// <summary>
        /// Separa la cara de "a" de la de "b". Una caja gruesa (muro, dintel, tramo de muro de un marco) se acorta
        /// por ese lado: no se recorre entera, así no abre rendijas en el otro extremo. Lo delgado (zoclo, marco,
        /// calcomanía, cuadro) o lo que no es caja se adelanta hacia donde mira.
        /// </summary>
        static void Fix(Pair p)
        {
            var tr = p.a.transform;
            var mf = p.a.GetComponent<MeshFilter>();
            // Pieza repetida en el mismo lugar (dos zonas arman el mismo marco): se apaga una; su colisión se queda.
            var mfb = p.b.GetComponent<MeshFilter>();
            if (mf != null && mfb != null && mf.sharedMesh == mfb.sharedMesh && p.a.sharedMaterial == p.b.sharedMaterial
                && Same(tr.localToWorldMatrix, p.b.transform.localToWorldMatrix))
            {
                p.a.enabled = false;
                return;
            }
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name == "Cube")
            {
                var m = tr.localToWorldMatrix;
                int best = -1; float bestDot = 0f, ext = 0f;
                for (int k = 0; k < 3; k++)
                {
                    var axis = Vector3.zero; axis[k] = 1f;
                    var w = m.MultiplyVector(axis);
                    float dot = Mathf.Abs(Vector3.Dot(w.normalized, p.normal));
                    if (dot > bestDot) { bestDot = dot; best = k; ext = w.magnitude; }
                }
                float delta = Nudge + p.gap; // la cara se mete hasta quedar Nudge detrás de la otra
                if (best >= 0 && bestDot > 0.99f && ext > 0.05f && delta < ext * 0.25f)
                {
                    var s = tr.localScale;
                    s[best] *= (ext - delta) / ext;
                    tr.localScale = s;
                    tr.position -= p.normal * (delta * 0.5f);
                    return;
                }
            }
            // La cara de "a" queda Nudge por delante de la de "b".
            tr.position += p.normal * (Nudge - p.gap);
        }

        static bool Same(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++) if (Mathf.Abs(a[i] - b[i]) > 0.002f) return false;
            return true;
        }

        /// <summary>
        /// Pares de caras encimadas: misma normal, planos a menos de <paramref name="fight"/> y traslape de al menos 1 cm.
        /// <paramref name="readAll"/>: lee también mallas sin lectura (solo sirve en el editor).
        /// </summary>
        public static List<Pair> Scan(Transform[] roots, float fight, bool readAll)
        {
            var rootSet = new HashSet<Transform>();
            foreach (var r in roots) if (r != null) rootSet.Add(r);
            var rends = new List<Renderer>();
            var rootY = new List<float>();
            var faces = new List<Face>();
            var buckets = new Dictionary<(int, int, int, int), List<int>>();
            _solids.Clear();
            _grid.Clear();
            foreach (var root in rootSet)
                foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!mr.enabled || Skip(mr.transform, rootSet)) continue;
                    var mf = mr.GetComponent<MeshFilter>();
                    var mesh = mf != null ? mf.sharedMesh : null;
                    if (mesh == null) continue;
                    if (mesh.name == "Cube") AddSolid(mr.transform.localToWorldMatrix, rends.Count);
                    var planes = Planes(mesh, readAll);
                    int ri = rends.Count;
                    rends.Add(mr);
                    rootY.Add(root.position.y);
                    var tr = mr.transform;
                    var l2w = tr.localToWorldMatrix;
                    var nm = tr.worldToLocalMatrix.transpose;
                    foreach (var lp in planes)
                    {
                        var n = nm.MultiplyVector(lp.n);
                        if (n.sqrMagnitude < 1e-10f) continue;
                        n.Normalize();
                        var key = Key(n);
                        var kn = new Vector3(key.Item1, key.Item2, key.Item3).normalized;
                        Basis(kn, out var u, out var v);
                        var w0 = l2w.MultiplyPoint3x4(lp.c0); var w1 = l2w.MultiplyPoint3x4(lp.c1);
                        var w2 = l2w.MultiplyPoint3x4(lp.c2); var w3 = l2w.MultiplyPoint3x4(lp.c3);
                        var f = new Face { r = ri, n = n, u = u, v = v, d = Vector3.Dot(n, (w0 + w1 + w2 + w3) * 0.25f) };
                        f.min = f.max = new Vector2(Vector3.Dot(w0, u), Vector3.Dot(w0, v));
                        Grow(ref f, w1, u, v); Grow(ref f, w2, u, v); Grow(ref f, w3, u, v);
                        var s = f.max - f.min;
                        if (s.x < MinOverlap || s.y < MinOverlap) continue;
                        f.area = s.x * s.y;
                        int fi = faces.Count;
                        faces.Add(f);
                        var bk = (key.Item1, key.Item2, key.Item3, Mathf.FloorToInt(f.d / 0.01f));
                        if (!buckets.TryGetValue(bk, out var list)) buckets[bk] = list = new List<int>();
                        list.Add(fi);
                    }
                }

            var pairs = new List<Pair>();
            var seen = new HashSet<(int, int)>();
            foreach (var kv in buckets)
            {
                var k = kv.Key;
                foreach (int i in kv.Value)
                {
                    var a = faces[i];
                    for (int dk = 0; dk <= 1; dk++)
                    {
                        if (!buckets.TryGetValue((k.Item1, k.Item2, k.Item3, k.Item4 + dk), out var other)) continue;
                        foreach (int j in other)
                        {
                            if (dk == 0 && j <= i) continue;
                            var b = faces[j];
                            if (a.r == b.r || Vector3.Dot(a.n, b.n) < 0.9995f) continue;
                            float gap = a.d - b.d;
                            if (Mathf.Abs(gap) >= fight) continue;
                            float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x);
                            float oy = Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y);
                            if (ox < MinOverlap || oy < MinOverlap) continue;
                            int ra = a.r, rb = b.r;
                            // La base de lo que está en el piso y la punta de lo que llega al techo (muros, zoclos): no se ven.
                            if (Mathf.Abs(a.n.y) > 0.9f)
                            {
                                float h = a.d / a.n.y - rootY[ra];
                                if ((a.n.y < 0f && Mathf.Abs(h) < 0.015f) || (a.n.y > 0f && Mathf.Abs(h - FloorBuilder.WallHeight) < 0.015f)) continue;
                            }
                            // Caras que nadie ve (la base de un muro hundida en el piso, la punta metida en el techo,
                            // el canto de un tramo dentro del muro de al lado) no parpadean: no se tocan.
                            float x0 = Mathf.Max(a.min.x, b.min.x), x1 = Mathf.Min(a.max.x, b.max.x);
                            float y0 = Mathf.Max(a.min.y, b.min.y), y1 = Mathf.Min(a.max.y, b.max.y);
                            if (!Visible(a, x0, x1, y0, y1, ra, rb, out var at)) continue;
                            if (!seen.Add(ra < rb ? (ra, rb) : (rb, ra))) continue;
                            // Se mueve la de cara más chica (la decoración sobre la pared, no al revés).
                            bool aMoves = a.area < b.area || (Mathf.Approximately(a.area, b.area) && ra > rb);
                            var mover = aMoves ? a : b;
                            var still = aMoves ? b : a;
                            pairs.Add(new Pair
                            {
                                a = rends[mover.r], b = rends[still.r], gap = mover.d - still.d, normal = mover.n,
                                overlap = new Vector2(ox, oy),
                                at = at
                            });
                        }
                    }
                }
            }
            return pairs;
        }

        // ---------- Piezas sólidas (cajas) que tapan caras ----------

        const float GridCell = 2f;
        static readonly List<(Matrix4x4 w2l, int r)> _solids = new List<(Matrix4x4, int)>();
        static readonly Dictionary<(int, int, int), List<int>> _grid = new Dictionary<(int, int, int), List<int>>();

        static void AddSolid(Matrix4x4 l2w, int r)
        {
            int idx = _solids.Count;
            _solids.Add((l2w.inverse, r));
            Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
            for (int c = 0; c < 8; c++)
            {
                var p = l2w.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? -0.5f : 0.5f, (c & 2) == 0 ? -0.5f : 0.5f, (c & 4) == 0 ? -0.5f : 0.5f));
                mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p);
            }
            int ax = Mathf.FloorToInt(mn.x / GridCell), bx = Mathf.FloorToInt(mx.x / GridCell);
            int ay = Mathf.FloorToInt(mn.y / GridCell), by = Mathf.FloorToInt(mx.y / GridCell);
            int az = Mathf.FloorToInt(mn.z / GridCell), bz = Mathf.FloorToInt(mx.z / GridCell);
            if ((long)(bx - ax + 1) * (by - ay + 1) * (bz - az + 1) > 20000) return; // demasiado grande: no tapa nada útil
            for (int x = ax; x <= bx; x++)
                for (int y = ay; y <= by; y++)
                    for (int z = az; z <= bz; z++)
                    {
                        if (!_grid.TryGetValue((x, y, z), out var l)) _grid[(x, y, z)] = l = new List<int>();
                        l.Add(idx);
                    }
        }

        static bool Inside(Vector3 p, int skipA, int skipB)
        {
            if (!_grid.TryGetValue((Mathf.FloorToInt(p.x / GridCell), Mathf.FloorToInt(p.y / GridCell), Mathf.FloorToInt(p.z / GridCell)), out var l)) return false;
            foreach (int i in l)
            {
                var s = _solids[i];
                if (s.r == skipA || s.r == skipB) continue;
                var q = s.w2l.MultiplyPoint3x4(p);
                if (Mathf.Abs(q.x) < 0.5f && Mathf.Abs(q.y) < 0.5f && Mathf.Abs(q.z) < 0.5f) return true;
            }
            return false;
        }

        /// <summary>¿Se ve algún punto de la zona encimada? (centro y cuatro puntos hacia las esquinas, 1 cm afuera).</summary>
        static bool Visible(Face a, float x0, float x1, float y0, float y1, int ra, int rb, out Vector3 at)
        {
            at = Vector3.zero;
            bool any = false;
            for (int s = 0; s < 5; s++)
            {
                float fx = s == 0 ? 0.5f : ((s & 1) == 0 ? 0.1f : 0.9f);
                float fy = s == 0 ? 0.5f : (s < 3 ? 0.1f : 0.9f);
                var basePt = a.u * Mathf.Lerp(x0, x1, fx) + a.v * Mathf.Lerp(y0, y1, fy);
                var p = basePt + a.n * (a.d - Vector3.Dot(a.n, basePt));
                if (s == 0) at = p;
                if (!Inside(p + a.n * 0.012f, ra, rb)) { any = true; break; }
            }
            return any;
        }

        static void Grow(ref Face f, Vector3 w, Vector3 u, Vector3 v)
        {
            var p = new Vector2(Vector3.Dot(w, u), Vector3.Dot(w, v));
            f.min = Vector2.Min(f.min, p);
            f.max = Vector2.Max(f.max, p);
        }

        static (int, int, int) Key(Vector3 n) =>
            (Mathf.RoundToInt(n.x * 20f), Mathf.RoundToInt(n.y * 20f), Mathf.RoundToInt(n.z * 20f));

        static void Basis(Vector3 n, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            v = Vector3.Cross(n, u);
        }

        /// <summary>Planos de la malla (en coordenadas locales): las caras que comparten plano se juntan en un rectángulo.</summary>
        static LocalPlane[] Planes(Mesh mesh, bool readAll)
        {
            bool canRead = mesh.isReadable || (readAll && Application.isEditor);
            if (canRead && _cache.TryGetValue(mesh, out var cached)) return cached;
            if (!canRead) return Box(mesh.bounds);
            int[] tris;
            Vector3[] verts;
            try
            {
                verts = mesh.vertices;
                tris = mesh.triangles;
            }
            catch { return Box(mesh.bounds); }
            if (tris.Length / 3 > MaxTris || verts.Length == 0) { var box = Box(mesh.bounds); _cache[mesh] = box; return box; }

            var groups = new Dictionary<(int, int, int, int), (Vector3 n, float d, List<int> idx)>();
            for (int t = 0; t + 2 < tris.Length; t += 3)
            {
                var p0 = verts[tris[t]]; var p1 = verts[tris[t + 1]]; var p2 = verts[tris[t + 2]];
                var c = Vector3.Cross(p1 - p0, p2 - p0);
                if (c.sqrMagnitude < 1e-12f) continue;
                var n = c.normalized;
                float d = Vector3.Dot(n, p0);
                var key = (Mathf.RoundToInt(n.x * 50f), Mathf.RoundToInt(n.y * 50f), Mathf.RoundToInt(n.z * 50f), Mathf.RoundToInt(d * 500f));
                if (!groups.TryGetValue(key, out var g)) g = (n, d, new List<int>());
                g.idx.Add(tris[t]); g.idx.Add(tris[t + 1]); g.idx.Add(tris[t + 2]);
                groups[key] = g;
            }
            var result = new List<LocalPlane>(groups.Count);
            foreach (var g in groups.Values)
            {
                Basis(g.n, out var u, out var v);
                float u0 = float.MaxValue, u1 = float.MinValue, v0 = float.MaxValue, v1 = float.MinValue;
                foreach (int ix in g.idx)
                {
                    var p = verts[ix];
                    float pu = Vector3.Dot(p, u), pv = Vector3.Dot(p, v);
                    u0 = Mathf.Min(u0, pu); u1 = Mathf.Max(u1, pu); v0 = Mathf.Min(v0, pv); v1 = Mathf.Max(v1, pv);
                }
                var o = g.n * g.d;
                result.Add(new LocalPlane
                {
                    n = g.n,
                    c0 = o + u * u0 + v * v0, c1 = o + u * u1 + v * v0, c2 = o + u * u1 + v * v1, c3 = o + u * u0 + v * v1
                });
            }
            var arr = result.ToArray();
            _cache[mesh] = arr;
            return arr;
        }

        static LocalPlane[] Box(Bounds b)
        {
            var mn = b.min; var mx = b.max;
            var list = new LocalPlane[6];
            for (int ax = 0; ax < 3; ax++)
            {
                int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3;
                for (int s = 0; s < 2; s++)
                {
                    var n = Vector3.zero; n[ax] = s == 0 ? -1f : 1f;
                    float plane = s == 0 ? mn[ax] : mx[ax];
                    Vector3 P(float x1, float x2) { var p = Vector3.zero; p[ax] = plane; p[a1] = x1; p[a2] = x2; return p; }
                    list[ax * 2 + s] = new LocalPlane { n = n, c0 = P(mn[a1], mn[a2]), c1 = P(mx[a1], mn[a2]), c2 = P(mx[a1], mx[a2]), c3 = P(mn[a1], mx[a2]) };
                }
            }
            return list;
        }

        public static string PathOf(Transform t)
        {
            string s = t.name;
            for (int i = 0; i < 4 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
