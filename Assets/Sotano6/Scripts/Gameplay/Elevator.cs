using Sotano6.Core;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Ascensor de salida: con todos los fusibles se enciende y lleva al piso de abajo.</summary>
    public class Elevator : Interactable
    {
        public Renderer indicator;
        bool _powered;

        public override string Prompt
        {
            get
            {
                var gm = GameManager.Instance;
                return _powered ? "Bajar al piso -" + (gm.Depth + 1) : $"Faltan fusibles ({gm.FusesCollected}/{gm.FusesRequired})";
            }
        }

        public override bool CanInteract(PlayerController player) => _powered;

        public void SetPowered(bool powered)
        {
            _powered = powered;
            if (indicator != null)
                indicator.sharedMaterial = powered
                    ? Placeholder.Mat("ind_on", Color.green, new Color(0.2f, 2f, 0.3f))
                    : Placeholder.Mat("ind_off", Color.red, new Color(1.5f, 0.1f, 0.1f));
        }

        public override void Interact(PlayerController player)
        {
            if (_powered) GameManager.Instance.Descend();
        }
    }
}
