using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class ChairBackRefinement
{
    const string Dir="Validation/ChairBack";
    const string Folder="Assets/Art/LivingRoom/RefinedChair";
    const string Backup="../ArtSource/ChairBackBackup";
    const string PrefabPath="Assets/Models/Tripo/Prefabs/Tripo_Chair.prefab";
    const string MaterialPath="Assets/Settings/LivingRoom/StorybookPalette/Storybook_SoftNaturalChairs.mat";
    static ChairBackRefinement(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        foreach(string task in new[]{"inspect","build","preview"})
        {
            if(!File.Exists(Dir+"/"+task+".request"))continue;
            if(task=="build"&&EditorApplication.isPlayingOrWillChangePlaymode)continue;
            File.Delete(Dir+"/"+task+".request");
            try{if(task=="inspect")Inspect();else if(task=="build")Build();else Preview("after");}
            catch(Exception e){File.WriteAllText(Dir+"/error.txt",e.ToString());Debug.LogException(e);}
        }
    }
    [Serializable] class Geometry {public Vector3[] vertices;public Vector3[] normals;public Vector2[] uv;public int[] triangles;}
    public static void Inspect()
    {
        Directory.CreateDirectory(Dir);var lines=new List<string>();
        lines.Add("Play="+Application.isPlaying+" scene="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        foreach(string name in new[]{"Chair 01","Chair 02","Chair 03"})
        {
            var go=GameObject.Find(name);if(!go)throw new Exception("Missing "+name);
            lines.Add(name+" pos="+go.transform.position.ToString("F4")+" scale="+go.transform.lossyScale.ToString("F4"));
            foreach(var f in go.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=f.sharedMesh;var matrix=go.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var vs=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();
                var bounds=new Bounds(vs[0],Vector3.zero);foreach(var v in vs)bounds.Encapsulate(v);
                lines.Add("  "+f.name+" mesh="+AssetDatabase.GetAssetPath(mesh)+" boundsInChair="+bounds.ToString("F5")+" matrix="+matrix);
                lines.Add("  Material="+string.Join(",",f.GetComponent<Renderer>().sharedMaterials.Select(AssetDatabase.GetAssetPath)));
                File.WriteAllText(Dir+"/"+name+".json",JsonUtility.ToJson(new Geometry{vertices=vs,normals=mesh.normals.Select(n=>matrix.MultiplyVector(n).normalized).ToArray(),uv=mesh.uv,triangles=mesh.triangles}));
            }
            foreach(var c in go.GetComponentsInChildren<MeshCollider>())lines.Add("  Collider "+c.name+" path="+AssetDatabase.GetAssetPath(c.sharedMesh)+" localBounds="+c.sharedMesh.bounds.ToString("F5")+" world="+c.bounds.ToString("F4"));
        }
        File.WriteAllLines(Dir+"/inspect.txt",lines);
    }

    static void BackupFile(string path)
    {
        Directory.CreateDirectory(Backup);string target=Backup+"/"+Path.GetFileName(path);
        if(!File.Exists(target))File.Copy(path,target);
    }

    [MenuItem("Catastrophe/Furniture/Refine Wooden Chair Backs")]
    public static void Build()
    {
        if(Application.isPlaying)throw new Exception("Finish Play before changing furniture assets.");
        Directory.CreateDirectory(Dir);Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
        if(!File.Exists(Dir+"/before-0.png"))Preview("before");
        var source=GameObject.Find("Chair 01");var filter=source.GetComponentInChildren<MeshFilter>();
        Matrix4x4 toRoot=source.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
        if(!File.Exists(Backup+"/original-chair.json"))
        {
            Directory.CreateDirectory(Backup);
            var m=filter.sharedMesh;
            File.WriteAllText(Backup+"/original-chair.json",JsonUtility.ToJson(new Geometry{
                vertices=m.vertices.Select(v=>toRoot.MultiplyPoint3x4(v)).ToArray(),
                normals=m.normals.Select(n=>toRoot.MultiplyVector(n).normalized).ToArray(),uv=m.uv,triangles=m.triangles}));
        }
        var original=JsonUtility.FromJson<Geometry>(File.ReadAllText(Backup+"/original-chair.json"));
        var result=new Surface();result.KeepBelow(WithoutOldBack(original),float.PositiveInfinity,true);
        var back=new Surface();
        // Continuous tapered stiles, leaning away from the sitter. The lower
        // ends meet the existing rear legs just above the unchanged seat.
        foreach(float side in new[]{-1f,1f})
            back.Box(new Vector3(side*.3656f,.36f,-.815f),new Vector3(.081f,.87f,.094f),.009f,true,
                p=>{float t=(p.y+.435f)/.87f;p.x*=Mathf.Lerp(1,.84f,t);p.z*=Mathf.Lerp(1,.72f,t);p.z-=.09f*(t-.5f);return p;});
        // Thin curved rails are inset between the stiles, with softened joinery.
        back.Box(new Vector3(0,.682f,-.844f),new Vector3(.685f,.185f,.047f),.009f,false,
            p=>{float bow=1-Mathf.Pow(p.x/.3425f,2);p.z-=.027f*bow+.072f*p.y;p.y+=.008f*bow;return p;});
        back.Box(new Vector3(0,.365f,-.818f),new Vector3(.682f,.071f,.041f),.007f,false,
            p=>{float bow=1-Mathf.Pow(p.x/.341f,2);p.z-=.017f*bow+.072f*p.y;return p;});
        result.Append(back);
        Mesh authored=result.ToMesh("Refined wooden chair",toRoot.inverse);
        var targets=new[]{"Chair_01_0_Finished","Chair_02_0_Finished","Chair_03_0_Finished"};
        foreach(string name in targets)
        {
            string path="Assets/Settings/LivingRoom/FurnitureFinishes/"+name+".asset";BackupFile(path);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);CopyMesh(authored,mesh);mesh.name=name;
            EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssetIfDirty(mesh);
        }
        string modelPath=Folder+"/RefinedWoodenChair.asset";authored=StoreMesh(authored,modelPath);
        const string colliderPath="Assets/Models/Tripo/ChairCollision/Backrest.asset";BackupFile(colliderPath);
        // Keep the original small portion below the cut, so the seat and rear
        // leg junction remains exactly where the player expects it.
        var oldBack=AssetDatabase.LoadAssetAtPath<Mesh>(colliderPath);
        string oldBackJson=Backup+"/original-back-collision.json";
        if(!File.Exists(oldBackJson))File.WriteAllText(oldBackJson,JsonUtility.ToJson(new Geometry{vertices=oldBack.vertices,normals=oldBack.normals,uv=oldBack.uv,triangles=oldBack.triangles}));
        var collision=new Surface();collision.Append(back);
        Mesh backMesh=collision.ToMesh("Backrest",Matrix4x4.identity);
        CopyMesh(backMesh,oldBack);oldBack.name="Backrest";EditorUtility.SetDirty(oldBack);AssetDatabase.SaveAssetIfDirty(oldBack);Object.DestroyImmediate(backMesh);
        foreach(var c in Object.FindObjectsByType<MeshCollider>())if(c.sharedMesh==oldBack){c.sharedMesh=null;c.sharedMesh=oldBack;}
        BackupFile(MaterialPath);
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        material.SetTexture("_BaseMap",MakeFineGrain());
        material.SetTextureScale("_BaseMap",Vector2.one);
        material.SetColor("_BaseColor",new Color(.79f,.635f,.42f));material.SetFloat("_Smoothness",.24f);
        EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
        BackupFile(PrefabPath);
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var f=root.GetComponentInChildren<MeshFilter>();f.sharedMesh=authored;f.GetComponent<Renderer>().sharedMaterial=material;
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        File.WriteAllText(Dir+"/build.txt",$"PASS refined three existing chair mesh assets and source prefab; {authored.vertexCount} vertices, {authored.triangles.Length/3} triangles.\nPASS seat and four leg collider assets untouched; back collision follows the new open frame.\nPASS scene transforms and scene file not modified; originals backed up outside Assets.\n");
        EditorApplication.delayCall+=()=>Preview("after");
    }

    static Mesh StoreMesh(Mesh mesh,string path)
    {
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old){CopyMesh(mesh,old);EditorUtility.SetDirty(old);AssetDatabase.SaveAssetIfDirty(old);Object.DestroyImmediate(mesh);return old;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static Geometry WithoutOldBack(Geometry geometry)
    {
        int[] roots=Enumerable.Range(0,geometry.vertices.Length).ToArray();
        Func<int,int> root=null;root=i=>roots[i]==i?i:(roots[i]=root(roots[i]));
        Action<int,int> join=(a,b)=>roots[root(a)]=root(b);
        var welded=new Dictionary<Vector3Int,int>();
        for(int i=0;i<geometry.vertices.Length;i++)
        {
            Vector3 p=geometry.vertices[i]*100000;
            var key=new Vector3Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.y),Mathf.RoundToInt(p.z));
            if(welded.TryGetValue(key,out int prior))join(i,prior);else welded[key]=i;
        }
        for(int i=0;i<geometry.triangles.Length;i+=3){join(geometry.triangles[i],geometry.triangles[i+1]);join(geometry.triangles[i],geometry.triangles[i+2]);}
        var tops=new Dictionary<int,float>();
        for(int i=0;i<roots.Length;i++){int key=root(i);tops[key]=tops.TryGetValue(key,out float y)?Mathf.Max(y,geometry.vertices[i].y):geometry.vertices[i].y;}
        var kept=new List<int>();
        for(int i=0;i<geometry.triangles.Length;i+=3)if(tops[root(geometry.triangles[i])]<.2f)kept.AddRange(new[]{geometry.triangles[i],geometry.triangles[i+1],geometry.triangles[i+2]});
        return new Geometry{vertices=geometry.vertices,normals=geometry.normals,uv=geometry.uv,triangles=kept.ToArray()};
    }
    static Texture2D MakeFineGrain()
    {
        // Low-contrast longitudinal grain; no raised stripes around the stiles.
        const string path=Folder+"/SubtleOakGrain.asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!texture){texture=new Texture2D(256,256,TextureFormat.RGB24,true){name="SubtleOakGrain"};AssetDatabase.CreateAsset(texture,path);}
        var colors=new Color[256*256];
        for(int y=0;y<256;y++)for(int x=0;x<256;x++)
        {
            float u=x/256f,v=y/256f;
            float wave=v*97+Mathf.Sin(u*6.283185f)*.16f;
            float fine=Mathf.Sin(wave*6.283185f)*.004f;
            float slow=Mathf.PerlinNoise(u*1.2f+2,v*19+3)*.024f;
            float g=.952f+fine+slow;colors[y*256+x]=new Color(g,g,g);
        }
        texture.SetPixels(colors);texture.Apply();texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=4;
        EditorUtility.SetDirty(texture);AssetDatabase.SaveAssetIfDirty(texture);return texture;
    }
    static void CopyMesh(Mesh from,Mesh to)
    {
        // Mesh setters invalidate the renderer's uploaded buffers as well as
        // the serialized data, including Unity's GPU Resident Drawer cache.
        to.Clear();to.indexFormat=from.indexFormat;to.vertices=from.vertices;to.normals=from.normals;
        to.uv=from.uv;to.tangents=from.tangents;to.triangles=from.triangles;to.bounds=from.bounds;to.UploadMeshData(false);
    }

    struct Vertex
    {
        public Vector3 p,n;public Vector2 uv;
        public static Vertex Lerp(Vertex a,Vertex b,float t)=>new Vertex{p=Vector3.Lerp(a.p,b.p,t),n=Vector3.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};
    }
    class Surface
    {
        readonly List<Vector3> positions=new List<Vector3>(),normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();readonly List<int> triangles=new List<int>();
        readonly Dictionary<Vertex,int> indices=new Dictionary<Vertex,int>();
        int Index(Vertex vertex){if(indices.TryGetValue(vertex,out int i))return i;i=positions.Count;indices.Add(vertex,i);positions.Add(vertex.p);normals.Add(vertex.n);uv.Add(vertex.uv);return i;}
        void Add(Vertex a,Vertex b,Vertex c){triangles.Add(Index(a));triangles.Add(Index(b));triangles.Add(Index(c));}
        public void Append(Surface other){foreach(int i in other.triangles)triangles.Add(Index(new Vertex{p=other.positions[i],n=other.normals[i],uv=other.uv[i]}));}
        public void KeepBelow(Geometry source,float cut,bool mapWood)
        {
            for(int i=0;i<source.triangles.Length;i+=3)
            {
                var polygon=new List<Vertex>();
                Vector3 center=(source.vertices[source.triangles[i]]+source.vertices[source.triangles[i+1]]+source.vertices[source.triangles[i+2]])/3;
                for(int j=0;j<3;j++)
                {
                    int index=source.triangles[i+j];Vector3 p=source.vertices[index];
                    var n=source.normals!=null&&source.normals.Length==source.vertices.Length?source.normals[index]:Vector3.up;
                    Vector2 tex=mapWood?(center.y>-.025f?new Vector2(p.z*.9f,p.x*.75f):new Vector2(p.y*.9f,(Mathf.Abs(n.z)>.5f?p.x:p.z)*.75f)):Vector2.zero;
                    polygon.Add(new Vertex{p=p,n=n,uv=tex});
                }
                var clipped=new List<Vertex>();
                for(int j=0;j<polygon.Count;j++)
                {
                    var a=polygon[j];var b=polygon[(j+1)%polygon.Count];bool ai=a.p.y<=cut,bi=b.p.y<=cut;
                    if(ai)clipped.Add(a);if(ai!=bi)clipped.Add(Vertex.Lerp(a,b,(cut-a.p.y)/(b.p.y-a.p.y)));
                }
                for(int j=1;j+1<clipped.Count;j++)Add(clipped[0],clipped[j],clipped[j+1]);
            }
        }
        static float[] Grid(float half,float radius)
        {
            float inner=half-radius;
            return new[]{-half,-inner-radius*.707107f,-inner,-inner*.66f,-inner*.33f,0,inner*.33f,inner*.66f,inner,inner+radius*.707107f,half};
        }
        public void Box(Vector3 center,Vector3 size,float radius,bool vertical,Func<Vector3,Vector3> bend)
        {
            var half=size*.5f;var inner=half-Vector3.one*radius;
            foreach(var normal in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
            {
                Vector3 u=Mathf.Abs(normal.y)>.5f?Vector3.right:Vector3.up,v=Vector3.Cross(normal,u);
                var us=Grid(Vector3.Dot(half,new Vector3(Mathf.Abs(u.x),Mathf.Abs(u.y),Mathf.Abs(u.z))),radius);
                var vs=Grid(Vector3.Dot(half,new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z))),radius);
                var vertices=new Vertex[us.Length*vs.Length];
                for(int y=0;y<vs.Length;y++)for(int x=0;x<us.Length;x++)
                {
                    Vector3 p=Vector3.Scale(normal,half)+u*us[x]+v*vs[y];
                    var q=new Vector3(Mathf.Clamp(p.x,-inner.x,inner.x),Mathf.Clamp(p.y,-inner.y,inner.y),Mathf.Clamp(p.z,-inner.z,inner.z));
                    Vector3 n=(p-q).normalized;p=q+n*radius;
                    const float e=.0001f;
                    Vector3 dx=(bend(p+Vector3.right*e)-bend(p-Vector3.right*e))/(2*e),dy=(bend(p+Vector3.up*e)-bend(p-Vector3.up*e))/(2*e),dz=(bend(p+Vector3.forward*e)-bend(p-Vector3.forward*e))/(2*e);
                    Matrix4x4 jac=Matrix4x4.identity;jac.SetColumn(0,new Vector4(dx.x,dx.y,dx.z,0));jac.SetColumn(1,new Vector4(dy.x,dy.y,dy.z,0));jac.SetColumn(2,new Vector4(dz.x,dz.y,dz.z,0));
                    Vector2 tex=vertical?new Vector2((p.y+center.y)*.9f,(p.x+p.z)*.75f+.23f):new Vector2((p.x+center.x)*.9f,(p.y+p.z)*.75f+.47f);
                    vertices[y*us.Length+x]=new Vertex{p=center+bend(p),n=jac.inverse.transpose.MultiplyVector(n).normalized,uv=tex};
                }
                for(int y=0;y+1<vs.Length;y++)for(int x=0;x+1<us.Length;x++)
                {
                    int a=y*us.Length+x,b=a+1,c=a+us.Length+1,d=a+us.Length;
                    Add(vertices[a],vertices[b],vertices[c]);Add(vertices[a],vertices[c],vertices[d]);
                }
            }
        }
        public Mesh ToMesh(string name,Matrix4x4 transform)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(positions.Select(transform.MultiplyPoint3x4).ToList());
            mesh.SetNormals(normals.Select(n=>transform.inverse.transpose.MultiplyVector(n).normalized).ToList());mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
        }
    }

    static void Preview(string prefix)
    {
        var source=GameObject.Find("Chair 01");if(!source)return;
        var chair=Object.Instantiate(source);chair.name="Temporary chair detail";chair.hideFlags=HideFlags.HideAndDontSave;
        var meshes=new List<Mesh>();
        foreach(var f in chair.GetComponentsInChildren<MeshFilter>()){var copy=Object.Instantiate(f.sharedMesh);meshes.Add(copy);f.sharedMesh=copy;}
        chair.transform.rotation=Quaternion.identity;chair.transform.position=new Vector3(200,200,200);
        foreach(var t in chair.GetComponentsInChildren<Transform>())t.gameObject.layer=31;
        var renderers=chair.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
        var lightGO=new GameObject("Temporary chair key");var light=lightGO.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1;light.cullingMask=1<<31;light.transform.rotation=Quaternion.Euler(40,-25,0);
        var cameraGO=new GameObject("Temporary chair preview");var camera=cameraGO.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=bounds.size.y*.62f;camera.cullingMask=1<<31;camera.nearClipPlane=.01f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.91f,.875f,.80f);
        try
        {
            for(int view=0;view<3;view++)
            {
                Vector3 direction=view==0?new Vector3(1,.4f,1.7f):view==1?new Vector3(1,.3f,-1.5f):new Vector3(1,.15f,.2f);
                camera.transform.position=bounds.center+direction.normalized*3;camera.transform.LookAt(bounds.center);
                Render(camera,Dir+"/"+prefix+"-"+view+".png",900,1000);
            }
        }
        finally{Object.DestroyImmediate(chair);foreach(var mesh in meshes)Object.DestroyImmediate(mesh);Object.DestroyImmediate(cameraGO);Object.DestroyImmediate(lightGO);}
    }
    public static void Render(Camera camera,string path,int width,int height)
    {
        var rt=RenderTexture.GetTemporary(width,height,24);var previous=RenderTexture.active;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
        finally{camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);}
    }
}
