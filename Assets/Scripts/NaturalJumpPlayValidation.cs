#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// Explicit opt-in QA; never instantiated by gameplay or included in a build.
public sealed class NaturalJumpPlayValidation : MonoBehaviour
{
    const string Flag="NaturalJumpQA";
    static bool HighTuck=>SessionState.GetBool(Flag+"highTuck",false);
    static string Dir=>HighTuck?"Validation/HighTuckJump":"Validation/NaturalJump";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    CatController cat;Rigidbody body;Animator anim;SkinnedMeshRenderer skin;Mesh baked;
    Keyboard keyboard,oldKeyboard;Key[] held=Array.Empty<Key>();
    InputSettings.EditorInputBehaviorInPlayMode oldInput;
    Camera camera;GameObject platform;int frameIndex;
    List<int>[] pads;float[] neutralPadY;
    bool cleaned;

    [InitializeOnLoadMethod]static void Hook()
    {
        EditorApplication.update-=Poll;EditorApplication.update+=Poll;
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall+=()=>new GameObject("Disposable natural jump verification").AddComponent<NaturalJumpPlayValidation>();
            if(s==PlayModeStateChange.EnteredEditMode)
            {
                foreach(string key in Keys)
                    if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);
                    else if(key==Keys[2])PlayerPrefs.SetInt(key,SessionState.GetInt(Flag+key,0));
                    else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));
                PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);
                Time.captureFramerate=SessionState.GetInt(Flag+"capture",0);SessionState.SetBool(Flag,false);
            }
        };
    }
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        bool high=File.Exists("Validation/HighTuckJump/play.request");
        if(!high&&!File.Exists("Validation/NaturalJump/play.request"))return;
        SessionState.SetBool(Flag+"highTuck",high);
        File.Delete(Dir+"/play.request");
        foreach(string key in Keys){SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));if(key==Keys[2])SessionState.SetInt(Flag+key,PlayerPrefs.GetInt(key));else SessionState.SetString(Flag+key,PlayerPrefs.GetString(key));}
        SessionState.SetBool(Flag+"background",Application.runInBackground);SessionState.SetInt(Flag+"capture",Time.captureFramerate);
        SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
    }
    void Log(string s){File.AppendAllText(Dir+"/play.txt",s+"\n");Debug.Log("NATURAL_JUMP_QA "+s);}
    void Check(bool ok,string s){if(!ok)throw new Exception(s);Log("PASS "+s);}
    T Field<T>(string n)=>(T)typeof(CatController).GetField(n,Private).GetValue(cat);
    void Feed(){if(keyboard!=null&&InputState.currentUpdateType!=InputUpdateType.Editor){keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState(held));}}
    IEnumerator Start()
    {
        Directory.CreateDirectory(Dir+"/frames");File.WriteAllText(Dir+"/play.txt",DateTime.Now+"\n");
        Application.runInBackground=true;Time.captureFramerate=60;
        var routines=new Stack<IEnumerator>();routines.Push(Run());
        while(routines.Count>0)
        {
            bool more=false;var routine=routines.Peek();
            try{more=routine.MoveNext();}catch(Exception e){Log("FAIL "+e);Finish();yield break;}
            if(!more){routines.Pop();continue;}
            if(routine.Current is IEnumerator child){routines.Push(child);continue;}
            yield return routine.Current;
        }
        Finish();
    }
    IEnumerator Run()
    {
        yield return null;yield return null;
        cat=Object.FindAnyObjectByType<CatController>();body=cat.GetComponent<Rigidbody>();anim=cat.GetComponentInChildren<Animator>();skin=cat.GetComponentInChildren<SkinnedMeshRenderer>();
        Object.FindAnyObjectByType<GameFlowUI>().BeginGame();
        Check(AssetDatabase.GetAssetPath(skin.sharedMesh).Contains(HighTuck?"HighTuckJump":"NaturalJump"),"Live player uses new skinned model and rig");
        Check(anim.runtimeAnimatorController.animationClips.Any(c=>c.name==(HighTuck?"Cat_Jump_HighTuck_B":"Cat_Jump_Natural_A"))&&!anim.applyRootMotion,"Live Animator uses requested jump with physical root motion disabled");
        Check(anim.transform.IsChildOf(cat.transform)&&skin.transform.IsChildOf(cat.transform)&&!anim.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.enabled),"Physics body and visible animated mesh belong to the same player; no sprite fallback");
        var follow=Camera.main.GetComponent<ThirdPersonCamera>();if(follow)follow.enabled=false;
        oldKeyboard=Keyboard.current;oldInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.onBeforeUpdate+=Feed;
        platform=GameObject.CreatePrimitive(PrimitiveType.Cube);platform.name="Disposable natural jump ground";
        platform.transform.position=new Vector3(30,-.10f,30);platform.transform.localScale=new Vector3(8,.2f,8);
        camera=new GameObject("Disposable jump evidence camera").AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=1.1f;
        camera.nearClipPlane=.02f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.88f,.85f,.77f);
        camera.transform.position=new Vector3(32.5f,1.1f,31);camera.transform.LookAt(new Vector3(30,.78f,30));
        baked=new Mesh();Pose(new Vector3(30,.24f,30),Quaternion.identity);
        yield return new WaitForSeconds(.5f);MeasurePads();
        // Repeat both input modes; every trial uses real input, Animator and physics.
        for(int trial=0;trial<6;trial++)
        {
            Pose(new Vector3(30,.24f,30),Quaternion.identity);yield return new WaitForSeconds(.3f);
            bool longJump=trial%2==1;float start=Time.time,baseY=body.position.y,apex=0;
            bool sawPrepare=false,sawFlight=false,sawRecovery=false;float[] highestPad=new float[4];
            held=new[]{Key.Space};frameIndex=0;float nextShot=0;
            while(Time.time-start<1.75f)
            {
                float elapsed=Time.time-start;
                if(elapsed>(longJump?.40f:.035f))held=Array.Empty<Key>();
                apex=Mathf.Max(apex,body.position.y-baseY);
                sawPrepare|=Field<bool>("jumpPreparing")&&Mathf.Abs(body.position.y-baseY)<.025f;
                sawFlight|=anim.GetCurrentAnimatorStateInfo(0).IsName("Jump")&&anim.GetFloat("JumpPhase")>.4f;
                sawRecovery|=!Field<bool>("isJumping")&&anim.GetFloat("JumpPhase")>.78f&&anim.GetFloat("JumpPhase")<.99f;
                if(anim.GetFloat("JumpPhase")>.4f&&anim.GetFloat("JumpPhase")<.65f)
                {
                    var ys=PadHeights();for(int i=0;i<4;i++)highestPad[i]=Mathf.Max(highestPad[i],ys[i]-body.position.y-neutralPadY[i]);
                }
                if(trial==1&&elapsed>=nextShot)
                {
                    yield return new WaitForEndOfFrame();Shot($"frames/frame-{frameIndex++:D3}",800,600);nextShot+=1f/30f;
                }
                yield return null;
            }
            Check(sawPrepare&&sawFlight&&sawRecovery,$"Trial {trial+1}: grounded anticipation, flight, landing recovery");
            Check(longJump?apex>1.15f&&apex<1.50f:apex>.35f&&apex<.56f,$"Trial {trial+1} {(longJump?"held":"tap")} rise={apex:F3}m");
            Check(highestPad.All(y=>y>.008f),$"Trial {trial+1} all four mesh paw pads articulate above rest: "+string.Join(", ",highestPad.Select(v=>v.ToString("F3"))));
            if(HighTuck)Check(highestPad[2]>.085f&&highestPad[3]>.085f,$"Trial {trial+1}: both hind paws tuck clear of the extended stance");
            Check(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&Mathf.Abs(body.position.y-baseY)<.025f,$"Trial {trial+1}: stable ground and Idle return");
        }
        // Gait is checked on the installed prefab, not a legacy model fixture.
        var anchor=body.position;held=new[]{Key.W};yield return new WaitForSeconds(.3f);
        Check(anim.GetCurrentAnimatorStateInfo(0).IsName("Walk"),"Walk state is active while moving");
        yield return new WaitForEndOfFrame();Shot("walk-contact",800,600);
        yield return new WaitForSeconds(.17f);yield return new WaitForEndOfFrame();Shot("walk-lift",800,600);
        yield return new WaitForSeconds(.23f);held=Array.Empty<Key>();yield return new WaitForSeconds(.3f);
        Check(Vector3.Distance(anchor,body.position)>.25f&&anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"),"Walk moves and stops after repeated jumps");
        Check(Vector3.Dot((body.position-anchor).normalized,cat.transform.forward)>.9f,"The walking mesh faces its direction of travel");

        var chair=GameObject.Find("Chair 01");
        var seat=chair.GetComponentsInChildren<Collider>().First(c=>c.enabled&&c.name.IndexOf("Seat",StringComparison.OrdinalIgnoreCase)>=0);
        Log("Chair seat "+seat.bounds);
        var b=seat.bounds;
        yield return Traverse("chair",new Vector3(b.min.x-.82f,.235f,b.center.z),new Vector3(b.center.x,b.max.y+.225f,b.center.z),true);
        var table=GameObject.Find("Table");
        var tabletop=table.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&c.bounds.size.x>.6f&&c.bounds.size.z>.5f).OrderByDescending(c=>c.bounds.max.y).First();
        b=tabletop.bounds;Log("Table top "+b);
        // Continue from the seat just reached: this is the natural step-up
        // route, rather than spawning beneath the shelving beside the table.
        yield return Traverse("table",body.position,new Vector3(body.position.x,b.max.y+.225f,b.min.z+.30f),false);
        var tv=GameObject.Find("TV cabinet - extended walkable top").GetComponent<Collider>();b=tv.bounds;Log("TV top "+b);
        yield return Traverse("tv-cabinet",new Vector3(b.center.x+.95f,.235f,b.max.z+.72f),new Vector3(b.center.x+.95f,b.max.y+.225f,b.max.z-.35f),true);
        if(follow)
        {
            follow.enabled=true;yield return new WaitForSeconds(.6f);
            var viewport=Camera.main.WorldToViewportPoint(skin.bounds.center);
            Check(viewport.z>0&&viewport.x>.05f&&viewport.x<.95f&&viewport.y>.05f&&viewport.y<.95f,"Gameplay camera frames the new cat on furniture");
        }
        var collisionQA=Type.GetType("CatSolidCollisionValidation, Assembly-CSharp-Editor");
        Check(collisionQA!=null,"Collision regression fixture available");
        collisionQA.GetMethod("Run",BindingFlags.Public|BindingFlags.Static).Invoke(null,null);
        var collisionReport=File.ReadAllText("Validation/CatSolidCollision.txt");
        Check(!collisionReport.Contains("FAIL")&&collisionReport.Contains("thin-leg sweep stops speed=20"),"Thin-leg, high-speed sweep, turning and trigger collision regressions pass");
        Log("PASS complete; no authored scene saved; original player save/history restored on exit");
    }
    IEnumerator Traverse(string name,Vector3 from,Vector3 to,bool full)
    {
        held=Array.Empty<Key>();var forward=to-from;forward.y=0;forward.Normalize();
        Pose(from,Quaternion.LookRotation(forward));Camera.main.transform.rotation=Quaternion.LookRotation(forward);
        yield return new WaitForSeconds(.30f);
        bool record=name==(HighTuck?"chair":"table");int shot=0;float nextShot=0;
        if(record)
        {
            Directory.CreateDirectory(Dir+"/step-up-frames");
            var center=(from+to)*.5f+Vector3.up*(HighTuck?.25f:.12f);
            camera.transform.position=center+(HighTuck?new Vector3(-1.8f,.55f,1.1f):new Vector3(1.8f,.45f,1.1f));camera.transform.LookAt(center);camera.orthographicSize=HighTuck?1.15f:.75f;
        }
        float start=Time.time,apex=body.position.y;held=new[]{Key.W,Key.Space};
        while(Time.time-start<2.2f)
        {
            float remaining=Vector3.Dot(to-body.position,forward);bool move=remaining>.035f;
            bool jump=Time.time-start<(full?.40f:.035f);
            held=move?(jump?new[]{Key.W,Key.Space}:new[]{Key.W}):(jump?new[]{Key.Space}:Array.Empty<Key>());
            apex=Mathf.Max(apex,body.position.y);
            if(record&&Time.time-start>=nextShot&&Time.time-start<1.5f)
            {
                yield return new WaitForEndOfFrame();Shot($"step-up-frames/frame-{shot++:D3}",1000,750);nextShot+=1f/30f;
            }
            yield return null;
        }
        held=Array.Empty<Key>();yield return new WaitForSeconds(.3f);
        camera.transform.position=body.position+new Vector3(1.6f,.7f,1.7f);camera.transform.LookAt(body.position);camera.orthographicSize=.9f;
        yield return new WaitForEndOfFrame();Shot("landed-"+name,1000,750);
        float error=Mathf.Abs(body.position.y-to.y);
        Check(error<.055f,$"Actual {name} landing: feet={body.position.y-.225f:F3}, expected={to.y-.225f:F3}, apex={apex-.225f:F3}");
        Check(!Field<bool>("isJumping")&&anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"),name+" settles to Idle");
    }
    void Pose(Vector3 p,Quaternion q){body.position=p;body.rotation=q;body.linearVelocity=Vector3.zero;cat.transform.SetPositionAndRotation(p,q);Physics.SyncTransforms();}
    void MeasurePads()
    {
        skin.BakeMesh(baked);var vs=baked.vertices;var weights=skin.sharedMesh.boneWeights;
        string[] prefixes={"Front_R","Front_L","Back_R","Back_L"};pads=new List<int>[4];
        for(int leg=0;leg<4;leg++)
        {
            pads[leg]=new List<int>();var candidates=new List<int>();
            for(int i=0;i<vs.Length;i++)
            {
                var w=weights[i];int[] ids={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] ws={w.weight0,w.weight1,w.weight2,w.weight3};
                float weight=0;for(int j=0;j<4;j++)if(skin.bones[ids[j]].name.StartsWith(prefixes[leg]))weight+=ws[j];
                if(weight>.7f)candidates.Add(i);
            }
            Check(candidates.Count>0,prefixes[leg]+" weighted vertices="+candidates.Count);
            float bottom=candidates.Min(i=>BakedWorld(vs[i]).y);
            pads[leg]=candidates.Where(i=>BakedWorld(vs[i]).y<bottom+.018f).ToList();
            Log(prefixes[leg]+$" minimum relative Y={bottom-body.position.y:F4}; skin scale={skin.transform.lossyScale}");
            Check(Mathf.Abs(bottom-body.position.y+.225f)<.025f,prefixes[leg]+" neutral pad aligns to physical floor");
            Check(pads[leg].Count>10,prefixes[leg]+" mesh pad vertices="+pads[leg].Count);
        }
        neutralPadY=PadHeights().Select(y=>y-body.position.y).ToArray();
    }
    // BakeMesh already includes the scaled bone matrices. Applying lossyScale
    // again would report falsely floating pads on this nested imported rig.
    Vector3 BakedWorld(Vector3 v)=>skin.transform.position+skin.transform.rotation*v;
    float[] PadHeights(){skin.BakeMesh(baked);var v=baked.vertices;return pads.Select(p=>p.Average(i=>BakedWorld(v[i]).y)).ToArray();}
    void Shot(string name,int w,int h)
    {
        var rt=RenderTexture.GetTemporary(w,h,24);var prev=RenderTexture.active;var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();File.WriteAllBytes(Dir+"/"+name+".png",tex.EncodeToPNG());}
        finally{camera.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);}
    }
    void Cleanup()
    {
        if(cleaned)return;cleaned=true;InputSystem.onBeforeUpdate-=Feed;
        if(keyboard!=null){InputSystem.RemoveDevice(keyboard);oldKeyboard?.MakeCurrent();InputSystem.settings.editorInputBehaviorInPlayMode=oldInput;}
        if(baked)Object.Destroy(baked);if(camera)Object.Destroy(camera.gameObject);if(platform)Object.Destroy(platform);
    }
    void OnDestroy()=>Cleanup();
    void Finish(){Cleanup();EditorApplication.isPlaying=false;}
}
#endif
