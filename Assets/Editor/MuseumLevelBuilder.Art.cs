using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Grand-gallery dressing for the museum: a red picture gallery under a
// skylit barrel vault, chevron parquet, veined marble and gilt-framed
// canvases. All textures are painted procedurally, so nothing is imported.
public static partial class MuseumLevelBuilder
{
    const string TextureFolder = "Assets/Art/Museum/Textures";
    const float WallHeight = 3.2f, VaultRise = 2.0f, HalfDepth = 4.1f;

    // ------------------------------------------------------------- palette

    static void DefinePalette()
    {
        Mat("Gold", new Color(.93f, .70f, .24f), .78f, .9f);
        Mat("Old gold", new Color(.62f, .44f, .14f), .6f, .85f);
        TexMat("White marble", new Color(.86f, .84f, .80f), .62f, MarbleTexture("Marble white", new Color(.95f, .94f, .91f), new Color(.52f, .52f, .56f), 3.1f));
        TexMat("Green marble", new Color(.80f, .80f, .80f), .7f, MarbleTexture("Marble green", new Color(.10f, .24f, .19f), new Color(.62f, .78f, .68f), 7.7f));
        TexMat("Walnut", new Color(.50f, .30f, .18f), .4f, WoodTexture());
        Mat("Red carpet", new Color(.55f, .08f, .11f), .05f);
        Mat("Velvet", new Color(.45f, .08f, .16f), .1f);
        Mat("Leather", new Color(.36f, .07f, .08f), .45f);
        Mat("Crate wood", new Color(.72f, .53f, .30f), .15f);
        Mat("Sandstone", new Color(.80f, .68f, .46f), .2f);
        Mat("Ruby", new Color(.80f, .06f, .16f), .9f);
        Mat("Plaster", new Color(.87f, .81f, .69f), .15f);
    }

    static Material TexMat(string name, Color tint, float smoothness, Texture2D texture, Vector2? tiling = null)
    {
        Material material = Mat(name, tint, smoothness);
        material.SetTexture("_BaseMap", texture);
        material.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
        EditorUtility.SetDirty(material);
        return material;
    }

    // ------------------------------------------------------------ textures

