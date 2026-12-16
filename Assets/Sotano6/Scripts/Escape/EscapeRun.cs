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
        public const int StartLives = 3;
        public const string FrontKey = "llave_principal";

        public CharacterDef Character;
        public string ClownId;
        public int Seed;
        public int Night;
        public int Lives = StartLives;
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
        /// <remarks>Para el demo solo van los 3 payasos con modelo (Duffy, Mini Mini y Beta); Dindon y Colorín vuelven después.</remarks>
        public static string[] ClownPool => new[] { "Duffy", "MiniMini", "Beta" };

        /// <summary>Pista al empezar: avisa qué payaso anda suelto sin decir su nombre.</summary>
        public static string HintFor(string clownId)
        {
            switch (clownId)
            {
                case "MiniMini": return "Alguien te llama con la voz de un amigo… no le hagas caso";
                case "Dindon": return "Algo aparece y desaparece por los pasillos";
                case "Colorin": return "Hay globos por la casa. Si revientan, te va a oír";
                case "Beta": return "Unos ojos morados te vigilan desde lo alto";
                default: return "Se oyen pasos pesados y una risa grave";
            }
        }
    }
}
