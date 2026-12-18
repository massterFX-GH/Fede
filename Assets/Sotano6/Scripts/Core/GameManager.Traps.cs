using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Escape;
using Sotano6.Gameplay;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Trampas que dejan los payasos mientras patrullan (modo escape): globos (agáchate), cascabeles en el piso
    /// (pasa agachado) y juguetes chillones (rodéalos). Si suenan, el payaso te oye.
    /// </summary>
    public partial class GameManager
    {
        Dictionary<ClownBrain, float> _trapTimers;
        List<NoiseTrap> _escapeTraps;

        const int MaxTraps = 6;

        static float TrapEvery(Difficulty d) => d == Difficulty.Easy ? 75f : d == Difficulty.Hard ? 38f : 52f;

        void EscapeResetTraps()
        {
            _trapTimers ??= new Dictionary<ClownBrain, float>();
            _escapeTraps ??= new List<NoiseTrap>();
            _trapTimers.Clear();
            foreach (var t in _escapeTraps) if (t != null) Destroy(t.gameObject);
            _escapeTraps.Clear();
        }

        /// <summary>Lo llama cada payaso mientras patrulla: cada cierto tiempo deja una trampa donde va pasando.</summary>
        public void EscapeTrapTick(ClownBrain c)
        {
            if (!EscapeActive || c == null || _escapeRun == null) return;
            _trapTimers ??= new Dictionary<ClownBrain, float>();
            _escapeTraps ??= new List<NoiseTrap>();
            if (!_trapTimers.TryGetValue(c, out var t)) t = TrapEvery(_escapeRun.Difficulty) * Random.Range(0.5f, 1f);
            t -= Time.deltaTime;
            if (t > 0f) { _trapTimers[c] = t; return; }
            _trapTimers[c] = TrapEvery(_escapeRun.Difficulty) * Random.Range(0.8f, 1.3f);
            SpawnClownTrap(c);
        }

        void SpawnClownTrap(ClownBrain c)
        {
            var floor = c.HomeFloor ?? _floor;
            if (floor == null || floor.Root == null) return;
            var root = floor.Root.transform;
            var local = root.InverseTransformPoint(c.transform.position);
            var cell = FloorBuilder.WorldToCell(local);
            if (!floor.Layout.InBounds(cell)) return;
            // No enfrente de ti: si lo estás viendo, mejor no.
            if (_player != null && Vector3.Distance(_player.transform.position, c.transform.position) < 8f) return;

            // A medio camino entre el centro de la celda y donde pisa el payaso (por ahí se camina).
            var pos = root.TransformPoint(Vector3.Lerp(FloorBuilder.CellCenter(cell), new Vector3(local.x, 0f, local.z), 0.5f));
            pos.y = c.transform.position.y;
            foreach (var other in _escapeTraps)
                if (other != null && Vector3.Distance(other.transform.position, pos) < 3f) return;

            float r = Random.value;
            NoiseTrap trap = r < 0.34f ? FloorBuilder.BuildBalloonTrap(pos, root) : r < 0.67f ? BuildBells(pos, root) : BuildToy(pos, root);
            _escapeTraps.Add(trap);
            _escapeTraps.RemoveAll(x => x == null);
            if (_escapeTraps.Count > MaxTraps)
            {
                if (_escapeTraps[0] != null) Destroy(_escapeTraps[0].gameObject);
                _escapeTraps.RemoveAt(0);
            }
        }

        /// <summary>Un listón rojo con cascabeles dorados atravesado en el piso.</summary>
        static NoiseTrap BuildBells(Vector3 pos, Transform root)
        {
            var go = new GameObject("Trampa de cascabeles");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var visual = new GameObject("Cascabeles").transform;
            visual.SetParent(go.transform, false);
            var ribbon = Placeholder.Mat("trap_ribbon", new Color(0.75f, 0.08f, 0.1f), smoothness: 0.3f);
            var gold = Placeholder.Mat("trap_bell", new Color(0.95f, 0.75f, 0.25f), smoothness: 0.85f);
            Placeholder.Box("Listón", visual, new Vector3(0f, 0.008f, 0f), new Vector3(1.6f, 0.006f, 0.04f), ribbon, collider: false);
            for (int i = 0; i < 7; i++)
                Placeholder.Shape(PrimitiveType.Sphere, "Cascabel", visual, new Vector3(-0.72f + i * 0.24f, 0.03f, 0f), Vector3.one * 0.055f, gold);
            var trap = go.AddComponent<NoiseTrap>();
            trap.kind = NoiseTrap.Kind.Bells;
            trap.visual = visual.gameObject;
            trap.triggerRadius = 0.85f;
            return trap;
        }

        /// <summary>Un juguete chillón de payaso (pelota con cara) tirado en el piso.</summary>
        static NoiseTrap BuildToy(Vector3 pos, Transform root)
        {
            var go = new GameObject("Trampa de juguete");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var visual = new GameObject("Juguete").transform;
            visual.SetParent(go.transform, false);
            var body = Placeholder.Mat("trap_toy", new Color(0.95f, 0.85f, 0.15f), smoothness: 0.6f);
            var red = Placeholder.Mat("trap_toy_nose", new Color(0.9f, 0.1f, 0.1f), smoothness: 0.7f);
            var black = Placeholder.Mat("trap_toy_eye", new Color(0.05f, 0.05f, 0.05f), smoothness: 0.8f);
            Placeholder.Shape(PrimitiveType.Sphere, "Cuerpo", visual, new Vector3(0f, 0.1f, 0f), new Vector3(0.2f, 0.18f, 0.2f), body);
            Placeholder.Shape(PrimitiveType.Sphere, "Nariz", visual, new Vector3(0f, 0.12f, 0.1f), Vector3.one * 0.05f, red);
            Placeholder.Shape(PrimitiveType.Sphere, "Ojo", visual, new Vector3(-0.04f, 0.16f, 0.085f), Vector3.one * 0.025f, black);
            Placeholder.Shape(PrimitiveType.Sphere, "Ojo", visual, new Vector3(0.04f, 0.16f, 0.085f), Vector3.one * 0.025f, black);
            Placeholder.Shape(PrimitiveType.Cylinder, "Gorrito", visual, new Vector3(0f, 0.21f, 0f), new Vector3(0.08f, 0.04f, 0.08f), red);
            var trap = go.AddComponent<NoiseTrap>();
            trap.kind = NoiseTrap.Kind.Toy;
            trap.visual = visual.gameObject;
            trap.triggerRadius = 0.45f;
            return trap;
        }
    }
}
