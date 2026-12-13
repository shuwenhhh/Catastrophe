using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RecordsStyleValidation
{
    const string Folder="Validation/RecordsStyle";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static GameFlowUI flow;
    static GameFlowUI.ScreenState state;
    static bool records,confirm,pending,editorPaused,capturing;
    static int page;
    static string history;
    static DateTime captureStarted;
    static double deadline;
    static RecordsStyleValidation(){EditorApplication.update+=Tick;}
    static object Get(string key)=>typeof(GameFlowUI).GetField(key,Flags).GetValue(flow);
    static void Set(string key,object value)=>typeof(GameFlowUI).GetField(key,Flags).SetValue(flow,value);
    static void Call(string key,params object[] args)=>typeof(GameFlowUI).GetMethod(key,Flags).Invoke(flow,args);
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Folder+"/run.request")) {
            File.Delete(Folder+"/run.request");
            flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if(!Application.isPlaying||!flow){File.WriteAllText(Folder+"/report.txt","Live Play Mode required");return;}
            state=flow.State;records=(bool)Get("showingRecords");confirm=(bool)Get("confirmingNew");page=(int)Get("recordsPage");
            history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
            editorPaused=EditorApplication.isPaused;EditorApplication.isPaused=false;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Call("SetState",GameFlowUI.ScreenState.MainMenu);Call("RefreshMenuData");
            Set("showingRecords",true);Set("confirmingNew",false);Set("recordsPage",0);
            pending=true;capturing=false;deadline=EditorApplication.timeSinceStartup+1;
        }
        if(!pending||EditorApplication.timeSinceStartup<deadline)return;
        if(!capturing)
        {
            // The screenshot is written at the end of a rendered frame. Keep
            // the records overlay open until that frame has actually landed.
            captureStarted=DateTime.UtcNow;
            ScreenCapture.CaptureScreenshot(Folder+"/records.png");
            capturing=true;deadline=EditorApplication.timeSinceStartup+1;
            return;
        }
        if(File.GetLastWriteTimeUtc(Folder+"/records.png")<=captureStarted&&
           EditorApplication.timeSinceStartup<deadline+2)return;
        try {
            File.WriteAllText(Folder+"/report.txt","Screen "+Screen.width+" x "+Screen.height+" Safe "+Screen.safeArea+"\n"+(Get("recordsFont")!=null?"PASS":"FAIL")+" Rounded records font loaded\n"+
                (PlayerPrefs.GetString(GameSaveStore.HistoryKey,"")==history?"PASS":"FAIL")+" History unchanged\n"+
                (flow.State==GameFlowUI.ScreenState.MainMenu&&(bool)Get("showingRecords")?"PASS":"FAIL")+" Records visible in live menu\n"+
                (File.GetLastWriteTimeUtc(Folder+"/records.png")>captureStarted?"PASS":"FAIL")+" Records screenshot captured\n");
        }catch(Exception e){File.WriteAllText(Folder+"/report.txt",e.ToString());}
        finally{Set("showingRecords",records);Set("confirmingNew",confirm);Set("recordsPage",page);Call("SetState",state);EditorApplication.isPaused=editorPaused;pending=capturing=false;}
    }
}
