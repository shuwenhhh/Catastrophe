using UnityEngine;

public sealed partial class GameFlowUI
{
    Material coverMotion;
    float coverMotionClock;
    float nextCoverBlink = 1.15f;
    float coverBlinkStarted = float.NegativeInfinity;
    float nextCoverEar = 2.4f;
    float coverEarStarted = float.NegativeInfinity;
    int coverBlinkCount;
    bool coverMotionWasVisible;
    static readonly int CoverBlinkId=Shader.PropertyToID("_Blink");
    static readonly int CoverBreathId=Shader.PropertyToID("_Breath");
    static readonly int CoverEarId=Shader.PropertyToID("_Ear");
    static readonly float[] CoverBlinkIntervals={4.1f,3.35f,4.7f,3.8f};

    void EnsureCoverMotion()
    {
        if(!coverImage||coverMotion)return;
        var template=Resources.Load<Material>("Menu/CatCoverMotion");
        if(!template)return;
        coverMotion=new Material(template){name="Main menu kitten motion (runtime)"};
        coverImage.material=coverMotion;
    }

    void UpdateCoverMotion()
    {
        bool visible=State==ScreenState.MainMenu&&coverImage&&coverCanvas&&coverCanvas.enabled;
        if(!visible){coverMotionWasVisible=false;return;}
        EnsureCoverMotion();if(!coverMotion)return;
        if(!coverMotionWasVisible)
        {
            coverMotionClock=0;coverBlinkStarted=coverEarStarted=float.NegativeInfinity;
            nextCoverBlink=1.15f;nextCoverEar=2.4f;coverBlinkCount=0;coverMotionWasVisible=true;
        }
        // MainMenu deliberately runs with timeScale=0. Keep animation local to
        // the menu and avoid affecting gameplay clocks or the global RNG.
        coverMotionClock+=Mathf.Min(Time.unscaledDeltaTime,.1f);
        if(coverMotionClock>=nextCoverBlink)
        {
            coverBlinkStarted=coverMotionClock;coverBlinkCount++;
            nextCoverBlink=coverMotionClock+CoverBlinkIntervals[(coverBlinkCount-1)%CoverBlinkIntervals.Length];
        }
        if(coverMotionClock>=nextCoverEar)
        {coverEarStarted=coverMotionClock;nextCoverEar=coverMotionClock+7.1f;}
        float age=coverMotionClock-coverBlinkStarted;
        float blink=CoverBlinkEnvelope(age);
        // A rare, gentle double blink, rather than a mechanical constant loop.
        if(coverBlinkCount%3==0)blink=Mathf.Max(blink,CoverBlinkEnvelope(age-.32f));
        float earAge=coverMotionClock-coverEarStarted;
        float ear=earAge>=0&&earAge<.58f?Mathf.Sin(earAge/.58f*Mathf.PI*2)*Mathf.Sin(earAge/.58f*Mathf.PI):0;
        coverMotion.SetFloat(CoverBlinkId,blink);
        coverMotion.SetFloat(CoverBreathId,Mathf.Sin(coverMotionClock*Mathf.PI*2/3.8f));
        coverMotion.SetFloat(CoverEarId,ear);
    }

    static float CoverBlinkEnvelope(float age)
    {
        if(age<0||age>=.25f)return 0;
        if(age<.075f)return Mathf.SmoothStep(0,1,age/.075f);
        if(age<.115f)return 1;
        return 1-Mathf.SmoothStep(0,1,(age-.115f)/.135f);
    }

    void ReleaseCoverMotion()
    {
        if(coverImage)coverImage.material=null;
        if(coverMotion)Destroy(coverMotion);
    }
}
