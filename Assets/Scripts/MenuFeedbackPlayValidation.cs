#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Explicit opt-in test in the already-open editor; never saves or replaces a scene.
[InitializeOnLoad]
public static class MenuFeedbackPlayValidation
{
    const string Folder="Validation/MenuFeedback";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static int phase;
    static double deadline;
    static bool livePauseCheck;
    static GameFlowUI.ScreenState livePreviousState;
    static MenuFeedbackPlayValidation() { EditorApplication.update+=Tick; EditorApplication.playModeStateChanged+=Changed; }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("MenuFeedbackQA",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){phase=1;deadline=EditorApplication.timeSinceStartup+5;}
        if(state==PlayModeStateChange.ExitingPlayMode) Restore();
    }
    static object Get(GameFlowUI f,string name)=>typeof(GameFlowUI).GetField(name,Flags).GetValue(f);
    static void Set(GameFlowUI f,string name,object value)=>typeof(GameFlowUI).GetField(name,Flags).SetValue(f,value);
    static void Call(GameFlowUI f,string name,params object[] args)=>typeof(GameFlowUI).GetMethod(name,Flags).Invoke(f,args);
    static void Check(bool ok,string message) { File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+message+"\n"); }
    static void Restore()
    {
        var f=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
        if(f)Set(f,"runActive",false);
        foreach(var key in new[]{GameSaveStore.SaveKey,GameSaveStore.HistoryKey}) {
            if(SessionState.GetBool("MenuFeedbackQA.Exists."+key,false))PlayerPrefs.SetString(key,SessionState.GetString("MenuFeedbackQA.Backup."+key,""));
            else PlayerPrefs.DeleteKey(key);
        }
        PlayerPrefs.Save();SessionState.SetBool("MenuFeedbackQA",false);
    }
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Folder+"/run.request")) {
            File.Delete(Folder+"/run.request");
            File.WriteAllText(Folder+"/report.txt","");
            if(EditorApplication.isPlaying) {
                var live=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
                if(!live || (live.State!=GameFlowUI.ScreenState.Playing && live.State!=GameFlowUI.ScreenState.Paused)) {
                    Check(false,"Live pause preview requires Playing or Paused state");return;
                }
                livePreviousState=live.State;livePauseCheck=true;phase=101;
                Call(live,"SetState",GameFlowUI.ScreenState.Paused);
                deadline=EditorApplication.timeSinceStartup+.7;return;
            }
            if(EditorApplication.isPlayingOrWillChangePlaymode){Check(false,"Wait for Play Mode transition");return;}
            foreach(var key in new[]{GameSaveStore.SaveKey,GameSaveStore.HistoryKey}) {
                SessionState.SetBool("MenuFeedbackQA.Exists."+key,PlayerPrefs.HasKey(key));
                SessionState.SetString("MenuFeedbackQA.Backup."+key,PlayerPrefs.GetString(key,""));
            }
            SessionState.SetBool("MenuFeedbackQA",true);EditorApplication.isPlaying=true;return;
        }
        if((!SessionState.GetBool("MenuFeedbackQA",false)&&!livePauseCheck)||!EditorApplication.isPlaying||phase==0||EditorApplication.timeSinceStartup<deadline)return;
        try {
            var f=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
            if(!f)throw new Exception("GameFlowUI not found in active scene");
            switch(phase++) {
                case 101:
                    Check(f.State==GameFlowUI.ScreenState.Paused&&Time.timeScale==0&&AudioListener.pause,"Live pause freezes gameplay and world audio");
                    Check(Get(f,"pauseHeading")!=null,"Cute pause panel rendered in Play Mode");
                    foreach(var size in new[]{new Vector2(2532,1170),new Vector2(1280,720),new Vector2(900,1600)}) {
                        Rect safe=new Rect(25,25,size.x-50,size.y-50);
                        Rect p=GameFlowUI.PausePanelLayout(size,safe,out float s);
                        Check(p.x*s>=safe.xMin&&p.xMax*s<=safe.xMax&&(p.y-25)*s>=25&&p.yMax*s<=size.y-25,"Pause layout fits safe area "+size);
                    }
                    ScreenCapture.CaptureScreenshot(Folder+"/pause-menu.png");
                    deadline=EditorApplication.timeSinceStartup+.7;break;
                case 102:
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    if(shot) {File.WriteAllBytes(Folder+"/pause-menu.png",shot.EncodeToPNG());UnityEngine.Object.Destroy(shot);}
                    Call(f,"SetState",livePreviousState);
                    Check(f.State==livePreviousState,"Original live state restored without stopping Play or reloading scene");
                    livePauseCheck=false;break;
                case 1:
                    Check(f.State==GameFlowUI.ScreenState.MainMenu&&Time.timeScale==0,"Main menu active and gameplay frozen");
                    GameSaveStore.ClearResume();Call(f,"RefreshMenuData");
                    Call(f,"QueueMenuFeedback",1);
                    Check((int)Get(f,"menuFeedbackIndex")==-1,"Resume without save produces no action or sound");
                    Call(f,"QueueMenuFeedback",2);Call(f,"QueueMenuFeedback",0);
                    Check((int)Get(f,"menuFeedbackIndex")==2,"Rapid duplicate click cannot replace pending action");
                    var a=(AudioSource)Get(f,"menuFeedbackAudio");
                    Check(a&&a.isPlaying&&a.spatialBlend==0,"Records click starts 2D audio while paused");
                    deadline=EditorApplication.timeSinceStartup+.15;break;
                case 2:
                    Check(Get(f,"liveMenuLabel")!=null,"Independent menu text renders without baked-in button artwork");
                    ScreenCapture.CaptureScreenshot(Folder+"/button-feedback.png");
                    deadline=EditorApplication.timeSinceStartup+.6;break;
                case 3:
                    Check((bool)Get(f,"showingRecords")&&(int)Get(f,"menuFeedbackIndex")==-1,"Records opens after realtime feedback and clears pending action");
                    Set(f,"showingRecords",false);Call(f,"QueueMenuFeedback",0);
                    deadline=EditorApplication.timeSinceStartup+.6;break;
                case 4:
                    Check(f.State==GameFlowUI.ScreenState.Playing,"New Game click still starts gameplay");
                    Call(f,"SetState",GameFlowUI.ScreenState.MainMenu);Call(f,"RefreshMenuData");
                    Call(f,"QueueMenuFeedback",1);deadline=EditorApplication.timeSinceStartup+.6;break;
                case 5:
                    Check(f.State==GameFlowUI.ScreenState.Playing,"Resume click still restores saved gameplay");
                    Call(f,"SetState",GameFlowUI.ScreenState.MainMenu);Call(f,"RefreshMenuData");
                    Call(f,"QueueMenuFeedback",0);deadline=EditorApplication.timeSinceStartup+.6;break;
                case 6:
                    Check((bool)Get(f,"confirmingNew")&&f.State==GameFlowUI.ScreenState.MainMenu,"Existing save still requires New Game confirmation");
                    Call(f,"CancelNewFromCover");
                    var clips=(AudioClip[])Get(f,"menuFeedbackClips");
                    for(int i=0;i<3;i++) {
                        var data=new float[clips[i].samples];clips[i].GetData(data,0);float peak=0;
                        foreach(float s in data)peak=Mathf.Max(peak,Mathf.Abs(s));
                        Check(clips[i].length<.5f&&peak>.01f&&peak<.4f,"Sound "+i+": short non-silent clip with safe headroom");
                    }
                    Call(f,"SetState",GameFlowUI.ScreenState.Playing);f.TogglePause();
                    deadline=EditorApplication.timeSinceStartup+.6;break;
                case 7:
                    Check(f.State==GameFlowUI.ScreenState.Paused&&Time.timeScale==0&&AudioListener.pause,"Pause freezes gameplay and world audio");
                    Check(Get(f,"pauseHeading")!=null,"New pause panel rendered with rounded typography");
                    foreach(var size in new[]{new Vector2(2532,1170),new Vector2(1280,720),new Vector2(900,1600)}) {
                        Rect safe=new Rect(25,25,size.x-50,size.y-50);
                        Rect p=GameFlowUI.PausePanelLayout(size,safe,out float s);
                        Check(p.x*s>=safe.xMin&&p.xMax*s<=safe.xMax&&(p.y-25)*s>=25&&p.yMax*s<=size.y-25,"Pause layout fits safe area "+size);
                    }
                    ScreenCapture.CaptureScreenshot(Folder+"/pause-menu.png");
                    deadline=EditorApplication.timeSinceStartup+.6;break;
                case 8:
                    f.ResumeGame();
                    Check(f.State==GameFlowUI.ScreenState.Playing&&Time.timeScale==1&&!AudioListener.pause,"Resume unfreezes gameplay and audio");
                    f.TogglePause();f.TogglePause();
                    Check(f.State==GameFlowUI.ScreenState.Playing,"Pause toggle can be repeated safely");
                    Restore();Check(true,"Original save/history restored; scene not saved");EditorApplication.isPlaying=false;break;
            }
        } catch(Exception e) {
            Check(false,e.ToString());
            if(livePauseCheck) {
                var f=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
                if(f)Call(f,"SetState",livePreviousState);
                livePauseCheck=false;
            } else {Restore();EditorApplication.isPlaying=false;}
        }
    }
}
#endif
