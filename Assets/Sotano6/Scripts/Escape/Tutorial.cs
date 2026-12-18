using Sotano6.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Sotano6.Escape
{
    /// <summary>
    /// Consejos cortos para quien nunca ha jugado algo así (pedido 18 dic). Salen solos en el momento justo
    /// (al empezar, al acercarse un payaso, al esconderse, con poca batería…) y cada uno solo una vez.
    /// Se apagan o se repiten desde Opciones ("Consejos para principiantes"). Los dibuja EscapeUI.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Tutorial
    {
        enum Step { Move, Items, Held, Clown, Hidden, Battery, Caught, Count }

        static EscapeRun _run;
        static float _startedAt, _shownAt, _nextCheck;
        static Step? _current;
        static Vector3 _startPos;
        static bool _caughtPending;
        const float ShowSeconds = 7f;

        static string Key(Step s) => $"sotano6_tuto_{GameOptions.TipsVersion}_{s}";
        static bool Seen(Step s) => PlayerPrefs.GetInt(Key(s), 0) == 1;

        public static void Begin(EscapeRun run)
        {
            _run = run;
            _current = null;
            _startedAt = -1f;
            _caughtPending = false;
        }

        public static void OnCaught() => _caughtPending = true;

        /// <summary>Texto del consejo visible ahora (ya traducido), o null.</summary>
        public static string Current
        {
            get
            {
                Tick();
                if (_current == null) return null;
                return Loc.T(Text(_current.Value));
            }
        }

        /// <summary>0 a 1 para aparecer y desaparecer suave.</summary>
        public static float Alpha
        {
            get
            {
                if (_current == null) return 0f;
                float t = Time.unscaledTime - _shownAt;
                return Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((ShowSeconds - t) / 0.6f);
            }
        }

        static bool Touch => Sotano6.Player.GameInput.Instance != null && Sotano6.Player.GameInput.Instance.TouchMode;

        static string Text(Step s)
        {
            switch (s)
            {
                case Step.Move:
                    return Touch ? "Muévete con el lado izquierdo de la pantalla y mira con el derecho."
                                 : "Muévete con WASD y mira con el ratón. Shift para correr (hace ruido).";
                case Step.Items:
                    return Touch ? "Busca objetos que sirvan para escapar. Tócalos para recogerlos."
                                 : "Busca objetos que sirvan para escapar. Apunta y presiona E para recogerlos.";
                case Step.Held:
                    return Touch ? "¡Bien! Lo llevas en las manos. Abre la nota para ver dónde se usa."
                                 : "¡Bien! Lo llevas en las manos. Presiona Tab para ver la nota y saber dónde se usa.";
                case Step.Clown:
                    return "Un payaso anda cerca. No corras: escóndete en un clóset o bajo la cama hasta que se vaya.";
                case Step.Hidden:
                    return Touch ? "Si viene a revisar tu escondite, mantén el botón de agacharte para aguantar la respiración."
                                 : "Si viene a revisar tu escondite, mantén Ctrl para aguantar la respiración.";
                case Step.Battery:
                    return Touch ? "La linterna se está gastando. Apágala cuando no la necesites."
                                 : "La linterna se está gastando. Apágala con F cuando no la necesites.";
                case Step.Caught:
                    return "Te atrapó, pero aún tienes más noches. Lo que llevabas se quedó donde te atrapó.";
            }
            return null;
        }

        static void Tick()
        {
            if (_current != null && Time.unscaledTime - _shownAt > ShowSeconds) _current = null;
            if (_current != null || !GameOptions.Tips || _run == null || Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.3f;
            var gm = GameManager.Instance;
            if (gm == null || gm.Escape != _run || _run.Finished) return;
            var p = gm.Player;
            if (p == null) return;

            // Después de atraparte: se dice al volver a jugar (cuando ya se ve la casa otra vez).
            if (_caughtPending && gm.State == GameManager.GameState.Playing && !gm.EscapeTimeStopped)
            {
                _caughtPending = false;
                if (Show(Step.Caught)) return;
            }
            if (gm.State != GameManager.GameState.Playing || gm.EscapeTimeStopped) return;

            if (_startedAt < 0f) { _startedAt = Time.unscaledTime; _startPos = p.transform.position; }
            float since = Time.unscaledTime - _startedAt;

            if (since > 1f && Show(Step.Move)) return;
            bool moved = (p.transform.position - _startPos).sqrMagnitude > 4f * 4f;
            if ((moved || since > 14f) && Show(Step.Items)) return;
            foreach (var it in _run.Items)
                if (it.Held && Show(Step.Held)) return;
            if (HorrorPostFX.Danger > 0.3f && !p.IsHidden && Show(Step.Clown)) return;
            if (p.IsHidden && Show(Step.Hidden)) return;
            if (p.FlashlightOn && p.Battery < 0.25f && Show(Step.Battery)) return;
        }

        static bool Show(Step s)
        {
            if (Seen(s)) return false;
            PlayerPrefs.SetInt(Key(s), 1);
            PlayerPrefs.Save();
            _current = s;
            _shownAt = Time.unscaledTime;
            return true;
        }
    }
}
