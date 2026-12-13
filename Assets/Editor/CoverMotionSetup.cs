using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class CoverMotionSetup
{
    const string Dir="Validation/CoverMotion";
    public const string MaterialPath="Assets/Resources/Menu/CatCoverMotion.mat";
    static CoverMotionSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Dir+"/setup.request"))return;
        File.Delete(Dir+"/setup.request");Directory.CreateDirectory(Dir);
        try{Install();RenderPoses();File.WriteAllText(Dir+"/setup.txt","PASS material installed; shader compiled; neutral colors match standard UI; open/half/closed previews rendered\n");}
        catch(Exception e){File.WriteAllText(Dir+"/setup.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("Catastrophe/Menu/Install Gentle Cat Motion")]
    public static void Install()
    {
        const string shaderPath="Assets/Shaders/CatCoverMotion.shader";
        AssetDatabase.ImportAsset(shaderPath,ImportAssetOptions.ForceSynchronousImport);
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
        if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Cover motion shader failed to compile.");
        var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if(!material){material=new Material(shader){name="CatCoverMotion"};AssetDatabase.CreateAsset(material,MaterialPath);}
        material.shader=shader;material.SetColor("_Color",Color.white);
        material.SetColor("_BlinkInk",new Color(.13f,.105f,.08f).linear);
        material.SetFloat("_Blink",0);material.SetFloat("_Breath",0);material.SetFloat("_Ear",0);
        EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
    }
    public static void RenderPoses()
    {
        var rig=new GameObject("Disposable menu artwork render"){hideFlags=HideFlags.HideAndDontSave};
        var camera=rig.AddComponent<Camera>();camera.cullingMask=1<<31;
        camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        camera.transform.position=Vector3.one*200;camera.orthographic=true;camera.orthographicSize=1;
        var go=new GameObject("Preview canvas",typeof(RectTransform),typeof(Canvas));go.transform.SetParent(rig.transform,false);go.layer=31;
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        var imgGO=new GameObject("Artwork",typeof(RectTransform),typeof(CanvasRenderer),typeof(RawImage));imgGO.transform.SetParent(go.transform,false);imgGO.layer=31;
        var image=imgGO.GetComponent<RawImage>();image.raycastTarget=false;image.texture=Resources.Load<Texture2D>("Menu/CatastropheMainMenuClean");
        image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;
        var material=Object.Instantiate(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath));
        var target=RenderTexture.GetTemporary(1672,941,24);var prior=RenderTexture.active;camera.targetTexture=target;
        var capture=new Texture2D(1672,941,TextureFormat.RGB24,false);
        try
        {
            Color32[] baseline=null;
            for(int step=0;step<4;step++)
            {
                image.material=step==0?null:material;
                material.SetFloat("_Blink",step<2?0:step==2?.55f:1);
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;capture.ReadPixels(new Rect(0,0,1672,941),0,0);capture.Apply();
                File.WriteAllBytes(Dir+"/"+new[]{"standard","open","half","closed"}[step]+".png",capture.EncodeToPNG());
                if(step==0)baseline=capture.GetPixels32();
                if(step==1)
                {
                    var next=capture.GetPixels32();int max=0;
                    for(int i=0;i<next.Length;i++){max=Mathf.Max(max,Mathf.Abs(next[i].r-baseline[i].r),Mathf.Abs(next[i].g-baseline[i].g),Mathf.Abs(next[i].b-baseline[i].b));}
                    File.WriteAllText(Dir+"/color-check.txt","Neutral maximum RGB difference versus standard UI = "+max+" / 255\n");
                    if(max>2)throw new Exception("Neutral shader changed artwork colors: "+max);
                }
            }
        }
        finally{camera.targetTexture=null;RenderTexture.active=prior;RenderTexture.ReleaseTemporary(target);Object.DestroyImmediate(capture);Object.DestroyImmediate(material);Object.DestroyImmediate(rig);}
    }
}
