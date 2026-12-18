using System.Collections.Generic;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    public enum RoomType
    {
        Hall, Entrance, Living, Kitchen, Dining, Bath, Bedroom, Studio, Garage, Laundry, Closet, Attic, Garden, Shed,
        // Casa real de Fede y lo que hay debajo:
        Stairwell, Terrace, Roof, WaterTanks, Basement, Storage, BrokenRoom, Tunnel, Bunker, GameRoom, PaintRoom,
        SecretRoom, WalkIn, Backrooms, BackroomsOffice, Slides, Pool
    }

    public enum DoorKind
    {
        Arch, Door,
        /// <summary>Sin muro entre los dos cuartos (sala-comedor abiertos, terraza y jardín).</summary>
        Open,
    }

    public enum LinkStyle
    {
        StairsUp, StairsDown, Door,
        /// <summary>Escalera flotante de nogal de la sala (sube).</summary>
        FloatingStairs,
        /// <summary>Escotilla en el suelo (baja).</summary>
        HatchDown,
        /// <summary>Escalera marina hacia una escotilla del techo (sube).</summary>
        HatchUp,
        /// <summary>Cancel corredizo de vidrio a la terraza.</summary>
        GlassDoor,
        /// <summary>Puerta amarilla de la caseta azul del jardín.</summary>
        ShedDoor,
        /// <summary>Elevador de puertas de acero (al Sótano 6 / backrooms).</summary>
        Elevator,
        /// <summary>Tobogán de los backrooms.</summary>
        Slide,
        /// <summary>Puerta de emergencia con letrero EXIT.</summary>
        ExitDoor,
        /// <summary>Puerta pintada con gis en una pared: el portal a los backrooms (y de regreso a la casa).</summary>
        ChalkDoor,
    }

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
        /// <summary>Id del juego de texturas (SurfaceMaterials) de esta zona.</summary>
        public string ScenarioId = "fede_baja";
        public Color Lamp = new Color(1f, 0.95f, 0.86f);
        public Color Ambient = new Color(0.06f, 0.06f, 0.07f);
        public Color Fog = new Color(0.02f, 0.02f, 0.025f);
        public float FogDensity = 0.045f;
        /// <summary>Lámparas de techo empotradas (casa moderna) en vez de lámparas colgantes con cono de luz.</summary>
        public bool Recessed = true;
        /// <summary>Probabilidad de que un cuarto tenga la luz prendida esta noche.</summary>
        public float LitChance = 0.65f;
        /// <summary>Aquí no se esconde la llave (zonas muy lejos de la salida).</summary>
        public bool NoItems;
        /// <summary>Altura de los muros si es menor que la normal (pretil de la azotea).</summary>
        public float LowWalls;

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
            foreach (var (a, b, kind) in Doors)
            {
                if (kind != DoorKind.Open) continue;
                foreach (var c in CellsOf(a))
                    foreach (var d in DirUtil.Cardinals)
                    {
                        var n = c + DirUtil.Offset(d);
                        if (n.x < 0 || n.y < 0 || n.x >= Width || n.y >= Height) continue;
                        if (At(n) == b) l.Connect(c, d);
                    }
            }

            foreach (var room in Rooms.Values)
            {
                var cells = CellsOf(room.Key);
                if (cells.Count > 1) foreach (var c in cells) l.Room[c.x, c.y] = true;

                // Una lámpara por cuarto, en la celda más centrada; algunas noches hay cuartos a oscuras.
                if (cells.Count == 0) continue;
                if (room.Type == RoomType.Tunnel) continue;
                bool lit = room.Type == RoomType.Hall || room.Type == RoomType.Garden || room.Type == RoomType.Backrooms || room.Type == RoomType.Roof
                    || rng.NextDouble() < LitChance;
                if (!lit) continue;
                var mid = Vector2.zero;
                foreach (var c in cells) mid += (Vector2)c;
                mid /= cells.Count;
                var best = cells[0];
                foreach (var c in cells) if ((c - mid).sqrMagnitude < (best - mid).sqrMagnitude) best = c;
                l.Lights.Add(best);
                // Los cuartos grandes (jardín, backrooms, alberca, cochera) llevan más lámparas.
                if (cells.Count >= 6)
                    foreach (var c in cells)
                        if (c != best && (c.x + 2 * c.y) % 4 == 0) l.Lights.Add(c);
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
        public const string Roof = "azotea";
        public const string Yard = "patio";
        public const string Basement = "sotano";
        public const string Backrooms = "backrooms";
        public const string Pools = "piscinas";

        /// <summary>
        /// La casa de Fede en la CDMX, armada con lo que se ve en sus videos (house tour 2023, la saga de los
        /// payasos, el túnel, el sótano, los backrooms). Las medidas son aproximadas; cada letra es un cuarto.
        /// Notas y cuadros de referencia: Sotano6_art/Referencias/notas_*.md
        /// </summary>
        static void Build()
        {
            _areas = new Dictionary<string, HouseArea>();

            // Planta baja: porcelanato gris, muros blancos, puertas de nogal. N arriba (hacia el jardín).
            // K cocina blanca con isla, D comedor oscuro, S sala de doble altura con la chimenea y la escalera flotante,
            // L lavado, B baño de visitas, H vestíbulo, G cochera, E entrada de piedra, V escalera de servicio.
            var baja = new HouseArea
            {
                Id = Ground,
                Name = "Planta baja",
                ScenarioId = "fede_baja",
                Rows = new[]
                {
                    "KKKDDSS",
                    "KKKDDSS",
                    "LBHHHSS",
                    "GGGEEVV",
                    "GGGEEVV",
                },
                HasFrontDoor = true,
                FrontDoorCell = new Vector2Int(3, 0),
                FrontDoorSide = Dir.S,
            }
                .Room('K', "Cocina", RoomType.Kitchen)
                .Room('D', "Comedor", RoomType.Dining)
                .Room('S', "Sala", RoomType.Living)
                .Room('L', "Cuarto de lavado", RoomType.Laundry, wakeUp: true)
                .Room('B', "Baño de visitas", RoomType.Bath, wakeUp: true)
                .Room('H', "Vestíbulo", RoomType.Hall)
                .Room('G', "Cochera", RoomType.Garage, wakeUp: true)
                .Room('E', "Entrada", RoomType.Entrance)
                .Room('V', "Escalera de servicio", RoomType.Stairwell, wakeUp: true)
                .Door('H', 'K', DoorKind.Arch)
                .Door('H', 'D', DoorKind.Arch)
                .Door('H', 'S', DoorKind.Arch)
                .Door('H', 'B')
                .Door('H', 'E', DoorKind.Arch)
                .Door('H', 'G')
                .Door('E', 'V')
                .Door('K', 'L')
                .Door('K', 'D', DoorKind.Arch)
                .Door('D', 'S', DoorKind.Open)
                .AddLink("escalera_sala", 6, 4, Dir.E, Upper, "escalera_alta", "Subir por la escalera flotante", LinkStyle.FloatingStairs)
                .AddLink("cancel_terraza", 6, 4, Dir.N, Yard, "cancel_jardin", "Salir a la terraza", LinkStyle.GlassDoor)
                .AddLink("escotilla_servicio", 6, 0, Dir.E, Basement, "escotilla_cimientos", "Bajar por la escotilla", LinkStyle.HatchDown);
            _areas[baja.Id] = baja;

            // Planta alta: duela de encino. R recámara de Fede, W vestidor, Z cuarto secreto (detrás del vestidor),
            // P estudio de grabación, H pasillo, A cuarto de las pintas (la "A" de Alfa), J cuarto de juegos, N baño.
            var alta = new HouseArea
            {
                Id = Upper,
                Name = "Planta alta",
                ScenarioId = "fede_alta",
                Rows = new[]
                {
                    "RRRWZPP",
                    "RRRWZPP",
                    "HHHHHHH",
                    "AAAJJNN",
                    "AAAJJNN",
                },
            }
                .Room('R', "Recámara de Fede", RoomType.Bedroom, wakeUp: true)
                .Room('W', "Vestidor", RoomType.WalkIn, wakeUp: true)
                .Room('Z', "Cuarto secreto", RoomType.SecretRoom)
                .Room('P', "Estudio de grabación", RoomType.Studio, wakeUp: true)
                .Room('H', "Pasillo de arriba", RoomType.Hall)
                .Room('A', "Cuarto de las pintas", RoomType.PaintRoom, wakeUp: true)
                .Room('J', "Cuarto de juegos", RoomType.GameRoom, wakeUp: true)
                .Room('N', "Baño de arriba", RoomType.Bath, wakeUp: true)
                .Door('H', 'R')
                .Door('R', 'W')
                .Door('W', 'Z')
                .Door('H', 'P')
                .Door('H', 'A')
                .Door('H', 'J')
                .Door('H', 'N')
                .AddLink("escalera_alta", 6, 2, Dir.E, Ground, "escalera_sala", "Bajar a la sala", LinkStyle.StairsDown)
                .AddLink("escotilla_techo", 0, 1, Dir.W, Roof, "escotilla_azotea", "Subir a la azotea por la escotilla", LinkStyle.HatchUp);
            _areas[alta.Id] = alta;

            // Azotea: impermeabilizante rojo, pretil blanco, celosía, tinacos, casas de campaña.
            var azotea = new HouseArea
            {
                Id = Roof,
                Name = "Azotea",
                ScenarioId = "fede_azotea",
                OpenSky = true,
                LowWalls = 1.1f,
                Lamp = new Color(1f, 0.78f, 0.5f),
                Fog = new Color(0.03f, 0.035f, 0.06f),
                FogDensity = 0.035f,
                Recessed = false,
                Rows = new[]
                {
                    "TTTTT",
                    "TTTTT",
                    "TTTCC",
                    "TTTCC",
                },
            }
                .Room('T', "Azotea", RoomType.Roof, wakeUp: true)
                .Room('C', "Zona de tinacos", RoomType.WaterTanks)
                .Door('T', 'C', DoorKind.Open)
                .AddLink("escotilla_azotea", 0, 0, Dir.W, Upper, "escotilla_techo", "Bajar por la escotilla", LinkStyle.HatchDown);
            _areas[azotea.Id] = azotea;

            // Jardín: pasto, rocas volcánicas negras, muros de ladrillo de los vecinos, terraza de piedra
            // con pérgola y barandal de vidrio, y la caseta azul de puerta amarilla (la entrada al búnker).
            var patio = new HouseArea
            {
                Id = Yard,
                Name = "Jardín",
                ScenarioId = "fede_patio",
                OpenSky = true,
                Lamp = new Color(0.65f, 0.75f, 1f),
                Fog = new Color(0.02f, 0.025f, 0.045f),
                FogDensity = 0.04f,
                Recessed = false,
                Rows = new[]
                {
                    "JJJJJJ",
                    "JJJJJJ",
                    "JJJJJJ",
                    "TTTTTT",
                },
            }
                .Room('J', "Jardín", RoomType.Garden)
                .Room('T', "Terraza", RoomType.Terrace, wakeUp: true)
                .Door('T', 'J', DoorKind.Open)
                .AddLink("cancel_jardin", 1, 0, Dir.S, Ground, "cancel_terraza", "Entrar a la sala", LinkStyle.GlassDoor)
                .AddLink("caseta", 5, 0, Dir.S, Basement, "bunker_escalera", "Entrar a la caseta azul", LinkStyle.ShedDoor);
            _areas[patio.Id] = patio;

            // Debajo de la casa: C cámara entre los cimientos (velas, ouija), W cuarto de "VOLVEREMOS" con el muro
            // de ladrillo roto, Q bodega, T el túnel y U el búnker blanco bajo la caseta del jardín.
            var sotano = new HouseArea
            {
                Id = Basement,
                Name = "Sótano",
                ScenarioId = "fede_sotano",
                Lamp = new Color(1f, 0.7f, 0.4f),
                Fog = new Color(0.015f, 0.012f, 0.01f),
                FogDensity = 0.06f,
                Recessed = false,
                LitChance = 0.75f,
                Rows = new[]
                {
                    "CCWWQ",
                    "CCWWQ",
                    "TTTTU",
                },
            }
                .Room('C', "Cimientos", RoomType.Basement, wakeUp: true)
                .Room('W', "Cuarto del muro roto", RoomType.BrokenRoom)
                .Room('Q', "Bodega", RoomType.Storage, wakeUp: true)
                .Room('T', "Túnel", RoomType.Tunnel)
                .Room('U', "Búnker", RoomType.Bunker)
                .Door('C', 'W')
                .Door('W', 'Q')
                .Door('W', 'T', DoorKind.Arch)
                .Door('T', 'U')
                .AddLink("escotilla_cimientos", 4, 1, Dir.E, Ground, "escotilla_servicio", "Subir por la escotilla", LinkStyle.HatchUp)
                .AddLink("bunker_escalera", 4, 0, Dir.S, Yard, "caseta", "Subir a la caseta del jardín", LinkStyle.HatchUp);
            // La entrada a los backrooms ya no es el elevador: es una puerta de gis que cambia de lugar cada noche (HouseMap.Run.cs).
            _areas[sotano.Id] = sotano;

            // Backrooms: papel tapiz mostaza en chevrón, alfombra húmeda, paneles fluorescentes.
            var back = new HouseArea
            {
                Id = Backrooms,
                Name = "Backrooms",
                ScenarioId = "backrooms",
                Lamp = new Color(1f, 0.95f, 0.7f),
                Ambient = new Color(0.09f, 0.08f, 0.04f),
                Recessed = false,
                Fog = new Color(0.05f, 0.045f, 0.02f),
                FogDensity = 0.05f,
                NoItems = true,
                LitChance = 0.85f,
                Rows = new[]
                {
                    "YYYAAA",
                    "YYYAAA",
                    "OOYYCC",
                    "OOYYCC",
                    "SSSSCC",
                },
            }
                .Room('Y', "Nivel 0", RoomType.Backrooms)
                .Room('A', "Cuarto amarillo", RoomType.Backrooms)
                .Room('O', "Oficina", RoomType.BackroomsOffice)
                .Room('C', "Pasillo infinito", RoomType.Backrooms)
                .Room('S', "Cuarto de toboganes", RoomType.Slides)
                .Door('Y', 'A', DoorKind.Open)
                .Door('Y', 'O', DoorKind.Arch)
                .Door('Y', 'C', DoorKind.Arch)
                .Door('A', 'C', DoorKind.Arch)
                .Door('O', 'S', DoorKind.Arch)
                .Door('C', 'S', DoorKind.Arch)
                .AddLink("tobogan_azul", 2, 0, Dir.S, Pools, "salida_piscinas", "Tirarse por el tobogán azul", LinkStyle.Slide);
            // Este plano es solo el de respaldo: cada noche los backrooms se generan al azar (HouseMap.Run.cs).
            _areas[back.Id] = back;

            // Cuartos de alberca estilo "Poolrooms": azulejo blanco por todos lados, arcos, columnas, pisos
            // encharcados y albercas hundidas de agua verdosa. Muy iluminado (HouseBuilder.Pools.cs).
            var pools = new HouseArea
            {
                Id = Pools,
                Name = "Cuartos de alberca",
                ScenarioId = "piscinas",
                Lamp = new Color(0.92f, 1f, 0.98f),
                Ambient = new Color(0.42f, 0.48f, 0.47f),
                Fog = new Color(0.6f, 0.68f, 0.66f),
                FogDensity = 0.018f,
                NoItems = true,
                LitChance = 1f,
                Rows = new[]
                {
                    "TTTSSWW",
                    "TTTSSWW",
                    "CCAAAWW",
                    "CCAAAPP",
                    "CCAAAPP",
                },
            }
                .Room('A', "Alberca grande", RoomType.Pool)
                .Room('C', "Pasillo encharcado", RoomType.Pool)
                .Room('T', "Sala de columnas", RoomType.Pool)
                .Room('S', "Cuarto del tragaluz", RoomType.Pool)
                .Room('W', "Pasillo de azulejo", RoomType.Pool)
                .Room('P', "Alberca de escalones", RoomType.Pool)
                .Door('A', 'C', DoorKind.Arch)
                .Door('A', 'T', DoorKind.Arch)
                .Door('A', 'S', DoorKind.Arch)
                .Door('A', 'W', DoorKind.Arch)
                .Door('A', 'P', DoorKind.Arch)
                .Door('C', 'T', DoorKind.Arch)
                .Door('T', 'S', DoorKind.Arch)
                .Door('S', 'W', DoorKind.Arch)
                .Door('W', 'P', DoorKind.Arch)
                .AddLink("salida_piscinas", 2, 0, Dir.S, Backrooms, "tobogan_azul", "Salir por la puerta EXIT", LinkStyle.ExitDoor);
            _areas[pools.Id] = pools;
        }
    }
}
