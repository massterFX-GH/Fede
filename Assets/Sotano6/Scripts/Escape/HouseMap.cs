using System.Collections.Generic;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum RoomType { Hall, Entrance, Living, Kitchen, Dining, Bath, Bedroom, Studio, Garage, Laundry, Closet, Attic, Garden, Shed, Gaming, Basement, Tunnel, Bunker }

    /// <summary>Arch: hueco ancho. Door: puerta con hoja. Open: sin pared entre los dos cuartos (pasto y terraza).</summary>
    public enum DoorKind { Arch, Door, Open }

    public enum LinkStyle { StairsUp, StairsDown, Door, Hatch, Tunnel, Elevator }

    public class HouseRoom
    {
        public char Key;
        public string BaseName;
        public RoomType Type;
        /// <summary>Se puede despertar aquí al empezar la noche o tras ser atrapado.</summary>
        public bool WakeUp;
        public RoomStyle BaseStyle;
        /// <summary>Si tiene temas, cada noche le toca uno distinto (cuartos del búnker).</summary>
        public bool Themed;
        /// <summary>Tema de esta noche (lo pone <see cref="HouseArea.SetNight"/>).</summary>
        public RoomStyle Theme;

        public RoomStyle Style => Theme ?? BaseStyle ?? RoomStyle.HouseWhite;
        public string Name => Theme != null && !string.IsNullOrEmpty(Theme.Name) ? Theme.Name : BaseName;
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
        /// <summary>Escenario base de la zona (niebla, luz ambiente, sonidos).</summary>
        public string ScenarioId = "casa";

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

        HouseArea Room(char key, string name, RoomType type, RoomStyle style, bool wakeUp = false, bool themed = false)
        {
            Rooms[key] = new HouseRoom { Key = key, BaseName = name, Type = type, WakeUp = wakeUp, BaseStyle = style, Themed = themed };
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
                if (kind == DoorKind.Open) continue;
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
            // Cuartos sin pared entre ellos (pasto y terraza): se unen por todo el borde.
            foreach (var (a, b, kind) in Doors)
            {
                if (kind != DoorKind.Open) continue;
                foreach (var c in CellsOf(a))
                    foreach (var d in DirUtil.Cardinals)
                    {
                        var n = c + DirUtil.Offset(d);
                        if (n.x >= 0 && n.y >= 0 && n.x < Width && n.y < Height && At(n) == b) l.Connect(c, d);
                    }
            }

            foreach (var room in Rooms.Values)
            {
                var cells = CellsOf(room.Key);
                if (cells.Count > 1) foreach (var c in cells) l.Room[c.x, c.y] = true;

                // Una lámpara por cuarto, en la celda más centrada; algunas noches hay cuartos a oscuras.
                if (cells.Count == 0) continue;
                bool lit = room.Type == RoomType.Hall || room.Type == RoomType.Garden || room.Type == RoomType.Shed
                    || room.Type == RoomType.Tunnel || rng.NextDouble() < 0.65;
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
        public const string Yard = "jardin";
        public const string Basement = "sotano";
        public const string Bunker = "bunker";

        /// <summary>Reparte los temas de los cuartos del búnker para esta noche (sin repetir).</summary>
        public static void SetNight(int seed)
        {
            var rng = new System.Random(seed ^ 0x7E3A);
            foreach (var area in All)
            {
                var pool = new List<RoomStyle>(RoomStyle.BunkerThemes);
                for (int i = pool.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (pool[i], pool[j]) = (pool[j], pool[i]);
                }
                var keys = new List<char>(area.Rooms.Keys);
                keys.Sort();
                int next = 0;
                foreach (var k in keys)
                {
                    var r = area.Rooms[k];
                    r.Theme = r.Themed && pool.Count > 0 ? pool[next++ % pool.Count] : null;
                }
            }
        }

        static void Build()
        {
            _areas = new Dictionary<string, HouseArea>();
            void Add(HouseArea a) => _areas[a.Id] = a;

            // Planta baja (N arriba). Recreada de los recorridos de la casa: paredes blancas, loseta gris,
            // sala con chimenea negra al centro y tele con luces LED, cuarto gamer, entrada de piedra laja.
            // K cocina, S sala, G cuarto gamer, H pasillo, C cochera, E entrada, B baño, D comedor.
            Add(new HouseArea
            {
                Id = Ground,
                Name = "Planta baja",
                Rows = new[]
                {
                    "KKSSSGG",
                    "KKSSSGG",
                    "HHHHHHH",
                    "CCEEBDD",
                    "CCEEBDD",
                },
                HasFrontDoor = true,
                FrontDoorCell = new Vector2Int(2, 0),
                FrontDoorSide = Dir.S,
            }
                .Room('K', "Cocina", RoomType.Kitchen, RoomStyle.HouseWhite)
                .Room('S', "Sala", RoomType.Living, RoomStyle.HouseWhite.With(new[]
                    { HouseProp.Fireplace, HouseProp.Sofa, HouseProp.TvStand, HouseProp.BearFigure, HouseProp.ClownDinner }))
                .Room('G', "Cuarto gamer", RoomType.Gaming, RoomStyle.Gamer.With(new[]
                    { HouseProp.GamerDesk, HouseProp.GamerDesk, HouseProp.ClownShelf, HouseProp.PingPong, HouseProp.Plush }, 1), wakeUp: true)
                .Room('H', "Pasillo", RoomType.Hall, RoomStyle.HouseWhite)
                .Room('C', "Cochera", RoomType.Garage, RoomStyle.Garage.With(new[]
                    { HouseProp.CoveredCar, HouseProp.Workbench, HouseProp.Toolbox, HouseProp.Boxes }), wakeUp: true)
                .Room('E', "Entrada", RoomType.Entrance, RoomStyle.Entrance.With(new[] { HouseProp.Plant, HouseProp.Plant }))
                .Room('B', "Baño de visitas", RoomType.Bath, RoomStyle.Bath.With(new[] { HouseProp.Toilet, HouseProp.Vanity }), wakeUp: true)
                .Room('D', "Comedor", RoomType.Dining, RoomStyle.HouseWhite.With(new[]
                    { HouseProp.DiningTable, HouseProp.ClownDinner, HouseProp.Shelf, HouseProp.Plant }), wakeUp: true)
                .Door('H', 'K', DoorKind.Arch)
                .Door('H', 'S', DoorKind.Arch)
                .Door('H', 'G')
                .Door('H', 'C')
                .Door('H', 'E', DoorKind.Arch)
                .Door('H', 'B')
                .Door('H', 'D', DoorKind.Arch)
                .Door('K', 'S', DoorKind.Arch)
                .AddLink("escalera_baja", 6, 2, Dir.E, Upper, "escalera_alta", "Subir a la planta alta", LinkStyle.StairsUp)
                .AddLink("puerta_sotano", 0, 2, Dir.W, Basement, "escalera_sotano", "Bajar al sótano", LinkStyle.StairsDown)
                .AddLink("puerta_jardin", 0, 4, Dir.N, Yard, "puerta_casa", "Salir al jardín", LinkStyle.Door));

            // Planta alta. R recámara de Fede (piso de madera, mapa de madera), V vestidor de madera,
            // P cuarto de grabación, H pasillo, A ático, W baño de Fede, N cuarto de invitados, X clóset.
            Add(new HouseArea
            {
                Id = Upper,
                Name = "Planta alta",
                Rows = new[]
                {
                    "RRRVPPP",
                    "RRRVPPP",
                    "HHHHHHH",
                    "AWWNNNX",
                    "AWWNNNX",
                },
            }
                .Room('R', "Recámara de Fede", RoomType.Bedroom, RoomStyle.Bedroom.With(new[]
                    { HouseProp.Bed, HouseProp.Nightstand, HouseProp.WorldMap, HouseProp.TvStand, HouseProp.Plush }), wakeUp: true)
                .Room('V', "Vestidor", RoomType.Closet, RoomStyle.Closet.With(new[] { HouseProp.Shelf, HouseProp.Suitcase, HouseProp.Shelf }, 1))
                .Room('P', "Cuarto de grabación", RoomType.Studio, RoomStyle.Studio.With(new[]
                    { HouseProp.Monitors, HouseProp.StudioLight, HouseProp.StudioLight, HouseProp.Shelf, HouseProp.Plush }), wakeUp: true)
                .Room('H', "Pasillo de arriba", RoomType.Hall, RoomStyle.HouseWhite.With(new[] { HouseProp.Painting, HouseProp.Plant }))
                .Room('A', "Ático", RoomType.Attic, RoomStyle.Attic, wakeUp: true)
                .Room('W', "Baño de Fede", RoomType.Bath, RoomStyle.Bath.With(new[] { HouseProp.Vanity, HouseProp.Toilet }), wakeUp: true)
                .Room('N', "Cuarto de invitados", RoomType.Bedroom, RoomStyle.Bedroom.With(new[]
                    { HouseProp.Bed, HouseProp.Nightstand, HouseProp.Painting }), wakeUp: true)
                .Room('X', "Clóset de blancos", RoomType.Closet, RoomStyle.Closet)
                .Door('H', 'R')
                .Door('H', 'P')
                .Door('H', 'A')
                .Door('H', 'W')
                .Door('H', 'N')
                .Door('H', 'X')
                .Door('R', 'V', DoorKind.Arch)
                .AddLink("escalera_alta", 6, 2, Dir.E, Ground, "escalera_baja", "Bajar a la planta baja", LinkStyle.StairsDown));

            // Jardín. J pasto con aro de básquet, R set de grabación con sillas colgantes, T terraza de piedra,
            // O bodega de madera. Al fondo, el cubo azul de puerta amarilla: la entrada al búnker.
            Add(new HouseArea
            {
                Id = Yard,
                Name = "Jardín",
                OpenSky = true,
                ScenarioId = "tuneles",
                Rows = new[]
                {
                    "JJJJO",
                    "JJJJO",
                    "JJJJJ",
                    "RRJJJ",
                    "TTTTT",
                },
            }
                .Room('J', "Jardín", RoomType.Garden, RoomStyle.Lawn.With(new[]
                    { HouseProp.Hoop, HouseProp.Bush, HouseProp.Bush, HouseProp.Bench, HouseProp.Bush }))
                .Room('R', "Set de grabación", RoomType.Garden, RoomStyle.Lawn.With(new[]
                    { HouseProp.EggChair, HouseProp.EggChair, HouseProp.StudioLight }))
                .Room('T', "Terraza", RoomType.Garden, RoomStyle.Terrace.With(new[] { HouseProp.EggChair, HouseProp.Plant, HouseProp.Plant }))
                .Room('O', "Bodega", RoomType.Shed, RoomStyle.Shed, wakeUp: true)
                .Door('J', 'O')
                .Door('J', 'R', DoorKind.Open)
                .Door('J', 'T', DoorKind.Open)
                .Door('R', 'T', DoorKind.Open)
                .AddLink("puerta_casa", 1, 0, Dir.S, Ground, "puerta_jardin", "Entrar a la casa", LinkStyle.Door)
                .AddLink("cubo_azul", 2, 4, Dir.N, Bunker, "elevador", "Entrar al cubo azul", LinkStyle.Hatch));

            // Sótano. P pasillo al pie de la escalera, R cuarto rojo, O sótano viejo (velas y ouija),
            // U túnel de concreto roto que lleva al búnker.
            Add(new HouseArea
            {
                Id = Basement,
                Name = "Sótano",
                ScenarioId = "sotano",
                Rows = new[]
                {
                    "OORRRP",
                    "OORRRP",
                    "UUUUUP",
                },
            }
                .Room('P', "Pie de la escalera", RoomType.Hall, RoomStyle.BasementHall.With(new[] { HouseProp.Boxes }))
                .Room('R', "Cuarto rojo", RoomType.Basement, RoomStyle.RedRoom.With(new[]
                    { HouseProp.Mattress, HouseProp.Plush, HouseProp.Boxes, HouseProp.Shelf }, 1), wakeUp: true)
                .Room('O', "Sótano viejo", RoomType.Basement, RoomStyle.OldBasement.With(new[]
                    { HouseProp.Ouija, HouseProp.Plush, HouseProp.Boxes, HouseProp.Mattress }, 1), wakeUp: true)
                .Room('U', "Túnel", RoomType.Tunnel, RoomStyle.Tunnel.With(new HouseProp[0], 0))
                .Door('P', 'R')
                .Door('R', 'O')
                .Door('P', 'U', DoorKind.Arch)
                .AddLink("escalera_sotano", 5, 2, Dir.E, Ground, "puerta_sotano", "Subir a la casa", LinkStyle.StairsUp)
                .AddLink("tunel_sotano", 0, 0, Dir.W, Bunker, "tunel_bunker", "Arrastrarte por el túnel", LinkStyle.Tunnel));

            // Búnker. H pasillos de aplanado, L elevador, F cuarto de máquinas. A, B, C, D y E cambian
            // cada noche: salón de clases, pueblito, cuarto de los ojos, azulejos, hotel, backrooms amarillos...
            Add(new HouseArea
            {
                Id = Bunker,
                Name = "Búnker",
                ScenarioId = "edificio",
                Rows = new[]
                {
                    "AABBCC",
                    "AABBCC",
                    "HHHHHH",
                    "DDLEEF",
                    "DDLEEF",
                },
            }
                .Room('H', "Pasillo del búnker", RoomType.Hall, RoomStyle.BunkerHall.With(new[] { HouseProp.Boxes }))
                .Room('L', "Elevador", RoomType.Bunker, RoomStyle.Elevator)
                .Room('F', "Cuarto de máquinas", RoomType.Bunker, RoomStyle.Machines, wakeUp: true)
                .Room('A', "Cuarto del búnker", RoomType.Bunker, RoomStyle.BunkerHall, wakeUp: true, themed: true)
                .Room('B', "Cuarto del búnker", RoomType.Bunker, RoomStyle.BunkerHall, themed: true)
                .Room('C', "Cuarto del búnker", RoomType.Bunker, RoomStyle.BunkerHall, wakeUp: true, themed: true)
                .Room('D', "Cuarto del búnker", RoomType.Bunker, RoomStyle.BunkerHall, wakeUp: true, themed: true)
                .Room('E', "Cuarto del búnker", RoomType.Bunker, RoomStyle.BunkerHall, themed: true)
                .Door('H', 'A')
                .Door('H', 'B')
                .Door('H', 'C')
                .Door('H', 'D')
                .Door('H', 'E')
                .Door('H', 'F')
                .Door('H', 'L', DoorKind.Arch)
                .AddLink("elevador", 2, 0, Dir.S, Yard, "cubo_azul", "Subir al jardín", LinkStyle.Elevator)
                .AddLink("tunel_bunker", 0, 2, Dir.W, Basement, "tunel_sotano", "Volver por el túnel", LinkStyle.Tunnel));

            SetNight(0);
        }
    }
}
