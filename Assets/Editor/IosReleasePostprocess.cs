#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// Keep release metadata on every Unity export, rather than hand-editing Xcode.
public static class IosReleasePostprocess
{
    [PostProcessBuild(100)]
    public static void Configure(BuildTarget target, string output)
    {
        if (target != BuildTarget.iOS) return;
        string path = Path.Combine(output, "Info.plist");
        var info = new PlistDocument();
        info.ReadFromFile(path);
        // This offline game does not implement or bundle non-exempt encryption.
        info.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        info.WriteToFile(path);
    }
}
#endif
