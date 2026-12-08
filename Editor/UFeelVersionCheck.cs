using System.IO;
using UFeel;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
internal static class UFeelVersionCheck
{
    static UFeelVersionCheck()
    {
        string file = Path.Combine(UFeelPackagePaths.PackageRoot, "UFEEL_VERSION");
        string pinned = File.Exists(file) ? File.ReadAllText(file).Trim() : "missing";
        if (pinned != NativeVersion.Required)
        {
            Debug.LogError(
                $"The UFeel package is pinned to {pinned} (UFEEL_VERSION) but holds the C# adapter of UFeel {NativeVersion.Required}: " +
                "run Tools~/update-ufeel.sh.");
        }
    }
}
