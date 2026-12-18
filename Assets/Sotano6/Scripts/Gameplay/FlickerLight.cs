using UnityEngine;

namespace Sotano6.Gameplay
{
    /// <summary>Lámpara que zumba y parpadea. Con poca energía parpadea más y alumbra menos; sin energía se apaga.</summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public Renderer panel;
        [Tooltip("Cono de luz falso bajo la lámpara.")]
        public Renderer cone;
        Light _light;
        float _baseIntensity;
        float _nextFlicker;
        float _flickerUntil;
        float _power = 1f;
        Camera _cam;

        void Awake()
        {
            _light = GetComponent<Light>();
            _baseIntensity = _light.intensity;
            _nextFlicker = Time.time + Random.Range(2f, 12f);
        }

        public void SetPower(float energy) => _power = energy;

        /// <summary>Parpadeo forzado unos segundos (un payaso pasa cerca).</summary>
        public void Scare(float seconds) => _flickerUntil = Mathf.Max(_flickerUntil, Time.time + seconds);

        void Update()
        {
            if (_power <= 0.001f)
            {
                _light.enabled = false;
                if (panel != null) panel.enabled = false;
                if (cone != null) cone.enabled = false;
                return;
            }

            // Menos energía = parpadeos más seguidos.
            float calm = Mathf.Lerp(0.8f, 12f, Mathf.Clamp01(_power / 0.5f));
            if (Time.time >= _nextFlicker)
            {
                _flickerUntil = Time.time + Random.Range(0.15f, 0.9f);
                _nextFlicker = Time.time + Random.Range(calm * 0.4f, calm);
            }

            bool flickering = Time.time < _flickerUntil;
            bool on = !flickering || Random.value > 0.5f;
            float level = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(_power / 0.5f));
            _light.enabled = true;
            _light.intensity = on ? _baseIntensity * level : _baseIntensity * 0.03f;
            if (panel != null) panel.enabled = on;
            if (cone != null)
            {
                // Desde dentro del cono se verían sus caras como planos: se oculta cuando la cámara pasa por debajo.
                if (_cam == null) _cam = Camera.main;
                bool under = false;
                if (_cam != null)
                {
                    var d = _cam.transform.position - transform.position;
                    d.y = 0f;
                    under = d.sqrMagnitude < 2.2f * 2.2f;
                }
                cone.enabled = on && level > 0.5f && !under;
            }
        }
    }
}
