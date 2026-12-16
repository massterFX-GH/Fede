using Sotano6.Audio;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Casillero o escondite. Desde dentro solo se ve por una rendija.</summary>
    public class HidingSpot : Interactable
    {
        /// <summary>Punto y orientación de la cámara mientras el jugador está escondido.</summary>
        public Transform viewPoint;

        public override string Prompt => "Esconderse";

        public override bool CanInteract(PlayerController player) => !player.IsHidden;

        public override void Interact(PlayerController player)
        {
            HorrorAudio.PlayAt("sfx_esconderse", transform.position, 0.8f, 12f);
            player.Hide(this);
        }
    }
}
