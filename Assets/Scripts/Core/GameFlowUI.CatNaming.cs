using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GameFlowUI
{
    const string CatNameKey = "Catastrophe.CatName.v1";
    const string DefaultCatName = "Mimi";
    string nameDraft = string.Empty;
    bool clearCatNameFocus;
    GUIStyle catNameCopy, catNameCaption, catNameHint, catNameInput, catNameVisible;
    Texture2D catNameTag, catNamingOpen, catNamingBlink;
    Canvas catNamingCanvas;
    RawImage catNamingImage;
    RawImage catNamingBackdrop;

    public static string CatName => PlayerPrefs.GetString(CatNameKey, DefaultCatName);

    public static void SetCatName(string value)
    {
        string clean = CleanCatName(value);
        PlayerPrefs.SetString(CatNameKey, clean.Length == 0 ? DefaultCatName : clean);
        PlayerPrefs.Save();
    }

    static string CleanCatName(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var text = new StringBuilder();
        var elements = StringInfo.GetTextElementEnumerator(value.Trim());
        int count = 0;
        while (elements.MoveNext() && count < 12)
        {
            string element = elements.GetTextElement();
            if (element.IndexOfAny(new[] { '\n', '\r', '\t' }) >= 0) continue;
            if (char.IsControl(element[0])) continue;
            text.Append(element);
            count++;
        }
        return text.ToString().Trim();
    }

    void OpenCatNaming()
    {
        confirmingNew = false;
        nameDraft = string.Empty;
        catNamingOpen = Resources.Load<Texture2D>("Menu/NamingKittenOpen");
        catNamingBlink = Resources.Load<Texture2D>("Menu/NamingKittenBlink");
        catNameTag = Resources.Load<Texture2D>("Menu/CatNameTag");
        if (!catNamingCanvas)
        {
            var canvasObject = new GameObject("Kitten naming artwork", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(transform, false);
            catNamingCanvas = canvasObject.GetComponent<Canvas>();
            catNamingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            catNamingCanvas.sortingOrder = -50;
            var backdropObject = new GameObject("Warm cream background", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            backdropObject.transform.SetParent(canvasObject.transform, false);
            catNamingBackdrop = backdropObject.GetComponent<RawImage>();
            catNamingBackdrop.texture = Texture2D.whiteTexture;
            catNamingBackdrop.color = new Color(.984f, .964f, .929f);
            catNamingBackdrop.raycastTarget = false;
            catNamingBackdrop.rectTransform.anchorMin = Vector2.zero;
            catNamingBackdrop.rectTransform.anchorMax = Vector2.one;
            catNamingBackdrop.rectTransform.offsetMin = Vector2.zero;
            catNamingBackdrop.rectTransform.offsetMax = Vector2.zero;

            var imageObject = new GameObject("Animated naming kitten", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
            imageObject.transform.SetParent(canvasObject.transform, false);
            catNamingImage = imageObject.GetComponent<RawImage>();
            catNamingImage.texture = catNamingOpen;
            catNamingImage.raycastTarget = false;
            catNamingImage.rectTransform.anchorMin = catNamingImage.rectTransform.anchorMax = new Vector2(0f, 1f);
            catNamingImage.rectTransform.pivot = new Vector2(0f, 1f);
        }
        namingCat = true;
        clearCatNameFocus = true;
        if (coverCanvas) coverCanvas.enabled = false;
        if (catNamingCanvas) catNamingCanvas.enabled = true;
    }

    void CancelCatNaming()
    {
        namingCat = false;
        if (catNamingCanvas) catNamingCanvas.enabled = false;
        if (coverCanvas) coverCanvas.enabled = true;
    }

    void CommitCatNaming()
    {
        string clean = CleanCatName(nameDraft);
        if (clean.Length == 0) return;
        SetCatName(clean);
        namingCat = false;
        StartNewFromCover();
    }

    public static Rect CatNamingLayout(Vector2 screen, Rect safe, out float scale)
    {
        scale = screen.y / 900f;
        var logical = new Rect(safe.x / scale, (screen.y - safe.yMax) / scale,
            safe.width / scale, safe.height / scale);
        Rect kitten = CatNamingKittenLayout(logical);
        float size = Mathf.Min(255f, logical.height * .28f, kitten.height * .38f);
        return new Rect(kitten.x + kitten.width * .47f - size * .5f,
            kitten.y + kitten.height * .54f, size, size);
    }

    static Rect CatNamingKittenLayout(Rect safe)
    {
        float height = Mathf.Min(690f, safe.height * .74f, safe.width * .84f);
        float width = height * (1312f / 1199f);
        return new Rect(safe.center.x - width * .5f,
            safe.yMin + Mathf.Max(70f, safe.height * .095f), width, height);
    }

    void UpdateCatNamingMotion()
    {
        if (!namingCat || !catNamingImage) return;
        float time = Time.unscaledTime;
        bool blink = catNamingBlink && (Mathf.Repeat(time, 3.6f) < .13f || Mathf.Repeat(time + .24f, 8.4f) < .09f);
        catNamingImage.texture = blink ? catNamingBlink : catNamingOpen;
        float scale = Screen.height / 900f;
        Rect safe = new(Screen.safeArea.x / scale, (Screen.height - Screen.safeArea.yMax) / scale,
            Screen.safeArea.width / scale, Screen.safeArea.height / scale);
        Rect kitten = CatNamingKittenLayout(safe);
        float breathing = 1f + .009f * Mathf.Sin(time * 2.1f);
        kitten.x -= kitten.width * (breathing - 1f) * .5f;
        kitten.y -= kitten.height * (breathing - 1f) * .5f;
        kitten.width *= breathing;
        kitten.height *= breathing;
        kitten.y += 2f * Mathf.Sin(time * 2.1f);
        catNamingImage.rectTransform.anchoredPosition = new Vector2(kitten.x, -kitten.y) * scale;
        catNamingImage.rectTransform.sizeDelta = kitten.size * scale;
    }

    void DrawCatNaming(float width)
    {
        SetupConfirmation();
        if (catNameCopy == null)
        {
            catNameCopy = new GUIStyle(confirmationTitle) { alignment = TextAnchor.MiddleCenter,
                font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), fontStyle = FontStyle.Normal };
            catNameCaption = new GUIStyle(confirmationCopy) { alignment = TextAnchor.MiddleCenter };
            catNameHint = new GUIStyle(catNameCaption) { alignment = TextAnchor.MiddleCenter };
            catNameInput = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                border = new RectOffset(0, 0, 0, 0),
                padding = new RectOffset(0, 0, 0, 0),
            };
            foreach (var state in new[] { catNameInput.normal, catNameInput.hover, catNameInput.active, catNameInput.focused })
            { state.background = null; state.textColor = ConfirmationInk; }
            catNameVisible = new GUIStyle(catNameInput);
        }
        UpdateCatNamingMotion();
        GUI.color = Color.white;
        float scale = Screen.height / 900f;
        Rect safe = new(Screen.safeArea.x / scale, (Screen.height - Screen.safeArea.yMax) / scale,
            Screen.safeArea.width / scale, Screen.safeArea.height / scale);
        Rect tag = CatNamingLayout(new Vector2(Screen.width, Screen.height), Screen.safeArea, out _);
        tag.y += 2f * Mathf.Sin(Time.unscaledTime * 2.1f);
        float s = tag.width / 255f;
        if (!catNameTag) catNameTag = Resources.Load<Texture2D>("Menu/CatNameTag");
        if (catNameTag) GUI.DrawTexture(tag, catNameTag, ScaleMode.StretchToFill, true);
        catNameCopy.fontSize = Mathf.RoundToInt(58f * Mathf.Min(1f, safe.width / 850f));
        catNameCaption.fontSize = Mathf.RoundToInt(26f * s);
        catNameHint.fontSize = Mathf.RoundToInt(22f * Mathf.Min(1f, safe.width / 850f));
        catNameInput.fontSize = Mathf.RoundToInt(46f * s);
        catNameVisible.fontSize = catNameInput.fontSize;
        confirmationAction.fontSize = Mathf.RoundToInt(44f * Mathf.Min(1f, safe.width / 850f));
        SetCaughtInk(catNameCopy, ConfirmationInk);
        GUI.Label(new Rect(safe.xMin, safe.yMin + 3f, safe.width, 74f), "CATASTROPHE!", catNameCopy);

        Rect field = new(tag.x + tag.width * .17f, tag.y + tag.height * .47f,
            tag.width * .66f, tag.height * .21f);
        if (clearCatNameFocus)
        {
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            if (Event.current.type == EventType.Repaint) clearCatNameFocus = false;
        }
        bool clickedName = Event.current.type == EventType.MouseDown &&
            field.Contains(Event.current.mousePosition);
        bool deleteOnlyCharacter = nameDraft.Length == 1 &&
            GUI.GetNameOfFocusedControl() == "KittenName" &&
            Event.current.type == EventType.KeyDown &&
            (Event.current.keyCode == KeyCode.Backspace || Event.current.keyCode == KeyCode.Delete);
        GUI.SetNextControlName("KittenName");
        GUI.color = Color.clear;
        nameDraft = GUI.TextField(field, nameDraft, 24, catNameInput);
        GUI.color = Color.white;
        if (deleteOnlyCharacter && nameDraft.Length == 1)
        {
            nameDraft = string.Empty;
            var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            editor.text = string.Empty;
            editor.cursorIndex = editor.selectIndex = 0;
            GUI.changed = true;
        }
        if (clickedName)
        {
            GUI.FocusControl("KittenName");
            var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
            editor.cursorIndex = editor.selectIndex = nameDraft.Length;
        }
        SetCaughtInk(catNameVisible, ConfirmationInk);
        GUI.Label(field, nameDraft, catNameVisible);
        CaughtTile(new Rect(tag.x + tag.width * .20f, tag.y + tag.height * .70f,
            tag.width * .60f, 2f * s), new Color(.36f, .22f, .14f), s);

        bool valid = CleanCatName(nameDraft).Length > 0;
        float playWidth = Mathf.Min(400f, safe.width * .42f);
        Rect play = new(safe.center.x - playWidth * .5f, safe.yMax - 89f, playWidth, 70f);
        Rect back = new(safe.xMin + 25f, safe.yMax - 75f, 145f, 50f);
        if (!valid)
        {
            float hintWidth = Mathf.Min(500f, safe.width - 40f);
            SetCaughtInk(catNameHint, new Color(.45f, .34f, .27f));
            GUI.Label(new Rect(safe.center.x - hintWidth * .5f, play.y - 46f,
                hintWidth, 34f), Loc.T("Tap the tag to name your cat"), catNameHint);
        }
        bool hover = play.Contains(Event.current.mousePosition) && valid;
        CaughtTile(new Rect(play.x, play.y + 4f, play.width, play.height),
            new Color(.42f, .20f, .13f, .22f), play.height * .5f);
        CaughtTile(play, !valid ? new Color(.72f, .63f, .55f) :
            hover ? Color.Lerp(ConfirmationOrange, Color.white, .08f) : ConfirmationOrange, play.height * .5f);
        SetCaughtInk(confirmationAction, Color.white);
        GUI.Label(play, Loc.T("Let's Play"), confirmationAction);
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && valid;
        if (GUI.Button(play, GUIContent.none, GUIStyle.none)) CommitCatNaming();
        GUI.enabled = enabled;
        SetCaughtInk(catNameCaption, ConfirmationInk);
        GUI.Label(back, Loc.T("‹  Back"), catNameCaption);
        if (GUI.Button(back, GUIContent.none, GUIStyle.none)) CancelCatNaming();
        if (Event.current.type == EventType.KeyDown &&
            (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter) && valid)
        {
            CommitCatNaming();
            Event.current.Use();
        }
    }
}
