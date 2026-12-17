using System.Collections.Generic;
using UnityEngine;

// The story, told as illustrated slides with a typed-out caption.
// Opening: a girl carries a stray kitten home and takes its crashes for
// mischief, but every broken treasure hides a clue left by the ancient Cat
// Clan, and the trail runs round the world. Ending: the code inside the
// pyramid wakes the clan's power, cats rule, and this time the cat carries
// the human home. Each scene is three painted frames in Resources/Story
// (made by Tools/generate_story_gemini.py) played as a short piece of
// animation under a slow camera move, with rain, sparkles or hearts drawn
// over it. A scene whose frames are missing falls back to a picture put
// together from the game's own artwork and a few generated shapes. Everything
// is laid out on a 1280 x 720 canvas.
public static class StoryReel
{
    public enum Reel { Intro, Ending }
    public enum Press { None, Next, Skip }

    // Replaced by the recorder so a capture runs on its own clock.
    public static System.Func<float> Clock = () => Time.unscaledTime;

    static readonly (string scene, string en, string zh)[] IntroSlides =
    {
        ("rain", "One rainy night in America, a girl found a tiny kitten on the street... and carried it home.",
            "一个下雨的夜晚，在美国的街头，女孩捡到了一只小猫……把它抱回了家。"),
        ("naughty", "She thought it was just a naughty kitten. Cups, vases, laptops: everything ended up on the floor.",
            "她以为这只是一只调皮的小猫——杯子、花瓶、电脑，统统被推到了地上。"),
        ("secret", "But it was never mischief. Hidden inside the things it breaks are clues, left by the ancient Cat Clan, to a power that was lost.",
            "但那从来不是捣蛋。被打碎的东西里藏着线索——远古猫咪家族留下的、通往失落力量的线索。"),
        ("map", "The clues lead around the world: a museum in Europe, the Forbidden City in China, and a pyramid in Egypt.",
            "线索指向全世界：欧洲的博物馆、中国的紫禁城，还有埃及的金字塔。"),
        ("go", "So break everything. Find the clues. And whatever you do... don't get caught.",
            "所以，打碎一切，找到线索。还有——千万别被抓到。")
    };

    static readonly (string scene, string en, string zh)[] EndingSlides =
    {
        ("code", "Deep inside the Great Pyramid, the last clue lit up: the secret code of the Cat Clan.",
            "在大金字塔的最深处，最后一条线索亮了起来——猫咪家族的密码。"),
        ("rule", "The lost power woke. From that day on, cats ruled the world and humans served them. (Honestly, not much changed.)",
            "失落的力量苏醒了。从那天起，猫咪统治了世界，人类为它们服务。（说实话，好像也没什么变化。）"),
        ("home", "And one rainy night, the cat found a tiny lost human on the street... and carried her home.",
            "又是一个下雨的夜晚，猫咪在街头捡到了一个迷路的小人类……把她抱回了家。"),
        ("end", "This time, the cat brought the human home.", "这一次，是猫咪把人类抱回了家。")
    };

    static (string scene, string en, string zh)[] Slides(Reel reel) => reel == Reel.Intro ? IntroSlides : EndingSlides;
    public static int Count(Reel reel) => Slides(reel).Length;
    static string Caption(Reel reel, int slide) => Loc.Chinese ? Slides(reel)[slide].zh : Slides(reel)[slide].en;
    static float Speed => Loc.Chinese ? 20f : 44f;

    /// <summary>True once the caption of this slide has finished typing.</summary>
    public static bool Revealed(Reel reel, int slide, float elapsed) => elapsed * Speed >= Caption(reel, slide).Length;

    static readonly Color Cocoa = new(.30f, .15f, .08f), Cream = new(1f, .96f, .86f), Gold = new(.98f, .76f, .26f);
    static readonly Color Sage = new(.67f, .75f, .58f), Heart = new(.93f, .35f, .40f);
    static Texture2D fade, glow, tri, paw, heart, crown, kitten;
    static readonly Dictionary<string, RenderTexture> crops = new();
    static GUIStyle text;
    static float k, ox, oy;

    // ---------------------------------------------------------------- frame

