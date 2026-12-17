using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Rebuilds Assets/ForbiddenCity.unity: level 3, a throne hall in the Forbidden
// City. Vermilion walls and columns, a coffered ceiling, palace lanterns, and
// a white marble dais carrying the dragon throne against the north wall. The
// best treasures sit on the throne, on two curio towers and on tall pedestals.
// Hall: x -6.9..6.9, z -5..5.7; the dais rises north of z = 2.6.
public static partial class MuseumLevelBuilder
{
    const string PalaceScenePath = "Assets/ForbiddenCity.unity";
    const float HallWall = 4.4f, HallNorth = 5.7f, DaisFront = 2.6f;
    // Tops of the two tiers of the dais; the throne stands on the second.
    static readonly float[] DaisTops = { .7f, 1.4f };

    [MenuItem("Catastrophe/Build Forbidden City Level")]
    public static void BuildForbiddenCity()
    {
        materials.Clear();
        exhibitCount = 0;
        ArtFolder = "Assets/Art/ForbiddenCity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = new GameObject("Forbidden City").transform;
        var level = root.gameObject.AddComponent<LevelInfo>();
        level.displayName = "Forbidden Kitty";
        level.catSpawn = new Vector3(0f, .225f, -4.1f);
        level.catYaw = 0f;
        level.cameraYaw = 0f;
        level.cameraPitch = 18f;
        level.backdrop = new Color(.07f, .03f, .03f);
        level.markTreasuresOnMap = false;

        AssetDatabase.Refresh();
        DefinePalacePalette();

        BuildHall();
        BuildThroneDais();
        exhibits = Group("Treasures (knock these over)");
        BuildDaisTreasures();
        BuildCurioTowers();
        BuildAltarTable();
        BuildVatsAndPedestals();
        BuildPalaceHideSpots();
        BuildPalaceDecor();
        BuildPalaceLight();

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.50f, .41f, .35f);
        RenderSettings.fog = false;

