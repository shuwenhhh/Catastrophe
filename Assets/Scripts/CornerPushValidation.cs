#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

// Disposable Play Mode checks: never save the scene or the test run.
public sealed class CornerPushValidation : MonoBehaviour
{
    const string Flag="CornerPushCheck",Dir="Validation/CornerPush";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    CatController cat; Rigidbody catBody; string report; GameObject fixture;
    [MenuItem("Catastrophe/Push/Verify Corner Push")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        foreach(var key in Keys){SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));
            if(key==Keys[2])SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));
            else SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}
        SessionState.SetBool(Flag+"background",Application.runInBackground);
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]static void Hook()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>new GameObject("Disposable push checks").AddComponent<CornerPushValidation>();
            if(s==PlayModeStateChange.EnteredEditMode){foreach(var key in Keys){
                if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);
                else if(key==Keys[2])PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));
                else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));}
                PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);SessionState.SetBool(Flag,false);}
        };
    }
    void Check(bool ok,string text)=>File.AppendAllText(report,(ok?"PASS ":"FAIL ")+text+"\n");
    static Bounds BoundsOf(GameObject g){var cs=g.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();var b=cs[0].bounds;foreach(var c in cs.Skip(1))b.Encapsulate(c.bounds);return b;}
    void Pose(Vector3 p,Vector3 facing){cat.transform.SetPositionAndRotation(p,Quaternion.LookRotation(facing));catBody.position=p;catBody.rotation=cat.transform.rotation;Physics.SyncTransforms();}
    IEnumerator Start()
    {
        var checks=Checks();
        while(true){bool next=false;try{next=checks.MoveNext();}catch(Exception e){Check(false,e.ToString());EditorApplication.isPlaying=false;}if(!next)break;yield return checks.Current;}
    }
    IEnumerator Checks()
    {
        Application.runInBackground=true;Directory.CreateDirectory(Dir);report=Dir+"/latest.txt";File.WriteAllText(report,DateTime.UtcNow+"\n");
        yield return new WaitForSecondsRealtime(2);
        cat=Object.FindFirstObjectByType<CatController>();catBody=cat.GetComponent<Rigidbody>();
        Object.FindFirstObjectByType<GameFlowUI>().ResumeGame();cat.enabled=false;catBody.isKinematic=true;
        var diamond=GameObject.Find("Hidden Diamond").GetComponent<Valuable>();
        var db=BoundsOf(diamond.gameObject);var original=diamond.CaptureSave();
        Pose(new Vector3(db.max.x+.23f,db.min.y+.225f,db.center.z),Vector3.forward);
        var start=diamond.transform.position;bool accepted=cat.TryPushNearby();
        yield return new WaitForSeconds(.8f);
        Check(accepted&&Vector3.Distance(start,diamond.transform.position)>.04f,"Real window diamond: side-on reachable push moves; delta="+Vector3.Distance(start,diamond.transform.position));
        diamond.RestoreSave(original);Physics.SyncTransforms();db=BoundsOf(diamond.gameObject);
        // Approach beside the plant, not inside its occupied collider.
        Pose(new Vector3(db.max.x+.23f,db.min.y+.225f,db.min.z-.08f),new Vector3(-1,0,1));
        var desired=Vector3.ProjectOnPlane(db.center-cat.transform.position,Vector3.up).normalized;
        File.AppendAllText(report,"DIAGNOSTIC diamond direction available="+diamond.TryGetNudgeDirection(desired,out var resolved)+" resolved="+resolved+" desired="+desired+" bounds="+db+"\n");
        var origin=cat.transform.position;origin.y=Mathf.Clamp(db.center.y,db.min.y+.035f,db.min.y+.34f);var contact=diamond.GetComponent<Collider>().ClosestPoint(origin);
        foreach(var hit in Physics.RaycastAll(origin,(contact-origin).normalized,Vector3.Distance(origin,contact),~0,QueryTriggerInteraction.Ignore))File.AppendAllText(report,"DIAGNOSTIC LOS "+hit.collider.name+" "+hit.distance+"\n");
        foreach(var hit in diamond.GetComponent<Rigidbody>().SweepTestAll(desired,.17f,QueryTriggerInteraction.Ignore))File.AppendAllText(report,"DIAGNOSTIC sweep "+hit.collider.name+" "+hit.distance+" normal="+hit.normal+"\n");
        foreach(var target in new[]{diamond,GameObject.Find("Window green plant").GetComponent<Valuable>()})
        {
            var c=target.GetComponent<Collider>();var o=cat.transform.position;o.y=Mathf.Clamp(c.bounds.center.y,cat.transform.position.y-.225f+.035f,cat.transform.position.y-.225f+.34f);
            var closest=c.ClosestPoint(o);var toward=Vector3.ProjectOnPlane(c.bounds.center-o,Vector3.up).normalized;
            float distance=Vector3.ProjectOnPlane(closest-o,Vector3.up).magnitude, facing=Vector3.Dot(toward,cat.transform.forward);
            bool centerPath=(bool)typeof(CatController).GetMethod("HasClearPushPath",Private).Invoke(cat,new object[]{o,c.bounds.center,target.GetComponent<Rigidbody>()});
            File.AppendAllText(report,$"DIAGNOSTIC {target.name} distance={distance} facing={facing} priority={distance+(1-facing)*.4f} centerVisible={centerPath}\n");
        }
        start=diamond.transform.position;accepted=cat.TryPushNearby();
        foreach(var v in Object.FindObjectsByType<Valuable>(FindObjectsSortMode.None))if((bool)typeof(Valuable).GetField("nudging",Private).GetValue(v))
            File.AppendAllText(report,"DIAGNOSTIC diagonal selected "+v.name+" direction="+typeof(Valuable).GetField("nudgeDirection",Private).GetValue(v)+" bounds="+BoundsOf(v.gameObject)+" cat="+cat.transform.position+"\n");
        yield return new WaitForSeconds(.8f);
        Check(accepted&&Vector3.Distance(start,diamond.transform.position)>.04f,"Real window diamond: diagonal corner approach moves; accepted="+accepted+" delta="+Vector3.Distance(start,diamond.transform.position));
        Shot(diamond.gameObject,"window-diamond");
        diamond.RestoreSave(original);
        var pillow=GameObject.Find("Sage Hiding Pillow");
        Check(pillow.GetComponent<Valuable>()&&pillow.GetComponent<Rigidbody>(),"Sofa hiding pillow is a movable prop, not static scenery");
        if(pillow.GetComponent<Valuable>())
        {
            var pb=BoundsOf(pillow);Pose(new Vector3(pb.max.x+.26f,pb.min.y+.225f,pb.center.z),Vector3.left);
            start=pillow.transform.position;accepted=cat.TryPushNearby();yield return new WaitForSeconds(.8f);
            Check(accepted&&Vector3.Distance(start,pillow.transform.position)>.05f,"Actual sofa pillow shifts to expose watch; delta="+Vector3.Distance(start,pillow.transform.position));
            Shot(pillow,"sofa-pillow");
            var watch=GameObject.Find("Hidden Gold Watch").GetComponent<Valuable>();var wb=BoundsOf(watch.gameObject);
            Pose(new Vector3(wb.max.x+.24f,wb.min.y+.225f,wb.center.z),Vector3.left);
            start=watch.transform.position;accepted=cat.TryPushNearby();yield return new WaitForSeconds(.8f);
            Check(accepted&&Vector3.Distance(start,watch.transform.position)>.04f,"Actual watch behind pillow is reachable from sofa side; delta="+Vector3.Distance(start,watch.transform.position));
        }

        // Same live player and target selection, in an empty temporary corner.
        fixture=new GameObject("Disposable corner fixture");
        Box("Table",new Vector3(30,.95f,30),new Vector3(4,.1f,4));
        var wall=Box("Back wall",new Vector3(30,1.5f,30.22f),new Vector3(4,1,.1f));
        var side=Box("Side wall",new Vector3(30.22f,1.5f,30),new Vector3(.1f,1,4));
        var prop=Object.Instantiate(diamond.gameObject,fixture.transform);prop.name="Fixture Diamond";
        var value=prop.GetComponent<Valuable>();var rb=prop.GetComponent<Rigidbody>();
        var b=BoundsOf(prop);prop.transform.position+=new Vector3(30,1.005f,30)-new Vector3(b.center.x,b.min.y,b.center.z);Physics.SyncTransforms();
        var state=value.CaptureSave();
        Pose(new Vector3(29.74f,1.225f,29.74f),new Vector3(1,0,1));
        start=rb.position;float noise=NoiseManager.I.noise;
        accepted=cat.TryPushNearby();yield return new WaitForSeconds(.8f);
        Check(accepted&&Vector3.Distance(start,rb.position)>.04f,"Two-wall corner redirects a blocked push; delta="+Vector3.Distance(start,rb.position));
        for(int press=2;press<=3;press++)
        {
            b=BoundsOf(prop);Pose(new Vector3(b.min.x-.22f,b.min.y+.225f,b.min.z-.22f),new Vector3(1,0,1));
            start=rb.position;accepted=cat.TryPushNearby();yield return new WaitForSeconds(.8f);
            Check(accepted&&Vector3.Distance(start,rb.position)>.04f,"Corner repeat stroke "+press+" moves; delta="+Vector3.Distance(start,rb.position));
        }
        Check(!Physics.ComputePenetration(prop.GetComponent<Collider>(),prop.transform.position,prop.transform.rotation,wall,wall.transform.position,wall.transform.rotation,out _,out float depth)||depth<.01f,"No penetration through back wall");
        Check(Mathf.Approximately(noise,NoiseManager.I.noise),"Sliding push adds no NOISE");
        wall.enabled=side.enabled=false;value.RestoreSave(state);Physics.SyncTransforms();
        Pose(new Vector3(30,1.225f,29.70f),Vector3.forward);
        // Feed the actual on-screen action control with no keyboard attached.
        var keyboards=InputSystem.devices.OfType<Keyboard>().ToArray();
        try{
            foreach(var keyboard in keyboards)InputSystem.RemoveDevice(keyboard);
            var mobile=MobileCatControls.Instance;
            Vector2 point=MobileCatControls.ActionButtonCentre(Screen.safeArea,MobileCatControls.ControlRadius(new Vector2(Screen.width,Screen.height),Screen.safeArea));
            object[] args={987,point,false,false,false,false};
            typeof(MobileCatControls).GetMethod("ProcessPointer",Private).Invoke(mobile,args);
            typeof(CatController).GetMethod("Update",Private).Invoke(cat,null);
            Check((bool)typeof(CatController).GetField("isPushing",Private).GetValue(cat)||(bool)typeof(CatController).GetField("pushRequested",Private).GetValue(cat),"Mobile action starts or queues push without Keyboard.current");
            typeof(CatController).GetMethod("FixedUpdate",Private).Invoke(cat,null);
        }finally{foreach(var keyboard in keyboards)InputSystem.AddDevice(keyboard);}
        start=rb.position;yield return new WaitForSeconds(1f);
        Check(Vector3.Distance(start,rb.position)>.06f,"On-screen action through animation produces real prop motion");
        value.RestoreSave(state);Physics.SyncTransforms();
        Pose(new Vector3(30,1.225f,29.70f),Vector3.forward);
        accepted=cat.TryPushNearby();yield return new WaitForSeconds(.12f);bool second=cat.TryPushNearby();yield return new WaitForSeconds(1.3f);
        Check(accepted&&second&&rb.position.z-state.position.z>.22f,"Fast second tap is buffered, not discarded; distance="+(rb.position.z-state.position.z));
        value.RestoreSave(state);Physics.SyncTransforms();
        var blocker=Box("Occluding wall",new Vector3(30,1.4f,29.82f),new Vector3(1,.8f,.04f));
        Physics.SyncTransforms();
        Check(!cat.TryPushNearby(),"Cannot reach through a solid wall");blocker.enabled=false;
        Pose(new Vector3(30,1.225f,28.5f),Vector3.forward);Check(!cat.TryPushNearby(),"Out-of-reach prop is not remotely pushed");
        Pose(new Vector3(30,1.225f,29.7f),Vector3.forward);Shot(prop,"runtime");
        Box("Landing floor",new Vector3(30,-.05f,30),new Vector3(8,.1f,8));
        value.RestoreSave(state);prop.transform.position+=Vector3.forward*1.96f;Physics.SyncTransforms();
        b=BoundsOf(prop);Pose(new Vector3(b.center.x,b.min.y+.225f,b.min.z-.3f),Vector3.forward);
        noise=NoiseManager.I.noise;int receipt=GameManager.I.Receipt.Count;
        accepted=cat.TryPushNearby();yield return new WaitForSeconds(2.5f);
        Check(accepted&&value.IsDestroyed&&NoiseManager.I.noise>noise&&GameManager.I.Receipt.Count==receipt+1,"Pushed-off prop scores and creates noise only on lower impact");
        noise=NoiseManager.I.noise;value.MarkDestroyed();value.MarkDestroyed();yield return new WaitForSeconds(.3f);
        Check(GameManager.I.Receipt.Count==receipt+1&&Mathf.Approximately(noise,NoiseManager.I.noise),"Repeated impacts cannot duplicate damage or noise");
        EditorApplication.ExecuteMenuItem("Catastrophe/Validate Cat Solid Collision");
        File.AppendAllText(report,"Original scene not saved; test save keys restored on exit.\n");
        EditorApplication.isPlaying=false;
    }
    BoxCollider Box(string name,Vector3 p,Vector3 size){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(fixture.transform);g.transform.position=p;g.transform.localScale=size;return g.GetComponent<BoxCollider>();}
    void Shot(GameObject target,string name)
    {
        var go=new GameObject("Temporary push verification camera");var cam=go.AddComponent<Camera>();cam.nearClipPlane=.01f;cam.fieldOfView=48;cam.transform.position=target.transform.position+new Vector3(.8f,.7f,-1.2f);cam.transform.LookAt(target.transform.position+Vector3.down*.05f);
        var rt=RenderTexture.GetTemporary(1000,750,24);var previous=RenderTexture.active;var t=new Texture2D(1000,750,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1000,750),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+".png",t.EncodeToPNG());}
        finally{RenderTexture.active=previous;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(t);Object.Destroy(go);}
    }
}
#endif
