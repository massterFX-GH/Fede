using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Core;
using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Generador a manivela: cada giro da energía al piso, pero hace mucho ruido.
    /// Tiene combustible limitado.
    /// </summary>
    public class PowerGenerator : Interactable
    {
        public float energyPerCrank = 0.07f;
        public float fuel = 0.6f;
        public Renderer lamp;
        float _cooldown;
        AudioSource _src;

        public override string Prompt => fuel > 0f ? "Girar la manivela (hace ruido)" : "Sin combustible";

        public override bool CanInteract(PlayerController player) => fuel > 0f && _cooldown <= 0f;

        void Awake() => _src = HorrorAudio.Make3DSource(gameObject, 30f);

        void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        public override void Interact(PlayerController player)
        {
            _cooldown = 0.45f;
            float amount = Mathf.Min(energyPerCrank, fuel);
            fuel -= amount;
            GameManager.Instance.Power.Add(amount);
            HorrorAudio.PlayOn(_src, HorrorAudio.Clip.Generator, 1f);
            NoiseSystem.Emit(transform.position, 18f, this);
            if (fuel <= 0f && lamp != null)
                lamp.sharedMaterial = Placeholder.Mat("gen_off", new Color(0.2f, 0.05f, 0.05f));
        }
    }
}