    static Texture2D Tex(string name, int width, int height, Func<float, float, Color> pixel)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Museum")) AssetDatabase.CreateFolder("Assets/Art", "Museum");
        if (!AssetDatabase.IsValidFolder(TextureFolder)) AssetDatabase.CreateFolder("Assets/Art/Museum", "Textures");
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = pixel((x + .5f) / width, (y + .5f) / height);
        texture.SetPixels(pixels);
        string path = $"{TextureFolder}/{name}.png";
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Noise(float x, float y) => Mathf.PerlinNoise(x + 31.7f, y + 17.3f);
    static float Hash(int a, int b) => Mathf.Abs(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f) % 1f;
    static float Smooth(float edge0, float edge1, float value) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, value));
    // 1 inside the ellipse, fading to 0 across a soft edge.
    static float Blob(float u, float v, float cx, float cy, float rx, float ry, float soft = .08f)
    {
        float d = Mathf.Sqrt((u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry));
        return 1f - Smooth(1f - soft, 1f + soft, d);
    }

    // Chevron oak parquet, tileable.
    static Texture2D ParquetTexture() => Tex("Parquet", 512, 512, (u, v) =>
    {
        const int columns = 4, rows = 16;
        float cu = u * columns;
        int column = Mathf.FloorToInt(cu);
        float local = cu - column;
        float slant = column % 2 == 0 ? local : 1f - local;
        float pv = v * rows + slant * (rows / (float)columns);
        int plank = ((Mathf.FloorToInt(pv) % rows) + rows) % rows;
        float within = pv - Mathf.Floor(pv);
        float tone = .78f + .30f * Hash(column, plank);
        float grain = .92f + .16f * Noise(u * 90f + plank * 3.3f, v * 14f + column);
        float seam = Mathf.Min(Mathf.Min(within, 1f - within) * 9f, Mathf.Min(local, 1f - local) * 22f);
        float dark = Mathf.Lerp(.55f, 1f, Mathf.Clamp01(seam));
        Color oak = new Color(.62f, .42f, .22f) * (tone * grain * dark);
        oak.a = 1f;
        return oak;
    });

    static Texture2D MarbleTexture(string name, Color stone, Color vein, float seed) => Tex(name, 512, 512, (u, v) =>
    {
        float warp = Noise(u * 1.4f + seed, v * 1.4f) * 1.5f + Noise(u * 6f, v * 6f + seed) * .22f;
        float bands = Mathf.Abs(Mathf.Sin((u * 1.3f + v * 2.1f + warp) * Mathf.PI * 2f));
        float veins = Mathf.Pow(1f - bands, 34f) * .55f;
        float fine = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 3.3f - v * 2.2f + warp * 1.7f + seed) * Mathf.PI * 2f)), 60f) * .22f;
        float cloud = .92f + .12f * Noise(u * 5f + seed * 2f, v * 5f);
        Color c = Color.Lerp(stone * cloud, vein, Mathf.Clamp01(veins + fine));
        c.a = 1f;
        return c;
    });

    static Texture2D WoodTexture() => Tex("Walnut wood", 256, 256, (u, v) =>
    {
        float rings = Mathf.Sin((u * 26f + Noise(u * 3f, v * 2f) * 7f + Mathf.Sin(v * 6.283f) * .6f) * 3.1416f);
        float t = .82f + .14f * rings + .10f * Noise(u * 60f, v * 5f);
        return new Color(t, t * .96f, t * .92f, 1f);
    });

    // Tone-on-tone damask so the red walls do not read as flat paint.
    static Texture2D DamaskTexture() => Tex("Red damask", 256, 256, (u, v) =>
    {
        float tau = Mathf.PI * 2f;
        float lattice = Mathf.Cos(tau * u) * Mathf.Cos(tau * v);
        float petals = Mathf.Cos(tau * 2f * (u + v)) * Mathf.Cos(tau * 2f * (u - v));
        float motif = Smooth(.15f, .35f, lattice * .6f + petals * .4f);
        float weave = .97f + .06f * Noise(u * 80f, v * 80f);
        Color c = Color.Lerp(new Color(.44f, .07f, .08f), new Color(.56f, .11f, .11f), motif) * weave;
        c.a = 1f;
        return c;
    });

    enum Subject { Landscape, Seascape, Portrait, StillLife, MeownaLisa }

    static Texture2D PaintingTexture(string name, Subject subject, float seed) => Tex(name, 320, 320, (u, v) =>
    {
        Color c;
        switch (subject)
        {
            case Subject.Landscape:
            {
                float horizon = .44f + .08f * Mathf.Sin(seed);
                c = Color.Lerp(new Color(.98f, .84f, .58f), new Color(.34f, .50f, .70f), Smooth(horizon, 1f, v));
                c = Color.Lerp(c, new Color(1f, .96f, .88f), Smooth(.58f, .8f, Noise(u * 4f + seed, v * 9f)) * .6f * Smooth(horizon, horizon + .2f, v));
                float far = horizon + .10f + .06f * Mathf.Sin(u * 6f + seed) + .03f * Mathf.Sin(u * 17f + seed * 2f);
                c = Color.Lerp(c, new Color(.40f, .50f, .56f), 1f - Smooth(far - .01f, far + .01f, v));
                float mid = horizon + .07f * Mathf.Sin(u * 4f + seed * 3f);
                c = Color.Lerp(c, new Color(.30f, .43f, .20f) * (.8f + .4f * Noise(u * 20f, v * 20f)), 1f - Smooth(mid - .01f, mid + .01f, v));
                float tx = .25f + .5f * Mathf.Abs(Mathf.Sin(seed * 2.3f));
                c = Color.Lerp(c, new Color(.20f, .13f, .07f), Blob(u, v, tx, horizon + .02f, .012f, .14f));
                c = Color.Lerp(c, new Color(.14f, .27f, .12f) * (.7f + .6f * Noise(u * 30f, v * 30f)), Blob(u, v, tx, horizon + .2f, .13f, .13f, .25f));
                float near = .20f + .05f * Mathf.Sin(u * 9f + seed);
                c = Color.Lerp(c, new Color(.22f, .17f, .08f), 1f - Smooth(near - .02f, near + .02f, v));
                break;
            }
            case Subject.Seascape:
            {
                float horizon = .42f;
                c = Color.Lerp(new Color(.95f, .80f, .62f), new Color(.38f, .46f, .58f), Smooth(horizon, 1f, v));
                c = Color.Lerp(c, new Color(.85f, .82f, .80f), Smooth(.5f, .8f, Noise(u * 3f + seed, v * 7f)) * .7f * Smooth(horizon, horizon + .15f, v));
                Color sea = Color.Lerp(new Color(.07f, .20f, .28f), new Color(.28f, .46f, .48f), Smooth(0f, horizon, v));
                sea *= .9f + .25f * Mathf.Sin(v * 150f + Noise(u * 12f, v * 4f) * 9f);
                c = Color.Lerp(c, sea, 1f - Smooth(horizon - .005f, horizon + .005f, v));
                float sx = .38f + .2f * Mathf.Abs(Mathf.Sin(seed));
                c = Color.Lerp(c, new Color(.16f, .10f, .07f), Blob(u, v, sx, horizon + .015f, .13f, .035f));
                for (int mast = -1; mast <= 1; mast++)
                {
                    float mx = sx + mast * .07f, top = horizon + .36f - Mathf.Abs(mast) * .07f;
                    if (v > horizon + .05f && v < top && Mathf.Abs(u - mx) < (top - v) * .16f + .004f)
                        c = Color.Lerp(c, new Color(.93f, .88f, .76f), .9f);
                }
                break;
            }
            case Subject.StillLife:
            {
                c = new Color(.13f, .10f, .07f) * (1f + .5f * Blob(u, v, .35f, .7f, .5f, .4f, .9f));
                c = Color.Lerp(c, new Color(.36f, .21f, .11f), 1f - Smooth(.28f, .30f, v));
                c = Color.Lerp(c, new Color(.80f, .78f, .70f), Blob(u, v, .5f, .22f, .42f, .09f, .15f) * .8f);
                void Fruit(float fx, float fy, float r, Color hue)
                {
                    float body = Blob(u, v, fx, fy, r, r);
                    Color lit = Color.Lerp(hue * .45f, hue * 1.15f, Blob(u, v, fx - r * .3f, fy + r * .3f, r, r, .9f));
                    c = Color.Lerp(c, lit, body);
                }
                c = Color.Lerp(c, new Color(.20f, .34f, .52f) * (.7f + .6f * Blob(u, v, .7f, .56f, .09f, .2f, .9f)), Blob(u, v, .74f, .50f, .09f, .20f));
                Fruit(.30f + .05f * Mathf.Sin(seed), .37f, .095f, new Color(.78f, .14f, .12f));
                Fruit(.47f, .35f, .085f, new Color(.92f, .55f, .12f));
                Fruit(.58f, .33f, .06f, new Color(.60f, .66f, .20f));
                Fruit(.40f, .31f, .05f, new Color(.45f, .12f, .35f));
                break;
            }
            default:
            {
                bool cat = subject == Subject.MeownaLisa;
                if (cat)
                {
                    c = Color.Lerp(new Color(.30f, .36f, .24f), new Color(.60f, .66f, .52f), Smooth(.3f, .95f, v));
                    float ridge = .62f + .06f * Mathf.Sin(u * 9f) + .03f * Mathf.Sin(u * 23f);
                    c = Color.Lerp(c, new Color(.36f, .44f, .40f), (1f - Smooth(ridge - .01f, ridge + .02f, v)) * .7f);
                    c = Color.Lerp(c, new Color(.52f, .46f, .30f), Blob(u, v, .18f + .1f * Mathf.Sin(v * 14f), .5f, .03f, .2f) * .6f);
                }
                else
                {
                    Color back = Color.HSVToRGB(Mathf.Repeat(.07f + seed * .13f, 1f), .45f, .22f);
                    c = back * (1f + .9f * Blob(u, v, .62f, .62f, .5f, .5f, .9f));
                }
                Color robe = cat ? new Color(.13f, .15f, .10f) : Color.HSVToRGB(Mathf.Repeat(seed * .37f, 1f), .55f, .28f);
                Color skin = cat ? new Color(.93f, .90f, .84f) : new Color(.86f, .68f, .52f);
                Color hair = cat ? new Color(.10f, .09f, .09f) : new Color(.20f, .12f, .07f);
                c = Color.Lerp(c, robe * (.8f + .5f * Noise(u * 12f, v * 12f)), Blob(u, v, .5f, .02f, .44f, .46f, .05f));
                if (!cat) c = Color.Lerp(c, hair, Blob(u, v, .5f, .64f, .19f, .23f, .06f));
                c = Color.Lerp(c, skin * .92f, Blob(u, v, .5f, .43f, .10f, .13f));
                if (cat)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float ex = .5f + side * .115f;
                        if (v > .72f && v < .90f && Mathf.Abs(u - ex) < (.90f - v) * .42f) c = hair;
                    }
                float face = Blob(u, v, .5f, .62f, cat ? .17f : .145f, cat ? .16f : .185f, .05f);
                Color lit = Color.Lerp(skin * .78f, skin, Blob(u, v, .44f, .66f, .2f, .22f, .9f));
                c = Color.Lerp(c, lit, face);
                if (cat)
                {
                    // Tuxedo mask over the brow, bright eyes, pink nose.
                    c = Color.Lerp(c, hair, face * Smooth(.66f, .69f, v) * Smooth(.025f, .05f, Mathf.Abs(u - .5f)));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        c = Color.Lerp(c, new Color(.80f, .72f, .20f), Blob(u, v, .5f + side * .07f, .645f, .033f, .028f));
                        c = Color.Lerp(c, Color.black, Blob(u, v, .5f + side * .07f, .645f, .011f, .024f));
                    }
                    c = Color.Lerp(c, new Color(.90f, .50f, .52f), Blob(u, v, .5f, .585f, .018f, .013f));
                    c = Color.Lerp(c, skin, Blob(u, v, .5f, .24f, .17f, .05f));
                }
                else
                {
                    foreach (float side in new[] { -1f, 1f })
                        c = Color.Lerp(c, new Color(.14f, .09f, .06f), Blob(u, v, .5f + side * .052f, .645f, .017f, .011f));
                    c = Color.Lerp(c, new Color(.62f, .30f, .26f), Blob(u, v, .5f, .545f, .035f, .010f));
                    c = Color.Lerp(c, skin * .95f, Blob(u, v, .5f, .22f, .15f, .05f));
                }
                break;
            }
        }
        // Brushwork, old varnish and a darkened edge.
        c *= .88f + .24f * Noise(u * 55f + seed, v * 55f);
        c = new Color(c.r * 1.02f, c.g * .95f, c.b * .80f);
        float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
        c *= Mathf.Lerp(.62f, 1f, Smooth(0f, .22f, edge));
        c.a = 1f;
        return c;
    });

    // ---------------------------------------------------------------- room

    static void BuildShell()
    {
        Transform shell = Group("Room shell");
        Material parquet = TexMat("Parquet", Color.white, .55f, ParquetTexture(), new Vector2(13f, 9.5f));
        Box("Museum Floor", shell, new Vector3(0f, -.15f, 0f), new Vector3(11.4f, .3f, 8.4f), parquet);

        Material longWall = TexMat("Gallery wall", Color.white, .12f, DamaskTexture(), new Vector2(14f, 4f));
        Material endWall = TexMat("Gallery end wall", Color.white, .12f, DamaskTexture(), new Vector2(10f, 6.5f));
        float endHeight = WallHeight + VaultRise + .1f;
        NoShadow(Box("Back wall", shell, new Vector3(0f, WallHeight * .5f, 4.1f), new Vector3(11.4f, WallHeight, .2f), longWall));
        NoShadow(Box("Front wall", shell, new Vector3(0f, WallHeight * .5f, -4.1f), new Vector3(11.4f, WallHeight, .2f), longWall));
        NoShadow(Box("West wall", shell, new Vector3(-5.6f, endHeight * .5f, 0f), new Vector3(.2f, endHeight, 8.4f), endWall));
        NoShadow(Box("East wall", shell, new Vector3(5.6f, endHeight * .5f, 0f), new Vector3(.2f, endHeight, 8.4f), endWall));

        // Marble dado, gilt rail and plaster cornice on all four walls.
        Material dado = Mat("Green marble", Color.white), gold = Mat("Gold", Color.white), plaster = Mat("Plaster", Color.white);
        void Band(string name, float y, float height, float depth, Material material)
        {
            float inset = depth * .5f;
            Box(name, shell, new Vector3(0f, y, 4f - inset), new Vector3(11f, height, depth), material, false);
            Box(name, shell, new Vector3(0f, y, -4f + inset), new Vector3(11f, height, depth), material, false);
            Box(name, shell, new Vector3(-5.5f + inset, y, 0f), new Vector3(depth, height, 8f), material, false);
            Box(name, shell, new Vector3(5.5f - inset, y, 0f), new Vector3(depth, height, 8f), material, false);
        }
        Band("Marble dado", .45f, .9f, .03f, dado);
        Band("Skirting", .06f, .12f, .05f, Mat("White marble", Color.white));
        Band("Dado rail", .92f, .05f, .06f, gold);
        Band("Cornice", WallHeight - .11f, .22f, .16f, plaster);
        Band("Cornice gilt", WallHeight - .25f, .04f, .10f, gold);

        // Barrel vault with a glazed crown and gilded ribs.
        Transform vault = new GameObject("Barrel vault").transform;
        vault.SetParent(shell, false);
        Material skylight = Unlit("Skylight glass", new Color(1f, .98f, .92f));
        const int segments = 16;
        Vector3 Arc(float t, float scale)
        {
            float a = t * Mathf.PI;
            return new Vector3(0f, WallHeight + VaultRise * scale * Mathf.Sin(a), HalfDepth * scale * Mathf.Cos(a));
        }
        for (int i = 0; i < segments; i++)
        {
            Vector3 a = Arc(i / (float)segments, 1f), b = Arc((i + 1f) / segments, 1f);
            Vector3 tangent = (b - a).normalized;
            Quaternion rotation = Quaternion.Euler(Mathf.Atan2(-tangent.y, tangent.z) * Mathf.Rad2Deg, 0f, 0f);
            bool glazed = i >= 6 && i <= 9;
            GameObject panel = Box(glazed ? "Skylight" : "Vault panel", vault, (a + b) * .5f,
                new Vector3(11.4f, .08f, Vector3.Distance(a, b) + .03f), glazed ? skylight : plaster, false);
            panel.transform.rotation = rotation;
            NoShadow(panel);
            Vector3 ra = Arc(i / (float)segments, .975f), rb = Arc((i + 1f) / segments, .975f);
            for (float x = -5.5f; x <= 5.51f; x += 1.8333f)
            {
                GameObject rib = Box("Vault rib", vault, (ra + rb) * .5f + Vector3.right * x,
                    new Vector3(.16f, .1f, Vector3.Distance(ra, rb) + .03f), glazed ? Mat("Old gold", Color.white) : gold, false);
                rib.transform.rotation = rotation;
                NoShadow(rib);
            }
        }
    }

    static GameObject NoShadow(GameObject target)
    {
        target.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return target;
    }

    static Material Unlit(string name, Color colour)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", colour);
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }

    static void BuildDecor()
    {
        Transform decor = Group("Decor");
        Material gold = Mat("Gold", Color.white), marble = Mat("White marble", Color.white);
        Box("Entrance carpet", decor, new Vector3(0f, .006f, -3.3f), new Vector3(1.3f, .012f, 1.3f), Mat("Red carpet", Color.white), false);

        // Arched doorway in the south wall.
        Material dark = Mat("Doorway", new Color(.05f, .04f, .04f), .2f);
        Box("Doorway", decor, new Vector3(0f, 1.05f, -3.975f), new Vector3(1.5f, 2.1f, .03f), dark, false);
        Part(PrimitiveType.Cylinder, decor, new Vector3(0f, 2.1f, -3.975f), new Vector3(1.5f, .015f, 1.5f), dark, new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, decor, new Vector3(0f, 2.1f, -3.985f), new Vector3(1.7f, .012f, 1.7f), gold, new Vector3(90f, 0f, 0f));
        Box("Door jamb", decor, new Vector3(-.8f, 1.05f, -3.97f), new Vector3(.1f, 2.1f, .05f), gold, false);
        Box("Door jamb", decor, new Vector3(.8f, 1.05f, -3.97f), new Vector3(.1f, 2.1f, .05f), gold, false);

        foreach (Vector3 spot in new[] { new Vector3(-2.5f, 0f, 3.75f), new Vector3(2.5f, 0f, 3.75f), new Vector3(-1.25f, 0f, -3.75f), new Vector3(1.25f, 0f, -3.75f) })
        {
            Cylinder("Column", decor, spot + Vector3.up * 1.55f, .40f, 2.9f, marble, true);
            Box("Column plinth", decor, spot + Vector3.up * .06f, new Vector3(.58f, .12f, .58f), marble, false);
            Cylinder("Column base ring", decor, spot + Vector3.up * .15f, .50f, .07f, gold, false);
            Cylinder("Column capital ring", decor, spot + Vector3.up * 2.92f, .48f, .08f, gold, false);
            Box("Column capital", decor, spot + Vector3.up * 3.03f, new Vector3(.62f, .14f, .62f), gold, false);
        }

        // Flat pilasters divide the long walls into picture bays.
        foreach (float x in new[] { -5.2f, 5.2f })
        {
            Pilaster(decor, new Vector3(x, 0f, 3.97f));
            Pilaster(decor, new Vector3(x, 0f, -3.97f));
        }
        foreach (float z in new[] { -2.7f, 0f, 2.7f })
        {
            Pilaster(decor, new Vector3(-5.47f, 0f, z), true);
            Pilaster(decor, new Vector3(5.47f, 0f, z), true);
        }

        // North wall: the star portrait over the tiered display, flanked by big canvases.
        Painting(decor, new Vector3(0f, 2.28f, 3.99f), 180f, .86f, 1.16f, Subject.MeownaLisa, 0f, "Meowna Lisa");
        Painting(decor, new Vector3(-1.45f, 2.2f, 3.99f), 180f, .62f, .80f, Subject.Portrait, 1.3f);
        Painting(decor, new Vector3(1.45f, 2.2f, 3.99f), 180f, .62f, .80f, Subject.Portrait, 2.9f);
        Painting(decor, new Vector3(-3.85f, 2.05f, 3.99f), 180f, 1.75f, 1.2f, Subject.Landscape, 1.1f);
        Painting(decor, new Vector3(3.85f, 2.05f, 3.99f), 180f, 1.75f, 1.2f, Subject.Seascape, 2.2f);
        // South wall.
        Painting(decor, new Vector3(-3.5f, 2.05f, -3.99f), 0f, 1.5f, 1.1f, Subject.StillLife, .4f);
        Painting(decor, new Vector3(3.3f, 2.05f, -3.99f), 0f, 1.3f, 1.0f, Subject.Landscape, 4.2f);
        // West and east walls: salon hang, two tiers in the end bays.
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -5.49f : 5.49f, yaw = side == 0 ? 90f : -90f, seed = side * 5f;
            Painting(decor, new Vector3(x, 2.0f, -1.35f), yaw, 1.55f, 1.15f, side == 0 ? Subject.Seascape : Subject.Landscape, 3.1f + seed);
            Painting(decor, new Vector3(x, 2.0f, 1.35f), yaw, 1.55f, 1.15f, side == 0 ? Subject.Landscape : Subject.StillLife, 6.4f + seed);
            Painting(decor, new Vector3(x, 1.55f, 3.35f), yaw, .70f, .56f, Subject.StillLife, 7.7f + seed);
            Painting(decor, new Vector3(x, 2.38f, 3.35f), yaw, .56f, .70f, Subject.Portrait, 8.3f + seed);
            if (side == 0)
            {
                Painting(decor, new Vector3(x, 1.55f, -3.35f), yaw, .70f, .56f, Subject.Landscape, 9.1f);
                Painting(decor, new Vector3(x, 2.38f, -3.35f), yaw, .56f, .70f, Subject.Portrait, 10.6f);
            }
        }

        Statue(decor, new Vector3(-2.35f, 0f, -3.5f), 20f);
        Statue(decor, new Vector3(2.35f, 0f, -3.5f), -20f);
        Bench(decor, new Vector3(-2.3f, 0f, -1.0f));
        Bench(decor, new Vector3(2.3f, 0f, -1.0f));

        // Rope barriers keep visitors off the side-wall canvases.
        Material rope = Mat("Velvet", Color.white);
        foreach (float x in new[] { -5.12f, 5.12f })
        {
            float[] posts = { -1.5f, .3f, 2.1f };
            foreach (float z in posts)
            {
                Cylinder("Barrier post", decor, new Vector3(x, .4f, z), .05f, .8f, gold, true);
                Cylinder("Barrier foot", decor, new Vector3(x, .015f, z), .2f, .03f, gold, false);
                Part(PrimitiveType.Sphere, decor, new Vector3(x, .83f, z), Vector3.one * .08f, gold);
            }
            for (int i = 0; i < posts.Length - 1; i++)
                Box("Barrier rope", decor, new Vector3(x, .70f, (posts[i] + posts[i + 1]) * .5f), new Vector3(.035f, .035f, posts[i + 1] - posts[i]), rope, false);
        }
    }

    static void Pilaster(Transform parent, Vector3 foot, bool alongZ = false)
    {
        Material marble = Mat("White marble", Color.white), gold = Mat("Gold", Color.white);
        Vector3 face = alongZ ? new Vector3(.05f, 1f, .34f) : new Vector3(.34f, 1f, .05f);
        Box("Pilaster", parent, foot + Vector3.up * 1.92f, new Vector3(face.x, 1.96f, face.z), marble, false);
        Box("Pilaster capital", parent, foot + Vector3.up * 2.95f, new Vector3(face.x * 1.3f + .02f, .12f, face.z * 1.3f + .02f), gold, false);
        Box("Pilaster foot", parent, foot + Vector3.up * .98f, new Vector3(face.x * 1.3f + .02f, .08f, face.z * 1.3f + .02f), gold, false);
    }

    // Local +z of the painting points into the room.
    static void Painting(Transform parent, Vector3 position, float yaw, float width, float height, Subject subject, float seed, string title = null)
    {
        Transform painting = new GameObject(title ?? $"Painting ({subject})").transform;
        painting.SetParent(parent, false);
        painting.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Material gold = Mat("Gold", Color.white), oldGold = Mat("Old gold", Color.white);
        string key = $"Canvas {subject} {seed:0.0}";
        Material canvas = TexMat(key, Color.white, .25f, PaintingTexture(key, subject, seed));
        float border = Mathf.Clamp(Mathf.Min(width, height) * .16f, .08f, .16f);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .025f), new Vector3(width + border * 2f, height + border * 2f, .05f), gold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .04f), new Vector3(width + border * 1.3f, height + border * 1.3f, .05f), oldGold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .052f), new Vector3(width + border * .5f, height + border * .5f, .05f), gold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .06f), new Vector3(width, height, .045f), canvas);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                Part(PrimitiveType.Sphere, painting, new Vector3(sx * (width * .5f + border * .6f), sy * (height * .5f + border * .6f), .05f),
                    new Vector3(border * 1.1f, border * 1.1f, .06f), gold);
        Part(PrimitiveType.Sphere, painting, new Vector3(0f, height * .5f + border * .9f, .05f), new Vector3(border * 2.2f, border * 1.1f, .06f), gold);
        if (title != null)
        {
            Part(PrimitiveType.Cube, painting, new Vector3(0f, -height * .5f - border - .09f, .012f), new Vector3(.34f, .08f, .02f), Mat("Plaster", Color.white));
            // A spotlight glow frame marks the masterpiece.
            Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .008f), new Vector3(width + border * 2f + .1f, height + border * 2f + .1f, .015f), oldGold);
        }
    }

    // Armless draped marble figure on a drum pedestal.
    static void Statue(Transform parent, Vector3 foot, float yaw)
    {
        Transform statue = new GameObject("Marble statue").transform;
        statue.SetParent(parent, false);
        statue.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
        Material marble = Mat("White marble", Color.white);
        Part(PrimitiveType.Cylinder, statue, new Vector3(0f, .25f, 0f), new Vector3(.56f, .25f, .56f), Mat("Green marble", Color.white));
        Part(PrimitiveType.Cylinder, statue, new Vector3(0f, .52f, 0f), new Vector3(.62f, .02f, .62f), Mat("Gold", Color.white));
        Part(PrimitiveType.Capsule, statue, new Vector3(0f, 1.0f, 0f), new Vector3(.33f, .50f, .27f), marble);
        Part(PrimitiveType.Sphere, statue, new Vector3(.01f, 1.40f, 0f), new Vector3(.33f, .22f, .26f), marble);
        Part(PrimitiveType.Capsule, statue, new Vector3(.03f, 1.62f, 0f), new Vector3(.29f, .27f, .20f), marble, new Vector3(0f, 0f, -7f));
        Part(PrimitiveType.Sphere, statue, new Vector3(.04f, 1.84f, 0f), new Vector3(.36f, .13f, .20f), marble);
        Part(PrimitiveType.Cylinder, statue, new Vector3(.05f, 1.93f, 0f), new Vector3(.08f, .05f, .08f), marble);
        Part(PrimitiveType.Sphere, statue, new Vector3(.055f, 2.06f, .01f), new Vector3(.17f, .20f, .18f), marble);
        Part(PrimitiveType.Sphere, statue, new Vector3(.055f, 2.10f, -.08f), new Vector3(.10f, .10f, .10f), marble);
        BoxCollider body = statue.gameObject.AddComponent<BoxCollider>();
        body.center = new Vector3(0f, 1.08f, 0f);
        body.size = new Vector3(.52f, 2.16f, .52f);
    }

    static void Bench(Transform parent, Vector3 foot)
    {
        Transform bench = new GameObject("Gallery Bench").transform;
        bench.SetParent(parent, false);
        Material wood = Mat("Walnut", Color.white);
        Box("Bench seat", bench, foot + new Vector3(0f, .37f, 0f), new Vector3(.46f, .10f, 1.3f), Mat("Leather", Color.white));
        Box("Bench frame", bench, foot + new Vector3(0f, .29f, 0f), new Vector3(.42f, .06f, 1.26f), wood, false);
        foreach (float dx in new[] { -.17f, .17f })
            foreach (float dz in new[] { -.56f, .56f })
                Box("Bench leg", bench, foot + new Vector3(dx, .13f, dz), new Vector3(.06f, .26f, .06f), wood, false);
    }
}
