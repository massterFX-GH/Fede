using Sotano6.Audio;
using Sotano6.Gameplay;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Core
{
    /// <summary>
    /// Energía del piso (0 a 1). Se gasta sola con el tiempo; los fusibles y los generadores la recargan.
    /// Con poca energía las luces parpadean y se apagan; a cero hay apagón total y los payasos van más rápido.
    /// El ascensor necesita un mínimo de energía para funcionar.
    /// </summary>
    public class PowerGrid : MonoBehaviour
    {
        public float drainPerSecond = 0.0035f;
        public float elevatorMinimum = 0.15f;

        public float Energy { get; private set; } = 1f;
        public bool Blackout => Energy <= 0.001f;
        public bool Enabled { get; private set; }

        bool _wasBlackout;
        bool _warnedLow;

        public void ResetForFloor(float start, bool enabled)
        {
            Energy = start;
            Enabled = enabled;
            _wasBlackout = false;
            _warnedLow = false;
            ApplyToLights();
        }

        public void Add(float amount)
        {
            Energy = Mathf.Clamp01(Energy + amount);
            if (Energy > 0.3f) _warnedLow = false;
            ApplyToLights();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || !Enabled) return;

            Energy = Mathf.Max(0f, Energy - drainPerSecond * Time.deltaTime);
            ApplyToLights();

            if (!_warnedLow && Energy < 0.2f && Energy > 0f)
            {
                _warnedLow = true;
                GameUI.Toast("La energía se acaba: busca un generador o un fusible");
            }

            if (Blackout && !_wasBlackout)
            {
                HorrorAudio.Play2D(HorrorAudio.Clip.Blackout, 0.9f);
                GameUI.Toast("¡APAGÓN!");
            }
            _wasBlackout = Blackout;
        }

        void ApplyToLights()
        {
            var floor = GameManager.Instance != null ? GameManager.Instance.Floor : null;
            if (floor == null) return;
            foreach (var l in floor.Lights)
                if (l != null) l.SetPower(Enabled ? Energy : 1f);
        }
    }
}
