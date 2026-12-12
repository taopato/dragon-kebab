using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DragonKebab.EditorTools
{
    public static class Builds
    {
        private static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Artifacts"));

        [MenuItem("Ejderha/Build/Windows (test)")]
        public static void BuildWindows()
        {
            ProjectSetup.EnsureScene();
            Run(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Path.Combine(Root, "Windows", "DragonKebab.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
        }

        [MenuItem("Ejderha/Build/Android APK (test)")]
        public static void BuildAndroid()
        {
            ProjectSetup.EnsureScene();
            EditorUserBuildSettings.buildAppBundle = false;
            Run(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Path.Combine(Root, "Android", "DragonKebab-" + ProjectSetup.Version + "-arm64.apk"),
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
        }

        [MenuItem("Ejderha/Build/Android App Bundle")]
        public static void BuildAndroidBundle()
        {
            ProjectSetup.EnsureScene();
            bool previous = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = true;
                Run(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = Path.Combine(Root, "Android", "DragonKebab-" + ProjectSetup.Version + ".aab"),
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previous;
            }
        }

        // Exports the Xcode project; GitHub's macOS runner signs it and uploads to TestFlight.
        // Arguments: -iosBuildNumber N -appleTeamId T [-iosProfileId UUID]
        public static void ExportIos()
        {
            try
            {
                ProjectSetup.EnsureScene();
                string team = Arg("-appleTeamId");
                string number = Arg("-iosBuildNumber");
                string profile = Arg("-iosProfileId");
                if (string.IsNullOrWhiteSpace(team)) throw new Exception("-appleTeamId missing");
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, ProjectSetup.BundleId);
                PlayerSettings.bundleVersion = ProjectSetup.Version;
                PlayerSettings.iOS.buildNumber = string.IsNullOrWhiteSpace(number) ? "1" : number.Trim();
                PlayerSettings.iOS.appleDeveloperTeamID = team.Trim();
                bool manual = !string.IsNullOrWhiteSpace(profile);
                PlayerSettings.iOS.appleEnableAutomaticSigning = !manual;
                if (manual)
                {
                    PlayerSettings.iOS.iOSManualProvisioningProfileID = profile.Trim();
                    PlayerSettings.iOS.iOSManualProvisioningProfileType = ProvisioningProfileType.Distribution;
                }
                string path = Path.Combine(Root, "iOS", "DragonKebab");
                if (Directory.Exists(path)) Directory.Delete(path, true);
                Run(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = path,
                    target = BuildTarget.iOS,
                    options = BuildOptions.None
                });
            }
            catch (Exception e)
            {
                Debug.LogError("[iOS] " + e.Message);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        private static void Run(BuildPlayerOptions options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(options.locationPathName));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError("[Build] " + options.target + " failed: " + report.summary.result);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            Debug.Log("[Build] " + options.target + " ready: " + options.locationPathName);
        }

        private static string Arg(string flag)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
