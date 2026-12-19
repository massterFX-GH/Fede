using Sotano6.AI;
using Sotano6.Audio;
using Sotano6.Generation;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sotano6.Core
{
    /// <summary>
    /// El "miedo" de la pantalla y del sonido:
    /// post-proceso de URP (viñeta, grano, aberración, color lavado) que se intensifica con el peligro,
    /// zumbido de fondo y latido que se acelera cuando un payaso está cerca.
    /// <see cref="Danger"/> (0 a 1) también lo usa la interfaz para el borde rojo.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class HorrorPostFX : MonoBehaviour
    {
        public static float Danger { get; private set; }

        [Tooltip("Distancia a la que un payaso empieza a notarse en el latido.")]
        public float dangerDistance = 16f;

        Volume _volume;
        Vignette _vignette;
        FilmGrain _grain;
        ChromaticAberration _chroma;
        ColorAdjustments _color;
        Bloom _bloom;
        MotionBlur _motion;
        int _qualitySeen = -1;
        float _motionSeen = -1f;
        ParticleSystem _dust;
        string _tintFor;
        static bool Mobile => Application.isMobilePlatform;
        AudioSource _drone, _heart;
        float _beatTimer;

        void Start()
        {
            useGUILayout = false; // OnGUI (VHS) no usa GUILayout
            var go = new GameObject("Sotano6_PostFX");
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _volume.sharedProfile = profile;

            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(0.38f);
            _vignette.smoothness.Override(0.5f);
            _vignette.color.Override(Color.black);

            _grain = profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Medium3);
            _grain.intensity.Override(0.35f);

            _chroma = profile.Add<ChromaticAberration>(true);
            _chroma.intensity.Override(0.08f);
            _chroma.active = !Mobile; // en el teléfono se ahorra este efecto

            // Brillo suave en lámparas, ojos de los payasos y pantallas.
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.95f);
            _bloom.intensity.Override(Mobile ? 0.6f : 0.9f);
            _bloom.scatter.Override(0.65f);
            _bloom.highQualityFiltering.Override(!Mobile);
            _bloom.downscale.Override(Mobile ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            _color = profile.Add<ColorAdjustments>(true);
            _color.saturation.Override(-28f);
            _color.contrast.Override(12f);
            _color.postExposure.Override(Mobile ? 1.1f : 0.9f); // los teléfonos se ven más oscuros

            // Desenfoque de movimiento al girar la vista (pedido del usuario, 19 dic). Se regula en Opciones.
            _motion = profile.Add<MotionBlur>(true);
            _motion.mode.Override(MotionBlurMode.CameraOnly);
            _motion.clamp.Override(0.04f);
            _motion.intensity.Override(0f);
            _motion.active = false;

            StartAtmos(profile);
            EnablePostOnCamera();
            CreateDust();
            GameQuality.Apply(force: true);
            ApplyQuality();

            _drone = gameObject.AddComponent<AudioSource>();
            _drone.clip = HorrorAudio.Get(HorrorAudio.Clip.Drone);
            _drone.loop = true;
            _drone.volume = 0.25f;
            _drone.spatialBlend = 0f;
            _drone.Play();

            _heart = gameObject.AddComponent<AudioSource>();
            _heart.spatialBlend = 0f;
        }

        static void EnablePostOnCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
        }

        /// <summary>Motas de polvo flotando alrededor de la cámara: se ven al cruzar la luz.</summary>
        void CreateDust()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var go = new GameObject("Polvo");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 3f);
            _dust = go.AddComponent<ParticleSystem>();
            _dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _dust.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = 8f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
            main.startColor = new Color(1f, 0.95f, 0.85f, 0.35f);
            main.maxParticles = Mobile ? 60 : 180;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _dust.emission;
            emission.rateOverTime = Mobile ? 8f : 24f;
            var shape = _dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6f, 3f, 6f);
            var noise = _dust.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var fade = _dust.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SurfaceMaterials.Additive("dust", Color.white, SurfaceMaterials.SoftDot);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            _dust.Play();
        }

        /// <summary>Patrón de la linterna del celular: centro intenso, anillo y bordes sucios.</summary>
        static Texture2D MakeCookie()
        {
            const int n = 128;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "S6_FlashCookie", wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(6);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f, y - n / 2f).magnitude / (n / 2f);
                    float v = Mathf.Clamp01(1f - d);
                    v = Mathf.Pow(v, 0.6f);
                    v += 0.25f * Mathf.Exp(-Mathf.Pow((d - 0.55f) * 9f, 2f)); // anillo del reflector
                    v *= 0.88f + 0.12f * (float)rnd.NextDouble();             // suciedad de la lente
                    if (d > 0.97f) v = 0f;
                    t.SetPixel(x, y, new Color(v, v, v, v));
                }
            t.Apply();
            return t;
        }

        Texture2D _cookie;

        void ApplyScenarioLook(GameManager gm)
        {
            var s = gm.Scenario;
            if (s == null || s.id == _tintFor) return;
            _tintFor = s.id;
            // Un tinte suave del color de las lámparas: cada escenario tiene su "temperatura".
            var tint = Color.Lerp(Color.white, s.lamp, 0.25f);
            _color.colorFilter.Override(tint);

            var flash = gm.Player != null ? gm.Player.Flashlight : null;
            if (flash != null && flash.cookie == null)
            {
                if (_cookie == null) _cookie = MakeCookie();
                flash.cookie = _cookie;
            }
        }

        /// <summary>Prende o apaga efectos según la calidad elegida y el desenfoque de Opciones.</summary>
        void ApplyQuality()
        {
            _qualitySeen = GameQuality.Version;
            _motionSeen = GameOptions.MotionBlur;
            if (_chroma != null) _chroma.active = GameQuality.Chromatic;
            if (_bloom != null)
            {
                _bloom.highQualityFiltering.Override(GameQuality.BloomHighQuality);
                _bloom.downscale.Override(GameQuality.BloomHighQuality ? BloomDownscaleMode.Half : BloomDownscaleMode.Quarter);
            }
            if (_motion != null)
            {
                _motion.active = _motionSeen > 0.01f;
                _motion.quality.Override(GameQuality.MotionBlurQuality);
                _motion.intensity.Override(_motionSeen * 0.7f);
            }
            if (_dust != null)
            {
                var main = _dust.main;
                main.maxParticles = GameQuality.DustParticles;
                var emission = _dust.emission;
                emission.rateOverTime = GameQuality.DustRate;
            }
            GameQuality.ApplyToCamera(Camera.main);
        }

        void Update()
        {
            GameQuality.Apply();
            if (_qualitySeen != GameQuality.Version || !Mathf.Approximately(_motionSeen, GameOptions.MotionBlur)) ApplyQuality();
            var gm = GameManager.Instance;
            if (gm != null && _color != null) ApplyScenarioLook(gm);
            // Brillo elegido en Opciones, sobre la exposición base.
            if (_color != null) _color.postExposure.Override((Mobile ? 1.1f : 0.9f) + GameOptions.ExposureOffset);
            float target = 0f;
            if (gm != null && gm.State == GameManager.GameState.Playing && gm.Player != null)
            {
                var p = gm.Player.transform.position;
                foreach (var c in gm.Clowns)
                {
                    if (c == null) continue;
                    float d = Vector3.Distance(c.transform.position, p);
                    // En otra zona de la casa (arriba, abajo) se siente menos: hay una losa de por medio.
                    if (gm.EscapeActive && !c.SameAreaAsPlayer) d += 8f;
                    float t = 1f - Mathf.Clamp01(d / dangerDistance);
                    if (c.Current == ClownBrain.State.Chase) t = Mathf.Max(t, 0.6f);
                    // Uno que acecha quieto apenas se siente (un latido suave), para no delatarlo.
                    else if (c.Stalking) t = Mathf.Min(t, 0.3f);
                    target = Mathf.Max(target, t);
                }
                if (gm.Power != null && gm.Power.Enabled && gm.Power.Blackout) target = Mathf.Max(target, 0.3f);
            }
            Danger = Mathf.MoveTowards(Danger, target, Time.deltaTime * (target > Danger ? 2f : 0.6f));

            if (_vignette != null)
            {
                _vignette.intensity.Override(0.38f + Danger * 0.22f);
                _vignette.color.Override(Color.Lerp(Color.black, new Color(0.35f, 0f, 0f), Danger));
                _chroma.intensity.Override(0.08f + Danger * 0.6f);
                _grain.intensity.Override(0.35f + Danger * 0.4f);
            }

            UpdateAtmos(gm);

            if (_drone != null) _drone.pitch = 1f - Danger * 0.15f;

            // Latido: más rápido y más fuerte cuanto más cerca.
            if (Danger > 0.05f && _heart != null)
            {
                _beatTimer -= Time.deltaTime;
                if (_beatTimer <= 0f)
                {
                    _beatTimer = Mathf.Lerp(1.2f, 0.42f, Danger);
                    _heart.PlayOneShot(HorrorAudio.Get(HorrorAudio.Clip.Heartbeat), Mathf.Lerp(0.2f, 0.9f, Danger));
                }
            }
        }
    }
}
