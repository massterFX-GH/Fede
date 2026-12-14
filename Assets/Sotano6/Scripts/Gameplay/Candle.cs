using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Candelabro del templo de los payasos. Encenderlo hace un poco de ruido.</summary>
    public class Candle : Interactable
    {
        public Light flameLight;
        public Renderer flame;
        public bool IsLit { get; private set; }

        public override string Prompt => IsLit ? "Vela encendida" : "Encender vela";
        public override bool CanInteract(PlayerController player) => !IsLit;

        public override void Interact(PlayerController player)
        {
            IsLit = true;
            if (flameLight != null) flameLight.enabled = true;
            if (flame != null) flame.enabled = true;
            HorrorAudio.PlayAt(HorrorAudio.Clip.Candle, transform.position);
            NoiseSystem.Emit(transform.position, 7f, this);
            GameManager.Instance.LightCandle();
        }
    }
}
