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
                options = BuildOptions.Development
            });
        }

        [MenuItem("Ejderha/Build/Android App Bundle (test)")]
        public static void BuildAndroidBundle()
            => BuildAndroidBundle("-test", BuildOptions.Development);

        [MenuItem("Ejderha/Build/Android App Bundle (Play upload)")]
        public static void BuildAndroidStoreBundle()
            => BuildSignedAndroidBundle(false);

        [MenuItem("Ejderha/Build/Android App Bundle (closed testing)")]
        public static void BuildAndroidClosedTestBundle()
            => BuildSignedAndroidBundle(true);

        private static void BuildSignedAndroidBundle(bool closedTest)
        {
            string keystore = RequiredEnvironment("DK_ANDROID_UPLOAD_KEYSTORE");
            string storePassword = RequiredEnvironment("DK_ANDROID_UPLOAD_STORE_PASSWORD");
            string alias = RequiredEnvironment("DK_ANDROID_UPLOAD_ALIAS");
            string keyPassword = RequiredEnvironment("DK_ANDROID_UPLOAD_KEY_PASSWORD");
            if (!Path.IsPathFullyQualified(keystore) || !File.Exists(keystore))
                throw new BuildFailedException("The Android upload keystore must be an existing absolute path.");
            if (string.Equals(Path.GetFileName(keystore), "debug.keystore", StringComparison.OrdinalIgnoreCase)
                || string.Equals(alias, "androiddebugkey", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("A Play upload requires a release upload key.");

            bool previousCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string previousKeystore = PlayerSettings.Android.keystoreName;
            string previousStorePassword = PlayerSettings.Android.keystorePass;
            string previousAlias = PlayerSettings.Android.keyaliasName;
            string previousKeyPassword = PlayerSettings.Android.keyaliasPass;
            try
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystore;
                PlayerSettings.Android.keystorePass = storePassword;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = keyPassword;
                BuildAndroidBundle(closedTest ? "-closed-test" : "-play", BuildOptions.None, closedTest);
            }
            finally
            {
                PlayerSettings.Android.useCustomKeystore = previousCustomKeystore;
                PlayerSettings.Android.keystoreName = previousKeystore;
                PlayerSettings.Android.keystorePass = previousStorePassword;
                PlayerSettings.Android.keyaliasName = previousAlias;
                PlayerSettings.Android.keyaliasPass = previousKeyPassword;
            }
        }

        private static void BuildAndroidBundle(string suffix, BuildOptions options, bool closedTest = false)
        {
            ProjectSetup.EnsureScene();
            bool previous = EditorUserBuildSettings.buildAppBundle;
            int previousVersion = PlayerSettings.Android.bundleVersionCode;
            try
            {
                EditorUserBuildSettings.buildAppBundle = true;
                if (options == BuildOptions.None)
                    PlayerSettings.Android.bundleVersionCode = Math.Max(previousVersion, closedTest ? 3 : 4);
                Run(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.ScenePath },
                    locationPathName = Path.Combine(Root, "Android", "DragonKebab-" + ProjectSetup.Version + suffix + ".aab"),
                    target = BuildTarget.Android,
                    options = options,
                    extraScriptingDefines = closedTest ? new[] { "DK_CLOSED_TEST" } : Array.Empty<string>()
                });
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previous;
                PlayerSettings.Android.bundleVersionCode = previousVersion;
            }
        }

        private static string RequiredEnvironment(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new BuildFailedException("Missing Android signing environment variable " + name + ".");
            return value;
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
                throw new BuildFailedException("[Build] " + options.target + " failed: " + report.summary.result);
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
