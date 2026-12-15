using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Aspecto de un cuarto de la casa: texturas de paredes, suelo y techo (por nombre, de
    /// Resources/Sotano6/Textures), color de la lámpara y muebles. Sacado de los videos de la casa de Fede
    /// y de su búnker (ver el documento de referencias).
    /// </summary>
    [AutoStaticsCleanup]
    public partial class RoomStyle
    {
        /// <summary>Nombre del cuarto cuando es un tema que cambia cada noche (búnker).</summary>
        public string Name;
        public string Wall, Floor, Ceiling;
        public Color WallColor = new Color(0.8f, 0.8f, 0.78f);
        public Color FloorColor = new Color(0.45f, 0.45f, 0.45f);
        public Color CeilingColor = new Color(0.85f, 0.85f, 0.85f);
        public float WallSmooth = 0.1f, FloorSmooth = 0.3f, Gain = 1f;
        public bool NoCeiling;
        /// <summary>Color de la lámpara del cuarto; null = el de la zona.</summary>
        public Color? Lamp;
        /// <summary>Muebles pegados a la pared; null = los de su tipo de cuarto.</summary>
        public HouseProp[] Props;
        /// <summary>Roperos para esconderse; -1 = los de su tipo de cuarto.</summary>
        public int Hides = -1;

        public RoomStyle With(HouseProp[] props = null, int hides = -1, Color? lamp = null, string name = null)
        {
            var s = (RoomStyle)MemberwiseClone();
            if (props != null) s.Props = props;
            if (hides >= 0) s.Hides = hides;
            if (lamp.HasValue) s.Lamp = lamp;
            if (name != null) s.Name = name;
            return s;
        }

        static readonly Color White = new Color(0.86f, 0.86f, 0.84f);
        static readonly Color GreyTile = new Color(0.5f, 0.5f, 0.49f);
        static readonly Color Wood = new Color(0.5f, 0.34f, 0.2f);
        static readonly Color Concrete = new Color(0.42f, 0.41f, 0.39f);
        static readonly Color Warm = new Color(1f, 0.9f, 0.76f);

        // ---------- Casa (planta baja y alta) ----------
        // Paredes blancas, loseta gris grande y techo liso blanco.

        public static readonly RoomStyle HouseWhite = new RoomStyle
        {
            Wall = "white_paint", Floor = "floor_tile_grey", Ceiling = "ceiling_white",
            WallColor = White, FloorColor = GreyTile, CeilingColor = White, FloorSmooth = 0.5f, Lamp = Warm,
        };

        /// <summary>Entrada: muro de piedra laja oscura y puerta alta de madera.</summary>
        public static readonly RoomStyle Entrance = new RoomStyle
        {
            Wall = "stone_slate", Floor = "floor_tile_grey", Ceiling = "ceiling_white",
            WallColor = new Color(0.22f, 0.22f, 0.23f), FloorColor = GreyTile, CeilingColor = White, WallSmooth = 0.25f, FloorSmooth = 0.5f, Lamp = Warm,
        };

        /// <summary>Cuarto gamer: blanco con luces LED moradas y azules.</summary>
        public static readonly RoomStyle Gamer = HouseWhite.With(lamp: new Color(0.62f, 0.45f, 1f));

        public static readonly RoomStyle Bedroom = new RoomStyle
        {
            Wall = "white_paint", Floor = "wood_warm", Ceiling = "ceiling_white",
            WallColor = White, FloorColor = Wood, CeilingColor = White, FloorSmooth = 0.35f, Lamp = Warm,
        };

        /// <summary>Vestidor de madera.</summary>
        public static readonly RoomStyle Closet = new RoomStyle
        {
            Wall = "wood_warm", Floor = "wood_warm", Ceiling = "ceiling_white",
            WallColor = Wood, FloorColor = Wood, CeilingColor = White, WallSmooth = 0.3f, FloorSmooth = 0.35f, Lamp = Warm,
        };

        /// <summary>Baño: azulejo gris tipo concreto, lavabo flotante de madera.</summary>
        public static readonly RoomStyle Bath = new RoomStyle
        {
            Wall = "bath_tile", Floor = "bath_tile", Ceiling = "ceiling_white",
            WallColor = new Color(0.55f, 0.55f, 0.53f), FloorColor = new Color(0.45f, 0.45f, 0.44f), CeilingColor = White,
            WallSmooth = 0.5f, FloorSmooth = 0.5f, Lamp = new Color(0.95f, 0.97f, 1f),
        };

        /// <summary>Cochera: concreto aparente en techo y paredes.</summary>
        public static readonly RoomStyle Garage = new RoomStyle
        {
            Wall = "concrete_wall", Floor = "concrete_floor", Ceiling = "concrete_wall",
            WallColor = Concrete, FloorColor = new Color(0.35f, 0.35f, 0.34f), CeilingColor = Concrete, Lamp = new Color(0.9f, 0.95f, 1f),
        };

        /// <summary>Cuarto de grabación con paneles acústicos.</summary>
        public static readonly RoomStyle Studio = new RoomStyle
        {
            Wall = "acoustic_panels", Floor = "wood_warm", Ceiling = "ceiling_white",
            WallColor = new Color(0.15f, 0.15f, 0.17f), FloorColor = Wood, CeilingColor = White, Gain = 1.3f, Lamp = new Color(1f, 0.55f, 0.75f),
        };

        public static readonly RoomStyle Attic = new RoomStyle
        {
            Wall = "plaster_cracked", Floor = "wood_floor", Ceiling = "wood_warm",
            WallColor = new Color(0.5f, 0.47f, 0.42f), FloorColor = Wood, CeilingColor = Wood, Lamp = new Color(1f, 0.8f, 0.55f),
        };

        // ---------- Jardín ----------

        static readonly Color GardenWall = new Color(0.82f, 0.83f, 0.8f);
        static readonly Color Moon = new Color(0.62f, 0.72f, 1f);

        /// <summary>Pasto con bardas blancas de remate verde.</summary>
        public static readonly RoomStyle Lawn = new RoomStyle
        {
            Wall = "wall_white_green", Floor = "grass", WallColor = GardenWall, FloorColor = new Color(0.2f, 0.35f, 0.14f),
            NoCeiling = true, FloorSmooth = 0.1f, Lamp = Moon,
        };

        /// <summary>Terraza de piedra laja oscura.</summary>
        public static readonly RoomStyle Terrace = new RoomStyle
        {
            Wall = "wall_white_green", Floor = "stone_slate", WallColor = GardenWall, FloorColor = new Color(0.22f, 0.22f, 0.23f),
            NoCeiling = true, FloorSmooth = 0.35f, Lamp = Warm,
        };

        /// <summary>Bodega de madera del jardín.</summary>
        public static readonly RoomStyle Shed = new RoomStyle
        {
            Wall = "wood_warm", Floor = "concrete_floor", Ceiling = "wood_warm",
            WallColor = Wood, FloorColor = Concrete, CeilingColor = Wood, WallSmooth = 0.2f, Lamp = new Color(1f, 0.8f, 0.55f),
        };

        // ---------- Sótano ----------

        /// <summary>Cuarto rojo: paredes rojas y foco rojo.</summary>
        public static readonly RoomStyle RedRoom = new RoomStyle
        {
            Wall = "red_paint", Floor = "concrete_floor", Ceiling = "red_paint",
            WallColor = new Color(0.55f, 0.06f, 0.06f), FloorColor = new Color(0.3f, 0.28f, 0.27f), CeilingColor = new Color(0.45f, 0.05f, 0.05f),
            Gain = 1.3f, Lamp = new Color(1f, 0.15f, 0.1f),
        };

        /// <summary>Sótano viejo: concreto gris, vigas bajas, velas y tabla ouija.</summary>
        public static readonly RoomStyle OldBasement = new RoomStyle
        {
            Wall = "concrete_wall", Floor = "concrete_floor", Ceiling = "concrete_wall",
            WallColor = Concrete, FloorColor = new Color(0.3f, 0.3f, 0.29f), CeilingColor = Concrete, Lamp = new Color(1f, 0.7f, 0.4f),
        };

        /// <summary>Túnel de concreto roto donde hay que ir agachado.</summary>
        public static readonly RoomStyle Tunnel = new RoomStyle
        {
            Wall = "concrete_wall", Floor = "mud_floor", Ceiling = "concrete_wall",
            WallColor = new Color(0.36f, 0.34f, 0.31f), FloorColor = new Color(0.25f, 0.19f, 0.13f), CeilingColor = Concrete,
            FloorSmooth = 0.45f, Lamp = new Color(1f, 0.75f, 0.45f),
        };

        public static readonly RoomStyle BasementHall = new RoomStyle
        {
            Wall = "concrete_wall", Floor = "concrete_floor", Ceiling = "ceiling_tiles",
            WallColor = Concrete, FloorColor = Concrete, CeilingColor = Concrete, Lamp = new Color(1f, 0.8f, 0.55f),
        };

        // ---------- Búnker ----------

        /// <summary>Pasillos del búnker: aplanado manchado y plafones.</summary>
        public static readonly RoomStyle BunkerHall = new RoomStyle
        {
            Wall = "bunker_plaster", Floor = "concrete_floor", Ceiling = "ceiling_tiles",
            WallColor = new Color(0.62f, 0.6f, 0.55f), FloorColor = Concrete, CeilingColor = new Color(0.6f, 0.6f, 0.58f), Lamp = new Color(0.92f, 0.96f, 1f),
        };

        /// <summary>Elevador del búnker: madera, puertas de acero y número rojo.</summary>
        public static readonly RoomStyle Elevator = new RoomStyle
        {
            Wall = "wood_warm", Floor = "concrete_floor", Ceiling = "metal_panels",
            WallColor = Wood, FloorColor = Concrete, CeilingColor = Concrete, WallSmooth = 0.35f, Lamp = new Color(1f, 0.85f, 0.7f),
            Props = new HouseProp[0], Hides = 0,
        };

        public static readonly RoomStyle Machines = new RoomStyle
        {
            Wall = "metal_panels", Floor = "concrete_floor", Ceiling = "metal_panels",
            WallColor = new Color(0.35f, 0.37f, 0.4f), FloorColor = Concrete, CeilingColor = Concrete, WallSmooth = 0.45f, Lamp = new Color(0.7f, 1f, 0.8f),
            Props = new[] { HouseProp.Toolbox, HouseProp.Boxes, HouseProp.Shelf }, Hides = 1,
        };

        /// <summary>Cuartos del búnker que cambian cada noche.</summary>
        public static readonly RoomStyle[] BunkerThemes =
        {
            new RoomStyle
            {
                Name = "Salón de clases", Wall = "stripes_redblue", Floor = "wood_floor", Ceiling = "ceiling_tiles",
                WallColor = new Color(0.55f, 0.1f, 0.12f), FloorColor = Wood, CeilingColor = White, Gain = 1.2f, Lamp = new Color(1f, 0.95f, 0.85f),
                Props = new[] { HouseProp.Chalkboard, HouseProp.KidsDesk, HouseProp.KidsDesk, HouseProp.KidsDesk, HouseProp.KidsDesk }, Hides = 1,
            },
            new RoomStyle
            {
                Name = "El pueblito", Wall = "sky_wall", Floor = "asphalt", Ceiling = "sky_wall",
                WallColor = new Color(0.55f, 0.75f, 0.95f), FloorColor = new Color(0.2f, 0.2f, 0.21f), CeilingColor = new Color(0.55f, 0.75f, 0.95f),
                Lamp = new Color(1f, 0.95f, 0.8f),
                Props = new[] { HouseProp.PastelHouse, HouseProp.PastelHouse, HouseProp.StreetLamp, HouseProp.Bench }, Hides = 0,
            },
            new RoomStyle
            {
                Name = "El pueblito de noche", Wall = "eyes_wall", Floor = "asphalt", Ceiling = "eyes_wall",
                WallColor = new Color(0.05f, 0.05f, 0.06f), FloorColor = new Color(0.18f, 0.18f, 0.19f), CeilingColor = new Color(0.05f, 0.05f, 0.06f),
                Gain = 1.2f, Lamp = new Color(1f, 0.8f, 0.45f),
                Props = new[] { HouseProp.StreetLamp, HouseProp.StreetLamp, HouseProp.PastelHouse }, Hides = 0,
            },
            new RoomStyle
            {
                Name = "Cuarto de azulejos", Wall = "tile_white_black", Floor = "tile_white_black", Ceiling = "tile_white_black",
                WallColor = White, FloorColor = White, CeilingColor = White, WallSmooth = 0.6f, FloorSmooth = 0.6f, Lamp = new Color(0.95f, 1f, 1f),
                Props = new HouseProp[0], Hides = 1,
            },
            new RoomStyle
            {
                Name = "Cuarto de los ojos", Wall = "eyes_wall", Floor = "wood_floor", Ceiling = "ceiling_white",
                WallColor = new Color(0.05f, 0.05f, 0.06f), FloorColor = Wood, CeilingColor = new Color(0.3f, 0.3f, 0.3f),
                Gain = 1.2f, Lamp = new Color(1f, 0.78f, 0.4f),
                Props = new[] { HouseProp.Chandelier, HouseProp.Plush }, Hides = 1,
            },
            new RoomStyle
            {
                Name = "Pasillo del hotel", Wall = "hotel_pale", Floor = "red_carpet", Ceiling = "plaster_ceiling",
                WallColor = new Color(0.8f, 0.74f, 0.55f), FloorColor = new Color(0.45f, 0.06f, 0.07f), CeilingColor = White,
                FloorSmooth = 0.05f, Lamp = new Color(1f, 0.82f, 0.6f),
                Props = new[] { HouseProp.HotelDoor, HouseProp.HotelDoor, HouseProp.HotelDoor, HouseProp.Painting }, Hides = 1,
            },
            new RoomStyle
            {
                Name = "Backrooms amarillos", Wall = "yellow_chevron", Floor = "yellow_carpet", Ceiling = "ceiling_tiles",
                WallColor = new Color(0.78f, 0.7f, 0.35f), FloorColor = new Color(0.6f, 0.52f, 0.28f), CeilingColor = new Color(0.75f, 0.72f, 0.6f),
                FloorSmooth = 0.05f, Lamp = new Color(1f, 0.96f, 0.75f),
                Props = new[] { HouseProp.PlushPile, HouseProp.Boxes }, Hides = 1,
            },
        };
    }
}
