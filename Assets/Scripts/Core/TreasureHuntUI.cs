using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Minimal objective card for the authored hidden treasures. It intentionally
// contains no hints or markers: the player still has to search the room.
public sealed class TreasureHuntUI : MonoBehaviour
{
    public const int TreasuresPerRun = 3;
    public const int MinimumTreasureValue = 100;
    public IReadOnlyList<Valuable> SelectedTreasures => treasures;
    public bool HasActiveHunt => treasures.Count > 0;

    static readonly Color Cocoa = new(.30f, .15f, .08f);
    static readonly Color Cream = new(1f, .97f, .89f, .96f);
    static readonly Color Found = new(.35f, .55f, .28f);

    readonly List<Valuable> treasures = new();
    readonly HashSet<Valuable> chimedTreasures = new();
    Canvas canvas;
    RectTransform card;
    Text heading;
    Text objectives;
    Font font;
    Canvas victoryCanvas;
    RectTransform victoryArtwork;
    bool victoryShown;

    public bool VictoryVisible => victoryCanvas && victoryCanvas.enabled;
    public Button PlayAgainButton { get; private set; }
    public Button MainMenuButton { get; private set; }

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasObject = new GameObject("Treasure hunt HUD", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 91;

        card = Rect("Find this run", canvasObject.transform);
        var background = card.gameObject.AddComponent<Image>();
        background.color = Cream;
        background.raycastTarget = false;

        heading = Label("Heading", card, new Rect(18, 10, 244, 24), "FIND THIS RUN", 17, Cocoa);
        objectives = Label("Treasure list", card, new Rect(18, 38, 244, 78), string.Empty, 17, Cocoa);
        objectives.verticalOverflow = VerticalWrapMode.Overflow;
        canvas.enabled = false;
        BuildVictoryScreen();
    }

    public static List<Valuable> EligibleTreasures()
    {
        var candidates = new List<Valuable>();
        foreach (var item in FindObjectsByType<Valuable>(FindObjectsSortMode.None))
            if (item.isActiveAndEnabled && !item.IsDestroyed && item.GetComponent<Rigidbody>() &&
                GameManager.UsdValue(item.chaosValue, item.itemName) >= MinimumTreasureValue)
                candidates.Add(item);
        return candidates;
    }

    public void StartNewHunt()
    {
        var candidates = EligibleTreasures();
        var random = new System.Random(System.Guid.NewGuid().GetHashCode());
        treasures.Clear();
        chimedTreasures.Clear();
        victoryShown = false;
        for (int i = 0; i < Mathf.Min(TreasuresPerRun, candidates.Count); i++)
        {
            int chosen = random.Next(i, candidates.Count);
            (candidates[i], candidates[chosen]) = (candidates[chosen], candidates[i]);
            treasures.Add(candidates[i]);
        }
    }

    public List<string> CaptureTargets() => treasures.ConvertAll(v => GameSaveStore.ObjectKey(v.transform));

    public void RestoreTargets(List<string> keys, Dictionary<string, Valuable> props)
    {
        treasures.Clear();
        chimedTreasures.Clear();
        foreach (var key in keys)
        {
            var treasure=props[key];treasures.Add(treasure);
            // Loading already completed objectives is silent.
            if(treasure && treasure.IsDestroyed)chimedTreasures.Add(treasure);
        }
        victoryShown = false;
    }

    void PlayNewTreasureChimes()
    {
        if(!GameFlowUI.GameplayInputEnabled)return;
        bool allComplete=treasures.Count>0;
        foreach(var treasure in treasures)
            if(!treasure||!treasure.IsDestroyed)allComplete=false;
        foreach(var treasure in treasures)
        {
            if(!treasure||!treasure.IsDestroyed||!chimedTreasures.Add(treasure))continue;
            if(allComplete)continue; // The victory melody replaces the final target's chime.
            var sound=GetComponent<TreasureCompletionSound>();
            if(!sound)sound=gameObject.AddComponent<TreasureCompletionSound>();
            sound.Play();
        }
    }

    void LateUpdate()
    {
        if (!canvas) return;
        var flow=FindAnyObjectByType<GameFlowUI>();
        victoryCanvas.enabled=flow && flow.State==GameFlowUI.ScreenState.TreasureVictory;
        if(victoryCanvas.enabled)LayoutVictory();
        canvas.enabled = GameFlowUI.GameplayInputEnabled;
        if (!canvas.enabled) return;
        PlayNewTreasureChimes();

        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        card.localScale = new Vector3(scale, scale, 1f);
        // This card is scaled directly (unlike the HUD's scaled parent), so
        // its anchored offset must stay in screen pixels.
        float left = Screen.safeArea.xMin + 18f * scale;
        float top = Screen.height - Screen.safeArea.yMax + 106f * scale;
        Place(card, new Rect(left, top, 280, 126));

        int found = 0;
        var lines = new System.Text.StringBuilder();
        foreach (Valuable treasure in treasures)
        {
            bool complete = treasure && treasure.IsDestroyed;
            if (complete) found++;
            string displayName = treasure && !string.IsNullOrWhiteSpace(treasure.itemName)
                ? treasure.itemName : "Hidden treasure";
            displayName = System.Text.RegularExpressions.Regex.Replace(displayName, "([a-z])([A-Z])", "$1 $2");
            lines.Append(complete ? "[FOUND]  " : "[ ]  ").AppendLine(displayName);
        }

        heading.text = found == treasures.Count && treasures.Count > 0
            ? "ALL TREASURES FOUND!" : $"FIND THIS RUN  {found}/{treasures.Count}";
        heading.color = found == treasures.Count && treasures.Count > 0 ? Found : Cocoa;
        objectives.text = lines.ToString().TrimEnd();

        if (!victoryShown && treasures.Count > 0 && found == treasures.Count)
            ShowVictory();
    }

