using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The hardcore boons' icons, drawn in code in the game's flat cartoon look:
/// bold shapes in the HUD's colors, a dark brown rim round each, a small
/// round badge at the bottom right for the change (+, up, down, ...); no
/// image file. Each is made once & kept.
/// </summary>
public static class HardcoreBuffIcons {
    // Public Methods  #########################################################
    /// <returns>the boon's icon</returns>
    public static Sprite For(HardcoreBuff buff) {
        if (cache.TryGetValue(buff, out Sprite sprite) && sprite != null) {
            return sprite;
        }
        IconCanvas canvas = new IconCanvas(SIZE);
        switch (buff) {
            case HardcoreBuff.MaxHeart:
                DrawHeart(canvas, Vector2.zero, 0.72f, HEART);
                DrawBadge(canvas, GOLD, BadgeMark.Up);
                break;
            case HardcoreBuff.ArmorNextFight:
                DrawCrown(canvas, new Vector2(0f, 0.05f), 0.8f, GOLD);
                DrawBadge(canvas, SKY, BadgeMark.Next);
                break;
            case HardcoreBuff.FullHeal:
                DrawHeart(canvas, Vector2.zero, 0.72f, HEART);
                DrawShine(canvas, new Vector2(-0.3f, 0.32f));
                DrawBadge(canvas, GREEN, BadgeMark.Plus);
                break;
            case HardcoreBuff.GoldenSooner:
                DrawMelon(canvas, new Vector2(0f, 0.05f), 0.62f, GOLD,
                    GOLD_DARK);
                DrawShine(canvas, new Vector2(-0.28f, 0.34f));
                DrawBadge(canvas, SKY, BadgeMark.Fast);
                break;
            case HardcoreBuff.FruitDamage:
                DrawMelon(canvas, new Vector2(0f, 0.05f), 0.62f, MELON,
                    MELON_DARK);
                DrawBadge(canvas, ORANGE, BadgeMark.Up);
                break;
            case HardcoreBuff.FruitRegrow:
                DrawMelon(canvas, new Vector2(0f, 0.05f), 0.62f, MELON,
                    MELON_DARK);
                DrawBadge(canvas, SKY, BadgeMark.Again);
                break;
            case HardcoreBuff.NextBossWeaker:
                DrawKing(canvas);
                DrawBadge(canvas, GREEN, BadgeMark.Down);
                break;
            case HardcoreBuff.NextBossSlower:
                DrawKing(canvas);
                DrawBadge(canvas, SKY, BadgeMark.Hourglass);
                break;
            case HardcoreBuff.HitShield:
                DrawBubble(canvas, Vector2.zero, 0.86f);
                DrawHeart(canvas, Vector2.zero, 0.5f, HEART);
                break;
            case HardcoreBuff.GlassCannon:
                DrawMelon(canvas, new Vector2(0.12f, 0.12f), 0.56f, MELON,
                    MELON_DARK);
                DrawHeart(canvas, new Vector2(-0.48f, -0.46f), 0.36f, HEART);
                DrawCrack(canvas, new Vector2(-0.48f, -0.46f), 0.36f);
                DrawBadge(canvas, ORANGE, BadgeMark.Up);
                break;
            case HardcoreBuff.Gamble:
                DrawDie(canvas, new Vector2(-0.08f, 0.06f), 0.62f);
                DrawBadge(canvas, GOLD, BadgeMark.Star);
                break;
        }
        sprite = canvas.ToSprite("HardcoreBuff " + buff);
        cache[buff] = sprite;
        return sprite;
    }

    /// <returns>a plain heart in the same look, for the hearts the run
    /// carries</returns>
    public static Sprite Heart() {
        if (heart != null) {
            return heart;
        }
        IconCanvas canvas = new IconCanvas(SIZE);
        DrawHeart(canvas, new Vector2(0f, 0.02f), 0.86f, HEART);
        heart = canvas.ToSprite("HardcoreBuff Heart");
        return heart;
    }

    /// <returns>the frame color of a boon's kind</returns>
    public static Color FrameOf(HardcoreBuffKind kind) {
        switch (kind) {
            case HardcoreBuffKind.Attack: return ORANGE;
            case HardcoreBuffKind.Weaken: return PURPLE;
            case HardcoreBuffKind.Risk: return RISK;
            default: return HEART;
        }
    }

    // private members  ########################################################
    private const int SIZE = 160;
    // the dark rim round every shape, a share of the icon's half size
    private const float RIM = 0.07f;
    private static readonly Dictionary<HardcoreBuff, Sprite> cache =
        new Dictionary<HardcoreBuff, Sprite>();
    private static Sprite heart;

