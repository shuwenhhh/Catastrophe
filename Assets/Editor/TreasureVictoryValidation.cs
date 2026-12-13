using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class TreasureVictoryValidation
{
    const string Active="TreasureVictoryValidation.Active",Output="Validation/TreasureVictory";
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    static IReadOnlyList<Valuable> Treasures => UnityEngine.Object.FindAnyObjectByType<TreasureHuntUI>().SelectedTreasures;
    static double began;static int stage;static string completedHistory;
    [MenuItem("Catastrophe/Hidden Treasures/Verify Treasure Victory In Play")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Victory/TreasureVictoryScreen.png");
        importer.textureType=TextureImporterType.Default;importer.mipmapEnabled=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
        foreach(var key in Keys){SessionState.SetBool(Active+key+"exists",PlayerPrefs.HasKey(key));if(key==Keys[2])SessionState.SetInt(Active+key,PlayerPrefs.GetInt(key));else SessionState.SetString(Active+key,PlayerPrefs.GetString(key));}
        SessionState.SetBool(Active+"background",Application.runInBackground);SessionState.SetBool(Active,true);
        Directory.CreateDirectory(Output);File.WriteAllText(Output+"/play-check.txt",DateTime.UtcNow+"\n");EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{
        if(!SessionState.GetBool(Active,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode){stage=0;began=EditorApplication.timeSinceStartup;var driver=new GameObject("Temporary victory validation");UnityEngine.Object.DontDestroyOnLoad(driver);driver.AddComponent<TreasureVictoryValidationDriver>().Tick=Tick;}
        if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;foreach(var key in Keys){if(!SessionState.GetBool(Active+key+"exists",false))PlayerPrefs.DeleteKey(key);else if(key==Keys[2])PlayerPrefs.SetInt(key,SessionState.GetInt(Active+key,0));else PlayerPrefs.SetString(key,SessionState.GetString(Active+key,""));}PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Active+"background",false);SessionState.SetBool(Active,false);}
    };}
    static void Check(bool ok,string s)=>File.AppendAllText(Output+"/play-check.txt",(ok?"PASS ":"FAIL ")+s+"\n");
    static void Advance(){stage++;began=EditorApplication.timeSinceStartup;}
    static void Break(int i)
    {
        var prop=Treasures[i];var rb=prop.GetComponent<Rigidbody>();
        rb.isKinematic=true;prop.ActivatePhysics();rb.position-=Vector3.up*2;Physics.SyncTransforms();prop.MarkDestroyed();
        Check(prop.IsDestroyed,"Runtime destruction recorded for "+prop.itemName);
    }
    static void Click(Button b)
    {
        Canvas.ForceUpdateCanvases();var point=RectTransformUtility.WorldToScreenPoint(null,b.GetComponent<RectTransform>().TransformPoint(b.GetComponent<RectTransform>().rect.center));
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Check(hits.Count>0&&hits[0].gameObject==b.gameObject,"Visible touch target hit: "+b.name);
        if(hits.Count==0||hits[0].gameObject!=b.gameObject)throw new Exception("Button raycast mismatch at "+point+" screen "+Screen.width+"x"+Screen.height+" hits "+string.Join(", ",hits.Select(h=>h.gameObject.name)));
        ExecuteEvents.Execute(b.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    public static void Tick()
    {
        if(!Application.isPlaying||EditorApplication.timeSinceStartup-began<1.5)return;
        try{
            var flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();var ui=UnityEngine.Object.FindAnyObjectByType<TreasureHuntUI>();
            if(!flow||!ui)return;
            switch(stage){
            case 0:
                Application.runInBackground=true;flow.BeginGame();Break(0);Break(1);Advance();break;
            case 1:
                Check(!ui.VictoryVisible&&flow.State==GameFlowUI.ScreenState.Playing,"Two treasures do not finish the run");Break(2);Advance();break;
            case 2:
                Check(ui.VictoryVisible&&flow.State==GameFlowUI.ScreenState.TreasureVictory&&!GameFlowUI.GameplayInputEnabled&&Time.timeScale==0,"Three treasures show victory and block gameplay");
                var record=GameSaveStore.ReadHistory().records.First();Check(record.result=="All treasures found"&&record.itemsBroken==GameManager.I.Receipt.Count&&record.damageAmount==GameManager.I.DamageAmount,"Victory archives real item count and USD damage");
                Check(GameSaveStore.Read()==null,"Completed run is not resumable");completedHistory=PlayerPrefs.GetString(GameSaveStore.HistoryKey);
                foreach(var size in new[]{new Vector2(1846,852),new Vector2(2556,1179),new Vector2(1920,1080),new Vector2(2360,1640)}){
                    var safe=new Rect(60,24,size.x-120,size.y-48);var r=TreasureHuntUI.VictoryLayout(size,safe);
                    Check(safe.Contains(r.min+Vector2.one)&&safe.Contains(r.max-Vector2.one),"Artwork and buttons fit safe area "+size);
                }
                ScreenCapture.CaptureScreenshot(Output+"/approved-victory.png");Advance();break;
            case 3:
                Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey)==completedHistory,"Victory does not repeatedly archive while visible");Click(ui.PlayAgainButton);Advance();break;
            case 4:
                Check(flow.State==GameFlowUI.ScreenState.Playing&&Time.timeScale==1&&!ui.VictoryVisible&&GameManager.I.chaosScore==0,"Play Again starts clean playable scene");
                Check(Treasures.Count==3&&Treasures.All(v=>!v.IsDestroyed),"All three treasures reset");
                Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey)==completedHistory,"Play Again retains completed history");
                Break(0);Break(1);Break(2);Advance();break;
            case 5:Check(ui.VictoryVisible,"Second run can finish normally");completedHistory=PlayerPrefs.GetString(GameSaveStore.HistoryKey);Click(ui.MainMenuButton);Advance();break;
            case 6:
                Check(flow.State==GameFlowUI.ScreenState.MainMenu&&!ui.VictoryVisible&&GameSaveStore.Read()==null,"Main Menu returns home without resumable completed game");
                Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey)==completedHistory,"Main Menu retains real completed history");
                flow.BeginGame();GameManager.I.OnCaught();Advance();break;
            case 7:
                Check(flow.State==GameFlowUI.ScreenState.Failure&&!ui.VictoryVisible,"Caught you failure flow remains separate");
                EditorApplication.update-=Tick;EditorApplication.isPlaying=false;break;
            }
        }catch(Exception e){Check(false,e.ToString());EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
    }
}
