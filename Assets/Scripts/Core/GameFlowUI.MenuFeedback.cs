using UnityEngine;

public sealed partial class GameFlowUI
{
    // Realtime is intentional: the cover freezes gameplay with timeScale = 0.
    const float MenuFeedbackDuration = .38f;
    int menuFeedbackIndex = -1;
    float menuFeedbackStart;
    AudioSource menuFeedbackAudio;
    readonly AudioClip[] menuFeedbackClips = new AudioClip[4];
    int menuPressedIndex=-1;
    GUIStyle liveMenuLabel;
    static readonly string[] MenuLabels={"New Game","Resume","Game Records","Game Rules"};
    static readonly Rect[] MenuFeedbackRegions = {
        new Rect(.099f,.375f,.284f,.10f),
        new Rect(.099f,.505f,.284f,.10f),
        new Rect(.099f,.610f,.284f,.10f),
        new Rect(.099f,.715f,.284f,.10f)
    };

    void QueueMenuFeedback(int index)
    {
        if(index==1)RefreshMenuData();
        if (index < 0 || index >= MenuLabels.Length || menuFeedbackIndex >= 0 || State != ScreenState.MainMenu ||
            showingRecords || showingRules || confirmingNew || namingCat || (index == 1 && !menuCanResume)) return;
        menuFeedbackIndex = index;
        menuFeedbackStart = Time.unscaledTime;
        if (!menuFeedbackAudio)
        {
            menuFeedbackAudio = gameObject.AddComponent<AudioSource>();
            menuFeedbackAudio.playOnAwake = false;
            menuFeedbackAudio.spatialBlend = 0;
            menuFeedbackAudio.ignoreListenerPause = true;
            menuFeedbackAudio.volume = .65f;
        }
        if (!menuFeedbackClips[index]) menuFeedbackClips[index] = CreateMenuTone(index);
        menuFeedbackAudio.PlayOneShot(menuFeedbackClips[index]);
    }

    void UpdateMenuFeedback()
    {
        if (menuFeedbackIndex < 0) return;
        if (State != ScreenState.MainMenu) { ClearMenuFeedback(); return; }
        if (Time.unscaledTime - menuFeedbackStart < MenuFeedbackDuration) return;
        int action = menuFeedbackIndex;
        ClearMenuFeedback();
        if (action == 0) RequestNewFromCover();
        else if (action == 1)
        {
            // A save can disappear/change during feedback. Stay on the cover and
            // disable Resume quietly instead of leaving an error across the art.
            if (!ResumeSavedGame()) { RefreshMenuData(); menuCanResume=false; }
        }
        else if (action == 2) { RefreshMenuData(); recordsPage = 0; showingRecords = true; }
        else showingRules = true;
    }

    void ClearMenuFeedback()
    {
        menuFeedbackIndex = -1;
        menuPressedIndex = -1;
    }

    void DrawLiveMenuButton(Rect r,int index,bool enabled,bool pressed,bool feedback)
    {
        liveMenuLabel ??= new GUIStyle(GUI.skin.label) {
            font=Resources.Load<Font>("Fonts/LilitaOne-Regular"),alignment=TextAnchor.MiddleCenter,
            fontStyle=FontStyle.Normal
        };
        float pulse=feedback?Mathf.Sin(Mathf.Clamp01((Time.unscaledTime-menuFeedbackStart)/MenuFeedbackDuration)*Mathf.PI):0;
        float size=pressed?.96f:1+.035f*pulse;
        Rect visual=new Rect(r.center-r.size*size*.5f,r.size*size);
        // No background at rest or on hover. Only a real press/click lights this option.
        if(pressed||feedback)CaughtTile(visual,new Color(.51f,.63f,.40f),visual.height*.5f);
        liveMenuLabel.fontSize=Mathf.RoundToInt(r.height*.54f*size);
        SetCaughtInk(liveMenuLabel,!enabled?new Color(.66f,.60f,.52f):
            pressed||feedback?new Color(1f,.985f,.94f):new Color(.29f,.15f,.08f));
        // GUI.enabled's editor skin tint must not introduce a rectangular disabled overlay.
        bool wasEnabled=GUI.enabled;GUI.enabled=true;
        GUI.Label(visual,Loc.T(MenuLabels[index]),liveMenuLabel);
        GUI.enabled=wasEnabled;
    }

    void DrawMenuFeedback(Rect art, float scale)
    {
        if (menuFeedbackIndex < 0) return;
        float t = Mathf.Clamp01((Time.unscaledTime - menuFeedbackStart) / MenuFeedbackDuration);
        Rect n = MenuFeedbackRegions[menuFeedbackIndex];
        Rect r = new Rect(art.x+n.x*art.width, art.y+n.y*art.height, n.width*art.width, n.height*art.height);
        float lift = Mathf.Sin(t*Mathf.PI)*(menuFeedbackIndex==0 ? 25 : menuFeedbackIndex==1 ? 12 : 18);
        Vector2 paw = new Vector2(r.x-24, r.center.y-lift);
        Color color = new Color(1f,.63f,.36f, Mathf.Sin(t*Mathf.PI));
        MenuPawOval(new Rect(paw.x-10,paw.y,20,16),color);
        for(int i=0;i<4;i++)
            MenuPawOval(new Rect(paw.x-18+i*9,paw.y-12-Mathf.Sin(i*Mathf.PI/3)*4,8,10),color);
    }

    static void MenuPawOval(Rect r, Color color)
    {
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color.linear,0,20);
    }

    // Small cached mono clips; no external packages, files, or per-frame audio allocation.
    static AudioClip CreateMenuTone(int kind)
    {
        const int rate = 44100;
        var data = new float[Mathf.CeilToInt(rate*.46f)];
        if(kind==0) {
            AddMenuTone(data,rate,0,.16f,480,780,.12f);
            AddMenuTone(data,rate,.13f,.25f,1046,1046,.085f);
            AddMenuTone(data,rate,.19f,.20f,1568,1568,.035f);
        } else if(kind==1) {
            AddMenuTone(data,rate,0,.25f,280,430,.12f);
            AddMenuTone(data,rate,.13f,.18f,620,390,.075f);
        } else {
            AddMenuTone(data,rate,0,.12f,740,740,.07f);
            AddMenuTone(data,rate,.09f,.12f,988,988,.07f);
            AddMenuTone(data,rate,.18f,.25f,1318,1318,.075f);
        }
        var clip = AudioClip.Create(new[]{"Menu - Happy chime","Menu - Soft bubble","Menu - Record notes","Menu - Rules notes"}[kind],data.Length,1,rate,false);
        clip.SetData(data,0);
        return clip;
    }
    static void AddMenuTone(float[] data,int rate,float start,float duration,float from,float to,float gain)
    {
        double phase=0;
        int offset=Mathf.RoundToInt(start*rate), count=Mathf.RoundToInt(duration*rate);
        for(int i=0;i<count && offset+i<data.Length;i++) {
            float t=(float)i/count;
            phase+=2*System.Math.PI*Mathf.Lerp(from,to,t)/rate;
            float envelope=Mathf.Min(1,i/(rate*.012f))*Mathf.Pow(1-t,2);
            data[offset+i]+=(float)System.Math.Sin(phase)*envelope*gain;
        }
    }
    void ReleaseMenuFeedback()
    {
        foreach(var clip in menuFeedbackClips) if(clip) Destroy(clip);
    }
}
