using UnityEngine;

namespace Sotano6.AI
{
    /// <summary>
    /// Ojos brillando del payaso: dos puntitos de luz en la cara que en la oscuridad es lo único que se ve.
    /// Brillan poco al patrullar, mucho al acechar quieto y se encienden de golpe cuando te ve.
    /// Los payasos finales traen sus propios ojos (material &lt;Payaso&gt;_Ojos): en ese caso se usan esos, apagados o tenues
    /// y muy brillantes mientras te ve (pedido del usuario para Roxy), en vez de los puntitos.
    /// </summary>
    public class ClownEyes : MonoBehaviour
    {
        [Tooltip("Posición de los ojos respecto al hueso de la cabeza (en metros, para un payaso de 1.8 m).")]
        public float up = 0.085f;
        public float forward = 0.10f;
        public float spread = 0.034f;
        public float size = 0.024f;

        ClownBrain _brain;
        Transform _head;
        bool _headSearched;
        Transform _left, _right;
        Material _mat;
        Light _glow;
        Color _color;
        float _level;
        float _flareUntil;
        float _k = 1f;
        float _blinkPhase;
        readonly System.Collections.Generic.List<Material> _modelEyes = new System.Collections.Generic.List<Material>();

        public static ClownEyes Attach(ClownBrain brain)
        {
            var eyes = brain.gameObject.AddComponent<ClownEyes>();
            eyes._brain = brain;
            return eyes;
        }

        /// <summary>Se encienden de golpe (cuando te ve).</summary>
        public void Flare() => _flareUntil = Time.time + 1.2f;

        void Start()
        {
            var p = _brain != null ? _brain.profile : null;
            string id = p != null ? p.displayName.ToLowerInvariant() : "";
            _color = id.Contains("mini") ? new Color(0.75f, 1f, 0.2f)
                   : id.Contains("beta") ? new Color(1f, 0.55f, 0.08f)
                   : new Color(1f, 0.12f, 0.05f);
            _k = p != null ? Mathf.Max(0.4f, p.modelHeight * p.scale / 1.8f) : 1f;
            // Ajuste por modelo (medido en Play): Mini Mini tiene los ojos más separados y su hueso de cabeza es la mandíbula;
            // en Beta el hueso de la cabeza queda más arriba de los ojos.
            if (id.Contains("mini")) spread = 0.05f;
            else if (id.Contains("beta")) up = -0.02f;
            _blinkPhase = Random.Range(0f, 4.3f);

            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            _mat = new Material(shader) { name = "S6_ojos" };
            if (UseModelEyes()) _color = new Color(1f, 0.95f, 0.85f);
            else
            {
                _left = MakeEye("OjoIzq");
                _right = MakeEye("OjoDer");
            }

            var lg = new GameObject("BrilloOjos");
            lg.transform.SetParent(transform, false);
            _glow = lg.AddComponent<Light>();
            _glow.type = LightType.Point;
            _glow.color = _color;
            _glow.range = (id.Contains("mini") ? 0.9f : 1.6f) * _k; // en Mini Mini la luz verde manchaba la cara
            _glow.intensity = 0f;
            _glow.shadows = LightShadows.None;
            _glow.renderMode = LightRenderMode.ForceVertex;
            if (_modelEyes.Count > 0) _glow.range = 0.6f * _k;
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
            foreach (var m in _modelEyes) if (m != null) Destroy(m);
        }

        /// <summary>
        /// Cambia los materiales *_Ojos del modelo por uno URP/Unlit propio (siempre incluido en el build) cuyo color
        /// se sube por encima de 1 para que brille. Devuelve true si el modelo tiene ojos propios.
        /// </summary>
        bool UseModelEyes()
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) return false;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || !src.name.ToLowerInvariant().Contains("_ojos")) continue;
                    var m = new Material(unlit) { name = "S6_ojos_modelo" };
                    var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                    mats[i] = m;
                    _modelEyes.Add(m);
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return _modelEyes.Count > 0;
        }

        Transform MakeEye(string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * size * _k / Mathf.Max(0.01f, transform.lossyScale.x);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        void LateUpdate()
        {
            if (_brain == null || _mat == null) return;
            if (!_headSearched)
            {
                _headSearched = true;
                var anim = GetComponent<ClownAnimator>();
                if (anim != null) _head = anim.Head;
            }

            float target = _brain.StalkingStill ? 1f
                         : _brain.Current == ClownBrain.State.Chase ? 0.75f
                         : _brain.Stalking ? 0.6f
                         : 0.3f;
            // Mientras te ve, encendidos al máximo.
            if (_brain.CanSeeNow) target = Mathf.Max(target, 1.4f);
            if (Time.time < _flareUntil) target = 1.6f;
            _level = Mathf.MoveTowards(_level, target, Time.deltaTime * (target > _level ? 4f : 0.8f));

            // Parpadeo: de vez en cuando se apagan un instante.
            float blink = Mathf.Repeat(Time.time + _blinkPhase, 4.3f) < 0.12f ? 0.05f : 1f;
            float hdr = Mathf.Lerp(0.5f, 4f, Mathf.Clamp01(_level)) * Mathf.Max(1f, _level) * blink;
            var c = _color * hdr;
            c.a = 1f;
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", c);
            else _mat.color = c;
            if (_modelEyes.Count > 0)
            {
                // Ojos del modelo: casi apagados sin verte, encendidos (HDR, con bloom) al verte.
                float e = (0.18f + _level * _level * 4f) * blink;
                var ec = new Color(e, e * 0.97f, e * 0.92f, 1f);
                foreach (var m in _modelEyes) m.SetColor("_BaseColor", ec);
            }
            // Con ojos del modelo, la luz casi no se nota: si no, al verte se aclaraba toda la cara y el cuerpo.
            float glowMul = _modelEyes.Count > 0 ? 0.25f : 0.6f;
            _glow.intensity = _level > 0.5f ? (_level - 0.5f) * glowMul * blink : 0f;

            // Posición: en la cara, siguiendo el hueso de la cabeza si lo hay.
            var fwd = transform.forward;
            var right = transform.right;
            Vector3 basePos;
            if (_head != null) basePos = _head.position + Vector3.up * up * _k + fwd * forward * _k;
            else
            {
                var p = _brain.profile;
                float h = p != null ? p.eyeHeight * p.scale : 1.7f;
                basePos = transform.position + Vector3.up * h + fwd * 0.18f * _k;
            }
            if (_left != null)
            {
                _left.position = basePos - right * spread * _k;
                _right.position = basePos + right * spread * _k;
            }
            _glow.transform.position = basePos + fwd * 0.35f * _k;
        }
    }
}
