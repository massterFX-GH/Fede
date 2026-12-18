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
            "Universal Render Pipeline/Unlit", // ojos de payaso y pantallas de cámaras (sin él, en web: shader nulo)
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

    /// <summary>Compila un APK de prueba para Android (Builds/Android/Sotano6.apk).</summary>
    public static class Sotano6AndroidBuild
    {
        const string GameScene = "Assets/Sotano6/Scenes/Sotano6.unity";

        [MenuItem("Sótano 6/Compilar para Android (APK de prueba)", priority = 40)]
        public static void BuildApk() => Build(runOnDevice: false);

        [MenuItem("Sótano 6/Compilar y abrir en el teléfono Android conectado", priority = 41)]
        public static void BuildAndRun() => Build(runOnDevice: true);

        public static bool Build(bool runOnDevice)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Sotano6] Falta el módulo Android Build Support: instálalo desde Unity Hub.");
                return false;
            }
            Sotano6ShaderIncluder.Ensure();

            string scene = System.IO.File.Exists(GameScene) ? GameScene : null;
            if (scene == null)
            {
                foreach (var s in EditorBuildSettings.scenes)
                    if (s.enabled) { scene = s.path; break; }
            }
            if (scene == null) scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogError("[Sotano6] Guarda la escena antes de compilar (menú Sótano 6 → Crear o abrir la escena de juego).");
                return false;
            }

            if (PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android).StartsWith("com.DefaultCompany"))
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.massterfx.sotano6");
            PlayerSettings.productName = "Sótano 6";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            System.IO.Directory.CreateDirectory("Builds/Android");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = "Builds/Android/Sotano6.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development | (runOnDevice ? BuildOptions.AutoRunPlayer : BuildOptions.None),
            };
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(options);
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log(ok
                ? $"[Sotano6] APK listo: {System.IO.Path.GetFullPath(options.locationPathName)} ({report.summary.totalSize / (1024 * 1024)} MB)"
                : $"[Sotano6] La compilación para Android falló: {report.summary.result} ({report.summary.totalErrors} errores)");
            return ok;
        }
    }

    /// <summary>
    /// Exporta el proyecto de Xcode para iPhone (Builds/iOS). Funciona también desde Windows:
    /// luego se copia la carpeta al Mac, se abre Unity-iPhone.xcodeproj en Xcode y se pulsa Run con el iPhone conectado.
    /// </summary>
    public static class Sotano6IosBuild
    {
        [MenuItem("Sótano 6/Exportar proyecto de Xcode (iPhone)", priority = 42)]
        public static void Export()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS, BuildTarget.iOS))
            {
                Debug.LogError("[Sotano6] Falta el módulo iOS Build Support: instálalo desde Unity Hub.");
                return;
            }
            Sotano6ShaderIncluder.Ensure();
            string scene = System.IO.File.Exists("Assets/Sotano6/Scenes/Sotano6.unity")
                ? "Assets/Sotano6/Scenes/Sotano6.unity"
                : UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var id = UnityEditor.Build.NamedBuildTarget.iOS;
            if (PlayerSettings.GetApplicationIdentifier(id).StartsWith("com.DefaultCompany"))
                PlayerSettings.SetApplicationIdentifier(id, "com.massterfx.sotano6");
            PlayerSettings.productName = "Sótano 6";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            System.IO.Directory.CreateDirectory("Builds/iOS");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scene },
                locationPathName = "Builds/iOS",
                target = BuildTarget.iOS,
                options = BuildOptions.Development,
            });
            Debug.Log(report.summary.result == BuildResult.Succeeded
                ? "[Sotano6] Proyecto de Xcode listo en " + System.IO.Path.GetFullPath("Builds/iOS") + ". Cópialo al Mac y ábrelo en Xcode."
                : "[Sotano6] La exportación para iPhone falló: " + report.summary.result);
        }
    }
}
