using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public sealed class HideSpot : MonoBehaviour
{
    [SerializeField] private string displayName = "Hide spot";
    private readonly HashSet<Collider> catContacts = new HashSet<Collider>();

    // Legacy scene instances still contain localized labels. Keep their
    // serialized names (and save identities) intact while exposing English.
    public string DisplayName => displayName switch
    {
        "纸箱" => "Cardboard Box",
        "窗帘后" or "窗帘后面" => "Behind Curtain",
        "猫爬架小窝" => "Cat Tree Cubby",
        _ => displayName
    };
    [SerializeField] private Transform hideAnchor;
    [SerializeField] private Transform exitAnchor;
    public Transform HideAnchor => hideAnchor;
    public Transform ExitAnchor => exitAnchor;
    public void SetAnchors(Transform inside, Transform outside) { hideAnchor = inside; exitAnchor = outside; }

    public void Configure(string spotName)
    {
        displayName = spotName;
        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;
    }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        var cat = other.GetComponentInParent<CatController>();
        if (cat != null) { catContacts.Add(other); cat.SetNearbyHideSpot(this); }
    }

    private void OnTriggerExit(Collider other)
    {
        var cat = other.GetComponentInParent<CatController>();
        catContacts.Remove(other);
        if (catContacts.Count == 0) cat?.ClearNearbyHideSpot(this);
    }
    private void OnDisable() { catContacts.Clear(); }
}
