using System.Collections.Generic;
using System.Linq;
using Sotano6.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sotano6.EditorTools
{
    /// <summary>Menú "Sótano 6" en la barra de Unity.</summary>
    public static class Sotano6Menu
    {
        const string ScenePath = "Assets/Sotano6/Scenes/Sotano6.unity";

        [MenuItem("Sótano 6/Crear o abrir la escena de juego", priority = 0)]
        public static void CreateOrOpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (System.IO.File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            System.IO.Directory.CreateDirectory("Assets/Sotano6/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Sin luz direccional: el juego es oscuro.
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) Object.DestroyImmediate(light.gameObject);

            new GameObject("Sotano6_Juego").AddComponent<GameManager>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Debug.Log("[Sotano6] Escena creada en " + ScenePath + ". Pulsa Play para probar.");
        }

        static void AddSceneToBuild(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
