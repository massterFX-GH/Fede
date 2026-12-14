using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Pintada que solo se ve con el modo grabación del celular (las cifras del código del ascensor).</summary>
    public class HiddenMark : MonoBehaviour
    {
        Renderer[] _renderers;

        /// <summary>Se ve ahora (el jugador está grabando).</summary>
        public bool Visible { get; private set; }

        void Awake() => _renderers = GetComponentsInChildren<Renderer>();

        void Update()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            bool show = player != null && player.Recording;
            Visible = show;
            // Si el texto tiene FrontFacingText, él decide el renderer (y ya respeta Visible).
            if (GetComponent<FrontFacingText>() != null) return;
            foreach (var r in _renderers) r.enabled = show;
        }
    }
}
