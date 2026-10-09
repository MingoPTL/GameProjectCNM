using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class PrototypeSetup
    {
        [MenuItem("Forest Survival/Create Round 1 Scene")]
        public static void CreateScene()
        {
            const string path = "Assets/Scenes/ForestPrototype.unity";
            if (File.Exists(path))
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Forest Prototype").AddComponent<ForestRound>();
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = GameObject.Find("Forest Prototype");
            Debug.Log("Round 1 ready. Press Play. World geometry is generated at runtime.");
        }
    }
}
