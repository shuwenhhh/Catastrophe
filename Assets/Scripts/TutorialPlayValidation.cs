#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public sealed class TutorialPlayValidation : MonoBehaviour
{
    const string Flag = "NewPlayerTutorialQA";
    const string Folder = "Validation/NewPlayerTutorial";
    const string Request = Folder + "/run.request";
    const string CompletedKey = "Catastrophe.TutorialComplete.v1";
    int passed, failed;
    bool hadCompleted;
    int completedValue;
    float originalNoise;
    GameFlowUI flow;
    GameFlowUI.ScreenState originalState;

    static TutorialPlayValidation()
    {
        EditorApplication.update += PollRequest;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
                EditorApplication.delayCall += () => new GameObject("Disposable tutorial verification").AddComponent<TutorialPlayValidation>();
        };
    }

    static void PollRequest()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request)) return;
        File.Delete(Request);
        Run();
    }

    [MenuItem("Catastrophe/Tutorial/Verify New Player Tutorial")]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/report.txt", "Actual runtime tutorial, controls, cat, laptop and hide spot.\n");
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }

    IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        flow = FindAnyObjectByType<GameFlowUI>();
        var tutorial = FindAnyObjectByType<NewPlayerTutorial>();
        var cat = FindAnyObjectByType<CatController>();
        Check(flow && tutorial && cat && MobileCatControls.Instance, "Runtime tutorial and real mobile controls are present");
        if (!flow || !tutorial || !cat || !MobileCatControls.Instance) { Finish(); yield break; }
        originalState = flow.State;
        originalNoise = NoiseManager.I ? NoiseManager.I.noise : 0f;
        hadCompleted = PlayerPrefs.HasKey(CompletedKey); completedValue = PlayerPrefs.GetInt(CompletedKey, 0);
        PlayerPrefs.DeleteKey(CompletedKey);
        typeof(GameFlowUI).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(flow, new object[] { GameFlowUI.ScreenState.Playing });
        tutorial.BeginIfNeeded(); yield return null;
        Check(tutorial.Step == NewPlayerTutorial.TutorialStep.Move && tutorial.Highlight == NewPlayerTutorial.ControlHighlight.Move,
            "First-time run starts with Move Around and glowing movement control");
        yield return Capture("01-move-around");

        var body = cat.GetComponent<Rigidbody>(); body.position += Vector3.right * .35f; cat.transform.position = body.position;
        yield return null;
        Check(tutorial.Step == NewPlayerTutorial.TutorialStep.Jump && tutorial.Highlight == NewPlayerTutorial.ControlHighlight.Jump,
            "Moving advances to Jump and highlights the real Jump button");
        yield return Capture("02-jump-button");

        var tutorialUpdate = typeof(NewPlayerTutorial).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        var landingField = typeof(CatController).GetField("jumpLandingAt", BindingFlags.Instance | BindingFlags.NonPublic);
        landingField.SetValue(cat, Time.time);
        tutorialUpdate.Invoke(tutorial, null);
        Check(tutorial.Step == NewPlayerTutorial.TutorialStep.Jump,
            "Landing back on the floor does not falsely complete Jump Up");
        body.position += Vector3.up * .25f; cat.transform.position = body.position;
        landingField.SetValue(cat, Time.time);
        tutorialUpdate.Invoke(tutorial, null); yield return null;
        Check(tutorial.Step == NewPlayerTutorial.TutorialStep.Damage && tutorial.Highlight == NewPlayerTutorial.ControlHighlight.Action,
            "Landing on a higher surface advances to Cause Some Damage and highlights Action");
        yield return Capture("03-cause-damage");

        var laptop = FindObjectsByType<Valuable>(FindObjectsSortMode.None)
            .FirstOrDefault(v => (v.itemName + " " + v.name).ToLowerInvariant().Contains("laptop"));
        typeof(NewPlayerTutorial).GetMethod("OnValuableDestroyed", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(tutorial, new object[] { laptop });
        yield return null;
        int displayedDamage = (int)typeof(NewPlayerTutorial)
            .GetField("niceDamageAmount", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(tutorial);
        Check(laptop && displayedDamage == GameManager.UsdValue(laptop.chaosValue, laptop.itemName) &&
              displayedDamage == 350 && tutorial.Step == NewPlayerTutorial.TutorialStep.Hide,
            "The laptop tutorial reward matches its $350 receipt price and advances to Hide");
        yield return Capture("04-nice-damage");
        typeof(NewPlayerTutorial).GetField("niceUntil", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(tutorial, Time.unscaledTime - .01f);

        if (NoiseManager.I) NoiseManager.I.RestoreNoise(NoiseManager.I.threshold - 1f);
        Check(!tutorial.HidePromptActive && tutorial.Highlight == NewPlayerTutorial.ControlHighlight.None,
            "Below the noise threshold, hiding guidance and button glow stay hidden");
        if (NoiseManager.I) NoiseManager.I.RestoreNoise(NoiseManager.I.threshold);
        Check(tutorial.HidePromptActive,
            "Reaching the noise threshold reveals the hiding guidance");
        OwnerAlert.I?.RestoreState(OwnerAlert.Phase.HidingCountdown, 4f);
        yield return Capture("05-hide-countdown");
        OwnerAlert.I?.RestoreState(OwnerAlert.Phase.Inspecting, 2.5f);
        yield return Capture("06-hide-owner-searching");
        if (NoiseManager.I) NoiseManager.I.RestoreNoise(0f);
        OwnerAlert.I?.RestoreState(OwnerAlert.Phase.Idle, 0f);
        if (NoiseManager.I) NoiseManager.I.RestoreNoise(NoiseManager.I.threshold);

        var hide = GameObject.Find("Hide Spot - Cat Tree Cubby")?.GetComponent<HideSpot>() ??
            FindObjectsByType<HideSpot>(FindObjectsSortMode.None).FirstOrDefault(h => h.HideAnchor && h.ExitAnchor);
        if (hide)
        {
            body.position = hide.ExitAnchor.position; body.rotation = hide.ExitAnchor.rotation;
            cat.transform.SetPositionAndRotation(body.position, body.rotation); Physics.SyncTransforms();
            cat.SetNearbyHideSpot(hide);
            Check(tutorial.Highlight == NewPlayerTutorial.ControlHighlight.Action && cat.CanHideNearby,
                "At a hide entrance, the real HIDE action is available and glowing");
            yield return Capture("07-hide-here");
            cat.SetNearbyHideSpot(hide);
            cat.EnterHide(hide.gameObject);
        }
        tutorialUpdate.Invoke(tutorial, null); yield return null;
        Check(hide && cat.IsHidden && tutorial.Step == NewPlayerTutorial.TutorialStep.Complete && PlayerPrefs.GetInt(CompletedKey) == 1,
            "Using a real hide spot completes and remembers the tutorial");
        tutorial.BeginIfNeeded();
        Check(tutorial.Step == NewPlayerTutorial.TutorialStep.None, "Completed players do not see the tutorial again");
        Finish();
    }

    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + "/" + name + ".png", image.EncodeToPNG()); Destroy(image);
    }

    void Check(bool ok, string text)
    {
        if (ok) passed++; else failed++;
        File.AppendAllText(Folder + "/report.txt", (ok ? "PASS " : "FAIL ") + text + "\n");
    }

    void Finish()
    {
        if (hadCompleted) PlayerPrefs.SetInt(CompletedKey, completedValue); else PlayerPrefs.DeleteKey(CompletedKey);
        if (NoiseManager.I) NoiseManager.I.RestoreNoise(originalNoise);
        PlayerPrefs.Save();
        if (flow) typeof(GameFlowUI).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(flow, new object[] { originalState });
        File.AppendAllText(Folder + "/report.txt", $"RESULT {passed} passed, {failed} failed. Tutorial preference restored.\n");
        SessionState.SetBool(Flag, false);
        EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
        Destroy(gameObject);
    }
}
#endif
