using Unity.Scripting.LifecycleManagement;
using Sotano6.AI;
using Sotano6.Core;
using Sotano6.Generation;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Pantallas del modo escape: elegir integrante, datos en pantalla durante la noche (zona, cuarto,
    /// oportunidades, lo que llevas) y el final de la noche. También avisa al GameManager cada cuadro.
    /// Se dibuja encima de la interfaz principal.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class EscapeUI : MonoBehaviour
    {
        static EscapeUI _instance;

        bool _selecting;
        int _selected;
        GUIStyle _title, _big, _label, _small, _wrap, _button, _cardName;

        const float RefHeight = 720f;

        /// <summary>True mientras está abierta la elección de integrante.</summary>
        public static bool Selecting => _instance != null && _instance._selecting;

        /// <summary>Abre la pantalla para elegir integrante (botón del menú principal).</summary>
        public static void OpenSelect()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var ui = Ensure(gm);
            ui._selecting = true;
            // Recuerda al último integrante con el que jugaste.
            var all = Characters.All;
            for (int i = 0; i < all.Length; i++)
                if (all[i].Id == Progress.LastCharacter && Characters.Unlocked(all[i])) ui._selected = i;
            gm.SetCursorLocked(false);
        }

        public static EscapeUI Ensure(GameManager gm)
        {
            if (_instance != null) return _instance;
            _instance = gm.GetComponent<EscapeUI>();
            if (_instance == null) _instance = gm.gameObject.AddComponent<EscapeUI>();
            return _instance;
        }

        void Awake() { _instance = this; useGUILayout = false; } // sin GUILayout: se salta la pasada de Layout

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void OnEnable() => NoiseSystem.OnNoise += HandleNoise;
        void OnDisable() => NoiseSystem.OnNoise -= HandleNoise;

        void HandleNoise(Vector3 pos, float radius, object source)
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.EscapeHeardNoise(radius, pos);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.EscapeTick();
            // Fuera del modo escape el jugador vuelve a sus valores normales.
            if (Characters.Applied && !gm.EscapeActive) Characters.Restore(gm.Player);
            // Si se volvió a jugar el modo normal, se cierra la selección.
            if (_selecting && gm.State == GameManager.GameState.Playing) _selecting = false;
            // Si te atrapan o sales al menú con la nota o el candado abiertos, se cierran.
            if (_overlay != Overlay.None && (!gm.EscapeActive || (gm.State != GameManager.GameState.Playing && gm.State != GameManager.GameState.Paused)))
                CloseOverlay();
        }

        // ---------- Dibujo ----------

        void BuildStyles()
        {
            _title = new GUIStyle(GUI.skin.label) { fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _title.normal.textColor = new Color(1f, 0.85f, 0.2f);
            _big = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            _wrap = new GUIStyle(_small) { wordWrap = true, fontSize = 15 };
            _cardName = new GUIStyle(_label) { fontSize = 26 };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 26, fontStyle = FontStyle.Bold };
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            GUI.depth = -10;
            if (_title == null) BuildStyles();
            float s = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float w = Screen.width / s, h = RefHeight;

            bool overlay = false;
            if (_selecting && gm.State != GameManager.GameState.Playing && gm.State != GameManager.GameState.Transition)
            {
                GUI.enabled = _panel == Panel.None;
                DrawSelect(gm, w, h);
                DrawCornerButtons(w, h, true);
                GUI.enabled = true;
                DrawPanel(w, h);
                overlay = true;
            }
            else if (gm.EscapeActive)
            {
                var run = gm.Escape;
                if (gm.State == GameManager.GameState.Playing || gm.State == GameManager.GameState.Transition)
                {
                    if (!gm.EscapeCutscene)
                    {
                        DrawHud(gm, run, w, h);
                        DrawCaptions(w, h);
                        DrawReading(w);
                        DrawHideWarning(gm, w, h);
                        DrawTip(w);
                    }
                    if (gm.State == GameManager.GameState.Playing) overlay = DrawPuzzles(gm, run, w, h);
                }
                else if (gm.State == GameManager.GameState.GameOver) overlay = DrawCaughtOrEnd(gm, run, w, h);
                else if (gm.State == GameManager.GameState.Paused)
                {
                    // En pausa: Opciones arriba a la derecha (el menú de pausa sigue abajo).
                    GUI.enabled = _panel == Panel.None;
                    DrawCornerButtons(w, h, false);
                    GUI.enabled = true;
                    overlay = DrawPanel(w, h);
                }
            }
            if (_menuPanel && !_selecting && !gm.EscapeActive) { if (gm.State == GameManager.GameState.Menu) overlay = DrawMenuPanel(w, h); else _menuPanel = false; }
            if (!gm.EscapeActive && _panel != Panel.None && !_selecting && !_menuPanel) _panel = Panel.None;

            // Lo que hay debajo (el menú principal) no recibe clics mientras se ve esta pantalla.
            var e = Event.current;
            if (overlay && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.MouseDrag)) e.Use();
            GUI.matrix = Matrix4x4.identity;
        }

        bool _selNarrow;
        Rect _selRow;

        void DrawSelect(GameManager gm, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0.02f, 0.01f, 0.02f, 1f));
            GUI.Label(new Rect(0, 20, w, 70), Loc.T("ESCAPA DE LA CASA DE FEDE"), _title);
            GUI.Label(new Rect(0, 84, w, 30), Loc.T("Elige quién despierta y la dificultad. Cada partida cambian las salidas abiertas, los acertijos y el payaso."), Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter));

            var all = Characters.All;
            float cw = Mathf.Min(360f, (w - 80f) / 3f), ch = 216f;
            float x0 = (w - cw * 3 - 40f) / 2f, y0 = 120f;
            for (int i = 0; i < all.Length; i++)
            {
                var rect = new Rect(x0 + (i % 3) * (cw + 20f), y0 + (i / 3) * (ch + 10f), cw, ch);
                DrawCard(all[i], rect, i == _selected);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) _selected = i;
            }

            // Dificultad: multiplica todo (payasos, noches, batería, cansancio, sustos).
            float dy = y0 + 2 * (ch + 10f) + 2f;
            GUI.Label(new Rect(x0, dy + 4, 120, 30), Loc.T("Dificultad:"), Sotano6.UI.StyleCache.Get(_small, font: FontStyle.Bold));
            var cur = EscapeDifficulty.Current;
            var diffStyle = Sotano6.UI.StyleCache.Get(_button, size: 18);
            for (int d = 0; d < 3; d++)
            {
                var dd = (Difficulty)d;
                var r = new Rect(x0 + 120 + d * 130, dy, 120, 32);
                if (dd == cur) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.8f, 0.2f));
                if (GUI.Button(r, EscapeDifficulty.Name(dd), diffStyle)) EscapeDifficulty.Current = dd;
            }
            // Pantalla angosta (celular): Opciones y Álbum no caben abajo a la izquierda sin encimarse con
            // "Empezar", así que van en esta fila en lugar de la descripción de la dificultad.
            _selNarrow = w / 2f - 350f < 230f;
            _selRow = new Rect(x0 + 520, dy, Mathf.Max(200f, w - x0 - 540), 32);
            if (!_selNarrow)
                GUI.Label(new Rect(x0 + 520, dy + 4, w - x0 - 540, 30), EscapeDifficulty.Blurb(cur), Sotano6.UI.StyleCache.Get(_small, size: 15));

            var chosen = all[_selected];
            bool unlocked = Characters.Unlocked(chosen);
            GUI.enabled = unlocked && _panel == Panel.None;
            if (GUI.Button(new Rect(w / 2 - 350, h - 104, 320, 70), unlocked ? Loc.F("EMPEZAR CON {0}", Loc.T(chosen.Name).ToUpper()) : Loc.T("BLOQUEADO"), _button))
            {
                _selecting = false;
                gm.StartEscape(chosen);
            }
            // Reto del día: la misma casa, salidas y payaso para todos hoy.
            if (GUI.Button(new Rect(w / 2 - 20, h - 104, 220, 70), Loc.T("RETO DEL DÍA"), _button))
            {
                _selecting = false;
                gm.StartEscape(chosen, daily: true);
            }
            GUI.enabled = _panel == Panel.None;
            float todayBest = EscapeExits.DailyBest(EscapeExits.TodayKey);
            GUI.Label(new Rect(w / 2 - 20, h - 30, 400, 24), todayBest > 0f ? Loc.F("Tu mejor tiempo de hoy: {0}", EscapeExits.Clock(todayBest)) : Loc.T("La misma casa para todos hoy"),
                Sotano6.UI.StyleCache.Get(_small, size: 14));
            GUI.Label(new Rect(w / 2 - 350, h - 30, 330, 24), Loc.F("Escapes: {0} · Finales: {1}/{2}", Characters.Escapes, EscapeExits.EndingsFound, EscapeExits.AllIds.Length) +
                (EscapeExits.BestTime > 0f ? Loc.F(" · Récord: {0}", EscapeExits.Clock(EscapeExits.BestTime)) : ""), Sotano6.UI.StyleCache.Get(_small, size: 14));
            if (GUI.Button(new Rect(w / 2 + 210, h - 104, 140, 70), Loc.T("Volver"), _button))
            {
                _selecting = false;
                if (gm.State == GameManager.GameState.GameOver) gm.BackToMenu();
            }
        }

        void DrawCard(CharacterDef c, Rect r, bool selected)
        {
            bool unlocked = Characters.Unlocked(c);
            Fill(r, selected ? new Color(0.35f, 0.08f, 0.08f, 0.95f) : new Color(0.1f, 0.08f, 0.1f, 0.95f));
            if (selected)
            {
                Fill(new Rect(r.x, r.y, r.width, 3), new Color(1f, 0.8f, 0.2f));
                Fill(new Rect(r.x, r.yMax - 3, r.width, 3), new Color(1f, 0.8f, 0.2f));
            }
            GUI.Label(new Rect(r.x + 14, r.y + 8, r.width - 28, 34), Loc.T(c.Name), _cardName);

            string[] names = { "Velocidad", "Sigilo", "Aguante", "Batería", "Fuerza" };
            int[] values = { c.Speed, c.Stealth, c.Stamina, c.Battery, c.Strength };
            for (int i = 0; i < 5; i++)
            {
                float y = r.y + 42 + i * 20;
                GUI.Label(new Rect(r.x + 14, y - 2, 110, 22), Loc.T(names[i]), _small);
                for (int k = 0; k < 5; k++)
                    Fill(new Rect(r.x + 124 + k * 26, y + 4, 22, 12), k < values[i] ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 1f, 1f, 0.12f));
            }
            GUI.Label(new Rect(r.x + 14, r.y + 144, r.width - 28, 22), Loc.T(c.PerkName), Sotano6.UI.StyleCache.Get(_small, font: FontStyle.Bold));
            GUI.Label(new Rect(r.x + 14, r.y + 164, r.width - 28, 50), Loc.T(c.PerkText), _wrap);

            if (!unlocked)
            {
                Fill(r, new Color(0f, 0f, 0f, 0.6f));
                string need = c.UnlockEscapes == 1 ? Loc.T("Escapa 1 vez para desbloquear") : Loc.F("Escapa {0} veces para desbloquear", c.UnlockEscapes);
                GUI.Label(new Rect(r.x, r.y + r.height / 2 - 20, r.width, 40), need, Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter, font: FontStyle.Bold));
            }
        }

        void DrawHud(GameManager gm, EscapeRun run, float w, float h)
        {
            var area = gm.EscapeArea;
            bool knows = run.Character.Perk == Perk.KnowsHouse;
            string where = area == null ? "" : knows ? $"{Loc.T(area.Name)} · {Loc.T(gm.EscapeRoomName)}" : Loc.T(area.Name);
            GUI.Label(new Rect(24, 18, 700, 34), where.ToUpper(), _label);
            string mode = run.Daily ? Loc.T(" · Reto del día") : "";
            GUI.Label(new Rect(24, 50, 700, 28), $"{Loc.T(run.Character.Name)}{mode} · {EscapeExits.Clock(Time.time - run.StartTime)}", _small);

            // Noches: cada vez que te atrapa empieza la siguiente.
            float lx = w - 300, ly = 78;
            GUI.Label(new Rect(lx, ly - 4, 160, 28), Loc.F("Noche {0} de {1}", run.NightNumber, run.MaxLives), _small);
            for (int i = 0; i < run.MaxLives; i++)
                Fill(new Rect(lx + 150 + i * 26, ly + 4, 20, 14), i < run.NightNumber ? new Color(0.9f, 0.15f, 0.15f) : new Color(1f, 1f, 1f, 0.15f));

            // Lo que llevas.
            string held = "";
            foreach (var it in run.Items)
                if (it.Held && !it.Used) held += (held.Length > 0 ? " · " : "") + Loc.T(it.Name);
            string slots = run.Character.Slots > 1 ? $" ({run.HeldCount}/{run.Character.Slots})" : "";
            GUI.Label(new Rect(w - 520, h - 92, 500, 28), held.Length > 0 ? Loc.F("Llevas{0}: {1}", slots, held) : Loc.F("Manos vacías{0}", slots), Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleRight));

            // Fede recuerda dónde soltó las cosas.
            if (knows)
            {
                float y = 80;
                foreach (var it in run.Items)
                {
                    if (it.Held || it.Used || !it.Dropped) continue;
                    var a = HouseArea.Get(it.Area);
                    var room = a != null ? a.RoomAt(FloorBuilder.WorldToCell(it.Position)) : null;
                    GUI.Label(new Rect(24, y, 700, 24), Loc.F("{0}: quedó en {1}", Loc.T(it.Name), Loc.T(room != null ? room.Name : it.Area)), _small);
                    y += 22;
                }
            }

            // Arenovitz siente al payaso cerca.
            if (run.Character.Perk == Perk.Intuition && gm.EscapeClownDistance < 15f)
            {
                float a = 0.5f + 0.4f * Mathf.Sin(Time.time * 6f);
                // La transparencia va en GUI.color (multiplica el color del texto): así el estilo se reusa.
                var st = Sotano6.UI.StyleCache.Get(_label, align: TextAnchor.MiddleCenter, color: new Color(1f, 0.3f, 0.3f));
                var oc = GUI.color;
                GUI.color = new Color(oc.r, oc.g, oc.b, oc.a * a);
                GUI.Label(new Rect(0, h * 0.24f, w, 34), Loc.T("Lo sientes cerca…"), st);
                GUI.color = oc;
            }
        }

        bool DrawCaughtOrEnd(GameManager gm, EscapeRun run, float w, float h)
        {
            if (!run.Finished)
            {
                // Entre el susto y despertar en otro cuarto.
                Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.55f));
                GUI.Label(new Rect(0, h * 0.62f, w, 50), Loc.F("{0} te atrapó", gm.CaughtBy), _big);
                string left = run.Lives <= 0 ? Loc.T("Se acabaron las noches") : Loc.F("Ahora empieza la noche {0} de {1}", run.NightNumber, run.MaxLives);
                GUI.Label(new Rect(0, h * 0.62f + 52, w, 34), left, Sotano6.UI.StyleCache.Get(_label, align: TextAnchor.MiddleCenter));
                return false;
            }

            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.9f));
            if (run.Won)
            {
                var exit = run.Exit(run.ExitUsed);
                GUI.Label(new Rect(0, h * 0.08f, w, 80), Loc.T("¡ESCAPASTE!"), _title);
                var center = Sotano6.UI.StyleCache.Get(_label, align: TextAnchor.MiddleCenter);
                GUI.Label(new Rect(0, h * 0.08f + 70, w, 34), exit != null ? Loc.T(exit.EndingTitle) : "", center);
                GUI.Label(new Rect(w * 0.2f, h * 0.08f + 106, w * 0.6f, 60), exit != null ? Loc.T(exit.EndingText) : "", Sotano6.UI.StyleCache.Get(_wrap, size: 17, align: TextAnchor.UpperCenter));
                float t = run.EndTime - run.StartTime;
                string stats = $"{Loc.T(run.Character.Name)} · {EscapeDifficulty.Name(run.Difficulty)} · {EscapeExits.Clock(t)} · " + Loc.F("noche {0} de {1}", run.NightNumber, run.MaxLives) +
                               (run.Catches == 0 ? Loc.T(" · ¡sin que te atrapara!") : run.Catches == 1 ? Loc.T(" · te atrapó 1 vez") : Loc.F(" · te atrapó {0} veces", run.Catches));
                if (run.NewRecord) stats += run.Daily ? Loc.T(" · ¡RÉCORD DEL DÍA!") : Loc.T(" · ¡NUEVO RÉCORD!");
                GUI.Label(new Rect(0, h * 0.08f + 168, w, 30), stats, center);
                string endings = Loc.F("Finales descubiertos: {0} de {1}", EscapeExits.EndingsFound, EscapeExits.AllIds.Length) + (run.NewEnding ? Loc.T("  (¡nuevo!)") : "");
                GUI.Label(new Rect(0, h * 0.08f + 200, w, 30), endings, Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter));
                foreach (var c in Characters.All)
                    if (c.UnlockEscapes > 0 && c.UnlockEscapes == Characters.Escapes)
                        GUI.Label(new Rect(0, h * 0.08f + 228, w, 34), Loc.F("¡Desbloqueaste a {0}!", Loc.T(c.Name)), center);
                if (Characters.Escapes == 1)
                    GUI.Label(new Rect(0, h * 0.08f + 258, w, 30), Loc.T("¡Desbloqueaste el modo extra: Sótano infinito!"), Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter));
            }
            else
            {
                GUI.Label(new Rect(0, h * 0.18f, w, 80), Loc.T("NO ESCAPASTE"), _title);
                GUI.Label(new Rect(0, h * 0.18f + 80, w, 34), Loc.F("{0} te atrapó las {1} noches", gm.CaughtBy, run.MaxLives), Sotano6.UI.StyleCache.Get(_label, align: TextAnchor.MiddleCenter));
                int placed = 0, needed = 0;
                foreach (var e in run.Exits) if (e.Open && !e.Front) { placed += e.Placed.Count; needed += e.Needs.Count; }
                GUI.Label(new Rect(0, h * 0.18f + 116, w, 30),
                    $"{Loc.T(run.Character.Name)} · {EscapeDifficulty.Name(run.Difficulty)} · " + Loc.F("aguantaste {0}", EscapeExits.Clock(run.EndTime - run.StartTime)) + (needed > 0 ? Loc.F(" · piezas puestas: {0} de {1}", placed, needed) : ""),
                    Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter));
            }
            // Al ganar, debajo de los avisos de desbloqueo (antes se encimaba con "¡Desbloqueaste a …!").
            float tipY = run.Won ? h * 0.08f + 292 : h * 0.18f + 160;
            GUI.Label(new Rect(0, tipY, w, 30), Loc.T("Cada partida cambian las salidas abiertas, los acertijos y el payaso. Hay 4 finales distintos."), Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter));

            float bx = w / 2 - 140, by = h * 0.55f;
            if (GUI.Button(new Rect(bx, by, 280, 64), run.Daily ? Loc.T("Repetir el reto") : Loc.T("Jugar otra vez"), _button)) gm.StartEscape(run.Character, run.Daily);
            if (GUI.Button(new Rect(bx, by + 78, 280, 64), Loc.T("Cambiar integrante"), _button)) _selecting = true;
            if (GUI.Button(new Rect(bx, by + 156, 280, 64), Loc.T("Menú"), _button)) gm.BackToMenu();
            return true;
        }
    }
}
