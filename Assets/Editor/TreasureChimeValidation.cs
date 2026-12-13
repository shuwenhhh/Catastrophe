using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class TreasureChimeValidation
{
    const string Folder="Validation/TreasureChime";
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static TreasureChimeValidation(){EditorApplication.update+=Tick;}
    static void Check(bool ok,string text)=>File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+text+"\n");
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        bool started=SessionState.GetBool("TreasureChimeQA.Started",false);
        if(!started&&!File.Exists(Folder+"/run.request"))return;
        if(!Application.isPlaying) {
            if(started)return;
            File.Delete(Folder+"/run.request");SessionState.SetBool("TreasureChimeQA.Started",true);EditorApplication.isPlaying=true;return;
        }
        var flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();if(!flow||Time.unscaledTime<2)return;
        if(File.Exists(Folder+"/run.request"))File.Delete(Folder+"/run.request");
        File.WriteAllText(Folder+"/report.txt","");
        var original=flow.State;var objects=new List<GameObject>();
        bool hasSave=PlayerPrefs.HasKey(GameSaveStore.SaveKey);string save=PlayerPrefs.GetString(GameSaveStore.SaveKey,"");
        void State(GameFlowUI.ScreenState s)=>typeof(GameFlowUI).GetMethod("SetState",Flags).Invoke(flow,new object[]{s});
        try {
            State(GameFlowUI.ScreenState.Playing);
            var root=new GameObject("Disposable treasure chime QA");objects.Add(root);
            var hunt=root.AddComponent<TreasureHuntUI>();hunt.enabled=false;
            Valuable Item(string name){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);objects.Add(go);go.name=name;go.transform.position=new Vector3(0,-500,0);go.AddComponent<Rigidbody>().isKinematic=true;return go.AddComponent<Valuable>();}
            var item=Item("QA selected treasure");var other=Item("QA ordinary item");
            var remaining=Item("QA remaining treasure");
            var props=new Dictionary<string,Valuable>{{"selected",item},{"remaining",remaining}};
            hunt.RestoreTargets(new List<string>{"selected","remaining"},props);
            void Scan()=>typeof(TreasureHuntUI).GetMethod("PlayNewTreasureChimes",Flags).Invoke(hunt,null);
            void Complete(Valuable v)=>typeof(Valuable).GetField("destroyed",Flags).SetValue(v,true);
            Scan();Check(!root.GetComponent<TreasureCompletionSound>(),"Incomplete objective is silent");
            Complete(other);Scan();Check(!root.GetComponent<TreasureCompletionSound>(),"Non-target destruction is silent");
            Complete(item);Scan();var sound=root.GetComponent<TreasureCompletionSound>();
            Check(sound&&sound.PlayCount==1,"Newly completed selected target chimes");
            Scan();Scan();Check(sound.PlayCount==1,"Repeated HUD updates do not repeat the chime");
            hunt.RestoreTargets(new List<string>{"selected","remaining"},props);Scan();
            Check(sound.PlayCount==1,"Restoring completed targets does not replay sound");
            Complete(remaining);Scan();Check(sound.PlayCount==1,"Final target leaves room for victory melody instead of stacking chimes");
            hunt.StartNewHunt();
            Check(((HashSet<Valuable>)typeof(TreasureHuntUI).GetField("chimedTreasures",Flags).GetValue(hunt)).Count==0,"New hunt resets one-shot tracking");
            var clip=sound.Clip;var data=new float[clip.samples];clip.GetData(data,0);float peak=0;
            foreach(float s in data)peak=Mathf.Max(peak,Mathf.Abs(s));
            Check(Mathf.Abs(clip.length-.5f)<.001f&&peak>.05f&&peak<.4f,"Half-second bell with safe peak level");
            using(var w=new BinaryWriter(File.Create(Folder+"/TreasureComplete.wav"))) {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+data.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(clip.frequency);w.Write(clip.frequency*2);w.Write((short)2);w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(data.Length*2);foreach(float s in data)w.Write((short)Mathf.RoundToInt(s*32767));
            }
            var victory=root.AddComponent<TreasureVictorySound>();
            Time.timeScale=0;victory.Play();
            bool playing=false;foreach(var source in root.GetComponents<AudioSource>())if(source.clip==victory.Clip&&source.isPlaying)playing=true;
            Check(playing,"Victory melody plays while gameplay is frozen");
            var tune=victory.Clip;var notes=new float[tune.samples*tune.channels];tune.GetData(notes,0);
            float tunePeak=0;foreach(float s in notes)tunePeak=Mathf.Max(tunePeak,Mathf.Abs(s));
            Check(tune==Resources.Load<AudioClip>("Audio/Results/AllTreasuresSmugVictory"),"Victory screen uses the selected smug-kitten WAV");
            Check(Mathf.Abs(tune.length-4f)<.02f&&tunePeak>.05f,"Smug kitten victory melody is four seconds and not silent");
            Check(Mathf.Abs(notes[0])<.001f&&Mathf.Abs(notes[notes.Length-1])<.001f,"Victory melody has click-free endpoints");
            using(var w=new BinaryWriter(File.Create(Folder+"/TreasureVictoryHappy.wav"))) {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+notes.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(tune.frequency);w.Write(tune.frequency*2);w.Write((short)2);w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(notes.Length*2);foreach(float s in notes)w.Write((short)Mathf.RoundToInt(s*32767));
            }
        }catch(Exception e){Check(false,e.ToString());}
        finally {
            foreach(var go in objects)if(go)UnityEngine.Object.DestroyImmediate(go);
            State(original);if(hasSave)PlayerPrefs.SetString(GameSaveStore.SaveKey,save);else PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);PlayerPrefs.Save();
            if(started){SessionState.SetBool("TreasureChimeQA.Started",false);EditorApplication.delayCall+=()=>EditorApplication.isPlaying=false;}
        }
    }
}
