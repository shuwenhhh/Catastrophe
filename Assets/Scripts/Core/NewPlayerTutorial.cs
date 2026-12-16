using System;
using System.Linq;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class NewPlayerTutorial : MonoBehaviour
{
    public enum TutorialStep { None, Move, Jump, Damage, Hide, Complete }
    public enum ControlHighlight { None, Move, Jump, Action }

    const string CompletedKey = "Catastrophe.TutorialComplete.v1";
    public static NewPlayerTutorial I { get; private set; }
    public TutorialStep Step { get; private set; }
    public ControlHighlight Highlight => Step switch
    {
        TutorialStep.Move => ControlHighlight.Move,
        TutorialStep.Jump => ControlHighlight.Jump,
        TutorialStep.Damage => ControlHighlight.Action,
        TutorialStep.Hide when HidePromptActive && cat && cat.CanHideNearby => ControlHighlight.Action,
        _ => ControlHighlight.None
    };
    public bool IsActive => Step is >= TutorialStep.Move and <= TutorialStep.Hide;
    public bool HidePromptActive => NoiseManager.I && NoiseManager.I.noise >= NoiseManager.I.threshold;

    CatController cat;
    Valuable laptop;
    Vector3 moveStart;
    float jumpStartY;
    float jumpStepStartedAt;
    float niceUntil;
    int niceDamageAmount;
    GUIStyle titleStyle, detailStyle, markerStyle, hideHereStyle, alertStyle, alertIconStyle, cardStyle, shadowStyle, badgeStyle;
    Texture2D white, cardTexture, shadowTexture, badgeTexture;
    Font tutorialFont;

    void Awake()
    {
        if (I && I != this) { Destroy(this); return; }
        I = this;
    }

    void OnDestroy()
    {
        Valuable.AnyDestroyed -= OnValuableDestroyed;
        if (I == this) I = null;
        if (white) Destroy(white);
        if (cardTexture) Destroy(cardTexture);
        if (shadowTexture) Destroy(shadowTexture);
        if (badgeTexture) Destroy(badgeTexture);
    }

    public void BeginIfNeeded()
    {
        // The scripted lesson belongs to the living room only.
        if (PlayerPrefs.GetInt(CompletedKey, 0) != 0 || LevelInfo.Current) { Step = TutorialStep.None; return; }
        cat = FindAnyObjectByType<CatController>();
        if (!cat) return;
        laptop = FindObjectsByType<Valuable>(FindObjectsSortMode.None).FirstOrDefault(IsLaptop);
        moveStart = cat.transform.position;
        Step = TutorialStep.Move;
        Valuable.AnyDestroyed -= OnValuableDestroyed;
        Valuable.AnyDestroyed += OnValuableDestroyed;
    }

    void Update()
    {
        if (!IsActive || !GameFlowUI.GameplayInputEnabled) return;
        if (!cat) { cat = FindAnyObjectByType<CatController>(); if (!cat) return; }
        switch (Step)
        {
            case TutorialStep.Move:
                Vector3 travelled = cat.transform.position - moveStart; travelled.y = 0f;
                if (travelled.magnitude >= .28f)
                {
                    Step = TutorialStep.Jump;
                    jumpStartY = cat.transform.position.y;
                    jumpStepStartedAt = Time.time;
                }
                break;
            case TutorialStep.Jump:
                if (cat.LastJumpLandingAt >= jumpStepStartedAt &&
                    cat.transform.position.y >= jumpStartY + .12f)
                    Step = TutorialStep.Damage;
                break;
            case TutorialStep.Hide:
                if (HidePromptActive && cat.IsHidden) Complete();
                break;
        }
    }

    void OnValuableDestroyed(Valuable item)
    {
        if (Step != TutorialStep.Damage || !item || !IsLaptop(item)) return;
        niceDamageAmount = GameManager.UsdValue(item.chaosValue, item.itemName);
        niceUntil = Time.unscaledTime + 1.45f;
        Step = TutorialStep.Hide;
    }

    static bool IsLaptop(Valuable item)
    {
        string text = (item.itemName + " " + item.name).ToLowerInvariant();
        return text.Contains("laptop") || text.Contains("macbook") || text.Contains("computer");
    }

    void Complete()
    {
        Step = TutorialStep.Complete;
        Valuable.AnyDestroyed -= OnValuableDestroyed;
        PlayerPrefs.SetInt(CompletedKey, 1);
        PlayerPrefs.Save();
    }

    void OnGUI()
    {
        if ((!IsActive && Time.unscaledTime >= niceUntil) || !GameFlowUI.GameplayInputEnabled) return;
        if (Step == TutorialStep.Hide && !HidePromptActive && Time.unscaledTime >= niceUntil) return;
        EnsureStyles();
        float scale = Mathf.Clamp(Screen.height / 1080f, .72f, 1.65f);
        if (Step == TutorialStep.Hide && HidePromptActive && cat && cat.CanHideNearby && Time.unscaledTime >= niceUntil)
        {
            DrawHideHereLabel(scale);
            return;
        }
        if (Step == TutorialStep.Hide && HidePromptActive && Time.unscaledTime >= niceUntil)
        {
            DrawHideAlert(scale);
            return;
        }
        float width = Mathf.Min(470f * scale, Screen.safeArea.width - 32f * scale);
        float height = 78f * scale;
        Rect card = new(Screen.safeArea.center.x - width * .5f,
            Screen.height - Screen.safeArea.yMax + 18f * scale, width, height);
        Color old = GUI.color;
        GUI.color = Color.white;
        GUI.Box(new Rect(card.x + 4f * scale, card.y + 6f * scale, card.width, card.height), GUIContent.none, shadowStyle);
        GUI.Box(card, GUIContent.none, cardStyle);
        GUI.color = new Color(1f, .49f, .20f);
        GUI.DrawTexture(new Rect(card.x + 16f * scale, card.y + 15f * scale, 5f * scale, 48f * scale), white);
        GUI.color = Color.white;
        string title, detail;
        if (Time.unscaledTime < niceUntil) { title = Loc.F("Nice! +${0} Damage", niceDamageAmount.ToString("N0")); detail = Loc.T("Keep causing chaos!"); }
        else (title, detail) = CopyForStep();
        float textX = card.x + 34f * scale;
        GUI.Label(new Rect(textX, card.y + 7f * scale, card.xMax - textX - 14f * scale, 34f * scale), title, titleStyle);
        GUI.Label(new Rect(textX, card.y + 40f * scale, card.xMax - textX - 14f * scale, 27f * scale), detail, detailStyle);
        GUI.color = old;
        if (Time.unscaledTime >= niceUntil) DrawWorldMarker(scale);
    }

    void DrawHideAlert(float scale)
    {
        ChaosJuiceUI.HudLayout(new Vector2(Screen.width, Screen.height), Screen.safeArea,
            out float hudScale, out _, out _, out Rect countdown, out Rect portrait);
        bool inspecting = OwnerAlert.I && OwnerAlert.I.IsInspecting;
        float bottom = inspecting ? portrait.yMax : countdown.yMax;
        float width = Mathf.Min(420f * scale, Screen.safeArea.width - 32f * scale);
        Rect card = new(Screen.safeArea.center.x - width * .5f,
            bottom * hudScale + 16f * hudScale, width, 62f * scale);
        Color old = GUI.color;
        GUI.color = Color.white;
        GUI.Box(new Rect(card.x + 3f * scale, card.y + 5f * scale, card.width, card.height), GUIContent.none, shadowStyle);
        GUI.Box(card, GUIContent.none, cardStyle);
        Rect icon = new(card.x + 12f * scale, card.y + 10f * scale, 42f * scale, 42f * scale);
        GUI.Box(icon, GUIContent.none, badgeStyle);
        GUI.Label(icon, "!", alertIconStyle);
        GUI.Label(new Rect(card.x + 67f * scale, card.y + 8f * scale,
            card.width - 78f * scale, card.height - 16f * scale), Loc.T("Find a hiding spot!"), alertStyle);
        GUI.color = old;
    }

    void DrawHideHereLabel(float scale)
    {
        float radius = MobileCatControls.ControlRadius(new Vector2(Screen.width, Screen.height), Screen.safeArea);
        Vector2 centre = MobileCatControls.ActionButtonCentre(Screen.safeArea, radius);
        Rect label = new(centre.x - 110f * scale,
            Screen.height - centre.y - radius * 1.7f, 220f * scale, 34f * scale);
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, .85f);
        GUI.Label(new Rect(label.x + 2f * scale, label.y + 2f * scale, label.width, label.height), Loc.T("HIDE HERE"), hideHereStyle);
        GUI.color = new Color(.27f, .13f, .07f);
        GUI.Label(label, Loc.T("HIDE HERE"), hideHereStyle);
        GUI.color = old;
    }

    (string, string) CopyForStep() => Step switch
    {
        TutorialStep.Move => (Loc.T("Move Around"), Loc.T("Use the glowing paw control to explore.")),
        TutorialStep.Jump => (Loc.T("Jump Up!"), Loc.T("Tap the glowing Jump button.")),
        TutorialStep.Damage => (Loc.T("Find the Computer"), Loc.T("Push it off the table.")),
        TutorialStep.Hide when HidePromptActive && cat && cat.CanHideNearby => (Loc.T("HIDE HERE"), Loc.T("Tap the glowing HIDE button.")),
        TutorialStep.Hide when HidePromptActive => (Loc.T("Find a Hiding Spot"), Loc.T("The noise is getting high!")),
        _ => (string.Empty, string.Empty)
    };

    void DrawWorldMarker(float scale)
    {
        Transform target = null; string text = null;
        bool plainText = false;
        if (Step == TutorialStep.Damage && laptop && !laptop.IsDestroyed)
        {
            target = laptop.transform;
            text = Loc.T("PUSH IT DOWN!");
            plainText = true;
        }
        else if (Step == TutorialStep.Hide && HidePromptActive && cat && cat.CanHideNearby)
        {
            HideSpot closest = FindObjectsByType<HideSpot>(FindObjectsSortMode.None)
                .OrderBy(h => Vector3.SqrMagnitude(h.transform.position - cat.transform.position)).FirstOrDefault();
            if (closest) { target = closest.transform; text = Loc.T("HIDE HERE"); plainText = true; }
        }
        Camera camera = Camera.main;
        if (!target || !camera) return;
        Vector3 point = camera.WorldToScreenPoint(target.position + Vector3.up * .75f);
        if (point.z <= 0f) return;
        float pulse = 1f + .06f * Mathf.Sin(Time.unscaledTime * 6f);
        Rect marker = new(point.x - 62f * scale * pulse, Screen.height - point.y - 22f * scale,
            124f * scale * pulse, 38f * scale);
        if (plainText)
        {
            GUI.color = new Color(.20f, .10f, .04f, .55f);
            GUI.Label(new Rect(marker.x + 2f, marker.y + 2f, marker.width, marker.height), text, markerStyle);
            GUI.color = Color.white;
            GUI.Label(marker, text, markerStyle);
        }
        else
        {
            GUI.color = new Color(1f, .72f, .20f, .94f); GUI.DrawTexture(marker, white);
            GUI.color = Color.white; GUI.Label(marker, text, markerStyle);
        }
    }

    void EnsureStyles()
    {
        if (white && cardTexture && shadowTexture && badgeTexture && cardStyle != null) return;
        if (!white)
        {
            white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            white.SetPixel(0, 0, Color.white);
            white.Apply();
        }
        tutorialFont = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        if (!cardTexture) cardTexture = RoundedTexture(new Color(1f, .965f, .86f, .98f));
        if (!shadowTexture) shadowTexture = RoundedTexture(new Color(.20f, .105f, .055f, .28f));
        if (!badgeTexture) badgeTexture = RoundedTexture(new Color(1f, .48f, .20f, 1f));
        cardStyle = new GUIStyle { normal = { background = cardTexture }, border = new RectOffset(20, 20, 20, 20) };
        shadowStyle = new GUIStyle { normal = { background = shadowTexture }, border = new RectOffset(20, 20, 20, 20) };
        badgeStyle = new GUIStyle { normal = { background = badgeTexture }, border = new RectOffset(20, 20, 20, 20) };
        int baseSize = Mathf.RoundToInt(Mathf.Clamp(Screen.height / 1080f, .72f, 1.65f) * 27f);
        titleStyle = new GUIStyle(GUI.skin.label) { font = tutorialFont, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Normal, fontSize = baseSize };
        titleStyle.normal.textColor = new Color(.27f, .13f, .07f);
        detailStyle = new GUIStyle(titleStyle) { fontSize = Mathf.RoundToInt(baseSize * .62f) };
        detailStyle.normal.textColor = new Color(.48f, .34f, .23f);
        markerStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(baseSize * .70f) };
        markerStyle.normal.textColor = new Color(1f, .40f, .12f);
        hideHereStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(baseSize * .85f) };
        hideHereStyle.normal.textColor = Color.white;
        alertStyle = new GUIStyle(titleStyle) { fontSize = Mathf.RoundToInt(baseSize * 1.05f) };
        alertIconStyle = new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(baseSize * 1.25f) };
        alertIconStyle.normal.textColor = Color.white;
    }

    static Texture2D RoundedTexture(Color color)
    {
        const int size = 64, radius = 18;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float cx = Mathf.Clamp(x, radius, size - 1 - radius);
            float cy = Mathf.Clamp(y, radius, size - 1 - radius);
            float alpha = Mathf.Clamp01(radius + .5f - Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)));
            texture.SetPixel(x, y, new Color(color.r, color.g, color.b, color.a * alpha));
        }
        texture.Apply();
        return texture;
    }

}
