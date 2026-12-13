using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public static class HiddenTreasuresSetup
{
    const string Report = "Validation/HiddenTreasures";
    const string Folder = "Assets/Art/HiddenTreasures";
    const string Active = "HiddenTreasures.PlayCheck";
    static readonly string[] Models = { "Diamond", "GoldWatch", "RubyNecklace", "SagePillow" };
    static readonly string[] Names = { "Hidden Diamond", "Hidden Gold Watch", "Hidden Ruby Necklace", "Sage Hiding Pillow" };
    static readonly string[] SaveKeys = { GameSaveStore.SaveKey, GameSaveStore.HistoryKey, "Catastrophe.HighScore" };
    [Serializable] class Palette { public Paint[] materials; }
    [Serializable] class Paint { public string name; public float[] color; public float metallic, smoothness; }

    static Bounds VisibleBounds(GameObject g)
    {
        var renderers=g.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
        if (renderers.Length==0) throw new InvalidOperationException("No visible mesh: "+g.name);
        var b=renderers[0].bounds;
        foreach(var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
        return b;
    }

    [MenuItem("Catastrophe/Hidden Treasures/2 Build Prefabs And Place Treasures")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/LivingRoom.unity")
            throw new InvalidOperationException("Open LivingRoom in Edit Mode first.");
        foreach(var id in Models) if(!File.Exists(Folder+"/Models/"+id+".fbx")) throw new FileNotFoundException(id);
        Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/Prefabs");Directory.CreateDirectory(Report);
        AssetDatabase.Refresh();
        var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(Folder+"/Models/materials.json"));
        var materials=new Dictionary<string,Material>();
        foreach(var p in palette.materials)
        {
            string path=Folder+"/Materials/"+p.name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=p.name};AssetDatabase.CreateAsset(mat,path);}
            mat.SetColor("_BaseColor",new Color(p.color[0],p.color[1],p.color[2],1));
            mat.SetFloat("_Metallic",p.metallic);mat.SetFloat("_Smoothness",p.smoothness);
            if(p.name.StartsWith("DiamondFacet"))
            {
                // Pastel facet contrast remains readable without costly mobile refraction.
                var ice=Color.Lerp(new Color(p.color[0],p.color[1],p.color[2]),new Color(.87f,.95f,1f),.62f);
                mat.SetColor("_BaseColor",ice);mat.SetFloat("_Metallic",.12f);
            }
            if(p.name.StartsWith("DiamondFacet")||p.name.StartsWith("RubyFacet"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor",mat.GetColor("_BaseColor")*(p.name.StartsWith("DiamondFacet")?.28f:.10f));
            }
            EditorUtility.SetDirty(mat);materials.Add(p.name,mat);
        }
        for(int i=0;i<Models.Length;i++)
        {
            string id=Models[i],path=Folder+"/Models/"+id+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale=1;importer.useFileScale=true;importer.bakeAxisConversion=true;
            importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
            importer.meshCompression=ModelImporterMeshCompression.Off;importer.isReadable=false;
            importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();
            var root=new GameObject(Names[i]);
            try
            {
                var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                visual.name="Detailed "+id+" Model";visual.transform.SetParent(root.transform,false);
                foreach(var r in visual.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials=r.sharedMaterials.Select(m=>materials.TryGetValue(m.name,out var match)?match:throw new InvalidOperationException("Unmapped material: "+m.name)).ToArray();
                var b=VisibleBounds(root);
                visual.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
                b=VisibleBounds(root);
                var box=root.AddComponent<BoxCollider>();box.center=b.center;
                box.size=new Vector3(b.size.x,Mathf.Max(.012f,b.size.y),b.size.z);
                if(i<4)
                {
                    var body=root.AddComponent<Rigidbody>();body.mass=1;body.isKinematic=true;
                    body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                    var score=root.AddComponent<ScoreItem>();
                    score.DisplayName=new[]{"Diamond","Gold Watch","Ruby Necklace","Sofa Pillow"}[i];
                    // Reuse the existing USD conversion: $350 / $220 / $280.
                    score.Points=new[]{1750,1100,1400,125}[i];score.Noise=new[]{12f,16f,12f,4f}[i];score.Weight=1;
                }
                if(i==0)DiamondRingSetup.Configure(root);
                PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Prefabs/"+id+".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
        var group=GameObject.Find("Hidden Treasures (editable)");
        if(!group){group=new GameObject("Hidden Treasures (editable)");Undo.RegisterCreatedObjectUndo(group,"Place hidden treasures");}
        for(int i=0;i<Models.Length;i++)
        {
            // Rebuilding assets never snaps the user's manually placed instances back.
            if(group.transform.Find(Names[i])) continue;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Prefabs/"+Models[i]+".prefab"));
            go.name=Names[i];go.transform.SetParent(group.transform,true);
            Undo.RegisterCreatedObjectUndo(go,"Place "+Names[i]);
            if(i==0)
            {
                var plant=GameObject.Find("Window green plant");var top=GameObject.Find("Console oak top").GetComponent<Collider>().bounds;
                var p=VisibleBounds(plant);go.transform.rotation=Quaternion.Euler(0,17,0);
                PlaceBottom(go,new Vector3(p.center.x,top.max.y+.004f,p.max.z+.13f));
            }
            else if(i==1) PlaceBottom(go,new Vector3(-2.22f,GameObject.Find("Seat cushion 0").GetComponent<Collider>().bounds.max.y+.004f,2.756f));
            else if(i==2)
            {
                var top=GameObject.Find("TV cabinet - extended walkable top").GetComponent<Collider>().bounds;
                PlaceBottom(go,new Vector3(top.center.x,top.max.y+.004f,-2.835f));
            }
            else
            {
                go.transform.rotation=Quaternion.Euler(73,0,-7);
                PlaceBottom(go,new Vector3(-2.22f,GameObject.Find("Seat cushion 0").GetComponent<Collider>().bounds.max.y+.004f,2.50f));
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        }
        Physics.SyncTransforms();AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(group.scene);EditorSceneManager.SaveScene(group.scene);
        Selection.activeGameObject=group;
        Audit(false);CaptureAll();Debug.Log("HIDDEN_TREASURES_BUILT: independent editable prefabs; existing USD, pushing and saving systems reused.");
    }

    [MenuItem("Catastrophe/Push/Enable Movable Hiding Pillow")]
    public static void EnableMovablePillow()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        string path=Folder+"/Prefabs/SagePillow.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var rb=root.GetComponent<Rigidbody>();if(!rb)rb=root.AddComponent<Rigidbody>();
            rb.mass=1;rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var score=root.GetComponent<ScoreItem>();if(!score)score=root.AddComponent<ScoreItem>();
            score.DisplayName="Sofa Pillow";score.Points=125;score.Noise=4;score.Weight=1;
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        Debug.Log("Hiding pillow is now movable. Existing scene placement is unchanged.");
    }

    static void PlaceBottom(GameObject go,Vector3 target)
    {
        var b=VisibleBounds(go);go.transform.position+=target-new Vector3(b.center.x,b.min.y,b.center.z);
    }

    [MenuItem("Catastrophe/Hidden Treasures/3 Capture Hiding Spots")]
    public static void CaptureAll()
    {
        Directory.CreateDirectory(Report);
        Capture("Diamond-discovery",new Vector3(.30f,1.12f,3.12f),VisibleBounds(GameObject.Find(Names[0])).center,48);
        Capture("Diamond-hidden",new Vector3(.9f,.94f,1.85f),new Vector3(.9f,.91f,2.88f),58);
        Capture("Watch-discovery",new Vector3(-1.68f,.89f,2.67f),VisibleBounds(GameObject.Find(Names[1])).center,48);
        Capture("Watch-hidden",new Vector3(-2.22f,.67f,1.72f),new Vector3(-2.22f,.62f,2.65f),50);
        Capture("Necklace-discovery",new Vector3(-.65f,1.18f,-2.97f),VisibleBounds(GameObject.Find(Names[2])).center,43);
        Capture("Necklace-hidden",new Vector3(-1.7f,1.05f,-1.28f),new Vector3(-1.7f,1.04f,-2.70f),55);
    }
    static void Capture(string name,Vector3 position,Vector3 target,float fov)
    {
        var g=new GameObject("Temporary treasure preview");var camera=g.AddComponent<Camera>();
        camera.transform.position=position;camera.transform.LookAt(target);camera.fieldOfView=fov;camera.nearClipPlane=.015f;
        var rt=RenderTexture.GetTemporary(1280,900,24);var previous=RenderTexture.active;
        var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);
        try {camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();File.WriteAllBytes(Report+"/"+name+".png",tex.EncodeToPNG());}
        finally {RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(g);}
    }

    static int Audit(bool runtime)
    {
        var lines=new List<string>();int failures=0;
        for(int i=0;i<3;i++)
        {
            var go=GameObject.Find(Names[i]);bool exists=go&&go.activeInHierarchy;
            if(!exists){failures++;lines.Add("FAIL missing "+Names[i]);continue;}
            var b=VisibleBounds(go);var body=go.GetComponent<Rigidbody>();var col=go.GetComponent<Collider>();
            bool materials=go.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m&&m.shader&&m.shader.isSupported));
            bool valid=body&&col&&col.enabled&&materials&&b.size.magnitude<.6f&&b.size.magnitude>.1f;
            if(!valid)failures++;
            lines.Add($"{(valid?"PASS":"FAIL")} {Names[i]} bounds={b} materials={materials} prefab={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)}");
            int triangles=go.GetComponentsInChildren<MeshFilter>().Sum(f=>(int)(Enumerable.Range(0,f.sharedMesh.subMeshCount).Sum(s=>(long)f.sharedMesh.GetIndexCount(s))/3));
            lines.Add($"  triangles={triangles}, authored USD=${GameManager.UsdValue(go.GetComponent<ScoreItem>().Points,go.GetComponent<ScoreItem>().DisplayName)}");
            foreach(var other in Physics.OverlapBox(b.center,b.extents*.97f,Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
            {
                if(other.transform.IsChildOf(go.transform)||other==col||!other.enabled)continue;
                if(Physics.ComputePenetration(col,col.transform.position,col.transform.rotation,other,other.transform.position,other.transform.rotation,out _,out float depth)&&depth>.008f)
                {lines.Add($"FAIL penetration {other.name}, depth={depth:F4}");failures++;}
            }
            if(runtime && (!go.GetComponent<Valuable>() || go.GetComponent<Valuable>().IsDestroyed)) {lines.Add("FAIL valuable missing or destroyed before interaction");failures++;}
        }
        lines.Add("Failures="+failures);
        File.WriteAllLines(Report+(runtime?"/runtime-audit.txt":"/authored-audit.txt"),lines);
        return failures;
    }

    static double began;static int stage;static Vector3 watchStart;static float beforeNoise;static int beforeScore;
    [InitializeOnLoadMethod] static void HookPlay()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(!SessionState.GetBool(Active,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode){began=EditorApplication.timeSinceStartup;stage=0;EditorApplication.update+=Tick;}
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.update-=Tick;
                foreach(var key in SaveKeys)
                {
                    if(!SessionState.GetBool(Active+key+"Exists",false))PlayerPrefs.DeleteKey(key);
                    else if(key=="Catastrophe.HighScore")PlayerPrefs.SetInt(key,SessionState.GetInt(Active+key,0));
                    else PlayerPrefs.SetString(key,SessionState.GetString(Active+key,""));
                }
                PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Active+"Background",false);SessionState.SetBool(Active,false);
            }
        };
    }
    [MenuItem("Catastrophe/Hidden Treasures/4 Verify In Play Mode")]
    public static void Test()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop current Play before validation");
        foreach(var key in SaveKeys)
        {
            SessionState.SetBool(Active+key+"Exists",PlayerPrefs.HasKey(key));
            if(key=="Catastrophe.HighScore")SessionState.SetInt(Active+key,PlayerPrefs.GetInt(key,0));
            else SessionState.SetString(Active+key,PlayerPrefs.GetString(key,""));
        }
        SessionState.SetBool(Active+"Background",Application.runInBackground);SessionState.SetBool(Active,true);EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!Application.isPlaying)return;
        try
        {
            double time=EditorApplication.timeSinceStartup-began;
            if(stage==0&&time>1.5)
            {
                Application.runInBackground=true;
                Object.FindAnyObjectByType<GameFlowUI>().BeginGame();
                // No validation session should be persisted as the player's run.
                typeof(GameFlowUI).GetField("runActive",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(Object.FindAnyObjectByType<GameFlowUI>(),false);
                stage=1;began=EditorApplication.timeSinceStartup;
            }
            else if(stage==1&&time>3)
            {
                int failures=Audit(true);CaptureAll();
                var watch=GameObject.Find(Names[1]);watchStart=watch.transform.position;
                beforeNoise=NoiseManager.I.noise;beforeScore=GameManager.I.chaosScore;
                bool accepted=watch.GetComponent<Valuable>().TryNudge(Vector3.right);
                File.WriteAllText(Report+"/play-check.txt",$"Actual LivingRoom Play Mode. Initial audit failures={failures}.\nWatch nudge accepted={accepted}\n");
                stage=2;began=EditorApplication.timeSinceStartup;
            }
            else if(stage==2&&time>1)
            {
                var watch=GameObject.Find(Names[1]);float moved=Vector3.Distance(watchStart,watch.transform.position);
                File.AppendAllText(Report+"/play-check.txt",$"Watch pushed {moved:F3}m; unbroken={!watch.GetComponent<Valuable>().IsDestroyed}.\nThree treasure instances={Names.Take(3).Count(n=>GameObject.Find(n))}.\n");
                bool pushPass=moved>.002f&&!watch.GetComponent<Valuable>().IsDestroyed&&GameManager.I.chaosScore==beforeScore&&NoiseManager.I.noise<=beforeNoise+.01f;
                File.AppendAllText(Report+"/play-check.txt",$"{(pushPass?"PASS":"FAIL")} push moves without premature damage/noise; noise={beforeNoise}->{NoiseManager.I.noise}, score={beforeScore}->{GameManager.I.chaosScore}.\n");
                EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
            }
        }
        catch(Exception e){File.AppendAllText(Report+"/play-check.txt","FAIL "+e+"\n");EditorApplication.update-=Tick;EditorApplication.isPlaying=false;Debug.LogException(e);}
    }
    [MenuItem("Catastrophe/Hidden Treasures/1 Inspect Hiding Locations")]
    public static void Inspect()
    {
        Directory.CreateDirectory(Report);
        var lines = new List<string>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string n=t.name.ToLowerInvariant();
            if (!(n.Contains("sofa")||n.Contains("pillow")||n.Contains("pothos")||n.Contains("plant")||n.Contains("television")||n.Contains("tv cabinet")||n.Contains("seat cushion"))) continue;
            if (EditorUtility.IsPersistent(t)) continue;
            lines.Add($"{t.name} active={t.gameObject.activeInHierarchy} pos={t.position} rot={t.eulerAngles} scale={t.lossyScale}");
            foreach (var r in t.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled&&r.gameObject.activeInHierarchy)) lines.Add($"  R {r.name} {r.bounds}");
            foreach (var c in t.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled&&c.gameObject.activeInHierarchy)) lines.Add($"  C {c.name} trigger={c.isTrigger} {c.bounds}");
        }
        File.WriteAllLines(Report+"/locations.txt",lines);
        Debug.Log("HIDDEN_TREASURES_LOCATIONS_INSPECTED");
    }
}
