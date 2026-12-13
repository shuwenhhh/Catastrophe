using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class ResumeEligibilityValidation
{
    const string Folder="Validation/ResumeEligibility";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static ResumeEligibilityValidation(){EditorApplication.update+=Tick;}
    static void Check(bool ok,string text)=>File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+text+"\n");
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Folder+"/run.request"))return;
        File.Delete(Folder+"/run.request");File.WriteAllText(Folder+"/report.txt","");
        var flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
        if(!Application.isPlaying||!flow){Check(false,"Open Play Mode required");return;}
        bool exists=PlayerPrefs.HasKey(GameSaveStore.SaveKey);
        string backup=PlayerPrefs.GetString(GameSaveStore.SaveKey,""),history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
        var state=flow.State;
        object Get(string key)=>typeof(GameFlowUI).GetField(key,Flags).GetValue(flow);
        void Set(string key,object val)=>typeof(GameFlowUI).GetField(key,Flags).SetValue(flow,val);
        void Call(string key,params object[] args)=>typeof(GameFlowUI).GetMethod(key,Flags).Invoke(flow,args);
        bool records=(bool)Get("showingRecords"),confirm=(bool)Get("confirmingNew");
        try {
            Call("SetState",GameFlowUI.ScreenState.MainMenu);Set("showingRecords",false);Set("confirmingNew",false);Call("ClearMenuFeedback");
            void Disabled(string json,string label) {
                if(json==null)PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);else PlayerPrefs.SetString(GameSaveStore.SaveKey,json);
                Call("RefreshMenuData");Call("QueueMenuFeedback",1);
                Check(!(bool)Get("menuCanResume")&&(int)Get("menuFeedbackIndex")==-1&&!GameSaveStore.CanRestore(),label);
            }
            Disabled(null,"No save: Resume disabled, no click feedback");
            Disabled("invalid JSON","Corrupt JSON: Resume disabled");
            Disabled("{}","Incomplete save: Resume disabled");
            Check(GameSaveStore.Capture(),"Current scene can produce a valid test snapshot");
            string valid=PlayerPrefs.GetString(GameSaveStore.SaveKey,"");
            Call("RefreshMenuData");Check((bool)Get("menuCanResume")&&GameSaveStore.CanRestore(),"Valid current-scene save enables Resume");
            var data=JsonUtility.FromJson<GameSaveStore.Snapshot>(valid);
            data.props.Add(new GameSaveStore.PropState{key="Missing/Removed/Furniture"});
            Disabled(JsonUtility.ToJson(data),"Old scene content: Resume disabled before clicking");
            data=JsonUtility.FromJson<GameSaveStore.Snapshot>(valid);data.scene="Assets/NotThisScene.unity";
            Disabled(JsonUtility.ToJson(data),"Different scene: Resume disabled");
            data=JsonUtility.FromJson<GameSaveStore.Snapshot>(valid);data.hasTreasureTargets=true;data.treasureTargets.Clear();
            Disabled(JsonUtility.ToJson(data),"Invalid treasure targets: Resume disabled");
            PlayerPrefs.SetString(GameSaveStore.SaveKey,valid);Call("RefreshMenuData");Call("QueueMenuFeedback",1);
            PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);Set("menuFeedbackStart",Time.unscaledTime-1f);Call("UpdateMenuFeedback");
            Check(flow.State==GameFlowUI.ScreenState.MainMenu&&!(bool)Get("menuCanResume")&&(int)Get("menuFeedbackIndex")==-1,"Save disappears during click: stays on menu, disables Resume");
            Check(typeof(GameFlowUI).GetField("menuNotice",Flags)==null,"Obsolete error notice removed from menu");
            Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey,"")==history,"History unchanged");
        }catch(Exception e){Check(false,e.ToString());}
        finally {
            Call("ClearMenuFeedback");Set("showingRecords",records);Set("confirmingNew",confirm);Call("SetState",state);
            if(exists)PlayerPrefs.SetString(GameSaveStore.SaveKey,backup);else PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);
            PlayerPrefs.Save();Call("RefreshMenuData");
            Check(PlayerPrefs.HasKey(GameSaveStore.SaveKey)==exists&&PlayerPrefs.GetString(GameSaveStore.SaveKey,"")==backup,"Original save restored exactly");
        }
    }
}
