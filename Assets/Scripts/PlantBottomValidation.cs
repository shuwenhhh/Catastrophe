#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Disposable Play Mode inspection; never saves the scene or starts a game run.
public sealed class PlantBottomValidation : MonoBehaviour
{
    const string Flag="PlantBottomValidation",Dir="Validation/PlantBottom";
    [MenuItem("Catastrophe/Window Nook/Verify Plant Bottom In Play")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        SessionState.SetBool(Flag+"background",Application.runInBackground);
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod] static void Hook()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>new GameObject("Disposable plant bottom QA").AddComponent<PlantBottomValidation>();
            if(s==PlayModeStateChange.EnteredEditMode){Application.runInBackground=SessionState.GetBool(Flag+"background",false);SessionState.SetBool(Flag,false);}
        };
    }
    void Check(bool ok,string s){File.AppendAllText(Dir+"/play.txt",(ok?"PASS ":"FAIL ")+s+"\n");}
    IEnumerator Start()
    {
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/play.txt",DateTime.UtcNow+"\n");
        var run=Test();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Check(false,e.ToString());EditorApplication.isPlaying=false;yield break;}if(!more)break;yield return run.Current;}
    }
    IEnumerator Test()
    {
        Application.runInBackground=true;yield return new WaitForSecondsRealtime(2);
        string save=PlayerPrefs.GetString(GameSaveStore.SaveKey),history=PlayerPrefs.GetString(GameSaveStore.HistoryKey);
        UnityEngine.Object.FindAnyObjectByType<GameFlowUI>().ResumeGame();
        var plant=GameObject.Find("Window green plant");var item=plant.GetComponent<Valuable>();var body=plant.GetComponent<Rigidbody>();
        var pot=plant.transform.Find("Window white porcelain vase");var mesh=pot.GetComponent<MeshFilter>().sharedMesh;
        Check(AssetDatabase.GetAssetPath(mesh)=="Assets/Art/LivingRoom/WindowNook/WindowPorcelainVase.asset","Live plant uses repaired shared porcelain mesh");
        var material=pot.GetComponent<MeshRenderer>().sharedMaterial;
        Check(material.name=="Storybook_WindowWhitePorcelain","Original white ceramic material retained: "+material.name);
        // Ray-check the actual front-facing underside, not a double-sided shader.
        var probe=new GameObject("Disposable mesh probe");probe.transform.position=new Vector3(30,30,30);
        var collider=probe.AddComponent<MeshCollider>();collider.sharedMesh=mesh;Physics.SyncTransforms();
        int hitCount=0;for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var origin=probe.transform.position+new Vector3(.5f*Mathf.Cos(a),-1,.5f*Mathf.Sin(a));if(collider.Raycast(new Ray(origin,Vector3.up),out var hit,2)&&hit.normal.y<-.5f)hitCount++;}
        Check(hitCount==12,"12 underside rays hit solid downward-facing ceramic");Destroy(probe);
        var state=item.CaptureSave();int value=item.chaosValue;
        // Isolate the unchanged plant physics on a clear support; the live nook
        // can contain saved obstructions unrelated to this mesh-only repair.
        var table=GameObject.CreatePrimitive(PrimitiveType.Cube);table.name="Disposable plant support";table.transform.position=new Vector3(30,.95f,30);table.transform.localScale=new Vector3(3,.1f,3);
        var cb=plant.GetComponent<Collider>().bounds;
        plant.transform.position+=new Vector3(30,1,30)-new Vector3(cb.center.x,cb.min.y,cb.center.z);body.position=plant.transform.position;Physics.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        var start=body.position;
        bool accepted=item.TryNudge(Vector3.back);
        float maxTravel=0;float stopAt=Time.time+.8f;
        while(Time.time<stopAt){maxTravel=Mathf.Max(maxTravel,Vector3.ProjectOnPlane(body.position-start,Vector3.up).magnitude);yield return null;}
        File.AppendAllText(Dir+"/play.txt","DIAGNOSTIC position="+body.position+" start="+start+" maxTravel="+maxTravel+" kinematic="+body.isKinematic+" constraints="+body.constraints+" enabled="+item.enabled+"\n");
        // The tall plant rocks back after a stroke. This mesh-only regression
        // verifies a physical response, not permanent sliding distance.
        Check(accepted&&maxTravel>.04f,"Plant physically responds to nudge; horizontal excursion="+maxTravel+" (rocks back afterwards)");
        Check(!item.IsDestroyed&&item.chaosValue==value,"A table nudge does not break or reprice the plant");
        Destroy(table);item.RestoreSave(state);body.isKinematic=true;
        plant.transform.rotation=Quaternion.Euler(140,0,0);body.rotation=plant.transform.rotation;
        plant.transform.position=new Vector3(1.1f,1.2f,1.5f);body.position=plant.transform.position;Physics.SyncTransforms();
        Shot(plant,"underside",new Vector3(0,.65f,1));
        item.RestoreSave(state);body.isKinematic=true;plant.transform.rotation=Quaternion.Euler(0,0,105);body.rotation=plant.transform.rotation;
        plant.transform.position=new Vector3(1.1f,1.2f,1.5f);body.position=plant.transform.position;Physics.SyncTransforms();
        item.ActivatePhysics();float height=body.position.y;yield return new WaitForSeconds(3);
        Check(body.position.y<height-.3f,"Repaired plant still falls and collides with the floor");
        Check(item.IsDestroyed,"Floor impact still registers the broken plant");
        Shot(plant,"fallen",new Vector3(.6f,.7f,-.8f));
        Check(save==PlayerPrefs.GetString(GameSaveStore.SaveKey)&&history==PlayerPrefs.GetString(GameSaveStore.HistoryKey),"Existing save and game records unchanged");
        EditorApplication.isPlaying=false;
    }
    static void Shot(GameObject plant,string name,Vector3 direction)
    {
        var rr=plant.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);
        var go=new GameObject("Temporary plant camera");var c=go.AddComponent<Camera>();c.nearClipPlane=.02f;c.fieldOfView=40;c.transform.position=b.center+direction.normalized*1.15f;c.transform.LookAt(b.center);
        var rt=RenderTexture.GetTemporary(1100,850,24);var prev=RenderTexture.active;var tex=new Texture2D(1100,850,TextureFormat.RGB24,false);
        try{c.targetTexture=rt;c.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1100,850),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+".png",tex.EncodeToPNG());}
        finally{RenderTexture.active=prev;c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Destroy(go);}
    }
}
#endif
