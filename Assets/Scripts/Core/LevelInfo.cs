using UnityEngine;

// Marks an authored level root. Scenes without one are the original living
// room, which GameBootstrap still dresses with its own spawn and hide spots.
[DisallowMultipleComponent]
public sealed class LevelInfo : MonoBehaviour
{
    public const string LivingRoomScene = "LivingRoom";
    public const string MuseumScene = "Museum";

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
