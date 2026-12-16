using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Overhead map: Tab / M or the MAP button swings the camera to a top-down
// view of the whole room, pauses the run and labels every hiding place. In
// the tutorial level it also points at the items the run asks for.
[DefaultExecutionOrder(300)]
public sealed class OverviewHintView : MonoBehaviour
{
    public static bool Active { get; private set; }

    static readonly Color Cocoa = new(.30f, .15f, .08f);
    static readonly Color Cream = new(1f, .97f, .89f);
    static readonly Color HideGreen = new(.36f, .62f, .33f);
    static readonly Color TreasureGold = new(.98f, .72f, .16f);
    static readonly Color CatOrange = new(.96f, .45f, .22f);

    Camera lens;
    ThirdPersonCamera follow;
    Vector3 savedPosition;
    Quaternion savedRotation;
    bool savedOrthographic;
    float savedSize, savedNear, savedFar;
    bool toggleRequested;
    Texture2D disc;
    GUIStyle labelStyle, titleStyle, buttonStyle, legendStyle;
    Font font;

    readonly List<(Vector3 position, string text)> hideMarks = new();
    readonly List<Rect> placedTags = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Active = false;

    void OnDestroy()
    {
        if (Active) Close(false);
        if (disc) Destroy(disc);
    }

    void Update()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        bool playing = flow && flow.State == GameFlowUI.ScreenState.Playing;
        if (Active && !playing) { Close(false); return; }
        if (!playing) { toggleRequested = false; return; }
        Keyboard keys = Keyboard.current;
        bool pressed = toggleRequested ||
            (keys != null && (keys.tabKey.wasPressedThisFrame || keys.mKey.wasPressedThisFrame));
        toggleRequested = false;
        if (!pressed) return;
        if (Active) Close(true); else Open();
    }

    void Open()
    {
        lens = Camera.main;
        if (!lens) return;
        follow = lens.GetComponent<ThirdPersonCamera>();
        savedPosition = lens.transform.position;
        savedRotation = lens.transform.rotation;
        savedOrthographic = lens.orthographic;
        savedSize = lens.orthographicSize;
        savedNear = lens.nearClipPlane;
        savedFar = lens.farClipPlane;

        CollectHideMarks();
        Bounds room = RoomBounds();
        // Keep the player's sense of direction: screen-up is whichever room
        // axis the follow camera was mostly looking along.
        float yaw = follow ? Mathf.Round(follow.OrbitYaw / 90f) * 90f : 0f;
        bool sideways = Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) > 45f && Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) > 45f;
        float across = sideways ? room.size.z : room.size.x;
        float along = sideways ? room.size.x : room.size.z;

        if (follow) follow.enabled = false;
        float height = 9f;
        lens.orthographic = true;
        lens.orthographicSize = Mathf.Max(along * .5f, across * .5f / Mathf.Max(.2f, lens.aspect)) * 1.12f;
        // Start the view below ceiling lamps and wall tops so nothing roofs the room.
        lens.nearClipPlane = Mathf.Max(.05f, height - 2.6f);
        lens.farClipPlane = height + 6f;
        lens.transform.SetPositionAndRotation(
            new Vector3(room.center.x, height, room.center.z), Quaternion.Euler(90f, yaw, 0f));

        Active = true;
        Time.timeScale = 0f;
    }

    void Close(bool resume)
    {
        Active = false;
        if (lens)
        {
            lens.orthographic = savedOrthographic;
            lens.orthographicSize = savedSize;
            lens.nearClipPlane = savedNear;
            lens.farClipPlane = savedFar;
            lens.transform.SetPositionAndRotation(savedPosition, savedRotation);
        }
        if (follow) follow.enabled = true;
        if (resume) Time.timeScale = 1f;
    }

    void CollectHideMarks()
    {
        hideMarks.Clear();
        foreach (HideSpot spot in FindObjectsByType<HideSpot>())
            if (spot.isActiveAndEnabled) hideMarks.Add((spot.transform.position, spot.DisplayName));
        foreach (HideHint hint in FindObjectsByType<HideHint>())
            hideMarks.Add((hint.transform.position, hint.label));
        // The living room's dining table hides the cat without a trigger volume.
        if (!LevelInfo.Current)
        {
            GameObject table = GameObject.Find("Table");
            if (table) hideMarks.Add((BoundsOf(table).center, "Under the Table"));
        }
    }

    static Bounds BoundsOf(GameObject target)
    {
        var renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(target.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer part in renderers) bounds.Encapsulate(part.bounds);
        return bounds;
    }

    Bounds RoomBounds()
    {
        bool any = false;
        Bounds bounds = default;
        void Add(Vector3 point)
        {
            if (!any) { bounds = new Bounds(point, Vector3.zero); any = true; }
            else bounds.Encapsulate(point);
        }
        foreach (var mark in hideMarks) Add(mark.position);
        foreach (Valuable item in FindObjectsByType<Valuable>()) Add(item.transform.position);
        var cat = FindAnyObjectByType<CatController>();
        if (cat) Add(cat.transform.position);
        if (!any) bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
        bounds.Expand(new Vector3(2.8f, 0f, 2.8f));
        return bounds;
    }

    void EnsureStyles()
    {
        if (labelStyle != null) return;
        font = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        disc = MakeDisc(64);
        labelStyle = new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, wordWrap = false };
        titleStyle = new GUIStyle(labelStyle);
        legendStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleLeft };
        buttonStyle = new GUIStyle(labelStyle);
        foreach (GUIStyle style in new[] { labelStyle, titleStyle, legendStyle, buttonStyle })
            style.normal.textColor = style.hover.textColor = style.active.textColor = Color.white;
    }

    void OnGUI()
    {
        var flow = FindAnyObjectByType<GameFlowUI>();
        if (!flow || flow.State != GameFlowUI.ScreenState.Playing) return;
        EnsureStyles();
        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        if (!Active) { DrawMapButton(scale); return; }
        if (!lens) return;

        placedTags.Clear();
        float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4.5f);
        foreach (var mark in hideMarks)
            DrawMarker(mark.position, Loc.T("HIDE: ") + Loc.Item(mark.text), HideGreen, scale, 15f + 3f * pulse);

        bool showTreasures = LevelInfo.IsTutorialLevel;
        var hunt = FindAnyObjectByType<TreasureHuntUI>();
        int remaining = 0;
        if (hunt)
            foreach (Valuable treasure in hunt.SelectedTreasures)
            {
                if (!treasure || treasure.IsDestroyed) continue;
                remaining++;
                if (showTreasures)
                    DrawMarker(treasure.transform.position, Loc.T("FIND: ") + Loc.Item(treasure.itemName), TreasureGold, scale, 14f + 4f * (1f - pulse));
            }

        var cat = FindAnyObjectByType<CatController>();
        if (cat) DrawMarker(cat.transform.position, GameFlowUI.CatName, CatOrange, scale, 17f);

        // Header and legend.
        float width = Mathf.Min(620f * scale, Screen.width - 24f * scale);
        Rect header = new(Screen.width * .5f - width * .5f, Screen.height - Screen.safeArea.yMax + 14f * scale, width, 58f * scale);
        Tile(header, new Color(Cocoa.r, Cocoa.g, Cocoa.b, .94f));
        titleStyle.fontSize = Mathf.RoundToInt(27f * scale);
        string level = LevelInfo.Current ? LevelInfo.Current.displayName : "Living Room";
        GUI.Label(header, Loc.F("MAP  -  {0}  -  PAUSED", Loc.T(level).ToUpperInvariant()), titleStyle);

        string treasureLine = showTreasures ? Loc.T("Gold = items to find") : Loc.F("{0} treasure(s) left - no item hints here", remaining);
        float legendWidth = Mathf.Min(760f * scale, Screen.width - 24f * scale);
        Rect legend = new(Screen.width * .5f - legendWidth * .5f,
            Screen.height - Screen.safeArea.yMin - 62f * scale, legendWidth, 48f * scale);
        Tile(legend, new Color(Cocoa.r, Cocoa.g, Cocoa.b, .94f));
        labelStyle.fontSize = Mathf.RoundToInt(19f * scale);
        GUI.Label(legend, Loc.F("Green = hiding places   |   {0}   |   TAB / tap to return", treasureLine), labelStyle);
        // Any tap outside a label returns to the cat.
        if (Event.current.type == EventType.MouseDown) { toggleRequested = true; Event.current.Use(); }
    }

    void DrawMapButton(float scale)
    {
        Rect button = new(Screen.safeArea.xMin + 18f * scale,
            Screen.height - Screen.safeArea.yMax + 240f * scale, 150f * scale, 44f * scale);
        bool urgent = OwnerAlert.I && OwnerAlert.I.IsWarning;
        float pulse = urgent ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 9f) : 0f;
        Tile(new Rect(button.x + 2f * scale, button.y + 3f * scale, button.width, button.height), new Color(0f, 0f, 0f, .25f));
        Tile(button, Color.Lerp(Cream, TreasureGold, pulse));
        buttonStyle.fontSize = Mathf.RoundToInt(20f * scale);
        buttonStyle.normal.textColor = buttonStyle.hover.textColor = buttonStyle.active.textColor = Cocoa;
        GUI.Label(button, Loc.T("MAP  [Tab]"), buttonStyle);
        if (GUI.Button(button, GUIContent.none, GUIStyle.none)) toggleRequested = true;
    }

    void DrawMarker(Vector3 world, string text, Color colour, float scale, float radius)
    {
        Vector3 screen = lens.WorldToScreenPoint(world);
        Vector2 centre = new(screen.x, Screen.height - screen.y);
        float r = radius * scale;
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, .35f);
        GUI.DrawTexture(new Rect(centre.x - r - 3f * scale, centre.y - r - 1f * scale, (r + 3f * scale) * 2f, (r + 3f * scale) * 2f), disc);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(centre.x - r - 2f * scale, centre.y - r - 2f * scale, (r + 2f * scale) * 2f, (r + 2f * scale) * 2f), disc);
        GUI.color = colour;
        GUI.DrawTexture(new Rect(centre.x - r, centre.y - r, r * 2f, r * 2f), disc);
        GUI.color = old;

        labelStyle.fontSize = Mathf.RoundToInt(17f * scale);
        Vector2 size = labelStyle.CalcSize(new GUIContent(text));
        Rect tag = new(centre.x - size.x * .5f - 10f * scale, centre.y - r - 34f * scale, size.x + 20f * scale, 27f * scale);
        tag.x = Mathf.Clamp(tag.x, 4f, Screen.width - tag.width - 4f);
        // Neighbouring markers stack their labels instead of covering each other.
        for (int pass = 0; pass < 6; pass++)
        {
            bool moved = false;
            foreach (Rect other in placedTags)
                if (other.Overlaps(tag)) { tag.y = other.y - tag.height - 3f * scale; moved = true; }
            if (!moved) break;
        }
        placedTags.Add(tag);
        Tile(tag, new Color(colour.r * .55f, colour.g * .55f, colour.b * .55f, .96f));
        GUI.Label(tag, text, labelStyle);
    }

    void Tile(Rect rect, Color colour)
    {
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, rect.height * .36f);
    }

    static string Pretty(string name) =>
        System.Text.RegularExpressions.Regex.Replace(name ?? "Treasure", "([a-z])([A-Z])", "$1 $2");

    static Texture2D MakeDisc(int size)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        float half = size * .5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(half, half));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(half - distance)));
            }
        texture.Apply();
        return texture;
    }
}
