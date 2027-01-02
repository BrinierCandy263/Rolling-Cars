using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>
/// SmallBuild // Menu commands that build the game as small as possible, without changing the pictures:
/// packs the game data, leaves out unused library code and the test tracks
/// </summary>
public static class SmallBuild
{
    private const string GameName = "RollingCars";
    private const string SteamAppIdFile = "steam_appid.txt";

    [MenuItem("Rolling Cars/Build small Mac game")]
    private static void BuildMacFromMenu()
    {
        string path = EditorUtility.SaveFilePanel("Build small Mac game", "", GameName, "app");
        if (path.Length > 0 && BuildMac(path)) EditorUtility.RevealInFinder(path);
    }

    [MenuItem("Rolling Cars/Build small Windows game")]
    private static void BuildWindowsFromMenu()
    {
        string folder = EditorUtility.SaveFolderPanel("Where to put the folder with the Windows game", "", "");
        if (folder.Length == 0) return;

        string gameFolder = Path.Combine(folder, GameName + "-Windows");
        if (BuildWindows(gameFolder)) EditorUtility.RevealInFinder(gameFolder);
    }

    /// <summary>
    /// For Macs with Apple chips
    /// </summary>
    public static bool BuildMac(string appPath)
    {
        UnityEditor.Build.OSArchitecture oldArchitecture = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
        try
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
            return Build(BuildTarget.StandaloneOSX, appPath);
        }
        finally
        {
            UnityEditor.OSXStandalone.UserBuildSettings.architecture = oldArchitecture;
        }
    }

    /// <summary>
    /// For 64 bit Windows, all files in the folder belong to the game
    /// </summary>
    public static bool BuildWindows(string gameFolder)
    {
        // On a Mac with an Apple chip Unity would choose ARM, and that does not run on usual PCs
        string oldArchitecture = EditorUserBuildSettings.GetPlatformSettings("Standalone", "Win64", "Architecture");
        try
        {
            EditorUserBuildSettings.SetPlatformSettings("Standalone", "Win64", "Architecture", "x64");
            if (!Build(BuildTarget.StandaloneWindows64, Path.Combine(gameFolder, GameName + ".exe"))) return false;
        }
        finally
        {
            EditorUserBuildSettings.SetPlatformSettings("Standalone", "Win64", "Architecture", oldArchitecture);
        }

        // Unity puts it there for debugging, players do not need it
        string debugFolder = Path.Combine(gameFolder, GameName + "_BackUpThisFolder_ButDontShipItWithYourGame");
        if (Directory.Exists(debugFolder)) Directory.Delete(debugFolder, true);
        return true;
    }

    private static bool Build(BuildTarget target, string path)
    {
        ManagedStrippingLevel oldStripping = PlayerSettings.GetManagedStrippingLevel(NamedBuildTarget.Standalone);
        try
        {
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled && !scene.path.Contains("Level_Test")).Select(scene => scene.path).ToArray(),
                locationPathName = path,
                targetGroup = BuildTargetGroup.Standalone,
                target = target,
                options = BuildOptions.CompressWithLz4HC
            });

            Debug.Log("Small build: " + report.summary.result);
            return report.summary.result == BuildResult.Succeeded;
        }
        finally
        {
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, oldStripping);
        }
    }

    /// <summary>
    /// Steam does not know the game yet, so every Windows build needs the test id next to it.
    /// Remove this and steam_appid.txt when the game gets its own page on Steam. The Mac game does it in SteamManager
    /// </summary>
    [PostProcessBuild]
    private static void AddSteamAppId(BuildTarget target, string path)
    {
        if (target != BuildTarget.StandaloneWindows64 && target != BuildTarget.StandaloneWindows) return;
        if (File.Exists(SteamAppIdFile)) File.Copy(SteamAppIdFile, Path.Combine(Path.GetDirectoryName(path), SteamAppIdFile), true);
    }
}