    private static readonly Color RIM_COLOR = new Color(0.21f, 0.13f, 0.09f);
    private static readonly Color HEART = new Color(0.92f, 0.2f, 0.27f);
    private static readonly Color GOLD = new Color(0.94f, 0.71f, 0.3f);
    private static readonly Color GOLD_DARK = new Color(0.85f, 0.55f, 0.15f);
    private static readonly Color MELON = new Color(0.3f, 0.66f, 0.3f);
    private static readonly Color MELON_DARK = new Color(0.13f, 0.4f, 0.18f);
    private static readonly Color ORANGE = new Color(0.95f, 0.55f, 0.15f);
    private static readonly Color PURPLE = new Color(0.55f, 0.36f, 0.78f);
    private static readonly Color GREEN = new Color(0.14f, 0.66f, 0.4f);
    private static readonly Color SKY = new Color(0.36f, 0.68f, 0.95f);
    private static readonly Color CREAM = new Color(1f, 0.95f, 0.82f);
    private static readonly Color RISK = new Color(0.62f, 0.12f, 0.16f);

    private enum BadgeMark {
        Plus,
        Up,
        Down,
        Next,
        Fast,
        Again,
        Hourglass,
        Star,
    }

    // Shapes  -----------------------------------------------------------------
    // signed distance: < 0 inside; p & the sizes in -1~1 icon space
    private static float Circle(Vector2 p, Vector2 c, float r) =>
        (p - c).magnitude - r;

