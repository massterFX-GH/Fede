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
                var head = clown.transform.position + Vector3.up * 1.9f;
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
        }

        void DrawMenu(GameManager gm, float w, float h)
        {
            Fill(new Rect(0, 0, w, h), new Color(0, 0, 0, 0.55f));
            GUI.Label(new Rect(0, h * 0.18f, w, 120), "SÓTANO 6", _title);
            GUI.Label(new Rect(0, h * 0.18f + 110, w, 40), "¿Hasta dónde puedes bajar?", _small);
            GUI.Label(new Rect(0, h * 0.42f, w, 40), $"Récord: piso -{gm.BestDepth}", _center);
            if (GUI.Button(new Rect(w / 2 - 140, h * 0.55f, 280, 80), "JUGAR", _button)) gm.StartRun();

            bool touch = GameInput.Instance != null && GameInput.Instance.TouchMode;
            string help = touch
                ? "Izquierda: moverse · Derecha: mirar · Botones: correr, agacharse, usar, linterna"
                : "WASD moverse · Ratón mirar · Shift correr · Ctrl agacharse · E usar/esconderse · F linterna · Esc pausa";
            GUI.Label(new Rect(0, h - 70, w, 40), help, _small);
        }

        void DrawHud(GameManager gm, PlayerController player, GameInput input, float w, float h)
        {
            GUI.Label(new Rect(24, 18, 400, 36), $"PISO -{gm.Depth}", _label);
            GUI.Label(new Rect(24, 52, 400, 36), $"Fusibles {gm.FusesCollected}/{gm.FusesRequired}", _label);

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
