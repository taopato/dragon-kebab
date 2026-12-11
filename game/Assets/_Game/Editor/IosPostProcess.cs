#if UNITY_IOS
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace DragonKebab.EditorTools
{
    // Info.plist entries App Store Connect expects, the AdMob app ID (the SDK crashes at launch without it)
    // and localisation folders so iOS shows the Turkish / English app name.
    public static class IosPostProcess
    {
        [PostProcessBuild(900)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string plistPath = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            var root = plist.root;
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetBoolean("UIRequiresFullScreen", true);
            string settings = Path.Combine(UnityEngine.Application.dataPath, "GoogleMobileAds", "Resources", "GoogleMobileAdsSettings.asset");
            if (File.Exists(settings))
            {
                Match appId = Regex.Match(File.ReadAllText(settings), @"(?m)^\s*adMobIOSAppId:\s*(ca-app-pub-\d+~\d+)\s*$");
                if (!appId.Success) throw new System.InvalidOperationException("Set the iOS AdMob app ID in GoogleMobileAdsSettings before exporting iOS.");
                root.SetString("GADApplicationIdentifier", appId.Groups[1].Value);
            }
            root.SetString("CFBundleDevelopmentRegion", "en");
            var languages = root.CreateArray("CFBundleLocalizations");
            languages.AddString("en");
            languages.AddString("tr");
            plist.WriteToFile(plistPath);

            WriteStrings(path, "tr.lproj", "Ejderha Kebapçısı");
            WriteStrings(path, "en.lproj", "Dragon Kebab");
            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(projectPath);
            foreach (var folder in new[] { "tr.lproj", "en.lproj" })
                if (!project.ContainsFileByProjectPath(folder))
                    project.AddFileToBuild(project.GetUnityMainTargetGuid(), project.AddFolderReference(folder, folder));
            project.WriteToFile(projectPath);
        }

        private static void WriteStrings(string path, string folder, string name)
        {
            string dir = Path.Combine(path, folder);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "InfoPlist.strings"), "\"CFBundleDisplayName\" = \"" + name + "\";\n");
        }
    }
}
#endif
