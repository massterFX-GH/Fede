using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Generation
{
    /// <summary>Forma general del laberinto de un escenario.</summary>
    public enum LayoutStyle
    {
        Standard,  // laberinto con algunos bucles y cuartos
        Tunnels,   // pasillos largos, muchos callejones, pocos bucles
        Rooms,     // muchos cuartos pequeños (hospital)
        Corridors, // pasillos rectos con cuartos a los lados (hotel)
        House,     // casa: cuartos unidos por pasillos, piso chico
        Arena      // gran sala central (show, templo)
    }

    /// <summary>Qué hay que hacer en el piso para abrir la salida.</summary>
    public enum ObjectiveType
    {
        FindExit, // la salida ya está abierta: solo hay que encontrarla
        Fuses,    // recoger fusibles
        Candles,  // encender velas
        Balls,    // meter pelotas en el agujero del escenario
        Escape    // modo escape: la casa de Fede, con sus propias salidas
    }

    /// <summary>Objetos de decoración. Cada uno tiene una figura provisional hasta que llegue el arte.</summary>
    public enum PropKind
    {
        Candle, SaltCircle, Plush, Monitors, Shelf, Boxes, Gravestone, Wardrobe,
        SleepingBag, Toolbox, Bricks, Beam,
        Gurney, Curtain, CellBars, FileCabinet, MedCart,
        Balloons, Mattress, BoardedWindow,
        ReceptionDesk, Bed, Suitcase, CleaningCart, Painting,
        Altar, HornSymbol,
        CircusBanner, Crown,
        Bleachers, Screen, LightTower, Ball
    }

    [Flags]
    public enum TrapKinds
    {
        None = 0,
        Cameras = 1,
        Balloons = 2,
        MusicBoxes = 4
    }

    /// <summary>
    /// Un escenario de Fede convertido en nivel. Hay valores por defecto en <see cref="ScenarioLibrary"/>;
    /// para cambiarlos, crea un asset (Create → Sótano 6 → Escenario) con el mismo id y ponlo en el GameManager.
    /// </summary>
    [CreateAssetMenu(menuName = "Sótano 6/Escenario", fileName = "Escenario_")]
    public class ScenarioDefinition : ScriptableObject
    {
        public string id = "sotano";
        public string displayName = "Sótano de Fede";
        [Tooltip("Piezas del escenario. Si está vacío o incompleto se usan paredes provisionales con los colores de abajo.")]
        public ModuleCatalog kit;

        [Header("Laberinto")]
        public LayoutStyle layout = LayoutStyle.Standard;
        public ObjectiveType objective = ObjectiveType.Fuses;
        public TrapKinds traps = TrapKinds.Cameras;
        [Range(0f, 1f)] public float propDensity = 0.45f;
        public bool hasClowns = true;
        [Tooltip("Nombres de perfiles de payaso (Duffy, MiniMini, Dindon, Colorin, Beta). Vacío = Duffy.")]
        public string[] clowns = { "Duffy" };

        [Header("Colores provisionales")]
        public Color wall = new Color(0.45f, 0.42f, 0.36f);
        public Color floor = new Color(0.25f, 0.22f, 0.18f);
        public Color ceiling = new Color(0.3f, 0.3f, 0.28f);
        public Color lamp = new Color(1f, 0.85f, 0.6f);
        public Color ambient = new Color(0.1f, 0.09f, 0.07f);
        public Color fog = new Color(0.03f, 0.03f, 0.025f);
        [Range(0f, 0.2f)] public float fogDensity = 0.06f;

        [Header("Ambiente")]
        public PropKind[] props = { PropKind.Candle, PropKind.Boxes };
        [Tooltip("Pintadas en las paredes.")]
        public string[] wallWords = { "ALFA" };

        public ScenarioDefinition Clone()
        {
            var c = Instantiate(this);
            c.name = name;
            return c;
        }
    }

    /// <summary>Escenarios por defecto, sacados de los videos y del show de Fede.</summary>
    [AutoStaticsCleanup]
    public static partial class ScenarioLibrary
    {
        public const int PrologueDepth = 5;

        static Dictionary<string, ScenarioDefinition> _defaults;

        static ScenarioDefinition Make(string id, string name, LayoutStyle layout, ObjectiveType obj, TrapKinds traps,
            Color wall, Color floor, Color ceil, Color lamp, Color fog, float fogDensity,
            PropKind[] props, string[] words, string[] clowns, float density = 0.45f, bool hasClowns = true)
        {
            var s = ScriptableObject.CreateInstance<ScenarioDefinition>();
            s.name = id;
            s.id = id;
            s.displayName = name;
            s.layout = layout;
            s.objective = obj;
            s.traps = traps;
            s.wall = wall;
            s.floor = floor;
            s.ceiling = ceil;
            s.lamp = lamp;
            s.ambient = Color.Lerp(fog, lamp, 0.12f);
            s.fog = fog;
            s.fogDensity = fogDensity;
            s.props = props;
            s.wallWords = words;
            s.clowns = clowns;
            s.propDensity = density;
            s.hasClowns = hasClowns;
            return s;
        }

        static void Build()
        {
            _defaults = new Dictionary<string, ScenarioDefinition>();
            void Add(ScenarioDefinition s) => _defaults[s.id] = s;

            Add(Make("casa", "Casa de Fede", LayoutStyle.House, ObjectiveType.FindExit, TrapKinds.MusicBoxes,
                new Color(0.62f, 0.58f, 0.52f), new Color(0.36f, 0.27f, 0.2f), new Color(0.7f, 0.7f, 0.68f),
                new Color(1f, 0.9f, 0.75f), new Color(0.04f, 0.04f, 0.05f), 0.04f,
                new[] { PropKind.Wardrobe, PropKind.Bed, PropKind.Painting, PropKind.Plush, PropKind.Gravestone, PropKind.Monitors },
                new[] { "LLEGARON A LA FIESTA" }, new string[0], 0.6f, hasClowns: false));

            Add(Make("sotano", "Sótano de Fede", LayoutStyle.Standard, ObjectiveType.Fuses, TrapKinds.Cameras,
                new Color(0.42f, 0.4f, 0.36f), new Color(0.22f, 0.2f, 0.18f), new Color(0.3f, 0.3f, 0.28f),
                new Color(1f, 0.78f, 0.5f), new Color(0.03f, 0.025f, 0.02f), 0.06f,
                new[] { PropKind.Candle, PropKind.SaltCircle, PropKind.Plush, PropKind.Monitors, PropKind.Shelf, PropKind.Boxes },
                new[] { "ALFA", "ALFA", "VOLVEREMOS" }, new[] { "Duffy" }));

            Add(Make("tuneles", "Túneles bajo las casas", LayoutStyle.Tunnels, ObjectiveType.Fuses, TrapKinds.Balloons,
                new Color(0.35f, 0.27f, 0.2f), new Color(0.24f, 0.18f, 0.12f), new Color(0.28f, 0.22f, 0.16f),
                new Color(1f, 0.75f, 0.4f), new Color(0.03f, 0.02f, 0.015f), 0.08f,
                new[] { PropKind.SleepingBag, PropKind.Toolbox, PropKind.Bricks, PropKind.Beam, PropKind.Plush },
                new[] { "VOLVEREMOS", "DMD", "LLEGARON A LA FIESTA" }, new[] { "Duffy", "MiniMini" }, 0.5f));

            Add(Make("hospital", "Hospital DMD · Sótano 6", LayoutStyle.Rooms, ObjectiveType.Fuses, TrapKinds.Cameras,
                new Color(0.6f, 0.66f, 0.62f), new Color(0.32f, 0.36f, 0.34f), new Color(0.55f, 0.58f, 0.56f),
                new Color(0.75f, 0.95f, 1f), new Color(0.02f, 0.035f, 0.035f), 0.06f,
                new[] { PropKind.Gurney, PropKind.Curtain, PropKind.CellBars, PropKind.FileCabinet, PropKind.MedCart },
                new[] { "PROYECTO ALFA", "GAMA", "OMEGA", "DMD" }, new[] { "Duffy", "MiniMini", "Dindon" }));

            Add(Make("edificio", "Edificio abandonado", LayoutStyle.Standard, ObjectiveType.Fuses, TrapKinds.Balloons | TrapKinds.Cameras,
                new Color(0.48f, 0.45f, 0.42f), new Color(0.26f, 0.25f, 0.24f), new Color(0.35f, 0.34f, 0.33f),
                new Color(0.95f, 0.9f, 0.8f), new Color(0.025f, 0.025f, 0.03f), 0.065f,
                new[] { PropKind.Balloons, PropKind.Mattress, PropKind.BoardedWindow, PropKind.Boxes },
                new[] { "DMD", "DMD", "VOLVEREMOS" }, new[] { "Dindon", "Duffy" }));

            Add(Make("hotel", "Hotel de los Payasos", LayoutStyle.Corridors, ObjectiveType.Fuses, TrapKinds.Balloons | TrapKinds.MusicBoxes,
                new Color(0.45f, 0.12f, 0.14f), new Color(0.3f, 0.08f, 0.1f), new Color(0.5f, 0.42f, 0.3f),
                new Color(1f, 0.7f, 0.45f), new Color(0.035f, 0.015f, 0.015f), 0.055f,
                new[] { PropKind.ReceptionDesk, PropKind.Bed, PropKind.Suitcase, PropKind.CleaningCart, PropKind.Painting, PropKind.Balloons },
                new[] { "FELIZ ÚLTIMO CUMPLEAÑOS", "HAB. 6" }, new[] { "Colorin", "Duffy" }));

            Add(Make("alfa", "Piso de Alfa", LayoutStyle.Standard, ObjectiveType.Fuses, TrapKinds.Cameras | TrapKinds.Balloons | TrapKinds.MusicBoxes,
                new Color(0.25f, 0.08f, 0.08f), new Color(0.12f, 0.05f, 0.05f), new Color(0.15f, 0.06f, 0.06f),
                new Color(1f, 0.25f, 0.15f), new Color(0.03f, 0.005f, 0.005f), 0.07f,
                new[] { PropKind.Monitors, PropKind.CellBars, PropKind.Altar, PropKind.Candle, PropKind.SaltCircle, PropKind.HornSymbol },
                new[] { "ALFA", "ALFA", "ALFA", "BETA NUNCA EXISTIÓ" }, new[] { "Duffy", "MiniMini", "Dindon", "Colorin" }));

            Add(Make("templo", "Templo de los payasos", LayoutStyle.Arena, ObjectiveType.Candles, TrapKinds.Balloons,
                new Color(0.55f, 0.1f, 0.12f), new Color(0.25f, 0.18f, 0.12f), new Color(0.6f, 0.52f, 0.3f),
                new Color(1f, 0.55f, 0.25f), new Color(0.04f, 0.015f, 0.01f), 0.05f,
                new[] { PropKind.CircusBanner, PropKind.Bleachers, PropKind.Candle, PropKind.Balloons, PropKind.Altar },
                new[] { "LLEGARON A LA FIESTA" }, new[] { "Duffy", "Dindon" }, 0.5f));

            Add(Make("show", "El mundo de Fede · después del show", LayoutStyle.Arena, ObjectiveType.Balls, TrapKinds.Cameras | TrapKinds.Balloons,
                new Color(0.12f, 0.12f, 0.18f), new Color(0.08f, 0.08f, 0.12f), new Color(0.1f, 0.1f, 0.14f),
                new Color(0.55f, 0.6f, 1f), new Color(0.01f, 0.01f, 0.025f), 0.035f,
                new[] { PropKind.Bleachers, PropKind.Screen, PropKind.LightTower, PropKind.Ball },
                new[] { "NO SOMOS LOBOS", "HERMANOS DE VERDAD" }, new[] { "Beta", "Duffy" }, 0.5f));
        }

        /// <summary>Escenario que toca a una profundidad.</summary>
        public static string IdFor(int depth)
        {
            if (depth <= PrologueDepth) return "casa";
            if (depth % 10 == 0) return "show";
            if (depth >= 15 && depth % 10 == 5) return "templo";
            if (depth < 10) return "sotano";
            if (depth < 15) return "tuneles";
            if (depth < 20) return "hospital";
            if (depth < 25) return "edificio";
            if (depth < 30) return "hotel";
            return "alfa";
        }

        /// <summary>Devuelve el escenario de la profundidad, usando el asset del GameManager si hay uno con ese id.</summary>
        public static ScenarioDefinition For(int depth, IList<ScenarioDefinition> overrides)
        {
            if (_defaults == null) Build();
            var id = IdFor(depth);
            if (overrides != null)
                foreach (var o in overrides)
                    if (o != null && o.id == id) return o;
            return _defaults[id];
        }
    }
}
