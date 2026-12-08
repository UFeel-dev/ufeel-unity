using System;
using System.Linq;
using UFeel;
using UnityEditor;

internal sealed class UFeelPluginImporter : AssetPostprocessor
{
    private const string PackagePath = "Packages/" + UFeelPackagePaths.PackageName + "/";
    private const string LinuxRoot = PackagePath + UFeelPackagePaths.LinuxNativeFolder + "/";
    private const string WindowsRoot = PackagePath + UFeelPackagePaths.WindowsNativeFolder + "/";
    private const string LinuxWrapper = LinuxRoot + "libufeel_wrapper.so";
    private const string WindowsWrapper = WindowsRoot + "ufeel_wrapper.dll";

    [MenuItem("Tools/UFeel/Configure Native Plugins")]
    internal static void ConfigureNativePlugins()
    {
        foreach (PluginImporter plugin in PluginImporter.GetAllImporters())
        {
            string path = plugin.assetPath;
            if (path.StartsWith(LinuxRoot, StringComparison.Ordinal))
                Configure(plugin, BuildTarget.StandaloneLinux64, "Linux", isWrapper: path == LinuxWrapper, inPlayer: path == LinuxWrapper);
            else if (path.StartsWith(WindowsRoot, StringComparison.Ordinal))
                Configure(plugin, BuildTarget.StandaloneWindows64, "Windows", isWrapper: path == WindowsWrapper, inPlayer: true);
        }
    }

    // Linux players load the dependencies from dependencies/ next to the wrapper (RUNPATH), copied after the build.
    // Windows players need them next to the wrapper in the player plugins.
    private static void Configure(PluginImporter plugin, BuildTarget target, string editorOs, bool isWrapper, bool inPlayer)
    {
        BuildTarget other = target == BuildTarget.StandaloneLinux64 ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneLinux64;
        if (!plugin.GetCompatibleWithAnyPlatform() &&
            plugin.GetCompatibleWithEditor() == isWrapper &&
            plugin.GetCompatibleWithPlatform(target) == inPlayer &&
            !plugin.GetCompatibleWithPlatform(other))
        {
            return;
        }

        plugin.SetCompatibleWithAnyPlatform(false);
        plugin.SetCompatibleWithEditor(isWrapper);
        plugin.SetCompatibleWithPlatform(target, inPlayer);
        plugin.SetCompatibleWithPlatform(other, false);
        plugin.SetEditorData("OS", editorOs);
        plugin.SetEditorData("CPU", "x86_64");
        if (inPlayer)
            plugin.SetPlatformData(target, "CPU", "x86_64");

        plugin.SaveAndReimport();
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (imported.Any(path => path.StartsWith(LinuxRoot, StringComparison.Ordinal) || path.StartsWith(WindowsRoot, StringComparison.Ordinal)))
            EditorApplication.delayCall += ConfigureNativePlugins;
    }
}
