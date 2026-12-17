using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Level 1 is the living-room tutorial, level 2 the museum, level 3 the
// Forbidden City and level 4 the pyramid. A new game opens with the story
// reel; winning a level plants a flag on the world-tour map and flies the cat
// to the next stop; winning the last one plays the ending first. The main
// menu carries small switches for the level, the language and the story.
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

    // The story reel, while it is up.
    bool storyOpen;
    StoryReel.Reel storyReel;
    int storySlide;
    float slideOpened;
    System.Action storyDone;

    public bool JourneyOpen => journeyOpened >= 0f;
    public bool StoryOpen => storyOpen;
    /// <summary>True while the map or the story covers the screen; the menus underneath stand down.</summary>
    public static bool OverlayOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => OverlayOpen = false;

    static int CurrentLevel => Mathf.Max(0, LevelInfo.IndexOf(SceneManager.GetActiveScene().name));

    // The next level that is actually in the build, or -1 when there is none.
    static int NextLevel()
    {
        int current = CurrentLevel;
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
        if (next < 0 || JourneyOpen || storyOpen) return;
        journeyFrom = CurrentLevel;
        journeyTo = next;
        journeyPlantsFlag = plantFlag;
        journeyOpened = Time.unscaledTime;
        PauseEvents();
    }

    /// <summary>Leaves the map and loads the level the cat travelled to.</summary>
    public void FinishJourney()
    {
        if (!JourneyOpen) return;
        journeyOpened = -1f;
        ResumeEvents();
        FindAnyObjectByType<GameFlowUI>()?.LoadLevel(LevelInfo.Levels[journeyTo].scene);
    }

    /// <summary>Plays a story reel over whatever is on screen, then calls back.</summary>
    public void PlayStory(StoryReel.Reel reel, System.Action done = null)
    {
        if (storyOpen || JourneyOpen) return;
        storyOpen = true;
        storyReel = reel;
        storySlide = 0;
        slideOpened = StoryReel.Clock();
        storyDone = done;
        PauseEvents();
    }

    /// <summary>Plays the opening before a new game on the first level; false when this is not the first level.</summary>
    public bool PlayIntro(System.Action done)
    {
        if (CurrentLevel != 0 || storyOpen || JourneyOpen) return false;
        PlayStory(StoryReel.Reel.Intro, done);
        return true;
    }

    /// <summary>Steps the story on: finishes the caption first, then the slide, then the reel.</summary>
    public void AdvanceStory(bool skipAll = false)
    {
        if (!storyOpen) return;
        float elapsed = StoryReel.Clock() - slideOpened;
        if (!skipAll && !StoryReel.Revealed(storyReel, storySlide, elapsed))
        {
            slideOpened -= 600f;
            return;
        }
        if (!skipAll && storySlide + 1 < StoryReel.Count(storyReel))
        {
            storySlide++;
            slideOpened = StoryReel.Clock();
            return;
        }
        storyOpen = false;
        ResumeEvents();
        System.Action done = storyDone;
        storyDone = null;
        done?.Invoke();
        if (!storyOpen) StoryReel.Release();
    }

    // The screens underneath must not react to clicks meant for the overlay.
    void PauseEvents()
    {
        OverlayOpen = true;
        if (pausedEvents) return;
        pausedEvents = EventSystem.current;
        if (pausedEvents) pausedEvents.enabled = false;
    }

    void ResumeEvents()
    {
        OverlayOpen = storyOpen || JourneyOpen;
        if (OverlayOpen) return;
        if (pausedEvents) pausedEvents.enabled = true;
        pausedEvents = null;
    }

    void OnDisable()
    {
        storyOpen = false;
        journeyOpened = -1f;
        ResumeEvents();
    }

    void OnGUI()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        if (!flow) return;
        bool victory = flow.State == GameFlowUI.ScreenState.TreasureVictory;
        int current = LevelInfo.IndexOf(SceneManager.GetActiveScene().name);
        if (victory && current >= 0) JourneyMap.MarkCleared(current);

        if (storyOpen)
        {
            GUI.depth = -100;
            StoryReel.Press press = StoryReel.Draw(storyReel, storySlide, StoryReel.Clock() - slideOpened);
            if (press != StoryReel.Press.None) AdvanceStory(press == StoryReel.Press.Skip);
            return;
        }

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
        if (flow.MenuIdle || paused)
        {
            if (SmallButton(scale, paused ? 20f : 76f, Loc.Chinese ? "English" : "中文")) Loc.Toggle();
            if (!paused && SmallButton(scale, 124f, Loc.T("STORY"))) ReplayStory();
        }

        if (!victory && !flow.MenuIdle) return;
        int next = NextLevel();
        if (next < 0) return;

        // Winning the last level leads into the ending before the trip home.
        bool finale = victory && current == LevelInfo.Levels.Length - 1;
        string title = Loc.F("LEVEL {0}: {1}", next + 1, Loc.T(LevelInfo.Levels[next].title));
        bool forward = next > current;
        string text = !victory ? title : finale ? Loc.T("THE FINALE  >") : forward ? Loc.F("NEXT {0}  >", title) : Loc.F("BACK TO {0}", title);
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
        if (!GUI.Button(button, GUIContent.none, GUIStyle.none)) return;
        if (finale) PlayStory(StoryReel.Reel.Ending, () => OpenJourney(true));
        else OpenJourney(victory);
    }

    // The opening again, followed by the ending once the pyramid has been cleared.
    void ReplayStory()
    {
        bool finished = JourneyMap.IsCleared(LevelInfo.Levels.Length - 1);
        PlayStory(StoryReel.Reel.Intro, finished ? () => PlayStory(StoryReel.Reel.Ending) : null);
    }

    // Cream pill in the top-right corner, under the level button; "top" is
    // its distance from the top of the safe area.
    bool SmallButton(float scale, float top, string text)
    {
        float width = 150f * scale, height = 42f * scale;
        Rect button = new(Screen.safeArea.xMax - width - 20f * scale,
            Screen.height - Screen.safeArea.yMax + top * scale, width, height);
        Round(button, Cocoa);
        Round(new Rect(button.x + 3f * scale, button.y + 3f * scale, button.width - 6f * scale, button.height - 6f * scale), new Color(1f, .96f, .86f));
        style.fontSize = Mathf.RoundToInt(19f * scale);
        style.normal.textColor = style.hover.textColor = style.active.textColor = Cocoa;
        GUI.Label(button, text, style);
        return GUI.Button(button, GUIContent.none, GUIStyle.none);
    }

    static void Round(Rect rect, Color colour) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, rect.height * .4f);
}
