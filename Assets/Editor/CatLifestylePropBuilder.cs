using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CatLifestylePropBuilder
{
    const string Folder = "Assets/Art/Props/CatLifestyle";
    const string Request = "Temp/BuildCatLifestyleProps.request";
    const string Validation = "Validation/CatLifestyleProps";

    static CatLifestylePropBuilder()
    {
        if (File.Exists(Request)) EditorApplication.update += TryAutoBuild;
    }

    static void TryAutoBuild()
    {
        if (!File.Exists(Request))
        {
            EditorApplication.update -= TryAutoBuild;
            return;
        }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= TryAutoBuild;
        BuildAll();
    }

    [MenuItem("Catastrophe/Art/Build Cat Lifestyle Prop Pack")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.update -= TryAutoBuild;
            EditorApplication.update += TryAutoBuild;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            return;
        }
        Directory.CreateDirectory(Folder);
        Directory.CreateDirectory(Validation);

        // Refined authored meshes supersede the primitive prototype. Keep the
        // original menu working without accidentally restoring the old art.
        if (File.Exists(Folder + "/Refined/materials.json"))
        {
            RefinedLifestyleSetup.Build();
            if (File.Exists(Request)) File.Delete(Request);
            return;
        }

        Palette p = new Palette();
        Mesh sphere = SaveMesh(Sphere(14, 9), Folder + "/Shared_LowSphere.asset");
        Mesh bowl = SaveMesh(Lathe("Ceramic bowl", new[]
        {
            new Vector2(0,0), new(.52f,0), new(.70f,.035f), new(.88f,.16f),
            new(1f,.31f), new(1.02f,.39f), new(.90f,.45f), new(.76f,.41f),
            new(.67f,.25f), new(0,.25f)
        }, 28), Folder + "/Shared_Bowl.asset");
        Mesh cylinder = SaveMesh(Cylinder(20), Folder + "/Shared_Cylinder.asset");
        Mesh torus = SaveMesh(Torus(20, 6, .72f, .14f), Folder + "/Shared_Torus.asset");
        Mesh tissue = SaveMesh(Tissue(), Folder + "/Shared_Tissue.asset");

        List<GameObject> prefabs = new List<GameObject>
        {
            Save(BuildFoodBowl(p, bowl, sphere), "CatFoodBowl", 35, 15, 1.5f, true),
            Save(BuildWaterBowl(p, bowl, cylinder), "WaterBowl", 30, 14, 1.6f, true),
            Save(BuildFoodBag(p, sphere), "CatFoodBag", 45, 12, 1.2f, false),
            Save(BuildTreatJar(p, sphere, cylinder), "TreatJar", 55, 20, 1.8f, true),
            Save(BuildMouse(p, sphere, torus), "ToyMouse", 18, 8, 1f, false),
            Save(BuildYarn(p, sphere, torus), "YarnBall", 15, 7, 1f, false),
            Save(BuildFrame(p, sphere, cylinder), "CatPhotoFrame", 65, 18, 1.6f, true),
            Save(BuildTissueBox(p, tissue), "TissueBox", 28, 10, 1.1f, false)
        };

        CaptureCatalog(prefabs);
        Validate(prefabs);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        if (File.Exists(Request)) File.Delete(Request);
        Debug.Log("CAT_LIFESTYLE_PROP_PACK_BUILT: 8 mobile-ready prefabs and catalog preview created.");
    }

    sealed class Palette
    {
        public readonly Material Cream, Blue, Kraft, Terracotta, Glass, Wood, DarkWood,
            GrayFabric, Pink, Coral, Sage, Paper, Black, White, Kibble, Water;
        public Palette()
        {
            Cream = Mat("CreamCeramic", new Color(.91f,.84f,.70f), .68f);
            Blue = Mat("DustyBlueCeramic", new Color(.43f,.62f,.74f), .64f);
            Kraft = Mat("WarmKraftPaper", new Color(.66f,.42f,.22f), .17f);
            Terracotta = Mat("TerracottaAccent", new Color(.72f,.30f,.14f), .24f);
            Glass = Mat("SoftGlass", new Color(.72f,.88f,.91f,.28f), .82f, true);
            Wood = Mat("RoundedOak", new Color(.58f,.32f,.14f), .48f);
            DarkWood = Mat("DarkOak", new Color(.25f,.12f,.055f), .34f);
            GrayFabric = Mat("MouseGrayFabric", new Color(.39f,.39f,.37f), .10f);
            Pink = Mat("SoftPink", new Color(.91f,.43f,.46f), .22f);
            Coral = Mat("CoralYarn", new Color(.86f,.28f,.22f), .19f);
            Sage = Mat("SageGreen", new Color(.42f,.54f,.28f), .20f);
            Paper = Mat("WarmPaper", new Color(.96f,.91f,.80f), .12f);
            Black = Mat("SoftBlack", new Color(.035f,.028f,.025f), .22f);
            White = Mat("SoftWhite", new Color(.96f,.94f,.87f), .42f);
            Kibble = Mat("Kibble", new Color(.48f,.22f,.08f), .16f);
            Water = Mat("Water", new Color(.28f,.61f,.78f,.62f), .74f, true);
        }
    }

    static GameObject BuildFoodBowl(Palette p, Mesh bowl, Mesh sphere)
    {
        GameObject root = Root("Ceramic Cat Food Bowl");
        Part(root, "Cream bowl", bowl, p.Cream, new Vector3(0,.01f,0), Vector3.zero, new Vector3(.24f,.24f,.24f));
        System.Random r = new System.Random(31);
        for (int i=0;i<18;i++)
        {
            float a=(float)r.NextDouble()*Mathf.PI*2, radius=(float)r.NextDouble()*.13f;
            float y=.075f+(float)r.NextDouble()*.025f;
            Part(root,"Kibble "+i,sphere,p.Kibble,new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius),
                new Vector3((float)r.NextDouble()*45,0,(float)r.NextDouble()*45),new Vector3(.035f,.025f,.029f));
        }
        Paw(root,p.Terracotta,new Vector3(0,.085f,-.226f),Quaternion.Euler(90,0,0),.032f);
        return root;
    }

    static GameObject BuildWaterBowl(Palette p, Mesh bowl, Mesh cylinder)
    {
        GameObject root=Root("Blue Ceramic Water Bowl");
        Part(root,"Blue bowl",bowl,p.Blue,new Vector3(0,.01f,0),Vector3.zero,new Vector3(.24f,.24f,.24f));
        Part(root,"Water surface",cylinder,p.Water,new Vector3(0,.102f,0),Vector3.zero,new Vector3(.158f,.002f,.158f));
        Paw(root,p.White,new Vector3(0,.085f,-.226f),Quaternion.Euler(90,0,0),.030f);
        return root;
    }

    static GameObject BuildFoodBag(Palette p, Mesh sphere)
    {
        GameObject root=Root("Cat Food Bag");
        Part(root,"Bag body",PrimitiveType.Cube,p.Kraft,new Vector3(0,.26f,0),Vector3.zero,new Vector3(.34f,.50f,.18f));
        Part(root,"Folded top",PrimitiveType.Cube,p.Kraft,new Vector3(0,.535f,0),new Vector3(0,0,2),new Vector3(.37f,.075f,.20f));
        Part(root,"Terracotta band",PrimitiveType.Cube,p.Terracotta,new Vector3(0,.12f,-.096f),Vector3.zero,new Vector3(.335f,.16f,.012f));
        Paw(root,p.Terracotta,new Vector3(0,.36f,-.105f),Quaternion.Euler(90,0,0),.042f);
        return root;
    }

    static GameObject BuildTreatJar(Palette p, Mesh sphere, Mesh cylinder)
    {
        GameObject root=Root("Glass Cat Treat Jar");
        Part(root,"Glass jar",cylinder,p.Glass,new Vector3(0,.22f,0),Vector3.zero,new Vector3(.18f,.22f,.18f));
        Part(root,"Wood lid",cylinder,p.Wood,new Vector3(0,.46f,0),Vector3.zero,new Vector3(.20f,.035f,.20f));
        Part(root,"Lid knob",sphere,p.Wood,new Vector3(0,.515f,0),Vector3.zero,new Vector3(.05f,.045f,.05f));
        System.Random r=new System.Random(72);
        for(int i=0;i<11;i++)
        {
            float a=(float)r.NextDouble()*Mathf.PI*2, rad=(float)r.NextDouble()*.11f;
            Vector3 pos=new Vector3(Mathf.Cos(a)*rad,.075f+i*.026f,Mathf.Sin(a)*rad);
            Part(root,"Fish treat "+i,sphere,i%3==0?p.Terracotta:p.Kibble,pos,
                new Vector3(0,(float)r.NextDouble()*180,0),new Vector3(.047f,.024f,.022f));
            Part(root,"Fish tail "+i,PrimitiveType.Cube,i%3==0?p.Terracotta:p.Kibble,
                pos+new Vector3(.045f,0,0),new Vector3(0,45,0),new Vector3(.035f,.018f,.035f));
        }
        return root;
    }

    static GameObject BuildMouse(Palette p, Mesh sphere, Mesh torus)
    {
        GameObject root=Root("Soft Toy Mouse");
        Part(root,"Body",sphere,p.GrayFabric,new Vector3(0,.09f,0),new Vector3(0,0,-8),new Vector3(.19f,.10f,.12f));
        Part(root,"Head",sphere,p.GrayFabric,new Vector3(-.15f,.09f,0),new Vector3(0,0,-5),new Vector3(.105f,.085f,.09f));
        Part(root,"Ear L",sphere,p.Pink,new Vector3(-.16f,.17f,-.055f),new Vector3(20,0,0),new Vector3(.05f,.06f,.025f));
        Part(root,"Ear R",sphere,p.Pink,new Vector3(-.16f,.17f,.055f),new Vector3(-20,0,0),new Vector3(.05f,.06f,.025f));
        Part(root,"Nose",sphere,p.Pink,new Vector3(-.245f,.085f,0),Vector3.zero,new Vector3(.025f,.022f,.022f));
        Part(root,"Eye L",sphere,p.Black,new Vector3(-.202f,.125f,-.052f),Vector3.zero,new Vector3(.012f,.012f,.009f));
        Part(root,"Eye R",sphere,p.Black,new Vector3(-.202f,.125f,.052f),Vector3.zero,new Vector3(.012f,.012f,.009f));
        Part(root,"Tail",torus,p.Pink,new Vector3(.19f,.085f,0),new Vector3(90,0,90),new Vector3(.18f,.18f,.18f));
        return root;
    }

    static GameObject BuildYarn(Palette p, Mesh sphere, Mesh torus)
    {
        GameObject root=Root("Coral Yarn Ball");
        Part(root,"Yarn core",sphere,p.Coral,new Vector3(0,.15f,0),Vector3.zero,new Vector3(.15f,.15f,.15f));
        Vector3[] rotations={new(0,0,0),new(45,0,0),new(90,0,0),new(0,45,35),new(30,65,0),new(70,20,55)};
        for(int i=0;i<rotations.Length;i++)
            Part(root,"Yarn strand "+i,torus,p.Coral,new Vector3(0,.15f,0),rotations[i],new Vector3(.185f,.185f,.185f));
        Part(root,"Loose end",torus,p.Coral,new Vector3(.19f,.035f,0),new Vector3(90,0,35),new Vector3(.20f,.10f,.20f));
        return root;
    }

    static GameObject BuildFrame(Palette p, Mesh sphere, Mesh cylinder)
    {
        GameObject root=Root("Wood Cat Photo Frame");
        Part(root,"Back",PrimitiveType.Cube,p.Paper,new Vector3(0,.27f,.018f),Vector3.zero,new Vector3(.34f,.42f,.018f));
        Part(root,"Frame top",PrimitiveType.Cube,p.Wood,new Vector3(0,.48f,0),Vector3.zero,new Vector3(.44f,.06f,.06f));
        Part(root,"Frame bottom",PrimitiveType.Cube,p.Wood,new Vector3(0,.06f,0),Vector3.zero,new Vector3(.44f,.06f,.06f));
        Part(root,"Frame left",PrimitiveType.Cube,p.Wood,new Vector3(-.19f,.27f,0),Vector3.zero,new Vector3(.06f,.38f,.06f));
        Part(root,"Frame right",PrimitiveType.Cube,p.Wood,new Vector3(.19f,.27f,0),Vector3.zero,new Vector3(.06f,.38f,.06f));
        Part(root,"Cat head",sphere,p.DarkWood,new Vector3(0,.31f,-.025f),Vector3.zero,new Vector3(.095f,.105f,.018f));
        Part(root,"Cat body",sphere,p.DarkWood,new Vector3(0,.19f,-.025f),Vector3.zero,new Vector3(.12f,.13f,.018f));
        Part(root,"Ear 1",PrimitiveType.Cube,p.DarkWood,new Vector3(-.055f,.40f,-.025f),new Vector3(0,0,45),new Vector3(.07f,.07f,.018f));
        Part(root,"Ear 2",PrimitiveType.Cube,p.DarkWood,new Vector3(.055f,.40f,-.025f),new Vector3(0,0,45),new Vector3(.07f,.07f,.018f));
        Part(root,"Stand",PrimitiveType.Cube,p.DarkWood,new Vector3(0,.16f,.13f),new Vector3(20,0,0),new Vector3(.12f,.34f,.035f));
        return root;
    }

    static GameObject BuildTissueBox(Palette p, Mesh tissue)
    {
        GameObject root=Root("Sage Tissue Box");
        Part(root,"Box",PrimitiveType.Cube,p.Sage,new Vector3(0,.18f,0),Vector3.zero,new Vector3(.42f,.34f,.34f));
        Part(root,"Wood base",PrimitiveType.Cube,p.Wood,new Vector3(0,.025f,0),Vector3.zero,new Vector3(.45f,.05f,.37f));
        Part(root,"Top slot",PrimitiveType.Cube,p.DarkWood,new Vector3(0,.355f,0),Vector3.zero,new Vector3(.19f,.012f,.08f));
        Part(root,"Tissue left",tissue,p.White,new Vector3(-.035f,.35f,0),new Vector3(0,-8,-4),new Vector3(.22f,.22f,.22f));
        Part(root,"Tissue right",tissue,p.White,new Vector3(.035f,.35f,0),new Vector3(0,8,4),new Vector3(-.22f,.22f,.22f));
        return root;
    }

    static GameObject Save(GameObject root,string id,int value,float noise,float weight,bool fragile)
    {
        CombineVisuals(root,id);
        Bounds b=BoundsOf(root);
        BoxCollider c=root.AddComponent<BoxCollider>();
        c.center=root.transform.InverseTransformPoint(b.center);
        c.size=new Vector3(b.size.x*.96f,b.size.y,b.size.z*.96f);
        Rigidbody rb=root.AddComponent<Rigidbody>();
        rb.mass=weight;rb.interpolation=RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        Valuable valuable=root.AddComponent<Valuable>();
        valuable.itemName=root.name;valuable.chaosValue=value;valuable.noise=noise;valuable.weight=weight;valuable.fragile=fragile;
        ScoreItem score=root.AddComponent<ScoreItem>();
        score.DisplayName=root.name;score.Points=value;score.Noise=noise;score.Weight=weight;
        string path=$"{Folder}/{id}.prefab";
        GameObject prefab=PrefabUtility.SaveAsPrefabAsset(root,path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static GameObject Root(string name)=>new GameObject(name);

    static GameObject Part(GameObject root,string name,PrimitiveType type,Material material,Vector3 position,Vector3 rotation,Vector3 scale)
    {
        GameObject go=GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name=name;go.transform.SetParent(root.transform,false);go.transform.localPosition=position;
        go.transform.localEulerAngles=rotation;go.transform.localScale=scale;
        go.GetComponent<Renderer>().sharedMaterial=material;return go;
    }

    static GameObject Part(GameObject root,string name,Mesh mesh,Material material,Vector3 position,Vector3 rotation,Vector3 scale)
    {
        GameObject go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.localPosition=position;
        go.transform.localEulerAngles=rotation;go.transform.localScale=scale;
        go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go;
    }

    static void Paw(GameObject root,Material mat,Vector3 pos,Quaternion rot,float size)
    {
        GameObject pad=Part(root,"Paw pad",PrimitiveType.Sphere,mat,pos,rot.eulerAngles,new Vector3(size*1.15f,size*.85f,size*.25f));
        for(int i=0;i<4;i++)
        {
            float a=Mathf.Lerp(-55,55,i/3f)*Mathf.Deg2Rad;
            Vector3 local=new Vector3(Mathf.Sin(a)*size*1.1f,Mathf.Cos(a)*size*1.0f,0);
            Part(root,"Paw toe "+i,PrimitiveType.Sphere,mat,pos+rot*local,rot.eulerAngles,new Vector3(size*.46f,size*.58f,size*.22f));
        }
    }

    static void CombineVisuals(GameObject root,string id)
    {
        MeshRenderer[] renderers=root.GetComponentsInChildren<MeshRenderer>();
        int groupIndex=0;
        foreach(IGrouping<Material,MeshRenderer> group in renderers.GroupBy(r=>r.sharedMaterial))
        {
            CombineInstance[] combine=group.Select(r=>new CombineInstance
            {
                mesh=r.GetComponent<MeshFilter>().sharedMesh,
                transform=root.transform.worldToLocalMatrix*r.transform.localToWorldMatrix
            }).ToArray();
            Mesh mesh=new Mesh{name=id+" "+group.Key.name,indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(combine,true,true);mesh.RecalculateBounds();
            mesh=SaveMesh(mesh,$"{Folder}/{id}_Mesh_{groupIndex:00}.asset");
            GameObject part=new GameObject(group.Key.name);part.transform.SetParent(root.transform,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            MeshRenderer mr=part.AddComponent<MeshRenderer>();mr.sharedMaterial=group.Key;mr.shadowCastingMode=ShadowCastingMode.On;mr.receiveShadows=true;
            groupIndex++;
        }
        foreach(Transform child in root.transform.Cast<Transform>().Where(t=>t.GetComponent<MeshRenderer>()&&renderers.Contains(t.GetComponent<MeshRenderer>())).ToArray())
            Object.DestroyImmediate(child.gameObject);
    }

    static Bounds BoundsOf(GameObject root)
    {
        Renderer[] rr=root.GetComponentsInChildren<Renderer>();Bounds b=rr[0].bounds;
        foreach(Renderer r in rr.Skip(1))b.Encapsulate(r.bounds);return b;
    }

    static Material Mat(string name,Color color,float smooth,bool transparent=false)
    {
        string path=$"{Folder}/{name}.mat";Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
        if(transparent)
        {
            m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);return m;
    }

    static Mesh SaveMesh(Mesh mesh,string path)
    {
        Mesh old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!old){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;
    }

    static Mesh Lathe(string name,Vector2[] profile,int sides)
    {
        List<Vector3> v=new();List<Vector2> uv=new();List<int> t=new();
        for(int y=0;y<profile.Length;y++)for(int i=0;i<sides;i++)
        {float a=i*Mathf.PI*2/sides;v.Add(new Vector3(Mathf.Cos(a)*profile[y].x,profile[y].y,Mathf.Sin(a)*profile[y].x));uv.Add(new Vector2(i/(float)sides,y/(float)(profile.Length-1)));}
        for(int y=0;y<profile.Length-1;y++)for(int i=0;i<sides;i++){int n=(i+1)%sides,a=y*sides+i,b=(y+1)*sides+i,c=(y+1)*sides+n,d=y*sides+n;t.AddRange(new[]{a,b,c,a,c,d});}
        Mesh m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static Mesh Sphere(int longitude,int latitude)
    {
        List<Vector3> v=new();List<Vector2> uv=new();List<int> t=new();
        for(int y=0;y<=latitude;y++){float fy=y/(float)latitude,phi=fy*Mathf.PI;for(int x=0;x<=longitude;x++){float fx=x/(float)longitude,a=fx*Mathf.PI*2;v.Add(new Vector3(Mathf.Sin(phi)*Mathf.Cos(a),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(a)));uv.Add(new Vector2(fx,fy));}}
        for(int y=0;y<latitude;y++)for(int x=0;x<longitude;x++){int a=y*(longitude+1)+x,b=a+longitude+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
        Mesh m=new Mesh{name="Low mobile sphere"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static Mesh Cylinder(int sides)=>Lathe("Low mobile cylinder",new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1)},sides);

    static Mesh Torus(int major,int minor,float radius,float tube)
    {
        List<Vector3> v=new();List<Vector2> uv=new();List<int> t=new();
        for(int i=0;i<=major;i++){float a=i*Mathf.PI*2/major;for(int j=0;j<=minor;j++){float b=j*Mathf.PI*2/minor;float r=radius+tube*Mathf.Cos(b);v.Add(new Vector3(r*Mathf.Cos(a),tube*Mathf.Sin(b),r*Mathf.Sin(a)));uv.Add(new Vector2(i/(float)major,j/(float)minor));}}
        for(int i=0;i<major;i++)for(int j=0;j<minor;j++){int a=i*(minor+1)+j,b=a+minor+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1});}
        Mesh m=new Mesh{name="Soft cord loop"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static Mesh Tissue()
    {
        const int rows=6,cols=5;List<Vector3> v=new();List<Vector2> uv=new();List<int> t=new();
        for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){float u=x/(float)cols-.5f,w=y/(float)rows;v.Add(new Vector3(u,Mathf.Sin(w*Mathf.PI)*.45f,w-.15f+Mathf.Sin(u*Mathf.PI)*.05f));uv.Add(new Vector2(u+.5f,w));}
        for(int y=0;y<rows;y++)for(int x=0;x<cols;x++){int a=y*(cols+1)+x,b=a+cols+1;t.AddRange(new[]{a,b,a+1,a+1,b,b+1,b,a,a+1,b,b+1,a+1});}
        Mesh m=new Mesh{name="Folded tissue"};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
    }

    static void CaptureCatalog(List<GameObject> prefabs)
    {
        GameObject stage=new GameObject("Temporary prop catalog");
        List<GameObject> instances=new();
        for(int i=0;i<prefabs.Count;i++)
        {
            GameObject go=(GameObject)PrefabUtility.InstantiatePrefab(prefabs[i]);instances.Add(go);go.transform.SetParent(stage.transform);
            int row=i/4,col=i%4;go.transform.position=new Vector3((col-1.5f)*1.15f,0,(row-.5f)*1.15f);
            go.transform.rotation=Quaternion.Euler(0,-18,0);
        }
        GameObject floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(stage.transform);floor.transform.position=new Vector3(0,-.055f,0);floor.transform.localScale=new Vector3(5.4f,.1f,2.8f);
        floor.GetComponent<Renderer>().sharedMaterial=Mat("CatalogCream",new Color(.88f,.81f,.68f),.12f);
        GameObject lightObj=new GameObject("Catalog key light");lightObj.transform.SetParent(stage.transform);Light light=lightObj.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.25f;light.color=new Color(1,.83f,.66f);lightObj.transform.rotation=Quaternion.Euler(48,-32,0);
        GameObject camObj=new GameObject("Catalog camera");camObj.transform.SetParent(stage.transform);Camera cam=camObj.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.95f,.91f,.83f);cam.fieldOfView=34;cam.transform.position=new Vector3(0,4.0f,-6.9f);cam.transform.LookAt(new Vector3(0,.22f,0));
        RenderTexture rt=new RenderTexture(1800,1000,24){antiAliasing=4};cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;Texture2D shot=new Texture2D(1800,1000,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,1800,1000),0,0);shot.Apply();File.WriteAllBytes(Validation+"/Catalog.png",shot.EncodeToPNG());RenderTexture.active=null;
        Object.DestroyImmediate(shot);Object.DestroyImmediate(rt);Object.DestroyImmediate(stage);
    }

    static void Validate(List<GameObject> prefabs)
    {
        List<string> lines=new();
        foreach(GameObject prefab in prefabs)
        {
            int vertices=prefab.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount);
            int draws=prefab.GetComponentsInChildren<MeshRenderer>().Length;
            bool gameplay=prefab.GetComponent<Rigidbody>()&&prefab.GetComponent<BoxCollider>()&&prefab.GetComponent<Valuable>()&&prefab.GetComponent<ScoreItem>();
            if(!gameplay||vertices>16000||draws>6)throw new Exception("Prop validation failed: "+prefab.name);
            lines.Add($"PASS {prefab.name}: {vertices} vertices, {draws} material batches, collider/rigidbody/value/score present.");
        }
        lines.Add("PASS 8 distinct prefabs; mobile geometry and draw-call budgets satisfied; scene not modified.");
        File.WriteAllLines(Validation+"/validation.txt",lines);
    }
}
