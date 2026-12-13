using UnityEngine;

[DisallowMultipleComponent]
public sealed class TreasureCompletionSound : MonoBehaviour
{
    AudioSource source;
    AudioClip clip;
    public int PlayCount { get; private set; }
    public AudioClip Clip => clip;
    public void Stop(){if(source)source.Stop();}

    public void Play()
    {
        if(!source) {
            source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;source.spatialBlend=0;source.loop=false;
        }
        if(!clip)clip=CreateClip();
        var mix=AudioManager.I?AudioManager.I:FindAnyObjectByType<AudioManager>();
        source.volume=mix?mix.EffectsVolume:.75f;
        source.PlayOneShot(clip);PlayCount++;
    }

    public static AudioClip CreateClip()
    {
        const int rate=44100;
        var data=new float[rate/2];
        // Two light bell strikes with a quick soft attack and fading overtones.
        for(int n=0;n<2;n++) {
            float start=n==0?0:.115f, frequency=n==0?1046.5f:1568f;
            int offset=Mathf.RoundToInt(start*rate);
            for(int i=offset;i<data.Length;i++) {
                float t=(i-offset)/(float)rate;
                float attack=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.006f));
                float tail=Mathf.SmoothStep(0,1,Mathf.Clamp01((data.Length-1-i)/(rate*.035f)));
                float phase=2*Mathf.PI*frequency*t;
                float body=Mathf.Sin(phase)*Mathf.Exp(-t*11)+.22f*Mathf.Sin(phase*2.76f)*Mathf.Exp(-t*24);
                data[i]+=body*attack*tail*(n==0?.14f:.11f);
            }
        }
        var result=AudioClip.Create("Treasure complete - bright ding",data.Length,1,rate,false);
        result.SetData(data,0);return result;
    }
    void OnDestroy(){if(clip)Destroy(clip);}
}
