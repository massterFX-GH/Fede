using System.Collections.Generic;
using Sotano6.AI;
using Sotano6.Gameplay;
using Sotano6.Generation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sotano6.Core
{
    /// <summary>
    /// Atmósfera extra (pedido 18 dic):
    /// - Haz de la linterna visible (polvo y niebla en el aire).
    /// - Las lámparas cerca de un payaso parpadean.
    /// - Cuando un payaso te ve: la imagen se deforma y tiembla un momento.
    /// - Al grabar con el celular: look de cámara VHS (grano, líneas, banda de tracking, hora).
    /// </summary>
    public partial class HorrorPostFX
    {
        LensDistortion _lens;
        float _spotted;          // 1 al verte, baja a 0
        float _shakeSeed;
        bool _subscribed;
        GameObject _beam;
        Material _beamMat;
        readonly List<Light> _lights = new List<Light>();
        float _lightsRefresh, _flickerTick;
        Quaternion _savedRot;
        bool _rotSaved;
        static Texture2D _scan;

        void StartAtmos(VolumeProfile profile)
        {
            _lens = profile.Add<LensDistortion>(true);
            _lens.intensity.Override(0f);
            _lens.scale.Override(1f);
            _shakeSeed = Random.value * 100f;
            RenderPipelineManager.beginCameraRendering += BeginCam;
            RenderPipelineManager.endCameraRendering += EndCam;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= BeginCam;
            RenderPipelineManager.endCameraRendering -= EndCam;
            var gm = GameManager.Instance;
            if (_subscribed && gm != null) gm.ClownSpotted -= OnSpotted;
        }

        void OnSpotted(ClownBrain c) => _spotted = 1f;

        void UpdateAtmos(GameManager gm)
        {
            if (gm != null && !_subscribed) { gm.ClownSpotted += OnSpotted; _subscribed = true; }
            bool playing = gm != null && gm.State == GameManager.GameState.Playing && gm.Player != null;
            _spotted = Mathf.MoveTowards(_spotted, 0f, Time.deltaTime / 1.4f);

            bool rec = playing && gm.Player.Recording;
            if (_lens != null)
            {
                float wob = Mathf.Sin(Time.time * 23f) * 0.5f + 0.5f;
                _lens.intensity.Override(-_spotted * (0.25f + 0.2f * wob) + (rec ? -0.12f : 0f));
            }
            if (_grain != null && rec)
            {
                _grain.type.Override(FilmGrainLookup.Large02);
                _grain.intensity.Override(Mathf.Max(_grain.intensity.value, 0.85f));
            }
            else if (_grain != null) _grain.type.Override(FilmGrainLookup.Medium3);
            if (_chroma != null)
            {
                float extra = _spotted * 0.7f + (rec ? 0.35f : 0f);
                _chroma.active = GameQuality.Chromatic || extra > 0.01f;
                _chroma.intensity.Override(Mathf.Clamp01(_chroma.intensity.value + extra));
            }
            if (_color != null && rec) _color.saturation.Override(-45f);
            else if (_color != null) _color.saturation.Override(-28f);

            UpdateBeam(gm, playing);
            if (playing) UpdateClownFlicker(gm);
        }

        // ---------- Haz de la linterna ----------
        // Varios discos suaves a lo largo del haz (la linterna va pegada a la cámara, así que siempre se ven de
        // frente): se suman como un brillo de polvo en el aire, sin el aro que deja un cono visto desde su punta.

        readonly float[] BeamDist = { 0.9f, 1.7f, 2.7f, 4.0f, 5.6f };
        Transform[] _beamDiscs;

        void UpdateBeam(GameManager gm, bool playing)
        {
            var flash = playing ? gm.Player.Flashlight : null;
            if (flash == null)
            {
                if (_beam != null) _beam.SetActive(false);
                return;
            }
            if (_beam == null) BuildBeam(flash);
            bool on = flash.enabled && flash.intensity > 0.05f && !gm.Player.IsHidden;
            _beam.SetActive(on);
            if (!on) return;
            // Más niebla = haz más visible. Con poca batería se apaga un poco.
            float fog = RenderSettings.fog ? Mathf.Clamp01(RenderSettings.fogDensity / 0.04f) : 0.2f;
            float a = Mathf.Lerp(0.022f, 0.05f, fog) * Mathf.Clamp01(gm.Player.Battery * 3f);
            var c = flash.color;
            c.a = a;
            if (_beamMat.HasProperty("_BaseColor")) _beamMat.SetColor("_BaseColor", c);
            _beamMat.color = c;
            float tan = Mathf.Tan(flash.spotAngle * 0.5f * Mathf.Deg2Rad);
            for (int i = 0; i < _beamDiscs.Length; i++)
            {
                float d = Mathf.Min(BeamDist[i], flash.range * 0.8f);
                _beamDiscs[i].localPosition = new Vector3(0f, 0f, d);
                float r = tan * d * 1.1f;
                _beamDiscs[i].localScale = new Vector3(r * 2f, r * 2f, 1f);
            }
        }

        void BuildBeam(Light flash)
        {
            var go = new GameObject("Haz de linterna");
            go.transform.SetParent(flash.transform, false);
            _beamMat = new Material(SurfaceMaterials.Additive("beam", new Color(1f, 0.95f, 0.85f, 0.04f), SurfaceMaterials.SoftDot));
            var quad = QuadMesh();
            _beamDiscs = new Transform[BeamDist.Length];
            for (int i = 0; i < BeamDist.Length; i++)
            {
                var d = new GameObject("Disco " + i);
                d.transform.SetParent(go.transform, false);
                d.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = d.AddComponent<MeshRenderer>();
                r.sharedMaterial = _beamMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                _beamDiscs[i] = d.transform;
            }
            _beam = go;
        }

        static Mesh QuadMesh()
        {
            var m = new Mesh { name = "S6_BeamDisc" };
            m.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            m.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            return m;
        }

        // ---------- Lámparas que parpadean cerca del payaso ----------

        void UpdateClownFlicker(GameManager gm)
        {
            if (Time.time >= _lightsRefresh)
            {
                _lightsRefresh = Time.time + 3f;
                _lights.Clear();
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type != LightType.Directional && l != gm.Player.Flashlight) _lights.Add(l);
            }
            if (Time.time < _flickerTick) return;
            _flickerTick = Time.time + 0.25f;
            foreach (var c in gm.Clowns)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                if (gm.EscapeActive && !c.SameAreaAsPlayer) continue;
                // Uno que acecha quieto no se delata con las luces.
                if (c.StalkingStill) continue;
                var cp = c.transform.position;
                foreach (var l in _lights)
                {
                    if (l == null || !l.enabled) continue;
                    if ((l.transform.position - cp).sqrMagnitude > 6.5f * 6.5f) continue;
                    var f = l.GetComponent<FlickerLight>();
                    if (f != null) f.Scare(0.4f);
                    else
                    {
                        var s = l.GetComponent<ScareFlicker>();
                        if (s == null) s = l.gameObject.AddComponent<ScareFlicker>();
                        s.Scare(0.4f);
                    }
                }
            }
        }

        // ---------- Temblor de cámara al verte ----------

        void BeginCam(ScriptableRenderContext ctx, Camera cam)
        {
            _rotSaved = false;
            if (_spotted <= 0.01f || cam != Camera.main) return;
            _savedRot = cam.transform.localRotation;
            _rotSaved = true;
            float t = Time.time * 18f;
            float amp = _spotted * _spotted * 1.6f; // grados
            var off = Quaternion.Euler((Mathf.PerlinNoise(_shakeSeed, t) - 0.5f) * 2f * amp,
                                       (Mathf.PerlinNoise(t, _shakeSeed) - 0.5f) * 2f * amp,
                                       (Mathf.PerlinNoise(t, t * 0.7f) - 0.5f) * amp);
            cam.transform.localRotation = _savedRot * off;
        }

        void EndCam(ScriptableRenderContext ctx, Camera cam)
        {
            if (!_rotSaved || cam != Camera.main) return;
            cam.transform.localRotation = _savedRot;
            _rotSaved = false;
        }

        // ---------- Look VHS al grabar ----------

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameManager.GameState.Playing || gm.Player == null || !gm.Player.Recording) return;
            if (Event.current.type != EventType.Repaint) return;
            if (_scan == null)
            {
                _scan = new Texture2D(1, 4, TextureFormat.RGBA32, false) { name = "S6_Scanlines", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                _scan.SetPixels(new[] { new Color(0, 0, 0, 0.28f), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.12f), new Color(0, 0, 0, 0f) });
                _scan.Apply();
            }
            GUI.depth = 5;
            float w = Screen.width, h = Screen.height;
            float lines = h / 3f;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), _scan, new Rect(0, 0, 1, lines / 4f));
            // Banda de "tracking" que baja despacio por la pantalla.
            float y = Mathf.Repeat(Time.time * 0.11f, 1.3f) * h - 0.15f * h;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.06f + 0.04f * Mathf.PerlinNoise(Time.time * 7f, 0f));
            GUI.DrawTexture(new Rect(0, y, w, h * 0.05f), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }

    /// <summary>Parpadeo temporal para lámparas normales (sin <see cref="FlickerLight"/>): deja la intensidad como estaba.</summary>
    public class ScareFlicker : MonoBehaviour
    {
        Light _light;
        float _base, _until;

        public void Scare(float seconds)
        {
            if (_light == null) { _light = GetComponent<Light>(); _base = _light.intensity; }
            if (Time.time >= _until) _base = _light.intensity;
            _until = Mathf.Max(_until, Time.time + seconds);
            enabled = true;
        }

        void Update()
        {
            if (_light == null) { enabled = false; return; }
            if (Time.time >= _until)
            {
                _light.intensity = _base;
                enabled = false;
                return;
            }
            _light.intensity = Random.value > 0.45f ? _base : _base * 0.08f;
        }
    }
}
