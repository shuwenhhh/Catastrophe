using UnityEngine;

// A deliberately cartoon-like synthesized voice, not a recording of a distressed animal.
[DisallowMultipleComponent]
public sealed class CaughtSoundFeedback : MonoBehaviour
{
    const string CaughtClipResource = "Audio/Results/CaughtGuiltyKitten";
    AudioSource voice;
    AudioClip clip;
    bool ownsGeneratedClip;
    public int PlayCount { get; private set; }
    public AudioClip Clip => clip;
    public bool IsPlaying => voice && voice.isPlaying;

    public void Play()
    {
        if(!voice) {
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.spatialBlend=0;voice.loop=false;
            // Failure freezes the world; the short result cue must finish normally.
            voice.ignoreListenerPause=true;
        }
        if(!clip) {
            clip=Resources.Load<AudioClip>(CaughtClipResource);
            if(!clip) {
                clip=CreateClip();
                ownsGeneratedClip=true;
            }
        }
        var mix=AudioManager.I ? AudioManager.I : FindAnyObjectByType<AudioManager>();
        voice.volume=mix ? mix.EffectsVolume : .75f;
        voice.clip=clip;voice.Play();PlayCount++;
    }

    public static AudioClip CreateClip()
    {
        const int rate=44100;
        float[] data=new float[Mathf.CeilToInt(rate*1.18f)];
        AddVoice(data,rate,0,.16f,370,320,.18f,false);
        AddVoice(data,rate,.18f,.22f,325,225,.20f,false);
        AddVoice(data,rate,.47f,.64f,720,370,.22f,true);
        var result=AudioClip.Create("Caught - uh oh and tiny meow",data.Length,1,rate,false);
        result.SetData(data,0);return result;
    }

    static void AddVoice(float[] samples,int rate,float start,float length,float from,float to,float volume,bool meow)
    {
        int offset=Mathf.RoundToInt(start*rate),count=Mathf.RoundToInt(length*rate);
        double phase=0;
        for(int i=0;i<count&&offset+i<samples.Length;i++) {
            float t=i/(float)count;
            float pitch=Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t));
            if(meow)pitch+=65*Mathf.Sin(Mathf.PI*t)+7*Mathf.Sin(i/(float)rate*2*Mathf.PI*5);
            phase+=2*System.Math.PI*pitch/rate;
            // Harmonics soften from an 'ee' toward an 'ow' as the pitch falls.
            double timbre=System.Math.Sin(phase)+
                (meow?Mathf.Lerp(.48f,.12f,t):.32f)*System.Math.Sin(2*phase)+
                (meow?.22f*(1-t):.12f)*System.Math.Sin(3*phase);
            float envelope=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.10f))*
                Mathf.SmoothStep(0,1,Mathf.Clamp01((1-t)/.28f));
            samples[offset+i]+=(float)timbre*volume*envelope*(meow?1-.35f*t:1f);
        }
    }

    void OnDestroy(){if(ownsGeneratedClip&&clip)Destroy(clip);}
}
