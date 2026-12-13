using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class DiamondRingSetup
{
    const string Folder="Assets/Art/HiddenTreasures";
    const string PrefabPath=Folder+"/Prefabs/Diamond.prefab";
    [MenuItem("Catastrophe/Hidden Treasures/Make Diamond A Gold Ring")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play first");
        var root=PrefabUtility.LoadPrefabContents(PrefabPath);
        try{Configure(root);PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);}
        finally{PrefabUtility.UnloadPrefabContents(root);}
        AssetDatabase.SaveAssets();
        Debug.Log("DIAMOND_RING_READY: original prefab identity, placement and value retained; gold band and four-claw setting added.");
    }
    public static void Configure(GameObject root)
    {
        var gem=root.transform.Find("Detailed Diamond Model");
        if(!gem)throw new InvalidOperationException("Existing diamond model missing");
        // FBX root carries its unit-conversion scale; preserve that scale when
        // resizing the existing gemstone instead of shrinking it to raw units.
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Models/Diamond.fbx");
        gem.localScale=source.transform.localScale*.85f;
        gem.localPosition=new Vector3(0,.022f,-.015f);
        var band=root.transform.Find("Rounded gold ring and setting");
        if(!band){band=new GameObject("Rounded gold ring and setting").transform;band.SetParent(root.transform,false);}
        var f=band.GetComponent<MeshFilter>();if(!f)f=band.gameObject.AddComponent<MeshFilter>();f.sharedMesh=GoldMesh();
        var r=band.GetComponent<MeshRenderer>();if(!r)r=band.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Materials/TreasureGold.mat");
        // One body and one collider: the ring cannot detach, score twice, or
        // obstruct its own push query. The original root/save key is unchanged.
        bool first=true;Bounds b=default;
        foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
        {
            var mb=filter.sharedMesh.bounds;
            for(int i=0;i<8;i++){
                var v=mb.center+Vector3.Scale(mb.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                v=root.transform.InverseTransformPoint(filter.transform.TransformPoint(v));
                if(first){b=new Bounds(v,Vector3.zero);first=false;}else b.Encapsulate(v);
            }
        }
        var box=root.GetComponent<BoxCollider>();box.center=b.center;box.size=b.size;
        root.GetComponent<ScoreItem>().DisplayName="Diamond Ring";
    }
    static Mesh GoldMesh()
    {
        string path=Folder+"/Models/DiamondGoldBand.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh)return mesh;
        var v=new List<Vector3>();var n=new List<Vector3>();var t=new List<int>();
        // Laid-flat band: an obvious open gold silhouette in the gameplay
        // camera, extending behind the gem without making it a floating jewel.
        Torus(v,n,t,new Vector3(0,.014f,.085f),.088f,.094f,.014f,64,12);
        Torus(v,n,t,new Vector3(0,.071f,-.015f),.048f,.048f,.005f,40,8);
        for(int i=0;i<4;i++)
        {
            float angle=(45+i*90)*Mathf.Deg2Rad;var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            var points=new Vector3[7];
            for(int j=0;j<points.Length;j++){
                float u=j/(float)(points.Length-1);float radius=Mathf.Lerp(.018f,.058f,Mathf.Sin(u*Mathf.PI*.5f));
                points[j]=new Vector3(0,Mathf.Lerp(.025f,.097f,u),-.015f)+radial*radius;
            }
            Tube(v,n,t,points,.006f,8);
        }
        mesh=new Mesh{name="Rounded gold band with four-claw diamond setting"};mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetTriangles(t,0);mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static void Torus(List<Vector3> v,List<Vector3> n,List<int> t,Vector3 center,float rx,float rz,float tube,int segments,int sides)
    {
        int start=v.Count;
        for(int i=0;i<segments;i++)for(int j=0;j<sides;j++){
            float a=i*2*Mathf.PI/segments,b=j*2*Mathf.PI/sides;
            var normal=new Vector3(Mathf.Cos(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Sin(a)*Mathf.Cos(b));
            v.Add(center+new Vector3(rx*Mathf.Cos(a),0,rz*Mathf.Sin(a))+normal*tube);n.Add(normal);
        }
        for(int i=0;i<segments;i++)for(int j=0;j<sides;j++){
            int a=start+i*sides+j,b=start+(i+1)%segments*sides+j,c=start+(i+1)%segments*sides+(j+1)%sides,d=start+i*sides+(j+1)%sides;
            t.AddRange(new[]{a,c,b,a,d,c});
        }
    }
    static void Tube(List<Vector3> v,List<Vector3> n,List<int> t,Vector3[] p,float radius,int sides)
    {
        int start=v.Count;
        for(int i=0;i<p.Length;i++){
            var forward=(p[Mathf.Min(i+1,p.Length-1)]-p[Mathf.Max(0,i-1)]).normalized;
            var right=Vector3.Cross(forward,Vector3.forward).normalized;var up=Vector3.Cross(forward,right);
            for(int j=0;j<sides;j++){float a=j*2*Mathf.PI/sides;var normal=right*Mathf.Cos(a)+up*Mathf.Sin(a);v.Add(p[i]+normal*radius);n.Add(normal);}
        }
        for(int i=0;i<p.Length-1;i++)for(int j=0;j<sides;j++){
            int a=start+i*sides+j,b=start+i*sides+(j+1)%sides,c=a+sides,d=b+sides;t.AddRange(new[]{a,b,c,b,d,c});
        }
        for(int end=0;end<2;end++){
            int offset=start+(end==0?0:p.Length-1)*sides;
            for(int j=1;j<sides-1;j++)if(end==0)t.AddRange(new[]{offset,offset+j+1,offset+j});else t.AddRange(new[]{offset,offset+j,offset+j+1});
        }
    }
}
