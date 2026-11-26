using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace ForestSurvival.Editor
{
    public static class B17AndroidBuild
    {
        const string ArScene = "Assets/Scenes/B17AR.unity";
        const string ApkPath = "Builds/Android/Bloodwood-B17-AR.apk";

        [MenuItem("Forest Survival/B-17/Build AR Demo APK")]
        public static void Run()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch the active build profile to Android before building the AR demo.");

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            bool buildAppBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                // The demo opens the viewer immediately. The original gameplay scenes are still available.
                string[] scenes = new[] { ArScene }.Concat(EditorBuildSettings.scenes
                    .Where(scene => scene.enabled && scene.path != ArScene).Select(scene => scene.path)).ToArray();
                var report = BuildPipeline.BuildPlayer(scenes, ApkPath, BuildTarget.Android, BuildOptions.None);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"B-17 Android build {report.summary.result} ({report.summary.totalErrors} errors).");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = buildAppBundle;
            }
        }
    }
}
