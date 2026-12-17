using UnityEngine;

// Marks an authored level root. Scenes without one are the original living
// room, which GameBootstrap still dresses with its own spawn and hide spots.
[DisallowMultipleComponent]
public sealed class LevelInfo : MonoBehaviour
{
    public const string LivingRoomScene = "LivingRoom";
    public const string MuseumScene = "Museum";
    public const string ForbiddenCityScene = "ForbiddenCity";
    public const string PyramidScene = "Pyramid";

    // Play order; winning one level offers the next and the last wraps round.
    public static readonly (string scene, string title)[] Levels =
    {
        (LivingRoomScene, "LIVING ROOM"), (MuseumScene, "MUSEUM"),
        (ForbiddenCityScene, "FORBIDDEN CITY"), (PyramidScene, "PYRAMID")
    };

    public static bool IsLevelScene(string sceneName) => IndexOf(sceneName) >= 0;

    public static int IndexOf(string sceneName)
    {
        for (int i = 0; i < Levels.Length; i++)
            if (Levels[i].scene == sceneName) return i;
        return -1;
    }

    public string displayName = "Level";
    public Vector3 catSpawn = new(0f, .225f, 0f);
    public float catYaw;
    public float cameraYaw;
    public float cameraPitch = 38f;
    public Color backdrop = new(.10f, .12f, .14f);
    // The tutorial level also marks the run's target items on the map.
    public bool markTreasuresOnMap;

    public static LevelInfo Current => FindAnyObjectByType<LevelInfo>();
    public static bool IsTutorialLevel => Current == null || Current.markTreasuresOnMap;
}
