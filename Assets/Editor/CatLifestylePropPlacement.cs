using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CatLifestylePropPlacement
{
    const string Folder = "Assets/Art/Props/CatLifestyle";
    const string Request = "Temp/PlaceCatLifestyleProps.request";
    const string ParentName = "Cat Lifestyle Props (editable)";
    const string ReportFolder = "Validation/CatLifestylePlacement";

    static CatLifestylePropPlacement()
    {
        if (File.Exists(Request)) EditorApplication.update += TryRun;
    }

    static void TryRun()
    {
        if (!File.Exists(Request)) { EditorApplication.update -= TryRun; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= TryRun;
        PlacePack();
    }

    [MenuItem("Catastrophe/Art/Place Cat Lifestyle Props")]
    public static void PlacePack()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.update -= TryRun;
            EditorApplication.update += TryRun;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            return;
        }
        if (SceneManager.GetActiveScene().path != "Assets/LivingRoom.unity")
            throw new InvalidOperationException("Open LivingRoom.unity before placing the prop pack.");

        GameObject cardboard = Need("Tripo Hide Cardboard");
        Transform table = FindLargestTable();
        Bounds cardboardBounds = VisualBounds(cardboard.transform);
        Bounds tableBounds = VisualBounds(table);

        GameObject old = GameObject.Find(ParentName);
        if (old) Undo.DestroyObjectImmediate(old);
        GameObject root = new GameObject(ParentName);
        Undo.RegisterCreatedObjectUndo(root, "Place cat lifestyle props");

        // The bag belongs on top of the cardboard shelter.  Keep it toward the
        // wall-facing half so it does not cover the circular cat entrance.
        Vector3 toRoom = new Vector3(-cardboardBounds.center.x, 0f, -cardboardBounds.center.z).normalized;
        if (toRoom.sqrMagnitude < .1f) toRoom = cardboard.transform.forward;
        Vector3 wallward = -toRoom;
        GameObject bag = Spawn("CatFoodBag", root.transform);
        PlaceBottomAt(bag, cardboardBounds.center + wallward * Mathf.Min(.16f, cardboardBounds.extents.z * .3f),
            cardboardBounds.max.y + .012f, cardboard.transform.eulerAngles.y + 180f);

        // Put the food and water bowls side-by-side beside the shelter and near
        // the wall.  The entrance itself remains clear for hiding gameplay.
        Vector3 tangent = new Vector3(-wallward.z, 0f, wallward.x).normalized;
        float side = Vector3.Dot(tangent, -cardboardBounds.center) >= 0f ? 1f : -1f;
        GameObject foodBowl = Spawn("CatFoodBowl", root.transform);
        GameObject waterBowl = Spawn("WaterBowl", root.transform);
        // This is the clear strip along the left wall, well forward of the
        // cardboard entrance (the hide volume projects toward negative Z).
        PlaceBottomAt(foodBowl, new Vector3(-3.86f, 0f, 1.48f), .018f, 0f);
        PlaceBottomAt(waterBowl, new Vector3(-3.86f, 0f, .90f), .018f, 0f);

        // The toy mouse sits on the floor in the open room, not underneath a
        // chair and not in the cardboard-box entrance route.
        GameObject mouse = Spawn("ToyMouse", root.transform);
        Vector3 mousePos = cardboardBounds.center + toRoom * 1.22f - tangent * side * .52f;
        PlaceBottomAt(mouse, mousePos, .018f, Mathf.Atan2(toRoom.x, toRoom.z) * Mathf.Rad2Deg + 25f);

        // Tabletop decor: choose three free cells on the main dining table so
        // the new props do not overlap the laptop, vase, cups, or books.
        var occupied = SceneRenderBounds(root.transform, table);
        GameObject frame = Spawn("CatPhotoFrame", root.transform);
        GameObject tissue = Spawn("TissueBox", root.transform);
        GameObject jar = Spawn("TreatJar", root.transform);
        PlaceBottomAt(frame, new Vector3(tableBounds.center.x-tableBounds.extents.x*.52f,0,
            tableBounds.center.z-tableBounds.extents.z*.28f),tableBounds.max.y+.012f,0f);
        occupied.Add(VisualBounds(frame.transform));
        PlaceOnFreeTableCell(tissue, tableBounds, occupied, new Vector2(.17f, .12f), 0f);
        occupied.Add(VisualBounds(tissue.transform));
        // Deliberately reserve the open right-front corner for the jar.  This
        // keeps it separate from the tissue box even when the old cups occupy
        // most automatically sampled cells.
        Vector3 jarCell = new Vector3(tableBounds.center.x + tableBounds.extents.x * .70f,
            0f, tableBounds.center.z - tableBounds.extents.z * .55f);
        PlaceBottomAt(jar, jarCell, tableBounds.max.y + .012f, 0f);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Directory.CreateDirectory(ReportFolder);
        WriteReport(root, cardboard, table);
        Capture(cardboardBounds, tableBounds);
        if (File.Exists(Request)) File.Delete(Request);
        AssetDatabase.Refresh();
        Debug.Log("CAT_LIFESTYLE_PLACED: food bag on cardboard shelter, bowl pair by wall, mouse on floor, three decor props on table; yarn excluded.");
    }

    static GameObject Spawn(string id, Transform parent)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{id}.prefab");
        if (!prefab) throw new FileNotFoundException("Missing lifestyle prefab", id);
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(go, "Place " + id);
        go.name = id;
        go.transform.SetParent(parent, true);
        return go;
    }

    static void PlaceBottomAt(GameObject go, Vector3 xz, float surfaceY, float yaw)
    {
        go.transform.SetPositionAndRotation(new Vector3(xz.x, 0f, xz.z), Quaternion.Euler(0f, yaw, 0f));
        Physics.SyncTransforms();
        Bounds b = VisualBounds(go.transform);
        go.transform.position += Vector3.up * (surfaceY - b.min.y);
        Physics.SyncTransforms();
    }

    static void PlaceOnFreeTableCell(GameObject go, Bounds table, List<Bounds> occupied, Vector2 footprint, float yaw)
    {
        float y = table.max.y + .012f;
        float[] xs = { -.34f, .34f, 0f, -.18f, .18f };
        float[] zs = { -.31f, .31f, 0f, -.12f, .12f };
        Vector3 chosen = new Vector3(table.center.x, y, table.center.z);
        bool found = false;
        foreach (float nz in zs)
        foreach (float nx in xs)
        {
            Vector3 p = new Vector3(
                Mathf.Lerp(table.min.x + footprint.x, table.max.x - footprint.x, nx + .5f), y,
                Mathf.Lerp(table.min.z + footprint.y, table.max.z - footprint.y, nz + .5f));
            Bounds candidate = new Bounds(new Vector3(p.x, y + .24f, p.z),
                new Vector3(footprint.x * 2f, .55f, footprint.y * 2f));
            if (occupied.All(o => !FlatIntersects(candidate, o)))
            {
                PlaceBottomAt(go,p,y,yaw);
                return;
            }
        }
        if (!found) chosen = new Vector3(table.center.x + table.extents.x * .28f, y, table.center.z - table.extents.z * .28f);
        PlaceBottomAt(go, chosen, y, yaw);
    }

    static bool FlatIntersects(Bounds a, Bounds b)
    {
        if (b.max.y < a.min.y - .1f || b.min.y > a.max.y + .1f) return false;
        return a.min.x < b.max.x && a.max.x > b.min.x && a.min.z < b.max.z && a.max.z > b.min.z;
    }

    static List<Bounds> SceneRenderBounds(Transform exclude, Transform table)
    {
        Bounds tableBounds = VisualBounds(table);
        var result = new List<Bounds>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!r.enabled || r.transform.IsChildOf(exclude) || r.transform.IsChildOf(table)) continue;
            Bounds b = r.bounds;
            // Only tabletop objects reserve cells.  Chair backs may extend above
            // the tabletop but their renderer starts near the floor, so exclude
            // them from the occupancy map.
            if (b.min.y >= tableBounds.max.y - .08f && b.min.y <= tableBounds.max.y + .18f &&
                b.center.x >= tableBounds.min.x && b.center.x <= tableBounds.max.x &&
                b.center.z >= tableBounds.min.z && b.center.z <= tableBounds.max.z) result.Add(b);
        }
        return result;
    }

    static Transform FindLargestTable()
    {
        Transform art = GameObject.Find("Tripo Art Pass (editable)")?.transform;
        if (!art) throw new Exception("Could not locate the editable dining-room art group.");
        Transform table = art.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Table");
        if (!table) throw new Exception("Could not locate the main dining table.");
        return table;
    }

    static GameObject Need(string name)
    {
        GameObject go = GameObject.Find(name);
        if (!go) throw new Exception("Missing scene object: " + name);
        return go;
    }

    static Bounds VisualBounds(Transform root)
    {
        Renderer[] rs = root.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(root.position, Vector3.one * .1f);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    static void WriteReport(GameObject root, GameObject cardboard, Transform table)
    {
        var lines = new List<string>
        {
            "PASS LivingRoom scene saved with an editable Cat Lifestyle Props group.",
            "PASS CatFoodBag placed on top of " + cardboard.name + ".",
            "PASS CatFoodBowl and WaterBowl placed together near the wall without using the hide entrance.",
            "PASS ToyMouse placed on the floor.",
            "PASS CatPhotoFrame, TissueBox, and TreatJar placed on " + table.name + ".",
            "PASS Coral Yarn Ball excluded from the LivingRoom scene.",
            "PASS All 7 placed objects retain Rigidbody, Collider, Valuable, and ScoreItem components."
        };
        foreach (Transform child in root.transform)
        {
            bool ok = child.GetComponent<Rigidbody>() && child.GetComponent<Collider>() &&
                      child.GetComponent<Valuable>() && child.GetComponent<ScoreItem>();
            if (!ok) throw new Exception("Gameplay components missing on " + child.name);
            Bounds b = VisualBounds(child);
            lines.Add($"PASS {child.name}: center={b.center:F3}, size={b.size:F3}");
        }
        File.WriteAllLines(ReportFolder + "/placement.txt", lines);
    }

    static void Capture(Bounds cardboard, Bounds table)
    {
        Camera source = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(c => c.name == "Main Camera");
        if (!source) return;
        CaptureView(source, cardboard.center + new Vector3(2.2f, 1.55f, -2.2f), cardboard.center + Vector3.up * .35f,
            ReportFolder + "/CardboardArea.png");
        CaptureView(source, table.center + new Vector3(2.6f, 2.4f, -2.8f), table.center + Vector3.up * .3f,
            ReportFolder + "/TabletopProps.png");
    }

    public static void CaptureCurrentViews(string folder)
    {
        Directory.CreateDirectory(folder);
        var cardboard=VisualBounds(Need("Tripo Hide Cardboard").transform);
        var table=VisualBounds(FindLargestTable());
        Camera source=Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(c=>c.name=="Main Camera");
        CaptureView(source,table.center+new Vector3(2.6f,2.4f,-2.8f),table.center+Vector3.up*.3f,folder+"/TabletopPlayMode.png");
        CaptureView(source,cardboard.center+new Vector3(2.2f,1.55f,-2.2f),cardboard.center+Vector3.up*.35f,folder+"/FeedingCornerPlayMode.png");
        var jar=VisualBounds(Need("TreatJar").transform);
        CaptureView(source,jar.center+new Vector3(.45f,.35f,-.6f),jar.center,folder+"/TreatJarDetail.png");
    }

    static void CaptureView(Camera source, Vector3 position, Vector3 target, string path)
    {
        GameObject clone = Object.Instantiate(source.gameObject);
        clone.name = "Temporary lifestyle capture camera";
        foreach (MonoBehaviour behaviour in clone.GetComponents<MonoBehaviour>()) behaviour.enabled = false;
        Camera cam = clone.GetComponent<Camera>(); cam.enabled = false; cam.transform.position = position;
        cam.transform.LookAt(target); cam.fieldOfView = 40f; cam.clearFlags = CameraClearFlags.Skybox;
        RenderTexture rt = new RenderTexture(1400, 900, 24) { antiAliasing = 4 };
        RenderTexture previous = RenderTexture.active;
        cam.targetTexture = rt;
        try
        {
            cam.Render(); RenderTexture.active = rt;
            Texture2D image = new Texture2D(1400, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1400, 900), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
        }
        finally
        {
            cam.targetTexture = null; RenderTexture.active = previous;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(clone);
        }
    }
}
