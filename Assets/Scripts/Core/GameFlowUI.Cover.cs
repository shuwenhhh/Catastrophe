using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowUI
{
    Texture2D coverArt;
    Font recordsFont;
    Canvas coverCanvas;
    RawImage coverImage;
    GUIStyle coverTitle, coverCopy, coverSmall, coverButton, coverArrow, coverButtonSmall, coverPanelTitle;
    GameSaveStore.Snapshot menuSave;
    GameSaveStore.History menuHistory;
    bool coverLoaded, showingRecords, showingRules, confirmingNew, namingCat;
    int recordsPage;
    bool menuCanResume;

    void LoadCover()
    {
        if (coverLoaded)
        {
            // Also migrate an already-open menu after an editor script reload.
            if (!coverArt || coverArt.name != "CatastropheMainMenuClean")
            {
                coverArt = Resources.Load<Texture2D>("Menu/CatastropheMainMenuClean");
                if(coverImage)coverImage.texture=coverArt;
            }
            return;
        }
        coverLoaded = true;
        coverArt = Resources.Load<Texture2D>("Menu/CatastropheMainMenuClean");
        if (coverArt)
        {
            var canvasObject = new GameObject("Main menu artwork", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            coverCanvas = canvasObject.GetComponent<Canvas>();
            coverCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            coverCanvas.sortingOrder = -100;
            var imageObject = new GameObject("Cover image", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageObject.transform.SetParent(canvasObject.transform, false);
            coverImage = imageObject.GetComponent<RawImage>();
            coverImage.texture = coverArt;
            coverImage.raycastTarget = false;
            var imageRect = coverImage.rectTransform;
            imageRect.anchorMin = imageRect.anchorMax = new Vector2(0f, 1f);
            imageRect.pivot = new Vector2(0f, 1f);
            EnsureCoverMotion();
        }
        RefreshMenuData();
        var ink = new Color(.28f, .20f, .17f).linear;
        coverTitle = new GUIStyle(GUI.skin.label) { fontSize = 58, fontStyle = FontStyle.Bold, normal = { textColor = ink } };
        coverCopy = new GUIStyle(coverTitle) { fontSize = 23, fontStyle = FontStyle.Normal, normal = { textColor = new Color(.43f,.34f,.29f).linear } };
        coverSmall = new GUIStyle(coverCopy) { fontSize = 16 };
        coverButton = new GUIStyle(coverTitle) { fontSize = 27, normal = { textColor = Color.white } };
        coverArrow = new GUIStyle(coverButton) { fontSize = 36, alignment = TextAnchor.MiddleCenter };
        coverButtonSmall = new GUIStyle(GUI.skin.label) { fontSize=16, normal={textColor=new Color(1,1,1,.9f)} };
        coverPanelTitle = new GUIStyle(coverTitle) { fontSize=36 };
    }
    void RefreshMenuData()
    {
        menuSave = GameSaveStore.Read();
        menuCanResume = menuSave != null && GameSaveStore.CanRestore();
        menuHistory = GameSaveStore.ReadHistory();
    }
    void Tile(Rect rect, Color color)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color.linear, 0, 18);
        GUI.color = Color.white;
    }
    bool CoverButton(Rect rect, string title, string english, Color color, bool enabled = true)
    {
        bool hover = rect.Contains(Event.current.mousePosition) && enabled;
        Tile(new Rect(rect.x, rect.y + 5, rect.width, rect.height), new Color(.29f,.18f,.12f, enabled ? .16f : .06f));
        Tile(rect, enabled ? (hover ? Color.Lerp(color, Color.white, .10f) : color) : new Color(.72f,.68f,.61f,.66f));
        GUI.Label(new Rect(rect.x + 28, rect.y + 10, rect.width - 82, 38), title, coverButton);
        GUI.Label(new Rect(rect.x + 30, rect.y + 47, rect.width - 82, 24), english, coverButtonSmall);
        GUI.Label(new Rect(rect.xMax - 61, rect.y + 11, 45, 55), "›", coverArrow);
        bool wasEnabled = GUI.enabled; GUI.enabled = wasEnabled && enabled;
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;
        return clicked;
    }
    void DrawCoverMenu()
    {
        LoadCover();
        var previous = GUI.matrix;
        float scale = Screen.height / 900f;
        float width = Screen.width / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUI.color = Color.white;
        if (namingCat)
        {
            if (coverCanvas) coverCanvas.enabled = false;
            if (catNamingCanvas) catNamingCanvas.enabled = true;
            DrawCatNaming(width);
            GUI.matrix = previous;
            GUI.color = Color.white;
            return;
        }
        Texture2D displayedArt = coverArt;
        float artAspect = displayedArt ? (float)displayedArt.width/displayedArt.height : 16f/9f;
        // Cover the whole display instead of fitting inside the safe area. On
        // wide phones this crops a little vertically, but never letterboxes.
        float artWidth = Mathf.Max(width, 900f * artAspect);
        float artHeight = artWidth / artAspect;
        Rect artRect = new Rect((width-artWidth)*.5f,(900f-artHeight)*.5f,artWidth,artHeight);
        bool useUiArtwork = coverImage;
        if (coverCanvas) coverCanvas.enabled = true;
        if (catNamingCanvas) catNamingCanvas.enabled = false;
        if (coverImage)
        {
            coverImage.rectTransform.anchoredPosition = new Vector2(artRect.x, -artRect.y) * scale;
            coverImage.rectTransform.sizeDelta = artRect.size * scale;
        }
        if (!useUiArtwork)
        {
            GUI.color = new Color(.98f,.95f,.87f);
            GUI.DrawTexture(new Rect(0,0,width,900),Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (displayedArt && !useUiArtwork) GUI.DrawTexture(artRect, displayedArt, ScaleMode.StretchToFill);
        else if (!displayedArt) { GUI.color = new Color(.96f,.89f,.77f); GUI.DrawTexture(new Rect(0,0,width,900),Texture2D.whiteTexture); GUI.color = Color.white; }
        float left = Mathf.Max(Screen.safeArea.xMin / scale + 42, width * .065f);
        float menuWidth = Mathf.Min(460, width * .36f);
        bool menuEnabled = GUI.enabled;
        GUI.enabled = menuEnabled && !showingRecords && !showingRules && !confirmingNew && menuFeedbackIndex < 0;
        if (ArtworkButton(artRect,0)) QueueMenuFeedback(0);
        if (ArtworkButton(artRect,1,menuCanResume)) QueueMenuFeedback(1);
        if (ArtworkButton(artRect,2)) QueueMenuFeedback(2);
        if (ArtworkButton(artRect,3)) QueueMenuFeedback(3);
        GUI.enabled = menuEnabled;
        DrawMenuFeedback(artRect, scale);
        if(Event.current.rawType==EventType.MouseUp)menuPressedIndex=-1;
        if (showingRecords) DrawRecords(width);
        if (showingRules) DrawRules(width);
        if (confirmingNew) DrawNewConfirmation(width);
        GUI.matrix = previous; GUI.color = Color.white;
    }
    bool ArtworkButton(Rect art, int index, bool enabled=true)
    {
        Rect normalized=MenuFeedbackRegions[index];
        Rect rect = new Rect(art.x+normalized.x*art.width,art.y+normalized.y*art.height,
            normalized.width*art.width,normalized.height*art.height);
        bool previous=GUI.enabled;
        GUI.enabled=previous&&enabled;
        if(GUI.enabled&&Event.current.type==EventType.MouseDown&&Event.current.button==0&&rect.Contains(Event.current.mousePosition))
            menuPressedIndex=index;
        bool pressed=menuPressedIndex==index&&rect.Contains(Event.current.mousePosition)&&GUI.enabled;
        bool feedback=menuFeedbackIndex==index;
        DrawLiveMenuButton(rect,index,enabled,pressed,feedback);
        bool clicked=GUI.Button(rect,GUIContent.none,GUIStyle.none);
        GUI.enabled=previous;
        return clicked;
    }
    void StartNewFromCover()
    {
        GameSaveStore.ClearResume(); confirmingNew = false; menuSave = null;
        // The title screen owns a fresh scene; Resume is the only path that
        // applies a snapshot, so a new run starts with pristine props.
        // On the first level the opening story plays before the run begins.
        var levels = FindAnyObjectByType<LevelFlowUI>();
        if (levels && levels.PlayIntro(() => { BeginGame(); GameSaveStore.Capture(); })) return;
        BeginGame();
        GameSaveStore.Capture();
    }
    void RequestNewFromCover()
    {
        RefreshMenuData();
        if(menuSave!=null) confirmingNew=true;
        else OpenCatNaming();
    }
    void CancelNewFromCover() => confirmingNew=false;
    void DrawRecords(float width) => DrawRecordsPanel(width);
    bool RecordsPageButton(Rect rect,string text,bool enabled,GUIStyle source)
    {
        bool previous=GUI.enabled;GUI.enabled=previous&&enabled;
        CaughtTile(rect,enabled?new Color(.91f,.79f,.61f):new Color(.94f,.92f,.86f),18);
        var style=new GUIStyle(source){fontSize=22};
        SetCaughtInk(style,enabled?new Color(.34f,.22f,.15f):new Color(.65f,.60f,.52f));
        GUI.Label(rect,text,style);
        bool clicked=GUI.Button(rect,GUIContent.none,GUIStyle.none);
        GUI.enabled=previous;return clicked;
    }
    static string RecordDateLabel(string value)
    {
        if (DateTime.TryParseExact(value, "yyyy.MM.dd HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var parsed))
            return Loc.Chinese ? $"{parsed.Year}年{parsed.Month}月{parsed.Day}日" : parsed.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(value) ? "-" : value;
    }
    static string RecordResultLabel(string result)
    {
        return result switch
        {
            "被主人发现" => "Caught by owner",
            "完成挑战" => "Challenge complete",
            "重新开始" => "Restarted",
            "未完成" => "Unfinished",
            "测试记录" => "Test record",
            _ => string.IsNullOrWhiteSpace(result) ? "Game finished" : result
        };
    }
}
