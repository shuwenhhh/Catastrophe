#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

public sealed class WindowTrapValidation : MonoBehaviour
{
    const string Flag="WindowTrapCheck",Dir="Validation/WindowTrap";
    static readonly string[] SaveKeys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    CatController cat;Rigidbody body;CatSolidCollision solid;Keyboard keyboard,oldKeyboard;
    Key[] keys=Array.Empty<Key>();InputSettings.EditorInputBehaviorInPlayMode inputMode;
    [MenuItem("Catastrophe/Collision/Verify Window Trap Escape")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        foreach(var key in SaveKeys){SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));if(key==SaveKeys[2])SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));else SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}
        SessionState.SetBool(Flag+"background",Application.runInBackground);SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]static void Hook()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>new GameObject("Disposable window trap test").AddComponent<WindowTrapValidation>();
            if(s==PlayModeStateChange.EnteredEditMode){foreach(var key in SaveKeys){if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);else if(key==SaveKeys[2])PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));}PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);SessionState.SetBool(Flag,false);}
        };
    }
    void Log(string s)=>File.AppendAllText(Dir+"/latest.txt",s+"\n");
    void Pose(Vector3 p,Quaternion q){body.position=p;body.rotation=q;cat.transform.SetPositionAndRotation(p,q);Physics.SyncTransforms();}
    IEnumerator Start()
    {
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/latest.txt",DateTime.UtcNow+"\n");
        var run=Check();while(true){bool more=false;try{more=run.MoveNext();}catch(Exception e){Log("FAIL "+e);Finish();}if(!more)break;yield return run.Current;}
    }
    IEnumerator Check()
    {
        Application.runInBackground=true;yield return new WaitForSecondsRealtime(2);
        cat=Object.FindAnyObjectByType<CatController>();body=cat.GetComponent<Rigidbody>();solid=cat.GetComponent<CatSolidCollision>();
        var save=GameSaveStore.Read();Log("Saved player pose="+(save==null?"none":save.position.ToString("F5")));
        if(save!=null)Log("Restore existing prop state="+GameSaveStore.Restore());
        cat.enabled=false;body.isKinematic=true;
        var props=Object.FindObjectsByType<Valuable>(FindObjectsSortMode.None);
        foreach(var v in props)if(v.TryGetComponent<Rigidbody>(out var rb))rb.isKinematic=true;
        var top=GameObject.Find("Console oak top").GetComponent<Collider>().bounds;
        var cup=GameObject.Find("Window coffee cup").GetComponent<Collider>().bounds;
        Log("Window top="+top+" cup="+cup);
        Vector3 picked=save!=null?save.position:new Vector3(cup.center.x-.3f,top.max.y+.225f,cup.center.z);
        Quaternion rotation=save!=null?save.rotation:Quaternion.identity;Vector3 escape=Vector3.back;
        int clear=0,stuck=0;
        for(int yaw=0;yaw<360;yaw+=45)
        for(float x=cup.center.x-.52f;x<=cup.center.x+.36f;x+=.04f)
        for(float z=top.min.z+.12f;z<=top.max.z+.03f;z+=.04f)
        {
            var p=new Vector3(x,top.max.y+.225f,z);var q=Quaternion.Euler(0,yaw,0);Pose(p,q);
            if(!solid.CanOccupy(p,q))continue;clear++;
            foreach(var direction in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward})
            {
                if(!solid.CanOccupy(p+direction*.04f,q))continue;
                var limited=solid.LimitHorizontalVelocity(direction*.5f,.02f);
                if(limited.magnitude>.01f)continue;
                if(stuck++==0){picked=p;rotation=q;escape=direction;}
            }
        }
        Log($"Scan clear poses={clear}; false blocked escape directions={stuck}");
        // Keep the discovered repro pose so subsequent runs verify the SAME case.
        string fixture=Dir+"/repro.json";
        if(!File.Exists(fixture)&&stuck>0)File.WriteAllText(fixture,JsonUtility.ToJson(new Repro{p=picked,q=rotation,d=escape}));
        if(File.Exists(fixture)){var repro=JsonUtility.FromJson<Repro>(File.ReadAllText(fixture));picked=repro.p;rotation=repro.q;escape=repro.d;}
        Pose(picked,rotation);Log("Repro position="+picked.ToString("F5")+" yaw="+rotation.eulerAngles+" escape="+escape);
        Log("Grounded at trapped pose="+typeof(CatController).GetMethod("IsGrounded",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(cat,null));
        DumpContacts();Shot("before");
        body.isKinematic=false;body.linearVelocity=Vector3.zero;cat.enabled=true;
        var follow=Camera.main.GetComponent<ThirdPersonCamera>();if(follow)follow.enabled=false;
        Camera.main.transform.rotation=Quaternion.identity;
        Object.FindAnyObjectByType<GameFlowUI>().ResumeGame();
        oldKeyboard=Keyboard.current;inputMode=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.onBeforeUpdate+=Feed;
        keys=new[]{escape.x<-.5f?Key.A:escape.x>.5f?Key.D:escape.z<0?Key.S:Key.W};
        Vector3 start=body.position;yield return new WaitForSeconds(1.6f);keys=Array.Empty<Key>();
        float moved=Vector3.Dot(body.position-start,escape);
        Log((moved>.20f?"PASS ":"FAIL ")+"Real movement input exits window trap; distance="+moved+" final="+body.position.ToString("F5"));
        Shot("after");yield return new WaitForSeconds(.3f);
        Log((Vector3.ProjectOnPlane(body.linearVelocity,Vector3.up).magnitude<.03f?"PASS ":"FAIL ")+"release stops movement");
        float jumpStart=body.position.y,apex=jumpStart;keys=new[]{Key.Space};
        float until=Time.time+1.8f,release=Time.time+.18f;
        while(Time.time<until){if(Time.time>release)keys=Array.Empty<Key>();apex=Mathf.Max(apex,body.position.y);yield return null;}
        Log((apex-jumpStart>.2f?"PASS ":"FAIL ")+"jump after retreat; rise="+(apex-jumpStart));
        // A second independent escape path: jump directly from the original
        // belly-supported pose, without first walking clear of the book/cup.
        keys=Array.Empty<Key>();cat.enabled=false;body.isKinematic=true;
        if(save!=null)GameSaveStore.Restore();
        foreach(var v in props)if(v&&v.TryGetComponent<Rigidbody>(out var rb))rb.isKinematic=true;
        Pose(picked,rotation);body.isKinematic=false;body.linearVelocity=Vector3.zero;cat.enabled=true;
        yield return new WaitForSeconds(.15f);
        bool grounded=(bool)typeof(CatController).GetMethod("IsGrounded",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(cat,null);
        Log((grounded?"PASS ":"FAIL ")+"Book/body contact counts as support at original trapped pose");
        jumpStart=body.position.y;apex=jumpStart;keys=new[]{Key.Space};until=Time.time+1.8f;release=Time.time+.18f;
        while(Time.time<until){if(Time.time>release)keys=Array.Empty<Key>();apex=Mathf.Max(apex,body.position.y);yield return null;}
        Log((apex-jumpStart>.2f?"PASS ":"FAIL ")+"Jump directly from original trapped pose; rise="+(apex-jumpStart));
        Log((stuck==0?"PASS ":"FAIL ")+"No clear escape directions blocked by contact skin");
        EditorApplication.ExecuteMenuItem("Catastrophe/Validate Cat Solid Collision");
        Finish();
    }
    [Serializable]class Repro{public Vector3 p,d;public Quaternion q;}
    void Feed(){if(keyboard!=null&&InputState.currentUpdateType!=InputUpdateType.Editor){keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState(keys));}}
    void OnDestroy(){Cleanup();}
    void Cleanup(){InputSystem.onBeforeUpdate-=Feed;if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;oldKeyboard?.MakeCurrent();InputSystem.settings.editorInputBehaviorInPlayMode=inputMode;}}
    void Finish(){Cleanup();EditorApplication.isPlaying=false;}
    void DumpContacts()
    {
        foreach(var c in Physics.OverlapSphere(body.position,.8f,~0,QueryTriggerInteraction.Ignore))
        {
            if(c.transform.IsChildOf(cat.transform))continue;
            foreach(var part in solid.Parts)if(Physics.ComputePenetration(part,part.transform.position,part.transform.rotation,c,c.transform.position,c.transform.rotation,out var normal,out float depth))Log("Contact "+part.name+" / "+c.name+" depth="+depth+" normal="+normal);
        }
        foreach(var d in new[]{Vector3.left,Vector3.right,Vector3.back,Vector3.forward})Log("Allowed velocity "+d+" = "+solid.LimitHorizontalVelocity(d*.5f,.02f));
    }
    void Shot(string name)
    {
        var g=new GameObject("Temporary trap camera");var cam=g.AddComponent<Camera>();cam.nearClipPlane=.02f;cam.fieldOfView=54;cam.transform.position=cat.transform.position+new Vector3(-1.25f,1,-1.3f);cam.transform.LookAt(cat.transform.position);
        var rt=RenderTexture.GetTemporary(1100,800,24);var prev=RenderTexture.active;var tex=new Texture2D(1100,800,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1100,800),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+".png",tex.EncodeToPNG());}
        finally{RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);Object.Destroy(g);}
    }
}
#endif
