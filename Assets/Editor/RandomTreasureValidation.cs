using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class RandomTreasureValidation
{
    const string Active = "RandomTreasureValidation.Active", Output = "Validation/RandomTreasures";
    static readonly string[] Keys = { GameSaveStore.SaveKey, GameSaveStore.HistoryKey, "Catastrophe.HighScore" };
    static int stage;
    static double began;
    static List<string> selected;
    static string history;

    [MenuItem("Catastrophe/Hidden Treasures/Verify Random Treasures In Play")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Stop Play first");
        foreach (var key in Keys)
        {
            SessionState.SetBool(Active + key + "exists", PlayerPrefs.HasKey(key));
            if (key == Keys[2]) SessionState.SetInt(Active + key, PlayerPrefs.GetInt(key));
            else SessionState.SetString(Active + key, PlayerPrefs.GetString(key));
        }
        SessionState.SetBool(Active + "background", Application.runInBackground);
        SessionState.SetBool(Active, true);
        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "/play-check.txt", DateTime.UtcNow + "\n");
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod] static void Hook()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (!SessionState.GetBool(Active, false)) return;
            if (s == PlayModeStateChange.EnteredPlayMode)
            {
                stage = 0; began = EditorApplication.timeSinceStartup;
                Application.runInBackground = true;
                var driver = new GameObject("Temporary random treasure validation");
                UnityEngine.Object.DontDestroyOnLoad(driver);
                driver.AddComponent<TreasureVictoryValidationDriver>().Tick = Tick;
            }
            if (s != PlayModeStateChange.EnteredEditMode) return;
            foreach (var key in Keys)
            {
                if (!SessionState.GetBool(Active + key + "exists", false)) PlayerPrefs.DeleteKey(key);
                else if (key == Keys[2]) PlayerPrefs.SetInt(key, SessionState.GetInt(Active + key, 0));
                else PlayerPrefs.SetString(key, SessionState.GetString(Active + key, ""));
            }
            PlayerPrefs.Save();
            Application.runInBackground = SessionState.GetBool(Active + "background", false);
            SessionState.SetBool(Active, false);
        };
    }

    static void Check(bool ok, string message)
    {
        File.AppendAllText(Output + "/play-check.txt", (ok ? "PASS " : "FAIL ") + message + "\n");
        if (!ok) throw new Exception(message);
    }
    static void Advance() { stage++; began = EditorApplication.timeSinceStartup; }
    static void Break(Valuable item)
    {
        var rb = item.GetComponent<Rigidbody>();
        rb.isKinematic = true; item.ActivatePhysics(); rb.position -= Vector3.up * 2;
        Physics.SyncTransforms(); item.MarkDestroyed();
        Check(item.IsDestroyed, "Actual damage callback: " + item.itemName);
    }

    static void Tick()
    {
        if (!Application.isPlaying || stage < 0 || EditorApplication.timeSinceStartup - began < 1.5) return;
        try
        {
            var ui = UnityEngine.Object.FindAnyObjectByType<TreasureHuntUI>();
            var flow = UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if (!ui || !flow) return;
            switch (stage)
            {
                case 0:
                    flow.BeginGame();
                    var pool = TreasureHuntUI.EligibleTreasures();
                    File.AppendAllText(Output + "/play-check.txt", "POOL " + string.Join(", ", pool.Select(v => v.itemName + " $" + GameManager.UsdValue(v.chaosValue, v.itemName))) + "\n");
                    Check(pool.Count > 3, "Candidate pool contains more than the original three treasures");
                    var combinations = new HashSet<string>();
                    bool valid = true;
                    for (int i = 0; i < 40; i++)
                    {
                        ui.StartNewHunt(); var keys = ui.CaptureTargets();
                        valid &= keys.Count == 3 && keys.Distinct().Count() == 3 && ui.SelectedTreasures.All(v => pool.Contains(v));
                        combinations.Add(string.Join("|", keys.OrderBy(k => k)));
                    }
                    Check(valid, "40 draws each contain three unique eligible high-value objects");
                    Check(combinations.Count > 1, "Random draws produce different target combinations");
                    selected = ui.CaptureTargets();
                    var ordinary = UnityEngine.Object.FindObjectsByType<Valuable>(FindObjectsSortMode.None).First(v => !ui.SelectedTreasures.Contains(v));
                    Break(ordinary); Advance(); break;
                case 1:
                    var card = GameObject.Find("Find this run").GetComponent<RectTransform>();
                    var amount = GameObject.Find("Total damage").GetComponent<RectTransform>();
                    var cardCorners = new Vector3[4]; var amountCorners = new Vector3[4];
                    card.GetWorldCorners(cardCorners); amount.GetWorldCorners(amountCorners);
                    Check(cardCorners[1].y < amountCorners[0].y, "Random objective card does not overlap damage HUD");
                    Check(!ui.VictoryVisible && ui.SelectedTreasures.All(v => !v.IsDestroyed), "Non-target damage does not complete treasures");
                    TargetManager.I.CompleteTarget(TargetManager.I.CurrentTargetId);
                    Check(!TargetManager.I.IsLevelComplete && flow.State == GameFlowUI.ScreenState.Playing, "Legacy challenges cannot finish random treasure runs");
                    Break(ui.SelectedTreasures[0]);
                    Check(GameSaveStore.Capture(), "Partial treasure run saved");
                    Check(GameSaveStore.Read().treasureTargets.SequenceEqual(selected), "Save contains exact selected object identities");
                    flow.TogglePause(); flow.ResumeGame();
                    Check(ui.CaptureTargets().SequenceEqual(selected), "Pause does not reroll targets");
                    flow.ReturnToMainMenu(); Advance(); break;
                case 2:
                    Check(flow.State == GameFlowUI.ScreenState.MainMenu, "Returned to menu through scene reload");
                    Check(flow.ResumeSavedGame(), "Partial run restores after scene reload through menu resume handler");
                    Check(ui.CaptureTargets().SequenceEqual(selected), "Resume retains the same random targets");
                    Check(ui.SelectedTreasures.Count(v => v.IsDestroyed) == 1, "Resume preserves partial discovery progress");
                    Break(ui.SelectedTreasures[1]); Advance(); break;
                case 3:
                    Check(!ui.VictoryVisible && flow.State == GameFlowUI.ScreenState.Playing, "Two of three selected targets do not win");
                    Break(ui.SelectedTreasures[2]); Advance(); break;
                case 4:
                    Check(ui.VictoryVisible && flow.State == GameFlowUI.ScreenState.TreasureVictory, "All selected targets trigger approved victory screen");
                    var record = GameSaveStore.ReadHistory().records.First();
                    Check(record.result == "All treasures found" && record.itemsBroken == GameManager.I.Receipt.Count && record.damageAmount == GameManager.I.DamageAmount, "Resumed victory archives real damage and item count");
                    ScreenCapture.CaptureScreenshot(Output + "/random-victory.png");
                    history = PlayerPrefs.GetString(GameSaveStore.HistoryKey);
                    flow.RestartGame(); Advance(); break;
                case 5:
                    Check(flow.State == GameFlowUI.ScreenState.Playing && ui.SelectedTreasures.Count == 3 && ui.SelectedTreasures.All(v => !v.IsDestroyed), "Restart creates fresh valid objectives and clears progress");
                    Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey) == history, "Restart preserves game history");
                    Check(GameSaveStore.Capture(), "Fresh random run can save");
                    var legacy = GameSaveStore.Read(); legacy.hasTreasureTargets = false; legacy.treasureTargets = null;
                    PlayerPrefs.SetString(GameSaveStore.SaveKey, JsonUtility.ToJson(legacy));
                    Check(GameSaveStore.Restore() && ui.SelectedTreasures.Count == 3, "Older saves migrate to random objectives");
                    var keysBefore = ui.CaptureTargets();
                    GameSaveStore.Capture(); var invalid = GameSaveStore.Read(); invalid.treasureTargets[0] = "missing object";
                    PlayerPrefs.SetString(GameSaveStore.SaveKey, JsonUtility.ToJson(invalid));
                    Check(!GameSaveStore.Restore() && ui.CaptureTargets().SequenceEqual(keysBefore), "Invalid targets rejected without changing live objectives");
                    ScreenCapture.CaptureScreenshot(Output + "/random-objectives.png");
                    Advance(); break;
                case 6:
                    GameManager.I.OnCaught(); Advance(); break;
                case 7:
                    Check(flow.State == GameFlowUI.ScreenState.Failure && !ui.VictoryVisible, "Owner capture still uses separate failure flow");
                    stage = -1; EditorApplication.isPlaying = false; break;
            }
        }
        catch (Exception e)
        {
            File.AppendAllText(Output + "/play-check.txt", e + "\n"); stage = -1; EditorApplication.isPlaying = false;
        }
    }
}
