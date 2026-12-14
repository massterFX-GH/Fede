using System.Collections.Generic;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum RoomType { Hall, Entrance, Living, Kitchen, Dining, Bath, Bedroom, Studio, Garage, Laundry, Closet, Attic, Garden, Shed }

    public enum DoorKind { Arch, Door }

    public enum LinkStyle { StairsUp, StairsDown, Door }

    public class HouseRoom
    {
        public char Key;
        public string Name;
        public RoomType Type;
        /// <summary>Se puede despertar aquí al empezar la noche o tras ser atrapado.</summary>
        public bool WakeUp;
    }

    /// <summary>Paso entre dos zonas de la casa (escalera, puerta trasera...). Va pegado a una pared exterior.</summary>
    public class AreaLink
    {
        public string Id;
        public Vector2Int Cell;
        public Dir Side;
        public string ToArea;
        public string ToLink;
        public string Prompt;
        public LinkStyle Style;
    }

    /// <summary>Hueco entre dos celdas de cuartos distintos: arco abierto o puerta con hoja.</summary>
    public struct DoorSide
    {
        public string Id;
        public Vector2Int Cell;
        public Dir Side;
        public DoorKind Kind;
    }

    /// <summary>
    /// Una zona de la casa de Fede hecha a mano (planta baja, planta alta, patio). Se dibuja con letras:
    /// cada letra es un cuarto y las celdas con la misma letra forman un cuarto abierto. Los cuartos
    /// distintos solo se unen por las puertas de <see cref="Doors"/>. Cada celda mide 4 × 4 m.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class HouseArea
    {
        public string Id;
        public string Name;
        /// <summary>Filas del plano; la primera es el norte (+Z).</summary>
        public string[] Rows;
        public readonly Dictionary<char, HouseRoom> Rooms = new Dictionary<char, HouseRoom>();
        public readonly List<(char a, char b, DoorKind kind)> Doors = new List<(char, char, DoorKind)>();
        public readonly List<AreaLink> Links = new List<AreaLink>();
        /// <summary>Puerta principal (salida de la casa). Solo en la planta baja.</summary>
        public bool HasFrontDoor;
        public Vector2Int FrontDoorCell;
        public Dir FrontDoorSide;
        public bool OpenSky;

        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        public char At(Vector2Int c) => Rows[Height - 1 - c.y][c.x];

        public HouseRoom RoomAt(Vector2Int c)
        {
            if (c.x < 0 || c.y < 0 || c.x >= Width || c.y >= Height) return null;
            return Rooms.TryGetValue(At(c), out var r) ? r : null;
        }

        public List<Vector2Int> CellsOf(char key)
        {
            var list = new List<Vector2Int>();
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (At(new Vector2Int(x, y)) == key) list.Add(new Vector2Int(x, y));
            return list;
        }

        public AreaLink Link(string id)
        {
            foreach (var l in Links) if (l.Id == id) return l;
            return null;
        }

        HouseArea Room(char key, string name, RoomType type, bool wakeUp = false)
        {
            Rooms[key] = new HouseRoom { Key = key, Name = name, Type = type, WakeUp = wakeUp };
            return this;
        }

        HouseArea Door(char a, char b, DoorKind kind = DoorKind.Door)
        {
            Doors.Add((a, b, kind));
            return this;
        }

        HouseArea AddLink(string id, int x, int y, Dir side, string toArea, string toLink, string prompt, LinkStyle style)
        {
            Links.Add(new AreaLink { Id = id, Cell = new Vector2Int(x, y), Side = side, ToArea = toArea, ToLink = toLink, Prompt = prompt, Style = style });
            return this;
        }

        /// <summary>Lados de puerta calculados del plano: para cada par de cuartos, el hueco más centrado.</summary>
        public List<DoorSide> DoorSides()
        {
            var result = new List<DoorSide>();
            foreach (var (a, b, kind) in Doors)
            {
                var pairs = new List<(Vector2Int, Dir)>();
                foreach (var c in CellsOf(a))
                    foreach (var d in DirUtil.Cardinals)
                    {
                        var n = c + DirUtil.Offset(d);
                        if (n.x < 0 || n.y < 0 || n.x >= Width || n.y >= Height) continue;
                        if (At(n) == b) pairs.Add((c, d));
                    }
                if (pairs.Count == 0)
                {
                    Debug.LogWarning($"[Sotano6] Casa {Id}: los cuartos {a} y {b} no se tocan.");
                    continue;
                }
                var (cell, side) = pairs[pairs.Count / 2];
                result.Add(new DoorSide { Id = $"{Id}:{a}{b}", Cell = cell, Side = side, Kind = kind });
            }
            return result;
        }

        /// <summary>Convierte el plano en un <see cref="FloorLayout"/> que entienden el constructor y los payasos.</summary>
        public FloorLayout BuildLayout(int seed)
        {
            var l = new FloorLayout(Width, Height, seed, 1);
            var rng = new System.Random(seed);
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                {
                    var c = new Vector2Int(x, y);
                    char k = At(c);
                    if (x + 1 < Width && At(new Vector2Int(x + 1, y)) == k) l.Connect(c, Dir.E);
                    if (y + 1 < Height && At(new Vector2Int(x, y + 1)) == k) l.Connect(c, Dir.N);
                }
            foreach (var d in DoorSides()) l.Connect(d.Cell, d.Side);

            foreach (var room in Rooms.Values)
            {
                var cells = CellsOf(room.Key);
                if (cells.Count > 1) foreach (var c in cells) l.Room[c.x, c.y] = true;

                // Una lámpara por cuarto, en la celda más centrada; algunas noches hay cuartos a oscuras.
                if (cells.Count == 0) continue;
                bool lit = room.Type == RoomType.Hall || room.Type == RoomType.Garden || room.Type == RoomType.Shed || rng.NextDouble() < 0.65;
                if (!lit) continue;
                var mid = Vector2.zero;
                foreach (var c in cells) mid += (Vector2)c;
                mid /= cells.Count;
                var best = cells[0];
                foreach (var c in cells) if ((c - mid).sqrMagnitude < (best - mid).sqrMagnitude) best = c;
                l.Lights.Add(best);
                // Los pasillos largos llevan otra lámpara en la otra punta.
                if (room.Type == RoomType.Hall && cells.Count >= 5)
                {
                    l.Lights.Add(cells[0]);
                    l.Lights.Add(cells[cells.Count - 1]);
                }
            }

            // El constructor de pisos siempre pone un ascensor: se manda fuera del plano y se borra después.
            l.Elevator = new Vector2Int(-20, -20);
            l.Spawn = Vector2Int.zero;
            return l;
        }

        // ---------- La casa ----------

        static Dictionary<string, HouseArea> _areas;

        public static HouseArea Get(string id)
        {
            if (_areas == null) Build();
            return _areas.TryGetValue(id, out var a) ? a : null;
        }

        public static IEnumerable<HouseArea> All
        {
            get
            {
                if (_areas == null) Build();
                return _areas.Values;
            }
        }

        public const string Ground = "baja";
        public const string Upper = "alta";
        public const string Yard = "patio";

        static void Build()
        {
            _areas = new Dictionary<string, HouseArea>();

            // Planta baja. N arriba. K cocina, S sala, B baño, H pasillo, G cochera, E entrada, L lavado, D comedor.
            var baja = new HouseArea
            {
                Id = Ground,
                Name = "Planta baja",
                Rows = new[]
                {
                    "KKKSSSB",
                    "KKKSSSB",
                    "HHHHHHH",
                    "GGELDDD",
                    "GGELDDD",
                },
                HasFrontDoor = true,
                FrontDoorCell = new Vector2Int(2, 0),
                FrontDoorSide = Dir.S,
            }
                .Room('K', "Cocina", RoomType.Kitchen)
                .Room('S', "Sala", RoomType.Living)
                .Room('B', "Baño de abajo", RoomType.Bath, wakeUp: true)
                .Room('H', "Pasillo", RoomType.Hall)
                .Room('G', "Cochera", RoomType.Garage, wakeUp: true)
                .Room('E', "Entrada", RoomType.Entrance)
                .Room('L', "Cuarto de lavado", RoomType.Laundry, wakeUp: true)
                .Room('D', "Comedor", RoomType.Dining)
                .Door('H', 'K', DoorKind.Arch)
                .Door('H', 'S', DoorKind.Arch)
                .Door('H', 'B')
                .Door('H', 'E', DoorKind.Arch)
                .Door('H', 'L')
                .Door('H', 'D')
                .Door('H', 'G')
                .Door('K', 'S')
                .AddLink("escalera_baja", 6, 2, Dir.E, Upper, "escalera_alta", "Subir a la planta alta", LinkStyle.StairsUp)
                .AddLink("puerta_trasera", 1, 4, Dir.N, Yard, "puerta_cocina", "Salir al patio", LinkStyle.Door);
            _areas[baja.Id] = baja;

            // Planta alta. R recámara de Fede, P cuarto de grabación, Q recámara de Ian, H pasillo,
            // A ático, X clóset de blancos, W baño, N cuarto de invitados.
            var alta = new HouseArea
            {
                Id = Upper,
                Name = "Planta alta",
                Rows = new[]
                {
                    "RRRPPQQ",
                    "RRRPPQQ",
                    "HHHHHHH",
                    "AXWWNNN",
                    "AXWWNNN",
                },
            }
                .Room('R', "Recámara de Fede", RoomType.Bedroom, wakeUp: true)
                .Room('P', "Cuarto de grabación", RoomType.Studio, wakeUp: true)
                .Room('Q', "Recámara de Ian", RoomType.Bedroom, wakeUp: true)
                .Room('H', "Pasillo de arriba", RoomType.Hall)
                .Room('A', "Ático", RoomType.Attic, wakeUp: true)
                .Room('X', "Clóset de blancos", RoomType.Closet)
                .Room('W', "Baño de arriba", RoomType.Bath, wakeUp: true)
                .Room('N', "Cuarto de invitados", RoomType.Bedroom, wakeUp: true)
                .Door('H', 'R')
                .Door('H', 'P')
                .Door('H', 'Q')
                .Door('H', 'A')
                .Door('H', 'X')
                .Door('H', 'W')
                .Door('H', 'N')
                .Door('R', 'P')
                .AddLink("escalera_alta", 6, 2, Dir.E, Ground, "escalera_baja", "Bajar a la planta baja", LinkStyle.StairsDown);
            _areas[alta.Id] = alta;

            // Patio trasero. J jardín, T cobertizo.
            var patio = new HouseArea
            {
                Id = Yard,
                Name = "Patio",
                OpenSky = true,
                Rows = new[]
                {
                    "JJJJT",
                    "JJJJT",
                    "JJJJJ",
                    "JJJJJ",
                },
            }
                .Room('J', "Jardín", RoomType.Garden)
                .Room('T', "Cobertizo", RoomType.Shed, wakeUp: true)
                .Door('J', 'T')
                .AddLink("puerta_cocina", 1, 0, Dir.S, Ground, "puerta_trasera", "Entrar a la cocina", LinkStyle.Door);
            _areas[patio.Id] = patio;
        }
    }
}
