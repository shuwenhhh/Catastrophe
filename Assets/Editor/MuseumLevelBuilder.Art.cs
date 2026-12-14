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
    const float WallHeight = 4.2f, VaultRise = 2.0f, HalfDepth = 4.1f;
    // Flip to -1 if canvases ever read mirrored on the cube face.
    const float CanvasFlip = 1f;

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
    static Texture2D DamaskTexture(string name, Color dark, Color light) => Tex(name, 256, 256, (u, v) =>
    {
        float tau = Mathf.PI * 2f;
        float lattice = Mathf.Cos(tau * u) * Mathf.Cos(tau * v);
        float petals = Mathf.Cos(tau * 2f * (u + v)) * Mathf.Cos(tau * 2f * (u - v));
        float motif = Smooth(.15f, .35f, lattice * .6f + petals * .4f);
        float weave = .97f + .06f * Noise(u * 80f, v * 80f);
        Color c = Color.Lerp(dark, light, motif) * weave;
        c.a = 1f;
        return c;
    });

    // Pale and dark stone squares set on the diagonal.
    static Texture2D CheckerTexture() => Tex("Stone checker", 256, 256, (u, v) =>
    {
        float a = (u + v) * 2f, b = (u - v) * 2f;
        bool pale = (Mathf.FloorToInt(a) + Mathf.FloorToInt(b)) % 2 == 0;
        float joint = Mathf.Min(Mathf.Min(a - Mathf.Floor(a), 1f - (a - Mathf.Floor(a))), Mathf.Min(b - Mathf.Floor(b), 1f - (b - Mathf.Floor(b))));
        float cloud = .9f + .2f * Noise(u * 9f, v * 9f);
        Color c = (pale ? new Color(.80f, .77f, .70f) : new Color(.30f, .29f, .30f)) * cloud * Mathf.Lerp(.7f, 1f, Mathf.Clamp01(joint * 40f));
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
    // Two rooms under one vault: the red picture gallery (x -5.5..5.5) and
    // the teal sculpture hall (x 5.7..13.7), joined by a doorway at z = 0.

    const string PaintingFolder = "Assets/Art/Museum/Paintings";
    const float HallMinX = 5.7f, HallMaxX = 13.7f, DoorHalf = .9f, DoorHeight = 2.5f;
    static readonly System.Collections.Generic.List<Texture2D> masters = new();
    static int nextMaster;

    // Public-domain European paintings imported as plain JPEGs.
    static void LoadMasters()
    {
        masters.Clear();
        nextMaster = 0;
        var paths = new System.Collections.Generic.List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PaintingFolder }))
            paths.Add(AssetDatabase.GUIDToAssetPath(guid));
        // Fixed-seed shuffle so neighbouring bays do not follow the alphabet.
        paths.Sort(StringComparer.Ordinal);
        var random = new System.Random(7);
        for (int i = paths.Count - 1; i > 0; i--) { int j = random.Next(i + 1); (paths[i], paths[j]) = (paths[j], paths[i]); }
        foreach (string path in paths) masters.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        if (masters.Count == 0) throw new InvalidOperationException("No paintings found in " + PaintingFolder);
    }

    static Texture2D NextMaster() => masters[nextMaster++ % masters.Count];
    static Texture2D Master(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{PaintingFolder}/{name}.jpg") ?? NextMaster();

    static float Aspect(Texture2D texture)
    {
        if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer)
        {
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (height > 0) return width / (float)height;
        }
        return texture.width / (float)texture.height;
    }

    static Material CanvasMat(Texture2D texture) => TexMat("Canvas " + texture.name, Color.white, .3f, texture);

    static void BuildShell()
    {
        Transform shell = Group("Room shell");
        Material parquet = TexMat("Parquet", Color.white, .55f, ParquetTexture(), new Vector2(13f, 9.5f));
        Box("Museum Floor", shell, new Vector3(0f, -.15f, 0f), new Vector3(11.4f, .3f, 8.4f), parquet);
        Material stoneFloor = TexMat("Hall floor", Color.white, .6f, CheckerTexture(), new Vector2(9f, 9f));
        Box("Hall Floor", shell, new Vector3(9.8f, -.15f, 0f), new Vector3(8.2f, .3f, 8.4f), stoneFloor);

        Texture2D red = DamaskTexture("Red damask", new Color(.44f, .07f, .08f), new Color(.56f, .11f, .11f));
        Texture2D teal = DamaskTexture("Teal damask", new Color(.13f, .26f, .30f), new Color(.19f, .34f, .38f));
        Material redLong = TexMat("Gallery wall", Color.white, .12f, red, new Vector2(14f, 5.2f));
        Material redEnd = TexMat("Gallery end wall", Color.white, .12f, red, new Vector2(10f, 7.8f));
        Material tealLong = TexMat("Hall wall", Color.white, .12f, teal, new Vector2(10f, 5.2f));
        Material tealEnd = TexMat("Hall end wall", Color.white, .12f, teal, new Vector2(10f, 7.8f));
        float endHeight = WallHeight + VaultRise + .1f;
        foreach (float z in new[] { 4.1f, -4.1f })
        {
            NoShadow(Box("Gallery long wall", shell, new Vector3(0f, WallHeight * .5f, z), new Vector3(11.4f, WallHeight, .2f), redLong));
            NoShadow(Box("Hall long wall", shell, new Vector3(9.8f, WallHeight * .5f, z), new Vector3(8.2f, WallHeight, .2f), tealLong));
        }
        NoShadow(Box("West wall", shell, new Vector3(-5.6f, endHeight * .5f, 0f), new Vector3(.2f, endHeight, 8.4f), redEnd));
        NoShadow(Box("East wall", shell, new Vector3(13.8f, endHeight * .5f, 0f), new Vector3(.2f, endHeight, 8.4f), tealEnd));

        // Dividing wall with the doorway; a thin teal skin faces the hall.
        float pier = 4.2f - DoorHalf;
        foreach (float side in new[] { -1f, 1f })
        {
            float z = side * (DoorHalf + pier * .5f);
            NoShadow(Box("Dividing wall", shell, new Vector3(5.6f, endHeight * .5f, z), new Vector3(.2f, endHeight, pier), redEnd));
            NoShadow(Box("Dividing wall hall face", shell, new Vector3(5.705f, endHeight * .5f, z), new Vector3(.012f, endHeight, pier), tealEnd, false));
        }
        float lintel = endHeight - DoorHeight;
        NoShadow(Box("Doorway lintel wall", shell, new Vector3(5.6f, DoorHeight + lintel * .5f, 0f), new Vector3(.2f, lintel, DoorHalf * 2f), redEnd));
        NoShadow(Box("Doorway lintel hall face", shell, new Vector3(5.705f, DoorHeight + lintel * .5f, 0f), new Vector3(.012f, lintel, DoorHalf * 2f), tealEnd, false));
        Material gold = Mat("Gold", Color.white), plaster = Mat("Plaster", Color.white);
        foreach (float x in new[] { 5.47f, 5.73f })
        {
            Box("Doorway jamb", shell, new Vector3(x, DoorHeight * .5f, -DoorHalf - .07f), new Vector3(.06f, DoorHeight, .14f), gold, false);
            Box("Doorway jamb", shell, new Vector3(x, DoorHeight * .5f, DoorHalf + .07f), new Vector3(.06f, DoorHeight, .14f), gold, false);
            Box("Doorway head", shell, new Vector3(x, DoorHeight + .09f, 0f), new Vector3(.06f, .18f, DoorHalf * 2f + .28f), gold, false);
        }

        RoomTrim(shell, -5.5f, 5.5f, false, true);
        RoomTrim(shell, HallMinX, HallMaxX, true, false);

        // One barrel vault over both rooms, glazed along the crown, with gilded ribs.
        Transform vault = new GameObject("Barrel vault").transform;
        vault.SetParent(shell, false);
        Material skylight = Unlit("Skylight glass", new Color(1f, .98f, .92f));
        const int segments = 16;
        const float vaultCentre = 4.1f, vaultLength = 19.8f;
        Vector3 Arc(float t, float scale)
        {
            float a = t * Mathf.PI;
            return new Vector3(vaultCentre, WallHeight + VaultRise * scale * Mathf.Sin(a), HalfDepth * scale * Mathf.Cos(a));
        }
        for (int i = 0; i < segments; i++)
        {
            Vector3 a = Arc(i / (float)segments, 1f), b = Arc((i + 1f) / segments, 1f);
            Vector3 tangent = (b - a).normalized;
            Quaternion rotation = Quaternion.Euler(Mathf.Atan2(-tangent.y, tangent.z) * Mathf.Rad2Deg, 0f, 0f);
            bool glazed = i >= 6 && i <= 9;
            GameObject panel = Box(glazed ? "Skylight" : "Vault panel", vault, (a + b) * .5f,
                new Vector3(vaultLength, .08f, Vector3.Distance(a, b) + .03f), glazed ? skylight : plaster, false);
            panel.transform.rotation = rotation;
            NoShadow(panel);
            Vector3 ra = Arc(i / (float)segments, .975f), rb = Arc((i + 1f) / segments, .975f);
            for (int rib = 0; rib <= 10; rib++)
            {
                Vector3 mid = (ra + rb) * .5f;
                mid.x = -5.5f + rib * 1.92f;
                GameObject bar = Box("Vault rib", vault, mid, new Vector3(.16f, .1f, Vector3.Distance(ra, rb) + .03f),
                    glazed ? Mat("Old gold", Color.white) : gold, false);
                bar.transform.rotation = rotation;
                NoShadow(bar);
            }
        }
    }

    // Marble dado, gilt rail and plaster cornice round one room; bands that
    // cross a doorway are split either side of it.
    static void RoomTrim(Transform shell, float minX, float maxX, bool doorWest, bool doorEast)
    {
        void Band(string name, float y, float height, float depth, Material material)
        {
            float inset = depth * .5f, centre = (minX + maxX) * .5f, length = maxX - minX;
            Box(name, shell, new Vector3(centre, y, 4f - inset), new Vector3(length, height, depth), material, false);
            Box(name, shell, new Vector3(centre, y, -4f + inset), new Vector3(length, height, depth), material, false);
            void Side(float x, bool door)
            {
                if (door && y - height * .5f < DoorHeight)
                {
                    float gap = DoorHalf + .14f, piece = 4f - gap;
                    Box(name, shell, new Vector3(x, y, -gap - piece * .5f), new Vector3(depth, height, piece), material, false);
                    Box(name, shell, new Vector3(x, y, gap + piece * .5f), new Vector3(depth, height, piece), material, false);
                }
                else Box(name, shell, new Vector3(x, y, 0f), new Vector3(depth, height, 8f), material, false);
            }
            Side(minX + inset, doorWest);
            Side(maxX - inset, doorEast);
        }
        Band("Marble dado", .45f, .9f, .03f, Mat("Green marble", Color.white));
        Band("Skirting", .06f, .12f, .05f, Mat("White marble", Color.white));
        Band("Dado rail", .92f, .05f, .06f, Mat("Gold", Color.white));
        Band("Cornice", WallHeight - .11f, .22f, .16f, Mat("Plaster", Color.white));
        Band("Cornice gilt", WallHeight - .25f, .04f, .10f, Mat("Gold", Color.white));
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

    static void Column(Transform parent, Vector3 foot)
    {
        Material marble = Mat("White marble", Color.white), gold = Mat("Gold", Color.white);
        float shaft = WallHeight - .34f;
        Cylinder("Column", parent, foot + Vector3.up * (shaft * .5f + .1f), .40f, shaft, marble, true);
        Box("Column plinth", parent, foot + Vector3.up * .06f, new Vector3(.58f, .12f, .58f), marble, false);
        Cylinder("Column base ring", parent, foot + Vector3.up * .15f, .50f, .07f, gold, false);
        Cylinder("Column capital ring", parent, foot + Vector3.up * (WallHeight - .28f), .48f, .08f, gold, false);
        Box("Column capital", parent, foot + Vector3.up * (WallHeight - .17f), new Vector3(.62f, .14f, .62f), gold, false);
    }

    static void Pilaster(Transform parent, Vector3 foot, bool alongZ = false)
    {
        Material marble = Mat("White marble", Color.white), gold = Mat("Gold", Color.white);
        Vector3 face = alongZ ? new Vector3(.05f, 1f, .34f) : new Vector3(.34f, 1f, .05f);
        float top = WallHeight - .3f;
        Box("Pilaster", parent, foot + Vector3.up * ((top + .96f) * .5f), new Vector3(face.x, top - .96f, face.z), marble, false);
        Box("Pilaster capital", parent, foot + Vector3.up * (top - .02f), new Vector3(face.x * 1.3f + .02f, .12f, face.z * 1.3f + .02f), gold, false);
        Box("Pilaster foot", parent, foot + Vector3.up * .98f, new Vector3(face.x * 1.3f + .02f, .08f, face.z * 1.3f + .02f), gold, false);
    }

    // One picture bay, hung salon-style: a large canvas at eye level and one
    // or two smaller ones high above it.
    static void Bay(Transform parent, Vector3 wallPoint, float yaw, float width, Texture2D feature = null, string title = null)
    {
        Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
        wallPoint.y = 0f;
        Hang(parent, wallPoint + Vector3.up * 1.95f, yaw, width - .5f, 1.3f, feature ? feature : NextMaster(), title);
        if (width >= 2.1f)
        {
            Hang(parent, wallPoint + Vector3.up * 3.35f - right * width * .25f, yaw, width * .5f - .42f, .8f, NextMaster());
            Hang(parent, wallPoint + Vector3.up * 3.35f + right * width * .25f, yaw, width * .5f - .42f, .8f, NextMaster());
        }
        else Hang(parent, wallPoint + Vector3.up * 3.35f, yaw, width - .5f, .8f, NextMaster());
    }

    static void Hang(Transform parent, Vector3 centre, float yaw, float maxWidth, float maxHeight, Texture2D texture, string title = null)
    {
        float aspect = Aspect(texture);
        float height = Mathf.Min(maxHeight, maxWidth / aspect), width = height * aspect;
        Painting(parent, centre, yaw, width, height, CanvasMat(texture), title ?? texture.name);
    }

    // Local +z of the painting points into the room.
    static void Painting(Transform parent, Vector3 position, float yaw, float width, float height, Material canvas, string title)
    {
        Transform painting = new GameObject("Painting - " + title).transform;
        painting.SetParent(parent, false);
        painting.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        Material gold = Mat("Gold", Color.white), oldGold = Mat("Old gold", Color.white);
        float border = Mathf.Clamp(Mathf.Min(width, height) * .16f, .07f, .16f);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .025f), new Vector3(width + border * 2f, height + border * 2f, .05f), gold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .04f), new Vector3(width + border * 1.3f, height + border * 1.3f, .05f), oldGold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .052f), new Vector3(width + border * .5f, height + border * .5f, .05f), gold);
        Part(PrimitiveType.Cube, painting, new Vector3(0f, 0f, .06f), new Vector3(CanvasFlip * width, height, .045f), canvas);
        if (height >= 1f)
        {
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sy in new[] { -1f, 1f })
                    Part(PrimitiveType.Sphere, painting, new Vector3(sx * (width * .5f + border * .6f), sy * (height * .5f + border * .6f), .05f),
                        new Vector3(border * 1.1f, border * 1.1f, .06f), gold);
            Part(PrimitiveType.Sphere, painting, new Vector3(0f, height * .5f + border * .9f, .05f), new Vector3(border * 2.2f, border * 1.1f, .06f), gold);
            Part(PrimitiveType.Cube, painting, new Vector3(0f, -height * .5f - border - .09f, .012f), new Vector3(.3f, .07f, .02f), Mat("Plaster", Color.white));
        }
    }

    static void BuildDecor()
    {
        Transform decor = Group("Gallery decor");
        Material gold = Mat("Gold", Color.white);
        Box("Entrance carpet", decor, new Vector3(0f, .006f, -3.3f), new Vector3(1.3f, .012f, 1.3f), Mat("Red carpet", Color.white), false);

        // Arched street door in the south wall.
        Material dark = Mat("Doorway", new Color(.05f, .04f, .04f), .2f);
        Box("Doorway", decor, new Vector3(0f, 1.05f, -3.975f), new Vector3(1.5f, 2.1f, .03f), dark, false);
        Part(PrimitiveType.Cylinder, decor, new Vector3(0f, 2.1f, -3.975f), new Vector3(1.5f, .015f, 1.5f), dark, new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, decor, new Vector3(0f, 2.1f, -3.985f), new Vector3(1.7f, .012f, 1.7f), gold, new Vector3(90f, 0f, 0f));
        Box("Door jamb", decor, new Vector3(-.8f, 1.05f, -3.97f), new Vector3(.1f, 2.1f, .05f), gold, false);
        Box("Door jamb", decor, new Vector3(.8f, 1.05f, -3.97f), new Vector3(.1f, 2.1f, .05f), gold, false);

        foreach (Vector3 spot in new[] { new Vector3(-2.5f, 0f, 3.75f), new Vector3(2.5f, 0f, 3.75f), new Vector3(-1.25f, 0f, -3.75f), new Vector3(1.25f, 0f, -3.75f) })
            Column(decor, spot);
        foreach (float x in new[] { -5.2f, 5.2f })
        {
            Pilaster(decor, new Vector3(x, 0f, 3.97f));
            Pilaster(decor, new Vector3(x, 0f, -3.97f));
        }
        foreach (float z in new[] { -2.7f, 0f, 2.7f }) Pilaster(decor, new Vector3(-5.47f, 0f, z), true);
        foreach (float z in new[] { -3.75f, 3.75f }) Pilaster(decor, new Vector3(5.47f, 0f, z), true);

        // North wall, with the most famous smile in the middle.
        Bay(decor, new Vector3(-3.85f, 0f, 3.99f), 180f, 2.4f);
        Bay(decor, new Vector3(-1.4f, 0f, 3.99f), 180f, 1.5f);
        Bay(decor, new Vector3(0f, 0f, 3.99f), 180f, 1.45f, Master("MonaLisa"), "Mona Lisa");
        Bay(decor, new Vector3(1.4f, 0f, 3.99f), 180f, 1.5f);
        Bay(decor, new Vector3(3.85f, 0f, 3.99f), 180f, 2.4f);
        // South wall, either side of the street door and across its top.
        Bay(decor, new Vector3(-3.4f, 0f, -3.99f), 0f, 3.0f);
        Bay(decor, new Vector3(3.3f, 0f, -3.99f), 0f, 2.8f);
        Hang(decor, new Vector3(0f, 3.4f, -3.99f), 0f, 2.1f, .75f, NextMaster());
        // West wall.
        Bay(decor, new Vector3(-5.49f, 0f, -3.35f), 90f, 1.15f);
        Bay(decor, new Vector3(-5.49f, 0f, -1.35f), 90f, 2.4f);
        Bay(decor, new Vector3(-5.49f, 0f, 1.35f), 90f, 2.4f);
        Bay(decor, new Vector3(-5.49f, 0f, 3.35f), 90f, 1.15f);
        // East wall, either side of the doorway to the sculpture hall.
        Bay(decor, new Vector3(5.49f, 0f, -2.35f), -90f, 2.5f);
        Bay(decor, new Vector3(5.49f, 0f, 2.35f), -90f, 2.5f);
        Hang(decor, new Vector3(5.49f, 3.45f, 0f), -90f, 1.6f, .7f, NextMaster());

        Statue(decor, new Vector3(-2.35f, 0f, -3.5f), 20f);
        Statue(decor, new Vector3(2.35f, 0f, -3.5f), -20f);
        Bench(decor, new Vector3(-2.3f, 0f, -1.0f));
        Bench(decor, new Vector3(2.3f, 0f, -1.0f));

        // Rope barrier in front of the west-wall canvases.
        float[] posts = { -1.5f, .3f, 2.1f };
        foreach (float z in posts)
        {
            Cylinder("Barrier post", decor, new Vector3(-5.12f, .4f, z), .05f, .8f, gold, true);
            Cylinder("Barrier foot", decor, new Vector3(-5.12f, .015f, z), .2f, .03f, gold, false);
            Part(PrimitiveType.Sphere, decor, new Vector3(-5.12f, .83f, z), Vector3.one * .08f, gold);
        }
        for (int i = 0; i < posts.Length - 1; i++)
            Box("Barrier rope", decor, new Vector3(-5.12f, .70f, (posts[i] + posts[i + 1]) * .5f), new Vector3(.035f, .035f, posts[i + 1] - posts[i]), Mat("Velvet", Color.white), false);
    }

    // ------------------------------------------------------- sculpture hall

    static void BuildSecondHall()
    {
        Transform hall = Group("Sculpture hall");
        Material marble = Mat("White marble", Color.white), gold = Mat("Gold", Color.white), walnut = Mat("Walnut", Color.white);

        // Stepped rotunda with a statue: souvenirs on the low rim, prizes round the plinth.
        Vector3 centre = new(9.7f, 0f, -.2f);
        Box("Rotunda base", hall, centre + Vector3.up * .25f, new Vector3(3.0f, .5f, 3.0f), marble);
        Box("Rotunda base band", hall, centre + Vector3.up * .46f, new Vector3(3.02f, .04f, 3.02f), gold, false);
        Box("Rotunda plinth", hall, centre + Vector3.up * .8f, new Vector3(1.9f, .6f, 1.9f), marble);
        Box("Rotunda plinth band", hall, centre + Vector3.up * 1.06f, new Vector3(1.92f, .04f, 1.92f), gold, false);
        Statue(hall, centre + Vector3.up * 1.1f, 180f);
        string[] rim = { "urn-jade", "mug", "obelisk", "guidebook" };
        Vector3[] rimSpots = { new(-1.22f, .5f, 0f), new(1.22f, .5f, 0f), new(0f, .5f, -1.22f), new(0f, .5f, 1.22f) };
        string[] plinthPrizes = { "bust", "mask", "globe", "jadecat" };
        Vector3[] plinthSpots = { new(-.7f, 1.1f, -.7f), new(.7f, 1.1f, -.7f), new(-.7f, 1.1f, .7f), new(.7f, 1.1f, .7f) };
        for (int i = 0; i < 4; i++)
        {
            PlaceKind(rim[i], centre + rimSpots[i]);
            PlaceKind(plinthPrizes[i], centre + plinthSpots[i]);
        }

        // Three rising pedestals lead up to a long shelf high on the north wall.
        float[] heights = { .6f, 1.2f, 1.8f };
        for (int i = 0; i < heights.Length; i++)
        {
            Vector3 foot = new(6.6f + .8f * i, 0f, 3.55f);
            Box($"Stepping pedestal {i + 1}", hall, foot + Vector3.up * heights[i] * .5f, new Vector3(.8f, heights[i], .8f), marble);
            Box($"Stepping pedestal {i + 1} cap", hall, foot + Vector3.up * (heights[i] - .04f), new Vector3(.83f, .04f, .83f), gold, false);
        }
        PlaceKind("fossil", new Vector3(6.6f, .6f, 3.75f));
        Box("High wall shelf", hall, new Vector3(10.75f, 2.36f, 3.65f), new Vector3(4.3f, .08f, .7f), walnut);
        Box("High wall shelf edge", hall, new Vector3(10.75f, 2.36f, 3.3f), new Vector3(4.32f, .05f, .03f), gold, false);
        foreach (float x in new[] { 9.0f, 10.75f, 12.5f })
            Box("Shelf bracket", hall, new Vector3(x, 2.17f, 3.78f), new Vector3(.08f, .3f, .4f), gold, false);
        string[] shelfPrizes = { "oldmaster", "vase", "necklace", "oldmaster" };
        for (int i = 0; i < shelfPrizes.Length; i++)
            PlaceKind(shelfPrizes[i], new Vector3(9.5f + .9f * i, 2.4f, 3.5f));

        // Restoration scaffold: two plank decks, the upper one holding the prizes.
        Material steel = Mat("Scaffold steel", new Color(.45f, .47f, .50f), .6f, .7f), plank = Mat("Crate wood", Color.white);
        Vector3[] decks = { new(6.9f, 1.0f, -3.2f), new(8.3f, 1.9f, -3.2f) };
        foreach (Vector3 deck in decks)
        {
            Box("Scaffold deck", hall, deck + Vector3.down * .04f, new Vector3(1.3f, .08f, 1.0f), plank);
            foreach (float dx in new[] { -.6f, .6f })
                foreach (float dz in new[] { -.45f, .45f })
                    Box("Scaffold pole", hall, new Vector3(deck.x + dx, (deck.y + .5f) * .5f, deck.z + dz), new Vector3(.05f, deck.y + .5f, .05f), steel, false);
            Box("Scaffold rail", hall, deck + new Vector3(0f, .46f, .45f), new Vector3(1.25f, .04f, .04f), steel, false);
        }
        PlaceKind("guidebook", new Vector3(6.55f, 1.0f, -3.45f));
        PlaceKind("watch", new Vector3(8.62f, 1.9f, -3.45f));
        PlaceKind("diamond", new Vector3(8.62f, 1.9f, -2.95f));

        // A second display table to hide under.
        Transform table = Group("Display Table Hall");
        GameObject top = Box("Display table top", table, new Vector3(12.6f, .68f, -.6f), new Vector3(1.5f, .08f, 2.8f), walnut);
        top.AddComponent<HideHint>().label = "Under the Display Table";
        Box("Display table runner", table, new Vector3(12.6f, .722f, -.6f), new Vector3(.34f, .004f, 2.6f), Mat("Red carpet", Color.white), false);
        foreach (float dx in new[] { -.66f, .66f })
            foreach (float dz in new[] { -1.3f, 1.3f })
                Box("Display table leg", table, new Vector3(12.6f + dx, .32f, -.6f + dz), new Vector3(.1f, .64f, .1f), walnut);
        string[] set = { "urn-blue", "portrait", "geode", "mug", "lamp", "urn-red", "guidebook", "fossil" };
        int next = 0;
        foreach (float dz in new[] { -1.05f, -.35f, .35f, 1.05f })
            foreach (float dx in new[] { -.56f, .56f })
                PlaceKind(set[next++], new Vector3(12.6f + dx, .72f, -.6f + dz));

        OpenBox(Group("Hall hide spots"), "Restoration Crate", new Vector3(13.1f, 0f, 3.4f), plank, plank, "Restoration Crate");
        Statue(hall, new Vector3(13.1f, 0f, -3.4f), -35f);
        foreach (float x in new[] { HallMinX + .3f, HallMaxX - .3f })
        {
            Pilaster(hall, new Vector3(x, 0f, 3.97f));
            Pilaster(hall, new Vector3(x, 0f, -3.97f));
        }

        Transform pictures = Group("Hall paintings");
        Bay(pictures, new Vector3(5.72f, 0f, -2.45f), 90f, 2.5f);
        Bay(pictures, new Vector3(5.72f, 0f, 2.45f), 90f, 2.5f);
        foreach (float x in new[] { 7.3f, 9.7f, 12.1f })
        {
            Bay(pictures, new Vector3(x, 0f, 3.99f), 180f, 2.2f);
            Bay(pictures, new Vector3(x, 0f, -3.99f), 0f, 2.2f);
        }
        Bay(pictures, new Vector3(13.69f, 0f, -2.6f), -90f, 2.3f);
        Bay(pictures, new Vector3(13.69f, 0f, 2.6f), -90f, 2.3f);
        // The house portrait hangs opposite the doorway.
        Texture2D houseCat = PaintingTexture("Canvas Meowna Lisa", Subject.MeownaLisa, 0f);
        Painting(pictures, new Vector3(13.69f, 2.0f, 0f), -90f, .95f, 1.25f, TexMat("Canvas Meowna Lisa", Color.white, .25f, houseCat), "Meowna Lisa");
        Hang(pictures, new Vector3(13.69f, 3.4f, 0f), -90f, 1.7f, .7f, NextMaster());
    }

    // A small framed study on a table stand: a painting the cat can knock over.
    static void Sketch(Transform v)
    {
        Texture2D texture = NextMaster();
        float height = .26f, width = Mathf.Clamp(height * Aspect(texture), .17f, .34f);
        Transform easel = new GameObject("Framed study").transform;
        easel.SetParent(v, false);
        easel.localRotation = Quaternion.Euler(-10f, 180f, 0f);
        Part(PrimitiveType.Cube, v, new Vector3(0f, .012f, 0f), new Vector3(width + .04f, .024f, .12f), Mat("Walnut", Color.white));
        Part(PrimitiveType.Cube, easel, new Vector3(0f, height * .5f + .05f, 0f), new Vector3(width + .06f, height + .06f, .025f), Mat("Gold", Color.white));
        Part(PrimitiveType.Cube, easel, new Vector3(0f, height * .5f + .05f, .004f), new Vector3(CanvasFlip * width, height, .025f), CanvasMat(texture));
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
