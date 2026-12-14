using UnityEngine;

// Map-only label for cover that works by line of sight (under a table)
// and therefore has no HideSpot trigger of its own.
public sealed class HideHint : MonoBehaviour
{
    public string label = "Under the Table";
}
