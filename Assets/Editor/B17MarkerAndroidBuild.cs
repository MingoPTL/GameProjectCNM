using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForestSurvival.Editor
{
    public static class B17MarkerAndroidBuild
    {
        const string ScenePath = "Assets/Scenes/B17CameraAR.unity";
        const string ApkPath = "Builds/Android/Bloodwood-B17-Camera-AR.apk";

        [MenuItem("Forest Survival/B-17/Build Camera Marker APK")]
        public static void Run()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch the active build profile to Android before building.");

            if (!File.Exists(ScenePath)) CreateScene();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));

            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            bool restoreXr = xr != null && xr.InitManagerOnStart;
            bool bundle = EditorUserBuildSettings.buildAppBundle;
            string name = PlayerSettings.productName;
            string package = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            int code = PlayerSettings.Android.bundleVersionCode;

            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.productName = "Bloodwood B-17 Camera";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bloodwoodsurvival.b17camera");
                PlayerSettings.Android.bundleVersionCode = 1;
                if (restoreXr)
                {
                    xr.InitManagerOnStart = false;
                    EditorUtility.SetDirty(xr);
                    AssetDatabase.SaveAssets();
                }

                var result = BuildPipeline.BuildPlayer(new[] { ScenePath }, ApkPath, BuildTarget.Android, BuildOptions.None);
                if (result.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"B-17 camera build failed with {result.summary.totalErrors} errors.");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.productName = name;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, package);
                PlayerSettings.Android.bundleVersionCode = code;
                if (restoreXr)
                {
                    xr.InitManagerOnStart = true;
                    EditorUtility.SetDirty(xr);
                    AssetDatabase.SaveAssets();
                }
            }
        }

        static void CreateScene()
        {
            var previous = SceneManager.GetActiveScene();
            bool additive = !string.IsNullOrEmpty(previous.path);
            if (!additive && previous.isDirty)
                throw new InvalidOperationException("Save the active scene before creating the camera demo scene.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                additive ? NewSceneMode.Additive : NewSceneMode.Single);
            try
            {
                SceneManager.SetActiveScene(scene);
                new GameObject("Camera marker viewer").AddComponent<B17MarkerViewer>();
                var light = new GameObject("Exhibit daylight").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
                light.intensity = 1.15f;
                light.shadows = LightShadows.None;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.63f, .66f, .66f);
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the B-17 camera scene.");
            }
            finally
            {
                if (additive)
                {
                    SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
