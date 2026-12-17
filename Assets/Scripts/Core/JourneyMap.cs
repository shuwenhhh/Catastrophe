using UnityEngine;

// The world-tour map shown between levels: a parchment chart running from the
// cat's home in America across the Atlantic to Europe, east to China and back
// to Egypt. Every cleared
// level gets a flag, and the cat's head travels the dotted route to the next
// stop. Everything is drawn from generated textures, so there is no art to import.
public static class JourneyMap
{
    // One stop per entry of LevelInfo.Levels, in the same order.
    // "clue" is what sends the cat on to this stop from the one before.
    public static readonly (string place, string sight, string placeZh, string sightZh, float lon, float lat, string clue)[] Stops =
    {
        ("HOME", "Living Room, USA", "家", "美国 · 温馨客厅", -79f, 40f, "The world belongs to the cats now. Time to go home."),
        ("EUROPE", "The Grand Museum", "欧洲", "大博物馆", 2.3f, 48.9f, "A map was hidden in the broken treasure! The first paw mark: a museum in Europe."),
        ("CHINA", "The Forbidden City", "中国", "紫禁城", 116.4f, 39.9f, "Behind the old masters, a jade paw points east: to the Forbidden City."),
        ("EGYPT", "The Great Pyramid", "埃及", "大金字塔", 31.1f, 29.9f, "The imperial seal names the source of the power: a pyramid in Egypt.")
    };

    const float West = -100f, East = 130f, South = 4f, North = 70f;
    const int ChartWidth = 1024, ChartHeight = 294;
    const string ClearedKey = "Catastrophe.Journey.Cleared.";
    static readonly Color Cocoa = new(.30f, .15f, .08f), Cream = new(1f, .96f, .86f), Gold = new(.98f, .76f, .26f);
    static readonly Color FlagRed = new(.86f, .22f, .18f);
    static Texture2D chart, dot, flag, cat;

    // The story reel borrows the chart and the icons.
    public static Texture2D Chart => chart ??= BuildChart(ChartWidth, ChartHeight);
    public static Texture2D Dot => dot ??= BuildDot();
    public static float ChartAspect => ChartWidth / (float)ChartHeight;
    public static Vector2 ChartPoint(Rect map, int stop) => Point(map, stop);
    static GUIStyle label;

    static string Place(int stop) => Loc.Chinese ? Stops[stop].placeZh : Stops[stop].place;
    static string Sight(int stop) => Loc.Chinese ? Stops[stop].sightZh : Stops[stop].sight;

    public static bool IsCleared(int level) => PlayerPrefs.GetInt(ClearedKey + LevelInfo.Levels[level].scene, 0) == 1;

    public static void MarkCleared(int level)
    {
        if (IsCleared(level)) return;
        PlayerPrefs.SetInt(ClearedKey + LevelInfo.Levels[level].scene, 1);
        PlayerPrefs.Save();
    }

    // Seconds the flag and the trip take; after this the "go" button appears.
    public const float TravelEnds = 3.4f;

