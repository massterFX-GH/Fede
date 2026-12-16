using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using Sotano6.UI;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Salida del piso. Se enciende al cumplir el objetivo; además necesita energía
    /// y, en algunos pisos, un código de 3 cifras escrito en paredes que solo se ve grabando con el celular.
    /// </summary>
    public class Elevator : Interactable
    {
        public Renderer indicator;
        public string exitName = "ascensor";
        public string Code = "";
        public bool CodeAccepted { get; private set; }
        public bool Powered { get; private set; }

        bool NeedsCode => !string.IsNullOrEmpty(Code) && !CodeAccepted;

        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                if (!Powered) return $"El {exitName} no funciona: {gm.ObjectiveLabel} {gm.ObjectiveDone}/{gm.ObjectiveRequired}";
                if (gm.Power.Enabled && gm.Power.Energy < gm.Power.elevatorMinimum) return "No hay energía: usa un generador";
                if (NeedsCode) return "Candado: escribir el código";
                return gm.IsPrologue ? "Bajar al sótano" : "Bajar al piso -" + (gm.Depth + 1);
            }
        }

        public override bool CanInteract(PlayerController player)
        {
            var gm = GameManager.Instance;
            return Powered && (!gm.Power.Enabled || gm.Power.Energy >= gm.Power.elevatorMinimum);
        }

        public void SetPowered(bool powered)
        {
            Powered = powered;
            if (indicator != null)
                indicator.sharedMaterial = powered
                    ? Placeholder.Mat("ind_on", Color.green, new Color(0.2f, 2f, 0.3f))
                    : Placeholder.Mat("ind_off", Color.red, new Color(1.5f, 0.1f, 0.1f));
        }

        public override void Interact(PlayerController player)
        {
            if (!CanInteract(player)) return;
            if (NeedsCode)
            {
                GameUI.OpenKeypad(TryCode);
                return;
            }
            GameManager.Instance.Descend();
        }

        void TryCode(string entered)
        {
            if (entered == Code)
            {
                CodeAccepted = true;
                GameUI.Toast("¡Código correcto!");
                HorrorAudio.Play2D("sfx_codigo_correcto", 0.9f);
                GameManager.Instance.Descend();
            }
            else
            {
                // Un código equivocado hace sonar la alarma.
                HorrorAudio.Play2D("sfx_codigo_error", 0.9f);
                HorrorAudio.PlayAt(HorrorAudio.Clip.Alarm, transform.position, 1f);
                NoiseSystem.Emit(transform.position, 35f, this);
                GameUI.Toast("Código incorrecto. La alarma sonó…");
            }
        }
    }
}
