using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>
    /// Las pintadas solo se dibujan cuando la cámara está delante de ellas.
    /// Así nunca se leen del revés (el texto 3D de Unity se ve por las dos caras).
    /// </summary>
    public class FrontFacingText : MonoBehaviour
    {
        Renderer _renderer;
        Camera _cam;
        bool _hiddenByOther;

        void Awake() => _renderer = GetComponent<Renderer>();

        void LateUpdate()
        {
            // El menú (OnGUI) deja la prueba de profundidad en "siempre" y en la versión web las pintadas
            // se veían a través de los muros: antes de dibujar el cuadro se vuelve a "menor o igual".
            Shader.SetGlobalFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
            if (_renderer == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            // El texto se lee mirando en la dirección de su +Z: la cámara debe estar en el lado -Z.
            var toCam = _cam.transform.position - transform.position;
            bool front = Vector3.Dot(toCam, transform.forward) < 0f;
            // Respeta a quien lo oculte por otra razón (por ejemplo, las marcas que solo se ven grabando).
            var mark = GetComponent<HiddenMark>();
            if (mark != null) _hiddenByOther = !mark.Visible;
            _renderer.enabled = front && !_hiddenByOther;
        }
    }
}
