using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds Assets/Pyramid.unity: level 3, the great chamber inside a pyramid.
// Sand covers the floor and pours in through the corbelled roof, a cat-headed
// sphinx fills the middle of the room, and a stepped dais climbs the north
// wall to the tomb doorway. The best relics sit on the sphinx's head, on a
// ruined colonnade and on a builders' scaffold.
// Chamber: x -6.9..6.9, z -5..5.7; the dais rises north of z = 3.
public static partial class MuseumLevelBuilder
{
    const string PyramidScenePath = "Assets/Pyramid.unity";
    const string MuralFolder = "Assets/Art/Pyramid/Murals";
    const float CourtWall = 4.2f, PyramidFront = 3f;
    // Tops of the three tiers of the dais.
    static readonly float[] CourseTops = { .8f, 1.6f, 2.4f };
    const float ChamberNorth = PyramidFront + 2.7f, VaultStep = .6f, VaultInset = .75f;
    const int VaultRings = 6;

    [MenuItem("Catastrophe/Build Pyramid Level")]
    public static void BuildPyramid()
    {
        materials.Clear();
        exhibitCount = 0;
        ArtFolder = "Assets/Art/Pyramid";
        courseTexture = null;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = new GameObject("Pyramid").transform;
        var level = root.gameObject.AddComponent<LevelInfo>();
        level.displayName = "Pyramid of Purr-amses";
        level.catSpawn = new Vector3(0f, .225f, -4.1f);
        level.catYaw = 0f;
        level.cameraYaw = 0f;
        level.cameraPitch = 18f;
        level.backdrop = new Color(.05f, .04f, .03f);
        level.markTreasuresOnMap = false;

        AssetDatabase.Refresh();
        DefineEgyptPalette();

        BuildCourt();
        BuildDais();
        exhibits = Group("Relics (knock these over)");
        BuildCourseRelics();
        BuildSphinx();
        BuildColonnade();
        BuildRestorerScaffold();
        BuildDigCamp();
        BuildCourtDecor();
        BuildChamberLight();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.40f, .33f, .25f);
        RenderSettings.fog = false;