    /// <summary>Draws the map; returns true when the player asks to set off.</summary>
    public static bool Draw(int from, int to, float elapsed, bool plantFlag)
    {
        chart ??= BuildChart(ChartWidth, ChartHeight);
        dot ??= BuildDot();
        flag ??= BuildFlag();
        cat ??= BuildCat();
        label ??= new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), alignment = TextAnchor.MiddleCenter, wordWrap = true };

        float scale = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        float fade = Mathf.Clamp01(elapsed / .3f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
            new Color(.08f, .05f, .03f, .82f * fade), 0f, 0f);

        Rect panel = new((Screen.width - 1080f * scale) * .5f, (Screen.height - 472f * scale) * .5f, 1080f * scale, 472f * scale);
        Round(panel, Cocoa, 26f * scale);
        Round(Inset(panel, 6f * scale), Cream, 21f * scale);
        Text(new Rect(panel.x, panel.y + 12f * scale, panel.width, 50f * scale), Loc.T("THE GREAT CAT-ASTROPHE WORLD TOUR"), 34f * scale, Cocoa);

        Rect map = new(panel.x + 40f * scale, panel.y + 70f * scale, 1000f * scale, 1000f * scale / ChartAspect);
        Round(Inset(map, -4f * scale), Cocoa, 8f * scale);
        GUI.DrawTexture(map, chart);

        // Routes: every leg already travelled, then the one being flown now.
        float trip = Smooth(Mathf.InverseLerp(1.3f, TravelEnds - .2f, elapsed));
        for (int leg = 0; leg + 1 < Stops.Length; leg++)
            if (!(leg == Mathf.Min(from, to) && leg + 1 == Mathf.Max(from, to)) && IsCleared(leg) && IsCleared(leg + 1)) Route(map, leg, leg + 1, 1f, scale, .55f);
        Route(map, from, to, trip, scale, 1f);

        for (int i = 0; i < Stops.Length; i++)
        {
            Vector2 at = Point(map, i);
            float size = 15f * scale;
            GUI.DrawTexture(new Rect(at.x - size * .5f, at.y - size * .5f, size, size), dot, ScaleMode.StretchToFill, true, 0f, Cocoa, 0f, 0f);
            GUI.DrawTexture(new Rect(at.x - size * .3f, at.y - size * .3f, size * .6f, size * .6f), dot, ScaleMode.StretchToFill, true, 0f,
                i == to ? Gold : Cream, 0f, 0f);
            // Europe's label sits out in the Atlantic, clear of the flag and the
            // cat; China's is pulled in from the edge of the chart.
            Rect name = i == 1 ? new Rect(at.x - 262f * scale, at.y - 6f * scale, 240f * scale, 30f * scale)
                : i == 2 ? new Rect(at.x - 190f * scale, at.y + 12f * scale, 240f * scale, 30f * scale)
                : new Rect(at.x - 120f * scale, at.y + 12f * scale, 240f * scale, 30f * scale);
            Text(name, $"{i + 1}. {Place(i)}", 24f * scale, Cocoa, true);
            Text(new Rect(name.x, name.y + 25f * scale, name.width, 22f * scale), Sight(i), 16f * scale, Cocoa, true);

            if (!IsCleared(i)) continue;
            // The newest flag drops in and bounces; the older ones just stand.
            float drop = plantFlag && i == from ? Mathf.InverseLerp(.45f, 1.0f, elapsed) : 1f;
            if (drop <= 0f) continue;
            float bounce = drop < 1f ? (1f - drop) * (1f - drop) * 90f * scale : 0f;
            float flagSize = 58f * scale * (drop < 1f ? 1f : 1f + .08f * Mathf.Max(0f, 1f - (elapsed - 1.0f) * 4f) * (plantFlag && i == from ? 1f : 0f));
            GUI.DrawTexture(new Rect(at.x - flagSize * .235f, at.y - flagSize - bounce, flagSize, flagSize), flag);
        }

        // The traveller.
        Vector2 head = Along(map, from, to, trip);
        float bob = Mathf.Sin(elapsed * 7f) * 3f * scale * (trip > 0f && trip < 1f ? 1f : .35f);
        float catSize = 50f * scale;
        Rect catRect = new(head.x - catSize * .5f, head.y - catSize * .5f - 20f * scale + bob, catSize, catSize);
        GUI.DrawTexture(Inset(catRect, -5f * scale), dot, ScaleMode.StretchToFill, true, 0f, Cream, 0f, 0f);
        GUI.DrawTexture(catRect, cat);

        bool arrived = elapsed >= TravelEnds;
        // A cleared level hands over the clue that points at the next stop.
        string caption = !arrived
            ? plantFlag ? Loc.T(Stops[to].clue) : Loc.F("Travelling to {0}...", Place(to))
            : Loc.F("LEVEL {0}: {1}  -  {2}", to + 1, Loc.T(LevelInfo.Levels[to].title), Sight(to));
        float low = map.yMax + 14f * scale;
        Text(new Rect(panel.x + 40f * scale, low, 680f * scale, 60f * scale), caption, (!arrived && plantFlag ? 21f : 25f) * scale, Cocoa);

        Rect button = new(panel.xMax - 320f * scale, low + 4f * scale, 280f * scale, 56f * scale);
        float glow = arrived ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        Round(button, Cocoa, button.height * .4f);
        Round(Inset(button, 3f * scale), Color.Lerp(arrived ? Gold : new Color(.86f, .78f, .62f), Color.white, glow * .35f), button.height * .36f);
        Text(button, arrived ? Loc.T("LET'S GO  >") : Loc.T("SKIP  >>"), 25f * scale, Cocoa);
        return GUI.Button(button, GUIContent.none, GUIStyle.none);
    }

    // ------------------------------------------------------------- drawing

    static Rect Inset(Rect r, float by) => new(r.x + by, r.y + by, r.width - by * 2f, r.height - by * 2f);
    static float Smooth(float t) => t * t * (3f - 2f * t);

    static void Round(Rect rect, Color colour, float radius) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, radius);

    static void Text(Rect rect, string text, float size, Color colour, bool halo = false)
    {
        label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size));
        if (halo)
        {
            label.normal.textColor = new Color(Cream.r, Cream.g, Cream.b, .9f);
            float o = Mathf.Max(1f, size * .07f);
            foreach (Vector2 d in new[] { new Vector2(o, 0f), new Vector2(-o, 0f), new Vector2(0f, o), new Vector2(0f, -o) })
                GUI.Label(new Rect(rect.x + d.x, rect.y + d.y, rect.width, rect.height), text, label);
        }
        label.normal.textColor = colour;
        GUI.Label(rect, text, label);
    }

    static Vector2 Point(Rect map, int stop) => new(
        map.x + map.width * Mathf.InverseLerp(West, East, Stops[stop].lon),
        map.y + map.height * Mathf.InverseLerp(North, South, Stops[stop].lat));

    // A gentle arc between two stops, bulging towards the top of the chart.
    static Vector2 Along(Rect map, int from, int to, float t)
    {
        Vector2 a = Point(map, from), b = Point(map, to);
        Vector2 mid = (a + b) * .5f + Vector2.down * Vector2.Distance(a, b) * .22f;
        return Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, b, t), t);
    }

    static void Route(Rect map, int from, int to, float upTo, float scale, float alpha)
    {
        float length = Vector2.Distance(Point(map, from), Point(map, to));
        int dots = Mathf.Max(4, Mathf.RoundToInt(length / (15f * scale)));
        float size = 6.5f * scale;
        for (int i = 1; i < dots; i++)
        {
            float t = i / (float)dots;
            if (t > upTo) break;
            Vector2 p = Along(map, from, to, t);
            GUI.DrawTexture(new Rect(p.x - size * .5f, p.y - size * .5f, size, size), dot, ScaleMode.StretchToFill, true, 0f,
                new Color(FlagRed.r, FlagRed.g, FlagRed.b, alpha), 0f, 0f);
        }
    }

    // ------------------------------------------------------------ textures

    // Coarse coastlines as (longitude, latitude) pairs; enough to read as the
    // North Atlantic with Europe and North Africa on the right.
    static readonly float[][] Lands =
    {
        new[] { -100f, 70f, -82f, 70f, -78f, 62f, -65f, 60f, -56f, 52f, -60f, 47f, -66f, 45f, -70f, 42f, -75f, 38f, -76f, 35f, -81f, 31f, -80f, 25.5f,
            -82f, 28f, -84f, 30f, -90f, 29f, -97f, 26f, -97f, 20f, -94f, 18f, -90f, 21f, -87f, 21f, -88f, 16f, -84f, 15f, -83f, 10f, -79.5f, 9.3f, -77.5f, 8.5f, -78f, 7f, -80f, 7.3f,
            -83f, 8.5f, -85.7f, 11f, -87.5f, 13f, -92f, 14.5f, -96f, 15.7f, -100f, 17f },
        new[] { -9f, 43f, -9f, 37f, -6f, 36.2f, -2f, 36.8f, 0f, 39f, 3f, 41.8f, 4f, 43.4f, 8f, 44.2f, 10f, 43.8f, 12.3f, 41.7f, 15.7f, 38f, 17f, 39f,
            16.5f, 41.5f, 13f, 43.8f, 12.5f, 45.5f, 14f, 45.3f, 19.5f, 41.5f, 21f, 38f, 22.5f, 36.5f, 24f, 38f, 23f, 40.5f, 26f, 40.8f, 27f, 37f,
            30f, 36.3f, 36f, 36.2f, 35.5f, 33f, 34.6f, 31.4f, 35f, 29.5f, 39f, 21f, 43f, 13f, 45f, 12.6f, 52f, 16.5f, 58f, 20f, 59.8f, 22.5f, 56.5f, 26.3f,
            61f, 25.2f, 66.5f, 25f, 72.5f, 21f, 73f, 16f, 77.5f, 8f, 80.2f, 13f, 86.5f, 20.5f, 90f, 22f, 92f, 21f, 94.3f, 16f, 97.5f, 16.5f,
            98.3f, 8f, 101f, 4f, 103.5f, 4f, 102.5f, 9f, 100.5f, 13.5f, 105f, 9f, 109.3f, 12f, 108f, 16f, 106.5f, 20.5f, 110f, 21.3f,
            114f, 22.3f, 120f, 27f, 121.8f, 31f, 119.3f, 35f, 122.5f, 37f, 118f, 38.5f, 121.5f, 40.8f, 125f, 39.8f, 126.3f, 34.5f,
            129.3f, 36f, 130f, 42.5f, 130f, 70f, 28f, 70f, 16f, 68.5f, 12f, 65f, 5f, 62f,
            5f, 58.5f, 8f, 58f, 11f, 59f, 12.5f, 56f, 10f, 54f, 8.5f, 57f, 8f, 54f, 4f, 52f, 1.5f, 51f, -1.5f, 49.7f, -4.7f, 48.4f, -1.5f, 47f,
            -1.2f, 44f, -1.8f, 43.4f },
        new[] { -5.5f, 50f, 1.3f, 51.2f, 1.7f, 52.8f, -1.5f, 55f, -2f, 57.5f, -4f, 58.6f, -6f, 57f, -3f, 54f, -4.8f, 53f, -3f, 51.5f },
        new[] { -10f, 52f, -6f, 52.2f, -6f, 55f, -8f, 55.3f, -10f, 54f },
        new[] { -24f, 63.5f, -22f, 66f, -14f, 66f, -13.5f, 64.5f, -19f, 63.4f },
        new[] { -6f, 35.8f, -2f, 35.2f, 10f, 37.2f, 11f, 33.5f, 15f, 32.3f, 20f, 30.8f, 22f, 32.8f, 25f, 31.7f, 29f, 31f, 32.3f, 31.2f,
            32.5f, 29.8f, 35.5f, 24f, 37.2f, 20f, 39.5f, 15f, 43f, 11.5f, 44f, 10.5f, 51f, 11.8f, 49f, 6f, 47f, 4f, -7f, 4f, -11f, 6.5f, -14f, 10f, -17f, 14.7f, -16f, 20f, -13f, 27.5f, -9.8f, 30f, -9f, 33f },
        new[] { -85f, 22f, -80f, 23f, -74.5f, 20.2f, -77.5f, 19.8f, -84f, 21.5f },
        new[] { -74.5f, 19.8f, -68.5f, 19.5f, -68.5f, 18.2f, -74.4f, 18.2f },
        new[] { -77.5f, 8.5f, -75f, 11f, -71.5f, 12.3f, -68f, 10.5f, -62f, 10.7f, -60f, 8.5f, -57f, 6f, -52f, 4f, -78f, 4f, -78f, 7f },
        new[] { 120f, 18.5f, 122.3f, 18.3f, 122f, 14f, 124f, 12.5f, 126f, 7f, 125f, 6f, 122f, 7f, 120.5f, 13.5f },
        new[] { 120f, 23f, 121.5f, 25.2f, 121.8f, 24f, 120.8f, 22f }
    };

    static bool Inside(float[] poly, float x, float y)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 2; i < poly.Length; j = i, i += 2)
        {
            float xi = poly[i], yi = poly[i + 1], xj = poly[j], yj = poly[j + 1];
            if (yi > y != yj > y && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
        }
        return inside;
    }

    static Texture2D BuildChart(int width, int height)
    {
        bool[] land = new bool[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float lon = Mathf.Lerp(West, East, (x + .5f) / width), lat = Mathf.Lerp(South, North, (y + .5f) / height);
                foreach (float[] poly in Lands)
                    if (Inside(poly, lon, lat)) { land[y * width + x] = true; break; }
            }

        Color sea = new(.60f, .78f, .82f), deep = new(.50f, .70f, .78f), earth = new(.95f, .86f, .64f), dune = new(.90f, .76f, .50f);
        Color ink = new(.40f, .26f, .14f);
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool here = land[y * width + x];
                // How close is the coast? Used for the ink outline and the pale shallows.
                int near = 9;
                for (int dy = -3; dy <= 3 && near > 1; dy++)
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        int px = Mathf.Clamp(x + dx, 0, width - 1), py = Mathf.Clamp(y + dy, 0, height - 1);
                        if (land[py * width + px] != here) near = Mathf.Min(near, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
                    }
                float grain = Mathf.PerlinNoise(x * .035f, y * .035f), fine = Mathf.PerlinNoise(x * .31f + 40f, y * .31f + 9f);
                Color c = here
                    ? Color.Lerp(earth, dune, grain * .8f + fine * .2f)
                    : Color.Lerp(Color.Lerp(deep, sea, grain), new Color(.78f, .90f, .88f), near <= 3 ? .5f - .12f * near : 0f);
                if (here && near == 1) c = Color.Lerp(c, ink, .75f);
                // Faint graticule every fifteen degrees.
                float lon = Mathf.Lerp(West, East, (x + .5f) / width), lat = Mathf.Lerp(South, North, (y + .5f) / height);
                if (Mathf.Abs(Mathf.Repeat(lon + 7.5f, 15f) - 7.5f) < .12f || Mathf.Abs(Mathf.Repeat(lat + 7.5f, 15f) - 7.5f) < .12f)
                    c = Color.Lerp(c, ink, .10f);
                // Worn edges, like an old chart.
                float edge = Mathf.Min(Mathf.Min(x, width - 1 - x), Mathf.Min(y, height - 1 - y)) / 26f;
                c = Color.Lerp(Color.Lerp(c, ink, .28f), c, Mathf.Clamp01(edge + fine * .3f));
                pixels[y * width + x] = c;
            }
        return Finish(width, height, pixels);
    }

    static Texture2D Finish(int width, int height, Color[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }

    public static Texture2D Paint(int size, System.Func<float, float, Color> shade)
    {
        // Four samples per pixel keep the generated icons smooth.
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.clear;
                float alpha = 0f;
                for (int s = 0; s < 4; s++)
                {
                    Color c = shade((x + .25f + .5f * (s & 1)) / size, (y + .25f + .5f * (s >> 1)) / size);
                    sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, 0f);
                    alpha += c.a;
                }
                pixels[y * size + x] = alpha > 0f ? new Color(sum.r / alpha, sum.g / alpha, sum.b / alpha, alpha * .25f) : Color.clear;
            }
        return Finish(size, size, pixels);
    }

    static Texture2D BuildDot() => Paint(48, (u, v) =>
        (u - .5f) * (u - .5f) + (v - .5f) * (v - .5f) < .23f ? Color.white : Color.clear);

    // Pole at the left with its foot on the bottom edge, pennant flying right.
    static Texture2D BuildFlag() => Paint(96, (u, v) =>
    {
        if (u > .20f && u < .27f && v < .97f) return new Color(.30f, .15f, .08f);
        if ((u - .235f) * (u - .235f) + (v - .955f) * (v - .955f) < .0022f) return new Color(.98f, .76f, .26f);
        float reach = 1f - Mathf.Abs(v - .72f) / .22f;
        if (reach > 0f && u >= .27f && u < .27f + reach * .68f)
            return u > .27f + reach * .68f - .035f || reach < .08f ? new Color(.62f, .12f, .10f) : new Color(.86f, .22f, .18f);
        return Color.clear;
    });

    // The tuxedo cat's face: dark fur, white muzzle, gold eyes.
    static Texture2D BuildCat() => Paint(96, (u, v) =>
    {
        float x = u * 2f - 1f, y = v * 2f - 1f;
        bool head = x * x / .74f + (y + .14f) * (y + .14f) / .56f < 1f;
        float ear = Mathf.Abs(Mathf.Abs(x) - .52f);
        bool ears = y > .2f && y < .94f && ear < (.94f - y) * .5f;
        if (!head && !ears) return Color.clear;
        Color fur = new(.13f, .12f, .13f);
        if (ears && !head) return y < .72f && ear < (.72f - y) * .42f ? new Color(.95f, .66f, .68f) : fur;
        foreach (float side in new[] { -1f, 1f })
        {
            float ex = x - side * .36f, ey = y - .02f;
            if (ex * ex + ey * ey < .022f) return Mathf.Abs(ex) < .035f ? fur : new Color(.98f, .80f, .26f);
        }
        if (x * x / .20f + (y + .46f) * (y + .46f) / .13f < 1f || (Mathf.Abs(x) < .09f && y > -.4f && y < .34f))
            return x * x / .012f + (y + .30f) * (y + .30f) / .006f < 1f ? new Color(.95f, .55f, .58f) : Color.white;
        return fur;
    });
}
