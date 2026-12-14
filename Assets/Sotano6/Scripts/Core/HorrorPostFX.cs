using Sotano6.AI;
using Sotano6.Audio;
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
        AudioSource _drone, _heart;
        float _beatTimer;

        void Start()
        {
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

            _color = profile.Add<ColorAdjustments>(true);
            _color.saturation.Override(-28f);
            _color.contrast.Override(12f);
            _color.postExposure.Override(0.1f);

            EnablePostOnCamera();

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

        void Update()
        {
            var gm = GameManager.Instance;
            float target = 0f;
            if (gm != null && gm.State == GameManager.GameState.Playing && gm.Player != null)
            {
                var p = gm.Player.transform.position;
                foreach (var c in gm.Clowns)
                {
                    if (c == null) continue;
                    float d = Vector3.Distance(c.transform.position, p);
                    float t = 1f - Mathf.Clamp01(d / dangerDistance);
                    if (c.Current == ClownBrain.State.Chase) t = Mathf.Max(t, 0.6f);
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
