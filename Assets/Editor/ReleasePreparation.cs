using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit request files allow release work in the already-open Unity editor.
[InitializeOnLoad]
public static class ReleasePreparation
{
    const string Folder = "Validation/Release20261028";
    static ReleasePreparation() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (string command in new[] { "preflight", "confirmation", "treasures", "build", "build_v2", "build_review" })
        {
            string request = Folder + "/" + command + ".request";
            if (!File.Exists(request)) continue;
            File.Delete(request);
            try
            {
                switch (command)
                {
                    case "preflight": Preflight(); break;
                    case "confirmation": NewGameConfirmationValidation.Run(); break;
                    case "treasures": RandomTreasureValidation.Run(); break;
                    case "build":
                        Preflight();
                        PlayerSettings.bundleVersion = "1.0";
                        MobileBuildTools.BuildIosXcodeProjectTo("Builds/iOS-TestFlight-1.0-3");
                        break;
                    case "build_v2":
                        Preflight();
                        PlayerSettings.bundleVersion = "2.0";
                        MobileBuildTools.BuildIosXcodeProjectTo("Builds/iOS-TestFlight-2.0-4");
                        break;
                    case "build_review":
                        BuildReview();
                        break;
                }
                File.WriteAllText(Folder + "/" + command + ".txt", "PASS " + command + " " + DateTime.Now + "\n");
            }
            catch (Exception e)
            {
                File.WriteAllText(Folder + "/" + command + ".txt", "FAIL " + e);
                Debug.LogException(e);
            }
            return;
        }
    }
    public static void BuildReview()
    {
        EditorSceneManager.OpenScene("Assets/LivingRoom.unity");
        Preflight();
        int.TryParse(PlayerSettings.iOS.buildNumber, out int currentBuild);
        int nextBuild = Mathf.Max(1, currentBuild + 1);
        MobileBuildTools.BuildIosXcodeProjectTo(
            $"Builds/iOS-AppReview-{PlayerSettings.bundleVersion}-{nextBuild}");
    }
    static void Preflight()
    {
        MobileBuildTools.ValidateReadiness();
        var scene = SceneManager.GetActiveScene();
        if (scene.path != "Assets/LivingRoom.unity" || scene.isDirty)
            throw new Exception("Open the saved LivingRoom scene before release export.");
        foreach (var root in scene.GetRootGameObjects())
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                    throw new Exception("Missing script on " + child.name);
        foreach (string path in new[] { "Audio/Cozy/ItemDrop", "Audio/Cozy/PawPush",
                     "Audio/CuteJumps/Jump_Mrrp_01", "Audio/Music/MainMenuTheme",
                     "Audio/Results/CaughtGuiltyKitten", "Audio/Results/AllTreasuresSmugVictory" })
            if (!Resources.Load<AudioClip>(path)) throw new Exception("Missing audio: " + path);
        foreach (string path in new[] { "Menu/CatastropheMainMenuClean", "Victory/TreasureVictoryScreen",
                     "Owner/GirlCaught", "Owner/GirlInspection", "Hud/NoisePaw" })
            if (!Resources.Load<Texture2D>(path)) throw new Exception("Missing art: " + path);
        if (!Resources.Load<GameObject>("SmoothKitten3D/SmoothKitten3D"))
            throw new Exception("Missing current cat prefab");
        if (PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS) != "com.shuwen.catastrophe")
            throw new Exception("Unexpected iOS application identifier");
    }
}