    void ShowVictory()
    {
        victoryShown = true;
        canvas.enabled = false;
        FindAnyObjectByType<GameFlowUI>()?.ShowTreasureVictory();
        victoryCanvas.enabled=true;
        LayoutVictory();
    }

    void BuildVictoryScreen()
    {
        // Older menus use IMGUI and do not create a uGUI event system. Install
        // one only when absent so mouse, touchscreen and controller buttons work.
        if(!FindAnyObjectByType<EventSystem>())
        {
            var events=new GameObject("Game UI Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform,false);
        }
        var root=new GameObject("Treasure victory screen",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        victoryCanvas=root.GetComponent<Canvas>();victoryCanvas.renderMode=RenderMode.ScreenSpaceOverlay;victoryCanvas.sortingOrder=300;
        var background=new GameObject("Full screen cream and input shield",typeof(RectTransform),typeof(Image));background.transform.SetParent(root.transform,false);
        var bg=background.GetComponent<RectTransform>();bg.anchorMin=Vector2.zero;bg.anchorMax=Vector2.one;bg.offsetMin=bg.offsetMax=Vector2.zero;
        background.GetComponent<Image>().color=new Color(1f,.985f,.95f);
        victoryArtwork=new GameObject("Approved victory artwork",typeof(RectTransform),typeof(RawImage)).GetComponent<RectTransform>();
        victoryArtwork.SetParent(root.transform,false);victoryArtwork.anchorMin=victoryArtwork.anchorMax=Vector2.one*.5f;victoryArtwork.pivot=Vector2.one*.5f;victoryArtwork.sizeDelta=new Vector2(1846,852);
        victoryArtwork.GetComponent<RawImage>().texture=Resources.Load<Texture2D>("Victory/TreasureVictoryScreen");
        // The supplied art stays intact. Real touch buttons follow its exact
        // coordinates, including when the safe area/aspect ratio changes.
        PlayAgainButton=VictoryAction("Play Again",new Rect(558,710,378,98),()=>FindAnyObjectByType<GameFlowUI>()?.RestartGame());
        MainMenuButton=VictoryAction("Main Menu",new Rect(968,710,322,98),()=>FindAnyObjectByType<GameFlowUI>()?.ReturnToMainMenu());
        victoryCanvas.enabled=false;
    }

    Button VictoryAction(string name,Rect bounds,UnityEngine.Events.UnityAction action)
    {
        var rt=Rect(name,victoryArtwork);Place(rt,bounds);
        var image=rt.gameObject.AddComponent<Image>();image.color=Color.white;
        var button=rt.gameObject.AddComponent<Button>();button.targetGraphic=image;
        var colors=button.colors;colors.normalColor=Color.clear;colors.highlightedColor=new Color(1,1,1,.08f);colors.selectedColor=new Color(1,1,1,.08f);colors.pressedColor=new Color(.3f,.15f,.08f,.15f);colors.fadeDuration=.08f;button.colors=colors;
        button.onClick.AddListener(action);return button;
    }

    public static Rect VictoryLayout(Vector2 screen,Rect safe)
    {
        float scale=Mathf.Min(safe.width/1846f,safe.height/852f);
        var size=new Vector2(1846,852)*scale;
        return new Rect(safe.center-size*.5f,size);
    }
    void LayoutVictory()
    {
        var layout=VictoryLayout(new Vector2(Screen.width,Screen.height),Screen.safeArea);
        victoryArtwork.localScale=Vector3.one*(layout.width/1846f);
        victoryArtwork.anchoredPosition=layout.center-new Vector2(Screen.width,Screen.height)*.5f;
    }

    void OnDisable()
    {
        if (canvas) canvas.enabled = false;
        if (victoryCanvas) victoryCanvas.enabled = false;
    }

    Text Label(string name, Transform parent, Rect bounds, string value, int size, Color color)
    {
        RectTransform rt = Rect(name, parent);
        Place(rt, bounds);
        var label = rt.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.text = value;
        label.color = color;
        label.alignment = TextAnchor.UpperLeft;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        return rt;
    }

    static void Place(RectTransform rt, Rect bounds)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(bounds.x, -bounds.y);
        rt.sizeDelta = bounds.size;
    }
}
