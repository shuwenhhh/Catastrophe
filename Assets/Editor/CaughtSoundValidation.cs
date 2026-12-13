using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CaughtSoundValidation
{
    const string Folder="Validation/CaughtSound";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static CaughtSoundValidation(){EditorApplication.update+=Tick;}
    static void Check(bool ok,string text)=>File.AppendAllText(Folder+"/report.txt",(ok?"PASS ":"FAIL ")+text+"\n");
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        bool started=SessionState.GetBool("CaughtSoundQA.Started",false);
        if(!File.Exists(Folder+"/run.request")&&!started)return;
        if(!Application.isPlaying) {
            if(started)return;
            File.Delete(Folder+"/run.request");
            SessionState.SetBool("CaughtSoundQA.Started",true);EditorApplication.isPlaying=true;return;
        }
        var flow=UnityEngine.Object.FindAnyObjectByType<GameFlowUI>();
        if(!flow||Time.unscaledTime<2)return;
        if(File.Exists(Folder+"/run.request"))File.Delete(Folder+"/run.request");
        File.WriteAllText(Folder+"/report.txt","");
        var state=flow.State;
        bool existed=PlayerPrefs.HasKey(GameSaveStore.SaveKey);
        string save=PlayerPrefs.GetString(GameSaveStore.SaveKey,""),history=PlayerPrefs.GetString(GameSaveStore.HistoryKey,"");
        var runField=typeof(GameFlowUI).GetField("runActive",Flags);bool run=(bool)runField.GetValue(flow);
        void Call(string name,params object[] args)=>typeof(GameFlowUI).GetMethod(name,Flags).Invoke(flow,args);
        try {
            runField.SetValue(flow,false);Call("SetState",GameFlowUI.ScreenState.Playing);
            var previous=flow.GetComponent<CaughtSoundFeedback>();int count=previous?previous.PlayCount:0;
            Call("ShowFailure");var sound=flow.GetComponent<CaughtSoundFeedback>();
            Check(sound&&sound.IsPlaying&&Time.timeScale==0,"Caught transition plays cue while gameplay is frozen");
            Check(sound.PlayCount==count+1,"Caught event plays exactly once");
            Call("ShowFailure");Check(sound.PlayCount==count+1,"Repeated failure event does not replay cue");
            var clip=sound.Clip;var samples=new float[clip.samples*clip.channels];clip.GetData(samples,0);
            float peak=0;foreach(float value in samples)peak=Mathf.Max(peak,Mathf.Abs(value));
            Check(clip==Resources.Load<AudioClip>("Audio/Results/CaughtGuiltyKitten"),"Caught screen uses the selected guilty-kitten WAV");
            Check(clip.length>2.9f&&clip.length<3.1f&&peak>.05f,"Three-second caught cue is not silent");
            Check(Mathf.Abs(samples[0])<.001f&&Mathf.Abs(samples[samples.Length-1])<.001f,"Silent endpoints avoid clicks");
            using(var writer=new BinaryWriter(File.Create(Folder+"/CaughtUhOhMeow.wav"))) {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples.Length*2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)1);
                writer.Write(clip.frequency);writer.Write(clip.frequency*2);writer.Write((short)2);writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples.Length*2);
                foreach(float value in samples)writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(value,-1,1)*32767));
            }
            Check(PlayerPrefs.GetString(GameSaveStore.HistoryKey,"")==history,"No test run added to history");
        }catch(Exception e){Check(false,e.ToString());}
        finally {
            Call("SetState",state);runField.SetValue(flow,run);
            if(existed)PlayerPrefs.SetString(GameSaveStore.SaveKey,save);else PlayerPrefs.DeleteKey(GameSaveStore.SaveKey);
            PlayerPrefs.Save();Call("RefreshMenuData");Check(true,"Original state and save restored");
            if(started){SessionState.SetBool("CaughtSoundQA.Started",false);EditorApplication.delayCall+=()=>EditorApplication.isPlaying=false;}
        }
    }
}
