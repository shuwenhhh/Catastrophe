#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

// Opt-in real gameplay verification; nothing is saved to the authored scene.
public sealed class GentleAudioPlayValidation:MonoBehaviour
{
    const string Dir="Validation/CozyFeedback",Flag="GentleAudioQA";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static readonly string[] Keys={GameSaveStore.SaveKey,GameSaveStore.HistoryKey,"Catastrophe.HighScore"};
    Keyboard keyboard,previousKeyboard;Key[] held=Array.Empty<Key>();
    InputSettings.EditorInputBehaviorInPlayMode previousInput;
    GameObject floor;bool cleaned;

    [InitializeOnLoadMethod]static void Hook()
    {
        EditorApplication.update+=()=>{
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Dir+"/play.request"))return;
            File.Delete(Dir+"/play.request");
            foreach(var key in Keys){SessionState.SetBool(Flag+key+"exists",PlayerPrefs.HasKey(key));SessionState.SetString(Flag+key,key==Keys[2]?PlayerPrefs.GetInt(key).ToString():PlayerPrefs.GetString(key));}
            SessionState.SetBool(Flag+"background",Application.runInBackground);
            SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;
        };
        EditorApplication.playModeStateChanged+=state=>{
            if(!SessionState.GetBool(Flag,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=()=>new GameObject("Disposable audio verification").AddComponent<GentleAudioPlayValidation>();
            if(state==PlayModeStateChange.EnteredEditMode){
                foreach(var key in Keys)
                    if(!SessionState.GetBool(Flag+key+"exists",false))PlayerPrefs.DeleteKey(key);
                    else if(key==Keys[2])PlayerPrefs.SetInt(key,int.Parse(SessionState.GetString(Flag+key,"0")));
                    else PlayerPrefs.SetString(key,SessionState.GetString(Flag+key,""));
                PlayerPrefs.Save();Application.runInBackground=SessionState.GetBool(Flag+"background",false);SessionState.SetBool(Flag,false);
            }
        };
    }
    void Check(bool ok,string message){File.AppendAllText(Dir+"/play.txt",(ok?"PASS ":"FAIL ")+message+"\n");if(!ok)throw new Exception(message);}
    IEnumerator Start()
    {
        Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"/play.txt",DateTime.Now+"\n");Application.runInBackground=true;
        var routines=new Stack<IEnumerator>();routines.Push(Run());
        while(routines.Count>0){var current=routines.Peek();bool more=false;
            try{more=current.MoveNext();}catch(Exception e){File.AppendAllText(Dir+"/play.txt","FAIL "+e+"\n");Finish();yield break;}
            if(!more){routines.Pop();continue;}if(current.Current is IEnumerator child){routines.Push(child);continue;}yield return current.Current;
        }
        Check(true,"Complete; original save/history restored on exit, no scene saved");Finish();
    }
    IEnumerator Run()
    {
        yield return null;yield return null;
        var cat=Object.FindAnyObjectByType<CatController>();var flow=Object.FindAnyObjectByType<GameFlowUI>();var manager=AudioManager.I;
        Check(cat&&flow&&manager,"Live player and audio manager exist");flow.BeginGame();
        Check(typeof(AudioManager).GetMethod("PlayLanding")==null&&typeof(AudioManager).GetField("landing",Private)==null,"Cat landing sound and generator removed");
        Check(typeof(AudioManager).GetMethod("PlayFragileBreak")==null&&Resources.Load<AudioClip>("Audio/Cozy/PorcelainDrop")==null,"No second item-drop clip or playback route remains");
        yield return CozyFeedbackPlayChecks.Verify(cat,Check);
        var clip=(AudioClip)typeof(AudioManager).GetField("itemThud",Private).GetValue(manager);
        Check(clip.length>.3f&&clip.length<.36f,"Unified drop is 0.34 seconds instead of two seconds");

        floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Disposable quiet landing floor";
        floor.transform.position=new Vector3(40,-.1f,40);floor.transform.localScale=new Vector3(8,.2f,8);
        var body=cat.GetComponent<Rigidbody>();body.position=new Vector3(40,.225f,40);body.linearVelocity=Vector3.zero;
        cat.transform.SetPositionAndRotation(body.position,Quaternion.identity);Physics.SyncTransforms();
        previousKeyboard=Keyboard.current;previousInput=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        keyboard=InputSystem.AddDevice<Keyboard>();InputSystem.onBeforeUpdate+=Feed;
        yield return new WaitForSeconds(.4f);
        var world=(AudioSource)typeof(AudioManager).GetField("worldSource",Private).GetValue(manager);
        manager.GetComponent<AudioSource>().Stop();world.Stop();
        held=new[]{Key.Space};yield return new WaitForSeconds(.38f);held=Array.Empty<Key>();
        Check((bool)typeof(CatController).GetField("isJumping",Private).GetValue(cat)&&manager.LastJumpClipName.Length>0,"Real jump input still launches the cat and keeps its takeoff sound");
        float deadline=Time.time+2.5f;
        while((bool)typeof(CatController).GetField("isJumping",Private).GetValue(cat)&&Time.time<deadline)yield return null;
        Check(Time.time<deadline&&Mathf.Abs(body.position.y-.225f)<.04f,"Cat actually lands on the floor");
        Check(!world.isPlaying&&!manager.GetComponent<AudioSource>().isPlaying,"Landing produces no cat thud or item-drop sound");
        yield return new WaitForSeconds(.25f);
        Check(!world.isPlaying,"Landing recovery stays silent");
    }
    void Feed(){if(keyboard!=null&&InputState.currentUpdateType!=InputUpdateType.Editor){keyboard.MakeCurrent();InputState.Change(keyboard,new KeyboardState(held));}}
    void Cleanup(){if(cleaned)return;cleaned=true;InputSystem.onBeforeUpdate-=Feed;if(keyboard!=null){InputSystem.RemoveDevice(keyboard);previousKeyboard?.MakeCurrent();InputSystem.settings.editorInputBehaviorInPlayMode=previousInput;}if(floor)Object.Destroy(floor);}
    void OnDestroy()=>Cleanup();
    void Finish(){Cleanup();EditorApplication.isPlaying=false;}
}
#endif
