using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds Assets/Museum.unity from scratch: level 2, a small gallery packed
// with exhibits on wide plinths the cat can stand on. Everything is generated
// from primitives and the existing prop prefabs, so the layout lives here.
public static partial class MuseumLevelBuilder
{
    const string ScenePath = "Assets/Museum.unity";
    const string MaterialFolder = "Assets/Art/Museum/Materials";
    const float FloorY = 0f;

    static Transform root, exhibits;
    static readonly Dictionary<string, Material> materials = new();
    static int exhibitCount;

    [MenuItem("Catastrophe/Build Museum Level")]
    public static void Build()
    {
        materials.Clear();
        exhibitCount = 0;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = new GameObject("Museum").transform;
        var level = root.gameObject.AddComponent<LevelInfo>();
        level.displayName = "Meowseum";
        level.catSpawn = new Vector3(0f, .225f, -3.3f);
        level.catYaw = 0f;
        level.cameraYaw = 0f;
        level.cameraPitch = 30f;
        level.backdrop = new Color(.09f, .11f, .13f);
        level.markTreasuresOnMap = false;

        DefinePalette();

        BuildShell();
        BuildDecor();
        exhibits = Group("Exhibits (knock these over)");
        BuildIsland();
        BuildDisplayTables();
        BuildTieredGallery();
        BuildPlinths();
        BuildHideSpots();
        BuildLighting();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.46f, .42f, .38f);
        RenderSettings.fog = false;

