using System.Collections.Generic;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Arma una zona de la casa de Fede: usa el constructor de pisos para paredes, suelo, techo y luces,
    /// y encima pone marcos y puertas, escaleras, la puerta principal, muebles, escondites y objetos.
    /// Los muebles son figuras provisionales hasta que lleguen los modelos de los artistas.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class HouseBuilder
    {
        const float Cell = FloorBuilder.CellSize;
        const float WallH = FloorBuilder.WallHeight;
        const float WallT = 0.2f;

        static readonly Dictionary<string, ScenarioDefinition> Scenarios = new Dictionary<string, ScenarioDefinition>();

        /// <summary>Aspecto de cada zona: la casa usa las texturas de la casa; el patio, ladrillo y lodo.</summary>
        public static ScenarioDefinition ScenarioFor(HouseArea area)
        {
            if (Scenarios.TryGetValue(area.Id, out var s) && s != null) return s;
            s = ScenarioLibrary.For(ScenarioLibrary.PrologueDepth, null).Clone();
            s.kit = null;
            s.id = area.ScenarioId;
            s.displayName = "Casa de Fede · " + area.Name;
            s.lamp = area.Lamp;
            s.ambient = area.Ambient;
            s.fog = area.Fog;
            s.fogDensity = area.FogDensity;
            WallColors(area.ScenarioId, out s.wall, out s.floor, out s.ceiling);
            s.objective = ObjectiveType.Escape;
            s.layout = LayoutStyle.House;
            s.traps = TrapKinds.None;
            s.props = new PropKind[0];
            s.wallWords = new string[0];
            s.hasClowns = true;
            Scenarios[area.Id] = s;
            return s;
        }

        /// <summary>Colores lisos de respaldo si falta una textura (y para el zócalo).</summary>
        static void WallColors(string id, out Color wall, out Color floor, out Color ceiling)
        {
            switch (id)
            {
                case "fede_patio": wall = new Color(0.55f, 0.3f, 0.24f); floor = new Color(0.2f, 0.32f, 0.14f); ceiling = Color.black; break;
                case "fede_azotea": wall = new Color(0.86f, 0.85f, 0.82f); floor = new Color(0.55f, 0.2f, 0.16f); ceiling = Color.black; break;
                case "fede_sotano": wall = new Color(0.45f, 0.43f, 0.4f); floor = new Color(0.3f, 0.24f, 0.18f); ceiling = new Color(0.4f, 0.4f, 0.38f); break;
                case "backrooms": wall = new Color(0.76f, 0.66f, 0.34f); floor = new Color(0.6f, 0.52f, 0.28f); ceiling = new Color(0.8f, 0.78f, 0.7f); break;
                case "piscinas": wall = new Color(0.88f, 0.9f, 0.9f); floor = new Color(0.88f, 0.9f, 0.9f); ceiling = new Color(0.88f, 0.9f, 0.9f); break;
                case "fede_alta": wall = new Color(0.86f, 0.855f, 0.83f); floor = new Color(0.69f, 0.48f, 0.28f); ceiling = new Color(0.9f, 0.9f, 0.88f); break;
                default: wall = new Color(0.86f, 0.855f, 0.83f); floor = new Color(0.62f, 0.62f, 0.6f); ceiling = new Color(0.9f, 0.9f, 0.88f); break;
            }
        }

        public static BuiltFloor Build(HouseArea area, EscapeRun run, int seed)
        {
            var scenario = ScenarioFor(area);
            var layout = area.BuildLayout(seed);
            var built = FloorBuilder.Build(layout, scenario);
            built.Root.name = $"Casa de Fede · {area.Name}";
            var root = built.Root.transform;
            var rng = new System.Random(seed ^ 0x40E5);

            // El ascensor del constructor no se usa en la casa.
            if (built.Elevator != null) built.Elevator.transform.parent.gameObject.SetActive(false);
            if (area.OpenSky)
            {
                var ceiling = root.Find("Provisional/Techo");
                if (ceiling != null) ceiling.gameObject.SetActive(false);
            }

            var taken = new HashSet<(Vector2Int, Dir)>();
            foreach (var d in area.DoorSides()) BuildDoorway(d, root, scenario, run);
            foreach (var link in area.Links)
            {
                taken.Add((link.Cell, link.Side));
                // Escaleras, escotillas y túnel de verdad: solo un hueco en el muro; el paso se arma aparte.
                var module = LinkModule.For(link);
                if (module != null) BuildWalkableLink(link, module, root, scenario);
                else BuildLink(link, root);
            }
            if (area.HasFrontDoor)
            {
                taken.Add((area.FrontDoorCell, area.FrontDoorSide));
                BuildFrontDoor(area.FrontDoorCell, area.FrontDoorSide, root);
            }
            BuildExits(area, run, root, taken);

            // Celdas con objetos: ahí no van muebles grandes que los tapen.
            var itemCells = new HashSet<Vector2Int>();
            foreach (var it in run.Items)
                if (it.Area == area.Id && !it.Held && !it.Used) itemCells.Add(FloorBuilder.WorldToCell(it.Position));
            // Celdas de los papeles y del aparato: ahí no va ningún mueble (ni chico) pegado a la pared.
            var clueCells = new HashSet<Vector2Int>();
            EscapePuzzles.ReserveCells(run, area, clueCells);
            itemCells.UnionWith(clueCells);

            var furniture = new GameObject("Muebles").transform;
            furniture.SetParent(root, false);
            foreach (var room in area.Rooms.Values) Furnish(area, room, layout, furniture, built, rng, taken, itemCells, clueCells);

            var items = new List<Vector3>();
            foreach (var it in run.Items)
                if (it.Area == area.Id && !it.Held && !it.Used) items.Add(it.Position);
            // Los papeles (y la nota del inicio) y el aparato tampoco deben quedar tapados por muebles.
            foreach (var c in run.Clues)
                if (c.Area == area.Id) items.Add(c.Position);
            if (run.Station != null && run.Station.Area == area.Id) items.Add(run.Station.Position);
            var decor = new GameObject("Detalles de la casa real").transform;
            decor.SetParent(root, false);
            foreach (var room in area.Rooms.Values) Dress(area, room, layout, decor, rng, taken, items);
            if (area.Id == HouseArea.Pools) Poolrooms(area, run, root, items);
            FinishLights(area, built);
            if (area.LowWalls > 0f) LowerWalls(root, area.LowWalls);

            foreach (var it in run.Items)
                if (it.Area == area.Id && !it.Held && !it.Used) SpawnItem(it, root);
            EscapePuzzles.Spawn(run, area, root);
            StoryAlbum.Spawn(run, area, root);
            // Nada enfrente de las puertas (puerta de gis, salidas, pasos y puertas entre cuartos). Va al final,
            // después de cualquier paso que acomode muebles.
            ClearDoorways(area, run, root, built);
            return built;
        }

        // ---------- Marcos y puertas ----------

        static void BuildDoorway(DoorSide d, Transform root, ScenarioDefinition s, EscapeRun run)
        {
            float gap = d.Kind == DoorKind.Door ? 1.1f : 2.2f;
            var fwd = DirUtil.Forward(d.Side);
            var frame = new GameObject(d.Kind == DoorKind.Door ? "Puerta" : "Arco").transform;
            frame.SetParent(root, false);
            frame.SetPositionAndRotation(FloorBuilder.CellCenter(d.Cell) + fwd * (Cell / 2f), Quaternion.LookRotation(fwd));

            float stub = (Cell + WallT - gap) / 2f;
            var wallMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(stub, WallH), s.wall);
            float side = gap / 2f + stub / 2f;
            // Grosor intermedio entre los dos que usan los tramos de pared vecinos: así sus caras nunca coinciden (z-fighting).
            // Los tramos vecinos miden WallT o WallT + 2·ZOffset: con 4·ZOffset sus caras quedan al menos ZOffset afuera.
            float thick = WallT + FloorBuilder.ZOffset * 4f;
            Placeholder.Box("Pared", frame, new Vector3(-side, WallH / 2f, 0f), new Vector3(stub, WallH, thick), wallMat);
            Placeholder.Box("Pared", frame, new Vector3(side, WallH / 2f, 0f), new Vector3(stub, WallH, thick), wallMat);
            float lintel = WallH - 2.2f;
            var lintelMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(gap, lintel), s.wall);
            // El dintel un poco más delgado que los muros de los lados, que se enciman con él.
            Placeholder.Box("Dintel", frame, new Vector3(0f, 2.2f + lintel / 2f, 0f), new Vector3(gap, lintel, WallT - FloorBuilder.ZOffset), lintelMat);

            var trim = Placeholder.Mat("door_trim", new Color(0.18f, 0.12f, 0.08f));
            Placeholder.Box("Marco", frame, new Vector3(-gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(0f, 2.22f, 0f), new Vector3(gap + 0.08f, 0.08f, WallT + 0.04f + FloorBuilder.ZOffset * 2f), trim, collider: false);

            if (d.Kind != DoorKind.Door) return;
            var hinge = new GameObject("Bisagra").transform;
            hinge.SetParent(frame, false);
            hinge.localPosition = new Vector3(-gap / 2f + 0.02f, 0f, 0f);
            var wood = Placeholder.Mat("house_door_walnut", new Color(0.4f, 0.24f, 0.14f), smoothness: 0.45f);
            var leaf = Placeholder.Box("Hoja", hinge, new Vector3(gap / 2f - 0.02f, 1.08f, 0f), new Vector3(gap - 0.06f, 2.14f, 0.05f), wood);
            var knob = Placeholder.Mat("knob", new Color(0.7f, 0.6f, 0.3f), smoothness: 0.8f);
            Placeholder.Shape(PrimitiveType.Sphere, "Perilla", leaf.transform, new Vector3(0.38f, -0.03f, 0.9f), new Vector3(0.06f, 0.03f, 1.4f), knob);
            leaf.AddComponent<HouseDoor>().Init(d.Id, hinge, run.OpenDoors.Contains(d.Id));
        }

        // ---------- Escaleras y puertas a otras zonas ----------

        static void AgainstWall(Vector2Int c, Dir side, float inset, out Vector3 pos, out Quaternion rot)
        {
            var fwd = DirUtil.Forward(side);
            // Siempre unos milímetros separado de la pared (más el desfase de grosor de los tramos), para que lo que va
            // pegado a ella (cuadros, pasos, puertas pintadas) no parpadee con la cara del muro.
            pos = FloorBuilder.CellCenter(c) + fwd * (Cell / 2f - WallT / 2f - FloorBuilder.ZOffset * 2f - inset);
            rot = Quaternion.LookRotation(-fwd);
        }

        /// <summary>Punto donde aparece el jugador al llegar por un paso, mirando hacia el cuarto.</summary>
        public static void LinkArrival(AreaLink link, out Vector3 pos, out float yaw)
        {
            var fwd = DirUtil.Forward(link.Side);
            pos = FloorBuilder.CellCenter(link.Cell) - fwd * 0.2f + Vector3.up * 0.05f;
            var look = -fwd;
            yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        }

        static void BuildLink(AreaLink link, Transform root)
        {
            AgainstWall(link.Cell, link.Side, 0f, out var pos, out var rot);
            var go = new GameObject("Paso: " + link.Prompt).transform;
            go.SetParent(root, false);
            go.SetPositionAndRotation(pos, rot);
            var wood = Placeholder.Mat("stairs", new Color(0.35f, 0.25f, 0.17f), smoothness: 0.3f);
            var dark = Placeholder.Mat("black", Color.black);

            switch (link.Style)
            {
                case LinkStyle.StairsUp:
                    // Escalones que suben hacia la pared y un hueco oscuro arriba.
                    for (int i = 0; i < 6; i++)
                    {
                        float h = 0.22f * (i + 1);
                        Placeholder.Box("Escalon", go, new Vector3(0f, h / 2f, 1.7f - i * 0.3f), new Vector3(1.4f, h, 0.3f), wood, collider: false);
                    }
                    Placeholder.Box("Hueco", go, new Vector3(0f, 2.2f, 0.12f), new Vector3(1.4f, 1.4f, 0.02f), dark, collider: false);
                    Placeholder.Box("Barandal", go, new Vector3(0.75f, 1.2f, 0.9f), new Vector3(0.05f, 0.05f, 1.8f), wood, collider: false);
                    break;
                case LinkStyle.StairsDown:
                    // Hueco de la escalera en el suelo, con barandal.
                    Placeholder.Box("Hueco", go, new Vector3(0f, 0.005f, 0.9f), new Vector3(1.4f, 0.01f, 1.6f), dark, collider: false);
                    for (int i = 0; i < 3; i++)
                        Placeholder.Box("Escalon", go, new Vector3(0f, 0.012f, 1.5f - i * 0.35f), new Vector3(1.3f, 0.01f, 0.12f), wood, collider: false);
                    Placeholder.Box("Barandal", go, new Vector3(-0.75f, 0.9f, 0.9f), new Vector3(0.05f, 0.05f, 1.6f), wood, collider: false);
                    Placeholder.Box("Poste", go, new Vector3(-0.75f, 0.45f, 1.7f), new Vector3(0.07f, 0.9f, 0.07f), wood, collider: false);
                    break;
                case LinkStyle.Door:
                    Placeholder.Box("Puerta", go, new Vector3(0f, 1.08f, 0.04f), new Vector3(1f, 2.14f, 0.06f), Placeholder.Mat("back_door", new Color(0.3f, 0.32f, 0.3f)), collider: false);
                    Placeholder.Box("Ventanita", go, new Vector3(0f, 1.6f, 0.075f), new Vector3(0.5f, 0.4f, 0.01f), Placeholder.Mat("night_glass", new Color(0.05f, 0.07f, 0.12f), new Color(0.04f, 0.06f, 0.12f)), collider: false);
                    break;
                default:
                    LinkDecor(link, go);
                    break;
            }

            // Zona para apuntar y usar el paso.
            var use = new GameObject("Usar").transform;
            use.SetParent(go, false);
            use.localPosition = new Vector3(0f, 1f, link.Style == LinkStyle.ShedDoor ? 1.95f : 0.6f);
            var box = use.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1.6f, 2f, 1.2f);
            box.isTrigger = true;
            use.gameObject.AddComponent<AreaLinkDoor>().Link = link;
        }

        static void BuildFrontDoor(Vector2Int cell, Dir side, Transform root)
        {
            AgainstWall(cell, side, 0f, out var pos, out var rot);
            var go = new GameObject("Puerta principal").transform;
            go.SetParent(root, false);
            go.SetPositionAndRotation(pos, rot);
            // Puerta pivotante de nogal, de piso a techo, con jaladera vertical negra (house tour 2023).
            var wood = SurfaceMaterials.Textured("fede_walnut", new Vector2(1.5f, 2.85f), new Color(0.4f, 0.24f, 0.14f), 0.45f);
            var metal = Placeholder.Mat("front_handle", new Color(0.05f, 0.05f, 0.05f), smoothness: 0.6f);
            var door = Placeholder.Box("Puerta", go, new Vector3(0f, 1.42f, 0.06f), new Vector3(1.5f, 2.85f, 0.1f), wood);
            Placeholder.Box("Marco", go, new Vector3(0f, 2.9f, 0.08f), new Vector3(1.7f, 0.1f, 0.14f), Placeholder.Mat("front_frame", new Color(0.05f, 0.05f, 0.05f)), collider: false);
            Placeholder.Box("Jaladera", go, new Vector3(0.55f, 1.2f, 0.16f), new Vector3(0.04f, 1.3f, 0.04f), metal, collider: false);
            Placeholder.Box("Cerradura", go, new Vector3(0.55f, 1.05f, 0.115f), new Vector3(0.08f, 0.16f, 0.02f), Placeholder.Mat("lock", new Color(0.6f, 0.55f, 0.4f), smoothness: 0.8f), collider: false);
            // Una luz roja tenue encima: se ve de lejos dónde está la salida.
            var l = new GameObject("Luz de la salida").AddComponent<Light>();
            l.transform.SetParent(go, false);
            l.transform.localPosition = new Vector3(0f, 2.5f, 0.5f);
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 1.2f;
            l.color = new Color(1f, 0.35f, 0.25f);
            door.AddComponent<FrontDoor>();
        }

        // ---------- Muebles y escondites ----------

        static bool IsDeep(HouseProp p) => p == HouseProp.Car || p == HouseProp.DiningTable || p == HouseProp.Sofa
            || p == HouseProp.SofaL || p == HouseProp.FedeBed || p == HouseProp.GamerDesk || p == HouseProp.PoufFuton;

        static void Furnish(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, BuiltFloor built,
            System.Random rng, HashSet<(Vector2Int, Dir)> taken, HashSet<Vector2Int> itemCells, HashSet<Vector2Int> clueCells)
        {
            var slots = new List<(Vector2Int cell, Dir side)>();
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                    if (!l.IsOpen(c, d) && !taken.Contains((c, d)) && !clueCells.Contains(c)) slots.Add((c, d));
            // Barajar.
            for (int i = slots.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (slots[i], slots[j]) = (slots[j], slots[i]);
            }

            int next = 0;
            int hides = HidingCount(room.Type);
            for (int i = 0; i < hides && next < slots.Count; i++, next++)
                BuildHidingSpot(slots[next].cell, slots[next].side, room.Type, parent, built);

            foreach (var p in FurnitureFor(room.Type))
            {
                // El barandal de vidrio sólo en el pasillo de arriba (se asoma a la sala de doble altura).
                if (p == HouseProp.GlassRailing && area.Id != HouseArea.Upper) continue;
                // Busca un hueco donde el mueble no tape un objeto.
                int pick = -1;
                for (int k = next; k < slots.Count; k++)
                    if (!IsDeep(p) || !itemCells.Contains(slots[k].cell)) { pick = k; break; }
                if (pick < 0) break;
                (slots[next], slots[pick]) = (slots[pick], slots[next]);
                var (cell, side) = slots[next++];
                AgainstWall(cell, side, 0f, out var pos, out var rot);
                var made = HouseFurniture.Create(p, parent, pos, rot);
                if (p == HouseProp.FedeBed && made != null) BedHidingSpot(made, built);
            }
        }

        /// <summary>Debajo de la cama también te puedes esconder (y el payaso también se agacha a revisar).</summary>
        static void BedHidingSpot(GameObject bed, BuiltFloor built)
        {
            var rs = bed.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var fwd = bed.transform.forward;
            // Qué tan lejos llega la cama hacia el cuarto, desde donde está pegada a la pared.
            float reach = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(fwd.x), 0f, Mathf.Abs(fwd.z))));
            var floorY = bed.transform.position.y;

            var hit = new GameObject("Debajo de la cama");
            hit.transform.SetParent(bed.transform, true);
            hit.transform.position = new Vector3(b.center.x, floorY + 0.25f, b.center.z);
            hit.transform.rotation = bed.transform.rotation;
            var box = hit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            // La caja va en coordenadas del objeto: si la cama está girada, se ajusta el tamaño.
            var local = bed.transform.InverseTransformVector(b.size);
            box.size = new Vector3(Mathf.Abs(local.x) * 0.9f, 0.5f / Mathf.Max(0.01f, bed.transform.lossyScale.y), Mathf.Abs(local.z) * 0.9f);

            var view = new GameObject("Vista").transform;
            view.SetParent(hit.transform, true);
            view.position = new Vector3(b.center.x, floorY + 0.2f, b.center.z) + fwd * (reach - 0.25f);
            view.rotation = Quaternion.LookRotation(fwd);

            var spot = hit.AddComponent<HidingSpot>();
            spot.viewPoint = view;
            spot.prompt = "Esconderse bajo la cama";
            built.HidingSpots.Add(spot);
        }

        static int HidingCount(RoomType t)
        {
            switch (t)
            {
                case RoomType.Bedroom:
                case RoomType.Closet:
                case RoomType.WalkIn:
                case RoomType.Attic:
                case RoomType.Studio:
                case RoomType.Laundry:
                case RoomType.Shed:
                case RoomType.Kitchen:
                case RoomType.Living:
                case RoomType.GameRoom:
                case RoomType.PaintRoom:
                case RoomType.Storage:
                case RoomType.Garage:
                case RoomType.Stairwell:
                    return 1;
                default:
                    return 0;
            }
        }

        /// <summary>Muebles pegados a la pared, según lo que se ve en los videos de la casa.</summary>
        static IEnumerable<HouseProp> FurnitureFor(RoomType t)
        {
            switch (t)
            {
                case RoomType.Living: return new[] { HouseProp.Fireplace, HouseProp.SofaL, HouseProp.TvWall, HouseProp.FloorLamp, HouseProp.Plushies, HouseProp.FloorLamp };
                case RoomType.Kitchen: return new[] { HouseProp.KitchenWall, HouseProp.PinkFridge, HouseProp.Counter, HouseProp.Shelf };
                case RoomType.Dining: return new[] { HouseProp.Painting, HouseProp.FloorLamp, HouseProp.Shelf };
                case RoomType.Bath: return new[] { HouseProp.Toilet, HouseProp.Sink };
                case RoomType.Bedroom: return new[] { HouseProp.FedeBed, HouseProp.Dresser, HouseProp.MiniSplit, HouseProp.Plushies, HouseProp.FloorLamp, HouseProp.Painting };
                case RoomType.WalkIn: return new[] { HouseProp.ClosetWall, HouseProp.ClosetWall, HouseProp.Suitcase };
                case RoomType.SecretRoom: return new[] { HouseProp.Mattress, HouseProp.Plushies, HouseProp.Boxes };
                case RoomType.Studio: return new[] { HouseProp.GamerDesk, HouseProp.Shelf, HouseProp.Plushies, HouseProp.MiniSplit, HouseProp.Boxes };
                case RoomType.GameRoom: return new[] { HouseProp.TvWall, HouseProp.SofaL, HouseProp.Plushies, HouseProp.Monitors, HouseProp.Plushies };
                case RoomType.PaintRoom: return new[] { HouseProp.PoufFuton, HouseProp.Mattress, HouseProp.Boxes };
                case RoomType.Garage: return new[] { HouseProp.SlattedGate, HouseProp.Workbench, HouseProp.Toolbox, HouseProp.Boxes, HouseProp.Shelf };
                case RoomType.Laundry: return new[] { HouseProp.Washer, HouseProp.Washer, HouseProp.Boxes };
                case RoomType.Closet: return new[] { HouseProp.Shelf, HouseProp.Suitcase };
                case RoomType.Attic: return new[] { HouseProp.Boxes, HouseProp.Boxes, HouseProp.Mattress, HouseProp.Plush, HouseProp.Suitcase };
                case RoomType.Garden: return new[] { HouseProp.Bush, HouseProp.Bush, HouseProp.Bench, HouseProp.Bush, HouseProp.Bush };
                case RoomType.Terrace: return new[] { HouseProp.Bench, HouseProp.FloorLamp, HouseProp.Bush };
                case RoomType.Roof: return new[] { HouseProp.Boxes, HouseProp.Mattress };
                case RoomType.Shed: return new[] { HouseProp.Workbench, HouseProp.Toolbox, HouseProp.Boxes };
                case RoomType.Stairwell: return new[] { HouseProp.Boxes, HouseProp.Toolbox };
                case RoomType.Basement: return new[] { HouseProp.Boxes, HouseProp.Mattress, HouseProp.Suitcase };
                case RoomType.Storage: return new[] { HouseProp.Boxes, HouseProp.Boxes, HouseProp.Shelf, HouseProp.Suitcase, HouseProp.Toolbox };
                case RoomType.BrokenRoom: return new[] { HouseProp.Boxes, HouseProp.Mattress };
                case RoomType.Bunker: return new[] { HouseProp.Shelf, HouseProp.Boxes };
                case RoomType.BackroomsOffice: return new[] { HouseProp.Monitors, HouseProp.Shelf, HouseProp.Boxes, HouseProp.Counter };
                case RoomType.Hall: return new[] { HouseProp.Painting, HouseProp.GlassRailing };
                case RoomType.Entrance: return new[] { HouseProp.Painting };
                default: return new HouseProp[0];
            }
        }

        /// <summary>Muebles que van al centro del cuarto.</summary>
        static HouseProp[] CenterFor(RoomType t)
        {
            switch (t)
            {
                case RoomType.Living: return new[] { HouseProp.CoffeeTable };
                case RoomType.Kitchen: return new[] { HouseProp.KitchenIsland };
                case RoomType.Dining: return new[] { HouseProp.DiningTable };
                case RoomType.Garage: return new[] { HouseProp.Car };
                case RoomType.Garden: return new[] { HouseProp.VolcanicRocks };
                case RoomType.Roof: return new[] { HouseProp.Tent };
                case RoomType.Basement: return new[] { HouseProp.Ritual };
                default: return new HouseProp[0];
            }
        }

        static void BuildHidingSpot(Vector2Int cell, Dir side, RoomType type, Transform parent, BuiltFloor built)
        {
            AgainstWall(cell, side, 0f, out var pos, out var rot);
            var go = new GameObject(type == RoomType.Kitchen ? "Alacena" : "Ropero");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var wood = Placeholder.Mat("wardrobe_walnut", new Color(0.4f, 0.24f, 0.14f), smoothness: 0.4f);
            var slit = Placeholder.Mat("slit", new Color(0.02f, 0.02f, 0.02f));
            var body = Placeholder.Box("Cuerpo", go.transform, new Vector3(0f, 1.05f, 0.35f), new Vector3(1.2f, 2.1f, 0.7f), wood);
            Placeholder.Box("Junta", go.transform, new Vector3(0f, 1.05f, 0.705f), new Vector3(0.02f, 2f, 0.01f), slit, collider: false);
            for (int i = 0; i < 3; i++)
                Placeholder.Box("Rendija", go.transform, new Vector3(0f, 1.55f + i * 0.08f, 0.706f), new Vector3(0.6f, 0.025f, 0.01f), slit, collider: false);

            var view = new GameObject("Vista").transform;
            view.SetParent(go.transform, false);
            view.localPosition = new Vector3(0f, 1.6f, 0.76f);
            view.localRotation = Quaternion.identity;

            var spot = body.AddComponent<HidingSpot>();
            spot.viewPoint = view;
            built.HidingSpots.Add(spot);
        }

        // ---------- Objetos ----------

        public static GameObject SpawnItem(ItemState it, Transform root)
        {
            var go = new GameObject("Objeto: " + it.Name);
            go.transform.SetParent(root, false);
            // Posición dentro de la zona: así sirve igual al armar la zona que con la zona ya puesta en su altura.
            go.transform.localPosition = it.Position;
            var glow = Placeholder.Mat("item_" + it.Id, it.Color, it.Color * 1.6f, 0.8f);
            if (it.Id.StartsWith("llave"))
            {
                Placeholder.Box("Mango", go.transform, new Vector3(0f, 0.03f, -0.07f), new Vector3(0.09f, 0.02f, 0.09f), glow, collider: false);
                Placeholder.Box("Barra", go.transform, new Vector3(0f, 0.03f, 0.04f), new Vector3(0.025f, 0.02f, 0.16f), glow, collider: false);
                Placeholder.Box("Diente", go.transform, new Vector3(0.025f, 0.03f, 0.1f), new Vector3(0.03f, 0.02f, 0.025f), glow, collider: false);
            }
            else Placeholder.Box("Objeto", go.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.2f, 0.16f, 0.2f), glow, collider: false);

            var l = new GameObject("Brillo").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            l.type = LightType.Point;
            l.range = 1.6f;
            l.intensity = 0.8f;
            l.color = it.Color;

            // Zona grande para poder apuntarlo fácil, también en el teléfono.
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.45f;
            col.center = new Vector3(0f, 0.2f, 0f);
            col.isTrigger = true;
            go.AddComponent<EscapeItemPickup>().State = it;
            return go;
        }
    }
}
