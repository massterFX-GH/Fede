using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Sotano6.EditorTools
{
    /// <summary>
    /// Ajustes automáticos de importación de las texturas del juego:
    /// los archivos *_n son mapas de normales, todo repite sin costura y en el teléfono se bajan a 512 px.
    /// </summary>
    public class Sotano6TextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Sotano6/Textures/")) return;
            var ti = (TextureImporter)assetImporter;
            bool normal = System.IO.Path.GetFileNameWithoutExtension(assetPath).EndsWith("_n");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;

            foreach (var platform in new[] { "Android", "iPhone" })
            {
                var s = ti.GetPlatformTextureSettings(platform);
                s.overridden = true;
                s.maxTextureSize = 512;
                s.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(s);
            }
        }
    }

    /// <summary>
    /// El juego crea materiales por código con Shader.Find: antes de compilar, se asegura de que esos shaders
    /// vayan en la compilación (Project Settings → Graphics → Always Included Shaders).
    /// </summary>
    public class Sotano6ShaderIncluder : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        static readonly string[] Needed =
        {
            "Universal Render Pipeline/Lit",
            "Universal Render Pipeline/Particles/Unlit",
        };

        public void OnPreprocessBuild(BuildReport report) => Ensure();

        [MenuItem("Sótano 6/Incluir shaders del juego en la compilación", priority = 20)]
        public static void Ensure()
        {
            var settings = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (settings == null) return;
            var so = new SerializedObject(settings);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list == null) return;
            bool changed = false;
            foreach (var name in Needed)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) present = true;
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
                changed = true;
            }
            if (changed)
            {
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[Sotano6] Shaders del juego añadidos a Always Included Shaders.");
            }
        }
    }
}
