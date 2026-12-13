using System;
using UnityEngine;

// Original, deterministic little Foley-like effects. No external recordings.
public static class CozyCatSoundDesign
{
    public const int SampleRate=44100;
    public enum Effect { PawPush, ItemDrop }
    public static string Name(Effect effect)=>effect.ToString();
    public static AudioClip LoadOrCreate(Effect effect)
    {
        var saved=Resources.Load<AudioClip>("Audio/Cozy/"+Name(effect));
        if(saved)return saved;
        var data=Samples(effect);
        var clip=AudioClip.Create("Cozy - "+Name(effect),data.Length,1,SampleRate,false);
        clip.SetData(data,0);return clip;
    }
    public static float[] Samples(Effect effect)
    {
        float duration=effect==Effect.PawPush?.18f:.34f;
        var data=new float[Mathf.CeilToInt(duration*SampleRate)];
        uint seed=0x7135A9u;float noise=0,low=0,dc=0,peak=0;
        float noiseAlpha=1-Mathf.Exp(-2*Mathf.PI*1100/SampleRate);
        float filterAlpha=1-Mathf.Exp(-2*Mathf.PI*3200/SampleRate);
        float dcAlpha=1-Mathf.Exp(-2*Mathf.PI*35/SampleRate);
        for(int i=0;i<data.Length;i++)
        {
            float t=i/(float)SampleRate;seed=seed*1664525u+1013904223u;
            float white=(seed>>8)/8388607.5f-1;noise+=noiseAlpha*(white-noise);
            float sample;
            if(effect==Effect.PawPush)
            {
                // One rounded thumb-piano pop: stable pitch and a soft attack.
                // No repeated "du du", whistle glide or scratchy slide tail.
                sample=Envelope(t,0,.0045f,32)*(.72f*Tone(t,523.25f)+.14f*Tone(t,1046.5f)+.035f*Tone(t,1569.75f));
                sample+=Envelope(t,0,.0025f,75)*noise*.06f;
            }
            else if(effect==Effect.ItemDrop)
            {
                // The same compact wooden "tok-tik" for every fallen object.
                // A quiet second contact gives a cute bounce without a long sting.
                sample=Envelope(t,0,.004f,29)*(.72f*Tone(t,293.66f)+.15f*Tone(t,587.32f)+noise*.06f);
                float bounce=t-.095f;
                if(bounce>=0)sample+=Envelope(bounce,0,.004f,37)*(.19f*Tone(bounce,440f)+.04f*Tone(bounce,880f));
            }
            else sample=0;
            low+=filterAlpha*(sample-low);dc+=dcAlpha*(low-dc);
            float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01((duration-t)/.055f));
            data[i]=(low-dc)*fade;peak=Mathf.Max(peak,Mathf.Abs(data[i]));
        }
        // Plenty of headroom, even before the quiet in-game mix.
        float desired=effect==Effect.PawPush?.38f:.44f;
        float gain=desired/Mathf.Max(.001f,peak);
        for(int i=0;i<data.Length;i++)data[i]*=gain;
        return data;
    }
    static float Tone(float t,float hz)=>Mathf.Sin(2*Mathf.PI*hz*t);
    static float Envelope(float t,float delay,float attack,float decay)
    {
        t-=delay;if(t<0)return 0;
        return (1-Mathf.Exp(-t/attack))*Mathf.Exp(-t*decay);
    }
}