        SaveLevel(scene, PyramidScenePath);
        Debug.Log($"Pyramid level built with {exhibitCount} relics.");
    }

    // ------------------------------------------------------------- palette

    static void DefineEgyptPalette()
    {
        Mat("Gold", new Color(.95f, .72f, .22f), .8f, .9f);
        Mat("Lapis", new Color(.10f, .22f, .58f), .7f);
        Mat("Turquoise", new Color(.08f, .56f, .58f), .55f);
        Mat("Carnelian", new Color(.72f, .20f, .10f), .45f);
        Mat("Velvet", new Color(.30f, .09f, .28f), .1f);
        Mat("Walnut", new Color(.36f, .22f, .12f), .35f);
        Mat("Crate wood", new Color(.72f, .53f, .30f), .15f);
        Mat("Sandstone", new Color(.84f, .70f, .47f), .15f);
        Mat("Basalt", new Color(.08f, .08f, .09f), .6f);
        Mat("Alabaster", new Color(.93f, .89f, .78f), .6f);
        Mat("Linen", new Color(.86f, .80f, .66f), .08f);
        Mat("Terracotta", new Color(.70f, .38f, .22f), .15f);
        Mat("Faience", new Color(.14f, .52f, .70f), .75f);
        Mat("Papyrus", new Color(.83f, .74f, .48f), .1f);
        Mat("Shadow", new Color(.04f, .03f, .03f), .05f);
        Mat("Scaffold steel", new Color(.45f, .47f, .50f), .6f, .7f);
    }

    static float BlockTone(int a, int b) => .86f + .22f * Hash(a, b);

    // One course of four weathered limestone blocks, tileable along u.
    static Texture2D CourseTexture() => Tex("Pyramid blocks", 512, 128, (u, v) =>
    {
        float bu = u * 4f;
        int block = Mathf.FloorToInt(bu);
        float local = bu - block;
        float joint = Mathf.Min(Mathf.Min(local, 1f - local) * 26f, Mathf.Min(v, 1f - v) * 9f);
        float weather = .90f + .16f * Noise(u * 22f, v * 7f) + .06f * Noise(u * 90f, v * 30f);
        float streak = 1f - .12f * Smooth(.55f, 1f, v) * Noise(u * 40f, 3f);
        Color c = new Color(.86f, .73f, .50f) * (BlockTone(block, 3) * weather * streak * Mathf.Lerp(.55f, 1f, Mathf.Clamp01(joint)));
        c.a = 1f;
        return c;
    });

    static Texture2D SandTexture() => Tex("Sand", 256, 256, (u, v) =>
    {
        // Wind ripples, tileable in v, over soft drifts and fine grain.
        float ripple = Mathf.Sin((v * 14f + Mathf.Sin(u * Mathf.PI * 2f) * .35f + Noise(u * 3f, v * 3f) * .6f) * Mathf.PI * 2f);
        float tone = .90f + .06f * ripple + .08f * Noise(u * 6f, v * 6f) + .07f * Noise(u * 90f, v * 90f);
        return new Color(.93f * tone, .80f * tone, .56f * tone, 1f);
    });

    // 1 where the hieroglyph of this kind covers the point; x and y run -1..1.
    static float Glyph(int kind, float x, float y)
    {
        if (Mathf.Abs(x) > 1f || Mathf.Abs(y) > 1f) return 0f;
        float d = Mathf.Sqrt(x * x + y * y);
        switch (kind)
        {
            case 0: return (d < .85f && d > .55f) || d < .2f ? 1f : 0f;                                   // sun disc
            case 1: return Mathf.Abs(x) < .13f || (y > .3f && Mathf.Abs(x) < .55f * (1f - y)) ? 1f : 0f;  // reed
            case 2:                                                                                         // water
                for (int line = -1; line <= 1; line++)
                    if (Mathf.Abs(y - line * .55f - .16f * Mathf.Sin(x * 9f)) < .11f) return 1f;
                return 0f;
            case 3:                                                                                         // eye
            {
                float e = Mathf.Sqrt(x * x + y * y / .25f);
                return (e < 1f && e > .68f) || d < .26f || (y < -.4f && y > -.9f && Mathf.Abs(x + .2f - (y + .4f) * .5f) < .1f) ? 1f : 0f;
            }
            case 4:                                                                                         // bird
            {
                float body = (x + .1f) * (x + .1f) / .36f + (y + .1f) * (y + .1f) / .14f;
                float head = Mathf.Sqrt((x - .42f) * (x - .42f) + (y - .42f) * (y - .42f));
                bool legs = y < -.4f && y > -.95f && (Mathf.Abs(x + .2f) < .07f || Mathf.Abs(x - .1f) < .07f);
                return body < 1f || head < .26f || legs ? 1f : 0f;
            }
            case 5:                                                                                         // ankh
            {
                float loop = Mathf.Sqrt(x * x / .5f + (y - .5f) * (y - .5f));
                return (loop < .45f && loop > .24f) || (Mathf.Abs(x) < .12f && y < .15f) || (Mathf.Abs(y - .02f) < .11f && Mathf.Abs(x) < .6f) ? 1f : 0f;
            }
            case 6:                                                                                         // cartouche
            {
                float box = Mathf.Max(Mathf.Abs(x) / .62f, Mathf.Abs(y) / .95f);
                return (box < 1f && box > .74f) || (Mathf.Abs(x) < .2f && Mathf.Abs(y) < .45f && Mathf.Abs(y) > .12f) ? 1f : 0f;
            }
            default: return Mathf.Abs(x) < .5f * (1f - y * y) && Mathf.Abs(x) > .08f ? 1f : 0f;             // feather
        }
    }

    static readonly Color[] GlyphInks =
    {
        new(.34f, .22f, .13f), new(.34f, .22f, .13f), new(.10f, .40f, .44f), new(.62f, .20f, .10f), new(.14f, .22f, .48f)
    };

    // Temple wall: plain dado, five registers of painted hieroglyphs, striped cornice.
    static Texture2D GlyphWallTexture() => Tex("Hieroglyph wall", 1024, 512, (u, v) =>
    {
        float stoneTone = .90f + .14f * Noise(u * 40f, v * 20f) + .05f * Noise(u * 160f, v * 80f);
        Color stone = new Color(.86f, .73f, .51f) * stoneTone;
        float rowPosition = v * 8f;
        int row = Mathf.FloorToInt(rowPosition);
        float lv = rowPosition - row;
        Color c = stone;
        if (row <= 1)
        {
            c = stone * .86f;
            if (row == 1 && lv > .72f) c = lv > .86f ? GlyphInks[2] : GlyphInks[3];
        }
        else if (row == 7)
        {
            int bar = Mathf.FloorToInt(u * 96f) % 4;
            c = lv < .14f ? new Color(.90f, .68f, .22f) : bar == 0 ? GlyphInks[3] : bar == 1 ? GlyphInks[2] : bar == 2 ? new Color(.90f, .76f, .40f) : GlyphInks[4];
            c *= .85f + .2f * Smooth(.1f, 1f, lv);
        }
        else
        {
            float columnPosition = u * 24f;
            int column = Mathf.FloorToInt(columnPosition);
            float lu = columnPosition - column;
            float mark = Glyph(Mathf.FloorToInt(Hash(column, row) * 8f) % 8, (lu - .5f) / .36f, (lv - .5f) / .36f);
            Color ink = GlyphInks[Mathf.FloorToInt(Hash(column + 13, row + 7) * GlyphInks.Length) % GlyphInks.Length];
            c = Color.Lerp(stone, ink, mark * .9f);
            if (lv < .05f) c = stone * .62f;
        }
        c.a = 1f;
        return c;
    });

    // A single column of deep-cut glyphs for obelisk shafts.
    static Texture2D GlyphColumnTexture() => Tex("Obelisk glyphs", 64, 512, (u, v) =>
    {
        float rowPosition = v * 9f;
        int row = Mathf.FloorToInt(rowPosition);
        float mark = Glyph(Mathf.FloorToInt(Hash(row, 5) * 8f) % 8, (u - .5f) / .34f, (rowPosition - row - .5f) / .38f);
        Color stone = new Color(.80f, .58f, .46f) * (.92f + .12f * Noise(u * 9f, v * 60f));
        Color c = Color.Lerp(stone, new Color(.33f, .20f, .14f), mark);
        if (Mathf.Min(u, 1f - u) < .06f) c = stone * .8f;
        c.a = 1f;
        return c;
    });

    // Blue-and-gold stripes of a royal headcloth.
    static Texture2D NemesTexture() => Tex("Nemes stripes", 64, 64, (u, v) =>
    {
        bool blue = Mathf.FloorToInt(v * 8f) % 2 == 0;
        Color c = blue ? new Color(.10f, .22f, .58f) : new Color(.95f, .72f, .22f);
        c.a = 1f;
        return c;
    });

    // ---------------------------------------------------------------- mesh

    // Unit square pyramid: base 1 x 1 on y = 0, apex at y = 1.
    static Mesh PyramidMesh()
    {
        EnsureFolder(ArtFolder + "/Meshes");
        string path = ArtFolder + "/Meshes/Pyramid.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh) return mesh;
        mesh = new Mesh { name = "Pyramid" };
        Vector3 apex = Vector3.up;
        Vector3[] corners = { new(-.5f, 0f, -.5f), new(.5f, 0f, -.5f), new(.5f, 0f, .5f), new(-.5f, 0f, .5f) };
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int side = 0; side < 4; side++)
        {
            // The -z face first, then round the apex; each wound clockwise from outside.
            Vector3 a = corners[side == 0 ? 0 : side == 1 ? 1 : side == 2 ? 2 : 3];
            Vector3 b = corners[side == 0 ? 1 : side == 1 ? 2 : side == 2 ? 3 : 0];
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(apex); vertices.Add(b);
            uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(.5f, 1f)); uv.Add(new Vector2(1f, 0f));
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
        int floor = vertices.Count;
        vertices.AddRange(corners);
        foreach (Vector3 corner in corners) uv.Add(new Vector2(corner.x + .5f, corner.z + .5f));
        triangles.AddRange(new[] { floor, floor + 1, floor + 2, floor, floor + 2, floor + 3 });
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Visual-only pyramid whose base centre sits at the given local point.
    static GameObject Pyr(string name, Transform parent, Vector3 localBase, Vector3 size, Material material, float yaw = 0f)
    {
        GameObject pyramid = new GameObject(name);
        pyramid.transform.SetParent(parent, false);
        pyramid.transform.localPosition = localBase;
        pyramid.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        pyramid.transform.localScale = size;
        pyramid.AddComponent<MeshFilter>().sharedMesh = PyramidMesh();
        pyramid.AddComponent<MeshRenderer>().sharedMaterial = material;
        return pyramid;
    }

    // --------------------------------------------------------------- court

    static List<Texture2D> LoadMurals()
    {
        var murals = new List<Texture2D>();
        var paths = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { MuralFolder }))
            paths.Add(AssetDatabase.GUIDToAssetPath(guid));
        paths.Sort(StringComparer.Ordinal);
        foreach (string path in paths) murals.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        return murals;
    }

    static Texture2D Mural(List<Texture2D> murals, string name) =>
        murals.Find(m => m.name == name) ?? (murals.Count > 0 ? murals[0] : null);

    // Painted panel set into a wall; local +z points into the court.
    static void MuralPanel(Transform parent, Vector3 centre, float yaw, float maxWidth, float maxHeight, Texture2D texture)
    {
        if (!texture) return;
        float aspect = Aspect(texture);
        float height = Mathf.Min(maxHeight, maxWidth / aspect), width = height * aspect;
        Transform panel = new GameObject("Mural - " + texture.name).transform;
        panel.SetParent(parent, false);
        panel.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
        Part(PrimitiveType.Cube, panel, new Vector3(0f, 0f, .01f), new Vector3(width + .26f, height + .26f, .02f), Mat("Carnelian", Color.white));
        Part(PrimitiveType.Cube, panel, new Vector3(0f, 0f, .016f), new Vector3(width + .16f, height + .16f, .02f), Mat("Gold", Color.white));
        Part(PrimitiveType.Cube, panel, new Vector3(0f, 0f, .022f), new Vector3(width + .08f, height + .08f, .02f), Mat("Lapis", Color.white));
        Part(PrimitiveType.Cube, panel, new Vector3(0f, 0f, .028f), new Vector3(CanvasFlip * width, height, .02f), CanvasMat(texture));
    }

    static void BuildCourt()
    {
        Transform court = Group("Chamber shell");
        Material sand = TexMat("Sand", Color.white, .04f, SandTexture(), new Vector2(7f, 6f));
        Box("Chamber Floor", court, new Vector3(0f, -.15f, .35f), new Vector3(14.6f, .3f, 11.5f), sand);

        Texture2D glyphs = GlyphWallTexture();
        Material sideWall = TexMat("Temple wall side", Color.white, .12f, glyphs, new Vector2(1.31f, 1f));
        Material endWall = TexMat("Temple wall end", Color.white, .12f, glyphs, new Vector2(1.71f, 1f));
        Material stone = Mat("Sandstone", Color.white), gold = Mat("Gold", Color.white);
        float length = ChamberNorth + 5.2f + .4f, centreZ = (ChamberNorth + .4f - 5.2f) * .5f;
        foreach (float x in new[] { -7.1f, 7.1f })
            NoShadow(Box("Chamber Wall", court, new Vector3(x, CourtWall * .5f, centreZ), new Vector3(.4f, CourtWall, length), sideWall));
        NoShadow(Box("Chamber Wall south", court, new Vector3(0f, CourtWall * .5f, -5.2f), new Vector3(14.6f, CourtWall, .4f), endWall));
        NoShadow(Box("Chamber Wall north", court, new Vector3(0f, CourtWall * .5f, ChamberNorth + .2f), new Vector3(14.6f, CourtWall, .4f), endWall));

        // Sealed gateway in the south wall: the way the cat came in.
        foreach (float x in new[] { -1.75f, 1.75f })
            Box("Pylon Wall", court, new Vector3(x, 1.5f, -5.1f), new Vector3(1.7f, 3.0f, .5f), sideWall);
        Box("Gate shadow", court, new Vector3(0f, 1.25f, -4.99f), new Vector3(1.8f, 2.5f, .03f), Mat("Shadow", Color.white), false);
        Box("Gate lintel", court, new Vector3(0f, 2.76f, -5.05f), new Vector3(5.3f, .5f, .6f), stone, false);
        Box("Gate lintel band", court, new Vector3(0f, 3.03f, -5.05f), new Vector3(5.4f, .06f, .66f), gold, false);
        WingedSun(court, new Vector3(0f, 2.76f, -4.74f), 0f, .6f);

        // Corbelled roof: each ring of blocks leans further in, as in a pyramid's
        // grand gallery, leaving a slot of daylight at the top.
        Transform vault = Group("Corbelled roof");
        float south = -5f, north = ChamberNorth, west = -6.9f, east = 6.9f;
        for (int ring = 1; ring <= VaultRings; ring++)
        {
            float y = CourtWall + VaultStep * (ring - .5f), inset = VaultInset * ring;
            Material block = CourseMaterial(ring % 2 == 0 ? 12f : 9f);
            NoShadow(Box("Roof course", vault, new Vector3(west + inset * .5f - .2f, y, centreZ), new Vector3(inset + .4f, VaultStep, length), block, false));
            NoShadow(Box("Roof course", vault, new Vector3(east - inset * .5f + .2f, y, centreZ), new Vector3(inset + .4f, VaultStep, length), block, false));
            NoShadow(Box("Roof course", vault, new Vector3(0f, y, south + inset * .5f - .2f), new Vector3(14.6f, VaultStep, inset + .4f), block, false));
            NoShadow(Box("Roof course", vault, new Vector3(0f, y, north - inset * .5f + .2f), new Vector3(14.6f, VaultStep, inset + .4f), block, false));
        }
        float top = CourtWall + VaultStep * VaultRings, reach = VaultInset * VaultRings;
        NoShadow(Box("Sky slot", vault, new Vector3(0f, top + .05f, (south + north) * .5f), new Vector3(east - west - reach * 2f + .2f, .1f, north - south - reach * 2f + .2f),
            Unlit("Daylight", new Color(1f, .96f, .82f)), false));

        Transform walls = Group("Wall paintings");
        List<Texture2D> murals = LoadMurals();
        MuralPanel(walls, new Vector3(-6.89f, 2.3f, -3.5f), 90f, 2.3f, 1.5f, Mural(murals, "Menna"));
        MuralPanel(walls, new Vector3(-6.89f, 2.3f, -.9f), 90f, 2.1f, 1.6f, Mural(murals, "Nefertari3"));
        MuralPanel(walls, new Vector3(-6.89f, 2.3f, 1.6f), 90f, 2.0f, 1.6f, Mural(murals, "Musicians"));
        MuralPanel(walls, new Vector3(-6.89f, 3.3f, 4.4f), 90f, 1.8f, 1.3f, Mural(murals, "OpeningMouth"));
        MuralPanel(walls, new Vector3(6.89f, 2.3f, -3.5f), -90f, 2.3f, 1.5f, Mural(murals, "Sennedjem"));
        MuralPanel(walls, new Vector3(6.89f, 2.3f, -.9f), -90f, 2.1f, 1.6f, Mural(murals, "Nefertari1"));
        MuralPanel(walls, new Vector3(6.89f, 2.3f, 1.6f), -90f, 2.0f, 1.6f, Mural(murals, "Nakht"));
        MuralPanel(walls, new Vector3(6.89f, 3.3f, 4.4f), -90f, 1.8f, 1.3f, Mural(murals, "Nefertari4"));
        MuralPanel(walls, new Vector3(-4.7f, 1.9f, -4.99f), 0f, 3.4f, 1.5f, Mural(murals, "Hunefer"));
        MuralPanel(walls, new Vector3(4.7f, 1.9f, -4.99f), 0f, 3.4f, 1.5f, Mural(murals, "WeighingAni"));
    }

    // Gold sun disc between turquoise wings, flat against a wall.
    static void WingedSun(Transform parent, Vector3 centre, float yaw, float diameter)
    {
        Transform sun = new GameObject("Winged sun").transform;
        sun.SetParent(parent, false);
        sun.SetPositionAndRotation(centre, Quaternion.Euler(0f, yaw, 0f));
        Part(PrimitiveType.Cylinder, sun, Vector3.zero, new Vector3(diameter, .02f, diameter), Mat("Gold", Color.white), new Vector3(90f, 0f, 0f));
        foreach (float side in new[] { -1f, 1f })
            for (int feather = 0; feather < 3; feather++)
            {
                float length = diameter * (1.7f - .35f * feather);
                Part(PrimitiveType.Cube, sun, new Vector3(side * (diameter * .5f + length * .5f), diameter * (.22f - .2f * feather), .005f),
                    new Vector3(length, diameter * .17f, .02f), Mat(feather == 1 ? "Carnelian" : "Turquoise", Color.white));
            }
    }

    static Texture2D courseTexture;

    static Material CourseMaterial(float width)
    {
        int tiles = Mathf.Max(1, Mathf.RoundToInt(width / 3.2f));
        string name = $"Pyramid course x{tiles}";
        if (materials.TryGetValue(name, out Material cached)) return cached;
        if (!courseTexture) courseTexture = CourseTexture();
        return TexMat(name, Color.white, .1f, courseTexture, new Vector2(tiles, 1f));
    }

    // Three tiers of giant blocks against the north wall, with the tomb doorway
    // opening off the second.
    static void BuildDais()
    {
        Transform pyramid = Group("Stepped dais");
        float below = 0f;
        for (int course = 0; course < CourseTops.Length; course++)
        {
            float top = CourseTops[course], y = (below + top) * .5f, height = top - below;
            float front = PyramidFront + .9f * course, depth = ChamberNorth - front, z = front + depth * .5f;
            string name = $"Dais tier {course + 1}";
            if (course == 2)
            {
                float piece = 6.9f - .65f;
                foreach (float side in new[] { -1f, 1f })
                    Box(name, pyramid, new Vector3(side * (.65f + piece * .5f), y, z), new Vector3(piece, height, depth), CourseMaterial(piece));
            }
            else Box(name, pyramid, new Vector3(0f, y, z), new Vector3(13.8f, height, depth), CourseMaterial(13.8f));
            below = top;
        }

        // Tomb doorway: a dark slot in the third tier under a painted lintel.
        float mouth = PyramidFront + 1.8f;
        Material gold = Mat("Gold", Color.white), stone = Mat("Sandstone", Color.white);
        Box("Tomb lintel", pyramid, new Vector3(0f, 2.475f, mouth + .45f), new Vector3(1.7f, .15f, .9f), stone);
        Box("Tomb lintel band", pyramid, new Vector3(0f, 2.475f, mouth - .012f), new Vector3(1.74f, .17f, .03f), gold, false);
        Box("Tomb shadow", pyramid, new Vector3(0f, 2.0f, ChamberNorth - .02f), new Vector3(1.3f, .8f, .03f), Mat("Shadow", Color.white), false);
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Tomb jamb", pyramid, new Vector3(side * .71f, 2.0f, mouth - .012f), new Vector3(.12f, .8f, .03f), Mat("Turquoise", Color.white), false);
            Box("Tomb jamb", pyramid, new Vector3(side * .83f, 2.0f, mouth - .012f), new Vector3(.06f, .8f, .03f), Mat("Carnelian", Color.white), false);
        }
        WingedSun(pyramid, new Vector3(0f, 3.3f, ChamberNorth - .02f), 0f, .8f);
        Transform hiding = Group("Hide spots");
        HideSpot tomb = Trigger(hiding, "Hide Spot - Tomb Doorway", "Tomb Doorway", new Vector3(0f, 2.0f, mouth - .1f), new Vector3(1.2f, .78f, .8f));
        tomb.SetAnchors(Anchor(tomb.transform, "Inside", new Vector3(0f, 1.835f, mouth + .5f), 180f),
            Anchor(tomb.transform, "Outside", new Vector3(0f, 1.835f, mouth - .5f), 180f));

        // Fire bowls either side of the approach.
        foreach (float x in new[] { -1.5f, 1.5f }) Brazier(pyramid, new Vector3(x, CourseTops[0], PyramidFront + .45f));
    }

    static void Brazier(Transform parent, Vector3 foot)
    {
        Transform brazier = new GameObject("Brazier").transform;
        brazier.SetParent(parent, false);
        brazier.position = foot;
        Material gold = Mat("Gold", Color.white);
        for (int leg = 0; leg < 3; leg++)
        {
            float angle = leg * Mathf.PI * 2f / 3f;
            Limb(brazier, new Vector3(Mathf.Cos(angle) * .18f, 0f, Mathf.Sin(angle) * .18f), new Vector3(Mathf.Cos(angle) * .06f, .52f, Mathf.Sin(angle) * .06f), .035f, gold);
        }
        Part(PrimitiveType.Sphere, brazier, new Vector3(0f, .56f, 0f), new Vector3(.42f, .2f, .42f), gold);
        Part(PrimitiveType.Sphere, brazier, new Vector3(0f, .72f, 0f), new Vector3(.24f, .34f, .24f), Unlit("Flame", new Color(1f, .55f, .12f)));
        Part(PrimitiveType.Sphere, brazier, new Vector3(.02f, .68f, -.01f), new Vector3(.15f, .22f, .15f), Unlit("Flame core", new Color(1f, .90f, .45f)));
        BoxCollider solid = brazier.gameObject.AddComponent<BoxCollider>();
        solid.center = new Vector3(0f, .33f, 0f);
        solid.size = new Vector3(.3f, .66f, .3f);
        Light glow = new GameObject("Brazier glow").AddComponent<Light>();
        glow.transform.SetParent(brazier, false);
        glow.transform.localPosition = new Vector3(0f, .9f, -.2f);
        glow.type = LightType.Point;
        glow.color = new Color(1f, .62f, .25f);
        glow.intensity = 2.2f;
        glow.range = 3.5f;
        glow.shadows = LightShadows.None;
    }

    // Souvenirs on the first course, better pieces on the second, prizes on the third.
    static void BuildCourseRelics()
    {
        float z = PyramidFront + .3f;
        string[] low = { "canopic-0", "pot", "obelisk", "papyrus", "urn", "canopic-1", "pot", "canopic-2" };
        float[] lowX = { -5.6f, -4.5f, -3.4f, -2.4f, 2.4f, 3.4f, 4.5f, 5.6f };
        for (int i = 0; i < low.Length; i++) PlaceRelic(low[i], new Vector3(lowX[i], CourseTops[0], z));
        string[] middle = { "ushabti", "anubis", "mummy", "ankh", "urn", "canopic-3" };
        float[] middleX = { -5.2f, -3.6f, -2.0f, 2.0f, 3.6f, 5.2f };
        for (int i = 0; i < middle.Length; i++) PlaceRelic(middle[i], new Vector3(middleX[i], CourseTops[1], z + .9f));
        string[] high = { "scarab", "mask", "eye", "necklace" };
        float[] highX = { -4.6f, -2.6f, 2.6f, 4.6f };
        for (int i = 0; i < high.Length; i++) PlaceRelic(high[i], new Vector3(highX[i], CourseTops[2], z + 1.8f));
    }

    // -------------------------------------------------------------- sphinx

    // Cat-headed sphinx facing the gate: plinth 0.3, paws 0.55, back 1.4, head 2.2.
    static void BuildSphinx()
    {
        Transform sphinx = Group("Cat sphinx");
        Material stone = Mat("Sandstone", Color.white), gold = Mat("Gold", Color.white), lapis = Mat("Lapis", Color.white);
        Material nemes = TexMat("Nemes cloth", Color.white, .4f, NemesTexture(), new Vector2(1f, 1.5f));
        Vector3 c = new(0f, 0f, -.6f);
        Box("Sphinx plinth", sphinx, c + new Vector3(0f, .15f, 0f), new Vector3(1.9f, .3f, 4.0f), CourseMaterial(4f));
        Box("Sphinx body", sphinx, c + new Vector3(0f, .85f, .75f), new Vector3(1.1f, 1.1f, 2.3f), stone);
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Sphinx paw", sphinx, c + new Vector3(side * .37f, .425f, -1.15f), new Vector3(.34f, .25f, 1.5f), stone);
            Part(PrimitiveType.Sphere, sphinx, c + new Vector3(side * .37f, .44f, -1.9f), new Vector3(.36f, .26f, .3f), stone);
            Part(PrimitiveType.Sphere, sphinx, c + new Vector3(side * .52f, .74f, 1.25f), new Vector3(.5f, .95f, 1.2f), stone);
            Part(PrimitiveType.Cube, sphinx, c + new Vector3(side * .53f, 1.62f, -.78f), new Vector3(.16f, 1.2f, .62f), nemes);
            Part(PrimitiveType.Sphere, sphinx, c + new Vector3(side * .2f, 1.98f, -1.26f), new Vector3(.17f, .12f, .06f), Mat("Turquoise", Color.white));
            Part(PrimitiveType.Sphere, sphinx, c + new Vector3(side * .2f, 1.98f, -1.28f), new Vector3(.05f, .10f, .04f), Mat("Basalt", Color.white));
            Pyr("Sphinx ear", sphinx, c + new Vector3(side * .31f, 2.2f, -.52f), new Vector3(.26f, .30f, .16f), stone);
            for (int whisker = -1; whisker <= 1; whisker++)
                Limb(sphinx, c + new Vector3(side * .16f, 1.72f, -1.30f), c + new Vector3(side * .46f, 1.72f + whisker * .06f, -1.27f), .014f, gold);
        }
        Box("Sphinx chest", sphinx, c + new Vector3(0f, .95f, -.55f), new Vector3(.9f, .9f, .5f), stone);
        Box("Sphinx head", sphinx, c + new Vector3(0f, 1.8f, -.8f), new Vector3(.9f, .8f, .9f), stone);
        Part(PrimitiveType.Cube, sphinx, c + new Vector3(0f, 2.12f, -.8f), new Vector3(.94f, .14f, .94f), nemes);
        Part(PrimitiveType.Sphere, sphinx, c + new Vector3(0f, 1.74f, -1.24f), new Vector3(.46f, .34f, .2f), stone);
        Part(PrimitiveType.Sphere, sphinx, c + new Vector3(0f, 1.83f, -1.33f), new Vector3(.10f, .07f, .06f), Mat("Carnelian", Color.white));
        Part(PrimitiveType.Cube, sphinx, c + new Vector3(0f, 1.36f, -.82f), new Vector3(.7f, .1f, .5f), gold);
        Part(PrimitiveType.Sphere, sphinx, c + new Vector3(0f, 1.26f, -.82f), new Vector3(.16f, .16f, .06f), lapis);
        Limb(sphinx, c + new Vector3(.6f, .4f, 1.7f), c + new Vector3(.75f, .36f, .5f), .12f, stone);

        PlaceRelic("pot", c + new Vector3(-.75f, .3f, -1.75f));
        PlaceRelic("pot", c + new Vector3(.75f, .3f, -1.75f));
        PlaceRelic("canopic-1", c + new Vector3(-.37f, .55f, -1.55f));
        PlaceRelic("canopic-2", c + new Vector3(.37f, .55f, -1.55f));
        PlaceRelic("ankh", c + new Vector3(-.28f, 1.4f, .5f));
        PlaceRelic("mummy", c + new Vector3(.28f, 1.4f, 1.05f));
        PlaceRelic("scarab", c + new Vector3(-.28f, 1.4f, 1.6f));
        PlaceRelic("bastet", c + new Vector3(0f, 2.2f, -1.02f));
    }

    // Broken drums of rising height lead up to an architrave on two standing columns.
    static void BuildColonnade()
    {
        Transform colonnade = Group("Ruined colonnade");
        Material stone = Mat("Sandstone", Color.white), band = Mat("Carnelian", Color.white), blue = Mat("Turquoise", Color.white), gold = Mat("Gold", Color.white);
        const float x = -5.6f;
        float[] heights = { .6f, 1.25f, 1.9f };
        for (int i = 0; i < heights.Length; i++)
        {
            Vector3 foot = new(x, 0f, -3.6f + 1.1f * i);
            Cylinder($"Broken column {i + 1}", colonnade, foot + Vector3.up * heights[i] * .5f, 1.0f, heights[i], stone, true);
            Cylinder("Column band", colonnade, foot + Vector3.up * (heights[i] - .1f), 1.02f, .06f, i % 2 == 0 ? band : blue, false);
            Cylinder("Column foot", colonnade, foot + Vector3.up * .05f, 1.12f, .1f, stone, false);
        }
        foreach (float z in new[] { -.2f, 2.0f })
        {
            Vector3 foot = new(x, 0f, z);
            Cylinder("Standing column", colonnade, foot + Vector3.up * 1.0f, .8f, 2.0f, stone, true);
            Cylinder("Column foot", colonnade, foot + Vector3.up * .05f, .95f, .1f, stone, false);
            Cylinder("Lotus capital", colonnade, foot + Vector3.up * 2.1f, 1.0f, .22f, blue, false);
            Cylinder("Lotus ring", colonnade, foot + Vector3.up * 1.97f, .86f, .05f, gold, false);
            Cylinder("Lotus band", colonnade, foot + Vector3.up * 2.2f, 1.04f, .05f, band, false);
        }
        Box("Architrave", colonnade, new Vector3(x, 2.4f, .9f), new Vector3(1.0f, .3f, 3.2f), CourseMaterial(3.2f));
        Box("Architrave band", colonnade, new Vector3(x + .5f, 2.4f, .9f), new Vector3(.02f, .12f, 3.0f), gold, false);
        PlaceRelic("papyrus", new Vector3(x - .2f, 1.25f, -2.6f));
        PlaceRelic("mask", new Vector3(x + .2f, 2.55f, .3f));
        PlaceRelic("diamond", new Vector3(x + .2f, 2.55f, 1.1f));
        PlaceRelic("capstone", new Vector3(x + .2f, 2.55f, 1.9f));
    }

    // Three plank decks against the east wall, where a mural is being restored.
    static void BuildRestorerScaffold()
    {
        Transform scaffold = Group("Builders' scaffold");
        Material steel = Mat("Scaffold steel", Color.white), plank = Mat("Crate wood", Color.white);
        Vector3[] decks = { new(6.2f, 1.0f, -3.0f), new(6.2f, 1.9f, -1.6f), new(6.2f, 2.55f, -.2f) };
        foreach (Vector3 deck in decks)
        {
            Box("Scaffold deck", scaffold, deck + Vector3.down * .04f, new Vector3(1.3f, .08f, 1.1f), plank);
            foreach (float dx in new[] { -.6f, .6f })
                foreach (float dz in new[] { -.5f, .5f })
                    Box("Scaffold pole", scaffold, new Vector3(deck.x + dx, (deck.y + .5f) * .5f, deck.z + dz), new Vector3(.05f, deck.y + .5f, .05f), steel, false);
            Box("Scaffold rail", scaffold, deck + new Vector3(.6f, .46f, 0f), new Vector3(.04f, .04f, 1.05f), steel, false);
        }
        PlaceRelic("notebook", new Vector3(5.9f, 1.0f, -3.25f));
        PlaceRelic("ushabti", new Vector3(5.9f, 1.9f, -1.85f));
        PlaceRelic("eye", new Vector3(5.9f, 2.55f, -.45f));
        PlaceRelic("necklace", new Vector3(5.9f, 2.55f, .05f));
    }

    // Archaeologists' corner: a table to hide under, a sarcophagus and a crate.
    static void BuildDigCamp()
    {
        Transform table = Group("Offering Table");
        Material wood = Mat("Crate wood", Color.white);
        Vector3 centre = new(-3.3f, 0f, -1.4f);
        GameObject top = Box("Offering table top", table, centre + Vector3.up * .68f, new Vector3(1.5f, .08f, 2.4f), wood);
        top.AddComponent<HideHint>().label = "Under the Offering Table";
        Box("Offering table cloth", table, centre + Vector3.up * .722f, new Vector3(1.3f, .004f, .7f), Mat("Linen", Color.white), false);
        foreach (float dx in new[] { -.66f, .66f })
            foreach (float dz in new[] { -1.1f, 1.1f })
                Box("Offering table leg", table, centre + new Vector3(dx, .32f, dz), new Vector3(.1f, .64f, .1f), wood);
        string[] finds = { "pot", "notebook", "ushabti", "mug", "lantern", "papyrus", "urn", "obelisk" };
        int next = 0;
        foreach (float dz in new[] { -.9f, -.3f, .3f, .9f })
            foreach (float dx in new[] { -.5f, .5f })
                PlaceRelic(finds[next++], centre + new Vector3(dx, .72f, dz));

        Transform hiding = Group("Court hide spots");
        Material granite = Mat("Sarcophagus granite", new Color(.34f, .22f, .20f), .5f), gold = Mat("Gold", Color.white);
        OpenBox(hiding, "Sarcophagus", new Vector3(3.3f, 0f, -.6f), granite, gold, "Open Sarcophagus");
        Part(PrimitiveType.Sphere, hiding, new Vector3(3.3f, .84f, -.85f), new Vector3(.3f, .08f, .34f), gold);
        Part(PrimitiveType.Cube, hiding, new Vector3(3.3f, .835f, -.3f), new Vector3(.5f, .012f, .6f), Mat("Lapis", Color.white));
        OpenBox(hiding, "Cedar Chest", new Vector3(6.3f, 0f, 2.3f), wood, wood, "Cedar Chest");

        // Offering stands by the gate, one relic each.
        Transform stands = Group("Offering stands");
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 foot = new(side * 2.7f, 0f, -3.6f);
            Box("Offering stand", stands, foot + Vector3.up * .45f, new Vector3(.7f, .9f, .7f), Mat("Sandstone", Color.white));
            Box("Offering stand band", stands, foot + Vector3.up * .84f, new Vector3(.72f, .06f, .72f), Mat(side < 0f ? "Turquoise" : "Carnelian", Color.white), false);
            PlaceRelic(side < 0f ? "canopic-3" : "canopic-0", foot + new Vector3(0f, .9f, .12f));
        }
    }

    // ---------------------------------------------------------------- decor

    static void BuildCourtDecor()
    {
        Transform decor = Group("Court decor");
        Material glyphs = TexMat("Obelisk stone", Color.white, .35f, GlyphColumnTexture());
        Material gold = Mat("Gold", Color.white), stone = Mat("Sandstone", Color.white);
        foreach (float x in new[] { -3.5f, 3.5f })
        {
            Vector3 foot = new(x, 0f, 2.1f);
            Box("Obelisk base", decor, foot + Vector3.up * .2f, new Vector3(.9f, .4f, .9f), stone);
            Box("Obelisk", decor, foot + Vector3.up * 2.7f, new Vector3(.5f, 4.6f, .5f), glyphs);
            Pyr("Obelisk tip", decor, foot + Vector3.up * 5.0f, new Vector3(.5f, .55f, .5f), gold);
        }
        foreach (float x in new[] { -1.9f, 1.9f })
        {
            Transform guardian = new GameObject("Statue - Sand Cat").transform;
            guardian.SetParent(decor, false);
            guardian.position = new Vector3(x, 0f, 2.2f);
            Part(PrimitiveType.Cube, guardian, new Vector3(0f, .25f, 0f), new Vector3(.6f, .5f, 1.2f), CourseMaterial(1.3f));
            Part(PrimitiveType.Cube, guardian, new Vector3(0f, .48f, 0f), new Vector3(.63f, .05f, 1.23f), gold);
            Transform body = new GameObject("Figure").transform;
            body.SetParent(guardian, false);
            body.localPosition = new Vector3(0f, .5f, .08f);
            BastetFigure(body, Mat("Sandstone", Color.white));
            BoxCollider solid = guardian.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, .95f, 0f);
            solid.size = new Vector3(.6f, 1.9f, 1.2f);
        }

        // Sand: streams falling from cracks in the roof onto cones in the corners,
        // low drifts against the walls, and jars half buried in them.
        Material sand = Mat("Sand", Color.white), falling = Unlit("Falling sand", new Color(.93f, .80f, .56f));
        foreach (Vector3 spot in new[] { new Vector3(-6.2f, 0f, -4.3f), new Vector3(6.2f, 0f, -4.3f), new Vector3(-6.25f, 0f, 2.7f), new Vector3(4.6f, 0f, 2.55f) })
        {
            NoShadow(Pyr("Sand cone", decor, spot, new Vector3(1.3f, .62f, 1.3f), sand, 45f));
            NoShadow(Pyr("Sand cone", decor, spot, new Vector3(1.05f, .66f, 1.05f), sand));
            float roof = CourtWall + VaultStep * .5f;
            NoShadow(Cylinder("Falling sand", decor, spot + Vector3.up * (roof * .5f + .3f), .05f, roof - .6f, falling, false));
            NoShadow(Part(PrimitiveType.Sphere, decor, spot + Vector3.up * .64f, new Vector3(.22f, .12f, .22f), falling));
        }
        Vector3[] drifts =
        {
            new(-4.6f, 0f, -4.5f), new(4.4f, 0f, -4.5f), new(6.3f, 0f, 1.0f), new(-1.9f, 0f, -4.6f), new(2.2f, 0f, 1.2f),
            new(-4.4f, 0f, 2.6f), new(1.9f, 0f, -4.6f), new(-6.4f, 0f, -.9f), new(5.0f, 0f, -4.0f)
        };
        for (int i = 0; i < drifts.Length; i++)
            NoShadow(Part(PrimitiveType.Sphere, decor, drifts[i], new Vector3(2.0f + .5f * Hash(i, 3), .22f + .1f * Hash(i, 5), 1.3f + .5f * Hash(i, 7)), sand,
                new Vector3(0f, 160f * Hash(i, 11), 0f)));
        Material clay = Mat("Terracotta", Color.white);
        foreach (Vector3 jar in new[] { new Vector3(-4.9f, .02f, -4.55f), new Vector3(4.2f, .0f, -4.6f), new Vector3(6.45f, .03f, 1.2f), new Vector3(-4.6f, .01f, 2.65f) })
        {
            Part(PrimitiveType.Sphere, decor, jar + Vector3.up * .12f, new Vector3(.36f, .40f, .36f), clay, new Vector3(18f, jar.x * 40f, 12f));
            Part(PrimitiveType.Cylinder, decor, jar + new Vector3(.05f, .33f, .03f), new Vector3(.16f, .05f, .16f), clay, new Vector3(18f, jar.x * 40f, 12f));
        }
    }

    // No sun in here: a soft warm fill, the shaft from the sky slot on the
    // sphinx, and torches along the walls.
    static void BuildChamberLight()
    {
        Transform lighting = Group("Lighting");
        Light fill = new GameObject("Chamber fill").AddComponent<Light>();
        fill.transform.SetParent(lighting, false);
        fill.type = LightType.Directional;
        fill.color = new Color(1f, .86f, .64f);
        fill.intensity = .75f;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(58f, 14f, 0f);

        Light shaft = new GameObject("Sky shaft").AddComponent<Light>();
        shaft.transform.SetParent(lighting, false);
        shaft.transform.SetPositionAndRotation(new Vector3(0f, 7.6f, -.3f), Quaternion.Euler(90f, 0f, 0f));
        shaft.type = LightType.Spot;
        shaft.color = new Color(1f, .95f, .80f);
        shaft.intensity = 60f;
        shaft.range = 10f;
        shaft.spotAngle = 52f;
        shaft.innerSpotAngle = 30f;
        shaft.shadows = LightShadows.Soft;

        Material gold = Mat("Gold", Color.white);
        (Vector3 at, Vector3 into)[] torches =
        {
            (new Vector3(-6.85f, 3.3f, -2.2f), Vector3.right), (new Vector3(-6.85f, 3.3f, .35f), Vector3.right), (new Vector3(-6.85f, 3.3f, 3.0f), Vector3.right),
            (new Vector3(6.85f, 3.3f, -2.2f), Vector3.left), (new Vector3(6.85f, 3.3f, .35f), Vector3.left), (new Vector3(6.85f, 3.3f, 3.0f), Vector3.left),
            (new Vector3(-2.95f, 3.3f, -4.95f), Vector3.forward), (new Vector3(2.95f, 3.3f, -4.95f), Vector3.forward)
        };
        foreach (var torch in torches)
        {
            Vector3 head = torch.at + torch.into * .22f;
            Limb(lighting, torch.at + Vector3.down * .3f, head, .05f, gold);
            Part(PrimitiveType.Sphere, lighting, head + Vector3.up * .04f, new Vector3(.16f, .10f, .16f), gold);
            Part(PrimitiveType.Sphere, lighting, head + Vector3.up * .17f, new Vector3(.13f, .24f, .13f), Unlit("Flame", new Color(1f, .55f, .12f)));
            Light glow = new GameObject("Torch glow").AddComponent<Light>();
            glow.transform.SetParent(lighting, false);
            glow.transform.position = head + torch.into * .25f + Vector3.up * .15f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, .64f, .28f);
            glow.intensity = 5f;
            glow.range = 6f;
            glow.shadows = LightShadows.None;
        }
    }

    // --------------------------------------------------------------- relics

    static readonly Color[] CanopicLids =
    {
        new(.80f, .62f, .30f), new(.16f, .16f, .17f), new(.30f, .50f, .30f), new(.60f, .30f, .20f)
    };

    static void PlaceRelic(string kind, Vector3 surface)
    {
        Material basalt = Mat("Basalt", Color.white);
        if (kind.StartsWith("canopic-"))
        {
            Color lid = CanopicLids[int.Parse(kind.Substring(8)) % CanopicLids.Length];
            Place("Canopic Jar", 450, 26f, 2f, surface, v => Canopic(v, lid));
            return;
        }
        switch (kind)
        {
            case "bastet": Place("Bastet Idol", 2000, 30f, 2.6f, surface, v => Miniature(v, BastetFigure, basalt, .40f)); break;
            case "capstone": Place("Golden Capstone", 1900, 28f, 2.6f, surface, Capstone); break;
            case "mask": Place("Golden Pharaoh Mask", 1800, 22f, 1.6f, surface, Mask); break;
            case "diamond": Place("Lapis Heart Scarab", 1800, 16f, 1f, surface, HeartScarab); break;
            case "scarab": Place("Golden Scarab", 1500, 16f, 1f, surface, Scarab); break;
            case "necklace": Place("Pharaoh's Broad Collar", 1400, 14f, 1f, surface, BroadCollar); break;
            case "eye": Place("Eye of Horus Amulet", 1300, 14f, 1f, surface, EyeAmulet); break;
            case "ankh": Place("Golden Ankh", 1200, 20f, 1.4f, surface, Ankh); break;
            case "mummy": Place("Cat Mummy", 1000, 20f, 1.6f, surface, CatMummy); break;
            case "anubis": Place("Sandstone Cat Figurine", 900, 24f, 2f, surface, v => Miniature(v, BastetFigure, Mat("Sandstone", Color.white), .30f)); break;
            case "ushabti": Place("Ushabti Figurine", 450, 18f, 1.2f, surface, Ushabti); break;
            case "urn": Place("Alabaster Urn", 450, 26f, 2f, surface, v => Urn(v, new Color(.93f, .89f, .78f))); break;
            case "obelisk": Place("Mini Obelisk", 400, 22f, 1.8f, surface, Obelisk); break;
            case "papyrus": Place("Papyrus Scroll", 350, 12f, 1f, surface, PapyrusScroll); break;
            case "lantern": Place("Alabaster Oil Lamp", 300, 26f, 1.8f, surface, OilLamp); break;
            case "pot": Place("Clay Pot", 150, 24f, 1.8f, surface, ClayPot); break;
            case "mug": Place("Faience Cup", 90, 13f, 1f, surface, FaienceCup); break;
            case "notebook": Place("Senet Board", 90, 12f, 1.2f, surface, SenetBoard); break;
            default: throw new ArgumentException("Unknown relic kind " + kind);
        }
    }

    // Winged heart scarab in lapis on a gold mount.
    static void HeartScarab(Transform v)
    {
        Material gold = Mat("Gold", Color.white), lapis = Mat("Lapis", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.22f, .04f, .16f), Mat("Basalt", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .045f, 0f), new Vector3(.20f, .012f, .14f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .085f, .01f), new Vector3(.10f, .07f, .14f), lapis);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .082f, -.07f), new Vector3(.06f, .05f, .05f), lapis);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .118f, .01f), new Vector3(.006f, .006f, .12f), gold);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cube, v, new Vector3(side * .075f, .06f, .0f), new Vector3(.05f, .012f, .11f), Mat("Turquoise", Color.white), new Vector3(0f, side * 18f, 0f));
    }

    // Wesekh collar: bands of gold, turquoise and carnelian beads on a linen stand.
    static void BroadCollar(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.24f, .04f, .22f), Mat("Linen", Color.white));
        string[] bands = { "Gold", "Turquoise", "Carnelian", "Gold", "Lapis", "Gold" };
        for (int i = 0; i < bands.Length; i++)
            Part(PrimitiveType.Cylinder, v, new Vector3(0f, .044f + .005f * i, .01f), new Vector3(.20f - .026f * i, .004f, .19f - .026f * i), Mat(bands[i], Color.white));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .076f, .01f), new Vector3(.055f, .004f, .05f), Mat("Linen", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .06f, -.095f), new Vector3(.03f, .02f, .03f), Mat("Gold", Color.white));
    }

    // Shallow alabaster lamp with a floating wick.
    static void OilLamp(Transform v)
    {
        Material alabaster = Mat("Alabaster", new Color(.93f, .89f, .78f), .6f);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .03f, 0f), new Vector3(.10f, .03f, .10f), alabaster);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .10f, 0f), new Vector3(.045f, .05f, .045f), alabaster);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .19f, 0f), new Vector3(.22f, .12f, .22f), alabaster);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .235f, 0f), new Vector3(.17f, .006f, .17f), Mat("Gold", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .275f, 0f), new Vector3(.04f, .08f, .04f), Unlit("Flame", new Color(1f, .55f, .12f)));
    }

    // Blue-glazed lotus cup.
    static void FaienceCup(Transform v)
    {
        Material glaze = Mat("Turquoise", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .008f, 0f), new Vector3(.06f, .008f, .06f), glaze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .03f, 0f), new Vector3(.025f, .02f, .025f), glaze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .08f, 0f), new Vector3(.075f, .035f, .075f), glaze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .112f, 0f), new Vector3(.085f, .005f, .085f), Mat("Lapis", Color.white));
    }

    // Senet: the board game buried with the pharaohs, pawns still on it.
    static void SenetBoard(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .03f, 0f), new Vector3(.34f, .06f, .12f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .062f, 0f), new Vector3(.31f, .006f, .10f), Mat("Linen", Color.white));
        for (int i = 1; i < 10; i++)
            Part(PrimitiveType.Cube, v, new Vector3(-.155f + .031f * i, .066f, 0f), new Vector3(.003f, .002f, .10f), Mat("Walnut", Color.white));
        for (int i = 0; i < 5; i++)
            Part(PrimitiveType.Cylinder, v, new Vector3(-.14f + .062f * i, .085f, i % 2 == 0 ? .03f : -.03f), new Vector3(.02f, .02f, .02f),
                Mat(i % 2 == 0 ? "Gold" : "Lapis", Color.white));
    }

    static void Capstone(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.24f, .04f, .24f), Mat("Basalt", Color.white));
        Pyr("Capstone", v, new Vector3(0f, .04f, 0f), new Vector3(.2f, .19f, .2f), Mat("Gold", Color.white));
    }

    static void Scarab(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Cushion(v);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .085f, 0f), new Vector3(.12f, .06f, .16f), gold);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, v, new Vector3(side * .034f, .096f, .02f), new Vector3(.066f, .045f, .12f), Mat("Lapis", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .082f, -.085f), new Vector3(.07f, .045f, .05f), gold);
    }

    static void Ankh(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .015f, 0f), new Vector3(.14f, .03f, .09f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .11f, 0f), new Vector3(.03f, .16f, .025f), gold);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .19f, 0f), new Vector3(.13f, .03f, .025f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .265f, 0f), new Vector3(.10f, .13f, .03f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .265f, 0f), new Vector3(.05f, .075f, .034f), Mat("Lapis", Color.white));
    }

    static void CatMummy(Transform v)
    {
        Material linen = Mat("Linen", Color.white), band = Mat("Carnelian", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .01f, 0f), new Vector3(.12f, .02f, .12f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Capsule, v, new Vector3(0f, .15f, 0f), new Vector3(.10f, .13f, .10f), linen);
        foreach (float y in new[] { .08f, .14f, .20f })
            Part(PrimitiveType.Cylinder, v, new Vector3(0f, y, 0f), new Vector3(.104f, .005f, .104f), band);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .31f, -.005f), new Vector3(.10f, .10f, .10f), linen);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cube, v, new Vector3(side * .034f, .362f, 0f), new Vector3(.034f, .034f, .02f), linen, new Vector3(0f, 0f, 45f));
            Part(PrimitiveType.Sphere, v, new Vector3(side * .022f, .315f, -.046f), new Vector3(.018f, .018f, .012f), Mat("Basalt", Color.white));
        }
    }

    static void EyeAmulet(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Cushion(v);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .06f, 0f), new Vector3(.02f, .03f, .02f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .15f, .003f), new Vector3(.17f, .006f, .17f), gold, new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .15f, 0f), new Vector3(.15f, .010f, .15f), Mat("Faience", Color.white), new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .15f, -.011f), new Vector3(.095f, .048f, .012f), Mat("Alabaster", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .15f, -.015f), new Vector3(.036f, .036f, .012f), Mat("Basalt", Color.white));
    }

    static void Canopic(Transform v, Color lid)
    {
        Material alabaster = Mat("Alabaster", Color.white);
        Material head = Mat($"Canopic lid {ColorUtility.ToHtmlStringRGB(lid)}", lid, .4f);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .012f, 0f), new Vector3(.10f, .012f, .10f), alabaster);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .13f, 0f), new Vector3(.15f, .24f, .15f), alabaster);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .20f, 0f), new Vector3(.128f, .008f, .128f), Mat("Lapis", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .285f, 0f), new Vector3(.105f, .11f, .105f), head);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .28f, -.05f), new Vector3(.05f, .04f, .05f), head);
    }

    static void Ushabti(Transform v)
    {
        Material faience = Mat("Faience", Color.white), gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .01f, 0f), new Vector3(.10f, .02f, .08f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Capsule, v, new Vector3(0f, .13f, 0f), new Vector3(.07f, .115f, .06f), faience);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .27f, 0f), new Vector3(.066f, .07f, .06f), faience);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .205f, 0f), new Vector3(.074f, .006f, .064f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .12f, 0f), new Vector3(.074f, .004f, .064f), gold);
    }

    static void PapyrusScroll(Transform v)
    {
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .036f, 0f), new Vector3(.07f, .11f, .07f), Mat("Papyrus", Color.white), new Vector3(0f, 0f, 90f));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .036f, 0f), new Vector3(.074f, .012f, .074f), Mat("Carnelian", Color.white), new Vector3(0f, 0f, 90f));
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, v, new Vector3(side * .115f, .036f, 0f), new Vector3(.05f, .05f, .05f), Mat("Walnut", Color.white));
    }

    static void ClayPot(Transform v)
    {
        Material clay = Mat("Terracotta", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .01f, 0f), new Vector3(.10f, .01f, .10f), clay);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .10f, 0f), new Vector3(.19f, .19f, .19f), clay);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .20f, 0f), new Vector3(.09f, .03f, .09f), clay);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .235f, 0f), new Vector3(.12f, .008f, .12f), clay);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .11f, 0f), new Vector3(.193f, .010f, .193f), Mat("Basalt", Color.white));
    }

    // Seated cat goddess with gold collar and earrings; faces local -z.
    static void BastetFigure(Transform t, Material m)
    {
        Material gold = Mat("Gold", Color.white);
        Ball(t, new Vector3(0f, .22f, .14f), new Vector3(.36f, .44f, .42f), m);
        Limb(t, new Vector3(0f, .30f, .08f), new Vector3(0f, .68f, -.08f), .27f, m);
        Ball(t, new Vector3(0f, .66f, -.10f), new Vector3(.28f, .30f, .26f), m);
        Limb(t, new Vector3(0f, .80f, -.10f), new Vector3(0f, .92f, -.12f), .14f, m);
        Ball(t, new Vector3(0f, 1.00f, -.13f), new Vector3(.24f, .22f, .22f), m);
        Ball(t, new Vector3(0f, .97f, -.23f), new Vector3(.11f, .08f, .07f), m);
        foreach (float side in new[] { -1f, 1f })
        {
            Limb(t, new Vector3(side * .08f, .60f, -.14f), new Vector3(side * .08f, .06f, -.18f), .085f, m);
            Limb(t, new Vector3(side * .08f, 1.07f, -.11f), new Vector3(side * .10f, 1.21f, -.10f), .075f, m, .5f);
            Ball(t, new Vector3(side * .125f, 1.03f, -.11f), new Vector3(.035f, .045f, .035f), gold);
            Ball(t, new Vector3(side * .055f, 1.02f, -.235f), new Vector3(.04f, .03f, .02f), gold);
        }
        Part(PrimitiveType.Cylinder, t, new Vector3(0f, .85f, -.11f), new Vector3(.20f, .028f, .20f), gold);
        Limb(t, new Vector3(.12f, .06f, .30f), new Vector3(.22f, .05f, -.10f), .05f, m);
    }
}
