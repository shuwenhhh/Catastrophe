using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Disposable Play Mode checks. Never saves a scene; restores local preferences.
[InitializeOnLoad]
public static class RefinedLifestyleValidation
{
    const string Flag="RefinedLifestyleQA";
    const string Request="Temp/ValidateRefinedLifestyle.request";
    const string Output="Validation/CatLifestyleRefined";
    static double ready;
    [MenuItem("Catastrophe/Art/Verify Refined Lifestyle Props")]
    static void RequestCheck() { File.WriteAllText(Request,"verify"); Begin(); }
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey};
    static RefinedLifestyleValidation()
    {
        EditorApplication.playModeStateChanged+=State;
        if(File.Exists(Request))EditorApplication.update+=Begin;
    }
    static void Begin()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Begin;File.Delete(Request);
        foreach(var key in Keys)
        {
            SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));
            SessionState.SetString(Flag+key,PlayerPrefs.GetString(key,""));
        }
        SessionState.SetBool(Flag+"scoreExists",PlayerPrefs.HasKey("Catastrophe.HighScore"));
        SessionState.SetInt(Flag+"score",PlayerPrefs.GetInt("Catastrophe.HighScore",0));
        SessionState.SetBool(Flag,true);EditorApplication.EnterPlaymode();
    }
    static void State(PlayModeStateChange state)
    {
        if(!SessionState.GetBool(Flag,false))return;
        if(state==PlayModeStateChange.EnteredPlayMode){ready=EditorApplication.timeSinceStartup+2;EditorApplication.update+=Check;}
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            foreach(var key in Keys)
                if(SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));else PlayerPrefs.DeleteKey(key);
            if(SessionState.GetBool(Flag+"scoreExists",false))PlayerPrefs.SetInt("Catastrophe.HighScore",SessionState.GetInt(Flag+"score",0));else PlayerPrefs.DeleteKey("Catastrophe.HighScore");
            PlayerPrefs.Save();SessionState.SetBool(Flag,false);
        }
    }
    static Bounds BoundsOf(GameObject go)
    {
        var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;
        foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;
    }
    static void Check()
    {
        if(EditorApplication.timeSinceStartup<ready)return;
        EditorApplication.update-=Check;Directory.CreateDirectory(Output);
        var lines=new List<string>();Scene fixture=default;int passed=0,total=0;
        Action<bool,string> assert=(ok,label)=>{total++;if(ok)passed++;lines.Add((ok?"PASS ":"FAIL ")+label);};
        try
        {
            var root=GameObject.Find("Cat Lifestyle Props (editable)");
            assert(root&&root.transform.childCount==7,"Seven refined props exist in actual Play Mode scene.");
            CatLifestylePropPlacement.CaptureCurrentViews(Output);
            var sources=root.GetComponentsInChildren<Valuable>();
            fixture=SceneManager.CreateScene("Disposable refined prop physics",new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics=fixture.GetPhysicsScene();
            var floor=new GameObject("Test support");SceneManager.MoveGameObjectToScene(floor,fixture);
            var surface=floor.AddComponent<BoxCollider>();surface.size=new Vector3(2,.1f,1);floor.transform.position=new Vector3(0,.95f,0);
            var tick=typeof(Valuable).GetMethod("FixedUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
            foreach(var source in sources)
            {
                var obj=Object.Instantiate(source.gameObject);SceneManager.MoveGameObjectToScene(obj,fixture);
                var item=obj.GetComponent<Valuable>();var rb=obj.GetComponent<Rigidbody>();
                obj.transform.rotation=Quaternion.identity;obj.transform.position=Vector3.zero;
                var b=BoundsOf(obj);obj.transform.position=new Vector3(-b.center.x,1.005f-b.min.y,-.10f-b.center.z);Physics.SyncTransforms();
                // Initial support settlement and a real gameplay nudge, with identical colliders.
                item.ActivatePhysics();
                for(int i=0;i<75;i++)physics.Simulate(.02f);
                assert(BoundsOf(obj).min.y>.97f&&BoundsOf(obj).min.y<1.04f,source.name+" settles on support without falling through.");
                float start=rb.position.z;bool accepted=item.TryNudge(Vector3.forward);
                for(int i=0;i<60;i++){tick.Invoke(item,null);physics.Simulate(.02f);}
                assert(accepted&&rb.position.z-start>.07f,source.name+" gameplay nudge moves object: "+(rb.position.z-start).ToString("F3")+" m.");
                for(int press=0;press<7&&BoundsOf(obj).min.y>.8f;press++)
                { item.TryNudge(Vector3.forward);for(int i=0;i<60;i++){tick.Invoke(item,null);physics.Simulate(.02f);} }
                assert(BoundsOf(obj).min.y<.8f,source.name+" can leave the tabletop and fall.");
                Object.DestroyImmediate(obj);
            }
            // Exercise actual CatController target selection on the unobstructed bag.
            var cat=Object.FindFirstObjectByType<CatController>();var bag=sources.First(v=>v.name=="CatFoodBag");
            var cb=cat.GetComponent<Rigidbody>();cat.enabled=false;cb.isKinematic=true;
            var bb=BoundsOf(bag.gameObject);cat.transform.SetPositionAndRotation(new Vector3(bb.center.x,bb.min.y+.228f,bb.min.z-.25f),Quaternion.identity);
            Physics.SyncTransforms();bool selected=cat.TryPushNearby();
            assert(selected&&!bag.GetComponent<Rigidbody>().isKinematic,"Actual CatController selects and activates the smaller food bag.");
        }
        catch(Exception e){total++;lines.Add("FAIL "+e);Debug.LogException(e);}
        finally
        {
            lines.Add($"Measured checks: {passed}/{total}; score {(total==0?0:100f*passed/total):F1}/100. Visual quality is reviewed separately, not scored by this test.");
            lines.Add("Not tested: iPhone performance, TestFlight package, end-to-end scoring/search flow. Local save/history preferences restored on leaving Play Mode.");
            File.WriteAllLines(Output+"/playmode.txt",lines);
            if(fixture.IsValid())SceneManager.UnloadSceneAsync(fixture);EditorApplication.ExitPlaymode();
        }
    }
}
