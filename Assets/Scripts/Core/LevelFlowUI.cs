using UnityEngine;
using UnityEngine.SceneManagement;

// Level 1 is the living-room tutorial, level 2 the museum. Winning a level
// offers the other one; the main menu carries a small level switch.
public sealed class LevelFlowUI : MonoBehaviour
{
    static readonly Color Cocoa = new(.30f, .15f, .08f);
    static readonly Color Gold = new(.98f, .76f, .26f);
    GUIStyle style;

    static bool InMuseum => SceneManager.GetActiveScene().name == LevelInfo.MuseumScene;
    static bool OtherLevelAvailable =>
        Application.CanStreamedLevelBeLoaded(InMuseum ? LevelInfo.LivingRoomScene : LevelInfo.MuseumScene);

    void OnGUI()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        if (!flow || !OtherLevelAvailable) return;
        bool victory = flow.State == GameFlowUI.ScreenState.TreasureVictory;
        if (!victory && !flow.MenuIdle) return;

        style ??= new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), alignment = TextAnchor.MiddleCenter
        };
        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        string text = victory
            ? (InMuseum ? "BACK TO LEVEL 1: LIVING ROOM" : "NEXT LEVEL: MUSEUM  >")
            : (InMuseum ? "LEVEL 1: LIVING ROOM" : "LEVEL 2: MUSEUM");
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
        if (GUI.Button(button, GUIContent.none, GUIStyle.none))
            flow.LoadLevel(InMuseum ? LevelInfo.LivingRoomScene : LevelInfo.MuseumScene);
    }

    static void Round(Rect rect, Color colour) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, rect.height * .4f);
}
