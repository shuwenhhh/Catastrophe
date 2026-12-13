#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MainMenuMusicValidation
{
    const string Folder = "Validation/MainMenuMusic";
    const string Request = Folder + "/run.request";
    const string Active = "MainMenuMusicValidation.Active";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int stage;
    static double deadline;

    static MainMenuMusicValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += Changed;
    }

    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Active, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            stage = 1;
            deadline = EditorApplication.timeSinceStartup + 2;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
            SessionState.SetBool(Active, false);
    }

    static void Check(bool pass, string text) =>
        File.AppendAllText(Folder + "/report.txt", (pass ? "PASS " : "FAIL ") + text + "\n");

    static AudioSource Source(GameFlowUI flow) =>
        (AudioSource)typeof(GameFlowUI).GetField("mainMenuMusic", Private).GetValue(flow);

    static void State(GameFlowUI flow, GameFlowUI.ScreenState state) =>
        typeof(GameFlowUI).GetMethod("SetState", Private).Invoke(flow, new object[] { state });

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists(Request))
        {
            File.Delete(Request);
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/report.txt", string.Empty);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Check(false, "Unity was already running Play Mode.");
                return;
            }
            SessionState.SetBool(Active, true);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying ||
            stage == 0 || EditorApplication.timeSinceStartup < deadline) return;

        try
        {
            GameFlowUI flow = UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if (!flow) throw new Exception("GameFlowUI missing.");
            AudioSource music = Source(flow);
            if (stage == 1)
            {
                Check(flow.State == GameFlowUI.ScreenState.MainMenu && Time.timeScale == 0,
                    "Main menu is visible and gameplay is frozen.");
                Check(music && music.clip && music.clip.name == "MainMenuTheme" && music.loop &&
                      music.ignoreListenerPause && music.isPlaying && music.volume > .18f,
                    "Selected ElevenLabs WAV plays as a looping 2D title theme while paused.");
                State(flow, GameFlowUI.ScreenState.Playing);
                stage = 2;
                deadline = EditorApplication.timeSinceStartup + .65;
            }
            else if (stage == 2)
            {
                Check(!music.isPlaying && music.volume < .01f,
                    "Starting the game fades out and stops title music.");
                State(flow, GameFlowUI.ScreenState.MainMenu);
                stage = 3;
                deadline = EditorApplication.timeSinceStartup + .8;
            }
            else
            {
                Check(music.isPlaying && music.volume > .18f,
                    "Returning to the main menu restarts and fades the theme in.");
                SessionState.SetBool(Active, false);
                EditorApplication.isPlaying = false;
            }
        }
        catch (Exception exception)
        {
            Check(false, exception.ToString());
            SessionState.SetBool(Active, false);
            EditorApplication.isPlaying = false;
        }
    }
}
#endif
