using Sotano6.Core;
using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Pintada que solo se ve con el modo grabación del celular (las cifras del código del ascensor).</summary>
    public class HiddenMark : MonoBehaviour
    {
        Renderer[] _renderers;

        void Awake() => _renderers = GetComponentsInChildren<Renderer>();

        void Update()
        {
            var player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            bool show = player != null && player.Recording;
            foreach (var r in _renderers) r.enabled = show;
        }
    }
}
