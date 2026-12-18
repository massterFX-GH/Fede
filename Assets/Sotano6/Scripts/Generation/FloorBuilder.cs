using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Gameplay;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>Lo que se construyó en la escena para un piso.</summary>
    public class BuiltFloor
    {
        public GameObject Root;
        public FloorLayout Layout;
        public ScenarioDefinition Scenario;
        public Elevator Elevator;
        public BallHole Hole;
        public readonly List<HidingSpot> HidingSpots = new List<HidingSpot>();
        public readonly List<FlickerLight> Lights = new List<FlickerLight>();
    }

    /// <summary>
    /// Convierte un <see cref="FloorLayout"/> en objetos de la escena con el aspecto del escenario:
    /// piezas del kit (o paredes provisionales), decoración, pintadas, luces, objetivo, generadores,
    /// trampas, escondites, código oculto y la salida.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class FloorBuilder
    {
        public const float CellSize = 4f;
        public const float WallHeight = 3f;
        const float WallThickness = 0.2f;

        public static Vector3 CellCenter(Vector2Int c) => new Vector3((c.x + 0.5f) * CellSize, 0f, (c.y + 0.5f) * CellSize);

        public static Vector2Int WorldToCell(Vector3 p) =>
            new Vector2Int(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        const float MaxTextWidth = 3.2f;
        static Font _font;
        static Mesh _cone;
        static Material _textMat;

        /// <summary>
        /// El material de texto por defecto se dibuja por encima de todo (se veían pintadas del revés a través
        /// de las paredes). Esta copia respeta la profundidad, así que las paredes las tapan.
        /// </summary>
        static Material TextMaterial
        {
            get
            {
                if (_textMat != null) return _textMat;
                _textMat = new Material(LegacyFont.material) { name = "S6_WallText" };
                _textMat.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                return _textMat;
            }
        }

        static Font LegacyFont => _font != null ? _font : (_font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static BuiltFloor Build(FloorLayout layout, ScenarioDefinition scenario)
        {
            var built = new BuiltFloor
            {
                Layout = layout,
                Scenario = scenario,
                Root = new GameObject($"Piso -{layout.Depth} · {scenario.displayName} (semilla {layout.Seed})")
            };
            var root = built.Root.transform;
            var rng = new System.Random(layout.Seed ^ 0x5A17);
            var usedSides = new HashSet<(Vector2Int, Dir)>();

            ApplyAmbience(scenario);

            var geometry = new GameObject("Piezas").transform;
            geometry.SetParent(root, false);
            if (!BuildModules(layout, scenario.kit, geometry, rng))
            {
                Object.DestroyImmediate(geometry.gameObject);
                geometry = new GameObject("Provisional").transform;
                geometry.SetParent(root, false);
                BuildPlaceholderShell(layout, scenario, geometry);
            }

            BuildLights(layout, scenario, root, built);
            BuildExit(layout, scenario, root, built, usedSides);
            BuildArena(layout, scenario, root, built);
            BuildObjective(layout, scenario, root, built, rng, usedSides);
            BuildGenerators(layout, root, usedSides);
            BuildHidingSpots(layout, root, built, usedSides);
            BuildTraps(layout, root, rng, usedSides);
            BuildCodeMarks(layout, root, usedSides);
            BuildProps(layout, scenario, root, rng, usedSides);
            BuildWords(layout, scenario, root, rng, usedSides);
            // Sótano infinito: aquí ya está todo armado. La casa lo hace al final, con todas sus zonas y escaleras.
            if (scenario.layout != LayoutStyle.House) ZFightGuard.Run(root);
            return built;
        }

        /// <summary>Fracción del color de las lámparas que se usa como luz ambiente mínima.</summary>
        const float AmbientFromLamp = 0.3f;

        static Color Max(Color a, Color b) => new Color(Mathf.Max(a.r, b.r), Mathf.Max(a.g, b.g), Mathf.Max(a.b, b.b), 1f);

        static void ApplyAmbience(ScenarioDefinition s)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            // Oscuro pero legible también en la pantalla de un teléfono: un mínimo de luz ambiente del color
            // de las lámparas, y niebla teñida (no negra) para que el fondo de los pasillos se lea como "bruma".
            var lamp = s.kit != null ? s.kit.lampColor : s.lamp;
            var ambient = s.kit != null ? s.kit.ambient : s.ambient;
            float boost = s.layout == LayoutStyle.Arena ? 1.5f : 1f; // salas grandes: más luz de relleno
            RenderSettings.ambientLight = Max(ambient, lamp * AmbientFromLamp * boost);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            var fog = s.kit != null ? s.kit.fog : s.fog;
            RenderSettings.fogColor = Color.Lerp(fog, lamp * 0.1f, 0.5f);
            RenderSettings.fogDensity = (s.kit != null ? s.kit.fogDensity : s.fogDensity) * 0.75f;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = RenderSettings.fogColor;
            }
        }

        // ---------- Geometría ----------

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
            Debug.LogWarning("[Sotano6] Al kit del escenario le faltan piezas; se usan paredes provisionales.");
            return false;
        }

        static void BuildPlaceholderShell(FloorLayout l, ScenarioDefinition s, Transform parent)
        {
            var kit = s.kit;
            float w = l.Width * CellSize, h = l.Height * CellSize;
            var wallMat = kit != null && kit.wall != null ? kit.wall
                : SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(CellSize + WallThickness, WallHeight), s.wall);
            var floorMat = kit != null && kit.floor != null ? kit.floor
                : SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Floor, new Vector2(w, h), s.floor);
            var ceilMat = kit != null && kit.ceiling != null ? kit.ceiling
                : SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Ceiling, new Vector2(w, h), s.ceiling);
            var trimMat = Placeholder.Mat("trim_" + s.id, s.wall * 0.35f);

            Placeholder.Box("Suelo", parent, new Vector3(w / 2f, -0.1f, h / 2f), new Vector3(w, 0.2f, h), floorMat);
            Placeholder.Box("Techo", parent, new Vector3(w / 2f, WallHeight + 0.1f, h / 2f), new Vector3(w, 0.2f, h), ceilMat);

            // Los tramos de pared se enciman en las uniones y esquinas. Si sus caras quedan en el mismo plano, se pelean
            // por quién se dibuja (z-fighting) y en el iPhone se ve como manchas en escalera (reporte del usuario, 18 dic).
            // Por eso cada tramo va "desfasado" unos milímetros: los vecinos en línea alternan grosor y los que van
            // de norte a sur y de este a oeste tienen largos distintos, así ninguna cara coincide con otra.
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    var center = CellCenter(c) + Vector3.up * (WallHeight / 2f);
                    float thick = WallThickness + (((x + y) & 1) == 0 ? 0f : ZOffset * 2f);
                    var sizeNS = new Vector3(CellSize + WallThickness - ZOffset * 2f, WallHeight, thick);
                    var sizeEW = new Vector3(CellSize + WallThickness - ZOffset * 4f, WallHeight, thick);
                    if (!l.IsOpen(c, Dir.N)) Wall(parent, center + Vector3.forward * (CellSize / 2f), sizeNS, 0f, wallMat, trimMat);
                    if (!l.IsOpen(c, Dir.E)) Wall(parent, center + Vector3.right * (CellSize / 2f), sizeEW, 90f, wallMat, trimMat);
                    if (y == 0) Wall(parent, center + Vector3.back * (CellSize / 2f), sizeNS, 0f, wallMat, trimMat);
                    if (x == 0) Wall(parent, center + Vector3.left * (CellSize / 2f), sizeEW, 90f, wallMat, trimMat);
                }
        }

        /// <summary>Desfase mínimo (m) entre caras que se enciman, para que no parpadeen (z-fighting).</summary>
        public const float ZOffset = 0.004f; // 18 dic: de 3 a 4 mm (en el iPhone la profundidad es menos precisa)

        static void Wall(Transform parent, Vector3 pos, Vector3 size, float yaw, Material mat, Material trim)
        {
            var go = Placeholder.Box("Pared", parent, pos, size, mat);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            // Zócalo oscuro (15 cm): da escala y hace que el pasillo se lea mejor en la oscuridad.
            float h = 0.15f / size.y;
            Placeholder.Box("Zocalo", go.transform, new Vector3(0f, -0.5f + h / 2f, 0f), new Vector3(0.98f, h, 1.4f), trim, collider: false);
        }

        static void BuildLights(FloorLayout l, ScenarioDefinition s, Transform root, BuiltFloor built)
        {
            var color = s.kit != null ? s.kit.lampColor : s.lamp;
            var panelMat = Placeholder.Mat("lamp_" + s.id, Color.white, color * 2.6f);
            var coneMat = SurfaceMaterials.Additive("cone_" + s.id, new Color(color.r, color.g, color.b, 0.035f));
            if (_cone == null) _cone = SurfaceMaterials.LightCone(0.45f, 1.3f, WallHeight - 0.4f);
            foreach (var c in l.Lights)
            {
                bool inArena = l.Arena.width > 0 && l.Arena.Contains(c);
                var go = new GameObject("Lampara");
                go.transform.SetParent(root, false);
                go.transform.position = CellCenter(c) + Vector3.up * (WallHeight - 0.25f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = color;
                light.range = 10f;
                light.intensity = 4.2f;
                light.shadows = LightShadows.None;
                var panel = Placeholder.Box("Panel", go.transform, new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.04f, 0.5f), panelMat, collider: false);
                var cone = inArena ? null : new GameObject("Cono de luz");
                MeshRenderer coneRenderer = null;
                if (cone != null)
                {
                    cone.transform.SetParent(go.transform, false);
                    cone.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                    cone.AddComponent<MeshFilter>().sharedMesh = _cone;
                    coneRenderer = cone.AddComponent<MeshRenderer>();
                    coneRenderer.sharedMaterial = coneMat;
                    coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    coneRenderer.receiveShadows = false;
                }
                var flicker = go.AddComponent<FlickerLight>();
                flicker.panel = panel.GetComponent<Renderer>();
                flicker.cone = coneRenderer;
                built.Lights.Add(flicker);
            }
        }

        // ---------- Utilidades de colocación ----------

        /// <summary>Busca una pared libre de la celda. Marca el lado como usado.</summary>
        static bool TakeWall(FloorLayout l, Vector2Int c, HashSet<(Vector2Int, Dir)> used, out Dir side)
        {
            foreach (var d in DirUtil.Cardinals)
                if (!l.IsOpen(c, d) && !used.Contains((c, d)))
                {
                    used.Add((c, d));
                    side = d;
                    return true;
                }
            side = Dir.N;
            return false;
        }

        /// <summary>Posición contra la pared y rotación mirando al centro de la celda.</summary>
        static void AgainstWall(Vector2Int c, Dir side, float inset, out Vector3 pos, out Quaternion rot)
        {
            var fwd = DirUtil.Forward(side);
            pos = CellCenter(c) + fwd * (CellSize / 2f - WallThickness / 2f - inset);
            rot = Quaternion.LookRotation(-fwd);
        }

        /// <summary>Las frases largas van en dos renglones para que quepan grandes en la pared.</summary>
        static string TwoLines(string text)
        {
            if (text.Length <= 12) return text;
            int mid = text.Length / 2, best = -1;
            for (int i = 0; i < text.Length; i++)
                if (text[i] == ' ' && (best < 0 || Mathf.Abs(i - mid) < Mathf.Abs(best - mid))) best = i;
            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        internal static TextMesh Text(Transform parent, string text, Vector3 pos, Quaternion rot, Color color, float size)
        {
            var go = new GameObject("Pintada");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = LegacyFont;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = TextMaterial;
            // Que nunca sobresalga de la pared (si no, se ve del revés desde el pasillo de al lado).
            var right = rot * Vector3.right;
            float width = Mathf.Abs(mr.bounds.size.x * right.x) + Mathf.Abs(mr.bounds.size.z * right.z);
            if (width < 0.01f)
            {
                // Si la malla del texto aún no tiene tamaño, se estima por el número de letras.
                int longest = 0;
                foreach (var line in text.Split('\n')) longest = Mathf.Max(longest, line.Length);
                width = longest * 0.6f * tm.fontSize * tm.characterSize * 0.1f;
            }
            if (width > MaxTextWidth) tm.characterSize *= MaxTextWidth / width;
            go.AddComponent<FrontFacingText>();
            return tm;
        }

        // ---------- Salida ----------

        static void BuildExit(FloorLayout l, ScenarioDefinition s, Transform root, BuiltFloor built, HashSet<(Vector2Int, Dir)> used)
        {
            bool hasWall = TakeWall(l, l.Elevator, used, out var side);
            Vector3 pos;
            Quaternion rot;
            if (hasWall) AgainstWall(l.Elevator, side, 0.05f, out pos, out rot);
            else { pos = CellCenter(l.Elevator); rot = Quaternion.identity; }

            var go = new GameObject(s.objective == ObjectiveType.FindExit ? "Ropero" : "Ascensor");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, rot);

            GameObject door;
            if (s.objective == ObjectiveType.FindExit)
            {
                // Prólogo: el ropero del cuarto de Ian, que esconde el túnel.
                var wood = Placeholder.Mat("wardrobe", new Color(0.3f, 0.2f, 0.12f));
                door = Placeholder.Box("Ropero", go.transform, new Vector3(0f, 1.1f, 0.4f), new Vector3(1.4f, 2.2f, 0.8f), wood);
                Placeholder.Box("Rendija", go.transform, new Vector3(0f, 1.1f, 0.81f), new Vector3(0.03f, 2f, 0.01f), Placeholder.Mat("black", Color.black), collider: false);
            }
            else
            {
                var metal = Placeholder.Mat("metal", new Color(0.35f, 0.36f, 0.38f), smoothness: 0.6f);
                door = Placeholder.Box("Puertas", go.transform, new Vector3(0f, 1.2f, 0.15f), new Vector3(1.8f, 2.4f, 0.3f), metal);
                Placeholder.Box("Marco", go.transform, new Vector3(0f, 2.55f, 0.15f), new Vector3(2.2f, 0.3f, 0.35f), metal, collider: false);
            }
            var ind = Placeholder.Shape(PrimitiveType.Sphere, "Indicador", go.transform, new Vector3(0.9f, 2.55f, 0.4f), Vector3.one * 0.18f, null);

            var elevator = door.AddComponent<Elevator>();
            elevator.indicator = ind.GetComponent<Renderer>();
            elevator.exitName = s.objective == ObjectiveType.FindExit ? "ropero" : "ascensor";
            elevator.Code = l.Code;
            elevator.SetPowered(s.objective == ObjectiveType.FindExit);
            built.Elevator = elevator;

            if (!string.IsNullOrEmpty(l.Code))
            {
                // Candado con teclado al lado de la puerta.
                Placeholder.Box("Teclado", go.transform, new Vector3(-1.2f, 1.3f, 0.1f), new Vector3(0.25f, 0.35f, 0.08f), Placeholder.Mat("keypad", new Color(0.1f, 0.1f, 0.1f), new Color(0.05f, 0.3f, 0.05f)), collider: false);
            }
        }

        // ---------- Sala central (show y templo) ----------

        static void BuildArena(FloorLayout l, ScenarioDefinition s, Transform root, BuiltFloor built)
        {
            if (l.Arena.width <= 0) return;
            var min = CellCenter(new Vector2Int(l.Arena.xMin, l.Arena.yMin)) - new Vector3(CellSize / 2f, 0f, CellSize / 2f);
            float side = l.Arena.width * CellSize;
            var center = min + new Vector3(side / 2f, 0f, side / 2f);
            var arena = new GameObject("Sala central").transform;
            arena.SetParent(root, false);
            arena.position = center;

            if (s.objective == ObjectiveType.Balls)
            {
                // Escenario de 360 grados con el agujero en el centro (como en el show).
                var stageMat = Placeholder.Mat("stage", new Color(0.15f, 0.15f, 0.2f), smoothness: 0.7f);
                Placeholder.Shape(PrimitiveType.Cylinder, "Escenario", arena, new Vector3(0f, 0.01f, 0f), new Vector3(side * 0.6f, 0.01f, side * 0.6f), stageMat);
                var ring = Placeholder.Mat("ring", new Color(0.3f, 0.3f, 0.9f), new Color(0.2f, 0.2f, 1.5f));
                Placeholder.Shape(PrimitiveType.Cylinder, "Aro", arena, new Vector3(0f, 0.025f, 0f), new Vector3(2.6f, 0.005f, 2.6f), ring);
                var hole = Placeholder.Shape(PrimitiveType.Cylinder, "Agujero", arena, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.02f, 2f), Placeholder.Mat("hole", Color.black));
                // Zona invisible para poder apuntar al agujero desde cerca.
                var aim = new GameObject("Zona del agujero");
                aim.transform.SetParent(arena, false);
                aim.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                var box = aim.AddComponent<BoxCollider>();
                box.size = new Vector3(2f, 1.2f, 2f);
                box.isTrigger = true;
                built.Hole = aim.AddComponent<BallHole>();

                // Pantallas y torres de luces en las esquinas.
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + 45f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    var pos = center + dir * (side * 0.45f);
                    PropFactory.Create(PropKind.LightTower, arena, pos, Quaternion.LookRotation(-dir));
                    // Cada torre alumbra el escenario con su color (rojo y azul, como el juego de las pelotas).
                    var tl = new GameObject("Luz de torre").AddComponent<Light>();
                    tl.transform.SetParent(arena, false);
                    tl.transform.position = pos + Vector3.up * (WallHeight - 0.4f) - dir * 0.5f;
                    tl.type = LightType.Point;
                    tl.range = side * 0.75f;
                    tl.intensity = 3f;
                    tl.color = i % 2 == 0 ? new Color(1f, 0.25f, 0.25f) : new Color(0.3f, 0.45f, 1f);
                }
                var spot = new GameObject("Foco del escenario").AddComponent<Light>();
                spot.transform.SetParent(arena, false);
                spot.transform.localPosition = new Vector3(0f, WallHeight - 0.2f, 0f);
                spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                spot.type = LightType.Spot;
                spot.spotAngle = 70f;
                spot.range = 8f;
                spot.intensity = 3f;
                spot.color = new Color(0.5f, 0.5f, 1f);
            }
            else
            {
                // Templo de los payasos: carpa de circo con la corona en el centro, iluminada en rojo desde arriba.
                PropFactory.Create(PropKind.Crown, arena, center - Vector3.forward * 0.6f, Quaternion.identity);
                var glow = new GameObject("Luz del templo").AddComponent<Light>();
                glow.transform.SetParent(arena, false);
                glow.transform.localPosition = new Vector3(0f, WallHeight - 0.3f, 0f);
                glow.type = LightType.Point;
                glow.range = side * 1.1f;
                glow.intensity = 4f;
                // Antorchas en las cuatro esquinas de la carpa.
                for (int i = 0; i < 4; i++)
                {
                    var dir = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward;
                    var torch = new GameObject("Antorcha").AddComponent<Light>();
                    torch.transform.SetParent(arena, false);
                    torch.transform.position = center + dir * (side * 0.38f) + Vector3.up * 2.2f;
                    torch.type = LightType.Point;
                    torch.range = side * 0.6f;
                    torch.intensity = 2.5f;
                    torch.color = new Color(1f, 0.6f, 0.3f);
                    torch.gameObject.AddComponent<FlickerLight>();
                }
                glow.color = new Color(1f, 0.35f, 0.25f);
            }
        }

        // ---------- Objetivo ----------

        static void BuildObjective(FloorLayout l, ScenarioDefinition s, Transform root, BuiltFloor built, System.Random rng, HashSet<(Vector2Int, Dir)> used)
        {
            switch (s.objective)
            {
                case ObjectiveType.Fuses:
                {
                    var mat = Placeholder.Mat("fuse", new Color(1f, 0.55f, 0.1f), new Color(2.2f, 0.9f, 0.1f));
                    foreach (var c in l.ObjectiveItems)
                    {
                        var offset = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.6f;
                        var go = Placeholder.Box("Fusible", root, CellCenter(c) + offset + Vector3.up * 0.9f, new Vector3(0.22f, 0.36f, 0.14f), mat);
                        var col = go.GetComponent<BoxCollider>();
                        col.size = new Vector3(3f, 2.2f, 3f);
                        col.isTrigger = true;
                        go.AddComponent<Pickup>().kind = Pickup.Kind.Fuse;
                    }
                    break;
                }
                case ObjectiveType.Balls:
                {
                    var red = Placeholder.Mat("ballred", new Color(0.85f, 0.1f, 0.1f), new Color(0.4f, 0f, 0f));
                    var blue = Placeholder.Mat("ballblue", new Color(0.1f, 0.25f, 0.9f), new Color(0f, 0.05f, 0.4f));
                    int i = 0;
                    foreach (var c in l.ObjectiveItems)
                    {
                        var offset = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 2f;
                        var go = Placeholder.Shape(PrimitiveType.Sphere, "Pelota", root, CellCenter(c) + offset + Vector3.up * 0.2f, Vector3.one * 0.4f, i++ % 2 == 0 ? red : blue, collider: true);
                        var col = (SphereCollider)go.GetComponent<Collider>();
                        col.radius = 2f;
                        col.isTrigger = true;
                        go.AddComponent<Pickup>().kind = Pickup.Kind.Ball;
                    }
                    break;
                }
                case ObjectiveType.Candles:
                {
                    // En el templo las velas van en las esquinas de la carpa; si no hay carpa, repartidas.
                    var cells = new List<Vector2Int>();
                    if (l.Arena.width > 0)
                    {
                        cells.Add(new Vector2Int(l.Arena.xMin, l.Arena.yMin));
                        cells.Add(new Vector2Int(l.Arena.xMax - 1, l.Arena.yMin));
                        cells.Add(new Vector2Int(l.Arena.xMin, l.Arena.yMax - 1));
                        cells.Add(new Vector2Int(l.Arena.xMax - 1, l.Arena.yMax - 1));
                    }
                    else cells.AddRange(l.ObjectiveItems);

                    var stand = Placeholder.Mat("candelabra", new Color(0.25f, 0.2f, 0.1f), smoothness: 0.6f);
                    var wax = Placeholder.Mat("wax", new Color(0.9f, 0.88f, 0.8f));
                    var flame = Placeholder.Mat("flame", new Color(1f, 0.6f, 0.2f), new Color(3f, 1.4f, 0.3f));
                    foreach (var c in cells)
                    {
                        var go = new GameObject("Candelabro");
                        go.transform.SetParent(root, false);
                        go.transform.position = CellCenter(c);
                        Placeholder.Shape(PrimitiveType.Cylinder, "Pie", go.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.12f, 0.6f, 0.12f), stand, collider: true);
                        Placeholder.Shape(PrimitiveType.Cylinder, "Vela", go.transform, new Vector3(0f, 1.35f, 0f), new Vector3(0.1f, 0.15f, 0.1f), wax);
                        var f = Placeholder.Shape(PrimitiveType.Sphere, "Llama", go.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.06f, 0.1f, 0.06f), flame);
                        f.GetComponent<Renderer>().enabled = false;
                        var light = new GameObject("Luz").AddComponent<Light>();
                        light.transform.SetParent(go.transform, false);
                        light.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                        light.type = LightType.Point;
                        light.range = 6f;
                        light.intensity = 2f;
                        light.color = new Color(1f, 0.6f, 0.3f);
                        light.enabled = false;
                        var candle = go.transform.GetChild(0).gameObject.AddComponent<Candle>();
                        candle.flameLight = light;
                        candle.flame = f.GetComponent<Renderer>();
                    }
                    break;
                }
            }
        }

        static void BuildGenerators(FloorLayout l, Transform root, HashSet<(Vector2Int, Dir)> used)
        {
            var body = Placeholder.Mat("generator", new Color(0.55f, 0.45f, 0.1f));
            var dark = Placeholder.Mat("dark", new Color(0.06f, 0.06f, 0.06f));
            var lampOn = Placeholder.Mat("gen_on", Color.yellow, new Color(1.5f, 1.2f, 0.1f));
            foreach (var c in l.Generators)
            {
                if (!TakeWall(l, c, used, out var side)) continue;
                AgainstWall(c, side, 0.05f, out var pos, out var rot);
                var go = new GameObject("Generador");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(pos, rot);
                var b = Placeholder.Box("Cuerpo", go.transform, new Vector3(0f, 0.5f, 0.45f), new Vector3(1.1f, 1f, 0.8f), body);
                Placeholder.Box("Manivela", go.transform, new Vector3(0.65f, 0.7f, 0.5f), new Vector3(0.1f, 0.4f, 0.1f), dark, collider: false);
                var lamp = Placeholder.Shape(PrimitiveType.Sphere, "Luz", go.transform, new Vector3(0f, 1.1f, 0.45f), Vector3.one * 0.15f, lampOn);
                var gen = b.AddComponent<PowerGenerator>();
                gen.lamp = lamp.GetComponent<Renderer>();
            }
        }

        static void BuildHidingSpots(FloorLayout l, Transform root, BuiltFloor built, HashSet<(Vector2Int, Dir)> used)
        {
            var mat = Placeholder.Mat("locker", new Color(0.22f, 0.26f, 0.24f), smoothness: 0.5f);
            var slit = Placeholder.Mat("slit", new Color(0.02f, 0.02f, 0.02f));
            foreach (var c in l.HidingSpots)
            {
                if (!TakeWall(l, c, used, out var side)) continue;
                AgainstWall(c, side, 0f, out var pos, out var rot);
                var go = new GameObject("Casillero");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(pos, rot);

                var body = Placeholder.Box("Cuerpo", go.transform, new Vector3(0f, 1f, 0.3f), new Vector3(0.9f, 2f, 0.6f), mat);
                for (int i = 0; i < 3; i++)
                    Placeholder.Box("Rendija", go.transform, new Vector3(0f, 1.55f + i * 0.08f, 0.601f), new Vector3(0.5f, 0.025f, 0.01f), slit, collider: false);

                var view = new GameObject("Vista").transform;
                view.SetParent(go.transform, false);
                view.localPosition = new Vector3(0f, 1.6f, 0.66f);
                view.localRotation = Quaternion.identity;

                var spot = body.AddComponent<HidingSpot>();
                spot.viewPoint = view;
                built.HidingSpots.Add(spot);
            }
        }

        // ---------- Trampas ----------

        static void BuildTraps(FloorLayout l, Transform root, System.Random rng, HashSet<(Vector2Int, Dir)> used)
        {
            foreach (var (c, kind) in l.Traps)
            {
                switch (kind)
                {
                    case TrapKinds.Cameras: BuildCamera(l, c, root, used); break;
                    case TrapKinds.Balloons: BuildBalloonTrap(CellCenter(c), root); break;
                    case TrapKinds.MusicBoxes: BuildMusicBox(l, c, root, used); break;
                }
            }
        }

        static void BuildCamera(FloorLayout l, Vector2Int c, Transform root, HashSet<(Vector2Int, Dir)> used)
        {
            if (!TakeWall(l, c, used, out var side)) return;
            AgainstWall(c, side, 0f, out var pos, out var rot);
            var go = new GameObject("Camara de seguridad");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos + Vector3.up * 2.6f, rot);
            var dark = Placeholder.Mat("cam", new Color(0.12f, 0.12f, 0.13f), smoothness: 0.6f);
            Placeholder.Box("Soporte", go.transform, new Vector3(0f, 0f, 0.1f), new Vector3(0.08f, 0.08f, 0.2f), dark, collider: false);
            var head = new GameObject("Cabeza").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 0f, 0.25f);
            Placeholder.Box("Cuerpo", head, new Vector3(0f, 0f, 0.1f), new Vector3(0.18f, 0.16f, 0.35f), dark, collider: false);
            var led = Placeholder.Shape(PrimitiveType.Sphere, "Led", head, new Vector3(0.06f, 0.06f, 0.28f), Vector3.one * 0.04f,
                Placeholder.Mat("led", Color.red, new Color(2f, 0f, 0f)));
            var warn = new GameObject("Alerta").AddComponent<Light>();
            warn.transform.SetParent(head, false);
            warn.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            warn.type = LightType.Spot;
            warn.spotAngle = 44f;
            warn.range = 10f;
            warn.intensity = 3f;
            warn.color = Color.red;
            warn.enabled = false;
            var cam = go.AddComponent<SecurityCamera>();
            cam.head = head;
            cam.led = led.GetComponent<Renderer>();
            cam.warningLight = warn;
        }

        public static NoiseTrap BuildBalloonTrap(Vector3 position, Transform root)
        {
            var go = new GameObject("Trampa de globos");
            go.transform.SetParent(root, false);
            go.transform.position = position;
            var visual = new GameObject("Globos").transform;
            visual.SetParent(go.transform, false);
            var colors = new[] { new Color(0.9f, 0.1f, 0.1f), new Color(0.95f, 0.85f, 0.1f), new Color(0.1f, 0.3f, 0.9f) };
            var str = Placeholder.Mat("string", new Color(0.9f, 0.9f, 0.9f));
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(Mathf.Cos(i) * 0.5f, 1.45f + (i % 2) * 0.25f, Mathf.Sin(i) * 0.5f);
                Placeholder.Shape(PrimitiveType.Sphere, "Globo", visual, p, new Vector3(0.38f, 0.45f, 0.38f), Placeholder.Mat("bal" + i % 3, colors[i % 3]));
                Placeholder.Shape(PrimitiveType.Cylinder, "Hilo", visual, new Vector3(p.x, 2.3f, p.z), new Vector3(0.005f, 0.6f, 0.005f), str);
            }
            var trap = go.AddComponent<NoiseTrap>();
            trap.kind = NoiseTrap.Kind.Balloons;
            trap.visual = visual.gameObject;
            trap.triggerRadius = 0.9f;
            return trap;
        }

        static void BuildMusicBox(FloorLayout l, Vector2Int c, Transform root, HashSet<(Vector2Int, Dir)> used)
        {
            var go = new GameObject("Caja de musica");
            go.transform.SetParent(root, false);
            go.transform.position = CellCenter(c);
            // Baldosa suelta, apenas visible.
            Placeholder.Box("Baldosa", go.transform, new Vector3(0f, 0.005f, 0f), new Vector3(1.1f, 0.01f, 1.1f), Placeholder.Mat("tile", new Color(0.18f, 0.16f, 0.14f)), collider: false);
            Vector3 boxPos = new Vector3(0.9f, 0f, 0.9f);
            if (TakeWall(l, c, used, out var side))
            {
                AgainstWall(c, side, 0.3f, out var p, out _);
                boxPos = p - go.transform.position;
            }
            var box = Placeholder.Box("Caja", go.transform, boxPos + Vector3.up * 0.15f, new Vector3(0.35f, 0.3f, 0.3f), Placeholder.Mat("musicbox", new Color(0.5f, 0.15f, 0.25f)));
            var trap = box.AddComponent<NoiseTrap>();
            trap.kind = NoiseTrap.Kind.MusicBox;
            trap.triggerRadius = 0.6f;
            trap.triggerCenter = go.transform; // se activa al pisar la baldosa, no la caja
        }

        static void BuildCodeMarks(FloorLayout l, Transform root, HashSet<(Vector2Int, Dir)> used)
        {
            if (string.IsNullOrEmpty(l.Code)) return;
            var names = new[] { "1ª", "2ª", "3ª" };
            for (int i = 0; i < l.CodeMarks.Count && i < 3; i++)
            {
                var c = l.CodeMarks[i];
                if (!TakeWall(l, c, used, out var side)) continue;
                AgainstWall(c, side, 0.015f, out var pos, out var rot);
                var fwd = DirUtil.Forward(side);
                var tm = Text(root, $"{names[i]} cifra\n{l.Code[i]}", pos + Vector3.up * 1.6f, Quaternion.LookRotation(fwd), new Color(0.3f, 1f, 0.4f), 0.05f);
                tm.gameObject.AddComponent<HiddenMark>();
            }
        }

        // ---------- Decoración ----------

        static void BuildProps(FloorLayout l, ScenarioDefinition s, Transform root, System.Random rng, HashSet<(Vector2Int, Dir)> used)
        {
            if (s.props == null || s.props.Length == 0) return;
            var parent = new GameObject("Decoracion").transform;
            parent.SetParent(root, false);
            for (int x = 0; x < l.Width; x++)
                for (int y = 0; y < l.Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (c == l.Spawn || c == l.Elevator) continue;
                    if (l.Arena.width > 0 && l.Arena.Contains(c) && s.objective == ObjectiveType.Balls) continue;
                    int count = l.Room[x, y] ? 2 : 1;
                    for (int k = 0; k < count; k++)
                    {
                        if (rng.NextDouble() > s.propDensity) continue;
                        if (!TakeWall(l, c, used, out var side)) break;
                        AgainstWall(c, side, 0f, out var pos, out var rot);
                        var kind = s.props[rng.Next(s.props.Length)];
                        PropFactory.Create(kind, parent, pos, rot);
                    }
                }
        }

        static void BuildWords(FloorLayout l, ScenarioDefinition s, Transform root, System.Random rng, HashSet<(Vector2Int, Dir)> used)
        {
            if (s.wallWords == null || s.wallWords.Length == 0) return;
            int count = Mathf.Max(2, l.Width * l.Height / 14);
            var paint = new Color(0.5f, 0.03f, 0.03f);
            var painted = new HashSet<Vector2Int>();
            for (int i = 0; i < count * 6 && count > 0; i++)
            {
                var c = new Vector2Int(rng.Next(l.Width), rng.Next(l.Height));
                // Una pintada por celda como mucho, y nunca en dos celdas vecinas: así no se montan.
                bool near = false;
                foreach (var p in painted) if (Mathf.Abs(p.x - c.x) + Mathf.Abs(p.y - c.y) <= 1) near = true;
                // Nada de pintadas dentro o al borde de las salas grandes: desde ahí se ven paredes de lado y de lejos.
                if (l.Arena.width > 0)
                {
                    var grown = new RectInt(l.Arena.xMin - 1, l.Arena.yMin - 1, l.Arena.width + 2, l.Arena.height + 2);
                    if (grown.Contains(c)) continue;
                }
                if (near) continue;
                foreach (var d in DirUtil.Cardinals)
                {
                    if (l.IsOpen(c, d) || used.Contains((c, d))) continue;
                    painted.Add(c);
                    // Las pintadas pueden ir encima de la decoración: no marcan el lado como usado.
                    // Van 1,5 cm por delante de la cara de la pared, mirando hacia dentro de la celda (se leen bien).
                    AgainstWall(c, d, 0.015f, out var pos, out _);
                    var word = TwoLines(s.wallWords[rng.Next(s.wallWords.Length)]);
                    var tm = Text(root, word, pos + Vector3.up * (1.9f + (float)rng.NextDouble() * 0.5f), Quaternion.LookRotation(DirUtil.Forward(d)), paint, 0.07f);
                    tm.transform.Rotate(0f, 0f, (float)rng.NextDouble() * 10f - 5f);
                    count--;
                    break;
                }
            }
        }
    }
}
