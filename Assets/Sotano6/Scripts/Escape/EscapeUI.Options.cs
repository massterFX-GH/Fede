using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Opciones (sensibilidad, brillo, subtítulos, vibración, idioma), el Álbum de pistas de la historia,
    /// la pista recién recogida y los subtítulos de sonidos.
    /// </summary>
    public partial class EscapeUI
    {
        enum Panel { None, Options, Album, Records }

        Panel _panel;
        StoryPiece _albumOpen;
        StoryPiece _reading;
        float _readingUntil;
        Vector2 _albumScroll;

        /// <summary>Muestra una pista recién recogida unos segundos arriba de la pantalla (sin pausar).</summary>
        public static void ShowStory(StoryPiece piece)
        {
            var gm = GameManager.Instance;
            if (gm == null || piece == null) return;
            var ui = Ensure(gm);
            ui._reading = piece;
            ui._readingUntil = Time.unscaledTime + 9f;
        }

        /// <summary>Botones de Opciones y Álbum (arriba a la derecha) en la pantalla de selección y en pausa.</summary>
        void DrawCornerButtons(float w, float h, bool select)
        {
            var st = Sotano6.UI.StyleCache.Get(_button, size: 18);
            // En la selección van abajo a la izquierda (arriba está el título); en pausa, arriba a la derecha.
            // En pantallas angostas van en la fila de dificultad (ver DrawSelect).
            float half = (_selRow.width - 10f) / 2f;
            Rect opt, alb;
            if (!select) { opt = new Rect(w - 150f, 16, 134, 38); alb = default; }
            else if (_selNarrow) { opt = new Rect(_selRow.x, _selRow.y, half, 32); alb = new Rect(_selRow.x + half + 10f, _selRow.y, half, 32); }
            else { float bw = Mathf.Min(240f, w / 2f - 350f - 40f); opt = new Rect(24, h - 104, bw, 32); alb = new Rect(24, h - 66, bw, 32); }
            if (GUI.Button(opt, Loc.T("Opciones"), st)) _panel = Panel.Options;
            if (select && GUI.Button(alb, Loc.F("Álbum {0}/{1}", StoryAlbum.FoundCount, StoryAlbum.All.Length), st))
            {
                _panel = Panel.Album;
                _albumOpen = null;
            }
        }

        bool DrawPanel(float w, float h)
        {
            if (_panel == Panel.None) return false;
            Fill(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.86f));
            var box = new Rect(w / 2 - 330, 60, 660, h - 120);
            Fill(box, new Color(0.08f, 0.06f, 0.08f, 1f));
            if (_panel == Panel.Options) DrawOptions(box);
            else if (_panel == Panel.Records) DrawRecords(box);
            else DrawAlbum(box);
            // Álbum y récords comparten botón: se cambia de uno a otro arriba a la derecha.
            if (_panel == Panel.Album || _panel == Panel.Records)
            {
                bool rec = _panel == Panel.Records;
                if (GUI.Button(new Rect(box.xMax - 160, box.y + 16, 144, 36), Loc.T(rec ? "Álbum" : "Récords"), Sotano6.UI.StyleCache.Get(_button, size: 18)))
                {
                    _panel = rec ? Panel.Album : Panel.Records;
                    _albumOpen = null;
                }
            }
            if (GUI.Button(new Rect(box.xMax - 150, box.yMax - 56, 136, 44), Loc.T("Cerrar"), Sotano6.UI.StyleCache.Get(_button, size: 20)))
            {
                if (_panel == Panel.Album && _albumOpen != null) _albumOpen = null;
                else _panel = Panel.None;
            }
            return true;
        }

        void DrawOptions(Rect box)
        {
            GUI.Label(new Rect(box.x, box.y + 12, box.width, 50), Loc.T("OPCIONES"), _big);
            float x = box.x + 40, y = box.y + 90, lw = 230, sw = box.width - lw - 120;
            var lab = Sotano6.UI.StyleCache.Get(_label, size: 20);

            GUI.Label(new Rect(x, y, lw, 30), Loc.T("Sensibilidad de la vista"), lab);
            GameOptions.Sensitivity = GUI.HorizontalSlider(new Rect(x + lw, y + 10, sw, 20), GameOptions.Sensitivity, 0.25f, 2.5f);
            GUI.Label(new Rect(x + lw + sw + 10, y, 60, 30), GameOptions.Sensitivity.ToString("0.0") + "×", _small);
            y += 56;

            GUI.Label(new Rect(x, y, lw, 30), Loc.T("Brillo"), lab);
            GameOptions.Brightness = GUI.HorizontalSlider(new Rect(x + lw, y + 10, sw, 20), GameOptions.Brightness, 0.5f, 2f);
            GUI.Label(new Rect(x + lw + sw + 10, y, 60, 30), Mathf.RoundToInt(GameOptions.Brightness * 100f) + "%", _small);
            y += 30;
            // Muestra para ajustar el brillo: el cuadro de la izquierda debe verse apenas.
            Fill(new Rect(x + lw, y, 60, 26), new Color(0.06f, 0.06f, 0.06f) * GameOptions.Brightness);
            Fill(new Rect(x + lw + 64, y, 60, 26), new Color(0.5f, 0.5f, 0.5f) * GameOptions.Brightness);
            GUI.Label(new Rect(x + lw + 134, y - 8, sw - 130, 42), Loc.T("El cuadro oscuro debe verse apenas"), Sotano6.UI.StyleCache.Get(_small, size: 13, wrap: true));
            y += 44;

            GUI.Label(new Rect(x, y, lw, 30), Loc.T("Desenfoque de movimiento"), lab);
            float blur = GameOptions.MotionBlur;
            float nb = GUI.HorizontalSlider(new Rect(x + lw, y + 10, sw, 20), blur, 0f, 1f);
            if (nb < 0.04f) nb = 0f;
            if (!Mathf.Approximately(nb, blur)) GameOptions.MotionBlur = nb;
            GUI.Label(new Rect(x + lw + sw + 10, y, 90, 30), nb <= 0f ? Loc.T("Apagado") : Mathf.RoundToInt(nb * 100f) + "%", _small);
            y += 44;

            GUI.Label(new Rect(x, y, lw, 30), Loc.T("Calidad gráfica"), lab);
            {
                var qs = Sotano6.UI.StyleCache.Get(_button, size: 16);
                float qw = Mathf.Min(100f, (box.width - lw - 80f - 18f) / 4f);
                for (int i = 0; i < 4; i++)
                {
                    var q = (Sotano6.Core.QualityLevel)i;
                    var r = new Rect(x + lw + i * (qw + 6f), y - 2, qw, 34);
                    if (GameOptions.Quality == q) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.8f, 0.2f));
                    if (GUI.Button(r, Loc.T(QualityNames[i]), qs) && GameOptions.Quality != q) GameOptions.Quality = q;
                }
            }
            y += 50;

            GameOptions.Subtitles = Toggle(new Rect(x, y, box.width - 80, 34), GameOptions.Subtitles, Loc.T("Subtítulos de sonidos (risas, pasos, portazos…)"));
            y += 50;
            GameOptions.Vibration = Toggle(new Rect(x, y, box.width - 80, 34), GameOptions.Vibration, Loc.T("Vibración en el celular cuando el payaso está cerca"));
            y += 50;
            GameOptions.Tips = Toggle(new Rect(x, y, box.width - 80, 34), GameOptions.Tips, Loc.T("Consejos para principiantes"));
            y += 60;

            GUI.Label(new Rect(x, y, lw, 30), Loc.T("Idioma"), lab);
            var st = Sotano6.UI.StyleCache.Get(_button, size: 18);
            for (int i = 0; i < 2; i++)
            {
                var lang = (Language)i;
                var r = new Rect(x + lw + i * 150, y - 2, 140, 36);
                if (GameOptions.Language == lang) Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(1f, 0.8f, 0.2f));
                if (GUI.Button(r, i == 0 ? "Español" : "English", st)) GameOptions.Language = lang;
            }
        }

        bool Toggle(Rect r, bool on, string text)
        {
            var b = new Rect(r.x, r.y + 2, 30, 30);
            Fill(b, new Color(1f, 1f, 1f, 0.9f));
            if (on) Fill(new Rect(b.x + 6, b.y + 6, 18, 18), new Color(0.95f, 0.65f, 0.1f));
            GUI.Label(new Rect(r.x + 44, r.y, r.width - 44, r.height), text, Sotano6.UI.StyleCache.Get(_label, size: 19));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) return !on;
            return on;
        }

        void DrawAlbum(Rect box)
        {
            var all = StoryAlbum.All;
            GUI.Label(new Rect(box.x, box.y + 12, box.width, 50), Loc.T("ÁLBUM DE LA CASA"), _big);
            GUI.Label(new Rect(box.x, box.y + 60, box.width, 26), Loc.F("Pistas encontradas: {0} de {1}. Cada noche aparecen algunas nuevas en la casa.", StoryAlbum.FoundCount, all.Length),
                Sotano6.UI.StyleCache.Get(_small, align: TextAnchor.MiddleCenter, size: 15));

            if (_albumOpen != null)
            {
                var p = _albumOpen;
                GUI.Label(new Rect(box.x + 40, box.y + 110, box.width - 80, 30), StoryAlbum.KindName(p.Kind).ToUpper(), Sotano6.UI.StyleCache.Get(_small, font: FontStyle.Bold));
                GUI.Label(new Rect(box.x + 40, box.y + 140, box.width - 80, 40), Loc.T(p.Title), Sotano6.UI.StyleCache.Get(_label, size: 28));
                GUI.Label(new Rect(box.x + 40, box.y + 196, box.width - 80, box.height - 280), Loc.T(p.Text), Sotano6.UI.StyleCache.Get(_wrap, size: 21));
                return;
            }

            float cw = (box.width - 100) / 3f, ch = 58;
            var view = new Rect(box.x + 30, box.y + 100, box.width - 60, box.height - 170);
            var content = new Rect(0, 0, view.width - 20, Mathf.Ceil(all.Length / 3f) * (ch + 10));
            _albumScroll = GUI.BeginScrollView(view, _albumScroll, content);
            for (int i = 0; i < all.Length; i++)
            {
                var p = all[i];
                bool found = StoryAlbum.Found(p.Id);
                var r = new Rect((i % 3) * (cw + 10), (i / 3) * (ch + 10), cw, ch);
                Fill(r, found ? new Color(0.25f, 0.2f, 0.12f) : new Color(0.14f, 0.14f, 0.16f));
                GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 20, 20), StoryAlbum.KindName(p.Kind), Sotano6.UI.StyleCache.Get(_small, size: 13));
                GUI.Label(new Rect(r.x + 10, r.y + 24, r.width - 20, 30), found ? Loc.T(p.Title) : "???", Sotano6.UI.StyleCache.Get(_label, size: 16));
                if (found && GUI.Button(r, GUIContent.none, GUIStyle.none)) _albumOpen = p;
            }
            GUI.EndScrollView();
        }

        void DrawRecords(Rect box)
        {
            GUI.Label(new Rect(box.x, box.y + 12, box.width, 50), Loc.T("RÉCORDS"), _big);
            float x = box.x + 40, y = box.y + 80, cw = box.width - 80;
            var lab = Sotano6.UI.StyleCache.Get(_label, size: 19);
            var small = Sotano6.UI.StyleCache.Get(_small, size: 16);
            string best = EscapeExits.BestTime > 0f ? EscapeExits.Clock(EscapeExits.BestTime) : "—";
            void Row(string a, string b)
            {
                GUI.Label(new Rect(x, y, cw * 0.62f, 28), a, lab);
                GUI.Label(new Rect(x + cw * 0.62f, y, cw * 0.38f, 28), b, lab);
                y += 30;
            }
            Row(Loc.T("Escapes"), Characters.Escapes.ToString());
            Row(Loc.T("Finales encontrados"), Loc.F("{0} de {1}", EscapeExits.EndingsFound, EscapeExits.AllIds.Length));
            Row(Loc.T("Noches jugadas"), Progress.RunsPlayed.ToString());
            Row(Loc.T("Veces que te atraparon"), Progress.TimesCaught.ToString());
            Row(Loc.T("Mejor tiempo"), best);
            Row(Loc.T("Racha del reto del día"), Loc.F("{0} días (mejor: {1})", Progress.DailyStreak, Progress.BestStreak));
            GUI.Label(new Rect(x, y, cw, 24), Loc.T(Progress.DailyWonToday ? "Hoy ya ganaste el reto. ¡Vuelve mañana!" : "Gana el reto de hoy para no perder la racha."), small);
            y += 40;

            GUI.Label(new Rect(x, y, cw, 28), Loc.T("Por integrante"), Sotano6.UI.StyleCache.Get(_label, size: 21, font: FontStyle.Bold));
            y += 34;
            foreach (var c in Characters.All)
            {
                string info = !Characters.Unlocked(c) ? Loc.F("Escapa {0} veces para desbloquear", c.UnlockEscapes)
                    : Loc.F("{0} escapes · mejor {1}", Progress.CharEscapes(c.Id), Progress.CharBest(c.Id) > 0f ? EscapeExits.Clock(Progress.CharBest(c.Id)) : "—");
                GUI.Label(new Rect(x, y, cw * 0.35f, 26), Loc.T(c.Name), Sotano6.UI.StyleCache.Get(_label, size: 18));
                GUI.Label(new Rect(x + cw * 0.35f, y, cw * 0.65f, 26), info, small);
                y += 28;
            }
        }

        /// <summary>La pista que acabas de recoger, arriba al centro, sin pausar el juego.</summary>
        void DrawReading(float w)
        {
            if (_reading == null) return;
            if (Time.unscaledTime > _readingUntil) { _reading = null; return; }
            var r = new Rect(w / 2 - 300, 70, 600, 150);
            Fill(r, new Color(0.92f, 0.88f, 0.78f, 0.95f));
            var dark = Sotano6.UI.StyleCache.Get(_label, size: 20, color: new Color(0.12f, 0.1f, 0.08f));
            var body = Sotano6.UI.StyleCache.Get(_wrap, size: 16, color: new Color(0.15f, 0.12f, 0.1f));
            GUI.Label(new Rect(r.x + 18, r.y + 10, r.width - 36, 28), StoryAlbum.KindName(_reading.Kind) + " · " + Loc.T(_reading.Title), dark);
            GUI.Label(new Rect(r.x + 18, r.y + 42, r.width - 36, r.height - 50), Loc.T(_reading.Text), body);
        }

        /// <summary>Consejo del tutorial: arriba al centro (debajo de la pista del álbum si está abierta).</summary>
        void DrawTip(float w)
        {
            string tip = Tutorial.Current;
            if (tip == null) return;
            float a = Tutorial.Alpha;
            float y = _reading != null ? 228f : 70f;
            var r = new Rect(w / 2 - 320, y, 640, 64);
            Fill(r, new Color(0.05f, 0.04f, 0.06f, 0.78f * a));
            Fill(new Rect(r.x, r.y, 6, r.height), new Color(1f, 0.78f, 0.2f, a));
            // La transparencia va en GUI.color (multiplica el color del texto): así los estilos se reusan.
            var head = Sotano6.UI.StyleCache.Get(_small, size: 14, font: FontStyle.Bold, color: new Color(1f, 0.78f, 0.2f));
            var body = Sotano6.UI.StyleCache.Get(_wrap, size: 17, color: Color.white);
            var oc = GUI.color;
            GUI.color = new Color(oc.r, oc.g, oc.b, oc.a * a);
            GUI.Label(new Rect(r.x + 16, r.y + 4, 200, 20), Loc.T("Consejo"), head);
            GUI.Label(new Rect(r.x + 16, r.y + 22, r.width - 28, r.height - 24), tip, body);
            GUI.color = oc;
        }

        /// <summary>Subtítulos de sonidos: abajo al centro, encima de la barra de objetos.</summary>
        void DrawCaptions(float w, float h)
        {
            Captions.Prune();
            var lines = Captions.Lines;
            if (lines.Count == 0 || !GameOptions.Subtitles) return;
            var st = Sotano6.UI.StyleCache.Get(_label, size: 20, align: TextAnchor.MiddleCenter);
            float y = h - 190 - lines.Count * 30;
            foreach (var l in lines)
            {
                var text = Captions.Render(l);
                var size = st.CalcSize(Sotano6.UI.StyleCache.Content(text));
                var r = new Rect(w / 2 - size.x / 2 - 12, y, size.x + 24, 28);
                Fill(r, new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(r, text, st);
                y += 30;
            }
        }

        /// <summary>Escondido y el payaso viene a revisar: aguanta la respiración.</summary>
        void DrawHideWarning(GameManager gm, float w, float h)
        {
            var p = gm.Player;
            if (p == null || !p.IsHidden || !gm.EscapeHideThreat) return;
            // La instrucción (mantén agachar / Ctrl) ya la da el aviso de respiración del HUD; aquí solo la amenaza.
            string text = p.HoldingBreath ? Loc.T("Aguantando la respiración…") : Loc.T("¡Viene a revisar!");
            var st = Sotano6.UI.StyleCache.Get(_label, size: 24, align: TextAnchor.MiddleCenter, wrap: true,
                color: p.HoldingBreath ? new Color(0.7f, 0.9f, 1f) : new Color(1f, 0.3f, 0.25f));
            var r = new Rect(w / 2 - 260, h * 0.33f, 520, 46);
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(r, text, st);
        }
    }
}
