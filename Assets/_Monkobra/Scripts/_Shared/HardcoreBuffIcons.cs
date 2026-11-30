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
            case HardcoreBuff.TempArmor:
                // 2 gold armor plates, one behind the other
                DrawShield(canvas, new Vector2(-0.28f, 0.16f), 0.72f,
                    GOLD_DARK, GOLD);
                DrawShield(canvas, new Vector2(0.26f, -0.14f), 0.72f, GOLD,
                    GOLD_LIGHT);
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
            case HardcoreBuff.HitInvincible:
                // the monkey in a glowing gold aura: nothing gets through
                DrawMonkey(canvas, new Vector2(0f, -0.02f), 0.9f);
                DrawShine(canvas, new Vector2(0.7f, 0.66f));
                DrawShine(canvas, new Vector2(-0.72f, -0.6f));
                break;
            case HardcoreBuff.GlassCannon:
                // a heart top left turned into a melon bottom right
                DrawHeart(canvas, new Vector2(-0.5f, 0.5f), 0.34f, HEART);
                DrawArrow(canvas, new Vector2(-0.18f, 0.18f),
                    new Vector2(0.14f, -0.14f), 0.07f, 0.17f);
                DrawMelon(canvas, new Vector2(0.48f, -0.48f), 0.4f, MELON,
                    MELON_DARK);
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

    /// <returns>the monkey's face in its gold aura, in the same look
    /// </returns>
    public static Sprite Monkey() {
        if (monkey == null) {
            IconCanvas canvas = new IconCanvas(SIZE);
            DrawMonkey(canvas, Vector2.zero, 0.95f);
            monkey = canvas.ToSprite("HardcoreBuff Monkey");
        }
        return monkey;
    }

    /// <returns>a boss king's crowned angry face, in the same look</returns>
    public static Sprite King() {
        if (king == null) {
            IconCanvas canvas = new IconCanvas(SIZE);
            DrawKing(canvas);
            king = canvas.ToSprite("HardcoreBuff King");
        }
        return king;
    }

    /// <returns>an achievement's trophy in the same look: gold once
    /// unlocked, a dim grey while locked</returns>
    public static Sprite Trophy(bool isUnlocked) {
        Sprite cached = isUnlocked ? goldTrophy : greyTrophy;
        if (cached != null) {
            return cached;
        }
        IconCanvas canvas = new IconCanvas(SIZE);
        if (isUnlocked) {
            DrawTrophy(canvas, GOLD, GOLD_DARK, new Color(1f, 0.92f, 0.65f));
        } else {
            DrawTrophy(canvas, new Color(0.45f, 0.45f, 0.42f),
                new Color(0.33f, 0.33f, 0.3f), new Color(0.58f, 0.58f, 0.55f));
        }
        cached = canvas.ToSprite("Trophy " + (isUnlocked ? "Gold" : "Grey"));
        if (isUnlocked) {
            goldTrophy = cached;
        } else {
            greyTrophy = cached;
        }
        return cached;
    }

    /// <returns>a plain white round dot, eg an unread mark, tinted by its
    /// image</returns>
    public static Sprite Dot() {
        if (dot == null) {
            IconCanvas canvas = new IconCanvas(64);
            canvas.Fill(p => Circle(p, Vector2.zero, 0.9f), Color.white,
                false);
            dot = canvas.ToSprite("Dot");
        }
        return dot;
    }

    /// <returns>the frame color of a boon's kind: sky for the next fight
    /// only, gold for the whole run</returns>
    public static Color FrameOf(HardcoreBuffKind kind) {
        return kind == HardcoreBuffKind.NextFight ? SKY : GOLD;
    }

    // private members  ########################################################
    private const int SIZE = 160;
    // the dark rim round every shape, a share of the icon's half size
    private const float RIM = 0.07f;
    private static readonly Dictionary<HardcoreBuff, Sprite> cache =
        new Dictionary<HardcoreBuff, Sprite>();
    private static Sprite heart;
    private static Sprite monkey;
    private static Sprite king;
    private static Sprite goldTrophy;
    private static Sprite greyTrophy;
    private static Sprite dot;

    private static readonly Color RIM_COLOR = new Color(0.21f, 0.13f, 0.09f);
    private static readonly Color HEART = new Color(0.92f, 0.2f, 0.27f);
    private static readonly Color GOLD = new Color(0.94f, 0.71f, 0.3f);
    private static readonly Color GOLD_DARK = new Color(0.85f, 0.55f, 0.15f);
    private static readonly Color GOLD_LIGHT = new Color(1f, 0.85f, 0.5f);
    private static readonly Color GLOW = new Color(1f, 0.95f, 0.75f);
    private static readonly Color FUR = new Color(0.55f, 0.33f, 0.18f);
    private static readonly Color FACE = new Color(0.96f, 0.8f, 0.6f);
    private static readonly Color EAR = new Color(0.93f, 0.62f, 0.55f);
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

    // a gold armor plate: flat top, curved sides to a point, a light inset
    // & a cross on it
    private static float Shield(Vector2 p, Vector2 c, float s) {
        Vector2 q = (p - c) / s;
        float top = Box(q, new Vector2(0f, 0.3f), new Vector2(0.6f, 0.35f),
            0.1f);
        float bottom = Mathf.Max(
            Mathf.Max(Circle(q, new Vector2(-0.55f, 0.3f), 1.15f),
                Circle(q, new Vector2(0.55f, 0.3f), 1.15f)),
            q.y - 0.4f);
        return Mathf.Min(top, bottom) * s;
    }

    private static void DrawShield(IconCanvas canvas, Vector2 c, float s,
        Color color, Color light) {
        canvas.Fill(p => Shield(p, c, s), color);
        canvas.Fill(p => Shield(p, c + new Vector2(0f, 0.04f) * s, s * 0.62f),
            light, false);
        canvas.Fill(p => Mathf.Min(
            Segment(p, c + new Vector2(0f, 0.5f) * s,
                c + new Vector2(0f, -0.45f) * s, 0.07f * s),
            Segment(p, c + new Vector2(-0.42f, 0.22f) * s,
                c + new Vector2(0.42f, 0.22f) * s, 0.07f * s)), color, false);
    }

    private static float Ellipse(Vector2 p, Vector2 c, float rx, float ry) {
        Vector2 q = new Vector2((p.x - c.x) / rx, (p.y - c.y) / ry);
        return (q.magnitude - 1f) * Mathf.Min(rx, ry);
    }

    // the monkey's round face in a gold aura: brown head & ears, a tan face,
    // dark eyes w/ a glint, a nose & a smile
    private static void DrawMonkey(IconCanvas canvas, Vector2 c, float s) {
        canvas.Fill(p => Circle(p, c, 0.95f * s), GOLD_LIGHT);
        canvas.Fill(p => Circle(p, c, 0.8f * s), GLOW, false);
        foreach (float x in new[] { -1f, 1f }) {
            Vector2 ear = c + new Vector2(0.56f * x, 0.12f) * s;
            canvas.Fill(p => Circle(p, ear, 0.2f * s), FUR);
            canvas.Fill(p => Circle(p, ear, 0.11f * s), EAR, false);
        }
        canvas.Fill(p => Circle(p, c + new Vector2(0f, 0.05f) * s, 0.5f * s),
            FUR);
        canvas.Fill(p => Mathf.Min(Mathf.Min(
            Circle(p, c + new Vector2(-0.17f, 0.12f) * s, 0.2f * s),
            Circle(p, c + new Vector2(0.17f, 0.12f) * s, 0.2f * s)),
            Ellipse(p, c + new Vector2(0f, -0.14f) * s, 0.33f * s, 0.24f * s)),
            FACE, false);
        foreach (float x in new[] { -1f, 1f }) {
            Vector2 eye = c + new Vector2(0.15f * x, 0.13f) * s;
            canvas.Fill(p => Circle(p, eye, 0.065f * s), RIM_COLOR, false);
            canvas.Fill(p => Circle(p, eye + new Vector2(0.02f, 0.02f) * s,
                0.022f * s), Color.white, false);
        }
        canvas.Fill(p => Ellipse(p, c + new Vector2(0f, -0.05f) * s,
            0.07f * s, 0.04f * s), RIM_COLOR, false);
        canvas.Fill(p => {
            Vector2 q = (p - c) / s;
            return Mathf.Max(
                Mathf.Abs((q - new Vector2(0f, -0.1f)).magnitude - 0.15f)
                    - 0.025f,
                q.y + 0.15f) * s;
        }, RIM_COLOR, false);
    }

    // a cup on a stem & a 2 step base, w/ handles, a shine & a star
    private static void DrawTrophy(IconCanvas canvas, Color color,
        Color dark, Color light) {
        foreach (float x in new[] { -0.5f, 0.5f }) {
            Vector2 handle = new Vector2(x, 0.3f);
            canvas.Fill(p => Mathf.Abs(Circle(p, handle, 0.22f)) - 0.06f,
                color);
        }
        canvas.Fill(p => Mathf.Min(
            Mathf.Max(Circle(p, new Vector2(0f, 0.42f), 0.52f), p.y - 0.62f),
            Box(p, new Vector2(0f, 0.62f), new Vector2(0.54f, 0.06f), 0.04f)),
            color);
        canvas.Fill(p => Box(p, new Vector2(0f, -0.22f),
            new Vector2(0.09f, 0.2f), 0.03f), color);
        canvas.Fill(p => Box(p, new Vector2(0f, -0.5f),
            new Vector2(0.34f, 0.1f), 0.05f), dark);
        canvas.Fill(p => Box(p, new Vector2(0f, -0.66f),
            new Vector2(0.44f, 0.08f), 0.04f), dark);
        canvas.Fill(p => Segment(p, new Vector2(-0.28f, 0.5f),
            new Vector2(-0.22f, 0.2f), 0.05f), light, false);
        Vector2 c = new Vector2(0.05f, 0.32f);
        canvas.Fill(p => {
            float d = float.MaxValue;
            for (int k = 0; k < 10; k += 2) {
                Vector2 tip = StarPoint(c, 0.2f, k);
                Vector2 left = StarPoint(c, 0.2f, k + 9);
                Vector2 right = StarPoint(c, 0.2f, k + 1);
                d = Mathf.Min(d, Triangle(p, left, right, tip));
                d = Mathf.Min(d, Triangle(p, c, left, right));
            }
            return d - 0.02f;
        }, light, false);
    }

    // a star's outline points, a tip every even one, from the top
    private static Vector2 StarPoint(Vector2 c, float r, int k) {
        float angle = Mathf.PI * 0.5f + (k % 10) * Mathf.PI / 5f;
        float radius = k % 2 == 0 ? r : r * 0.45f;
        return c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
    }

    // a straight cream arrow from a to b
    private static void DrawArrow(IconCanvas canvas, Vector2 a, Vector2 b,
        float width, float head) {
        Vector2 way = (b - a).normalized;
        Vector2 across = new Vector2(-way.y, way.x);
        Vector2 shaftEnd = b - way * head * 1.1f;
        Vector2 headBase = b - way * head * 1.3f;
        canvas.Fill(p => Mathf.Min(Segment(p, a, shaftEnd, width),
            Triangle(p, headBase + across * head, headBase - across * head,
                b)), CREAM);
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
