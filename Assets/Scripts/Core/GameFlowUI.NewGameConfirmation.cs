using UnityEngine;

public sealed partial class GameFlowUI
{
    Font confirmationFont;
    Texture2D restartMark;
    GUIStyle confirmationTitle,confirmationCopy,confirmationAction;
    static readonly Color ConfirmationInk=new Color(.36f,.25f,.19f);
    static readonly Color ConfirmationCream=new Color(1f,.975f,.925f);
    static readonly Color ConfirmationOrange=new Color(.75f,.36f,.26f);

    // Layout uses the same 900-high logical canvas as the existing cover.
    public static Rect NewConfirmationLayout(Vector2 screen,Rect safe,out float scale)
    {
        scale=screen.y/900f;
        var logical=new Rect(safe.x/scale,(screen.y-safe.yMax)/scale,safe.width/scale,safe.height/scale);
        float fit=Mathf.Min(1f,(logical.width-32f)/540f,(logical.height-80f)/316f);
        return new Rect(logical.center.x-270f*fit,logical.center.y-146f*fit,540f*fit,316f*fit);
    }
    void SetupConfirmation()
    {
        if(confirmationTitle!=null)return;
        confirmationFont=Resources.Load<Font>("Fonts/LilitaOne-Regular");
        confirmationTitle=new GUIStyle(coverPanelTitle){font=confirmationFont,fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleCenter,
            normal={textColor=ConfirmationInk.linear}};
        confirmationCopy=new GUIStyle(coverCopy){alignment=TextAnchor.MiddleCenter,wordWrap=true,
            normal={textColor=new Color(.46f,.38f,.32f).linear}};
        confirmationAction=new GUIStyle(confirmationTitle);
        restartMark=MakeRestartMark();
    }
    void DrawNewConfirmation(float width)
    {
        SetupConfirmation();
        GUI.color=Color.white;
        CaughtTile(new Rect(0,0,width,900),new Color(.23f,.16f,.12f,.36f),0);
        Rect p=NewConfirmationLayout(new Vector2(Screen.width,Screen.height),Screen.safeArea,out _);
        float s=p.width/540f;
        CaughtTile(new Rect(p.x,p.y+5*s,p.width,p.height),new Color(.25f,.15f,.10f,.18f),28*s);
        CaughtTile(p,ConfirmationInk,28*s);
        CaughtTile(Inset(p,1.7f*s),ConfirmationCream,26.3f*s);
        var badge=new Rect(p.center.x-47*s,p.y-35*s,94*s,94*s);
        CaughtTile(badge,ConfirmationCream,47*s);
        CaughtTile(Inset(badge,4*s),ConfirmationOrange,43*s);
        GUI.DrawTexture(new Rect(badge.center.x-28*s,badge.center.y-28*s,56*s,56*s),restartMark);
        confirmationTitle.fontSize=Mathf.RoundToInt(36*s);
        confirmationCopy.fontSize=Mathf.RoundToInt(20*s);
        confirmationAction.fontSize=Mathf.RoundToInt(28*s);
        GUI.Label(new Rect(p.x+22*s,p.y+68*s,p.width-44*s,54*s),Loc.T("Start a New Game?"),confirmationTitle);
        GUI.Label(new Rect(p.x+22*s,p.y+137*s,p.width-44*s,54*s),
            Loc.T("Your current save will be replaced.\nCompleted games will stay in Game Records."),confirmationCopy);
        Rect start=new Rect(p.x+30*s,p.y+217*s,268*s,72*s);
        Rect cancel=new Rect(p.x+320*s,p.y+217*s,190*s,72*s);
        if(ConfirmationButton(start,Loc.T("Start New Game"),true,s))OpenCatNaming();
        if(ConfirmationButton(cancel,Loc.T("Cancel"),false,s))CancelNewFromCover();
        // Consume backdrop taps; menu controls remain disabled until dismissal.
        if(Event.current.type==EventType.MouseDown||Event.current.type==EventType.MouseUp)Event.current.Use();
    }
    bool ConfirmationButton(Rect rect,string text,bool primary,float scale)
    {
        bool hover=rect.Contains(Event.current.mousePosition);
        if(!primary)
        {
            CaughtTile(new Rect(rect.x,rect.y+2*scale,rect.width,rect.height),new Color(.23f,.14f,.09f,.10f),19*scale);
            CaughtTile(rect,ConfirmationInk,18*scale);
        }
        Rect fill=primary?rect:Inset(rect,1.5f*scale);
        var color=primary?ConfirmationOrange:ConfirmationCream;
        CaughtTile(fill,hover?Color.Lerp(color,Color.white,.08f):color,17*scale);
        confirmationAction.normal.textColor=(primary?ConfirmationCream:ConfirmationInk).linear;
        GUI.Label(rect,text,confirmationAction);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none);
    }
    static Texture2D MakeRestartMark()
    {
        // Antialiased, resolution-independent circular-arrow UI symbol.
        const int size=128;var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            Vector2 p=new Vector2(x+.5f-64,y+.5f-64);
            float angle=Mathf.Atan2(p.y,p.x)*Mathf.Rad2Deg;
            if(angle<0)angle+=360;
            float stroke=(angle<=138||angle>=205)?Mathf.Abs(p.magnitude-45)-5.5f:100f;
            Vector2 a=new Vector2(-46,-28),b=new Vector2(-44,-3),c=new Vector2(-24,-18);
            float d0=Cross(b-a,p-a),d1=Cross(c-b,p-b),d2=Cross(a-c,p-c);
            bool inside=(d0>=0&&d1>=0&&d2>=0)||(d0<=0&&d1<=0&&d2<=0);
            float edge=Mathf.Min(Segment(p,a,b),Segment(p,b,c),Segment(p,c,a));
            float distance=Mathf.Min(stroke,inside?-edge:edge);
            pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(.5f-distance));
        }
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="New game restart symbol",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        texture.SetPixels(pixels);texture.Apply(false,true);return texture;
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
    static float Segment(Vector2 p,Vector2 a,Vector2 b)=>Vector2.Distance(p,a+(b-a)*Mathf.Clamp01(Vector2.Dot(p-a,b-a)/(b-a).sqrMagnitude));
}
