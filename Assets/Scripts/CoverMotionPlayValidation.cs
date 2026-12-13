#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Explicit, disposable validation in the open editor. No scene or save writes.
[InitializeOnLoad]
public static class CoverMotionValidationLauncher
{
    const string Folder="Validation/CoverMotion";
    static CoverMotionValidationLauncher(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Folder+"/play.request"))
        {
            File.Delete(Folder+"/play.request");
            SessionState.SetBool("CoverMotionQA.StartedPlay",!EditorApplication.isPlaying);
            SessionState.SetBool("CoverMotionQA.Pending",true);
            if(!EditorApplication.isPlaying)EditorApplication.isPlaying=true;
        }
        if(!SessionState.GetBool("CoverMotionQA.Pending",false)||!EditorApplication.isPlaying||EditorApplication.isPaused)return;
        var flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
        if(!flow)return;
        SessionState.SetBool("CoverMotionQA.Pending",false);
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        var go=new GameObject("Disposable main menu motion QA"){hideFlags=HideFlags.DontSave};
        go.AddComponent<CoverMotionPlayValidation>();
    }
}

public sealed class CoverMotionPlayValidation:MonoBehaviour
{
    const string Folder="Validation/CoverMotion";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    GameFlowUI flow;
    bool originalRecords,originalConfirm;
    GameFlowUI.ScreenState originalState;
    bool capturedState;
    readonly List<string> log=new List<string>();
    object Get(string key)=>typeof(GameFlowUI).GetField(key,Flags).GetValue(flow);
    void Set(string key,object value)=>typeof(GameFlowUI).GetField(key,Flags).SetValue(flow,value);
    void Call(string key,params object[] args)=>typeof(GameFlowUI).GetMethod(key,Flags).Invoke(flow,args);
    void Check(bool value,string message)=>log.Add((value?"PASS ":"FAIL ")+message);

    IEnumerator Start()
    {
        var run=Run();
        while(true)
        {
            object next;
            try{if(!run.MoveNext())break;next=run.Current;}
            catch(Exception e){Check(false,e.ToString());break;}
            yield return next;
        }
        (run as IDisposable)?.Dispose();
        if(capturedState&&flow)
        {
            Call("ClearMenuFeedback");Set("showingRecords",originalRecords);Set("confirmingNew",originalConfirm);
            Call("SetState",originalState);
        }
        File.WriteAllLines(Folder+"/play-report.txt",log);
        bool stop=SessionState.GetBool("CoverMotionQA.StartedPlay",false);
        SessionState.SetBool("CoverMotionQA.StartedPlay",false);
        Destroy(gameObject);
        if(stop)EditorApplication.isPlaying=false;
    }

