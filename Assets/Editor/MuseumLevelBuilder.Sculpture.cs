using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Sculpture for the museum. The statues are 3D scans of real European works
// (all public domain or CC0, see Assets/Art/Museum/Sculptures/CREDITS.txt), decimated to about 38k
// triangles each and normalised to 1 unit tall with the base on y = 0.
// The capsule helpers at the bottom model the small figures of other levels.
public static partial class MuseumLevelBuilder
{
    const string SculptureFolder = "Assets/Art/Museum/Sculptures";

    // Yaw that turns each scan so its front faces local -z.
    static readonly Dictionary<string, float> ScanFront = new()
    {
        { "DavidHead", 180f }, { "Venus", 180f }, { "DyingSlave", 180f }, { "Moses", 180f }, { "Laocoon", 180f },
        { "MarcusHorse", 180f }, { "Voltaire", 180f }, { "Caracalla", 180f }
    };

    static Mesh Scan(string scan)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{SculptureFolder}/{scan}.obj");
        MeshFilter filter = model ? model.GetComponentInChildren<MeshFilter>() : null;
        if (!filter) throw new InvalidOperationException("Missing sculpture scan " + scan);
        return filter.sharedMesh;
    }

    // Visual-only scan standing on the given local point, scaled to a height.
    static GameObject ScanPart(Transform parent, string scan, Vector3 localBase, float height, Material material)
    {
        GameObject figure = new GameObject(scan);
        figure.transform.SetParent(parent, false);
        figure.transform.localPosition = localBase;
        figure.transform.localRotation = Quaternion.Euler(0f, ScanFront[scan], 0f);
        figure.transform.localScale = Vector3.one * height;
        figure.AddComponent<MeshFilter>().sharedMesh = Scan(scan);
        figure.AddComponent<MeshRenderer>().sharedMaterial = material;
        return figure;
    }

    // A scanned statue on a marble pedestal cut to its footprint; faces local -z.
    static void Sculpture(Transform parent, string name, string scan, Vector3 foot, float yaw, float height, Material material, float pedestal = .5f)
    {
        Transform statue = new GameObject("Statue - " + name).transform;
        statue.SetParent(parent, false);
        statue.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
        GameObject figure = ScanPart(statue, scan, Vector3.up * pedestal, height, material);

        // Footprint in the statue's own axes, whatever way the scan was turned.
        Vector3 size = Scan(scan).bounds.size * height;
        bool sideways = Mathf.Abs(Mathf.DeltaAngle(ScanFront[scan], 90f)) < 45f || Mathf.Abs(Mathf.DeltaAngle(ScanFront[scan], -90f)) < 45f;
        Vector2 footprint = sideways ? new Vector2(size.z, size.x) : new Vector2(size.x, size.z);
        footprint += Vector2.one * .1f;
        if (pedestal > 0f)
        {
            Part(PrimitiveType.Cube, statue, new Vector3(0f, pedestal * .5f, 0f), new Vector3(footprint.x, pedestal, footprint.y), Mat("Green marble", Color.white));
            Part(PrimitiveType.Cube, statue, new Vector3(0f, pedestal - .03f, 0f), new Vector3(footprint.x + .04f, .05f, footprint.y + .04f), Mat("Gold", Color.white));
            Part(PrimitiveType.Cube, statue, new Vector3(0f, .04f, 0f), new Vector3(footprint.x + .06f, .08f, footprint.y + .06f), Mat("Gold", Color.white));
        }
        BoxCollider solid = statue.gameObject.AddComponent<BoxCollider>();
        solid.center = new Vector3(0f, (pedestal + height) * .5f, 0f);
        solid.size = new Vector3(footprint.x, pedestal + height, footprint.y);
    }

    // A portrait bust on a tall square pillar.
    static void Herm(Transform parent, string scan, Vector3 foot, float yaw)
    {
        Transform herm = new GameObject("Statue - Bust of " + scan).transform;
        herm.SetParent(parent, false);
        herm.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
        Material marble = Mat("White marble", Color.white);
        Part(PrimitiveType.Cube, herm, new Vector3(0f, .05f, 0f), new Vector3(.44f, .10f, .44f), Mat("Green marble", Color.white));
        Part(PrimitiveType.Cube, herm, new Vector3(0f, .62f, 0f), new Vector3(.34f, 1.04f, .34f), marble);
        Part(PrimitiveType.Cube, herm, new Vector3(0f, 1.16f, 0f), new Vector3(.40f, .05f, .40f), Mat("Gold", Color.white));
        ScanPart(herm, scan, new Vector3(0f, 1.18f, 0f), .6f, marble);
        BoxCollider solid = herm.gameObject.AddComponent<BoxCollider>();
        solid.center = new Vector3(0f, .9f, 0f);
        solid.size = new Vector3(.44f, 1.8f, .44f);
    }

    // A small cast of a scanned statue on a walnut base, as a knock-over exhibit.
    static void MiniScan(Transform v, string scan, Material material, float height)
    {
        Vector3 size = Scan(scan).bounds.size;
        float scale = Mathf.Min(height, .3f / Mathf.Max(size.x, size.z));
        GameObject figure = ScanPart(v, scan, Vector3.up * .024f, scale, material);
        Bounds small = figure.GetComponent<Renderer>().bounds;
        Part(PrimitiveType.Cube, v, new Vector3(0f, .012f, 0f), new Vector3(small.size.x + .03f, .024f, small.size.z + .03f), Mat("Walnut", Color.white));
    }

    // A capsule-built figure shrunk onto a walnut base, as a knock-over exhibit.
    static void Miniature(Transform v, Action<Transform, Material> figure, Material material, float height)
    {
        Transform body = new GameObject("Figure").transform;
        body.SetParent(v, false);
        body.localPosition = Vector3.up * .024f;
        figure(body, material);
        Bounds full = VisualBounds(body.gameObject);
        body.localScale = Vector3.one * Mathf.Min(height / full.size.y, .3f / Mathf.Max(full.size.x, full.size.z));
        Bounds small = VisualBounds(body.gameObject);
        Vector3 centre = small.center - v.position;
        Part(PrimitiveType.Cube, v, new Vector3(centre.x, .012f, centre.z), new Vector3(small.size.x + .03f, .024f, small.size.z + .03f), Mat("Walnut", Color.white));
    }

    // Capsule from a to b in the parent's local space.
    static GameObject Limb(Transform parent, Vector3 a, Vector3 b, float thickness, Material material, float flat = 1f)
    {
        float length = Vector3.Distance(a, b) + thickness;
        GameObject limb = Part(PrimitiveType.Capsule, parent, (a + b) * .5f, new Vector3(thickness, length * .5f, thickness * flat), material);
        limb.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
        return limb;
    }

    static GameObject Ball(Transform parent, Vector3 centre, Vector3 size, Material material) =>
        Part(PrimitiveType.Sphere, parent, centre, size, material);
}