        SaveLevel(scene, PalaceScenePath);
        Debug.Log($"Forbidden City level built with {exhibitCount} treasures.");
    }

    // ------------------------------------------------------------- palette

    static void DefinePalacePalette()
    {
        Mat("Gold", new Color(.95f, .72f, .22f), .8f, .9f);
        TexMat("White marble", new Color(.90f, .88f, .84f), .55f, MarbleTexture("Marble white", new Color(.95f, .94f, .91f), new Color(.60f, .60f, .62f), 3.1f));
        TexMat("Walnut", new Color(.46f, .22f, .16f), .5f, WoodTexture());
        Mat("Velvet", new Color(.93f, .70f, .16f), .12f);
        Mat("Crate wood", new Color(.62f, .40f, .22f), .2f);
        Mat("Vermilion", new Color(.66f, .11f, .07f), .5f);
        Mat("Cinnabar", new Color(.55f, .07f, .06f), .7f);
        Mat("Black lacquer", new Color(.07f, .06f, .06f), .75f);
        Mat("Imperial yellow", new Color(.95f, .74f, .14f), .25f);
        Mat("Jade", new Color(.36f, .68f, .50f), .8f);
        Mat("White jade", new Color(.88f, .93f, .84f), .8f);
        Mat("Cobalt", new Color(.10f, .22f, .62f), .75f);
        Mat("Porcelain", new Color(.96f, .96f, .94f), .8f);
        Mat("Celadon", new Color(.60f, .78f, .66f), .8f);
        Mat("Cloisonne", new Color(.08f, .50f, .62f), .7f);
        Mat("Coral", new Color(.86f, .26f, .20f), .6f);
        Mat("Pearl", new Color(.96f, .94f, .88f), .85f);
        Mat("Bronze", new Color(.30f, .26f, .16f), .55f, .8f);
        Mat("Zisha clay", new Color(.46f, .22f, .15f), .35f);
        Mat("Terracotta", new Color(.66f, .44f, .30f), .15f);
        Mat("Paper", new Color(.95f, .92f, .82f), .1f);
        Mat("Shadow", new Color(.04f, .03f, .03f), .05f);
    }

    static Material UnlitTex(string name, Texture2D texture, Vector2? tiling = null)
    {
        Material material = Unlit(name, Color.white);
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
        EditorUtility.SetDirty(material);
        return material;
    }

    // Dark polished paving, two square "golden bricks" each way per tile.
    static Texture2D PalaceFloorTexture() => Tex("Palace floor", 256, 256, (u, v) =>
    {
        float bu = u * 2f, bv = v * 2f;
        int cu = Mathf.FloorToInt(bu), cv = Mathf.FloorToInt(bv);
        float lu = bu - cu, lv = bv - cv;
        float joint = Mathf.Clamp01(Mathf.Min(Mathf.Min(lu, 1f - lu), Mathf.Min(lv, 1f - lv)) * 40f);
        float tone = (.86f + .2f * Hash(cu + 3, cv + 5)) * (.92f + .12f * Noise(u * 30f, v * 30f)) * Mathf.Lerp(.5f, 1f, joint);
        return new Color(.50f * tone, .45f * tone, .38f * tone, 1f);
    });

    // Blue and green panels with gold roundels: the painted band of a palace beam.
    static Color BeamPaint(float along, float across)
    {
        Color gold = new(.93f, .72f, .24f);
        if (across < .10f || across > .90f) return gold;
        int panel = Mathf.FloorToInt(along);
        float local = along - panel;
        if (local < .05f || local > .95f) return gold;
        Color field = panel % 2 == 0 ? new Color(.10f, .26f, .62f) : new Color(.08f, .48f, .36f);
        float dx = (local - .5f) * 2.2f, dy = (across - .5f) * 1.25f;
        float d = Mathf.Sqrt(dx * dx + dy * dy);
        if (d < .30f) return d < .12f ? new Color(.80f, .16f, .10f) : gold;
        if (Mathf.Abs(d - .42f) < .03f) return Color.Lerp(field, Color.white, .65f);
        return field * (.9f + .2f * across);
    }

    static Texture2D BeamTexture() => Tex("Painted beam", 512, 64, (u, v) =>
    {
        Color c = BeamPaint(u * 8f, v);
        c.a = 1f;
        return c;
    });

    // Grey stone dado, vermilion plaster, painted band under the ceiling.
    static Texture2D PalaceWallTexture() => Tex("Palace wall", 512, 512, (u, v) =>
    {
        Color c;
        if (v < .15f)
        {
            float bu = u * 6f + (Mathf.FloorToInt(v / .075f) % 2) * .5f;
            float lu = bu - Mathf.Floor(bu), lv = v / .075f - Mathf.Floor(v / .075f);
            float joint = Mathf.Clamp01(Mathf.Min(Mathf.Min(lu, 1f - lu) * 30f, Mathf.Min(lv, 1f - lv) * 12f));
            c = new Color(.58f, .56f, .52f) * ((.9f + .14f * Noise(u * 40f, v * 40f)) * Mathf.Lerp(.6f, 1f, joint));
        }
        else if (v < .175f || (v > .835f && v < .855f)) c = new Color(.93f, .72f, .24f);
        else if (v < .835f) c = new Color(.68f, .13f, .08f) * (.90f + .14f * Noise(u * 12f, v * 12f) + .05f * Noise(u * 90f, v * 90f));
        else c = BeamPaint(u * 8f, (v - .855f) / .145f);
        c.a = 1f;
        return c;
    });

    // One coffer: green frame, blue field, gold dragon roundel.
    static Texture2D CofferTexture() => Tex("Coffer ceiling", 128, 128, (u, v) =>
    {
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f));
        Color gold = new(.93f, .72f, .24f);
        Color c = edge < .05f ? new Color(.45f, .09f, .06f) : edge < .16f ? new Color(.08f, .42f, .32f) : edge < .19f ? gold : new Color(.10f, .24f, .58f);
        if (d < .22f) c = d < .16f ? gold * (.85f + .3f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(v - .5f, u - .5f) * 3f + d * 40f))) : new Color(.08f, .42f, .32f);
        c.a = 1f;
        return c;
    });

    // Paper window behind a lattice of dark red wood.
    static Texture2D LatticeTexture() => Tex("Lattice window", 256, 256, (u, v) =>
    {
        Color paper = new Color(1f, .93f, .72f) * (.94f + .08f * Noise(u * 6f, v * 6f));
        Color wood = new(.36f, .10f, .07f);
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        float gu = Mathf.Abs(Mathf.Repeat(u * 6f + .5f, 1f) - .5f), gv = Mathf.Abs(Mathf.Repeat(v * 6f + .5f, 1f) - .5f);
        // Small square at every crossing gives the lattice its palace look.
        bool knot = gu < .2f && gv < .2f && !(gu < .11f && gv < .11f);
        Color c = edge < .045f || gu < .05f || gv < .05f || knot ? wood : paper;
        c.a = 1f;
        return c;
    });

    // Red leaf with rows of gilt studs and a ring handle.
    static Texture2D DoorTexture() => Tex("Palace door", 256, 256, (u, v) =>
    {
        Color red = new Color(.60f, .10f, .07f) * (.92f + .12f * Noise(u * 4f, v * 30f));
        Color gold = new(.95f, .74f, .26f);
        float su = Mathf.Repeat(u * 5f, 1f) - .5f, sv = Mathf.Repeat(v * 6f, 1f) - .5f;
        float stud = Mathf.Sqrt(su * su + sv * sv);
        Color c = stud < .17f ? gold * (1.1f - stud * 2.4f) : red;
        float ring = Mathf.Sqrt((u - .86f) * (u - .86f) + (v - .47f) * (v - .47f));
        if (ring < .075f) c = ring > .05f || ring < .02f ? gold : red * .7f;
        if (u < .02f || u > .985f) c = red * .45f;
        c.a = 1f;
        return c;
    });

    // Overlapping gilt wave scales, as on a dragon robe's hem.
    static Texture2D WaveTexture() => Tex("Gilt waves", 256, 256, (u, v) =>
    {
        float best = 9f;
        for (int row = -1; row <= 8; row++)
        {
            float cy = row / 8f, shift = row % 2 == 0 ? 0f : .0625f;
            float cx = (Mathf.Round((u - shift) * 8f) / 8f) + shift;
            float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
            // Each scale hides the rows behind (above) it.
            if (v >= cy && d < .09f) best = d;
        }
        float ring = best > 1f ? 0f : Mathf.Abs(Mathf.Sin(best * 105f));
        Color c = Color.Lerp(new Color(.62f, .40f, .10f), new Color(.98f, .80f, .32f), ring);
        c.a = 1f;
        return c;
    });

    // Cobalt scrollwork between two bands on white porcelain.
    static Texture2D PorcelainTexture() => Tex("Blue and white", 512, 256, (u, v) =>
    {
        Color white = new(.96f, .96f, .94f), blue = new(.10f, .20f, .62f);
        float vine = Mathf.Abs(v - .5f - .16f * Mathf.Sin(u * Mathf.PI * 8f));
        float fu = Mathf.Repeat(u * 8f, 1f) - .5f, fv = (v - .5f) * 2.4f;
        float flower = Mathf.Sqrt(fu * fu + fv * fv);
        bool ink = v < .13f || v > .87f || (v > .17f && v < .2f) || (v > .8f && v < .83f) || vine < .028f || (flower < .22f && flower > .1f);
        Color c = ink ? blue : white;
        c.a = 1f;
        return c;
    });

    // Red runner with a gilt border and medallions, tiled along its length.
    static Texture2D CarpetTexture() => Tex("Throne carpet", 256, 256, (u, v) =>
    {
        Color red = new Color(.62f, .10f, .08f) * (.94f + .1f * Noise(u * 40f, v * 40f)), gold = new(.93f, .70f, .22f);
        float side = Mathf.Min(u, 1f - u);
        float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f));
        Color c = side < .04f ? gold : side < .09f ? new Color(.12f, .22f, .52f) : side < .12f ? gold : red;
        if (d < .2f && (d > .15f || d < .08f)) c = gold;
        c.a = 1f;
        return c;
    });

    // ---------------------------------------------------------------- hall

    static void BuildHall()
    {
        Transform hall = Group("Hall shell");
        Material floor = TexMat("Palace floor", Color.white, .6f, PalaceFloorTexture(), new Vector2(7f, 5.75f));
        Box("Hall Floor", hall, new Vector3(0f, -.15f, .35f), new Vector3(14.6f, .3f, 11.5f), floor);

        Texture2D wall = PalaceWallTexture();
        Material sideWall = TexMat("Palace wall side", Color.white, .15f, wall, new Vector2(4f, 1f));
        Material endWall = TexMat("Palace wall end", Color.white, .15f, wall, new Vector2(5f, 1f));
        Material gold = Mat("Gold", Color.white), vermilion = Mat("Vermilion", Color.white);
        float length = HallNorth + 5.2f + .4f, centreZ = (HallNorth + .4f - 5.2f) * .5f;
        foreach (float x in new[] { -7.1f, 7.1f })
            NoShadow(Box("Hall Wall", hall, new Vector3(x, HallWall * .5f, centreZ), new Vector3(.4f, HallWall, length), sideWall));
        NoShadow(Box("Hall Wall south", hall, new Vector3(0f, HallWall * .5f, -5.2f), new Vector3(14.6f, HallWall, .4f), endWall));
        NoShadow(Box("Hall Wall north", hall, new Vector3(0f, HallWall * .5f, HallNorth + .2f), new Vector3(14.6f, HallWall, .4f), endWall));
        NoShadow(Box("Coffered ceiling", hall, new Vector3(0f, HallWall + .1f, centreZ), new Vector3(14.6f, .2f, length),
            TexMat("Coffer ceiling", Color.white, .3f, CofferTexture(), new Vector2(14f, 11f)), false));

        // Painted beams cross the hall above each pair of columns.
        Material beam = TexMat("Painted beam", Color.white, .3f, BeamTexture(), new Vector2(3f, 1f));
        foreach (float z in new[] { -2.4f, .4f, 2.9f })
            NoShadow(Box("Painted beam", hall, new Vector3(0f, HallWall - .2f, z), new Vector3(13.8f, .4f, .34f), beam, false));
        foreach (float x in new[] { -3f, 3f })
        {
            NoShadow(Box("Long beam", hall, new Vector3(x, HallWall - .5f, centreZ), new Vector3(.3f, .24f, length - .4f), beam, false));
            foreach (float z in new[] { -2.4f, .4f })
            {
                Vector3 foot = new(x, 0f, z);
                Cylinder("Vermilion column", hall, foot + Vector3.up * HallWall * .5f, .56f, HallWall, vermilion, true);
                Cylinder("Column base", hall, foot + Vector3.up * .1f, .84f, .2f, Mat("White marble", Color.white), false);
                Cylinder("Column band", hall, foot + Vector3.up * .26f, .60f, .08f, gold, false);
                Cylinder("Column band", hall, foot + Vector3.up * (HallWall - .75f), .60f, .1f, gold, false);
            }
        }

        // The great south doors, shut behind the cat.
        Material door = TexMat("Palace door", Color.white, .4f, DoorTexture());
        Material doorMirrored = TexMat("Palace door mirrored", Color.white, .4f, DoorTexture(), new Vector2(-1f, 1f));
        Box("Door leaf", hall, new Vector3(-.8f, 1.55f, -4.98f), new Vector3(1.6f, 3.1f, .04f), door, false);
        Box("Door leaf", hall, new Vector3(.8f, 1.55f, -4.98f), new Vector3(1.6f, 3.1f, .04f), doorMirrored, false);
        Box("Door lintel", hall, new Vector3(0f, 3.22f, -4.95f), new Vector3(3.7f, .24f, .12f), gold, false);
        foreach (float x in new[] { -1.72f, 1.72f })
            Box("Door post", hall, new Vector3(x, 1.55f, -4.95f), new Vector3(.24f, 3.1f, .12f), vermilion, false);

        // Lattice windows glowing with daylight along both side walls.
        Material lattice = UnlitTex("Lattice window", LatticeTexture());
        foreach (float x in new[] { -6.89f, 6.89f })
            foreach (float z in new[] { -3.5f, -1.0f, 1.5f })
            {
                NoShadow(Box("Window frame", hall, new Vector3(x, 2.45f, z), new Vector3(.03f, 1.76f, 1.96f), gold, false));
                NoShadow(Box("Lattice window", hall, new Vector3(x + (x < 0f ? .012f : -.012f), 2.45f, z), new Vector3(.03f, 1.6f, 1.8f), lattice, false));
            }

        Box("Throne carpet", hall, new Vector3(0f, .004f, -1.25f), new Vector3(1.7f, .008f, 7.3f),
            TexMat("Throne carpet", Color.white, .08f, CarpetTexture(), new Vector2(1f, 4f)), false);

        // Plaque above the throne: the paw seal of the cat clan in gold on blue.
        Transform plaque = new GameObject("Paw plaque").transform;
        plaque.SetParent(hall, false);
        plaque.position = new Vector3(0f, 4.0f, HallNorth - .3f);
        plaque.rotation = Quaternion.Euler(-12f, 0f, 0f);
        Part(PrimitiveType.Cube, plaque, Vector3.zero, new Vector3(2.3f, .76f, .06f), gold);
        Part(PrimitiveType.Cube, plaque, new Vector3(0f, 0f, -.012f), new Vector3(2.12f, .6f, .06f), Mat("Cobalt", Color.white));
        foreach (float px in new[] { -.7f, 0f, .7f })
        {
            Part(PrimitiveType.Sphere, plaque, new Vector3(px, -.08f, -.045f), new Vector3(.24f, .2f, .02f), gold);
            for (int toe = 0; toe < 4; toe++)
                Part(PrimitiveType.Sphere, plaque, new Vector3(px - .15f + .1f * toe, .1f + (toe == 1 || toe == 2 ? .05f : 0f), -.045f), new Vector3(.085f, .1f, .02f), gold);
        }
    }

    // Two tiers of white marble with steps up the middle, the dragon throne on
    // top and a gilt screen behind it.
    static void BuildThroneDais()
    {
        Transform dais = Group("Throne dais");
        Material marble = Mat("White marble", Color.white), gold = Mat("Gold", Color.white), cinnabar = Mat("Cinnabar", Color.white);
        float depth1 = HallNorth - DaisFront, front2 = DaisFront + .9f, depth2 = HallNorth - front2;
        Box("Dais tier 1", dais, new Vector3(0f, DaisTops[0] * .5f, DaisFront + depth1 * .5f), new Vector3(10f, DaisTops[0], depth1), marble);
        Box("Dais tier 1 band", dais, new Vector3(0f, DaisTops[0] - .09f, DaisFront + depth1 * .5f), new Vector3(10.04f, .05f, depth1 + .04f), gold, false);
        Box("Dais tier 2", dais, new Vector3(0f, (DaisTops[0] + DaisTops[1]) * .5f, front2 + depth2 * .5f), new Vector3(6.4f, DaisTops[1] - DaisTops[0], depth2), marble);
        Box("Dais tier 2 band", dais, new Vector3(0f, DaisTops[1] - .09f, front2 + depth2 * .5f), new Vector3(6.44f, .05f, depth2 + .04f), gold, false);
        Box("Dais step", dais, new Vector3(0f, .115f, DaisFront - .45f), new Vector3(1.8f, .23f, .3f), marble);
        Box("Dais step", dais, new Vector3(0f, .23f, DaisFront - .15f), new Vector3(1.8f, .46f, .3f), marble);
        Box("Dais runner", dais, new Vector3(0f, DaisTops[0] + .004f, DaisFront + .45f), new Vector3(1.7f, .008f, .9f), Mat("Vermilion", Color.white), false);
        // Lotus-capped posts on the corners of the lower tier.
        foreach (float x in new[] { -4.85f, 4.85f })
        {
            Box("Dais post", dais, new Vector3(x, DaisTops[0] + .22f, DaisFront + .15f), new Vector3(.16f, .44f, .16f), marble, false);
            Part(PrimitiveType.Sphere, dais, new Vector3(x, DaisTops[0] + .5f, DaisFront + .15f), new Vector3(.2f, .2f, .2f), marble);
        }

        float top = DaisTops[1];
        Box("Throne base", dais, new Vector3(0f, top + .125f, 4.7f), new Vector3(1.9f, .25f, 1.3f), cinnabar);
        Box("Throne seat", dais, new Vector3(0f, top + .40f, 4.7f), new Vector3(1.6f, .3f, 1.1f), gold);
        Box("Throne cushion", dais, new Vector3(0f, top + .556f, 4.62f), new Vector3(1.2f, .012f, .8f), Mat("Imperial yellow", Color.white), false);
        Box("Throne back", dais, new Vector3(0f, top + 1.0f, 5.12f), new Vector3(1.7f, .9f, .42f), gold);
        Box("Throne back panel", dais, new Vector3(0f, top + 1.0f, 4.905f), new Vector3(1.4f, .66f, .02f), TexMat("Gilt waves", Color.white, .6f, WaveTexture(), new Vector2(1.5f, .75f)), false);
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Throne arm", dais, new Vector3(side * .87f, top + .775f, 4.62f), new Vector3(.2f, .45f, .9f), gold);
            Part(PrimitiveType.Sphere, dais, new Vector3(side * .87f, top + 1.02f, 4.2f), new Vector3(.24f, .2f, .24f), Mat("Jade", Color.white));
        }
        Box("Dragon screen", dais, new Vector3(0f, top + 1.3f, 5.52f), new Vector3(4.4f, 2.6f, .16f), TexMat("Dragon screen", Color.white, .6f, WaveTexture(), new Vector2(2.5f, 1.5f)));
        Box("Dragon screen cap", dais, new Vector3(0f, top + 2.64f, 5.52f), new Vector3(4.6f, .12f, .24f), cinnabar, false);
        Box("Dragon screen foot", dais, new Vector3(0f, top + .06f, 5.52f), new Vector3(4.6f, .12f, .3f), cinnabar, false);
    }

    // Tea things on the lower tier, better pieces on the upper, the seal on the throne.
    static void BuildDaisTreasures()
    {
        string[] low = { "teacup", "teapot", "scroll", "lantern", "celadon", "weiqi" };
        float[] lowX = { -3.9f, -3.0f, -2.1f, 2.1f, 3.0f, 3.9f };
        for (int i = 0; i < low.Length; i++) PlaceTreasure(low[i], new Vector3(lowX[i], DaisTops[0], DaisFront + .3f));
        string[] middle = { "famille", "warrior", "ding", "snuff" };
        float[] middleX = { -2.8f, -1.9f, 1.9f, 2.8f };
        for (int i = 0; i < middle.Length; i++) PlaceTreasure(middle[i], new Vector3(middleX[i], DaisTops[1], DaisFront + 1.2f));
        PlaceTreasure("bi", new Vector3(-2.7f, DaisTops[1], 4.9f));
        PlaceTreasure("vase", new Vector3(2.7f, DaisTops[1], 4.9f));
        PlaceTreasure("ingot", new Vector3(.45f, DaisTops[1] + .55f, 4.4f));
        PlaceTreasure("seal", new Vector3(0f, DaisTops[1] + 1.45f, 5.0f));
    }

    // Rosewood curio towers, climbed shelf by shelf like a cat tree.
    static void BuildCurioTowers()
    {
        Transform towers = Group("Curio towers");
        Tower(towers, new Vector3(-5.5f, 0f, -2.6f), 1f, new[] { "burner", "necklace", "vase" }, PlaceTreasure);
        Tower(towers, new Vector3(5.5f, 0f, 1.6f), -1f, new[] { "ding", "bi", "ruyi" }, PlaceTreasure);
    }

    static void BuildAltarTable()
    {
        Transform table = Group("Altar Table");
        Material wood = Mat("Walnut", Color.white);
        Vector3 centre = new(4.9f, 0f, -1.3f);
        GameObject top = Box("Altar table top", table, centre + Vector3.up * .68f, new Vector3(1.5f, .08f, 2.4f), wood);
        top.AddComponent<HideHint>().label = "Under the Altar Table";
        Box("Altar table cloth", table, centre + Vector3.up * .722f, new Vector3(.5f, .004f, 2.3f), Mat("Imperial yellow", Color.white), false);
        foreach (float dx in new[] { -.66f, .66f })
            foreach (float dz in new[] { -1.1f, 1.1f })
                Box("Altar table leg", table, centre + new Vector3(dx, .32f, dz), new Vector3(.1f, .64f, .1f), wood);
        string[] set = { "teacup", "scroll", "inkstone", "teapot", "lantern", "weiqi", "celadon", "snuff" };
        int next = 0;
        foreach (float dz in new[] { -.9f, -.3f, .3f, .9f })
            foreach (float dx in new[] { -.5f, .5f })
                PlaceTreasure(set[next++], centre + new Vector3(dx, .72f, dz));
    }

    // Bronze water vats by the doors and marble pedestals along the west wall.
    static void BuildVatsAndPedestals()
    {
        Transform stands = Group("Vats and pedestals");
        Material bronze = Mat("Bronze", Color.white), gold = Mat("Gold", Color.white), marble = Mat("White marble", Color.white);
        string[] onVat = { "famille", "warrior" };
        for (int side = 0; side < 2; side++)
        {
            Vector3 foot = new(side == 0 ? -2.7f : 2.7f, 0f, -4.1f);
            Cylinder("Bronze vat", stands, foot + Vector3.up * .45f, 1.0f, .9f, bronze, true);
            Cylinder("Vat rim", stands, foot + Vector3.up * .86f, 1.08f, .08f, gold, false);
            Cylinder("Vat foot", stands, foot + Vector3.up * .04f, .8f, .08f, bronze, false);
            Cylinder("Vat water", stands, foot + Vector3.up * .902f, .9f, .004f, Mat("Black lacquer", Color.white), false);
            PlaceTreasure(onVat[side], foot + new Vector3(0f, .9f, .1f));
        }
        string[] prize = { "ruyi", "burner" };
        for (int i = 0; i < 2; i++)
        {
            Vector3 foot = new(-4.9f, 0f, i == 0 ? -.2f : 1.4f);
            Box($"Tall pedestal {i + 1}", stands, foot + Vector3.up * .575f, new Vector3(1.0f, 1.15f, 1.0f), marble);
            Box($"Tall pedestal {i + 1} cap", stands, foot + Vector3.up * 1.10f, new Vector3(1.03f, .04f, 1.03f), gold, false);
            Box($"Tall pedestal {i + 1} base", stands, foot + Vector3.up * .05f, new Vector3(1.08f, .1f, 1.08f), Mat("Cinnabar", Color.white), false);
            PlaceTreasure(prize[i], foot + new Vector3(.24f, 1.15f, .24f));
        }
    }

    static void BuildPalaceHideSpots()
    {
        Transform hiding = Group("Hide spots");
        Material lacquer = Mat("Cinnabar", Color.white), gold = Mat("Gold", Color.white);
        OpenBox(hiding, "Lacquer Chest", new Vector3(6.0f, 0f, 3.9f), lacquer, gold, "Lacquer Chest");

        // Sedan chair: the same open box under a gilt roof, with carrying poles.
        Vector3 chair = new(-6.0f, 0f, 3.9f);
        OpenBox(hiding, "Sedan Chair", chair, Mat("Imperial yellow", Color.white), gold, "Sedan Chair");
        Pyr("Sedan roof", hiding, chair + Vector3.up * .83f, new Vector3(1.3f, .42f, 1.24f), gold);
        Part(PrimitiveType.Sphere, hiding, chair + Vector3.up * 1.26f, new Vector3(.14f, .14f, .14f), Mat("Coral", Color.white));
        foreach (float side in new[] { -1f, 1f })
            Box("Sedan pole", hiding, chair + new Vector3(side * .57f, .3f, -.15f), new Vector3(.06f, .06f, 2.3f), lacquer, false);

        // Folding screen across the south-east corner: no collider, the cat slips behind it.
        Transform screen = new GameObject("Folding Screen").transform;
        screen.SetParent(hiding, false);
        Material panel = TexMat("Screen panel", Color.white, .5f, WaveTexture(), new Vector2(1f, 3f));
        for (int fold = 0; fold < 4; fold++)
        {
            Vector3 at = new(5.2f + fold * .42f, 1.0f, -3.9f);
            float yaw = fold % 2 == 0 ? 22f : -22f;
            Part(PrimitiveType.Cube, screen, at, new Vector3(.47f, 2.0f, .04f), lacquer, new Vector3(0f, yaw, 0f));
            Part(PrimitiveType.Cube, screen, at + Vector3.up * .1f, new Vector3(.38f, 1.6f, .05f), panel, new Vector3(0f, yaw, 0f));
        }
        HideSpot spot = Trigger(hiding, "Hide Spot - Folding Screen", "Behind the Folding Screen", new Vector3(5.85f, .5f, -3.95f), new Vector3(1.5f, 1.0f, 1.3f));
        spot.SetAnchors(Anchor(spot.transform, "Inside", new Vector3(5.85f, .235f, -4.5f), 90f),
            Anchor(spot.transform, "Outside", new Vector3(5.85f, .235f, -3.25f), 0f));
    }

    // ---------------------------------------------------------------- decor

    static void BuildPalaceDecor()
    {
        Transform decor = Group("Hall decor");
        Material gold = Mat("Gold", Color.white), marble = Mat("White marble", Color.white), bronze = Mat("Bronze", Color.white);

        // Gilded guardian cats where a palace would keep its lions.
        foreach (float x in new[] { -1.9f, 1.9f })
        {
            Transform guardian = new GameObject("Statue - Guardian Cat").transform;
            guardian.SetParent(decor, false);
            guardian.position = new Vector3(x, 0f, 1.7f);
            Part(PrimitiveType.Cube, guardian, new Vector3(0f, .25f, 0f), new Vector3(.6f, .5f, 1.0f), marble);
            Part(PrimitiveType.Cube, guardian, new Vector3(0f, .48f, 0f), new Vector3(.63f, .05f, 1.03f), Mat("Cinnabar", Color.white));
            Transform body = new GameObject("Figure").transform;
            body.SetParent(guardian, false);
            body.localPosition = new Vector3(0f, .5f, .06f);
            body.localScale = Vector3.one * .85f;
            GuardianCat(body, gold);
            // A ball under one paw, as the lions have.
            Part(PrimitiveType.Sphere, guardian, new Vector3(x < 0f ? .1f : -.1f, .585f, -.22f), new Vector3(.17f, .17f, .17f), Mat("Coral", Color.white));
            BoxCollider solid = guardian.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, .8f, 0f);
            solid.size = new Vector3(.6f, 1.6f, 1.0f);
        }

        // Tall bronze censers at the back corners of the lower tier, embers glowing.
        foreach (float x in new[] { -4.4f, 4.4f })
        {
            Transform censer = new GameObject("Bronze censer").transform;
            censer.SetParent(decor, false);
            censer.position = new Vector3(x, DaisTops[0], 5.0f);
            for (int leg = 0; leg < 3; leg++)
            {
                float angle = leg * Mathf.PI * 2f / 3f + .5f;
                Limb(censer, new Vector3(Mathf.Cos(angle) * .2f, 0f, Mathf.Sin(angle) * .2f), new Vector3(Mathf.Cos(angle) * .14f, .4f, Mathf.Sin(angle) * .14f), .07f, bronze);
            }
            Part(PrimitiveType.Sphere, censer, new Vector3(0f, .62f, 0f), new Vector3(.62f, .5f, .62f), bronze);
            Part(PrimitiveType.Cylinder, censer, new Vector3(0f, .84f, 0f), new Vector3(.5f, .02f, .5f), gold);
            Pyr("Censer lid", censer, new Vector3(0f, .86f, 0f), new Vector3(.5f, .34f, .5f), bronze, 45f);
            Part(PrimitiveType.Sphere, censer, new Vector3(0f, 1.22f, 0f), new Vector3(.1f, .1f, .1f), gold);
            Part(PrimitiveType.Sphere, censer, new Vector3(0f, .8f, -.26f), new Vector3(.14f, .07f, .05f), Unlit("Ember", new Color(1f, .5f, .14f)));
            BoxCollider solid = censer.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, .45f, 0f);
            solid.size = new Vector3(.56f, .9f, .56f);
        }

        // Palace lanterns hang from the beams.
        Material glow = Unlit("Lantern glow", new Color(1f, .28f, .14f)), tassel = Mat("Imperial yellow", Color.white);
        foreach (Vector3 at in new[] { new Vector3(-4.6f, 3.1f, -2.4f), new Vector3(4.6f, 3.1f, -2.4f), new Vector3(-1.5f, 3.2f, -2.4f), new Vector3(1.5f, 3.2f, -2.4f),
                     new Vector3(-4.6f, 3.1f, .4f), new Vector3(4.6f, 3.1f, .4f), new Vector3(-1.5f, 3.2f, .4f), new Vector3(1.5f, 3.2f, .4f),
                     new Vector3(-3.8f, 3.3f, 2.9f), new Vector3(3.8f, 3.3f, 2.9f) })
        {
            Transform lantern = new GameObject("Palace lantern").transform;
            lantern.SetParent(decor, false);
            lantern.position = at;
            float cord = HallWall - .4f - at.y - .26f;
            NoShadow(Part(PrimitiveType.Cube, lantern, new Vector3(0f, .26f + cord * .5f, 0f), new Vector3(.02f, cord, .02f), Mat("Black lacquer", Color.white)));
            NoShadow(Part(PrimitiveType.Cylinder, lantern, new Vector3(0f, .24f, 0f), new Vector3(.22f, .03f, .22f), gold));
            NoShadow(Part(PrimitiveType.Sphere, lantern, Vector3.zero, new Vector3(.52f, .46f, .52f), glow));
            NoShadow(Part(PrimitiveType.Cylinder, lantern, new Vector3(0f, -.24f, 0f), new Vector3(.22f, .03f, .22f), gold));
            NoShadow(Part(PrimitiveType.Cube, lantern, new Vector3(0f, -.44f, 0f), new Vector3(.05f, .36f, .05f), tassel));
            Light light = new GameObject("Lantern light").AddComponent<Light>();
            light.transform.SetParent(lantern, false);
            light.transform.localPosition = Vector3.down * .5f;
            light.type = LightType.Point;
            light.color = new Color(1f, .66f, .40f);
            light.intensity = 3.2f;
            light.range = 5.5f;
            light.shadows = LightShadows.None;
        }

        // Tall floor vases either side of the doors.
        Material porcelain = TexMat("Blue and white", Color.white, .8f, PorcelainTexture(), new Vector2(2f, 1f));
        foreach (float x in new[] { -4.4f, 4.4f })
        {
            Transform vase = new GameObject("Floor vase").transform;
            vase.SetParent(decor, false);
            vase.position = new Vector3(x, 0f, -4.4f);
            Part(PrimitiveType.Cylinder, vase, new Vector3(0f, .05f, 0f), new Vector3(.34f, .05f, .34f), Mat("Walnut", Color.white));
            Part(PrimitiveType.Sphere, vase, new Vector3(0f, .58f, 0f), new Vector3(.62f, .96f, .62f), porcelain);
            Part(PrimitiveType.Cylinder, vase, new Vector3(0f, 1.12f, 0f), new Vector3(.24f, .14f, .24f), porcelain);
            Part(PrimitiveType.Cylinder, vase, new Vector3(0f, 1.27f, 0f), new Vector3(.34f, .015f, .34f), Mat("Cobalt", Color.white));
            BoxCollider solid = vase.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, .64f, 0f);
            solid.size = new Vector3(.5f, 1.28f, .5f);
        }
    }

    // Stone guardian lion, except that it is a plump cat with a curly mane and
    // a bell; sits facing local -z.
    static void GuardianCat(Transform t, Material m)
    {
        Material coral = Mat("Coral", Color.white), black = Mat("Black lacquer", Color.white);
        Ball(t, new Vector3(0f, .30f, .10f), new Vector3(.52f, .60f, .58f), m);
        Ball(t, new Vector3(0f, .44f, -.08f), new Vector3(.42f, .56f, .36f), m);
        for (int curl = 0; curl < 9; curl++)
        {
            float angle = (curl * 30f - 30f) * Mathf.Deg2Rad;
            Ball(t, new Vector3(Mathf.Cos(angle) * .25f, .88f + Mathf.Sin(angle) * .22f, -.02f), Vector3.one * .17f, m);
        }
        Ball(t, new Vector3(0f, .86f, -.12f), new Vector3(.48f, .44f, .44f), m);
        Ball(t, new Vector3(0f, .80f, -.31f), new Vector3(.22f, .15f, .12f), m);
        Ball(t, new Vector3(0f, .845f, -.37f), new Vector3(.055f, .04f, .04f), coral);
        Part(PrimitiveType.Cylinder, t, new Vector3(0f, .65f, -.10f), new Vector3(.37f, .022f, .37f), coral);
        Ball(t, new Vector3(0f, .60f, -.27f), Vector3.one * .075f, m);
        foreach (float side in new[] { -1f, 1f })
        {
            Pyr("Guardian ear", t, new Vector3(side * .16f, 1.03f, -.12f), new Vector3(.15f, .15f, .09f), m);
            Ball(t, new Vector3(side * .105f, .92f, -.315f), new Vector3(.055f, .06f, .03f), black);
            Limb(t, new Vector3(side * .12f, .50f, -.20f), new Vector3(side * .12f, .07f, -.24f), .12f, m);
            Ball(t, new Vector3(side * .12f, .05f, -.28f), new Vector3(.15f, .10f, .19f), m);
        }
        Limb(t, new Vector3(.2f, .10f, .30f), new Vector3(.30f, .42f, .36f), .09f, m);
    }

    // Soft daylight through the lattice windows; the lanterns do the rest.
    static void BuildPalaceLight()
    {
        Transform lighting = Group("Lighting");
        Light sun = new GameObject("Window light").AddComponent<Light>();
        sun.transform.SetParent(lighting, false);
        sun.type = LightType.Directional;
        sun.color = new Color(1f, .92f, .80f);
        sun.intensity = .95f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .45f;
        sun.transform.rotation = Quaternion.Euler(62f, -22f, 0f);
        foreach (float x in new[] { -6.2f, 6.2f })
            foreach (float z in new[] { -3.5f, -1.0f, 1.5f })
            {
                Light window = new GameObject("Window glow").AddComponent<Light>();
                window.transform.SetParent(lighting, false);
                window.transform.position = new Vector3(x, 2.4f, z);
                window.type = LightType.Point;
                window.color = new Color(1f, .90f, .70f);
                window.intensity = 1.6f;
                window.range = 4f;
                window.shadows = LightShadows.None;
            }
    }

    // ------------------------------------------------------------ treasures

    static void PlaceTreasure(string kind, Vector3 surface)
    {
        switch (kind)
        {
            case "seal": Place("Imperial Jade Seal", 2000, 26f, 2.4f, surface, JadeSeal); break;
            case "vase": Place("Blue-and-White Dragon Vase", 1700, 30f, 2.2f, surface, DragonVase); break;
            case "ruyi": Place("Jade Ruyi Scepter", 1500, 18f, 1.4f, surface, Ruyi); break;
            case "necklace": Place("Court Pearl Necklace", 1400, 14f, 1f, surface, CourtNecklace); break;
            case "burner": Place("Cloisonne Incense Burner", 1300, 24f, 2f, surface, IncenseBurner); break;
            case "ingot": Place("Gold Ingot", 1200, 20f, 2.2f, surface, GoldIngot); break;
            case "bi": Place("Jade Bi Disc", 1100, 20f, 1.4f, surface, BiDisc); break;
            case "ding": Place("Bronze Ding", 1000, 30f, 2.6f, surface, BronzeDing); break;
            case "warrior": Place("Terracotta Cat Warrior", 950, 24f, 2f, surface, v => Miniature(v, BastetFigure, Mat("Terracotta", Color.white), .30f)); break;
            case "famille": Place("Famille Rose Vase", 900, 26f, 2f, surface, v => Urn(v, new Color(.92f, .56f, .64f))); break;
            case "lantern": Place("Palace Lantern", 400, 22f, 1.4f, surface, TableLantern); break;
            case "scroll": Place("Calligraphy Scroll", 350, 12f, 1f, surface, CalligraphyScroll); break;
            case "snuff": Place("Snuff Bottle", 300, 14f, 1f, surface, SnuffBottle); break;
            case "inkstone": Place("Inkstone and Brush", 200, 16f, 1.4f, surface, Inkstone); break;
            case "celadon": Place("Celadon Bowl", 150, 22f, 1.4f, surface, CeladonBowl); break;
            case "teapot": Place("Clay Teapot", 150, 22f, 1.4f, surface, ClayTeapot); break;
            case "weiqi": Place("Weiqi Board", 90, 12f, 1.2f, surface, WeiqiBoard); break;
            case "teacup": Place("Gaiwan Teacup", 90, 13f, 1f, surface, Gaiwan); break;
            default: throw new ArgumentException("Unknown treasure kind " + kind);
        }
    }

    // Square jade seal with a gold cat crouching on top as its knob.
    static void JadeSeal(Transform v)
    {
        Material jade = Mat("White jade", Color.white), gold = Mat("Gold", Color.white);
        Cushion(v);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .10f, 0f), new Vector3(.13f, .10f, .13f), jade);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .056f, 0f), new Vector3(.134f, .012f, .134f), Mat("Coral", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .175f, .01f), new Vector3(.09f, .06f, .12f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .205f, -.04f), new Vector3(.06f, .055f, .06f), gold);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cube, v, new Vector3(side * .02f, .235f, -.04f), new Vector3(.018f, .022f, .012f), gold, new Vector3(0f, 0f, 45f));
    }

    static void DragonVase(Transform v)
    {
        Material porcelain = TexMat("Blue and white", Color.white, .8f, PorcelainTexture(), new Vector2(2f, 1f)), cobalt = Mat("Cobalt", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .015f, 0f), new Vector3(.10f, .015f, .10f), cobalt);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .15f, 0f), new Vector3(.20f, .27f, .20f), porcelain);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .30f, 0f), new Vector3(.07f, .05f, .07f), porcelain);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .355f, 0f), new Vector3(.10f, .008f, .10f), cobalt);
    }

    // Wish-granting sceptre: a curved jade shaft with a cloud-shaped head.
    static void Ruyi(Transform v)
    {
        Material jade = Mat("Jade", Color.white), gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .015f, 0f), new Vector3(.28f, .03f, .09f), Mat("Walnut", Color.white));
        Limb(v, new Vector3(-.11f, .055f, 0f), new Vector3(0f, .075f, 0f), .024f, jade);
        Limb(v, new Vector3(0f, .075f, 0f), new Vector3(.08f, .06f, 0f), .024f, jade);
        Part(PrimitiveType.Sphere, v, new Vector3(.11f, .075f, 0f), new Vector3(.085f, .04f, .085f), jade);
        Part(PrimitiveType.Sphere, v, new Vector3(.11f, .096f, 0f), new Vector3(.03f, .015f, .03f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(-.12f, .055f, 0f), new Vector3(.04f, .03f, .04f), gold);
    }

    // Court beads: pearls and coral in a ring, with a jade pendant.
    static void CourtNecklace(Transform v)
    {
        Cushion(v);
        for (int i = 0; i < 12; i++)
        {
            float angle = i * Mathf.PI / 6f;
            Part(PrimitiveType.Sphere, v, new Vector3(Mathf.Cos(angle) * .062f, .062f, Mathf.Sin(angle) * .062f), Vector3.one * (i % 3 == 0 ? .03f : .024f),
                Mat(i % 3 == 0 ? "Coral" : "Pearl", Color.white));
        }
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .062f, -.085f), new Vector3(.034f, .02f, .044f), Mat("Jade", Color.white));
    }

    // Three-legged enamel censer with gilt handles and a domed lid.
    static void IncenseBurner(Transform v)
    {
        Material enamel = Mat("Cloisonne", Color.white), gold = Mat("Gold", Color.white);
        for (int leg = 0; leg < 3; leg++)
        {
            float angle = leg * Mathf.PI * 2f / 3f + .5f;
            Limb(v, new Vector3(Mathf.Cos(angle) * .07f, .012f, Mathf.Sin(angle) * .07f), new Vector3(Mathf.Cos(angle) * .05f, .07f, Mathf.Sin(angle) * .05f), .024f, gold);
        }
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .13f, 0f), new Vector3(.19f, .15f, .19f), enamel);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .175f, 0f), new Vector3(.17f, .008f, .17f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .195f, 0f), new Vector3(.14f, .09f, .14f), enamel);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .25f, 0f), new Vector3(.035f, .035f, .035f), gold);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cube, v, new Vector3(side * .105f, .17f, 0f), new Vector3(.018f, .06f, .04f), gold);
    }

    // Boat-shaped sycee on a rosewood stand.
    static void GoldIngot(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .015f, 0f), new Vector3(.22f, .03f, .14f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .07f, 0f), new Vector3(.20f, .08f, .12f), gold);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, v, new Vector3(side * .08f, .10f, 0f), new Vector3(.07f, .09f, .11f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .105f, 0f), new Vector3(.09f, .07f, .085f), gold);
    }

    static void BiDisc(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .02f, 0f), new Vector3(.16f, .04f, .08f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(0f, .055f, 0f), new Vector3(.05f, .04f, .03f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .17f, 0f), new Vector3(.21f, .011f, .21f), Mat("Jade", Color.white), new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .17f, 0f), new Vector3(.065f, .013f, .065f), Mat("Shadow", Color.white), new Vector3(90f, 0f, 0f));
    }

    // Ritual cauldron on three legs with two upright ears.
    static void BronzeDing(Transform v)
    {
        Material bronze = Mat("Bronze", Color.white);
        for (int leg = 0; leg < 3; leg++)
        {
            float angle = leg * Mathf.PI * 2f / 3f + .5f;
            Limb(v, new Vector3(Mathf.Cos(angle) * .075f, .015f, Mathf.Sin(angle) * .075f), new Vector3(Mathf.Cos(angle) * .065f, .09f, Mathf.Sin(angle) * .065f), .03f, bronze);
        }
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .15f, 0f), new Vector3(.22f, .15f, .22f), bronze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .20f, 0f), new Vector3(.215f, .012f, .215f), bronze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .213f, 0f), new Vector3(.18f, .002f, .18f), Mat("Shadow", Color.white));
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cube, v, new Vector3(side * .095f, .245f, 0f), new Vector3(.02f, .07f, .05f), bronze);
    }

    static void TableLantern(Transform v)
    {
        Material gold = Mat("Gold", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .012f, 0f), new Vector3(.09f, .012f, .09f), gold);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .125f, 0f), new Vector3(.18f, .21f, .18f), Mat("Coral", Color.white));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .125f, 0f), new Vector3(.184f, .006f, .184f), gold);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .235f, 0f), new Vector3(.09f, .012f, .09f), gold);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .27f, 0f), new Vector3(.012f, .05f, .012f), gold);
    }

    static void CalligraphyScroll(Transform v)
    {
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .036f, 0f), new Vector3(.07f, .11f, .07f), Mat("Paper", Color.white), new Vector3(0f, 0f, 90f));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .036f, 0f), new Vector3(.074f, .012f, .074f), Mat("Vermilion", Color.white), new Vector3(0f, 0f, 90f));
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, v, new Vector3(side * .115f, .036f, 0f), new Vector3(.05f, .05f, .05f), Mat("Walnut", Color.white));
    }

    static void SnuffBottle(Transform v)
    {
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .008f, 0f), new Vector3(.05f, .008f, .035f), Mat("Gold", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .065f, 0f), new Vector3(.085f, .10f, .045f), Mat("Coral", Color.white));
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .122f, 0f), new Vector3(.03f, .012f, .03f), Mat("Coral", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .145f, 0f), new Vector3(.036f, .03f, .036f), Mat("Jade", Color.white));
    }

    static void Inkstone(Transform v)
    {
        Material black = Mat("Black lacquer", Color.white);
        Part(PrimitiveType.Cube, v, new Vector3(-.03f, .018f, 0f), new Vector3(.15f, .036f, .11f), black);
        Part(PrimitiveType.Cylinder, v, new Vector3(-.03f, .037f, 0f), new Vector3(.09f, .002f, .07f), Mat("Shadow", Color.white));
        Part(PrimitiveType.Cube, v, new Vector3(.09f, .012f, 0f), new Vector3(.03f, .024f, .05f), Mat("Porcelain", Color.white));
        Limb(v, new Vector3(.09f, .034f, -.09f), new Vector3(.09f, .034f, .07f), .014f, Mat("Walnut", Color.white));
        Part(PrimitiveType.Sphere, v, new Vector3(.09f, .034f, -.11f), new Vector3(.02f, .02f, .04f), Mat("Paper", Color.white));
    }

    static void CeladonBowl(Transform v)
    {
        Material glaze = Mat("Celadon", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .01f, 0f), new Vector3(.07f, .01f, .07f), glaze);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .06f, 0f), new Vector3(.17f, .09f, .17f), glaze);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .094f, 0f), new Vector3(.13f, .003f, .13f), Mat("White jade", Color.white));
    }

    static void ClayTeapot(Transform v)
    {
        Material clay = Mat("Zisha clay", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .008f, 0f), new Vector3(.08f, .008f, .08f), clay);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .065f, 0f), new Vector3(.14f, .11f, .14f), clay);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .118f, 0f), new Vector3(.07f, .006f, .07f), clay);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .135f, 0f), new Vector3(.025f, .025f, .025f), clay);
        Limb(v, new Vector3(-.06f, .06f, 0f), new Vector3(-.11f, .10f, 0f), .022f, clay);
        Limb(v, new Vector3(.065f, .09f, 0f), new Vector3(.105f, .075f, 0f), .016f, clay);
        Limb(v, new Vector3(.105f, .075f, 0f), new Vector3(.07f, .04f, 0f), .016f, clay);
    }

    static void WeiqiBoard(Transform v)
    {
        Part(PrimitiveType.Cube, v, new Vector3(0f, .025f, 0f), new Vector3(.26f, .05f, .26f), Mat("Crate wood", Color.white));
        for (int i = 1; i < 6; i++)
        {
            Part(PrimitiveType.Cube, v, new Vector3(-.12f + .04f * i, .051f, 0f), new Vector3(.003f, .002f, .22f), Mat("Black lacquer", Color.white));
            Part(PrimitiveType.Cube, v, new Vector3(0f, .051f, -.12f + .04f * i), new Vector3(.22f, .002f, .003f), Mat("Black lacquer", Color.white));
        }
        (float x, float z, bool white)[] stones = { (-.04f, .04f, true), (0f, 0f, false), (.04f, .04f, false), (.04f, -.04f, true), (-.08f, 0f, false), (0f, -.08f, true), (.08f, 0f, true) };
        foreach (var stone in stones)
            Part(PrimitiveType.Sphere, v, new Vector3(stone.x, .058f, stone.z), new Vector3(.03f, .014f, .03f), Mat(stone.white ? "Pearl" : "Black lacquer", Color.white));
    }

    // Lidded tea bowl on its saucer.
    static void Gaiwan(Transform v)
    {
        Material porcelain = Mat("Porcelain", Color.white), cobalt = Mat("Cobalt", Color.white);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .006f, 0f), new Vector3(.11f, .006f, .11f), porcelain);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .045f, 0f), new Vector3(.075f, .033f, .075f), porcelain);
        Part(PrimitiveType.Cylinder, v, new Vector3(0f, .05f, 0f), new Vector3(.078f, .006f, .078f), cobalt);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .082f, 0f), new Vector3(.082f, .03f, .082f), porcelain);
        Part(PrimitiveType.Sphere, v, new Vector3(0f, .102f, 0f), new Vector3(.024f, .018f, .024f), cobalt);
    }
}
