using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager I { get; private set; }

    [Header("Optional replacement clips")]
    [SerializeField] private AudioClip itemThud;
    [SerializeField] private AudioClip pawPush;
    [SerializeField] private AudioClip ownerAlert;
    [SerializeField] private AudioClip hideSuccess;
    [SerializeField] private AudioClip footstep;
    [SerializeField] private AudioClip[] jumpSounds;
    [SerializeField] private AudioClip countdownTick;
    [SerializeField] private AudioSource backgroundMusic;
    [SerializeField, Range(0f, 1f)] private float inspectionMusicLevel = .25f;
    private float musicBaseVolume;
    private bool inspectionMix;
    public bool HasCountdownClip => countdownTick != null;
    public bool InspectionMixActive => inspectionMix;

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float effectsVolume = 0.75f;
    public float EffectsVolume => effectsVolume;

    private AudioSource source;
    private AudioSource worldSource;
    private Transform catEmitter;
    private int lastJumpSoundIndex = -1;
    private float lastItemDropAt = float.NegativeInfinity;
    public int JumpSoundCount => jumpSounds?.Length ?? 0;
    public string LastJumpClipName { get; private set; } = string.Empty;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        I = null;
    }

    private void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(this);
            return;
        }

        I = this;
        source = GetComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.dopplerLevel = 0f;
        worldSource = gameObject.AddComponent<AudioSource>();
        worldSource.playOnAwake = false;
        worldSource.spatialBlend = 1f;
        worldSource.rolloffMode = AudioRolloffMode.Logarithmic;
        worldSource.minDistance = 0.45f;
        worldSource.maxDistance = 8f;
        worldSource.dopplerLevel = 0f;
        CreatePlaceholderClips();
        if (backgroundMusic) musicBaseVolume = backgroundMusic.volume;
    }

    // Optional music can be assigned without ducking unrelated effects.
    public void SetBackgroundMusic(AudioSource music)
    {
        if (backgroundMusic) backgroundMusic.volume = musicBaseVolume;
        backgroundMusic = music;
        if (music) musicBaseVolume = music.volume;
    }
    public void SetInspectionMix(bool inspecting) => inspectionMix = inspecting;
    public void PlayCountdownTick() => Play(countdownTick, .22f, 1f);
    private void Update()
    {
        if (backgroundMusic)
            backgroundMusic.volume = Mathf.MoveTowards(backgroundMusic.volume,
                musicBaseVolume * (inspectionMix ? inspectionMusicLevel : 1f), Time.unscaledDeltaTime * 1.5f);
    }

    public void PlayItemThud()
    {
        // Several props can hit in the same physics step. Keep one soft impact
        // instead of stacking identical clips into a much louder crack.
        if (Time.unscaledTime - lastItemDropAt < .065f) return;
        lastItemDropAt = Time.unscaledTime;
        Play(itemThud, .48f, 1f);
    }
    public void PlayPawPush() => Play(pawPush, .42f, 1f);
    public void PlayOwnerAlert() => Play(ownerAlert, 0.88f, 1f);
    public void PlayHideSuccess() => Play(hideSuccess, 0.76f, 1f);

    public void PlayFootstep()
    {
        PlayAtCat(footstep, 0.20f, Random.Range(0.92f, 1.08f));
    }

    public void PlayJump()
    {
        if (jumpSounds == null || jumpSounds.Length == 0) return;
        int index = Random.Range(0, jumpSounds.Length);
        if (jumpSounds.Length > 1 && index == lastJumpSoundIndex)
            index = (index + Random.Range(1, jumpSounds.Length)) % jumpSounds.Length;
        lastJumpSoundIndex = index;
        LastJumpClipName = jumpSounds[index] ? jumpSounds[index].name : string.Empty;
        PlayAtCat(jumpSounds[index], .34f, Random.Range(.96f, 1.045f));
    }

    private void Play(AudioClip clip, float relativeVolume, float pitch)
    {
        if (clip == null || source == null)
            return;

        source.pitch = pitch;
        source.PlayOneShot(clip, effectsVolume * relativeVolume);
    }

    private void PlayAtCat(AudioClip clip, float relativeVolume, float pitch)
    {
        if (clip == null || worldSource == null)
            return;

        if (catEmitter == null)
        {
            CatController cat = FindAnyObjectByType<CatController>();
            if (cat != null)
                catEmitter = cat.transform;
        }
        if (catEmitter != null)
            worldSource.transform.position = catEmitter.position;

        worldSource.pitch = pitch;
        worldSource.PlayOneShot(clip, effectsVolume * relativeVolume);
    }

    private void CreatePlaceholderClips()
    {
        if(!itemThud)itemThud=CozyCatSoundDesign.LoadOrCreate(CozyCatSoundDesign.Effect.ItemDrop);
        if(!pawPush)pawPush=CozyCatSoundDesign.LoadOrCreate(CozyCatSoundDesign.Effect.PawPush);
        if(jumpSounds==null||jumpSounds.Length==0)
        {
            // Selected take: the short, rising "mrrp".
            AudioClip selectedJump = Resources.Load<AudioClip>("Audio/CuteJumps/Jump_Mrrp_01");
            jumpSounds = selectedJump ? new[] { selectedJump } : System.Array.Empty<AudioClip>();
        }
        countdownTick ??= CreateClip("Soft countdown pluck", .22f, (time, random) =>
        {
            float attack = Mathf.Clamp01(time / .012f);
            float release = Mathf.Clamp01((.22f - time) / .025f);
            return Mathf.Sin(time * 2f * Mathf.PI * 660f) * Mathf.Exp(-time * 22f) * attack * release * .25f;
        });
        ownerAlert ??= CreateClip("Placeholder - owner alert", 0.72f, (time, random) =>
        {
            float frequency = time < 0.34f ? 620f : 820f;
            float localTime = time < 0.34f ? time : time - 0.34f;
            return Mathf.Sin(time * 2f * Mathf.PI * frequency) * Mathf.Exp(-localTime * 3.2f) * 0.42f;
        });
        hideSuccess ??= CreateClip("Placeholder - hide success", 0.42f, (time, random) =>
        {
            float frequency = Mathf.Lerp(1350f, 340f, time / 0.42f);
            return (Mathf.Sin(time * 2f * Mathf.PI * frequency) * 0.28f + random * 0.13f) *
                   Mathf.Sin(Mathf.Clamp01(time / 0.42f) * Mathf.PI);
        });
        footstep ??= CreateClip("Placeholder - soft cat paw", 0.085f, (time, random) =>
        {
            float envelope = Mathf.Exp(-time * 42f);
            float pad = Mathf.Sin(time * 2f * Mathf.PI * 145f) * 0.22f;
            return (pad + random * 0.11f) * envelope;
        });
    }

    private delegate float SampleGenerator(float time, float random);

    private static AudioClip CreateClip(string name, float duration, SampleGenerator generator)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        uint state = 0x9E3779B9u;
        for (int index = 0; index < sampleCount; index++)
        {
            state = state * 1664525u + 1013904223u;
            float random = ((state >> 8) / 8388607.5f) - 1f;
            samples[index] = Mathf.Clamp(generator(index / (float)sampleRate, random), -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        if (backgroundMusic) backgroundMusic.volume = musicBaseVolume;
        if (I == this)
            I = null;
    }
}
