using System;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Generation;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Pantallas de los acertijos: la nota de instrucciones (se voltea para ver el mapa), el candado de la
    /// puerta principal y la lista de cerraduras en pantalla.
    /// </summary>
    public partial class EscapeUI
    {
        enum Overlay { None, Note, Padlock, Story, Cameras }

        Overlay _overlay;
        bool _mapSide;
        float _overlayOpened;
        string _padEntry = "";
        Action<string> _padCallback;
        GUIStyle _paper, _paperHead, _mapLabel, _mapTiny, _hudBox;

        /// <summary>Hay una pantalla de acertijos abierta: el jugador no se mueve.</summary>
        public static bool Blocking => _instance != null && (_instance._overlay != Overlay.None || Time.frameCount - _instance._blockFrame <= 1);

        // Cuadro en que se vio abierta una nota o pantalla. Al cerrar con E, la tecla llega a la interfaz
        // antes que al jugador: sin esto, la misma E volvía a abrir la nota que estabas mirando.
        int _blockFrame = -10;

        /// <summary>La primera lectura de la nota de instrucciones: mientras está abierta el tiempo sigue detenido.</summary>
        public static bool FirstNoteOpen => _instance != null && _instance._firstNote && _instance._overlay == Overlay.Note;

        bool _firstNote;
        Action _afterStory;

        /// <summary>Pantalla negra del inicio que cuenta qué está pasando. Al cerrarla corre <paramref name="after"/>.</summary>
        public static void OpenStory(Action after)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var ui = Ensure(gm);
            ui._overlay = Overlay.Story;
            ui._afterStory = after;
            ui._overlayOpened = Time.unscaledTime;
            gm.SetCursorLocked(false);
        }

        /// <summary>Abre las cámaras de seguridad (al usar una pantalla de la casa). El tiempo NO se detiene.</summary>
        public static void OpenCameras()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.EscapeCams == null) return;
            var ui = Ensure(gm);
            ui._overlay = Overlay.Cameras;
            ui._overlayOpened = Time.unscaledTime;
            gm.EscapeCams.Viewing = true;
            gm.SetCursorLocked(false);
        }

        /// <summary>Abre la nota de instrucciones (de frente o ya volteada en el mapa).</summary>
        public static void OpenIntroNote(bool map) => OpenIntroNote(map, false);

        /// <param name="first">Primera vez que la lees: el tiempo sigue detenido hasta que la cierres.</param>
        public static void OpenIntroNote(bool map, bool first)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var ui = Ensure(gm);
            ui._firstNote = first;
            ui._overlay = Overlay.Note;
            ui._mapSide = map;
            ui._overlayOpened = Time.unscaledTime;
            gm.SetCursorLocked(false);
        }

        /// <summary>Abre el candado de 3 números de la puerta principal.</summary>
        public static void OpenPadlock(Action<string> onSubmit)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var ui = Ensure(gm);
            ui._overlay = Overlay.Padlock;
            ui._padEntry = "";
            ui._padCallback = onSubmit;
            ui._overlayOpened = Time.unscaledTime;
            gm.SetCursorLocked(false);
        }

        void CloseOverlay()
        {
            _blockFrame = Time.frameCount;
            var wasStory = _overlay == Overlay.Story;
            var gmc = GameManager.Instance;
            if (_overlay == Overlay.Cameras && gmc != null && gmc.EscapeCams != null) gmc.EscapeCams.Viewing = false;
            _overlay = Overlay.None;
            _padCallback = null;
            _firstNote = false;
            if (wasStory)
            {
                var after = _afterStory;
                _afterStory = null;
                after?.Invoke();
            }
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameManager.GameState.Playing) gm.SetCursorLocked(true);
        }

        void BuildPuzzleStyles()
        {
            _paper = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft };
            _paper.normal.textColor = new Color(0.14f, 0.1f, 0.08f);
            _paperHead = new GUIStyle(_paper) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
            _paperHead.normal.textColor = new Color(0.5f, 0.06f, 0.05f);
            _mapLabel = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _mapLabel.normal.textColor = new Color(0.15f, 0.1f, 0.08f);
            _mapTiny = new GUIStyle(_mapLabel) { fontSize = 11 };
            _hudBox = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft, wordWrap = true };
            _hudBox.normal.textColor = new Color(1f, 1f, 1f, 0.92f);
            // Con el ratón encima, la etiqueta usa el color "hover" del skin (casi blanco) y no se leía.
            foreach (var s in new[] { _paper, _paperHead, _mapLabel, _mapTiny, _hudBox })
                s.hover.textColor = s.active.textColor = s.focused.textColor = s.normal.textColor;
        }

        /// <summary>Se llama desde OnGUI mientras se juega una noche. Devuelve true si tapa la pantalla.</summary>
        bool DrawPuzzles(GameManager gm, EscapeRun run, float w, float h)
        {
            if (_paper == null) BuildPuzzleStyles();
            var e = Event.current;
            if (_overlay != Overlay.None || Sotano6.UI.GameUI.NoteOpen) _blockFrame = Time.frameCount;

            if (_overlay == Overlay.None)
            {
                DrawLocksHud(gm, run, w, h);
                // Tab (o M) abre la nota con las instrucciones y el mapa.
                if (run.IntroRead && e.type == EventType.KeyDown && (e.keyCode == KeyCode.Tab || e.keyCode == KeyCode.M))
                {
                    e.Use();
                    OpenIntroNote(e.keyCode == KeyCode.M);
                }
                return false;
            }

            if (gm.State != GameManager.GameState.Playing)
            {
                CloseOverlay();
                return false;
            }
            if (_overlay == Overlay.Note) DrawIntroNote(gm, run, w, h);
            else if (_overlay == Overlay.Story) DrawStory(gm, run, w, h);
            else if (_overlay == Overlay.Cameras) DrawCameras(gm, w, h);
            else DrawPadlock(run, w, h);
            return true;
        }

        // ---------- Cámaras de seguridad ----------

        void DrawCameras(GameManager gm, float w, float h)
        {
            var cams = gm.EscapeCams;
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.92f));
            if (cams == null || cams.Feeds.Count == 0) { CloseOverlay(); return; }
            var head = Sotano6.UI.StyleCache.Get(_paperHead, size: 24, color: new Color(0.7f, 0.95f, 0.75f));
            GUI.Label(new Rect(0, 14, w, 34), Loc.T("CÁMARAS DE SEGURIDAD"), head);

            float pad = 14f, top = 60f, bottom = 50f;
            float cw = (w - pad * 3f) / 2f, ch = (h - top - bottom - pad) / 2f;
            // Que cada cuadro quede 16:9.
            if (cw / ch > 16f / 9f) cw = ch * 16f / 9f; else ch = cw * 9f / 16f;
            float x0 = (w - (cw * 2f + pad)) / 2f;
            var label = Sotano6.UI.StyleCache.Get(_hudBox, size: 14, font: FontStyle.Bold);
            var alert = Sotano6.UI.StyleCache.Get(label, size: 20, align: TextAnchor.UpperRight, color: new Color(1f, 0.2f, 0.15f));
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
            for (int i = 0; i < cams.Feeds.Count && i < 4; i++)
            {
                var f = cams.Feeds[i];
                var r = new Rect(x0 + (i % 2) * (cw + pad), top + (i / 2) * (ch + pad), cw, ch);
                Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), f.Motion ? new Color(0.8f, 0.1f, 0.08f) : new Color(0.25f, 0.3f, 0.26f));
                if (f.Texture != null) GUI.DrawTexture(r, f.Texture, ScaleMode.StretchToFill, false);
                // Líneas de la imagen, para que se sienta cámara vieja.
                for (float y = r.y; y < r.yMax; y += 4f) Fill(new Rect(r.x, y, r.width, 1f), new Color(0f, 0f, 0f, 0.18f));
                GUI.Label(new Rect(r.x + 8, r.y + 6, r.width - 16, 22), f.Label, label);
                if (blink) GUI.Label(new Rect(r.x + 8, r.yMax - 26, 80, 22), "● REC", Sotano6.UI.StyleCache.Get(label, color: new Color(1f, 0.25f, 0.2f)));
                if (f.Motion && blink) GUI.Label(new Rect(r.x, r.y + 30, r.width - 10, 30), Loc.T("¡MOVIMIENTO!"), alert);
            }

            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            var hint = Sotano6.UI.StyleCache.Get(_hudBox, align: TextAnchor.MiddleCenter, size: 15);
            GUI.Label(new Rect(0, h - 40, w, 30), Loc.T(touch ? "Toca para salir · el payaso sigue moviéndose" : "E, Esc o clic para salir · el payaso sigue moviéndose"), hint);
            var e = Event.current;
            if (Time.unscaledTime - _overlayOpened > 0.25f &&
                (e.type == EventType.MouseDown || (e.type == EventType.KeyDown && (e.keyCode == KeyCode.E || e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Tab))))
            {
                e.Use();
                CloseOverlay();
            }
        }

        // ---------- Pantalla negra del inicio ----------

        void DrawStory(GameManager gm, EscapeRun run, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), Color.black);
            float t = Time.unscaledTime - _overlayOpened;
            float a = Mathf.Clamp01(t / 1.2f);
            // Pantalla de carga: foto de la casa muy oscura detrás del texto y una pintada abajo.
            MenuBackdrop.DrawPhoto(new Rect(0, 0, w, h), 1f - 0.22f * a);
            MenuBackdrop.DrawPhrase(new Rect(w * 0.62f, h - 215, w * 0.34f, 70), a * 0.9f, 30);
            // La transparencia va en GUI.color (multiplica el color del texto): así los estilos se reusan.
            var head = Sotano6.UI.StyleCache.Get(_paperHead, size: 34, color: new Color(0.75f, 0.08f, 0.06f));
            var body = Sotano6.UI.StyleCache.Get(_paper, size: 22, align: TextAnchor.UpperCenter, color: new Color(0.88f, 0.86f, 0.82f));
            float pw = Mathf.Min(900, w - 80);
            var oc = GUI.color;
            GUI.color = new Color(oc.r, oc.g, oc.b, oc.a * a);
            GUI.Label(new Rect(w / 2 - pw / 2, h * 0.16f, pw, 50), run.Daily ? Loc.T("RETO DEL DÍA") : Loc.F("NOCHE {0} DE {1}", run.NightNumber, run.MaxLives), head);
            GUI.Label(new Rect(w / 2 - pw / 2, h * 0.16f + 70, pw, h * 0.55f), EscapePuzzles.StoryText(run), body);
            GUI.color = oc;

            if (t < 1.5f) return;
            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            var hint = Sotano6.UI.StyleCache.Get(_paper, size: 18, align: TextAnchor.UpperCenter, color: Color.white);
            GUI.color = new Color(oc.r, oc.g, oc.b, oc.a * (0.45f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f))));
            GUI.Label(new Rect(0, h - 90, w, 30), Loc.T(touch ? "Toca para empezar" : "Presiona E, Enter o haz clic para empezar"), hint);
            GUI.color = oc;
            var e = Event.current;
            bool go = e.type == EventType.MouseDown ||
                      (e.type == EventType.KeyDown && (e.keyCode == KeyCode.E || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.KeypadEnter));
            if (go)
            {
                e.Use();
                CloseOverlay();
            }
        }

        // ---------- Lista de cerraduras ----------

        void DrawLocksHud(GameManager gm, EscapeRun run, float w, float h)
        {
            float bw = Mathf.Min(330f, w * 0.3f), x = w - bw - 18, y = 104;
            if (!run.IntroRead)
            {
                Fill(new Rect(x, y, bw, 36), new Color(0f, 0f, 0f, 0.45f));
                GUI.Label(new Rect(x + 10, y + 7, bw - 20, 26), Loc.T("Lee la nota que flota enfrente de ti"), _hudBox);
                return;
            }

            var sb = new System.Text.StringBuilder("<b>" + Loc.T("SALIDAS ABIERTAS") + "</b>");
            foreach (var ex in run.Exits)
            {
                if (!ex.Open) continue;
                if (ex.Front)
                {
                    var st = run.Station;
                    sb.Append("\n<b>" + Loc.T("Puerta principal") + "</b>");
                    sb.Append("\n  " + (run.CodeOpen ? Loc.T("Candado: abierto") : Loc.T("Candado: ") + EscapePuzzles.CodeHint(run)));
                    sb.Append("\n  " + (st == null || st.Done ? Loc.T("Seguro: abierto") : Loc.F("Seguro: {0} {1}/{2}", Loc.T(st.PartsName), st.Placed, st.Needed)));
                    sb.Append("\n  " + Loc.T(run.Has(EscapeRun.FrontKey) ? "Llave: ¡la tienes!" : "Llave: sin encontrar"));
                }
                else
                {
                    sb.Append($"\n<b>{Loc.T(ex.Name)}</b> {ex.Placed.Count}/{ex.Needs.Count}");
                    var miss = EscapeExits.Missing(ex);
                    sb.Append("\n  " + (miss.Count == 0 ? Loc.T("¡Lista para escapar!") : Loc.T("Falta: ") + string.Join(", ", miss.ConvertAll(Loc.T))));
                }
            }
            string text = sb.ToString();
            var style = Sotano6.UI.StyleCache.Get(_hudBox, rich: true);
            float th = style.CalcHeight(Sotano6.UI.StyleCache.Content(text), bw - 20) + 14;
            Fill(new Rect(x, y, bw, th), new Color(0f, 0f, 0f, 0.45f));
            GUI.Label(new Rect(x + 10, y + 7, bw - 20, th), text, style);

            // Botón para ver la nota y el mapa (también en el teléfono).
            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            if (GUI.Button(new Rect(x + bw - 240, y + th + 8, 240, 44), Loc.T(touch ? "NOTA Y MAPA" : "NOTA (Tab) · MAPA (M)"), Sotano6.UI.StyleCache.Get(_button, size: touch ? 18 : 14)))
                OpenIntroNote(false);
        }

        // ---------- Nota de instrucciones / mapa ----------

        void DrawIntroNote(GameManager gm, EscapeRun run, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.7f));
            float pw = Mathf.Min(900, w - 60), ph = 560;
            var r = new Rect(w / 2 - pw / 2, h / 2 - ph / 2 - 24, pw, ph);
            Fill(r, new Color(0.87f, 0.83f, 0.72f));
            Fill(new Rect(r.x, r.y, r.width, 6), new Color(0.55f, 0.1f, 0.08f));

            if (!_mapSide)
            {
                GUI.Label(new Rect(r.x, r.y + 18, r.width, 36), Loc.T("¿CÓMO SALIR DE LA CASA?"), _paperHead);
                GUI.Label(new Rect(r.x + 40, r.y + 66, r.width - 80, r.height - 90), EscapePuzzles.IntroText(run), _paper);
            }
            else DrawMap(gm, run, r);

            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            float by = r.yMax + 14;
            if (GUI.Button(new Rect(w / 2 - 340, by, 330, 54), Loc.T(_mapSide ? "Voltear: instrucciones" : "Voltear: mapa"), _button) || KeyPressed(KeyCode.Q) || KeyPressed(KeyCode.M))
            {
                _mapSide = !_mapSide;
                HorrorAudio.Play2D("sfx_recoger_objeto", 0.3f);
            }
            if ((GUI.Button(new Rect(w / 2 + 10, by, 240, 54), Loc.T(touch ? "Cerrar" : "Cerrar (E)"), _button) ||
                 KeyPressed(KeyCode.E) || KeyPressed(KeyCode.Escape) || KeyPressed(KeyCode.Tab)) &&
                Time.unscaledTime - _overlayOpened > 0.25f)
                CloseOverlay();
        }

        static bool KeyPressed(KeyCode k)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode != k) return false;
            e.Use();
            return true;
        }

        void DrawMap(GameManager gm, EscapeRun run, Rect r)
        {
            var area = gm.EscapeArea;
            if (area == null) return;
            GUI.Label(new Rect(r.x, r.y + 14, r.width * 0.68f, 34), Loc.T("MAPA · ") + Loc.T(area.Name).ToUpper(), _paperHead);

            // Plano de la zona donde estás.
            var mapR = new Rect(r.x + 24, r.y + 58, r.width * 0.64f, r.height - 82);
            float cp = Mathf.Min(mapR.width / area.Width, mapR.height / area.Height);
            float ox = mapR.x + (mapR.width - cp * area.Width) / 2f, oy = mapR.y + (mapR.height - cp * area.Height) / 2f;
            Rect CellRect(int x, int y) => new Rect(ox + x * cp, oy + (area.Height - 1 - y) * cp, cp, cp);
            var ink = new Color(0.25f, 0.15f, 0.1f);

            for (int x = 0; x < area.Width; x++)
                for (int y = 0; y < area.Height; y++)
                {
                    var room = area.RoomAt(new Vector2Int(x, y));
                    if (room == null) continue;
                    int hsh = room.Key * 37;
                    var tint = Color.HSVToRGB((hsh % 100) / 100f, 0.18f, 0.93f);
                    Fill(CellRect(x, y), tint);
                }
            // Muros entre cuartos distintos y por fuera.
            for (int x = 0; x < area.Width; x++)
                for (int y = 0; y < area.Height; y++)
                {
                    var room = area.RoomAt(new Vector2Int(x, y));
                    if (room == null) continue;
                    var c = CellRect(x, y);
                    if (area.RoomAt(new Vector2Int(x + 1, y)) != room) Fill(new Rect(c.xMax - 1.5f, c.y, 3, c.height), ink);
                    if (area.RoomAt(new Vector2Int(x - 1, y)) != room) Fill(new Rect(c.x - 1.5f, c.y, 3, c.height), ink);
                    if (area.RoomAt(new Vector2Int(x, y + 1)) != room) Fill(new Rect(c.x, c.y - 1.5f, c.width, 3), ink);
                    if (area.RoomAt(new Vector2Int(x, y - 1)) != room) Fill(new Rect(c.x, c.yMax - 1.5f, c.width, 3), ink);
                }
            // Nombres de los cuartos.
            foreach (var room in area.Rooms.Values)
            {
                var cells = area.CellsOf(room.Key);
                if (cells.Count == 0) continue;
                Vector2 sum = Vector2.zero;
                int minX = int.MaxValue, maxX = int.MinValue;
                foreach (var c in cells)
                {
                    sum += new Vector2(c.x, c.y);
                    minX = Mathf.Min(minX, c.x);
                    maxX = Mathf.Max(maxX, c.x);
                }
                sum /= cells.Count;
                float cx = ox + (sum.x + 0.5f) * cp, cy = oy + (area.Height - 0.5f - sum.y) * cp;
                // El nombre no sale del ancho del cuarto (en cuartos angostos se parte en dos renglones).
                float nameW = Mathf.Max(cp - 6f, (maxX - minX + 1) * cp - 6f);
                GUI.Label(new Rect(cx - nameW / 2f, cy - 20, nameW, 40), Loc.T(room.Name), _mapLabel);
            }
            // Escaleras y puertas a otras zonas.
            foreach (var link in area.Links)
            {
                var to = HouseArea.Get(link.ToArea);
                var p = SidePoint(link.Cell, link.Side, area, ox, oy, cp);
                bool chalk = link.Style == LinkStyle.ChalkDoor;
                // La puerta de gis se marca como un garabato blanco, distinto de las escaleras.
                var linkCol = chalk ? new Color(0.55f, 0.55f, 0.52f) : new Color(0.15f, 0.35f, 0.75f);
                Fill(new Rect(p.x - 7, p.y - 7, 14, 14), linkCol);
                if (chalk) Fill(new Rect(p.x - 4, p.y - 4, 8, 8), new Color(0.97f, 0.97f, 0.93f));
                var st = Sotano6.UI.StyleCache.Get(_mapTiny, color: chalk ? new Color(0.3f, 0.3f, 0.28f) : new Color(0.1f, 0.25f, 0.6f));
                // Que la etiqueta no se salga del plano (tapaba la lista de zonas).
                float lx0 = Mathf.Clamp(p.x - 60, mapR.x, mapR.xMax - 120);
                string label = chalk ? Loc.T(link.ToArea == HouseArea.Backrooms ? "Puerta de gis" : "Puerta de gis → casa")
                    : "→ " + (to != null ? to.Name : link.ToArea);
                GUI.Label(new Rect(lx0, p.y + 6, 120, 30), label, st);
            }
            // Salidas de esta zona: rojas si están abiertas esta noche, grises si están bloqueadas.
            foreach (var ex in run.Exits)
            {
                if (ex.Area != area.Id) continue;
                var p = SidePoint(ex.Cell, ex.Side, area, ox, oy, cp);
                var col = ex.Open ? new Color(0.8f, 0.1f, 0.08f) : new Color(0.4f, 0.38f, 0.35f);
                Fill(new Rect(p.x - 9, p.y - 9, 18, 18), col);
                var st = new GUIStyle(_mapLabel) { fontSize = 12 };
                st.normal.textColor = col;
                st.hover.textColor = col;
                GUI.Label(new Rect(p.x - 80, p.y - 34, 160, 26), Loc.T(ex.Open ? "SALIDA" : "bloqueada"), st);
            }
            if (run.Station != null && run.Station.Area == area.Id)
            {
                var sp = run.Station.Position;
                float sx = ox + sp.x / FloorBuilder.CellSize * cp, sy = oy + (area.Height - sp.z / FloorBuilder.CellSize) * cp;
                Fill(new Rect(sx - 8, sy - 8, 16, 16), run.Station.Color);
                // El nombre (p. ej. "Caja de fusibles") va en un renglón y no se sale del plano.
                var stName = Sotano6.UI.StyleCache.Get(_mapTiny, wrap: false, align: TextAnchor.UpperCenter, clip: TextClipping.Overflow);
                float nameW = Mathf.Max(140f, stName.CalcSize(Sotano6.UI.StyleCache.Content(run.Station.Name)).x + 8f);
                float nx = Mathf.Clamp(sx - nameW / 2f, mapR.x, mapR.xMax - nameW);
                GUI.Label(new Rect(nx, sy + 8, nameW, 22), Loc.T(run.Station.Name), stName);
            }
            // Tú.
            var pl = gm.Player;
            if (pl != null)
            {
                var pp = pl.transform.position - area.Origin;
                float px = ox + pp.x / FloorBuilder.CellSize * cp, py = oy + (area.Height - pp.z / FloorBuilder.CellSize) * cp;
                float pulse = 9f + Mathf.Sin(Time.unscaledTime * 6f) * 2f;
                Fill(new Rect(px - pulse / 2, py - pulse / 2, pulse, pulse), new Color(0.9f, 0.05f, 0.05f));
                var st = Sotano6.UI.StyleCache.Get(_mapLabel, color: new Color(0.85f, 0.05f, 0.05f));
                GUI.Label(new Rect(px - 30, py - 30, 60, 22), Loc.T("TÚ"), st);
            }

            // Zonas de la casa y si todavía hay algo por encontrar.
            float lx = r.x + r.width * 0.68f + 10, lw = r.width * 0.32f - 30, ly = r.y + 20;
            GUI.Label(new Rect(lx, ly, lw, 30), Loc.T("ZONAS DE LA CASA"), Sotano6.UI.StyleCache.Get(_paper, font: FontStyle.Bold, size: 18));
            ly += 36;
            foreach (var a in HouseArea.All)
            {
                int pending = EscapePuzzles.PendingIn(run, a.Id);
                string mark = Loc.T(pending > 0 ? "hay algo aquí" : "nada pendiente");
                bool here = a == area;
                var st = pending == 0
                    ? Sotano6.UI.StyleCache.Get(_paper, size: 16, font: here ? FontStyle.Bold : FontStyle.Normal, color: new Color(0.14f, 0.1f, 0.08f, 0.5f))
                    : Sotano6.UI.StyleCache.Get(_paper, size: 16, font: here ? FontStyle.Bold : FontStyle.Normal);
                GUI.Label(new Rect(lx, ly, lw, 24), (here ? "► " : "   ") + Loc.T(a.Name), st);
                var st2 = Sotano6.UI.StyleCache.Get(_paper, size: 13, font: FontStyle.Italic, color: pending > 0 ? new Color(0.6f, 0.08f, 0.06f) : new Color(0.14f, 0.1f, 0.08f, 0.5f));
                GUI.Label(new Rect(lx + 20, ly + 21, lw - 20, 20), mark, st2);
                // Cómo se llega a lo que no está en la casa: backrooms por la puerta de gis, albercas por el tobogán.
                string route = a.Id == HouseArea.Backrooms ? Loc.F("entrada: puerta de gis ({0})", Loc.T(HouseArea.Get(HouseArea.ChalkArea)?.Name))
                             : a.Id == HouseArea.Pools ? Loc.T("entrada: tobogán azul de los backrooms") : null;
                if (route != null)
                {
                    var st3 = Sotano6.UI.StyleCache.Get(_paper, size: 13, color: new Color(0.1f, 0.25f, 0.6f));
                    GUI.Label(new Rect(lx + 20, ly + 39, lw - 20, 20), route, st3);
                    ly += 18;
                }
                ly += 48;
            }
        }

        static Vector2 SidePoint(Vector2Int cell, Dir side, HouseArea area, float ox, float oy, float cp)
        {
            float cx = ox + (cell.x + 0.5f) * cp, cy = oy + (area.Height - 0.5f - cell.y) * cp;
            switch (side)
            {
                case Dir.N: cy -= cp * 0.45f; break;
                case Dir.S: cy += cp * 0.45f; break;
                case Dir.E: cx += cp * 0.45f; break;
                case Dir.W: cx -= cp * 0.45f; break;
            }
            return new Vector2(cx, cy);
        }

        // ---------- Candado ----------

        void DrawPadlock(EscapeRun run, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.65f));
            float bw = 92, gap = 12, pw = bw * 3 + gap * 4;
            float x0 = w / 2 - pw / 2, y0 = h * 0.1f;
            Fill(new Rect(x0 - 60, y0, pw + 120, 590), new Color(0.08f, 0.08f, 0.07f, 0.96f));
            GUI.Label(new Rect(x0 - 60, y0 + 10, pw + 120, 36), Loc.T("CANDADO DE LA PUERTA"), Sotano6.UI.StyleCache.Get(_big, wrap: false, size: 28));
            string shown = _padEntry.PadRight(EscapePuzzles.CodeLength, '_');
            GUI.Label(new Rect(x0, y0 + 50, pw, 60), string.Join(" ", shown.ToCharArray()), _title);
            var hint = Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter, wrap: true);
            GUI.Label(new Rect(x0 - 50, y0 + 110, pw + 100, 26), Loc.T("Tus papeles: ") + EscapePuzzles.CodeHint(run), hint);

            void Press(string k)
            {
                if (k == "X") { CloseOverlay(); return; }
                if (k == "<") { if (_padEntry.Length > 0) _padEntry = _padEntry.Substring(0, _padEntry.Length - 1); return; }
                if (_padEntry.Length >= EscapePuzzles.CodeLength) return;
                _padEntry += k;
                HorrorAudio.Play2D("sfx_interruptor", 0.35f);
                if (_padEntry.Length == EscapePuzzles.CodeLength)
                {
                    var cb = _padCallback;
                    var code = _padEntry;
                    CloseOverlay();
                    cb?.Invoke(code);
                }
            }

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "X" };
            for (int i = 0; i < keys.Length; i++)
            {
                var r = new Rect(x0 + gap + (i % 3) * (bw + gap), y0 + 148 + (i / 3) * (bw * 0.8f + gap), bw, bw * 0.8f);
                if (GUI.Button(r, keys[i] == "X" ? "Salir" : keys[i] == "<" ? "Borrar" : keys[i], _button)) Press(keys[i]);
            }

            var e = Event.current;
            if (e.type == EventType.KeyDown && Time.unscaledTime - _overlayOpened > 0.15f)
            {
                if (e.keyCode >= KeyCode.Alpha0 && e.keyCode <= KeyCode.Alpha9) { Press(((int)(e.keyCode - KeyCode.Alpha0)).ToString()); e.Use(); }
                else if (e.keyCode >= KeyCode.Keypad0 && e.keyCode <= KeyCode.Keypad9) { Press(((int)(e.keyCode - KeyCode.Keypad0)).ToString()); e.Use(); }
                else if (e.keyCode == KeyCode.Backspace) { Press("<"); e.Use(); }
                else if (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.E) { Press("X"); e.Use(); }
            }
        }
    }
}
