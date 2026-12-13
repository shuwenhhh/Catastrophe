using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Imports refined Blender props without changing gameplay or save data.</summary>
[InitializeOnLoad]
public static class RefinedLifestyleSetup
{
    const string Folder = "Assets/Art/Props/CatLifestyle";
    const string Request = "Temp/RefineLifestyle.request";
    static readonly string[] Ids = { "CatFoodBowl", "WaterBowl", "CatFoodBag", "TreatJar", "ToyMouse", "CatPhotoFrame", "TissueBox" };
    [Serializable] class Palette { public Swatch[] materials; }
    [Serializable] class Swatch { public string name; public float[] color; public float smoothness; public float alpha; }
    static RefinedLifestyleSetup() { if(File.Exists(Request)) EditorApplication.update += Run; }
    static void Run()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= Run;
        try { Build(); File.Delete(Request); }
        catch(Exception e) { Debug.LogException(e); }
    }

    [MenuItem("Catastrophe/Art/Build Refined Lifestyle Props")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Build refined props in Edit Mode.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/LivingRoom.unity") throw new InvalidOperationException("Open LivingRoom before applying props.");
        var palette=JsonUtility.FromJson<Palette>(File.ReadAllText(Folder+"/Refined/materials.json"));
        var materials=new Dictionary<string,Material>();
        Directory.CreateDirectory(Folder+"/Refined/Materials");
        foreach(var s in palette.materials)
        {
            string path=Folder+"/Refined/Materials/"+s.name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path); }
            m.SetColor("_BaseColor",new Color(s.color[0],s.color[1],s.color[2],s.alpha));m.SetFloat("_Smoothness",s.smoothness);
            m.SetFloat("_Metallic",0);
            if(s.alpha<1)
            {
                m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;
            }
            if(s.name=="Lifestyle_Photo")
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon/CatastropheIcon.png"));
            EditorUtility.SetDirty(m);materials[s.name]=m;
        }
        var report=new List<string> { "Authored Blender meshes; actual scene-scale dimensions below (metres)." };
        foreach(string id in Ids)
        {
            string path=Folder+"/Refined/"+id+".fbx";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.globalScale=1;importer.useFileScale=true;importer.bakeAxisConversion=true;
            importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;
            importer.importNormals=ModelImporterNormals.Import;importer.isReadable=true;importer.SaveAndReimport();
            var previous=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+id+".prefab");
            var root=new GameObject(previous.name);
            try
            {
                var visual=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                visual.name="Authored "+id;visual.transform.SetParent(root.transform,false);
                foreach(var r in visual.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials=r.sharedMaterials.Select(m=>materials[m.name]).ToArray();
                    if(r.sharedMaterials.Any(m=>m.name.Contains("Glass"))) r.shadowCastingMode=ShadowCastingMode.Off;
                }
                Bounds b=BoundsOf(root);visual.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);b=BoundsOf(root);
                var col=root.AddComponent<BoxCollider>();col.center=b.center;col.size=b.size;
                var body=root.AddComponent<Rigidbody>();EditorUtility.CopySerialized(previous.GetComponent<Rigidbody>(),body);
                var value=root.AddComponent<Valuable>();EditorUtility.CopySerialized(previous.GetComponent<Valuable>(),value);
                var score=root.AddComponent<ScoreItem>();EditorUtility.CopySerialized(previous.GetComponent<ScoreItem>(),score);
                int triangles=root.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
                if(b.size.y>.35f || b.size.x>.35f || b.size.z>.35f) throw new Exception("Unexpected scale: "+id+" "+b.size);
                report.Add($"PASS {id}: size {b.size:F3}, {triangles} triangles; original value/noise retained.");
                PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+id+".prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }
        AssetDatabase.SaveAssets();
        // Give the tabletop blue mug a believable 12 cm height; repeat-safe.
        var mug=GameObject.Find("Cup 2");
        if(mug)
        {
            var b=BoundsOf(mug);float bottom=b.min.y;
            Undo.RecordObject(mug.transform,"Normalize blue mug size");
            mug.transform.localScale*=.12f/b.size.y;
            mug.transform.position+=Vector3.up*(bottom-BoundsOf(mug).min.y);
            report.Add("Blue mug normalized to 0.120 m high; bottom position retained.");
        }
        CatLifestylePropPlacement.PlacePack();
        Directory.CreateDirectory("Validation/CatLifestyleRefined");
        File.WriteAllLines("Validation/CatLifestyleRefined/import.txt",report);
        Debug.Log("REFINED_LIFESTYLE_APPLIED");
    }
    static Bounds BoundsOf(GameObject g)
    {
        var rr=g.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;
        foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;
    }
}
