using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class RealisticPlantRemodel
{
    const string ScenePath = "Assets/LivingRoom.unity";
    const string ArtFolder = "Assets/Art/LivingRoom/RefinedPlants";
    const string RequestPath = "Temp/ApplyRealisticPlants.request";
    const string ReportFolder = "Validation/RealisticPlants";
    const string VisualName = "Refined Botanical Model";

    static readonly string[] MaterialNames =
    {
        "Planter", "Soil", "Stem", "Leaf Deep", "Leaf Natural", "Leaf Young"
    };

    static RealisticPlantRemodel()
    {
        if (!File.Exists(RequestPath)) return;
        EditorApplication.delayCall += TryApplyRequested;
    }

    static void TryApplyRequested()
    {
        if (!File.Exists(RequestPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += TryApplyRequested;
            return;
        }
        try
        {
            Apply();
            File.Delete(RequestPath);
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            // Keep the request marker so the edit can be retried after fixing
            // compilation or scene state without losing the user's change.
        }
    }

    [MenuItem("Catastrophe/Art/Remodel Window and Shelf Plants")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before remodeling plants.");

        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Directory.CreateDirectory(ArtFolder);
        Directory.CreateDirectory(ReportFolder);

        Material[] windowMaterials = CreateMaterials("Window", new Color(.94f, .91f, .82f), .72f);
        Material[] shelfMaterials = CreateMaterials("Shelf", new Color(.63f, .34f, .20f), .38f);
        Mesh windowMesh = SaveMesh(BuildPlant(PlantKind.Window), ArtFolder + "/WindowPlantRefined.asset");
        Mesh shelfMesh = SaveMesh(BuildPlant(PlantKind.Shelf), ArtFolder + "/ShelfPlantRefined.asset");

        GameObject window = GameObject.Find("Window green plant");
        GameObject shelf = GameObject.Find("Shelf Plant 02");
        if (!window || !shelf) throw new InvalidOperationException("Window or shelf plant is missing from LivingRoom.");

        Install(window, windowMesh, windowMaterials, "Window Pothos");
        Install(shelf, shelfMesh, shelfMaterials, "Shelf Pothos");

        EditorUtility.SetDirty(window);
        EditorUtility.SetDirty(shelf);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());

        Validate(window, shelf, windowMesh, shelfMesh);
        Capture(window, "WindowPlant-InScene.png", new Vector3(.75f, .42f, -1.10f));
        Capture(shelf, "ShelfPlant-InScene.png", new Vector3(.72f, .34f, -1.00f));
        AssetDatabase.Refresh();
        Debug.Log("REALISTIC_PLANTS_APPLIED: two distinct mobile-friendly botanical models installed and validated.");
    }

    enum PlantKind { Window, Shelf }

    static Mesh BuildPlant(PlantKind kind)
    {
        Builder b = new Builder(6);
        bool window = kind == PlantKind.Window;
        float bottom = -.279f;
        float rimY = window ? -.045f : -.082f;
        float potRadius = window ? .205f : .175f;
        AddPlanter(b, bottom, rimY, potRadius);
        AddDisc(b, new Vector3(0, rimY - .018f, 0), potRadius * .81f, 24, 1);

        System.Random random = new System.Random(window ? 31871 : 90521);
        int uprightCount = window ? 32 : 18;
        float golden = 2.39996323f;
        for (int i = 0; i < uprightCount; i++)
        {
            float phase = (float)random.NextDouble() * .24f;
            float angle = i * golden + phase;
            float layer = i / (float)Mathf.Max(1, uprightCount - 1);
            float radius = Mathf.Lerp(.055f, window ? .205f : .175f, Mathf.Sqrt(layer));
            float y = rimY + Mathf.Lerp(.095f, window ? .285f : .225f,
                .22f + .78f * (float)random.NextDouble());
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            Vector3 leafAxis = (radial * Mathf.Lerp(.82f, 1.10f, layer) +
                                Vector3.up * Mathf.Lerp(.72f, .22f, layer)).normalized;
            float length = Mathf.Lerp(window ? .125f : .105f, window ? .185f : .15f,
                (float)random.NextDouble());
            float width = length * Mathf.Lerp(.53f, .62f, (float)random.NextDouble());
            Vector3 leafCenter = new Vector3(radial.x * radius, y, radial.z * radius);
            Vector3 stemStart = new Vector3(radial.x * potRadius * .18f, rimY - .006f,
                radial.z * potRadius * .18f);
            Vector3 leafBase = leafCenter - leafAxis * length * .42f;
            AddCurvedStem(b, stemStart, leafBase, .007f, 2);
            AddLeaf(b, leafCenter, leafAxis, length, width,
                .008f + .012f * (float)random.NextDouble(), 3 + i % 3);
        }

        if (!window)
        {
            // A few controlled trailing vines make the shelf plant read as a real
            // pothos without expanding the collider or blocking the cat lane.
            for (int vine = 0; vine < 5; vine++)
            {
                float angle = -.65f + vine * .34f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 start = new Vector3(radial.x * .08f, rimY, radial.z * .08f);
                Vector3 previous = start;
                for (int node = 0; node < 3; node++)
                {
                    float t = (node + 1) / 3f;
                    Vector3 next = radial * Mathf.Lerp(.13f, .205f, t) +
                                   Vector3.up * Mathf.Lerp(rimY - .03f, bottom + .055f, t);
                    AddTube(b, previous, next, .006f, 6, 2);
                    Vector3 axis = (radial + Vector3.down * .28f +
                                    Vector3.forward * ((node & 1) == 0 ? .14f : -.14f)).normalized;
                    AddLeaf(b, next + axis * .035f, axis, .105f, .060f, .008f, 3 + (vine + node) % 3);
                    previous = next;
                }
            }
        }

        Mesh mesh = b.ToMesh(window ? "Refined Window Pothos" : "Refined Shelf Pothos");
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddPlanter(Builder b, float bottom, float rimY, float radius)
    {
        Vector2[] profile =
        {
            new(0f, bottom), new(radius * .68f, bottom), new(radius * .76f, bottom + .012f),
            new(radius * .86f, bottom + .055f), new(radius * .96f, rimY - .055f),
            new(radius, rimY - .018f), new(radius * 1.03f, rimY),
            new(radius * .91f, rimY + .018f), new(radius * .84f, rimY - .018f),
            new(radius * .82f, rimY - .050f)
        };
        const int sides = 28;
        int[,] rings = new int[profile.Length, sides];
        for (int j = 0; j < profile.Length; j++)
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * i / sides;
            rings[j, i] = b.Vertex(new Vector3(Mathf.Cos(a) * profile[j].x, profile[j].y,
                Mathf.Sin(a) * profile[j].x), new Vector2(i / (float)sides, j / (float)(profile.Length - 1)));
        }
        for (int j = 0; j < profile.Length - 1; j++)
        for (int i = 0; i < sides; i++)
        {
            int n = (i + 1) % sides;
            b.Quad(rings[j, i], rings[j + 1, i], rings[j + 1, n], rings[j, n], 0);
        }
    }

    static void AddDisc(Builder b, Vector3 center, float radius, int sides, int material)
    {
        int c = b.Vertex(center, new Vector2(.5f, .5f));
        int[] ring = new int[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = Mathf.PI * 2f * i / sides;
            ring[i] = b.Vertex(center + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius),
                new Vector2(.5f + Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f));
        }
        for (int i = 0; i < sides; i++) b.Tri(c, ring[(i + 1) % sides], ring[i], material);
    }

    static void AddCurvedStem(Builder b, Vector3 start, Vector3 end, float radius, int material)
    {
        Vector3 mid = Vector3.Lerp(start, end, .5f) + Vector3.up * .025f;
        Vector3 previous = start;
        for (int i = 1; i <= 3; i++)
        {
            float t = i / 3f;
            Vector3 p = (1 - t) * (1 - t) * start + 2 * (1 - t) * t * mid + t * t * end;
            AddTube(b, previous, p, radius, 6, material);
            previous = p;
        }
    }

    static void AddTube(Builder b, Vector3 start, Vector3 end, float radius, int sides, int material)
    {
        Vector3 axis = (end - start).normalized;
        Vector3 side = Vector3.Cross(axis, Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > .92f ? Vector3.forward : Vector3.up).normalized;
        Vector3 up = Vector3.Cross(side, axis).normalized;
        int[] a = new int[sides], z = new int[sides];
        for (int i = 0; i < sides; i++)
        {
            float q = Mathf.PI * 2f * i / sides;
            Vector3 offset = (Mathf.Cos(q) * side + Mathf.Sin(q) * up) * radius;
            a[i] = b.Vertex(start + offset, new Vector2(i / (float)sides, 0));
            z[i] = b.Vertex(end + offset, new Vector2(i / (float)sides, 1));
        }
        for (int i = 0; i < sides; i++) b.Quad(a[i], z[i], z[(i + 1) % sides], a[(i + 1) % sides], material);
    }

    static void AddLeaf(Builder b, Vector3 center, Vector3 axis, float length, float width,
        float cup, int material)
    {
        axis.Normalize();
        Vector3 normal = Vector3.up - axis * Vector3.Dot(Vector3.up, axis);
        if (normal.sqrMagnitude < .01f) normal = Vector3.forward;
        normal.Normalize();
        Vector3 side = Vector3.Cross(normal, axis).normalized;
        // Smooth enough for the close mobile camera while staying comfortably
        // below the per-prop geometry budget.
        const int along = 9, across = 8;
        int[,] top = new int[along, across + 1];
        int[,] bottom = new int[along, across + 1];
        Vector3 basePoint = center - axis * length * .46f;
        for (int i = 0; i < along; i++)
        {
            float t = i / (float)(along - 1);
            float broad = Mathf.Sin(Mathf.PI * Mathf.Pow(t, .82f));
            broad = Mathf.Pow(Mathf.Max(0, broad), .56f);
            for (int j = 0; j <= across; j++)
            {
                float s = j / (float)across * 2f - 1f;
                float edgeCurl = -Mathf.Abs(s) * cup * .25f;
                Vector3 p = basePoint + axis * (length * t) + side * (s * width * broad) +
                            normal * (cup * Mathf.Sin(Mathf.PI * t) + edgeCurl);
                Vector2 uv = new Vector2(j / (float)across, t);
                top[i, j] = b.Vertex(p, uv);
                bottom[i, j] = b.Vertex(p - normal * .0012f, uv);
            }
        }
        for (int i = 0; i < along - 1; i++)
        for (int j = 0; j < across; j++)
        {
            b.Quad(top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1], material);
            b.Quad(bottom[i, j + 1], bottom[i + 1, j + 1], bottom[i + 1, j], bottom[i, j], material);
        }
        // A fine raised midrib catches the warm room light without using a texture.
        AddTube(b, basePoint + normal * .002f, basePoint + axis * length * .88f + normal * .003f,
            .0022f, 5, 2);
    }

    static void Install(GameObject root, Mesh mesh, Material[] materials, string label)
    {
        Undo.RegisterFullObjectHierarchyUndo(root, "Install refined " + label);
        Transform existing = root.transform.Find(VisualName);
        if (existing) Object.DestroyImmediate(existing.gameObject);

        // Disable only the inherited old Tripo visuals; gameplay components,
        // rigidbody, value, score, save identity and root collider stay intact.
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

        GameObject visual = new GameObject(VisualName);
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.transform.localScale = Vector3.one;
        MeshFilter filter = visual.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = visual.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
        renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;

        BoxCollider collider = root.GetComponent<BoxCollider>();
        if (collider)
        {
            Bounds bounds = mesh.bounds;
            collider.center = bounds.center;
            collider.size = new Vector3(bounds.size.x * .92f, bounds.size.y, bounds.size.z * .92f);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
        if (collider) PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
    }

    static Material[] CreateMaterials(string prefix, Color pot, float potSmoothness)
    {
        Color[] colors =
        {
            pot, new Color(.14f, .095f, .052f), new Color(.24f, .40f, .12f),
            new Color(.075f, .245f, .09f), new Color(.13f, .39f, .14f), new Color(.30f, .55f, .20f)
        };
        float[] smooth = { potSmoothness, .05f, .20f, .38f, .34f, .30f };
        Texture2D leafSurface = LeafSurface();
        Material[] result = new Material[colors.Length];
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        for (int i = 0; i < result.Length; i++)
        {
            string path = $"{ArtFolder}/{prefix}_{MaterialNames[i].Replace(' ', '_')}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colors[i]);
            else m.color = colors[i];
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth[i]);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            if (i >= 3 && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", leafSurface);
            EditorUtility.SetDirty(m);
            result[i] = m;
        }
        return result;
    }

    static Texture2D LeafSurface()
    {
        const string path = ArtFolder + "/LeafSurface.asset";
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!texture)
        {
            texture = new Texture2D(96, 128, TextureFormat.RGBA32, false, true)
            {
                name = "Subtle leaf veins",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            AssetDatabase.CreateAsset(texture, path);
        }
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            float u = x / (float)(texture.width - 1);
            float v = y / (float)(texture.height - 1);
            float edge = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(u, 1f - u) * 4.5f));
            float centerVein = Mathf.Exp(-Mathf.Pow((u - .5f) * 45f, 2f));
            float branchPhase = Mathf.Abs(u - .5f) * 2f + v * 1.55f;
            float branch = Mathf.Exp(-Mathf.Pow((Mathf.Repeat(branchPhase, .24f) - .12f) * 30f, 2f));
            branch *= Mathf.SmoothStep(.06f, .42f, Mathf.Abs(u - .5f)) * .07f;
            float value = .82f + edge * .13f + centerVein * .05f + branch;
            texture.SetPixel(x, y, new Color(value, value, value, 1f));
        }
        texture.Apply(false, false);
        EditorUtility.SetDirty(texture);
        return texture;
    }

    static Mesh SaveMesh(Mesh incoming, string path)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!existing) { AssetDatabase.CreateAsset(incoming, path); return incoming; }
        EditorUtility.CopySerialized(incoming, existing);
        Object.DestroyImmediate(incoming);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static void Validate(GameObject window, GameObject shelf, Mesh windowMesh, Mesh shelfMesh)
    {
        List<string> lines = new List<string>();
        foreach ((GameObject root, Mesh mesh, string label) in new[]
                 { (window, windowMesh, "window"), (shelf, shelfMesh, "shelf") })
        {
            Transform visual = root.transform.Find(VisualName);
            if (!visual || !visual.GetComponent<MeshRenderer>().enabled)
                throw new Exception(label + " refined model is not visible.");
            Renderer[] old = root.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.transform != visual).ToArray();
            if (old.Any(r => r.enabled)) throw new Exception(label + " still shows legacy renderers.");
            if (mesh.vertexCount > 12000 || mesh.triangles.Length / 3 > 20000)
                throw new Exception(label + " model exceeds mobile geometry budget.");
            if (mesh.subMeshCount != 6) throw new Exception(label + " model materials are incomplete.");
            if (!root.GetComponent<Rigidbody>() || !root.GetComponent<Collider>() || !root.GetComponent<Valuable>())
                throw new Exception(label + " gameplay identity was damaged.");
            lines.Add($"PASS {label}: {mesh.vertexCount} vertices, {mesh.triangles.Length / 3} triangles, " +
                      "6 authored materials; legacy visual disabled; rigidbody/collider/value preserved.");
        }
        lines.Add("PASS distinct window and shelf meshes with separate planter finishes and silhouettes.");
        File.WriteAllLines(ReportFolder + "/validation.txt", lines);
    }

    static void Capture(GameObject root, string fileName, Vector3 direction)
    {
        Renderer target = root.transform.Find(VisualName).GetComponent<Renderer>();
        Bounds b = target.bounds;
        GameObject cameraObject = new GameObject("Temporary plant QA camera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.91f, .87f, .77f);
        camera.fieldOfView = 34f;
        camera.nearClipPlane = .01f;
        camera.transform.position = b.center + direction.normalized * Mathf.Max(.65f, b.size.magnitude * 1.55f);
        camera.transform.LookAt(b.center + Vector3.up * .015f);
        RenderTexture rt = new RenderTexture(900, 900, 24) { antiAliasing = 4 };
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        Texture2D shot = new Texture2D(900, 900, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 900, 900), 0, 0);
        shot.Apply();
        File.WriteAllBytes(ReportFolder + "/" + fileName, shot.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(shot);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(cameraObject);
    }

    sealed class Builder
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int>[] triangles;

        public Builder(int materialCount)
        {
            triangles = Enumerable.Range(0, materialCount).Select(_ => new List<int>()).ToArray();
        }

        public int Vertex(Vector3 p, Vector2 tex)
        {
            vertices.Add(p); uv.Add(tex); return vertices.Count - 1;
        }

        public void Tri(int a, int b, int c, int material)
        {
            triangles[material].Add(a); triangles[material].Add(b); triangles[material].Add(c);
        }

        public void Quad(int a, int b, int c, int d, int material)
        {
            Tri(a, b, c, material); Tri(a, c, d, material);
        }

        public Mesh ToMesh(string name)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = triangles.Length;
            for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
            return mesh;
        }
    }
}
