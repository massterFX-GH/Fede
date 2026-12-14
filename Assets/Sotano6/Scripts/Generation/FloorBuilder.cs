using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Gameplay;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>Lo que se construyó en la escena para un piso.</summary>
    public class BuiltFloor
    {
        public GameObject Root;
        public FloorLayout Layout;
        public Elevator Elevator;
        public readonly List<Fuse> Fuses = new List<Fuse>();
        public readonly List<HidingSpot> HidingSpots = new List<HidingSpot>();
        public readonly List<FlickerLight> Lights = new List<FlickerLight>();
    }

    /// <summary>
    /// Convierte un <see cref="FloorLayout"/> en objetos de la escena: piezas del kit del bioma (o paredes provisionales),
    /// luces, fusibles, escondites y el ascensor.
    /// </summary>
    public static class FloorBuilder
    {
        public const float CellSize = 4f;
        public const float WallHeight = 3f;
        const float WallThickness = 0.2f;

        public static Vector3 CellCenter(Vector2Int c) => new Vector3((c.x + 0.5f) * CellSize, 0f, (c.y + 0.5f) * CellSize);

        public static Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        public static BuiltFloor Build(FloorLayout layout, ModuleCatalog kit)
        {
            var built = new BuiltFloor { Layout = layout, Root = new GameObject($"Piso -{layout.Depth} (semilla {layout.Seed})") };
            var root = built.Root.transform;
            var rng = new System.Random(layout.Seed ^ 0x5A17);

            ApplyAmbience(kit);
            var geometry = new GameObject("Piezas").transform;
            geometry.SetParent(root, false);

            if (!BuildModules(layout, kit, geometry, rng))
            {
                // Faltan piezas: se descarta lo colocado y se usan paredes provisionales en todo el piso.
                Object.DestroyImmediate(geometry.gameObject);
                geometry = new GameObject("Provisional").transform;
                geometry.SetParent(root, false);
                BuildPlaceholderShell(layout, kit, geometry);
            }

            // El SRP Batcher de URP agrupa las paredes; no hace falta combinarlas a mano.

            BuildLights(layout, kit, root, built);
            BuildElevator(layout, root, built);
            BuildFuses(layout, root, built, rng);
            BuildHidingSpots(layout, root, built);
            return built;
        }

        static void ApplyAmbience(ModuleCatalog kit)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = kit != null ? kit.ambient : new Color(0.16f, 0.145f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = kit != null ? kit.fog : new Color(0.05f, 0.045f, 0.02f);
            RenderSettings.fogDensity = kit != null ? kit.fogDensity : 0.045f;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RenderSettings.fogColor;
            }
        }

        /// <summary>Coloca piezas del kit. Devuelve false si falta alguna pieza.</summary>
        static bool BuildModules(FloorLayout l, ModuleCatalog kit, Transform parent, System.Random rng)
        {
            if (kit == null) return false;
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    if (!ModuleCatalog.Classify(l.Open[x, y], out var shape, out var yaw)) return Missing();
                    var options = kit.Get(shape);
                    if (options == null || options.Length == 0) return Missing();
                    var prefab = options[rng.Next(options.Length)];
                    if (prefab == null) return Missing();
                    var go = Object.Instantiate(prefab, CellCenter(new Vector2Int(x, y)), Quaternion.Euler(0f, yaw, 0f), parent);
                    go.name = $"{shape}_{x}_{y}";
                }
            return true;
        }

        static bool Missing()
        {
            Debug.LogWarning("[Sotano6] Al kit del bioma le faltan piezas; se usan paredes provisionales.");
            return false;
        }

        static void BuildPlaceholderShell(FloorLayout l, ModuleCatalog kit, Transform parent)
        {
            var wallMat = kit != null && kit.wall != null ? kit.wall : Placeholder.Mat("wall", new Color(0.78f, 0.7f, 0.38f));
            var floorMat = kit != null && kit.floor != null ? kit.floor : Placeholder.Mat("floor", new Color(0.42f, 0.36f, 0.2f), smoothness: 0.05f);
            var ceilMat = kit != null && kit.ceiling != null ? kit.ceiling : Placeholder.Mat("ceil", new Color(0.7f, 0.68f, 0.6f));

            float w = l.Width * CellSize, h = l.Height * CellSize;
            Placeholder.Box("Suelo", parent, new Vector3(w / 2f, -0.1f, h / 2f), new Vector3(w, 0.2f, h), floorMat);
            Placeholder.Box("Techo", parent, new Vector3(w / 2f, WallHeight + 0.1f, h / 2f), new Vector3(w, 0.2f, h), ceilMat);

            var size = new Vector3(CellSize + WallThickness, WallHeight, WallThickness);
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    var center = CellCenter(c) + Vector3.up * (WallHeight / 2f);
                    if (!l.IsOpen(c, Dir.N)) Wall(parent, center + Vector3.forward * (CellSize / 2f), size, 0f, wallMat);
                    if (!l.IsOpen(c, Dir.E)) Wall(parent, center + Vector3.right * (CellSize / 2f), size, 90f, wallMat);
                    if (y == 0) Wall(parent, center + Vector3.back * (CellSize / 2f), size, 0f, wallMat);
                    if (x == 0) Wall(parent, center + Vector3.left * (CellSize / 2f), size, 90f, wallMat);
                }
        }

        static void Wall(Transform parent, Vector3 pos, Vector3 size, float yaw, Material mat)
        {
            var go = Placeholder.Box("Pared", parent, pos, size, mat);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static void BuildLights(FloorLayout l, ModuleCatalog kit, Transform root, BuiltFloor built)
        {
            var color = kit != null ? kit.lampColor : new Color(1f, 0.93f, 0.65f);
            var panelMat = Placeholder.Mat("lamp", Color.white, color * 2.2f);
            foreach (var c in l.Lights)
            {
                var go = new GameObject("Lampara");
                go.transform.SetParent(root, false);
                go.transform.position = CellCenter(c) + Vector3.up * (WallHeight - 0.25f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.range = 8f;
                light.intensity = 2.2f;
                light.shadows = LightShadows.None;
                var panel = Placeholder.Box("Panel", go.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.04f, 0.5f), panelMat, collider: false);
                var flicker = go.AddComponent<FlickerLight>();
                flicker.panel = panel.GetComponent<Renderer>();
                built.Lights.Add(flicker);
            }
        }

        /// <summary>Dirección de una pared cerrada de la celda (para apoyar cosas contra ella).</summary>
        static bool ClosedSide(FloorLayout l, Vector2Int c, out Dir side)
        {
            foreach (var d in DirUtil.Cardinals)
                if (!l.IsOpen(c, d)) { side = d; return true; }
            side = Dir.N;
            return false;
        }

        static void BuildElevator(FloorLayout l, Transform root, BuiltFloor built)
        {
            bool hasWall = ClosedSide(l, l.Elevator, out var side);
            var center = CellCenter(l.Elevator);
            var fwd = DirUtil.Forward(side);
            var pos = hasWall ? center + fwd * (CellSize / 2f - 0.25f) : center;

            var go = new GameObject("Ascensor");
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(-fwd); // mira hacia el centro de la celda

            var metal = Placeholder.Mat("metal", new Color(0.35f, 0.36f, 0.38f), smoothness: 0.6f);
            var door = Placeholder.Box("Puertas", go.transform, new Vector3(0f, 1.2f, 0f), new Vector3(1.8f, 2.4f, 0.3f), metal);
            Placeholder.Box("Marco", go.transform, new Vector3(0f, 2.55f, 0f), new Vector3(2.2f, 0.3f, 0.35f), metal, collider: false);
            var ind = Placeholder.Shape(PrimitiveType.Sphere, "Indicador", go.transform, new Vector3(0f, 2.55f, 0.2f), Vector3.one * 0.18f, null);

            var elevator = door.AddComponent<Elevator>();
            elevator.indicator = ind.GetComponent<Renderer>();
            elevator.SetPowered(false);
            built.Elevator = elevator;
        }

        static void BuildFuses(FloorLayout l, Transform root, BuiltFloor built, System.Random rng)
        {
            var mat = Placeholder.Mat("fuse", new Color(1f, 0.55f, 0.1f), new Color(2.2f, 0.9f, 0.1f));
            foreach (var c in l.Fuses)
            {
                var offset = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.6f;
                var go = Placeholder.Box("Fusible", root, CellCenter(c) + offset + Vector3.up * 0.9f, new Vector3(0.22f, 0.36f, 0.14f), mat, collider: true);
                // Collider más grande que la pieza para que sea fácil apuntarle en el teléfono.
                var col = go.GetComponent<BoxCollider>();
                col.size = new Vector3(3f, 2.2f, 3f);
                col.isTrigger = true;
                built.Fuses.Add(go.AddComponent<Fuse>());
            }
        }

        static void BuildHidingSpots(FloorLayout l, Transform root, BuiltFloor built)
        {
            var mat = Placeholder.Mat("locker", new Color(0.22f, 0.26f, 0.24f), smoothness: 0.5f);
            var slit = Placeholder.Mat("slit", new Color(0.02f, 0.02f, 0.02f));
            foreach (var c in l.HidingSpots)
            {
                if (!ClosedSide(l, c, out var side)) continue;
                var fwd = DirUtil.Forward(side);
                var go = new GameObject("Casillero");
                go.transform.SetParent(root, false);
                go.transform.position = CellCenter(c) + fwd * (CellSize / 2f - 0.45f);
                go.transform.rotation = Quaternion.LookRotation(-fwd);

                var body = Placeholder.Box("Cuerpo", go.transform, new Vector3(0f, 1f, 0f), new Vector3(0.9f, 2f, 0.6f), mat);
                for (int i = 0; i < 3; i++)
                    Placeholder.Box("Rendija", go.transform, new Vector3(0f, 1.55f + i * 0.08f, 0.301f), new Vector3(0.5f, 0.025f, 0.01f), slit, collider: false);

                var view = new GameObject("Vista").transform;
                view.SetParent(go.transform, false);
                view.localPosition = new Vector3(0f, 1.6f, 0.36f);
                view.localRotation = Quaternion.identity;

                var spot = body.AddComponent<HidingSpot>();
                spot.viewPoint = view;
                built.HidingSpots.Add(spot);
            }
        }
    }
}
