using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Level 1 is the living-room tutorial, level 2 the museum, level 3 the
// pyramid. Winning a level plants a flag on the world-tour map and flies the
// cat to the next stop; the main menu carries a small switch that steps
// through the levels in order.
public sealed class LevelFlowUI : MonoBehaviour
{
    static readonly Color Cocoa = new(.30f, .15f, .08f);
    static readonly Color Gold = new(.98f, .76f, .26f);
    GUIStyle style;

    // The world-tour map, while it is up.
    float journeyOpened = -1f;
    int journeyFrom, journeyTo;
    bool journeyPlantsFlag;
    EventSystem pausedEvents;

    public bool JourneyOpen => journeyOpened >= 0f;

    // The next level that is actually in the build, or -1 when there is none.
    static int NextLevel()
    {
        int current = Mathf.Max(0, LevelInfo.IndexOf(SceneManager.GetActiveScene().name));
        for (int step = 1; step < LevelInfo.Levels.Length; step++)
        {
            int index = (current + step) % LevelInfo.Levels.Length;
            if (Application.CanStreamedLevelBeLoaded(LevelInfo.Levels[index].scene)) return index;
        }
        return -1;
    }

    /// <summary>Shows the map with the cat setting off for the next level.</summary>
    public void OpenJourney(bool plantFlag)
    {
        int next = NextLevel();
        if (next < 0 || JourneyOpen) return;
        journeyFrom = Mathf.Max(0, LevelInfo.IndexOf(SceneManager.GetActiveScene().name));
        journeyTo = next;
        journeyPlantsFlag = plantFlag;
        journeyOpened = Time.unscaledTime;
        // The victory screen underneath must not react to clicks meant for the map.
        pausedEvents = EventSystem.current;
        if (pausedEvents) pausedEvents.enabled = false;
    }

    /// <summary>Leaves the map and loads the level the cat travelled to.</summary>
    public void FinishJourney()
    {
        if (!JourneyOpen) return;
        journeyOpened = -1f;
        ResumeEvents();
        FindAnyObjectByType<GameFlowUI>()?.LoadLevel(LevelInfo.Levels[journeyTo].scene);
    }

    void ResumeEvents()
    {
        if (pausedEvents) pausedEvents.enabled = true;
        pausedEvents = null;
    }

    void OnDisable() => ResumeEvents();

    void OnGUI()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        if (!flow) return;
        bool victory = flow.State == GameFlowUI.ScreenState.TreasureVictory;
        int current = LevelInfo.IndexOf(SceneManager.GetActiveScene().name);
        if (victory && current >= 0) JourneyMap.MarkCleared(current);

        if (JourneyOpen)
        {
            GUI.depth = -100;
            float elapsed = Time.unscaledTime - journeyOpened;
            if (JourneyMap.Draw(journeyFrom, journeyTo, elapsed, journeyPlantsFlag))
            {
                // The first press skips the trip, the next one sets off.
                if (elapsed < JourneyMap.TravelEnds) journeyOpened = Time.unscaledTime - JourneyMap.TravelEnds;
                else FinishJourney();
            }
            return;
        }

        style ??= new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), alignment = TextAnchor.MiddleCenter
        };
        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        bool paused = flow.State == GameFlowUI.ScreenState.Paused;
        if (flow.MenuIdle || paused) DrawLanguageButton(scale, paused);

        if (!victory && !flow.MenuIdle) return;
        int next = NextLevel();
        if (next < 0) return;

        string title = Loc.F("LEVEL {0}: {1}", next + 1, Loc.T(LevelInfo.Levels[next].title));
        bool forward = next > current;
        string text = !victory ? title : forward ? Loc.F("NEXT {0}  >", title) : Loc.F("BACK TO {0}", title);
        float width = (victory ? 400f : 250f) * scale, height = (victory ? 62f : 46f) * scale;
        Rect button = new(Screen.safeArea.xMax - width - 20f * scale,
            Screen.height - Screen.safeArea.yMax + 20f * scale, width, height);

        float glow = victory ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        Round(button, Cocoa);
        Round(new Rect(button.x + 3f * scale, button.y + 3f * scale, button.width - 6f * scale, button.height - 6f * scale),
            Color.Lerp(Gold, Color.white, glow * .35f));
        style.fontSize = Mathf.RoundToInt((victory ? 25f : 19f) * scale);
        style.normal.textColor = style.hover.textColor = style.active.textColor = Cocoa;
        GUI.Label(button, text, style);
        if (GUI.Button(button, GUIContent.none, GUIStyle.none)) OpenJourney(victory);
    }

    // English / Chinese switch, under the level button on the menu and in the
    // same corner of the pause screen. It names the language it switches to.
    void DrawLanguageButton(float scale, bool paused)
    {
        float width = 150f * scale, height = 42f * scale;
        Rect button = new(Screen.safeArea.xMax - width - 20f * scale,
            Screen.height - Screen.safeArea.yMax + (paused ? 20f : 76f) * scale, width, height);
        Round(button, Cocoa);
        Round(new Rect(button.x + 3f * scale, button.y + 3f * scale, button.width - 6f * scale, button.height - 6f * scale), new Color(1f, .96f, .86f));
        style.fontSize = Mathf.RoundToInt(19f * scale);
        style.normal.textColor = style.hover.textColor = style.active.textColor = Cocoa;
        GUI.Label(button, Loc.Chinese ? "English" : "中文", style);
        if (GUI.Button(button, GUIContent.none, GUIStyle.none)) Loc.Toggle();
    }

    static void Round(Rect rect, Color colour) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, rect.height * .4f);
}
