using System.Globalization;
using UnityEngine;

public sealed partial class GameFlowUI
{
    void DrawRecordsPanel(float width)
    {
        // The archive stores at most ten runs. Abandoned and test runs are not
        // finished games, so they cannot contribute to either record value.
        var runs = menuHistory.records.FindAll(record =>
            record.result != "未完成" && record.result != "重新开始" && record.result != "测试记录");
        const int pageSize = 4;
        int pages = Mathf.Max(1, (runs.Count + pageSize - 1) / pageSize);
        recordsPage = Mathf.Clamp(recordsPage, 0, pages - 1);

        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.color = new Color(.20f, .13f, .09f, .48f);
        GUI.DrawTexture(new Rect(0, 0, width, 900), Texture2D.whiteTexture);
        GUI.color = Color.white;
        Rect safe = new(Screen.safeArea.xMin / previousMatrix.m00,
            (Screen.height - Screen.safeArea.yMax) / previousMatrix.m11,
            Screen.safeArea.width / previousMatrix.m00, Screen.safeArea.height / previousMatrix.m11);
        float fit = Mathf.Min(1f, Mathf.Min((safe.width - 36f) / 980f, (safe.height - 54f) / 780f));
        GUI.matrix = previousMatrix *
            Matrix4x4.Translate(new Vector3(safe.center.x - 490f * fit, safe.center.y - 390f * fit, 0)) *
            Matrix4x4.Scale(new Vector3(fit, fit, 1));

        Rect panel = new(0, 0, 980, 780);
        Color ink = new(.32f, .19f, .12f);
        Color muted = new(.50f, .40f, .31f);
        CaughtTile(new Rect(0, 8, 980, 780), new Color(.25f, .14f, .09f, .22f), 36);
        CaughtTile(panel, new Color(.75f, .63f, .47f), 36);
        CaughtTile(Inset(panel, 2), new Color(1f, .978f, .937f), 34);

        if (!recordsFont) recordsFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        GUIStyle title = RecordsStyle(recordsFont, 47, ink, TextAnchor.MiddleLeft);
        GUIStyle subtitle = RecordsStyle(null, 19, muted, TextAnchor.MiddleLeft);
        GUIStyle section = RecordsStyle(recordsFont, 29, ink, TextAnchor.MiddleLeft);
        GUIStyle label = RecordsStyle(null, 17, muted, TextAnchor.MiddleLeft, true);
        GUIStyle value = RecordsStyle(recordsFont, 43, ink, TextAnchor.MiddleLeft);
        GUIStyle row = RecordsStyle(null, 22, ink, TextAnchor.MiddleLeft);
        GUIStyle rowSmall = RecordsStyle(null, 15, muted, TextAnchor.MiddleLeft);
        GUIStyle rowNumber = RecordsStyle(null, 23, ink, TextAnchor.MiddleCenter, true);
        GUIStyle heading = RecordsStyle(null, 17, muted, TextAnchor.MiddleCenter, true);
        GUIStyle button = RecordsStyle(recordsFont, 27, Color.white, TextAnchor.MiddleCenter);

        GUI.Label(new Rect(54, 28, 700, 58), Loc.T("Game Records"), title);
        GUI.Label(new Rect(56, 88, 760, 30), Loc.T("Up to 10 saved finishes, newest first."), subtitle);
        DrawCaughtPaw(new Vector2(895, 67), 34);

        long bestDamage = 0;
        int mostItems = 0;
        bool hasDamage = false;
        bool hasItems = false;
        foreach (var run in runs)
        {
            if (run.hasDetails)
            {
                mostItems = Mathf.Max(mostItems, run.itemsBroken);
                hasItems = true;
            }
            if (!run.hasDetails || run.currency != "USD") continue;
            bestDamage = System.Math.Max(bestDamage, run.damageAmount);
            hasDamage = true;
        }
        Rect damageCard = new(54, 132, 421, 114);
        Rect itemsCard = new(505, 132, 421, 114);
        CaughtTile(damageCard, new Color(.97f, .87f, .69f), 23);
        CaughtTile(itemsCard, new Color(.84f, .90f, .78f), 23);
        GUI.Label(new Rect(76, 145, 365, 25), Loc.T("BIGGEST DAMAGE"), label);
        GUI.Label(new Rect(76, 172, 365, 63), hasDamage ? "$" + bestDamage.ToString("N0", CultureInfo.InvariantCulture) : "—", value);
        GUI.Label(new Rect(527, 145, 365, 25), Loc.T("MOST ITEMS BROKEN"), label);
        GUI.Label(new Rect(527, 172, 365, 63), hasItems ? mostItems.ToString("N0", CultureInfo.InvariantCulture) : "—", value);
        GUI.Label(new Rect(56, 256, 868, 28),
            Loc.T("Damage is the estimated cost of everything knocked to the floor in one game."), subtitle);

        GUI.Label(new Rect(54, 293, 700, 41), Loc.T("Recent Games"), section);
        GUI.Label(new Rect(54, 335, 286, 30), Loc.T("RUN"), label);
        GUI.Label(new Rect(340, 335, 180, 30), Loc.T("ITEMS BROKEN"), heading);
        GUI.Label(new Rect(530, 335, 220, 30), Loc.T("TOTAL DAMAGE"), heading);
        GUI.Label(new Rect(760, 335, 166, 30), Loc.T("TIME"), heading);

        if (runs.Count == 0)
        {
            CaughtTile(new Rect(54, 374, 872, 248), new Color(.97f, .94f, .86f), 19);
            DrawCaughtPaw(new Vector2(490, 418), 50);
            GUIStyle empty = RecordsStyle(recordsFont, 29, ink, TextAnchor.MiddleCenter);
            GUI.Label(new Rect(90, 476, 800, 48), Loc.T("Your first adventure starts here!"), empty);
            GUI.Label(new Rect(90, 521, 800, 34), Loc.T("Finish a game to leave your paw print."),
                RecordsStyle(null, 19, muted, TextAnchor.MiddleCenter));
        }
        else
        {
            int first = recordsPage * pageSize;
            int last = Mathf.Min(first + pageSize, runs.Count);
            for (int index = first; index < last; index++)
            {
                var run = runs[index];
                float y = 374 + (index - first) * 64;
                bool isBest = hasDamage && run.hasDetails && run.currency == "USD" && run.damageAmount == bestDamage;
                CaughtTile(new Rect(54, y, 872, 56),
                    isBest ? new Color(.97f, .91f, .78f) : new Color(.97f, .94f, .87f), 15);
                CaughtTile(new Rect(65, y + 12, 5, 32),
                    isBest ? new Color(.53f, .65f, .43f) : new Color(.79f, .58f, .39f), 3);
                GUI.Label(new Rect(83, y + 3, 246, 28), RecordDateLabel(run.date), row);
                GUI.Label(new Rect(84, y + 30, 250, 20),
                    Loc.T(RecordOutcome(run.result)), rowSmall);
                GUI.Label(new Rect(340, y + 5, 180, 45), run.hasDetails ? run.itemsBroken.ToString() : "—", rowNumber);
                GUI.Label(new Rect(530, y + 5, 220, 45),
                    run.hasDetails && run.currency == "USD"
                        ? "$" + run.damageAmount.ToString("N0", CultureInfo.InvariantCulture) : "—", rowNumber);
                GUI.Label(new Rect(760, y + 5, 166, 45), RecordDuration(run.seconds), rowNumber);
            }
        }

        GUIStyle pageStyle = RecordsStyle(null, 18, muted, TextAnchor.MiddleCenter);
        if (pages > 1)
        {
            if (RecordsPageButton(new Rect(284, 645, 145, 42), Loc.T("Previous"), recordsPage > 0, button)) recordsPage--;
            GUI.Label(new Rect(435, 650, 110, 32), $"{recordsPage + 1} / {pages}", pageStyle);
            if (RecordsPageButton(new Rect(551, 645, 145, 42), Loc.T("Next"), recordsPage < pages - 1, button)) recordsPage++;
        }
        else GUI.Label(new Rect(284, 650, 412, 32),
            runs.Count == 0 ? Loc.T("No finished games yet") : Loc.Chinese ? Loc.F("{0} saved games", runs.Count) : $"{runs.Count} saved game{(runs.Count == 1 ? "" : "s")}", pageStyle);

        Rect back = new(303, 705, 374, 54);
        CaughtTile(new Rect(back.x, back.y + 5, back.width, back.height), new Color(.30f, .20f, .12f, .18f), 22);
        CaughtTile(back, new Color(.49f, .61f, .41f), 22);
        GUI.Label(back, Loc.T("Back to Menu"), button);
        if (GUI.Button(back, GUIContent.none, GUIStyle.none)) showingRecords = false;

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    static GUIStyle RecordsStyle(Font font, int size, Color color, TextAnchor alignment, bool bold = false)
    {
        var style = new GUIStyle(GUI.skin.label) {
            font = font, fontSize = size, alignment = alignment,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            clipping = TextClipping.Clip
        };
        SetCaughtInk(style, color);
        return style;
    }

    static string RecordDuration(float elapsed)
    {
        int seconds = Mathf.Max(0, Mathf.FloorToInt(elapsed));
        return seconds >= 3600
            ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
    }

    static string RecordOutcome(string result) => result switch
    {
        "All treasures found" => "Treasure win",
        "完成挑战" or "Challenge complete" => "Complete",
        "被主人发现" or "Caught by owner" => "Caught",
        _ => "Finished"
    };
}
