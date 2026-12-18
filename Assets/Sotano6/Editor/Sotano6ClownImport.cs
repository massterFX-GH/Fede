using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Sotano6.EditorTools
{
    /// <summary>
    /// Importación automática de los payasos con rig (Resources/Sotano6/Clowns/Rig/*.fbx):
    /// rig genérico (humanoide para Duffy y Beta), sin bailes largos que no se usan, y quieto/caminar/correr en bucle.
    /// Texturas de Clowns/Tex: *_n son normales y *_ms son datos (sin sRGB).
    /// </summary>
    public class Sotano6ClownImport : AssetPostprocessor
    {
        // 2: raíz horneada en la pose en los payasos Generic (fuerza reimportar).
        public override uint GetVersion() => 2;

        static bool IsRig(string path) => path.Replace('\\', '/').Contains("Sotano6/Clowns/Rig/");
        static bool IsClownTex(string path) => path.Replace('\\', '/').Contains("Sotano6/Clowns/Tex/");

        static readonly string[] Loops = { "idle", "walk", "run", "crawl", "standing", "looking", "crouch", "breath", "erratic" };
        // Rig humanoide: así Beta (The Clown, sin animaciones propias) puede usar las de Duffy.
        static readonly string[] Humanoid = { "Duffy", "Beta" };
        static readonly string[] Skip = { "thriller", "tempmotion" };

        void OnPreprocessModel()
        {
            if (!IsRig(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            mi.animationType = System.Array.IndexOf(Humanoid, file) >= 0
                ? ModelImporterAnimationType.Human
                : ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.importAnimation = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = false;
            mi.animationCompression = ModelImporterAnimationCompression.Optimal;
            mi.resampleCurves = true;
            // Sin nodo de raíz (no Hips): así la cadera conserva su movimiento en las tomas.
            if (mi.animationType == ModelImporterAnimationType.Generic) mi.motionNodeName = "";
        }

        void OnPreprocessAnimation()
        {
            if (!IsRig(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            var src = mi.importedTakeInfos;
            if (src == null || src.Length == 0) return;
            bool humanoid = mi.animationType == ModelImporterAnimationType.Human;
            var clips = new List<ModelImporterClipAnimation>();
            foreach (var take in src)
            {
                string n = take.name.ToLowerInvariant();
                bool skip = n == "ref" || n.EndsWith("|ref");
                foreach (var s in Skip) if (n.Contains(s)) skip = true;
                if (skip) continue;
                var c = new ModelImporterClipAnimation
                {
                    name = take.name,
                    takeName = take.name,
                    firstFrame = (float)(take.startTime * take.sampleRate),
                    lastFrame = (float)(take.stopTime * take.sampleRate),
                };
                foreach (var l in Loops) if (n.Contains(l)) c.loopTime = true;
                c.lockRootRotation = false;
                if (humanoid)
                {
                    // Altura del cuerpo según los pies, no la original del archivo: Duffy trae la cadera a 10 m
                    // con escala rara y, al pasar la animación a otro modelo (Beta), quedaba flotando en el cielo.
                    c.keepOriginalPositionY = false;
                    c.heightFromFeet = true;
                    c.lockRootHeightY = true;
                }
                else
                {
                    // Generic (payasos finales): todo el movimiento de la raíz va "horneado" en la pose, tal cual en Blender.
                    // Sin esto Unity le quitaba a la cadera la bajada y el giro, y Mini Mini casi no se agachaba (18 dic).
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                }
                clips.Add(c);
            }
            if (clips.Count > 0) mi.clipAnimations = clips.ToArray();
        }

        void OnPreprocessTexture()
        {
            if (!IsClownTex(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool normal = n.EndsWith("_n");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal && !n.EndsWith("_ms");
            // Las de Beta (The Clown, _4_/_5_MIGK*) vienen con UV en otra casilla (u -16..-15, v 16..17):
            // con Clamp todo el modelo salía de un solo color y el pelo transparente. Necesitan Repeat.
            ti.wrapMode = n.Contains("MIGK") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 2;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Compressed;
            foreach (var platform in new[] { "Android", "iPhone", "WebGL" })
            {
                var s = ti.GetPlatformTextureSettings(platform);
                s.overridden = true;
                s.maxTextureSize = 1024;
                if (platform != "WebGL") s.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(s);
            }
        }
    }
}
