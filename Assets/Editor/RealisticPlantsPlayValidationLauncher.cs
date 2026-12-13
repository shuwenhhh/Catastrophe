#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RealisticPlantsPlayValidationLauncher
{
    const string Request = "Temp/ValidateRealisticPlants.request";
    const string Flag = "RealisticPlantsPlayValidation";
    static readonly string[] Keys = { GameSaveStore.SaveKey, GameSaveStore.HistoryKey, "Catastrophe.HighScore" };

    static RealisticPlantsPlayValidationLauncher()
    {
        EditorApplication.playModeStateChanged += StateChanged;
        if (File.Exists(Request)) EditorApplication.delayCall += Begin;
    }

    [MenuItem("Catastrophe/Art/Validate Refined Plants In Play")]
    static void BeginFromMenu() => Begin();

    static void Begin()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (string key in Keys)
        {
            SessionState.SetBool(Flag + key + "exists", PlayerPrefs.HasKey(key));
            if (key == Keys[2]) SessionState.SetInt(Flag + key, PlayerPrefs.GetInt(key));
            else SessionState.SetString(Flag + key, PlayerPrefs.GetString(key));
        }
        SessionState.SetBool(Flag + "background", Application.runInBackground);
        SessionState.SetBool(Flag, true);
        File.Delete(Request);
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    static void StateChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
            EditorApplication.delayCall += () => new GameObject("Disposable refined plant checks")
                .AddComponent<RealisticPlantsPlayValidation>();
        if (state != PlayModeStateChange.EnteredEditMode) return;
        foreach (string key in Keys)
        {
            if (!SessionState.GetBool(Flag + key + "exists", false)) PlayerPrefs.DeleteKey(key);
            else if (key == Keys[2]) PlayerPrefs.SetInt(key, SessionState.GetInt(Flag + key, 0));
            else PlayerPrefs.SetString(key, SessionState.GetString(Flag + key, ""));
        }
        PlayerPrefs.Save();
        Application.runInBackground = SessionState.GetBool(Flag + "background", false);
        SessionState.SetBool(Flag, false);
    }
}
#endif
