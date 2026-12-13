using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class CozyFeedbackAuthoring
{
    static CozyFeedbackAuthoring()=>EditorApplication.update+=()=>
    {
        const string request="Validation/CozyFeedback/export.request";
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(request))return;
        File.Delete(request);
        try{Export();File.WriteAllText("Validation/CozyFeedback/export.txt","PASS exported one push sound and one shared drop sound\n");}
        catch(Exception e){File.WriteAllText("Validation/CozyFeedback/export.txt","FAIL "+e);Debug.LogException(e);}
    };

    [MenuItem("Catastrophe/Cozy Feedback/1 Export Gentle Sounds")]
    public static void Export()
    {
        const string folder="Assets/Resources/Audio/Cozy";
        Directory.CreateDirectory(folder);Directory.CreateDirectory("Validation/CozyFeedback");
        const string backup="../ArtSource/AudioFeedbackBackup";
        Directory.CreateDirectory(backup);
        foreach(string old in Directory.GetFiles(folder,"*.wav*"))
            if(!File.Exists(backup+"/"+Path.GetFileName(old)))File.Copy(old,backup+"/"+Path.GetFileName(old));
        var mix=new float[CozyCatSoundDesign.SampleRate*3];int index=0;
        foreach(CozyCatSoundDesign.Effect effect in Enum.GetValues(typeof(CozyCatSoundDesign.Effect)))
        {
            var samples=CozyCatSoundDesign.Samples(effect);string path=folder+"/"+effect+".wav";
            WriteWav(path,samples);
            // Same quiet levels as the live game; leave space between each sound.
            float volume=.75f*(index==0?.42f:.48f);
            WriteWav("Validation/CozyFeedback/"+effect+".wav",samples.Select(s=>s*volume).ToArray());
            int offset=(int)((.3f+index*1.2f)*CozyCatSoundDesign.SampleRate);
            for(int i=0;i<samples.Length;i++)mix[offset+i]=samples[i]*volume;
            index++;
        }
        WriteWav("Validation/CozyFeedback/SoftPush-And-CuteDrops.wav",mix);
        AssetDatabase.Refresh();
        foreach(CozyCatSoundDesign.Effect effect in Enum.GetValues(typeof(CozyCatSoundDesign.Effect)))
        {
            var importer=(AudioImporter)AssetImporter.GetAtPath(folder+"/"+effect+".wav");
            var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings=settings;importer.forceToMono=true;
            // Unity exposes mono normalization through importer serialization.
            // Keep the authored headroom instead of normalizing the soft taps.
            var serialized=new SerializedObject(importer);
            var normalize=serialized.FindProperty("m_Normalize")??serialized.FindProperty("normalize");
            if(normalize!=null){normalize.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();}
            importer.SaveAndReimport();
        }
        Debug.Log("COZY_FEEDBACK_EXPORTED: one soft paw pop and one shared wooden drop; original WAV assets and listening preview saved.");
    }
    public static void WriteWav(string path,float[] samples)
    {
        using(var w=new BinaryWriter(File.Create(path)))
        {
            int bytes=samples.Length*2;w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+bytes);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(CozyCatSoundDesign.SampleRate);w.Write(CozyCatSoundDesign.SampleRate*2);w.Write((short)2);w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(bytes);
            foreach(float sample in samples)w.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample,-1,1)*32767));
        }
    }
}
