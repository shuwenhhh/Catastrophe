using UnityEngine;

public sealed partial class GameFlowUI
{
    float pauseOpenedAt;
    GUIStyle pauseHeading, pauseCaption, pauseAction;
    static readonly Color PauseCream = new Color(1f,.977f,.925f);
    static readonly Color PauseInk = new Color(.34f,.22f,.15f);

    // All dimensions fit the safe area; UI animation runs even with gameplay paused.
    public static Rect PausePanelLayout(Vector2 screen, Rect safe, out float scale)
    {
        scale = Mathf.Min(safe.width / 600f, safe.height / 700f);
        return new Rect((safe.center.x / scale) - 250f,
            ((screen.y-safe.center.y) / scale) - 280f, 500f, 560f);
    }

    void DrawCutePause()
    {
        var matrix = GUI.matrix;
        var color = GUI.color;
        GUI.color = Color.white;
        CaughtTile(new Rect(0,0,Screen.width,Screen.height),new Color(.24f,.18f,.14f,.42f),0);
        Rect panel = PausePanelLayout(new Vector2(Screen.width,Screen.height),Screen.safeArea,out float scale);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        float enter = Mathf.Clamp01((Time.unscaledTime-pauseOpenedAt)/.22f);
        panel.y += 12f*Mathf.Pow(1-enter,3);

        if(pauseHeading==null) {
            var font=Resources.Load<Font>("Fonts/LilitaOne-Regular");
            pauseHeading=new GUIStyle(GUI.skin.label){font=font,fontSize=55,alignment=TextAnchor.MiddleCenter};
            pauseCaption=new GUIStyle(GUI.skin.label){fontSize=19,alignment=TextAnchor.MiddleCenter};
            pauseAction=new GUIStyle(pauseHeading){fontSize=29};
            SetCaughtInk(pauseHeading,PauseInk);
            SetCaughtInk(pauseCaption,new Color(.53f,.43f,.34f));
        }
        CaughtTile(new Rect(panel.x,panel.y+7,panel.width,panel.height),new Color(.22f,.15f,.10f,.18f),38);
        CaughtTile(panel,new Color(.78f,.68f,.53f),38);
        CaughtTile(Inset(panel,2),PauseCream,36);

        // Little paw medallion, drawn as rounded shapes instead of platform-dependent emoji.
        Vector2 badge=new Vector2(panel.center.x,panel.y+25);
        CaughtTile(new Rect(badge.x-46,badge.y-46,92,92),PauseCream,46);
        CaughtTile(new Rect(badge.x-37,badge.y-37,74,74),new Color(.91f,.77f,.56f),37);
        Color pawInk=new Color(.56f,.37f,.22f);
        CaughtTile(new Rect(badge.x-14,badge.y,28,22),pawInk,13);
        for(int i=0;i<4;i++)
            CaughtTile(new Rect(badge.x-25+i*13,badge.y-17-Mathf.Sin(i*Mathf.PI/3)*6,11,14),pawInk,7);

        GUI.Label(new Rect(panel.x+30,panel.y+78,panel.width-60,70),Loc.T("PAWS & RELAX"),pauseHeading);
        GUI.Label(new Rect(panel.x+30,panel.y+151,panel.width-60,32),Loc.F("{0} is taking a little break.", CatName),pauseCaption);
        Rect resume=new Rect(panel.x+60,panel.y+211,panel.width-120,68);
        Rect restart=new Rect(resume.x,resume.y+87,resume.width,resume.height);
        Rect home=new Rect(resume.x,restart.y+87,resume.width,resume.height);
        if(PauseMenuButton(resume,Loc.T("Resume"),new Color(.53f,.65f,.43f),Color.white)) ResumeGame();
        if(PauseMenuButton(restart,Loc.T("Restart"),new Color(.91f,.68f,.48f),PauseInk)) RestartGame();
        if(PauseMenuButton(home,Loc.T("Main Menu"),new Color(.95f,.90f,.79f),PauseInk)) ReturnToMainMenu();
        GUI.Label(new Rect(panel.x+30,panel.yMax-52,panel.width-60,30),Loc.T("Your mischief can wait."),pauseCaption);
        GUI.matrix=matrix;GUI.color=color;
    }

    bool PauseMenuButton(Rect rect,string label,Color fill,Color ink)
    {
        bool hover=rect.Contains(Event.current.mousePosition)&&GUI.enabled;
        Rect visual=rect;
        if(hover)visual.y-=2;
        CaughtTile(new Rect(rect.x,rect.y+4,rect.width,rect.height),new Color(.45f,.32f,.20f,.15f),28);
        CaughtTile(visual,hover?Color.Lerp(fill,Color.white,.10f):fill,28);
        SetCaughtInk(pauseAction,ink);
        GUI.Label(visual,label,pauseAction);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
}
