using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The rounded plates of the achievement UI, in the menu buttons' look: a
/// brown outline, an inner rim, a face, & the warm drop shadow down & right.
/// The one rounded sprite is drawn in code & 9-sliced, so a plate of any
/// size keeps its corners.
/// </summary>
public static class RoundedPlate {
    // Public Methods  #########################################################
    /// <returns>the white rounded sprite, sliced; tint it w/ an Image's color
    /// </returns>
    public static Sprite Shape {
        get {
            if (sprite == null) {
                sprite = Make();
            }
            return sprite;
        }
    }

    /// <summary>Builds a plate: shadow, brown outline, rim & face.</summary>
    /// <param name="size">the plate's size, w/o the shadow</param>
    /// <param name="rimWidth">the rim b/t the outline & the face; 0 none
    /// </param>
    /// <returns>the face, for the plate's content</returns>
    public static RectTransform Build(RectTransform parent, string name,
        Vector2 size, Color face, Color rim, float rimWidth = 3f) {
        RectTransform plate = BossFightHudBuilder.CreateRect(name, parent);
        plate.sizeDelta = size;
        Layer(plate, "Shadow", UIStyle.Shadow, SHADOW, SHADOW);
        Layer(plate, "Outline", UIStyle.Brown, Vector2.zero, Vector2.zero);
        float inset = OUTLINE;
        if (rimWidth > 0f) {
            Layer(plate, "Rim", rim, Vector2.one * inset, -Vector2.one * inset);
            inset += rimWidth;
        }
        return Layer(plate, "Face", face, Vector2.one * inset,
            -Vector2.one * inset).rectTransform;
    }

    /// <summary>Puts the rounded sprite on an image, its corners kept round
    /// for one this far inside the plate's edge.</summary>
    public static void Round(Image image, float inset = 0f) {
        image.sprite = Shape;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = RADIUS / Mathf.Max(6f, RADIUS - inset);
    }

    // private members  ########################################################
    private const int SIZE = 64;
    // the corner radius, & the sliced border; px of the sprite, units at 1x
    private const float RADIUS = 22f;
    private const float OUTLINE = 4f;
    private static readonly Vector2 SHADOW = new Vector2(5f, -6f);

    private static Sprite sprite;

    private static Image Layer(RectTransform plate, string name, Color color,
        Vector2 offsetMin, Vector2 offsetMax) {
        RectTransform rect = BossFightHudBuilder.CreateRect(name, plate);
        BossFightHudBuilder.Stretch(rect);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Image image = BossFightHudBuilder.AddImage(rect, color);
        Round(image, Mathf.Max(0f, offsetMin.x));
        return image;
    }

    // a white rounded square, its edge antialiased
    private static Sprite Make() {
        Texture2D texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32,
            false) {
            name = "RoundedPlate",
            hideFlags = HideFlags.DontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        Color[] pixels = new Color[SIZE * SIZE];
        float half = SIZE * 0.5f;
        for (int y = 0; y < SIZE; y++) {
            for (int x = 0; x < SIZE; x++) {
                Vector2 q = new Vector2(Mathf.Abs(x + 0.5f - half),
                    Mathf.Abs(y + 0.5f - half)) - Vector2.one * (half - RADIUS);
                float outside = new Vector2(Mathf.Max(q.x, 0f),
                    Mathf.Max(q.y, 0f)).magnitude;
                float distance = outside + Mathf.Min(Mathf.Max(q.x, q.y), 0f)
                    - RADIUS;
                pixels[y * SIZE + x] = new Color(1f, 1f, 1f,
                    Mathf.Clamp01(0.5f - distance));
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        Sprite made = Sprite.Create(texture, new Rect(0f, 0f, SIZE, SIZE),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            Vector4.one * RADIUS);
        made.name = "RoundedPlate";
        made.hideFlags = HideFlags.DontSave;
        return made;
    }
}