    /// <summary>Draws one slide and reports what the player pressed.</summary>
    public static Press Draw(Reel reel, int slide, float elapsed)
    {
        Setup();
        if (Event.current.type == EventType.Layout) EnsureArt();
        k = Mathf.Max(.05f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
        ox = (Screen.width - 1280f * k) * .5f;
        oy = (Screen.height - 720f * k) * .5f;

        Scene(Slides(reel)[slide].scene, elapsed);
        float veil = 1f - Mathf.Clamp01(elapsed / .35f);
        if (veil > 0f) Fill(Full, new Color(0f, 0f, 0f, veil));

        Rect panel = V(90f, 580f, 1100f, 124f);
        Fill(panel, Cocoa, 26f * k);
        Fill(Inset(panel, 5f * k), Cream, 22f * k);
        string caption = Caption(reel, slide);
        int shown = Mathf.Clamp(Mathf.FloorToInt(elapsed * Speed), 0, caption.Length);
        Text(V(126f, 586f, 840f, 112f), caption.Substring(0, shown), 26f, Cocoa, TextAnchor.MiddleLeft);

        int count = Count(reel);
        bool last = slide == count - 1, revealed = shown >= caption.Length;
        Text(V(990f, 590f, 180f, 36f), $"{slide + 1} / {count}", 20f, new Color(.56f, .34f, .20f));
        Rect next = V(990f, 634f, 180f, 54f);
        float pulse = revealed ? .5f + .5f * Mathf.Sin(Clock() * 5f) : 0f;
        Fill(next, Cocoa, next.height * .4f);
        Fill(Inset(next, 3f * k), Color.Lerp(revealed ? Gold : new Color(.86f, .78f, .62f), Color.white, pulse * .35f), next.height * .36f);
        Text(next, !last ? Loc.T("NEXT  >") : reel == Reel.Intro ? Loc.T("LET'S PLAY  >") : Loc.T("THE END  >"), 23f, Cocoa);

        Rect skip = V(1124f, 20f, 136f, 42f);
        if (!last)
        {
            Fill(skip, new Color(Cocoa.r, Cocoa.g, Cocoa.b, .75f), skip.height * .4f);
            Text(skip, Loc.T("SKIP  >>"), 19f, Cream);
        }

        // The skip button goes first so the whole-screen "next" does not swallow it.
        Press press = Press.None;
        if (!last && GUI.Button(skip, GUIContent.none, GUIStyle.none)) press = Press.Skip;
        else if (GUI.Button(Full, GUIContent.none, GUIStyle.none)) press = Press.Next;
        Event e = Event.current;
        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Space || e.keyCode == KeyCode.Return))
        {
            press = Press.Next;
            e.Use();
        }
        return press;
    }

    static void Scene(string scene, float t)
    {
        float clock = Clock();
        if (Painted(scene, t))
        {
            Effects(scene, t, clock);
            return;
        }
        switch (scene)
        {
            case "rain": Night(clock); Carried(clock); break;
            case "naughty": Naughty(t, clock); break;
            case "secret": Secret(t, clock); break;
            case "map": Chart(t, clock); break;
            case "go": Go(clock); break;
            case "code": Code(t, clock); break;
            case "rule": Rule(clock); break;
            case "home": Night(clock); CarriesHuman(clock); break;
            default: TheEnd(clock); break;
        }
    }

    // ------------------------------------------------------- painted scenes

    // Seconds at which the second and third frames come in, and how long they take to fade.
    const float SecondFrame = 1.5f, ThirdFrame = 3.3f, FrameFade = .28f;
    static readonly Dictionary<string, Texture2D[]> paintings = new();

    static Texture2D[] Frames(string scene)
    {
        if (paintings.TryGetValue(scene, out Texture2D[] frames)) return frames;
        frames = new Texture2D[3];
        for (int i = 0; i < 3; i++)
        {
            frames[i] = Resources.Load<Texture2D>($"Story/{scene}_{i}");
            if (!frames[i]) { frames = null; break; }
        }
        paintings[scene] = frames;
        return frames;
    }

    /// <summary>Lets go of the paintings once the reel has closed.</summary>
    public static void Release()
    {
        if (paintings.Count == 0) return;
        paintings.Clear();
        Resources.UnloadUnusedAssets();
    }

    // The three frames in turn, filling the screen under a slow push-in.
    static bool Painted(string scene, float t)
    {
        Texture2D[] frames = Frames(scene);
        if (frames == null) return false;
        Fill(Full, Color.black);
        Texture2D first = frames[0];
        float zoom = 1.02f + .06f * Smooth(Mathf.Clamp01(t / 9f));
        // The frames are 16:9 whatever size the importer made the textures.
        float height = Mathf.Max(Screen.height, Screen.width * 9f / 16f) * zoom, width = height * 16f / 9f;
        // More of the overflow is cropped from the bottom, where the caption sits anyway.
        Rect picture = new((Screen.width - width) * .5f, (Screen.height - height) * .3f, width, height);
        Tint(picture, first, Color.white);
        Tint(picture, frames[1], new Color(1f, 1f, 1f, Mathf.Clamp01((t - SecondFrame) / FrameFade)));
        Tint(picture, frames[2], new Color(1f, 1f, 1f, Mathf.Clamp01((t - ThirdFrame) / FrameFade)));
        return true;
    }

    // Moving weather and light over a painting.
    static void Effects(string scene, float t, float clock)
    {
        switch (scene)
        {
            case "rain":
            case "home":
                Rain(clock, .26f);
                if (t > SecondFrame) Hearts(clock, 3, new Vector2(640f, 300f));
                break;
            case "secret":
            case "code":
            case "map":
                Fill(Full, new Color(1f, .82f, .35f, (.03f + .03f * Mathf.Sin(clock * 3f)) * Mathf.Clamp01(t / SecondFrame)));
                Twinkles(clock, 22, new Color(1f, .93f, .65f));
                break;
            case "rule":
                Twinkles(clock, 14, new Color(1f, .93f, .65f));
                Hearts(clock, 5, new Vector2(640f, 420f));
                break;
            case "end":
                Hearts(clock, 3, new Vector2(640f, 330f));
                Text(V(140f, 24f, 1000f, 130f), Loc.T("THE END"), 96f, Cocoa, TextAnchor.MiddleCenter, Cream);
                break;
            default:
                Twinkles(clock, 12, new Color(1f, 1f, .9f));
                break;
        }
    }

    static void Rain(float clock, float alpha)
    {
        for (int i = 0; i < 90; i++)
        {
            float y = Mathf.Repeat(Hash(i + 99) + clock * (.9f + .5f * Hash(i + 50)), 1f) * 800f - 40f;
            Fill(V(Hash(i) * 1700f - 200f - y * .12f, y, 3f, 26f), new Color(.75f, .85f, 1f, alpha), 1.5f * k);
        }
    }

    static void Twinkles(float clock, int count, Color colour)
    {
        for (int i = 0; i < count; i++)
        {
            float twinkle = Mathf.Max(0f, Mathf.Sin(clock * (1.6f + Hash(i)) + i * 2.1f));
            Vector2 at = new(40f + Hash(i + 3) * 1200f, 30f + Hash(i + 31) * 500f - Mathf.Repeat(clock * 6f + i * 9f, 40f));
            Tint(Around(at, 26f * twinkle), glow, new Color(colour.r, colour.g, colour.b, .9f * twinkle));
            Tint(Around(at, 7f * twinkle), JourneyMap.Dot, Color.white);
        }
    }

    // Small hearts drifting up from around a point and fading out.
    static void Hearts(float clock, int count, Vector2 from)
    {
        for (int i = 0; i < count; i++)
        {
            float life = Mathf.Repeat(clock * .28f + Hash(i + 5), 1f);
            Vector2 at = from + new Vector2((Hash(i + 11) - .5f) * 520f + Mathf.Sin(clock * 2f + i) * 14f, -life * 230f);
            Tint(Around(at, 20f + 22f * Hash(i + 17)), heart, new Color(Heart.r, Heart.g, Heart.b, Mathf.Sin(life * Mathf.PI) * .85f));
        }
    }

    // ------------------------------------------------------ fallback scenes

    // A wet street at night: moon, dark houses with lit windows, a lamp, rain.
    static void Night(float clock)
    {
        Fill(Full, new Color(.17f, .19f, .36f));
        Tint(Full, fade, new Color(.04f, .05f, .15f));
        Tint(V(950f, 20f, 230f, 230f), glow, new Color(1f, .95f, .75f, .35f));
        Fill(V(1010f, 80f, 110f, 110f), new Color(1f, .96f, .80f), 55f * k);
        Color wall = new(.08f, .09f, .19f);
        for (int i = -2; i < 9; i++)
        {
            float x = -40f + i * 200f, height = 150f + 80f * Hash(i + 20);
            Fill(V(x, 520f - height, 172f, height + 10f), wall);
            Tint(V(x - 12f, 520f - height - 64f, 196f, 66f), tri, wall);
            for (int w = 0; w < 4; w++)
                if (Hash(i * 7 + w) > .42f)
                    Fill(V(x + 30f + (w % 2) * 70f, 520f - height + 26f + (w / 2) * 54f, 34f, 34f), new Color(1f, .80f, .40f, .85f), 5f * k);
        }
        Fill(new Rect(0f, oy + 512f * k, Screen.width, Screen.height), new Color(.10f, .11f, .22f));
        Fill(V(196f, 180f, 10f, 336f), new Color(.05f, .05f, .10f), 4f * k);
        Tint(V(86f, 60f, 230f, 230f), glow, new Color(1f, .82f, .45f, .40f + .05f * Mathf.Sin(clock * 9f)));
        Fill(V(176f, 150f, 50f, 50f), new Color(1f, .90f, .62f), 25f * k);
        Rain(clock, .38f);
    }

    // The girl with the kitten in a cardboard box: the mirror of the last scene.
    static void Carried(float clock)
    {
        float bob = Mathf.Sin(clock * 2f) * 5f;
        Framed(V(465f, 36f + bob, 350f, 350f), Art("girl2"), 175f);
        BoxWith(bob, () => Tint(V(578f, 312f + bob, 134f, 124f), kitten, Color.white));
        Beat(new Vector2(850f, 110f + bob), 64f, clock);
    }

    // An open cardboard box with somebody small looking out of it.
    static void BoxWith(float bob, System.Action passenger)
    {
        Fill(V(545f, 392f + bob, 200f, 50f), new Color(.60f, .42f, .24f), 8f * k);
        passenger();
        Fill(V(536f, 424f + bob, 218f, 112f), Cocoa, 14f * k);
        Fill(V(540f, 428f + bob, 210f, 104f), new Color(.76f, .56f, .34f), 11f * k);
        Fill(V(630f, 428f + bob, 30f, 104f), new Color(.88f, .74f, .50f));
        Tint(V(564f, 452f + bob, 44f, 44f), paw, new Color(Cocoa.r, Cocoa.g, Cocoa.b, .55f));
    }

    static void Naughty(float t, float clock)
    {
        Fill(Full, new Color(.99f, .84f, .56f));
        Tint(Full, fade, new Color(1f, .95f, .80f));
        Rays(new Vector2(700f, 290f), 14, 900f, new Color(1f, 1f, 1f, .16f), clock * 6f);
        float shake = t < .7f ? Mathf.Sin(t * 46f) * 9f * (1f - t / .7f) : 0f;
        Framed(V(480f + shake, 64f, 470f, 441f), Art("cover"), 30f);
        Framed(V(150f, 200f, 240f, 240f), Art("girl0"), 120f);
        Text(V(300f, 130f, 140f, 90f), "?!", 76f, Cocoa);
        foreach (float angle in new[] { -40f, 0f, 40f })
            Spark(new Vector2(455f, 250f), angle - 90f, 26f + 6f * Mathf.Sin(clock * 8f), new Color(.96f, .55f, .16f));
    }

    static void Secret(float t, float clock)
    {
        Fill(Full, new Color(.22f, .13f, .34f));
        Tint(Full, fade, new Color(.06f, .04f, .15f));
        Vector2 centre = new(450f, 285f);
        Rays(centre, 12, 620f, new Color(Gold.r, Gold.g, Gold.b, .10f), clock * 8f);
        float appear = Smooth(Mathf.Clamp01(t / .7f)), size = 230f * appear * (1f + .04f * Mathf.Sin(clock * 3f));
        Tint(Around(centre, 560f * appear), glow, new Color(1f, .80f, .30f, .45f + .1f * Mathf.Sin(clock * 3f)));
        // Shards of the broken vase drift round the paw mark they were hiding.
        for (int i = 0; i < 10; i++)
        {
            float angle = (i * 36f + 12f) * Mathf.Deg2Rad, reach = (170f + 70f * Hash(i) + 16f * Mathf.Sin(clock * 1.3f + i)) * appear;
            Vector2 at = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
            Turned(at, i * 47f + clock * 22f, () => Tint(Around(at, 30f + 18f * Hash(i + 9)), tri, i % 2 == 0 ? new Color(.95f, .96f, 1f) : new Color(.22f, .36f, .80f)));
        }
        Tint(Around(centre, size), paw, Gold);
        for (int i = 0; i < 14; i++)
        {
            float twinkle = Mathf.Max(0f, Mathf.Sin(clock * (2f + Hash(i)) + i * 2.1f));
            Tint(Around(new Vector2(60f + Hash(i + 3) * 1160f, 40f + Hash(i + 31) * 470f), 10f * twinkle), JourneyMap.Dot, new Color(1f, .95f, .75f, .9f));
        }
        Tint(V(800f, 150f + Mathf.Sin(clock * 2f) * 6f, 360f, 333f), kitten, Color.white);
    }

    // The world chart with the four paw marks lighting up in turn.
    static void Chart(float t, float clock)
    {
        Fill(Full, new Color(.24f, .13f, .08f));
        Rect map = V(90f, 84f, 1100f, 1100f / JourneyMap.ChartAspect);
        Fill(Inset(map, -10f * k), Cream, 16f * k);
        Fill(Inset(map, -4f * k), Cocoa, 8f * k);
        GUI.DrawTexture(map, JourneyMap.Chart);
        Text(V(90f, 22f, 1100f, 50f), Loc.T("THE GREAT CAT-ASTROPHE WORLD TOUR"), 34f, Cream);
        int stops = JourneyMap.Stops.Length;
        for (int i = 0; i + 1 < stops; i++)
        {
            float progress = Mathf.Clamp01((t - .9f - i * .8f) / .4f);
            Vector2 a = JourneyMap.ChartPoint(map, i), b = JourneyMap.ChartPoint(map, i + 1);
            Vector2 mid = (a + b) * .5f + Vector2.down * Vector2.Distance(a, b) * .22f;
            int dots = Mathf.Max(4, Mathf.RoundToInt(Vector2.Distance(a, b) / (15f * k)));
            for (int d = 1; d < dots && d / (float)dots <= progress; d++)
            {
                float f = d / (float)dots;
                Vector2 p = Vector2.Lerp(Vector2.Lerp(a, mid, f), Vector2.Lerp(mid, b, f), f);
                Tint(new Rect(p.x - 3.5f * k, p.y - 3.5f * k, 7f * k, 7f * k), JourneyMap.Dot, new Color(.86f, .22f, .18f));
            }
        }
        for (int i = 0; i < stops; i++)
        {
            float appear = Mathf.Clamp01((t - .5f - i * .8f) / .4f);
            if (appear <= 0f) continue;
            Vector2 at = JourneyMap.ChartPoint(map, i);
            float size = (58f + 26f * (1f - appear) + 4f * Mathf.Sin(clock * 4f + i)) * k;
            Tint(new Rect(at.x - size * 1.3f, at.y - size * 1.3f, size * 2.6f, size * 2.6f), glow, new Color(1f, .85f, .35f, .75f * appear));
            Tint(new Rect(at.x - size * .5f, at.y - size * .5f, size, size), paw, new Color(Cocoa.r, Cocoa.g, Cocoa.b, appear));
            Tint(new Rect(at.x - size * .43f, at.y - size * .43f, size * .86f, size * .86f), paw, new Color(Gold.r, Gold.g, Gold.b, appear));
            var stop = JourneyMap.Stops[i];
            float shift = i == stops - 2 ? -60f : 0f;
            Text(new Rect(at.x - 110f * k + shift * k, at.y + 30f * k, 220f * k, 34f * k), Loc.Chinese ? stop.placeZh : stop.place, 26f, Cocoa, TextAnchor.MiddleCenter, Cream);
        }
    }

    static void Go(float clock)
    {
        PawPaper();
        Fill(V(390f, 10f, 500f, 500f), new Color(1f, .96f, .86f, .55f), 250f * k);
        Tint(V(420f, 56f - Mathf.Abs(Mathf.Sin(clock * 3f)) * 16f, 440f, 407f), kitten, Color.white);
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 3; i++)
                Spark(new Vector2(640f + side * 250f, 150f), side * (40f + i * 28f) - 90f, 30f + 8f * Mathf.Sin(clock * 7f + i), new Color(.96f, .55f, .16f));
    }

    // A wall of carved tiles; the middle row lights up one glyph at a time.
    static void Code(float t, float clock)
    {
        Fill(Full, new Color(.40f, .28f, .15f));
        Tint(Full, fade, new Color(.10f, .07f, .04f));
        Tint(V(360f, -80f, 420f, 700f), glow, new Color(1f, .90f, .60f, .22f));
        Texture2D[] glyphs = { paw, JourneyMap.Dot, tri, heart };
        float lit = 0f;
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 7; column++)
            {
                Rect tile = V(80f + column * 114f, 110f + row * 114f, 104f, 104f);
                float on = row == 1 ? Mathf.Clamp01((t - .7f - column * .32f) / .25f) : 0f;
                lit += on;
                float tone = .88f + .2f * Hash(row * 7 + column);
                if (on > 0f) Tint(Inset(tile, -34f * k), glow, new Color(1f, .82f, .30f, .8f * on));
                Fill(tile, new Color(.42f, .28f, .14f), 14f * k);
                Fill(Inset(tile, 4f * k), Color.Lerp(new Color(.80f * tone, .66f * tone, .42f * tone), Gold, on), 11f * k);
                Texture2D glyph = row == 1 ? paw : glyphs[Mathf.FloorToInt(Hash(row * 13 + column * 5) * 4f) % 4];
                Tint(Inset(tile, 24f * k), glyph, Color.Lerp(new Color(.36f, .22f, .10f, .6f), Color.white, on));
            }
        if (lit >= 7f)
        {
            Rays(new Vector2(473f, 276f), 16, 900f, new Color(1f, .90f, .55f, .10f + .04f * Mathf.Sin(clock * 4f)), clock * 12f);
            Beat(new Vector2(1070f, 150f), 60f, clock);
        }
        Tint(V(905f, 196f + Mathf.Sin(clock * 2f) * 5f, 330f, 305f), kitten, Color.white);
    }

    // The cat enthroned, the humans bobbing in attendance.
    static void Rule(float clock)
    {
        Fill(Full, new Color(.52f, .20f, .38f));
        Tint(Full, fade, new Color(.20f, .07f, .32f));
        Rays(new Vector2(640f, 250f), 14, 900f, new Color(Gold.r, Gold.g, Gold.b, .14f), clock * 10f);
        Tint(Around(new Vector2(640f, 240f), 620f), glow, new Color(1f, .85f, .40f, .35f));
        Fill(V(390f, 452f, 500f, 110f), new Color(.72f, .50f, .14f), 20f * k);
        Fill(V(440f, 398f, 400f, 80f), Gold, 20f * k);
        Fill(V(585f, 398f, 110f, 164f), new Color(.80f, .16f, .14f));
        float bob = Mathf.Sin(clock * 2f) * 5f;
        Tint(V(470f, 92f + bob, 340f, 314f), kitten, Color.white);
        Tint(V(566f, 44f + bob, 116f, 84f), crown, Color.white);
        (float x, float y, float size, string art)[] court =
        {
            (110f, 250f, 170f, "girl2"), (290f, 370f, 140f, "girl1"), (1000f, 250f, 170f, "girl2"), (850f, 370f, 140f, "girl0")
        };
        for (int i = 0; i < court.Length; i++)
        {
            float bow = Mathf.Abs(Mathf.Sin(clock * 2.2f + i * .8f)) * 16f;
            Framed(V(court[i].x, court[i].y + bow, court[i].size, court[i].size), Art(court[i].art), court[i].size * .5f);
            Beat(new Vector2(court[i].x + court[i].size * .5f, court[i].y - 26f + bow * .4f), 36f, clock + i);
        }
    }

    // The same wet street, but now the cat is the big one.
    static void CarriesHuman(float clock)
    {
        float bob = Mathf.Sin(clock * 2f) * 5f;
        Tint(V(405f, 36f + bob, 470f, 435f), kitten, Color.white);
        BoxWith(bob, () => Framed(V(583f, 318f + bob, 124f, 124f), Art("girl2"), 62f));
        Beat(new Vector2(790f, 330f + bob), 60f, clock);
    }

    static void TheEnd(float clock)
    {
        PawPaper();
        Text(V(140f, 60f, 1000f, 150f), Loc.T("THE END"), 120f, Cocoa, TextAnchor.MiddleCenter, Cream);
        float bob = Mathf.Sin(clock * 2f) * 5f;
        Tint(V(520f, 236f + bob, 240f, 222f), kitten, Color.white);
        Tint(V(588f, 204f + bob, 82f, 60f), crown, Color.white);
        Framed(V(770f, 372f + bob, 84f, 84f), Art("girl2"), 42f);
        Beat(new Vector2(760f, 330f + bob), 44f, clock);
        Text(V(140f, 470f, 1000f, 60f), Loc.T("Thanks for playing!"), 36f, Cocoa);
    }

    static void PawPaper()
    {
        Fill(Full, Sage);
        for (int i = 0; i < 16; i++)
        {
            Vector2 at = new(40f + Hash(i) * 1200f, 30f + Hash(i + 40) * 500f);
            Turned(at, Hash(i + 80) * 80f - 40f, () => Tint(Around(at, 60f + 40f * Hash(i + 7)), paw, new Color(Cocoa.r, Cocoa.g, Cocoa.b, .10f)));
        }
    }

    // -------------------------------------------------------------- drawing

    static Rect Full => new(0f, 0f, Screen.width, Screen.height);
    static Rect V(float x, float y, float width, float height) => new(ox + x * k, oy + y * k, width * k, height * k);
    static Rect Around(Vector2 centre, float size) => V(centre.x - size * .5f, centre.y - size * .5f, size, size);
    static Rect Inset(Rect r, float by) => new(r.x + by, r.y + by, r.width - by * 2f, r.height - by * 2f);
    static float Smooth(float t) => t * t * (3f - 2f * t);
    static float Hash(int n) => Mathf.Abs(Mathf.Sin(n * 127.1f + 11.3f) * 43758.5453f) % 1f;

    static void Fill(Rect rect, Color colour, float radius = 0f) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, radius);

    static void Tint(Rect rect, Texture texture, Color colour)
    {
        if (texture && rect.width > 0f) GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true, 0f, colour, 0f, 0f);
    }

    // A picture with rounded corners inside a cocoa outline.
    static void Framed(Rect rect, Texture picture, float radius)
    {
        Fill(Inset(rect, -7f * k), Cocoa, (radius + 7f) * k);
        Fill(rect, Cream, radius * k);
        if (picture) GUI.DrawTexture(rect, picture, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, radius * k);
    }

    static void Turned(Vector2 pivot, float degrees, System.Action draw)
    {
        Matrix4x4 saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(degrees, new Vector2(ox + pivot.x * k, oy + pivot.y * k));
        draw();
        GUI.matrix = saved;
    }

    static void Rays(Vector2 centre, int count, float length, Color colour, float turn)
    {
        for (int i = 0; i < count; i++)
            Turned(centre, turn + i * 360f / count, () => Tint(V(centre.x - length * .09f, centre.y, length * .18f, length), tri, colour));
    }

    // One short stroke of a comic burst, pointing away from the centre.
    static void Spark(Vector2 centre, float degrees, float length, Color colour) =>
        Turned(centre, degrees, () => Fill(V(centre.x + 34f, centre.y - 5f, length, 10f), colour, 5f * k));

    static void Beat(Vector2 centre, float size, float clock) =>
        Tint(Around(centre, size * (1f + .12f * Mathf.Abs(Mathf.Sin(clock * 4f)))), heart, Heart);

    static void Text(Rect rect, string words, float size, Color colour, TextAnchor anchor = TextAnchor.MiddleCenter, Color? halo = null)
    {
        text.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * k));
        text.alignment = anchor;
        if (halo.HasValue)
        {
            text.normal.textColor = halo.Value;
            float o = Mathf.Max(1f, size * k * .06f);
            foreach (Vector2 d in new[] { new Vector2(o, 0f), new Vector2(-o, 0f), new Vector2(0f, o), new Vector2(0f, -o) })
                GUI.Label(new Rect(rect.x + d.x, rect.y + d.y, rect.width, rect.height), words, text);
        }
        text.normal.textColor = colour;
        GUI.Label(rect, words, text);
    }

    // ------------------------------------------------------------- artwork

    static void Setup()
    {
        text ??= new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Fonts/LilitaOne-Regular"), wordWrap = true };
        if (fade) return;
        kitten = Resources.Load<Texture2D>("Menu/NamingKittenOpen");
        fade = JourneyMap.Paint(64, (u, v) => new Color(1f, 1f, 1f, v * v));
        glow = JourneyMap.Paint(128, (u, v) =>
        {
            float d = Mathf.Clamp01(1f - 2f * Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)));
            return new Color(1f, 1f, 1f, d * d);
        });
        tri = JourneyMap.Paint(96, (u, v) => v < 1f - Mathf.Abs(u - .5f) * 2f ? Color.white : Color.clear);
        paw = JourneyMap.Paint(128, (u, v) =>
        {
            bool pad = (u - .5f) * (u - .5f) / .068f + (v - .34f) * (v - .34f) / .046f < 1f;
            foreach (Vector2 toe in new[] { new Vector2(.19f, .60f), new Vector2(.39f, .79f), new Vector2(.61f, .79f), new Vector2(.81f, .60f) })
                pad |= (u - toe.x) * (u - toe.x) / .0115f + (v - toe.y) * (v - toe.y) / .0155f < 1f;
            return pad ? Color.white : Color.clear;
        });
        heart = JourneyMap.Paint(96, (u, v) =>
        {
            float x = (u - .5f) * 2.5f, y = (v - .44f) * 2.5f, a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y < 0f ? Color.white : Color.clear;
        });
        crown = JourneyMap.Paint(128, (u, v) =>
        {
            float spike = 0f;
            foreach (float peak in new[] { .08f, .5f, .92f }) spike = Mathf.Max(spike, 1f - Mathf.Abs(u - peak) / .24f);
            if (v > .30f + .66f * spike || u < .04f || u > .96f) return Color.clear;
            foreach (float gem in new[] { .22f, .5f, .78f })
                if ((u - gem) * (u - gem) + (v - .16f) * (v - .16f) * 1.9f < .0052f) return gem == .5f ? new Color(.86f, .16f, .20f) : new Color(.16f, .50f, .80f);
            return v < .06f || (v > .26f && v < .31f) ? new Color(.80f, .52f, .10f) : new Color(.98f, .78f, .24f);
        });
    }

    static Texture Art(string key) => crops.TryGetValue(key, out RenderTexture crop) && crop && crop.IsCreated() ? crop : null;

    // Cuts the pictures the slides need out of the game's own artwork.
    static void EnsureArt()
    {
        Crop("cover", "Menu/CatastropheMainMenuClean", new Rect(.40f, 0f, .60f, 1f), 640, 600);
        for (int i = 0; i < 3; i++) Crop("girl" + i, "Owner/GirlInspection", new Rect(i / 3f + .003f, 0f, .327f, .98f), 360, 360);
    }

    static void Crop(string key, string resource, Rect uv, int width, int height)
    {
        crops.TryGetValue(key, out RenderTexture crop);
        if (crop && crop.IsCreated()) return;
        var source = Resources.Load<Texture2D>(resource);
        if (!source) return;
        if (!crop)
        {
            crop = new RenderTexture(width, height, 0) { hideFlags = HideFlags.HideAndDontSave };
            crops[key] = crop;
        }
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(source, crop, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));
        RenderTexture.active = previous;
    }
}
