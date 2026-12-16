using System;
using System.Collections;
using Sotano6.AI;
using Sotano6.Core;
using Sotano6.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.UI
{
    /// <summary>
    /// Interfaz provisional dibujada con IMGUI: menú, HUD, controles táctiles, pausa y fin de partida.
    /// Sirve para probar el juego; los artistas la reemplazarán por la interfaz final.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class GameUI : MonoBehaviour
    {
        static GameUI _instance;

        Texture2D _white;
        GUIStyle _title, _big, _label, _small, _button, _center;
        string _toast;
        float _toastUntil;
        float _fade;
        float _jumpscareUntil;
        string _jumpscareName;
        string _titleText, _subtitleText;
        float _titleUntil;
        Action<string> _keypadCallback;
        string _keypadEntry = "";

        /// <summary>El teclado del ascensor está abierto (el jugador no se mueve).</summary>
        public static bool KeypadOpen => _instance != null && _instance._keypadCallback != null;

        const float RefHeight = 720f;

        void Awake()
        {
            _instance = this;
            _white = Texture2D.whiteTexture;
        }

        public static void Toast(string text)
        {
            if (_instance == null) return;
            _instance._toast = text;
            _instance._toastUntil = Time.unscaledTime + 3f;
        }

        /// <summary>Título grande al entrar en un piso nuevo.</summary>
        public static void ShowTitle(string title, string subtitle)
        {
            if (_instance == null) return;
            _instance._titleText = title;
            _instance._subtitleText = subtitle;
            _instance._titleUntil = Time.unscaledTime + 3.5f;
        }

        /// <summary>Abre el teclado del código de 3 cifras.</summary>
        public static void OpenKeypad(Action<string> onSubmit)
        {
            if (_instance == null) return;
            _instance._keypadCallback = onSubmit;
            _instance._keypadEntry = "";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static void CloseKeypad()
        {
            if (_instance == null) return;
            _instance._keypadCallback = null;
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameManager.GameState.Playing) gm.SetCursorLocked(true);
        }

        public static IEnumerator Fade(float target, float seconds)
        {
            if (_instance == null) yield break;
            float start = _instance._fade, t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                _instance._fade = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            _instance._fade = target;
        }

        public static void Jumpscare(ClownBrain clown)
        {
            if (_instance == null) return;
            _instance._jumpscareUntil = Time.unscaledTime + 1.4f;
            _instance._jumpscareName = clown != null && clown.profile != null ? clown.profile.displayName : "UN PAYASO";
            // Gira la cámara hacia el payaso para el susto.
            var gm = GameManager.Instance;
            if (clown != null && gm.Player != null && !gm.Player.IsHidden)
            {
                var cam = gm.Player.Cam.transform;
                var head = clown.transform.position + Vector3.up * (clown.profile != null ? clown.profile.eyeHeight * clown.profile.scale : 1.9f);
                cam.rotation = Quaternion.LookRotation(head - cam.position);
            }
        }

        void BuildStyles(float scale)
        {
            _title = new GUIStyle(GUI.skin.label) { fontSize = 92, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _title.normal.textColor = new Color(1f, 0.85f, 0.2f);
            _big = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _big.normal.textColor = Color.white;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            _center = new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 30, fontStyle = FontStyle.Bold };
        }

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            float scale = Screen.height / RefHeight;
            if (_title == null) BuildStyles(scale);
            var input = GameInput.Instance;
            var player = gm.Player;

            // Controles táctiles en píxeles reales.
            GUI.matrix = Matrix4x4.identity;
            if (gm.State == GameManager.GameState.Playing && input != null && input.TouchMode) DrawTouchControls(input, player);

            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = RefHeight;

            switch (gm.State)
            {
                case GameManager.GameState.Menu: DrawMenu(gm, w, h); break;
                case GameManager.GameState.Playing:
                case GameManager.GameState.Transition: DrawHud(gm, player, input, w, h); break;
                case GameManager.GameState.Paused: DrawPause(gm, w, h); break;
                case GameManager.GameState.GameOver: DrawGameOver(gm, w, h); break;
            }

            if (_fade > 0.001f) Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, _fade));
            if (Time.unscaledTime < _titleUntil && gm.State != GameManager.GameState.Menu)
            {
                float a = Mathf.Clamp01((_titleUntil - Time.unscaledTime) / 1f);
                var prev = GUI.color;
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(0, h * 0.3f, w, 80), _titleText, _big);
                GUI.Label(new Rect(0, h * 0.3f + 70, w, 40), _subtitleText, _center);
                GUI.color = prev;
            }
            if (KeypadOpen && gm.State == GameManager.GameState.Playing) DrawKeypad(w, h);
        }

        void DrawKeypad(float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.6f));
            float bw = 90, gap = 12, pw = bw * 3 + gap * 4;
            float x0 = w / 2 - pw / 2, y0 = h * 0.18f;
            Fill(new Rect(x0, y0, pw, 520), new Color(0.08f, 0.09f, 0.08f, 0.95f));
            GUI.Label(new Rect(x0, y0 + 10, pw, 40), "CÓDIGO DEL ASCENSOR", _center);
            string shown = _keypadEntry.PadRight(3, '_');
            GUI.Label(new Rect(x0, y0 + 50, pw, 60), string.Join(" ", shown.ToCharArray()), _big);

            void Press(string k)
            {
                if (k == "X") { CloseKeypad(); return; }
                if (k == "<") { if (_keypadEntry.Length > 0) _keypadEntry = _keypadEntry.Substring(0, _keypadEntry.Length - 1); return; }
                if (_keypadEntry.Length >= 3) return;
                _keypadEntry += k;
                if (_keypadEntry.Length == 3)
                {
                    var cb = _keypadCallback;
                    var code = _keypadEntry;
                    CloseKeypad();
                    cb?.Invoke(code);
                }
            }

            string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "<", "0", "X" };
            for (int i = 0; i < keys.Length; i++)
            {
                var r = new Rect(x0 + gap + (i % 3) * (bw + gap), y0 + 125 + (i / 3) * (bw * 0.8f + gap), bw, bw * 0.8f);
                if (GUI.Button(r, keys[i] == "X" ? "Salir" : keys[i] == "<" ? "Borrar" : keys[i], _button)) Press(keys[i]);
            }

            // También con el teclado físico.
            var e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode >= KeyCode.Alpha0 && e.keyCode <= KeyCode.Alpha9) { Press(((int)(e.keyCode - KeyCode.Alpha0)).ToString()); e.Use(); }
                else if (e.keyCode >= KeyCode.Keypad0 && e.keyCode <= KeyCode.Keypad9) { Press(((int)(e.keyCode - KeyCode.Keypad0)).ToString()); e.Use(); }
                else if (e.keyCode == KeyCode.Backspace) { Press("<"); e.Use(); }
                else if (e.keyCode == KeyCode.Escape) { Press("X"); e.Use(); }
            }
        }

        void DrawMenu(GameManager gm, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.55f));
            GUI.Label(new Rect(0, h * 0.18f, w, 120), "SÓTANO 6", _title);
            GUI.Label(new Rect(0, h * 0.18f + 110, w, 40), "¿Hasta dónde puedes bajar?", _small);
            GUI.Label(new Rect(0, h * 0.42f, w, 40), $"Récord: piso -{gm.BestDepth}", _center);
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.55f, 280, 80), "JUGAR", _button)) gm.StartRun();
            if (GUI.Button(new Rect(w / 2 - 170, h * 0.55f + 95, 340, 64), "ESCAPA DE LA CASA", _button)) Sotano6.Escape.EscapeUI.OpenSelect();

            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            string help = touch
                ? "Izquierda: moverse · Derecha: mirar · Botones: correr, agacharse, usar, luz, grabar"
                : "WASD moverse · Ratón mirar · Shift correr · Ctrl agacharse (en el casillero: contener la respiración) · E usar · F linterna · R grabar · Esc pausa";
            GUI.Label(new Rect(0, h - 70, w, 40), help, _small);
        }

        void DrawHud(GameManager gm, PlayerController player, GameInput input, float w, float h)
        {
            // Borde rojo cuando un payaso está cerca.
            float danger = Sotano6.Core.HorrorPostFX.Danger;
            if (danger > 0.05f && player != null && !player.IsHidden)
            {
                float pulse = danger * (0.25f + 0.1f * Mathf.Sin(Time.time * Mathf.Lerp(4f, 14f, danger)));
                var red = new Color(0.5f, 0f, 0f, pulse);
                float edge = 60 + 60 * danger;
                Fill(new Rect(0, 0, w, edge * 0.6f), red);
                Fill(new Rect(0, h - edge * 0.6f, w, edge * 0.6f), red);
                Fill(new Rect(0, 0, edge, h), red);
                Fill(new Rect(w - edge, 0, edge, h), red);
            }

            // Modo grabar: tinte verde de visión nocturna y REC.
            if (player != null && player.Recording)
            {
                Fill(new Rect(0, 0, w, h), new Color(0.1f, 0.6f, 0.15f, 0.12f));
                if (Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Fill(new Rect(w - 150, 26, 16, 16), Color.red);
                GUI.Label(new Rect(w - 126, 18, 120, 36), "REC", _label);
            }

            // En el modo escape, la zona y el cuarto los dibuja EscapeUI.
            if (!gm.EscapeActive)
            {
                bool prologue = gm.IsPrologue;
                GUI.Label(new Rect(24, 18, 600, 36), prologue ? "CASA DE FEDE" : $"PISO -{gm.Depth} · {(gm.Scenario != null ? gm.Scenario.displayName : "")}", _label);
                string objective = prologue ? gm.ObjectiveLabel : $"{gm.ObjectiveLabel} {gm.ObjectiveDone}/{gm.ObjectiveRequired}";
                if (gm.CarriedBalls > 0) objective += $"   (llevas {gm.CarriedBalls})";
                GUI.Label(new Rect(24, 52, 700, 36), objective, _label);
                if (gm.Floor != null && gm.Floor.Elevator != null && gm.Floor.Elevator.Powered && !string.IsNullOrEmpty(gm.Floor.Elevator.Code) && !gm.Floor.Elevator.CodeAccepted)
                    GUI.Label(new Rect(24, 86, 700, 30), "El ascensor pide un código: graba (R) para ver las cifras ocultas", new GUIStyle(_small) { alignment = TextAnchor.MiddleLeft });
            }

            if (gm.Power != null && gm.Power.Enabled)
            {
                float e = gm.Power.Energy;
                var col = e < 0.2f ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.85f, 0.25f);
                if (e < 0.2f && Mathf.Repeat(Time.time, 0.8f) < 0.3f) col.a = 0.3f;
                Bar(new Rect(w - 230, h - 50, 180, 14), e, col, "Energía");
            }

            if (player != null)
            {
                if (player.IsHidden) DrawHiddenOverlay(w, h);

                // Barras: batería siempre, estamina solo si no está llena.
                Bar(new Rect(24, h - 50, 180, 14), player.Battery, new Color(0.4f, 0.8f, 1f), "Batería");
                if (player.Stamina < 0.999f) Bar(new Rect(24, h - 90, 180, 14), player.Stamina, new Color(1f, 0.8f, 0.2f), "Aliento");

                if (!player.IsHidden)
                {
                    Fill(new Rect(w / 2 - 2, h / 2 - 2, 4, 4), new Color(1, 1, 1, 0.6f));
                    if (player.Focus != null)
                    {
                        string key = input != null && input.TouchMode ? "" : "[E] ";
                        GUI.Label(new Rect(0, h / 2 + 30, w, 36), key + player.Focus.Prompt, _center);
                    }
                }
                else
                {
                    GUI.Label(new Rect(0, h - 120, w, 36), (input != null && input.TouchMode ? "Usar" : "[E]") + " para salir", _center);
                    Bar(new Rect(w / 2 - 90, h - 160, 180, 14), player.Breath, new Color(0.6f, 0.85f, 1f), player.HoldingBreath ? "Conteniendo…" : "Aire");

                    bool threat = false;
                    foreach (var c in gm.Clowns)
                        if (c != null && player.HiddenIn != null && c.IsComingFor(player.HiddenIn)) threat = true;
                    if (threat && !player.HoldingBreath)
                    {
                        string key = input != null && input.TouchMode ? "Mantén AGACHAR" : "Mantén [Ctrl]";
                        GUI.Label(new Rect(0, h * 0.2f, w, 60), $"¡Contén la respiración! {key}", _big);
                    }
                }
            }

            if (Time.unscaledTime < _toastUntil && !string.IsNullOrEmpty(_toast))
                GUI.Label(new Rect(0, 100, w, 40), _toast, _center);

            if (input != null && input.TouchMode && GUI.Button(new Rect(w - 100, 16, 80, 50), "II", _button))
                gm.Pause(true);
        }

        /// <summary>Dentro del casillero solo se ve por las rendijas.</summary>
        void DrawHiddenOverlay(float w, float h)
        {
            var black = new Color(0, 0, 0, 0.96f);
            float slitTop = h * 0.40f, slitH = h * 0.05f, gap = h * 0.035f;
            Fill(new Rect(0, 0, w, slitTop), black);
            for (int i = 0; i < 3; i++)
            {
                float y = slitTop + i * (slitH + gap);
                Fill(new Rect(0, y, w * 0.25f, slitH), black);
                Fill(new Rect(w * 0.75f, y, w * 0.25f, slitH), black);
                if (i < 2) Fill(new Rect(0, y + slitH, w, gap), black);
            }
            float bottom = slitTop + 3 * slitH + 2 * gap;
            Fill(new Rect(0, bottom, w, h - bottom), black);
        }

        void DrawPause(GameManager gm, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.7f));
            GUI.Label(new Rect(0, h * 0.25f, w, 80), "PAUSA", _big);
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.45f, 280, 70), "Continuar", _button)) gm.Pause(false);
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.45f + 90, 280, 70), "Menú", _button)) gm.BackToMenu();
        }

        void DrawGameOver(GameManager gm, float w, float h)
        {
            if (Time.unscaledTime < _jumpscareUntil)
            {
                float pulse = 0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 40f);
                Fill(new Rect(0, 0, w, h), new Color(0.6f, 0f, 0f, pulse));
                GUI.Label(new Rect(0, h * 0.4f, w, 80), $"¡{_jumpscareName.ToUpper()} TE ATRAPÓ!", _big);
                return;
            }

            // El modo escape tiene su propia pantalla (EscapeUI).
            if (gm.EscapeActive) return;

            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.85f));
            GUI.Label(new Rect(0, h * 0.2f, w, 80), $"{gm.CaughtBy} te atrapó", _big);
            GUI.Label(new Rect(0, h * 0.2f + 80, w, 40), $"Llegaste al piso -{gm.Depth}   ·   Récord: -{gm.BestDepth}", _center);
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.5f, 280, 70), "Reintentar", _button)) gm.StartRun();
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.5f + 90, 280, 70), "Menú", _button)) gm.BackToMenu();
        }

        void DrawTouchControls(GameInput input, PlayerController player)
        {
            foreach (var b in GameInput.Buttons)
            {
                var r = GameInput.ButtonRect(b);
                var gui = new Rect(r.x, Screen.height - r.y - r.height, r.width, r.height);
                Fill(gui, new Color(1, 1, 1, 0.14f));
                string label = b == GameInput.TouchButton.Run ? "Correr"
                    : b == GameInput.TouchButton.Crouch ? (player != null && player.IsCrouching ? "Pararse" : "Agachar")
                    : b == GameInput.TouchButton.Interact ? "Usar"
                    : b == GameInput.TouchButton.Record ? (player != null && player.Recording ? "● REC" : "Grabar")
                    : "Luz";
                var style = new GUIStyle(_center) { fontSize = Mathf.RoundToInt(r.height * 0.2f) };
                GUI.Label(gui, label, style);
            }

            if (input.JoystickActive)
            {
                float rad = input.JoystickRadius;
                var o = input.JoystickOrigin;
                var k = input.JoystickKnob;
                Fill(new Rect(o.x - rad, Screen.height - o.y - rad, rad * 2, rad * 2), new Color(1, 1, 1, 0.08f));
                float kr = rad * 0.35f;
                Fill(new Rect(k.x - kr, Screen.height - k.y - kr, kr * 2, kr * 2), new Color(1, 1, 1, 0.3f));
            }
        }

        void Bar(Rect r, float value, Color color, string label)
        {
            Fill(r, new Color(0, 0, 0, 0.5f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), color);
            var style = new GUIStyle(_small) { alignment = TextAnchor.MiddleLeft, fontSize = 14 };
            GUI.Label(new Rect(r.x + r.width + 8, r.y - 4, 120, 22), label, style);
        }

        void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = prev;
        }
    }
}
