using Sotano6.Core;
using System.Collections.Generic;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>Un objeto de la noche: dónde está, si lo llevas o si ya se usó.</summary>
    public class ItemState
    {
        public string Id;
        public string Name;
        public string Area;
        public Vector3 Position;
        public bool Held;
        public bool Used;
        /// <summary>Lo soltaste tú (no es donde apareció al empezar la noche).</summary>
        public bool Dropped;
        public Color Color = new Color(1f, 0.8f, 0.2f);
    }

    /// <summary>Todo lo que se sortea y se recuerda durante una noche en la casa.</summary>
    public class EscapeRun
    {
        /// <summary>Pistas de la historia tiradas en la casa esta noche (StoryAlbum).</summary>
        public readonly List<StoryDrop> Story = new List<StoryDrop>();
        /// <summary>Noches para escapar: cada vez que te atrapa empieza la siguiente (como en los días de Granny).</summary>
        public const int StartLives = 5;
        public const string FrontKey = "llave_principal";

        public CharacterDef Character;
        public string ClownId;
        public int Seed;
        public int Night;
        public int Lives = StartLives;
        /// <summary>Noches de esta partida (según la dificultad).</summary>
        public int MaxLives = StartLives;
        public Difficulty Difficulty = Difficulty.Normal;
        /// <summary>Veces que te atrapó (para la pantalla final).</summary>
        public int Catches;
        /// <summary>La escalera de bomberos de la azotea está bajada (se baja con la palanca).</summary>
        public bool LadderDown;
        /// <summary>Al despertar hay que avisar que el payaso recogió la escalera.</summary>
        public bool LadderRetracted;
        public string Area;
        public string Room;
        public bool Finished;
        public bool Won;
        public float StartTime;
        public float EndTime;

        public readonly List<ItemState> Items = new List<ItemState>();
        public readonly HashSet<string> OpenDoors = new HashSet<string>();

        // Acertijos de la noche (ver EscapePuzzles).
        public readonly List<ClueState> Clues = new List<ClueState>();
        public StationState Station;
        public string Code = "";
        public bool CodeOpen;
        public bool IntroRead;

        // Salidas de la noche (ver EscapeExits).
        public readonly List<ExitState> Exits = new List<ExitState>();
        public string ExitUsed;
        /// <summary>Reto del día: la misma casa para todos ese día.</summary>
        public bool Daily;
        public string DailyKey;
        public bool NewRecord;
        public bool NewEnding;

        /// <summary>Noche actual (1 a 5).</summary>
        public int NightNumber => Mathf.Clamp(MaxLives - Lives + 1, 1, MaxLives);

        public ExitState Exit(string id)
        {
            foreach (var e in Exits) if (e.Id == id) return e;
            return null;
        }

        /// <summary>La puerta principal está abierta esta noche (si no hay datos de salidas, sí).</summary>
        public bool FrontOpen
        {
            get
            {
                var e = Exit(EscapeExits.Front);
                return e == null || e.Open;
            }
        }

        public int HeldCount
        {
            get
            {
                int n = 0;
                foreach (var i in Items) if (i.Held && !i.Used) n++;
                return n;
            }
        }

        public bool Has(string id)
        {
            foreach (var i in Items) if (i.Id == id && i.Held && !i.Used) return true;
            return false;
        }

        public ItemState Item(string id)
        {
            foreach (var i in Items) if (i.Id == id) return i;
            return null;
        }

        /// <summary>Payasos que pueden tocar en una noche.</summary>
        /// <remarks>Solo los payasos con modelo: los finales (Bufo, Mini Mini y Roxy) más Duffy y Beta, que aún son provisionales.</remarks>
        public static string[] ClownPool => new[] { "Bufo", "MiniMini", "Roxy", "Duffy", "Beta" };

        /// <summary>La regla del payaso de la noche: cambia cómo hay que jugar.</summary>
        public static string HintFor(string clownId) => Loc.T(HintForEs(clownId));

        static string HintForEs(string clownId)
        {
            switch (clownId)
            {
                case "Bufo": return "Bufo SE MUEVE A SACUDIDAS: de pronto se frena y de pronto se lanza. No te confíes aunque se vea lejos.";
                case "MiniMini": return "Mini Mini es GIGANTE y ATACA DE FRENTE: no se esconde a acecharte y ve en la oscuridad. A veces imita la voz de un amigo… no le hagas caso.";
                case "Roxy": return "Roxy MUEVE COSAS SIN TOCARLAS: un portazo o algo que se cae cerca de ti quiere decir que anda en tu piso.";
                case "Beta": return "Beta PONE TRAMPAS de globos por la casa: si revientas uno, te escucha. En la oscuridad le cuesta verte.";
                case "Dindon": return "Algo aparece y desaparece por los pasillos";
                case "Colorin": return "Hay globos por la casa. Si revientan, te va a oír";
                default: return "Duffy TIENE OÍDO FINO: te oye desde muy lejos. Camina despacio y agáchate. En la oscuridad le cuesta verte.";
            }
        }
    }
}