    private static float Box(Vector2 p, Vector2 c, Vector2 half, float round) {
        Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y))
            - half + Vector2.one * round;
        Vector2 outside = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f));
        return outside.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round;
    }

    private static float Segment(Vector2 p, Vector2 a, Vector2 b, float r) {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    }

    // a triangle's distance, rough outside its corners, fine for the rim
    private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c) {
        float e0 = Edge(p, a, b);
        float e1 = Edge(p, b, c);
        float e2 = Edge(p, c, a);
        float sign = Mathf.Sign((b.x - a.x) * (c.y - a.y)
            - (b.y - a.y) * (c.x - a.x));
        return Mathf.Max(e0 * sign, Mathf.Max(e1 * sign, e2 * sign));
    }

    private static float Edge(Vector2 p, Vector2 a, Vector2 b) {
        Vector2 n = new Vector2(b.y - a.y, a.x - b.x).normalized;
        return Vector2.Dot(p - a, n);
    }

    // two lobes & a turned square: a heart w/ a true distance
    private static float Heart(Vector2 p, Vector2 c, float s) {
        Vector2 q = (p - c) / s;
        float lobes = Mathf.Min(
            Circle(q, new Vector2(-0.5f, 0.28f), 0.52f),
            Circle(q, new Vector2(0.5f, 0.28f), 0.52f));
        Vector2 r = new Vector2(q.x + q.y + 0.3f, q.y - q.x + 0.3f)
            * 0.7071f;
        float tip = Box(r, Vector2.zero, new Vector2(0.53f, 0.53f), 0.06f);
        return Mathf.Min(lobes, tip) * s;
    }

    // Drawing  ----------------------------------------------------------------
    private static void DrawHeart(IconCanvas canvas, Vector2 c, float s,
        Color color) {
        canvas.Fill(p => Heart(p, c, s), color);
        // a soft light lobe, the HUD heart's look
        canvas.Fill(p => Circle(p, c + new Vector2(-0.28f, 0.25f) * s,
            0.16f * s), Color.Lerp(color, Color.white, 0.45f), false);
    }

    private static void DrawCrack(IconCanvas canvas, Vector2 c, float s) {
        Vector2[] zig = {
            new Vector2(0.05f, 0.5f), new Vector2(-0.15f, 0.15f),
            new Vector2(0.15f, -0.1f), new Vector2(-0.05f, -0.45f),
        };
        for (int i = 0; i < zig.Length - 1; i++) {
            Vector2 a = c + zig[i] * s;
            Vector2 b = c + zig[i + 1] * s;
            canvas.Fill(p => Segment(p, a, b, 0.07f * s), RIM_COLOR, false);
        }
    }

    private static void DrawCrown(IconCanvas canvas, Vector2 c, float s,
        Color color) {
        Func<Vector2, float> crown = p => {
            Vector2 q = (p - c) / s;
            float band = Box(q, new Vector2(0f, -0.38f),
                new Vector2(0.7f, 0.2f), 0.06f);
            float body = Box(q, new Vector2(0f, -0.1f),
                new Vector2(0.62f, 0.2f), 0.02f);
            float spikes = Mathf.Min(
                Triangle(q, new Vector2(-0.7f, -0.1f), new Vector2(-0.3f, -0.1f),
                    new Vector2(-0.62f, 0.55f)),
                Mathf.Min(
                    Triangle(q, new Vector2(-0.3f, -0.1f),
                        new Vector2(0.3f, -0.1f), new Vector2(0f, 0.7f)),
                    Triangle(q, new Vector2(0.3f, -0.1f),
                        new Vector2(0.7f, -0.1f), new Vector2(0.62f, 0.55f))));
            return Mathf.Min(band, Mathf.Min(body, spikes)) * s;
        };
        canvas.Fill(crown, color);
        foreach (float x in new[] { -0.62f, 0f, 0.62f }) {
            Vector2 tip = c + new Vector2(x, x == 0f ? 0.72f : 0.57f) * s;
            canvas.Fill(p => Circle(p, tip, 0.1f * s), color);
        }
        canvas.Fill(p => Circle(p, c + new Vector2(0f, -0.38f) * s,
            0.1f * s), HEART, false);
    }

    // a round melon w/ dark stripes running down it
    private static void DrawMelon(IconCanvas canvas, Vector2 c, float r,
        Color rind, Color stripe) {
        canvas.Fill(p => Circle(p, c, r), rind);
        foreach (float x in new[] { -0.55f, 0f, 0.55f }) {
            float bend = x * 0.35f;
            canvas.Fill(p => {
                Vector2 q = (p - c) / r;
                float wave = q.x - x - bend * (1f - q.y * q.y)
                    - 0.06f * Mathf.Sin(q.y * 9f);
                return Mathf.Max(Mathf.Abs(wave) - 0.12f,
                    Circle(p, c, r - RIM * 0.5f) / r) * r;
            }, stripe, false);
        }
        canvas.Fill(p => Segment(p, c + new Vector2(0f, r * 0.95f),
            c + new Vector2(0.08f, r * 1.2f), 0.05f), MELON_DARK);
    }

    private static void DrawShine(IconCanvas canvas, Vector2 c) {
        canvas.Fill(p => Mathf.Min(
            Segment(p, c + new Vector2(-0.12f, 0f), c + new Vector2(0.12f, 0f),
                0.03f),
            Segment(p, c + new Vector2(0f, -0.12f), c + new Vector2(0f, 0.12f),
                0.03f)), Color.white, false);
    }

    // a king: a purple round face w/ angry eyes under a small gold crown
    private static void DrawKing(IconCanvas canvas) {
        Vector2 face = new Vector2(-0.05f, -0.08f);
        canvas.Fill(p => Circle(p, face, 0.6f), PURPLE);
        canvas.Fill(p => Mathf.Min(
            Segment(p, face + new Vector2(-0.38f, 0.16f),
                face + new Vector2(-0.12f, 0.04f), 0.08f),
            Segment(p, face + new Vector2(0.38f, 0.16f),
                face + new Vector2(0.12f, 0.04f), 0.08f)), CREAM, false);
        canvas.Fill(p => Segment(p, face + new Vector2(-0.18f, -0.26f),
            face + new Vector2(0.18f, -0.26f), 0.05f), RIM_COLOR, false);
        DrawCrown(canvas, face + new Vector2(0f, 0.68f), 0.42f, GOLD);
    }

    // a see-through sky bubble
    private static void DrawBubble(IconCanvas canvas, Vector2 c, float r) {
        canvas.Fill(p => Circle(p, c, r), new Color(SKY.r, SKY.g, SKY.b,
            0.35f));
        canvas.Fill(p => Mathf.Abs(Circle(p, c, r - 0.08f)) - 0.035f,
            Color.Lerp(SKY, Color.white, 0.4f), false);
        canvas.Fill(p => Segment(p, c + new Vector2(-0.5f, 0.38f),
            c + new Vector2(-0.3f, 0.56f), 0.05f), Color.white, false);
    }

    // a cream die showing 5
    private static void DrawDie(IconCanvas canvas, Vector2 c, float s) {
        canvas.Fill(p => Box(p, c, new Vector2(s, s) * 0.9f, 0.22f * s),
            CREAM);
        foreach (Vector2 pip in new[] {
            new Vector2(-0.45f, 0.45f), new Vector2(0.45f, 0.45f),
            Vector2.zero, new Vector2(-0.45f, -0.45f),
            new Vector2(0.45f, -0.45f),
        }) {
            Vector2 at = c + pip * s;
            canvas.Fill(p => Circle(p, at, 0.15f * s), RISK, false);
        }
    }

    // the round badge at the bottom right & its mark
    private static void DrawBadge(IconCanvas canvas, Color color, BadgeMark mark) {
        Vector2 c = new Vector2(0.55f, -0.55f);
        const float R = 0.36f;
        canvas.Fill(p => Circle(p, c, R), color);
        const float W = 0.07f;
        switch (mark) {
            case BadgeMark.Plus:
                canvas.Fill(p => Mathf.Min(
                    Segment(p, c + new Vector2(-0.18f, 0f),
                        c + new Vector2(0.18f, 0f), W),
                    Segment(p, c + new Vector2(0f, -0.18f),
                        c + new Vector2(0f, 0.18f), W)), CREAM, false);
                break;
            case BadgeMark.Up:
            case BadgeMark.Down:
                float sign = mark == BadgeMark.Up ? 1f : -1f;
                canvas.Fill(p => Mathf.Min(
                    Segment(p, c + new Vector2(0f, -0.17f * sign),
                        c + new Vector2(0f, 0.12f * sign), W),
                    Triangle(p, c + new Vector2(-0.18f, 0.04f * sign),
                        c + new Vector2(0.18f, 0.04f * sign),
                        c + new Vector2(0f, 0.22f * sign))), CREAM, false);
                break;
            case BadgeMark.Next:
                canvas.Fill(p => Mathf.Min(
                    Segment(p, c + new Vector2(-0.17f, 0f),
                        c + new Vector2(0.1f, 0f), W),
                    Triangle(p, c + new Vector2(0.03f, 0.17f),
                        c + new Vector2(0.03f, -0.17f),
                        c + new Vector2(0.22f, 0f))), CREAM, false);
                break;
            case BadgeMark.Fast:
                canvas.Fill(p => Mathf.Min(
                    Triangle(p, c + new Vector2(-0.2f, 0.15f),
                        c + new Vector2(-0.2f, -0.15f),
                        c + new Vector2(0f, 0f)),
                    Triangle(p, c + new Vector2(0f, 0.15f),
                        c + new Vector2(0f, -0.15f),
                        c + new Vector2(0.2f, 0f))), CREAM, false);
                break;
            case BadgeMark.Again:
                canvas.Fill(p => Mathf.Min(
                    Mathf.Max(Mathf.Abs(Circle(p, c, 0.16f)) - W * 0.8f,
                        -Box(p, c + new Vector2(0.12f, 0.1f),
                            new Vector2(0.1f, 0.1f), 0f)),
                    Triangle(p, c + new Vector2(0.06f, 0.08f),
                        c + new Vector2(0.28f, 0.1f),
                        c + new Vector2(0.17f, -0.09f))), CREAM, false);
                break;
            case BadgeMark.Hourglass:
                canvas.Fill(p => Mathf.Min(
                    Triangle(p, c + new Vector2(-0.15f, 0.19f),
                        c + new Vector2(0.15f, 0.19f), c),
                    Triangle(p, c + new Vector2(-0.15f, -0.19f), c,
                        c + new Vector2(0.15f, -0.19f))), CREAM, false);
                break;
            case BadgeMark.Star:
                canvas.Fill(p => {
                    Vector2 q = p - c;
                    float angle = Mathf.Atan2(q.y, q.x);
                    float radius = 0.13f + 0.09f * Mathf.Cos(
                        5f * (angle - Mathf.PI * 0.5f));
                    return q.magnitude - radius;
                }, CREAM, false);
                break;
        }
    }

    // a square of pixels shapes are painted on in turn, each w/ its rim
    private sealed class IconCanvas {
        private readonly int size;
        private readonly Color[] pixels;

        public IconCanvas(int size) {
            this.size = size;
            pixels = new Color[size * size];
        }

        // a shape filled in a color, by default w/ the dark rim round it
        public void Fill(Func<Vector2, float> shape, Color color,
            bool hasRim = true) {
            float pixel = 2f / size;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    Vector2 p = new Vector2((x + 0.5f) * pixel - 1f,
                        (y + 0.5f) * pixel - 1f);
                    float d = shape(p);
                    int i = y * size + x;
                    if (hasRim) {
                        float rim = Mathf.Clamp01(0.5f - (d - RIM) / pixel);
                        pixels[i] = Over(pixels[i], RIM_COLOR, rim);
                    }
                    float fill = Mathf.Clamp01(0.5f - d / pixel);
                    pixels[i] = Over(pixels[i], color, fill * color.a);
                }
            }
        }

        public Sprite ToSprite(string name) {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32,
                false) {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // a color laid over another at a share
        private static Color Over(Color under, Color over, float share) {
            if (share <= 0f) {
                return under;
            }
            float alpha = share + under.a * (1f - share);
            if (alpha <= 0f) {
                return Color.clear;
            }
            Color mixed = (over * share + under * under.a * (1f - share))
                / alpha;
            mixed.a = alpha;
            return mixed;
        }
    }
}
