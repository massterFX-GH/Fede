using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Generation;
using Sotano6.Gameplay;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>Papel tirado en la casa: la nota de instrucciones o un número del candado.</summary>
    public class ClueState
    {
        public string Id;
        public string Area;
        public Vector3 Position;
        public bool Intro;
        /// <summary>Qué número del candado da (0, 1, 2); -1 en la nota de instrucciones.</summary>
        public int Digit = -1;
        /// <summary>Lo que está escrito (el número o una cuenta que da el número).</summary>
        public string Written;
        public bool Read;
    }

    /// <summary>Aparato donde se ponen las piezas que abren el seguro de la puerta (caja de fusibles, reloj…).</summary>
    public class StationState
    {
        public string Area;
        public Vector3 Position;
        public string Name;
        public string PartName;
        public string PartsName;
        public string DoneText;
        public string Sound;
        public Color Color;
        public int Needed = 2;
        public int Placed;
        public bool Done => Placed >= Needed;
    }

    /// <summary>
    /// Acertijos de la noche: la puerta principal tiene tres cerraduras (candado de 3 números, un seguro
    /// que se abre con 2 piezas en un aparato y la llave). Las 7 cosas que hacen falta (3 papeles con números,
    /// 2 piezas, la llave y el aparato) se reparten una por zona, así que hay que recorrer toda la casa:
    /// planta baja, alta, azotea, jardín, sótano, backrooms y alberca. Cada noche cambia qué hay en cada zona,
    /// el código, las cuentas de los papeles y qué aparato es.
    /// </summary>
    public static class EscapePuzzles
    {
        public const string PartPrefix = "pieza_";
        public const int CodeLength = 3;

        /// <summary>
        /// Reparte los acertijos de la noche: elige las 2 salidas abiertas y pone lo que pide cada una.
        /// <paramref name="introPos"/> es donde cae la nota inicial.
        /// </summary>
        public static void Setup(EscapeRun run, System.Random rng, HouseArea wakeArea, Vector3 introPos)
        {
            run.Clues.Clear();
            run.Station = null;
            run.CodeOpen = false;
            run.Code = "";
            EscapeExits.Choose(run, rng);

            var used = new HashSet<string>();
            used.Add(CellKey(wakeArea.Id, FloorBuilder.WorldToCell(introPos)));
            char wakeRoom = wakeArea.At(FloorBuilder.WorldToCell(introPos));

            if (run.FrontOpen) SetupFrontDoor(run, rng, wakeArea, wakeRoom, used);
            else run.CodeOpen = true;
            EscapeExits.PlaceItems(run, rng, used);

            // La nota de instrucciones, tirada enfrente de donde despiertas.
            run.Clues.Add(new ClueState { Id = "intro", Area = wakeArea.Id, Position = introPos, Intro = true });
        }

        /// <summary>Puerta principal: 3 papeles, 2 piezas, la llave y el aparato, uno por zona (las 7 zonas).</summary>
        static void SetupFrontDoor(EscapeRun run, System.Random rng, HouseArea wakeArea, char wakeRoom, HashSet<string> used)
        {
            // Código de 3 cifras.
            var code = new char[CodeLength];
            for (int i = 0; i < CodeLength; i++) code[i] = (char)('0' + rng.Next(10));
            run.Code = new string(code);

            // Aparato de la noche.
            var st = new StationState();
            // Cada payaso trae su aparato (19 dic: acertijos propios). El número al azar se sigue sacando para que
            // el resto de la casa (y el reto del día) salga igual que antes.
            int pick = rng.Next(3);
            switch (AI.ClownProfile.Final(run.ClownId))
            {
                case "MiniMini": pick = 0; break; // fusibles: con luz o sin luz, él te ve igual
                case "Roxy": pick = 1; break;     // su reloj-cajita de música
                case "Bufo": pick = 2; break;     // su caja sorpresa con narices rojas
            }
            switch (pick)
            {
                case 0:
                    st.Name = "Caja de fusibles"; st.PartName = "Fusible"; st.PartsName = "fusibles";
                    st.DoneText = "Volvió la corriente: el seguro eléctrico de la puerta principal se abrió";
                    st.Sound = "sfx_fusible"; st.Color = new Color(1f, 0.55f, 0.1f);
                    break;
                case 1:
                    st.Name = "Reloj de cucú"; st.PartName = "Engrane"; st.PartsName = "engranes";
                    st.DoneText = "El reloj dio las 3:33… y algo hizo clic en la puerta principal";
                    st.Sound = "sfx_caja_musical"; st.Color = new Color(0.85f, 0.65f, 0.3f);
                    break;
                default:
                    st.Name = "Caja sorpresa del payaso"; st.PartName = "Nariz roja"; st.PartsName = "narices rojas";
                    st.DoneText = "La caja sorpresa se abrió de golpe y soltó el seguro de la puerta principal";
                    st.Sound = "sfx_bocina_payaso"; st.Color = new Color(0.95f, 0.12f, 0.12f);
                    break;
            }
            run.Station = st;

            var areas = new List<HouseArea>(HouseArea.All);
            for (int i = areas.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (areas[i], areas[j]) = (areas[j], areas[i]);
            }
            var jobs = new List<string> { "papel0", "papel1", "papel2", "pieza0", "pieza1", "llave", "aparato" };
            for (int k = 0; k < jobs.Count; k++)
            {
                var area = areas[k % areas.Count];
                var pos = FreeSpot(rng, area, area == wakeArea ? wakeRoom : '\0', used);
                string job = jobs[k];
                if (job.StartsWith("papel"))
                {
                    int d = job[5] - '0';
                    run.Clues.Add(new ClueState { Id = job, Area = area.Id, Position = pos, Digit = d, Written = Riddle(run.Code[d] - '0', rng) });
                }
                else if (job.StartsWith("pieza"))
                {
                    run.Items.Add(new ItemState { Id = PartPrefix + job[5], Name = st.PartName, Color = st.Color, Area = area.Id, Position = pos });
                }
                else if (job == "llave")
                {
                    run.Items.Add(new ItemState { Id = EscapeRun.FrontKey, Name = "Llave de la puerta principal", Color = new Color(1f, 0.78f, 0.2f), Area = area.Id, Position = pos });
                }
                else
                {
                    st.Area = area.Id;
                    st.Position = FloorBuilder.CellCenter(FloorBuilder.WorldToCell(pos));
                }
            }
        }

        /// <summary>Una cuenta sencilla (para niños) que da el número; a veces el número tal cual.</summary>
        static string Riddle(int n, System.Random rng)
        {
            switch (rng.Next(4))
            {
                case 0: return n.ToString();
                case 1:
                {
                    int a = rng.Next(n + 1);
                    return $"{a} + {n - a}";
                }
                case 2:
                {
                    int b = rng.Next(1, 6);
                    return $"{n + b} - {b}";
                }
                default:
                    // Palitos: |||| = 4
                    return n == 0 ? "cero" : new string('|', n);
            }
        }

        public static string CellKey(string area, Vector2Int c) => area + ":" + c.x + "," + c.y;

        /// <summary>
        /// Un punto en un cuarto de la zona (no pasillos si se puede), en una celda donde no haya otra cosa
        /// de los acertijos (<paramref name="used"/>).
        /// </summary>
        public static Vector3 FreeSpot(System.Random rng, HouseArea area, char avoidRoom, HashSet<string> used)
        {
            var cells = new List<Vector2Int>();
            foreach (var r in area.Rooms.Values)
                if (r.Type != RoomType.Hall && r.Type != RoomType.Tunnel && r.Key != avoidRoom) cells.AddRange(area.CellsOf(r.Key));
            if (cells.Count == 0)
                foreach (var r in area.Rooms.Values) cells.AddRange(area.CellsOf(r.Key));
            var c = cells[rng.Next(cells.Count)];
            for (int tries = 0; tries < 16 && used.Contains(CellKey(area.Id, c)); tries++) c = cells[rng.Next(cells.Count)];
            used.Add(CellKey(area.Id, c));
            var offset = new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * 1.2f;
            return FloorBuilder.CellCenter(c) + offset + Vector3.up * 0.02f;
        }

        // ---------- Estado ----------

        public static bool HasPart(EscapeRun run)
        {
            foreach (var i in run.Items)
                if (i.Held && !i.Used && i.Id.StartsWith(PartPrefix)) return true;
            return false;
        }

        /// <summary>Lo que falta para abrir la puerta principal, en palabras.</summary>
        public static List<string> Missing(EscapeRun run)
        {
            var list = new List<string>();
            if (!run.CodeOpen) list.Add(Loc.T("el candado de 3 números"));
            if (run.Station != null && !run.Station.Done) list.Add(Loc.F("el seguro ({0} en la {1})", Loc.T(run.Station.PartsName), Loc.T(run.Station.Name).ToLower()));
            if (!run.Has(EscapeRun.FrontKey)) list.Add(Loc.T("la llave"));
            return list;
        }

        public static string Join(List<string> parts)
        {
            if (parts.Count == 0) return "";
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.GetRange(0, parts.Count - 1)) + (Loc.English ? " and " : " y ") + parts[parts.Count - 1];
        }

        /// <summary>Cosas por hacer que quedan en una zona (para el mapa).</summary>
        public static int PendingIn(EscapeRun run, string areaId)
        {
            int n = 0;
            foreach (var c in run.Clues) if (!c.Intro && !c.Read && c.Area == areaId) n++;
            foreach (var i in run.Items) if (!i.Held && !i.Used && i.Area == areaId) n++;
            if (run.Station != null && !run.Station.Done && run.Station.Area == areaId) n++;
            return n;
        }

        /// <summary>Cómo se ve el código con los papeles que ya leíste: "3+4  ?  7".</summary>
        public static string CodeHint(EscapeRun run)
        {
            var parts = new string[CodeLength];
            for (int i = 0; i < CodeLength; i++) parts[i] = "?";
            foreach (var c in run.Clues)
                if (c.Read && c.Digit >= 0) parts[c.Digit] = c.Written;
            return string.Join("   ·   ", parts);
        }

        /// <summary>Lo que se lee en la pantalla negra antes de despertar.</summary>
        public static string StoryText(EscapeRun run)
        {
            var clown = AI.ClownProfile.Get(run.ClownId);
            string name = clown != null ? clown.displayName : Loc.T("un payaso");
            string who = run.Character != null ? run.Character.Name : "Fede";
            return Loc.F("La grabación terminó tarde y todos se quedaron a dormir en la casa de Fede.\n\n" +
                   "{0} despierta a mitad de la noche. La casa está en silencio, las luces parpadean " +
                   "y las puertas están cerradas por dentro… pero no fue nadie del grupo.\n\n" +
                   "Alguien dejó entrar a {1}. Anda caminando por la casa, de piso en piso, buscándote.\n\n" +
                   "No hay señal. Nadie va a venir. Tienes que salir tú solo antes de que te encuentre.\n\n" +
                   "Junto a ti flota una nota. Léela.", who, name);
        }

        public static string IntroText(EscapeRun run)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(Loc.T("Si encontraste esto, ya despertaste. No hagas ruido.")).Append("\n\n");
            sb.Append(Loc.T("Esta noche hay DOS salidas abiertas (las demás están bloqueadas):")).Append("\n");
            foreach (var e in run.Exits)
            {
                if (!e.Open) continue;
                var a = HouseArea.Get(e.Area);
                if (e.Front)
                {
                    var st = run.Station;
                    var stArea = st != null ? HouseArea.Get(st.Area) : null;
                    sb.Append(Loc.F("• PUERTA PRINCIPAL (planta baja): un candado de 3 números (cada número está en un papel como este, en pisos distintos), " +
                        "un seguro que se abre al poner 2 {0} en la {1} ({2}) y la llave.", Loc.T(st?.PartsName), Loc.T(st?.Name)?.ToLower(), Loc.T(stArea?.Name))).Append("\n");
                }
                else sb.Append(Loc.F("• {0} ({1}): necesita {2}. Están repartidos por toda la casa.", Loc.T(e.Name).ToUpper(), Loc.T(a?.Name), Loc.T(e.How))).Append("\n");
            }
            sb.Append(Loc.T("• ESCALERA DE BOMBEROS (azotea → jardín): está trabada. Busca la PALANCA y ponla en el mecanismo de la azotea para bajarla.")).Append("\n");
            sb.Append("\n").Append(EscapeRun.HintFor(run.ClownId)).Append("\n\n");
            sb.Append(Loc.F("Tienes {0} noches. Si te atrapa, despiertas en la noche siguiente y el payaso se vuelve más fuerte, pero lo que ya hiciste se queda.", run.MaxLives));
            return sb.ToString();
        }

        public static string DigitText(ClueState c)
        {
            string[] ord = { "PRIMER NÚMERO DEL CANDADO", "SEGUNDO NÚMERO DEL CANDADO", "TERCER NÚMERO DEL CANDADO" };
            string which = c.Digit >= 0 && c.Digit < ord.Length ? Loc.T(ord[c.Digit]) : "";
            return $"{which}\n\n\n          {c.Written}\n\n\n" +
                   (c.Written.Contains("+") || c.Written.Contains("-") ? Loc.T("(Haz la cuenta.)") :
                    c.Written.StartsWith("|") ? Loc.T("(Cuenta las rayitas.)") : "");
        }

        // ---------- Objetos en la escena ----------

        public static void Spawn(EscapeRun run, HouseArea area, Transform root)
        {
            foreach (var c in run.Clues)
                if (c.Area == area.Id) SpawnClue(c, root);
            if (run.Station != null && run.Station.Area == area.Id) SpawnStation(run.Station, root);
        }

        /// <summary>Celdas donde no deben ir muebles grandes (papeles y aparato).</summary>
        public static void ReserveCells(EscapeRun run, HouseArea area, HashSet<Vector2Int> cells)
        {
            foreach (var c in run.Clues)
                if (c.Area == area.Id) cells.Add(FloorBuilder.WorldToCell(c.Position));
            if (run.Station != null && run.Station.Area == area.Id) cells.Add(FloorBuilder.WorldToCell(run.Station.Position));
        }

        static void SpawnClue(ClueState c, Transform root)
        {
            var go = new GameObject(c.Intro ? "Nota de instrucciones" : "Papel con número");
            go.transform.SetParent(root, false);
            go.transform.localPosition = c.Position + (c.Intro ? Vector3.up * 1.15f : Vector3.zero);
            go.transform.rotation = Quaternion.Euler(0f, (c.Id.GetHashCode() & 255) * 1.4f, 0f);
            // La nota del inicio flota de pie (como una hoja colgando en el aire), no tirada en el piso.
            var tilt = new GameObject("Hoja").transform;
            tilt.SetParent(go.transform, false);
            if (c.Intro)
            {
                tilt.localRotation = Quaternion.Euler(-75f, 0f, 0f);
                tilt.localScale = Vector3.one * 1.6f;
            }
            var paper = Placeholder.Mat(c.Intro ? "clue_intro" : "clue_paper", new Color(0.92f, 0.88f, 0.76f), new Color(0.35f, 0.32f, 0.25f), 0.1f);
            Placeholder.Box("Papel", tilt, new Vector3(0f, 0.01f, 0f), new Vector3(0.3f, 0.01f, 0.22f), paper, collider: false);
            var ink = Placeholder.Mat("clue_ink", new Color(0.5f, 0.05f, 0.05f));
            Placeholder.Box("Letras", tilt, new Vector3(0f, 0.017f, 0.02f), new Vector3(0.2f, 0.003f, 0.06f), ink, collider: false);
            if (c.Intro) Placeholder.Box("Letras", tilt, new Vector3(0f, 0.017f, -0.05f), new Vector3(0.22f, 0.003f, 0.05f), ink, collider: false);

            var l = new GameObject("Brillo").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            l.type = LightType.Point;
            l.range = c.Intro ? 2.4f : 1.4f;
            l.intensity = c.Intro ? 1.4f : 0.7f;
            l.color = new Color(1f, 0.95f, 0.8f);

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f;
            col.center = new Vector3(0f, 0.2f, 0f);
            col.isTrigger = true;
            go.AddComponent<EscapeClue>().State = c;
        }

        static void SpawnStation(StationState s, Transform root)
        {
            var go = new GameObject(s.Name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = s.Position;
            var body = Placeholder.Mat("station_body", new Color(0.22f, 0.2f, 0.18f), smoothness: 0.4f);
            var glow = Placeholder.Mat("station_" + s.PartName, s.Color, s.Color * 1.5f, 0.6f);
            Placeholder.Box("Pedestal", go.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.45f), body);
            Placeholder.Box("Frente", go.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.5f, 0.5f), glow);
            for (int i = 0; i < s.Needed; i++)
                Placeholder.Box("Hueco " + (i + 1), go.transform, new Vector3(-0.15f + i * 0.3f, 1.25f, -0.26f), new Vector3(0.14f, 0.14f, 0.03f), body, collider: false);

            var l = new GameObject("Brillo").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            l.type = LightType.Point;
            l.range = 3f;
            l.intensity = 1f;
            l.color = s.Color;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.size = new Vector3(1.1f, 1.8f, 1f);
            col.isTrigger = true;
            go.AddComponent<EscapeStation>().State = s;
        }
    }

    /// <summary>Papel en el piso: al leerlo se anota el número (o se abre la nota de instrucciones).</summary>
    public class EscapeClue : Interactable
    {
        public ClueState State;
        Vector3 _base;

        public override string Prompt => Loc.T(State != null && State.Intro ? "Leer la nota" : State != null && State.Read ? "Leer el papel otra vez" : "Leer el papel");

        void Start() => _base = transform.position;

        void Update()
        {
            if (State != null && State.Intro)
            {
                // La nota de instrucciones flota a media altura y gira despacio, brillando.
                transform.position = _base + Vector3.up * (Mathf.Sin(Time.time * 1.3f) * 0.06f);
                transform.Rotate(0f, 35f * Time.deltaTime, 0f, Space.World);
                return;
            }
            // Se mueve un poquito, como si le diera aire: así se nota que se puede tomar.
            transform.position = _base + Vector3.up * (0.01f + Mathf.Abs(Mathf.Sin(Time.time * 1.7f)) * 0.015f);
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Escape == null || State == null) return;
            bool first = !State.Read;
            State.Read = true;
            HorrorAudio.Play2D("sfx_recoger_objeto", 0.5f);
            if (State.Intro)
            {
                // La primera vez el tiempo sigue detenido mientras la lees; después ya no.
                EscapeUI.OpenIntroNote(false, first: !gm.Escape.IntroRead);
                gm.Escape.IntroRead = true;
                return;
            }
            GameUI.OpenNote(EscapePuzzles.DigitText(State));
            if (first) GameUI.Toast(Loc.T("Anotaste el número en tu nota (Tab para verla)"));
        }
    }

    /// <summary>El aparato de la noche: se le ponen las 2 piezas.</summary>
    public class EscapeStation : Interactable
    {
        public StationState State;

        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                if (State == null) return "";
                if (State.Done) return Loc.F("{0}: listo", Loc.T(State.Name));
                if (gm != null && gm.Escape != null && EscapePuzzles.HasPart(gm.Escape))
                    return Loc.F("Poner {0} ({1}/{2})", Loc.T(State.PartName).ToLower(), State.Placed, State.Needed);
                return Loc.F("{0}: faltan {1} {2}", Loc.T(State.Name), State.Needed - State.Placed, Loc.T(State.PartsName));
            }
        }

        public override void Interact(PlayerController player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Escape == null || State == null || State.Done) return;
            ItemState part = null;
            foreach (var i in gm.Escape.Items)
                if (i.Held && !i.Used && i.Id.StartsWith(EscapePuzzles.PartPrefix)) { part = i; break; }
            if (part == null)
            {
                GameUI.Toast(Loc.F("Le faltan {0} {1}. Búscalos por la casa", State.Needed - State.Placed, Loc.T(State.PartsName)));
                return;
            }
            part.Used = true;
            State.Placed++;
            HorrorAudio.PlayAt("sfx_interruptor", transform.position, 0.9f);
            if (State.Done)
            {
                HorrorAudio.PlayAt(State.Sound, transform.position, 1f, 30f);
                // Hace ruido: el payaso lo puede oír.
                NoiseSystem.Emit(transform.position, 12f, this);
                GameUI.Toast(Loc.T(State.DoneText));
            }
            else GameUI.Toast(Loc.F("Pusiste {0} ({1}/{2})", Loc.T(State.PartName).ToLower(), State.Placed, State.Needed));
        }
    }
}
