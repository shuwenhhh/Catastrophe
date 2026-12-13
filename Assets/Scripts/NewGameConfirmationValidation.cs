#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed class NewGameConfirmationValidation:MonoBehaviour
{
    const string Flag="NewGameConfirmationTest",Dir="Validation/NewGameConfirmation";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore","Catastrophe.CatName.v1"};
    [InitializeOnLoadMethod]static void Setup()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall+=()=>new GameObject("Disposable confirmation check").AddComponent<NewGameConfirmationValidation>();
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                foreach(var key in Keys)
                {
                    if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);
                    else if(key=="Catastrophe.HighScore")PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));
                    else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));
                }
                PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);
                SessionState.SetBool(Flag,false);File.AppendAllText(Dir+"/report.txt","Original save/history/high score restored after test.\n");
            }
        };
    }
    [MenuItem("Catastrophe/Menu/Verify New Game Confirmation")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        foreach(var key in Keys)
        {
            SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));
            if(key=="Catastrophe.HighScore")SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));
            else SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));
        }
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/report.txt","");
        SessionState.SetBool(Flag+"background",Application.runInBackground);SessionState.SetBool(Flag,true);
        EditorApplication.isPlaying=true;
        EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
    }
    static void Call(GameFlowUI flow,string method)=>typeof(GameFlowUI).GetMethod(method,Private).Invoke(flow,null);
    static bool Confirming(GameFlowUI flow)=>(bool)typeof(GameFlowUI).GetField("confirmingNew",Private).GetValue(flow);
    static void Check(bool ok,string message){File.AppendAllText(Dir+"/report.txt",(ok?"PASS ":"FAIL ")+message+"\n");}
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(2);
        var flow=Object.FindFirstObjectByType<GameFlowUI>();
        bool fault=false;
        try
        {
            Check(flow.State==GameFlowUI.ScreenState.MainMenu&&Time.timeScale==0,"Cold launch opens the paused main menu");
            // Synthetic test data exists only inside the backed-up session.
            PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);PlayerPrefs.DeleteKey(GameSaveStore.HistoryKey);
            PlayerPrefs.DeleteKey("Catastrophe.CatName.v1");
            Call(flow,"RefreshMenuData");Call(flow,"RequestNewFromCover");
            Check(flow.State==GameFlowUI.ScreenState.MainMenu&&Naming(flow)&&GameSaveStore.Read()==null,
                "No save: New Game asks for a kitten name before starting");
            Check((string)typeof(GameFlowUI).GetField("nameDraft",Private).GetValue(flow)==string.Empty,
                "New kitten name starts blank");
            typeof(GameFlowUI).GetField("nameDraft",Private).SetValue(flow,"Poppy");
            Call(flow,"CommitCatNaming");
            Check(flow.State==GameFlowUI.ScreenState.Playing&&!Naming(flow)&&GameFlowUI.CatName=="Poppy",
                "Submitting a kitten name starts the new game");
            Check(GameSaveStore.Read()!=null&&GameSaveStore.Read().score==0,"New game creates fresh zero-score resume slot");
            Check(GameSaveStore.Read()!=null&&GameSaveStore.Read().catName=="Poppy","Resume slot saves the kitten name");
            typeof(GameFlowUI).GetMethod("OnApplicationPause",Private).Invoke(flow,new object[]{true});
            Check(flow.State==GameFlowUI.ScreenState.Paused&&Time.timeScale==0&&GameSaveStore.Read()!=null,"Phone interruption pauses and saves the run");
            typeof(GameFlowUI).GetMethod("OnApplicationPause",Private).Invoke(flow,new object[]{false});
            Check(flow.State==GameFlowUI.ScreenState.Paused,"Returning from background waits for player to resume");
            flow.ResumeGame();
            Check(flow.State==GameFlowUI.ScreenState.Playing&&Time.timeScale==1,"Resume after phone interruption continues gameplay");
            GameSaveStore.Archive("Caught by owner",100,45,2,40);
            GameManager.I.AddChaos(125,"Test save only");GameSaveStore.Capture();
            typeof(GameFlowUI).GetField("runActive",Private).SetValue(flow,false);
            Call(flow,"ShowMainMenu");Call(flow,"RefreshMenuData");
            string saved=PlayerPrefs.GetString(GameSaveStore.SaveKey),history=PlayerPrefs.GetString(GameSaveStore.HistoryKey);
            Call(flow,"RequestNewFromCover");
            Check(Confirming(flow)&&flow.State==GameFlowUI.ScreenState.MainMenu&&!GameFlowUI.GameplayInputEnabled,"Existing save opens modal and leaves gameplay paused");
            Call(flow,"CancelNewFromCover");
            Check(!Confirming(flow)&&saved==PlayerPrefs.GetString(GameSaveStore.SaveKey)&&history==PlayerPrefs.GetString(GameSaveStore.HistoryKey),"Cancel preserves exact save and completed history");
            Call(flow,"RequestNewFromCover");
            foreach(var size in new[]{new Vector2(2556,1179),new Vector2(1920,1080),new Vector2(2048,1536)})
            {
                var safe=new Rect(100,24,size.x-200,size.y-48);
                var p=GameFlowUI.NewConfirmationLayout(size,safe,out float scale);
                Check(p.xMin*scale>=safe.xMin&&p.xMax*scale<=safe.xMax&&(p.yMin-35)*scale>=size.y-safe.yMax&&p.yMax*scale<=size.y-safe.yMin,"Panel and badge fit safe area "+size);
                p=GameFlowUI.CatNamingLayout(size,safe,out scale);
                Check(p.xMin*scale>=safe.xMin&&p.xMax*scale<=safe.xMax&&(p.yMin-25)*scale>=size.y-safe.yMax&&p.yMax*scale<=size.y-safe.yMin,
                    "Kitten naming panel fits safe area "+size);
            }
            Check(Resources.Load<Font>("Fonts/LilitaOne-Regular")!=null,"Rounded font is bundled for iOS");
            Check(Resources.Load<Texture2D>("Menu/NamingKittenOpen")!=null&&
                Resources.Load<Texture2D>("Menu/NamingKittenBlink")!=null&&
                Resources.Load<Texture2D>("Menu/CatNameTag")!=null,
                "Animated kitten frames and name tag are bundled for iOS");
            // Also finish the targeted character regression's collision queries.
            EditorApplication.ExecuteMenuItem("Catastrophe/Validate Cat Solid Collision");
        }
        catch(Exception e){Check(false,e.ToString());fault=true;}
        if(fault){Finish(flow);yield break;}
        yield return new WaitForSecondsRealtime(.2f);
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Dir+"/confirmation.png",image.EncodeToPNG());Object.Destroy(image);
        string finalHistory=PlayerPrefs.GetString(GameSaveStore.HistoryKey);
        string finalSave=PlayerPrefs.GetString(GameSaveStore.SaveKey);
        bool namingOpenFailed=false;
        try
        {
            Call(flow,"OpenCatNaming");
            Check(Naming(flow)&&!Confirming(flow)&&finalSave==PlayerPrefs.GetString(GameSaveStore.SaveKey),
                "Confirmation opens naming without replacing the current save");
            Check((string)typeof(GameFlowUI).GetField("nameDraft",Private).GetValue(flow)==string.Empty,
                "A saved kitten name does not prefill a new game");
            GameFlowUI.SetCatName("年糕");
            Check(GameFlowUI.CatName=="年糕","Chinese kitten names are accepted");
        }
        catch(Exception e){Check(false,e.ToString());namingOpenFailed=true;}
        if(namingOpenFailed){Finish(flow);yield break;}
        yield return new WaitForSecondsRealtime(.12f);
        yield return new WaitForEndOfFrame();
        var namingImage=(UnityEngine.UI.RawImage)typeof(GameFlowUI).GetField("catNamingImage",Private).GetValue(flow);
        Check(namingImage&&namingImage.texture&&namingImage.texture.name.StartsWith("NamingKitten")&&
            (UnityEngine.UI.RawImage)typeof(GameFlowUI).GetField("catNamingBackdrop",Private).GetValue(flow),
            "The approved kitten appears on a simple cream naming screen");
        image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Dir+"/cat-naming.png",image.EncodeToPNG());Object.Destroy(image);
        try
        {
            Call(flow,"CancelCatNaming");
            Check(!Naming(flow)&&finalSave==PlayerPrefs.GetString(GameSaveStore.SaveKey),"Backing out of naming preserves the old save");
            Call(flow,"OpenCatNaming");
            typeof(GameFlowUI).GetField("nameDraft",Private).SetValue(flow,"Noodle");
            Call(flow,"CommitCatNaming");
            Check(flow.State==GameFlowUI.ScreenState.Playing&&!Naming(flow)&&GameSaveStore.Read().score==0,
                "Naming starts a fresh game and replaces the current resume");
            var namingCanvas=(UnityEngine.Canvas)typeof(GameFlowUI).GetField("catNamingCanvas",Private).GetValue(flow);
            Check(namingCanvas&&!namingCanvas.enabled,"Naming artwork disappears when gameplay begins");
            Check(GameFlowUI.CatName=="Noodle"&&GameSaveStore.Read().catName=="Noodle","New name persists in the resume slot");
            Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey)==finalHistory,"Confirm preserves completed Game Records byte-for-byte");
            GameFlowUI.SetCatName("Changed");GameSaveStore.Restore();
            Check(GameFlowUI.CatName=="Noodle","Resuming restores the saved kitten name");
        }
        catch(Exception e){Check(false,e.ToString());}
        Finish(flow);
    }
    static void Finish(GameFlowUI flow)
    {
        if(flow)typeof(GameFlowUI).GetField("runActive",Private).SetValue(flow,false);
        EditorApplication.isPlaying=false;
    }
    static bool Naming(GameFlowUI flow)=>(bool)typeof(GameFlowUI).GetField("namingCat",Private).GetValue(flow);
}
#endif
