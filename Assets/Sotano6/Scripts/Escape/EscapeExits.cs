using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Gameplay;
using Sotano6.Generation;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>Una salida de la casa. Cada noche solo 2 de las 4 están abiertas; las otras están tapiadas.</summary>
    public class ExitState
    {
        public string Id;
        public string Name;
        public string Area;
        public Vector2Int Cell;
        public Dir Side;
        public bool Open;
        /// <summary>La puerta principal usa sus 3 cerraduras (candado, seguro y llave) en vez de objetos.</summary>
        public bool Front;
        /// <summary>Objetos que hay que poner en la salida (ids de <see cref="ItemState"/>).</summary>
        public readonly List<string> Needs = new List<string>();
        public readonly HashSet<string> Placed = new HashSet<string>();
        public string How;
        public string EndingTitle;
        public string EndingText;

        public bool Ready => !Front && Placed.Count >= Needs.Count;
    }

    /// <summary>
    /// Las 4 salidas de la casa, cuáles se abren cada noche y qué hace falta para cada una.
    /// También guarda los récords (finales descubiertos, mejor tiempo y reto del día).
    /// </summary>
    public static class EscapeExits
    {
        public const string Front = "principal";
        static readonly string[] _allIds = { Front, "cochera", "bunker", "azotea" };
        public static string[] AllIds => _allIds;

        static ExitState Make(string id)
        {
            var e = new ExitState { Id = id };
            switch (id)
            {
                case Front:
                    e.Name = "Puerta principal";
                    e.Area = HouseArea.Ground;
                    e.Front = true;
                    e.How = "candado de 3 números + seguro + llave";
                    e.EndingTitle = "POR LA PUERTA PRINCIPAL";
                    e.EndingText = "Abriste las tres cerraduras y saliste corriendo a la calle. Detrás de ti, la puerta se cerró sola…";
                    break;
                case "cochera":
                    e.Name = "Portón de la cochera";
                    e.Area = HouseArea.Ground;
                    e.Cell = new Vector2Int(1, 0);
                    e.Side = Dir.S;
                    e.Needs.AddRange(new[] { "cochera_control", "cochera_pilas", "cochera_pinzas", "cochera_fusible" });
                    e.How = "control del portón, pilas, pinzas para la cadena y fusible del motor";
                    e.EndingTitle = "POR EL PORTÓN DE LA COCHERA";
                    e.EndingText = "El portón subió rechinando y saliste rodando por debajo. El payaso se quedó mirándote desde la oscuridad de la cochera.";
                    break;
                case "bunker":
                    e.Name = "Puerta blindada del búnker";
                    e.Area = HouseArea.Basement;
                    e.Cell = new Vector2Int(4, 0);
                    e.Side = Dir.N;
                    e.Needs.AddRange(new[] { "bunker_volante", "bunker_aceite", "bunker_tarjeta", "bunker_palanca" });
                    e.How = "volante, aceite, tarjeta de acceso y manivela";
                    e.EndingTitle = "POR EL BÚNKER";
                    e.EndingText = "Giraste el volante y la puerta blindada se abrió a un túnel que sale a la calle de atrás. Nadie sabía que existía…";
                    break;
                default:
                    e.Name = "Radio de emergencia de la azotea";
                    e.Area = HouseArea.Roof;
                    e.Cell = new Vector2Int(2, 3);
                    e.Side = Dir.N;
                    e.Needs.AddRange(new[] { "azotea_radio", "azotea_antena", "azotea_bengala", "azotea_encendedor" });
                    e.How = "radio, antena, bengala y encendedor";
                    e.EndingTitle = "DESDE LA AZOTEA";
                    e.EndingText = "Encendiste la bengala y por la radio alguien contestó: «Ya vamos por ti». Un helicóptero iluminó la azotea.";
                    break;
            }
            return e;
        }

        public static string ItemName(string id)
        {
            switch (id)
            {
                case "cochera_control": return "Control del portón";
                case "cochera_pilas": return "Pilas";
                case "cochera_pinzas": return "Pinzas";
                case "cochera_fusible": return "Fusible del motor";
                case "bunker_volante": return "Volante";
                case "bunker_aceite": return "Aceite";
                case "bunker_tarjeta": return "Tarjeta de acceso";
                case "bunker_palanca": return "Manivela";
                case "azotea_radio": return "Radio";
                case "azotea_antena": return "Antena";
                case "azotea_bengala": return "Bengala";
                case "azotea_encendedor": return "Encendedor";
                default: return id;
            }
        }

        static Color ItemColor(string exitId)
        {
            switch (exitId)
            {
                case "cochera": return new Color(0.3f, 0.85f, 1f);
                case "bunker": return new Color(0.5f, 1f, 0.4f);
                default: return new Color(1f, 0.45f, 0.9f);
            }
        }

        /// <summary>Elige las 2 salidas abiertas de la noche.</summary>
        public static void Choose(EscapeRun run, System.Random rng)
        {
            run.Exits.Clear();
            var ids = new List<string>(AllIds);
            var open = new HashSet<string>();
            while (open.Count < 2)
            {
                var id = ids[rng.Next(ids.Count)];
                open.Add(id);
                ids.Remove(id);
            }
            foreach (var id in AllIds)
            {
                var e = Make(id);
                e.Open = open.Contains(id);
                if (e.Front)
                {
                    var g = HouseArea.Get(HouseArea.Ground);
                    e.Cell = g.FrontDoorCell;
                    e.Side = g.FrontDoorSide;
                }
                run.Exits.Add(e);
            }
        }

        /// <summary>
        /// Reparte los objetos de las salidas abiertas (no la principal): 4 objetos en 4 zonas distintas,
        /// nunca en la zona de la salida y siempre uno en los backrooms o la alberca.
        /// </summary>
        public static void PlaceItems(EscapeRun run, System.Random rng, HashSet<string> usedCells)
        {
            foreach (var e in run.Exits)
            {
                if (!e.Open || e.Front) continue;
                var deep = new List<HouseArea>();
                var rest = new List<HouseArea>();
                foreach (var a in HouseArea.All)
                {
                    if (a.Id == e.Area) continue;
                    if (a.Id == HouseArea.Backrooms || a.Id == HouseArea.Pools) deep.Add(a);
                    else rest.Add(a);
                }
                var zones = new List<HouseArea>();
                if (deep.Count > 0) zones.Add(deep[rng.Next(deep.Count)]);
                foreach (var d in deep) if (!zones.Contains(d)) rest.Add(d);
                while (zones.Count < e.Needs.Count && rest.Count > 0)
                {
                    int i = rng.Next(rest.Count);
                    zones.Add(rest[i]);
                    rest.RemoveAt(i);
                }
                // Que la zona "profunda" no sea siempre el mismo objeto.
                var needs = new List<string>(e.Needs);
                for (int i = needs.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (needs[i], needs[j]) = (needs[j], needs[i]);
                }
                for (int k = 0; k < needs.Count; k++)
                {
                    var area = zones[k % zones.Count];
                    run.Items.Add(new ItemState
                    {
                        Id = needs[k],
                        Name = ItemName(needs[k]),
                        Color = ItemColor(e.Id),
                        Area = area.Id,
                        Position = EscapePuzzles.FreeSpot(rng, area, '\0', usedCells),
                    });
                }
            }
        }

        public static bool IsExitItem(string itemId) => itemId.StartsWith("cochera_") || itemId.StartsWith("bunker_") || itemId.StartsWith("azotea_");

        /// <summary>Lo que le falta a una salida de objetos, en palabras.</summary>
        public static List<string> Missing(ExitState e)
        {
            var list = new List<string>();
            foreach (var n in e.Needs) if (!e.Placed.Contains(n)) list.Add(Loc.T(ItemName(n)).ToLower());
            return list;
        }

        // ---------- Récords ----------

        const string BestKey = "sotano6_best_escape";
        const string EndingKey = "sotano6_final_";
        const string DailyPrefix = "sotano6_reto_";

        public static string TodayKey => System.DateTime.Now.ToString("yyyyMMdd");

        public static int DailySeed(string key)
        {
            unchecked
            {
                int h = 17;
                foreach (char c in "sotano6-reto-" + key) h = h * 31 + c;
                return Mathf.Abs(h) % 2000000000 + 1;
            }
        }

        static readonly Dictionary<string, string> _endingKeys = new Dictionary<string, string>();
        static string EndingPref(string id)
        {
            if (!_endingKeys.TryGetValue(id, out var k)) { k = EndingKey + id; _endingKeys[id] = k; }
            return k;
        }
        public static bool EndingFound(string id) => PlayerPrefs.GetInt(EndingPref(id), 0) == 1;

        public static int EndingsFound
        {
            get
            {
                int n = 0;
                foreach (var id in AllIds) if (EndingFound(id)) n++;
                return n;
            }
        }

        public static float BestTime => PlayerPrefs.GetFloat(BestKey, 0f);
        public static float DailyBest(string key) => PlayerPrefs.GetFloat(DailyPrefix + key, 0f);

        /// <summary>Guarda el escape. Devuelve true si fue récord (general o del reto del día).</summary>
        public static bool Record(EscapeRun run, string exitId, float seconds)
        {
            bool newEnding = !EndingFound(exitId);
            PlayerPrefs.SetInt(EndingKey + exitId, 1);
            bool record = false;
            if (BestTime <= 0f || seconds < BestTime)
            {
                PlayerPrefs.SetFloat(BestKey, seconds);
                record = true;
            }
            if (run.Daily)
            {
                float best = DailyBest(run.DailyKey);
                if (best <= 0f || seconds < best)
                {
                    PlayerPrefs.SetFloat(DailyPrefix + run.DailyKey, seconds);
                    record = true;
                }
            }
            PlayerPrefs.Save();
            run.NewEnding = newEnding;
            run.NewRecord = record;
            return record;
        }

        static int _clockSec = -1;
        static string _clockStr;
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
            if (s == _clockSec && _clockStr != null) return _clockStr;
            _clockSec = s;
            return _clockStr = $"{s / 60}:{s % 60:00}";
        }
    }

    /// <summary>Salida de objetos (cochera, búnker o azotea): se le ponen sus 4 objetos y luego se escapa.</summary>
    public class ExitDoor : Interactable
    {
        public ExitState State;
        float _cooldown;

        ItemState HeldNeeded(EscapeRun run)
        {
            foreach (var i in run.Items)
                if (i.Held && !i.Used && State.Needs.Contains(i.Id) && !State.Placed.Contains(i.Id)) return i;
            return null;
        }

        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                if (State == null || gm == null || gm.Escape == null) return "";
                if (!State.Open) return Loc.F("{0}: bloqueada esta noche", Loc.T(State.Name));
                if (State.Ready) return Loc.F("Escapar: {0}", Loc.T(State.Name).ToLower());
                var held = HeldNeeded(gm.Escape);
                if (held != null) return Loc.F("Usar {0} ({1}/{2})", Loc.T(held.Name).ToLower(), State.Placed.Count, State.Needs.Count);
                return Loc.F("{0}: falta {1}", Loc.T(State.Name), EscapePuzzles.Join(EscapeExits.Missing(State)));
            }
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (State == null || gm == null || gm.Escape == null) return;
            if (!State.Open)
            {
                if (Time.time < _cooldown) return;
                _cooldown = Time.time + 1.5f;
                HorrorAudio.PlayAt("sfx_puerta_bloqueada", transform.position, 0.9f);
                GameUI.Toast(Loc.T("Esta noche está bloqueada. Mira en tu nota cuáles salidas están abiertas"));
                return;
            }
            if (State.Ready)
            {
                gm.EscapeWin(State.Id);
                return;
            }
            var held = HeldNeeded(gm.Escape);
            if (held == null)
            {
                if (Time.time < _cooldown) return;
                _cooldown = Time.time + 1.5f;
                GameUI.Toast(Loc.F("Falta {0}", EscapePuzzles.Join(EscapeExits.Missing(State))));
                return;
            }
            held.Used = true;
            State.Placed.Add(held.Id);
            // Se ve puesto en la salida.
            ExitParts.Show(transform.parent, State.Id, held.Id);
            HorrorAudio.PlayAt("sfx_interruptor", transform.position, 0.9f);
            NoiseSystem.Emit(transform.position, 8f, this);
            if (State.Ready)
            {
                HorrorAudio.PlayAt("sfx_cerradura_abrir", transform.position, 1f, 30f);
                GameUI.Toast(Loc.F("¡Listo! Ya puedes escapar por {0}", Loc.T(State.Name).ToLower()));
            }
            else GameUI.Toast(Loc.F("Pusiste: {0} ({1}/{2})", Loc.T(held.Name), State.Placed.Count, State.Needs.Count));
        }
    }
}
