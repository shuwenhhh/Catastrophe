using UnityEngine;

[DisallowMultipleComponent]
public sealed class TreasureVictorySound : MonoBehaviour
{
    const string VictoryClipResource = "Audio/Results/AllTreasuresSmugVictory";
    AudioSource source;
    AudioClip clip;
    bool ownsGeneratedClip;
    public int PlayCount { get; private set; }
    public AudioClip Clip => clip;

    public void Play()
    {
        if(!source) {
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;source.spatialBlend=0;source.loop=false;
            source.ignoreListenerPause=true;
        }
        if(!clip) {
            clip=Resources.Load<AudioClip>(VictoryClipResource);
            if(!clip) {
                clip=CreateClip();
                ownsGeneratedClip=true;
            }
        }
        var mix=AudioManager.I?AudioManager.I:FindAnyObjectByType<AudioManager>();
        source.volume=mix?mix.EffectsVolume:.75f;
        source.clip=clip;source.Play();PlayCount++;
    }

    public static AudioClip CreateClip()
    {
        const int rate=44100;
        var data=new float[Mathf.RoundToInt(rate*2.15f)];
        // Bouncy major-key call and response, with soft offbeat claps.
        float[] melody={659.25f,783.99f,1046.5f,783.99f,880f,987.77f,1174.66f,1046.5f};
        float[] beats={0,.14f,.28f,.49f,.63f,.77f,.91f,1.12f};
        for(int n=0;n<melody.Length;n++)
            Note(data,rate,beats[n],n==7?.65f:.21f,melody[n],n==7?.13f:.12f);
        // Light plucked accompaniment adds rhythm instead of just a rising beep.
        Note(data,rate,0,.32f,261.63f,.07f);
        Note(data,rate,.28f,.25f,392f,.055f);
        Note(data,rate,.56f,.32f,293.66f,.065f);
        Note(data,rate,.84f,.25f,392f,.055f);
        foreach(float t in new[]{.21f,.49f,.77f,1.05f})Clap(data,rate,t);
        foreach(float f in new[]{523.25f,659.25f,783.99f})Note(data,rate,1.12f,.78f,f,.055f);
        // A tiny high bell answers the final chord, with ample room to fade.
        Note(data,rate,1.40f,.35f,1568f,.038f);
        Note(data,rate,1.57f,.58f,2093f,.030f);
        var result=AudioClip.Create("All treasures - happy paws victory",data.Length,1,rate,false);
        result.SetData(data,0);return result;
    }
    static void Clap(float[] data,int rate,float start)
    {
        int offset=Mathf.RoundToInt(start*rate),count=Mathf.RoundToInt(.085f*rate);
        uint random=0x239ABu;float previous=0;
        for(int i=0;i<count&&offset+i<data.Length;i++) {
            random=unchecked(random*1664525u+1013904223u);
            float noise=(random>>8)/8388607.5f-1;
            float t=i/(float)rate;
            float envelope=Mathf.Clamp01(t/.003f)*Mathf.Exp(-t*65)*Mathf.Clamp01((.085f-t)/.012f);
            data[offset+i]+=(noise-previous)*.020f*envelope;
            previous=noise;
        }
    }
    static void Note(float[] data,int rate,float start,float length,float frequency,float gain)
    {
        int offset=Mathf.RoundToInt(start*rate),count=Mathf.RoundToInt(length*rate);
        for(int i=0;i<count&&offset+i<data.Length;i++) {
            float t=i/(float)rate;
            float attack=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.008f));
            float release=Mathf.SmoothStep(0,1,Mathf.Clamp01((length-t)/.09f));
            float phase=2*Mathf.PI*frequency*t;
            data[offset+i]+=gain*attack*release*Mathf.Exp(-t*5.5f)*
                (Mathf.Sin(phase)+.18f*Mathf.Sin(phase*2)*Mathf.Exp(-t*10));
        }
    }
    void OnDestroy(){if(ownsGeneratedClip&&clip)Destroy(clip);}
}
