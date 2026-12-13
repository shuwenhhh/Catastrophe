using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MenuPressOnlyValidation
{
    const string Folder="Validation/MenuPressOnly";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static GameFlowUI flow;
    static GameFlowUI.ScreenState original;
    static bool records,confirm,paused;
    static int phase,page;
    static double deadline;
    static string history,save;
    static MenuPressOnlyValidation(){EditorApplication.update+=Tick;}
    static object Get(string key)=>typeof(GameFlowUI).GetField(key,Flags).GetValue(flow);
    static void Set(string key,object value)=>typeof(GameFlowUI).GetField(key,Flags).SetValue(flow,value);
    static void Call(string key,params object[] args)=>typeof(GameFlowUI).GetMethod(key,Flags).Invoke(flow,args);
    static void Check(bool ok,string message)=>File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+message+"\n");
    static void Capture(string name){var t=ScreenCapture.CaptureScreenshotAsTexture();if(t){File.WriteAllBytes(Folder+"/"+name+".png",t.EncodeToPNG());UnityEngine.Object.Destroy(t);}}
    static void Restore(){if(flow){Call("ClearMenuFeedback");Set("showingRecords",records);Set("confirmingNew",confirm);Set("recordsPage",page);Call("SetState",original);}EditorApplication.isPaused=paused;phase=0;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Folder+"/run.request")) {
            File.Delete(Folder+"/run.request");File.WriteAllText(Folder+"/report.txt","");
            flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if(!Application.isPlaying||!flow){Check(false,"Live Play Mode required");return;}
            original=flow.State;records=(bool)Get("showingRecords");confirm=(bool)Get("confirmingNew");page=(int)Get("recordsPage");
            save=PlayerPrefs.GetString(GameSaveStore.SaveKey,"");history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
            paused=EditorApplication.isPaused;EditorApplication.isPaused=false;
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Call("SetState",GameFlowUI.ScreenState.MainMenu);Call("RefreshMenuData");Call("ClearMenuFeedback");
            Set("showingRecords",false);Set("confirmingNew",false);
            phase=1;deadline=EditorApplication.timeSinceStartup+.8;
        }
        if(phase==0)return;
        if(phase==2)Set("menuFeedbackStart",Time.unscaledTime-.16f);
        EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.timeSinceStartup<deadline)return;
        try {
            if(phase==1) {
                Check((int)Get("menuFeedbackIndex")==-1&&(int)Get("menuPressedIndex")==-1,"Idle has no pressed or selected option");
                Check(((Texture2D)Get("coverArt")).name=="CatastropheMainMenuClean","Menu uses clean background without painted buttons");
                Check(Get("liveMenuLabel")!=null,"Independent rounded text is rendered");Capture("idle");
                Call("QueueMenuFeedback",2);phase=2;deadline=EditorApplication.timeSinceStartup+.5;
            }else if(phase==2) {
                Check((int)Get("menuFeedbackIndex")==2,"Only clicked Game Records option receives feedback");Capture("pressed");
                phase=3;deadline=EditorApplication.timeSinceStartup+.6;
            }else {
                Set("menuFeedbackStart",Time.unscaledTime-.5f);
                Call("UpdateMenuFeedback");
                Check((int)Get("menuFeedbackIndex")==-1&&(bool)Get("showingRecords"),"Feedback clears automatically and opens records");
                Check(PlayerPrefs.GetString(GameSaveStore.SaveKey,"")==save&&PlayerPrefs.GetString(GameSaveStore.HistoryKey,"")==history,"Save and history unchanged");
                Restore();
            }
        }catch(Exception e){Check(false,e.ToString());Restore();}
    }
}
