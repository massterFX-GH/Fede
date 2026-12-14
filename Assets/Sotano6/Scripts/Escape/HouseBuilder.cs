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
            if (area.OpenSky)
            {
                s = ScenarioLibrary.For(12, null).Clone(); // túneles: ladrillo y tierra
                s.displayName = "Patio de la casa de Fede";
                s.lamp = new Color(0.6f, 0.7f, 1f);
                s.fog = new Color(0.02f, 0.025f, 0.04f);
                s.fogDensity = 0.04f;
                s.ambient = new Color(0.07f, 0.08f, 0.11f); // luz de luna
            }
            else
            {
                s = ScenarioLibrary.For(ScenarioLibrary.PrologueDepth, null).Clone();
                s.displayName = "Casa de Fede";
            }
            s.objective = ObjectiveType.Escape;
            s.layout = LayoutStyle.House;
            s.traps = TrapKinds.None;
            s.props = new PropKind[0];
            s.wallWords = new string[0];
            s.hasClowns = true;
            Scenarios[area.Id] = s;
            return s;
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
                BuildLink(link, root);
            }
            if (area.HasFrontDoor)
            {
                taken.Add((area.FrontDoorCell, area.FrontDoorSide));
                BuildFrontDoor(area.FrontDoorCell, area.FrontDoorSide, root);
            }

            // Celdas con objetos: ahí no van muebles grandes que los tapen.
            var itemCells = new HashSet<Vector2Int>();
            foreach (var it in run.Items)
                if (it.Area == area.Id && !it.Held && !it.Used) itemCells.Add(FloorBuilder.WorldToCell(it.Position));

            var furniture = new GameObject("Muebles").transform;
            furniture.SetParent(root, false);
            foreach (var room in area.Rooms.Values) Furnish(area, room, layout, furniture, built, rng, taken, itemCells);

            foreach (var it in run.Items)
                if (it.Area == area.Id && !it.Held && !it.Used) SpawnItem(it, root);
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
            Placeholder.Box("Pared", frame, new Vector3(-side, WallH / 2f, 0f), new Vector3(stub, WallH, WallT), wallMat);
            Placeholder.Box("Pared", frame, new Vector3(side, WallH / 2f, 0f), new Vector3(stub, WallH, WallT), wallMat);
            float lintel = WallH - 2.2f;
            var lintelMat = SurfaceMaterials.Get(s, SurfaceMaterials.Surface.Wall, new Vector2(gap, lintel), s.wall);
            Placeholder.Box("Dintel", frame, new Vector3(0f, 2.2f + lintel / 2f, 0f), new Vector3(gap, lintel, WallT), lintelMat);

            var trim = Placeholder.Mat("door_trim", new Color(0.18f, 0.12f, 0.08f));
            Placeholder.Box("Marco", frame, new Vector3(-gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(gap / 2f, 1.1f, 0f), new Vector3(0.08f, 2.2f, WallT + 0.04f), trim, collider: false);
            Placeholder.Box("Marco", frame, new Vector3(0f, 2.22f, 0f), new Vector3(gap + 0.08f, 0.08f, WallT + 0.04f), trim, collider: false);

            if (d.Kind != DoorKind.Door) return;
            var hinge = new GameObject("Bisagra").transform;
            hinge.SetParent(frame, false);
            hinge.localPosition = new Vector3(-gap / 2f + 0.02f, 0f, 0f);
            var wood = Placeholder.Mat("house_door", new Color(0.42f, 0.3f, 0.2f), smoothness: 0.35f);
            var leaf = Placeholder.Box("Hoja", hinge, new Vector3(gap / 2f - 0.02f, 1.08f, 0f), new Vector3(gap - 0.06f, 2.14f, 0.05f), wood);
            var knob = Placeholder.Mat("knob", new Color(0.7f, 0.6f, 0.3f), smoothness: 0.8f);
            Placeholder.Shape(PrimitiveType.Sphere, "Perilla", leaf.transform, new Vector3(0.38f, -0.03f, 0.9f), new Vector3(0.06f, 0.03f, 1.4f), knob);
            leaf.AddComponent<HouseDoor>().Init(d.Id, hinge, run.OpenDoors.Contains(d.Id));
        }

        // ---------- Escaleras y puertas a otras zonas ----------

        static void AgainstWall(Vector2Int c, Dir side, float inset, out Vector3 pos, out Quaternion rot)
        {
            var fwd = DirUtil.Forward(side);
            pos = FloorBuilder.CellCenter(c) + fwd * (Cell / 2f - WallT / 2f - inset);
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
                default:
                    Placeholder.Box("Puerta", go, new Vector3(0f, 1.08f, 0.04f), new Vector3(1f, 2.14f, 0.06f), Placeholder.Mat("back_door", new Color(0.3f, 0.32f, 0.3f)), collider: false);
                    Placeholder.Box("Ventanita", go, new Vector3(0f, 1.6f, 0.075f), new Vector3(0.5f, 0.4f, 0.01f), Placeholder.Mat("night_glass", new Color(0.05f, 0.07f, 0.12f), new Color(0.04f, 0.06f, 0.12f)), collider: false);
                    break;
            }

            // Zona para apuntar y usar el paso.
            var use = new GameObject("Usar").transform;
            use.SetParent(go, false);
            use.localPosition = new Vector3(0f, 1f, 0.6f);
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
            var wood = Placeholder.Mat("front_door", new Color(0.32f, 0.16f, 0.1f), smoothness: 0.4f);
            var metal = Placeholder.Mat("lock", new Color(0.6f, 0.55f, 0.4f), smoothness: 0.8f);
            var door = Placeholder.Box("Puerta", go, new Vector3(0f, 1.15f, 0.06f), new Vector3(1.3f, 2.3f, 0.1f), wood);
            Placeholder.Box("Marco", go, new Vector3(0f, 2.35f, 0.08f), new Vector3(1.6f, 0.12f, 0.14f), Placeholder.Mat("door_trim", new Color(0.18f, 0.12f, 0.08f)), collider: false);
            Placeholder.Box("Cerradura", go, new Vector3(0.45f, 1.05f, 0.13f), new Vector3(0.12f, 0.2f, 0.04f), metal, collider: false);
            Placeholder.Shape(PrimitiveType.Sphere, "Perilla", go, new Vector3(0.45f, 0.95f, 0.16f), Vector3.one * 0.08f, metal);
            // Una luz roja tenue encima: se ve de lejos dónde está la salida.
            var l = new GameObject("Luz de la salida").AddComponent<Light>();
            l.transform.SetParent(go, false);
            l.transform.localPosition = new Vector3(0f, 2.6f, 0.4f);
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 1.2f;
            l.color = new Color(1f, 0.35f, 0.25f);
            door.AddComponent<FrontDoor>();
        }

        // ---------- Muebles y escondites ----------

        static bool IsDeep(HouseProp p) => p == HouseProp.Car || p == HouseProp.DiningTable || p == HouseProp.Sofa;

        static void Furnish(HouseArea area, HouseRoom room, FloorLayout l, Transform parent, BuiltFloor built,
            System.Random rng, HashSet<(Vector2Int, Dir)> taken, HashSet<Vector2Int> itemCells)
        {
            var slots = new List<(Vector2Int cell, Dir side)>();
            foreach (var c in area.CellsOf(room.Key))
                foreach (var d in DirUtil.Cardinals)
                    if (!l.IsOpen(c, d) && !taken.Contains((c, d))) slots.Add((c, d));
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
                // Busca un hueco donde el mueble no tape un objeto.
                int pick = -1;
                for (int k = next; k < slots.Count; k++)
                    if (!IsDeep(p) || !itemCells.Contains(slots[k].cell)) { pick = k; break; }
                if (pick < 0) break;
                (slots[next], slots[pick]) = (slots[pick], slots[next]);
                var (cell, side) = slots[next++];
                AgainstWall(cell, side, 0f, out var pos, out var rot);
                HouseFurniture.Create(p, parent, pos, rot);
            }
        }

        static int HidingCount(RoomType t)
        {
            switch (t)
            {
                case RoomType.Bedroom:
                case RoomType.Closet:
                case RoomType.Attic:
                case RoomType.Studio:
                case RoomType.Laundry:
                case RoomType.Shed:
                case RoomType.Kitchen:
                case RoomType.Living:
                    return 1;
                default:
                    return 0;
            }
        }

        static IEnumerable<HouseProp> FurnitureFor(RoomType t)
        {
            switch (t)
            {
                case RoomType.Living: return new[] { HouseProp.Sofa, HouseProp.TvStand, HouseProp.Painting, HouseProp.Shelf, HouseProp.Plush };
                case RoomType.Kitchen: return new[] { HouseProp.Fridge, HouseProp.Stove, HouseProp.Counter, HouseProp.Counter, HouseProp.Shelf };
                case RoomType.Dining: return new[] { HouseProp.DiningTable, HouseProp.Painting, HouseProp.Shelf };
                case RoomType.Bath: return new[] { HouseProp.Toilet, HouseProp.Sink };
                case RoomType.Bedroom: return new[] { HouseProp.Bed, HouseProp.Nightstand, HouseProp.Painting, HouseProp.Plush };
                case RoomType.Studio: return new[] { HouseProp.Monitors, HouseProp.Shelf, HouseProp.Plush, HouseProp.Painting };
                case RoomType.Garage: return new[] { HouseProp.Car, HouseProp.Workbench, HouseProp.Toolbox, HouseProp.Boxes, HouseProp.Shelf };
                case RoomType.Laundry: return new[] { HouseProp.Washer, HouseProp.Washer, HouseProp.Boxes };
                case RoomType.Closet: return new[] { HouseProp.Shelf, HouseProp.Suitcase };
                case RoomType.Attic: return new[] { HouseProp.Boxes, HouseProp.Boxes, HouseProp.Mattress, HouseProp.Plush, HouseProp.Suitcase };
                case RoomType.Garden: return new[] { HouseProp.Bush, HouseProp.Bench, HouseProp.Bush, HouseProp.Bush };
                case RoomType.Shed: return new[] { HouseProp.Workbench, HouseProp.Toolbox, HouseProp.Boxes };
                case RoomType.Hall:
                case RoomType.Entrance: return new[] { HouseProp.Painting, HouseProp.Painting };
                default: return new HouseProp[0];
            }
        }

        static void BuildHidingSpot(Vector2Int cell, Dir side, RoomType type, Transform parent, BuiltFloor built)
        {
            AgainstWall(cell, side, 0f, out var pos, out var rot);
            var go = new GameObject(type == RoomType.Kitchen ? "Alacena" : "Ropero");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var wood = Placeholder.Mat("wardrobe_house", new Color(0.36f, 0.24f, 0.15f), smoothness: 0.3f);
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
            go.transform.position = it.Position;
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
