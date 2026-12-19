using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Sotano6.Core
{
    public enum QualityLevel { Low = 0, Medium = 1, High = 2, Ultra = 3 }

    /// <summary>
    /// Calidad gráfica elegible en Opciones (pedido del usuario, 19 dic): Baja para equipos limitados y hasta Ultra.
    /// Cambia la resolución interna, la distancia de sombras, cuántas luces alumbran a la vez, el detalle de las
    /// texturas (materiales), el suavizado de bordes y qué efectos de pantalla se usan. La primera vez se elige sola
    /// según el equipo. <see cref="HorrorPostFX"/> lee de aquí qué efectos prender.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class GameQuality
    {
        static UniversalRenderPipelineAsset _asset;
        static bool _read;
        static float _baseShadowDistance;
        static int _baseLights;
        static int _baseMsaa;
        static int _baseCascades, _baseMainShadowRes, _baseAddShadowRes;
        static int _applied = -1;

        /// <summary>Sube cada vez que se aplica una calidad: quien dependa de ella vuelve a leerla.</summary>
        public static int Version { get; private set; }

        public static QualityLevel Level => GameOptions.Quality;

        /// <summary>Calidad recomendada para este equipo (la que se usa hasta que el jugador elige otra).</summary>
        public static QualityLevel Recommended
        {
            get
            {
                bool web = Application.platform == RuntimePlatform.WebGLPlayer;
                if (Application.isMobilePlatform)
                {
                    // En el navegador del teléfono no se sabe bien cuánta memoria hay: mejor empezar ligero.
                    if (web) return QualityLevel.Low;
                    return SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500 ? QualityLevel.Low : QualityLevel.Medium;
                }
                if (web) return QualityLevel.Medium;
                if (SystemInfo.graphicsMemorySize > 0 && SystemInfo.graphicsMemorySize < 1500) return QualityLevel.Medium;
                return QualityLevel.High;
            }
        }

        // ---------- Lo que usan los efectos de pantalla ----------

        public static bool Chromatic => Level >= QualityLevel.Medium && !Application.isMobilePlatform;
        public static bool BloomHighQuality => Level >= QualityLevel.High;
        public static int DustParticles => Level == QualityLevel.Low ? 30 : Level == QualityLevel.Medium ? 80 : Level == QualityLevel.High ? 180 : 260;
        public static float DustRate => DustParticles / 7.5f;
        public static MotionBlurQuality MotionBlurQuality =>
            Level <= QualityLevel.Medium ? MotionBlurQuality.Low : Level == QualityLevel.High ? MotionBlurQuality.Medium : MotionBlurQuality.High;

        /// <summary>Cuadros por segundo que se piden. En el navegador se deja que él marque el ritmo.</summary>
        public static int TargetFrameRate
        {
            get
            {
                if (Application.platform == RuntimePlatform.WebGLPlayer) return -1;
                if (Application.isMobilePlatform) return Level <= QualityLevel.Medium ? 30 : 60;
                return Level == QualityLevel.Ultra ? 120 : 60;
            }
        }

        /// <summary>Aplica la calidad elegida. Es barato llamarlo de más: solo trabaja si cambió.</summary>
        public static void Apply(bool force = false)
        {
            int level = (int)Level;
            if (!force && level == _applied) { KeepFrameRate(); return; }
            _applied = level;
            Version++;
            var q = (QualityLevel)level;

            // Materiales: resolución de texturas y filtrado.
            QualitySettings.globalTextureMipmapLimit = q == QualityLevel.Low ? 1 : 0;
            // Alta y Ultra: filtrado anisótropo forzado en todo (pisos y paredes nítidos al verlos de lado; casi gratis en PC).
            QualitySettings.anisotropicFiltering = q == QualityLevel.Low ? AnisotropicFiltering.Disable
                                                 : q == QualityLevel.Medium ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;
            QualitySettings.skinWeights = q == QualityLevel.Low ? SkinWeights.TwoBones : SkinWeights.FourBones;
            QualitySettings.lodBias = q == QualityLevel.Low ? 0.7f : q == QualityLevel.Medium ? 1f : 1.5f;
            QualitySettings.realtimeReflectionProbes = q >= QualityLevel.High;
            QualitySettings.vSyncCount = 0;
            KeepFrameRate();

            var asset = PipelineAsset();
            if (asset != null)
            {
                asset.renderScale = q == QualityLevel.Low ? 0.7f : q == QualityLevel.Medium ? 0.85f : 1f;
                asset.shadowDistance = q == QualityLevel.Low ? Mathf.Min(_baseShadowDistance, 12f)
                                     : q == QualityLevel.Medium ? Mathf.Min(_baseShadowDistance, 22f)
                                     : q == QualityLevel.High ? _baseShadowDistance
                                     : Mathf.Max(_baseShadowDistance, 45f);
                asset.maxAdditionalLightsCount = q == QualityLevel.Low ? Mathf.Min(_baseLights, 2)
                                               : q == QualityLevel.Medium ? Mathf.Min(_baseLights, 4)
                                               : _baseLights;
                // MSAA x4 solo en Ultra y fuera del teléfono; en lo demás, lo que traiga el proyecto.
                asset.msaaSampleCount = q == QualityLevel.Ultra && !Application.isMobilePlatform ? Mathf.Max(_baseMsaa, 4) : _baseMsaa;
                // Sombras (la de la linterna es la que más se ve): mapa más chico y menos cascadas en Baja/Media,
                // el doble de resolución en Ultra. Nunca más de lo que trae el asset salvo en Ultra.
                asset.shadowCascadeCount = q == QualityLevel.Low ? 1 : q == QualityLevel.Medium ? Mathf.Min(_baseCascades, 2) : _baseCascades;
                asset.mainLightShadowmapResolution = q == QualityLevel.Low ? Mathf.Min(_baseMainShadowRes, 1024) : _baseMainShadowRes;
                asset.additionalLightsShadowmapResolution = q == QualityLevel.Low ? Mathf.Min(_baseAddShadowRes, 512)
                                                          : q == QualityLevel.Medium ? Mathf.Min(_baseAddShadowRes, 1024)
                                                          : q == QualityLevel.High ? _baseAddShadowRes
                                                          : Application.isMobilePlatform ? _baseAddShadowRes : Mathf.Max(_baseAddShadowRes, 4096);
            }
            ApplyToCamera(Camera.main);
            Debug.Log($"[Sotano6] Calidad: {q} (escala {(asset != null ? asset.renderScale : 1f):0.00}, texturas {(q == QualityLevel.Low ? "1/2" : "completas")}).");
        }

        /// <summary>Suavizado de bordes de la cámara del jugador según la calidad.</summary>
        public static void ApplyToCamera(Camera cam)
        {
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) return;
            var q = Level;
            data.antialiasing = q == QualityLevel.Low ? AntialiasingMode.None
                              : q == QualityLevel.Medium ? AntialiasingMode.FastApproximateAntialiasing
                              : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = q == QualityLevel.Ultra ? AntialiasingQuality.High : AntialiasingQuality.Medium;
            // Baja y Media dibujan con el renderer ligero (sin oclusión ambiental SSAO, que vuelve a dibujar toda la
            // escena para sacar profundidad y normales). Alta y Ultra usan el completo.
            int wanted = q <= QualityLevel.Medium && HasLightRenderer ? LightRendererIndex : -1;
            if (wanted != _cameraRenderer || cam != _rendererCam)
            {
                data.SetRenderer(wanted);
                _cameraRenderer = wanted;
                _rendererCam = cam;
            }
        }

        // Índice del renderer ligero (PC_Renderer_Ligero) en la lista del asset de URP. -1 = el de siempre.
        const int LightRendererIndex = 1;
        static int _cameraRenderer = int.MinValue;
        static Camera _rendererCam;

        static bool HasLightRenderer
        {
            get
            {
                var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                return a != null && a.rendererDataList.Length > LightRendererIndex && a.rendererDataList[LightRendererIndex] != null;
            }
        }

        /// <summary>Cámaras secundarias (pantallas de vigilancia): siempre con el renderer ligero si existe.</summary>
        public static void UseLightRenderer(Camera cam)
        {
            if (cam == null || !HasLightRenderer) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.SetRenderer(LightRendererIndex);
        }

        static void KeepFrameRate()
        {
            int fps = TargetFrameRate;
            if (Application.targetFrameRate != fps) Application.targetFrameRate = fps;
        }

        /// <summary>
        /// El asset de URP en uso. En el editor se trabaja sobre una copia para no ensuciar el asset del proyecto;
        /// en el juego compilado los cambios viven solo en memoria.
        /// </summary>
        static UniversalRenderPipelineAsset PipelineAsset()
        {
            if (_asset != null) return _asset;
            var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (current == null) return null;
            if (!_read)
            {
                _read = true;
                _baseShadowDistance = current.shadowDistance;
                _baseLights = current.maxAdditionalLightsCount;
                _baseMsaa = Mathf.Max(1, current.msaaSampleCount);
                _baseCascades = current.shadowCascadeCount;
                _baseMainShadowRes = current.mainLightShadowmapResolution;
                _baseAddShadowRes = current.additionalLightsShadowmapResolution;
            }
#if UNITY_EDITOR
            _asset = Object.Instantiate(current);
            _asset.name = current.name + " (Sotano6, copia)";
            QualitySettings.renderPipeline = _asset;
#else
            _asset = current;
#endif
            return _asset;
        }
    }
}
