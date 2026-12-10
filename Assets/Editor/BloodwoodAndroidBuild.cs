using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine;

namespace ForestSurvival.Editor
{
    public static class BloodwoodAndroidBuild
    {
        const string Output = "Builds/Android/Bloodwood-Survival.apk";

        [MenuItem("Forest Survival/Build Bloodwood Android APK")]
        public static void Run()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Switch the active build profile to Android before building Bloodwood.");

            var android = NamedBuildTarget.Android;
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            bool restoreXr = xr != null && xr.InitManagerOnStart;
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousInternet = PlayerSettings.Android.forceInternetPermission;
            string previousName = PlayerSettings.productName;
            string previousId = PlayerSettings.GetApplicationIdentifier(android);
            string previousVersion = PlayerSettings.bundleVersion;
            int previousVersionCode = PlayerSettings.Android.bundleVersionCode;
            UIOrientation previousOrientation = PlayerSettings.defaultInterfaceOrientation;
            var previousEntry = PlayerSettings.Android.applicationEntry;
            bool previousFramePacing = PlayerSettings.Android.optimizedFramePacing;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Output));
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.forceInternetPermission = true;
                PlayerSettings.productName = "Bloodwood Survival";
                PlayerSettings.SetApplicationIdentifier(android, "com.bloodwoodsurvival.mobile");
                PlayerSettings.bundleVersion = "1.0.8";
                PlayerSettings.Android.bundleVersionCode = 10;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
                PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
                PlayerSettings.Android.optimizedFramePacing = false;
                if (restoreXr)
                {
                    xr.InitManagerOnStart = false;
                    EditorUtility.SetDirty(xr);
                    AssetDatabase.SaveAssets();
                }

                var scenes = new[] { "Assets/Scenes/ForestPrototype.unity", "Assets/Scenes/B17CameraAR.unity" };
                var report = BuildPipeline.BuildPlayer(scenes, Output, BuildTarget.Android, BuildOptions.None);
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException($"Android build {report.summary.result} ({report.summary.totalErrors} errors).");
                Debug.Log($"Bloodwood Android APK: {Path.GetFullPath(Output)} ({new FileInfo(Output).Length:N0} bytes)");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                PlayerSettings.Android.forceInternetPermission = previousInternet;
                PlayerSettings.productName = previousName;
                PlayerSettings.SetApplicationIdentifier(android, previousId);
                PlayerSettings.bundleVersion = previousVersion;
                PlayerSettings.Android.bundleVersionCode = previousVersionCode;
                PlayerSettings.defaultInterfaceOrientation = previousOrientation;
                PlayerSettings.Android.applicationEntry = previousEntry;
                PlayerSettings.Android.optimizedFramePacing = previousFramePacing;
                if (restoreXr)
                {
                    xr.InitManagerOnStart = true;
                    EditorUtility.SetDirty(xr);
                    AssetDatabase.SaveAssets();
                }
            }
        }
    }
}
