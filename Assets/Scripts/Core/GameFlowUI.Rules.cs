using UnityEngine;

public sealed partial class GameFlowUI
{
    void DrawRules(float width)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        CaughtTile(new Rect(0, 0, width, 900), new Color(.21f, .13f, .08f, .52f), 0);

        Rect safe = new(Screen.safeArea.xMin / previousMatrix.m00,
            (Screen.height - Screen.safeArea.yMax) / previousMatrix.m11,
            Screen.safeArea.width / previousMatrix.m00, Screen.safeArea.height / previousMatrix.m11);
        float fit = Mathf.Min(1f, (safe.width - 32f) / 900f, (safe.height - 40f) / 700f);
        GUI.matrix = previousMatrix *
            Matrix4x4.Translate(new Vector3(safe.center.x - 450f * fit, safe.center.y - 350f * fit, 0)) *
            Matrix4x4.Scale(new Vector3(fit, fit, 1));

        Color ink = new(.32f, .19f, .12f);
        Color muted = new(.49f, .38f, .29f);
        Color cream = new(1f, .978f, .937f);
        CaughtTile(new Rect(0, 7, 900, 700), new Color(.25f, .14f, .09f, .22f), 36);
        CaughtTile(new Rect(0, 0, 900, 700), new Color(.75f, .63f, .47f), 36);
        CaughtTile(new Rect(2, 2, 896, 696), cream, 34);

        if (!recordsFont) recordsFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        GUIStyle title = RecordsStyle(recordsFont, 47, ink, TextAnchor.MiddleLeft);
        GUIStyle subtitle = RecordsStyle(null, 21, muted, TextAnchor.MiddleLeft);
        GUIStyle heading = RecordsStyle(recordsFont, 27, ink, TextAnchor.MiddleLeft);
        GUIStyle body = RecordsStyle(null, 21, ink, TextAnchor.UpperLeft);
        body.wordWrap = true;
        GUIStyle number = RecordsStyle(recordsFont, 26, cream, TextAnchor.MiddleCenter);
        GUIStyle footer = RecordsStyle(null, 20, muted, TextAnchor.MiddleCenter);
        GUIStyle button = RecordsStyle(recordsFont, 27, Color.white, TextAnchor.MiddleCenter);

        GUI.Label(new Rect(48, 29, 650, 58), Loc.T("Game Rules"), title);
        GUI.Label(new Rect(50, 89, 780, 32), Loc.T("A little treasure hunt. A lot of mischief."), subtitle);
        DrawCaughtPaw(new Vector2(817, 70), 34);

        RulesCard(new Rect(44, 148, 394, 178), "01", Loc.T("Find the treasures"),
            Loc.T("Check this run’s list. Three valuable things are hidden around the room."),
            new Color(.98f, .90f, .77f), new Color(.78f, .48f, .30f), heading, body, number);
        RulesCard(new Rect(462, 148, 394, 178), "02", Loc.T("Explore the room"),
            Loc.T("Move around and jump onto furniture to reach new places."),
            new Color(.91f, .94f, .83f), new Color(.52f, .65f, .43f), heading, body, number);
        RulesCard(new Rect(44, 347, 394, 178), "03", Loc.T("Push them down"),
            Loc.T("Tap the action button near an item. Each drop adds to your damage total."),
            new Color(.91f, .94f, .83f), new Color(.52f, .65f, .43f), heading, body, number);
        RulesCard(new Rect(462, 347, 394, 178), "04", Loc.T("Stay sneaky"),
            Loc.T("Noise brings the owner. Find a hiding spot and tap HIDE when you are close."),
            new Color(.98f, .90f, .77f), new Color(.78f, .48f, .30f), heading, body, number);

        GUI.Label(new Rect(46, 545, 808, 54),
            Loc.T("Push down all three treasures to win. If the owner catches you, the run ends."), footer);
        Rect back = new(278, 618, 344, 56);
        CaughtTile(new Rect(back.x, back.y + 5, back.width, back.height), new Color(.30f, .20f, .12f, .18f), 22);
        CaughtTile(back, new Color(.49f, .61f, .41f), 22);
        GUI.Label(back, Loc.T("Back to Menu"), button);
        if (GUI.Button(back, GUIContent.none, GUIStyle.none)) showingRules = false;

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        // The panel owns the entire screen while open, including taps outside it.
        if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp)
            Event.current.Use();
    }

    void RulesCard(Rect rect, string step, string heading, string copy, Color fill, Color badge,
        GUIStyle headingStyle, GUIStyle bodyStyle, GUIStyle numberStyle)
    {
        CaughtTile(rect, fill, 22);
        Rect circle = new(rect.x + 21, rect.y + 19, 51, 51);
        CaughtTile(circle, badge, 26);
        GUI.Label(circle, step, numberStyle);
        GUI.Label(new Rect(rect.x + 85, rect.y + 20, rect.width - 104, 50), heading, headingStyle);
        GUI.Label(new Rect(rect.x + 23, rect.y + 89, rect.width - 46, 78), copy, bodyStyle);
    }
}
