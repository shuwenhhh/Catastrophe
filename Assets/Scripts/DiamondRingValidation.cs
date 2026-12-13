#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class DiamondRingValidation:MonoBehaviour
{
    const string Flag="DiamondRingCheck",Dir="Validation/DiamondRing";
    static readonly string[] SaveKeys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    [MenuItem("Catastrophe/Hidden Treasures/Verify Diamond Ring In Play")]
    static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");foreach(var key in SaveKeys){SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));if(key==SaveKeys[2])SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));else SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}SessionState.SetBool(Flag+"background",Application.runInBackground);SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;}
    [InitializeOnLoadMethod]static void Hook(){EditorApplication.playModeStateChanged+=s=>{
        if(!SessionState.GetBool(Flag,false))return;
        if(s==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>new GameObject("Disposable diamond ring QA").AddComponent<DiamondRingValidation>();
        if(s==PlayModeStateChange.EnteredEditMode){foreach(var key in SaveKeys){if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);else if(key==SaveKeys[2])PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));}PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);SessionState.SetBool(Flag,false);}
    };}
    void Check(bool pass,string text)=>File.AppendAllText(Dir+"/play.txt",(pass?"PASS ":"FAIL ")+text+"\n");
    IEnumerator Start(){Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/play.txt",DateTime.UtcNow+"\n");var run=Test();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Check(false,e.ToString());EditorApplication.isPlaying=false;yield break;}if(!more)break;yield return run.Current;}}
    IEnumerator Test()
    {
        Application.runInBackground=true;yield return new WaitForSecondsRealtime(2);
        UnityEngine.Object.FindAnyObjectByType<GameFlowUI>().ResumeGame();
        var ring=GameObject.Find("Hidden Diamond");var band=ring.transform.Find("Rounded gold ring and setting");var item=ring.GetComponent<Valuable>();var rb=ring.GetComponent<Rigidbody>();var col=ring.GetComponent<BoxCollider>();
        Check(band&&band.GetComponent<MeshFilter>().sharedMesh,"Live scene has a genuine 3D gold band and setting");
        var gem=ring.transform.Find("Detailed Diamond Model").GetComponentInChildren<Renderer>();
        Check(gem.enabled&&gem.bounds.size.x>.10f&&gem.bounds.size.x<.20f,"Original gemstone remains visible at readable size: "+gem.bounds.size);
        Check(ring.GetComponentsInChildren<Rigidbody>().Length==1&&ring.GetComponentsInChildren<Collider>().Length==1,"One shared body/collider; no detached or duplicate scoring parts");
        Check(item.itemName=="Diamond Ring"&&GameManager.UsdValue(item.chaosValue,item.itemName)==350,"English Diamond Ring name; existing $350 value retained");
        bool penetration=false;Physics.SyncTransforms();
        foreach(var c in Physics.OverlapBox(col.bounds.center,col.bounds.extents,Quaternion.identity,~0,QueryTriggerInteraction.Ignore)){
            if(c.attachedRigidbody==rb)continue;
            if(Physics.ComputePenetration(col,col.transform.position,col.transform.rotation,c,c.transform.position,c.transform.rotation,out _,out float depth)&&depth>.008f){penetration=true;File.AppendAllText(Dir+"/play.txt","Overlap: "+c.name+" depth="+depth+"\n");}
        }
        Check(!penetration,"Original hiding position clear of wall, plant and table penetration");
        var plant=GameObject.Find("Window green plant");bool active=plant.activeSelf;plant.SetActive(false);
        Shot(ring,"ring-on-table");plant.SetActive(active);
        var cat=UnityEngine.Object.FindAnyObjectByType<CatController>();cat.enabled=false;var catBody=cat.GetComponent<Rigidbody>();catBody.isKinematic=true;
        var b=col.bounds;var p=new Vector3(b.max.x+.23f,b.min.y+.225f,b.center.z);cat.transform.SetPositionAndRotation(p,Quaternion.identity);catBody.position=p;catBody.rotation=Quaternion.identity;Physics.SyncTransforms();
        int score=GameManager.I.chaosScore;float noise=NoiseManager.I.noise;var initial=item.CaptureSave();var start=rb.position;
        bool accepted=cat.TryPushNearby();yield return new WaitForSeconds(.8f);
        Check(accepted&&Vector3.Distance(start,rb.position)>.04f,"Actual cat pushes the entire ring; distance="+Vector3.Distance(start,rb.position));
        Check(!item.IsDestroyed&&score==GameManager.I.chaosScore&&NoiseManager.I.noise<=noise+.01f,"Table push does not prematurely add damage or noise");
        item.RestoreSave(initial);rb.isKinematic=true;ring.transform.SetPositionAndRotation(new Vector3(1.1f,1.2f,1.5f),Quaternion.Euler(30,20,10));rb.position=ring.transform.position;rb.rotation=ring.transform.rotation;Physics.SyncTransforms();item.ActivatePhysics();
        yield return new WaitForSeconds(3);
        Check(item.IsDestroyed&&GameManager.I.chaosScore>score,"Dropped ring registers a real break");int once=GameManager.I.chaosScore;item.MarkDestroyed();Check(GameManager.I.chaosScore==once,"Repeat destruction does not duplicate price");
        Shot(ring,"ring-fallen");EditorApplication.isPlaying=false;
    }
    static void Shot(GameObject ring,string name)
    {
        var renderers=ring.GetComponentsInChildren<Renderer>();var b=renderers[0].bounds;foreach(var r in renderers.Skip(1))b.Encapsulate(r.bounds);
        var go=new GameObject("Temporary ring camera");var camera=go.AddComponent<Camera>();camera.nearClipPlane=.01f;camera.fieldOfView=38;camera.transform.position=b.center+new Vector3(-.27f,.46f,-.40f);camera.transform.LookAt(b.center);
        var rt=RenderTexture.GetTemporary(1100,850,24);var prev=RenderTexture.active;var tex=new Texture2D(1100,850,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1100,850),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+".png",tex.EncodeToPNG());}
        finally{RenderTexture.active=prev;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Destroy(go);}
    }
}
#endif
