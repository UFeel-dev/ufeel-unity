using System.IO;
using System.Linq;
using UFeel;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

internal sealed class UFeelBuildPostprocessor : IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPostprocessBuild(BuildReport report)
    {
        string nativeFolder;
        string wrapperFile;
        switch (report.summary.platform)
        {
            case BuildTarget.StandaloneLinux64:
                nativeFolder = UFeelPackagePaths.LinuxNativeFolder;
                wrapperFile = "libufeel_wrapper.so";
                break;
            case BuildTarget.StandaloneWindows64:
                nativeFolder = UFeelPackagePaths.WindowsNativeFolder;
                wrapperFile = "ufeel_wrapper.dll";
                break;
            default:
                UnityEngine.Debug.LogWarning(
                    $"UFeel was left out of the {report.summary.platform} build. " +
                    "UFeel supports only Linux and Windows on x86_64.");
                return;
        }

        string source = Path.Combine(UFeelPackagePaths.PackageRoot, nativeFolder);
        string output = report.summary.outputPath;
        string dataDirectory = Path.Combine(
            Path.GetDirectoryName(output) ?? string.Empty,
            Path.GetFileNameWithoutExtension(output) + "_Data");

        string wrapper = Directory
            .GetFiles(Path.Combine(dataDirectory, "Plugins"), wrapperFile, SearchOption.AllDirectories)
            .FirstOrDefault()
            ?? throw new BuildFailedException($"{wrapperFile} is missing from the player plugins.");

        if (report.summary.platform == BuildTarget.StandaloneLinux64)
        {
            CopyDirectory(
                Path.Combine(source, "dependencies"),
                Path.Combine(Path.GetDirectoryName(wrapper), "dependencies"));
        }

        string player = Path.Combine(dataDirectory, "StreamingAssets", UFeelPackagePaths.PlayerFolder);
        Directory.CreateDirectory(player);
        CopyDirectory(Path.Combine(source, "models"), Path.Combine(player, "models"));
        CopyDirectory(Path.Combine(source, "licenses"), Path.Combine(player, "licenses"));
        foreach (string notice in new[] { "LICENSE", "THIRD_PARTY_NOTICES.md" })
        {
            string file = Path.Combine(source, notice);
            if (File.Exists(file))
                File.Copy(file, Path.Combine(player, notice), true);
        }
    }

    private static void CopyDirectory(string source, string destination)
    {
        if (!Directory.Exists(source))
            return;

        foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            if (file.EndsWith(".meta", System.StringComparison.Ordinal))
                continue;

            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.Copy(file, target, true);
        }
    }
}