        EditorSceneManager.SaveScene(scene, ScenePath);
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.All(s => s.path != ScenePath))
        {
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Museum level built with {exhibitCount} exhibits.");
    }

    // ------------------------------------------------------------ platforms

    static void BuildIsland()
    {
        Transform island = Group("Central island");
        Material marble = Mat("White marble", Color.white);
        Material gold = Mat("Gold", Color.white);
        Vector3 centre = new(0f, 0f, -1.1f);
        Box("Island lower tier", island, centre + Vector3.up * .225f, new Vector3(3.0f, .45f, 3.0f), marble);
        Box("Island gold band", island, centre + Vector3.up * .40f, new Vector3(3.02f, .04f, 3.02f), gold, false);
        Box("Island upper tier", island, centre + Vector3.up * .70f, new Vector3(.9f, .50f, .9f), marble);
        Box("Island upper band", island, centre + Vector3.up * .90f, new Vector3(.92f, .04f, .92f), gold, false);

        Place("Golden Cat Idol", 2000, 40f, 3f, new Vector3(centre.x, .95f, centre.z),
            v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_LuckyCat.prefab", .42f, 180f));
        string[] ring = { "crown", "vase", "mask", "diamond", "bust", "egg", "necklace", "chalice" };
        int next = 0;
        foreach (float x in new[] { -1.22f, 0f, 1.22f })
            foreach (float z in new[] { -1.22f, 0f, 1.22f })
            {
                if (x == 0f && z == 0f) continue;
                PlaceKind(ring[next++ % ring.Length], new Vector3(centre.x + x, .45f, centre.z + z));
            }
    }

    static void BuildDisplayTables()
    {
        string[][] sets =
        {
            new[] { "urn-blue", "globe", "obelisk", "fossil", "lamp", "urn-red", "watch", "portrait" },
            new[] { "geode", "jadecat", "urn-jade", "chalice", "portrait", "egg", "vase", "obelisk" }
        };
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -3.9f : 3.9f;
            Transform table = Group(side == 0 ? "Display Table West" : "Display Table East");
            Material walnut = Mat("Walnut", Color.white);
            GameObject top = Box("Display table top", table, new Vector3(x, .68f, .3f), new Vector3(1.5f, .08f, 2.8f), walnut);
            top.AddComponent<HideHint>().label = "Under the Display Table";
            Box("Display table runner", table, new Vector3(x, .722f, .3f), new Vector3(.34f, .004f, 2.6f), Mat("Red carpet", Color.white), false);
            foreach (float dx in new[] { -.66f, .66f })
                foreach (float dz in new[] { -1.3f, 1.3f })
                    Box("Display table leg", table, new Vector3(x + dx, .32f, .3f + dz), new Vector3(.1f, .64f, .1f), walnut);

            int next = 0;
            foreach (float dz in new[] { -1.05f, -.35f, .35f, 1.05f })
                foreach (float dx in new[] { -.56f, .56f })
                    PlaceKind(sets[side][next++], new Vector3(x + dx, .72f, .3f + dz));
        }
    }

    static void BuildTieredGallery()
    {
        Transform tiers = Group("Tiered gallery");
        Material marble = Mat("White marble", Color.white);
        Material gold = Mat("Gold", Color.white);
        string[][] rows =
        {
            new[] { "urn-red", "guidebook", "bust", "mug", "urn-blue" },
            new[] { "fossil", "mask", "globe", "geode", "lamp" },
            new[] { "vase", "watch", "crown", "jadecat", "vase" }
        };
        for (int step = 0; step < 3; step++)
        {
            float height = .4f * (step + 1), z = 1.5f + step;
            Box($"Gallery step {step + 1}", tiers, new Vector3(0f, height * .5f, z), new Vector3(4.4f, height, 1.0f), marble);
            Box($"Gallery step {step + 1} trim", tiers, new Vector3(0f, height - .03f, z - .5f), new Vector3(4.42f, .04f, .02f), gold, false);
            for (int i = 0; i < 5; i++)
                PlaceKind(rows[step][i], new Vector3(-1.76f + .88f * i, height, z - .28f));
        }
    }

    static void BuildPlinths()
    {
        Transform plinths = Group("Plinths");
        Material marble = Mat("White marble", Color.white);
        Vector3[] centres = { new(-3.9f, 0f, -2.3f), new(3.9f, 0f, -2.3f), new(-3.3f, 0f, 3.3f), new(3.3f, 0f, 3.3f) };
        string[][] sets =
        {
            new[] { "egg", "urn-jade", "mug" },
            new[] { "chalice", "guidebook", "geode" },
            new[] { "obelisk", "diamond", "bust" },
            new[] { "necklace", "fossil", "mask" }
        };
        for (int i = 0; i < centres.Length; i++)
        {
            Box($"Plinth {i + 1}", plinths, centres[i] + Vector3.up * .2f, new Vector3(1.3f, .4f, 1.3f), marble);
            Box($"Plinth {i + 1} band", plinths, centres[i] + Vector3.up * .36f, new Vector3(1.32f, .03f, 1.32f), Mat("Gold", Color.white), false);
            Vector3[] offsets = { new(-.42f, .4f, -.42f), new(.42f, .4f, -.42f), new(0f, .4f, .42f) };
            for (int j = 0; j < 3; j++) PlaceKind(sets[i][j], centres[i] + offsets[j]);
        }
    }

    // ------------------------------------------------------------ hide spots

    static void BuildHideSpots()
    {
        Transform hiding = Group("Hide spots");
        Material crateWood = Mat("Crate wood", new Color(.72f, .53f, .30f), .15f);
        Material stone = Mat("Sarcophagus stone", new Color(.20f, .36f, .52f), .45f);
        Material gold = Mat("Gold", Color.white);
        OpenBox(hiding, "Shipping Crate", new Vector3(-4.9f, 0f, 3.4f), crateWood, crateWood, "Shipping Crate");
        OpenBox(hiding, "Sarcophagus", new Vector3(4.9f, 0f, 3.4f), stone, gold, "Open Sarcophagus");

        // Velvet curtain across the south-east corner: no collider, the cat slips behind it.
        Transform curtain = new GameObject("Velvet Curtain").transform;
        curtain.SetParent(hiding, false);
        Material velvet = Mat("Velvet", new Color(.45f, .08f, .16f), .1f);
        for (int fold = 0; fold < 6; fold++)
            Part(PrimitiveType.Cylinder, curtain, new Vector3(4.37f + fold * .21f, 1.1f, -3.32f), new Vector3(.22f, 1.1f, .12f), velvet);
        Part(PrimitiveType.Cylinder, curtain, new Vector3(4.9f, 2.24f, -3.32f), new Vector3(.05f, .68f, .05f), gold, new Vector3(0f, 0f, 90f));
        HideSpot spot = Trigger(hiding, "Hide Spot - Velvet Curtain", "Behind the Velvet Curtain", new Vector3(4.9f, .5f, -3.4f), new Vector3(1.1f, 1.0f, 1.1f));
        spot.SetAnchors(Anchor(spot.transform, "Inside", new Vector3(4.9f, .235f, -3.68f), 90f),
            Anchor(spot.transform, "Outside", new Vector3(4.9f, .235f, -2.95f), 0f));
    }

    // A five-sided box open towards -z, with a trigger at its mouth.
    static void OpenBox(Transform parent, string name, Vector3 floorCentre, Material sides, Material trim, string displayName)
    {
        Transform box = new GameObject(name).transform;
        box.SetParent(parent, false);
        const float inner = .96f, height = .78f, depth = 1.0f, wall = .05f;
        Box(name + " left", box, floorCentre + new Vector3(-(inner + wall) * .5f, height * .5f, 0f), new Vector3(wall, height, depth), sides);
        Box(name + " right", box, floorCentre + new Vector3((inner + wall) * .5f, height * .5f, 0f), new Vector3(wall, height, depth), sides);
        Box(name + " back", box, floorCentre + new Vector3(0f, height * .5f, (depth + wall) * .5f - wall), new Vector3(inner + 2f * wall, height, wall), sides);
        Box(name + " lid", box, floorCentre + new Vector3(0f, height + wall * .5f, 0f), new Vector3(inner + 2f * wall, wall, depth), sides);
        Box(name + " lid trim", box, floorCentre + new Vector3(0f, height + wall * .5f, -depth * .5f), new Vector3(inner + 2f * wall + .02f, wall + .02f, .04f), trim, false);
        HideSpot spot = Trigger(parent, "Hide Spot - " + name, displayName,
            floorCentre + new Vector3(0f, .4f, -depth * .5f - .1f), new Vector3(inner, .8f, .7f));
        spot.SetAnchors(Anchor(spot.transform, "Inside", floorCentre + new Vector3(0f, .235f, .02f), 180f),
            Anchor(spot.transform, "Outside", floorCentre + new Vector3(0f, .235f, -depth * .5f - .42f), 180f));
    }

    static HideSpot Trigger(Transform parent, string name, string displayName, Vector3 centre, Vector3 size)
    {
        GameObject spot = new GameObject(name);
        spot.transform.SetParent(parent, false);
        spot.transform.position = centre;
        BoxCollider trigger = spot.AddComponent<BoxCollider>();
        trigger.size = size;
        trigger.isTrigger = true;
        HideSpot hide = spot.AddComponent<HideSpot>();
        hide.Configure(displayName);
        return hide;
    }

    static Transform Anchor(Transform parent, string name, Vector3 position, float yaw)
    {
        Transform anchor = new GameObject(name).transform;
        anchor.SetParent(parent, false);
        anchor.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        return anchor;
    }

    static void BuildLighting()
    {
        Transform lighting = Group("Lighting");
        Light sun = new GameObject("Skylight").AddComponent<Light>();
        sun.transform.SetParent(lighting, false);
        sun.type = LightType.Directional;
        sun.color = new Color(1f, .95f, .86f);
        sun.intensity = 1f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .55f;
        sun.transform.rotation = Quaternion.Euler(68f, -24f, 0f);
        foreach (Vector3 spot in new[] { new Vector3(0f, 2.7f, -1.1f), new Vector3(-3.9f, 2.5f, .3f), new Vector3(3.9f, 2.5f, .3f), new Vector3(0f, 2.8f, 2.6f) })
        {
            Light lamp = new GameObject("Gallery lamp").AddComponent<Light>();
            lamp.transform.SetParent(lighting, false);
            lamp.transform.position = spot;
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .84f, .60f);
            lamp.intensity = 3f;
            lamp.range = 5.5f;
            lamp.shadows = LightShadows.None;
        }
    }

    // -------------------------------------------------------------- exhibits

    static void PlaceKind(string kind, Vector3 surface)
    {
        switch (kind)
        {
            case "vase": Place("Ming Vase", 1700, 30f, 2.2f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_FlowerVase.prefab", .36f)); break;
            case "globe": Place("Antique Globe", 900, 24f, 2f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_DesktopGlobe.prefab", .30f)); break;
            case "jadecat": Place("Jade Cat Figurine", 950, 22f, 1.8f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_LuckyCat.prefab", .24f, 180f)); break;
            case "lamp": Place("Stained Glass Lamp", 750, 26f, 1.8f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_TableLamp.prefab", .34f)); break;
            case "diamond": Place("Royal Diamond", 1800, 16f, 1f, surface, v => { Cushion(v); PrefabVisual(v, "Assets/Art/HiddenTreasures/Prefabs/Diamond.prefab", .11f, 0f, .05f, .14f); }); break;
            case "necklace": Place("Ruby Necklace", 1400, 14f, 1f, surface, v => { Cushion(v); PrefabVisual(v, "Assets/Art/HiddenTreasures/Prefabs/RubyNecklace.prefab", .07f, 0f, .05f, .15f); }); break;
            case "watch": Place("Golden Pocket Watch", 1100, 14f, 1f, surface, v => { Cushion(v); PrefabVisual(v, "Assets/Art/HiddenTreasures/Prefabs/GoldWatch.prefab", .07f, 0f, .05f, .14f); }); break;
            case "portrait": Place("Miniature Portrait", 500, 18f, 1.2f, surface, v => PrefabVisual(v, "Assets/Art/Props/CatLifestyle/CatPhotoFrame.prefab", .24f)); break;
            case "mug": Place("Souvenir Mug", 90, 13f, 1f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_Mug.prefab", .11f)); break;
            case "guidebook": Place("Guide Book Stack", 90, 12f, 1.2f, surface, v => PrefabVisual(v, "Assets/Models/Tripo/Prefabs/Tripo_BookStack.prefab", .15f)); break;
            case "urn-blue": Place("Blue Glazed Urn", 550, 26f, 2f, surface, v => Urn(v, new Color(.16f, .33f, .62f))); break;
            case "urn-red": Place("Terracotta Urn", 520, 26f, 2f, surface, v => Urn(v, new Color(.72f, .36f, .22f))); break;
            case "urn-jade": Place("Jade Urn", 640, 26f, 2f, surface, v => Urn(v, new Color(.28f, .60f, .45f))); break;
            case "bust": Place("Marble Bust", 1000, 30f, 2.6f, surface, Bust); break;
            case "egg": Place("Dinosaur Egg", 1200, 24f, 1.8f, surface, Egg); break;
            case "obelisk": Place("Mini Obelisk", 600, 22f, 1.8f, surface, Obelisk); break;
            case "crown": Place("Royal Crown", 1900, 20f, 1.4f, surface, Crown); break;
            case "fossil": Place("Ammonite Fossil", 650, 22f, 1.8f, surface, Fossil); break;
            case "chalice": Place("Golden Chalice", 800, 20f, 1.4f, surface, Chalice); break;
            case "mask": Place("Pharaoh Mask", 1500, 22f, 1.6f, surface, Mask); break;
            case "geode": Place("Amethyst Geode", 700, 24f, 2f, surface, Geode); break;
            default: throw new ArgumentException("Unknown exhibit kind " + kind);
        }
    }

    // Creates one knock-over exhibit whose base rests on the given surface point.
    static void Place(string itemName, int chaos, float noise, float weight, Vector3 surface, Action<Transform> buildVisual)
    {
        exhibitCount++;
        GameObject item = new GameObject($"{itemName} {exhibitCount:00}");
        item.transform.SetParent(exhibits, false);
        item.transform.position = surface + Vector3.up * .003f;
        buildVisual(item.transform);

        Renderer[] renderers = item.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer part in renderers) bounds.Encapsulate(part.bounds);
        BoxCollider box = item.AddComponent<BoxCollider>();
        box.center = bounds.center - item.transform.position;
        box.size = new Vector3(bounds.size.x * .92f, bounds.size.y, bounds.size.z * .92f);

        item.AddComponent<Rigidbody>();
        Valuable valuable = item.AddComponent<Valuable>();
        valuable.itemName = itemName;
        valuable.chaosValue = chaos;
        valuable.noise = noise;
        valuable.weight = weight;
        valuable.fragile = true;
    }

    // Instantiates a prop prefab as pure visuals, scaled to a height and
    // re-centred so its base sits on the item origin.
    static void PrefabVisual(Transform item, string path, float height, float yaw = 0f, float lift = 0f, float maxWidth = .3f)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!prefab) throw new InvalidOperationException("Missing prefab " + path);
        GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, item);
        PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        visual.name = prefab.name + " visual";
        foreach (MonoBehaviour script in visual.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(script);
        foreach (Joint joint in visual.GetComponentsInChildren<Joint>(true)) UnityEngine.Object.DestroyImmediate(joint);
        foreach (Rigidbody body in visual.GetComponentsInChildren<Rigidbody>(true)) UnityEngine.Object.DestroyImmediate(body);
        foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(collider);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

        Bounds bounds = VisualBounds(visual);
        visual.transform.localScale *= Mathf.Min(height / Mathf.Max(.001f, bounds.size.y),
            maxWidth / Mathf.Max(.001f, bounds.size.x, bounds.size.z));
        bounds = VisualBounds(visual);
        Vector3 basePoint = new(bounds.center.x, bounds.min.y, bounds.center.z);
        visual.transform.position += item.position + Vector3.up * lift - basePoint;
    }

    static Bounds VisualBounds(GameObject visual)
    {
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer part in renderers) bounds.Encapsulate(part.bounds);
        return bounds;
    }

    static void Cushion(Transform v) =>
        Part(PrimitiveType.Cube, v, new Vector3(0f, .025f, 0f), new Vector3(.19f, .05f, .19f), Mat("Velvet", Color.white));

    static void Urn(Transform v, Color glaze)
    {
        Material body = Mat($"Glaze {ColorUtility.ToHtmlStringRGB(glaze)}", glaze, .75f);
        Material gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .015f, 0f), new Vector3(.11f, .015f, .11f), body);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .14f, 0f), new Vector3(.21f, .24f, .21f), body);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .275f, 0f), new Vector3(.085f, .04f, .085f), body);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .32f, 0f), new Vector3(.12f, .008f, .12f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .14f, 0f), new Vector3(.214f, .012f, .214f), gold);
    }

    static void Bust(Transform v)
    {
        Material marble = Mat("White marble", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .03f, 0f), new Vector3(.17f, .06f, .15f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .13f, 0f), new Vector3(.21f, .17f, .13f), marble);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .215f, 0f), new Vector3(.06f, .03f, .06f), marble);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .30f, 0f), new Vector3(.13f, .15f, .14f), marble);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .29f, -.065f), new Vector3(.03f, .045f, .03f), marble);
    }

    static void Egg(Transform v)
    {
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .02f, 0f), new Vector3(.2f, .02f, .2f), Mat("Crate wood", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .15f, 0f), new Vector3(.17f, .25f, .17f), Mat("Egg shell", new Color(.86f, .80f, .64f), .35f));
        Material speckle = Mat("Egg speckle", new Color(.52f, .40f, .28f), .2f);
        Part(PrimitiveType.Sphere, v, new Vector3(.05f, .19f, -.058f), new Vector3(.035f, .04f, .02f), speckle);
        Part(PrimitiveType.Sphere, v, new Vector3(-.04f, .12f, -.072f), new Vector3(.03f, .03f, .02f), speckle);
    }

    static void Obelisk(Transform v)
    {
        Material stone = Mat("Sandstone", new Color(.80f, .68f, .46f), .2f);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .025f, 0f), new Vector3(.15f, .05f, .15f), stone);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .21f, 0f), new Vector3(.085f, .32f, .085f), stone);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .385f, 0f), new Vector3(.06f, .06f, .06f), Mat("Gold", Color.white), new Vector3(0f, 45f, 0f));
    }

    static void Crown(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Material ruby = Mat("Ruby", new Color(.80f, .06f, .16f), .9f);
        Cushion(v);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .09f, 0f), new Vector3(.15f, .04f, .15f), gold);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            Vector3 rim = new(Mathf.Cos(angle) * .068f, 0f, Mathf.Sin(angle) * .068f);
            Part(PrimitiveType.Cube, v, rim + Vector3.up * .15f, new Vector3(.022f, .05f, .022f), gold, new Vector3(0f, -i * 60f, 0f));
            Part(PrimitiveType.Sphere, v, rim + Vector3.up * .185f, Vector3.one * .028f, i % 2 == 0 ? ruby : gold);
        }
    }

    static void Fossil(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.2f, .04f, .1f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .15f, .01f), new Vector3(.22f, .22f, .04f), Mat("Sandstone", Color.white), new Vector3(-12f, 0f, 0f));
        Material shell = Mat("Fossil shell", new Color(.42f, .33f, .25f), .3f);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .15f, -.014f), new Vector3(.14f, .008f, .14f), shell, new Vector3(78f, 0f, 0f));
        Part(PrimitiveType.Cylinder, v, new Vector3(.012f, .155f, -.024f), new Vector3(.07f, .008f, .07f), Mat("Sandstone", Color.white), new Vector3(78f, 0f, 0f));
    }

    static void Chalice(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .012f, 0f), new Vector3(.11f, .012f, .11f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .085f, 0f), new Vector3(.03f, .065f, .03f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .19f, 0f), new Vector3(.14f, .15f, .14f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .245f, 0f), new Vector3(.13f, .012f, .13f), Mat("Ruby", Color.white));
    }

    static void Mask(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Material blue = Mat("Lapis", new Color(.10f, .22f, .58f), .7f);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.16f, .04f, .12f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .08f, .02f), new Vector3(.02f, .05f, .02f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .23f, .02f), new Vector3(.24f, .27f, .06f), blue);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .22f, -.005f), new Vector3(.15f, .2f, .08f), gold);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .10f, -.02f), new Vector3(.03f, .08f, .025f), blue);
    }

    static void Geode(Transform v)
    {
        Material rock = Mat("Geode rock", new Color(.36f, .33f, .32f), .1f);
        Material crystal = Mat("Amethyst", new Color(.58f, .30f, .82f), .95f);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .10f, 0f), new Vector3(.24f, .2f, .18f), rock);
        Part(PrimitiveType.Cube, v, new Vector3(-.04f, .19f, 0f), new Vector3(.06f, .12f, .06f), crystal, new Vector3(10f, 30f, 18f));
        Part(PrimitiveType.Cube, v, new Vector3(.04f, .185f, .01f), new Vector3(.05f, .1f, .05f), crystal, new Vector3(-12f, 10f, -20f));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .21f, -.02f), new Vector3(.045f, .13f, .045f), crystal, new Vector3(6f, 45f, 2f));
    }

    // --------------------------------------------------------------- helpers

    static Transform Group(string name)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(root, false);
        return group;
    }

    static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Material material, bool solid = true, Vector3? euler = null)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.position = centre;
        box.transform.localScale = size;
        if (euler.HasValue) box.transform.rotation = Quaternion.Euler(euler.Value);
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    static GameObject Cylinder(string name, Transform parent, Vector3 centre, float diameter, float height, Material material, bool solid)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.position = centre;
        cylinder.transform.localScale = new Vector3(diameter, height * .5f, diameter);
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(cylinder.GetComponent<Collider>());
        if (solid)
        {
            // A box keeps the cat from sliding up a rounded capsule cap.
            BoxCollider box = cylinder.AddComponent<BoxCollider>();
            box.size = new Vector3(.8f, 2f, .8f);
        }
        return cylinder;
    }

    // Collider-free visual primitive in the parent's local space.
    static GameObject Part(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localScale, Material material, Vector3? euler = null)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = material.name + " " + type;
        UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        if (euler.HasValue) part.transform.localRotation = Quaternion.Euler(euler.Value);
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    // Shared URP material asset; the colour arguments only apply on first creation.
    static Material Mat(string name, Color colour, float smoothness = .3f, float metallic = 0f)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;
        if (!AssetDatabase.IsValidFolder("Assets/Art/Museum")) AssetDatabase.CreateFolder("Assets/Art", "Museum");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Art/Museum", "Materials");
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        // The first lookup of a build defines the look, so a rebuild picks up palette edits.
        material.SetColor("_BaseColor", colour);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }
}
