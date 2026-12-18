#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Sotano6.EditorTools
{
    /// <summary>
    /// Versión web más ligera (pedido 18 dic: pesaba 103 MB). Solo toca los ajustes de la plataforma WebGL,
    /// así que la versión de PC se queda igual:
    /// - Texturas de Assets/Sotano6: tope de 1024 px (normales 512) y compresión "crunch" (baja mucho la descarga).
    ///   El arte de la interfaz (carpetas UI/HUD) no se toca para que las letras se sigan leyendo.
    /// - Audio de Assets/Sotano6: calidad algo menor en web (música y ambientes 0.35, efectos 0.5).
    /// Corre después de los demás ajustes de importación (orden alto) y solo baja tamaños, nunca los sube.
    /// </summary>
    public class Sotano6WebSlim : AssetPostprocessor
    {
        const string Platform = "WebGL";
        const int Version = 1;

        public override uint GetVersion() => Version;
        public override int GetPostprocessOrder() => 1000;

        static bool Ours(string path)
        {
            path = path.Replace('\\', '/');
            return path.StartsWith("Assets/Sotano6/");
        }

        static bool IsUi(string path)
        {
            string p = path.Replace('\\', '/').ToLowerInvariant();
            return p.Contains("/ui/") || p.Contains("/hud") || p.Contains("hudart");
        }

        void OnPreprocessTexture()
        {
            if (!Ours(assetPath) || IsUi(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            if (ti.textureType == TextureImporterType.Sprite || ti.textureType == TextureImporterType.GUI) return;
            bool normal = ti.textureType == TextureImporterType.NormalMap;
            int cap = normal ? 512 : 1024;

            var s = ti.GetPlatformTextureSettings(Platform);
            int current = s.overridden ? s.maxTextureSize : ti.maxTextureSize;
            if (!s.overridden)
            {
                s.overridden = true;
                s.format = TextureImporterFormat.Automatic;
                s.textureCompression = TextureImporterCompression.Compressed;
            }
            s.maxTextureSize = Mathf.Min(current, cap);
            s.crunchedCompression = true;
            s.compressionQuality = 50;
            ti.SetPlatformTextureSettings(s);
        }

        void OnPreprocessAudio()
        {
            if (!Ours(assetPath)) return;
            var ai = (AudioImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');
            bool longClip = p.Contains("/musica/") || p.Contains("/ambientes/");
            var s = ai.ContainsSampleSettingsOverride(Platform) ? ai.GetOverrideSampleSettings(Platform) : ai.defaultSampleSettings;
            s.quality = Mathf.Min(s.quality, longClip ? 0.35f : 0.5f);
            ai.SetOverrideSampleSettings(Platform, s);
        }

        [MenuItem("Sótano 6/Web: volver a aplicar ajustes ligeros", priority = 40)]
        static void Reapply()
        {
            AssetDatabase.ImportAsset("Assets/Sotano6", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[Sotano6] Ajustes ligeros de WebGL aplicados a Assets/Sotano6.");
        }
    }
}
#endif
