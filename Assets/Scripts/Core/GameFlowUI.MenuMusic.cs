using UnityEngine;

public sealed partial class GameFlowUI
{
    const float MainMenuMusicVolume = .24f;
    AudioSource mainMenuMusic;
    float mainMenuMusicTarget;

    void SetMainMenuMusicState(ScreenState state)
    {
        EnsureMainMenuMusic();
        mainMenuMusicTarget = state == ScreenState.MainMenu ? MainMenuMusicVolume : 0f;
        if (mainMenuMusicTarget > 0f && mainMenuMusic && !mainMenuMusic.isPlaying)
            mainMenuMusic.Play();
    }

    void UpdateMainMenuMusic()
    {
        if (!mainMenuMusic) return;
        float fadeSpeed = mainMenuMusicTarget > mainMenuMusic.volume ? .35f : .55f;
        mainMenuMusic.volume = Mathf.MoveTowards(mainMenuMusic.volume, mainMenuMusicTarget,
            Time.unscaledDeltaTime * fadeSpeed);
        if (mainMenuMusicTarget <= 0f && mainMenuMusic.volume <= .001f && mainMenuMusic.isPlaying)
            mainMenuMusic.Stop();
    }

    void EnsureMainMenuMusic()
    {
        if (mainMenuMusic) return;
        AudioClip clip = Resources.Load<AudioClip>("Audio/Music/MainMenuTheme");
        if (!clip) return;

        mainMenuMusic = gameObject.AddComponent<AudioSource>();
        mainMenuMusic.clip = clip;
        mainMenuMusic.loop = true;
        mainMenuMusic.playOnAwake = false;
        mainMenuMusic.spatialBlend = 0f;
        mainMenuMusic.ignoreListenerPause = true;
        mainMenuMusic.volume = 0f;
    }

    void ReleaseMainMenuMusic()
    {
        if (!mainMenuMusic) return;
        mainMenuMusic.Stop();
        mainMenuMusic.clip = null;
    }
}
