using Sotano6.Player;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Algo que el jugador puede usar mirándolo de cerca y pulsando "Usar".</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public virtual bool CanInteract(PlayerController player) => true;
        public abstract void Interact(PlayerController player);
    }
}
