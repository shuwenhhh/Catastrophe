using UnityEngine;

/// <summary>
/// Applies the small set of runtime choices that must differ between a desktop
/// preview and a battery/thermal constrained phone. The authored Mobile quality
/// tier still owns the render pipeline and visual quality.
/// </summary>
public static class MobileRuntimeProfile
{
    public static bool IsConstrainedPlatform =>
        Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Apply()
    {
        Application.targetFrameRate = IsConstrainedPlatform ? 30 : 60;
        QualitySettings.vSyncCount = 0;

        if (!IsConstrainedPlatform) return;

        QualitySettings.antiAliasing = 2;
        QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, 16f);
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.softParticles = false;
        QualitySettings.asyncUploadTimeSlice = 2;
        QualitySettings.asyncUploadBufferSize = 16;

        if (Application.isMobilePlatform)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