    IEnumerator Run()
    {
        yield return new WaitForSecondsRealtime(.8f);
        flow=FindAnyObjectByType<GameFlowUI>();
        if(!flow||flow.State!=GameFlowUI.ScreenState.MainMenu)
        {Check(false,"Start this preview from the main menu to preserve an active game.");yield break;}
        originalState=flow.State;originalRecords=(bool)Get("showingRecords");originalConfirm=(bool)Get("confirmingNew");capturedState=true;
        string save=PlayerPrefs.GetString(GameSaveStore.SaveKey,"");
        string history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
        Set("showingRecords",false);Set("confirmingNew",false);Call("ClearMenuFeedback");Set("coverMotionWasVisible",false);
        yield return null;
        var mat=(Material)Get("coverMotion");var art=(RawImage)Get("coverImage");var canvas=(Canvas)Get("coverCanvas");
        Check(mat&&art.material==mat&&mat.shader.isSupported,"Runtime menu uses the supported animated artwork material");
        if(!mat)yield break;
        Check(Time.timeScale==0,"Main menu freezes gameplay while animation uses real time");
        Check((int)Get("menuFeedbackIndex")==-1&&(int)Get("menuPressedIndex")==-1,"Idle menu has no button highlight");
        Rect originalRect=art.rectTransform.rect;
        int w=960,h=Mathf.RoundToInt(w*(float)Screen.height/Screen.width);
        var full=RenderTexture.GetTemporary(Screen.width,Screen.height,0);
        var small=RenderTexture.GetTemporary(w,h,0);
        var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        var timing=new List<string>();
        var frames=new List<byte[]>();
        float start=Time.unscaledTime,next=0,maxBlink=0,minBlink=1,maxEar=0,minBreath=1,maxBreath=-1;
        int count=0;bool stable=true,paused=true;
        try
        {
            while(Time.unscaledTime-start<4.1f)
            {
                yield return new WaitForEndOfFrame();
                float t=Time.unscaledTime-start;
                float b=mat.GetFloat("_Blink");maxBlink=Mathf.Max(maxBlink,b);minBlink=Mathf.Min(minBlink,b);
                maxEar=Mathf.Max(maxEar,Mathf.Abs(mat.GetFloat("_Ear")));
                minBreath=Mathf.Min(minBreath,mat.GetFloat("_Breath"));maxBreath=Mathf.Max(maxBreath,mat.GetFloat("_Breath"));
                stable&=art.rectTransform.rect==originalRect;paused&=Time.timeScale==0;
                if(t<next)continue;next=t+1f/30;
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                if(SystemInfo.graphicsUVStartsAtTop)Graphics.Blit(full,small,new Vector2(1,-1),new Vector2(0,1));
                else Graphics.Blit(full,small);
                RenderTexture.active=small;
                pixels.ReadPixels(new Rect(0,0,w,h),0,0);pixels.Apply();RenderTexture.active=previous;
                string name="live-"+(count++).ToString("D3")+".png";
                frames.Add(pixels.GetRawTextureData());
                timing.Add(name+","+t.ToString("F4",CultureInfo.InvariantCulture)+","+b.ToString("F4",CultureInfo.InvariantCulture));
            }
            for(int i=0;i<frames.Count;i++)
            {
                pixels.LoadRawTextureData(frames[i]);pixels.Apply();
                File.WriteAllBytes(Folder+"/live-"+i.ToString("D3")+".png",pixels.EncodeToPNG());
            }
        }
        finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(full);RenderTexture.ReleaseTemporary(small);Destroy(pixels);}
        File.WriteAllLines(Folder+"/timing.csv",timing);
        Check(maxBlink>.98f&&minBlink==0,"Live kitten fully closes and reopens its eyes");
        Check(maxEar>.2f&&maxBreath>.9f&&minBreath<-.9f,"Subtle breathing and ear twitch run in live menu");
        Check(stable&&paused,"Artwork layout stays fixed and gameplay remains frozen throughout preview");
        float clock=(float)Get("coverMotionClock");Set("confirmingNew",true);
        yield return new WaitForSecondsRealtime(.4f);
        Check((float)Get("coverMotionClock")>clock+.2f&&canvas.enabled,"Animation continues behind New Game confirmation");
        Set("confirmingNew",false);Call("QueueMenuFeedback",2);
        var audio=(AudioSource)Get("menuFeedbackAudio");
        Check((int)Get("menuFeedbackIndex")==2&&audio&&audio.isPlaying,"Records press retains its own feedback and cute sound");
        yield return new WaitForSecondsRealtime(.6f);
        Check((bool)Get("showingRecords")&&(int)Get("menuFeedbackIndex")==-1,"Records still opens after click animation");
        Set("showingRecords",false);Call("SetState",GameFlowUI.ScreenState.Paused);
        clock=(float)Get("coverMotionClock");yield return new WaitForSecondsRealtime(.3f);
        Check(!canvas.enabled&&(float)Get("coverMotionClock")==clock,"Kitten animation stops when the cover is hidden");
        Call("SetState",GameFlowUI.ScreenState.MainMenu);yield return null;
        Check(canvas.enabled&&(float)Get("coverMotionClock")<.2f&&mat.GetFloat("_Blink")==0,"Returning to menu starts with open eyes and resets motion cleanly");
        Check(PlayerPrefs.GetString(GameSaveStore.SaveKey,"")==save&&PlayerPrefs.GetString(GameSaveStore.HistoryKey,"")==history,"Existing save and records are unchanged");
    }
}
#endif
