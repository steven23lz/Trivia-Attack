using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>
    /// Tools > TriviaAttack > Build: the player settings every build shares (name, version, icon, landscape only)
    /// and the builds, into Builds/ (ignored by version control):
    /// Windows: Builds/Windows/TriviaAttack.exe (x64, Mono), zipped as Builds/TriviaAttack-&lt;version&gt;-Windows.zip.
    /// Android: Builds/TriviaAttack-&lt;version&gt;.apk (IL2CPP, ARM64 + ARMv7 for older phones, debug-signed for
    /// installing directly; the Play Store needs an .aab signed with your own key). Unity imports the assets for
    /// Android the first time, which takes a while.
    /// </summary>
    public static class BuildMenu
    {
        public const string ProductName = "Trivia Attack";
        // 1.1: Worlds 4 and 5, world graduations, Honours; 1.2: Mapmoth, Grade Reaper, badge art; 1.3: How to Play,
        // 216 more hard questions, the title-screen backdrop, the Grade Reaper's lair.
        public const string Version = "1.3.0";
        const int AndroidVersionCode = 4;   // raise by one for every Android release
        const string AndroidId = "com.triviaattack.game";   // can't change once published on the Play Store
        const string IconPath = "Assets/TriviaAttack/Icon/app_icon.png";   // made by Docs/make_app_icon.py
        const string BuildsFolder = "Builds";

        [MenuItem("Tools/TriviaAttack/Build/Windows")]
        internal static void BuildWindows()
        {
            string folder = Path.Combine(BuildsFolder, "Windows");
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            if (!Build(BuildTarget.StandaloneWindows64, Path.Combine(folder, "TriviaAttack.exe"))) return;

            // Debug symbols for Burst stay out of the zip ("DoNotShip").
            foreach (var extra in Directory.GetDirectories(folder, "*DoNotShip"))
                Directory.Delete(extra, recursive: true);
            string zip = Path.Combine(BuildsFolder, $"TriviaAttack-{Version}-Windows.zip");
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(folder, zip);
            Debug.Log($"BuildMenu: zipped {zip} ({new FileInfo(zip).Length / (1024f * 1024f):0.0} MB)");
        }

        [MenuItem("Tools/TriviaAttack/Build/Android APK")]
        internal static void BuildAndroid()
        {
            var previous = EditorUserBuildSettings.activeBuildTarget;
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, Path.Combine(BuildsFolder, $"TriviaAttack-{Version}.apk"));
            // The build leaves the Editor on Android; go back to where it was (Windows), as the Editor is used there.
            if (previous != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previous), previous);
        }

        /// <summary>
        /// Web: Builds/Web (index.html and Build/), zipped as Builds/TriviaAttack-&lt;version&gt;-Web.zip with index.html
        /// at its root, ready for itch.io. Gzip with the decompression fallback, so it runs on any host, even one
        /// that doesn't send gzip headers. It must be served over http(s), not opened as a file.
        /// </summary>
        [MenuItem("Tools/TriviaAttack/Build/Web")]
        internal static void BuildWeb()
        {
            var previous = EditorUserBuildSettings.activeBuildTarget;
            string folder = Path.Combine(BuildsFolder, "Web");
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 960;   // 16:9, like the game
            PlayerSettings.defaultWebScreenHeight = 540;
            if (Build(BuildTarget.WebGL, folder))
            {
                string zip = Path.Combine(BuildsFolder, $"TriviaAttack-{Version}-Web.zip");
                if (File.Exists(zip)) File.Delete(zip);
                ZipFile.CreateFromDirectory(folder, zip);
                Debug.Log($"BuildMenu: zipped {zip} ({new FileInfo(zip).Length / (1024f * 1024f):0.0} MB)");
            }
            if (previous != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previous), previous);
        }

        [MenuItem("Tools/TriviaAttack/Build/Apply Player Settings")]
        internal static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;

            // Landscape only: the game is a fixed 16:9 screen.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Desktop: full screen, or a resizable 1280x720 window after Settings > Full Screen Off.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
            PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            if (importer != null && importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);   // the default icon
            AssetDatabase.SaveAssets();
        }

        static bool Build(BuildTarget target, string path)
        {
            ApplyPlayerSettings();
            // Only the game's scenes (the build list also has the project template's SampleScene).
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && s.path.StartsWith("Assets/TriviaAttack/"))
                .Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                locationPathName = path,
                options = BuildOptions.None,
            });
            var summary = report.summary;
            // A platform module installed while the Editor was open can report success without writing anything
            // (its build step loads at startup), so the output has to exist too.
            bool written = File.Exists(path) || Directory.Exists(path);
            string result = summary.result == BuildResult.Succeeded && !written ? "Failed (nothing written; restart the Editor?)" : summary.result.ToString();
            Debug.Log($"BuildMenu: {target} build {result}: {path}, {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{summary.totalTime.TotalMinutes:0.0} min, {summary.totalErrors} errors, scenes: {string.Join(", ", scenes)}");
            return summary.result == BuildResult.Succeeded && written;
        }
    }
}
