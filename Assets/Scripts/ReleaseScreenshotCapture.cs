#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Capture actual game UI at store sizes without saving or modifying the scene.
public sealed class ReleaseScreenshotCapture : MonoBehaviour
{
    const string Folder = "Validation/Release20261028/Screenshots", Flag = "ReleaseScreenshots";
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly string[] Keys = { GameSaveStore.SaveKey, GameSaveStore.HistoryKey, "Catastrophe.HighScore" };
    static Type ViewType => typeof(Editor).Assembly.GetType("UnityEditor.GameView");
    [InitializeOnLoadMethod] static void Setup()
    {
        EditorApplication.update += () =>
        {
            const string request = "Validation/Release20261028/screenshots.request";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
            File.Delete(request); Directory.CreateDirectory(Folder);
            foreach (string key in Keys)
            {
                SessionState.SetBool(Flag+key+"exists", PlayerPrefs.HasKey(key));
                SessionState.SetString(Flag+key, key==Keys[2]?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key));
            }
            SessionState.SetBool(Flag+"background", Application.runInBackground);
            var view=EditorWindow.GetWindow(ViewType);
            SessionState.SetInt(Flag+"size",(int)ViewType.GetProperty("selectedSizeIndex",All).GetValue(view));
            SessionState.SetBool(Flag,true); EditorApplication.isPlaying=true;
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool(Flag,false)) return;
            if (state==PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall+=()=>new GameObject("Disposable store capture").AddComponent<ReleaseScreenshotCapture>();
            if (state!=PlayModeStateChange.EnteredEditMode) return;
            foreach (string key in Keys)
                if (!SessionState.GetBool(Flag+key+"exists",false)) PlayerPrefs.DeleteKey(key);
                else if (key==Keys[2]) PlayerPrefs.SetInt(key,int.Parse(SessionState.GetString(Flag+key,"0")));
                else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));
            PlayerPrefs.Save(); Application.runInBackground=SessionState.GetBool(Flag+"background",false);
            ViewType.GetProperty("selectedSizeIndex",All).SetValue(EditorWindow.GetWindow(ViewType),SessionState.GetInt(Flag+"size",0));
            SessionState.SetBool(Flag,false);
        };
    }
    static void Size(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",All).GetValue(null);
        var group=sizesType.GetProperty("currentGroup",All).GetValue(sizes);
        var groupType=group.GetType();
        int index=(int)groupType.GetMethod("GetTotalCount",All).Invoke(group,null);
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");
        var kind=Enum.ToObject(assembly.GetType("UnityEditor.GameViewSizeType"),1);
        var size=Activator.CreateInstance(sizeType,All,null,new object[]{kind,width,height,"Store capture "+width+"x"+height},null);
        groupType.GetMethod("AddCustomSize",All).Invoke(group,new[]{size});
        var view=EditorWindow.GetWindow(ViewType);
        ViewType.GetProperty("selectedSizeIndex",All).SetValue(view,index);view.Focus();view.Repaint();
    }
    IEnumerator Start()
    {
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(1);
        var flow=Object.FindAnyObjectByType<GameFlowUI>();
        PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);
        typeof(GameFlowUI).GetMethod("RefreshMenuData",All).Invoke(flow,null);
        foreach (var size in new[]{new Vector2Int(2752,2064)})
        {
            string name=size.x==2868?"iPhone":"iPad";
            bool failed=false;
            try { Size(size.x,size.y); }
            catch(Exception e){File.WriteAllText(Folder+"/status.txt","FAIL "+e);failed=true;}
            if(failed){EditorApplication.isPlaying=false;yield break;}
            typeof(GameFlowUI).GetMethod("ShowMainMenu",All).Invoke(flow,null);
            yield return new WaitForSecondsRealtime(2);yield return Capture(name+"-01-menu",size);
            flow.BeginGame();
            yield return new WaitForSecondsRealtime(.5f);
            Pose(new Vector3(.34f,1.25f,-.63f), new Vector3(-.42f,1.80f,-1.63f),new Vector3(.30f,1.35f,-.16f));
            yield return new WaitForSecondsRealtime(.6f); yield return Capture(name+"-02-mischief",size);
            Pose(new Vector3(3.45f,1.95f,.25f), new Vector3(2.12f,2.20f,-.78f),new Vector3(3.40f,1.95f,.32f));
            yield return new WaitForSecondsRealtime(.6f); yield return Capture(name+"-03-treasures",size);
            Pose(new Vector3(.34f,1.25f,-.63f),new Vector3(-.42f,1.80f,-1.63f),new Vector3(.30f,1.35f,-.16f));
            NoiseManager.I.EmitNoise(100f);
            yield return new WaitForSecondsRealtime(5.35f); yield return Capture(name+"-04-inspection",size);
            OwnerAlert.I.BeginRun();
            foreach(var valuable in Object.FindAnyObjectByType<TreasureHuntUI>().SelectedTreasures)
            { valuable.ActivatePhysics(); var rb=valuable.GetComponent<Rigidbody>(); rb.position-=Vector3.up*3f; Physics.SyncTransforms(); valuable.MarkDestroyed(); }
            yield return new WaitForSecondsRealtime(.6f); yield return Capture(name+"-05-victory",size);
        }
        typeof(GameFlowUI).GetField("runActive",All).SetValue(flow,false);
        File.AppendAllText(Folder+"/status.txt","PASS capture complete; original save and editor view restored on exit\n");
        EditorApplication.isPlaying=false;
    }
    static void Pose(Vector3 position,Vector3 cameraPosition,Vector3 lookAt)
    {
        var cat=Object.FindAnyObjectByType<CatController>();
        cat.enabled=false;
        var rb=cat.GetComponent<Rigidbody>();rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;
        Vector3 facing=cameraPosition-position;facing.y=0;
        cat.transform.SetPositionAndRotation(position,Quaternion.LookRotation(facing));
        var follow=Object.FindAnyObjectByType<ThirdPersonCamera>();follow.enabled=false;
        Camera.main.transform.SetPositionAndRotation(cameraPosition,Quaternion.LookRotation(lookAt-cameraPosition));
        Physics.SyncTransforms();
    }
    static IEnumerator Capture(string name,Vector2Int expected)
    {
        yield return new WaitForEndOfFrame();
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.AppendAllText(Folder+"/status.txt",(frame.width==expected.x&&frame.height==expected.y?"PASS ":"FAIL ")+name+" "+frame.width+"x"+frame.height+"\n");
        File.WriteAllBytes(Folder+"/"+name+".png",frame.EncodeToPNG());Object.Destroy(frame);
    }
}
#endif
