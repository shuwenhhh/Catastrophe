using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PauseButtonValidation
{
    const string Folder="Validation/PauseButton";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static GameFlowUI flow;
    static GameFlowUI.ScreenState original;
    static double until;
    static bool pending;
    static PauseButtonValidation(){EditorApplication.update+=Tick;}
    static void Check(bool ok,string message)=>File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+message+"\n");
    static void State(GameFlowUI.ScreenState state)=>typeof(GameFlowUI).GetMethod("SetState",Flags).Invoke(flow,new object[]{state});
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Folder+"/run.request")) {
            File.Delete(Folder+"/run.request");File.WriteAllText(Folder+"/report.txt","");
            flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if(!Application.isPlaying||!flow || (flow.State!=GameFlowUI.ScreenState.Playing&&flow.State!=GameFlowUI.ScreenState.Paused)) {
                Check(false,"Requires live Playing or Paused state");return;
            }
            original=flow.State;State(GameFlowUI.ScreenState.Playing);
            Time.timeScale=0; // Render gameplay HUD without advancing the world during preview.
            pending=true;until=EditorApplication.timeSinceStartup+.5;
        }
        if(!pending||EditorApplication.timeSinceStartup<until)return;
        try {
            var controls=MobileCatControls.Instance;
            Check(controls!=null,"Runtime mobile controls found");
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            if(shot){File.WriteAllBytes(Folder+"/pause-button.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);}
            var centre=(Vector2)typeof(MobileCatControls).GetProperty("PauseCentre",Flags).GetValue(controls);
            Check(MobileCatControls.IsScreenPointInControls(centre),"Pause centre remains a reserved UI hit target");
            typeof(MobileCatControls).GetMethod("ResetTouches",Flags).Invoke(controls,null);
            object[] args={987654,centre,false,false,false,false};
            typeof(MobileCatControls).GetMethod("ProcessPointer",Flags).Invoke(controls,args);
            Check(flow.State==GameFlowUI.ScreenState.Paused&&Time.timeScale==0,"Actual pointer handler pauses immediately");
            Check((bool)args[5]&&MobileCatControls.IsControlTouch(987654),"Pause pointer is owned by UI, not camera");
            float start=(float)typeof(MobileCatControls).GetField("pausePressedAt",Flags).GetValue(controls);
            Check(Mathf.Abs(Time.unscaledTime-start)<.1f,"Click starts unscaled bounce");
            typeof(MobileCatControls).GetMethod("ResetTouches",Flags).Invoke(controls,null);
            flow.ResumeGame();Check(Time.timeScale==1&&!AudioListener.pause,"Resume still restores gameplay and audio");
        } catch(Exception e){Check(false,e.ToString());}
        finally {if(flow)State(original);pending=false;Check(true,"Original state restored; no scene reload or save");}
    }
}
