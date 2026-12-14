using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Luz fluorescente que zumba y parpadea de vez en cuando.</summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public Renderer panel;
        Light _light;
        float _baseIntensity;
        float _nextFlicker;
        float _flickerUntil;

        void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _nextFlicker = Time.time + Random.Range(2f, 12f);
        }

        void Update()
        {
            if (Time.time >= _nextFlicker)
            {
                _flickerUntil = Time.time + Random.Range(0.15f, 0.9f);
                _nextFlicker = Time.time + Random.Range(4f, 15f);
            }

            bool flickering = Time.time < _flickerUntil;
            bool on = !flickering || Random.value > 0.5f;
            _light.intensity = on ? _baseIntensity : _baseIntensity * 0.05f;
            if (panel != null) panel.enabled = on;
        }

        /// <summary>Apagón (para Azazel o eventos del director).</summary>
        public void SetBlackout(bool off) => enabled = !off;
    }
}
