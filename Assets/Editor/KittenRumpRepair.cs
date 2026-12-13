using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class KittenRumpRepair
{
    const string Dir="Validation/RumpRepair";
    const string Prefab="Assets/Resources/SmoothKitten3D/SmoothKitten3D.prefab";
    [MenuItem("Catastrophe/Rump Repair/1 Capture Before")]
    public static void Before(){Capture(false);}
    [MenuItem("Catastrophe/Rump Repair/2 Install Repaired Mesh")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        SoftTailKittenSetup.InstallModel("Assets/Art/SmoothKitten3D/RumpRepair/SmoothKitten3D_RumpRepair.fbx");
        Capture(true);
    }
    static double began;static int stage;static bool background;
    [MenuItem("Catastrophe/Rump Repair/3 Verify Runtime Movement")]
    public static void PlayCheck()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        SessionState.SetBool("RumpRepairCheck",true);EditorApplication.isPlaying=true;
    }
    [InitializeOnLoadMethod]static void Init()
    {
        EditorApplication.playModeStateChanged+=s=>{
            if(!SessionState.GetBool("RumpRepairCheck",false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){began=EditorApplication.timeSinceStartup;stage=0;background=Application.runInBackground;Application.runInBackground=true;EditorApplication.update+=Tick;}
            if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.update-=Tick;Application.runInBackground=background;SessionState.SetBool("RumpRepairCheck",false);}
        };
    }
    static void Tick()
    {
        if(!Application.isPlaying)return;
        try
        {
            double elapsed=EditorApplication.timeSinceStartup-began;
            if(stage==0&&elapsed>2)
            {
                var cat=Object.FindFirstObjectByType<CatController>();
                var skin=cat.GetComponentInChildren<SkinnedMeshRenderer>();
                string path=AssetDatabase.GetAssetPath(skin.sharedMesh);
                if(!path.Contains("RumpRepair"))throw new Exception("Live player loads old mesh: "+path);
                Directory.CreateDirectory(Dir);
                File.WriteAllText(Dir+"/runtime.txt","PASS live cat uses "+path+"\n");
                KittenForelegValidation.VerifyPlay();
                CatSolidCollisionValidation.Run();
                Directory.CreateDirectory("Validation/FixedTail");
                File.WriteAllText("Validation/FixedTail/input.request","Rump mesh regression: real movement, stop, jump, landing; no new save.");
                stage=1;began=EditorApplication.timeSinceStartup;
            }
            else if(stage==1&&elapsed>1)
            {RuntimeShot("runtime-walking");stage=2;}
            else if(stage==2&&elapsed>8)
            {
                RuntimeShot("runtime-rear");
                File.AppendAllText(Dir+"/runtime.txt",File.ReadAllText("Validation/FixedTail/input-checks.txt")+"\n"+File.ReadAllText("Validation/SmoothKitten3D/Forelegs/play-checks.txt")+"\n"+File.ReadAllText("Validation/CatSolidCollision.txt"));
                EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){File.AppendAllText(Dir+"/runtime.txt","FAIL "+e);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;Debug.LogException(e);}
    }
    static void RuntimeShot(string name)
    {
        var cat=Object.FindFirstObjectByType<CatController>();var skin=cat.GetComponentInChildren<SkinnedMeshRenderer>();
        var go=new GameObject("Temporary rear verification camera");var cam=go.AddComponent<Camera>();
        cam.nearClipPlane=.015f;cam.fieldOfView=38;
        var center=cat.transform.position+Vector3.up*.05f;
        cam.transform.position=center-cat.transform.forward*1.1f+Vector3.up*.1f;cam.transform.LookAt(center);
        try{Shot(cam,name);}finally{Object.DestroyImmediate(go);}
    }
    static void Capture(bool after)
    {
        Directory.CreateDirectory(Dir);
        var cat=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
        cat.hideFlags=HideFlags.HideAndDontSave;cat.transform.position=Vector3.one*200;
        var anim=cat.GetComponentInChildren<Animator>();anim.enabled=false;
        var skin=cat.GetComponentInChildren<SkinnedMeshRenderer>();
        var go=new GameObject("Disposable rump camera");var cam=go.AddComponent<Camera>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.28f,.56f,.70f);
        cam.orthographic=true;cam.orthographicSize=.33f;cam.nearClipPlane=.02f;cam.cullingMask=1<<31;
        var lightGo=new GameObject("Disposable rump light");var light=lightGo.AddComponent<Light>();
        light.type=LightType.Directional;light.intensity=1.2f;light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(40,160,0);
        foreach(var t in cat.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
        var baked=new Mesh();var solid=new Material(Shader.Find("Universal Render Pipeline/Lit"));solid.color=new Color(.6f,.6f,.6f);
        var original=skin.sharedMaterials;var lines=new System.Collections.Generic.List<string>();
        try
        {
            foreach(var clip in anim.runtimeAnimatorController.animationClips.Distinct())
            {
                Vector3[] first=null;float motion=0;
                foreach(float phase in new[]{0f,.25f,.5f,.75f})
                {
                    clip.SampleAnimation(anim.gameObject,clip.length*phase);skin.BakeMesh(baked);
                    var vs=baked.vertices;if(first==null)first=vs;else for(int i=0;i<vs.Length;i++)motion=Mathf.Max(motion,Vector3.Distance(vs[i],first[i]));
                    var center=skin.bounds.center;
                    cam.transform.position=center+new Vector3(0,.03f,-1.8f);cam.transform.LookAt(center);
                    string name=(after?"after-":"before-")+clip.name.Replace('|','_').Replace('/','_')+"-"+phase.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);
                    Shot(cam,name);
                    if(phase==0)
                    {
                        skin.sharedMaterials=original.Select(_=>solid).ToArray();Shot(cam,name+"-solid");skin.sharedMaterials=original;
                    }
                }
                lines.Add($"{clip.name}: sampled 4 phases; vertex deformation={motion:F6}m");
            }
            lines.Add($"Mesh={skin.sharedMesh.name}; vertices={skin.sharedMesh.vertexCount}; bounds={skin.bounds}; controller={anim.runtimeAnimatorController.name}; sprites={cat.GetComponentsInChildren<SpriteRenderer>().Length}; rootMotion={anim.applyRootMotion}");
            File.WriteAllLines(Dir+(after?"/after.txt":"/before.txt"),lines);
        }
        finally {Object.DestroyImmediate(cat);Object.DestroyImmediate(go);Object.DestroyImmediate(lightGo);Object.DestroyImmediate(baked);Object.DestroyImmediate(solid);}
        Debug.Log("RUMP_REPAIR_CAPTURED "+(after?"AFTER":"BEFORE"));
    }
    static void Shot(Camera cam,string name)
    {
        var rt=RenderTexture.GetTemporary(900,900,24);var old=RenderTexture.active;var t=new Texture2D(900,900,TextureFormat.RGB24,false);
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,900,900),0,0);t.Apply();File.WriteAllBytes(Dir+"/"+name+".png",t.EncodeToPNG());}
        finally{cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(t);}
    }
}
