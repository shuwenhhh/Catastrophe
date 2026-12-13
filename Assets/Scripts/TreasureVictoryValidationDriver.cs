#if UNITY_EDITOR
using UnityEngine;

// Execute pointer tests inside the player loop: EditorApplication.update uses
// the focused editor window's Screen dimensions, not the Game view dimensions.
public sealed class TreasureVictoryValidationDriver : MonoBehaviour
{
    public System.Action Tick;
    void Update() => Tick?.Invoke();
}
#endif
