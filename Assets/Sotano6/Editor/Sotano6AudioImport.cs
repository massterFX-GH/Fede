#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Sotano6.EditorTools
{
    /// <summary>
    /// Ajustes de importación para los audios de ElevenLabs en Resources/Sotano6/Audio:
    /// música y ambientes se leen en streaming (poca memoria), los efectos se descomprimen al cargar (sin retraso).
    /// </summary>
    public class Sotano6AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            string p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Sotano6/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            bool longClip = p.Contains("/musica/") || p.Contains("/ambientes/");
            var s = ai.defaultSampleSettings;
            if (longClip)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
                ai.loadInBackground = true;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
            }
            ai.defaultSampleSettings = s;
        }
    }
}
#endif
