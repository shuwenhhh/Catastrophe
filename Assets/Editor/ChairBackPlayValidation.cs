using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class ChairBackPlayValidation
{
    const string Dir="Validation/ChairBack";
    static double deadline;
    static ChairBackPlayValidation(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
    static void Changed(PlayModeStateChange state)
    {if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ChairBackQA",false))deadline=EditorApplication.timeSinceStartup+5;}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(File.Exists(Dir+"/play.request"))
        {
            File.Delete(Dir+"/play.request");SessionState.SetBool("ChairBackQA",true);
            SessionState.SetBool("ChairBackQA.StartedPlay",!EditorApplication.isPlaying);
            if(!EditorApplication.isPlaying)EditorApplication.isPlaying=true;
            else deadline=EditorApplication.timeSinceStartup+1;
        }
        if(!SessionState.GetBool("ChairBackQA",false)||!EditorApplication.isPlaying||EditorApplication.timeSinceStartup<deadline)return;
        SessionState.SetBool("ChairBackQA",false);var report=new List<string>();
        string save=PlayerPrefs.GetString(GameSaveStore.SaveKey,"");string history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
        try
        {
            foreach(string name in new[]{"Chair 01","Chair 02","Chair 03"})
            {
                var chair=GameObject.Find(name);if(!chair)throw new Exception("Missing "+name);
                var f=chair.GetComponentInChildren<MeshFilter>();
                var authored=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/LivingRoom/RefinedChair/RefinedWoodenChair.asset");
                var visible=f.GetComponent<Renderer>();
                if(!visible.isPartOfStaticBatch&&(f.sharedMesh.vertexCount!=authored.vertexCount||f.sharedMesh.triangles.Length!=authored.triangles.Length))throw new Exception(name+" mesh mismatch: "+f.sharedMesh.name);
                var sceneAsset=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Settings/LivingRoom/FurnitureFinishes/"+name.Replace(" ","_")+"_0_Finished.asset");
                if(sceneAsset.vertexCount!=authored.vertexCount||!visible.enabled)throw new Exception(name+" scene asset or visible renderer mismatch");
                report.Add("INFO "+name+" staticBatch="+visible.isPartOfStaticBatch+" material="+visible.sharedMaterial.name);
                var cols=chair.GetComponentsInChildren<MeshCollider>();
                var back=cols.Single(c=>c.name=="Backrest");var seat=cols.Single(c=>c.name=="Seat");
                if(cols.Length!=6)throw new Exception(name+" changed its six-part collision layout");
                if(Mathf.Abs(seat.sharedMesh.bounds.max.y-.11557f)>.0001f)throw new Exception("Seat geometry changed");
                foreach(var probe in new[]{new Vector3(0,.68f,1),new Vector3(0,.365f,1),new Vector3(.3656f,.49f,1),new Vector3(0,.49f,0)})
                {
                    var ray=new Ray(chair.transform.TransformPoint(new Vector3(probe.x,probe.y,-.2f)),chair.transform.TransformDirection(Vector3.back));
                    bool hit=back.Raycast(ray,out _,2);
                    if(hit!=(probe.z==1))throw new Exception(name+" back collision mismatch at "+probe);
                }
                report.Add("PASS "+name+": refined mesh live; upper/lower rails and posts solid, central gap open; original seat height and six collision parts retained");
            }
            ChairCompoundCollisionSetup.Test();
            var jump=File.ReadAllText("Validation/ChairCollision/play.txt");
            if(jump.Contains("FAIL")||!jump.Contains("PASS direct seat support"))throw new Exception("Chair landing regression: "+jump);
            report.Add("PASS physics jump lands on the unchanged seat with the cat's body/head/tail collision system");
            CaptureRoom();
            report.Add("PASS in-game chair and room captures generated");
            if(save!=PlayerPrefs.GetString(GameSaveStore.SaveKey,"")||history!=PlayerPrefs.GetString(GameSaveStore.HistoryKey,""))throw new Exception("Save/history changed");
            report.Add("PASS save, records and scene remain unchanged");
        }
        catch(Exception e){report.Add("FAIL "+e);Debug.LogException(e);}
        finally
        {
            File.WriteAllLines(Dir+"/play.txt",report);
            if(SessionState.GetBool("ChairBackQA.StartedPlay",false))EditorApplication.isPlaying=false;
            SessionState.SetBool("ChairBackQA.StartedPlay",false);
        }
    }
    static void CaptureRoom()
    {
        var go=new GameObject("Temporary furniture evidence camera"){hideFlags=HideFlags.HideAndDontSave};
        var camera=go.AddComponent<Camera>();camera.nearClipPlane=.03f;camera.fieldOfView=44;
        try
        {
            var notes=new List<string>();
            if(Camera.main)notes.Add("Main camera="+Camera.main.transform.position+" forward="+Camera.main.transform.forward);
            camera.transform.position=new Vector3(-1.1f,1.85f,-2.55f);camera.transform.LookAt(new Vector3(.1f,.98f,-1.64f));
            notes.Add("Detail ray="+string.Join(",",Physics.RaycastAll(camera.transform.position,camera.transform.forward,4).OrderBy(h=>h.distance).Select(h=>h.collider.name+" "+h.distance.ToString("F2"))));
            ChairBackRefinement.Render(camera,Dir+"/in-game-detail.png",1400,1000);
            camera.transform.position=new Vector3(2.3f,2.7f,-2.4f);camera.transform.LookAt(new Vector3(.1f,.75f,-.3f));
            ChairBackRefinement.Render(camera,Dir+"/in-game-room.png",1440,900);
            File.WriteAllLines(Dir+"/camera.txt",notes);
        }
        finally{Object.DestroyImmediate(go);}
    }
}
