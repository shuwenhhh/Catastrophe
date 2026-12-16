using UnityEngine;
using UnityEngine.SceneManagement;

// Level 1 is the living-room tutorial, level 2 the museum, level 3 the
// pyramid. Winning a level offers the next one; the main menu carries a
// small switch that steps through the levels in order.
public sealed class LevelFlowUI : MonoBehaviour
{
    static readonly Color Cocoa = new(.30f, .15f, .08f);
    static readonly Color Gold = new(.98f, .76f, .26f);
    GUIStyle style;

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

    void OnGUI()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        if (!flow) return;
        bool victory = flow.State == GameFlowUI.ScreenState.TreasureVictory;
        if (!victory && !flow.MenuIdle) return;
        int next = NextLevel();
        if (next < 0) return;

        style ??= new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), alignment = TextAnchor.MiddleCenter
        };
        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        string title = $"LEVEL {next + 1}: {LevelInfo.Levels[next].title}";
        bool forward = next > LevelInfo.IndexOf(SceneManager.GetActiveScene().name);
        string text = !victory ? title : forward ? $"NEXT {title}  >" : $"BACK TO {title}";
        float width = (victory ? 400f : 250f) * scale, height = (victory ? 62f : 46f) * scale;
        Rect button = new(Screen.safeArea.xMax - width - 20f * scale,
            Screen.height - Screen.safeArea.yMax + 20f * scale, width, height);

        float glow = victory ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
        Round(new Rect(button.x + 2f * scale, button.y + 4f * scale, button.width, button.height), new Color(0f, 0f, 0f, .28f));
        Round(button, Cocoa);
        Round(new Rect(button.x + 3f * scale, button.y + 3f * scale, button.width - 6f * scale, button.height - 6f * scale),
            Color.Lerp(Gold, Color.white, glow * .35f));
        style.fontSize = Mathf.RoundToInt((victory ? 25f : 19f) * scale);
        style.normal.textColor = style.hover.textColor = style.active.textColor = Cocoa;
        GUI.Label(button, text, style);
        if (GUI.Button(button, GUIContent.none, GUIStyle.none)) flow.LoadLevel(LevelInfo.Levels[next].scene);
    }

    static void Round(Rect rect, Color colour) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, rect.height * .4f);
}
